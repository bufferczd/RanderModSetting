using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Sandbox.Rendering;
using Sandbox.UI;

/// <summary>
/// Top-level tab in Sandbox's right-side ToolsMenu (alongside Tools, Effects, and Utilities).
/// Supports pinning the panel open while walking around and inspecting visuals live.
/// </summary>
[Icon( "auto_awesome" ), Title( "#bgs.tab.title" ), Order( -25 )]
public sealed class BgsGraphicsStudioTab : Panel, IUtilityTab
{
	private bool _mounted;

	public BgsGraphicsStudioTab()
	{
		AddClass( "tab" );
		AddClass( "bgs-tab-host" );
		StyleSheet.Load( "/ui/graphics_studio.scss" );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _mounted ) return;
		_mounted = true;
		try
		{
			var ui = new BgsGraphicsStudioPanel();
			ui.Parent = this;
		}
		catch ( Exception ex )
		{
			Log.Warning( $"[BGS] Failed to mount studio tab UI: {ex.Message}" );
		}
	}
}

/// <summary>
/// Also registers inside Sandbox's Utilities tab so the studio remains instantly accessible
/// even after hotloading or mounting the addon mid-session.
/// </summary>
[Icon( "auto_awesome" ), Title( "#bgs.utility.title" ), Group( "#bgs.utility.group" ), Order( 1 )]
public sealed class BgsGraphicsStudioUtilityPage : UtilityPage
{
	private bool _mounted;

	public BgsGraphicsStudioUtilityPage()
	{
		AddClass( "page" );
		AddClass( "bgs-tab-host" );
		StyleSheet.Load( "/ui/graphics_studio.scss" );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _mounted ) return;
		_mounted = true;
		try
		{
			var ui = new BgsGraphicsStudioPanel();
			ui.Parent = this;
		}
		catch ( Exception ex )
		{
			Log.Warning( $"[BGS] Failed to mount utility page UI: {ex.Message}" );
		}
	}
}

public enum BgsUiSection
{
	Presets,
	TonemapColor,
	BloomLens,
	LightingSky,
	AtmosphereFog,
	ShadowsQuality,
	CustomShaders,
	CameraDebug,
	UserPresetsEngine
}

/// <summary>
/// Main Borealis Graphics Studio control panel built cleanly with Sandbox.UI.Panel + UISheet + SCSS.
/// </summary>
public sealed class BgsGraphicsStudioPanel : Panel
{
	private BgsUiSection _section = BgsUiSection.Presets;
	private string _categoryFilter = "all";
	private string _searchQuery = "";
	private int _lastRevision = -1;
	private bool _built;
	private bool _lastBuiltArabic;
	private int _randSeed = 1337;
	private int _sortMode = 0; // 0=Curated, 1=A-Z, 2=Favorites, 3=Fastest

	private Panel _navRail;
	private Panel _quickBar;
	private Panel _contentHost;
	private Panel _cardsHost;
	private TextEntry _searchEntry;
	private Label _activeBadge;
	private Button _lockLightBtn;
	private Button _abBtn;
	private Button _hudBtn;
	private Button _langBtn;
	private Panel _splitBar;
	private Label _splitPctLabel;

	private TextEntry _presetNameEntry;
	private TextEntry _presetDescEntry;
	private TextEntry _shareCodeEntry;
	private TextEntry _engineCfgEntry;
	private Label _statusLabel;

	private BgsTonemapColorSheet _tonemapSheet;
	private BgsBloomLensSheet _bloomSheet;
	private BgsLightingSkySheet _lightingSheet;
	private BgsAtmosphereFogSheet _fogSheet;
	private BgsShadowsQualitySheet _qualitySheet;
	private BgsCustomShadersSheet _shadersSheet;
	private BgsCameraDebugSheet _cameraSheet;

	public Action OnRequestClose { get; set; }

	public BgsGraphicsStudioPanel()
	{
		AddClass( "bgs-root" );
		StyleSheet.Load( "/ui/graphics_studio.scss" );
	}

	private BgsGraphicsStudioSystem GetStudio() => BgsGraphicsStudioSystem.GetCurrent();

	private string T( string en, string ar )
	{
		var s = GetStudio();
		return s != null && s.IsArabicUi() ? ar : en;
	}

	private string PresetTitle( BgsPresetEntry e )
	{
		if ( !e.IsBuiltIn ) return e.CustomTitle ?? e.Id;
		var s = GetStudio();
		if ( s != null && s.Config.UiLanguageOverride == "en" )
			return (e.Profile != null ? e.Profile.Name : null) ?? e.Id;
		return BgsGraphicsStudioSystem.ResolvePhrase( e.TitleKey, (e.Profile != null ? e.Profile.Name : null) ?? e.Id );
	}

	private string PresetDesc( BgsPresetEntry e )
	{
		if ( !e.IsBuiltIn ) return e.CustomDescription ?? "";
		return BgsGraphicsStudioSystem.ResolvePhrase( e.DescriptionKey, "" );
	}

	public override void Tick()
	{
		base.Tick();

		var studio = GetStudio();
		if ( studio == null ) return;

		bool isAr = studio.IsArabicUi();
		SetClass( "rtl", isAr );
		if ( _built && _lastBuiltArabic != isAr ) _built = false;

		if ( !_built )
		{
			_built = true;
			_lastRevision = studio.Revision;
			try
			{
				BuildChrome();
				RebuildSection();
			}
			catch ( Exception ex )
			{
				Log.Warning( $"[BGS] UI initial build failed: {ex}" );
			}
		}
		else if ( _lastRevision != studio.Revision )
		{
			_lastRevision = studio.Revision;
			RebuildNav();
			RebuildSection();
		}
		else if ( SyncActiveSheetToStudio( studio ) )
		{
			studio.MarkDirty();
			_lastRevision = studio.Revision;
		}

		// Live keystroke search filter without relying on custom event names
		if ( _section == BgsUiSection.Presets && _searchEntry.IsValid() && _cardsHost.IsValid() )
		{
			string currentSearch = _searchEntry.Text ?? "";
			if ( currentSearch != _searchQuery )
			{
				_searchQuery = currentSearch;
				PopulatePresetCards( _cardsHost );
			}
		}

		UpdateQuickBarState();
	}

	private bool SyncActiveSheetToStudio( BgsGraphicsStudioSystem studio )
	{
		var p = (studio != null ? studio.ActiveProfile : null);
		if ( p == null ) return false;

		switch ( _section )
		{
			case BgsUiSection.TonemapColor:
				return _tonemapSheet != null && _tonemapSheet.SyncTo( p );
			case BgsUiSection.BloomLens:
				return _bloomSheet != null && _bloomSheet.SyncTo( p );
			case BgsUiSection.LightingSky:
				return _lightingSheet != null && _lightingSheet.SyncTo( p );
			case BgsUiSection.AtmosphereFog:
				return _fogSheet != null && _fogSheet.SyncTo( p );
			case BgsUiSection.ShadowsQuality:
				return _qualitySheet != null && _qualitySheet.SyncTo( p );
			case BgsUiSection.CustomShaders:
				return _shadersSheet != null && _shadersSheet.SyncTo( p );
			case BgsUiSection.CameraDebug:
				return _cameraSheet != null && _cameraSheet.SyncTo( p, studio.Config );
			default:
				return false;
		}
	}

	private void BuildChrome()
	{
		DeleteChildren( true );
		var stInit = GetStudio();
		_lastBuiltArabic = stInit != null && stInit.IsArabicUi();

		// Header + Quick Bar
		var header = AddChild<Panel>( "bgs-header" );
		var titleRow = header.AddChild<Panel>( "bgs-title-row" );

		var icon = titleRow.AddChild<IconPanel>();
		icon.AddClass( "bgs-logo-icon" );
		icon.Text = "auto_awesome";

		var titleBox = titleRow.AddChild<Panel>( "bgs-title-box" );
		var titleLbl = titleBox.AddChild<Label>();
		titleLbl.AddClass( "bgs-title" );
		titleLbl.Text = T( "Borealis Graphics Studio", "استوديو رسومات بورياليس" );

		_activeBadge = titleBox.AddChild<Label>();
		_activeBadge.AddClass( "bgs-active-badge" );

		_langBtn = titleRow.AddChild( new Button( T( "عربي", "EN" ), "translate", () =>
		{
			{ var _bgsTmp = GetStudio(); if ( _bgsTmp != null ) _bgsTmp.ToggleLanguage(); }
			_built = false;
		} ) );
		_langBtn.AddClass( "bgs-mini-btn" );

		if ( OnRequestClose != null )
		{
			var closeBtn = titleRow.AddChild( new Button( null, "close", () => { if ( OnRequestClose != null ) OnRequestClose.Invoke(); } ) );
			closeBtn.AddClass( "bgs-mini-btn" );
			closeBtn.AddClass( "close" );
		}

		_quickBar = header.AddChild<Panel>( "bgs-quick-bar" );

		var resetBtn = _quickBar.AddChild( new Button( T( "Reset Map", "افتراضي الخريطة" ), "restart_alt", () =>
		{
			{ var _bgsTmp = GetStudio(); if ( _bgsTmp != null ) _bgsTmp.RestoreMapDefaults( true ); }
		} ) );
		resetBtn.AddClass( "bgs-qbtn" );
		resetBtn.AddClass( "danger" );

		_lockLightBtn = _quickBar.AddChild( new Button( T( "Lock Light", "قفل الإضاءة" ), "lock", () =>
		{
			var s = GetStudio();
			if ( s == null ) return;
			s.Config.LockMapLighting = !s.Config.LockMapLighting;
			BgsPresetStorage.SaveConfig( s.Config );
			s.MarkDirty();
		} ) );
		_lockLightBtn.AddClass( "bgs-qbtn" );

		_abBtn = _quickBar.AddChild( new Button( T( "A/B Orig", "أصل/معدّل" ), "visibility", () =>
		{
			var s = GetStudio();
			if ( s == null ) return;
			s.PreviewOriginalMap = !s.PreviewOriginalMap;
			s.MarkDirty();
		} ) );
		_abBtn.AddClass( "bgs-qbtn" );

		_hudBtn = _quickBar.AddChild( new Button( T( "FPS", "الأداء" ), "speed", () =>
		{
			var s = GetStudio();
			if ( s == null ) return;
			s.Config.ShowPerformanceHud = !s.Config.ShowPerformanceHud;
			BgsPresetStorage.SaveConfig( s.Config );
			s.MarkDirty();
		} ) );
		_hudBtn.AddClass( "bgs-qbtn" );

		// Split-compare scrub bar (shown only while SplitCompareEnabled is true)
		_splitBar = header.AddChild<Panel>( "bgs-split-bar" );
		var splitLbl = _splitBar.AddChild<Label>();
		splitLbl.AddClass( "bgs-split-label" );
		splitLbl.Text = T( "Before / After Divider", "موضع خط المقارنة (قبل / بعد)" );

		var splitControls = _splitBar.AddChild<Panel>( "bgs-split-controls" );
		AddSplitStepButton( splitControls, "25%", 0.25f );
		AddSplitStepButton( splitControls, "50%", 0.50f );
		AddSplitStepButton( splitControls, "75%", 0.75f );
		AddSplitStepButton( splitControls, "-5%", -1f );
		AddSplitStepButton( splitControls, "+5%", -2f );

		_splitPctLabel = splitControls.AddChild<Label>();
		_splitPctLabel.AddClass( "bgs-split-pct" );

		// Main body: Section navigation pills + scrollable content pane
		var body = AddChild<Panel>( "bgs-body" );
		_navRail = body.AddChild<Panel>( "bgs-nav" );
		_contentHost = body.AddChild<Panel>( "bgs-content" );

		RebuildNav();
	}

	private void AddSplitStepButton( Panel parent, string text, float target )
	{
		var btn = parent.AddChild( new Button( text, null, () =>
		{
			var s = GetStudio();
			if ( s == null ) return;
			if ( target == -1f ) s.SplitPosition = (s.SplitPosition - 0.05f).Clamp( 0.05f, 0.95f );
			else if ( target == -2f ) s.SplitPosition = (s.SplitPosition + 0.05f).Clamp( 0.05f, 0.95f );
			else s.SplitPosition = target;
		} ) );
		btn.AddClass( "bgs-split-btn" );
	}

	private void UpdateQuickBarState()
	{
		var s = GetStudio();
		if ( s == null ) return;

		var activeEntry = s.FindPreset( s.ActivePresetId );
		string activeName = activeEntry != null ? PresetTitle( activeEntry ) : s.ActiveProfile.Name;
		if ( s.PreviewOriginalMap )
			activeName = T( "Previewing Map Original", "معاينة أصل الخريطة" );

		if ( _activeBadge.IsValid() )
		{
			string clockPart = "";
			if ( s.IsDayNightActive && !s.PreviewOriginalMap )
			{
				int totalMin = ((int)MathF.Floor( s.CurrentTimeOfDayHours * 60f )) % 1440;
				if ( totalMin < 0 ) totalMin += 1440;
				int hh = totalMin / 60;
				int mm = totalMin % 60;
				clockPart = $"  •  {hh:00}:{mm:00}";
			}
			_activeBadge.Text = $"{activeName}{clockPart}  •  {s.AvgFps:0} FPS ({s.CurrentFrameMs:0.0} ms)";
		}

		if ( _lockLightBtn != null ) _lockLightBtn.SetClass( "active", s.Config.LockMapLighting );
		if ( _abBtn != null ) _abBtn.SetClass( "active", s.PreviewOriginalMap );
		if ( _hudBtn != null ) _hudBtn.SetClass( "active", s.Config.ShowPerformanceHud );
		if ( _splitBar != null ) _splitBar.SetClass( "hidden", true );

		if ( _splitPctLabel.IsValid() )
			_splitPctLabel.Text = $"{(int)MathF.Round( s.SplitPosition * 100f )}%";
	}

	private void RebuildNav()
	{
		if ( !_navRail.IsValid() ) return;
		_navRail.DeleteChildren( true );

		AddNavButton( BgsUiSection.Presets, "style", T( "Presets", "الأوضاع" ) );
		AddNavButton( BgsUiSection.TonemapColor, "palette", T( "Tonemap", "الألوان" ) );
		AddNavButton( BgsUiSection.BloomLens, "camera", T( "Lens", "العدسة" ) );
		AddNavButton( BgsUiSection.LightingSky, "wb_sunny", T( "Light", "الإضاءة" ) );
		AddNavButton( BgsUiSection.AtmosphereFog, "foggy", T( "Fog", "الضباب" ) );
		AddNavButton( BgsUiSection.ShadowsQuality, "high_quality", T( "Quality", "الجودة" ) );
		AddNavButton( BgsUiSection.CustomShaders, "auto_fix_high", T( "Shaders", "شيدرات" ) );
		AddNavButton( BgsUiSection.CameraDebug, "videocam", T( "Camera", "الكاميرا" ) );
		AddNavButton( BgsUiSection.UserPresetsEngine, "save", T( "Saved", "الحفظ" ) );
	}

	private void AddNavButton( BgsUiSection sec, string icon, string label )
	{
		var btn = _navRail.AddChild( new Button( label, icon, () =>
		{
			var st = GetStudio();
			if ( st != null ) st.EndHoverPreview();
			_section = sec;
			RebuildNav();
			RebuildSection();
		} ) );
		btn.AddClass( "bgs-nav-btn" );
		btn.SetClass( "selected", _section == sec );
	}

	private void RebuildSection()
	{
		var studio = GetStudio();
		if ( !_contentHost.IsValid() || studio == null ) return;
		_contentHost.DeleteChildren( true );

		switch ( _section )
		{
			case BgsUiSection.Presets:
				BuildPresetsGallery( _contentHost );
				break;
			case BgsUiSection.TonemapColor:
				_tonemapSheet = new BgsTonemapColorSheet();
				_tonemapSheet.LoadFrom( studio.ActiveProfile );
				BuildSheetSection( _contentHost, _tonemapSheet, T( "Tonemapping, Exposure & Color Grading", "التون مابنج، التعريض، وتصحيح الألوان" ) );
				break;
			case BgsUiSection.BloomLens:
				_bloomSheet = new BgsBloomLensSheet();
				_bloomSheet.LoadFrom( studio.ActiveProfile );
				BuildSheetSection( _contentHost, _bloomSheet, T( "Bloom, Bokeh DoF, Motion & Film Detail", "التوهج، عزل العدسة، الحركة، وتفاصيل الصورة" ) );
				break;
			case BgsUiSection.LightingSky:
				_lightingSheet = new BgsLightingSkySheet();
				_lightingSheet.LoadFrom( studio.ActiveProfile );
				if ( studio.Config.LockMapLighting )
				{
					var unlockBtn = _contentHost.AddChild( new Button(
						T( "Map Lighting is LOCKED — Click to Unlock Sun & 24h Cycle", "إضاءة الخريطة مقفولة — اضغط هنا لفك قفل الشمس ودورة 24 ساعة" ),
						"lock_open",
						() =>
						{
							studio.Config.LockMapLighting = false;
							studio.MarkDirty();
							RebuildSection();
						} ) );
					unlockBtn.AddClass( "bgs-warn-banner" );
				}
				var todBar = _contentHost.AddChild<Panel>( "bgs-preset-options" );
				todBar.AddClass( "bgs-tod-bar" );
				AddTodQuickButton( todBar, studio, T( "Dawn 06:30", "فجر 06:30" ), 6.5f );
				AddTodQuickButton( todBar, studio, T( "Noon 12:30", "ظهر 12:30" ), 12.5f );
				AddTodQuickButton( todBar, studio, T( "Sunset 17:30", "غروب 17:30" ), 17.5f );
				AddTodQuickButton( todBar, studio, T( "Night 23:00", "ليل 23:00" ), 23.0f );
				bool cyclePlaying = studio.ActiveProfile.DayNightMode && studio.ActiveProfile.SunCycleEnabled;
				var playCycleBtn = todBar.AddChild( new Button(
					cyclePlaying ? T( "Pause Cycle", "إيقاف الدورة" ) : T( "Play 24h Cycle", "تشغيل دورة 24h" ),
					cyclePlaying ? "pause" : "play_arrow",
					() =>
					{
						studio.Config.LockMapLighting = false;
						bool nowPlaying = !(studio.ActiveProfile.DayNightMode && studio.ActiveProfile.SunCycleEnabled);
						studio.ActiveProfile.DayNightMode = true;
						studio.ActiveProfile.SunCycleEnabled = nowPlaying;
						if ( studio.ActiveProfile.SunCycleSpeed < 0.5f ) studio.ActiveProfile.SunCycleSpeed = 6.0f;
						studio.ActiveProfile.DayNightAffectSky = true;
						studio.ActiveProfile.DayNightMoonlight = true;
						_lightingSheet.LoadFrom( studio.ActiveProfile );
						studio.MarkDirty();
						RebuildSection();
					} ) );
				playCycleBtn.AddClass( "bgs-toggle-pill" );
				if ( cyclePlaying ) playCycleBtn.AddClass( "active" );
				BuildSheetSection( _contentHost, _lightingSheet, T( "Sun, Time of Day, Skybox, DDGI & Probes", "الشمس، الوقت، السماء، و DDGI" ) + $"  [Sun:{studio.Snapshot.DirectionalLights.Count} • DDGI:{studio.Snapshot.IndirectVolumes.Count} • Probes:{studio.Snapshot.EnvmapProbes.Count}]" );
				break;
			case BgsUiSection.AtmosphereFog:
				_fogSheet = new BgsAtmosphereFogSheet();
				_fogSheet.LoadFrom( studio.ActiveProfile );
				BuildSheetSection( _contentHost, _fogSheet, T( "Unified Fog, Sun Scattering & Volumetric Fog", "الضباب الموحد، تشتيت الشمس، والضباب الحجمي" ) + $"  [VolFog:{studio.Snapshot.VolumetricFogs.Count}]" );
				break;
			case BgsUiSection.ShadowsQuality:
				_qualitySheet = new BgsShadowsQualitySheet();
				_qualitySheet.LoadFrom( studio.ActiveProfile );
				BuildSheetSection( _contentHost, _qualitySheet, T( "Shadows, Ambient Occlusion & Live Quality", "الظلال، الإطباق المحيطي (AO)، والجودة الحية" ) + $"  [Sun:{studio.Snapshot.DirectionalLights.Count} • Local:{studio.Snapshot.LocalLights.Count} • Probes:{studio.Snapshot.EnvmapProbes.Count}]" );
				break;
			case BgsUiSection.CustomShaders:
				_shadersSheet = new BgsCustomShadersSheet();
				_shadersSheet.LoadFrom( studio.ActiveProfile );
				BuildSheetSection( _contentHost, _shadersSheet, T( "Custom Slang Post-Process Shaders", "شيدرات Slang المخصصة" ) );
				break;
			case BgsUiSection.CameraDebug:
				_cameraSheet = new BgsCameraDebugSheet();
				_cameraSheet.LoadFrom( studio.ActiveProfile, studio.Config );
				BuildSheetSection( _contentHost, _cameraSheet, T( "Camera Pipeline & Borealis Debug Inspector", "إعدادات الكاميرا وفحص محرك Borealis" ) );
				break;
			case BgsUiSection.UserPresetsEngine:
				BuildUserPresetsAndEngineGuide( _contentHost );
				break;
		}
	}

	private void BuildSheetSection( Panel host, object sheetTarget, string heading )
	{
		var hdr = host.AddChild<Panel>( "bgs-sec-header" );
		var lbl = hdr.AddChild<Label>();
		lbl.AddClass( "bgs-sec-title" );
		lbl.Text = heading;

		var sheetWrap = host.AddChild<Panel>( "bgs-sheet-host" );
		var sheet = new UISheet();
		sheet.Parent = sheetWrap;
		sheet.Target = sheetTarget;
		sheet.PropertyFilter = UISheet.PropertiesAndButtons;
		sheet.Rebuild();
	}

	private void BuildPresetsGallery( Panel host )
	{
		var studio = GetStudio();
		if ( studio == null ) return;

		// Search + Category Filter Strip
		var controls = host.AddChild<Panel>( "bgs-preset-controls" );

		_searchEntry = controls.AddChild<TextEntry>();
		_searchEntry.AddClass( "bgs-search" );
		_searchEntry.Placeholder = T( "Search presets...", "ابحث في الأوضاع الجاهزة..." );
		_searchEntry.Text = _searchQuery;

		var cats = controls.AddChild<Panel>( "bgs-cat-row" );
		var allForCounts = studio.GetAllPresets();
		int cAll = allForCounts.Count;
		int cReal = 0, cPerf = 0, cAtmo = 0, cCine = 0, cStyl = 0, cStud = 0, cCust = 0;
		for ( int ci = 0; ci < allForCounts.Count; ci++ )
		{
			var ce = allForCounts[ci];
			if ( ce == null ) continue;
			if ( ce.Category == BgsPresetCategory.Realism ) cReal++;
			else if ( ce.Category == BgsPresetCategory.Performance ) cPerf++;
			else if ( ce.Category == BgsPresetCategory.Atmosphere ) cAtmo++;
			else if ( ce.Category == BgsPresetCategory.Cinematic ) cCine++;
			else if ( ce.Category == BgsPresetCategory.Stylized ) cStyl++;
			else if ( ce.Category == BgsPresetCategory.Studio ) cStud++;
			else if ( ce.Category == BgsPresetCategory.Custom ) cCust++;
		}
		AddCatChip( cats, "all", T( $"All ({cAll})", $"الكل ({cAll})" ) );
		AddCatChip( cats, "realism", T( $"Realism ({cReal})", $"واقعي ({cReal})" ) );
		AddCatChip( cats, "perf", T( $"Performance ({cPerf})", $"الأداء ({cPerf})" ) );
		AddCatChip( cats, "atmo", T( $"Weather & Time ({cAtmo})", $"الطقس والوقت ({cAtmo})" ) );
		AddCatChip( cats, "cine", T( $"Cinematic ({cCine})", $"سينمائي ({cCine})" ) );
		AddCatChip( cats, "style", T( $"Stylized ({cStyl})", $"فني ({cStyl})" ) );
		AddCatChip( cats, "studio", T( $"Studio ({cStud})", $"استوديو ({cStud})" ) );
		AddCatChip( cats, "custom", T( $"Saved ({cCust})", $"محفوظ ({cCust})" ) );

		// Blend Options Row
		var opts = controls.AddChild<Panel>( "bgs-blend-row" );
		var lockBtn = opts.AddChild( new Button(
			studio.Config.LockMapLighting
				? T( "Map Lighting: Locked", "إضاءة الخريطة: مقفلة" )
				: T( "Map Lighting: Preset Allowed", "إضاءة الخريطة: تتغير مع الوضع" ),
			studio.Config.LockMapLighting ? "lock" : "lock_open",
			() =>
			{
				studio.Config.LockMapLighting = !studio.Config.LockMapLighting;
				BgsPresetStorage.SaveConfig( studio.Config );
				studio.MarkDirty();
			} ) );
		lockBtn.AddClass( "bgs-toggle-pill" );
		lockBtn.SetClass( "active", studio.Config.LockMapLighting );

		var speedBtn = opts.AddChild( new Button(
			T( $"Transition: {studio.Config.TransitionDuration:0.00}s", $"الانتقال: {studio.Config.TransitionDuration:0.00}ث" ),
			"animation",
			() =>
			{
				float cur = studio.Config.TransitionDuration;
				studio.Config.TransitionDuration = cur < 0.05f ? 0.45f : (cur < 0.8f ? 1.0f : 0.0f);
				BgsPresetStorage.SaveConfig( studio.Config );
				studio.MarkDirty();
			} ) );
		speedBtn.AddClass( "bgs-toggle-pill" );

		var randBtn = opts.AddChild( new Button(
			T( "Random", "عشوائي" ),
			"casino",
			() =>
			{
				studio.EndHoverPreview();
				var all = studio.GetAllPresets();
				var pool = new List<BgsPresetEntry>();
				for ( int i = 0; i < all.Count; i++ )
				{
					var pe = all[i];
					if ( pe == null || pe.Id == "map_default" || pe.Id == "dev_inspector" ) continue;
					if ( string.Equals( pe.Id, studio.ActivePresetId, StringComparison.OrdinalIgnoreCase ) ) continue;
					if ( !MatchesCategory( pe.Category, _categoryFilter ) ) continue;
					pool.Add( pe );
				}
				if ( pool.Count == 0 )
				{
					for ( int i = 0; i < all.Count; i++ )
					{
						var pe = all[i];
						if ( pe != null && pe.Id != "map_default" && pe.Id != "dev_inspector" )
							pool.Add( pe );
					}
				}
				if ( pool.Count > 0 )
				{
					_randSeed = (_randSeed * 1103515245 + 12345 + (int)(Time.Now * 100f)) & 0x7fffffff;
					int idx = _randSeed % pool.Count;
					studio.ApplyPreset( pool[idx].Id, true );
				}
			} ) );
		randBtn.AddClass( "bgs-toggle-pill" );

		string sortLabel = _sortMode == 1 ? T( "Sort: A-Z", "فرز: أبجدي" )
			: (_sortMode == 2 ? T( "Sort: Favorites", "فرز: المفضلة" )
			: (_sortMode == 3 ? T( "Sort: Fastest", "فرز: الأسرع" )
			: T( "Sort: Curated", "فرز: مصنّف" )));
		var sortBtn = opts.AddChild( new Button(
			sortLabel,
			"sort",
			() =>
			{
				_sortMode = (_sortMode + 1) % 4;
				RebuildSection();
			} ) );
		sortBtn.AddClass( "bgs-toggle-pill" );
		if ( _sortMode != 0 ) sortBtn.AddClass( "active" );

		_cardsHost = host.AddChild<Panel>( "bgs-preset-grid" );
		PopulatePresetCards( _cardsHost );
	}

	private void AddCatChip( Panel parent, string key, string label )
	{
		var btn = parent.AddChild( new Button( label, null, () =>
		{
			var st = GetStudio();
			if ( st != null ) st.EndHoverPreview();
			_categoryFilter = key;
			RebuildSection();
		} ) );
		btn.AddClass( "bgs-cat-chip" );
		btn.SetClass( "selected", _categoryFilter == key );
	}

	private void PopulatePresetCards( Panel grid )
	{
		grid.DeleteChildren( true );
		var studio = GetStudio();
		if ( studio == null ) return;

		string q = (_searchQuery ?? "").Trim().ToLowerInvariant();
		int count = 0;

		foreach ( var entry in studio.GetAllPresets() )
		{
			if ( !MatchesCategory( entry.Category, _categoryFilter ) ) continue;

			string title = PresetTitle( entry );
			string desc = PresetDesc( entry );
			if ( !string.IsNullOrEmpty( q )
				&& !title.ToLowerInvariant().Contains( q )
				&& !desc.ToLowerInvariant().Contains( q )
				&& !entry.Id.ToLowerInvariant().Contains( q ) )
				continue;

			count++;
			bool isSelected = string.Equals( studio.ActivePresetId, entry.Id, StringComparison.OrdinalIgnoreCase );
			bool isFav = studio.IsFavorite( entry.Id );

			var card = grid.AddChild<Panel>( "bgs-preset-card" );
			card.SetClass( "selected", isSelected );

			var accent = card.AddChild<Panel>( "bgs-card-accent" );
			accent.Style.BackgroundColor = Color.Parse( entry.AccentHex ) ?? Color.Cyan;

			var top = card.AddChild<Panel>( "bgs-card-top" );
			var ic = top.AddChild<IconPanel>();
			ic.AddClass( "bgs-card-icon" );
			ic.Text = entry.Icon ?? "tune";

			var ttl = top.AddChild<Label>();
			ttl.AddClass( "bgs-card-title" );
			ttl.Text = title;

			var favBtn = top.AddChild( new Button( null, isFav ? "star" : "star_outline", () =>
			{
				studio.ToggleFavorite( entry.Id );
			} ) );
			favBtn.AddClass( "bgs-card-fav" );
			favBtn.SetClass( "fav", isFav );

			if ( !entry.IsBuiltIn )
			{
				var delBtn = top.AddChild( new Button( null, "delete", () =>
				{
					studio.DeleteUserPreset( entry.Id );
				} ) );
				delBtn.AddClass( "bgs-card-del" );
			}

			var dLbl = card.AddChild<Label>();
			dLbl.AddClass( "bgs-card-desc" );
			dLbl.Text = desc;

			var capturedId = entry.Id;
			card.AddEventListener( "onclick", e =>
			{
				studio.ApplyPreset( capturedId, true );
				e.StopPropagation();
			} );
			card.AddEventListener( "onmouseenter", () => studio.BeginHoverPreview( capturedId ) );
			card.AddEventListener( "onmouseleave", () => studio.EndHoverPreview() );
		}

		if ( count == 0 )
		{
			var empty = grid.AddChild<Label>();
			empty.AddClass( "bgs-empty" );
			empty.Text = T( "No presets match this filter.", "لا توجد أوضاع تطابق البحث الحالي." );
		}
	}

	private static bool MatchesCategory( BgsPresetCategory cat, string filter )
	{
		if ( filter == "all" ) return true;
		if ( filter == "realism" ) return cat == BgsPresetCategory.Realism;
		if ( filter == "perf" ) return cat == BgsPresetCategory.Performance;
		if ( filter == "atmo" ) return cat == BgsPresetCategory.Atmosphere;
		if ( filter == "cine" ) return cat == BgsPresetCategory.Cinematic;
		if ( filter == "style" ) return cat == BgsPresetCategory.Stylized;
		if ( filter == "studio" ) return cat == BgsPresetCategory.Studio;
		if ( filter == "custom" ) return cat == BgsPresetCategory.Custom;
		return true;
	}

	private string GetCategoryHeaderText( BgsPresetCategory cat )
	{
		if ( cat == BgsPresetCategory.Realism ) return T( "Realism & Natural Colors", "واقعي وألوان طبيعية" );
		if ( cat == BgsPresetCategory.Performance ) return T( "Performance & Large-Map Boost", "الأداء وتحسين الخرائط الكبيرة" );
		if ( cat == BgsPresetCategory.Atmosphere ) return T( "Weather & 24h Time of Day", "الطقس ودورة الـ 24 ساعة" );
		if ( cat == BgsPresetCategory.Cinematic ) return T( "Cinematic & Film", "سينمائي وأفلام" );
		if ( cat == BgsPresetCategory.Stylized ) return T( "Stylized & Creative", "فني وإبداعي" );
		if ( cat == BgsPresetCategory.Studio ) return T( "Studio, Optics & Tools", "استوديو، تصوير وأدوات" );
		return T( "Saved Presets", "الأوضاع المحفوظة" );
	}

	private List<BgsPresetEntry> SortPresetsForUi( BgsGraphicsStudioSystem studio, List<BgsPresetEntry> source )
	{
		var list = new List<BgsPresetEntry>( source.Count );
		for ( int i = 0; i < source.Count; i++ )
		{
			if ( source[i] != null ) list.Add( source[i] );
		}
		if ( _sortMode == 0 ) return list;

		for ( int i = 1; i < list.Count; i++ )
		{
			var key = list[i];
			int j = i - 1;
			while ( j >= 0 && ComparePresetsForSort( studio, list[j], key ) > 0 )
			{
				list[j + 1] = list[j];
				j--;
			}
			list[j + 1] = key;
		}
		return list;
	}

	private int ComparePresetsForSort( BgsGraphicsStudioSystem studio, BgsPresetEntry a, BgsPresetEntry b )
	{
		if ( _sortMode == 1 )
		{
			string na = (a.Profile != null && !string.IsNullOrEmpty( a.Profile.Name )) ? a.Profile.Name : (a.Id ?? "");
			string nb = (b.Profile != null && !string.IsNullOrEmpty( b.Profile.Name )) ? b.Profile.Name : (b.Id ?? "");
			return string.Compare( na, nb, StringComparison.OrdinalIgnoreCase );
		}
		if ( _sortMode == 2 )
		{
			bool fa = studio.IsFavorite( a.Id );
			bool fb = studio.IsFavorite( b.Id );
			if ( fa != fb ) return fa ? -1 : 1;
			return 0;
		}
		if ( _sortMode == 3 )
		{
			int sa = BgsPresetCatalog.GetPerformanceScore( a );
			int sb = BgsPresetCatalog.GetPerformanceScore( b );
			if ( sa != sb ) return sa < sb ? -1 : 1;
			return 0;
		}
		return 0;
	}

	private void AddTodQuickButton( Panel bar, BgsGraphicsStudioSystem studio, string label, float hours )
	{
		var b = bar.AddChild( new Button( label, "", () =>
		{
			studio.Config.LockMapLighting = false;
			studio.ActiveProfile.DayNightMode = true;
			studio.ActiveProfile.TimeOfDayHours = hours;
			studio.ActiveProfile.DayNightAffectSky = true;
			studio.ActiveProfile.DayNightMoonlight = true;
			_lightingSheet.LoadFrom( studio.ActiveProfile );
			studio.MarkDirty();
			RebuildSection();
		} ) );
		b.AddClass( "bgs-toggle-pill" );
	}

	private void BuildUserPresetsAndEngineGuide( Panel host )
	{
		var studio = GetStudio();
		if ( studio == null ) return;

		// 1. Save Current Preset Card
		var saveCard = host.AddChild<Panel>( "bgs-card-box" );
		var saveTitle = saveCard.AddChild<Label>();
		saveTitle.AddClass( "bgs-box-title" );
		saveTitle.Text = T( "Save Current Setup as Preset", "حفظ الإعدادات الحالية كوضع جاهز مخصص" );

		_presetNameEntry = saveCard.AddChild<TextEntry>();
		_presetNameEntry.AddClass( "bgs-input" );
		_presetNameEntry.Placeholder = T( "Preset Name (e.g. My Realism v2)", "اسم الوضع (مثال: واقعيتي الخاصة)" );

		_presetDescEntry = saveCard.AddChild<TextEntry>();
		_presetDescEntry.AddClass( "bgs-input" );
		_presetDescEntry.Placeholder = T( "Short description (optional)", "وصف مختصر (اختياري)" );

		var saveRow = saveCard.AddChild<Panel>( "bgs-btn-row" );
		var saveBtn = saveRow.AddChild( new Button( T( "Save Preset", "حفظ الوضع" ), "save", () =>
		{
			string err;
			if ( studio.SaveCurrentAsUserPreset( _presetNameEntry.Text, _presetDescEntry.Text, out err ) )
				SetStatus( T( "Preset saved to FileSystem.Data!", "تم حفظ الوضع بنجاح!" ) );
			else
				SetStatus( err );
		} ) );
		saveBtn.AddClass( "bgs-action-btn" );
		saveBtn.AddClass( "primary" );

		var autoApplyBtn = saveRow.AddChild( new Button(
			studio.Config.AutoApplyOnLoad
				? T( "Auto-Apply on Join: ON", "التطبيق التلقائي عند الدخول: مفعل" )
				: T( "Auto-Apply on Join: OFF", "التطبيق التلقائي عند الدخول: متوقف" ),
			"autorenew",
			() =>
			{
				studio.Config.AutoApplyOnLoad = !studio.Config.AutoApplyOnLoad;
				BgsPresetStorage.SaveConfig( studio.Config );
				studio.MarkDirty();
			} ) );
		autoApplyBtn.AddClass( "bgs-action-btn" );
		autoApplyBtn.SetClass( "active", studio.Config.AutoApplyOnLoad );

		// 2. Share / Import / Export Code
		var shareCard = host.AddChild<Panel>( "bgs-card-box" );
		var shareTitle = shareCard.AddChild<Label>();
		shareTitle.AddClass( "bgs-box-title" );
		shareTitle.Text = T( "Share Preset Code (Export / Import)", "مشاركة الوضع بالكود (تصدير / استيراد)" );

		_shareCodeEntry = shareCard.AddChild<TextEntry>();
		_shareCodeEntry.AddClass( "bgs-textarea" );
		_shareCodeEntry.Multiline = true;
		_shareCodeEntry.Placeholder = T( "Click Export to generate a BGS1:... code, or paste one here and click Import.", "اضغط تصدير لإنشاء كود BGS1:... أو الصق كوداً هنا واضغط استيراد." );

		var shareRow = shareCard.AddChild<Panel>( "bgs-btn-row" );
		var expBtn = shareRow.AddChild( new Button( T( "Export Code", "تصدير الكود" ), "ios_share", () =>
		{
			_shareCodeEntry.Text = BgsPresetStorage.ExportShareCode( studio.ActiveProfile );
			SetStatus( T( "Preset code generated — select & copy (Ctrl+C).", "تم توليد الكود — حدّده وانسخه (Ctrl+C)." ) );
		} ) );
		expBtn.AddClass( "bgs-action-btn" );

		var impBtn = shareRow.AddChild( new Button( T( "Import & Apply", "استيراد وتطبيق" ), "download", () =>
		{
			BgsGraphicsProfile parsed;
			string err;
			if ( BgsPresetStorage.TryImportShareCode( _shareCodeEntry.Text, out parsed, out err ) )
			{
				studio.ApplyImportedProfile( parsed );
				SetStatus( T( "Imported & applied successfully!", "تم الاستيراد والتطبيق بنجاح!" ) );
			}
			else
			{
				SetStatus( T( $"Import failed: {err}", $"فشل الاستيراد: {err}" ) );
			}
		} ) );
		impBtn.AddClass( "bgs-action-btn" );
		impBtn.AddClass( "primary" );

		_statusLabel = shareCard.AddChild<Label>();
		_statusLabel.AddClass( "bgs-status-note" );

		// 3. Tier-3 Protected Engine Video Settings Guide & .cfg Generator
		var engineCard = host.AddChild<Panel>( "bgs-card-box" );
		var engTitle = engineCard.AddChild<Label>();
		engTitle.AddClass( "bgs-box-title" );
		engTitle.Text = T( "Engine Video Settings Guide (DLSS / FSR3 / AA / VRAM)", "دليل إعدادات المحرك المحمية (DLSS / FSR3 / AA)" );

		var engNote = engineCard.AddChild<Label>();
		engNote.AddClass( "bgs-hint-text" );
		engNote.Text = T(
			"s&box protects native display, MSAA/CMAA2, DLSS/FSR3, and VRAM ConVars from addons. Configure them in ESC → Video Settings or paste the generated commands below into the console (~).",
			"يحمي محرك s&box إعدادات الشاشة و DLSS/FSR3 و MSAA/CMAA2 و VRAM أمنياً من المودات. اضبطها من ESC ← Video Settings أو الصق الأوامر المولّدة أدناه في الكونسول (~)."
		);

		_engineCfgEntry = engineCard.AddChild<TextEntry>();
		_engineCfgEntry.AddClass( "bgs-textarea" );
		_engineCfgEntry.Multiline = true;
		_engineCfgEntry.Text = BgsBorealisConVars.GenerateEngineConfigSnippet( studio.ActiveProfile );

		var cfgBtn = engineCard.AddChild( new Button( T( "Refresh Recommended .cfg", "تحديث أوامر .cfg المقترحة" ), "terminal", () =>
		{
			_engineCfgEntry.Text = BgsBorealisConVars.GenerateEngineConfigSnippet( studio.ActiveProfile );
		} ) );
		cfgBtn.AddClass( "bgs-action-btn" );
	}

	private void SetStatus( string text )
	{
		if ( _statusLabel.IsValid() )
			_statusLabel.Text = text ?? "";
	}
}

// =========================================================================
// Sheet Comparison Helpers (static methods only — Breen compliant)
// =========================================================================

public static class BgsSheetSync
{
	public static bool FloatChanged( float a, float b ) => MathF.Abs( a - b ) > 0.0001f;

	public static bool ColorChanged( BgsColorData a, Color b )
	{
		if ( a == null ) return true;
		return MathF.Abs( a.R - b.r ) > 0.0005f
			|| MathF.Abs( a.G - b.g ) > 0.0005f
			|| MathF.Abs( a.B - b.b ) > 0.0005f
			|| MathF.Abs( a.A - b.a ) > 0.0005f;
	}
}

// =========================================================================
// UISheet Target Proxies for all 7 Live-Editable Graphics Control Sections
// All properties use plain instance { get; set; } auto-properties (Breen).
// =========================================================================

public sealed class BgsTonemapColorSheet
{
	[Property, ToggleGroup( nameof( OverrideTonemapping ), Label = "Tonemapping & Auto Exposure" )]
	public bool OverrideTonemapping { get; set; }

	[Property, Group( nameof( OverrideTonemapping ) ), Title( "Tonemap Curve" )]
	public Tonemapping.TonemappingMode TonemapMode { get; set; }

	[Property, Group( nameof( OverrideTonemapping ) ), Title( "Exposure Method" ) ]
	public Tonemapping.ExposureColorSpaceEnum ExposureMethod { get; set; }

	[Property, Group( nameof( OverrideTonemapping ) ), Title( "Auto Exposure" )]
	public bool AutoExposureEnabled { get; set; }

	[Property, Group( nameof( OverrideTonemapping ) ), Title( "Exposure Compensation (EV)" ), Range( -5f, 5f ), Step( 0.05f )]
	public float ExposureCompensation { get; set; }

	[Property, Group( nameof( OverrideTonemapping ) ), Title( "Minimum Exposure" ), Range( 0.05f, 3f ), Step( 0.05f ) ]
	public float MinimumExposure { get; set; }

	[Property, Group( nameof( OverrideTonemapping ) ), Title( "Maximum Exposure" ), Range( 0.1f, 5f ), Step( 0.05f ) ]
	public float MaximumExposure { get; set; }

	[Property, Group( nameof( OverrideTonemapping ) ), Title( "Adaptation Rate" ), Range( 1f, 10f ), Step( 0.1f ) ]
	public float ExposureRate { get; set; }

	[Property, ToggleGroup( nameof( OverrideColorAdjustments ), Label = "Color Adjustments" )]
	public bool OverrideColorAdjustments { get; set; }

	[Property, Group( nameof( OverrideColorAdjustments ) ), Title( "Blend" ), Range( 0f, 1f ), Step( 0.01f )]
	public float ColorBlend { get; set; }

	[Property, Group( nameof( OverrideColorAdjustments ) ), Title( "Saturation" ), Range( 0f, 2f ), Step( 0.01f )]
	public float Saturation { get; set; }

	[Property, Group( nameof( OverrideColorAdjustments ) ), Title( "Contrast" ), Range( 0f, 2f ), Step( 0.01f )]
	public float Contrast { get; set; }

	[Property, Group( nameof( OverrideColorAdjustments ) ), Title( "Brightness" ), Range( 0f, 2f ), Step( 0.01f )]
	public float Brightness { get; set; }

	[Property, Group( nameof( OverrideColorAdjustments ) ), Title( "Hue Rotate" ), Range( 0f, 360f ), Step( 1f )]
	public float HueRotate { get; set; }

	[Property, ToggleGroup( nameof( OverrideColorGrading ), Label = "Color Temperature Grading" )]
	public bool OverrideColorGrading { get; set; }

	[Property, Group( nameof( OverrideColorGrading ) ), Title( "Color Temperature (K)" ), Range( 1500f, 20000f ), Step( 50f )]
	public float ColorTempK { get; set; }

	[Property, Group( nameof( OverrideColorGrading ) ), Title( "Grading Blend" ), Range( 0f, 1f ), Step( 0.01f )]
	public float GradingBlendFactor { get; set; }

	public void LoadFrom( BgsGraphicsProfile p )
	{
		if ( p == null ) return;
		OverrideTonemapping = p.OverrideTonemapping;
		TonemapMode = p.TonemapMode;
		ExposureMethod = p.ExposureMethod;
		AutoExposureEnabled = p.AutoExposureEnabled;
		ExposureCompensation = p.ExposureCompensation;
		MinimumExposure = p.MinimumExposure;
		MaximumExposure = p.MaximumExposure;
		ExposureRate = p.ExposureRate;
		OverrideColorAdjustments = p.OverrideColorAdjustments;
		ColorBlend = p.ColorBlend;
		Saturation = p.Saturation;
		Contrast = p.Contrast;
		Brightness = p.Brightness;
		HueRotate = p.HueRotate;
		OverrideColorGrading = p.OverrideColorGrading;
		ColorTempK = p.ColorTempK;
		GradingBlendFactor = p.GradingBlendFactor;
	}

	public bool SyncTo( BgsGraphicsProfile p )
	{
		if ( p == null ) return false;
		bool changed = false;

		if ( p.OverrideTonemapping != OverrideTonemapping ) { p.OverrideTonemapping = OverrideTonemapping; changed = true; }
		if ( p.TonemapMode != TonemapMode ) { p.TonemapMode = TonemapMode; changed = true; }
		if ( p.ExposureMethod != ExposureMethod ) { p.ExposureMethod = ExposureMethod; changed = true; }
		if ( p.AutoExposureEnabled != AutoExposureEnabled ) { p.AutoExposureEnabled = AutoExposureEnabled; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.ExposureCompensation, ExposureCompensation ) ) { p.ExposureCompensation = ExposureCompensation; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.MinimumExposure, MinimumExposure ) ) { p.MinimumExposure = MinimumExposure; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.MaximumExposure, MaximumExposure ) ) { p.MaximumExposure = MaximumExposure; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.ExposureRate, ExposureRate ) ) { p.ExposureRate = ExposureRate; changed = true; }

		if ( p.OverrideColorAdjustments != OverrideColorAdjustments ) { p.OverrideColorAdjustments = OverrideColorAdjustments; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.ColorBlend, ColorBlend ) ) { p.ColorBlend = ColorBlend; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.Saturation, Saturation ) ) { p.Saturation = Saturation; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.Contrast, Contrast ) ) { p.Contrast = Contrast; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.Brightness, Brightness ) ) { p.Brightness = Brightness; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.HueRotate, HueRotate ) ) { p.HueRotate = HueRotate; changed = true; }

		if ( p.OverrideColorGrading != OverrideColorGrading ) { p.OverrideColorGrading = OverrideColorGrading; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.ColorTempK, ColorTempK ) )
		{
			p.ColorTempK = ColorTempK;
			p.GradingMethod = ColorGrading.GradingType.TemperatureControl;
			changed = true;
		}
		if ( BgsSheetSync.FloatChanged( p.GradingBlendFactor, GradingBlendFactor ) ) { p.GradingBlendFactor = GradingBlendFactor; changed = true; }

		return changed;
	}
}

public sealed class BgsBloomLensSheet
{
	[Property, ToggleGroup( nameof( OverrideBloom ), Label = "Bloom" )]
	public bool OverrideBloom { get; set; }

	[Property, Group( nameof( OverrideBloom ) ), Title( "Bloom Mode" )]
	public SceneCamera.BloomAccessor.BloomMode BloomMode { get; set; }

	[Property, Group( nameof( OverrideBloom ) ), Title( "Strength" ), Range( 0f, 5f ), Step( 0.02f )]
	public float BloomStrength { get; set; }

	[Property, Group( nameof( OverrideBloom ) ), Title( "Threshold" ), Range( 0f, 2f ), Step( 0.02f )]
	public float BloomThreshold { get; set; }

	[Property, Group( nameof( OverrideBloom ) ), Title( "Soft Knee" ), Range( 0f, 1f ), Step( 0.01f )]
	public float BloomSoftKnee { get; set; }

	[Property, Group( nameof( OverrideBloom ) ), Title( "Scatter" ), Range( 0f, 1f ), Step( 0.01f )]
	public float BloomScatter { get; set; }

	[Property, Group( nameof( OverrideBloom ) ), Title( "Saturation" ), Range( 0f, 3f ), Step( 0.05f )]
	public float BloomSaturation { get; set; }

	[Property, Group( nameof( OverrideBloom ) ), Title( "Tint" )]
	public Color BloomTint { get; set; }

	[Property, ToggleGroup( nameof( OverrideDepthOfField ), Label = "Depth of Field (Bokeh)" )]
	public bool OverrideDepthOfField { get; set; }

	[Property, Group( nameof( OverrideDepthOfField ) ), Title( "Smart Raycast Auto-Focus" )]
	public bool DofAutoFocus { get; set; }

	[Property, Group( nameof( OverrideDepthOfField ) ), Title( "Auto-Focus Speed" ), Range( 1f, 25f ), Step( 0.5f ) ]
	public float DofAutoFocusSpeed { get; set; }

	[Property, Group( nameof( OverrideDepthOfField ) ), Title( "Focal Distance" ), Range( 10f, 6000f ), Step( 5f ) ]
	public float DofFocalDistance { get; set; }

	[Property, Group( nameof( OverrideDepthOfField ) ), Title( "Blur Size" ), Range( 0f, 80f ), Step( 0.5f )]
	public float DofBlurSize { get; set; }

	[Property, Group( nameof( OverrideDepthOfField ) ), Title( "Focus Range" ), Range( 20f, 8000f ), Step( 10f )]
	public float DofFocusRange { get; set; }

	[Property, Group( nameof( OverrideDepthOfField ) ), Title( "Front Blur" )]
	public bool DofFrontBlur { get; set; }

	[Property, Group( nameof( OverrideDepthOfField ) ), Title( "Back Blur" )]
	public bool DofBackBlur { get; set; }

	[Property, Group( nameof( OverrideDepthOfField ) ), Title( "Aperture Blades" ), Range( 3, 16 )]
	public int DofBladeCount { get; set; }

	[Property, Group( nameof( OverrideDepthOfField ) ), Title( "Anamorphic Ratio" ), Range( 0.5f, 1.5f ), Step( 0.02f )]
	public float DofAnamorphicRatio { get; set; }

	[Property, ToggleGroup( nameof( OverrideVignette ), Label = "Vignette" )]
	public bool OverrideVignette { get; set; }

	[Property, Group( nameof( OverrideVignette ) ), Title( "Intensity" ), Range( 0f, 1f ), Step( 0.01f )]
	public float VignetteIntensity { get; set; }

	[Property, Group( nameof( OverrideVignette ) ), Title( "Smoothness" ), Range( 0f, 1f ), Step( 0.01f )]
	public float VignetteSmoothness { get; set; }

	[Property, Group( nameof( OverrideVignette ) ), Title( "Roundness" ), Range( 0f, 1f ), Step( 0.01f )]
	public float VignetteRoundness { get; set; }

	[Property, Group( nameof( OverrideVignette ) ), Title( "Color" )]
	public Color VignetteColor { get; set; }

	[Property, ToggleGroup( nameof( OverrideMotionBlur ), Label = "Motion Blur" )]
	public bool OverrideMotionBlur { get; set; }

	[Property, Group( nameof( OverrideMotionBlur ) ), Title( "Shutter Scale" ), Range( 0f, 1f ), Step( 0.01f )]
	public float MotionBlurScale { get; set; }

	[Property, ToggleGroup( nameof( OverrideChromaticAberration ), Label = "Chromatic Aberration" )]
	public bool OverrideChromaticAberration { get; set; }

	[Property, Group( nameof( OverrideChromaticAberration ) ), Title( "Scale" ), Range( 0f, 1f ), Step( 0.01f )]
	public float ChromaticScale { get; set; }

	[Property, ToggleGroup( nameof( OverrideFilmGrain ), Label = "Film Grain" )]
	public bool OverrideFilmGrain { get; set; }

	[Property, Group( nameof( OverrideFilmGrain ) ), Title( "Intensity" ), Range( 0f, 1f ), Step( 0.01f )]
	public float FilmGrainIntensity { get; set; }

	[Property, Group( nameof( OverrideFilmGrain ) ), Title( "Response" ), Range( 0f, 1f ), Step( 0.01f )]
	public float FilmGrainResponse { get; set; }

	[Property, ToggleGroup( nameof( OverrideSharpen ), Label = "Sharpen / Blur / Pixelate" )]
	public bool OverrideSharpen { get; set; }

	[Property, Group( nameof( OverrideSharpen ) ), Title( "Sharpen Scale" ), Range( 0f, 5f ), Step( 0.05f )]
	public float SharpenScale { get; set; }

	[Property, Group( nameof( OverrideSharpen ) ), Title( "Texel Size" ), Range( 0.25f, 3f ), Step( 0.05f )]
	public float SharpenTexelSize { get; set; }

	[Property, Group( "Extra Filters" ), Title( "Enable Screen Blur" )]
	public bool OverrideBlur { get; set; }

	[Property, Group( "Extra Filters" ), Title( "Blur Size" ), Range( 0f, 1f ), Step( 0.01f ) ]
	public float BlurSize { get; set; }

	[Property, Group( "Extra Filters" ), Title( "Enable Pixelate" )]
	public bool OverridePixelate { get; set; }

	[Property, Group( "Extra Filters" ), Title( "Pixelate Scale" ), Range( 0f, 1f ), Step( 0.01f ) ]
	public float PixelateScale { get; set; }

	public void LoadFrom( BgsGraphicsProfile p )
	{
		if ( p == null ) return;
		OverrideBloom = p.OverrideBloom;
		BloomMode = p.BloomMode;
		BloomStrength = p.BloomStrength;
		BloomThreshold = p.BloomThreshold;
		BloomSoftKnee = p.BloomSoftKnee;
		BloomScatter = p.BloomScatter;
		BloomSaturation = p.BloomSaturation;
		BloomTint = p.BloomTint.ToColor();
		OverrideDepthOfField = p.OverrideDepthOfField;
		DofAutoFocus = p.DofAutoFocus;
		DofAutoFocusSpeed = p.DofAutoFocusSpeed;
		DofFocalDistance = p.DofFocalDistance;
		DofBlurSize = p.DofBlurSize;
		DofFocusRange = p.DofFocusRange;
		DofFrontBlur = p.DofFrontBlur;
		DofBackBlur = p.DofBackBlur;
		DofBladeCount = p.DofBladeCount;
		DofAnamorphicRatio = p.DofAnamorphicRatio;
		OverrideVignette = p.OverrideVignette;
		VignetteIntensity = p.VignetteIntensity;
		VignetteSmoothness = p.VignetteSmoothness;
		VignetteRoundness = p.VignetteRoundness;
		VignetteColor = p.VignetteColor.ToColor();
		OverrideMotionBlur = p.OverrideMotionBlur;
		MotionBlurScale = p.MotionBlurScale;
		OverrideChromaticAberration = p.OverrideChromaticAberration;
		ChromaticScale = p.ChromaticScale;
		OverrideFilmGrain = p.OverrideFilmGrain;
		FilmGrainIntensity = p.FilmGrainIntensity;
		FilmGrainResponse = p.FilmGrainResponse;
		OverrideSharpen = p.OverrideSharpen;
		SharpenScale = p.SharpenScale;
		SharpenTexelSize = p.SharpenTexelSize;
		OverrideBlur = p.OverrideBlur;
		BlurSize = p.BlurSize;
		OverridePixelate = p.OverridePixelate;
		PixelateScale = p.PixelateScale;
	}

	public bool SyncTo( BgsGraphicsProfile p )
	{
		if ( p == null ) return false;
		bool changed = false;

		if ( p.OverrideBloom != OverrideBloom ) { p.OverrideBloom = OverrideBloom; changed = true; }
		if ( p.BloomMode != BloomMode ) { p.BloomMode = BloomMode; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.BloomStrength, BloomStrength ) ) { p.BloomStrength = BloomStrength; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.BloomThreshold, BloomThreshold ) ) { p.BloomThreshold = BloomThreshold; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.BloomSoftKnee, BloomSoftKnee ) ) { p.BloomSoftKnee = BloomSoftKnee; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.BloomScatter, BloomScatter ) ) { p.BloomScatter = BloomScatter; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.BloomSaturation, BloomSaturation ) ) { p.BloomSaturation = BloomSaturation; changed = true; }
		if ( BgsSheetSync.ColorChanged( p.BloomTint, BloomTint ) ) { p.BloomTint = BgsColorData.FromColor( BloomTint ); changed = true; }

		if ( p.OverrideDepthOfField != OverrideDepthOfField ) { p.OverrideDepthOfField = OverrideDepthOfField; changed = true; }
		if ( p.DofAutoFocus != DofAutoFocus ) { p.DofAutoFocus = DofAutoFocus; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.DofAutoFocusSpeed, DofAutoFocusSpeed ) ) { p.DofAutoFocusSpeed = DofAutoFocusSpeed; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.DofFocalDistance, DofFocalDistance ) ) { p.DofFocalDistance = DofFocalDistance; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.DofBlurSize, DofBlurSize ) ) { p.DofBlurSize = DofBlurSize; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.DofFocusRange, DofFocusRange ) ) { p.DofFocusRange = DofFocusRange; changed = true; }
		if ( p.DofFrontBlur != DofFrontBlur ) { p.DofFrontBlur = DofFrontBlur; changed = true; }
		if ( p.DofBackBlur != DofBackBlur ) { p.DofBackBlur = DofBackBlur; changed = true; }
		if ( p.DofBladeCount != DofBladeCount ) { p.DofBladeCount = DofBladeCount; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.DofAnamorphicRatio, DofAnamorphicRatio ) ) { p.DofAnamorphicRatio = DofAnamorphicRatio; changed = true; }

		if ( p.OverrideVignette != OverrideVignette ) { p.OverrideVignette = OverrideVignette; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.VignetteIntensity, VignetteIntensity ) ) { p.VignetteIntensity = VignetteIntensity; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.VignetteSmoothness, VignetteSmoothness ) ) { p.VignetteSmoothness = VignetteSmoothness; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.VignetteRoundness, VignetteRoundness ) ) { p.VignetteRoundness = VignetteRoundness; changed = true; }
		if ( BgsSheetSync.ColorChanged( p.VignetteColor, VignetteColor ) ) { p.VignetteColor = BgsColorData.FromColor( VignetteColor ); changed = true; }

		if ( p.OverrideMotionBlur != OverrideMotionBlur ) { p.OverrideMotionBlur = OverrideMotionBlur; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.MotionBlurScale, MotionBlurScale ) ) { p.MotionBlurScale = MotionBlurScale; changed = true; }

		if ( p.OverrideChromaticAberration != OverrideChromaticAberration ) { p.OverrideChromaticAberration = OverrideChromaticAberration; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.ChromaticScale, ChromaticScale ) ) { p.ChromaticScale = ChromaticScale; changed = true; }

		if ( p.OverrideFilmGrain != OverrideFilmGrain ) { p.OverrideFilmGrain = OverrideFilmGrain; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.FilmGrainIntensity, FilmGrainIntensity ) ) { p.FilmGrainIntensity = FilmGrainIntensity; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.FilmGrainResponse, FilmGrainResponse ) ) { p.FilmGrainResponse = FilmGrainResponse; changed = true; }

		if ( p.OverrideSharpen != OverrideSharpen ) { p.OverrideSharpen = OverrideSharpen; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.SharpenScale, SharpenScale ) ) { p.SharpenScale = SharpenScale; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.SharpenTexelSize, SharpenTexelSize ) ) { p.SharpenTexelSize = SharpenTexelSize; changed = true; }

		if ( p.OverrideBlur != OverrideBlur ) { p.OverrideBlur = OverrideBlur; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.BlurSize, BlurSize ) ) { p.BlurSize = BlurSize; changed = true; }
		if ( p.OverridePixelate != OverridePixelate ) { p.OverridePixelate = OverridePixelate; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.PixelateScale, PixelateScale ) ) { p.PixelateScale = PixelateScale; changed = true; }

		return changed;
	}
}

public sealed class BgsLightingSkySheet
{
	[Property, ToggleGroup( nameof( DayNightMode ), Label = "24-Hour Dynamic Day/Night Cycle" )]
	public bool DayNightMode { get; set; }

	[Property, Group( nameof( DayNightMode ) ), Title( "Time of Day (0 = Midnight, 12 = Noon)" ), Range( 0f, 24f ), Step( 0.1f )]
	public float TimeOfDayHours { get; set; }

	[Property, Group( nameof( DayNightMode ) ), Title( "Auto-Advance Time" )]
	public bool SunCycleEnabled { get; set; }

	[Property, Group( nameof( DayNightMode ) ), Title( "Cycle Speed (deg/s)" ), Range( 0.2f, 30f ), Step( 0.2f )]
	public float SunCycleSpeed { get; set; }

	[Property, Group( nameof( DayNightMode ) ), Title( "Orbit Compass Direction (Yaw)" ), Range( 0f, 360f ), Step( 1f )]
	public float DayNightOrbitYaw { get; set; }

	[Property, Group( nameof( DayNightMode ) ), Title( "Moonlight Shadows at Night" )]
	public bool DayNightMoonlight { get; set; }

	[Property, Group( nameof( DayNightMode ) ), Title( "Dynamic Sky, Ambient & DDGI" )]
	public bool DayNightAffectSky { get; set; }

	[Property, ToggleGroup( nameof( OverrideLighting ), Label = "Manual Sun / Directional Light" )]
	public bool OverrideLighting { get; set; }

	[Property, Group( nameof( OverrideLighting ) ), Title( "Sun Elevation (Pitch)" ), Range( 2f, 89f ), Step( 0.5f )]
	public float SunPitch { get; set; }

	[Property, Group( nameof( OverrideLighting ) ), Title( "Sun Direction / Orbit Yaw" ), Range( 0f, 360f ), Step( 1f )]
	public float SunYaw { get; set; }

	[Property, Group( nameof( OverrideLighting ) ), Title( "Sun Intensity" ), Range( 0f, 10f ), Step( 0.05f )]
	public float SunIntensity { get; set; }

	[Property, Group( nameof( OverrideLighting ) ), Title( "Sun Temperature (K)" ), Range( 1500f, 12000f ), Step( 50f )]
	public float SunTemperatureK { get; set; }

	[Property, Group( nameof( OverrideLighting ) ), Title( "Sun Tint" )]
	public Color SunColor { get; set; }

	[Property, Group( nameof( OverrideLighting ) ), Title( "Sky Fill Color" )]
	public Color SunSkyColor { get; set; }

	[Property, Group( nameof( OverrideLighting ) ), Title( "Sun Shadows" )]
	public bool SunShadows { get; set; }

	[Property, Group( nameof( OverrideLighting ) ), Title( "Contact Shadows" )]
	public bool SunContactShadows { get; set; }

	[Property, Group( nameof( OverrideLighting ) ), Title( "Shadow Cascades" ), Range( 1, 4 )]
	public int SunShadowCascades { get; set; }

	[Property, Group( nameof( OverrideLighting ) ), Title( "Shadow Hardness" ), Range( 0f, 1f ), Step( 0.02f )]
	public float SunShadowHardness { get; set; }

	[Property, ToggleGroup( nameof( OverrideAmbientAndSky ), Label = "Ambient & 2D Skybox (Manual)" )]
	public bool OverrideAmbientAndSky { get; set; }

	[Property, Group( nameof( OverrideAmbientAndSky ) ), Title( "Ambient Color" )]
	public Color AmbientColor { get; set; }

	[Property, Group( nameof( OverrideAmbientAndSky ) ), Title( "Skybox Tint" )]
	public Color SkyTint { get; set; }

	[Property, Group( nameof( OverrideAmbientAndSky ) ), Title( "Sky Indirect Lighting" )]
	public bool SkyIndirectLighting { get; set; }

	[Property, ToggleGroup( nameof( OverrideIndirectVolumes ), Label = "Indirect Light Volumes (DDGI Runtime)" )]
	public bool OverrideIndirectVolumes { get; set; }

	[Property, Group( nameof( OverrideIndirectVolumes ) ), Title( "DDGI Tint" )]
	public Color DdgiTint { get; set; }

	[Property, Group( nameof( OverrideIndirectVolumes ) ), Title( "DDGI Intensity" ), Range( 0f, 4f ), Step( 0.05f )]
	public float DdgiIntensity { get; set; }

	[Property, Group( nameof( OverrideIndirectVolumes ) ), Title( "DDGI Contrast" ), Range( 0f, 2f ), Step( 0.02f )]
	public float DdgiContrast { get; set; }

	[Property, Group( nameof( OverrideIndirectVolumes ) ), Title( "DDGI Saturation" ), Range( 0f, 2f ), Step( 0.02f )]
	public float DdgiSaturation { get; set; }

	[Property, ToggleGroup( nameof( OverrideEnvmapProbes ), Label = "Envmap Probes" )]
	public bool OverrideEnvmapProbes { get; set; }

	[Property, Group( nameof( OverrideEnvmapProbes ) ), Title( "Probe Tint" )]
	public Color EnvmapTint { get; set; }

	[Property, Group( nameof( OverrideEnvmapProbes ) ), Title( "Contact Hardening" )]
	public bool EnvmapContactHardening { get; set; }

	public void LoadFrom( BgsGraphicsProfile p )
	{
		if ( p == null ) return;
		DayNightMode = p.DayNightMode;
		TimeOfDayHours = p.TimeOfDayHours;
		SunCycleEnabled = p.SunCycleEnabled;
		SunCycleSpeed = p.SunCycleSpeed;
		DayNightOrbitYaw = p.SunYaw;
		DayNightMoonlight = p.DayNightMoonlight;
		DayNightAffectSky = p.DayNightAffectSky;
		OverrideLighting = p.OverrideLighting;
		SunPitch = p.SunPitch;
		SunYaw = p.SunYaw;
		SunIntensity = p.SunIntensity;
		SunTemperatureK = p.SunTemperatureK;
		SunColor = p.SunColor.ToColor();
		SunSkyColor = p.SunSkyColor.ToColor();
		SunShadows = p.SunShadows;
		SunContactShadows = p.SunContactShadows;
		SunShadowCascades = p.SunShadowCascades;
		SunShadowHardness = p.SunShadowHardness;
		OverrideAmbientAndSky = p.OverrideAmbientAndSky;
		AmbientColor = p.AmbientColor.ToColor();
		SkyTint = p.SkyTint.ToColor();
		SkyIndirectLighting = p.SkyIndirectLighting;
		OverrideIndirectVolumes = p.OverrideIndirectVolumes;
		DdgiTint = p.DdgiTint.ToColor();
		DdgiIntensity = p.DdgiIntensity;
		DdgiContrast = p.DdgiContrast;
		DdgiSaturation = p.DdgiSaturation;
		OverrideEnvmapProbes = p.OverrideEnvmapProbes;
		EnvmapTint = p.EnvmapTint.ToColor();
		EnvmapContactHardening = p.EnvmapContactHardening;
	}

	public bool SyncTo( BgsGraphicsProfile p )
	{
		if ( p == null ) return false;
		bool changed = false;

		bool dnEdited = false;
		bool manualSunEdited = false;

		if ( p.DayNightMode != DayNightMode ) { p.DayNightMode = DayNightMode; if ( DayNightMode ) dnEdited = true; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.TimeOfDayHours, TimeOfDayHours ) ) { p.TimeOfDayHours = TimeOfDayHours; p.DayNightMode = true; DayNightMode = true; dnEdited = true; changed = true; }
		if ( p.SunCycleEnabled != SunCycleEnabled ) { p.SunCycleEnabled = SunCycleEnabled; if ( SunCycleEnabled ) { p.DayNightMode = true; DayNightMode = true; dnEdited = true; } changed = true; }
		if ( BgsSheetSync.FloatChanged( p.SunCycleSpeed, SunCycleSpeed ) ) { p.SunCycleSpeed = SunCycleSpeed; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.SunYaw, DayNightOrbitYaw ) ) { p.SunYaw = DayNightOrbitYaw; SunYaw = DayNightOrbitYaw; p.DayNightMode = true; DayNightMode = true; dnEdited = true; changed = true; }
		if ( p.DayNightMoonlight != DayNightMoonlight ) { p.DayNightMoonlight = DayNightMoonlight; changed = true; }
		if ( p.DayNightAffectSky != DayNightAffectSky ) { p.DayNightAffectSky = DayNightAffectSky; changed = true; }

		if ( p.OverrideLighting != OverrideLighting ) { p.OverrideLighting = OverrideLighting; if ( OverrideLighting ) manualSunEdited = true; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.SunPitch, SunPitch ) ) { p.SunPitch = SunPitch; p.OverrideLighting = true; OverrideLighting = true; manualSunEdited = true; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.SunYaw, SunYaw ) ) { p.SunYaw = SunYaw; DayNightOrbitYaw = SunYaw; if ( !p.DayNightMode ) { p.OverrideLighting = true; OverrideLighting = true; manualSunEdited = true; } changed = true; }

		// Auto-resolve conflict: editing Manual Sun Pitch disables 24h override so sliders always move the sun immediately
		if ( manualSunEdited && !dnEdited && p.DayNightMode )
		{
			p.DayNightMode = false;
			DayNightMode = false;
		}
		if ( BgsSheetSync.FloatChanged( p.SunIntensity, SunIntensity ) ) { p.SunIntensity = SunIntensity; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.SunTemperatureK, SunTemperatureK ) ) { p.SunTemperatureK = SunTemperatureK; changed = true; }
		if ( BgsSheetSync.ColorChanged( p.SunColor, SunColor ) ) { p.SunColor = BgsColorData.FromColor( SunColor ); changed = true; }
		if ( BgsSheetSync.ColorChanged( p.SunSkyColor, SunSkyColor ) ) { p.SunSkyColor = BgsColorData.FromColor( SunSkyColor ); changed = true; }
		if ( p.SunShadows != SunShadows ) { p.SunShadows = SunShadows; p.CsmEnabled = SunShadows; changed = true; }
		if ( p.SunContactShadows != SunContactShadows ) { p.SunContactShadows = SunContactShadows; p.ContactShadowsEnabled = SunContactShadows; changed = true; }
		if ( p.SunShadowCascades != SunShadowCascades ) { p.SunShadowCascades = SunShadowCascades; p.CsmMaxCascades = SunShadowCascades; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.SunShadowHardness, SunShadowHardness ) ) { p.SunShadowHardness = SunShadowHardness; changed = true; }

		if ( p.OverrideAmbientAndSky != OverrideAmbientAndSky ) { p.OverrideAmbientAndSky = OverrideAmbientAndSky; changed = true; }
		if ( BgsSheetSync.ColorChanged( p.AmbientColor, AmbientColor ) ) { p.AmbientColor = BgsColorData.FromColor( AmbientColor ); changed = true; }
		if ( BgsSheetSync.ColorChanged( p.SkyTint, SkyTint ) ) { p.SkyTint = BgsColorData.FromColor( SkyTint ); changed = true; }
		if ( p.SkyIndirectLighting != SkyIndirectLighting ) { p.SkyIndirectLighting = SkyIndirectLighting; changed = true; }

		if ( p.OverrideIndirectVolumes != OverrideIndirectVolumes ) { p.OverrideIndirectVolumes = OverrideIndirectVolumes; changed = true; }
		if ( BgsSheetSync.ColorChanged( p.DdgiTint, DdgiTint ) ) { p.DdgiTint = BgsColorData.FromColor( DdgiTint ); changed = true; }
		if ( BgsSheetSync.FloatChanged( p.DdgiIntensity, DdgiIntensity ) ) { p.DdgiIntensity = DdgiIntensity; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.DdgiContrast, DdgiContrast ) ) { p.DdgiContrast = DdgiContrast; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.DdgiSaturation, DdgiSaturation ) ) { p.DdgiSaturation = DdgiSaturation; changed = true; }

		if ( p.OverrideEnvmapProbes != OverrideEnvmapProbes ) { p.OverrideEnvmapProbes = OverrideEnvmapProbes; changed = true; }
		if ( BgsSheetSync.ColorChanged( p.EnvmapTint, EnvmapTint ) ) { p.EnvmapTint = BgsColorData.FromColor( EnvmapTint ); changed = true; }
		if ( p.EnvmapContactHardening != EnvmapContactHardening ) { p.EnvmapContactHardening = EnvmapContactHardening; changed = true; }

		return changed;
	}
}

public sealed class BgsAtmosphereFogSheet
{
	[Property, ToggleGroup( nameof( OverrideFog ), Label = "Unified Borealis Fog" )]
	public bool OverrideFog { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Fog Enabled (Off suppresses map fog)" )]
	public bool FogEnabled { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Distance Mode" ) ]
	public FogMode FogDistanceMode { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Start Distance" ), Range( 0f, 5000f ), Step( 10f ) ]
	public float FogStartDistance { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "End Distance (Linear Mode)" ), Range( 100f, 40000f ), Step( 100f ) ]
	public float FogEndDistance { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Attenuation Distance" ), Range( 100f, 20000f ), Step( 50f ) ]
	public float FogAttenuationDistance { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Max Opacity" ), Range( 0f, 1f ), Step( 0.01f ) ]
	public float FogMaximumOpacity { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Color Source" ) ]
	public FogColorSource FogColorSource { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Fog Color" ) ]
	public Color FogColor { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Sky Affect" ), Range( 0f, 1f ), Step( 0.02f ) ]
	public float FogSkyAffect { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Height Fog" ) ]
	public bool FogHeightEnabled { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Height Offset" ), Range( -1000f, 2000f ), Step( 10f ) ]
	public float FogHeightOffset { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Height Gradient Length" ), Range( 50f, 4000f ), Step( 25f ) ]
	public float FogHeightGradientLength { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Sun Scattering" ) ]
	public bool FogSunLightingEnabled { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Sun Scatter Intensity" ), Range( 0f, 4f ), Step( 0.05f ) ]
	public float FogSunIntensity { get; set; }

	[Property, Group( nameof( OverrideFog ) ), Title( "Sun Lobe Width" ), Range( 2f, 45f ), Step( 1f ) ]
	public float FogSunLobeWidth { get; set; }

	[Property, ToggleGroup( nameof( OverrideVolumetricFog ), Label = "Map Volumetric Fog Volumes" )]
	public bool OverrideVolumetricFog { get; set; }

	[Property, Group( nameof( OverrideVolumetricFog ) ), Title( "Volume Strength" ), Range( 0f, 1f ), Step( 0.02f )]
	public float VolumetricFogStrength { get; set; }

	[Property, Group( nameof( OverrideVolumetricFog ) ), Title( "Volume Color" )]
	public Color VolumetricFogColor { get; set; }

	[Property, Group( nameof( OverrideVolumetricFog ) ), Title( "Controller Global Scale" ), Range( 0f, 3f ), Step( 0.05f )]
	public float VolumetricFogGlobalScale { get; set; }

	public void LoadFrom( BgsGraphicsProfile p )
	{
		if ( p == null ) return;
		OverrideFog = p.OverrideFog;
		FogEnabled = p.FogEnabled;
		FogDistanceMode = p.FogDistanceMode;
		FogStartDistance = p.FogStartDistance;
		FogEndDistance = p.FogEndDistance;
		FogAttenuationDistance = p.FogAttenuationDistance;
		FogMaximumOpacity = p.FogMaximumOpacity;
		FogColorSource = p.FogColorSource;
		FogColor = p.FogColor.ToColor();
		FogSkyAffect = p.FogSkyAffect;
		FogHeightEnabled = p.FogHeightEnabled;
		FogHeightOffset = p.FogHeightOffset;
		FogHeightGradientLength = p.FogHeightGradientLength;
		FogSunLightingEnabled = p.FogSunLightingEnabled;
		FogSunIntensity = p.FogSunIntensity;
		FogSunLobeWidth = p.FogSunLobeWidth;
		OverrideVolumetricFog = p.OverrideVolumetricFog;
		VolumetricFogStrength = p.VolumetricFogStrength;
		VolumetricFogColor = p.VolumetricFogColor.ToColor();
		VolumetricFogGlobalScale = p.VolumetricFogGlobalScale;
	}

	public bool SyncTo( BgsGraphicsProfile p )
	{
		if ( p == null ) return false;
		bool changed = false;

		if ( p.OverrideFog != OverrideFog ) { p.OverrideFog = OverrideFog; changed = true; }
		if ( p.FogEnabled != FogEnabled ) { p.FogEnabled = FogEnabled; changed = true; }
		if ( p.FogDistanceMode != FogDistanceMode ) { p.FogDistanceMode = FogDistanceMode; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.FogStartDistance, FogStartDistance ) ) { p.FogStartDistance = FogStartDistance; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.FogEndDistance, FogEndDistance ) ) { p.FogEndDistance = FogEndDistance; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.FogAttenuationDistance, FogAttenuationDistance ) ) { p.FogAttenuationDistance = FogAttenuationDistance; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.FogMaximumOpacity, FogMaximumOpacity ) ) { p.FogMaximumOpacity = FogMaximumOpacity; changed = true; }
		if ( p.FogColorSource != FogColorSource ) { p.FogColorSource = FogColorSource; changed = true; }
		if ( BgsSheetSync.ColorChanged( p.FogColor, FogColor ) ) { p.FogColor = BgsColorData.FromColor( FogColor ); changed = true; }
		if ( BgsSheetSync.FloatChanged( p.FogSkyAffect, FogSkyAffect ) ) { p.FogSkyAffect = FogSkyAffect; changed = true; }
		if ( p.FogHeightEnabled != FogHeightEnabled ) { p.FogHeightEnabled = FogHeightEnabled; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.FogHeightOffset, FogHeightOffset ) ) { p.FogHeightOffset = FogHeightOffset; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.FogHeightGradientLength, FogHeightGradientLength ) ) { p.FogHeightGradientLength = FogHeightGradientLength; changed = true; }
		if ( p.FogSunLightingEnabled != FogSunLightingEnabled ) { p.FogSunLightingEnabled = FogSunLightingEnabled; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.FogSunIntensity, FogSunIntensity ) ) { p.FogSunIntensity = FogSunIntensity; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.FogSunLobeWidth, FogSunLobeWidth ) ) { p.FogSunLobeWidth = FogSunLobeWidth; changed = true; }

		if ( p.OverrideVolumetricFog != OverrideVolumetricFog ) { p.OverrideVolumetricFog = OverrideVolumetricFog; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.VolumetricFogStrength, VolumetricFogStrength ) ) { p.VolumetricFogStrength = VolumetricFogStrength; changed = true; }
		if ( BgsSheetSync.ColorChanged( p.VolumetricFogColor, VolumetricFogColor ) ) { p.VolumetricFogColor = BgsColorData.FromColor( VolumetricFogColor ); changed = true; }
		if ( BgsSheetSync.FloatChanged( p.VolumetricFogGlobalScale, VolumetricFogGlobalScale ) ) { p.VolumetricFogGlobalScale = VolumetricFogGlobalScale; changed = true; }

		return changed;
	}
}

public sealed class BgsShadowsQualitySheet
{
	[Property, ToggleGroup( nameof( OverrideAmbientOcclusion ), Label = "Ambient Occlusion (SSAO — Live)" )]
	public bool OverrideAmbientOcclusion { get; set; }

	[Property, Group( nameof( OverrideAmbientOcclusion ) ), Title( "AO Intensity (0 = Disable Map AO)" ), Range( 0f, 2f ), Step( 0.02f )]
	public float AoIntensity { get; set; }

	[Property, Group( nameof( OverrideAmbientOcclusion ) ), Title( "AO Radius" ), Range( 8, 512 )]
	public int AoRadius { get; set; }

	[Property, Group( nameof( OverrideAmbientOcclusion ) ), Title( "Falloff Range" ), Range( 0.05f, 1f ), Step( 0.02f )]
	public float AoFalloffRange { get; set; }

	[Property, Group( nameof( OverrideAmbientOcclusion ) ), Title( "Thin Compensation" ), Range( 0f, 5f ), Step( 0.1f )]
	public float AoThinCompensation { get; set; }

	[Property, ToggleGroup( nameof( OverrideEngineQuality ), Label = "Shadows & Performance (Live)" )]
	public bool OverrideEngineQuality { get; set; }

	[Property, Group( nameof( OverrideEngineQuality ) ), Title( "Shadow Quality Preset (0=Off .. 4=Ultra)" ), Range( 0, 4 )]
	public int ShadowQualityLevel { get; set; }

	[Property, Group( nameof( OverrideEngineQuality ) ), Title( "Sun Shadows (CSM)" )]
	public bool CsmEnabled { get; set; }

	[Property, Group( nameof( OverrideEngineQuality ) ), Title( "Sun Shadow Cascades (capped by Video Settings)" ), Range( 1, 4 )]
	public int CsmMaxCascades { get; set; }

	[Property, Group( nameof( OverrideEngineQuality ) ), Title( "Contact Shadows" )]
	public bool ContactShadowsEnabled { get; set; }

	[Property, Group( nameof( OverrideEngineQuality ) ), Title( "Near Shadow Focus (Cascade Split)" ), Range( 0f, 1f ), Step( 0.02f )]
	public float ShadowCascadeSplitRatio { get; set; }

	[Property, Group( nameof( OverrideEngineQuality ) ), Title( "Shadow Bias (0 = Map Default)" ), Range( 0f, 0.02f ), Step( 0.0005f )]
	public float ShadowBias { get; set; }

	[Property, Group( nameof( OverrideEngineQuality ) ), Title( "Realtime Static Map Shadows" )]
	public bool IncludeStaticShadowCasters { get; set; }

	[Property, Group( nameof( OverrideEngineQuality ) ), Title( "Local Light Shadows" )]
	public bool LocalShadowsEnabled { get; set; }

	[Property, Group( nameof( OverrideEngineQuality ) ), Title( "Max Local Shadow Lights" ), Range( 0, 256 )]
	public int MaxShadowLights { get; set; }

	[Property, Group( nameof( OverrideEngineQuality ) ), Title( "Disable Envmap Probes (Max FPS)" )]
	public bool SimpleEnvMaps { get; set; }

	[Property, Group( nameof( OverrideEngineQuality ) ), Title( "Global Bloom (Scene + Studio)" )]
	public bool GlobalBloomEnabled { get; set; }

	public void LoadFrom( BgsGraphicsProfile p )
	{
		if ( p == null ) return;
		OverrideAmbientOcclusion = p.OverrideAmbientOcclusion;
		AoIntensity = p.AoIntensity;
		AoRadius = p.AoRadius;
		AoFalloffRange = p.AoFalloffRange;
		AoThinCompensation = p.AoThinCompensation;
		OverrideEngineQuality = p.OverrideEngineQuality;
		ShadowQualityLevel = p.ShadowQualityLevel;
		CsmEnabled = p.CsmEnabled;
		CsmMaxCascades = p.CsmMaxCascades;
		ContactShadowsEnabled = p.ContactShadowsEnabled;
		ShadowCascadeSplitRatio = p.ShadowCascadeSplitRatio;
		ShadowBias = p.ShadowBias;
		IncludeStaticShadowCasters = p.IncludeStaticShadowCasters;
		LocalShadowsEnabled = p.LocalShadowsEnabled;
		MaxShadowLights = p.MaxShadowLights;
		SimpleEnvMaps = p.SimpleEnvMaps;
		GlobalBloomEnabled = p.GlobalBloomEnabled;
	}

	public bool SyncTo( BgsGraphicsProfile p )
	{
		if ( p == null ) return false;
		bool changed = false;

		if ( p.OverrideAmbientOcclusion != OverrideAmbientOcclusion ) { p.OverrideAmbientOcclusion = OverrideAmbientOcclusion; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.AoIntensity, AoIntensity ) ) { p.AoIntensity = AoIntensity; changed = true; }
		if ( p.AoRadius != AoRadius ) { p.AoRadius = AoRadius; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.AoFalloffRange, AoFalloffRange ) ) { p.AoFalloffRange = AoFalloffRange; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.AoThinCompensation, AoThinCompensation ) ) { p.AoThinCompensation = AoThinCompensation; changed = true; }

		if ( p.OverrideEngineQuality != OverrideEngineQuality ) { p.OverrideEngineQuality = OverrideEngineQuality; changed = true; }
		if ( p.ShadowQualityLevel != ShadowQualityLevel ) { p.ShadowQualityLevel = ShadowQualityLevel; changed = true; }
		if ( p.CsmEnabled != CsmEnabled ) { p.CsmEnabled = CsmEnabled; p.SunShadows = CsmEnabled; changed = true; }
		if ( p.CsmMaxCascades != CsmMaxCascades ) { p.CsmMaxCascades = CsmMaxCascades; p.SunShadowCascades = CsmMaxCascades; changed = true; }
		if ( p.ContactShadowsEnabled != ContactShadowsEnabled ) { p.ContactShadowsEnabled = ContactShadowsEnabled; p.SunContactShadows = ContactShadowsEnabled; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.ShadowCascadeSplitRatio, ShadowCascadeSplitRatio ) ) { p.ShadowCascadeSplitRatio = ShadowCascadeSplitRatio; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.ShadowBias, ShadowBias ) ) { p.ShadowBias = ShadowBias; changed = true; }
		if ( p.IncludeStaticShadowCasters != IncludeStaticShadowCasters ) { p.IncludeStaticShadowCasters = IncludeStaticShadowCasters; changed = true; }
		if ( p.LocalShadowsEnabled != LocalShadowsEnabled ) { p.LocalShadowsEnabled = LocalShadowsEnabled; changed = true; }
		if ( p.MaxShadowLights != MaxShadowLights ) { p.MaxShadowLights = MaxShadowLights; changed = true; }
		if ( p.SimpleEnvMaps != SimpleEnvMaps ) { p.SimpleEnvMaps = SimpleEnvMaps; changed = true; }
		if ( p.GlobalBloomEnabled != GlobalBloomEnabled ) { p.GlobalBloomEnabled = GlobalBloomEnabled; changed = true; }

		return changed;
	}
}

public sealed class BgsCustomShadersSheet
{
	[Property, ToggleGroup( nameof( CinematicShaderEnabled ), Label = "Cinematic Grade & Letterbox" )]
	public bool CinematicShaderEnabled { get; set; }

	[Property, Group( nameof( CinematicShaderEnabled ) ), Title( "Strength" ), Range( 0f, 1f ), Step( 0.01f )]
	public float CinematicStrength { get; set; }

	[Property, Group( nameof( CinematicShaderEnabled ) ), Title( "Lift (Shadows)" )]
	public Color LiftColor { get; set; }

	[Property, Group( nameof( CinematicShaderEnabled ) ), Title( "Gamma (Midtones)" )]
	public Color GammaColor { get; set; }

	[Property, Group( nameof( CinematicShaderEnabled ) ), Title( "Gain (Highlights)" )]
	public Color GainColor { get; set; }

	[Property, Group( nameof( CinematicShaderEnabled ) ), Title( "Smart Vibrance" ), Range( -1f, 1.5f ), Step( 0.02f )]
	public float Vibrance { get; set; }

	[Property, Group( nameof( CinematicShaderEnabled ) ), Title( "Filmic Halation" ), Range( 0f, 1.5f ), Step( 0.02f )]
	public float Halation { get; set; }

	[Property, Group( nameof( CinematicShaderEnabled ) ), Title( "Letterbox Aspect" )]
	public BgsLetterboxMode LetterboxMode { get; set; }

	[Property, ToggleGroup( nameof( StylizedShaderEnabled ), Label = "Stylized Anime / Comic Outlines" )]
	public bool StylizedShaderEnabled { get; set; }

	[Property, Group( nameof( StylizedShaderEnabled ) ), Title( "Strength" ), Range( 0f, 1f ), Step( 0.01f )]
	public float StylizedStrength { get; set; }

	[Property, Group( nameof( StylizedShaderEnabled ) ), Title( "Outline Strength" ), Range( 0f, 1f ), Step( 0.01f )]
	public float OutlineStrength { get; set; }

	[Property, Group( nameof( StylizedShaderEnabled ) ), Title( "Outline Thickness" ), Range( 0.5f, 4f ), Step( 0.05f )]
	public float OutlineThickness { get; set; }

	[Property, Group( nameof( StylizedShaderEnabled ) ), Title( "Depth Sensitivity" ), Range( 0.2f, 5f ), Step( 0.05f )]
	public float OutlineDepthSensitivity { get; set; }

	[Property, Group( nameof( StylizedShaderEnabled ) ), Title( "Outline Ink Color" )]
	public Color OutlineColor { get; set; }

	[Property, Group( nameof( StylizedShaderEnabled ) ), Title( "Cel Quantize Levels (0=Off)" ), Range( 0f, 24f ), Step( 1f )]
	public float ColorQuantizeSteps { get; set; }

	[Property, ToggleGroup( nameof( RetroShaderEnabled ), Label = "Retro CRT / PS1 / VHS" )]
	public bool RetroShaderEnabled { get; set; }

	[Property, Group( nameof( RetroShaderEnabled ) ), Title( "Strength" ), Range( 0f, 1f ), Step( 0.01f )]
	public float RetroStrength { get; set; }

	[Property, Group( nameof( RetroShaderEnabled ) ), Title( "CRT Curvature" ), Range( 0f, 0.5f ), Step( 0.01f )]
	public float CrtCurvature { get; set; }

	[Property, Group( nameof( RetroShaderEnabled ) ), Title( "Scanlines" ), Range( 0f, 1f ), Step( 0.01f )]
	public float CrtScanlines { get; set; }

	[Property, Group( nameof( RetroShaderEnabled ) ), Title( "RGB Phosphor Mask" ), Range( 0f, 1f ), Step( 0.01f )]
	public float CrtPhosphorMask { get; set; }

	[Property, Group( nameof( RetroShaderEnabled ) ), Title( "Bayer Dither" ), Range( 0f, 1f ), Step( 0.01f )]
	public float DitherStrength { get; set; }

	[Property, Group( nameof( RetroShaderEnabled ) ), Title( "Color Bit Depth" ), Range( 2, 8 )]
	public int ColorBitDepth { get; set; }

	[Property, Group( nameof( RetroShaderEnabled ) ), Title( "VHS Jitter" ), Range( 0f, 1f ), Step( 0.01f )]
	public float VhsJitter { get; set; }

	[Property, ToggleGroup( nameof( VisionShaderEnabled ), Label = "Tactical Vision (NVG / Thermal)" )]
	public bool VisionShaderEnabled { get; set; }

	[Property, Group( nameof( VisionShaderEnabled ) ), Title( "Vision Mode" )]
	public BgsVisionMode VisionMode { get; set; }

	[Property, Group( nameof( VisionShaderEnabled ) ), Title( "Strength" ), Range( 0f, 1f ), Step( 0.01f )]
	public float VisionStrength { get; set; }

	[Property, Group( nameof( VisionShaderEnabled ) ), Title( "Amplification Gain" ), Range( 0.5f, 6f ), Step( 0.1f )]
	public float VisionGain { get; set; }

	[Property, Group( nameof( VisionShaderEnabled ) ), Title( "Sensor Noise" ), Range( 0f, 0.6f ), Step( 0.01f )]
	public float VisionNoise { get; set; }

	[Property, ToggleGroup( nameof( BodycamShaderEnabled ), Label = "Bodycam / Unrecord Lens & CMOS" )]
	public bool BodycamShaderEnabled { get; set; }

	[Property, Group( nameof( BodycamShaderEnabled ) ), Title( "Strength" ), Range( 0f, 1f ), Step( 0.01f )]
	public float BodycamStrength { get; set; }

	[Property, Group( nameof( BodycamShaderEnabled ) ), Title( "Fisheye Lens Curve" ), Range( 0f, 0.75f ), Step( 0.01f )]
	public float BodycamFisheye { get; set; }

	[Property, Group( nameof( BodycamShaderEnabled ) ), Title( "Edge Chromatic Fringe" ), Range( 0f, 1.5f ), Step( 0.02f )]
	public float BodycamEdgeCA { get; set; }

	[Property, Group( nameof( BodycamShaderEnabled ) ), Title( "CMOS Shadow ISO Noise" ), Range( 0f, 1f ), Step( 0.01f )]
	public float BodycamSensorNoise { get; set; }

	[Property, Group( nameof( BodycamShaderEnabled ) ), Title( "Highlight Blowout" ), Range( 0f, 1.2f ), Step( 0.02f )]
	public float BodycamHighlightClip { get; set; }

	[Property, Group( nameof( BodycamShaderEnabled ) ), Title( "Lens Hood Vignette" ), Range( 0f, 1f ), Step( 0.01f )]
	public float BodycamLensVignette { get; set; }

	[Property, Group( nameof( BodycamShaderEnabled ) ), Title( "Live REC / Timestamp OSD" )]
	public bool BodycamHudOverlay { get; set; }

	public void LoadFrom( BgsGraphicsProfile p )
	{
		if ( p == null ) return;
		CinematicShaderEnabled = p.CinematicShaderEnabled;
		CinematicStrength = p.CinematicStrength;
		LiftColor = p.LiftColor.ToColor();
		GammaColor = p.GammaColor.ToColor();
		GainColor = p.GainColor.ToColor();
		Vibrance = p.Vibrance;
		Halation = p.Halation;
		LetterboxMode = p.LetterboxMode;
		StylizedShaderEnabled = p.StylizedShaderEnabled;
		StylizedStrength = p.StylizedStrength;
		OutlineStrength = p.OutlineStrength;
		OutlineThickness = p.OutlineThickness;
		OutlineDepthSensitivity = p.OutlineDepthSensitivity;
		OutlineColor = p.OutlineColor.ToColor();
		ColorQuantizeSteps = p.ColorQuantizeSteps;
		RetroShaderEnabled = p.RetroShaderEnabled;
		RetroStrength = p.RetroStrength;
		CrtCurvature = p.CrtCurvature;
		CrtScanlines = p.CrtScanlines;
		CrtPhosphorMask = p.CrtPhosphorMask;
		DitherStrength = p.DitherStrength;
		ColorBitDepth = p.ColorBitDepth;
		VhsJitter = p.VhsJitter;
		VisionShaderEnabled = p.VisionShaderEnabled;
		VisionMode = p.VisionMode;
		VisionStrength = p.VisionStrength;
		VisionGain = p.VisionGain;
		VisionNoise = p.VisionNoise;
		BodycamShaderEnabled = p.BodycamShaderEnabled;
		BodycamStrength = p.BodycamStrength;
		BodycamFisheye = p.BodycamFisheye;
		BodycamEdgeCA = p.BodycamEdgeCA;
		BodycamSensorNoise = p.BodycamSensorNoise;
		BodycamHighlightClip = p.BodycamHighlightClip;
		BodycamLensVignette = p.BodycamLensVignette;
		BodycamHudOverlay = p.BodycamHudOverlay;
	}

	public bool SyncTo( BgsGraphicsProfile p )
	{
		if ( p == null ) return false;
		bool changed = false;

		if ( p.CinematicShaderEnabled != CinematicShaderEnabled ) { p.CinematicShaderEnabled = CinematicShaderEnabled; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.CinematicStrength, CinematicStrength ) ) { p.CinematicStrength = CinematicStrength; changed = true; }
		if ( BgsSheetSync.ColorChanged( p.LiftColor, LiftColor ) ) { p.LiftColor = BgsColorData.FromColor( LiftColor ); changed = true; }
		if ( BgsSheetSync.ColorChanged( p.GammaColor, GammaColor ) ) { p.GammaColor = BgsColorData.FromColor( GammaColor ); changed = true; }
		if ( BgsSheetSync.ColorChanged( p.GainColor, GainColor ) ) { p.GainColor = BgsColorData.FromColor( GainColor ); changed = true; }
		if ( BgsSheetSync.FloatChanged( p.Vibrance, Vibrance ) ) { p.Vibrance = Vibrance; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.Halation, Halation ) ) { p.Halation = Halation; changed = true; }
		if ( p.LetterboxMode != LetterboxMode ) { p.LetterboxMode = LetterboxMode; changed = true; }

		if ( p.StylizedShaderEnabled != StylizedShaderEnabled ) { p.StylizedShaderEnabled = StylizedShaderEnabled; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.StylizedStrength, StylizedStrength ) ) { p.StylizedStrength = StylizedStrength; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.OutlineStrength, OutlineStrength ) ) { p.OutlineStrength = OutlineStrength; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.OutlineThickness, OutlineThickness ) ) { p.OutlineThickness = OutlineThickness; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.OutlineDepthSensitivity, OutlineDepthSensitivity ) ) { p.OutlineDepthSensitivity = OutlineDepthSensitivity; changed = true; }
		if ( BgsSheetSync.ColorChanged( p.OutlineColor, OutlineColor ) ) { p.OutlineColor = BgsColorData.FromColor( OutlineColor ); changed = true; }
		if ( BgsSheetSync.FloatChanged( p.ColorQuantizeSteps, ColorQuantizeSteps ) ) { p.ColorQuantizeSteps = ColorQuantizeSteps; changed = true; }

		if ( p.RetroShaderEnabled != RetroShaderEnabled ) { p.RetroShaderEnabled = RetroShaderEnabled; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.RetroStrength, RetroStrength ) ) { p.RetroStrength = RetroStrength; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.CrtCurvature, CrtCurvature ) ) { p.CrtCurvature = CrtCurvature; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.CrtScanlines, CrtScanlines ) ) { p.CrtScanlines = CrtScanlines; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.CrtPhosphorMask, CrtPhosphorMask ) ) { p.CrtPhosphorMask = CrtPhosphorMask; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.DitherStrength, DitherStrength ) ) { p.DitherStrength = DitherStrength; changed = true; }
		if ( p.ColorBitDepth != ColorBitDepth ) { p.ColorBitDepth = ColorBitDepth; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.VhsJitter, VhsJitter ) ) { p.VhsJitter = VhsJitter; changed = true; }

		if ( p.VisionShaderEnabled != VisionShaderEnabled ) { p.VisionShaderEnabled = VisionShaderEnabled; changed = true; }
		if ( p.VisionMode != VisionMode ) { p.VisionMode = VisionMode; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.VisionStrength, VisionStrength ) ) { p.VisionStrength = VisionStrength; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.VisionGain, VisionGain ) ) { p.VisionGain = VisionGain; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.VisionNoise, VisionNoise ) ) { p.VisionNoise = VisionNoise; changed = true; }

		if ( p.BodycamShaderEnabled != BodycamShaderEnabled ) { p.BodycamShaderEnabled = BodycamShaderEnabled; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.BodycamStrength, BodycamStrength ) ) { p.BodycamStrength = BodycamStrength; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.BodycamFisheye, BodycamFisheye ) ) { p.BodycamFisheye = BodycamFisheye; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.BodycamEdgeCA, BodycamEdgeCA ) ) { p.BodycamEdgeCA = BodycamEdgeCA; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.BodycamSensorNoise, BodycamSensorNoise ) ) { p.BodycamSensorNoise = BodycamSensorNoise; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.BodycamHighlightClip, BodycamHighlightClip ) ) { p.BodycamHighlightClip = BodycamHighlightClip; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.BodycamLensVignette, BodycamLensVignette ) ) { p.BodycamLensVignette = BodycamLensVignette; changed = true; }
		if ( p.BodycamHudOverlay != BodycamHudOverlay ) { p.BodycamHudOverlay = BodycamHudOverlay; changed = true; }

		return changed;
	}
}

public sealed class BgsCameraDebugSheet
{
	[Property, ToggleGroup( nameof( OverrideCamera ), Label = "Camera Pipeline Override" )]
	public bool OverrideCamera { get; set; }

	[Property, Group( nameof( OverrideCamera ) ), Title( "Override Field of View" )]
	public bool OverrideFov { get; set; }

	[Property, Group( nameof( OverrideCamera ) ), Title( "Field of View (FOV)" ), Range( 40f, 135f ), Step( 1f ) ]
	public float FieldOfView { get; set; }

	[Property, Group( nameof( OverrideCamera ) ), Title( "Override Clip Planes (ZNear/ZFar)" )]
	public bool OverrideClipPlanes { get; set; }

	[Property, Group( nameof( OverrideCamera ) ), Title( "Near Clip (ZNear)" ), Range( 1f, 64f ), Step( 1f )]
	public float ZNear { get; set; }

	[Property, Group( nameof( OverrideCamera ) ), Title( "Draw Distance (ZFar)" ), Range( 1000f, 80000f ), Step( 500f )]
	public float ZFar { get; set; }

	[Property, Group( nameof( OverrideCamera ) ), Title( "Enable Post-Processing" )]
	public bool EnablePostProcessing { get; set; }


	[Property, Group( nameof( OverrideCamera ) ), Title( "Disable Camera Anti-Aliasing" )]
	public bool DisableAntiAliasing { get; set; }

	[Property, Group( nameof( OverrideCamera ) ), Title( "Override Void Background Color" )]
	public bool OverrideBackgroundColor { get; set; }

	[Property, Group( nameof( OverrideCamera ) ), Title( "Background Color" ) ]
	public Color CameraBackgroundColor { get; set; }

	[Hide]
	public bool DebugAllowed { get; set; }

	[Property, Group( "Borealis Renderer Inspector" ), Title( "Debug Visualization Mode (Solo / sv_cheats)" ) ]
	public SceneCameraDebugMode DebugMode { get; set; }

	[Property, Group( "Borealis Renderer Inspector" ), Title( "Wireframe View (Solo / sv_cheats)" ) ]
	public bool WireframeMode { get; set; }

	[Property, Group( "Borealis Renderer Inspector" ), Title( "Performance Telemetry HUD" )]
	public bool ShowPerformanceHud { get; set; }

	public void LoadFrom( BgsGraphicsProfile p, BgsStudioConfigFile cfg )
	{
		if ( p == null ) return;
		OverrideCamera = p.OverrideCamera;
		OverrideFov = p.OverrideFov;
		FieldOfView = p.FieldOfView;
		OverrideClipPlanes = p.OverrideClipPlanes;
		ZNear = p.ZNear;
		ZFar = p.ZFar;
		EnablePostProcessing = p.EnablePostProcessing;
		DisableAntiAliasing = p.DisableAntiAliasing;
		OverrideBackgroundColor = p.OverrideBackgroundColor;
		CameraBackgroundColor = p.CameraBackgroundColor.ToColor();
		DebugAllowed = BgsCameraOverride.CanUseDebugModes();
		DebugMode = p.DebugMode;
		WireframeMode = p.WireframeMode;
		ShowPerformanceHud = cfg != null && cfg.ShowPerformanceHud;
	}

	public bool SyncTo( BgsGraphicsProfile p, BgsStudioConfigFile cfg )
	{
		if ( p == null ) return false;
		bool changed = false;

		if ( p.OverrideCamera != OverrideCamera ) { p.OverrideCamera = OverrideCamera; changed = true; }
		if ( p.OverrideFov != OverrideFov ) { p.OverrideFov = OverrideFov; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.FieldOfView, FieldOfView ) ) { p.FieldOfView = FieldOfView; changed = true; }
		if ( p.OverrideClipPlanes != OverrideClipPlanes ) { p.OverrideClipPlanes = OverrideClipPlanes; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.ZNear, ZNear ) ) { p.ZNear = ZNear; changed = true; }
		if ( BgsSheetSync.FloatChanged( p.ZFar, ZFar ) ) { p.ZFar = ZFar; changed = true; }
		if ( p.EnablePostProcessing != EnablePostProcessing ) { p.EnablePostProcessing = EnablePostProcessing; changed = true; }
		if ( p.DisableAntiAliasing != DisableAntiAliasing ) { p.DisableAntiAliasing = DisableAntiAliasing; changed = true; }
		if ( p.OverrideBackgroundColor != OverrideBackgroundColor ) { p.OverrideBackgroundColor = OverrideBackgroundColor; changed = true; }
		if ( BgsSheetSync.ColorChanged( p.CameraBackgroundColor, CameraBackgroundColor ) ) { p.CameraBackgroundColor = BgsColorData.FromColor( CameraBackgroundColor ); changed = true; }

		if ( p.DebugMode != DebugMode )
		{
			p.OverrideCamera = true;
			OverrideCamera = true;
			p.DebugMode = DebugMode;
			changed = true;
		}
		if ( p.WireframeMode != WireframeMode )
		{
			p.OverrideCamera = true;
			OverrideCamera = true;
			p.WireframeMode = WireframeMode;
			changed = true;
		}

		if ( cfg != null && cfg.ShowPerformanceHud != ShowPerformanceHud )
		{
			cfg.ShowPerformanceHud = ShowPerformanceHud;
			BgsPresetStorage.SaveConfig( cfg );
			changed = true;
		}

		return changed;
	}
}
