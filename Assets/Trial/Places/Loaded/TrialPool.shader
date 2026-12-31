// Trial: the round of light that the lamp of a hut throws on the ground. Added to the ground as it is; drawn only when the lamp is on.
Shader "Trial/Pool"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "AlphaTest+22" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Offset -1, -2
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "../../Ground/Shaders/TrialLight.hlsl"
            TEXTURE2D(_TrialBroad); SAMPLER(sampler_TrialBroad);
            float4 _PlaceLamp;

            struct Seen { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; centroid half2 fade : TEXCOORD1; };

            Seen Vert(float3 at : POSITION, half4 color : COLOR)
            {
                Seen o;
                o.positionWS = TransformObjectToWorld(at);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fade = half2(color.a, AirOrFog(o.positionWS, o.positionCS.z).a);
                return o;
            }

            half4 Frag(Seen i) : SV_Target
            {
                float3 ray = _PlaceLamp.xyz - i.positionWS;
                float far2 = dot(ray, ray);
                half down = ray.y * rsqrt(far2 + 1e-4);
                half2 rough = SAMPLE_TEXTURE2D(_TrialBroad, sampler_TrialBroad, i.positionWS.xz / 1.7).ba;
                half lit = 2.6 * smoothstep(0.05, 0.35, down) * down / (far2 + 0.25) * saturate(i.fade.x) * i.fade.y * UnderTruck(i.positionWS);
                return half4(half3(1.0, 0.66, 0.34) * half3(0.120, 0.095, 0.066) * (lit * _PlaceLamp.w * (0.5 + 0.7 * rough.x + 0.3 * rough.y)), 0);
            }
            ENDHLSL
        }
    }
}
