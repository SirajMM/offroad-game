// Panes and lamp glass: what they mirror is added, dust on them covers; the wipers keep their arcs clean.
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
                return smoothstep(0.09, 0.105, r) * smoothstep(0.645, 0.63, r) * smoothstep(0.17, 0.20, a) * smoothstep(2.05, 2.0, a);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half lens = i.stuff.y > 0.05 ? 1 : 0, screen = i.stuff.z > 0.5 ? 1 : 0;
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS), normal = normalize(i.normalWS);
                half cloud = SAMPLE_TEXTURE2D(_DirtMap, sampler_DirtMap, i.uv.xy * 0.31).g, fine = SAMPLE_TEXTURE2D(_DirtMap, sampler_DirtMap, i.uv.xy * 1.7).g;
                half film = saturate((0.05 + _Dirt * 0.55) * (0.35 + 5 * cloud * fine * 4));
                half clean = screen * max(Wiped(i.uv.xy, float2(-0.80, 1.548)), Wiped(i.uv.xy, float2(0.34, 1.548)));
                film *= lerp(1, 0.10, clean);
                half tint = lens > 0.5 ? 0.06 : 0.30, cover = saturate(tint + film * 0.75);
                half4 lit = Shaded(i, lerp(i.color.rgb, half3(0.33, 0.29, 0.23), film), normal, lerp(0.97, 0.35, film), 0, 1, 0, 1);
                // More mirror at a flat angle.
                half edge = pow(1 - saturate(dot(normal, view)), 5);
                cover = saturate(cover + edge * 0.6);
                half4 color = half4(lit.rgb * lerp(1, cover, film), cover);
                color.rgb = MixFogColor(color.rgb, unity_FogColor.rgb * cover, i.shade.w);
                return color;
            }
            ENDHLSL
        }
    }
}
