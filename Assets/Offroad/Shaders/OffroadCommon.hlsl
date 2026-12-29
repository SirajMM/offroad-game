#ifndef OFFROAD_COMMON_INCLUDED
#define OFFROAD_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "../../Trial/Ground/Shaders/TrialAir.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
    half4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    float2 uv : TEXCOORD2;
    float3 positionOS : TEXCOORD3;
    float fog : TEXCOORD4;
    half4 color : TEXCOORD5;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings Vert(Attributes i)
{
    Varyings o = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_TRANSFER_INSTANCE_ID(i, o);
    o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS = TransformObjectToWorldNormal(i.normalOS);
    o.positionOS = i.positionOS.xyz;
    o.uv = i.uv;
    o.color = i.color;
    o.fog = ComputeFogFactor(o.positionCS.z);
    return o;
}

half4 Shade(Varyings i, half3 albedo, float3 normal, half smoothness, half metallic, half occlusion)
{
    InputData input = (InputData)0;
    input.positionWS = i.positionWS;
    input.positionCS = i.positionCS;
    input.normalWS = normalize(normal);
    input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
    input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
    input.fogCoord = i.fog;
    input.bakedGI = SampleSH(input.normalWS);
    input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
    input.shadowMask = half4(1, 1, 1, 1);

    SurfaceData surface = (SurfaceData)0;
    surface.albedo = albedo;
    surface.smoothness = smoothness;
    surface.metallic = metallic;
    surface.occlusion = occlusion;
    surface.normalTS = half3(0, 0, 1);
    surface.alpha = 1;

    half4 color = UniversalFragmentPBR(input, surface);
    color.rgb += (albedo * (1 - metallic) + 0.03) * LampLight(i.positionWS, input.normalWS);
    // Trial: haze that matches the sky, only when Assets/Trial/Ground has switched it on.
    UNITY_BRANCH
    if (_TrialAir.w > 0.5)
    {
        half4 air = AirAt(i.positionWS);
        color.rgb = color.rgb * air.a + air.rgb;
    }
    else color.rgb = MixFog(color.rgb, i.fog);
    return color;
}
#endif
