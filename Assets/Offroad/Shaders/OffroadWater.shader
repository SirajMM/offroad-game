// Shallow, silty water. On trial. How deep it is comes with the mesh, so it needs no picture of the depth and no copy of the screen behind it.
Shader "Offroad/Water"
{
    Properties
    {
        [NoScaleOffset] _Waves("Small waves", 2D) = "gray" {}
        [NoScaleOffset] _Ripples("Waves of the truck", 2D) = "gray" {}
        _Silt("Colour of the silt", Color) = (0.20, 0.19, 0.125, 1)
        _Murk("How murky, per m", Float) = 1.9
        _Rough("Height of the small waves", Range(0, 1)) = 0.16
        _Square("Square of the ripples: corner x, z, one over its width", Vector) = (0, 0, 0, 0)
        _Current("Current x, z, time", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #include "OffroadCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Silt;
            half _Murk, _Rough;
            float4 _Square, _Current;
            CBUFFER_END
            TEXTURE2D(_Waves); SAMPLER(sampler_Waves);
            TEXTURE2D(_Ripples); SAMPLER(sampler_Ripples);

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz - _Current.xy * _Current.z; // goes with the water
                half2 a = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p * 0.23 + _Current.z * float2(0.021, 0.034)).rg * 2 - 1;
                half2 b = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, float2(p.y, -p.x) * 0.091 - _Current.z * float2(0.017, 0.011)).rg * 2 - 1;
                half3 fine = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p * 0.61 + 0.3).rgb;
                float2 at = (p - _Square.xy) * _Square.z;
                half4 made = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, at);
                half inside = all(at > 0.02) && all(at < 0.98);
                half2 slope = (a + half2(-b.y, b.x) * 0.8 + (fine.rg * 2 - 1) * 0.4) * _Rough + (made.rg * 2 - 1) * 0.8 * inside;

                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 n = normalize(float3(-slope.x, 1, -slope.y));
                half facing = saturate(dot(n, view));
                half mirror = 0.02 + 0.98 * pow(1 - facing, 5);
                float3 r = reflect(-view, n);
                r.y = abs(r.y);
                half3 sky = GlossyEnvironmentReflection(r, 0.06, 1);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 lit = sun.color * (sun.shadowAttenuation * saturate(sun.direction.y));
                half glint = pow(saturate(dot(r, sun.direction)), 350) * 14 * sun.shadowAttenuation;

                half depth = max(0, i.color.r * 2.0 - slope.x * 0.03); // m
                half way = depth * (1 + 1 / max(0.35, view.y * 0.75 + 0.25));     // down and up again, bent at the surface
                half clear = exp(-way * _Murk * 0.5);
                half3 silt = _Silt.rgb * (lit * 0.32 + SampleSH(float3(0, 1, 0)));

                half2 specks = half2(fine.b, SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p * 1.7 + slope * 0.3).b);
                half froth = made.b * inside * (0.25 + specks.x * 0.9 + specks.y * 0.7);
                half shore = saturate(1 - depth * 14) * saturate(depth * 90) * saturate(fine.b * 2 - 0.75) * 0.5;
                half foam = saturate(smoothstep(0.12, 0.75, froth) * 0.8 + shore);

                half3 color = silt * (1 - clear) * (1 - mirror) + sky * mirror + sun.color * glint * mirror * 4;
                half cover = 1 - clear * (1 - mirror);
                color = lerp(color, half3(0.80, 0.80, 0.76) * (lit * 0.32 + SampleSH(float3(0, 1, 0))), foam);
                cover = max(cover, foam);
                half edge = saturate(depth * 30);
                color = MixFog(color, i.fog);
                return half4(color * edge, cover * edge);
            }
            ENDHLSL
        }
    }
}
