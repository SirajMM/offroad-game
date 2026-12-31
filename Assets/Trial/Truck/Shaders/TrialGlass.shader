// Panes and lamp glass. A pane lets light through and mirrors the sky softly, more at a flat angle; dust on it covers, except where the wipers go.
// The glass of a lamp has upright ribs. Panes are drawn from both sides: from the seat one sees their dust, not their mirror.
Shader "Offroad/Trial/Glass"
{
    Properties
    {
        _Paint("Tint", Color) = (1, 1, 1, 1)
        _Dirt("Dirt", Range(0, 1)) = 0.2
        [NoScaleOffset] _DirtMap("Mud colour", 2D) = "gray" {}
        [HideInInspector] _MudTint("", Color) = (1, 1, 1, 1)
        [HideInInspector] _DustTint("", Color) = (1, 1, 1, 1)
        [HideInInspector] _Wheel("", Float) = 0
        [HideInInspector] _Glow("", Float) = 0
        [HideInInspector] _Age("", Float) = 0
        [HideInInspector] _MudLine("", Float) = -1000
        [HideInInspector] _Caked("", Float) = -10
        [HideInInspector] _DirtLow("", Float) = -0.4
        [HideInInspector] _DirtRange("", Float) = 2.4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "TrialTruck.hlsl"
            TEXTURE2D(_DirtMap); SAMPLER(sampler_DirtMap);

            // Inside the arc of a wiper that turns round a point of the pane.
            half Wiped(float2 at, float2 foot)
            {
                float2 d = at - foot;
                float r = length(d), a = atan2(d.y, d.x);
                return smoothstep(0.075, 0.110, r) * smoothstep(0.655, 0.630, r) * smoothstep(0.14, 0.20, a) * smoothstep(2.06, 1.98, a);
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                bool lens = i.stuff.y > 0.05, screen = i.stuff.z > 0.5;
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS), normal = normalize(i.normalWS);
                normal = front ? normal : -normal;
                half cloud = SAMPLE_TEXTURE2D(_DirtMap, sampler_DirtMap, i.uv.xy * 0.31).g, fine = SAMPLE_TEXTURE2D(_DirtMap, sampler_DirtMap, i.uv.xy * 1.7).g;
                // Light dust everywhere, more along the lower edge, where it stays.
                half film = saturate((0.05 + _Dirt * 0.26) * (0.45 + 45 * cloud * fine));
                half cover = 0.09; // what the glass itself holds back
                if (lens)
                {
                    // Upright ribs and two steps across bend the light: the sky breaks into stripes and the bowl behind is seen in strips.
                    float2 rib = i.positionOS.xy * float2(62, 21);
                    half2 at = frac(rib) - 0.5, soft = saturate(1.6 - fwidth(rib) * 2.2);
                    half3 across = TransformObjectToWorldDir(float3(1, 0, 0)), up = TransformObjectToWorldDir(float3(0, 1, 0));
                    normal = normalize(normal + across * (at.x * 1.1 * soft.x) + up * (at.y * 0.35 * soft.y));
                    cover += soft.x * (0.30 * smoothstep(0.30, 0.50, abs(at.x)) + 0.10 * at.x) + soft.y * 0.20 * smoothstep(0.43, 0.5, abs(at.y));
                    film *= 0.7;
                }
                else
                {
                    film += 0.22 * saturate((1.70 - i.positionOS.y) * 5) * (0.4 + 6 * cloud) * (screen ? 1 : 0.6);
                    if (screen)
                    {
                        half wiped = max(Wiped(i.uv.xy, float2(-0.80, 1.548)), Wiped(i.uv.xy, float2(0.34, 1.548)));
                        // Clean inside the arc, a little ridge of dust where the blade turns back.
                        film = film * lerp(1.25, 0.14, wiped) + wiped * (1 - wiped) * 0.45;
                    }
                }
                film = saturate(film * (front ? 1 : 0.55));

                half flat5 = pow(1 - saturate(dot(normal, view)), 5);
                half mirror = front ? 0.055 + 0.70 * flat5 : 0;
                half3 sky = min(4, GlossyEnvironmentReflection(reflect(-view, normal), lens ? 0.18 : 0.30, 1)); // not the sun itself: one point of it would glow like a lamp
                // Dust is lit from both sides, as light goes through it.
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half facing = dot(normal, sun.direction);
                half3 dust = half3(0.33, 0.29, 0.23) * (SampleSH(normal) + sun.color * sun.shadowAttenuation * (saturate(facing) * 0.32 + saturate(-facing) * 0.14));
                half3 glass = half3(0.012, 0.016, 0.014);
                cover = saturate(cover);
                half alpha = 1 - (1 - cover) * (1 - film) * (1 - mirror);
                half3 light = sky * mirror * (1 - film) + dust * film + glass * cover;
                if (lens)
                {
                    // The sun on the ribs: small sparks, held low so that a lamp that is off never looks lit.
                    half3 h = SafeNormalize(sun.direction + view);
                    light += sun.color * sun.shadowAttenuation * min(0.35, pow(saturate(dot(normal, h)), 220) * 0.6) * (1 - film);
                    // Lit from behind: bright towards the way the lamp looks, in stripes from the ribs.
                    if (_LampWay.w > 0) light += _LampColour.rgb * (front ? 1 : 0) * (0.8 + 7 * pow(saturate(dot(view, _LampWay.xyz)), 3)) * (0.65 + 0.7 * saturate(dot(normal, _LampWay.xyz)));
                }
                return half4(MixFogColor(light, unity_FogColor.rgb * alpha, i.shade.w), alpha);
            }
            ENDHLSL
        }
    }
}
