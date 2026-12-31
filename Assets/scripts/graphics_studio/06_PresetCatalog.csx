using System;
using System.Collections.Generic;
using Sandbox;
using Sandbox.Rendering;

public sealed class BgsPresetEntry
{
	public string Id { get; set; }
	public string TitleKey { get; set; }
	public string DescriptionKey { get; set; }
	public string CustomTitle { get; set; }
	public string CustomDescription { get; set; }
	public string Icon { get; set; }
	public string AccentHex { get; set; }
	public BgsPresetCategory Category { get; set; }
	public bool IsBuiltIn { get; set; }
	public BgsGraphicsProfile Profile { get; set; }
}

/// <summary>
/// Provides all 15 curated built-in Borealis Graphics Studio presets across 4 categories.
/// </summary>
public static class BgsPresetCatalog
{
	public static List<BgsPresetEntry> BuildBuiltInPresets()
	{
		var list = new List<BgsPresetEntry>( 15 );

		// 1. Map Default
		list.Add( Make( "map_default", BgsPresetCategory.Performance, "restart_alt", "#94a3b8", new BgsGraphicsProfile
		{
			PresetId = "map_default",
			Name = "Map Default"
		} ) );

		// 2. Borealis Ultra / Photoreal
		list.Add( Make( "borealis_ultra", BgsPresetCategory.Performance, "auto_awesome", "#38bdf8", new BgsGraphicsProfile
		{
			PresetId = "borealis_ultra",
			Name = "Borealis Ultra",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.85f,
			MaximumExposure = 2.8f,
			ExposureCompensation = 0.1f,
			ExposureRate = 1.6f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.48f,
			BloomThreshold = 1.15f,
			BloomSoftKnee = 0.65f,
			BloomScatter = 0.72f,
			BloomSaturation = 1.05f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.82f,
			AoRadius = 110,
			AoFalloffRange = 0.85f,
			AoThinCompensation = 4.0f,
			OverrideSharpen = true,
			SharpenScale = 0.45f,
			SharpenTexelSize = 0.9f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.55f,
			Vibrance = 0.14f,
			Halation = 0.12f,
			OverrideEngineQuality = true,
			ShadowQualityLevel = 4, // Experimental Penumbra Shadows
			ShadowMaxResolution = 2048,
			CsmMaxCascades = 4,
			CsmMaxResolution = 2048,
			CsmDistance = 24000f,
			CsmEnabled = true,
			LocalShadowsEnabled = true,
			ContactShadowsEnabled = true,
			FoliageShadowsEnabled = true,
			MaxShadowLights = 256,
			LodScale = 1.35f,
			SizeCullPercent = 0.12f,
			RefractionBlur = true,
			SimpleEnvMaps = false,
			AoQuality = 3,
			AoResolutionDivisor = 2,
			AoDenoisePasses = 3,
			SsrQuality = BgsSsrMode.FullRes,
			DofQuality = 3,
			MotionBlurQuality = 3,
			GlobalBloomEnabled = true
		} ) );

		// 3. Balanced HD
		list.Add( Make( "balanced_hd", BgsPresetCategory.Performance, "tune", "#22c55e", new BgsGraphicsProfile
		{
			PresetId = "balanced_hd",
			Name = "Balanced HD",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.95f,
			MaximumExposure = 2.6f,
			ExposureCompensation = 0.05f,
			ExposureRate = 1.4f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.35f,
			BloomThreshold = 1.2f,
			BloomSoftKnee = 0.55f,
			BloomScatter = 0.65f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.65f,
			AoRadius = 88,
			OverrideSharpen = true,
			SharpenScale = 0.35f,
			OverrideEngineQuality = true,
			ShadowQualityLevel = 3,
			ShadowMaxResolution = 1024,
			CsmMaxCascades = 3,
			CsmMaxResolution = 2048,
			CsmDistance = 15000f,
			ContactShadowsEnabled = true,
			FoliageShadowsEnabled = true,
			MaxShadowLights = 128,
			LodScale = 1.0f,
			SizeCullPercent = 0.25f,
			RefractionBlur = true,
			SimpleEnvMaps = false,
			AoQuality = 3,
			AoResolutionDivisor = 2,
			AoDenoisePasses = 2,
			SsrQuality = BgsSsrMode.Quarter,
			DofQuality = 2,
			MotionBlurQuality = 2,
			GlobalBloomEnabled = true
		} ) );

		// 4. Competitive / Max FPS
		list.Add( Make( "competitive_fps", BgsPresetCategory.Performance, "speed", "#f59e0b", new BgsGraphicsProfile
		{
			PresetId = "competitive_fps",
			Name = "Competitive FPS",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.ReinhardJodie,
			AutoExposureEnabled = true,
			MinimumExposure = 1.05f,
			MaximumExposure = 2.2f,
			ExposureCompensation = 0.15f,
			ExposureRate = 3.0f,
			OverrideColorAdjustments = true,
			Saturation = 1.12f,
			Contrast = 1.05f,
			Brightness = 1.04f,
			OverrideSharpen = true,
			SharpenScale = 0.65f,
			SharpenTexelSize = 0.9f,
			OverrideFog = true,
			FogEnabled = false,
			OverrideEngineQuality = true,
			ShadowQualityLevel = 1,
			ShadowMaxResolution = 512,
			CsmMaxCascades = 2,
			CsmMaxResolution = 1024,
			CsmDistance = 6000f,
			CsmEnabled = true,
			LocalShadowsEnabled = false,
			ContactShadowsEnabled = false,
			FoliageShadowsEnabled = false,
			MaxShadowLights = 16,
			LodScale = 0.65f,
			SizeCullPercent = 0.5f,
			RefractionBlur = false,
			SimpleEnvMaps = true,
			AoQuality = 0,
			SsrQuality = BgsSsrMode.Off,
			DofQuality = 0,
			MotionBlurQuality = 0,
			GlobalBloomEnabled = false
		} ) );

		// 5. Potato / Ultra-Low
		list.Add( Make( "potato_low", BgsPresetCategory.Performance, "battery_saver", "#ef4444", new BgsGraphicsProfile
		{
			PresetId = "potato_low",
			Name = "Potato Ultra-Low",
			OverrideFog = true,
			FogEnabled = false,
			OverrideCamera = true,
			OverrideClipPlanes = true,
			ZNear = 8f,
			ZFar = 9000f,
			EnablePostProcessing = false,
			EnablePostProcessVolumes = false,
			DisableAntiAliasing = true,
			OverrideEngineQuality = true,
			ShadowQualityLevel = 0,
			ShadowMaxResolution = 256,
			CsmMaxCascades = 1,
			CsmMaxResolution = 512,
			CsmDistance = 2500f,
			CsmEnabled = false,
			LocalShadowsEnabled = false,
			ContactShadowsEnabled = false,
			FoliageShadowsEnabled = false,
			MaxShadowLights = 0,
			LodScale = 0.45f,
			SizeCullPercent = 1.1f,
			RefractionBlur = false,
			SimpleEnvMaps = true,
			AoQuality = 0,
			SsrQuality = BgsSsrMode.Off,
			DofQuality = 0,
			MotionBlurQuality = 0,
			GlobalBloomEnabled = false
		} ) );

		// 6. Hollywood Cinema
		list.Add( Make( "hollywood_cinema", BgsPresetCategory.Cinematic, "theaters", "#f97316", new BgsGraphicsProfile
		{
			PresetId = "hollywood_cinema",
			Name = "Hollywood Cinema",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.ACES,
			AutoExposureEnabled = true,
			MinimumExposure = 0.8f,
			MaximumExposure = 2.6f,
			ExposureCompensation = -0.1f,
			ExposureRate = 1.0f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.62f,
			BloomThreshold = 1.0f,
			BloomSoftKnee = 0.7f,
			BloomScatter = 0.78f,
			BloomTint = new BgsColorData( 1.0f, 0.94f, 0.86f, 1f ),
			OverrideDepthOfField = true,
			DofAutoFocus = true,
			DofAutoFocusSpeed = 5.5f,
			DofBlurSize = 18.0f,
			DofFocusRange = 450.0f,
			DofFrontBlur = true,
			DofBackBlur = true,
			DofBladeCount = 8,
			DofBladeRoundness = 0.25f,
			DofAnamorphicRatio = 0.68f,
			OverrideVignette = true,
			VignetteIntensity = 0.28f,
			VignetteSmoothness = 0.75f,
			VignetteRoundness = 0.85f,
			OverrideFilmGrain = true,
			FilmGrainIntensity = 0.07f,
			FilmGrainResponse = 0.65f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.85f,
			AoRadius = 120,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.9f,
			LiftColor = new BgsColorData( 0.44f, 0.51f, 0.56f, 1f ),   // Subtle cool teal shadows
			GammaColor = new BgsColorData( 0.50f, 0.50f, 0.50f, 1f ),
			GainColor = new BgsColorData( 0.58f, 0.52f, 0.45f, 1f ),   // Warm golden highlights
			Vibrance = 0.16f,
			Halation = 0.35f,
			LetterboxMode = BgsLetterboxMode.Anamorphic239
		} ) );

		// 7. Golden Hour
		list.Add( Make( "golden_hour", BgsPresetCategory.Cinematic, "wb_twilight", "#fbbf24", new BgsGraphicsProfile
		{
			PresetId = "golden_hour",
			Name = "Golden Hour",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.85f,
			MaximumExposure = 2.5f,
			ExposureCompensation = 0.12f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.85f,
			BloomThreshold = 0.92f,
			BloomSoftKnee = 0.75f,
			BloomScatter = 0.82f,
			BloomTint = new BgsColorData( 1.0f, 0.82f, 0.56f, 1f ),
			OverrideColorGrading = true,
			GradingMethod = ColorGrading.GradingType.TemperatureControl,
			ColorTempK = 5200f,
			GradingBlendFactor = 0.65f,
			OverrideLighting = true,
			SunPitch = 13.0f,
			SunYaw = 118.0f,
			SunIntensity = 2.8f,
			SunTemperatureK = 3500f,
			SunColor = new BgsColorData( 1.0f, 0.86f, 0.68f, 1f ),
			SunSkyColor = new BgsColorData( 0.95f, 0.62f, 0.44f, 1f ),
			SunShadows = true,
			SunContactShadows = true,
			SunShadowCascades = 4,
			SunShadowHardness = 0.42f,
			OverrideAmbientAndSky = true,
			AmbientColor = new BgsColorData( 0.55f, 0.40f, 0.34f, 1f ),
			SkyTint = new BgsColorData( 1.0f, 0.78f, 0.60f, 1f ),
			SkyIndirectLighting = true,
			OverrideIndirectVolumes = true,
			DdgiTint = new BgsColorData( 1.0f, 0.90f, 0.78f, 1f ),
			DdgiIntensity = 1.15f,
			DdgiContrast = 1.12f,
			DdgiSaturation = 1.18f,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 180f,
			FogAttenuationDistance = 4200f,
			FogMaximumOpacity = 0.78f,
			FogHeightEnabled = true,
			FogHeightOffset = -40f,
			FogHeightGradientLength = 1200f,
			FogColorSource = FogColorSource.SceneSky,
			FogColor = new BgsColorData( 1.0f, 0.78f, 0.55f, 1f ),
			FogSunLightingEnabled = true,
			FogSunIntensity = 2.4f,
			FogSunLobeWidth = 28f,
			FogSunSaturation = 1.35f,
			FogSkyAffect = 0.45f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.7f,
			LiftColor = new BgsColorData( 0.48f, 0.46f, 0.54f, 1f ),
			GainColor = new BgsColorData( 0.60f, 0.52f, 0.42f, 1f ),
			Vibrance = 0.22f,
			Halation = 0.32f
		} ) );

		// 8. Moody Overcast
		list.Add( Make( "moody_overcast", BgsPresetCategory.Cinematic, "cloud", "#64748b", new BgsGraphicsProfile
		{
			PresetId = "moody_overcast",
			Name = "Moody Overcast",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.HableFilmic,
			AutoExposureEnabled = true,
			MinimumExposure = 0.95f,
			MaximumExposure = 2.4f,
			ExposureCompensation = -0.15f,
			OverrideColorAdjustments = true,
			Saturation = 0.76f,
			Contrast = 1.12f,
			Brightness = 0.96f,
			OverrideColorGrading = true,
			GradingMethod = ColorGrading.GradingType.TemperatureControl,
			ColorTempK = 7800f,
			GradingBlendFactor = 0.75f,
			OverrideLighting = true,
			SunPitch = 58.0f,
			SunYaw = 155.0f,
			SunIntensity = 0.85f,
			SunTemperatureK = 7900f,
			SunColor = new BgsColorData( 0.76f, 0.84f, 0.94f, 1f ),
			SunSkyColor = new BgsColorData( 0.52f, 0.58f, 0.66f, 1f ),
			SunShadowHardness = 0.18f,
			OverrideAmbientAndSky = true,
			AmbientColor = new BgsColorData( 0.36f, 0.42f, 0.48f, 1f ),
			SkyTint = new BgsColorData( 0.58f, 0.65f, 0.74f, 1f ),
			SkyIndirectLighting = true,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 60f,
			FogAttenuationDistance = 2100f,
			FogMaximumOpacity = 0.92f,
			FogHeightEnabled = true,
			FogHeightOffset = 80f,
			FogHeightGradientLength = 1400f,
			FogColorSource = FogColorSource.Constant,
			FogColor = new BgsColorData( 0.54f, 0.60f, 0.67f, 1f ),
			FogHeightColor = new BgsColorData( 0.46f, 0.52f, 0.60f, 1f ),
			FogSunLightingEnabled = false,
			FogSkyAffect = 0.75f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.9f,
			AoRadius = 128,
			OverrideVignette = true,
			VignetteIntensity = 0.24f,
			OverrideEngineQuality = true,
			SsrQuality = BgsSsrMode.FullRes
		} ) );

		// 9. Moonlit Night
		list.Add( Make( "moonlit_night", BgsPresetCategory.Cinematic, "dark_mode", "#6366f1", new BgsGraphicsProfile
		{
			PresetId = "moonlit_night",
			Name = "Moonlit Night",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.ACES,
			AutoExposureEnabled = true,
			MinimumExposure = 0.65f,
			MaximumExposure = 1.9f,
			ExposureCompensation = -0.65f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Additive,
			BloomStrength = 1.15f,
			BloomThreshold = 0.75f,
			BloomSoftKnee = 0.65f,
			BloomScatter = 0.82f,
			BloomTint = new BgsColorData( 0.78f, 0.88f, 1.0f, 1f ),
			OverrideLighting = true,
			SunPitch = 34.0f,
			SunYaw = 230.0f,
			SunIntensity = 0.35f,
			SunTemperatureK = 9600f,
			SunColor = new BgsColorData( 0.46f, 0.62f, 1.0f, 1f ),
			SunSkyColor = new BgsColorData( 0.08f, 0.12f, 0.26f, 1f ),
			SunShadows = true,
			SunShadowHardness = 0.35f,
			OverrideAmbientAndSky = true,
			AmbientColor = new BgsColorData( 0.09f, 0.13f, 0.24f, 1f ),
			SkyTint = new BgsColorData( 0.09f, 0.14f, 0.28f, 1f ),
			SkyIndirectLighting = true,
			OverrideIndirectVolumes = true,
			DdgiTint = new BgsColorData( 0.55f, 0.68f, 1.0f, 1f ),
			DdgiIntensity = 0.42f,
			DdgiContrast = 1.25f,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 100f,
			FogAttenuationDistance = 2600f,
			FogMaximumOpacity = 0.88f,
			FogHeightEnabled = true,
			FogHeightOffset = 0f,
			FogHeightGradientLength = 850f,
			FogColorSource = FogColorSource.Constant,
			FogColor = new BgsColorData( 0.08f, 0.12f, 0.22f, 1f ),
			FogHeightColor = new BgsColorData( 0.10f, 0.16f, 0.28f, 1f ),
			FogSunLightingEnabled = true,
			FogSunIntensity = 0.8f,
			FogSunLobeWidth = 18f,
			FogSkyAffect = 0.55f,
			OverrideVignette = true,
			VignetteIntensity = 0.34f
		} ) );

		// 10. Anime / Cel-Shaded
		list.Add( Make( "anime_cel", BgsPresetCategory.Stylized, "brush", "#ec4899", new BgsGraphicsProfile
		{
			PresetId = "anime_cel",
			Name = "Anime / Cel",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			ExposureCompensation = 0.18f,
			OverrideColorAdjustments = true,
			Saturation = 1.34f,
			Contrast = 1.12f,
			Brightness = 1.05f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.72f,
			BloomThreshold = 0.95f,
			BloomScatter = 0.75f,
			StylizedShaderEnabled = true,
			StylizedStrength = 1.0f,
			OutlineStrength = 0.88f,
			OutlineThickness = 1.25f,
			OutlineDepthSensitivity = 1.65f,
			OutlineColor = new BgsColorData( 0.07f, 0.05f, 0.10f, 1f ),
			ColorQuantizeSteps = 8.0f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.6f,
			Vibrance = 0.35f
		} ) );

		// 11. Cyberpunk Neon
		list.Add( Make( "cyberpunk_neon", BgsPresetCategory.Stylized, "electric_bolt", "#d946ef", new BgsGraphicsProfile
		{
			PresetId = "cyberpunk_neon",
			Name = "Cyberpunk Neon",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.ACES,
			ExposureCompensation = -0.15f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Additive,
			BloomStrength = 2.05f,
			BloomThreshold = 0.78f,
			BloomSoftKnee = 0.8f,
			BloomScatter = 0.86f,
			BloomSaturation = 1.45f,
			BloomTint = new BgsColorData( 1.0f, 0.82f, 1.0f, 1f ),
			OverrideColorAdjustments = true,
			Saturation = 1.28f,
			Contrast = 1.18f,
			OverrideChromaticAberration = true,
			ChromaticScale = 0.24f,
			ChromaticOffset = new BgsVec3Data( 8f, 2f, 5f ),
			OverrideVignette = true,
			VignetteIntensity = 0.32f,
			VignetteColor = new BgsColorData( 0.06f, 0.0f, 0.12f, 1f ),
			CinematicShaderEnabled = true,
			CinematicStrength = 0.95f,
			LiftColor = new BgsColorData( 0.42f, 0.46f, 0.62f, 1f ),
			GammaColor = new BgsColorData( 0.54f, 0.47f, 0.56f, 1f ),
			GainColor = new BgsColorData( 0.62f, 0.48f, 0.60f, 1f ),
			Vibrance = 0.42f,
			Halation = 0.45f,
			OverrideEngineQuality = true,
			SsrQuality = BgsSsrMode.FullRes
		} ) );

		// 12. Retro PS1 / CRT / VHS
		list.Add( Make( "retro_crt", BgsPresetCategory.Stylized, "tv", "#14b8a6", new BgsGraphicsProfile
		{
			PresetId = "retro_crt",
			Name = "Retro PS1 / CRT",
			OverridePixelate = true,
			PixelateScale = 0.14f,
			OverrideChromaticAberration = true,
			ChromaticScale = 0.2f,
			OverrideFilmGrain = true,
			FilmGrainIntensity = 0.12f,
			FilmGrainResponse = 0.4f,
			RetroShaderEnabled = true,
			RetroStrength = 1.0f,
			CrtCurvature = 0.16f,
			CrtScanlines = 0.52f,
			CrtPhosphorMask = 0.32f,
			DitherStrength = 0.65f,
			ColorBitDepth = 5,
			VhsJitter = 0.24f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.85f,
			LetterboxMode = BgsLetterboxMode.Classic43
		} ) );

		// 13. Film Noir
		list.Add( Make( "film_noir", BgsPresetCategory.Stylized, "contrast", "#cbd5e1", new BgsGraphicsProfile
		{
			PresetId = "film_noir",
			Name = "Film Noir",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.ACES,
			ExposureCompensation = -0.15f,
			OverrideColorAdjustments = true,
			Saturation = 0.0f,
			Contrast = 1.42f,
			Brightness = 0.98f,
			OverrideFilmGrain = true,
			FilmGrainIntensity = 0.24f,
			FilmGrainResponse = 0.35f,
			OverrideVignette = true,
			VignetteIntensity = 0.52f,
			VignetteSmoothness = 0.65f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.65f,
			BloomThreshold = 0.95f,
			BloomSaturation = 0.0f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.95f,
			AoRadius = 135
		} ) );

		// 14. Studio Showcase
		list.Add( Make( "studio_showcase", BgsPresetCategory.Studio, "photo_camera", "#06b6d4", new BgsGraphicsProfile
		{
			PresetId = "studio_showcase",
			Name = "Studio Showcase",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 1.0f,
			MaximumExposure = 2.0f,
			ExposureCompensation = 0.05f,
			OverrideColorGrading = true,
			GradingMethod = ColorGrading.GradingType.TemperatureControl,
			ColorTempK = 6500f,
			GradingBlendFactor = 1.0f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.28f,
			BloomThreshold = 1.25f,
			BloomSoftKnee = 0.5f,
			BloomScatter = 0.6f,
			OverrideDepthOfField = true,
			DofAutoFocus = true,
			DofAutoFocusSpeed = 10f,
			DofBlurSize = 10f,
			DofFocusRange = 750f,
			DofBladeCount = 9,
			DofBladeRoundness = 0.5f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.85f,
			AoRadius = 96,
			OverrideSharpen = true,
			SharpenScale = 0.3f,
			OverrideEngineQuality = true,
			ShadowQualityLevel = 4,
			ShadowMaxResolution = 2048,
			CsmMaxCascades = 4,
			CsmMaxResolution = 2048,
			ContactShadowsEnabled = true,
			SsrQuality = BgsSsrMode.FullRes,
			AoQuality = 3,
			AoResolutionDivisor = 2,
			DofQuality = 3
		} ) );

		// 15. Renderer Inspector (Developer)
		list.Add( Make( "dev_inspector", BgsPresetCategory.Studio, "bug_report", "#a855f7", new BgsGraphicsProfile
		{
			PresetId = "dev_inspector",
			Name = "Renderer Inspector",
			OverrideCamera = true,
			EnablePostProcessing = true,
			EnablePostProcessVolumes = true,
			DebugMode = SceneCameraDebugMode.Normal,
			WireframeMode = false,
			ShowPerformanceHud = true
		} ) );

		return list;
	}

	private static BgsPresetEntry Make( string id, BgsPresetCategory cat, string icon, string accent, BgsGraphicsProfile profile )
	{
		return new BgsPresetEntry
		{
			Id = id,
			TitleKey = $"#bgs.preset.{id}.name",
			DescriptionKey = $"#bgs.preset.{id}.desc",
			Icon = icon,
			AccentHex = accent,
			Category = cat,
			IsBuiltIn = true,
			Profile = profile
		};
	}
}
