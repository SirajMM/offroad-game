// Trial: wood, sheet metal, bark, stone and glass of the loading places, all in one material, so that a place is one call. What a surface is comes with each corner (PlaceMesh); its grain, rings and
// rust from pictures that are drawn when the place is built (PlacePictures).
Shader "Trial/Place"
{
    Properties
    {
        [NoScaleOffset] _Fine("Boards, cut end, sheet, signs", 2DArray) = "" {}
        [NoScaleOffset] _Bark("Bark colour", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _BarkBump("Bark normal", 2D) = "bump" {}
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
            #include "../../Ground/Shaders/TrialLight.hlsl"

            TEXTURE2D_ARRAY(_Fine); SAMPLER(sampler_Fine);
            TEXTURE2D(_Bark); SAMPLER(sampler_Bark);
            TEXTURE2D(_BarkBump);
            TEXTURE2D(_TrialBroad); SAMPLER(sampler_TrialBroad); // slopes (r, g), clumps (b), layers and cracks (a): that of the ground
            float4 _PlaceLamp; // the bulb of this place, w: how strong now

            struct Corner
            {
                float4 at : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;      // as painted (gamma), open to the sky
                float4 uv : TEXCOORD0;    // on the picture, which one, a number of its own
                float2 more : TEXCOORD1;  // m above the ground, worn
            };

            struct Seen
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                centroid half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                centroid half4 color : TEXCOORD3;
                centroid half4 air : TEXCOORD4;
                centroid float3 more : TEXCOORD5;  // m above the ground, worn, a number of its own
                nointerpolation half picture : TEXCOORD6;
            };

            Seen Vert(Corner i)
            {
                Seen o;
                o.positionWS = TransformObjectToWorld(i.at.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normal);
                o.uv = i.uv.xy;
                o.color = half4(i.color.rgb * i.color.rgb, i.color.a);
                o.air = AirOrFog(o.positionWS, o.positionCS.z);
                o.more = float3(i.more, i.uv.w);
                o.picture = i.uv.z;
                return o;
            }

            // Turns a slope on the picture into the world, from how the picture runs over the screen.
            half3 Bumped(half3 normal, float3 position, float2 uv, half2 slope)
            {
                float3 px = ddx(position), py = ddy(position);
                float2 ux = ddx(uv), uy = ddy(uv);
                float3 a = cross(py, normal), b = cross(normal, px), t = a * ux.x + b * uy.x, s = a * ux.y + b * uy.y;
                float least = rsqrt(max(max(dot(t, t), dot(s, s)), 1e-20));
                return normalize(normal + (half3)(t * (least * slope.x) + s * (least * slope.y)));
            }

            half4 Frag(Seen i) : SV_Target
            {
                float3 p = i.positionWS;
                half3 n = normalize(i.normalWS), view = GetWorldSpaceNormalizeViewDir(p), albedo = i.color.rgb;
                int picture = (int)(i.picture + 0.5);
                float high = i.more.x;
                half worn = i.more.y, own = i.more.z, open = i.color.a, smoothness = 0.12, mirror = 0.03, metal = 0;
                half3 glow = 0;
                float2 plane = abs(n.y) > 0.7 ? p.xz : abs(n.x) > abs(n.z) ? p.zy : p.xy;
                float2 uvX = ddx(i.uv), uvY = ddy(i.uv), planeX = ddx(plane), planeY = ddy(plane);
                half4 cloud = SAMPLE_TEXTURE2D_GRAD(_TrialBroad, sampler_TrialBroad, plane / 3.7 + own * 0.03, planeX / 3.7, planeY / 3.7);
                half2 slope = 0;

                UNITY_BRANCH
                if (picture < 4)
                {
                    half4 fine = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Fine, sampler_Fine, i.uv, picture, uvX, uvY);
                    slope = fine.rg * 2 - 1;
                    if (picture == 0)
                    {
                        // Sawn wood: grain, cracks, the grey that sun and rain bring, most of it where it is worn.
                        half age = saturate(0.35 + worn * 0.6 + (cloud.b - 0.42) * 0.5 + (own - 0.5) * 0.7);
                        half grey = dot(albedo, half3(0.3, 0.6, 0.1));
                        albedo = lerp(albedo, grey * half3(1.25, 1.22, 1.16), age * 0.55) * (0.30 + 1.30 * fine.b) * lerp(0.42, 1, smoothstep(0.15, 0.85, open));
                        albedo *= lerp(1, 0.30, fine.a);
                        slope *= 0.42;
                    }
                    else if (picture == 1)
                    {
                        // Sawn end: pale sapwood, rings, cracks; the rim under the bark is dark and wet.
                        half r = length(i.uv - 0.5) * 2;
                        albedo *= (0.40 + 1.05 * fine.b) * lerp(1, 0.16, fine.a) * lerp(1, 0.32, smoothstep(0.88, 0.97, r));
                        albedo = lerp(albedo, albedo * half3(1.18, 0.86, 0.62), smoothstep(0.62, 0.38, r) * 0.7);
                        slope *= 0.6;
                    }
                    else if (picture == 2)
                    {
                        // Sheet and painted steel: rust begins where it is worn and runs down from there.
                        half eaten = fine.a * 0.90 + worn * 0.55 + (cloud.b - 0.42) * 0.12 - 0.10, rust = smoothstep(0.62, 0.80, eaten), stain = smoothstep(0.45, 0.72, eaten);
                        albedo *= 0.62 + 0.76 * fine.b;
                        half dull = dot(albedo, half3(0.3, 0.6, 0.1));
                        albedo = lerp(albedo, half3(0.150, 0.085, 0.050) * (0.45 + 1.1 * fine.b), stain * 0.45);
                        albedo = lerp(albedo, lerp(half3(0.090, 0.036, 0.017), half3(0.215, 0.088, 0.034), saturate(fine.b * 1.5 - 0.3 + (cloud.a - 0.45))), rust);
                        metal = 0.55 * (1 - rust) * (1 - 0.6 * stain);
                        smoothness = lerp(0.50 + (fine.b - 0.5) * 0.35, 0.10, max(rust, stain * 0.6));
                        slope *= 0.30 + 0.75 * rust;
                    }
                    else
                    {
                        // Painted by hand on boards. The grain shows through, and the paint goes first where the board is worn.
                        float2 grain = float2(i.uv.x * 0.45, i.uv.y * 0.9 + own);
                        half4 wood = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Fine, sampler_Fine, grain, 0, uvX * float2(0.45, 0.9), uvY * float2(0.45, 0.9));
                        half gone = smoothstep(0.50, 0.66, fine.b * 0.35 + wood.a * 0.7 + cloud.b * 0.35);
                        albedo = lerp(albedo, half3(0.62, 0.60, 0.53), fine.a) * (0.72 + 0.52 * wood.b);
                        albedo = lerp(albedo, half3(0.165, 0.140, 0.110) * (0.45 + 1.1 * wood.b), gone * 0.8);
                        slope = (wood.rg * 2 - 1) * 0.5;
                        smoothness = 0.22;
                    }
                }
                else if (picture == 4)
                {
                    half3 bark = SAMPLE_TEXTURE2D_GRAD(_Bark, sampler_Bark, i.uv, uvX, uvY).rgb;
                    slope = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_BarkBump, sampler_Bark, i.uv, uvX, uvY)).xy * 1.3;
                    // Where the tongs held it or another trunk scraped along, the bark is gone.
                    half bare = smoothstep(0.72, 0.84, cloud.b * 0.55 + bark.g * 0.85 + worn * 0.40 + (own - 0.5) * 0.35);
                    albedo *= bark * 0.95;
                    albedo = lerp(albedo, half3(0.27, 0.165, 0.085) * (0.55 + 2 * bark.g), bare);
                    slope *= 1 - 0.75 * bare;
                }
                else if (picture == 5)
                {
                    half4 grit = SAMPLE_TEXTURE2D_GRAD(_TrialBroad, sampler_TrialBroad, plane / 0.62, planeX / 0.62, planeY / 0.62);
                    albedo *= (0.55 + 0.55 * grit.b + 0.45 * grit.a) * (0.75 + 0.5 * cloud.b);
                    slope = (grit.rg * 2 - 1) * 0.55;
                    i.uv = plane;
                }
                else if (picture == 6)
                {
                    // Panes: a dark room behind, a curtain at the sides, dust in the corners. Someone is in there at night.
                    half2 q = abs(i.uv * 2 - 1);
                    half curtain = smoothstep(0.55, 0.62, q.x + 0.04 * sin(i.uv.y * 9)), folds = 0.6 + 0.4 * sin(i.uv.x * 95);
                    albedo = lerp(half3(0.010, 0.011, 0.012), half3(0.085, 0.075, 0.060) * folds, curtain) + 0.018 * smoothstep(0.5, 1, max(q.x, q.y));
                    glow = lerp(half3(1.0, 0.60, 0.26), half3(0.62, 0.33, 0.13) * folds, curtain) * (0.55 + 0.45 * i.uv.y) * (0.40 + 0.60 * smoothstep(1.1, 0.1, length(i.uv - half2(0.38, 0.85)))) * 0.36 * _PlaceLamp.w;
                    smoothness = 0.94;
                    mirror = 0.05;
                }
                else glow = i.color.rgb * (6 * _PlaceLamp.w);

                half3 normal = picture == 6 || picture == 7 ? n : Bumped(n, p, i.uv, slope);

                // Rain throws earth against what stands low; moss sits on what faces up or stays damp. Not on glass.
                if (picture != 6 && picture != 7)
                {
                    half splash = smoothstep(0.62, 0.0, high + (cloud.b - 0.42) * 0.55 + (cloud.a - 0.45) * 0.25) * 0.72;
                    albedo = lerp(albedo, half3(0.088, 0.064, 0.043) * (0.55 + 0.9 * cloud.b), splash);
                    half grain = dot(albedo, half3(0.3, 0.6, 0.1));
                    // Only a green breath on wood and stone near the ground and on what faces up in the shade; none on steel.
                    half moss = picture == 2 ? 0 : smoothstep(0.55, 1.05, cloud.b * 0.45 + cloud.a * 0.20 + 0.20 * saturate(n.y) + 0.42 * smoothstep(0.75, 0.05, high) - dot(n.xz, _MainLightPosition.xz) * 0.14) * saturate(1.3 - grain * 1.6);
                    albedo = lerp(albedo, half3(0.050, 0.064, 0.020) * (0.5 + 1.1 * cloud.b), moss * 0.60);
                    smoothness *= 1 - 0.8 * max(splash, moss);
                    metal *= 1 - max(splash, moss);
                    open *= lerp(0.55, 1, smoothstep(-0.05, 0.45, high));
                    if (_TrialRain > 0)
                    {
                        half wet = _TrialRain * saturate(normal.y * 0.7 + 0.45) * saturate(open * 1.6 - 0.5);
                        albedo *= 1 - 0.38 * wet;
                        smoothness = lerp(smoothness, max(smoothness, 0.70), wet);
                    }
                }

                half3 toSun = _MainLightPosition.xyz, sun = _MainLightColor.rgb * SunAt(p);
                open *= UnderTruck(p);
                half3 light = sun * saturate(dot(normal, toSun)) + (SoftLight(normal, p) * 1.25 + 0.02) * open;
                UNITY_BRANCH
                if (_PlaceLamp.w > 0)
                {
                    // The shade of the lamp lets its light out below only.
                    float3 ray = _PlaceLamp.xyz - p;
                    float far2 = dot(ray, ray);
                    half3 way = ray * rsqrt(far2 + 1e-4);
                    light += half3(1.0, 0.66, 0.34) * (_PlaceLamp.w * 2.6 * smoothstep(0.05, 0.35, way.y) * (saturate(dot(normal, way)) * 0.85 + 0.15) / (far2 + 0.25));
                }
                half3 result = albedo * (1 - metal) * light + glow;
                UNITY_BRANCH
                if (smoothness > 0.2)
                {
                    half3 f0 = lerp(mirror.xxx, albedo * 1.5, metal);
                    half edge = pow(1 - saturate(dot(normal, view)), 5) * smoothness;
                    half3 way = reflect(-view, normal), sky = GlossyEnvironmentReflection(way, 1 - smoothness, 1);
                    // The hills and the forest stand all round: below them no sky is mirrored.
                    sky *= lerp(0.22, 1, smoothstep(0.02, 0.30, way.y));
                    result += sky * (f0 + (1 - f0) * edge * 0.6) * open;
                    half3 middle = normalize(view + toSun);
                    half power = exp2(1 + 9 * smoothness), shine = pow(saturate(dot(normal, middle)), power) * (power + 2) * 0.125;
                    result += min(sun * f0 * shine * saturate(dot(normal, toSun)), 4);
                }
                return half4(result * i.air.a + i.air.rgb, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
