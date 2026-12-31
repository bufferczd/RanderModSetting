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
		s.MarkDirty();
	}

	public static void Toggle()
	{
		var s = BgsGraphicsStudioSystem.GetCurrent();
		if ( s == null ) return;
		s.FloatingWindowOpen = !s.FloatingWindowOpen;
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

	private BgsCinematicEffect _cinematicEffect;
	private BgsStylizedEffect _stylizedEffect;
	private BgsRetroEffect _retroEffect;
	private BgsVisionEffect _visionEffect;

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

	/// <summary>
	/// Resolves #key phrases through the public Game.Language API (avoiding Sandbox's internal LocalizedText).
	/// </summary>
	public static string ResolvePhrase( string key, string fallback )
	{
		if ( string.IsNullOrWhiteSpace( key ) ) return fallback ?? "";
		string clean = key.StartsWith( "#" ) ? key.Substring( 1 ) : key;
		var phrase = ((string)null);
		if ( !string.IsNullOrEmpty( phrase ) && phrase != clean && phrase != key )
			return phrase;
		return fallback ?? clean;
	}

	public bool IsArabicUi()
	{
		if ( Config.UiLanguageOverride == "ar" ) return true;
		if ( Config.UiLanguageOverride == "en" ) return false;
		var code = ((string)null) ?? "en";
		return code.StartsWith( "ar", StringComparison.OrdinalIgnoreCase );
	}

	public string Localize( string key, string enFallback, string arFallback )
	{
		if ( Config.UiLanguageOverride == "ar" ) return arFallback;
		if ( Config.UiLanguageOverride == "en" ) return enFallback;

		var phrase = ((string)null);
		if ( !string.IsNullOrEmpty( phrase ) && phrase != key )
			return phrase;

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

		_cameraOverride = CreateScriptComp( _root, "BgsCameraOverride", true ) as BgsCameraOverride;
		if ( _cameraOverride.IsValid() ) _cameraOverride.Studio = this;

		_menuBar = CreateScriptComp( _root, "BgsMenuBarComponent", true ) as BgsMenuBarComponent;
		if ( _menuBar.IsValid() ) _menuBar.Studio = this;

		EnsureHudOverlay();
	}

	private void EnsureHudOverlay()
	{
		var screen = Scene.GetAllComponents<ScreenPanel>().FirstOrDefault( x => x.IsValid() );
		if ( !screen.IsValid() ) return;

		foreach ( var pc in screen.GameObject.Components.GetAll<PanelComponent>( FindMode.EverythingInSelf ) )
		{
			var existing = pc as BgsPerformanceHudComponent;
			if ( existing != null )
			{
				existing.Studio = this;
				return;
			}
		}

		var hud = CreateScriptComp( screen.GameObject, "BgsPerformanceHudComponent", true ) as BgsPerformanceHudComponent;
		if ( hud.IsValid() ) hud.Studio = this;
	}

	private void HandleHotkeys()
	{
		// F7 toggles the standalone floating Borealis Graphics Studio window anytime
		if ( Input.Keyboard.Pressed( "F7" ) )
		{
			FloatingWindowOpen = !FloatingWindowOpen;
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
			MarkDirty();
		}
	}

	private void OnStartUpdate()
	{
		if ( Scene == null || Scene.IsEditor ) return;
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
			Snapshot.RestoreAmbientAndSky();
			Snapshot.RestoreIndirectVolumes();
			Snapshot.RestoreEnvmapProbes();
			Snapshot.RestoreVolumetricFog();
			Snapshot.RestoreConVars();
			_atmosphere.ResetTracking();
			_lastAppliedConVarHash = 0;
			ActivePassCount = 0;
		}
		else
		{
			var p = EffectiveProfile;
			ApplyPostProcessComponents( p );
			if ( Time.Now >= _nextLightSyncTime ) { _nextLightSyncTime = Time.Now + 0.5f; Snapshot.SyncSceneLights( Scene ); }
			_atmosphere.Apply( p, Snapshot, Config.LockMapLighting, Time.Delta, Scene );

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
		if ( Scene == null || Scene.IsEditor ) return;

		// Keep HUD attached if ScreenPanel spawned after first tick
		EnsureHudOverlay();

		// Update split-screen before/after comparator
		bool photoActive = IsPhotoModeActive( Scene );
		_splitCompare.SplitPosition = SplitPosition;
		_splitCompare.Update( Scene.Camera, SplitCompareEnabled && !PreviewOriginalMap && !photoActive );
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

		// 2. Bloom
		_bloom.Enabled = p.OverrideBloom && p.BloomStrength > 0.001f;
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
			_colorAdjustments.Contrast = p.Contrast;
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

		// 13. Ambient Occlusion (SSAO)
		_ambientOcclusion.Enabled = p.OverrideAmbientOcclusion && p.AoIntensity > 0.001f;
		if ( _ambientOcclusion.Enabled )
		{
			_ambientOcclusion.Intensity = p.AoIntensity;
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

		ActivePassCount = passes;
	}

	private void UpdateTelemetry()
	{
		float dt = MathF.Max( Time.Delta, 0.0001f );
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
