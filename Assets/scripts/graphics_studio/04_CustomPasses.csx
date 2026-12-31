using System;
using Sandbox;
using Sandbox.Rendering;

/// <summary>
/// Cinematic 3-Way Color Grading (Lift / Gamma / Gain), Vibrance, Filmic Halation & Letterbox.
/// Registered with [PostProcessMenu] so it also works natively in Sandbox's Effects tab and Camera Entities.
/// </summary>
[PostProcessMenu, Title( "#bgs.effect.cinematic.title" ), Icon( "movie_filter" ), ClassName( "bgs_cinematic" )]
[Group( "#bgs.effect.group" )]
public sealed class BgsCinematicEffect : PostProcessPass
{
	[Property, Range( 0f, 1f )]
	public float Strength { get; set; } = 0.0f;

	[Property]
	public Color Lift { get; set; } = new Color( 0.5f, 0.5f, 0.5f );

	[Property]
	public Color Gamma { get; set; } = new Color( 0.5f, 0.5f, 0.5f );

	[Property]
	public Color Gain { get; set; } = new Color( 0.5f, 0.5f, 0.5f );

	[Property, Range( -1f, 1.5f )]
	public float Vibrance { get; set; } = 0.0f;

	[Property, Range( 0f, 1.5f )]
	public float Halation { get; set; } = 0.0f;

	[Property]
	public BgsLetterboxMode Letterbox { get; set; } = BgsLetterboxMode.Off;

	private Material _material = Material.FromShader( "shaders/postprocess/bgs_cinematic.shader" );

	public override void Render()
	{
		float strength = Weighted( x => ((BgsCinematicEffect)x).Strength );
		if ( strength <= 0.001f ) return;

		var attr = ViewAttributes;
		attr.Set( "Strength", strength );
		attr.Set( "Lift", new Vector3( Lift.r, Lift.g, Lift.b ) );
		attr.Set( "Gamma", new Vector3( Gamma.r, Gamma.g, Gamma.b ) );
		attr.Set( "Gain", new Vector3( Gain.r, Gain.g, Gain.b ) );
		attr.Set( "Vibrance", Weighted( x => ((BgsCinematicEffect)x).Vibrance, true ) );
		attr.Set( "Halation", Weighted( x => ((BgsCinematicEffect)x).Halation, true ) );

		float aspect = 0f;
		switch ( Letterbox )
		{
			case BgsLetterboxMode.Cinema185: aspect = 1.85f; break;
			case BgsLetterboxMode.Scope235: aspect = 2.35f; break;
			case BgsLetterboxMode.Anamorphic239: aspect = 2.39f; break;
			case BgsLetterboxMode.Classic43: aspect = -1.333333f; break;
			default: aspect = 0f; break;
		}
		attr.Set( "TargetAspect", aspect );

		DrawPass( _material, Stage.AfterPostProcess, 110, "BGS Cinematic" );
	}
}

/// <summary>
/// Stylized Anime / Comic Sobel Depth+Color Outlines and Cel Quantization.
/// </summary>
[PostProcessMenu, Title( "#bgs.effect.stylized.title" ), Icon( "brush" ), ClassName( "bgs_stylized" )]
[Group( "#bgs.effect.group" )]
public sealed class BgsStylizedEffect : PostProcessPass
{
	[Property, Range( 0f, 1f )]
	public float Strength { get; set; } = 0.0f;

	[Property, Range( 0f, 1f )]
	public float OutlineStrength { get; set; } = 0.85f;

	[Property, Range( 0.5f, 4f )]
	public float OutlineThickness { get; set; } = 1.25f;

	[Property, Range( 0.2f, 5f )]
	public float DepthSensitivity { get; set; } = 1.5f;

	[Property]
	public Color OutlineColor { get; set; } = new Color( 0.06f, 0.06f, 0.09f );

	[Property, Range( 0f, 24f )]
	public float QuantizeSteps { get; set; } = 0.0f;

	private Material _material = Material.FromShader( "shaders/postprocess/bgs_stylized.shader" );

	public override void Render()
	{
		float strength = Weighted( x => ((BgsStylizedEffect)x).Strength );
		if ( strength <= 0.001f ) return;

		var attr = ViewAttributes;
		attr.Set( "Strength", strength );
		attr.Set( "OutlineStrength", Weighted( x => ((BgsStylizedEffect)x).OutlineStrength, true ) );
		attr.Set( "OutlineThickness", Weighted( x => ((BgsStylizedEffect)x).OutlineThickness, true ) );
		attr.Set( "DepthSensitivity", Weighted( x => ((BgsStylizedEffect)x).DepthSensitivity, true ) );
		attr.Set( "OutlineColor", new Vector3( OutlineColor.r, OutlineColor.g, OutlineColor.b ) );
		attr.Set( "QuantizeSteps", Weighted( x => ((BgsStylizedEffect)x).QuantizeSteps, true ) );

		DrawPass( _material, Stage.AfterPostProcess, 130, "BGS Stylized" );
	}
}

/// <summary>
/// Retro CRT Curvature, Scanlines, RGB Phosphor Mask, Ordered Bayer Dithering & VHS Jitter.
/// </summary>
[PostProcessMenu, Title( "#bgs.effect.retro.title" ), Icon( "tv" ), ClassName( "bgs_retro" )]
[Group( "#bgs.effect.group" )]
public sealed class BgsRetroEffect : PostProcessPass
{
	[Property, Range( 0f, 1f )]
	public float Strength { get; set; } = 0.0f;

	[Property, Range( 0f, 0.6f )]
	public float Curvature { get; set; } = 0.14f;

	[Property, Range( 0f, 1f )]
	public float Scanlines { get; set; } = 0.45f;

	[Property, Range( 0f, 1f )]
	public float PhosphorMask { get; set; } = 0.25f;

	[Property, Range( 0f, 1f )]
	public float DitherStrength { get; set; } = 0.55f;

	[Property, Range( 2, 8 )]
	public int BitDepth { get; set; } = 5;

	[Property, Range( 0f, 1f )]
	public float VhsJitter { get; set; } = 0.2f;

	private Material _material = Material.FromShader( "shaders/postprocess/bgs_retro.shader" );

	public override void Render()
	{
		float strength = Weighted( x => ((BgsRetroEffect)x).Strength );
		if ( strength <= 0.001f ) return;

		var attr = ViewAttributes;
		attr.Set( "Strength", strength );
		attr.Set( "Curvature", Weighted( x => ((BgsRetroEffect)x).Curvature, true ) );
		attr.Set( "Scanlines", Weighted( x => ((BgsRetroEffect)x).Scanlines, true ) );
		attr.Set( "PhosphorMask", Weighted( x => ((BgsRetroEffect)x).PhosphorMask, true ) );
		attr.Set( "DitherStrength", Weighted( x => ((BgsRetroEffect)x).DitherStrength, true ) );
		attr.Set( "BitDepth", (float)BitDepth.Clamp( 2, 8 ) );
		attr.Set( "VhsJitter", Weighted( x => ((BgsRetroEffect)x).VhsJitter, true ) );
		attr.Set( "TimeSec", (float)(Time.NowDouble % 3600.0) );

		DrawPass( _material, Stage.AfterPostProcess, 290, "BGS Retro CRT" );
	}
}

/// <summary>
/// Tactical Night Vision (NVG) & Depth/Luminance Thermal Vision modes.
/// </summary>
[PostProcessMenu, Title( "#bgs.effect.vision.title" ), Icon( "visibility" ), ClassName( "bgs_vision" )]
[Group( "#bgs.effect.group" )]
public sealed class BgsVisionEffect : PostProcessPass
{
	[Property, Range( 0f, 1f )]
	public float Strength { get; set; } = 0.0f;

	[Property]
	public BgsVisionMode Mode { get; set; } = BgsVisionMode.NightVision;

	[Property, Range( 0.5f, 6f )]
	public float Gain { get; set; } = 2.6f;

	[Property, Range( 0f, 0.6f )]
	public float NoiseAmount { get; set; } = 0.18f;

	private Material _material = Material.FromShader( "shaders/postprocess/bgs_vision.shader" );

	public override void Render()
	{
		float strength = Weighted( x => ((BgsVisionEffect)x).Strength );
		if ( strength <= 0.001f || Mode == BgsVisionMode.Off ) return;

		var attr = ViewAttributes;
		attr.Set( "Strength", strength );
		attr.Set( "Mode", (int)Mode );
		attr.Set( "Gain", Weighted( x => ((BgsVisionEffect)x).Gain, true ) );
		attr.Set( "NoiseAmount", Weighted( x => ((BgsVisionEffect)x).NoiseAmount, true ) );
		attr.Set( "TimeSec", (float)(Time.NowDouble % 3600.0) );

		DrawPass( _material, Stage.AfterPostProcess, 260, "BGS Vision" );
	}
}

/// <summary>
/// Authentic Bodycam / Unrecord Wide-Angle Fisheye Lens, Radial CA, CMOS ISO Grain & Highlight Blowout.
/// </summary>
[PostProcessMenu, Title( "#bgs.effect.bodycam.title" ), Icon( "videocam" ), ClassName( "bgs_bodycam" )]
[Group( "#bgs.effect.group" )]
public sealed class BgsBodycamEffect : PostProcessPass
{
	[Property, Range( 0f, 1f )]
	public float Strength { get; set; } = 0.0f;

	[Property, Range( 0f, 0.8f )]
	public float Fisheye { get; set; } = 0.34f;

	[Property, Range( 0f, 1.5f )]
	public float EdgeCA { get; set; } = 0.48f;

	[Property, Range( 0f, 1f )]
	public float SensorNoise { get; set; } = 0.24f;

	[Property, Range( 0f, 1.5f )]
	public float HighlightClip { get; set; } = 0.40f;

	[Property, Range( 0f, 1f )]
	public float LensVignette { get; set; } = 0.44f;

	private Material _material = Material.FromShader( "shaders/postprocess/bgs_bodycam.shader" );

	public override void Render()
	{
		float strength = Weighted( x => ((BgsBodycamEffect)x).Strength );
		if ( strength <= 0.001f ) return;

		var attr = ViewAttributes;
		attr.Set( "Strength", strength );
		attr.Set( "Fisheye", Weighted( x => ((BgsBodycamEffect)x).Fisheye, true ) );
		attr.Set( "EdgeCA", Weighted( x => ((BgsBodycamEffect)x).EdgeCA, true ) );
		attr.Set( "SensorNoise", Weighted( x => ((BgsBodycamEffect)x).SensorNoise, true ) );
		attr.Set( "HighlightClip", Weighted( x => ((BgsBodycamEffect)x).HighlightClip, true ) );
		attr.Set( "LensVignette", Weighted( x => ((BgsBodycamEffect)x).LensVignette, true ) );
		attr.Set( "TimeSec", (float)(Time.NowDouble % 3600.0) );

		DrawPass( _material, Stage.AfterPostProcess, 275, "BGS Bodycam" );
	}
}
