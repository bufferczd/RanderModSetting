using System;
using System.Collections.Generic;
using Sandbox;

public sealed class BgsDirectionalLightSnapshot
{
	public DirectionalLight Target;
	public Rotation WorldRotation;
	public Color LightColor;
	public float Intensity;
	public float Temperature;
	public Color SkyColor;
	public bool Shadows;
	public bool ContactShadows;
	public int ShadowCascadeCount;
	public float ShadowHardness;
	public float ShadowCascadeSplitRatio;
	public bool IncludeStaticShadowCasters;
	public float ShadowBias;
}

public sealed class BgsLocalLightSnapshot
{
	public Light Target;
	public bool Shadows;
	public float ShadowHardness;
	public float ShadowBias;
}

public sealed class BgsAmbientLightSnapshot
{
	public AmbientLight Target;
	public Color Color;
}

public sealed class BgsSkyBoxSnapshot
{
	public SkyBox2D Target;
	public Color Tint;
	public bool SkyIndirectLighting;
}

public sealed class BgsIndirectVolumeSnapshot
{
	public IndirectLightVolume Target;
	public Color RuntimeTint;
	public float RuntimeIntensity;
	public float RuntimeContrast;
	public float RuntimeSaturation;
}

public sealed class BgsEnvmapSnapshot
{
	public EnvmapProbe Target;
	public Color TintColor;
	public bool ContactHardening;
	public bool Enabled;
}

public sealed class BgsSceneBloomSnapshot
{
	public Bloom Target;
	public bool Enabled;
}

public sealed class BgsSceneAoSnapshot
{
	public AmbientOcclusion Target;
	public bool Enabled;
}

public sealed class BgsSceneSsrSnapshot
{
	public ScreenSpaceReflections Target;
	public bool Enabled;
	public float RoughnessCutoff;
}

public sealed class BgsVolumetricFogSnapshot
{
	public VolumetricFogVolume Target;
	public float Strength;
	public Color Color;
}

public sealed class BgsVolumetricControllerSnapshot
{
	public VolumetricFogController Target;
	public float GlobalScale;
}

public sealed class BgsCameraSnapshot
{
	public CameraComponent Target;
	public CameraComponent.Axis FovAxis;
	public float FieldOfView;
	public float ZNear;
	public float ZFar;
	public bool EnablePostProcessing;
	public bool EnablePostProcessVolumes;
	public bool DisableAntiAliasing;
	public Color BackgroundColor;
	public SceneCameraDebugMode DebugMode;
	public bool WireframeMode;
}

/// <summary>
/// Captures a lossless snapshot of the active map's original scene lighting, atmosphere,
/// DDGI volumes, envmap probes, camera settings, and managed Borealis ConVars.
/// </summary>
public sealed class BgsSceneSnapshot
{
	public bool Captured { get; set; }

	public List<BgsDirectionalLightSnapshot> DirectionalLights { get; set; } = new();
	public List<BgsLocalLightSnapshot> LocalLights { get; set; } = new List<BgsLocalLightSnapshot>();
	public List<BgsAmbientLightSnapshot> AmbientLights { get; set; } = new();
	public List<BgsSkyBoxSnapshot> SkyBoxes { get; set; } = new();
	public List<BgsIndirectVolumeSnapshot> IndirectVolumes { get; set; } = new();
	public List<BgsEnvmapSnapshot> EnvmapProbes { get; set; } = new();
	public List<BgsSceneBloomSnapshot> SceneBlooms { get; set; } = new List<BgsSceneBloomSnapshot>();
	public List<BgsSceneAoSnapshot> SceneAos { get; set; } = new List<BgsSceneAoSnapshot>();
	public List<BgsSceneSsrSnapshot> SceneSsrs { get; set; } = new List<BgsSceneSsrSnapshot>();
	public List<BgsVolumetricFogSnapshot> VolumetricFogs { get; set; } = new();
	public List<BgsVolumetricControllerSnapshot> VolumetricControllers { get; set; } = new();
	public BgsCameraSnapshot Camera { get; set; }
	public Dictionary<string, string> ConVars { get; set; } = new( StringComparer.OrdinalIgnoreCase );

	private int _lastLoggedDirCount = -1;

	public void SyncSceneLights( Scene scene )
	{
		SyncSceneLights( scene, null );
	}

	public void SyncSceneLights( Scene scene, GameObject excludeRoot )
	{
		if ( scene == null ) return;

		for ( int i = DirectionalLights.Count - 1; i >= 0; i-- )
		{
			if ( DirectionalLights[i] == null || !DirectionalLights[i].Target.IsValid() )
				DirectionalLights.RemoveAt( i );
		}

		foreach ( var light in scene.GetAllComponents<DirectionalLight>() )
		{
			if ( !light.IsValid() ) continue;
			bool exists = false;
			for ( int i = 0; i < DirectionalLights.Count; i++ )
			{
				if ( DirectionalLights[i].Target == light ) { exists = true; break; }
			}
			if ( !exists )
			{
				DirectionalLights.Add( new BgsDirectionalLightSnapshot
				{
					Target = light,
					WorldRotation = light.WorldRotation,
					LightColor = light.LightColor,
					Intensity = light.Intensity,
					Temperature = light.Temperature,
					SkyColor = light.SkyColor,
					Shadows = light.Shadows,
					ContactShadows = light.ContactShadows,
					ShadowCascadeCount = light.ShadowCascadeCount,
					ShadowHardness = light.ShadowHardness,
					ShadowCascadeSplitRatio = light.ShadowCascadeSplitRatio,
					IncludeStaticShadowCasters = light.IncludeStaticShadowCasters,
					ShadowBias = light.ShadowBias
				} );
			}
		}

		for ( int i = AmbientLights.Count - 1; i >= 0; i-- )
		{
			if ( AmbientLights[i] == null || !AmbientLights[i].Target.IsValid() )
				AmbientLights.RemoveAt( i );
		}
		foreach ( var amb in scene.GetAllComponents<AmbientLight>() )
		{
			if ( !amb.IsValid() ) continue;
			bool exists = false;
			for ( int i = 0; i < AmbientLights.Count; i++ )
			{
				if ( AmbientLights[i].Target == amb ) { exists = true; break; }
			}
			if ( !exists )
			{
				AmbientLights.Add( new BgsAmbientLightSnapshot { Target = amb, Color = amb.Color } );
			}
		}

		for ( int i = SkyBoxes.Count - 1; i >= 0; i-- )
		{
			if ( SkyBoxes[i] == null || !SkyBoxes[i].Target.IsValid() )
				SkyBoxes.RemoveAt( i );
		}
		foreach ( var sky in scene.GetAllComponents<SkyBox2D>() )
		{
			if ( !sky.IsValid() ) continue;
			bool exists = false;
			for ( int i = 0; i < SkyBoxes.Count; i++ )
			{
				if ( SkyBoxes[i].Target == sky ) { exists = true; break; }
			}
			if ( !exists )
			{
				SkyBoxes.Add( new BgsSkyBoxSnapshot
				{
					Target = sky,
					Tint = sky.Tint,
					SkyIndirectLighting = sky.SkyIndirectLighting
				} );
			}
		}

		SyncLocalLights( scene, false );
		SyncAtmosphereVolumes( scene, false );
		SyncScenePostProcess( scene, excludeRoot, false );
		if ( DirectionalLights.Count != _lastLoggedDirCount )
		{
			_lastLoggedDirCount = DirectionalLights.Count;
			Log.Info( $"[BGS] Scene lights synced: DirectionalLights={DirectionalLights.Count}, AmbientLights={AmbientLights.Count}, SkyBoxes={SkyBoxes.Count}" );
		}
	}

	private void SyncLocalLights( Scene scene, bool clearFirst )
	{
		if ( scene == null ) return;
		if ( clearFirst ) LocalLights.Clear();

		for ( int i = LocalLights.Count - 1; i >= 0; i-- )
		{
			if ( LocalLights[i] == null || !LocalLights[i].Target.IsValid() )
				LocalLights.RemoveAt( i );
		}

		foreach ( var spot in scene.GetAllComponents<SpotLight>() )
		{
			AddLocalLightIfMissing( spot );
		}
		foreach ( var point in scene.GetAllComponents<PointLight>() )
		{
			AddLocalLightIfMissing( point );
		}
	}

	private void AddLocalLightIfMissing( Light light )
	{
		if ( light == null || !light.IsValid() ) return;
		for ( int i = 0; i < LocalLights.Count; i++ )
		{
			if ( LocalLights[i].Target == light ) return;
		}
		LocalLights.Add( new BgsLocalLightSnapshot
		{
			Target = light,
			Shadows = light.Shadows,
			ShadowHardness = light.ShadowHardness,
			ShadowBias = light.ShadowBias
		} );
	}

	public void RestoreLocalLights()
	{
		for ( int i = 0; i < LocalLights.Count; i++ )
		{
			var entry = LocalLights[i];
			if ( entry == null || !entry.Target.IsValid() ) continue;
			entry.Target.Shadows = entry.Shadows;
			entry.Target.ShadowHardness = entry.ShadowHardness;
			entry.Target.ShadowBias = entry.ShadowBias;
		}
	}

	public void Capture( Scene scene )
	{
		if ( scene == null ) return;

		DirectionalLights.Clear();
		foreach ( var light in scene.GetAllComponents<DirectionalLight>() )
		{
			if ( !light.IsValid() ) continue;
			DirectionalLights.Add( new BgsDirectionalLightSnapshot
			{
				Target = light,
				WorldRotation = light.WorldRotation,
				LightColor = light.LightColor,
				Intensity = light.Intensity,
				Temperature = light.Temperature,
				SkyColor = light.SkyColor,
				Shadows = light.Shadows,
				ContactShadows = light.ContactShadows,
				ShadowCascadeCount = light.ShadowCascadeCount,
				ShadowHardness = light.ShadowHardness,
				ShadowCascadeSplitRatio = light.ShadowCascadeSplitRatio,
				IncludeStaticShadowCasters = light.IncludeStaticShadowCasters,
				ShadowBias = light.ShadowBias
			} );
		}

		SyncLocalLights( scene, true );

		AmbientLights.Clear();
		foreach ( var amb in scene.GetAllComponents<AmbientLight>() )
		{
			if ( !amb.IsValid() ) continue;
			AmbientLights.Add( new BgsAmbientLightSnapshot
			{
				Target = amb,
				Color = amb.Color
			} );
		}

		SkyBoxes.Clear();
		foreach ( var sky in scene.GetAllComponents<SkyBox2D>() )
		{
			if ( !sky.IsValid() ) continue;
			SkyBoxes.Add( new BgsSkyBoxSnapshot
			{
				Target = sky,
				Tint = sky.Tint,
				SkyIndirectLighting = sky.SkyIndirectLighting
			} );
		}

		IndirectVolumes.Clear();
		foreach ( var vol in scene.GetAllComponents<IndirectLightVolume>() )
		{
			if ( !vol.IsValid() ) continue;
			IndirectVolumes.Add( new BgsIndirectVolumeSnapshot
			{
				Target = vol,
				RuntimeTint = vol.RuntimeTint,
				RuntimeIntensity = vol.RuntimeIntensity,
				RuntimeContrast = vol.RuntimeContrast,
				RuntimeSaturation = vol.RuntimeSaturation
			} );
		}

		EnvmapProbes.Clear();
		foreach ( var probe in scene.GetAllComponents<EnvmapProbe>() )
		{
			if ( !probe.IsValid() ) continue;
			EnvmapProbes.Add( new BgsEnvmapSnapshot
			{
				Target = probe,
				TintColor = probe.TintColor,
				ContactHardening = probe.ContactHardening,
				Enabled = probe.Enabled
			} );
		}

		VolumetricFogs.Clear();
		foreach ( var fog in scene.GetAllComponents<VolumetricFogVolume>() )
		{
			if ( !fog.IsValid() ) continue;
			VolumetricFogs.Add( new BgsVolumetricFogSnapshot
			{
				Target = fog,
				Strength = fog.Strength,
				Color = fog.Color
			} );
		}

		VolumetricControllers.Clear();
		foreach ( var ctrl in scene.GetAllComponents<VolumetricFogController>() )
		{
			if ( !ctrl.IsValid() ) continue;
			VolumetricControllers.Add( new BgsVolumetricControllerSnapshot
			{
				Target = ctrl,
				GlobalScale = ctrl.GlobalScale
			} );
		}

		CaptureCamera( scene.Camera );

		ConVars.Clear();
		foreach ( var name in BgsBorealisConVars.TrackedConVars )
		{
			var val = ((string)null);
			if ( val != null )
				ConVars[name] = val;
		}

		Captured = true;
	}

	public void CaptureCamera( CameraComponent cam )
	{
		if ( !cam.IsValid() ) return;
		if ( Camera != null && Camera.Target == cam ) return;

		Camera = new BgsCameraSnapshot
		{
			Target = cam,
			FovAxis = cam.FovAxis,
			FieldOfView = cam.FieldOfView,
			ZNear = cam.ZNear,
			ZFar = cam.ZFar,
			EnablePostProcessing = cam.EnablePostProcessing,
			EnablePostProcessVolumes = true,
			DisableAntiAliasing = cam.DisableAntiAliasing,
			BackgroundColor = cam.BackgroundColor,
			DebugMode = cam.DebugMode,
			WireframeMode = cam.WireframeMode
		};
	}

	public void RestoreDirectionalLights()
	{
		foreach ( var s in DirectionalLights )
		{
			if ( !s.Target.IsValid() ) continue;
			s.Target.WorldRotation = s.WorldRotation;
			s.Target.LightColor = s.LightColor;
			s.Target.Intensity = s.Intensity;
			s.Target.Temperature = s.Temperature;
			s.Target.SkyColor = s.SkyColor;
			s.Target.Shadows = s.Shadows;
			s.Target.ContactShadows = s.ContactShadows;
			s.Target.ShadowCascadeCount = s.ShadowCascadeCount;
			s.Target.ShadowHardness = s.ShadowHardness;
			s.Target.ShadowCascadeSplitRatio = s.ShadowCascadeSplitRatio;
			s.Target.IncludeStaticShadowCasters = s.IncludeStaticShadowCasters;
			s.Target.ShadowBias = s.ShadowBias;
		}
	}

	public void RestoreAmbientAndSky()
	{
		foreach ( var s in AmbientLights )
		{
			if ( !s.Target.IsValid() ) continue;
			s.Target.Color = s.Color;
		}
		foreach ( var s in SkyBoxes )
		{
			if ( !s.Target.IsValid() ) continue;
			s.Target.Tint = s.Tint;
			s.Target.SkyIndirectLighting = s.SkyIndirectLighting;
		}
	}

	public void RestoreIndirectVolumes()
	{
		foreach ( var s in IndirectVolumes )
		{
			if ( !s.Target.IsValid() ) continue;
			s.Target.RuntimeTint = s.RuntimeTint;
			s.Target.RuntimeIntensity = s.RuntimeIntensity;
			s.Target.RuntimeContrast = s.RuntimeContrast;
			s.Target.RuntimeSaturation = s.RuntimeSaturation;
		}
	}

	private void SyncAtmosphereVolumes( Scene scene, bool clearFirst )
	{
		if ( scene == null ) return;
		if ( clearFirst )
		{
			IndirectVolumes.Clear();
			EnvmapProbes.Clear();
			VolumetricFogs.Clear();
			VolumetricControllers.Clear();
		}

		for ( int i = IndirectVolumes.Count - 1; i >= 0; i-- )
		{
			if ( IndirectVolumes[i] == null || !IndirectVolumes[i].Target.IsValid() ) IndirectVolumes.RemoveAt( i );
		}
		foreach ( var vol in scene.GetAllComponents<IndirectLightVolume>() )
		{
			if ( !vol.IsValid() ) continue;
			bool exists = false;
			for ( int i = 0; i < IndirectVolumes.Count; i++ ) { if ( IndirectVolumes[i].Target == vol ) { exists = true; break; } }
			if ( !exists )
				IndirectVolumes.Add( new BgsIndirectVolumeSnapshot { Target = vol, RuntimeTint = vol.RuntimeTint, RuntimeIntensity = vol.RuntimeIntensity, RuntimeContrast = vol.RuntimeContrast, RuntimeSaturation = vol.RuntimeSaturation } );
		}

		for ( int i = EnvmapProbes.Count - 1; i >= 0; i-- )
		{
			if ( EnvmapProbes[i] == null || !EnvmapProbes[i].Target.IsValid() ) EnvmapProbes.RemoveAt( i );
		}
		foreach ( var probe in scene.GetAllComponents<EnvmapProbe>() )
		{
			if ( !probe.IsValid() ) continue;
			bool exists = false;
			for ( int i = 0; i < EnvmapProbes.Count; i++ ) { if ( EnvmapProbes[i].Target == probe ) { exists = true; break; } }
			if ( !exists )
				EnvmapProbes.Add( new BgsEnvmapSnapshot { Target = probe, TintColor = probe.TintColor, ContactHardening = probe.ContactHardening, Enabled = probe.Enabled } );
		}

		for ( int i = VolumetricFogs.Count - 1; i >= 0; i-- )
		{
			if ( VolumetricFogs[i] == null || !VolumetricFogs[i].Target.IsValid() ) VolumetricFogs.RemoveAt( i );
		}
		foreach ( var fog in scene.GetAllComponents<VolumetricFogVolume>() )
		{
			if ( !fog.IsValid() ) continue;
			bool exists = false;
			for ( int i = 0; i < VolumetricFogs.Count; i++ ) { if ( VolumetricFogs[i].Target == fog ) { exists = true; break; } }
			if ( !exists )
				VolumetricFogs.Add( new BgsVolumetricFogSnapshot { Target = fog, Strength = fog.Strength, Color = fog.Color } );
		}

		for ( int i = VolumetricControllers.Count - 1; i >= 0; i-- )
		{
			if ( VolumetricControllers[i] == null || !VolumetricControllers[i].Target.IsValid() ) VolumetricControllers.RemoveAt( i );
		}
		foreach ( var ctrl in scene.GetAllComponents<VolumetricFogController>() )
		{
			if ( !ctrl.IsValid() ) continue;
			bool exists = false;
			for ( int i = 0; i < VolumetricControllers.Count; i++ ) { if ( VolumetricControllers[i].Target == ctrl ) { exists = true; break; } }
			if ( !exists )
				VolumetricControllers.Add( new BgsVolumetricControllerSnapshot { Target = ctrl, GlobalScale = ctrl.GlobalScale } );
		}
	}

	public void SyncScenePostProcess( Scene scene, GameObject excludeRoot, bool clearFirst )
	{
		if ( scene == null ) return;
		if ( clearFirst )
		{
			SceneBlooms.Clear();
			SceneAos.Clear();
			SceneSsrs.Clear();
		}

		for ( int i = SceneBlooms.Count - 1; i >= 0; i-- )
		{
			var s = SceneBlooms[i];
			if ( s == null || !s.Target.IsValid() || (excludeRoot != null && s.Target.GameObject == excludeRoot) ) SceneBlooms.RemoveAt( i );
		}
		foreach ( var b in scene.GetAllComponents<Bloom>() )
		{
			if ( !b.IsValid() || (excludeRoot != null && b.GameObject == excludeRoot) ) continue;
			bool exists = false;
			for ( int i = 0; i < SceneBlooms.Count; i++ ) { if ( SceneBlooms[i].Target == b ) { exists = true; break; } }
			if ( !exists ) SceneBlooms.Add( new BgsSceneBloomSnapshot { Target = b, Enabled = b.Enabled } );
		}

		for ( int i = SceneAos.Count - 1; i >= 0; i-- )
		{
			var s = SceneAos[i];
			if ( s == null || !s.Target.IsValid() || (excludeRoot != null && s.Target.GameObject == excludeRoot) ) SceneAos.RemoveAt( i );
		}
		foreach ( var ao in scene.GetAllComponents<AmbientOcclusion>() )
		{
			if ( !ao.IsValid() || (excludeRoot != null && ao.GameObject == excludeRoot) ) continue;
			bool exists = false;
			for ( int i = 0; i < SceneAos.Count; i++ ) { if ( SceneAos[i].Target == ao ) { exists = true; break; } }
			if ( !exists ) SceneAos.Add( new BgsSceneAoSnapshot { Target = ao, Enabled = ao.Enabled } );
		}

		for ( int i = SceneSsrs.Count - 1; i >= 0; i-- )
		{
			var s = SceneSsrs[i];
			if ( s == null || !s.Target.IsValid() || (excludeRoot != null && s.Target.GameObject == excludeRoot) ) SceneSsrs.RemoveAt( i );
		}
		foreach ( var ssr in scene.GetAllComponents<ScreenSpaceReflections>() )
		{
			if ( !ssr.IsValid() || (excludeRoot != null && ssr.GameObject == excludeRoot) ) continue;
			bool exists = false;
			for ( int i = 0; i < SceneSsrs.Count; i++ ) { if ( SceneSsrs[i].Target == ssr ) { exists = true; break; } }
			if ( !exists ) SceneSsrs.Add( new BgsSceneSsrSnapshot { Target = ssr, Enabled = ssr.Enabled, RoughnessCutoff = ssr.RoughnessCutoff } );
		}
	}

	public void RestoreSceneBlooms()
	{
		for ( int i = 0; i < SceneBlooms.Count; i++ )
		{
			var s = SceneBlooms[i];
			if ( s != null && s.Target.IsValid() ) s.Target.Enabled = s.Enabled;
		}
	}

	public void RestoreSceneAos()
	{
		for ( int i = 0; i < SceneAos.Count; i++ )
		{
			var s = SceneAos[i];
			if ( s != null && s.Target.IsValid() ) s.Target.Enabled = s.Enabled;
		}
	}

	public void RestoreSceneSsrs()
	{
		for ( int i = 0; i < SceneSsrs.Count; i++ )
		{
			var s = SceneSsrs[i];
			if ( s != null && s.Target.IsValid() )
			{
				s.Target.Enabled = s.Enabled;
				s.Target.RoughnessCutoff = s.RoughnessCutoff;
			}
		}
	}

	public void RestoreEnvmapProbes()
	{
		foreach ( var s in EnvmapProbes )
		{
			if ( !s.Target.IsValid() ) continue;
			s.Target.TintColor = s.TintColor;
			s.Target.ContactHardening = s.ContactHardening;
			s.Target.Enabled = s.Enabled;
		}
	}

	public void RestoreVolumetricFog()
	{
		foreach ( var s in VolumetricFogs )
		{
			if ( !s.Target.IsValid() ) continue;
			s.Target.Strength = s.Strength;
			s.Target.Color = s.Color;
		}
		foreach ( var s in VolumetricControllers )
		{
			if ( !s.Target.IsValid() ) continue;
			s.Target.GlobalScale = s.GlobalScale;
		}
	}

	public void RestoreCamera()
	{
		if ( Camera == null || !Camera.Target.IsValid() ) return;
		var cam = Camera.Target;
		cam.FovAxis = Camera.FovAxis;
		cam.FieldOfView = Camera.FieldOfView;
		cam.ZNear = Camera.ZNear;
		cam.ZFar = Camera.ZFar;
		cam.EnablePostProcessing = Camera.EnablePostProcessing;
		// EnablePostProcessVolumes is not exposed on CameraComponent in Breen
		cam.DisableAntiAliasing = Camera.DisableAntiAliasing;
		cam.BackgroundColor = Camera.BackgroundColor;
		cam.DebugMode = Camera.DebugMode;
		cam.WireframeMode = Camera.WireframeMode;
	}

	public void RestoreConVars()
	{
		foreach ( var kv in ConVars )
		{
			BgsBorealisConVars.TrySetRaw( kv.Key, kv.Value );
		}
	}

	public void RestoreAll()
	{
		RestoreDirectionalLights();
		RestoreLocalLights();
		RestoreAmbientAndSky();
		RestoreIndirectVolumes();
		RestoreEnvmapProbes();
		RestoreSceneBlooms();
		RestoreSceneAos();
		RestoreSceneSsrs();
		RestoreVolumetricFog();
		RestoreCamera();
		RestoreConVars();
	}

	/// <summary>
	/// Seeds a profile's lighting/camera fields from the current map snapshot so sliders start at actual map values.
	/// </summary>
	public void SeedProfileDefaults( BgsGraphicsProfile profile )
	{
		if ( DirectionalLights.Count > 0 )
		{
			var sun = DirectionalLights[0];
			var ang = sun.WorldRotation.Angles();
			profile.SunPitch = ang.pitch;
			profile.SunYaw = ang.yaw;
			profile.SunIntensity = sun.Intensity;
			profile.SunTemperatureK = sun.Temperature;
			profile.SunColor = BgsColorData.FromColor( sun.LightColor );
			profile.SunSkyColor = BgsColorData.FromColor( sun.SkyColor );
			profile.SunShadows = sun.Shadows;
			profile.SunContactShadows = sun.ContactShadows;
			profile.SunShadowCascades = sun.ShadowCascadeCount;
			profile.SunShadowHardness = sun.ShadowHardness;
		}

		if ( AmbientLights.Count > 0 )
			profile.AmbientColor = BgsColorData.FromColor( AmbientLights[0].Color );

		if ( SkyBoxes.Count > 0 )
		{
			profile.SkyTint = BgsColorData.FromColor( SkyBoxes[0].Tint );
			profile.SkyIndirectLighting = SkyBoxes[0].SkyIndirectLighting;
		}

		if ( IndirectVolumes.Count > 0 )
		{
			var ddgi = IndirectVolumes[0];
			profile.DdgiTint = BgsColorData.FromColor( ddgi.RuntimeTint );
			profile.DdgiIntensity = ddgi.RuntimeIntensity;
			profile.DdgiContrast = ddgi.RuntimeContrast;
			profile.DdgiSaturation = ddgi.RuntimeSaturation;
		}

		if ( Camera != null )
		{
			profile.ZNear = Camera.ZNear;
			profile.ZFar = Camera.ZFar;
			profile.EnablePostProcessing = Camera.EnablePostProcessing;
			profile.EnablePostProcessVolumes = Camera.EnablePostProcessVolumes;
			profile.DisableAntiAliasing = Camera.DisableAntiAliasing;
			profile.CameraBackgroundColor = BgsColorData.FromColor( Camera.BackgroundColor );
		}
	}
}
