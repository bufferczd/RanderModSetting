using System;
using Sandbox;

/// <summary>
/// Applies local, non-destructive overrides to the active scene's lighting, sun (Time of Day),
/// skybox tint, DDGI IndirectLightVolumes, EnvmapProbes, and VolumetricFogVolumes.
/// Restores exact map originals from BgsSceneSnapshot whenever an override is turned off.
/// </summary>
public sealed class BgsSceneAtmosphereBridge
{
	private bool _lightingWasOverridden;
	private bool _qualityWasOverridden;
	private bool _sceneLightApiBlocked = true;
	private bool _cycleWasEnabled;
	private float _cycleYaw;
	private bool _shadowStatusBlocked;
	private float _nextShadowRefreshTime;
	private int _lastShadowConfigHash;
	private string _lastShadowDiag = "";
	private bool _ambientSkyWasOverridden;
	private bool _ddgiWasOverridden;
	private bool _envmapWasOverridden;
	private bool _volFogWasOverridden;

	public void Apply( BgsGraphicsProfile p, BgsSceneSnapshot snap, bool lockMapLighting, float deltaTime )
	{
		Apply( p, snap, lockMapLighting, deltaTime, null );
	}

	public void Apply( BgsGraphicsProfile p, BgsSceneSnapshot snap, bool lockMapLighting, float deltaTime, Scene scene )
	{
		if ( snap == null || !snap.Captured ) return;

		// 1. Directional Light (Sun / Time of Day — non-mutating full day/night cycle)
		bool applyLighting = p.OverrideLighting && !lockMapLighting;
		if ( applyLighting )
		{
			float effectiveYaw = p.SunYaw;
			float effectivePitch = p.SunPitch;
			float effectiveIntensity = p.SunIntensity;

			if ( p.SunCycleEnabled )
			{
				if ( !_cycleWasEnabled )
				{
					_cycleYaw = p.SunYaw;
					_cycleWasEnabled = true;
				}
				if ( deltaTime > 0f )
					_cycleYaw = (_cycleYaw + p.SunCycleSpeed * deltaTime) % 360f;

				effectiveYaw = _cycleYaw;
				float wave = MathF.Sin( _cycleYaw * MathF.PI / 180f );
				effectivePitch = wave >= 0f ? (2f + 70f * wave) : (2f + 18f * wave);
				float horizonFade = ((effectivePitch + 4f) / 14f).Clamp( 0f, 1f );
				effectiveIntensity = p.SunIntensity * horizonFade;
			}
			else
			{
				_cycleWasEnabled = false;
			}

			var rot = Rotation.From( effectivePitch, effectiveYaw, 0f );
			var sunColor = p.SunColor.ToColor();
			var skyColor = p.SunSkyColor.ToColor();

			foreach ( var entry in snap.DirectionalLights )
			{
				if ( !entry.Target.IsValid() ) continue;
				entry.Target.WorldRotation = rot;
				entry.Target.LightColor = sunColor;
				entry.Target.Intensity = effectiveIntensity;
				entry.Target.Temperature = p.SunTemperatureK;
				entry.Target.SkyColor = skyColor;
				entry.Target.Shadows = p.SunShadows;
				entry.Target.ContactShadows = p.SunContactShadows;
				entry.Target.ShadowCascadeCount = p.SunShadowCascades.Clamp( 1, 4 );
				entry.Target.ShadowHardness = p.SunShadowHardness.Clamp( 0f, 1f );
			}
			_lightingWasOverridden = true;
		}
		else if ( _lightingWasOverridden )
		{
			snap.RestoreDirectionalLights();
			_lightingWasOverridden = false;
		}

		// 1b. Independent Real-Time Shadow Quality Engine (runs cleanly above lighting & lockMapLighting)
		ApplyShadowQuality( p, snap, scene, applyLighting );

		// 2. AmbientLight & SkyBox2D
		bool applyAmbientSky = p.OverrideAmbientAndSky && !lockMapLighting;
		if ( applyAmbientSky )
		{
			var ambColor = p.AmbientColor.ToColor();
			foreach ( var entry in snap.AmbientLights )
			{
				if ( !entry.Target.IsValid() ) continue;
				entry.Target.Color = ambColor;
			}

			var skyTint = p.SkyTint.ToColor();
			foreach ( var entry in snap.SkyBoxes )
			{
				if ( !entry.Target.IsValid() ) continue;
				entry.Target.Tint = skyTint;
				entry.Target.SkyIndirectLighting = p.SkyIndirectLighting;
			}
			_ambientSkyWasOverridden = true;
		}
		else if ( _ambientSkyWasOverridden )
		{
			snap.RestoreAmbientAndSky();
			_ambientSkyWasOverridden = false;
		}

		// 3. Indirect Light Volumes (DDGI runtime adjustments — no editor bake required)
		bool applyDdgi = p.OverrideIndirectVolumes && !lockMapLighting;
		if ( applyDdgi )
		{
			var tint = p.DdgiTint.ToColor();
			foreach ( var entry in snap.IndirectVolumes )
			{
				if ( !entry.Target.IsValid() ) continue;
				entry.Target.RuntimeTint = tint;
				entry.Target.RuntimeIntensity = p.DdgiIntensity.Clamp( 0f, 4f );
				entry.Target.RuntimeContrast = p.DdgiContrast.Clamp( 0f, 2f );
				entry.Target.RuntimeSaturation = p.DdgiSaturation.Clamp( 0f, 2f );
			}
			_ddgiWasOverridden = true;
		}
		else if ( _ddgiWasOverridden )
		{
			snap.RestoreIndirectVolumes();
			_ddgiWasOverridden = false;
		}

		// 4. Envmap Probes (Lighting override + Simple Envmaps FPS mode)
		bool applyEnvmap = p.OverrideEnvmapProbes && !lockMapLighting;
		bool simpleEnv = p.OverrideEngineQuality && p.SimpleEnvMaps;
		if ( applyEnvmap || simpleEnv )
		{
			var tint = p.EnvmapTint.ToColor();
			for ( int i = 0; i < snap.EnvmapProbes.Count; i++ )
			{
				var entry = snap.EnvmapProbes[i];
				if ( entry == null || !entry.Target.IsValid() ) continue;
				if ( simpleEnv )
				{
					entry.Target.ContactHardening = false;
					entry.Target.Enabled = false;
				}
				else
				{
					entry.Target.Enabled = entry.Enabled;
					entry.Target.TintColor = tint;
					entry.Target.ContactHardening = p.EnvmapContactHardening;
				}
			}
			_envmapWasOverridden = true;
		}
		else if ( _envmapWasOverridden )
		{
			snap.RestoreEnvmapProbes();
			_envmapWasOverridden = false;
		}

		// 5. Volumetric Fog Volumes & Controller
		if ( p.OverrideVolumetricFog )
		{
			var fogCol = p.VolumetricFogColor.ToColor();
			foreach ( var entry in snap.VolumetricFogs )
			{
				if ( !entry.Target.IsValid() ) continue;
				entry.Target.Strength = p.VolumetricFogStrength.Clamp( 0f, 1f );
				entry.Target.Color = fogCol;
			}
			foreach ( var entry in snap.VolumetricControllers )
			{
				if ( !entry.Target.IsValid() ) continue;
				entry.Target.GlobalScale = p.VolumetricFogGlobalScale.Clamp( 0f, 4f );
			}
			_volFogWasOverridden = true;
		}
		else if ( _volFogWasOverridden )
		{
			snap.RestoreVolumetricFog();
			_volFogWasOverridden = false;
		}
	}

	public void ResetTracking()
	{
		_qualityWasOverridden = false;
		_cycleWasEnabled = false;
		_lastShadowConfigHash = 0;
		_lastShadowDiag = "";
		_lightingWasOverridden = false;
		_ambientSkyWasOverridden = false;
		_ddgiWasOverridden = false;
		_envmapWasOverridden = false;
		_volFogWasOverridden = false;
	}

	private static int SnapPow2( int val, int minVal, int maxVal )
	{
		int clamped = val.Clamp( minVal, maxVal );
		int p = minVal;
		while ( p * 2 <= clamped && p * 2 <= maxVal ) p *= 2;
		if ( p * 2 <= maxVal && (clamped - p) > (p * 2 - clamped) ) p *= 2;
		return p;
	}

	private void ApplyShadowQuality( BgsGraphicsProfile p, BgsSceneSnapshot snap, Scene scene, bool applyLighting )
	{
		if ( !p.OverrideEngineQuality )
		{
			if ( _qualityWasOverridden )
			{
				if ( !applyLighting ) snap.RestoreDirectionalLights();
				snap.RestoreLocalLights();
				TryResetSceneLightNative( scene );
				_qualityWasOverridden = false;
				_lastShadowConfigHash = 0;
				_lastShadowDiag = "RESTORED";
				Log.Info( "[BGS] Shadow Engine: RESTORED defaults" );
			}
			return;
		}

		int lvl = p.ShadowQualityLevel.Clamp( 0, 4 );
		bool sunSh = p.CsmEnabled && lvl > 0;
		bool contactSh = p.ContactShadowsEnabled && lvl >= 2;
		int cascades = sunSh ? p.CsmMaxCascades.Clamp( 1, 4 ) : 1;
		float splitRatio = p.ShadowCascadeSplitRatio.Clamp( 0f, 1f );
		float hardness = applyLighting
			? p.SunShadowHardness.Clamp( 0f, 1f )
			: (lvl >= 4 ? 0.35f : (lvl == 3 ? 0.55f : (lvl == 2 ? 0.72f : 0.90f)));
		int sunRes = sunSh ? SnapPow2( p.CsmMaxResolution, 256, 4096 ) : 0;
		int localRes = (p.LocalShadowsEnabled && lvl > 0) ? SnapPow2( p.ShadowMaxResolution, 128, 2048 ) : 0;
		float distScale = (p.CsmDistance / 15000f).Clamp( 0.1f, 4.0f );
		float bias = p.ShadowBias.Clamp( 0f, 0.05f );

		// 1) DirectionalLight component controls
		DirectionalLight primarySun = null;
		for ( int i = 0; i < snap.DirectionalLights.Count; i++ )
		{
			var entry = snap.DirectionalLights[i];
			if ( entry == null || !entry.Target.IsValid() ) continue;
			if ( primarySun == null ) primarySun = entry.Target;
			entry.Target.Shadows = sunSh;
			entry.Target.ContactShadows = contactSh;
			entry.Target.ShadowCascadeCount = cascades;
			entry.Target.ShadowCascadeSplitRatio = splitRatio;
			entry.Target.IncludeStaticShadowCasters = p.IncludeStaticShadowCasters ? true : entry.IncludeStaticShadowCasters;
			entry.Target.ShadowHardness = hardness;
			entry.Target.ShadowBias = bias > 0.00001f ? bias : entry.ShadowBias;
		}

		int cfgHash = 17;
		cfgHash = cfgHash * 31 + lvl;
		cfgHash = cfgHash * 31 + (sunSh ? 1 : 0);
		cfgHash = cfgHash * 31 + (contactSh ? 1 : 0);
		cfgHash = cfgHash * 31 + cascades;
		cfgHash = cfgHash * 31 + sunRes;
		cfgHash = cfgHash * 31 + localRes;
		cfgHash = cfgHash * 31 + (int)(distScale * 100f);
		cfgHash = cfgHash * 31 + (int)(splitRatio * 100f);
		cfgHash = cfgHash * 31 + (int)(bias * 10000f);
		cfgHash = cfgHash * 31 + (p.IncludeStaticShadowCasters ? 1 : 0);
		cfgHash = cfgHash * 31 + (p.LocalShadowsEnabled ? 1 : 0);
		cfgHash = cfgHash * 31 + p.MaxShadowLights;
		cfgHash = cfgHash * 31 + snap.DirectionalLights.Count;
		cfgHash = cfgHash * 31 + snap.LocalLights.Count;

		bool dirty = (cfgHash != _lastShadowConfigHash) || !_qualityWasOverridden;
		bool periodic = Time.Now >= _nextShadowRefreshTime;
		if ( dirty || periodic )
		{
			_nextShadowRefreshTime = Time.Now + 0.4f;
			_lastShadowConfigHash = cfgHash;

			// 2) Distance-prioritized local lights (SpotLight / PointLight)
			int enabledLocal = ApplyLocalLightShadows( p, snap, scene, lvl, bias );

			// 3) Native SceneLight resolution + cascade distance scale (Breen-guarded)
			int sdlCount = 0;
			int slCount = 0;
			if ( !_sceneLightApiBlocked && scene != null )
			{
				try
				{
					ApplySceneLightNative( scene, sunSh, contactSh, cascades, sunRes, distScale, localRes, out sdlCount, out slCount );
				}
				catch ( Exception ex )
				{
					_sceneLightApiBlocked = true;
					Log.Warning( $"[BGS] SceneLight native API unavailable in Breen (using Component API): {ex.Message}" );
				}
			}

			if ( dirty )
			{
				string status = TryReadShadowStatus( primarySun );
				string diag = $"lvl={lvl}|sun={sunSh}|cs={contactSh}|cas={cascades}|res={sunRes}|dist={distScale:0.00}x|split={splitRatio:0.00}|static={p.IncludeStaticShadowCasters}|local={enabledLocal}/{snap.LocalLights.Count}|native={sdlCount}/{slCount}|status={status}";
				if ( diag != _lastShadowDiag )
				{
					_lastShadowDiag = diag;
					Log.Info( $"[BGS] Shadow Engine: {diag}" );
				}
			}
		}

		_qualityWasOverridden = true;
	}

	private int ApplyLocalLightShadows( BgsGraphicsProfile p, BgsSceneSnapshot snap, Scene scene, int lvl, float bias )
	{
		int total = snap.LocalLights.Count;
		if ( total == 0 ) return 0;

		int maxAllowed = (p.LocalShadowsEnabled && lvl > 0) ? p.MaxShadowLights.Clamp( 0, 256 ) : 0;
		if ( maxAllowed <= 0 )
		{
			for ( int i = 0; i < total; i++ )
			{
				var e = snap.LocalLights[i];
				if ( e != null && e.Target.IsValid() ) e.Target.Shadows = false;
			}
			return 0;
		}

		Vector3 camPos = Vector3.Zero;
		bool hasCam = scene != null && scene.Camera != null && scene.Camera.IsValid();
		if ( hasCam ) camPos = scene.Camera.WorldPosition;

		// Build small index + distance arrays (zero lambdas, 100% Breen-safe)
		var indices = new int[total];
		var distSq = new float[total];
		for ( int i = 0; i < total; i++ )
		{
			indices[i] = i;
			var e = snap.LocalLights[i];
			if ( e == null || !e.Target.IsValid() || !e.Shadows )
			{
				distSq[i] = float.MaxValue;
			}
			else if ( hasCam )
			{
				Vector3 delta = e.Target.WorldPosition - camPos;
				distSq[i] = delta.LengthSquared;
			}
			else
			{
				distSq[i] = i;
			}
		}

		// Simple insertion sort by distance
		for ( int i = 1; i < total; i++ )
		{
			int keyIdx = indices[i];
			float keyDist = distSq[i];
			int j = i - 1;
			while ( j >= 0 && distSq[j] > keyDist )
			{
				indices[j + 1] = indices[j];
				distSq[j + 1] = distSq[j];
				j--;
			}
			indices[j + 1] = keyIdx;
			distSq[j + 1] = keyDist;
		}

		int enabledCount = 0;
		for ( int rank = 0; rank < total; rank++ )
		{
			var e = snap.LocalLights[indices[rank]];
			if ( e == null || !e.Target.IsValid() ) continue;
			bool allow = e.Shadows && enabledCount < maxAllowed;
			e.Target.Shadows = allow;
			if ( bias > 0.00001f ) e.Target.ShadowBias = bias;
			else e.Target.ShadowBias = e.ShadowBias;
			if ( allow ) enabledCount++;
		}
		return enabledCount;
	}

	private void ApplySceneLightNative( Scene scene, bool sunSh, bool contactSh, int cascades, int sunRes, float distScale, int localRes, out int sdlCount, out int slCount )
	{
		sdlCount = 0;
		slCount = 0;
		var world = scene.SceneWorld;
		if ( world == null ) return;

		foreach ( var obj in world.SceneObjects )
		{
			var sdl = obj as SceneDirectionalLight;
			if ( sdl != null )
			{
				sdl.ShadowsEnabled = sunSh;
				sdl.ContactShadows = contactSh;
				sdl.ShadowCascadeCount = cascades;
				sdl.ShadowTextureResolution = sunRes;
				sdl.SetCascadeDistanceScale( distScale );
				sdlCount++;
				continue;
			}
			var sl = obj as SceneLight;
			if ( sl != null )
			{
				sl.ShadowTextureResolution = localRes;
				slCount++;
			}
		}
	}

	private void TryResetSceneLightNative( Scene scene )
	{
		if ( _sceneLightApiBlocked || scene == null ) return;
		try
		{
			ResetSceneLightNativeCore( scene );
		}
		catch ( Exception )
		{
			_sceneLightApiBlocked = true;
		}
	}

	private void ResetSceneLightNativeCore( Scene scene )
	{
		var world = scene.SceneWorld;
		if ( world == null ) return;
		foreach ( var obj in world.SceneObjects )
		{
			var sdl = obj as SceneDirectionalLight;
			if ( sdl != null )
			{
				sdl.ShadowTextureResolution = 0;
				sdl.SetCascadeDistanceScale( 1.0f );
				continue;
			}
			var sl = obj as SceneLight;
			if ( sl != null )
			{
				sl.ShadowTextureResolution = 0;
			}
		}
	}

	private string TryReadShadowStatus( DirectionalLight sun )
	{
		if ( _shadowStatusBlocked || sun == null || !sun.IsValid() ) return "n/a";
		try
		{
			return ReadShadowStatusCore( sun );
		}
		catch ( Exception )
		{
			_shadowStatusBlocked = true;
			return "unavailable";
		}
	}

	private string ReadShadowStatusCore( DirectionalLight sun )
	{
		return sun.ShadowStatus ?? "empty";
	}
}
