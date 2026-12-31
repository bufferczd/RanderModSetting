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
	float Fisheye = 0.24;
	float EdgeCA = 0.40;
	float SensorNoise = 0.20;
	float HighlightClip = 0.30;
	float LensVignette = 0.22;
	float TimeSec = 0.0;

	public float4 Shade( PostInput i )
	{
		float4 src = i.Scene( i.Uv );
		float str = saturate( Strength );
		if ( str <= 0.0001 )
			return src;

		// Auto-fit wide-angle fisheye distortion: fills 100% of frame with zero black side bezels
		float2 p = i.Uv * 2.0 - 1.0;
		float aspect = g_vViewportSize.x / max( g_vViewportSize.y, 1.0 );
		float2 pa = float2( p.x * aspect, p.y );
		float r2 = dot( pa, pa ) / max( aspect * aspect, 1.0 );
		float r2Corner = 1.0 + 1.0 / max( aspect * aspect, 1.0 );

		float fish = max( Fisheye, 0.0 ) * str;
		float maxRadial = 1.0 + fish * (0.42 * r2Corner + 0.18 * r2Corner * r2Corner);
		float radial = 1.0 + fish * (0.42 * r2 + 0.18 * r2 * r2);
		float2 warped = p * (radial / maxRadial);
		float2 uv = saturate( warped * 0.5 + 0.5 );

		// Edge-weighted radial chromatic aberration (sharp center, realistic lens fringe at corners)
		float2 caDir = p * (0.0042 * EdgeCA * (0.15 + r2));
		float3 colR = i.SceneColor( saturate( uv + caDir ) );
		float3 colG = i.SceneColor( uv );
		float3 colB = i.SceneColor( saturate( uv - caDir ) );
		float3 lin = float3( colR.r, colG.g, colB.b );

		// Small-sensor CMOS highlight blowout (bright skies & lamps softly clip to cool white)
		if ( HighlightClip > 0.001 )
		{
			float lumaLin = GetLuminance( lin );
			float clipMask = smoothstep( 0.68, 1.85, lumaLin );
			lin *= 1.0 + HighlightClip * 0.85 * clipMask;
			float newLuma = GetLuminance( lin );
			lin = lerp( lin, newLuma.xxx * float3( 0.97, 0.99, 1.03 ), clipMask * HighlightClip * 0.48 );
		}

		float3 g = SrgbLinearToGamma( saturate( lin ) );

		// Subtle digital bodycam unsharp clarity
		float2 px = g_vInvViewportSize.xy * 1.15;
		float3 n0 = SrgbLinearToGamma( saturate( i.SceneColor( saturate( uv + float2( px.x, 0 ) ) ) ) );
		float3 n1 = SrgbLinearToGamma( saturate( i.SceneColor( saturate( uv - float2( px.x, 0 ) ) ) ) );
		float3 n2 = SrgbLinearToGamma( saturate( i.SceneColor( saturate( uv + float2( 0, px.y ) ) ) ) );
		float3 n3 = SrgbLinearToGamma( saturate( i.SceneColor( saturate( uv - float2( 0, px.y ) ) ) ) );
		float3 blurAvg = 0.25 * (n0 + n1 + n2 + n3);
		g = saturate( g + (g - blurAvg) * (0.30 * str) );

		// Auto-ISO CMOS shadow lift: keeps dark interiors readable like real high-ISO bodycams
		float lumaPre = GetLuminance( g );
		float darkMask = pow( 1.0 - saturate( lumaPre ), 2.4 );
		g = saturate( g + darkMask * (0.055 * str) * float3( 0.93, 0.97, 1.06 ) );

		// Perceptual S-curve for tactile bodycam punch without crushing shadows
		float3 sCurve = g * g * (3.0 - 2.0 * g);
		g = lerp( g, sCurve, 0.14 * str );

		// Slight clinical CMOS cool balance
		g = saturate( g * float3( 0.975, 1.00, 1.018 ) );

		// Shadow-weighted CMOS ISO noise (subtle in daylight, authentic grain in dark interiors)
		if ( SensorNoise > 0.001 )
		{
			uint frameIdx = (uint)floor( TimeSec * 24.0 );
			uint2 blockPix = (uint2)floor( i.Position.xy * 0.5 );
			float nL = BgsBodycamHash( blockPix.x, blockPix.y, frameIdx ) - 0.5;
			float nR = BgsBodycamHash( blockPix.x + 17u, blockPix.y + 31u, frameIdx ) - 0.5;
			float nB = BgsBodycamHash( blockPix.x + 53u, blockPix.y + 7u, frameIdx ) - 0.5;
			float lumaG = GetLuminance( g );
			float shadowWeight = lerp( 1.35, 0.22, saturate( lumaG * 1.5 ) );
			float3 iso = float3( nL + nR * 0.24, nL * 0.95, nL + nB * 0.28 ) * SensorNoise * 0.18 * shadowWeight;
			g = saturate( g + iso );
		}

		// Soft optical corner vignette (never crushes shadows or adds hard black bezels)
		float vigDist = length( float2( p.x * 0.86, p.y ) );
		float vig = 1.0 - smoothstep( 0.68, 1.48, vigDist ) * saturate( LensVignette ) * 0.62;
		g *= vig;

		float3 outLin = SrgbGammaToLinear( saturate( g ) );
		return float4( lerp( src.rgb, outLin, str ), src.a );
	}
}
