// Trial: spruces, drawn many at a time, each step of detail in one order. Light is worked out at the corners; a point of the picture reads the
// needles and one shadow. The fine shape bends into the plain one; from there the picture of a far tree takes over from the top down, with dots only in
// a narrow band.
Shader "Trial/Tree"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Picture", 2D) = "white" {}
        [NoScaleOffset] [Normal] _BumpMap("Bark, normal", 2D) = "bump" {}
        _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _Cutoff("Cut-off", Range(0, 1)) = 0.35
        [Toggle(_WOOD)] _Wood("Trunk", Float) = 0
        [Toggle(_FAR)] _Far("Far away: a picture of the tree", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "../Shaders/TrialLight.hlsl"
        #include "../Shaders/TrialPiece.hlsl"
        #include "../Shaders/TrialNeedles.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        half _Cutoff;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); float4 _BaseMap_TexelSize;
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        float4 _Sizes[8];  // far pictures: width, height and depth below the root of each kind, at size 1
        float _Outline[40]; // how wide the sheet of a far tree is at each of its five rows, as a share of the picture, for each kind
        float4 _Bends;     // where the fine shape begins to bend into the plain one, and where it has done so, at size 1
        float4 _Steps;     // distance at size 1 where this step begins and has begun, begins to go and is gone

        struct Corner { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float3 move : TEXCOORD1; half4 color : COLOR; uint piece : SV_InstanceID; };

        // Where one step ends and the next begins at a point: it goes down the tree, so that never the whole tree is in dots. high: metres above the root / size.
        half Turnover(half high, float2 at) { return 0.001 + 0.80 * saturate(high / 15) + 0.198 * InterleavedGradientNoise(at, 0); }

        // Needles far away fall between the points of the picture; the smaller copies are made a little fuller for it. Those that are read near by are not: it would close the gaps between the twigs.
        half Cut(half a, float2 uv)
        {
            float2 x = ddx(uv) * _BaseMap_TexelSize.zw, y = ddy(uv) * _BaseMap_TexelSize.zw;
            half small = max(0, 0.5 * log2(max(dot(x, x), dot(y, y)) + 1e-6));
            #if !defined(_FAR)
            small = max(0, small - 1.5);
            #endif
            return a * (1 + small * 0.22) - _Cutoff;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_local _ _WOOD _FAR
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #include "../../View/Shaders/TrialClear.hlsl"
            struct Seen
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 uv : TEXCOORD1;           // z: how much of the shadows at each point is left; w: sun that the tree gets as a whole, which a far one has only
                centroid half4 air : TEXCOORD2;  // centroid: with MSAA a thin sliver is else read beside itself, far too bright
                centroid half4 soft : TEXCOORD3; // light of the sky; a: how much comes in from the step before
                centroid half4 sun : TEXCOORD4;  // light of the sun, without its shadow; a: how much of this step is left
                #if defined(_FAR)
                nointerpolation half3 sides : TEXCOORD6; // the two nearest sides, and how much there is of the second
                #endif
                #if defined(_WOOD)
                half3 normalWS : TEXCOORD5;
                half4 bark : TEXCOORD6; // tone, bare wood, how open, height above the ground
                #else
                centroid half4 glow : TEXCOORD5; // sun that shines through the needles; a: height
                #endif
            };

            Seen Vert(Corner i)
            {
                Piece piece = _Pieces[i.piece + (uint)_First];
                float3 eye = _WorldSpaceCameraPos;
                float away = distance(eye.xz, piece.at.xz) / piece.size;
                half2 fade = half2(1 - saturate((away - _Steps.x) / max(_Steps.y - _Steps.x, 0.01)), 1 - saturate((away - _Steps.z) / max(_Steps.w - _Steps.z, 0.01)));
                half tone = frac(piece.look);
                half3 mood = lerp(half3(0.70, 0.90, 0.98), half3(1.20, 1.06, 0.80), tone) * lerp(0.82, 1.10, frac(tone * 7.3)); // no two trees are quite the same green, nor as dark
                Seen o;
                o.uv.zw = half2(_Steps.z > 30 ? saturate((min(_Steps.z, 41) - away) / 9) : 1, 1);
                #if !defined(_WOOD)
                if (o.uv.z < 1)
                {
                    // Felt beside the crown towards the sun, or the tree would find its own shadow.
                    float3 beside = piece.at + _MainLightPosition.xyz * (4.5 * piece.size);
                    o.uv.w = 0.15 + 0.85 * (SunAt(beside + float3(0, 3.5, 0) * piece.size) + SunAt(beside + float3(0, 8, 0) * piece.size)) * 0.5;
                }
                #endif
                #if defined(_FAR)
                int kind = (int)fmod(floor(piece.look), 16);
                float3 to = eye - piece.at;
                to.y = 0;
                to = normalize(to);
                float3 right = float3(-to.z, 0, to.x);
                float s, c;
                sincos(piece.turn, s, c);
                float2 own = float2(to.x * c - to.z * s, to.x * s + to.z * c);
                // Half way between two sides both are shown in dots, over 4 degrees, so that the tree does not jump from one to the other.
                float side = atan2(own.x, own.y) / 6.2831853 * 8 + 8, one = floor(side);
                o.sides = half3(fmod(one, 8), fmod(one + 1, 8), saturate((side - one - 0.5) * 11 + 0.5));
                float4 size = _Sizes[kind];
                float across = i.positionOS.x * _Outline[kind * 5 + (int)(i.positionOS.y * 4 + 0.5)];
                o.positionWS = piece.at + right * (across * size.x * piece.size) + float3(piece.lean.x, sqrt(saturate(1 - dot(piece.lean, piece.lean))), piece.lean.y) * ((i.positionOS.y * size.y - size.z) * piece.size);
                o.uv.xy = float2((across + 0.5) / 8, (kind + i.positionOS.y) * size.w);
                // The light changes evenly from edge to edge of the whole picture, however narrow the sheet is.
                half3 n = normalize(-0.75 * right + to * 0.55 + float3(0, 0.55, 0)), other = normalize(0.75 * right + to * 0.55 + float3(0, 0.55, 0));
                half open = 1, tip = 0.35;
                #else
                float3 p = i.positionOS + i.move * smoothstep(_Bends.x, _Bends.y, away);
                #if !defined(_WOOD)
                float gust = sin(_Time.y * 1.1 + piece.at.x * 0.13 + piece.at.z * 0.09 + p.y * 0.25) + 0.4 * sin(_Time.y * 2.9 + i.color.b * 9 + piece.at.x);
                p += float3(0.020, 0.028, 0.014) * (gust * i.color.a * i.color.a);
                #endif
                o.positionWS = piece.at + Turned(piece, p) * piece.size;
                half3 n = Turned(piece, i.normalOS);
                o.uv.xy = i.uv;
                half open = i.color.r, tip = i.color.g;
                #endif
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.air = AirOrFog(o.positionWS, o.positionCS.z);
                half3 sun = _MainLightColor.rgb, view = normalize(eye - o.positionWS);
                half high = (o.positionWS.y - piece.at.y) / piece.size;
                #if defined(_WOOD)
                o.normalWS = n;
                o.bark = half4(i.color.rgb, i.positionOS.y * piece.size);
                o.soft = half4(high, 0, 0, fade.x);
                o.sun = half4(sun * lerp(0.85, 1.15, tone), fade.y);
                #else
                half facing = dot(n, _MainLightPosition.xyz), behind = saturate(dot(-view, _MainLightPosition.xyz));
                #if !defined(_FAR)
                mood *= NeedleTone(tip, i.color.b);
                #endif
                o.soft = half4(SoftLight(n, o.positionWS) * mood * lerp(0.55, 1.15, open), fade.x);
                #if defined(_FAR)
                o.soft.rgb = lerp(o.soft.rgb, SoftLight(other, o.positionWS) * mood * 1.15, across + 0.5);
                facing = lerp(facing, dot(other, _MainLightPosition.xyz), across + 0.5);
                #endif
                o.sun = half4(sun * mood * (saturate(facing * 0.85 + 0.15) * lerp(0.25, 1.1, open)), fade.y);
                o.glow = half4(sun * mood * half3(1.15, 1.18, 0.60) * ((behind * behind * 0.80 + 0.10) * lerp(0.20, 1, tip) * open), high);
                #endif
                return o;
            }

            half4 Frag(Seen i) : SV_Target
            {
                #if !defined(_FAR)
                ClearView(i.positionWS, i.positionCS.xy);
                #endif
                #if defined(_WOOD)
                half noise = Turnover(i.soft.r, i.positionCS.xy);
                clip(min(noise - i.soft.a, i.sun.a - noise));
                half4 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy);
                half3 n = normalize(i.normalWS), along = Along(n);
                half2 bump = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv.xy)).xy;
                n = normalize(n + (along * bump.x + half3(0, bump.y, 0)) * 1.3);
                // Scales of bark, dark between them; what died long ago is grey and bare.
                half3 albedo = picture.rgb * _BaseColor.rgb * (0.35 + 1.5 * picture.g) * (0.5 + i.bark.r);
                half grey = dot(albedo, half3(0.3, 0.6, 0.1));
                albedo = lerp(lerp(grey, albedo, 0.70), (0.035 + 1.15 * grey) * half3(1.02, 0.97, 0.90), i.bark.g);
                // Moss climbs from the foot on the side away from the sun, lichen sits higher up.
                half away = saturate(0.5 - dot(n.xz, _MainLightPosition.xz) * 0.7), low = saturate(1.25 - i.bark.a * 0.55);
                half moss = saturate((away * low + picture.g * 0.8 - 0.62) * 3) * (1 - i.bark.g * 0.6);
                albedo = lerp(albedo, half3(0.052, 0.068, 0.018) * (0.5 + 2.2 * picture.g), moss * 0.85);
                albedo = lerp(albedo, half3(0.17, 0.185, 0.155) * (0.4 + picture.g * 1.6), saturate((away * 0.7 + bump.y * 0.8 + picture.g - 0.72) * 2.2) * 0.35 * (1 - moss));
                albedo = InCrown(albedo, i.bark.b);
                half3 light = i.sun.rgb * (SunAt(i.positionWS) * saturate(dot(n, _MainLightPosition.xyz)) * saturate(i.bark.b * 1.4)) + SoftLight(n, i.positionWS) * lerp(0.60, 1, i.bark.b) * (0.60 + 0.9 * picture.g);
                return half4(albedo * light * i.air.a + i.air.rgb, 1);
                #else
                half noise = Turnover(i.glow.a, i.positionCS.xy);
                #if defined(_FAR)
                // One picture is read, whichever side it is; its sharpness must not go by the step from side to side.
                half4 picture = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, i.uv.xy + float2((InterleavedGradientNoise(i.positionCS.xy, 0) < i.sides.z ? i.sides.y : i.sides.x) / 8, 0), ddx(i.uv.xy), ddy(i.uv.xy));
                #else
                half4 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy);
                half below = FromBelow(i.positionWS, _WorldSpaceCameraPos - i.positionWS);
                #endif
                clip(min(Cut(picture.a, i.uv.xy), min(noise - i.soft.a, i.sun.a - noise)));
                #if defined(_FAR)
                // How open it is stands in the picture already.
                half3 albedo = picture.rgb * picture.rgb;
                half shadow = i.uv.w;
                #else
                half3 albedo = picture.rgb * _BaseColor.rgb;
                albedo = lerp(dot(albedo, half3(0.3, 0.6, 0.1)), albedo, 0.62) * half3(0.94, 1.0, 0.92) * 1.75;
                half shadow = lerp(i.uv.w, SunAt(i.positionWS), i.uv.z);
                i.soft.rgb *= 1 - 0.35 * below;
                i.sun.rgb *= 1 - 0.65 * below;
                #endif
                half3 result = albedo * (i.soft.rgb + i.sun.rgb * shadow + i.glow.rgb * (0.25 + 0.75 * shadow));
                return half4(result * i.air.a + i.air.rgb, 1);
                #endif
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
            #pragma target 4.5
            #pragma multi_compile_local _ _WOOD
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Seen { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Seen Vert(Corner i)
            {
                Piece piece = _Pieces[i.piece + (uint)_First];
                Seen o;
                float4 clip = TransformWorldToHClip(ApplyShadowBias(piece.at + Turned(piece, i.positionOS) * piece.size, Turned(piece, i.normalOS), _LightDirection));
                #if UNITY_REVERSED_Z
                clip.z = min(clip.z, UNITY_NEAR_CLIP_VALUE);
                #else
                clip.z = max(clip.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = clip;
                o.uv = i.uv;
                return o;
            }
            half4 Frag(Seen i) : SV_Target
            {
                #if !defined(_WOOD)
                clip(Cut(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a, i.uv));
                #endif
                return 0;
            }
            ENDHLSL
        }
    }
}
