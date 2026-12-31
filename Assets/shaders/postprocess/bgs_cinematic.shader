// Borealis Graphics Studio: Cinematic 3-Way Grading (Lift/Gamma/Gain), Vibrance, Halation & Letterbox.
// HEADER: Description = "BGS Cinematic Grade";

import sbox.post.v1;

public struct BgsCinematic : IPostProcess
{
	float Strength = 1.0;
	float3 Lift = float3( 0.5, 0.5, 0.5 );
	float3 Gamma = float3( 0.5, 0.5, 0.5 );
	float3 Gain = float3( 0.5, 0.5, 0.5 );
	float Vibrance = 0.0;
	float Halation = 0.0;
	float TargetAspect = 0.0; // >0: horizontal letterbox (e.g. 2.39), <0: vertical pillarbox (e.g. -1.3333)

	public float4 Shade( PostInput i )
	{
		float4 src = i.Scene( i.Uv );
		float str = saturate( Strength );
		if ( str <= 0.0001 )
			return src;

		float3 col = src.rgb;

		// Subtle filmic halation (warm red-orange glow bleeding around bright highlights)
		if ( Halation > 0.001 )
		{
			float2 px = g_vInvViewportSize.xy * 3.5;
			float3 h0 = max( i.SceneColor( i.Uv + float2( px.x, 0 ) ) - 0.85, 0.0 );
			float3 h1 = max( i.SceneColor( i.Uv - float2( px.x, 0 ) ) - 0.85, 0.0 );
			float3 h2 = max( i.SceneColor( i.Uv + float2( 0, px.y ) ) - 0.85, 0.0 );
			float3 h3 = max( i.SceneColor( i.Uv - float2( 0, px.y ) ) - 0.85, 0.0 );
			float3 h4 = max( i.SceneColor( i.Uv + float2( px.x * 2.0, px.y * 2.0 ) ) - 0.85, 0.0 );
			float3 h5 = max( i.SceneColor( i.Uv - float2( px.x * 2.0, px.y * 2.0 ) ) - 0.85, 0.0 );
			float3 halo = (h0 + h1 + h2 + h3 + 0.5 * (h4 + h5)) / 5.0;
			col += halo * float3( 1.0, 0.34, 0.14 ) * Halation * 0.65;
		}

		// Work in perceptual gamma space for Lift / Gamma / Gain & Vibrance
		float3 g = SrgbLinearToGamma( saturate( col ) );

		// Neutral controls are 0.5; map gently to shadow lift, midtone power, highlight gain
		float3 liftOffset = (Lift - 0.5) * 0.45;
		float3 gainMult = max( 1.0 + (Gain - 0.5) * 1.3, 0.05 );
		float3 gammaPower = exp2( -(Gamma - 0.5) * 1.4 );

		g = g * gainMult + liftOffset * (1.0 - g);
		g = pow( saturate( g ), gammaPower );

		// Smart Vibrance: boosts muted colors while protecting saturated hues
		if ( abs( Vibrance ) > 0.001 )
		{
			float luma = GetLuminance( g );
			float maxC = max( max( g.r, g.g ), g.b );
			float minC = min( min( g.r, g.g ), g.b );
			float sat = maxC - minC;
			float boost = Vibrance * (1.0 - sat);
			g = saturate( lerp( luma.xxx, g, 1.0 + boost ) );
		}

		float3 gradedLinear = SrgbGammaToLinear( saturate( g ) );
		float3 finalRgb = lerp( src.rgb, gradedLinear, str );

		// Cinematic letterbox / pillarbox bars
		if ( abs( TargetAspect ) > 0.01 )
		{
			float curAspect = g_vViewportSize.x / max( g_vViewportSize.y, 1.0 );
			if ( TargetAspect > 0.0 && curAspect < TargetAspect )
			{
				float visibleH = curAspect / TargetAspect;
				float margin = 0.5 * (1.0 - visibleH);
				float aa = g_vInvViewportSize.y * 1.5;
				float mask = smoothstep( margin - aa, margin + aa, i.Uv.y )
					* smoothstep( margin - aa, margin + aa, 1.0 - i.Uv.y );
				finalRgb *= lerp( 1.0, mask, saturate( str * 5.0 ) );
			}
			else if ( TargetAspect < 0.0 )
			{
				float desired = abs( TargetAspect );
				if ( curAspect > desired )
				{
					float visibleW = desired / curAspect;
					float margin = 0.5 * (1.0 - visibleW);
					float aa = g_vInvViewportSize.x * 1.5;
					float mask = smoothstep( margin - aa, margin + aa, i.Uv.x )
						* smoothstep( margin - aa, margin + aa, 1.0 - i.Uv.x );
					finalRgb *= lerp( 1.0, mask, saturate( str * 5.0 ) );
				}
			}
		}

		return float4( finalRgb, src.a );
	}
}
