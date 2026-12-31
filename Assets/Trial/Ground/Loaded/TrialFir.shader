// Trial: needles and trunks. Dark inside, light at the tips, and the sun shines through from behind. With _New at 0 it is today's look.
Shader "Trial/Fir"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Picture", 2D) = "white" {}
        _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _Tiling("Tiling", Vector) = (1, 1, 0, 0)
        _Cutoff("Cut-off", Range(0, 1)) = 0.35
        _Smoothness("Smoothness", Range(0, 1)) = 0.12
        _New("New light", Float) = 1
        [Toggle(_WOOD)] _Wood("Trunk", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "../Shaders/TrialLight.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        float4 _Tiling;
        half _Cutoff, _Smoothness, _New;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        struct Corner { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_local _ _WOOD
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "../../View/Shaders/TrialClear.hlsl"
            struct Seen
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                centroid half4 air : TEXCOORD3; // centroid: with MSAA a thin sliver is else read beside itself, far too bright
                centroid half4 shape : TEXCOORD4; // how far out on the tree, height, tone of this tree, shade from above
            };

            Seen Vert(Corner i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Seen o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv * _Tiling.xy;
                o.air = AirOrFog(o.positionWS, o.positionCS.z);
                float3 root = TransformObjectToWorld(float3(0, 0, 0));
                half t = saturate((i.positionOS.y - 2.3) / 7.0), out_ = length(i.positionOS.xz);
                half reach = lerp(3.0, 0.55, pow(t, 0.85));
                o.shape = half4(saturate(out_ / reach), t, frac(sin(dot(root.xz, float2(12.99, 78.23))) * 437.6), saturate(i.positionOS.y / 2.5));
                // Lit as one round body, not as single cards.
                if (_New > 0.5) o.normalWS = normalize(o.normalWS + half3(normalize(o.positionWS.xz - root.xz + 0.001) * 0.65, 0).xzy);
                return o;
            }

            half4 Frag(Seen i) : SV_Target
            {
                ClearView(i.positionWS, i.positionCS.xy);
                half4 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                #if !defined(_WOOD)
                clip(picture.a - _Cutoff);
                #endif
                half3 albedo = picture.rgb * _BaseColor.rgb, n = normalize(i.normalWS), view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                UNITY_BRANCH
                if (_New < 0.5)
                {
                    InputData input = (InputData)0;
                    input.positionWS = i.positionWS;
                    input.positionCS = i.positionCS;
                    input.normalWS = n;
                    input.viewDirectionWS = view;
                    input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                    input.bakedGI = SampleSH(n);
                    input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    input.shadowMask = half4(1, 1, 1, 1);
                    SurfaceData surface = (SurfaceData)0;
                    surface.albedo = albedo;
                    surface.smoothness = _Smoothness;
                    surface.occlusion = 1;
                    surface.normalTS = half3(0, 0, 1);
                    surface.alpha = 1;
                    half4 today = UniversalFragmentPBR(input, surface);
                    return half4(today.rgb * i.air.a + i.air.rgb, 1);
                }
                i.shape = saturate(i.shape);
                half shadow = SunAt(i.positionWS);
                #if defined(_WOOD)
                half open = lerp(1, 0.35, smoothstep(0.0, 0.25, i.shape.y)) * lerp(0.45, 1, i.shape.w); // in the shade of the boughs, dark at the foot
                albedo *= 0.8 + 0.4 * i.shape.z;
                half3 result = albedo * (_MainLightColor.rgb * shadow * saturate(dot(n, _MainLightPosition.xyz)) + SoftLight(n, i.positionWS) * open);
                #else
                half out_ = i.shape.x, tip = out_ * out_;
                half open = lerp(0.50, 1.25, smoothstep(0.10, 0.90, out_)) * lerp(0.75, 1, i.shape.y);
                // Young needles at the ends are lighter and more yellow. No two trees are quite the same green.
                albedo *= lerp(half3(0.62, 0.62, 0.66), half3(1.45, 1.48, 1.25), tip) * lerp(half3(0.72, 0.80, 0.84), half3(1.18, 1.10, 0.92), i.shape.z);
                albedo = lerp(dot(albedo, half3(0.3, 0.6, 0.1)), albedo, 0.66) * 1.3;
                half facing = dot(n, _MainLightPosition.xyz);
                half behind = saturate(dot(-view, _MainLightPosition.xyz));
                behind = behind * behind * 0.9 + 0.12;
                half3 sun = _MainLightColor.rgb;
                half3 result = albedo * (sun * shadow * saturate(facing * 0.75 + 0.25) * lerp(0.4, 1, out_) + SoftLight(n, i.positionWS) * open)
                             + albedo * half3(1.30, 1.28, 0.62) * sun * (behind * lerp(0.12, 1, tip) * (0.30 + 0.70 * shadow));
                #endif
                return half4(result * i.air.a + i.air.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _WOOD
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Seen { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Seen Vert(Corner i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Seen o;
                float4 clip = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.positionOS.xyz), TransformObjectToWorldNormal(i.normalOS), _LightDirection));
                #if UNITY_REVERSED_Z
                clip.z = min(clip.z, UNITY_NEAR_CLIP_VALUE);
                #else
                clip.z = max(clip.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = clip;
                o.uv = i.uv * _Tiling.xy;
                return o;
            }
            half4 Frag(Seen i) : SV_Target
            {
                #if !defined(_WOOD)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }
    }
}
