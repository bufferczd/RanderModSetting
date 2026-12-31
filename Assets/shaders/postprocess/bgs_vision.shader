// Borealis Graphics Studio: Tactical Night Vision (NVG) & Depth/Luminance Thermal Vision.
// HEADER: Description = "BGS Tactical Vision";

import sbox.post.v1;

float BgsVisionHash( float2 p, float t )
{
	float3 p3 = frac( float3( p.xyx ) * 0.1031 + t * 0.071 );
	p3 += dot( p3, p3.yzx + 33.33 );
	return frac( (p3.x + p3.y) * p3.z );
}

float3 BgsThermalPalette( float v )
{
	v = saturate( v );
	float3 c0 = float3( 0.04, 0.02, 0.18 ); // Cold deep navy
	float3 c1 = float3( 0.36, 0.04, 0.56 ); // Cool purple
	float3 c2 = float3( 0.88, 0.16, 0.24 ); // Warm red-magenta
	float3 c3 = float3( 1.00, 0.68, 0.06 ); // Hot orange-gold
	float3 c4 = float3( 1.00, 0.99, 0.88 ); // White-hot peak

	if ( v < 0.25 ) return lerp( c0, c1, v / 0.25 );
	if ( v < 0.55 ) return lerp( c1, c2, (v - 0.25) / 0.30 );
	if ( v < 0.82 ) return lerp( c2, c3, (v - 0.55) / 0.27 );
	return lerp( c3, c4, (v - 0.82) / 0.18 );
}

public struct BgsVision : IPostProcess
{
	float Strength = 1.0;
	int Mode = 1; // 1 = Night Vision (NVG), 2 = Thermal
	float Gain = 2.6;
	float NoiseAmount = 0.18;
	float TimeSec = 0.0;

	public float4 Shade( PostInput i )
	{
		float4 src = i.Scene( i.Uv );
		float str = saturate( Strength );
		if ( str <= 0.0001 || Mode <= 0 )
			return src;

		float3 gammaCol = SrgbLinearToGamma( saturate( src.rgb ) );
		float luma = GetLuminance( gammaCol );
		float grain = (BgsVisionHash( floor( i.Position.xy ), TimeSec ) - 0.5) * NoiseAmount;

		float3 visGamma = gammaCol;

		if ( Mode == 1 )
		{
			// Night Vision (Green Phosphor Amplification + Optical Goggle Rim)
			float amp = saturate( pow( max( luma * Gain, 0.0 ), 0.72 ) + grain );
			float scan = 0.95 + 0.05 * sin( i.Position.y * 1.5 );
			visGamma = float3( amp * 0.18, amp * 1.0, amp * 0.34 ) * scan;

			// Soft circular optical vignette
			float2 d = i.Uv - 0.5;
			d.x *= g_vViewportSize.x / max( g_vViewportSize.y, 1.0 );
			float rim = 1.0 - smoothstep( 0.42, 0.64, length( d ) );
			visGamma *= rim;
		}
		else
		{
			// Thermal Vision (Combines Scene Luminance + Proximity Weighting)
			float dist = i.Depth( i.Uv );
			float nearHeat = 1.0 - smoothstep( 80.0, 2600.0, dist );
			float heat = saturate( luma * (0.55 + Gain * 0.22) + nearHeat * 0.28 + grain * 0.35 );
			visGamma = BgsThermalPalette( heat );
		}

		float3 visLinear = SrgbGammaToLinear( saturate( visGamma ) );
		return float4( lerp( src.rgb, visLinear, str ), src.a );
	}
}
