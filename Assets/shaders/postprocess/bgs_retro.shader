// Borealis Graphics Studio: Retro CRT, Scanlines, RGB Phosphor Mask, Ordered Bayer Dither & VHS Jitter.
// HEADER: Description = "BGS Retro CRT / PS1";

import sbox.post.v1;

static const float BgsBayer4x4[16] =
{
	 0.0 / 16.0,  8.0 / 16.0,  2.0 / 16.0, 10.0 / 16.0,
	12.0 / 16.0,  4.0 / 16.0, 14.0 / 16.0,  6.0 / 16.0,
	 3.0 / 16.0, 11.0 / 16.0,  1.0 / 16.0,  9.0 / 16.0,
	15.0 / 16.0,  7.0 / 16.0, 13.0 / 16.0,  5.0 / 16.0
};

float BgsHash( uint x, uint y )
{
	uint h = x * 0x9e3779b9u + y * 0x85ebca6bu;
	h ^= h >> 16;
	h *= 0x7feb352du;
	h ^= h >> 15;
	return float( h >> 8 ) / 16777216.0;
}

public struct BgsRetro : IPostProcess
{
	float Strength = 1.0;
	float Curvature = 0.14;
	float Scanlines = 0.45;
	float PhosphorMask = 0.25;
	float DitherStrength = 0.55;
	float BitDepth = 5.0;
	float VhsJitter = 0.2;
	float TimeSec = 0.0;

	public float4 Shade( PostInput i )
	{
		float4 src = i.Scene( i.Uv );
		float str = saturate( Strength );
		if ( str <= 0.0001 )
			return src;

		// CRT barrel curvature
		float2 p = i.Uv * 2.0 - 1.0;
		float2 curved = p * (1.0 + Curvature * 0.45 * p.yx * p.yx);
		float2 uv = curved * 0.5 + 0.5;

		// Subtle VHS horizontal line wobble + rolling tracking band
		if ( VhsJitter > 0.001 )
		{
			uint lineIdx = (uint)(saturate( uv.y ) * 360.0);
			uint frameIdx = (uint)floor( TimeSec * 30.0 );
			float n = BgsHash( lineIdx, frameIdx ) - 0.5;
			float sweep = frac( TimeSec * 0.22 );
			float band = 1.0 - smoothstep( 0.005, 0.04, abs( uv.y - sweep ) );
			uv.x += (n * 0.004 + band * n * 0.018) * VhsJitter;
		}

		// Slight horizontal chroma bleed
		float bleed = (0.0018 * VhsJitter) + (0.0006 * Curvature);
		float r = i.SceneColor( saturate( uv + float2( bleed, 0 ) ) ).r;
		float g = i.SceneColor( saturate( uv ) ).g;
		float b = i.SceneColor( saturate( uv - float2( bleed, 0 ) ) ).b;
		float3 col = SrgbLinearToGamma( saturate( float3( r, g, b ) ) );

		// Ordered Bayer dithering + PS1/PS2 color bit-depth reduction
		float levels = max( exp2( clamp( BitDepth, 2.0, 8.0 ) ) - 1.0, 3.0 );
		if ( DitherStrength > 0.001 || BitDepth < 7.9 )
		{
			uint2 pix = (uint2)floor( i.Position.xy );
			float bayer = BgsBayer4x4[(pix.y & 3u) * 4u + (pix.x & 3u)] - 0.5;
			float3 dithered = col + (bayer * DitherStrength) / levels;
			col = saturate( floor( dithered * levels + 0.5 ) / levels );
		}

		// Anti-aliased CRT scanlines
		if ( Scanlines > 0.001 )
		{
			float row = uv.y * 270.0;
			float resolved = 1.0 - smoothstep( 0.35, 1.0, fwidth( row ) );
			float wave = 0.5 + 0.5 * sin( row * 6.2831853 ) * resolved;
			col *= 1.0 - Scanlines * wave * 0.48;
		}

		// RGB aperture grille phosphor subpixel tint
		if ( PhosphorMask > 0.001 )
		{
			uint sub = ((uint)floor( i.Position.x )) % 3u;
			float3 mask = sub == 0u ? float3( 1.08, 0.88, 0.88 )
				: (sub == 1u ? float3( 0.88, 1.08, 0.88 ) : float3( 0.88, 0.88, 1.08 ));
			col *= lerp( float3( 1.0, 1.0, 1.0 ), mask, PhosphorMask );
		}

		// Soft CRT tube edge mask & subtle corner vignette
		if ( Curvature > 0.001 )
		{
			col *= 1.0 - 0.14 * dot( p, p ) * saturate( Curvature * 4.0 );
			float edge = min( 1.0 - abs( curved.x ), 1.0 - abs( curved.y ) );
			col *= smoothstep( 0.0, max( fwidth( edge ), 0.002 ), edge );
		}

		float3 outLinear = SrgbGammaToLinear( saturate( col ) );
		return float4( lerp( src.rgb, outLinear, str ), src.a );
	}
}
