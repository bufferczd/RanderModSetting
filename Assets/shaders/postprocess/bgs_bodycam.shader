// Borealis Graphics Studio: Authentic Bodycam / Unrecord Wide-Angle Fisheye & CMOS Sensor Pass.
// HEADER: Description = "BGS Bodycam Lens";

import sbox.post.v1;

float BgsBodycamHash( uint x, uint y, uint f )
{
	uint h = x * 0x9e3779b9u + y * 0x85ebca6bu + f * 0xc2b2ae35u;
	h ^= h >> 16;
	h *= 0x7feb352du;
	h ^= h >> 15;
	return float( h >> 8 ) / 16777216.0;
}

public struct BgsBodycam : IPostProcess
{
	float Strength = 1.0;
	float Fisheye = 0.34;
	float EdgeCA = 0.48;
	float SensorNoise = 0.24;
	float HighlightClip = 0.40;
	float LensVignette = 0.44;
	float TimeSec = 0.0;

	public float4 Shade( PostInput i )
	{
		float4 src = i.Scene( i.Uv );
		float str = saturate( Strength );
		if ( str <= 0.0001 )
			return src;

		// Aspect-aware wide-angle bodycam fisheye barrel distortion
		float2 p = i.Uv * 2.0 - 1.0;
		float aspect = g_vViewportSize.x / max( g_vViewportSize.y, 1.0 );
		float2 pa = float2( p.x * aspect, p.y );
		float r2 = dot( pa, pa ) / max( aspect * aspect, 1.0 );

		float fish = max( Fisheye, 0.0 ) * str;
		float zoom = 1.0 / (1.0 + fish * 0.64);
		float radial = 1.0 + fish * (0.42 * r2 + 0.24 * r2 * r2);
		float2 warped = p * zoom * radial;
		float2 uv = warped * 0.5 + 0.5;

		// Edge-weighted radial chromatic aberration (sharp center, optical fringe at corners)
		float2 caDir = p * (0.0048 * EdgeCA * (0.20 + r2));
		float3 colR = i.SceneColor( saturate( uv + caDir ) );
		float3 colG = i.SceneColor( saturate( uv ) );
		float3 colB = i.SceneColor( saturate( uv - caDir ) );
		float3 lin = float3( colR.r, colG.g, colB.b );

		// Small-sensor CMOS highlight blowout (bright skies/lamps clip softly to cool white)
		if ( HighlightClip > 0.001 )
		{
			float lumaLin = GetLuminance( lin );
			float clipMask = smoothstep( 0.62, 1.80, lumaLin );
			lin *= 1.0 + HighlightClip * 0.95 * clipMask;
			float newLuma = GetLuminance( lin );
			lin = lerp( lin, newLuma.xxx * float3( 0.97, 0.99, 1.03 ), clipMask * HighlightClip * 0.55 );
		}

		float3 g = SrgbLinearToGamma( saturate( lin ) );

		// Subtle digital bodycam/CCTV unsharp clarity
		float2 px = g_vInvViewportSize.xy * 1.2;
		float3 n0 = SrgbLinearToGamma( saturate( i.SceneColor( saturate( uv + float2( px.x, 0 ) ) ) ) );
		float3 n1 = SrgbLinearToGamma( saturate( i.SceneColor( saturate( uv - float2( px.x, 0 ) ) ) ) );
		float3 n2 = SrgbLinearToGamma( saturate( i.SceneColor( saturate( uv + float2( 0, px.y ) ) ) ) );
		float3 n3 = SrgbLinearToGamma( saturate( i.SceneColor( saturate( uv - float2( 0, px.y ) ) ) ) );
		float3 blurAvg = 0.25 * (n0 + n1 + n2 + n3);
		g = saturate( g + (g - blurAvg) * (0.38 * str) );

		// Clinical CMOS tint + slightly compressed 8-bit shadow floor
		g = saturate( g * float3( 0.965, 1.00, 1.022 ) + float3( 0.008, 0.011, 0.014 ) * (1.0 - g) );

		// Shadow-weighted CMOS ISO noise (2x2 macroblock feel, stronger in dark interiors)
		if ( SensorNoise > 0.001 )
		{
			uint frameIdx = (uint)floor( TimeSec * 24.0 );
			uint2 blockPix = (uint2)floor( i.Position.xy * 0.5 );
			float nL = BgsBodycamHash( blockPix.x, blockPix.y, frameIdx ) - 0.5;
			float nR = BgsBodycamHash( blockPix.x + 17u, blockPix.y + 31u, frameIdx ) - 0.5;
			float nB = BgsBodycamHash( blockPix.x + 53u, blockPix.y + 7u, frameIdx ) - 0.5;
			float lumaG = GetLuminance( g );
			float shadowWeight = lerp( 1.45, 0.25, saturate( lumaG * 1.4 ) );
			float3 iso = float3( nL + nR * 0.26, nL * 0.95, nL + nB * 0.30 ) * SensorNoise * 0.24 * shadowWeight;
			g = saturate( g + iso );
		}

		// Wide-angle optical vignette + soft rounded lens corner hood
		float vigDist = length( float2( p.x * 0.92, p.y ) );
		float vig = 1.0 - smoothstep( 0.55, 1.38, vigDist ) * saturate( LensVignette );
		g *= vig;

		float edgeOut = min( 1.0 - abs( warped.x ), 1.0 - abs( warped.y ) );
		float hoodMask = smoothstep( -0.015, 0.045, edgeOut );
		g *= lerp( 1.0, hoodMask, saturate( fish * 4.0 ) );

		float3 outLin = SrgbGammaToLinear( saturate( g ) );
		return float4( lerp( src.rgb, outLin, str ), src.a );
	}
}
