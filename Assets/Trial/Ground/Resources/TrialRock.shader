// Trial: rocks with broken faces: worn light edges, damp and dark at the foot, moss on top.
Shader "Trial/Rock"
{
    Properties
    {
        [NoScaleOffset] _AlbedoA("Colour", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _NormalA("Normal", 2D) = "bump" {}
        _SizeA("Size, m", Float) = 1.8
        _Mossy("More moss", Range(0, 1)) = 0
        _Tint("Tint", Color) = (1, 1, 1, 1)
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
            #include "../Shaders/TrialGround.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _SizeA;
            half4 _Tint;
            half _Mossy;
            CBUFFER_END

            Seen Vert(Corner i) { return See(i); }

            half4 Frag(Seen i) : SV_Target
            {
                float3 p = i.positionWS, n = normalize(i.normalWS);
                // Colours: height above the ground (m), how much of an edge, tone of the face, how open to the sky.
                half high = i.color.r, edge = i.color.g, tone = i.color.b, sky = i.color.a;
                half3 w = abs(n);
                w = w * w * w * w;
                w /= w.x + w.y + w.z;
                float3 q = p / _SizeA, qx = ddx(q), qy = ddy(q);
                half3 stone = 0, knock = 0;
                UNITY_BRANCH if (w.x > 0.05)
                {
                    stone += SAMPLE_TEXTURE2D_GRAD(_AlbedoA, sampler_AlbedoA, q.zy, qx.zy, qy.zy).rgb * w.x;
                    half2 b = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_NormalA, sampler_NormalA, q.zy, qx.zy, qy.zy)).xy;
                    knock += half3(0, b.y, b.x) * w.x;
                }
                UNITY_BRANCH if (w.y > 0.05)
                {
                    stone += SAMPLE_TEXTURE2D_GRAD(_AlbedoA, sampler_AlbedoA, q.xz, qx.xz, qy.xz).rgb * w.y;
                    half2 b = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_NormalA, sampler_NormalA, q.xz, qx.xz, qy.xz)).xy;
                    knock += half3(b.x, 0, b.y) * w.y;
                }
                UNITY_BRANCH if (w.z > 0.05)
                {
                    stone += SAMPLE_TEXTURE2D_GRAD(_AlbedoA, sampler_AlbedoA, q.xy, qx.xy, qy.xy).rgb * w.z;
                    half2 b = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_NormalA, sampler_NormalA, q.xy, qx.xy, qy.xy)).xy;
                    knock += half3(b.x, b.y, 0) * w.z;
                }
                // Layers and cracks through the block, tilted as in the hills.
                half4 layers = SAMPLE_TEXTURE2D(_TrialBroad, sampler_TrialBroad, float2((p.x * 0.7 - p.z * 0.7) / 5.5, (p.y + p.x * 0.10 + p.z * 0.06) / 3.2));
                half3 along = normalize(half3(n.z, 0, -n.x) + half3(0.001, 0, 0));
                // Close by, chips and hairline cracks that one photo of 1.8 m does not hold.
                half4 chips = SAMPLE_TEXTURE2D(_TrialBroad, sampler_TrialBroad, (w.y > 0.5 ? p.xz : w.x > w.z ? p.zy : p.xy) / 1.35);
                half close = 1 - smoothstep(6, 22, distance(p, _WorldSpaceCameraPos));
                knock += half3(chips.r * 2 - 1, 0, chips.g * 2 - 1) * (0.55 * close);
                layers.a = lerp(layers.a, layers.a * (0.45 + 0.75 * chips.a), close * 0.7);
                half3 normal = normalize(n + knock * 1.25 + (along * (layers.r * 2 - 1) + half3(0, layers.g * 2 - 1, 0)) * 0.55);
                half3 albedo = lerp(0.34, Deepen(stone, 0.40), 0.75) * _Tint.rgb * (0.95 + 0.65 * tone) * (0.76 + 0.40 * layers.a) * (1 + 0.35 * edge * layers.b);
                // Moss and lichen where rain stays, on the side away from the sun.
                half moss = smoothstep(0.78, 1.05, normal.y * 0.62 - dot(n.xz, _MainLightPosition.xz) * 0.16 + layers.b * 0.5 + chips.b * 0.25 + (0.42 - stone.g) * 0.8 + 0.22 * (1 - smoothstep(0.1, 0.7, high)) + 0.48 * _Mossy) * smoothstep(0.02, 0.2, high) * (1 - edge * 0.6);
                albedo = lerp(albedo, half3(0.062, 0.078, 0.021) * (0.35 + 2.0 * stone.g * (0.5 + chips.b)), moss * 0.85);
                // Pale lichen in round spots on the dry sides.
                albedo = lerp(albedo, half3(0.22, 0.225, 0.19) * (0.5 + stone.g), smoothstep(0.62, 0.78, chips.b + layers.b * 0.25) * (1 - moss) * smoothstep(0.15, 0.5, high) * 0.45);
                // Damp earth clings to the foot, in an uneven line.
                half foot = 1 - smoothstep(-0.02, 0.17, high + (stone.g - 0.4) * 0.26 + (layers.b - 0.4) * 0.16 + (chips.b - 0.4) * 0.10);
                albedo = lerp(albedo, half3(0.060, 0.043, 0.027) * (0.6 + stone.g), foot * 0.75);
                Ground g;
                g.albedo = albedo * lerp(1, 0.8, 1 - smoothstep(0.05, 0.40, high));
                g.normal = normal;
                g.open = sky * lerp(0.45, 1, smoothstep(-0.02, 0.30, high)) * (0.65 + 0.35 * layers.a);
                g.wet = foot * 0.25;
                g.pool = 0;
                g.sun = 1;
                return Lit(i, g);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
