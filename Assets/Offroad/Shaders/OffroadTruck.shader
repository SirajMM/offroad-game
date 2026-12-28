// Painted, metal or rubber parts that collect mud from the bottom up.
Shader "Offroad/Truck"
{
    Properties
    {
        _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _Smoothness("Smoothness", Range(0, 1)) = 0.6
        _Metallic("Metallic", Range(0, 1)) = 0
        [HDR] _Glow("Glow", Color) = (0, 0, 0, 0)
        _Dirt("Dirt", Range(0, 1)) = 0.2
        _DirtLow("Dirt starts at height, m", Float) = -0.4
        _DirtRange("Dirt reaches over, m", Float) = 2.2
        [NoScaleOffset] _DirtMap("Dirt colour", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "OffroadCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _Glow;
            half _Smoothness, _Metallic, _Dirt;
            float _DirtLow, _DirtRange;
            CBUFFER_END
            TEXTURE2D(_DirtMap); SAMPLER(sampler_DirtMap);

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS);
                float3 p = i.positionOS;
                float2 uv = abs(i.normalWS.y) > 0.7 ? p.xz : float2(p.x + p.z, p.y);
                half3 fine = SAMPLE_TEXTURE2D(_DirtMap, sampler_DirtMap, uv * 0.9).rgb;
                half coarse = SAMPLE_TEXTURE2D(_DirtMap, sampler_DirtMap, uv * 0.21 + 0.4).g;
                half height = saturate((p.y - _DirtLow) / _DirtRange);
                half speckle = (fine.g * 0.45 + coarse) * 5 - 0.75;           // about -0.5 to 0.5
                half dirt = smoothstep(0.0, 0.55, _Dirt * 1.5 - height * 1.15 + speckle * 0.42);
                half dust = saturate(_Dirt * 1.5) * 0.22 * (1 - height * 0.6);   // a thin film over the rest

                half3 mud = fine * half3(0.95, 0.80, 0.62);
                half3 albedo = lerp(_BaseColor.rgb, half3(0.30, 0.25, 0.19), dust);
                albedo = lerp(albedo, mud, dirt);
                half smoothness = lerp(_Smoothness * (1 - dust * 0.8) * (0.9 + 0.35 * coarse), 0.22, dirt);
                half4 color = Shade(i, albedo, n, saturate(smoothness), _Metallic * (1 - dirt) * (1 - dust), 1 - 0.25 * dirt);
                color.rgb += _Glow.rgb * (1 - dirt * 0.8);
                return color;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
