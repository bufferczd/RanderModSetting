using System;
using System.Collections.Generic;
using Sandbox;
using Sandbox.Rendering;

public enum BgsPresetCategory
{
	Realism,
	Performance,
	Atmosphere,
	Cinematic,
	Stylized,
	Studio,
	Custom
}

public enum BgsLetterboxMode
{
	Off = 0,
	Cinema185 = 1,
	Scope235 = 2,
	Anamorphic239 = 3,
	Classic43 = 4
}

public enum BgsVisionMode
{
	Off = 0,
	NightVision = 1,
	Thermal = 2
}

public enum BgsSsrMode
{
	Off = 0,
	Sixteenth = 4,
	Quarter = 2,
	FullRes = 1
}

/// <summary>
/// Serializable RGBA color DTO so System.Text.Json works cleanly inside .csx scripts.
/// </summary>
public sealed class BgsColorData
{
	public float R { get; set; } = 1f;
	public float G { get; set; } = 1f;
	public float B { get; set; } = 1f;
	public float A { get; set; } = 1f;

	public BgsColorData() { }

	public BgsColorData( float r, float g, float b, float a = 1f )
	{
		R = r; G = g; B = b; A = a;
	}

	public static BgsColorData FromColor( Color c ) => new BgsColorData( c.r, c.g, c.b, c.a );
	public Color ToColor() => new Color( R, G, B, A );
	public Vector3 ToVector3() => new Vector3( R, G, B );
	public Vector4 ToVector4() => new Vector4( R, G, B, A );

	public BgsColorData Clone() => new BgsColorData( R, G, B, A );

	public static BgsColorData Lerp( BgsColorData a, BgsColorData b, float t )
	{
		if ( a == null ) a = new BgsColorData();
		if ( b == null ) b = new BgsColorData();
		return new BgsColorData(
			a.R + (b.R - a.R) * t,
			a.G + (b.G - a.G) * t,
			a.B + (b.B - a.B) * t,
			a.A + (b.A - a.A) * t
		);
	}
}

public sealed class BgsVec3Data
{
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }

	public BgsVec3Data() { }
	public BgsVec3Data( float x, float y, float z ) { X = x; Y = y; Z = z; }
	public static BgsVec3Data FromVector3( Vector3 v ) => new BgsVec3Data( v.x, v.y, v.z );
	public Vector3 ToVector3() => new Vector3( X, Y, Z );
	public BgsVec3Data Clone() => new BgsVec3Data( X, Y, Z );

	public static BgsVec3Data Lerp( BgsVec3Data a, BgsVec3Data b, float t )
	{
		if ( a == null ) a = new BgsVec3Data();
		if ( b == null ) b = new BgsVec3Data();
		return new BgsVec3Data(
			a.X + (b.X - a.X) * t,
			a.Y + (b.Y - a.Y) * t,
			a.Z + (b.Z - a.Z) * t
		);
	}
}

/// <summary>
/// Complete, versioned graphics configuration covering all 8 Borealis Graphics Studio modules.
/// </summary>
public sealed class BgsGraphicsProfile
{
	public int SchemaVersion { get; set; } = 1;
	public string PresetId { get; set; } = "map_default";
	public string Name { get; set; } = "Map Default";

	// --- Module 1: Tonemapping & Exposure ---
	public bool OverrideTonemapping { get; set; } = false;
	public Tonemapping.TonemappingMode TonemapMode { get; set; } = Tonemapping.TonemappingMode.AgX;
	public Tonemapping.ExposureColorSpaceEnum ExposureMethod { get; set; } = Tonemapping.ExposureColorSpaceEnum.RGB;
	public bool AutoExposureEnabled { get; set; } = true;
	public float MinimumExposure { get; set; } = 1.0f;
	public float MaximumExposure { get; set; } = 3.0f;
	public float ExposureCompensation { get; set; } = 0.0f;
	public float ExposureRate { get; set; } = 1.0f;

	// --- Module 2: Bloom, Color Adjustments & Color Grading ---
	public bool OverrideBloom { get; set; } = false;
	public SceneCamera.BloomAccessor.BloomMode BloomMode { get; set; } = SceneCamera.BloomAccessor.BloomMode.Screen;
	public float BloomStrength { get; set; } = 0.65f;
	public float BloomThreshold { get; set; } = 1.05f;
	public float BloomSoftKnee { get; set; } = 0.55f;
	public float BloomScatter { get; set; } = 0.68f;
	public float BloomSaturation { get; set; } = 1.0f;
	public BgsColorData BloomTint { get; set; } = new BgsColorData( 1f, 1f, 1f, 1f );

	public bool OverrideColorAdjustments { get; set; } = false;
	public float ColorBlend { get; set; } = 1.0f;
	public float Saturation { get; set; } = 1.0f;
	public float HueRotate { get; set; } = 0.0f;
	public float Brightness { get; set; } = 1.0f;
	public float Contrast { get; set; } = 1.0f;

	public bool OverrideColorGrading { get; set; } = false;
	public ColorGrading.GradingType GradingMethod { get; set; } = ColorGrading.GradingType.TemperatureControl;
	public float ColorTempK { get; set; } = 6500.0f;
	public float GradingBlendFactor { get; set; } = 1.0f;

	// --- Module 3: Lens, DoF, Motion, Film & Detail ---
	public bool OverrideDepthOfField { get; set; } = false;
	public bool DofAutoFocus { get; set; } = true;
	public float DofAutoFocusSpeed { get; set; } = 8.0f;
	public float DofBlurSize { get; set; } = 16.0f;
	public float DofFocalDistance { get; set; } = 220.0f;
	public float DofFocusRange { get; set; } = 600.0f;
	public bool DofFrontBlur { get; set; } = false;
	public bool DofBackBlur { get; set; } = true;
	public int DofBladeCount { get; set; } = 7;
	public float DofBladeRoundness { get; set; } = 0.25f;
	public float DofBladeRotation { get; set; } = 0.0f;
	public float DofAnamorphicRatio { get; set; } = 1.0f;

	public bool OverrideMotionBlur { get; set; } = false;
	public float MotionBlurScale { get; set; } = 0.0f;

	public bool OverrideVignette { get; set; } = false;
	public BgsColorData VignetteColor { get; set; } = new BgsColorData( 0f, 0f, 0f, 1f );
	public float VignetteIntensity { get; set; } = 0.25f;
	public float VignetteSmoothness { get; set; } = 0.7f;
	public float VignetteRoundness { get; set; } = 1.0f;

	public bool OverrideChromaticAberration { get; set; } = false;
	public float ChromaticScale { get; set; } = 0.15f;
	public BgsVec3Data ChromaticOffset { get; set; } = new BgsVec3Data( 6f, 2f, 4f );

	public bool OverrideFilmGrain { get; set; } = false;
	public float FilmGrainIntensity { get; set; } = 0.08f;
	public float FilmGrainResponse { get; set; } = 0.5f;

	public bool OverrideSharpen { get; set; } = false;
	public float SharpenScale { get; set; } = 0.6f;
	public float SharpenTexelSize { get; set; } = 1.0f;

	public bool OverrideBlur { get; set; } = false;
	public float BlurSize { get; set; } = 0.0f;

	public bool OverridePixelate { get; set; } = false;
	public float PixelateScale { get; set; } = 0.0f;

	// --- Module 4: SSAO, Scene Lighting, Sky, DDGI & Borealis Quality ConVars ---
	public bool OverrideAmbientOcclusion { get; set; } = false;
	public float AoIntensity { get; set; } = 0.75f;
	public int AoRadius { get; set; } = 96;
	public float AoFalloffRange { get; set; } = 0.85f;
	public float AoThinCompensation { get; set; } = 3.5f;

	public bool OverrideLighting { get; set; } = false;
	public float SunPitch { get; set; } = 42.0f;
	public float SunYaw { get; set; } = 135.0f;
	public bool SunCycleEnabled { get; set; } = false;
	public float SunCycleSpeed { get; set; } = 4.0f;
	public bool DayNightMode { get; set; } = false;
	public float TimeOfDayHours { get; set; } = 12.0f;
	public bool DayNightMoonlight { get; set; } = true;
	public bool DayNightAffectSky { get; set; } = true;
	public float SunIntensity { get; set; } = 2.0f;
	public float SunTemperatureK { get; set; } = 6500.0f;
	public BgsColorData SunColor { get; set; } = new BgsColorData( 1f, 0.98f, 0.94f, 1f );
	public BgsColorData SunSkyColor { get; set; } = new BgsColorData( 0.65f, 0.78f, 1f, 1f );
	public bool SunShadows { get; set; } = true;
	public bool SunContactShadows { get; set; } = true;
	public int SunShadowCascades { get; set; } = 3;
	public float SunShadowHardness { get; set; } = 0.5f;

	public bool OverrideAmbientAndSky { get; set; } = false;
	public BgsColorData AmbientColor { get; set; } = new BgsColorData( 0.4f, 0.44f, 0.5f, 1f );
	public BgsColorData SkyTint { get; set; } = new BgsColorData( 1f, 1f, 1f, 1f );
	public bool SkyIndirectLighting { get; set; } = true;

	public bool OverrideIndirectVolumes { get; set; } = false;
	public BgsColorData DdgiTint { get; set; } = new BgsColorData( 1f, 1f, 1f, 1f );
	public float DdgiIntensity { get; set; } = 1.0f;
	public float DdgiContrast { get; set; } = 1.0f;
	public float DdgiSaturation { get; set; } = 1.0f;

	public bool OverrideEnvmapProbes { get; set; } = false;
	public BgsColorData EnvmapTint { get; set; } = new BgsColorData( 1f, 1f, 1f, 1f );
	public bool EnvmapContactHardening { get; set; } = true;

	// --- Module 5: Atmosphere & Fog Suite ---
	public bool OverrideFog { get; set; } = false;
	public bool FogEnabled { get; set; } = true;
	public bool FogDistanceEnabled { get; set; } = true;
	public FogMode FogDistanceMode { get; set; } = FogMode.Exponential;
	public float FogStartDistance { get; set; } = 600.0f;
	public float FogEndDistance { get; set; } = 8000.0f;
	public float FogAttenuationDistance { get; set; } = 6500.0f;
	public float FogFalloffExponent { get; set; } = 1.0f;
	public float FogMaximumOpacity { get; set; } = 0.65f;
	public bool FogHeightEnabled { get; set; } = false;
	public float FogHeightOffset { get; set; } = 0.0f;
	public float FogHeightGradientLength { get; set; } = 900.0f;
	public float FogHeightExponent { get; set; } = 1.2f;
	public BgsColorData FogHeightColor { get; set; } = new BgsColorData( 0.8f, 0.85f, 0.92f, 0.35f );
	public FogColorSource FogColorSource { get; set; } = FogColorSource.SceneSky;
	public BgsColorData FogColor { get; set; } = new BgsColorData( 0.78f, 0.84f, 0.92f, 1f );
	public float FogSkyBlur { get; set; } = 0.65f;
	public bool FogSunLightingEnabled { get; set; } = true;
	public float FogSunIntensity { get; set; } = 1.1f;
	public float FogSunLobeWidth { get; set; } = 32.0f;
	public float FogSunSaturation { get; set; } = 1.0f;
	public float FogSkyAffect { get; set; } = 0.30f;

	public bool OverrideVolumetricFog { get; set; } = false;
	public float VolumetricFogStrength { get; set; } = 0.6f;
	public BgsColorData VolumetricFogColor { get; set; } = new BgsColorData( 0.9f, 0.92f, 0.96f, 1f );
	public float VolumetricFogGlobalScale { get; set; } = 1.0f;

	// --- Module 6: Borealis Managed ConVar Quality Overrides ---
	public bool OverrideEngineQuality { get; set; } = false;
	public int ShadowQualityLevel { get; set; } = 3; // 0..4 (4 = Experimental Penumbra)
	public int ShadowMaxResolution { get; set; } = 1024;
	public int CsmMaxCascades { get; set; } = 3;
	public int CsmMaxResolution { get; set; } = 2048;
	public float CsmDistance { get; set; } = 15000f;
	public bool CsmEnabled { get; set; } = true;
	public bool LocalShadowsEnabled { get; set; } = true;
	public bool ContactShadowsEnabled { get; set; } = true;
	public bool FoliageShadowsEnabled { get; set; } = true;
	public int MaxShadowLights { get; set; } = 128;
	public float ShadowCascadeSplitRatio { get; set; } = 0.75f;
	public float ShadowBias { get; set; } = 0.0f;
	public bool IncludeStaticShadowCasters { get; set; } = false;

	public float LodScale { get; set; } = 1.0f;
	public float SizeCullPercent { get; set; } = 0.25f;
	public bool RefractionBlur { get; set; } = true;
	public bool SimpleEnvMaps { get; set; } = false;

	public int AoQuality { get; set; } = 3; // 0..3
	public int AoResolutionDivisor { get; set; } = 2; // 1..8
	public int AoDenoisePasses { get; set; } = 3; // 1..3
	public BgsSsrMode SsrQuality { get; set; } = BgsSsrMode.Quarter;
	public int DofQuality { get; set; } = 3; // 0..3
	public int MotionBlurQuality { get; set; } = 2; // 0..3
	public bool GlobalBloomEnabled { get; set; } = true;

	// --- Module 7: Custom Slang Post-Process Shaders ---
	public bool CinematicShaderEnabled { get; set; } = false;
	public float CinematicStrength { get; set; } = 1.0f;
	public BgsColorData LiftColor { get; set; } = new BgsColorData( 0.5f, 0.5f, 0.5f, 1f );
	public BgsColorData GammaColor { get; set; } = new BgsColorData( 0.5f, 0.5f, 0.5f, 1f );
	public BgsColorData GainColor { get; set; } = new BgsColorData( 0.5f, 0.5f, 0.5f, 1f );
	public float Vibrance { get; set; } = 0.0f;
	public float Halation { get; set; } = 0.0f;
	public BgsLetterboxMode LetterboxMode { get; set; } = BgsLetterboxMode.Off;

	public bool StylizedShaderEnabled { get; set; } = false;
	public float StylizedStrength { get; set; } = 1.0f;
	public float OutlineStrength { get; set; } = 0.85f;
	public float OutlineThickness { get; set; } = 1.25f;
	public float OutlineDepthSensitivity { get; set; } = 1.5f;
	public BgsColorData OutlineColor { get; set; } = new BgsColorData( 0.06f, 0.06f, 0.09f, 1f );
	public float ColorQuantizeSteps { get; set; } = 0.0f; // 0 = off, 4..24 = cel levels

	public bool RetroShaderEnabled { get; set; } = false;
	public float RetroStrength { get; set; } = 1.0f;
	public float CrtCurvature { get; set; } = 0.14f;
	public float CrtScanlines { get; set; } = 0.45f;
	public float CrtPhosphorMask { get; set; } = 0.25f;
	public float DitherStrength { get; set; } = 0.55f;
	public int ColorBitDepth { get; set; } = 5; // 2..8 bits per channel
	public float VhsJitter { get; set; } = 0.2f;

	public bool VisionShaderEnabled { get; set; } = false;
	public BgsVisionMode VisionMode { get; set; } = BgsVisionMode.Off;
	public float VisionStrength { get; set; } = 1.0f;
	public float VisionGain { get; set; } = 2.6f;
	public float VisionNoise { get; set; } = 0.18f;

	public bool BodycamShaderEnabled { get; set; } = false;
	public float BodycamStrength { get; set; } = 1.0f;
	public float BodycamFisheye { get; set; } = 0.34f;
	public float BodycamEdgeCA { get; set; } = 0.48f;
	public float BodycamSensorNoise { get; set; } = 0.24f;
	public float BodycamHighlightClip { get; set; } = 0.40f;
	public float BodycamLensVignette { get; set; } = 0.44f;
	public bool BodycamHudOverlay { get; set; } = true;

	// --- Module 8: Camera Pipeline & Developer Debug ---
	public bool OverrideCamera { get; set; } = false;
	public bool OverrideFov { get; set; } = false;
	public float FieldOfView { get; set; } = 90.0f;
	public bool OverrideClipPlanes { get; set; } = false;
	public float ZNear { get; set; } = 5.0f;
	public float ZFar { get; set; } = 25000.0f;
	public bool EnablePostProcessing { get; set; } = true;
	public bool EnablePostProcessVolumes { get; set; } = true;
	public bool DisableAntiAliasing { get; set; } = false;
	public BgsColorData CameraBackgroundColor { get; set; } = new BgsColorData( 0.33f, 0.46f, 0.52f, 1f );
	public bool OverrideBackgroundColor { get; set; } = false;

	public SceneCameraDebugMode DebugMode { get; set; } = SceneCameraDebugMode.Normal;
	public bool WireframeMode { get; set; } = false;
	public bool ShowPerformanceHud { get; set; } = false;

	public BgsGraphicsProfile Clone()
	{
		var copy = new BgsGraphicsProfile();
		copy.SchemaVersion = SchemaVersion;
		copy.PresetId = PresetId;
		copy.Name = Name;

		copy.OverrideTonemapping = OverrideTonemapping;
		copy.TonemapMode = TonemapMode;
		copy.ExposureMethod = ExposureMethod;
		copy.AutoExposureEnabled = AutoExposureEnabled;
		copy.MinimumExposure = MinimumExposure;
		copy.MaximumExposure = MaximumExposure;
		copy.ExposureCompensation = ExposureCompensation;
		copy.ExposureRate = ExposureRate;

		copy.OverrideBloom = OverrideBloom;
		copy.BloomMode = BloomMode;
		copy.BloomStrength = BloomStrength;
		copy.BloomThreshold = BloomThreshold;
		copy.BloomSoftKnee = BloomSoftKnee;
		copy.BloomScatter = BloomScatter;
		copy.BloomSaturation = BloomSaturation;
		copy.BloomTint = (BloomTint != null ? BloomTint.Clone() : new BgsColorData());

		copy.OverrideColorAdjustments = OverrideColorAdjustments;
		copy.ColorBlend = ColorBlend;
		copy.Saturation = Saturation;
		copy.HueRotate = HueRotate;
		copy.Brightness = Brightness;
		copy.Contrast = Contrast;

		copy.OverrideColorGrading = OverrideColorGrading;
		copy.GradingMethod = GradingMethod;
		copy.ColorTempK = ColorTempK;
		copy.GradingBlendFactor = GradingBlendFactor;

		copy.OverrideDepthOfField = OverrideDepthOfField;
		copy.DofAutoFocus = DofAutoFocus;
		copy.DofAutoFocusSpeed = DofAutoFocusSpeed;
		copy.DofBlurSize = DofBlurSize;
		copy.DofFocalDistance = DofFocalDistance;
		copy.DofFocusRange = DofFocusRange;
		copy.DofFrontBlur = DofFrontBlur;
		copy.DofBackBlur = DofBackBlur;
		copy.DofBladeCount = DofBladeCount;
		copy.DofBladeRoundness = DofBladeRoundness;
		copy.DofBladeRotation = DofBladeRotation;
		copy.DofAnamorphicRatio = DofAnamorphicRatio;

		copy.OverrideMotionBlur = OverrideMotionBlur;
		copy.MotionBlurScale = MotionBlurScale;

		copy.OverrideVignette = OverrideVignette;
		copy.VignetteColor = (VignetteColor != null ? VignetteColor.Clone() : new BgsColorData( 0f, 0f, 0f, 1f ));
		copy.VignetteIntensity = VignetteIntensity;
		copy.VignetteSmoothness = VignetteSmoothness;
		copy.VignetteRoundness = VignetteRoundness;

		copy.OverrideChromaticAberration = OverrideChromaticAberration;
		copy.ChromaticScale = ChromaticScale;
		copy.ChromaticOffset = (ChromaticOffset != null ? ChromaticOffset.Clone() : new BgsVec3Data( 6f, 2f, 4f ));

		copy.OverrideFilmGrain = OverrideFilmGrain;
		copy.FilmGrainIntensity = FilmGrainIntensity;
		copy.FilmGrainResponse = FilmGrainResponse;

		copy.OverrideSharpen = OverrideSharpen;
		copy.SharpenScale = SharpenScale;
		copy.SharpenTexelSize = SharpenTexelSize;

		copy.OverrideBlur = OverrideBlur;
		copy.BlurSize = BlurSize;

		copy.OverridePixelate = OverridePixelate;
		copy.PixelateScale = PixelateScale;

		copy.OverrideAmbientOcclusion = OverrideAmbientOcclusion;
		copy.AoIntensity = AoIntensity;
		copy.AoRadius = AoRadius;
		copy.AoFalloffRange = AoFalloffRange;
		copy.AoThinCompensation = AoThinCompensation;

		copy.OverrideLighting = OverrideLighting;
		copy.SunPitch = SunPitch;
		copy.SunYaw = SunYaw;
		copy.SunCycleEnabled = SunCycleEnabled;
		copy.SunCycleSpeed = SunCycleSpeed;
		copy.DayNightMode = DayNightMode;
		copy.TimeOfDayHours = TimeOfDayHours;
		copy.DayNightMoonlight = DayNightMoonlight;
		copy.DayNightAffectSky = DayNightAffectSky;
		copy.SunIntensity = SunIntensity;
		copy.SunTemperatureK = SunTemperatureK;
		copy.SunColor = (SunColor != null ? SunColor.Clone() : new BgsColorData());
		copy.SunSkyColor = (SunSkyColor != null ? SunSkyColor.Clone() : new BgsColorData());
		copy.SunShadows = SunShadows;
		copy.SunContactShadows = SunContactShadows;
		copy.SunShadowCascades = SunShadowCascades;
		copy.SunShadowHardness = SunShadowHardness;

		copy.OverrideAmbientAndSky = OverrideAmbientAndSky;
		copy.AmbientColor = (AmbientColor != null ? AmbientColor.Clone() : new BgsColorData());
		copy.SkyTint = (SkyTint != null ? SkyTint.Clone() : new BgsColorData());
		copy.SkyIndirectLighting = SkyIndirectLighting;

		copy.OverrideIndirectVolumes = OverrideIndirectVolumes;
		copy.DdgiTint = (DdgiTint != null ? DdgiTint.Clone() : new BgsColorData());
		copy.DdgiIntensity = DdgiIntensity;
		copy.DdgiContrast = DdgiContrast;
		copy.DdgiSaturation = DdgiSaturation;

		copy.OverrideEnvmapProbes = OverrideEnvmapProbes;
		copy.EnvmapTint = (EnvmapTint != null ? EnvmapTint.Clone() : new BgsColorData());
		copy.EnvmapContactHardening = EnvmapContactHardening;

		copy.OverrideFog = OverrideFog;
		copy.FogEnabled = FogEnabled;
		copy.FogDistanceEnabled = FogDistanceEnabled;
		copy.FogDistanceMode = FogDistanceMode;
		copy.FogStartDistance = FogStartDistance;
		copy.FogEndDistance = FogEndDistance;
		copy.FogAttenuationDistance = FogAttenuationDistance;
		copy.FogFalloffExponent = FogFalloffExponent;
		copy.FogMaximumOpacity = FogMaximumOpacity;
		copy.FogHeightEnabled = FogHeightEnabled;
		copy.FogHeightOffset = FogHeightOffset;
		copy.FogHeightGradientLength = FogHeightGradientLength;
		copy.FogHeightExponent = FogHeightExponent;
		copy.FogHeightColor = (FogHeightColor != null ? FogHeightColor.Clone() : new BgsColorData());
		copy.FogColorSource = FogColorSource;
		copy.FogColor = (FogColor != null ? FogColor.Clone() : new BgsColorData());
		copy.FogSkyBlur = FogSkyBlur;
		copy.FogSunLightingEnabled = FogSunLightingEnabled;
		copy.FogSunIntensity = FogSunIntensity;
		copy.FogSunLobeWidth = FogSunLobeWidth;
		copy.FogSunSaturation = FogSunSaturation;
		copy.FogSkyAffect = FogSkyAffect;

		copy.OverrideVolumetricFog = OverrideVolumetricFog;
		copy.VolumetricFogStrength = VolumetricFogStrength;
		copy.VolumetricFogColor = (VolumetricFogColor != null ? VolumetricFogColor.Clone() : new BgsColorData());
		copy.VolumetricFogGlobalScale = VolumetricFogGlobalScale;

		copy.OverrideEngineQuality = OverrideEngineQuality;
		copy.ShadowQualityLevel = ShadowQualityLevel;
		copy.ShadowMaxResolution = ShadowMaxResolution;
		copy.CsmMaxCascades = CsmMaxCascades;
		copy.CsmMaxResolution = CsmMaxResolution;
		copy.CsmDistance = CsmDistance;
		copy.CsmEnabled = CsmEnabled;
		copy.LocalShadowsEnabled = LocalShadowsEnabled;
		copy.ContactShadowsEnabled = ContactShadowsEnabled;
		copy.FoliageShadowsEnabled = FoliageShadowsEnabled;
		copy.MaxShadowLights = MaxShadowLights;
		copy.ShadowCascadeSplitRatio = ShadowCascadeSplitRatio;
		copy.ShadowBias = ShadowBias;
		copy.IncludeStaticShadowCasters = IncludeStaticShadowCasters;

		copy.LodScale = LodScale;
		copy.SizeCullPercent = SizeCullPercent;
		copy.RefractionBlur = RefractionBlur;
		copy.SimpleEnvMaps = SimpleEnvMaps;

		copy.AoQuality = AoQuality;
		copy.AoResolutionDivisor = AoResolutionDivisor;
		copy.AoDenoisePasses = AoDenoisePasses;
		copy.SsrQuality = SsrQuality;
		copy.DofQuality = DofQuality;
		copy.MotionBlurQuality = MotionBlurQuality;
		copy.GlobalBloomEnabled = GlobalBloomEnabled;

		copy.CinematicShaderEnabled = CinematicShaderEnabled;
		copy.CinematicStrength = CinematicStrength;
		copy.LiftColor = (LiftColor != null ? LiftColor.Clone() : new BgsColorData( 0.5f, 0.5f, 0.5f, 1f ));
		copy.GammaColor = (GammaColor != null ? GammaColor.Clone() : new BgsColorData( 0.5f, 0.5f, 0.5f, 1f ));
		copy.GainColor = (GainColor != null ? GainColor.Clone() : new BgsColorData( 0.5f, 0.5f, 0.5f, 1f ));
		copy.Vibrance = Vibrance;
		copy.Halation = Halation;
		copy.LetterboxMode = LetterboxMode;

		copy.StylizedShaderEnabled = StylizedShaderEnabled;
		copy.StylizedStrength = StylizedStrength;
		copy.OutlineStrength = OutlineStrength;
		copy.OutlineThickness = OutlineThickness;
		copy.OutlineDepthSensitivity = OutlineDepthSensitivity;
		copy.OutlineColor = (OutlineColor != null ? OutlineColor.Clone() : new BgsColorData( 0.06f, 0.06f, 0.09f, 1f ));
		copy.ColorQuantizeSteps = ColorQuantizeSteps;

		copy.RetroShaderEnabled = RetroShaderEnabled;
		copy.RetroStrength = RetroStrength;
		copy.CrtCurvature = CrtCurvature;
		copy.CrtScanlines = CrtScanlines;
		copy.CrtPhosphorMask = CrtPhosphorMask;
		copy.DitherStrength = DitherStrength;
		copy.ColorBitDepth = ColorBitDepth;
		copy.VhsJitter = VhsJitter;

		copy.VisionShaderEnabled = VisionShaderEnabled;
		copy.VisionMode = VisionMode;
		copy.VisionStrength = VisionStrength;
		copy.VisionGain = VisionGain;
		copy.VisionNoise = VisionNoise;

		copy.BodycamShaderEnabled = BodycamShaderEnabled;
		copy.BodycamStrength = BodycamStrength;
		copy.BodycamFisheye = BodycamFisheye;
		copy.BodycamEdgeCA = BodycamEdgeCA;
		copy.BodycamSensorNoise = BodycamSensorNoise;
		copy.BodycamHighlightClip = BodycamHighlightClip;
		copy.BodycamLensVignette = BodycamLensVignette;
		copy.BodycamHudOverlay = BodycamHudOverlay;

		copy.OverrideCamera = OverrideCamera;
		copy.OverrideFov = OverrideFov;
		copy.FieldOfView = FieldOfView;
		copy.OverrideClipPlanes = OverrideClipPlanes;
		copy.ZNear = ZNear;
		copy.ZFar = ZFar;
		copy.EnablePostProcessing = EnablePostProcessing;
		copy.EnablePostProcessVolumes = EnablePostProcessVolumes;
		copy.DisableAntiAliasing = DisableAntiAliasing;
		copy.CameraBackgroundColor = (CameraBackgroundColor != null ? CameraBackgroundColor.Clone() : new BgsColorData( 0.33f, 0.46f, 0.52f, 1f ));
		copy.OverrideBackgroundColor = OverrideBackgroundColor;

		copy.DebugMode = DebugMode;
		copy.WireframeMode = WireframeMode;
		copy.ShowPerformanceHud = ShowPerformanceHud;
		return copy;
	}

	private static float LerpF( float a, float b, float t ) => a + (b - a) * t;
	private static int LerpI( int a, int b, float t ) => (int)MathF.Round( a + (b - a) * t );

	/// <summary>
	/// Smoothly interpolates continuous parameters between two profiles while snapping discrete toggles cleanly.
	/// </summary>
	public static BgsGraphicsProfile Lerp( BgsGraphicsProfile from, BgsGraphicsProfile to, float t )
	{
		t = t.Clamp( 0f, 1f );
		if ( t >= 0.999f ) return to.Clone();
		if ( t <= 0.001f ) return from.Clone();

		// Smoothstep easing for cinematic feel
		float s = t * t * (3f - 2f * t);
		var r = to.Clone();

		// Avoid sudden curve snap when fading out of a tonemapped preset to Map Default
		if ( from.OverrideTonemapping && !to.OverrideTonemapping )
		{
			r.OverrideTonemapping = s < 0.85f;
			r.TonemapMode = from.TonemapMode;
			r.ExposureMethod = from.ExposureMethod;
			r.AutoExposureEnabled = from.AutoExposureEnabled;
			r.MinimumExposure = LerpF( from.MinimumExposure, 1.0f, s );
			r.MaximumExposure = LerpF( from.MaximumExposure, 3.0f, s );
			r.ExposureCompensation = LerpF( from.ExposureCompensation, 0.0f, s );
			r.ExposureRate = LerpF( from.ExposureRate, 1.0f, s );
		}
		else
		{
			r.OverrideTonemapping = to.OverrideTonemapping;
			r.MinimumExposure = LerpF( from.MinimumExposure, to.MinimumExposure, s );
			r.MaximumExposure = LerpF( from.MaximumExposure, to.MaximumExposure, s );
			r.ExposureCompensation = LerpF( from.ExposureCompensation, to.ExposureCompensation, s );
			r.ExposureRate = LerpF( from.ExposureRate, to.ExposureRate, s );
		}

		r.OverrideBloom = from.OverrideBloom || to.OverrideBloom;
		r.BloomStrength = LerpF( from.OverrideBloom ? from.BloomStrength : 0f, to.OverrideBloom ? to.BloomStrength : 0f, s );
		r.BloomThreshold = LerpF( from.BloomThreshold, to.BloomThreshold, s );
		r.BloomSoftKnee = LerpF( from.BloomSoftKnee, to.BloomSoftKnee, s );
		r.BloomScatter = LerpF( from.BloomScatter, to.BloomScatter, s );
		r.BloomSaturation = LerpF( from.BloomSaturation, to.BloomSaturation, s );
		r.BloomTint = BgsColorData.Lerp( from.BloomTint, to.BloomTint, s );

		r.OverrideColorAdjustments = from.OverrideColorAdjustments || to.OverrideColorAdjustments;
		r.ColorBlend = LerpF( from.OverrideColorAdjustments ? from.ColorBlend : 0f, to.OverrideColorAdjustments ? to.ColorBlend : 0f, s );
		r.Saturation = LerpF( from.OverrideColorAdjustments ? from.Saturation : 1f, to.OverrideColorAdjustments ? to.Saturation : 1f, s );
		r.HueRotate = LerpF( from.OverrideColorAdjustments ? from.HueRotate : 0f, to.OverrideColorAdjustments ? to.HueRotate : 0f, s );
		r.Brightness = LerpF( from.OverrideColorAdjustments ? from.Brightness : 1f, to.OverrideColorAdjustments ? to.Brightness : 1f, s );
		r.Contrast = LerpF( from.OverrideColorAdjustments ? from.Contrast : 1f, to.OverrideColorAdjustments ? to.Contrast : 1f, s );

		r.OverrideColorGrading = from.OverrideColorGrading || to.OverrideColorGrading;
		r.ColorTempK = LerpF( from.OverrideColorGrading ? from.ColorTempK : 6500f, to.OverrideColorGrading ? to.ColorTempK : 6500f, s );
		r.GradingBlendFactor = LerpF( from.OverrideColorGrading ? from.GradingBlendFactor : 0f, to.OverrideColorGrading ? to.GradingBlendFactor : 0f, s );

		r.OverrideDepthOfField = from.OverrideDepthOfField || to.OverrideDepthOfField;
		r.DofBlurSize = LerpF( from.OverrideDepthOfField ? from.DofBlurSize : 0f, to.OverrideDepthOfField ? to.DofBlurSize : 0f, s );
		r.DofFocalDistance = LerpF( from.DofFocalDistance, to.DofFocalDistance, s );
		r.DofFocusRange = LerpF( from.DofFocusRange, to.DofFocusRange, s );
		r.DofAnamorphicRatio = LerpF( from.DofAnamorphicRatio, to.DofAnamorphicRatio, s );
		r.DofBladeRoundness = LerpF( from.DofBladeRoundness, to.DofBladeRoundness, s );

		r.OverrideMotionBlur = from.OverrideMotionBlur || to.OverrideMotionBlur;
		r.MotionBlurScale = LerpF( from.OverrideMotionBlur ? from.MotionBlurScale : 0f, to.OverrideMotionBlur ? to.MotionBlurScale : 0f, s );

		r.OverrideVignette = from.OverrideVignette || to.OverrideVignette;
		r.VignetteIntensity = LerpF( from.OverrideVignette ? from.VignetteIntensity : 0f, to.OverrideVignette ? to.VignetteIntensity : 0f, s );
		r.VignetteSmoothness = LerpF( from.VignetteSmoothness, to.VignetteSmoothness, s );
		r.VignetteRoundness = LerpF( from.VignetteRoundness, to.VignetteRoundness, s );
		r.VignetteColor = BgsColorData.Lerp( from.VignetteColor, to.VignetteColor, s );

		r.OverrideChromaticAberration = from.OverrideChromaticAberration || to.OverrideChromaticAberration;
		r.ChromaticScale = LerpF( from.OverrideChromaticAberration ? from.ChromaticScale : 0f, to.OverrideChromaticAberration ? to.ChromaticScale : 0f, s );
		r.ChromaticOffset = BgsVec3Data.Lerp( from.ChromaticOffset, to.ChromaticOffset, s );

		r.OverrideFilmGrain = from.OverrideFilmGrain || to.OverrideFilmGrain;
		r.FilmGrainIntensity = LerpF( from.OverrideFilmGrain ? from.FilmGrainIntensity : 0f, to.OverrideFilmGrain ? to.FilmGrainIntensity : 0f, s );
		r.FilmGrainResponse = LerpF( from.FilmGrainResponse, to.FilmGrainResponse, s );

		r.OverrideSharpen = from.OverrideSharpen || to.OverrideSharpen;
		r.SharpenScale = LerpF( from.OverrideSharpen ? from.SharpenScale : 0f, to.OverrideSharpen ? to.SharpenScale : 0f, s );
		r.SharpenTexelSize = LerpF( from.SharpenTexelSize, to.SharpenTexelSize, s );

		r.OverrideBlur = from.OverrideBlur || to.OverrideBlur;
		r.BlurSize = LerpF( from.OverrideBlur ? from.BlurSize : 0f, to.OverrideBlur ? to.BlurSize : 0f, s );

		r.OverridePixelate = from.OverridePixelate || to.OverridePixelate;
		r.PixelateScale = LerpF( from.OverridePixelate ? from.PixelateScale : 0f, to.OverridePixelate ? to.PixelateScale : 0f, s );

		r.OverrideAmbientOcclusion = from.OverrideAmbientOcclusion || to.OverrideAmbientOcclusion;
		r.AoIntensity = LerpF( from.OverrideAmbientOcclusion ? from.AoIntensity : 0f, to.OverrideAmbientOcclusion ? to.AoIntensity : 0f, s );
		r.AoRadius = LerpI( from.AoRadius, to.AoRadius, s );
		r.AoFalloffRange = LerpF( from.AoFalloffRange, to.AoFalloffRange, s );
		r.AoThinCompensation = LerpF( from.AoThinCompensation, to.AoThinCompensation, s );

		if ( from.DayNightMode && to.DayNightMode )
			r.TimeOfDayHours = LerpF( from.TimeOfDayHours, to.TimeOfDayHours, s );

		if ( from.OverrideLighting && to.OverrideLighting )
		{
			r.SunPitch = LerpF( from.SunPitch, to.SunPitch, s );
			r.SunYaw = LerpF( from.SunYaw, to.SunYaw, s );
			r.SunIntensity = LerpF( from.SunIntensity, to.SunIntensity, s );
			r.SunTemperatureK = LerpF( from.SunTemperatureK, to.SunTemperatureK, s );
			r.SunColor = BgsColorData.Lerp( from.SunColor, to.SunColor, s );
			r.SunSkyColor = BgsColorData.Lerp( from.SunSkyColor, to.SunSkyColor, s );
			r.SunShadowHardness = LerpF( from.SunShadowHardness, to.SunShadowHardness, s );
		}

		if ( from.OverrideAmbientAndSky && to.OverrideAmbientAndSky )
		{
			r.AmbientColor = BgsColorData.Lerp( from.AmbientColor, to.AmbientColor, s );
			r.SkyTint = BgsColorData.Lerp( from.SkyTint, to.SkyTint, s );
		}

		if ( from.OverrideIndirectVolumes && to.OverrideIndirectVolumes )
		{
			r.DdgiTint = BgsColorData.Lerp( from.DdgiTint, to.DdgiTint, s );
			r.DdgiIntensity = LerpF( from.DdgiIntensity, to.DdgiIntensity, s );
			r.DdgiContrast = LerpF( from.DdgiContrast, to.DdgiContrast, s );
			r.DdgiSaturation = LerpF( from.DdgiSaturation, to.DdgiSaturation, s );
		}

		if ( from.OverrideFog && to.OverrideFog )
		{
			r.FogStartDistance = LerpF( from.FogStartDistance, to.FogStartDistance, s );
			r.FogEndDistance = LerpF( from.FogEndDistance, to.FogEndDistance, s );
			r.FogAttenuationDistance = LerpF( from.FogAttenuationDistance, to.FogAttenuationDistance, s );
			r.FogMaximumOpacity = LerpF( from.FogMaximumOpacity, to.FogMaximumOpacity, s );
			r.FogHeightOffset = LerpF( from.FogHeightOffset, to.FogHeightOffset, s );
			r.FogHeightGradientLength = LerpF( from.FogHeightGradientLength, to.FogHeightGradientLength, s );
			r.FogColor = BgsColorData.Lerp( from.FogColor, to.FogColor, s );
			r.FogHeightColor = BgsColorData.Lerp( from.FogHeightColor, to.FogHeightColor, s );
			r.FogSkyBlur = LerpF( from.FogSkyBlur, to.FogSkyBlur, s );
			r.FogSunIntensity = LerpF( from.FogSunIntensity, to.FogSunIntensity, s );
			r.FogSunLobeWidth = LerpF( from.FogSunLobeWidth, to.FogSunLobeWidth, s );
			r.FogSunSaturation = LerpF( from.FogSunSaturation, to.FogSunSaturation, s );
			r.FogSkyAffect = LerpF( from.FogSkyAffect, to.FogSkyAffect, s );
		}

		// Custom shaders smooth blend
		r.CinematicShaderEnabled = from.CinematicShaderEnabled || to.CinematicShaderEnabled;
		r.CinematicStrength = LerpF( from.CinematicShaderEnabled ? from.CinematicStrength : 0f, to.CinematicShaderEnabled ? to.CinematicStrength : 0f, s );
		r.LiftColor = BgsColorData.Lerp( from.LiftColor, to.LiftColor, s );
		r.GammaColor = BgsColorData.Lerp( from.GammaColor, to.GammaColor, s );
		r.GainColor = BgsColorData.Lerp( from.GainColor, to.GainColor, s );
		r.Vibrance = LerpF( from.CinematicShaderEnabled ? from.Vibrance : 0f, to.CinematicShaderEnabled ? to.Vibrance : 0f, s );
		r.Halation = LerpF( from.CinematicShaderEnabled ? from.Halation : 0f, to.CinematicShaderEnabled ? to.Halation : 0f, s );

		r.StylizedShaderEnabled = from.StylizedShaderEnabled || to.StylizedShaderEnabled;
		r.StylizedStrength = LerpF( from.StylizedShaderEnabled ? from.StylizedStrength : 0f, to.StylizedShaderEnabled ? to.StylizedStrength : 0f, s );
		r.OutlineStrength = LerpF( from.OutlineStrength, to.OutlineStrength, s );
		r.OutlineThickness = LerpF( from.OutlineThickness, to.OutlineThickness, s );
		r.OutlineColor = BgsColorData.Lerp( from.OutlineColor, to.OutlineColor, s );
		r.ColorQuantizeSteps = LerpF( from.ColorQuantizeSteps, to.ColorQuantizeSteps, s );

		r.RetroShaderEnabled = from.RetroShaderEnabled || to.RetroShaderEnabled;
		r.RetroStrength = LerpF( from.RetroShaderEnabled ? from.RetroStrength : 0f, to.RetroShaderEnabled ? to.RetroStrength : 0f, s );
		r.CrtCurvature = LerpF( from.CrtCurvature, to.CrtCurvature, s );
		r.CrtScanlines = LerpF( from.CrtScanlines, to.CrtScanlines, s );
		r.CrtPhosphorMask = LerpF( from.CrtPhosphorMask, to.CrtPhosphorMask, s );
		r.DitherStrength = LerpF( from.DitherStrength, to.DitherStrength, s );
		r.VhsJitter = LerpF( from.VhsJitter, to.VhsJitter, s );

		r.VisionShaderEnabled = from.VisionShaderEnabled || to.VisionShaderEnabled;
		r.VisionStrength = LerpF( from.VisionShaderEnabled ? from.VisionStrength : 0f, to.VisionShaderEnabled ? to.VisionStrength : 0f, s );
		r.VisionGain = LerpF( from.VisionGain, to.VisionGain, s );
		r.VisionNoise = LerpF( from.VisionNoise, to.VisionNoise, s );

		r.BodycamShaderEnabled = from.BodycamShaderEnabled || to.BodycamShaderEnabled;
		r.BodycamStrength = LerpF( from.BodycamShaderEnabled ? from.BodycamStrength : 0f, to.BodycamShaderEnabled ? to.BodycamStrength : 0f, s );
		r.BodycamFisheye = LerpF( from.BodycamFisheye, to.BodycamFisheye, s );
		r.BodycamEdgeCA = LerpF( from.BodycamEdgeCA, to.BodycamEdgeCA, s );
		r.BodycamSensorNoise = LerpF( from.BodycamSensorNoise, to.BodycamSensorNoise, s );
		r.BodycamHighlightClip = LerpF( from.BodycamHighlightClip, to.BodycamHighlightClip, s );
		r.BodycamLensVignette = LerpF( from.BodycamLensVignette, to.BodycamLensVignette, s );

		if ( from.OverrideFov && to.OverrideFov )
			r.FieldOfView = LerpF( from.FieldOfView, to.FieldOfView, s );

		return r;
	}
}
