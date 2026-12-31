// Ground from photo textures laid out in world space, so neighbouring pieces line up.
// _MUD adds the mud patch, driven by the mask that MudField paints. _TRIPLANAR is for rocks.
Shader "Offroad/Ground"
{
    Properties
    {
        [NoScaleOffset] _AlbedoA("Main colour", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _NormalA("Main normal", 2D) = "bump" {}
        [NoScaleOffset] _ArmA("Main occlusion, roughness", 2D) = "white" {}
        _SizeA("Main size, m", Float) = 2
        [NoScaleOffset] _AlbedoB("Second colour", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _NormalB("Second normal", 2D) = "bump" {}
        _SizeB("Second size, m", Float) = 3.15
        _Tint("Tint", Color) = (1, 1, 1, 1)
        _Moss("Low plants on the hills", Range(0, 1)) = 0
        [Toggle(_MUD)] _UseMud("Mud", Float) = 0
        [Toggle(_LAND)] _UseLand("Hills with routes", Float) = 0
        [NoScaleOffset] _RockAlbedo("Bare rock colour", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _RockNormal("Bare rock normal", 2D) = "bump" {}
        [Toggle(_TRIPLANAR)] _UseTriplanar("Triplanar", Float) = 0
        [NoScaleOffset] _MudAlbedo("Mud colour", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _MudNormal("Mud normal", 2D) = "bump" {}
        [NoScaleOffset] _MudArm("Mud occlusion, roughness", 2D) = "white" {}
        _MudSize("Mud size, m", Float) = 1.6
        [NoScaleOffset] _MudMask("Pressed, bank, puddle, amount", 2D) = "black" {}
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
            #pragma shader_feature_local _MUD
            #pragma shader_feature_local _TRIPLANAR
            #pragma shader_feature_local _LAND
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "OffroadCommon.hlsl"
            #if defined(_LAND)
            #include "OffroadRuts.hlsl"
            #endif

            CBUFFER_START(UnityPerMaterial)
            float _SizeA, _SizeB, _MudSize;
            half4 _Tint;
            half _Moss;
            CBUFFER_END

            TEXTURE2D(_AlbedoA); SAMPLER(sampler_AlbedoA);
            TEXTURE2D(_NormalA); SAMPLER(sampler_NormalA);
            TEXTURE2D(_ArmA);
            TEXTURE2D(_AlbedoB); TEXTURE2D(_NormalB);
            TEXTURE2D(_MudAlbedo); TEXTURE2D(_MudNormal); TEXTURE2D(_MudArm);
            TEXTURE2D(_RockAlbedo); TEXTURE2D(_RockNormal);
            TEXTURE2D(_MudMask); SAMPLER(sampler_MudMask);

            half3 Bump(TEXTURE2D_PARAM(map, smp), float2 uv, float3 u, float3 v, half strength)
            {
                half3 n = UnpackNormal(SAMPLE_TEXTURE2D(map, smp, uv));
                return (n.x * u + n.y * v) * strength;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS);
                float3 p = i.positionWS;
                float3 a = abs(n);
                #if defined(_LAND)
                half2 rutSlope = 0;
                half rut = 0;
                float2 acrossP = ddx(p.xz), downP = ddy(p.xz); // before the branch: inside it they are not defined
                UNITY_BRANCH
                if (RutShown(p.xz) > 0) // two pictures are read here
                {
                    half2 crumble = SAMPLE_TEXTURE2D_GRAD(_AlbedoA, sampler_AlbedoA, p.xz * 0.9, acrossP * 0.9, downP * 0.9).rg
                                  + SAMPLE_TEXTURE2D_GRAD(_AlbedoB, sampler_AlbedoA, p.xz * 0.23, acrossP * 0.23, downP * 0.23).rg - 0.45;
                    rut = Rut(p, crumble, rutSlope);
                }
                #endif

            #if defined(_TRIPLANAR)
                half3 w = pow(a, 4);
                w /= w.x + w.y + w.z;
                float3 q = p / _SizeA;
                half3 albedo = SAMPLE_TEXTURE2D(_AlbedoA, sampler_AlbedoA, q.zy).rgb * w.x
                             + SAMPLE_TEXTURE2D(_AlbedoA, sampler_AlbedoA, q.xz).rgb * w.y
                             + SAMPLE_TEXTURE2D(_AlbedoA, sampler_AlbedoA, q.xy).rgb * w.z;
                float3 bumped = n
                    + Bump(TEXTURE2D_ARGS(_NormalA, sampler_NormalA), q.zy, float3(0, 0, 1), float3(0, 1, 0), 1.2) * w.x
                    + Bump(TEXTURE2D_ARGS(_NormalA, sampler_NormalA), q.xz, float3(1, 0, 0), float3(0, 0, 1), 1.2) * w.y
                    + Bump(TEXTURE2D_ARGS(_NormalA, sampler_NormalA), q.xy, float3(1, 0, 0), float3(0, 1, 0), 1.2) * w.z;
                // Darker where the stone meets the ground.
                half low = saturate(p.y * 4 + 0.35);
                return Shade(i, albedo * _Tint.rgb * lerp(0.45, 1, low), bumped, 0.22, 0, lerp(0.5, 1, low));
            #else
                float3 u = float3(1, 0, 0), v = float3(0, 0, 1);
                float2 plane = p.xz;
                if (a.y < 0.6)
                {
                    v = float3(0, 1, 0);
                    if (a.x > a.z) { u = float3(0, 0, 1); plane = p.zy; }
                    else plane = p.xy;
                }

                // Large slow patches choose between the two grounds and hide the repeat.
                half patchA = SAMPLE_TEXTURE2D(_AlbedoB, sampler_AlbedoA, plane * 0.011).g;
                half patchB = SAMPLE_TEXTURE2D(_AlbedoA, sampler_AlbedoA, plane * 0.037 + 0.3).g;
                half mixAB = smoothstep(0.42, 0.58, patchA * 1.1 + patchB * 0.5 + 0.02);
                half3 arm = SAMPLE_TEXTURE2D(_ArmA, sampler_AlbedoA, plane / _SizeA).rgb;
                half3 albedo = lerp(SAMPLE_TEXTURE2D(_AlbedoB, sampler_AlbedoA, plane / _SizeB).rgb,
                                    SAMPLE_TEXTURE2D(_AlbedoA, sampler_AlbedoA, plane / _SizeA).rgb, mixAB);
                albedo *= _Tint.rgb * (0.72 + 0.7 * patchB);
                // Far away, a larger copy of the picture takes over so the repeat does not show.
                half far = saturate((distance(p, _WorldSpaceCameraPos) - 12) / 45);
                half3 broad = SAMPLE_TEXTURE2D(_AlbedoB, sampler_AlbedoA, plane / (_SizeB * 7.3) + 0.17).rgb * _Tint.rgb * (0.72 + 0.7 * patchB);
                albedo = lerp(albedo, broad, far * 0.75);
                // Grass and moss on the hills, thinner on steep ground.
                half road = 0;
                #if defined(_LAND)
                road = i.color.r;
                #endif
                half plants = _Moss * (1 - road) * saturate(p.y * 0.35) * smoothstep(0.10, 0.24, patchA * 0.7 + patchB * 0.45) * smoothstep(0.78, 0.93, n.y);
                albedo = lerp(albedo, albedo.g * half3(0.95, 1.12, 0.38) + half3(0.004, 0.008, 0), plants * 0.85);
                half3 bump = lerp(Bump(TEXTURE2D_ARGS(_NormalB, sampler_NormalA), plane / _SizeB, u, v, 1),
                                  Bump(TEXTURE2D_ARGS(_NormalA, sampler_NormalA), plane / _SizeA, u, v, 1), mixAB) * (1 - far * 0.6);
                half smoothness = (1 - arm.g) * 0.6, occlusion = arm.r;

                #if defined(_LAND)
                // Vertex colours: road, distance from its middle, kind of ground (in quarters).
                float side = (i.color.g - 0.5) * 8;
                half kind = i.color.b * 4;
                half rocky = saturate(1 - abs(kind - 2)) * road, sandy = saturate(1 - abs(kind - 3)) * road, soaked = saturate(kind - 3) * road;
                half wheels = smoothstep(0.62, 0.22, abs(abs(side) - 1.05)) * road;
                half middle = smoothstep(0.55, 0.15, abs(side)) * road * (1 - saturate(rocky + sandy));
                albedo = lerp(albedo, albedo.g * half3(0.95, 1.10, 0.42), middle * smoothstep(0.08, 0.2, patchB) * 0.7); // grass between the tracks
                albedo *= lerp(1, 0.72, wheels) * lerp(1, 0.62, soaked);
                smoothness = lerp(smoothness, 0.24, soaked * wheels);
                albedo = lerp(albedo, (0.30 + albedo.g * 1.1) * half3(1.0, 0.80, 0.54) * lerp(1, 0.86, wheels), sandy * 0.9);

                half3 w = pow(a, 4);
                w /= w.x + w.y + w.z;
                float3 q = p / 3.4;
                half bare = max(smoothstep(0.80, 0.66, n.y + (patchB - 0.18) * 0.5), rocky * 0.85);
                // Worked out only where rock shows: six pictures are read here.
                float3 qx = ddx(q), qy = ddy(q);
                UNITY_BRANCH
                if (bare > 0.004)
                {
                    half3 stone = SAMPLE_TEXTURE2D_GRAD(_RockAlbedo, sampler_AlbedoA, q.zy, qx.zy, qy.zy).rgb * w.x
                                + SAMPLE_TEXTURE2D_GRAD(_RockAlbedo, sampler_AlbedoA, q.xz, qx.xz, qy.xz).rgb * w.y
                                + SAMPLE_TEXTURE2D_GRAD(_RockAlbedo, sampler_AlbedoA, q.xy, qx.xy, qy.xy).rgb * w.z;
                    half3 nx = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_RockNormal, sampler_NormalA, q.zy, qx.zy, qy.zy));
                    half3 ny = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_RockNormal, sampler_NormalA, q.xz, qx.xz, qy.xz));
                    half3 nz = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_RockNormal, sampler_NormalA, q.xy, qx.xy, qy.xy));
                    half3 stoneBump = (half3(0, nx.y, nx.x) * w.x + half3(ny.x, 0, ny.y) * w.y + half3(nz.x, nz.y, 0) * w.z) * 1.3;
                    albedo = lerp(albedo, stone * half3(0.42, 0.39, 0.36) * lerp(1, 0.8, wheels), bare);
                    bump = lerp(bump, stoneBump, bare);
                }

                // Snow above about 44 m, off steep faces, packed grey where wheels go.
                half snow = smoothstep(41, 49, p.y + (patchA - 0.2) * 22) * smoothstep(0.62, 0.80, n.y);
                albedo = lerp(albedo, lerp(half3(0.74, 0.78, 0.84), half3(0.42, 0.43, 0.45), wheels), snow * lerp(1, 0.85, wheels));
                bump = lerp(bump, bump * 0.25, snow);
                smoothness = lerp(smoothness, 0.35, snow);

                // Where a wheel pressed the ground: no plants, darker and damper earth, dirty snow, packed sand; crumbs along the edge.
                UNITY_BRANCH
                if (rut > 0.001)
                {
                    half pressed = smoothstep(0.15, 0.75, rut * 34 + (patchB - 0.2) * 1.2);
                    half3 earth = lerp(half3(0.070, 0.050, 0.033), albedo, 0.38) * (0.7 + patchB * 1.2);
                    half3 bottom = lerp(earth, albedo * 0.78, saturate(sandy + rocky));
                    bottom = lerp(bottom, albedo * half3(0.62, 0.60, 0.58), snow);
                    albedo = lerp(albedo, bottom, pressed * 0.9);
                    smoothness = lerp(smoothness, lerp(0.14, 0.30, soaked) * (1 - 0.6 * sandy), pressed * (1 - bare * 0.8));
                    occlusion *= lerp(1, 0.72, pressed);
                    bump = bump * lerp(1, 0.8, pressed) + half3(rutSlope.x, 0, rutSlope.y);
                }
                #endif

                #if defined(_MUD)
                half4 mask = SAMPLE_TEXTURE2D(_MudMask, sampler_MudMask, i.uv);
                float2 mudUv = plane / _MudSize;
                half3 mud = SAMPLE_TEXTURE2D(_MudAlbedo, sampler_AlbedoA, mudUv).rgb;
                half3 mudArm = SAMPLE_TEXTURE2D(_MudArm, sampler_AlbedoA, mudUv).rgb;
                // The mud's own dark and light parts break up the border.
                half amount = saturate((mask.a - 0.5) * 2.2 + (0.10 - mud.g) * 3 + 0.5) * saturate(mask.a * 6);
                half wet = saturate(mask.r * 0.9 + 0.25);
                half puddle = saturate((mask.b + (0.22 - mud.g) * 1.2 - 0.25) * 3) * (1 - mask.g) * smoothstep(0.93, 0.99, n.y); // water lies flat
                mud *= half3(0.72, 0.58, 0.44) * lerp(1.0, 0.58, wet) * lerp(1, 1.3, mask.g) * lerp(1, 0.55, puddle);
                half mudSmooth = lerp(lerp(0.22, 0.56, wet) * (1.2 - mudArm.g * 0.6), 0.92, puddle) * lerp(1, 0.55, mask.g);
                mudSmooth *= (1 - far * 0.35 * (1 - puddle)) * lerp(0.6, 1, smoothstep(0.7, 0.97, n.y));
                half3 mudBump = Bump(TEXTURE2D_ARGS(_MudNormal, sampler_NormalA), mudUv, u, v, 1.1) * lerp(1, 0.08, puddle) * lerp(1, 0.55, mask.r);
                albedo = lerp(albedo, mud, amount);
                smoothness = lerp(smoothness, mudSmooth, amount);
                occlusion = lerp(occlusion, mudArm.r * lerp(1, 0.75, mask.r), amount);
                bump = lerp(bump, mudBump, amount);
                #endif

                return Shade(i, albedo, n + bump, smoothness, 0, occlusion);
            #endif
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
