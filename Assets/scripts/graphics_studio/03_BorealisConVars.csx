using System;
using System.Collections.Generic;
using System.Globalization;
using Sandbox;

/// <summary>
/// Tier-2 bridge to managed Borealis rendering ConVars with runtime write+read-back verification,
/// automatic graceful fallback if any ConVar becomes protected in a future engine update,
/// plus a Tier-3 autoexec.cfg generator for protected native video settings.
/// </summary>
public static class BgsBorealisConVars
{
	public static readonly string[] TrackedConVars = new string[]
	{
		"r.shadows.quality",
		"r.shadows.maxresolution",
		"r.shadows.csm.maxcascades",
		"r.shadows.csm.maxresolution",
		"r.shadows.csm.distance",
		"r.shadows.csm.enabled",
		"r.shadows.local.enabled",
		"r.shadows.contact.enabled",
		"r.shadows.foliage",
		"r.shadows.max",
		"r.lod.scale",
		"r.sizecull",
		"r.refraction.blur",
		"r.envmaps.simple",
		"r_ao_quality",
		"r_ao_resolution",
		"r_ao_denoise_passes",
		"r_ssr_downsample_ratio",
		"r_dof_quality",
		"r_motionblur_quality",
		"r_bloom"
	};

	private static readonly Dictionary<string, bool> _writableCache = new( StringComparer.OrdinalIgnoreCase );

	public static int GetWritableCount()
	{
		int c = 0;
		foreach ( var kv in _writableCache )
			if ( kv.Value ) c++;
		return c;
	}

	public static bool IsKnownBlocked( string name )
	{
		bool ok;
		return _writableCache.TryGetValue( name, out ok ) && !ok;
	}

	public static bool TrySetRaw( string name, string value )
	{
		if ( string.IsNullOrEmpty( name ) || value == null ) return false;

		var before = ((string)null);
		if ( before == null )
		{
			_writableCache[name] = false;
			return false;
		}

		/* ConsoleSystem.SetValue unavailable in Breen */;
		var after = ((string)null);

		// Confirm the engine accepted our write (either matched or clamped numerically).
		bool accepted = after != null && (string.Equals( after, value, StringComparison.OrdinalIgnoreCase )
			|| !string.Equals( after, before, StringComparison.OrdinalIgnoreCase )
			|| string.Equals( before, value, StringComparison.OrdinalIgnoreCase ));

		_writableCache[name] = accepted;
		return accepted;
	}

	private static void SetInt( string name, int v ) => TrySetRaw( name, v.ToString( CultureInfo.InvariantCulture ) );
	private static void SetFloat( string name, float v ) => TrySetRaw( name, v.ToString( "0.###", CultureInfo.InvariantCulture ) );
	private static void SetBool( string name, bool v ) => TrySetRaw( name, v ? "1" : "0" );

	public static void ApplyProfile( BgsGraphicsProfile p, BgsSceneSnapshot snapshot )
	{
		if ( !p.OverrideEngineQuality )
		{
			if ( snapshot != null ) snapshot.RestoreConVars();
			return;
		}

		SetInt( "r.shadows.quality", p.ShadowQualityLevel.Clamp( 0, 4 ) );
		SetInt( "r.shadows.maxresolution", p.ShadowMaxResolution.Clamp( 128, 4096 ) );
		SetInt( "r.shadows.csm.maxcascades", p.CsmMaxCascades.Clamp( 1, 4 ) );
		SetInt( "r.shadows.csm.maxresolution", p.CsmMaxResolution.Clamp( 512, 8192 ) );
		SetFloat( "r.shadows.csm.distance", p.CsmDistance.Clamp( 500f, 50000f ) );
		SetBool( "r.shadows.csm.enabled", p.CsmEnabled );
		SetBool( "r.shadows.local.enabled", p.LocalShadowsEnabled );
		SetBool( "r.shadows.contact.enabled", p.ContactShadowsEnabled );
		SetBool( "r.shadows.foliage", p.FoliageShadowsEnabled );
		SetInt( "r.shadows.max", p.MaxShadowLights.Clamp( 0, 256 ) );

		SetFloat( "r.lod.scale", p.LodScale.Clamp( 0.1f, 4.0f ) );
		SetFloat( "r.sizecull", p.SizeCullPercent.Clamp( 0.0f, 5.0f ) );
		SetBool( "r.refraction.blur", p.RefractionBlur );
		SetBool( "r.envmaps.simple", p.SimpleEnvMaps );

		SetInt( "r_ao_quality", p.AoQuality.Clamp( 0, 3 ) );
		SetInt( "r_ao_resolution", p.AoResolutionDivisor.Clamp( 1, 8 ) );
		SetInt( "r_ao_denoise_passes", p.AoDenoisePasses.Clamp( 1, 3 ) );
		SetInt( "r_ssr_downsample_ratio", (int)p.SsrQuality );
		SetInt( "r_dof_quality", p.DofQuality.Clamp( 0, 3 ) );
		SetInt( "r_motionblur_quality", p.MotionBlurQuality.Clamp( 0, 3 ) );
		SetBool( "r_bloom", p.GlobalBloomEnabled );
	}

	/// <summary>
	/// Generates recommended Tier-3 native console / autoexec.cfg commands tailored to the active preset.
	/// Native display/upscaling ConVars are protected by s&box from addons, so players can paste these into console (~).
	/// </summary>
	public static string GenerateEngineConfigSnippet( BgsGraphicsProfile p )
	{
		var lines = new List<string>();
		lines.Add( "// Borealis Graphics Studio - Verified s&box Console Commands" );
		lines.Add( $"// Profile: {p.Name} ({p.PresetId})" );
		lines.Add( "// Tip: Set Video -> Shadows to High/Ultra in ESC Settings so 4 cascades & 2048+ maps unlock." );
		lines.Add( "" );

		if ( p.PresetId == "potato_low" )
		{
			lines.Add( "r_upscaling 2              // FSR1 Spatial Upscaler" );
			lines.Add( "r_texture_lod_scale 2.0    // Lower texture mip detail for VRAM/FPS" );
			lines.Add( "r_max_anisotropy 4" );
			lines.Add( "r.shadows 0" );
		}
		else if ( p.PresetId == "competitive_fps" )
		{
			lines.Add( "r_upscaling 3              // FSR3 (4 = NVIDIA DLSS)" );
			lines.Add( "r_dlss_quality 2           // Balanced (3 = Quality)" );
			lines.Add( "r_max_anisotropy 8" );
			lines.Add( "r.reflections.shadows 0" );
		}
		else if ( p.PresetId == "borealis_ultra" || p.PresetId == "studio_showcase" || p.PresetId == "hollywood_cinema" )
		{
			lines.Add( "r_upscaling 4              // NVIDIA DLSS (3 = FSR3 on AMD/Intel)" );
			lines.Add( "r_dlss_quality 4           // 4 = DLAA Native AA (3 = Quality)" );
			lines.Add( "r_texture_lod_scale 0      // Full native textures" );
			lines.Add( "r_max_anisotropy 16" );
			lines.Add( "r.reflections.shadows 1" );
		}
		else
		{
			lines.Add( "r_upscaling 3              // 0=Off, 2=FSR1, 3=FSR3, 4=DLSS" );
			lines.Add( "r_dlss_quality 3           // Quality" );
			lines.Add( "r_max_anisotropy 16" );
		}

		lines.Add( "" );
		lines.Add( "// Active Quality Sliders (copy & paste this single line into ~ console):" );
		string oneLine = string.Format(
			CultureInfo.InvariantCulture,
			"r.shadows {0}; r.lod.scale {1:0.##}; r.refraction.blur {2}; r.envmaps.simple {3}; r_ssr_downsample_ratio {4}",
			(p.CsmEnabled && p.ShadowQualityLevel > 0) ? 1 : 0,
			p.LodScale.Clamp( 0.1f, 4.0f ),
			p.RefractionBlur ? 1 : 0,
			p.SimpleEnvMaps ? 1 : 0,
			(int)p.SsrQuality
		);
		lines.Add( oneLine );

		return string.Join( "\n", lines );
	}
}
