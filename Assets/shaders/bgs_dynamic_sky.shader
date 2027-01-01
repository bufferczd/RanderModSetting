// Borealis Graphics Studio: Photorealistic 24h Physical Sky, Animated Clouds, Twinkling Spectral Stars, Milky Way, Meteors & Cratered Moon.
// HEADER: Description = "BGS Photorealistic Dynamic Sky";
// HEADER: Version = 2;

#include "sbox/pass.slangh"

Mode( Forward );

#include "sbox/features.slangh"

#include "sbox/system.slangh"
#include "sbox/shading.slangh"

static const float kBgsPi = 3.14159265f;
static const int kBgsPrimarySteps = 14;
static const int kBgsSecondarySteps = 2;

// Explicit weather & sky controls driven by C# (with smart automatic fallback when x < 0)
// x = nightAmount (-1 = auto, 0 = full day, 1 = full night)
// y = cloudCoverage (0..1)
// z = overcastAmount (0..1)
// w = hazeAmount (0..1)
float4 g_vBgsSkyParams < Attribute( "BgsSkyParams" ); Default4( -1.0, 0.34, 0.0, 0.16 ); >;

// xyz = subtle atmospheric mood tint, w = star & Milky Way intensity multiplier
float4 g_vBgsSkyMood < Attribute( "BgsSkyMood" ); Default4( 1.0, 1.0, 1.0, 1.0 ); >;

// -------------------------------------------------------------------------
// Noise & Hash Helpers (seam-free, arch-free)
// -------------------------------------------------------------------------
float BgsHash12( float2 p )
{
	float3 p3 = frac( float3( p.xyx ) * 0.1031f );
	p3 += dot( p3, p3.yzx + 33.33f );
	return frac( (p3.x + p3.y) * p3.z );
}

float2 BgsHash22( float2 p )
{
	float3 p3 = frac( float3( p.xyx ) * float3( 0.1031f, 0.1030f, 0.0973f ) );
	p3 += dot( p3, p3.yzx + 33.33f );
	return frac( (p3.xx + p3.yz) * p3.zy );
}

float BgsHash13( float3 p3 )
{
	p3 = frac( p3 * 0.1031f );
	p3 += dot( p3, p3.zyx + 31.32f );
	return frac( (p3.x + p3.y) * p3.z );
}

float BgsNoise2( float2 p )
{
	float2 i = floor( p );
	float2 f = frac( p );
	f = f * f * (3.0f - 2.0f * f);
	float a = BgsHash12( i );
	float b = BgsHash12( i + float2( 1.0f, 0.0f ) );
	float c = BgsHash12( i + float2( 0.0f, 1.0f ) );
	float d = BgsHash12( i + float2( 1.0f, 1.0f ) );
	return lerp( lerp( a, b, f.x ), lerp( c, d, f.x ), f.y );
}

float BgsNoise3( float3 p )
{
	float3 i = floor( p );
	float3 f = frac( p );
	f = f * f * (3.0f - 2.0f * f);
	float n000 = BgsHash13( i + float3( 0, 0, 0 ) );
	float n100 = BgsHash13( i + float3( 1, 0, 0 ) );
	float n010 = BgsHash13( i + float3( 0, 1, 0 ) );
	float n110 = BgsHash13( i + float3( 1, 1, 0 ) );
	float n001 = BgsHash13( i + float3( 0, 0, 1 ) );
	float n101 = BgsHash13( i + float3( 1, 0, 1 ) );
	float n011 = BgsHash13( i + float3( 0, 1, 1 ) );
	float n111 = BgsHash13( i + float3( 1, 1, 1 ) );
	float nx00 = lerp( n000, n100, f.x );
	float nx10 = lerp( n010, n110, f.x );
	float nx01 = lerp( n001, n101, f.x );
	float nx11 = lerp( n011, n111, f.x );
	return lerp( lerp( nx00, nx10, f.y ), lerp( nx01, nx11, f.y ), f.z );
}

float BgsFbm2( float2 p )
{
	float v = 0.0f;
	float a = 0.5f;
	float2x2 rot = float2x2( 0.80f, 0.60f, -0.60f, 0.80f );
	for ( int k = 0; k < 5; ++k )
	{
		v += a * BgsNoise2( p );
		p = mul( rot, p ) * 2.04f + float2( 11.7f, 7.3f );
		a *= 0.50f;
	}
	return v;
}

float BgsFbm3( float3 p )
{
	float v = 0.0f;
	float a = 0.5f;
	for ( int k = 0; k < 4; ++k )
	{
		v += a * BgsNoise3( p );
		p = p * 2.05f + float3( 13.1f, 7.7f, 5.3f );
		a *= 0.50f;
	}
	return v;
}

// -------------------------------------------------------------------------
// Rayleigh + Mie Atmospheric Scattering
// -------------------------------------------------------------------------
float2 BgsRaySphereIntersection( float3 origin, float3 direction, float radius )
{
	float a = dot( direction, direction );
	float b = 2.0f * dot( direction, origin );
	float c = dot( origin, origin ) - ( radius * radius );
	float discriminant = ( b * b ) - 4.0f * a * c;

	if ( discriminant < 0.0f )
		return float2( 1e5f, -1e5f );

	float sqrtDiscriminant = sqrt( discriminant );
	float invDenominator = 0.5f / a;
	return float2(
		( -b - sqrtDiscriminant ) * invDenominator,
		( -b + sqrtDiscriminant ) * invDenominator
	);
}

float BgsAtmosDensity( float height, float scaleHeight )
{
	return exp( min( -height / scaleHeight, 60.0f ) );
}

float3 BgsAtmosphere( float3 viewDir, float3 rayOrigin, float3 sunDirection, float sunIntensity, float planetRadius, float atmosphereRadius, float3 rayleighCoefficients, float mieCoefficient, float rayleighScaleHeight, float mieScaleHeight, float mieG )
{
	sunDirection = normalize( sunDirection );
	viewDir = normalize( viewDir );

	float2 intersections = BgsRaySphereIntersection( rayOrigin, viewDir, atmosphereRadius );
	if ( intersections.x > intersections.y )
		return 0.0f;

	intersections.y = min( intersections.y, BgsRaySphereIntersection( rayOrigin, viewDir, planetRadius ).x );
	float primaryStepSize = ( intersections.y - intersections.x ) / float( kBgsPrimarySteps );

	float rayleighOpticalDepth = 0.0f;
	float mieOpticalDepth = 0.0f;
	float3 accumulatedRayleigh = 0.0f;
	float3 accumulatedMie = 0.0f;

	float cosTheta = dot( viewDir, sunDirection );
	float cosThetaSquared = cosTheta * cosTheta;
	float g = mieG;
	float gSquared = g * g;
	float rayleighPhase = ( 3.0f / ( 16.0f * kBgsPi ) ) * ( 1.0f + cosThetaSquared );
	float miePhaseDenominator = pow( max( 1.0f + gSquared - 2.0f * cosTheta * g, 0.0001f ), 1.5f ) * ( 2.0f + gSquared );
	float miePhaseNumerator = ( 1.0f - gSquared ) * ( cosThetaSquared + 1.0f );
	float miePhase = ( 3.0f / ( 8.0f * kBgsPi ) ) * ( miePhaseNumerator / miePhaseDenominator );

	float primaryTime = 0.0f;
	[loop]
	for ( int primaryStep = 0; primaryStep < kBgsPrimarySteps; ++primaryStep )
	{
		float3 samplePosition = rayOrigin + viewDir * ( primaryTime + primaryStepSize * 0.5f );
		float sampleHeight = length( samplePosition ) - planetRadius;

		float rayleighStep = BgsAtmosDensity( sampleHeight, rayleighScaleHeight ) * primaryStepSize;
		float mieStep = BgsAtmosDensity( sampleHeight, mieScaleHeight ) * primaryStepSize;

		rayleighOpticalDepth += rayleighStep;
		mieOpticalDepth += mieStep;

		float secondaryStepSize = BgsRaySphereIntersection( samplePosition, sunDirection, atmosphereRadius ).y / float( kBgsSecondarySteps );
		float secondaryTime = 0.0f;
		float secondaryRayleighOpticalDepth = 0.0f;
		float secondaryMieOpticalDepth = 0.0f;

		[loop]
		for ( int secondaryStep = 0; secondaryStep < kBgsSecondarySteps; ++secondaryStep )
		{
			float3 secondaryPosition = samplePosition + sunDirection * ( secondaryTime + secondaryStepSize * 0.5f );
			float secondaryHeight = length( secondaryPosition ) - planetRadius;

			secondaryRayleighOpticalDepth += BgsAtmosDensity( secondaryHeight, rayleighScaleHeight ) * secondaryStepSize;
			secondaryMieOpticalDepth += BgsAtmosDensity( secondaryHeight, mieScaleHeight ) * secondaryStepSize;

			secondaryTime += secondaryStepSize;
		}

		float3 transmittance = exp( -( mieCoefficient * ( mieOpticalDepth + secondaryMieOpticalDepth ) + rayleighCoefficients * ( rayleighOpticalDepth + secondaryRayleighOpticalDepth ) ) );
		accumulatedRayleigh += rayleighStep * transmittance;
		accumulatedMie += mieStep * transmittance;
		primaryTime += primaryStepSize;
	}

	return sunIntensity * ( rayleighPhase * rayleighCoefficients * accumulatedRayleigh + ( miePhase * mieCoefficient ) * accumulatedMie );
}

struct VS_INPUT
{
	float4 vPositionOs : POSITION < Semantic( PosXyz ); >;
};

struct PS_INPUT
{
	float3 vPositionWs : TEXCOORD1;
	float4 vPositionPs : SV_Position;
	property float4 vPositionSs { get { return vPositionPs; } }
};

#define IS_SPRITECARD 1
#include "sbox/system.slangh"

[shader( "vertex" )] PS_INPUT MainVs( const VS_INPUT i )
{
	PS_INPUT o;
	float flSkyboxScale = g_flNearPlane + g_flFarPlane;
	float3 vPositionWs = g_vCameraPositionWs.xyz + i.vPositionOs.xyz * flSkyboxScale;
	o.vPositionPs = Position3WsToPs( vPositionWs );
	o.vPositionWs = vPositionWs;
	return o;
}

#include "sbox/lighting.slangh"
#include "sbox/volumetric_fog.slangh"
#include "sbox/classes/fog.slangh"
#include "sbox/shadow.slangh"

RenderState( CullMode, NONE );
RenderState( DepthWriteEnable, false );
RenderState( DepthEnable, true );
RenderState( DepthFunc, GREATER_EQUAL );

BoolAttribute( sky, true );

struct PS_OUTPUT
{
	float4 vColor0 : SV_Target0;
};

// -------------------------------------------------------------------------
// Equal-Area Cube-Face Mapping (eliminates 4-direction horizon arches & pole pinching)
// -------------------------------------------------------------------------
float3 BgsEqualAreaCubeCoord( float3 d )
{
	float3 ad = abs( d );
	float2 uv;
	float face;
	if ( ad.x >= ad.y && ad.x >= ad.z )
	{
		uv = float2( d.y, d.z ) / max( ad.x, 0.0001f );
		face = d.x > 0.0f ? 0.0f : 1.0f;
	}
	else if ( ad.y >= ad.x && ad.y >= ad.z )
	{
		uv = float2( d.x, d.z ) / max( ad.y, 0.0001f );
		face = d.y > 0.0f ? 2.0f : 3.0f;
	}
	else
	{
		uv = float2( d.x, d.y ) / max( ad.z, 0.0001f );
		face = d.z > 0.0f ? 4.0f : 5.0f;
	}
	// atan warp converts tangent face coordinates to uniform angular spacing
	uv = atan( uv ) * (4.0f / kBgsPi);
	return float3( uv, face );
}

float3 BgsStarSpectrum( float t )
{
	// Realistic blackbody stellar colors: O/B blue-white -> A white -> G yellow-white -> K/M amber
	float3 blueStar   = float3( 0.64f, 0.80f, 1.00f );
	float3 whiteStar  = float3( 0.96f, 0.97f, 1.00f );
	float3 warmStar   = float3( 1.00f, 0.88f, 0.72f );
	float3 amberStar  = float3( 1.00f, 0.70f, 0.46f );
	if ( t < 0.35f ) return lerp( blueStar, whiteStar, t / 0.35f );
	if ( t < 0.75f ) return lerp( whiteStar, warmStar, (t - 0.35f) / 0.40f );
	return lerp( warmStar, amberStar, (t - 0.75f) / 0.25f );
}

float3 BgsStarLayer( float2 uv, float face, float scale, float density, float coreRadius, float brightness, float elevZ, float timeSec, float twinkleAmt )
{
	float2 p = uv * scale;
	float2 baseCell = floor( p );
	float2 f = frac( p );
	float2 faceSeed = float2( face * 137.3f, face * 263.7f );

	float3 sum = 0.0f;
	// Atmospheric scintillation is stronger near the horizon and calmer at the zenith
	float atmosScint = lerp( 1.0f, 0.28f, smoothstep( 0.05f, 0.65f, elevZ ) ) * twinkleAmt;

	[unroll]
	for ( int dy = -1; dy <= 1; ++dy )
	{
		[unroll]
		for ( int dx = -1; dx <= 1; ++dx )
		{
			float2 off = float2( (float)dx, (float)dy );
			float2 cell = baseCell + off;
			float2 rnd2 = BgsHash22( cell + faceSeed );
			float prob = BgsHash12( cell * 1.37f + faceSeed + 19.1f );
			if ( prob > density ) continue;

			float2 starPos = off + (0.14f + 0.72f * rnd2);
			float d = length( starPos - f );
			if ( d > coreRadius * 3.8f ) continue;

			float magRnd = prob / max( density, 0.0001f );
			float mag = pow( 1.0f - magRnd, 2.2f );
			float rad = coreRadius * lerp( 0.55f, 1.35f, mag );

			float core = exp( -(d * d) / max( rad * rad * 0.28f, 0.00001f ) );
			float halo = exp( -d / max( rad * 1.35f, 0.0001f ) ) * 0.22f * mag;

			// Dual-frequency organic twinkling (scintillation) + faint chromatic flicker
			float phase = rnd2.x * 62.8318f + rnd2.y * 17.3f;
			float freq1 = lerp( 1.8f, 5.2f, rnd2.y );
			float freq2 = lerp( 3.1f, 8.7f, rnd2.x );
			float twWave = 0.62f * sin( timeSec * freq1 + phase ) + 0.38f * sin( timeSec * freq2 + phase * 1.7f );
			float twinkle = 1.0f + twWave * 0.48f * atmosScint;
			twinkle = max( twinkle, 0.22f );

			float3 col = BgsStarSpectrum( frac( rnd2.x * 7.13f + rnd2.y * 3.71f ) );
			// Slight blue/red chromatic scintillation on bright low-horizon stars
			col *= float3( 1.0f + twWave * 0.12f * atmosScint, 1.0f, 1.0f - twWave * 0.12f * atmosScint );

			sum += col * (core + halo) * lerp( 0.25f, 1.35f, mag ) * twinkle * brightness;
		}
	}
	return sum;
}

// Occasional realistic shooting star / meteor across upper night sky
float3 BgsShootingStar( float3 vRay, float timeSec )
{
	float period = 10.5f;
	float slot = floor( timeSec / period );
	float lt = frac( timeSec / period );
	if ( lt > 0.075f ) return 0.0f;

	float activeT = lt / 0.075f; // 0..1 over ~0.78s
	float r1 = BgsHash12( float2( slot, 13.7f ) );
	float r2 = BgsHash12( float2( slot, 47.3f ) );
	float r3 = BgsHash12( float2( slot, 89.1f ) );

	float az = r1 * 6.28318f;
	float el = lerp( 0.32f, 0.82f, r2 );
	float3 origin = normalize( float3( cos( az ) * sqrt( 1.0f - el * el ), sin( az ) * sqrt( 1.0f - el * el ), el ) );
	float3 tmpUp = abs( origin.z ) < 0.9f ? float3( 0, 0, 1 ) : float3( 1, 0, 0 );
	float3 tangA = normalize( cross( tmpUp, origin ) );
	float3 tangB = normalize( cross( origin, tangA ) );
	float dirAng = r3 * 6.28318f;
	float3 travelDir = normalize( tangA * cos( dirAng ) + tangB * sin( dirAng ) - float3( 0, 0, 0.28f ) );

	float3 headDir = normalize( origin + travelDir * (activeT * 0.26f) );
	float3 tailDir = normalize( origin + travelDir * max( 0.0f, activeT * 0.26f - 0.085f ) );
	float3 seg = headDir - tailDir;
	float segLenSq = max( dot( seg, seg ), 0.00001f );
	float u = saturate( dot( vRay - tailDir, seg ) / segLenSq );
	float3 closest = tailDir + seg * u;
	float perpDist = length( vRay - closest );

	float width = lerp( 0.0005f, 0.0017f, u );
	float streak = exp( -(perpDist * perpDist) / max( width * width, 0.0000002f ) );
	float taper = pow( u, 2.2f );
	float lifeEnv = sin( activeT * kBgsPi );
	float3 col = lerp( float3( 0.55f, 0.78f, 1.0f ), float3( 1.0f, 0.97f, 0.92f ), u );
	return col * streak * taper * lifeEnv * 2.8f * smoothstep( 0.08f, 0.22f, vRay.z );
}

// Photorealistic Milky Way band + dark galactic dust rift
float3 BgsMilkyWay( float3 vRay )
{
	// Tilted galactic plane basis
	float3 galNormal = normalize( float3( 0.42f, -0.58f, 0.697f ) );
	float3 galX = normalize( cross( float3( 0, 0, 1 ), galNormal ) );
	float3 galY = cross( galNormal, galX );

	float lat = dot( vRay, galNormal );
	float lon = atan2( dot( vRay, galY ), dot( vRay, galX ) );

	float band = exp( -lat * lat * 15.0f );
	float wideGlow = exp( -lat * lat * 4.5f );
	if ( wideGlow < 0.01f ) return 0.0f;

	float3 sampleP = vRay * 3.8f;
	float clumps = BgsFbm3( sampleP + float3( 1.7f, 4.2f, 2.9f ) );
	float detail = BgsFbm3( sampleP * 2.6f - float3( 3.1f, 1.4f, 6.2f ) );
	// Dark central dust lane (Great Rift)
	float riftMask = exp( -lat * lat * 95.0f ) * smoothstep( 0.38f, 0.70f, detail );

	// Brighter galactic core region along one arc of the sky
	float coreBoost = 0.55f + 0.65f * pow( saturate( 0.5f + 0.5f * cos( lon - 1.1f ) ), 2.0f );
	float mw = band * (0.35f + 0.95f * clumps) * (1.0f - 0.72f * riftMask) * coreBoost;
	mw += wideGlow * 0.14f * clumps;

	float3 coolNebula = float3( 0.030f, 0.044f, 0.078f );
	float3 warmCore   = float3( 0.064f, 0.052f, 0.042f );
	float3 mwCol = lerp( coolNebula, warmCore, saturate( coreBoost - 0.45f ) * 0.55f * band );
	float horizonExt = smoothstep( 0.03f, 0.28f, vRay.z );
	return mwCol * mw * horizonExt;
}

// Realistic Cratered Moon with limb darkening & atmospheric corona
float3 BgsMoon( float3 vRay, float3 moonDir, float nightMask )
{
	float cosMoon = dot( vRay, moonDir );
	float moonAbove = smoothstep( -0.02f, 0.06f, vRay.z ) * smoothstep( 0.20f, 0.70f, nightMask );
	if ( moonAbove <= 0.001f ) return 0.0f;

	// Realistic soft atmospheric halo (never a giant overexposed white blotch)
	float halo = pow( saturate( cosMoon ), 240.0f ) * 0.16f + pow( saturate( cosMoon ), 22.0f ) * 0.028f;
	float3 outCol = float3( 0.62f, 0.74f, 0.96f ) * halo * moonAbove;

	// Crisp lunar disc (~0.85 deg apparent diameter) with procedural maria & limb darkening
	float discRadius = 0.0155f;
	float3 tmpUp = abs( moonDir.z ) < 0.95f ? float3( 0, 0, 1 ) : float3( 1, 0, 0 );
	float3 mX = normalize( cross( tmpUp, moonDir ) );
	float3 mY = cross( moonDir, mX );
	float2 mUv = float2( dot( vRay, mX ), dot( vRay, mY ) ) / discRadius;
	float r2 = dot( mUv, mUv );

	if ( cosMoon > 0.9990f && r2 < 1.0f )
	{
		float r = sqrt( r2 );
		float edge = smoothstep( 1.0f, 0.91f, r );
		float zSphere = sqrt( max( 1.0f - r2, 0.0f ) );
		// Subtle lunar maria (dark basalt plains) + highland craters
		float maria = BgsFbm2( mUv * 2.4f + float2( 2.3f, 5.1f ) );
		float craters = BgsNoise2( mUv * 9.5f + float2( 1.1f, 3.7f ) );
		float albedo = lerp( 0.56f, 1.00f, smoothstep( 0.34f, 0.66f, maria ) );
		albedo *= lerp( 0.90f, 1.08f, craters );
		// Soft limb darkening + subtle waxing gibbous shading
		float3 nLocal = float3( mUv.x, mUv.y, zSphere );
		float phaseLit = saturate( dot( nLocal, normalize( float3( 0.32f, 0.18f, 0.93f ) ) ) * 0.85f + 0.22f );
		float limb = pow( zSphere, 0.32f );
		float3 moonTint = float3( 0.90f, 0.93f, 0.98f ) * albedo * limb * phaseLit * 2.15f;
		outCol += moonTint * edge * moonAbove;
	}
	return outCol;
}

// -------------------------------------------------------------------------
// Planetary-Shell Animated Volumetric-Style Clouds (Cumulus + Cirrus + Overcast + Night)
// -------------------------------------------------------------------------
float4 BgsClouds( float3 vRay, float3 lightDir, float3 sunTint, float sunElev, float nightMask, float coverage, float overcast, float timeSec )
{
	if ( vRay.z <= 0.008f || (coverage <= 0.01f && overcast <= 0.01f) )
		return float4( 0.0f, 0.0f, 0.0f, 0.0f );

	// Curved planetary cloud shell intersection -> natural perspective recession toward horizon
	float R = 6371.0f;
	float hLayer1 = 3.4f;
	float rz = max( vRay.z, 0.025f );
	float t1 = sqrt( R * R * rz * rz + 2.0f * R * hLayer1 + hLayer1 * hLayer1 ) - R * rz;
	float2 uv1 = vRay.xy * (t1 * 0.055f);

	float2 wind1 = float2( timeSec * 0.0095f, timeSec * 0.0042f );
	float2 wind2 = float2( timeSec * 0.0052f, -timeSec * 0.0031f );

	// Layer 1: Cumulus / Stratocumulus puffs
	float warp = BgsNoise2( uv1 * 0.65f + wind1 * 0.5f ) * 0.65f;
	float baseN = BgsFbm2( uv1 * 0.72f + wind1 + warp );
	float effCov = saturate( max( coverage, overcast * 0.95f ) );
	float lowThresh = lerp( 0.76f, 0.24f, effCov );
	float highThresh = lerp( 0.94f, 0.62f, effCov );
	float d1 = smoothstep( lowThresh, highThresh, baseN );

	// Layer 2: High delicate Cirrus wisps
	float2 uv2 = uv1 * float2( 1.45f, 0.78f ) + wind2;
	float cirrusN = BgsFbm2( uv2 * 1.15f + float2( 4.1f, 9.2f ) );
	float d2 = smoothstep( lerp( 0.72f, 0.44f, effCov ), 0.90f, cirrusN ) * 0.34f * (1.0f - overcast * 0.65f);

	float density = saturate( d1 + d2 * (1.0f - d1 * 0.65f) );
	if ( density <= 0.001f ) return float4( 0.0f, 0.0f, 0.0f, 0.0f );

	// Self-shadowing sample stepped toward light direction
	float2 sunStep = lightDir.xy * 0.09f;
	float baseLit = BgsFbm2( (uv1 + sunStep) * 0.72f + wind1 + warp );
	float dLit = smoothstep( lowThresh, highThresh, baseLit );
	float lightTrans = exp( -max( dLit - d1 * 0.35f, 0.0f ) * 2.8f );
	float powder = lerp( 0.68f, 1.08f, smoothstep( 0.0f, 0.55f, lightTrans ) );

	// Forward scattering silver lining near sun/moon
	float cosL = saturate( dot( vRay, lightDir ) );
	float forwardScatter = pow( cosL, 7.0f ) * 0.55f + pow( cosL, 32.0f ) * 0.50f;

	// Daytime / Sunset / Overcast cloud colors
	float sunsetFactor = 1.0f - smoothstep( 0.06f, 0.36f, sunElev );
	float3 dayLitCol = lerp( float3( 0.98f, 0.97f, 0.95f ), float3( 1.00f, 0.62f, 0.34f ), sunsetFactor ) * sunTint;
	float3 dayShadCol = lerp( float3( 0.42f, 0.50f, 0.62f ), float3( 0.34f, 0.24f, 0.30f ), sunsetFactor );

	// Overcast moody storm deck colors
	float3 ovLitCol = float3( 0.48f, 0.52f, 0.58f );
	float3 ovShadCol = float3( 0.20f, 0.23f, 0.28f );
	dayLitCol = lerp( dayLitCol, ovLitCol, overcast );
	dayShadCol = lerp( dayShadCol, ovShadCol, overcast );

	float3 dayCloud = lerp( dayShadCol, dayLitCol, saturate( lightTrans * 0.85f + 0.15f ) ) * powder;
	dayCloud += dayLitCol * forwardScatter * (1.0f - overcast * 0.78f) * (1.0f - d1 * 0.45f);

	// Night cloud silhouettes with soft silver moonlit rim
	float3 nightDark = float3( 0.012f, 0.018f, 0.032f );
	float3 nightRim  = float3( 0.085f, 0.115f, 0.185f ) * (0.28f + 1.15f * pow( cosL, 6.0f ));
	float3 nightCloud = nightDark + nightRim * saturate( lightTrans * 0.75f + 0.15f );

	float3 cloudCol = lerp( dayCloud, nightCloud, nightMask );

	// Smooth aerial perspective fade right at the distant horizon
	float horizonFade = smoothstep( 0.015f, 0.16f, vRay.z );
	float alpha = saturate( density * lerp( 0.82f, 0.94f, overcast ) * horizonFade );
	return float4( cloudCol, alpha );
}

// -------------------------------------------------------------------------
// Calibrated Daytime Physical Atmosphere
// -------------------------------------------------------------------------
float3 BgsGetDayAtmosphere( float3 ray, float3 sunDirectionWs, float3 sunTint, float sunElev, float overcast, float haze )
{
	float fPlanetSize = 6371e3;
	float fAtmosphereSize = 100e3;
	float fSeaLevel = 512.0f;

	float3 atmoRay = normalize( float3( ray.x, ray.y, max( ray.z, 0.022f ) ) );
	float3 atmoSun = normalize( float3( sunDirectionWs.x, sunDirectionWs.y, max( sunDirectionWs.z, 0.040f ) ) );

	float atmoStrength = lerp( 12.0f, 18.5f, smoothstep( 0.05f, 0.55f, sunElev ) );
	float mieCoeff = lerp( 12e-6f, 7.5e-6f, smoothstep( 0.05f, 0.50f, sunElev ) ) * lerp( 1.0f, 1.85f, haze );

	float3 color = BgsAtmosphere
	(
		atmoRay.xzy,
		float3( 0, fPlanetSize + g_vCameraPositionWs.z + fSeaLevel, 0 ),
		atmoSun.xzy,
		atmoStrength,
		fPlanetSize,
		fPlanetSize + fAtmosphereSize,
		float3( 5.8e-6f, 13.5e-6f, 32.0e-6f ),
		mieCoeff,
		8e3f,
		1.2e3f,
		0.75f
	);

	color *= sunTint;
	color = color / (1.0f + color * 0.42f);

	// Deep clear-sky azure zenith in midday
	float zenithRich = smoothstep( 0.12f, 0.82f, saturate( ray.z ) );
	color *= lerp( float3( 1.0f, 1.0f, 1.0f ), float3( 0.78f, 0.90f, 1.08f ), zenithRich * smoothstep( 0.20f, 0.60f, sunElev ) * (1.0f - overcast) );

	// Overcast desaturation & cool-slate sky dome
	if ( overcast > 0.01f )
	{
		float3 ovDome = lerp( float3( 0.44f, 0.48f, 0.53f ), float3( 0.26f, 0.30f, 0.36f ), pow( saturate( ray.z ), 0.6f ) );
		color = lerp( color, ovDome, overcast * 0.88f );
	}
	return color;
}

[shader( "pixel" )] PS_OUTPUT MainPs( PS_INPUT i )
{
	PS_OUTPUT o;
	float3 vRay = normalize( i.vPositionWs - g_vCameraPositionWs );

	float3 sunDirectionWs = -g_DirectionalLightDirection.xyz;
	float3 rawLight = max( g_DirectionalLightColor.rgb, 0.0f );
	float sunDirLenSq = dot( sunDirectionWs, sunDirectionWs );
	float lightMag = length( rawLight );
	float hasLight = (sunDirLenSq > 0.0001f && lightMag > 0.0005f) ? 1.0f : 0.0f;

	float3 lightDir = hasLight > 0.5f ? normalize( sunDirectionWs ) : float3( 0.0f, 0.7f, 0.7f );
	float maxComp = max( rawLight.r, max( rawLight.g, rawLight.b ) );
	float3 sunTint = hasLight > 0.5f ? (rawLight / max( maxComp, 0.0001f )) : float3( 0.35f, 0.52f, 1.0f );

	// Use explicit C# sky parameters when available; otherwise smart intensity+color auto detection
	// (Never confuses bright cold daytime sun like Nordic Winter or Overcast with Night!)
	float nightMask;
	if ( g_vBgsSkyParams.x >= -0.01f )
	{
		nightMask = saturate( g_vBgsSkyParams.x );
	}
	else
	{
		float blueDom = saturate( (sunTint.b - sunTint.r) / max( sunTint.b, 0.001f ) );
		float dimLight = 1.0f - smoothstep( 0.38f, 0.72f, lightMag );
		nightMask = hasLight < 0.5f ? 1.0f : (smoothstep( 0.30f, 0.55f, blueDom ) * dimLight);
	}
	float dayMask = 1.0f - nightMask;
	float cloudCov = saturate( g_vBgsSkyParams.y );
	float overcast = saturate( g_vBgsSkyParams.z );
	float hazeAmt  = saturate( g_vBgsSkyParams.w );
	float3 moodTint = g_vBgsSkyMood.rgb;
	float starBoost = max( g_vBgsSkyMood.w, 0.0f );

	// 1) Daytime / Dawn / Sunset Sky
	float sunElev = saturate( lightDir.z );
	float3 vDaySky = 0.0f;
	if ( dayMask > 0.001f && hasLight > 0.5f )
	{
		vDaySky = BgsGetDayAtmosphere( vRay, lightDir, sunTint, sunElev, overcast, hazeAmt ) * moodTint;

		// Crisp physical Sun disc + controlled corona (suppressed when overcast)
		float clearSky = 1.0f - overcast * 0.92f;
		float cosSun = dot( vRay, lightDir );
		float sunCore = smoothstep( 0.99974f, 0.99991f, cosSun );
		float sunHalo = pow( saturate( cosSun ), 520.0f ) * 0.95f + pow( saturate( cosSun ), 40.0f ) * 0.11f;
		float sunAbove = smoothstep( -0.01f, 0.05f, vRay.z );
		vDaySky += sunTint * (sunCore * 10.5f + sunHalo) * sunAbove * clearSky;
	}

	// 2) Photorealistic Night Sky: Deep Gradient + Airglow + Milky Way + Twinkling Equal-Area Stars + Meteors + Cratered Moon
	float3 vNightSky = 0.0f;
	if ( nightMask > 0.001f )
	{
		float upZ = saturate( vRay.z );
		float3 nightZenith  = float3( 0.0035f, 0.0065f, 0.0180f );
		float3 nightHorizon = float3( 0.0160f, 0.0260f, 0.0520f );
		vNightSky = lerp( nightHorizon, nightZenith, pow( upZ, 0.48f ) );

		// Natural subtle upper-atmosphere green-teal airglow band near low sky
		float airglowBand = exp( -pow( (upZ - 0.10f) / 0.11f, 2.0f ) ) * (0.65f + 0.35f * BgsNoise2( vRay.xy * 3.5f + g_flTime * 0.01f ));
		vNightSky += float3( 0.004f, 0.011f, 0.014f ) * airglowBand * smoothstep( 0.45f, 0.95f, nightMask );

		// Subtle twilight dusk/pre-dawn warm horizon glow during transitions
		float twilightBand = nightMask * dayMask * 4.0f;
		vNightSky += float3( 0.16f, 0.075f, 0.11f ) * pow( 1.0f - upZ, 4.2f ) * twilightBand;

		float starVis = smoothstep( 0.25f, 0.85f, nightMask ) * smoothstep( 0.015f, 0.16f, vRay.z ) * (1.0f - overcast * 0.92f) * starBoost;
		if ( starVis > 0.005f )
		{
			// Milky Way galactic arch & dust lanes
			vNightSky += BgsMilkyWay( vRay ) * starVis;

			// Equal-area cube-face projection: ZERO horizon arches, uniform 3-tier spectral twinkling starfield
			float3 eq = BgsEqualAreaCubeCoord( vRay );
			float3 sHero = BgsStarLayer( eq.xy, eq.z,  34.0f, 0.045f, 0.085f, 1.35f, upZ, g_flTime, 1.00f );
			float3 sMid  = BgsStarLayer( eq.xy, eq.z,  78.0f, 0.090f, 0.095f, 0.62f, upZ, g_flTime, 0.72f );
			float3 sFine = BgsStarLayer( eq.xy, eq.z, 155.0f, 0.140f, 0.110f, 0.24f, upZ, g_flTime, 0.40f );

			// Slightly dim stars right next to the Moon glare for physical realism
			float moonGlareDim = 1.0f - 0.72f * pow( saturate( dot( vRay, lightDir ) ), 18.0f );
			vNightSky += (sHero + sMid + sFine) * starVis * moonGlareDim;

			// Occasional shooting star across upper night sky
			vNightSky += BgsShootingStar( vRay, g_flTime ) * smoothstep( 0.55f, 0.95f, nightMask ) * (1.0f - overcast);
		}

		// Realistic Cratered Moon + soft atmospheric halo
		if ( hasLight > 0.5f )
		{
			vNightSky += BgsMoon( vRay, lightDir, nightMask ) * (1.0f - overcast * 0.88f);
		}
	}

	float3 vColor = lerp( vDaySky, vNightSky, nightMask );

	// 3) Animated Multi-Layer Clouds (naturally occlude stars/sun and catch sunset/moonlight)
	float4 clouds = BgsClouds( vRay, lightDir, sunTint, sunElev, nightMask, cloudCov, overcast, g_flTime );
	vColor = lerp( vColor, clouds.rgb, clouds.a );

	// Ground hemisphere falloff (smooth transition below horizon)
	float groundMask = smoothstep( -0.05f, 0.015f, vRay.z );
	float3 groundCol = lerp( float3( 0.11f, 0.13f, 0.16f ) * sunTint * moodTint, float3( 0.008f, 0.012f, 0.022f ), nightMask );
	vColor = lerp( groundCol, vColor, groundMask );

	// Blend scene fog ONLY softly near the horizon so upper sky, clouds & stars stay crystal clear
	float3 vFogged = Fog::ApplySky( i.vPositionWs, i.vPositionSs.xy, vColor );
	float horizonFogMask = (1.0f - smoothstep( 0.0f, 0.16f, max( vRay.z, 0.0f ) )) * lerp( 0.42f, 0.18f, nightMask );
	o.vColor0 = float4( lerp( vColor, vFogged, horizonFogMask ), 1.0f );
	return o;
}
