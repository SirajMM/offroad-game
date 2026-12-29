// The whole truck with one material: every corner knows its colour, metal, smoothness and coat; a baked picture knows shade, worn edges,
// corners where dirt gathers and lines where water runs. Mud comes from below, as in Offroad/Truck.
Shader "Offroad/Trial/Truck"
{
    Properties
    {
        _Paint("Paint", Color) = (1, 1, 1, 1)
        _Age("Age", Range(0, 1)) = 0.5
        _Dirt("Dirt", Range(0, 1)) = 0.2
        _DirtLow("Dirt starts at height, m", Float) = -0.4
        _DirtRange("Dirt reaches over, m", Float) = 2.4
        _MudLine("Surface of the mud in the world, m", Float) = -1000
        _Caked("Mud has reached this height on the truck, m", Float) = -10
        _MudTint("Mud", Color) = (0.95, 0.82, 0.65, 1)
        _DustTint("Dry dust, linear", Vector) = (0.235, 0.195, 0.145, 1)
        [ToggleUI] _Wheel("Is a wheel", Float) = 0
        _Glow("Lamps", Range(0, 8)) = 1
        [NoScaleOffset] _Mask("Shade, wear, dirt, water", 2D) = "red" {}
        [NoScaleOffset] _Detail("Fine structure", 2DArray) = "" {}
        [NoScaleOffset] _DirtMap("Mud colour", 2D) = "gray" {}
        [NoScaleOffset] _DirtBump("Mud slope", 2D) = "bump" {}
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
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "TrialTruck.hlsl"

            TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
            TEXTURE2D_ARRAY(_Detail); SAMPLER(sampler_Detail);
            TEXTURE2D(_DirtMap); SAMPLER(sampler_DirtMap);
            TEXTURE2D(_DirtBump);

            // Repeats per metre of the eight layers, and how strong their slope is.
            static const half Repeat[8] = { 1.3, 3.0, 2.2, 3.2, 1.1, 14.0, 4.5, 7.0 };
            static const half Slope[8] = { 0.10, 0.55, 0.30, 0.45, 0.80, 0.70, 1.00, 0.50 };

            half4 Frag(Varyings i) : SV_Target
            {
                uint layer = (uint)(i.stuff.y * 8 + 0.5);
                half coat = round(i.stuff.z * 4), metal = i.stuff.x, smoothness = i.color.a;
                half3 albedo = i.color.rgb;
                half4 baked = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, i.uv.zw);
                half4 fine = SAMPLE_TEXTURE2D_ARRAY(_Detail, sampler_Detail, i.uv.xy * Repeat[layer], layer);
                half open = baked.r * i.shade.r, wear = max(baked.g, i.shade.g), gather = saturate(baked.b + i.shade.b), leak = baked.a;

                // Mud lies on the truck, not on the sheet: its picture runs on from part to part.
                float3 p = i.positionOS;
                half3 facing = abs(i.normalOS);
                float2 plane = facing.y > 0.65 ? p.xz : facing.x > 0.6 ? p.zy : p.xy;
                half3 clay = SAMPLE_TEXTURE2D(_DirtMap, sampler_DirtMap, plane * 0.9).rgb;
                clay = lerp(clay, dot(clay, half3(0.3, 0.55, 0.15)), 0.22); // on the truck it is thin and dry, so greyer than in the hole
                half cloud = SAMPLE_TEXTURE2D(_DirtMap, sampler_DirtMap, plane * 0.23 + 0.4).g;
                half speckle = (clay.g * 0.45 + cloud) * 5 - 0.75; // about -0.5 to 0.5

                if (coat > 1.5)
                {
                    // Sun has bleached what faces up, and no panel has quite the same tone all over.
                    half bleached = _Age * (0.25 + 0.75 * saturate(i.normalOS.y)) * 0.35;
                    albedo = lerp(albedo, dot(albedo, half3(0.3, 0.5, 0.2)) * half3(1.22, 1.20, 1.08), bleached) * _Paint.rgb * (0.92 + 0.35 * cloud);
                }
                albedo *= 1 + (fine.b * 2 - 1) * 0.55;
                smoothness += (fine.a * 2 - 1) * 0.22;

                // Paint goes at the edges first: dark rust round it, bright steel where hands and stones rub.
                half worn = wear * (0.35 + 0.65 * _Age) + (fine.b - 0.5) * 0.9 + speckle * 0.55;
                half bare = coat > 0.5 ? smoothstep(0.62, 0.74, worn) : 0, rust = coat > 0.5 ? smoothstep(0.46, 0.66, worn) : 0;
                // The truck's own paint lies on a grey coat, which shows as a thin line before the steel does.
                albedo = lerp(albedo, half3(0.150, 0.142, 0.130) * (0.8 + clay.g), coat > 1.5 ? smoothstep(0.38, 0.47, worn) * 0.75 : 0);
                rust = max(rust * 0.85, leak * leak * 0.34 * _Age * (coat > 0.5));
                albedo = lerp(albedo, half3(0.105, 0.050, 0.026) * (0.7 + clay.g * 2), rust);
                albedo = lerp(albedo, half3(0.30, 0.29, 0.27), bare);
                metal = lerp(metal * (1 - rust), 0.85, bare);
                smoothness = lerp(lerp(smoothness, 0.22, rust), 0.46, bare);

                // Dust as a thin film, thicker in corners and where the wheels throw it; streaks where water ran.
                half height = _Wheel > 0.5 ? 0.12 : saturate((p.y - _DirtLow) / _DirtRange);
                // Some of it never goes away any more: that comes with age, in clouds, most of it low and in corners.
                half low = 1 - height;
                half film = saturate(_Dirt * 1.5) * 0.30 * (1 - height * 0.55) + gather * 0.55 * _Dirt + max(0, speckle) * 0.10;
                film += _Age * (0.06 + (0.30 + 0.30 * metal) * low * low + 0.45 * gather) * saturate(0.9 + speckle);
                // Dust dries on the side walls of the tyres, which flex but are never rubbed; what sticks out of them is a little cleaner.
                film += _Wheel * saturate(facing.x * 2 - 1) * (0.14 + 0.30 * _Dirt) * saturate(0.8 + speckle) * (1 - 0.5 * i.shade.g);
                film = saturate(film * (1 - 0.45 * leak) + leak * 0.10);
                half mud = smoothstep(0.0, 0.50, _Dirt * 1.5 - height * 1.12 + speckle * 0.50 + gather * (0.25 + 0.8 * _Dirt));
                // The ground rubs the heads of the tread clean; mud stays in the grooves until the tyre is full of it.
                mud *= 1 - _Wheel * smoothstep(0.532, 0.546, length(p.yz)) * saturate(1.5 - _Dirt * 2.6) * 0.92;
                // Mud the truck stood in stays up to the height it reached; what is under its surface now is wet.
                half caked = smoothstep(0.10, -0.06, p.y - _Caked + speckle * 0.16) * (1 - _Wheel);
                half wet = smoothstep(0.10, -0.03, i.positionWS.y - _MudLine + speckle * 0.12);
                mud = max(mud, max(caked, wet));
                half thick = saturate(mud * 1.6 - 0.6);

                half3 dry = clay * _MudTint.rgb, damp = dry * half3(0.62, 0.60, 0.58); // damp as the ground in the mud hole
                albedo = lerp(albedo, _DustTint.rgb, film);
                albedo = lerp(albedo, lerp(dry, damp, max(wet, caked * 0.6)), mud);
                smoothness = lerp(smoothness * (1 - film * 0.75), lerp(0.16, 0.62, wet), mud);
                metal *= (1 - mud) * (1 - film);

                half2 slope = (fine.rg * 2 - 1) * Slope[layer] * (1 - thick);
                half3 normal = normalize(i.normalWS);
                normal = Bumped(normal, i.positionWS, i.uv.xy, slope);
                half2 lumps = UnpackNormal(SAMPLE_TEXTURE2D(_DirtBump, sampler_DirtMap, plane * 0.9)).xy;
                normal = Bumped(normal, i.positionWS, plane, lumps * mud * 0.9);

                open *= 1 - 0.45 * saturate(-normal.y); // the ground below gives back less than the sky
                half4 color = Shaded(i, albedo, normal, saturate(smoothness), saturate(metal), open, i.color.rgb * i.stuff.w * _Glow * (1 - mud), 1);
                color.rgb = MixFog(color.rgb, i.shade.w);
                return color;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment Nothing
            #pragma target 3.5
            #include "TrialTruck.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Cast(float3 position : POSITION, float3 normal : NORMAL) : SV_POSITION
            {
                float4 clip = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(position), TransformObjectToWorldNormal(normal), _LightDirection));
                return ApplyShadowClamping(clip);
            }
            half4 Nothing() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Place
            #pragma fragment Depth
            #pragma target 3.5
            #include "TrialTruck.hlsl"
            float4 Place(float3 position : POSITION) : SV_POSITION { return TransformObjectToHClip(position); }
            half Depth(float4 position : SV_POSITION) : SV_Target { return position.z; }
            ENDHLSL
        }
    }
}
