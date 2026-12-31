// Borealis Graphics Studio: Stylized Anime / Comic Depth+Color Sobel Outlines & Cel Quantization.
// HEADER: Description = "BGS Stylized & Outlines";

import sbox.post.v1;

public struct BgsStylized : IPostProcess
{
	float Strength = 1.0;
	float OutlineStrength = 0.85;
	float OutlineThickness = 1.25;
	float DepthSensitivity = 1.5;
	float3 OutlineColor = float3( 0.06, 0.06, 0.09 );
	float QuantizeSteps = 0.0;

	public float4 Shade( PostInput i )
	{
		float4 src = i.Scene( i.Uv );
		float str = saturate( Strength );
		if ( str <= 0.0001 )
			return src;

		float3 colGamma = SrgbLinearToGamma( saturate( src.rgb ) );

		// Optional smooth cel/posterize quantization on luminance so hue stays clean
		if ( QuantizeSteps >= 2.0 )
		{
			float luma = max( GetLuminance( colGamma ), 0.0001 );
			float qLuma = floor( luma * QuantizeSteps + 0.5 ) / QuantizeSteps;
			colGamma = saturate( colGamma * (qLuma / luma) );
		}

		float edgeMask = 0.0;
		if ( OutlineStrength > 0.001 )
		{
			float2 px = g_vInvViewportSize.xy * max( OutlineThickness, 0.5 );

			// 3x3 Sobel on log-depth for distance-invariant silhouettes
			float dTL = log2( max( i.Depth( i.Uv + float2( -px.x, -px.y ) ), 1.0 ) );
			float dTC = log2( max( i.Depth( i.Uv + float2( 0, -px.y ) ), 1.0 ) );
			float dTR = log2( max( i.Depth( i.Uv + float2( px.x, -px.y ) ), 1.0 ) );
			float dML = log2( max( i.Depth( i.Uv + float2( -px.x, 0 ) ), 1.0 ) );
			float dMR = log2( max( i.Depth( i.Uv + float2( px.x, 0 ) ), 1.0 ) );
			float dBL = log2( max( i.Depth( i.Uv + float2( -px.x, px.y ) ), 1.0 ) );
			float dBC = log2( max( i.Depth( i.Uv + float2( 0, px.y ) ), 1.0 ) );
			float dBR = log2( max( i.Depth( i.Uv + float2( px.x, px.y ) ), 1.0 ) );

			float gxD = -dTL - 2.0 * dML - dBL + dTR + 2.0 * dMR + dBR;
			float gyD = -dTL - 2.0 * dTC - dTR + dBL + 2.0 * dBC + dBR;
			float depthEdge = sqrt( gxD * gxD + gyD * gyD ) * DepthSensitivity;

			// Subtle luminance edge for interior comic/anime detail lines
			float lL = GetLuminance( SrgbLinearToGamma( saturate( i.SceneColor( i.Uv - float2( px.x, 0 ) ) ) ) );
			float lR = GetLuminance( SrgbLinearToGamma( saturate( i.SceneColor( i.Uv + float2( px.x, 0 ) ) ) ) );
			float lT = GetLuminance( SrgbLinearToGamma( saturate( i.SceneColor( i.Uv - float2( 0, px.y ) ) ) ) );
			float lB = GetLuminance( SrgbLinearToGamma( saturate( i.SceneColor( i.Uv + float2( 0, px.y ) ) ) ) );
			float lumaEdge = length( float2( lR - lL, lB - lT ) ) * 0.9;

			// Fade edges cleanly in extreme sky distance
			float centerDepth = i.Depth( i.Uv );
			float distFade = 1.0 - smoothstep( 12000.0, 45000.0, centerDepth );
			float rawEdge = max( smoothstep( 0.18, 0.55, depthEdge ), smoothstep( 0.22, 0.60, lumaEdge ) * 0.55 );
			edgeMask = saturate( rawEdge * distFade * OutlineStrength );
		}

		float3 styledGamma = lerp( colGamma, OutlineColor, edgeMask );
		float3 styledLinear = SrgbGammaToLinear( saturate( styledGamma ) );
		return float4( lerp( src.rgb, styledLinear, str ), src.a );
	}
}
