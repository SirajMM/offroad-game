// Trial: takes the pictures of a tree from its sides, once at the start. Kept as square roots, so that dark needles stay exact.
Shader "Trial/Bake"
{
    Properties { [NoScaleOffset] _BaseMap("Picture", 2D) = "white" {} _BaseColor("Colour", Color) = (1, 1, 1, 1) _Cutoff("Cut-off", Range(0, 1)) = 0.35 _Wood("Trunk", Float) = 0 }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Shaders/TrialNeedles.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            half4 _BaseColor;
            half _Cutoff, _Wood;
            float4x4 _BakeView, _BakeProjection;
            struct Seen { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : TEXCOORD1; float3 place : TEXCOORD2; };
            Seen Vert(float4 p : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Seen o;
                o.positionCS = mul(_BakeProjection, mul(_BakeView, float4(p.xyz, 1)));
                o.uv = uv;
                o.color = color;
                o.place = p.xyz;
                return o;
            }
            half4 Frag(Seen i) : SV_Target
            {
                half4 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = picture.rgb * _BaseColor.rgb;
                half below = FromBelow(i.place, _BakeView[2].xyz); // seen from the side, so towards the eye is the same for all
                if (_Wood > 0.5)
                {
                    half grey = dot(albedo, half3(0.3, 0.6, 0.1));
                    albedo = lerp(albedo * (0.35 + 1.5 * picture.g), (0.035 + 1.15 * grey) * half3(1.02, 0.97, 0.90), i.color.g);
                    albedo = InCrown(albedo, i.color.b) * i.color.b;
                }
                else
                {
                    clip(picture.a - _Cutoff);
                    albedo = lerp(dot(albedo, half3(0.3, 0.6, 0.1)), albedo, 0.62) * half3(0.94, 1.0, 0.92) * 1.75;
                    albedo *= NeedleTone(i.color.g, i.color.b) * lerp(0.44, 1.10, i.color.r) * (1 - 0.38 * below);
                }
                return half4(sqrt(albedo), 1);
            }
            ENDHLSL
        }
    }
}
