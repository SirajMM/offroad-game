// Trial: rain round the eye. A drop falls at 8 m/s, a little with the wind, and leaves the box below to come in again above.
Shader "Offroad/Trial/Rain"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+50" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Shaders/TrialLamps.hlsl"
            float4 _TrialSky, _TrialSides;
            CBUFFER_START(UnityPerMaterial)
            float4 _RainTruck, _RainWay;
            float _RainMuch;
            CBUFFER_END

            struct Seen { float4 at : SV_POSITION; half4 color : COLOR; half across : TEXCOORD0; };

            Seen Vert(float3 place : POSITION, float2 side : TEXCOORD0)
            {
                Seen o = (Seen)0;
                const float3 box = float3(18, 11, 18);
                float speed = 7.2 + 1.8 * frac(place.x * 91.7 + place.z * 37.3);
                float3 fall = float3(0.9, -speed, 0.5), eye = _WorldSpaceCameraPos;
                float3 p = place * box + fall * _Time.y;
                p = eye + (frac((p - eye) / box + 0.5) - 0.5) * box;
                float3 from = p - eye;
                float far = length(from), size = 0.0011 + far * 0.00055; // never thinner than about a point of the picture
                float3 along = normalize(fall), wide = normalize(cross(along, from));
                float long_ = 0.20 + 0.10 * frac(place.y * 53.1);
                float3 q = p + wide * (side.x * size) - along * (side.y * long_);
                // The truck keeps it off: none in the cab nor under the bed.
                float3 d = p - _RainTruck.xyz;
                float2 way = normalize(_RainWay.xz + 1e-5);
                bool under = abs(dot(d.xz, way)) < 2.0 && abs(dot(d.xz, float2(way.y, -way.x))) < 1.35 && d.y < 1.95;
                bool there = !under && far > 0.5 && frac(place.x * 13.7 + place.y * 7.1) < _RainMuch;
                o.at = there ? TransformWorldToHClip(q) : float4(2, 2, 2, 1);
                half3 light = _TrialSky.rgb * 0.55 + _TrialSides.rgb * 0.35 + LampLight(p, normalize(eye - p)) * 0.30;
                o.color = half4(light, 0.34 * smoothstep(0.5, 1.6, far) * (1 - 0.6 * far / 9));
                o.across = side.x;
                return o;
            }

            half4 Frag(Seen i) : SV_Target { return half4(i.color.rgb, max(0, i.color.a) * (1 - i.across * i.across)); }
            ENDHLSL
        }
    }
}
