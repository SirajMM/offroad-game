#ifndef TRIAL_LIGHT_INCLUDED
#define TRIAL_LIGHT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "TrialAir.hlsl"

// The soft light of the scene (sky, sides, ground), as RenderSettings holds it. Dull things need no more than this and the sun.
float4 _TrialSky, _TrialSides, _TrialGround;
// The truck: where it is, which way it faces, and half its length and width. It keeps skylight off the ground below.
float4 _TrialTruck, _TrialTruckWay;
float4 _TrialWheels[6]; // where wheels stand, w: how wide they push plants aside
float4 _TrialForest; // which of the parts that share a shader are on: x road, y shade of the trees, z forest floor

// A level way along a face. Not in half: on a level face only the 0.001 is left, and a phone rounds its square to nothing and divides by it.
half3 Along(float3 n) { return (half3)normalize(float3(n.z + 0.001, 0, -n.x)); }

half3 SoftLight(half3 n)
{
    return n.y > 0 ? lerp(_TrialSides.rgb, _TrialSky.rgb, n.y) : lerp(_TrialSides.rgb, _TrialGround.rgb, -n.y);
}

// The same with the headlights of the truck.
half3 SoftLight(half3 n, float3 p) { return SoftLight(n) + LampLight(p, n); }

half UnderTruck(float3 p)
{
    float3 d = p - _TrialTruck.xyz;
    float along = abs(dot(d.xz, _TrialTruckWay.xy)), across = abs(dot(d.xz, float2(_TrialTruckWay.y, -_TrialTruckWay.x)));
    half inside = saturate((_TrialTruckWay.z + 0.5 - along) * 1.1) * saturate((_TrialTruckWay.w + 0.45 - across) * 1.2);
    return 1 - 0.72 * inside * saturate(1.6 - abs(d.y) * 0.6);
}

// The sun with its shadow, read once and hard: small things and rough ground need no soft edge.
half SunAt(float3 positionWS)
{
    #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    return MainLightShadow(TransformWorldToShadowCoord(positionWS), positionWS, half4(1, 1, 1, 1), half4(0, 0, 0, 0));
    #else
    return 1;
    #endif
}
#endif
