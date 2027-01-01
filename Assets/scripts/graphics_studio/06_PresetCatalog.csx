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
		var list = new List<BgsPresetEntry>( 40 );
		AddRealismPresets( list );
		AddPerformancePresets( list );
		AddAtmospherePresets( list );
		AddCinematicPresets( list );
		AddStylizedPresets( list );
		AddStudioPresets( list );
		return list;
	}

	private static void AddRealismPresets( List<BgsPresetEntry> list )
	{
		// 1. borealis_ultra
		list.Add( Make( "borealis_ultra", BgsPresetCategory.Realism, "auto_awesome", "#38bdf8", new BgsGraphicsProfile
		{
			PresetId = "borealis_ultra",
			Name = "Borealis Ultra",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.85f,
			MaximumExposure = 2.8f,
			ExposureCompensation = 0.10f,
			ExposureRate = 1.6f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.48f,
			BloomThreshold = 1.15f,
			BloomSoftKnee = 0.65f,
			BloomScatter = 0.72f,
			BloomSaturation = 1.05f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.72f,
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

		// 2. true_realism_hdr
		list.Add( Make( "true_realism_hdr", BgsPresetCategory.Realism, "hdr_on", "#22d3ee", new BgsGraphicsProfile
		{
			PresetId = "true_realism_hdr",
			Name = "True-to-Life Realism",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.88f,
			MaximumExposure = 2.6f,
			ExposureCompensation = 0.04f,
			ExposureRate = 1.5f,
			OverrideColorAdjustments = true,
			Saturation = 1.03f,
			Contrast = 1.01f,
			Brightness = 1.0f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.28f,
			BloomThreshold = 1.25f,
			BloomSoftKnee = 0.55f,
			BloomScatter = 0.62f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.68f,
			AoRadius = 88,
			AoFalloffRange = 0.82f,
			OverrideSharpen = true,
			SharpenScale = 0.32f,
			SharpenTexelSize = 0.9f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.45f,
			Vibrance = 0.08f
		} ) );

		// 3. balanced_hd
		list.Add( Make( "balanced_hd", BgsPresetCategory.Realism, "tune", "#22c55e", new BgsGraphicsProfile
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

		// 4. natural_eye
		list.Add( Make( "natural_eye", BgsPresetCategory.Realism, "remove_red_eye", "#34d399", new BgsGraphicsProfile
		{
			PresetId = "natural_eye",
			Name = "Natural Human Eye",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.92f,
			MaximumExposure = 2.4f,
			ExposureCompensation = 0.02f,
			ExposureRate = 1.4f,
			OverrideColorGrading = true,
			GradingMethod = ColorGrading.GradingType.TemperatureControl,
			ColorTempK = 6350f,
			GradingBlendFactor = 0.35f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.20f,
			BloomThreshold = 1.35f,
			BloomScatter = 0.55f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.58f,
			AoRadius = 80,
			OverrideSharpen = true,
			SharpenScale = 0.24f
		} ) );

		// 5. vivid_nature
		list.Add( Make( "vivid_nature", BgsPresetCategory.Realism, "palette", "#10b981", new BgsGraphicsProfile
		{
			PresetId = "vivid_nature",
			Name = "Vivid Natural Colors",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.90f,
			MaximumExposure = 2.6f,
			ExposureCompensation = 0.08f,
			OverrideColorAdjustments = true,
			Saturation = 1.07f,
			Contrast = 1.02f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.34f,
			BloomThreshold = 1.15f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.72f,
			AoRadius = 92,
			OverrideSharpen = true,
			SharpenScale = 0.35f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.75f,
			Vibrance = 0.32f,
			Halation = 0.08f
		} ) );

		// 6. arch_viz_daylight
		list.Add( Make( "arch_viz_daylight", BgsPresetCategory.Realism, "architecture", "#38bdf8", new BgsGraphicsProfile
		{
			PresetId = "arch_viz_daylight",
			Name = "Architectural Daylight",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 1.00f,
			MaximumExposure = 2.2f,
			ExposureCompensation = 0.08f,
			OverrideColorGrading = true,
			GradingMethod = ColorGrading.GradingType.TemperatureControl,
			ColorTempK = 6500f,
			GradingBlendFactor = 1.0f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.22f,
			BloomThreshold = 1.3f,
			BloomSoftKnee = 0.55f,
			BloomScatter = 0.55f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.72f,
			AoRadius = 96,
			OverrideSharpen = true,
			SharpenScale = 0.35f,
			OverrideLighting = true,
			SunPitch = 46f,
			SunYaw = 132f,
			SunIntensity = 2.3f,
			SunTemperatureK = 6400f,
			SunColor = new BgsColorData( 1.0f, 0.99f, 0.97f, 1f ),
			SunSkyColor = new BgsColorData( 0.68f, 0.80f, 1.0f, 1f ),
			SunShadowHardness = 0.35f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.4f,
			Vibrance = 0.10f
		} ) );

	}

	private static void AddPerformancePresets( List<BgsPresetEntry> list )
	{
		// 1. megamap_smart
		list.Add( Make( "megamap_smart", BgsPresetCategory.Performance, "public", "#10b981", new BgsGraphicsProfile
		{
			PresetId = "megamap_smart",
			Name = "Mega-Map Smart Boost",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.95f,
			MaximumExposure = 2.5f,
			ExposureCompensation = 0.06f,
			ExposureRate = 1.8f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.24f,
			BloomThreshold = 1.25f,
			BloomSoftKnee = 0.5f,
			BloomScatter = 0.58f,
			OverrideSharpen = true,
			SharpenScale = 0.45f,
			SharpenTexelSize = 0.9f,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 1400f,
			FogEndDistance = 21500f,
			FogAttenuationDistance = 12500f,
			FogMaximumOpacity = 0.55f,
			FogColorSource = FogColorSource.SceneSky,
			FogSunLightingEnabled = true,
			FogSunIntensity = 0.85f,
			FogSkyAffect = 0.25f,
			OverrideCamera = true,
			OverrideClipPlanes = true,
			ZNear = 6f,
			ZFar = 22000f,
			OverrideEngineQuality = true,
			ShadowQualityLevel = 2,
			CsmEnabled = true,
			CsmMaxCascades = 2,
			ContactShadowsEnabled = true,
			ShadowCascadeSplitRatio = 0.88f,
			IncludeStaticShadowCasters = false,
			LocalShadowsEnabled = true,
			MaxShadowLights = 4,
			SimpleEnvMaps = false,
			AoQuality = 1,
			GlobalBloomEnabled = true
		} ) );

		// 2. openworld_crisp
		list.Add( Make( "openworld_crisp", BgsPresetCategory.Performance, "landscape", "#06b6d4", new BgsGraphicsProfile
		{
			PresetId = "openworld_crisp",
			Name = "Open-World Crisp",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.90f,
			MaximumExposure = 2.6f,
			ExposureCompensation = 0.08f,
			ExposureRate = 1.6f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.26f,
			BloomThreshold = 1.2f,
			BloomScatter = 0.6f,
			OverrideSharpen = true,
			SharpenScale = 0.55f,
			SharpenTexelSize = 0.85f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.45f,
			Vibrance = 0.14f,
			OverrideEngineQuality = true,
			ShadowQualityLevel = 3,
			CsmEnabled = true,
			CsmMaxCascades = 3,
			ContactShadowsEnabled = false,
			ShadowCascadeSplitRatio = 0.84f,
			IncludeStaticShadowCasters = false,
			LocalShadowsEnabled = true,
			MaxShadowLights = 6,
			SimpleEnvMaps = false,
			AoQuality = 0,
			GlobalBloomEnabled = true
		} ) );

		// 3. city_light_cull
		list.Add( Make( "city_light_cull", BgsPresetCategory.Performance, "location_city", "#3b82f6", new BgsGraphicsProfile
		{
			PresetId = "city_light_cull",
			Name = "Dense City Optimizer",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.95f,
			MaximumExposure = 2.4f,
			ExposureCompensation = 0.05f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.55f,
			AoRadius = 48,
			AoFalloffRange = 0.75f,
			OverrideSharpen = true,
			SharpenScale = 0.45f,
			OverrideCamera = true,
			OverrideClipPlanes = true,
			ZNear = 6f,
			ZFar = 16000f,
			OverrideEngineQuality = true,
			ShadowQualityLevel = 2,
			CsmEnabled = true,
			CsmMaxCascades = 2,
			ContactShadowsEnabled = true,
			ShadowCascadeSplitRatio = 0.90f,
			IncludeStaticShadowCasters = false,
			LocalShadowsEnabled = true,
			MaxShadowLights = 3,
			SimpleEnvMaps = true,
			AoQuality = 2,
			GlobalBloomEnabled = true
		} ) );

		// 4. horizon_fog_boost
		list.Add( Make( "horizon_fog_boost", BgsPresetCategory.Performance, "filter_drama", "#0ea5e9", new BgsGraphicsProfile
		{
			PresetId = "horizon_fog_boost",
			Name = "Horizon Fog Culler",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.95f,
			MaximumExposure = 2.5f,
			OverrideSharpen = true,
			SharpenScale = 0.4f,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 1400f,
			FogEndDistance = 13000f,
			FogAttenuationDistance = 8800f,
			FogMaximumOpacity = 0.76f,
			FogColorSource = FogColorSource.SceneSky,
			FogSunLightingEnabled = true,
			FogSunIntensity = 0.90f,
			FogSunLobeWidth = 30f,
			FogSkyAffect = 0.32f,
			OverrideCamera = true,
			OverrideClipPlanes = true,
			ZNear = 6f,
			ZFar = 13500f,
			OverrideEngineQuality = true,
			ShadowQualityLevel = 2,
			CsmEnabled = true,
			CsmMaxCascades = 2,
			ContactShadowsEnabled = false,
			ShadowCascadeSplitRatio = 0.88f,
			IncludeStaticShadowCasters = false,
			LocalShadowsEnabled = true,
			MaxShadowLights = 3,
			SimpleEnvMaps = true,
			AoQuality = 0,
			GlobalBloomEnabled = true
		} ) );

		// 5. vram_clean_hd
		list.Add( Make( "vram_clean_hd", BgsPresetCategory.Performance, "bolt", "#84cc16", new BgsGraphicsProfile
		{
			PresetId = "vram_clean_hd",
			Name = "Clean HD Performance",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 1.00f,
			MaximumExposure = 2.3f,
			ExposureCompensation = 0.08f,
			OverrideColorAdjustments = true,
			Saturation = 1.08f,
			Contrast = 1.02f,
			Brightness = 1.02f,
			OverrideSharpen = true,
			SharpenScale = 0.52f,
			SharpenTexelSize = 0.9f,
			OverrideEngineQuality = true,
			ShadowQualityLevel = 2,
			CsmEnabled = true,
			CsmMaxCascades = 2,
			ContactShadowsEnabled = false,
			ShadowCascadeSplitRatio = 0.86f,
			IncludeStaticShadowCasters = false,
			LocalShadowsEnabled = true,
			MaxShadowLights = 2,
			SimpleEnvMaps = true,
			AoQuality = 0,
			GlobalBloomEnabled = false
		} ) );

		// 6. competitive_fps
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
			Contrast = 1.01f,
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

		// 7. potato_low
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

	}

	private static void AddAtmospherePresets( List<BgsPresetEntry> list )
	{
		// 1. live_day_night
		list.Add( Make( "live_day_night", BgsPresetCategory.Atmosphere, "schedule", "#38bdf8", new BgsGraphicsProfile
		{
			PresetId = "live_day_night",
			Name = "Live 24h Day/Night",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.78f,
			MaximumExposure = 2.6f,
			ExposureCompensation = 0.04f,
			ExposureRate = 1.6f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.40f,
			BloomThreshold = 1.10f,
			BloomSoftKnee = 0.60f,
			BloomScatter = 0.66f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.68f,
			AoRadius = 92,
			DayNightMode = true,
			TimeOfDayHours = 7.2f,
			SunCycleEnabled = true,
			SunCycleSpeed = 5.0f,
			DayNightMoonlight = true,
			DayNightAffectSky = true
		} ) );

		// 2. coastal_morning (crisp blue sky, light coastal clouds, subtle distant sea breeze)
		list.Add( Make( "coastal_morning", BgsPresetCategory.Atmosphere, "wb_sunny", "#38bdf8", new BgsGraphicsProfile
		{
			PresetId = "coastal_morning",
			Name = "Coastal Morning",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.84f,
			MaximumExposure = 2.55f,
			ExposureRate = 1.8f,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			ExposureCompensation = 0.05f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.30f,
			BloomThreshold = 1.18f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.65f,
			AoRadius = 86,
			DayNightMode = true,
			TimeOfDayHours = 8.6f,
			SunCycleEnabled = false,
			DayNightAffectSky = true,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 2400f,
			FogAttenuationDistance = 18000f,
			FogMaximumOpacity = 0.22f,
			FogHeightEnabled = false,
			FogColorSource = FogColorSource.Constant,
			FogColor = new BgsColorData( 0.64f, 0.78f, 0.92f, 1f ),
			FogSunLightingEnabled = true,
			FogSunIntensity = 0.45f,
			FogSkyAffect = 0.08f
		} ) );

		// 3. warm_mediterranean (clear azure afternoon sky, gentle cumulus clouds, crisp visibility)
		list.Add( Make( "warm_mediterranean", BgsPresetCategory.Atmosphere, "light_mode", "#f59e0b", new BgsGraphicsProfile
		{
			PresetId = "warm_mediterranean",
			Name = "Warm Mediterranean",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.84f,
			MaximumExposure = 2.55f,
			ExposureRate = 1.8f,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			ExposureCompensation = 0.06f,
			OverrideColorGrading = true,
			GradingMethod = ColorGrading.GradingType.TemperatureControl,
			ColorTempK = 5750f,
			GradingBlendFactor = 0.34f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.34f,
			BloomThreshold = 1.15f,
			BloomTint = new BgsColorData( 1.0f, 0.95f, 0.84f, 1f ),
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.68f,
			AoRadius = 90,
			DayNightMode = true,
			TimeOfDayHours = 14.8f,
			SunCycleEnabled = false,
			DayNightAffectSky = true,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 2800f,
			FogAttenuationDistance = 20000f,
			FogMaximumOpacity = 0.18f,
			FogHeightEnabled = false,
			FogColorSource = FogColorSource.Constant,
			FogColor = new BgsColorData( 0.62f, 0.76f, 0.90f, 1f ),
			FogSunLightingEnabled = true,
			FogSunIntensity = 0.42f,
			FogSkyAffect = 0.06f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.55f,
			Vibrance = 0.18f,
			Halation = 0.10f
		} ) );

		// 4. golden_hour (dramatic sunset sun + glowing golden clouds + clean distant haze)
		list.Add( Make( "golden_hour", BgsPresetCategory.Atmosphere, "wb_twilight", "#fbbf24", new BgsGraphicsProfile
		{
			PresetId = "golden_hour",
			Name = "Golden Hour",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.85f,
			MaximumExposure = 2.5f,
			ExposureCompensation = 0.08f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.46f,
			BloomThreshold = 0.98f,
			BloomSoftKnee = 0.72f,
			BloomScatter = 0.78f,
			BloomTint = new BgsColorData( 1.0f, 0.82f, 0.56f, 1f ),
			OverrideColorGrading = true,
			GradingMethod = ColorGrading.GradingType.TemperatureControl,
			ColorTempK = 5350f,
			GradingBlendFactor = 0.52f,
			OverrideLighting = true,
			SunPitch = 12.0f,
			SunYaw = 118.0f,
			SunIntensity = 2.4f,
			SunTemperatureK = 3500f,
			SunColor = new BgsColorData( 1.0f, 0.82f, 0.60f, 1f ),
			SunSkyColor = new BgsColorData( 0.88f, 0.56f, 0.38f, 1f ),
			SunShadows = true,
			SunContactShadows = true,
			SunShadowCascades = 4,
			SunShadowHardness = 0.42f,
			OverrideAmbientAndSky = true,
			AmbientColor = new BgsColorData( 0.44f, 0.35f, 0.30f, 1f ),
			SkyTint = new BgsColorData( 1.0f, 0.78f, 0.60f, 1f ),
			SkyIndirectLighting = true,
			OverrideIndirectVolumes = true,
			DdgiTint = new BgsColorData( 1.0f, 0.90f, 0.78f, 1f ),
			DdgiIntensity = 1.12f,
			DdgiContrast = 1.02f,
			DdgiSaturation = 1.15f,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 1650f,
			FogAttenuationDistance = 14000f,
			FogMaximumOpacity = 0.32f,
			FogHeightEnabled = false,
			FogColorSource = FogColorSource.Constant,
			FogColor = new BgsColorData( 0.82f, 0.54f, 0.34f, 1f ),
			FogSunLightingEnabled = true,
			FogSunIntensity = 0.85f,
			FogSunLobeWidth = 30f,
			FogSunSaturation = 1.10f,
			FogSkyAffect = 0.12f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.62f,
			LiftColor = new BgsColorData( 0.48f, 0.46f, 0.54f, 1f ),
			GainColor = new BgsColorData( 0.58f, 0.51f, 0.43f, 1f ),
			Vibrance = 0.20f,
			Halation = 0.16f
		} ) );

		// 5. twilight_blue_hour (deep indigo dusk, emerging twinkling stars, warm horizon remnant)
		list.Add( Make( "twilight_blue_hour", BgsPresetCategory.Atmosphere, "nights_stay", "#6366f1", new BgsGraphicsProfile
		{
			PresetId = "twilight_blue_hour",
			Name = "Blue Hour Twilight",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.72f,
			MaximumExposure = 2.1f,
			ExposureCompensation = -0.18f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.58f,
			BloomThreshold = 0.94f,
			BloomScatter = 0.74f,
			BloomTint = new BgsColorData( 0.86f, 0.90f, 1.0f, 1f ),
			OverrideVignette = true,
			VignetteIntensity = 0.20f,
			DayNightMode = true,
			TimeOfDayHours = 19.25f,
			SunCycleEnabled = false,
			DayNightMoonlight = true,
			DayNightAffectSky = true,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 1500f,
			FogAttenuationDistance = 12500f,
			FogMaximumOpacity = 0.34f,
			FogHeightEnabled = false,
			FogColorSource = FogColorSource.Constant,
			FogColor = new BgsColorData( 0.08f, 0.11f, 0.22f, 1f ),
			FogSunLightingEnabled = false,
			FogSkyAffect = 0.12f
		} ) );

		// 6. moonlit_night (photorealistic starry night: Milky Way, twinkling stars, meteors, cratered Moon)
		list.Add( Make( "moonlit_night", BgsPresetCategory.Atmosphere, "dark_mode", "#6366f1", new BgsGraphicsProfile
		{
			PresetId = "moonlit_night",
			Name = "Moonlit Night",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.72f,
			MaximumExposure = 1.95f,
			ExposureCompensation = -0.26f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.62f,
			BloomThreshold = 0.88f,
			BloomSoftKnee = 0.65f,
			BloomScatter = 0.76f,
			BloomTint = new BgsColorData( 0.78f, 0.88f, 1.0f, 1f ),
			OverrideLighting = true,
			SunPitch = 34.0f,
			SunYaw = 230.0f,
			SunIntensity = 0.30f,
			SunTemperatureK = 9600f,
			SunColor = new BgsColorData( 0.36f, 0.54f, 1.0f, 1f ),
			SunSkyColor = new BgsColorData( 0.05f, 0.08f, 0.18f, 1f ),
			SunShadows = true,
			SunShadowHardness = 0.30f,
			OverrideAmbientAndSky = true,
			AmbientColor = new BgsColorData( 0.09f, 0.12f, 0.22f, 1f ),
			SkyTint = new BgsColorData( 0.06f, 0.10f, 0.20f, 1f ),
			SkyIndirectLighting = true,
			OverrideIndirectVolumes = true,
			DdgiTint = new BgsColorData( 0.55f, 0.68f, 1.0f, 1f ),
			DdgiIntensity = 0.42f,
			DdgiContrast = 1.02f,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 1450f,
			FogAttenuationDistance = 12000f,
			FogMaximumOpacity = 0.38f,
			FogHeightEnabled = false,
			FogColorSource = FogColorSource.Constant,
			FogColor = new BgsColorData( 0.025f, 0.040f, 0.085f, 1f ),
			FogSunLightingEnabled = false,
			FogSkyAffect = 0.10f,
			OverrideVignette = true,
			VignetteIntensity = 0.20f
		} ) );

		// 7. moody_overcast (heavy realistic storm cloud deck, zero stars, diffused daylight)
		list.Add( Make( "moody_overcast", BgsPresetCategory.Atmosphere, "cloud", "#64748b", new BgsGraphicsProfile
		{
			PresetId = "moody_overcast",
			Name = "Moody Overcast",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.HableFilmic,
			AutoExposureEnabled = true,
			MinimumExposure = 0.92f,
			MaximumExposure = 2.35f,
			ExposureCompensation = -0.10f,
			OverrideColorAdjustments = true,
			Saturation = 0.80f,
			Contrast = 1.02f,
			Brightness = 0.98f,
			OverrideColorGrading = true,
			GradingMethod = ColorGrading.GradingType.TemperatureControl,
			ColorTempK = 7400f,
			GradingBlendFactor = 0.58f,
			OverrideLighting = true,
			SunPitch = 56.0f,
			SunYaw = 155.0f,
			SunIntensity = 1.15f,
			SunTemperatureK = 7200f,
			SunColor = new BgsColorData( 0.84f, 0.89f, 0.96f, 1f ),
			SunSkyColor = new BgsColorData( 0.48f, 0.54f, 0.62f, 1f ),
			SunShadowHardness = 0.16f,
			OverrideAmbientAndSky = true,
			AmbientColor = new BgsColorData( 0.36f, 0.41f, 0.47f, 1f ),
			SkyTint = new BgsColorData( 0.54f, 0.60f, 0.68f, 1f ),
			SkyIndirectLighting = true,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 1200f,
			FogAttenuationDistance = 9500f,
			FogMaximumOpacity = 0.42f,
			FogHeightEnabled = false,
			FogColorSource = FogColorSource.Constant,
			FogColor = new BgsColorData( 0.42f, 0.47f, 0.54f, 1f ),
			FogSunLightingEnabled = false,
			FogSkyAffect = 0.16f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.70f,
			AoRadius = 104,
			OverrideVignette = true,
			VignetteIntensity = 0.20f,
			OverrideEngineQuality = true,
			SsrQuality = BgsSsrMode.FullRes
		} ) );

		// 8. nordic_winter (crisp icy daylight sky + cold clouds, ZERO stars!)
		list.Add( Make( "nordic_winter", BgsPresetCategory.Atmosphere, "ac_unit", "#7dd3fc", new BgsGraphicsProfile
		{
			PresetId = "nordic_winter",
			Name = "Nordic Winter",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.86f,
			MaximumExposure = 2.55f,
			ExposureRate = 1.8f,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			ExposureCompensation = 0.08f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.36f,
			BloomThreshold = 1.15f,
			BloomTint = new BgsColorData( 0.90f, 0.96f, 1.0f, 1f ),
			OverrideColorGrading = true,
			GradingMethod = ColorGrading.GradingType.TemperatureControl,
			ColorTempK = 7400f,
			GradingBlendFactor = 0.56f,
			OverrideColorAdjustments = true,
			Saturation = 0.90f,
			Contrast = 1.02f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.68f,
			AoRadius = 92,
			OverrideLighting = true,
			SunPitch = 24f,
			SunYaw = 165f,
			SunIntensity = 2.15f,
			SunTemperatureK = 7200f,
			SunColor = new BgsColorData( 0.92f, 0.96f, 1.0f, 1f ),
			SunSkyColor = new BgsColorData( 0.56f, 0.72f, 0.92f, 1f ),
			SunShadowHardness = 0.45f,
			OverrideAmbientAndSky = true,
			AmbientColor = new BgsColorData( 0.46f, 0.54f, 0.66f, 1f ),
			SkyTint = new BgsColorData( 0.80f, 0.90f, 1.0f, 1f ),
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 1850f,
			FogAttenuationDistance = 14500f,
			FogMaximumOpacity = 0.30f,
			FogHeightEnabled = false,
			FogColorSource = FogColorSource.Constant,
			FogColor = new BgsColorData( 0.68f, 0.80f, 0.94f, 1f ),
			FogSunLightingEnabled = true,
			FogSunIntensity = 0.55f,
			FogSkyAffect = 0.10f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.50f,
			LiftColor = new BgsColorData( 0.46f, 0.49f, 0.55f, 1f ),
			GainColor = new BgsColorData( 0.50f, 0.52f, 0.55f, 1f )
		} ) );

		// 9. desert_mirage (crisp arid sky, wispy desert clouds, warm dry horizon without fog soup)
		list.Add( Make( "desert_mirage", BgsPresetCategory.Atmosphere, "wb_sunny", "#f59e0b", new BgsGraphicsProfile
		{
			PresetId = "desert_mirage",
			Name = "Desert Mirage",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.86f,
			MaximumExposure = 2.60f,
			ExposureRate = 1.8f,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			ExposureCompensation = 0.10f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.50f,
			BloomThreshold = 1.02f,
			BloomScatter = 0.72f,
			BloomTint = new BgsColorData( 1.0f, 0.89f, 0.70f, 1f ),
			OverrideColorGrading = true,
			GradingMethod = ColorGrading.GradingType.TemperatureControl,
			ColorTempK = 5100f,
			GradingBlendFactor = 0.55f,
			OverrideLighting = true,
			SunPitch = 46f,
			SunYaw = 142f,
			SunIntensity = 2.75f,
			SunTemperatureK = 4600f,
			SunColor = new BgsColorData( 1.0f, 0.92f, 0.76f, 1f ),
			SunSkyColor = new BgsColorData( 0.84f, 0.76f, 0.62f, 1f ),
			SunShadowHardness = 0.68f,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 2100f,
			FogAttenuationDistance = 16500f,
			FogMaximumOpacity = 0.28f,
			FogHeightEnabled = false,
			FogColorSource = FogColorSource.Constant,
			FogColor = new BgsColorData( 0.88f, 0.77f, 0.60f, 1f ),
			FogSunLightingEnabled = true,
			FogSunIntensity = 0.72f,
			FogSkyAffect = 0.10f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.62f,
			LiftColor = new BgsColorData( 0.51f, 0.48f, 0.45f, 1f ),
			GainColor = new BgsColorData( 0.57f, 0.52f, 0.44f, 1f ),
			Vibrance = 0.18f,
			Halation = 0.20f
		} ) );

		// 10. emerald_forest (sunlit natural forest sky + soft clouds + clean forest air)
		list.Add( Make( "emerald_forest", BgsPresetCategory.Atmosphere, "forest", "#22c55e", new BgsGraphicsProfile
		{
			PresetId = "emerald_forest",
			Name = "Emerald Forest",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.84f,
			MaximumExposure = 2.55f,
			ExposureRate = 1.8f,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			ExposureCompensation = 0.04f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.42f,
			BloomThreshold = 1.08f,
			BloomScatter = 0.68f,
			BloomTint = new BgsColorData( 0.96f, 1.0f, 0.90f, 1f ),
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.68f,
			AoRadius = 100,
			DayNightMode = true,
			TimeOfDayHours = 14.2f,
			SunCycleEnabled = false,
			DayNightAffectSky = true,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 2000f,
			FogAttenuationDistance = 15500f,
			FogMaximumOpacity = 0.24f,
			FogHeightEnabled = false,
			FogColorSource = FogColorSource.Constant,
			FogColor = new BgsColorData( 0.56f, 0.72f, 0.68f, 1f ),
			FogSunLightingEnabled = true,
			FogSunIntensity = 0.55f,
			FogSkyAffect = 0.08f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.62f,
			LiftColor = new BgsColorData( 0.46f, 0.51f, 0.48f, 1f ),
			GainColor = new BgsColorData( 0.54f, 0.54f, 0.47f, 1f ),
			Vibrance = 0.22f,
			Halation = 0.12f
		} ) );
	}

	private static void AddCinematicPresets( List<BgsPresetEntry> list )
	{
		// 1. hollywood_cinema
		list.Add( Make( "hollywood_cinema", BgsPresetCategory.Cinematic, "theaters", "#f97316", new BgsGraphicsProfile
		{
			PresetId = "hollywood_cinema",
			Name = "Hollywood Cinema",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.ACES,
			AutoExposureEnabled = true,
			MinimumExposure = 0.80f,
			MaximumExposure = 2.6f,
			ExposureCompensation = -0.10f,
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
			VignetteIntensity = 0.25f,
			VignetteSmoothness = 0.75f,
			VignetteRoundness = 0.85f,
			OverrideFilmGrain = true,
			FilmGrainIntensity = 0.07f,
			FilmGrainResponse = 0.65f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.72f,
			AoRadius = 112,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.9f,
			LiftColor = new BgsColorData( 0.44f, 0.51f, 0.56f, 1f ),   // Subtle cool teal shadows
			GammaColor = new BgsColorData( 0.50f, 0.50f, 0.50f, 1f ),
			GainColor = new BgsColorData( 0.58f, 0.52f, 0.45f, 1f ),   // Warm golden highlights
			Vibrance = 0.16f,
			Halation = 0.35f,
			LetterboxMode = BgsLetterboxMode.Anamorphic239
		} ) );

		// 2. bodycam_realism
		list.Add( Make( "bodycam_realism", BgsPresetCategory.Cinematic, "videocam", "#ef4444", new BgsGraphicsProfile
		{
			PresetId = "bodycam_realism",
			Name = "Bodycam Realism",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.82f,
			MaximumExposure = 3.2f,
			ExposureCompensation = 0.16f,
			ExposureRate = 5.5f,
			OverrideColorAdjustments = true,
			Saturation = 0.86f,
			Contrast = 1.00f,
			Brightness = 1.02f,
			OverrideColorGrading = true,
			GradingMethod = ColorGrading.GradingType.TemperatureControl,
			ColorTempK = 6850f,
			GradingBlendFactor = 0.28f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.46f,
			BloomThreshold = 0.95f,
			BloomSoftKnee = 0.68f,
			BloomScatter = 0.72f,
			BloomSaturation = 0.80f,
			OverrideMotionBlur = true,
			MotionBlurScale = 0.24f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.55f,
			AoRadius = 72,
			AoFalloffRange = 0.82f,
			OverrideSharpen = true,
			SharpenScale = 0.42f,
			SharpenTexelSize = 0.90f,
			BodycamShaderEnabled = true,
			BodycamStrength = 1.0f,
			BodycamFisheye = 0.24f,
			BodycamEdgeCA = 0.40f,
			BodycamSensorNoise = 0.20f,
			BodycamHighlightClip = 0.30f,
			BodycamLensVignette = 0.22f,
			BodycamHudOverlay = true,
			OverrideCamera = true,
			OverrideFov = true,
			FieldOfView = 104f,
			OverrideClipPlanes = false
		} ) );

		// 3. matte_editorial
		list.Add( Make( "matte_editorial", BgsPresetCategory.Cinematic, "movie_filter", "#a78bfa", new BgsGraphicsProfile
		{
			PresetId = "matte_editorial",
			Name = "Matte Editorial Film",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.84f,
			MaximumExposure = 2.60f,
			ExposureRate = 1.8f,
			TonemapMode = Tonemapping.TonemappingMode.ACES,
			ExposureCompensation = 0.00f,
			OverrideColorAdjustments = true,
			Saturation = 0.90f,
			Contrast = 1.01f,
			OverrideFilmGrain = true,
			FilmGrainIntensity = 0.06f,
			FilmGrainResponse = 0.6f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.36f,
			BloomThreshold = 1.08f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.85f,
			LiftColor = new BgsColorData( 0.525f, 0.525f, 0.535f, 1f ),
			GammaColor = new BgsColorData( 0.50f, 0.50f, 0.495f, 1f ),
			GainColor = new BgsColorData( 0.535f, 0.515f, 0.485f, 1f ),
			Vibrance = 0.06f,
			Halation = 0.16f
		} ) );

		// 4. vintage_kodak
		list.Add( Make( "vintage_kodak", BgsPresetCategory.Cinematic, "camera_roll", "#fb923c", new BgsGraphicsProfile
		{
			PresetId = "vintage_kodak",
			Name = "Kodak 35mm Film",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.84f,
			MaximumExposure = 2.60f,
			ExposureRate = 1.8f,
			TonemapMode = Tonemapping.TonemappingMode.ACES,
			ExposureCompensation = 0.04f,
			OverrideColorGrading = true,
			GradingMethod = ColorGrading.GradingType.TemperatureControl,
			ColorTempK = 5800f,
			GradingBlendFactor = 0.55f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.45f,
			BloomThreshold = 1.05f,
			BloomTint = new BgsColorData( 1.0f, 0.92f, 0.80f, 1f ),
			OverrideFilmGrain = true,
			FilmGrainIntensity = 0.14f,
			FilmGrainResponse = 0.55f,
			OverrideVignette = true,
			VignetteIntensity = 0.22f,
			VignetteSmoothness = 0.78f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.85f,
			LiftColor = new BgsColorData( 0.47f, 0.51f, 0.49f, 1f ),
			GammaColor = new BgsColorData( 0.51f, 0.50f, 0.48f, 1f ),
			GainColor = new BgsColorData( 0.57f, 0.52f, 0.44f, 1f ),
			Vibrance = 0.12f,
			Halation = 0.42f,
			LetterboxMode = BgsLetterboxMode.Cinema185
		} ) );

		// 5. film_noir
		list.Add( Make( "film_noir", BgsPresetCategory.Cinematic, "contrast", "#cbd5e1", new BgsGraphicsProfile
		{
			PresetId = "film_noir",
			Name = "Film Noir",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.84f,
			MaximumExposure = 2.60f,
			ExposureRate = 1.8f,
			TonemapMode = Tonemapping.TonemappingMode.ACES,
			ExposureCompensation = -0.15f,
			OverrideColorAdjustments = true,
			Saturation = 0.0f,
			Contrast = 1.03f,
			Brightness = 0.98f,
			OverrideFilmGrain = true,
			FilmGrainIntensity = 0.24f,
			FilmGrainResponse = 0.35f,
			OverrideVignette = true,
			VignetteIntensity = 0.25f,
			VignetteSmoothness = 0.65f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.65f,
			BloomThreshold = 0.95f,
			BloomSaturation = 0.0f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.72f,
			AoRadius = 112
		} ) );

		// 6. silent_mist
		list.Add( Make( "silent_mist", BgsPresetCategory.Cinematic, "foggy", "#94a3b8", new BgsGraphicsProfile
		{
			PresetId = "silent_mist",
			Name = "Silent Mist Horror",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.70f,
			MaximumExposure = 2.60f,
			ExposureRate = 1.8f,
			TonemapMode = Tonemapping.TonemappingMode.HableFilmic,
			ExposureCompensation = -0.22f,
			OverrideColorAdjustments = true,
			Saturation = 0.58f,
			Contrast = 1.04f,
			Brightness = 0.95f,
			OverrideFilmGrain = true,
			FilmGrainIntensity = 0.14f,
			FilmGrainResponse = 0.45f,
			OverrideVignette = true,
			VignetteIntensity = 0.30f,
			VignetteSmoothness = 0.7f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.78f,
			AoRadius = 112,
			OverrideFog = true,
			FogEnabled = true,
			FogDistanceEnabled = true,
			FogDistanceMode = FogMode.Exponential,
			FogStartDistance = 260f,
			FogAttenuationDistance = 1900f,
			FogMaximumOpacity = 0.84f,
			FogHeightEnabled = false,
			FogHeightOffset = 120f,
			FogHeightGradientLength = 900f,
			FogColorSource = FogColorSource.Constant,
			FogColor = new BgsColorData( 0.58f, 0.61f, 0.63f, 1f ),
			FogHeightColor = new BgsColorData( 0.48f, 0.51f, 0.54f, 1f ),
			FogSunLightingEnabled = false,
			FogSkyAffect = 0.55f
		} ) );

	}

	private static void AddStylizedPresets( List<BgsPresetEntry> list )
	{
		// 1. synthwave_sunset
		list.Add( Make( "synthwave_sunset", BgsPresetCategory.Stylized, "nightlife", "#e879f9", new BgsGraphicsProfile
		{
			PresetId = "synthwave_sunset",
			Name = "Synthwave Sunset",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.70f,
			MaximumExposure = 2.60f,
			ExposureRate = 1.8f,
			TonemapMode = Tonemapping.TonemappingMode.ACES,
			ExposureCompensation = -0.05f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Additive,
			BloomStrength = 1.45f,
			BloomThreshold = 0.85f,
			BloomSoftKnee = 0.75f,
			BloomScatter = 0.84f,
			BloomSaturation = 1.35f,
			BloomTint = new BgsColorData( 1.0f, 0.68f, 0.88f, 1f ),
			OverrideChromaticAberration = true,
			ChromaticScale = 0.16f,
			OverrideVignette = true,
			VignetteIntensity = 0.25f,
			VignetteColor = new BgsColorData( 0.10f, 0.02f, 0.16f, 1f ),
			CinematicShaderEnabled = true,
			CinematicStrength = 0.88f,
			LiftColor = new BgsColorData( 0.46f, 0.42f, 0.60f, 1f ),
			GammaColor = new BgsColorData( 0.53f, 0.46f, 0.54f, 1f ),
			GainColor = new BgsColorData( 0.61f, 0.48f, 0.50f, 1f ),
			Vibrance = 0.36f,
			Halation = 0.38f
		} ) );

		// 2. cyberpunk_neon
		list.Add( Make( "cyberpunk_neon", BgsPresetCategory.Stylized, "electric_bolt", "#d946ef", new BgsGraphicsProfile
		{
			PresetId = "cyberpunk_neon",
			Name = "Cyberpunk Neon",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.70f,
			MaximumExposure = 2.60f,
			ExposureRate = 1.8f,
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
			Contrast = 1.03f,
			OverrideChromaticAberration = true,
			ChromaticScale = 0.24f,
			ChromaticOffset = new BgsVec3Data( 8f, 2f, 5f ),
			OverrideVignette = true,
			VignetteIntensity = 0.25f,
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

		// 3. comic_ink
		list.Add( Make( "comic_ink", BgsPresetCategory.Stylized, "draw", "#f43f5e", new BgsGraphicsProfile
		{
			PresetId = "comic_ink",
			Name = "Graphic Novel Ink",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.84f,
			MaximumExposure = 2.60f,
			ExposureRate = 1.8f,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			ExposureCompensation = 0.12f,
			OverrideColorAdjustments = true,
			Saturation = 1.22f,
			Contrast = 1.02f,
			Brightness = 1.03f,
			OverrideSharpen = true,
			SharpenScale = 0.5f,
			StylizedShaderEnabled = true,
			StylizedStrength = 1.0f,
			OutlineStrength = 0.95f,
			OutlineThickness = 1.6f,
			OutlineDepthSensitivity = 1.85f,
			OutlineColor = new BgsColorData( 0.04f, 0.04f, 0.06f, 1f ),
			ColorQuantizeSteps = 6.0f
		} ) );

		// 4. anime_cel
		list.Add( Make( "anime_cel", BgsPresetCategory.Stylized, "brush", "#ec4899", new BgsGraphicsProfile
		{
			PresetId = "anime_cel",
			Name = "Anime / Cel",
			OverrideTonemapping = true,
			AutoExposureEnabled = true,
			MinimumExposure = 0.84f,
			MaximumExposure = 2.60f,
			ExposureRate = 1.8f,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			ExposureCompensation = 0.18f,
			OverrideColorAdjustments = true,
			Saturation = 1.34f,
			Contrast = 1.03f,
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

		// 5. retro_crt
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

	}

	private static void AddStudioPresets( List<BgsPresetEntry> list )
	{
		// 1. map_default
		list.Add( Make( "map_default", BgsPresetCategory.Studio, "restart_alt", "#94a3b8", new BgsGraphicsProfile
		{
			PresetId = "map_default",
			Name = "Map Default"
		} ) );

		// 2. dslr_sony_raw
		list.Add( Make( "dslr_sony_raw", BgsPresetCategory.Studio, "photo_camera", "#60a5fa", new BgsGraphicsProfile
		{
			PresetId = "dslr_sony_raw",
			Name = "DSLR Natural RAW",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 0.90f,
			MaximumExposure = 2.5f,
			ExposureCompensation = 0.06f,
			OverrideColorAdjustments = true,
			Saturation = 1.06f,
			Contrast = 1.02f,
			OverrideBloom = true,
			BloomMode = SceneCamera.BloomAccessor.BloomMode.Screen,
			BloomStrength = 0.30f,
			BloomThreshold = 1.2f,
			OverrideDepthOfField = true,
			DofAutoFocus = true,
			DofAutoFocusSpeed = 9f,
			DofBlurSize = 7.5f,
			DofFocusRange = 950f,
			DofFrontBlur = false,
			DofBackBlur = true,
			DofBladeCount = 9,
			DofBladeRoundness = 0.45f,
			OverrideVignette = true,
			VignetteIntensity = 0.14f,
			VignetteSmoothness = 0.85f,
			OverrideAmbientOcclusion = true,
			AoIntensity = 0.72f,
			AoRadius = 92,
			OverrideSharpen = true,
			SharpenScale = 0.38f,
			CinematicShaderEnabled = true,
			CinematicStrength = 0.55f,
			LiftColor = new BgsColorData( 0.49f, 0.495f, 0.505f, 1f ),
			GainColor = new BgsColorData( 0.515f, 0.51f, 0.50f, 1f ),
			Vibrance = 0.12f
		} ) );

		// 3. studio_showcase
		list.Add( Make( "studio_showcase", BgsPresetCategory.Studio, "photo_camera", "#06b6d4", new BgsGraphicsProfile
		{
			PresetId = "studio_showcase",
			Name = "Studio Showcase",
			OverrideTonemapping = true,
			TonemapMode = Tonemapping.TonemappingMode.AgX,
			AutoExposureEnabled = true,
			MinimumExposure = 1.00f,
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
			AoIntensity = 0.72f,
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

		// 4. tactical_nvg
		list.Add( Make( "tactical_nvg", BgsPresetCategory.Studio, "visibility", "#4ade80", new BgsGraphicsProfile
		{
			PresetId = "tactical_nvg",
			Name = "Tactical Night Ops",
			OverrideSharpen = true,
			SharpenScale = 0.35f,
			VisionShaderEnabled = true,
			VisionMode = BgsVisionMode.NightVision,
			VisionStrength = 0.94f,
			VisionGain = 2.8f,
			VisionNoise = 0.16f
		} ) );

		// 5. thermal_recon
		list.Add( Make( "thermal_recon", BgsPresetCategory.Studio, "whatshot", "#fb7185", new BgsGraphicsProfile
		{
			PresetId = "thermal_recon",
			Name = "Thermal Recon",
			VisionShaderEnabled = true,
			VisionMode = BgsVisionMode.Thermal,
			VisionStrength = 0.96f,
			VisionGain = 2.4f,
			VisionNoise = 0.10f
		} ) );

		// 6. dev_inspector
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

	}

	public static int GetPerformanceScore( BgsPresetEntry entry )
	{
		if ( entry == null || entry.Profile == null ) return 50;
		string id = entry.Id ?? "";
		if ( id == "potato_low" ) return 1;
		if ( id == "competitive_fps" ) return 2;
		if ( id == "vram_clean_hd" ) return 3;
		if ( id == "horizon_fog_boost" ) return 4;
		if ( id == "city_light_cull" ) return 5;
		if ( id == "megamap_smart" ) return 6;
		if ( id == "openworld_crisp" ) return 7;
		if ( id == "balanced_hd" ) return 8;
		if ( id == "map_default" ) return 9;
		if ( id == "natural_eye" ) return 10;
		if ( id == "true_realism_hdr" ) return 11;

		var p = entry.Profile;
		int cost = 20;
		if ( p.OverrideEngineQuality )
		{
			cost += p.ShadowQualityLevel * 4;
			if ( p.SimpleEnvMaps ) cost -= 6;
			if ( !p.GlobalBloomEnabled ) cost -= 3;
		}
		if ( p.OverrideAmbientOcclusion && p.AoIntensity > 0.01f ) cost += 10;
		if ( p.OverrideDepthOfField ) cost += 12;
		if ( p.OverrideBloom && p.BloomStrength > 0.01f ) cost += 4;
		if ( p.OverrideFog && p.FogEnabled ) cost += 5;
		if ( p.CinematicShaderEnabled ) cost += 5;
		if ( p.StylizedShaderEnabled || p.RetroShaderEnabled || p.VisionShaderEnabled || p.BodycamShaderEnabled ) cost += 7;
		if ( p.DayNightMode ) cost += 4;
		return cost;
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
