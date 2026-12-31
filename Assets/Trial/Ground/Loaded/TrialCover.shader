// Trial: plants, twigs and stones, drawn many at a time. No picture is read for plants; stones read one.
Shader "Trial/Cover"
{
    Properties
    {
        [NoScaleOffset] _Grain("Colour of stone", 2D) = "gray" {}
        _Tint("Tint", Color) = (1, 1, 1, 1)
        _Smooth("Smoothness when wet", Range(0, 1)) = 0
        _Own("Picture placed by the shape", Float) = 0
        _Moss("Moss on top", Range(0, 1)) = 0
        [Toggle(_STONE)] _Stone("Stone", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_local _ _STONE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #include "../Shaders/TrialLight.hlsl"

            #include "../Shaders/TrialPiece.hlsl"
            #include "Assets/Offroad/Shaders/OffroadRuts.hlsl"
            float _End;

            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half _Smooth, _Own, _Moss;
            CBUFFER_END
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);

            struct Corner
            {
                float3 positionOS : POSITION;
                half3 normalOS : NORMAL;
                half4 color : COLOR;
                float3 side : TEXCOORD0;
                uint piece : SV_InstanceID;
            };

            struct Seen
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                #if defined(_STONE)
                half3 normalWS : TEXCOORD1;
                centroid half4 color : TEXCOORD2; // a: height above the root
                centroid half4 air : TEXCOORD3; // centroid: with MSAA a thin sliver is else read beside itself, far too bright
                float2 uv : TEXCOORD4;
                half shade : TEXCOORD5;
                #else
                // Blades and leaves are too small for light of their own at each point: it is worked out at the corners.
                // Handed on as square roots, so that a blade stays as dark between root and tip as with light at each point.
                centroid half3 sun : TEXCOORD1;  // what the sun gives, without its shadow
                centroid half3 soft : TEXCOORD2; // what the sky gives, and the air before it
                #endif
            };

            Seen Vert(Corner i)
            {
                Piece piece = _Pieces[i.piece + (uint)_First];
                float3 eye = _WorldSpaceCameraPos;
                float away = distance(eye, piece.at);
                half tone = frac(piece.look), whole = floor(piece.look), below = floor(whole / 16), dry = (whole - below * 16) / 15.0;
                below = below / 15 * _TrialForest.y; // in the shade of trees
                // They shrink away one after the other towards the end, so that no edge is seen.
                float size = piece.size * saturate((_End * (0.72 + 0.28 * frac(piece.look * 7.31)) - away) / (_End * 0.12));
                float3 p = i.positionOS;
                #if !defined(_STONE)
                p += i.side * clamp(away * 0.17 / max(piece.size, 0.3), 1, 5);
                #endif
                p *= size;
                float s, c;
                sincos(piece.turn, s, c);
                p = float3(p.x * c + p.z * s, p.y, p.z * c - p.x * s);
                half3 n = half3(i.normalOS.x * c + i.normalOS.z * s, i.normalOS.y, i.normalOS.z * c - i.normalOS.x * s);
                #if defined(_STONE)
                if (_Own > 0.5) n = Turned(piece, i.normalOS);
                #endif
                float3 up = normalize(float3(piece.lean.x, sqrt(saturate(1 - dot(piece.lean, piece.lean))), piece.lean.y));
                p = float3(p.x, 0, p.z) - up * dot(float3(p.x, 0, p.z), up) + up * p.y;
                #if !defined(_STONE)
                n = normalize(n + up * 0.4);
                // Wind, a little, and only the upper part.
                float gust = sin(_Time.y * 1.7 + piece.at.x * 0.35 + piece.at.z * 0.22) + 0.5 * sin(_Time.y * 4.3 + piece.at.x * 1.9);
                p.xz += float2(0.020, 0.012) * gust * i.color.a * i.color.a * piece.size;
                // Wheels bend them down.
                if (distance(piece.at.xz, _TrialTruck.xz) < 6)
                    for (int w = 0; w < 6; w++)
                    {
                        float2 from = piece.at.xz - _TrialWheels[w].xz;
                        float d = length(from), press = saturate(1 - d / max(_TrialWheels[w].w, 0.01));
                        p.y *= 1 - 0.9 * saturate(press * 2);
                        p.xz += from / max(d, 0.05) * press * i.color.a * 0.2;
                    }
                // In a rut they stay down.
                float2 inRuts = piece.at.xz - _RutPlace.xy;
                UNITY_BRANCH
                if (_RutPlace.w > 0 && dot(inRuts, inRuts) < 484)
                {
                    float laid = saturate(RutDepth(piece.at.xz) * 60 - 0.2);
                    p.y *= 1 - 0.88 * laid;
                    p.xz += float2(s, c) * (laid * i.color.a * 0.10);
                }
                #endif
                Seen o;
                o.positionWS = piece.at + p;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                half3 color = i.color.rgb * i.color.rgb * _Tint.rgb * (0.68 + 0.64 * tone);
                #if defined(_STONE)
                color *= 4;
                o.uv = (abs(i.normalOS.y) > 0.6 ? i.positionOS.xz : i.positionOS.xy + i.positionOS.zz) * piece.size * 0.7 + piece.at.xz;
                if (_Own > 0.5) o.uv = i.side.xy * piece.size + tone * 7;
                #else
                // Dry ones among the green.
                color = lerp(color, dot(color, half3(0.35, 0.6, 0.05)) * half3(1.48, 1.20, 0.70), dry * dry * 0.75);
                color *= lerp(half3(0.84, 0.98, 1.10), half3(1.12, 1.02, 0.86), frac(piece.turn * 5.7)); // no two are the same green
                #endif
                color = lerp(dot(color, half3(0.3, 0.6, 0.1)), color, 0.82);
                half4 air = AirOrFog(o.positionWS, o.positionCS.z);
                half shade = 1 - 0.40 * below;
                #if defined(_STONE)
                o.normalWS = n;
                o.shade = shade;
                o.color = half4(color, i.color.a);
                o.air = air;
                #else
                half high = i.color.a, facing = dot(n, _MainLightPosition.xyz);
                shade *= UnderTruck(o.positionWS);
                // Light also comes through leaves, and little gets down to the roots.
                half through = saturate(dot(normalize(o.positionWS - eye), _MainLightPosition.xyz)) * 0.8 + 0.25;
                color = max(color, 0) * air.a;
                o.sun = sqrt(color * _MainLightColor.rgb * ((saturate(facing * 0.8 + 0.2) + through * high * half3(0.90, 1.05, 0.50)) * lerp(0.35, 1, high)));
                o.soft = sqrt(color * SoftLight(n, o.positionWS) * (lerp(0.36, 1, high) * shade) + air.rgb);
                #endif
                return o;
            }

            half4 Frag(Seen i) : SV_Target
            {
                #if !defined(_STONE)
                return half4(i.sun * i.sun * SunAt(i.positionWS) + i.soft * i.soft, 1);
                #else
                half3 n = normalize(i.normalWS), color = max(i.color.rgb, 0);
                half3 sun = _MainLightColor.rgb * SunAt(i.positionWS);
                half facing = dot(n, _MainLightPosition.xyz);
                half shade = UnderTruck(i.positionWS) * i.shade;
                half3 grain = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, i.uv).rgb;
                color *= grain;
                // Moss keeps to the top, and grows out of the hollows of what it lies on.
                half moss = _Moss * saturate((n.y * 0.9 + (0.45 - grain.g) * 1.2 - 0.62 + _Moss * 0.45) * 3);
                color = lerp(color, half3(0.046, 0.060, 0.019) * (0.35 + 2.0 * grain.g), moss);
                half high = i.color.a;
                color *= lerp(0.5, 1, saturate(high * 2)); // damp where it sits in the ground
                half3 light = sun * saturate(facing) + SoftLight(n, i.positionWS) * lerp(0.35, 1, high) * shade;
                half3 result = color * light;
                if (_Smooth > 0.01)
                {
                    half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS), middle = normalize(view + _MainLightPosition.xyz);
                    result += sun * pow(saturate(dot(n, middle)), 40) * _Smooth * 0.5;
                }
                return half4(result * i.air.a + i.air.rgb, 1);
                #endif
            }
            ENDHLSL
        }
    }
}
