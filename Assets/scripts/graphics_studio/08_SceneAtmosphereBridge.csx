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
	private bool _shadowStatusBlocked;
	private float _nextShadowRefreshTime;
	private int _lastShadowConfigHash;
	private string _lastShadowDiag = "";
	private bool _ambientSkyWasOverridden;
	private bool _ddgiWasOverridden;
	private bool _envmapWasOverridden;
	private bool _volFogWasOverridden;

	private bool _cycleWasEnabled;
	private float _cycleYaw;
	private bool _dayNightInitialized;
	private float _cycleHours = 12.0f;
	private float _lastProfileHours = -1.0f;
	private sealed class BgsNativeSkyBackup
	{
		public SceneSkyBox Target;
		public Material OriginalMaterial;
	}

	private Material _atmoSkyMat;
	private bool _atmoSkyMatChecked;
	private bool _nativeSkyBlocked;
	private bool _matSetBlocked;
	private bool _skyAttrBlocked;
	private bool _dynamicSkyActive;
	private readonly List<BgsNativeSkyBackup> _savedNativeSkies = new();
	private GameObject _fallbackSkyGo;
	private SkyBox2D _fallbackSkyComp;
	private string _lastSkyDiag = "";
	private float _nextSunDiagTime;
	private string _lastSunDiag = "";

	public float CurrentTimeOfDayHours { get; set; } = 12.0f;
	public bool IsDayNightActive { get; set; }
	public Color CurrentFogColor { get; private set; } = new Color( 0.56f, 0.70f, 0.86f );
	public float CurrentFogOpacity { get; private set; } = 0.42f;
	private string _atmoSkySource = "none";

	private static float Smooth01( float t )
	{
		t = t.Clamp( 0f, 1f );
		return t * t * (3f - 2f * t);
	}

	private static float LerpF( float a, float b, float t ) => a + (b - a) * t;

	private static Color LerpC( Color a, Color b, float t )
	{
		return new Color(
			a.r + (b.r - a.r) * t,
			a.g + (b.g - a.g) * t,
			a.b + (b.b - a.b) * t,
			a.a + (b.a - a.a) * t
		);
	}

	// 8-stop smooth 24h cycle curve: 00:00, 05:00, 06:30, 09:00, 12:30, 17:30, 19:15, 21:15 -> wraps to 24:00
	private static float EvalFloat24( float h, float k0, float k1, float k2, float k3, float k4, float k5, float k6, float k7 )
	{
		if ( h < 5.0f ) return LerpF( k0, k1, Smooth01( h / 5.0f ) );
		if ( h < 6.5f ) return LerpF( k1, k2, Smooth01( (h - 5.0f) / 1.5f ) );
		if ( h < 9.0f ) return LerpF( k2, k3, Smooth01( (h - 6.5f) / 2.5f ) );
		if ( h < 12.5f ) return LerpF( k3, k4, Smooth01( (h - 9.0f) / 3.5f ) );
		if ( h < 17.5f ) return LerpF( k4, k5, Smooth01( (h - 12.5f) / 5.0f ) );
		if ( h < 19.25f ) return LerpF( k5, k6, Smooth01( (h - 17.5f) / 1.75f ) );
		if ( h < 21.25f ) return LerpF( k6, k7, Smooth01( (h - 19.25f) / 2.0f ) );
		return LerpF( k7, k0, Smooth01( (h - 21.25f) / 2.75f ) );
	}

	private static Color EvalColor24( float h, Color k0, Color k1, Color k2, Color k3, Color k4, Color k5, Color k6, Color k7 )
	{
		if ( h < 5.0f ) return LerpC( k0, k1, Smooth01( h / 5.0f ) );
		if ( h < 6.5f ) return LerpC( k1, k2, Smooth01( (h - 5.0f) / 1.5f ) );
		if ( h < 9.0f ) return LerpC( k2, k3, Smooth01( (h - 6.5f) / 2.5f ) );
		if ( h < 12.5f ) return LerpC( k3, k4, Smooth01( (h - 9.0f) / 3.5f ) );
		if ( h < 17.5f ) return LerpC( k4, k5, Smooth01( (h - 12.5f) / 5.0f ) );
		if ( h < 19.25f ) return LerpC( k5, k6, Smooth01( (h - 17.5f) / 1.75f ) );
		if ( h < 21.25f ) return LerpC( k6, k7, Smooth01( (h - 19.25f) / 2.0f ) );
		return LerpC( k7, k0, Smooth01( (h - 21.25f) / 2.75f ) );
	}

	public void ResetCycleTime()
	{
		_dayNightInitialized = false;
		_cycleWasEnabled = false;
		_lastProfileHours = -1.0f;
	}

	public void Apply( BgsGraphicsProfile p, BgsSceneSnapshot snap, bool lockMapLighting, float deltaTime )
	{
		Apply( p, snap, lockMapLighting, deltaTime, null );
	}

	public void Apply( BgsGraphicsProfile p, BgsSceneSnapshot snap, bool lockMapLighting, float deltaTime, Scene scene )
	{
		if ( snap == null || !snap.Captured ) return;

		// Auto-resync directional lights if map changed or lights spawned late
		if ( scene != null )
		{
			bool needsLightResync = snap.DirectionalLights.Count == 0;
			if ( !needsLightResync )
			{
				for ( int i = 0; i < snap.DirectionalLights.Count; i++ )
				{
					if ( snap.DirectionalLights[i] == null || !snap.DirectionalLights[i].Target.IsValid() )
					{
						needsLightResync = true;
						break;
					}
				}
			}
			if ( needsLightResync ) snap.SyncSceneLights( scene );
		}

		bool applyDayNight = p.DayNightMode && !lockMapLighting;
		if ( (p.DayNightMode || p.OverrideLighting) && lockMapLighting && Time.Now >= _nextSunDiagTime )
		{
			_nextSunDiagTime = Time.Now + 3.0f;
			if ( _lastSunDiag != "LOCKED" )
			{
				_lastSunDiag = "LOCKED";
				Log.Info( "[BGS] Sun Engine: BLOCKED by LockMapLighting (turn off Lock Light)" );
			}
		}
		DirectionalLight primarySun = null;
		for ( int si = 0; si < snap.DirectionalLights.Count; si++ )
		{
			var se = snap.DirectionalLights[si];
			if ( se != null && se.Target.IsValid() )
			{
				if ( primarySun == null || se.Target.Enabled ) primarySun = se.Target;
			}
		}
		string prevRot = "none";
		if ( primarySun.IsValid() )
		{
			var pa = primarySun.WorldRotation.Angles();
			prevRot = $"{pa.pitch:0.0},{pa.yaw:0.0}";
		}
		bool applyLighting = (p.OverrideLighting || p.DayNightMode) && !lockMapLighting;
		IsDayNightActive = applyDayNight;

		Color dnAmbient = Color.White;
		Color dnSkyTint = Color.White;
		Color dnDdgiTint = Color.White;
		float dnDdgiIntensity = 1.0f;

		// 1. Directional Light (Full 24h Day/Night Engine OR Manual Sun Override)
		if ( applyDayNight )
		{
			float profHours = p.TimeOfDayHours;
			while ( profHours < 0f ) profHours += 24f;
			while ( profHours >= 24f ) profHours -= 24f;

			if ( !_dayNightInitialized || MathF.Abs( profHours - _lastProfileHours ) > 0.001f )
			{
				_cycleHours = profHours;
				_lastProfileHours = profHours;
				_dayNightInitialized = true;
			}

			if ( p.SunCycleEnabled && deltaTime > 0f )
			{
				// 15 deg/hour: at default speed 4 deg/s, full 24h cycle = 90 seconds
				_cycleHours += (p.SunCycleSpeed.Clamp( 0.1f, 60f ) / 15.0f) * deltaTime;
				while ( _cycleHours >= 24.0f ) _cycleHours -= 24.0f;
				while ( _cycleHours < 0.0f ) _cycleHours += 24.0f;
			}

			float h = _cycleHours;
			CurrentTimeOfDayHours = h;

			float sunElev = MathF.Sin( (h - 6.0f) * (MathF.PI / 12.0f) ) * 68.0f;
			float sunYaw = (p.SunYaw + (h - 6.0f) * 15.0f) % 360.0f;
			if ( sunYaw < 0f ) sunYaw += 360.0f;

			float intensityScale = p.OverrideLighting ? (p.SunIntensity / 2.0f).Clamp( 0.15f, 4.0f ) : 1.0f;
			float baseDayInt = EvalFloat24( h, 0.26f, 0.22f, 1.35f, 2.05f, 2.40f, 1.45f, 0.24f, 0.26f );
			float effectivePitch;
			float effectiveYaw;
			float effectiveIntensity;
			float effectiveHardness;

			if ( sunElev >= -2.0f )
			{
				effectivePitch = MathF.Max( 4.0f, sunElev );
				effectiveYaw = sunYaw;
				float sunFade = Smooth01( (sunElev + 2.0f) / 9.0f );
				effectiveIntensity = baseDayInt * intensityScale * sunFade;
				effectiveHardness = LerpF( 0.35f, 0.52f, Smooth01( sunElev / 60.0f ) );
			}
			else
			{
				// Opposite Moon arc: crosses over at sunElev = -2 deg where intensity ~ 0 (zero shadow pop)
				effectivePitch = MathF.Max( 16.0f, (-sunElev) * 0.65f + 14.0f );
				effectiveYaw = (sunYaw + 180.0f) % 360.0f;
				float moonFade = Smooth01( (-sunElev - 2.0f) / 10.0f );
				effectiveIntensity = p.DayNightMoonlight ? (0.28f * intensityScale * moonFade) : 0.0f;
				effectiveHardness = 0.26f;
			}

			float effectiveTemp = EvalFloat24( h, 9600f, 8400f, 3300f, 5500f, 6200f, 2950f, 8600f, 9600f );
			Color sunCol = EvalColor24( h,
				new Color( 0.34f, 0.52f, 1.00f ), // 00:00 Midnight Moon
				new Color( 0.46f, 0.55f, 0.92f ), // 05:00 Pre-Dawn
				new Color( 1.00f, 0.66f, 0.40f ), // 06:30 Sunrise
				new Color( 1.00f, 0.95f, 0.87f ), // 09:00 Morning
				new Color( 1.00f, 0.98f, 0.93f ), // 12:30 Noon
				new Color( 1.00f, 0.58f, 0.32f ), // 17:30 Golden Sunset
				new Color( 0.44f, 0.52f, 0.92f ), // 19:15 Dusk
				new Color( 0.34f, 0.52f, 1.00f )  // 21:15 Night Moon
			);
			Color skyFill = EvalColor24( h,
				new Color( 0.04f, 0.07f, 0.16f ),
				new Color( 0.12f, 0.15f, 0.28f ),
				new Color( 0.72f, 0.45f, 0.34f ),
				new Color( 0.52f, 0.70f, 0.96f ),
				new Color( 0.50f, 0.70f, 0.98f ),
				new Color( 0.76f, 0.40f, 0.28f ),
				new Color( 0.10f, 0.13f, 0.26f ),
				new Color( 0.04f, 0.07f, 0.16f )
			);
			dnAmbient = EvalColor24( h,
				new Color( 0.08f, 0.11f, 0.20f ),
				new Color( 0.15f, 0.18f, 0.28f ),
				new Color( 0.42f, 0.32f, 0.27f ),
				new Color( 0.44f, 0.48f, 0.56f ),
				new Color( 0.46f, 0.51f, 0.59f ),
				new Color( 0.44f, 0.31f, 0.25f ),
				new Color( 0.13f, 0.16f, 0.27f ),
				new Color( 0.08f, 0.11f, 0.20f )
			);
			CurrentFogColor = EvalColor24( h,
				new Color( 0.025f, 0.040f, 0.085f ), // 00:00 Midnight (dark navy horizon)
				new Color( 0.095f, 0.120f, 0.220f ), // 05:00 Pre-Dawn
				new Color( 0.620f, 0.430f, 0.310f ), // 06:30 Sunrise warm haze
				new Color( 0.560f, 0.700f, 0.860f ), // 09:00 Morning crisp
				new Color( 0.520f, 0.680f, 0.880f ), // 12:30 Noon clear blue
				new Color( 0.660f, 0.370f, 0.220f ), // 17:30 Golden Sunset
				new Color( 0.085f, 0.110f, 0.215f ), // 19:15 Dusk
				new Color( 0.025f, 0.040f, 0.085f )  // 21:15 Night
			);
			CurrentFogOpacity = EvalFloat24( h, 0.34f, 0.30f, 0.28f, 0.22f, 0.18f, 0.30f, 0.32f, 0.34f );
			dnSkyTint = EvalColor24( h,
				new Color( 0.06f, 0.09f, 0.18f ),
				new Color( 0.18f, 0.21f, 0.38f ),
				new Color( 0.95f, 0.66f, 0.48f ),
				new Color( 0.96f, 0.98f, 1.00f ),
				new Color( 1.00f, 1.00f, 1.00f ),
				new Color( 0.98f, 0.62f, 0.42f ),
				new Color( 0.15f, 0.18f, 0.34f ),
				new Color( 0.06f, 0.09f, 0.18f )
			);
			dnDdgiTint = EvalColor24( h,
				new Color( 0.52f, 0.66f, 1.00f ),
				new Color( 0.68f, 0.74f, 0.95f ),
				new Color( 1.00f, 0.86f, 0.74f ),
				new Color( 1.00f, 0.99f, 0.96f ),
				new Color( 1.00f, 1.00f, 1.00f ),
				new Color( 1.00f, 0.84f, 0.70f ),
				new Color( 0.62f, 0.70f, 0.96f ),
				new Color( 0.52f, 0.66f, 1.00f )
			);
			dnDdgiIntensity = EvalFloat24( h, 0.42f, 0.54f, 0.85f, 1.00f, 1.08f, 0.85f, 0.50f, 0.42f );

			var rot = Rotation.From( effectivePitch, effectiveYaw, 0f );
			for ( int i = 0; i < snap.DirectionalLights.Count; i++ )
			{
				var entry = snap.DirectionalLights[i];
				if ( entry == null || !entry.Target.IsValid() ) continue;
				if ( !entry.Target.Enabled && snap.DirectionalLights.Count == 1 && effectiveIntensity > 0.001f ) entry.Target.Enabled = true;
				entry.Target.WorldRotation = rot;
				if ( entry.Target.GameObject.IsValid() ) entry.Target.GameObject.WorldRotation = rot;
				entry.Target.LightColor = sunCol;
				entry.Target.Intensity = effectiveIntensity;
				entry.Target.Temperature = effectiveTemp;
				entry.Target.SkyColor = skyFill;
				if ( p.OverrideLighting )
				{
					entry.Target.Shadows = p.SunShadows;
					entry.Target.ContactShadows = p.SunContactShadows;
					entry.Target.ShadowCascadeCount = p.SunShadowCascades.Clamp( 1, 4 );
					entry.Target.ShadowHardness = p.SunShadowHardness.Clamp( 0f, 1f );
				}
				else
				{
					entry.Target.Shadows = entry.Shadows;
					entry.Target.ShadowHardness = effectiveHardness;
				}
			}
			_lightingWasOverridden = true;
			if ( Time.Now >= _nextSunDiagTime )
			{
				_nextSunDiagTime = Time.Now + 2.0f;
				string actRot = "none";
				bool actEn = false;
				string sunName = "none";
				if ( primarySun.IsValid() )
				{
					var aa = primarySun.WorldRotation.Angles();
					actRot = $"{aa.pitch:0.0},{aa.yaw:0.0}";
					actEn = primarySun.Enabled;
					if ( primarySun.GameObject.IsValid() ) sunName = primarySun.GameObject.Name;
				}
				string sd = $"mode=DN|cycle={p.SunCycleEnabled}|spd={p.SunCycleSpeed:0.0}|dt={deltaTime:0.000}|h={h:0.00}|prev={prevRot}|req={effectivePitch:0.0},{effectiveYaw:0.0}|act={actRot}|en={actEn}|sun={sunName}|int={effectiveIntensity:0.00}|lights={snap.DirectionalLights.Count}";
				if ( sd != _lastSunDiag )
				{
					_lastSunDiag = sd;
					// [BGS] Sun diag silenced for release
				}
			}
		}
		else if ( applyLighting )
		{
			_dayNightInitialized = false;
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
				if ( !entry.Target.Enabled && snap.DirectionalLights.Count == 1 && effectiveIntensity > 0.001f ) entry.Target.Enabled = true;
				entry.Target.WorldRotation = rot;
				if ( entry.Target.GameObject.IsValid() ) entry.Target.GameObject.WorldRotation = rot;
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
			if ( Time.Now >= _nextSunDiagTime )
			{
				_nextSunDiagTime = Time.Now + 2.0f;
				string actRot = "none";
				bool actEn = false;
				string sunName = "none";
				if ( primarySun.IsValid() )
				{
					var aa = primarySun.WorldRotation.Angles();
					actRot = $"{aa.pitch:0.0},{aa.yaw:0.0}";
					actEn = primarySun.Enabled;
					if ( primarySun.GameObject.IsValid() ) sunName = primarySun.GameObject.Name;
				}
				string sd = $"mode=MAN|cycle={p.SunCycleEnabled}|prev={prevRot}|req={effectivePitch:0.0},{effectiveYaw:0.0}|act={actRot}|en={actEn}|sun={sunName}|int={effectiveIntensity:0.00}|lights={snap.DirectionalLights.Count}";
				if ( sd != _lastSunDiag )
				{
					_lastSunDiag = sd;
					// [BGS] Sun diag silenced for release
				}
			}
		}
		else
		{
			_dayNightInitialized = false;
			if ( _lightingWasOverridden )
			{
				snap.RestoreDirectionalLights();
				_lightingWasOverridden = false;
			}
		}

		// 1b. Independent Real-Time Shadow Quality Engine (runs cleanly above lighting & lockMapLighting)
		ApplyShadowQuality( p, snap, scene, applyLighting );

		// 1c. Dynamic Atmospheric Sky (moving physical Sun disc + HDR bloom + stars)
		bool useDynamicSky = !lockMapLighting && p.DayNightAffectSky && (applyDayNight || applyLighting);
		if ( useDynamicSky )
		{
			ApplyDynamicSky( p, snap, scene );
		}
		else if ( _dynamicSkyActive )
		{
			RestoreDynamicSky( snap, scene );
		}

		// 2. AmbientLight & SkyBox2D (manual override OR driven by 24h Day/Night)
		bool applyDayNightSky = applyDayNight && p.DayNightAffectSky;
		bool applyAmbientSky = (p.OverrideAmbientAndSky || applyDayNightSky) && !lockMapLighting;
		if ( applyAmbientSky )
		{
			var ambColor = p.OverrideAmbientAndSky ? p.AmbientColor.ToColor() : dnAmbient;
			foreach ( var entry in snap.AmbientLights )
			{
				if ( !entry.Target.IsValid() ) continue;
				entry.Target.Color = ambColor;
			}

			var skyTint = p.OverrideAmbientAndSky ? p.SkyTint.ToColor() : dnSkyTint;
			foreach ( var entry in snap.SkyBoxes )
			{
				if ( !entry.Target.IsValid() ) continue;
				entry.Target.Tint = skyTint;
				entry.Target.SkyIndirectLighting = p.OverrideAmbientAndSky ? p.SkyIndirectLighting : entry.SkyIndirectLighting;
			}
			_ambientSkyWasOverridden = true;
		}
		else if ( _ambientSkyWasOverridden )
		{
			snap.RestoreAmbientAndSky();
			_ambientSkyWasOverridden = false;
		}

		// 3. Indirect Light Volumes (DDGI runtime adjustments — manual OR 24h Day/Night)
		bool applyDdgi = (p.OverrideIndirectVolumes || applyDayNightSky) && !lockMapLighting;
		if ( applyDdgi )
		{
			var tint = p.OverrideIndirectVolumes ? p.DdgiTint.ToColor() : dnDdgiTint;
			foreach ( var entry in snap.IndirectVolumes )
			{
				if ( !entry.Target.IsValid() ) continue;
				entry.Target.RuntimeTint = tint;
				entry.Target.RuntimeIntensity = p.OverrideIndirectVolumes ? p.DdgiIntensity.Clamp( 0f, 4f ) : (entry.RuntimeIntensity * dnDdgiIntensity).Clamp( 0f, 4f );
				entry.Target.RuntimeContrast = p.OverrideIndirectVolumes ? p.DdgiContrast.Clamp( 0f, 2f ) : entry.RuntimeContrast;
				entry.Target.RuntimeSaturation = p.OverrideIndirectVolumes ? p.DdgiSaturation.Clamp( 0f, 2f ) : entry.RuntimeSaturation;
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
		_dayNightInitialized = false;
		_lastProfileHours = -1.0f;
		IsDayNightActive = false;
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
			entry.Target.IncludeStaticShadowCasters = p.IncludeStaticShadowCasters;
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

	private Material GetAtmosphereSkyMaterial()
	{
		if ( !_atmoSkyMatChecked )
		{
			_atmoSkyMatChecked = true;
			try
			{
				_atmoSkyMat = Material.FromShader( "shaders/bgs_dynamic_sky.shader" );
				if ( _atmoSkyMat != null ) _atmoSkySource = "bgs_dynamic_sky";
			}
			catch ( Exception )
			{
				_atmoSkyMat = null;
			}
			if ( _atmoSkyMat == null )
			{
				try
				{
					_atmoSkyMat = Material.Load( "materials/sky/atmosphere_sky.vmat" );
					if ( _atmoSkyMat != null ) _atmoSkySource = "core_atmosphere_sky";
				}
				catch ( Exception )
				{
					_atmoSkyMat = null;
				}
			}
		}
		return _atmoSkyMat;
	}

	private void ApplyDynamicSky( BgsGraphicsProfile p, BgsSceneSnapshot snap, Scene scene )
	{
		var mat = GetAtmosphereSkyMaterial();
		if ( mat == null )
		{
			LogSkyDiag( "mat=NULL (failed to load bgs_dynamic_sky)" );
			return;
		}

		Vector4 skyParams;
		Vector4 skyMood;
		ComputeSkyShaderParams( p, out skyParams, out skyMood );

		bool matOk = false;
		if ( !_matSetBlocked )
		{
			try
			{
				SetMaterialSkyParamsCore( mat, skyParams, skyMood );
				matOk = true;
			}
			catch ( Exception )
			{
				_matSetBlocked = true;
			}
		}

		int compSwapped = 0;
		if ( snap != null )
		{
			for ( int i = 0; i < snap.SkyBoxes.Count; i++ )
			{
				var entry = snap.SkyBoxes[i];
				if ( entry == null || !entry.Target.IsValid() ) continue;
				if ( entry.Target.SkyMaterial != mat ) entry.Target.SkyMaterial = mat;
				compSwapped++;
			}
		}

		int nativeSwapped = 0;
		bool attrOk = false;
		if ( !_nativeSkyBlocked && scene != null )
		{
			try
			{
				nativeSwapped = ApplyNativeDynamicSkyCore( scene, mat );
			}
			catch ( Exception )
			{
				_nativeSkyBlocked = true;
			}
			if ( !_skyAttrBlocked && _savedNativeSkies.Count > 0 )
			{
				try
				{
					ApplyNativeSkyAttributesCore( skyParams, skyMood );
					attrOk = true;
				}
				catch ( Exception )
				{
					_skyAttrBlocked = true;
				}
			}
		}

		bool useFallback = (compSwapped == 0 && nativeSwapped == 0);
		SetFallbackSky2D( scene, mat, useFallback );
		_dynamicSkyActive = true;

		LogSkyDiag( $"active=1|src={_atmoSkySource}|matSet={matOk}|attrSet={attrOk}|comp={compSwapped}|native={nativeSwapped}|fb={useFallback}" );
	}

	private void ComputeSkyShaderParams( BgsGraphicsProfile p, out Vector4 skyParams, out Vector4 skyMood )
	{
		float nightAmt = 0.0f;
		float cloudCov = 0.34f;
		float overcast = 0.0f;
		float hazeAmt = 0.16f;
		float moodR = 1.0f;
		float moodG = 1.0f;
		float moodB = 1.0f;
		float starBoost = 1.0f;

		if ( p != null && p.DayNightMode )
		{
			float h = _cycleHours;
			float sunElev = MathF.Sin( (h - 6.0f) * (MathF.PI / 12.0f) ) * 68.0f;
			// Smooth physical twilight transition between +4 deg and -7 deg sun elevation
			nightAmt = 1.0f - Smooth01( (sunElev + 7.0f) / 11.0f );
			cloudCov = 0.34f;
			hazeAmt = 0.18f;
		}
		else if ( p != null )
		{
			// Explicit manual lighting: only treat dim cold moonlight as Night
			bool isManualNight = (p.SunIntensity <= 0.50f && p.SunTemperatureK >= 8600f);
			nightAmt = isManualNight ? 1.0f : 0.0f;
		}

		string pid = (p != null && p.PresetId != null) ? p.PresetId : "";
		if ( pid == "coastal_morning" )
		{
			cloudCov = 0.30f; hazeAmt = 0.14f;
		}
		else if ( pid == "warm_mediterranean" )
		{
			cloudCov = 0.22f; hazeAmt = 0.10f; moodR = 1.02f; moodG = 1.00f; moodB = 0.96f;
		}
		else if ( pid == "golden_hour" )
		{
			nightAmt = 0.0f; cloudCov = 0.42f; hazeAmt = 0.24f; moodR = 1.06f; moodG = 0.96f; moodB = 0.86f;
		}
		else if ( pid == "twilight_blue_hour" )
		{
			nightAmt = 0.78f; cloudCov = 0.28f; hazeAmt = 0.18f; starBoost = 0.88f;
		}
		else if ( pid == "moonlit_night" )
		{
			nightAmt = 1.0f; cloudCov = 0.24f; overcast = 0.0f; hazeAmt = 0.10f; starBoost = 1.18f;
		}
		else if ( pid == "moody_overcast" )
		{
			nightAmt = 0.0f; cloudCov = 0.90f; overcast = 0.88f; hazeAmt = 0.30f; starBoost = 0.0f;
		}
		else if ( pid == "nordic_winter" )
		{
			nightAmt = 0.0f; cloudCov = 0.44f; overcast = 0.16f; hazeAmt = 0.16f; moodR = 0.92f; moodG = 0.98f; moodB = 1.06f; starBoost = 0.0f;
		}
		else if ( pid == "desert_mirage" )
		{
			nightAmt = 0.0f; cloudCov = 0.14f; overcast = 0.0f; hazeAmt = 0.34f; moodR = 1.08f; moodG = 0.99f; moodB = 0.84f;
		}
		else if ( pid == "emerald_forest" )
		{
			nightAmt = 0.0f; cloudCov = 0.38f; overcast = 0.04f; hazeAmt = 0.14f; moodR = 0.97f; moodG = 1.02f; moodB = 0.97f;
		}
		else if ( pid == "silent_mist" )
		{
			nightAmt = 0.0f; cloudCov = 0.92f; overcast = 0.94f; hazeAmt = 0.45f; starBoost = 0.0f;
		}

		skyParams = new Vector4( nightAmt, cloudCov, overcast, hazeAmt );
		skyMood = new Vector4( moodR, moodG, moodB, starBoost );
	}

	private void SetMaterialSkyParamsCore( Material mat, Vector4 skyParams, Vector4 skyMood )
	{
		mat.Set( "BgsSkyParams", skyParams );
		mat.Set( "BgsSkyMood", skyMood );
	}

	private void ApplyNativeSkyAttributesCore( Vector4 skyParams, Vector4 skyMood )
	{
		for ( int i = 0; i < _savedNativeSkies.Count; i++ )
		{
			var item = _savedNativeSkies[i];
			if ( item != null && item.Target != null && item.Target.Attributes != null )
			{
				item.Target.Attributes.Set( "BgsSkyParams", skyParams );
				item.Target.Attributes.Set( "BgsSkyMood", skyMood );
			}
		}
	}

	public void RestoreDynamicSky( BgsSceneSnapshot snap, Scene scene )
	{
		if ( !_dynamicSkyActive && _savedNativeSkies.Count == 0 && !_fallbackSkyComp.IsValid() ) return;

		if ( snap != null )
		{
			for ( int i = 0; i < snap.SkyBoxes.Count; i++ )
			{
				var entry = snap.SkyBoxes[i];
				if ( entry == null || !entry.Target.IsValid() ) continue;
				if ( entry.SkyMaterial != null && entry.Target.SkyMaterial != entry.SkyMaterial )
					entry.Target.SkyMaterial = entry.SkyMaterial;
			}
		}

		if ( !_nativeSkyBlocked && _savedNativeSkies.Count > 0 )
		{
			try
			{
				RestoreNativeDynamicSkyCore();
			}
			catch ( Exception )
			{
				_nativeSkyBlocked = true;
				_savedNativeSkies.Clear();
			}
		}

		SetFallbackSky2D( scene, null, false );
		_dynamicSkyActive = false;
		LogSkyDiag( "active=0 (map sky restored)" );
	}

	private int ApplyNativeDynamicSkyCore( Scene scene, Material mat )
	{
		var world = scene.SceneWorld;
		if ( world == null ) return 0;

		int count = 0;
		var active = world.ActiveSkybox;
		if ( active != null )
		{
			SwapNativeSky( active, mat );
			count++;
		}

		foreach ( var obj in world.SceneObjects )
		{
			var sb = obj as SceneSkyBox;
			if ( sb != null && sb != active )
			{
				SwapNativeSky( sb, mat );
				count++;
			}
		}
		return count;
	}

	private void SwapNativeSky( SceneSkyBox sb, Material mat )
	{
		bool tracked = false;
		for ( int i = 0; i < _savedNativeSkies.Count; i++ )
		{
			if ( _savedNativeSkies[i].Target == sb )
			{
				tracked = true;
				break;
			}
		}
		if ( !tracked )
		{
			_savedNativeSkies.Add( new BgsNativeSkyBackup
			{
				Target = sb,
				OriginalMaterial = sb.SkyMaterial
			} );
		}
		if ( sb.SkyMaterial != mat )
		{
			sb.SkyMaterial = mat;
		}
	}

	private void RestoreNativeDynamicSkyCore()
	{
		for ( int i = 0; i < _savedNativeSkies.Count; i++ )
		{
			var item = _savedNativeSkies[i];
			if ( item != null && item.Target != null && item.OriginalMaterial != null )
			{
				item.Target.SkyMaterial = item.OriginalMaterial;
			}
		}
		_savedNativeSkies.Clear();
	}

	private void SetFallbackSky2D( Scene scene, Material mat, bool enable )
	{
		if ( !enable )
		{
			if ( _fallbackSkyComp.IsValid() ) _fallbackSkyComp.Enabled = false;
			return;
		}
		if ( scene == null || mat == null ) return;
		if ( !_fallbackSkyGo.IsValid() )
		{
			_fallbackSkyGo = scene.CreateObject( true );
			_fallbackSkyGo.Name = "BGS_DynamicAtmosphereSky";
			_fallbackSkyComp = _fallbackSkyGo.Components.Create<SkyBox2D>();
		}
		if ( _fallbackSkyComp.IsValid() )
		{
			if ( _fallbackSkyComp.SkyMaterial != mat ) _fallbackSkyComp.SkyMaterial = mat;
			_fallbackSkyComp.Tint = Color.White;
			_fallbackSkyComp.SkyIndirectLighting = false;
			if ( !_fallbackSkyComp.Enabled ) _fallbackSkyComp.Enabled = true;
		}
	}

	private void LogSkyDiag( string msg )
	{
		if ( msg == _lastSkyDiag ) return;
		_lastSkyDiag = msg;
		Log.Info( $"[BGS] Dynamic Sky: {msg}" );
	}

}
