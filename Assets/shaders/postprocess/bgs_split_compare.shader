// Borealis Graphics Studio: Live Split-Screen Before/After Comparator (Capture + Wipe Composite).
// HEADER: Description = "BGS Split Compare";

import sbox.post.v1;

public struct BgsSplitCompare : IPostProcess
{
	[Attribute( "BeforeBuffer" )] Texture2D BeforeColor;
	float CopyOnly = 0.0;
	float SplitPosition = 0.5;
	float DividerWidth = 0.002;

	public float4 Shade( PostInput i )
	{
		float4 after = i.Scene( i.Uv );

		// Pass 1 (Order -10000): copy clean pre-grade linear frame directly into our persistent RT
		if ( CopyOnly > 0.5 )
			return after;

		// Pass 2 (Order +9000): side-by-side wipe (Left = Before, Right = After)
		float3 before = BeforeColor.SampleLevel( g_sBilinearClamp, i.Uv, 0 ).rgb;
		float3 result = i.Uv.x < SplitPosition ? before : after.rgb;

		float distToLine = abs( i.Uv.x - SplitPosition );
		float lineMask = 1.0 - smoothstep( DividerWidth * 0.5, DividerWidth * 1.4, distToLine );
		float3 dividerColor = float3( 1.0, 0.82, 0.32 );
		result = lerp( result, dividerColor, lineMask * 0.92 );

		return float4( result, after.a );
	}
}
