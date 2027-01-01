using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Sandbox.Rendering;

/// <summary>
/// Convenience static entry points (for hotkeys, UI, C-menu, or Game.Scripting expressions):
/// Bgs.Open(), Bgs.Close(), Bgs.Toggle(), Bgs.Preset("borealis_ultra"), Bgs.Reset().
/// </summary>
public static class Bgs
{
	public static void Open()
	{
		var s = BgsGraphicsStudioSystem.GetCurrent();
		if ( s == null ) return;
		s.FloatingWindowOpen = true;
		s.MarkDirty();
	}

	public static void Close()
	{
		var s = BgsGraphicsStudioSystem.GetCurrent();
		if ( s == null ) return;
		s.FloatingWindowOpen = false;
		s.EndHoverPreview();
		s.MarkDirty();
	}

	public static void Toggle()
	{
		var s = BgsGraphicsStudioSystem.GetCurrent();
		if ( s == null ) return;
		s.FloatingWindowOpen = !s.FloatingWindowOpen;
		if ( !s.FloatingWindowOpen ) s.EndHoverPreview();
		s.MarkDirty();
	}

	public static void Preset( string id )
	{
		{ var _s = BgsGraphicsStudioSystem.GetCurrent(); if ( _s != null ) _s.ApplyPreset( id, true ); }
	}

	public static void Reset()
	{
		{ var _s = BgsGraphicsStudioSystem.GetCurrent(); if ( _s != null ) _s.RestoreMapDefaults( true ); }
	}
}

/// <summary>
/// Per-scene master coordinator for Borealis Graphics Studio.
/// Uses non-generic GameObjectSystem base class and TypeLibrary component creation
/// for 100% Breen .csx script compatibility.
/// </summary>
public sealed class BgsGraphicsStudioSystem : GameObjectSystem
{
	private static readonly BgsGraphicsStudioSystem[] _current = new BgsGraphicsStudioSystem[1];

	public BgsSceneSnapshot Snapshot { get; set; } = new();
	public BgsStudioConfigFile Config { get; set; }
	public BgsGraphicsProfile ActiveProfile { get; set; }
	public BgsGraphicsProfile EffectiveProfile { get; set; }

	public List<BgsPresetEntry> BuiltInPresets { get; set; }
	public List<BgsSavedPresetRecord> UserPresets { get; set; }

	public string ActivePresetId { get; set; } = "map_default";
	public bool FloatingWindowOpen { get; set; } = false;
	public bool PreviewOriginalMap { get; set; } = false;
	public bool SplitCompareEnabled { get; set; } = false;
	public float SplitPosition { get; set; } = 0.5f;
	public int Revision { get; set; }

	// Telemetry
	public float CurrentFps { get; set; }
	public float CurrentFrameMs { get; set; }
	public float AvgFps { get; set; }
	public int ActivePassCount { get; set; }
	public float CurrentTimeOfDayHours { get; set; } = 12.0f;
	public bool IsDayNightActive { get; set; }

	private readonly float[] _frameHistory = new float[60];
	private int _frameHistoryIdx;
	private int _frameHistoryCount;

	// Runtime Volume & Components
	private GameObject _root;
	private PostProcessVolume _volume;
	private Tonemapping _tonemapping;
	private Bloom _bloom;
	private ColorAdjustments _colorAdjustments;
	private ColorGrading _colorGrading;
	public DepthOfField DofComponent { get; set; }
	private MotionBlur _motionBlur;
	private Vignette _vignette;
	private ChromaticAberration _chromaticAberration;
	private FilmGrain _filmGrain;
	private Sharpen _sharpen;
	private Blur _blur;
	private Pixelate _pixelate;
	private AmbientOcclusion _ambientOcclusion;
	private Fog _fog;
	private BgsPerformanceHudComponent _hudOverlay;
	private bool _isDuplicate;
	private bool _sceneBloomForcedOff;
	private bool _sceneAoForcedOff;
	private bool _fogSunFadeBlocked;

	private BgsCinematicEffect _cinematicEffect;
	private BgsStylizedEffect _stylizedEffect;
	private BgsRetroEffect _retroEffect;
	private BgsVisionEffect _visionEffect;
	private BgsBodycamEffect _bodycamEffect;

	private BgsCameraOverride _cameraOverride;
	private BgsMenuBarComponent _menuBar;
	private readonly BgsSceneAtmosphereBridge _atmosphere = new();
	private float _nextLightSyncTime;
	private readonly BgsSplitCompareController _splitCompare = new();

	// Smooth transition state
	private BgsGraphicsProfile _blendFrom;
	private BgsGraphicsProfile _blendTo;
	private float _blendElapsed;
	private float _blendDuration;
	private bool _isBlending;

	// Hover preview state
	private BgsGraphicsProfile _hoverPreviewProfile;
	private bool _hasAutoApplied;
	private bool _dirty = true;
	private int _lastAppliedConVarHash;

	public BgsGraphicsStudioSystem( Scene scene ) : base( scene )
	{
		if ( scene != null && !scene.IsEditor && _current[0] != null && _current[0].Scene == scene && _current[0] != this )
		{
			_isDuplicate = true;
			return;
		}

		Config = BgsPresetStorage.LoadConfig();
		BuiltInPresets = BgsPresetCatalog.BuildBuiltInPresets();
		UserPresets = BgsPresetStorage.LoadUserPresets();
		ActiveProfile = new BgsGraphicsProfile();
		EffectiveProfile = ActiveProfile.Clone();

		if ( scene != null && !scene.IsEditor )
			SetCurrent( this );

		Listen( GameObjectSystem.Stage.StartUpdate, 50, OnStartUpdate, "BGS StartUpdate" );
		Listen( GameObjectSystem.Stage.FinishUpdate, 50, OnFinishUpdate, "BGS FinishUpdate" );
	}

	public static void SetCurrent( BgsGraphicsStudioSystem studio )
	{
		_current[0] = studio;
	}

	public static BgsGraphicsStudioSystem GetCurrent()
	{
		var active = Game.ActiveScene;
		if ( active == null || !active.IsValid() || active.IsEditor )
			return _current[0];

		if ( _current[0] != null && _current[0].Scene == active )
			return _current[0];

		return EnsureForScene( active );
	}

	public static BgsGraphicsStudioSystem EnsureForScene( Scene scene )
	{
		if ( scene == null || !scene.IsValid() || scene.IsEditor )
			return null;

		if ( _current[0] != null && _current[0].Scene == scene )
			return _current[0];

		var created = new BgsGraphicsStudioSystem( scene );
		SetCurrent( created );
		return created;
	}

	private static Component CreateScriptComp( GameObject go, string typeName, bool startEnabled )
	{
		if ( !go.IsValid() ) return null;
		var td = Game.TypeLibrary.GetType( typeName );
		if ( td == null )
		{
			Log.Warning( $"[BGS] Could not find script component type '{typeName}' in TypeLibrary." );
			return null;
		}
		return go.Components.Create( td, startEnabled );
	}

	/// <summary>
	/// Detects Sandbox's Photo Mode cleanly without referencing its internal PhotoModeSystem class.
	/// </summary>
	public static bool IsPhotoModeActive( Scene scene )
	{
		if ( scene == null || !scene.IsValid() ) return false;
		foreach ( var go in scene.Children )
		{
			if ( go.IsValid() && go.Enabled && go.Name == "Photo Mode" )
				return true;
		}
		return false;
	}

	private static readonly Dictionary<string, string> _phrasesEn = BuildPhrasesEn();
	private static readonly Dictionary<string, string> _phrasesAr = BuildPhrasesAr();

	private static Dictionary<string, string> BuildPhrasesEn()
	{
		var d = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
		d["bgs.tab.title"] = "Graphics";
		d["bgs.title"] = "Borealis Graphics Studio";
		d["bgs.subtitle"] = "Full Rendering Control & Presets";
		d["bgs.utility.title"] = "Graphics Studio";
		d["bgs.utility.group"] = "Graphics";
		d["bgs.menubar.title"] = "Graphics";
		d["bgs.menubar.reset"] = "Restore Map Defaults";
		d["bgs.menubar.split"] = "Before / After Split Compare";
		d["bgs.menubar.ab_original"] = "Preview Original Map (A/B)";
		d["bgs.menubar.hud"] = "Performance HUD (FPS / ms)";
		d["bgs.menubar.lock_lighting"] = "Keep Map Original Lighting";
		d["bgs.menubar.favorites"] = "Quick Presets";
		d["bgs.section.presets"] = "Presets";
		d["bgs.section.tonemap"] = "Tonemap & Color";
		d["bgs.section.lens"] = "Bloom & Lens";
		d["bgs.section.lighting"] = "Lighting & Sky";
		d["bgs.section.fog"] = "Atmosphere & Fog";
		d["bgs.section.quality"] = "Shadows & Quality";
		d["bgs.section.shaders"] = "Custom Shaders";
		d["bgs.section.camera"] = "Camera & Debug";
		d["bgs.section.user_presets"] = "My Presets & Engine";
		d["bgs.cat.all"] = "All";
		d["bgs.cat.performance"] = "Performance";
		d["bgs.cat.cinematic"] = "Cinematic";
		d["bgs.cat.stylized"] = "Stylized";
		d["bgs.cat.studio"] = "Studio & Dev";
		d["bgs.cat.custom"] = "Saved";
		d["bgs.action.reset"] = "Reset Map";
		d["bgs.action.split"] = "Split";
		d["bgs.action.ab"] = "A/B";
		d["bgs.action.hud"] = "FPS";
		d["bgs.action.save"] = "Save Preset";
		d["bgs.action.delete"] = "Delete";
		d["bgs.action.export"] = "Export Code";
		d["bgs.action.import"] = "Import Code";
		d["bgs.action.generate_cfg"] = "Generate Engine .cfg";
		d["bgs.action.reset_section"] = "Reset Section";
		d["bgs.action.lang_toggle"] = "عربي / EN";
		d["bgs.effect.group"] = "Borealis Graphics Studio";
		d["bgs.effect.cinematic.title"] = "BGS Cinematic Grade";
		d["bgs.effect.stylized.title"] = "BGS Stylized & Outlines";
		d["bgs.effect.retro.title"] = "BGS Retro CRT / PS1";
		d["bgs.effect.vision.title"] = "BGS Tactical Vision";
		d["bgs.preset.map_default.name"] = "Map Default";
		d["bgs.preset.map_default.desc"] = "Restores original map lighting, fog, camera, post-processing, and ConVars.";
		d["bgs.preset.borealis_ultra.name"] = "Borealis Ultra";
		d["bgs.preset.borealis_ultra.desc"] = "AgX tonemapping, Penumbra shadows, Full-Res SSR, high SSAO, and soft physical bloom.";
		d["bgs.preset.balanced_hd.name"] = "Balanced HD";
		d["bgs.preset.balanced_hd.desc"] = "Clean AgX lighting with crisp shadows and optimal frame rate.";
		d["bgs.preset.competitive_fps.name"] = "Competitive FPS";
		d["bgs.preset.competitive_fps.desc"] = "Disables heavy effects, SSR, and AO for maximum clarity and high FPS.";
		d["bgs.preset.potato_low.name"] = "Potato Ultra-Low";
		d["bgs.preset.potato_low.desc"] = "Aggressive LOD, minimal shadows, no post-processing, and AA disabled.";
		d["bgs.preset.hollywood_cinema.name"] = "Hollywood Cinema";
		d["bgs.preset.hollywood_cinema.desc"] = "ACES filmic look, anamorphic bokeh DoF, teal/orange grading, subtle grain & 2.39:1 bars.";
		d["bgs.preset.golden_hour.name"] = "Golden Hour";
		d["bgs.preset.golden_hour.desc"] = "Low warm sunset sun, glowing sun-scattered fog, and AgX golden warmth.";
		d["bgs.preset.moody_overcast.name"] = "Moody Overcast";
		d["bgs.preset.moody_overcast.desc"] = "Cool diffused skies, atmospheric distance & height fog, and wet reflections.";
		d["bgs.preset.moonlit_night.name"] = "Moonlit Night";
		d["bgs.preset.moonlit_night.desc"] = "Deep blue moonlight, dark tinted sky, misty air, and glowing highlights.";
		d["bgs.preset.anime_cel.name"] = "Anime / Cel";
		d["bgs.preset.anime_cel.desc"] = "Depth Sobel ink outlines, quantized shading, vibrant colors, and clean bloom.";
		d["bgs.preset.cyberpunk_neon.name"] = "Cyberpunk Neon";
		d["bgs.preset.cyberpunk_neon.desc"] = "Punchy ACES contrast, magenta/cyan grading, lush bloom, and full-res reflections.";
		d["bgs.preset.retro_crt.name"] = "Retro PS1 / CRT";
		d["bgs.preset.retro_crt.desc"] = "CRT curvature, scanlines, ordered Bayer dithering, color reduction, and VHS jitter.";
		d["bgs.preset.film_noir.name"] = "Film Noir";
		d["bgs.preset.film_noir.desc"] = "High-contrast monochrome ACES, crushed shadows, heavy film grain, and vignette.";
		d["bgs.preset.studio_showcase.name"] = "Studio Showcase";
		d["bgs.preset.studio_showcase.desc"] = "Color-accurate 6500K AgX, full SSR, clean shadows, and auto-focus DoF for showcases.";
		d["bgs.preset.dev_inspector.name"] = "Renderer Inspector";
		d["bgs.preset.dev_inspector.desc"] = "Enables Performance HUD and unlocks Borealis debug visualizations.";
		d["bgs.preset.megamap_smart.name"] = "Mega-Map Smart Boost";
		d["bgs.preset.megamap_smart.desc"] = "Sharp AgX visuals with focused near shadows, 4 local lights, and smooth distance culling.";
		d["bgs.preset.openworld_crisp.name"] = "Open-World Crisp";
		d["bgs.preset.openworld_crisp.desc"] = "Ultra-clean clarity for giant maps by skipping heavy AO while keeping crisp shadows and color.";
		d["bgs.preset.city_light_cull.name"] = "Dense City Optimizer";
		d["bgs.preset.city_light_cull.desc"] = "Built for heavy RP/urban maps: limits local shadow lights to 3 and disables heavy probes.";
		d["bgs.preset.horizon_fog_boost.name"] = "Horizon Fog Culler";
		d["bgs.preset.horizon_fog_boost.desc"] = "Sky-matched atmospheric haze hides aggressive draw-distance culling for big FPS gains.";
		d["bgs.preset.vram_clean_hd.name"] = "Clean HD Performance";
		d["bgs.preset.vram_clean_hd.desc"] = "Zero heavy post passes (no AO/Bloom/Probes), leaving sharp AgX contrast and high FPS.";
		d["bgs.preset.nordic_winter.name"] = "Nordic Winter";
		d["bgs.preset.nordic_winter.desc"] = "Crisp cold 7600K daylight, low winter sun, icy blue shadows, and frosty height mist.";
		d["bgs.preset.desert_mirage.name"] = "Desert Mirage";
		d["bgs.preset.desert_mirage.desc"] = "Warm golden ACES sunlight, sandy horizon haze, crisp shadows, and subtle film halation.";
		d["bgs.preset.silent_mist.name"] = "Silent Mist Horror";
		d["bgs.preset.silent_mist.desc"] = "Dense eerie pale fog, desaturated HableFilmic tones, gritty grain, and deep AO.";
		d["bgs.preset.emerald_forest.name"] = "Emerald Forest";
		d["bgs.preset.emerald_forest.desc"] = "Lush vibrant greens, soft sun-scattered haze, rich ambient occlusion, and natural warmth.";
		d["bgs.preset.synthwave_sunset.name"] = "Synthwave Sunset";
		d["bgs.preset.synthwave_sunset.desc"] = "Electric violet/coral grading, lush neon bloom, halation glow, and subtle lens fringe.";
		d["bgs.preset.vintage_kodak.name"] = "Kodak 35mm Film";
		d["bgs.preset.vintage_kodak.desc"] = "Warm analog 35mm color palette, filmic halation, fine grain, and 1.85:1 cinema framing.";
		d["bgs.preset.comic_ink.name"] = "Graphic Novel Ink";
		d["bgs.preset.comic_ink.desc"] = "Bold ink outlines, 6-level cel shading, and punchy graphic-novel contrast.";
		d["bgs.preset.tactical_nvg.name"] = "Tactical Night Ops";
		d["bgs.preset.tactical_nvg.desc"] = "Calibrated green phosphor night-vision goggle optics ready in one click.";
		d["bgs.preset.thermal_recon.name"] = "Thermal Recon";
		d["bgs.preset.thermal_recon.desc"] = "Calibrated FLIR thermal heat-signature imaging combining luminance and depth.";
		d["bgs.preset.arch_viz_daylight.name"] = "Architectural Daylight";
		d["bgs.preset.arch_viz_daylight.desc"] = "Neutral 6500K AgX clarity, clean AO, soft daylight shadows, and zero artificial grain.";
		d["bgs.preset.live_day_night.name"] = "Live 24h Day/Night";
		d["bgs.preset.live_day_night.desc"] = "Full dynamic 24-hour sun, moon, sky, ambient, and DDGI cycle starting at sunrise.";
		d["bgs.preset.true_realism_hdr.name"] = "True-to-Life Realism";
		d["bgs.preset.true_realism_hdr.desc"] = "Neutral AgX color science, subtle vibrance, physical bloom, and clean AO for any map.";
		d["bgs.preset.natural_eye.name"] = "Natural Human Eye";
		d["bgs.preset.natural_eye.desc"] = "Unfiltered real-world balance with gentle eye adaptation and zero artificial effects.";
		d["bgs.preset.dslr_sony_raw.name"] = "DSLR Natural RAW";
		d["bgs.preset.dslr_sony_raw.desc"] = "Full-frame camera clarity, realistic tonal punch, subtle auto-focus bokeh, and crisp detail.";
		d["bgs.preset.bodycam_realism.name"] = "Bodycam Realism";
		d["bgs.preset.bodycam_realism.desc"] = "Authentic Bodycam / Unrecord look: 108° fisheye lens, fast auto-exposure, blown highlights, CMOS grain, and live REC OSD.";
		d["bgs.preset.vivid_nature.name"] = "Vivid Natural Colors";
		d["bgs.preset.vivid_nature.desc"] = "Polarized clear-day vibrancy that enriches foliage and skies without clipping highlights.";
		d["bgs.preset.coastal_morning.name"] = "Coastal Morning";
		d["bgs.preset.coastal_morning.desc"] = "Fresh 08:30 morning sunlight, crisp dynamic sky, and light distant horizon air.";
		d["bgs.preset.twilight_blue_hour.name"] = "Blue Hour Twilight";
		d["bgs.preset.twilight_blue_hour.desc"] = "Authentic 19:00 post-sunset indigo dusk with deep sky fill and glowing lights.";
		d["bgs.preset.matte_editorial.name"] = "Matte Editorial Film";
		d["bgs.preset.matte_editorial.desc"] = "Restrained A24-style matte shadows, warm highlights, subtle halation, and clean framing.";
		d["bgs.preset.warm_mediterranean.name"] = "Warm Mediterranean";
		d["bgs.preset.warm_mediterranean.desc"] = "Sun-drenched 15:30 afternoon warmth with rich golden tones and crisp blue shadows.";
		d["bgs.effect.bodycam.title"] = "BGS Bodycam Lens";
		return d;
	}

	private static Dictionary<string, string> BuildPhrasesAr()
	{
		var d = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
		d["bgs.tab.title"] = "الرسومات";
		d["bgs.title"] = "استوديو رسومات بورياليس";
		d["bgs.subtitle"] = "تحكم شامل بالرسومات وأوضاع جاهزة";
		d["bgs.utility.title"] = "استوديو الرسومات";
		d["bgs.utility.group"] = "الرسومات";
		d["bgs.menubar.title"] = "الرسومات";
		d["bgs.menubar.reset"] = "استرجاع افتراضي الخريطة";
		d["bgs.menubar.split"] = "مقارنة قبل / بعد";
		d["bgs.menubar.ab_original"] = "معاينة أصل الخريطة (A/B)";
		d["bgs.menubar.hud"] = "عداد الأداء (FPS / ms)";
		d["bgs.menubar.lock_lighting"] = "إبقاء إضاءة الخريطة الأصلية";
		d["bgs.menubar.favorites"] = "الأوضاع السريعة";
		d["bgs.section.presets"] = "الأوضاع الجاهزة";
		d["bgs.section.tonemap"] = "التون مابنج والألوان";
		d["bgs.section.lens"] = "التوهج والعدسة";
		d["bgs.section.lighting"] = "الإضاءة والسماء";
		d["bgs.section.fog"] = "الضباب والغلاف الجوي";
		d["bgs.section.quality"] = "الظلال والجودة";
		d["bgs.section.shaders"] = "الشيدرات الفنية";
		d["bgs.section.camera"] = "الكاميرا والتشخيص";
		d["bgs.section.user_presets"] = "أوضاعي وإعدادات المحرك";
		d["bgs.cat.all"] = "الكل";
		d["bgs.cat.performance"] = "الأداء والجودة";
		d["bgs.cat.cinematic"] = "سينمائي وجوي";
		d["bgs.cat.stylized"] = "فني وريترو";
		d["bgs.cat.studio"] = "استوديو ومطور";
		d["bgs.cat.custom"] = "المحفوظة";
		d["bgs.action.reset"] = "استرجاع الخريطة";
		d["bgs.action.split"] = "مقارنة";
		d["bgs.action.ab"] = "أصل/معدّل";
		d["bgs.action.hud"] = "الأداء";
		d["bgs.action.save"] = "حفظ كوضع";
		d["bgs.action.delete"] = "حذف";
		d["bgs.action.export"] = "تصدير الكود";
		d["bgs.action.import"] = "استيراد الكود";
		d["bgs.action.generate_cfg"] = "توليد أوامر المحرك .cfg";
		d["bgs.action.reset_section"] = "تصفير القسم";
		d["bgs.action.lang_toggle"] = "EN / عربي";
		d["bgs.effect.group"] = "استوديو رسومات بورياليس";
		d["bgs.effect.cinematic.title"] = "تدرج سينمائي BGS";
		d["bgs.effect.stylized.title"] = "أنمي وحدود فنية BGS";
		d["bgs.effect.retro.title"] = "ريترو CRT / PS1";
		d["bgs.effect.vision.title"] = "رؤية ليلية وحرارية BGS";
		d["bgs.preset.map_default.name"] = "افتراضي الخريطة";
		d["bgs.preset.map_default.desc"] = "استرجاع كامل لإضاءة وضباب وكاميرا وتأثيرات الخريطة الأصلية.";
		d["bgs.preset.borealis_ultra.name"] = "بورياليس فائق الواقعية";
		d["bgs.preset.borealis_ultra.desc"] = "تون مابنج AgX، ظلال Penumbra، انعكاسات SSR بدقة كاملة، وتوهج فيزيائي ناعم.";
		d["bgs.preset.balanced_hd.name"] = "متوازن عالي الوضوح";
		d["bgs.preset.balanced_hd.desc"] = "إضاءة AgX متوازنة مع ظلال واضحة وأداء إطارات مستقر.";
		d["bgs.preset.competitive_fps.name"] = "تنافسي — أقصى إطارات";
		d["bgs.preset.competitive_fps.desc"] = "يعطل التأثيرات الثقيلة والانعكاسات لأقصى سلاسة ووضوح بصري.";
		d["bgs.preset.potato_low.name"] = "للأجهزة الضعيفة جداً";
		d["bgs.preset.potato_low.desc"] = "تقليل أقصى للتفاصيل والظلال وتعطيل التأثيرات لرفع الأداء للحد الأقصى.";
		d["bgs.preset.hollywood_cinema.name"] = "سينمائي هوليوودي";
		d["bgs.preset.hollywood_cinema.desc"] = "مظهر ACES سينمائي، عزل أنامورفيك، تدرج لوني فيلمي، وأشرطة عريضة.";
		d["bgs.preset.golden_hour.name"] = "الساعة الذهبية";
		d["bgs.preset.golden_hour.desc"] = "شمس غروب منخفضة دافئة مع تشتيت ضوء ذهبي في الضباب.";
		d["bgs.preset.moody_overcast.name"] = "غائم وممطر درامي";
		d["bgs.preset.moody_overcast.desc"] = "سماء باردة غائمة مع ضباب كثيف وانعكاسات واضحة.";
		d["bgs.preset.moonlit_night.name"] = "ليلي مقمر";
		d["bgs.preset.moonlit_night.desc"] = "ضوء قمر أزرق عميق، سماء ليلية، ضباب خفيف، وتوهج للمصابيح.";
		d["bgs.preset.anime_cel.name"] = "أنمي وكرتوني";
		d["bgs.preset.anime_cel.desc"] = "حدود حبر Sobel مع ألوان مشرقة وتظليل كرتوني نظيف.";
		d["bgs.preset.cyberpunk_neon.name"] = "سايبربانك نيون";
		d["bgs.preset.cyberpunk_neon.desc"] = "تباين ACES قوي مع ألوان نيون وتوهج غني وانعكاسات عالية الدقة.";
		d["bgs.preset.retro_crt.name"] = "كلاسيكي PS1 / CRT";
		d["bgs.preset.retro_crt.desc"] = "شاشة CRT مقوسة وخطوط مسح وتقليص ألوان كلاسيكي واهتزاز VHS.";
		d["bgs.preset.film_noir.name"] = "نوار أبيض وأسود";
		d["bgs.preset.film_noir.desc"] = "أبيض وأسود عالي التباين مع حبيبات فيلمية وإطار درامي.";
		d["bgs.preset.studio_showcase.name"] = "استوديو عرض واقعي";
		d["bgs.preset.studio_showcase.desc"] = "ألوان محايدة 6500K مع أعلى جودة ظلال وانعكاسات وعزل تلقائي لعرض النماذج.";
		d["bgs.preset.dev_inspector.name"] = "وضع المطور والتشخيص";
		d["bgs.preset.dev_inspector.desc"] = "يفعّل شريط الأداء الحي وأدوات فحص محرك Borealis.";
		d["bgs.preset.megamap_smart.name"] = "تعزيز ذكي للخرائط الكبيرة";
		d["bgs.preset.megamap_smart.desc"] = "جودة AgX حادة مع تركيز الظلال القريبة وتحديد 4 أضواء محلية وقص مسافة ناعم.";
		d["bgs.preset.openworld_crisp.name"] = "عالم مفتوح حاد وسلس";
		d["bgs.preset.openworld_crisp.desc"] = "وضوح فائق للخرائط الضخمة بتخطي الـ AO الثقيل مع الحفاظ على الظلال والألوان الحية.";
		d["bgs.preset.city_light_cull.name"] = "محسّن المدن المزدحمة";
		d["bgs.preset.city_light_cull.desc"] = "مصمم لخرائط المدن الثقيلة: يقصر ظلال الأضواء المحلية على 3 ويعطل الـ Probes.";
		d["bgs.preset.horizon_fog_boost.name"] = "حاجز الأفق الذكي";
		d["bgs.preset.horizon_fog_boost.desc"] = "ضباب أفق بلون السماء يخفي تقليص مسافة الرسم بواقعية لرفع كبير في الإطارات.";
		d["bgs.preset.vram_clean_hd.name"] = "وضوح نقي عالي الأداء";
		d["bgs.preset.vram_clean_hd.desc"] = "بدون تمريرات ثقيلة (لا AO ولا Bloom) مع تباين AgX حاد وأداء إطارات مرتفع.";
		d["bgs.preset.nordic_winter.name"] = "شتاء شمالي جليدي";
		d["bgs.preset.nordic_winter.desc"] = "نهار شتوي بارد 7600K مع شمس منخفضة وظلال جليدية وضباب بارد خفيف.";
		d["bgs.preset.desert_mirage.name"] = "سراب الصحراء الدافئ";
		d["bgs.preset.desert_mirage.desc"] = "إضاءة ACES صحراوية دافئة مع ضباب أفق رملي وظلال حادة وهالة فيلمية ناعمة.";
		d["bgs.preset.silent_mist.name"] = "ضباب الرعب الصامت";
		d["bgs.preset.silent_mist.desc"] = "ضباب كثيف غامض وألوان باهتة درامية مع حبيبات فيلمية وAO عميق.";
		d["bgs.preset.emerald_forest.name"] = "غابة زمردية دافئة";
		d["bgs.preset.emerald_forest.desc"] = "ألوان طبيعية غنية وتشتيت شمس ناعم في الضباب مع دفء وAO متوازن.";
		d["bgs.preset.synthwave_sunset.name"] = "غروب سينثويف";
		d["bgs.preset.synthwave_sunset.desc"] = "تدرج بنفسجي ومرجاني مع توهج نيون غني وهالة ضوئية وانحراف لوني لطيف.";
		d["bgs.preset.vintage_kodak.name"] = "فيلم كوداك 35mm";
		d["bgs.preset.vintage_kodak.desc"] = "ألوان فيلم 35mm كلاسيكية دافئة مع هالة ضوئية وحبيبات ناعمة وإطار سينمائي 1.85:1.";
		d["bgs.preset.comic_ink.name"] = "حبر كوميكس فني";
		d["bgs.preset.comic_ink.desc"] = "حدود حبر بارزة وتظليل كرتوني بـ 6 مستويات مع تباين رسومي قوي.";
		d["bgs.preset.tactical_nvg.name"] = "رؤية ليلية تكتيكية";
		d["bgs.preset.tactical_nvg.desc"] = "منظار رؤية ليلية فوسفوري مضبوط وجاهز للتفعيل بضغطة واحدة.";
		d["bgs.preset.thermal_recon.name"] = "رؤية حرارية استطلاعية";
		d["bgs.preset.thermal_recon.desc"] = "تصوير حراري FLIR مضبوط يجمع سطوع المشهد وعمق الأجسام.";
		d["bgs.preset.arch_viz_daylight.name"] = "إضاءة معمارية واقعية";
		d["bgs.preset.arch_viz_daylight.desc"] = "نقاء 6500K محايد مع AgX وAO نظيف وظلال نهارية ناعمة لعرض المباني والنماذج.";
		d["bgs.preset.live_day_night.name"] = "دورة نهار وليل 24 ساعة";
		d["bgs.preset.live_day_night.desc"] = "دورة 24 ساعة حية كاملة للشمس والقمر والسماء والإضاءة المحيطة تبدأ من الفجر.";
		d["bgs.preset.true_realism_hdr.name"] = "ألوان واقعية حقيقية HDR";
		d["bgs.preset.true_realism_hdr.desc"] = "ألوان AgX محايدة وواقعية مع إشراق متوازن وتوهج فيزيائي وAO نظيف لأي خريطة.";
		d["bgs.preset.natural_eye.name"] = "رؤية العين البشرية";
		d["bgs.preset.natural_eye.desc"] = "توازن بصري طبيعي نقي بتكيّف تعريض هادئ وبدون أي تأثيرات مصطنعة.";
		d["bgs.preset.dslr_sony_raw.name"] = "كاميرا DSLR احترافية";
		d["bgs.preset.dslr_sony_raw.desc"] = "وضوح عدسة Full-Frame وتباين واقعي مع عزل تلقائي لطيف وتفاصيل حادة.";
		d["bgs.preset.bodycam_realism.name"] = "واقعية Bodycam";
		d["bgs.preset.bodycam_realism.desc"] = "محاكاة ألعاب Bodycam / Unrecord: عدسة Fisheye عريضة 108°، تعريض سريع، سطوع واقعي، حبيبات CMOS، وشاشة REC حية.";
		d["bgs.preset.vivid_nature.name"] = "ألوان طبيعية نابضة";
		d["bgs.preset.vivid_nature.desc"] = "ألوان نهارية نابضة تحسّن الطبيعة والسماء بـ Vibrance ذكي دون حرق السطوع.";
		d["bgs.preset.coastal_morning.name"] = "صباح ساحلي مشرق";
		d["bgs.preset.coastal_morning.desc"] = "شمس صباحية صافية (08:30) مع سماء مشرقة وهواء أفق خفيف بعيد المدى.";
		d["bgs.preset.twilight_blue_hour.name"] = "الساعة الزرقاء";
		d["bgs.preset.twilight_blue_hour.desc"] = "غسق الساعة الزرقاء (19:00) بإضاءة نيلية عميقة وتوهج جميل للمصابيح.";
		d["bgs.preset.matte_editorial.name"] = "سينمائي مطفي حديث";
		d["bgs.preset.matte_editorial.desc"] = "ظلال مطفية ناعمة بطابع سينمائي حديث وإضاءات دافئة مع هالة ضوئية خفيفة.";
		d["bgs.preset.warm_mediterranean.name"] = "شمس متوسطية دافئة";
		d["bgs.preset.warm_mediterranean.desc"] = "أجواء ظهيرة دافئة (15:30) بلمسة ذهبية طبيعية وظلال زرقاء واضحة.";
		d["bgs.effect.bodycam.title"] = "عدسة Bodycam BGS";
		return d;
	}

	/// <summary>
	/// Resolves #key phrases using the embedded EN/AR table synced from GraphicsStudio.lang (100% Breen-safe).
	/// </summary>
	public static string ResolvePhrase( string key, string fallback )
	{
		if ( string.IsNullOrWhiteSpace( key ) ) return fallback ?? "";
		string clean = key.StartsWith( "#" ) ? key.Substring( 1 ) : key;
		var cur = _current[0];
		bool arabic = cur != null && cur.IsArabicUi();
		string val;
		if ( arabic && _phrasesAr.TryGetValue( clean, out val ) && !string.IsNullOrEmpty( val ) )
			return val;
		if ( _phrasesEn.TryGetValue( clean, out val ) && !string.IsNullOrEmpty( val ) )
			return val;
		return fallback ?? clean;
	}

	public bool IsArabicUi()
	{
		if ( Config == null ) return false;
		if ( Config.UiLanguageOverride == "ar" ) return true;
		if ( Config.UiLanguageOverride == "en" ) return false;
		return false;
	}

	public string Localize( string key, string enFallback, string arFallback )
	{
		return IsArabicUi() ? arFallback : enFallback;
	}

	public void ToggleLanguage()
	{
		if ( IsArabicUi() ) Config.UiLanguageOverride = "en";
		else Config.UiLanguageOverride = "ar";
		BgsPresetStorage.SaveConfig( Config );
		Revision++;
	}

	public void MarkDirty()
	{
		_dirty = true;
		Revision++;
	}

	public List<BgsPresetEntry> GetAllPresets()
	{
		var list = new List<BgsPresetEntry>();
		if ( BuiltInPresets != null )
		{
			foreach ( var b in BuiltInPresets )
				list.Add( b );
		}

		if ( UserPresets != null )
		{
			foreach ( var u in UserPresets )
			{
				list.Add( new BgsPresetEntry
				{
					Id = u.Id,
					CustomTitle = u.Name,
					CustomDescription = string.IsNullOrWhiteSpace( u.Description ) ? "Custom saved preset" : u.Description,
					Icon = "bookmark",
					AccentHex = "#10b981",
					Category = BgsPresetCategory.Custom,
					IsBuiltIn = false,
					Profile = u.Profile
				} );
			}
		}

		return list;
	}

	public BgsPresetEntry FindPreset( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		foreach ( var e in GetAllPresets() )
		{
			if ( string.Equals( e.Id, id, StringComparison.OrdinalIgnoreCase ) )
				return e;
		}
		return null;
	}

	public void ApplyPreset( string id, bool smooth = true )
	{
		var entry = FindPreset( id );
		if ( entry == null ) return;

		PreviewOriginalMap = false;
		_hoverPreviewProfile = null;
		ActivePresetId = entry.Id;

		var target = entry.Profile.Clone();
		if ( entry.Id == "map_default" && Snapshot.Captured )
			Snapshot.SeedProfileDefaults( target );

		float dur = smooth ? Config.TransitionDuration.Clamp( 0f, 2f ) : 0f;
		if ( dur > 0.02f && ActiveProfile != null )
		{
			_blendFrom = (EffectiveProfile != null ? EffectiveProfile.Clone() : ActiveProfile.Clone());
			_blendTo = target.Clone();
			_blendElapsed = 0f;
			_blendDuration = dur;
			_isBlending = true;
		}
		else
		{
			_isBlending = false;
		}

		_atmosphere.ResetCycleTime();
		ActiveProfile = target;
		EffectiveProfile = _isBlending ? _blendFrom.Clone() : ActiveProfile.Clone();

		if ( entry.Id == "dev_inspector" )
			Config.ShowPerformanceHud = true;

		Config.LastPresetId = entry.Id;
		BgsPresetStorage.SaveConfig( Config );
		MarkDirty();
	}

	public void RestoreMapDefaults( bool smooth = false )
	{
		ApplyPreset( "map_default", smooth );
		Snapshot.RestoreAll();
		_atmosphere.ResetTracking();
		_lastAppliedConVarHash = 0;
		PreviewOriginalMap = false;
		SplitCompareEnabled = false;
		MarkDirty();
	}

	public void BeginHoverPreview( string id )
	{
		if ( string.Equals( id, ActivePresetId, StringComparison.OrdinalIgnoreCase ) )
		{
			_hoverPreviewProfile = null;
			return;
		}
		var entry = FindPreset( id );
		_hoverPreviewProfile = (entry != null && entry.Profile != null ? entry.Profile.Clone() : null);
		_dirty = true;
	}

	public void EndHoverPreview()
	{
		if ( _hoverPreviewProfile == null ) return;
		_hoverPreviewProfile = null;
		_dirty = true;
	}

	public bool SaveCurrentAsUserPreset( string name, string description, out string error )
	{
		error = null;
		name = (name != null ? name.Trim() : null);
		if ( string.IsNullOrWhiteSpace( name ) || name.Length > 48 )
		{
			error = IsArabicUi() ? "أدخل اسماً صالحاً (1 إلى 48 حرفاً)." : "Please enter a valid preset name (1-48 chars).";
			return false;
		}

		var existing = UserPresets.FirstOrDefault( x => string.Equals( x.Name, name, StringComparison.OrdinalIgnoreCase ) );
		var snap = ActiveProfile.Clone();
		snap.Name = name;

		if ( existing != null )
		{
			snap.PresetId = existing.Id;
			existing.Description = description ?? existing.Description;
			existing.Profile = snap;
			ActivePresetId = existing.Id;
		}
		else
		{
			var id = "user_" + Guid.NewGuid().ToString( "N" );
			snap.PresetId = id;
			UserPresets.Add( new BgsSavedPresetRecord
			{
				Id = id,
				Name = name,
				Description = description ?? "",
				Profile = snap
			} );
			ActivePresetId = id;
		}

		BgsPresetStorage.SaveUserPresets( UserPresets );
		MarkDirty();
		return true;
	}

	public void DeleteUserPreset( string id )
	{
		EndHoverPreview();
		int removed = UserPresets.RemoveAll( x => string.Equals( x.Id, id, StringComparison.OrdinalIgnoreCase ) );
		if ( removed > 0 )
		{
			Config.FavoritePresetIds.Remove( id );
			BgsPresetStorage.SaveUserPresets( UserPresets );
			BgsPresetStorage.SaveConfig( Config );
			if ( ActivePresetId == id )
				ActivePresetId = "custom";
			MarkDirty();
		}
	}

	public bool IsFavorite( string id ) => Config.FavoritePresetIds.Contains( id );

	public void ToggleFavorite( string id )
	{
		EndHoverPreview();
		if ( Config.FavoritePresetIds.Contains( id ) )
			Config.FavoritePresetIds.Remove( id );
		else
			Config.FavoritePresetIds.Add( id );
		BgsPresetStorage.SaveConfig( Config );
		Revision++;
	}

	public void ApplyImportedProfile( BgsGraphicsProfile imported )
	{
		if ( imported == null ) return;
		_isBlending = false;
		_hoverPreviewProfile = null;
		ActiveProfile = imported.Clone();
		EffectiveProfile = ActiveProfile.Clone();
		ActivePresetId = "imported";
		MarkDirty();
	}

	private void EnsureRig()
	{
		if ( _root.IsValid() ) return;
		if ( Scene == null || Scene.IsEditor ) return;

		_root = Scene.CreateObject();
		_root.Name = "Borealis Graphics Studio Rig";
		_root.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved | GameObjectFlags.Hidden;

		_volume = _root.AddComponent<PostProcessVolume>();
		_volume.SceneVolume = new Sandbox.Volumes.SceneVolume { Type = Sandbox.Volumes.SceneVolume.VolumeTypes.Infinite };
		_volume.Priority = int.MaxValue - 10; // Yields to PhotoModeSystem (int.MaxValue)
		_volume.BlendWeight = 1.0f;

		_tonemapping = _root.AddComponent<Tonemapping>( false );
		_bloom = _root.AddComponent<Bloom>( false );
		_colorAdjustments = _root.AddComponent<ColorAdjustments>( false );
		_colorGrading = _root.AddComponent<ColorGrading>( false );
		DofComponent = _root.AddComponent<DepthOfField>( false );
		_motionBlur = _root.AddComponent<MotionBlur>( false );
		_vignette = _root.AddComponent<Vignette>( false );
		_chromaticAberration = _root.AddComponent<ChromaticAberration>( false );
		_filmGrain = _root.AddComponent<FilmGrain>( false );
		_sharpen = _root.AddComponent<Sharpen>( false );
		_blur = _root.AddComponent<Blur>( false );
		_pixelate = _root.AddComponent<Pixelate>( false );
		_ambientOcclusion = _root.AddComponent<AmbientOcclusion>( false );
		_fog = _root.AddComponent<Fog>( false );

		_cinematicEffect = CreateScriptComp( _root, "BgsCinematicEffect", false ) as BgsCinematicEffect;
		_stylizedEffect = CreateScriptComp( _root, "BgsStylizedEffect", false ) as BgsStylizedEffect;
		_retroEffect = CreateScriptComp( _root, "BgsRetroEffect", false ) as BgsRetroEffect;
		_visionEffect = CreateScriptComp( _root, "BgsVisionEffect", false ) as BgsVisionEffect;
		_bodycamEffect = CreateScriptComp( _root, "BgsBodycamEffect", false ) as BgsBodycamEffect;

		_cameraOverride = CreateScriptComp( _root, "BgsCameraOverride", true ) as BgsCameraOverride;
		if ( _cameraOverride.IsValid() ) _cameraOverride.Studio = this;

		_menuBar = CreateScriptComp( _root, "BgsMenuBarComponent", true ) as BgsMenuBarComponent;
		if ( _menuBar.IsValid() ) _menuBar.Studio = this;

		EnsureHudOverlay();
	}

	private void EnsureHudOverlay()
	{
		if ( _hudOverlay.IsValid() ) return;
		ScreenPanel screen = null;
		foreach ( var sp in Scene.GetAllComponents<ScreenPanel>() )
		{
			if ( sp.IsValid() && sp.Enabled ) { screen = sp; break; }
		}
		if ( !screen.IsValid() ) return;

		foreach ( var pc in screen.GameObject.Components.GetAll<PanelComponent>( FindMode.EverythingInSelf ) )
		{
			var existing = pc as BgsPerformanceHudComponent;
			if ( existing != null )
			{
				existing.Studio = this;
				_hudOverlay = existing;
				return;
			}
		}

		var hud = CreateScriptComp( screen.GameObject, "BgsPerformanceHudComponent", true ) as BgsPerformanceHudComponent;
		if ( hud.IsValid() )
		{
			hud.Studio = this;
			_hudOverlay = hud;
		}
	}

	private void HandleHotkeys()
	{
		// F7 toggles the standalone floating Borealis Graphics Studio window anytime
		if ( Input.Keyboard.Pressed( "F7" ) )
		{
			FloatingWindowOpen = !FloatingWindowOpen;
			if ( !FloatingWindowOpen ) EndHoverPreview();
			MarkDirty();
		}

		// F8 toggles instant A/B comparison with original map visuals
		if ( Input.Keyboard.Pressed( "F8" ) )
		{
			PreviewOriginalMap = !PreviewOriginalMap;
			MarkDirty();
		}

		// Escape closes the floating window cleanly if open
		if ( FloatingWindowOpen && Input.Keyboard.Pressed( "ESCAPE" ) )
		{
			FloatingWindowOpen = false;
			EndHoverPreview();
			MarkDirty();
		}
	}

	private void OnStartUpdate()
	{
		if ( _isDuplicate || Scene == null || Scene.IsEditor ) return;
		if ( Scene == Game.ActiveScene ) SetCurrent( this );

		UpdateTelemetry();
		HandleHotkeys();

		if ( !Snapshot.Captured )
		{
			Snapshot.Capture( Scene );
			Snapshot.SeedProfileDefaults( ActiveProfile );
		}

		EnsureRig();

		if ( !_hasAutoApplied )
		{
			_hasAutoApplied = true;
			if ( Config.AutoApplyOnLoad && !string.IsNullOrEmpty( Config.LastPresetId ) && Config.LastPresetId != "map_default" )
				ApplyPreset( Config.LastPresetId, false );
		}

		// Smooth preset transition
		if ( _isBlending )
		{
			_blendElapsed += Time.Delta;
			float t = _blendDuration <= 0.001f ? 1f : (_blendElapsed / _blendDuration).Clamp( 0f, 1f );
			EffectiveProfile = BgsGraphicsProfile.Lerp( _blendFrom, _blendTo, t );
			_dirty = true;
			if ( t >= 1f )
			{
				_isBlending = false;
				EffectiveProfile = ActiveProfile.Clone();
			}
		}
		else if ( _hoverPreviewProfile != null )
		{
			EffectiveProfile = _hoverPreviewProfile;
		}
		else
		{
			EffectiveProfile = ActiveProfile;
		}

		// Apply everything live
		bool showOriginal = PreviewOriginalMap;
		if ( _volume.IsValid() )
			_volume.Enabled = !showOriginal;

		if ( showOriginal )
		{
			Snapshot.RestoreDirectionalLights();
			Snapshot.RestoreLocalLights();
			if ( _atmosphere != null ) _atmosphere.RestoreDynamicSky( Snapshot, Scene );
		Snapshot.RestoreAmbientAndSky();
			Snapshot.RestoreIndirectVolumes();
			Snapshot.RestoreEnvmapProbes();
			Snapshot.RestoreSceneBlooms();
			Snapshot.RestoreSceneAos();
			Snapshot.RestoreVolumetricFog();
			Snapshot.RestoreConVars();
			_sceneBloomForcedOff = false;
			_sceneAoForcedOff = false;
			_atmosphere.RestoreDynamicSky( Snapshot, Scene );
			_atmosphere.ResetTracking();
			_lastAppliedConVarHash = 0;
			ActivePassCount = 0;
			IsDayNightActive = false;
		}
		else
		{
			var p = EffectiveProfile;
			ApplyPostProcessComponents( p );
			if ( Time.Now >= _nextLightSyncTime ) { _nextLightSyncTime = Time.Now + 0.5f; Snapshot.SyncSceneLights( Scene, _root ); }
			float cycleDt = Time.Delta > 0.00001f ? Time.Delta : 0.016f;
			if ( cycleDt > 0.1f ) cycleDt = 0.1f;
			_atmosphere.Apply( p, Snapshot, Config.LockMapLighting, cycleDt, Scene );
			CurrentTimeOfDayHours = _atmosphere.CurrentTimeOfDayHours;
			IsDayNightActive = _atmosphere.IsDayNightActive;
			ApplyDynamicDayNightFog( p );

			int cvHash = ComputeConVarHash( p );
			if ( _dirty || cvHash != _lastAppliedConVarHash )
			{
				BgsBorealisConVars.ApplyProfile( p, Snapshot );
				_lastAppliedConVarHash = cvHash;
			}
		}

		_dirty = false;
	}

	private void OnFinishUpdate()
	{
		if ( _isDuplicate || Scene == null || Scene.IsEditor ) return;

		// Keep HUD attached if ScreenPanel spawned after first tick
		EnsureHudOverlay();
	}

	private void ApplyDynamicDayNightFog( BgsGraphicsProfile p )
	{
		if ( !_fog.IsValid() || p == null ) return;
		if ( p.OverrideFog ) return;
		if ( !_atmosphere.IsDayNightActive || !p.DayNightAffectSky || Config.LockMapLighting ) return;

		_fog.Enabled = true;
		_fog.FogEnabled = true;
		_fog.DistanceEnabled = true;
		_fog.HeightEnabled = false;
		_fog.StartDistance = 1750f;
		_fog.DistanceRange = new Vector2( 1750f, 15500f );
		_fog.MaximumOpacity = _atmosphere.CurrentFogOpacity;
		_fog.HeightColor = _atmosphere.CurrentFogColor;
		_fog.SkyAffect = 0.08f;
		_fog.SunLightingEnabled = false;
	}

	private void ApplyPostProcessComponents( BgsGraphicsProfile p )
	{
		if ( !_root.IsValid() ) return;
		int passes = 0;

		// 1. Tonemapping
		_tonemapping.Enabled = p.OverrideTonemapping;
		if ( p.OverrideTonemapping )
		{
			_tonemapping.Mode = p.TonemapMode;
			_tonemapping.ExposureMethod = p.ExposureMethod;
			_tonemapping.AutoExposureEnabled = p.AutoExposureEnabled;
			_tonemapping.MinimumExposure = p.AutoExposureEnabled ? MathF.Min( p.MinimumExposure, p.MaximumExposure ) : 1f;
			_tonemapping.MaximumExposure = p.AutoExposureEnabled ? MathF.Max( p.MinimumExposure, p.MaximumExposure ) : 1f;
			_tonemapping.ExposureCompensation = p.ExposureCompensation;
			_tonemapping.Rate = p.AutoExposureEnabled ? p.ExposureRate.Clamp( 1f, 10f ) : 1f;
			passes++;
		}

		// 2. Bloom (+ live GlobalBloom override on scene blooms)
		bool globalBloomOff = p.OverrideEngineQuality && !p.GlobalBloomEnabled;
		if ( globalBloomOff )
		{
			for ( int i = 0; i < Snapshot.SceneBlooms.Count; i++ )
			{
				var sb = Snapshot.SceneBlooms[i];
				if ( sb != null && sb.Target.IsValid() ) sb.Target.Enabled = false;
			}
			_sceneBloomForcedOff = true;
		}
		else if ( _sceneBloomForcedOff )
		{
			Snapshot.RestoreSceneBlooms();
			_sceneBloomForcedOff = false;
		}
		_bloom.Enabled = !globalBloomOff && p.OverrideBloom && p.BloomStrength > 0.001f;
		if ( _bloom.Enabled )
		{
			_bloom.Mode = p.BloomMode;
			_bloom.Strength = p.BloomStrength;
			_bloom.Threshold = p.BloomThreshold;
			_bloom.SoftKnee = p.BloomSoftKnee;
			_bloom.Scatter = p.BloomScatter;
			_bloom.Saturation = p.BloomSaturation;
			_bloom.Tint = p.BloomTint.ToColor();
			passes++;
		}

		// 3. Color Adjustments
		_colorAdjustments.Enabled = p.OverrideColorAdjustments && p.ColorBlend > 0.001f;
		if ( _colorAdjustments.Enabled )
		{
			_colorAdjustments.Blend = p.ColorBlend;
			_colorAdjustments.Saturation = p.Saturation;
			_colorAdjustments.HueRotate = p.HueRotate;
			_colorAdjustments.Brightness = p.Brightness;
			_colorAdjustments.Contrast = p.Contrast > 1.0f ? (1.0f + (p.Contrast - 1.0f) * 0.40f) : p.Contrast;
			passes++;
		}

		// 4. Color Grading
		_colorGrading.Enabled = p.OverrideColorGrading && p.GradingMethod != ColorGrading.GradingType.None && p.GradingBlendFactor > 0.001f;
		if ( _colorGrading.Enabled )
		{
			_colorGrading.GradingMethod = p.GradingMethod;
			_colorGrading.ColorTempK = p.ColorTempK;
			_colorGrading.BlendFactor = p.GradingBlendFactor;
			passes++;
		}

		// 5. Depth of Field
		DofComponent.Enabled = p.OverrideDepthOfField && p.DofBlurSize > 0.05f;
		if ( DofComponent.Enabled )
		{
			DofComponent.BlurSize = p.DofBlurSize;
			if ( !p.DofAutoFocus )
				DofComponent.FocalDistance = p.DofFocalDistance;
			DofComponent.FocusRange = p.DofFocusRange;
			DofComponent.FrontBlur = p.DofFrontBlur;
			DofComponent.BackBlur = p.DofBackBlur;
			DofComponent.BladeCount = p.DofBladeCount.Clamp( 3, 16 );
			DofComponent.BladeRoundness = p.DofBladeRoundness.Clamp( 0f, 1f );
			DofComponent.BladeRotation = p.DofBladeRotation;
			DofComponent.AnamorphicRatio = p.DofAnamorphicRatio.Clamp( 0.5f, 1.5f );
			passes++;
		}

		// 6. Motion Blur
		_motionBlur.Enabled = p.OverrideMotionBlur && p.MotionBlurScale > 0.001f;
		if ( _motionBlur.Enabled )
		{
			_motionBlur.Scale = p.MotionBlurScale;
			passes++;
		}

		// 7. Vignette
		_vignette.Enabled = p.OverrideVignette && p.VignetteIntensity > 0.001f;
		if ( _vignette.Enabled )
		{
			_vignette.Color = p.VignetteColor.ToColor();
			_vignette.Intensity = p.VignetteIntensity;
			_vignette.Smoothness = p.VignetteSmoothness;
			_vignette.Roundness = p.VignetteRoundness;
			passes++;
		}

		// 8. Chromatic Aberration
		_chromaticAberration.Enabled = p.OverrideChromaticAberration && p.ChromaticScale > 0.001f;
		if ( _chromaticAberration.Enabled )
		{
			_chromaticAberration.Scale = p.ChromaticScale;
			_chromaticAberration.Offset = p.ChromaticOffset.ToVector3();
			passes++;
		}

		// 9. Film Grain
		_filmGrain.Enabled = p.OverrideFilmGrain && p.FilmGrainIntensity > 0.001f;
		if ( _filmGrain.Enabled )
		{
			_filmGrain.Intensity = p.FilmGrainIntensity;
			_filmGrain.Response = p.FilmGrainResponse;
			passes++;
		}

		// 10. Sharpen
		_sharpen.Enabled = p.OverrideSharpen && p.SharpenScale > 0.001f;
		if ( _sharpen.Enabled )
		{
			_sharpen.Scale = p.SharpenScale;
			_sharpen.TexelSize = p.SharpenTexelSize;
			passes++;
		}

		// 11. Blur
		_blur.Enabled = p.OverrideBlur && p.BlurSize > 0.001f;
		if ( _blur.Enabled )
		{
			_blur.Size = p.BlurSize;
			passes++;
		}

		// 12. Pixelate
		_pixelate.Enabled = p.OverridePixelate && p.PixelateScale > 0.001f;
		if ( _pixelate.Enabled )
		{
			_pixelate.Scale = p.PixelateScale;
			passes++;
		}

		// 13. Ambient Occlusion (SSAO — manual toggle always wins over engine preset)
		bool aoManualOn = p.OverrideAmbientOcclusion && p.AoIntensity > 0.001f;
		bool aoSuppressMap = (p.OverrideAmbientOcclusion && p.AoIntensity <= 0.001f)
			|| (!p.OverrideAmbientOcclusion && p.OverrideEngineQuality && p.AoQuality <= 0);
		if ( aoSuppressMap )
		{
			for ( int i = 0; i < Snapshot.SceneAos.Count; i++ )
			{
				var sa = Snapshot.SceneAos[i];
				if ( sa != null && sa.Target.IsValid() ) sa.Target.Enabled = false;
			}
			_sceneAoForcedOff = true;
		}
		else if ( _sceneAoForcedOff )
		{
			Snapshot.RestoreSceneAos();
			_sceneAoForcedOff = false;
		}

		_ambientOcclusion.Enabled = aoManualOn;
		if ( _ambientOcclusion.Enabled )
		{
			_ambientOcclusion.Intensity = p.AoIntensity.Clamp( 0.01f, 2.0f );
			_ambientOcclusion.Radius = p.AoRadius.Clamp( 1, 512 );
			_ambientOcclusion.FalloffRange = p.AoFalloffRange.Clamp( 0.01f, 1f );
			_ambientOcclusion.ThinCompensation = p.AoThinCompensation.Clamp( 0f, 5f );
			passes++;
		}
		// 14. Unified Modern Fog
		_fog.Enabled = p.OverrideFog;
		if ( _fog.Enabled )
		{
			_fog.FogEnabled = p.FogEnabled;
			_fog.DistanceEnabled = p.FogDistanceEnabled;
			_fog.Mode = p.FogDistanceMode;
			_fog.StartDistance = p.FogStartDistance;
			_fog.DistanceRange = new Vector2( p.FogStartDistance, p.FogEndDistance );
			_fog.AttenuationDistance = p.FogAttenuationDistance;
			_fog.FalloffExponent = p.FogFalloffExponent;
			_fog.MaximumOpacity = p.FogMaximumOpacity;
			_fog.HeightEnabled = p.FogHeightEnabled;
			_fog.HeightOffset = p.FogHeightOffset;
			_fog.HeightGradientLength = p.FogHeightGradientLength;
			_fog.HeightExponent = p.FogHeightExponent;
			_fog.HeightColor = p.FogHeightColor.ToColor();
			_fog.ColorSource = p.FogColorSource;
			_fog.Color = p.FogColor.ToColor();
			_fog.SkyBlur = p.FogSkyBlur;
			_fog.SunLightingEnabled = p.FogSunLightingEnabled;
			_fog.SunIntensity = p.FogSunIntensity;
			_fog.SunLobeWidth = p.FogSunLobeWidth;
			_fog.SunSaturation = p.FogSunSaturation;
			_fog.SkyAffect = p.FogSkyAffect;
			if ( !_fogSunFadeBlocked )
			{
				try
				{
					_fog.SunStartDistance = MathF.Max( p.FogStartDistance, 450f );
					_fog.SunFadeDistance = 2400f;
				}
				catch ( Exception )
				{
					_fogSunFadeBlocked = true;
				}
			}
			if ( p.FogEnabled ) passes++;
		}

		// 15-18. Custom Slang Post-Process Shaders
		if ( _cinematicEffect.IsValid() )
		{
			_cinematicEffect.Enabled = p.CinematicShaderEnabled && p.CinematicStrength > 0.001f;
			if ( _cinematicEffect.Enabled )
			{
				_cinematicEffect.Strength = p.CinematicStrength;
				_cinematicEffect.Lift = p.LiftColor.ToColor();
				_cinematicEffect.Gamma = p.GammaColor.ToColor();
				_cinematicEffect.Gain = p.GainColor.ToColor();
				_cinematicEffect.Vibrance = p.Vibrance;
				_cinematicEffect.Halation = p.Halation;
				_cinematicEffect.Letterbox = p.LetterboxMode;
				passes++;
			}
		}

		if ( _stylizedEffect.IsValid() )
		{
			_stylizedEffect.Enabled = p.StylizedShaderEnabled && p.StylizedStrength > 0.001f;
			if ( _stylizedEffect.Enabled )
			{
				_stylizedEffect.Strength = p.StylizedStrength;
				_stylizedEffect.OutlineStrength = p.OutlineStrength;
				_stylizedEffect.OutlineThickness = p.OutlineThickness;
				_stylizedEffect.DepthSensitivity = p.OutlineDepthSensitivity;
				_stylizedEffect.OutlineColor = p.OutlineColor.ToColor();
				_stylizedEffect.QuantizeSteps = p.ColorQuantizeSteps;
				passes++;
			}
		}

		if ( _retroEffect.IsValid() )
		{
			_retroEffect.Enabled = p.RetroShaderEnabled && p.RetroStrength > 0.001f;
			if ( _retroEffect.Enabled )
			{
				_retroEffect.Strength = p.RetroStrength;
				_retroEffect.Curvature = p.CrtCurvature;
				_retroEffect.Scanlines = p.CrtScanlines;
				_retroEffect.PhosphorMask = p.CrtPhosphorMask;
				_retroEffect.DitherStrength = p.DitherStrength;
				_retroEffect.BitDepth = p.ColorBitDepth;
				_retroEffect.VhsJitter = p.VhsJitter;
				passes++;
			}
		}

		if ( _visionEffect.IsValid() )
		{
			_visionEffect.Enabled = p.VisionShaderEnabled && p.VisionStrength > 0.001f && p.VisionMode != BgsVisionMode.Off;
			if ( _visionEffect.Enabled )
			{
				_visionEffect.Strength = p.VisionStrength;
				_visionEffect.Mode = p.VisionMode;
				_visionEffect.Gain = p.VisionGain;
				_visionEffect.NoiseAmount = p.VisionNoise;
				passes++;
			}
		}

		if ( _bodycamEffect.IsValid() )
		{
			_bodycamEffect.Enabled = p.BodycamShaderEnabled && p.BodycamStrength > 0.001f;
			if ( _bodycamEffect.Enabled )
			{
				_bodycamEffect.Strength = p.BodycamStrength;
				_bodycamEffect.Fisheye = p.BodycamFisheye;
				_bodycamEffect.EdgeCA = p.BodycamEdgeCA;
				_bodycamEffect.SensorNoise = p.BodycamSensorNoise;
				_bodycamEffect.HighlightClip = p.BodycamHighlightClip;
				_bodycamEffect.LensVignette = p.BodycamLensVignette;
				passes++;
			}
		}

		ActivePassCount = passes;
	}

	private void UpdateTelemetry()
	{
		float dt = MathF.Max( RealTime.Delta, 0.0001f );
		CurrentFrameMs = dt * 1000f;
		CurrentFps = 1f / dt;

		_frameHistory[_frameHistoryIdx] = dt;
		_frameHistoryIdx = (_frameHistoryIdx + 1) % _frameHistory.Length;
		if ( _frameHistoryCount < _frameHistory.Length ) _frameHistoryCount++;

		float sum = 0f;
		for ( int i = 0; i < _frameHistoryCount; i++ )
			sum += _frameHistory[i];

		AvgFps = sum > 0.0001f ? _frameHistoryCount / sum : CurrentFps;
	}

	private static int ComputeConVarHash( BgsGraphicsProfile p )
	{
		var h = new HashCode();
		h.Add( p.OverrideEngineQuality );
		if ( !p.OverrideEngineQuality ) return h.ToHashCode();

		h.Add( p.ShadowQualityLevel );
		h.Add( p.ShadowMaxResolution );
		h.Add( p.CsmMaxCascades );
		h.Add( p.CsmMaxResolution );
		h.Add( p.CsmDistance );
		h.Add( p.CsmEnabled );
		h.Add( p.LocalShadowsEnabled );
		h.Add( p.ContactShadowsEnabled );
		h.Add( p.FoliageShadowsEnabled );
		h.Add( p.MaxShadowLights );
		h.Add( p.LodScale );
		h.Add( p.SizeCullPercent );
		h.Add( p.RefractionBlur );
		h.Add( p.SimpleEnvMaps );
		h.Add( p.AoQuality );
		h.Add( p.AoResolutionDivisor );
		h.Add( p.AoDenoisePasses );
		h.Add( p.SsrQuality );
		h.Add( p.DofQuality );
		h.Add( p.MotionBlurQuality );
		h.Add( p.GlobalBloomEnabled );
		return h.ToHashCode();
	}

	public override void Dispose()
	{
		if ( _isDuplicate ) { base.Dispose(); return; }
		_splitCompare.Detach();
		if ( Snapshot.Captured )
			Snapshot.RestoreAll();
		if ( _root.IsValid() )
			_root.Destroy();
		if ( _current[0] == this )
			SetCurrent( null );
		base.Dispose();
	}
}

// Startup hook: log clear instructions and immediately attach if a scene is already running
Log.Info( "[BGS] Borealis Graphics Studio loaded! Open via: F7 key | Q/C Menu -> Graphics tab | C-Menu Top Bar -> Graphics." );
if ( Game.ActiveScene != null && Game.ActiveScene.IsValid() && !Game.ActiveScene.IsEditor )
{
	BgsGraphicsStudioSystem.EnsureForScene( Game.ActiveScene );
}
