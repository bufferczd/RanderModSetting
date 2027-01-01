// Borealis Graphics Studio: Calibrated 24-Hour Physical Sky Shader (Day / Dawn / Sunset / Starry Night & Moon).
// HEADER: Description = "BGS Dynamic Atmosphere Sky";
// HEADER: Version = 1;

#include "sbox/pass.slangh"

Mode( Forward );

#include "sbox/features.slangh"

#include "sbox/system.slangh"
#include "sbox/shading.slangh"

static const float kBgsPi = 3.141592f;
static const int kBgsPrimarySteps = 16;
static const int kBgsSecondarySteps = 2;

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

	float3 rayleighContribution = rayleighPhase * rayleighCoefficients * accumulatedRayleigh;
	float3 mieContribution = ( miePhase * mieCoefficient ) * accumulatedMie;

	return sunIntensity * ( rayleighContribution + mieContribution );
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

float BgsNoise3( in float3 x )
{
	float3 p = floor( x );
	float3 f = frac( x );
	f = f * f * (3.0 - 2.0 * f);
	float2 uv = (p.xy + float2( 37.0, 17.0 ) * p.z) + f.xy;
	float2 rg = g_tBlueNoise.Sample( g_sBilinearWrap, (uv + 0.5) / 256.0 ).xy;
	return lerp( rg.x, rg.y, f.z );
}

float BgsStars( in float3 vRay )
{
	float3 cell = floor( vRay * 240.0 );
	float3 local = frac( vRay * 240.0 ) - 0.5;
	float rnd = frac( sin( dot( cell, float3( 12.9898, 78.233, 37.719 ) ) ) * 43758.5453 );
	float starMask = step( 0.9925, rnd );
	float dist = length( local );
	float dotShape = smoothstep( 0.34, 0.04, dist );
	float brightness = lerp( 0.35, 1.35, frac( rnd * 91.7 ) );
	float horizonFade = smoothstep( 0.03, 0.24, vRay.z );

	float nFine = BgsNoise3( vRay * 180.0 );
	float fineStars = pow( saturate( nFine ), 18.0 ) * 0.65 * horizonFade;

	return (starMask * dotShape * brightness * horizonFade) + fineStars;
}

float3 BgsGetDayAtmosphere( float3 ray, float3 sunDirectionWs, float3 sunTint, float sunElev )
{
	float fPlanetSize = 6371e3;
	float fAtmosphereSize = 100e3;
	float fSeaLevel = 512.0f;

	float3 atmoRay = normalize( float3( ray.x, ray.y, max( ray.z, 0.018f ) ) );
	float3 atmoSun = normalize( float3( sunDirectionWs.x, sunDirectionWs.y, max( sunDirectionWs.z, 0.035f ) ) );

	float atmoStrength = lerp( 12.5f, 19.5f, smoothstep( 0.05f, 0.55f, sunElev ) );
	float mieCoeff = lerp( 14e-6f, 9e-6f, smoothstep( 0.05f, 0.50f, sunElev ) );

	float3 color = BgsAtmosphere
	(
		atmoRay.xzy,
		float3( 0, fPlanetSize + g_vCameraPositionWs.z + fSeaLevel, 0 ),
		atmoSun.xzy,
		atmoStrength,
		fPlanetSize,
		fPlanetSize + fAtmosphereSize,
		float3( 5.8e-6f, 13.5e-6f, 30.5e-6f ),
		mieCoeff,
		8e3f,
		1.2e3f,
		0.74f
	);

	color *= sunTint;
	color = color / (1.0f + color * 0.45f);

	float zenithRich = smoothstep( 0.15f, 0.85f, saturate( ray.z ) );
	color *= lerp( float3( 1.0f, 1.0f, 1.0f ), float3( 0.82f, 0.92f, 1.06f ), zenithRich * smoothstep( 0.25f, 0.65f, sunElev ) );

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

	float blueDom = saturate( (sunTint.b - sunTint.r) / max( sunTint.b, 0.001f ) );
	float nightMask = hasLight < 0.5f ? 1.0f : smoothstep( 0.20f, 0.50f, blueDom );
	float dayMask = 1.0f - nightMask;

	// 1) Daytime / Dawn / Sunset Physical Sky
	float sunElev = saturate( lightDir.z );
	float3 vDaySky = 0.0f;
	if ( dayMask > 0.001f && hasLight > 0.5f )
	{
		vDaySky = BgsGetDayAtmosphere( vRay, lightDir, sunTint, sunElev );

		float cosSun = dot( vRay, lightDir );
		float sunCore = smoothstep( 0.99968f, 0.99990f, cosSun );
		float sunHalo = pow( saturate( cosSun ), 480.0f ) * 1.15f + pow( saturate( cosSun ), 36.0f ) * 0.14f;
		float sunAbove = smoothstep( -0.01f, 0.05f, vRay.z );
		vDaySky += sunTint * (sunCore * 11.0f + sunHalo) * sunAbove;
	}

	// 2) Night / Twilight Sky + Crisp Stars + Silver Moon Disc
	float upZ = saturate( vRay.z );
	float3 nightZenith = float3( 0.005f, 0.010f, 0.028f );
	float3 nightHorizon = float3( 0.020f, 0.034f, 0.068f );
	float3 vNightSky = lerp( nightHorizon, nightZenith, pow( upZ, 0.52f ) );

	float twilightBand = nightMask * dayMask * 4.0f;
	vNightSky += float3( 0.14f, 0.07f, 0.11f ) * pow( 1.0f - upZ, 4.0f ) * twilightBand;

	float stars = BgsStars( vRay );
	vNightSky += float3( 0.84f, 0.90f, 1.00f ) * stars * smoothstep( 0.35f, 0.85f, nightMask );

	if ( hasLight > 0.5f && nightMask > 0.05f )
	{
		float cosMoon = dot( vRay, lightDir );
		float moonCore = smoothstep( 0.99970f, 0.99988f, cosMoon );
		float moonHalo = pow( saturate( cosMoon ), 220.0f ) * 0.24f + pow( saturate( cosMoon ), 18.0f ) * 0.035f;
		float moonAbove = smoothstep( 0.0f, 0.06f, vRay.z );
		vNightSky += float3( 0.78f, 0.86f, 1.00f ) * (moonCore * 2.4f + moonHalo) * moonAbove * smoothstep( 0.25f, 0.75f, nightMask );
	}

	float3 vColor = lerp( vDaySky, vNightSky, nightMask );

	float groundMask = smoothstep( -0.05f, 0.02f, vRay.z );
	float3 groundCol = lerp( float3( 0.12f, 0.14f, 0.17f ) * sunTint, float3( 0.010f, 0.015f, 0.026f ), nightMask );
	vColor = lerp( groundCol, vColor, groundMask );

	float3 vFogged = Fog::ApplySky( i.vPositionWs, i.vPositionSs.xy, vColor );
	float fogMix = lerp( 0.38f, 0.14f, nightMask );
	o.vColor0 = float4( lerp( vColor, vFogged, fogMix ), 1.0f );
	return o;
}
