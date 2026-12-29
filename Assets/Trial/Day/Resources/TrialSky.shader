// Trial: the sky picture of today at other times of the day. Its sun is where it is in the picture: by day and as the moon by night that fits; for a low sun the bright spot is cut away and another one drawn.
Shader "Offroad/Trial/Sky"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Sky", 2D) = "grey" {}
        _Rotation("Turned", Float) = 0
        _Exposure("Brightness", Float) = 1
        _Most("Brightest", Float) = 1000
        _Grey("Less colour", Range(0, 1)) = 0
        _Low("Colour at the horizon", Vector) = (1, 1, 1, 0)
        _High("Colour overhead", Vector) = (1, 1, 1, 0)
        _Glow("Colour round the sun", Vector) = (0, 0, 0, 0)
        _Disc("Colour of the sun", Vector) = (0, 0, 0, 0)
        _Stars("Stars", Float) = 0
        _Cover("Rain clouds", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            half4 _MainTex_HDR;
            CBUFFER_START(UnityPerMaterial)
            float4 _Low, _High, _Glow, _Disc, _Cover;
            float _Rotation, _Exposure, _Most, _Grey, _Stars;
            CBUFFER_END
            float4 _TrialSunWay;

            struct Seen { float4 at : SV_POSITION; float3 way : TEXCOORD0; };

            Seen Vert(float4 position : POSITION)
            {
                Seen o;
                o.at = TransformObjectToHClip(position.xyz);
                o.way = position.xyz;
                return o;
            }

            float Dice(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            half3 Star(float3 way)
            {
                float3 a = abs(way), face = a.x > a.y && a.x > a.z ? float3(way.yz / a.x, sign(way.x)) : a.y > a.z ? float3(way.xz / a.y, 2 * sign(way.y)) : float3(way.xy / a.z, 3 * sign(way.z));
                float2 cell = floor(face.xy * 90), in_ = frac(face.xy * 90);
                float pick = Dice(float3(cell, face.z));
                float2 place = 0.25 + 0.5 * float2(Dice(float3(cell, face.z + 7)), Dice(float3(cell, face.z + 13)));
                float size = max(0.05, fwidth(face.x) * 60), away = length(in_ - place);
                float bright = pick > 0.955 ? pow((pick - 0.955) / 0.045, 4) + 0.10 : 0;
                return bright * saturate(1 - away / size) * lerp(half3(1, 0.82, 0.62), half3(0.72, 0.84, 1), Dice(float3(cell, face.z + 21)));
            }

            half4 Frag(Seen i) : SV_Target
            {
                float3 way = normalize(i.way);
                // As Skybox/Panoramic lays the picture round.
                float turn = _Rotation * (PI / 180), s, c;
                sincos(turn, s, c);
                float3 from = float3(c * way.x + s * way.z, way.y, -s * way.x + c * way.z);
                float2 uv = float2(0.5 - atan2(from.z, from.x) * (0.5 / PI), 1 - acos(clamp(from.y, -1, 1)) / PI);
                half3 sky = DecodeHDREnvironment(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0), _MainTex_HDR);
                half3 raw = sky;
                sky = min(sky * _Exposure, _Most);
                half even = dot(sky, half3(0.30, 0.59, 0.11)), high = pow(saturate(way.y), 0.55);
                sky = lerp(sky, even, _Grey) * lerp(_Low.rgb, _High.rgb, high);
                half towards = saturate(dot(way, _TrialSunWay.xyz)), low = exp(-max(0, way.y) * 3.5);
                sky += _Glow.rgb * (pow(towards, 6) * 0.35 * low + pow(towards, 60) * 0.65 + pow(towards, 900) * 1.5);
                sky += _Disc.rgb * smoothstep(0.99986, 0.99993, towards) * smoothstep(-0.01, 0.01, way.y);
                // Rain clouds: one grey cover, a little uneven from the clouds of the picture, lighter towards the horizon.
                if (_Cover.w > 0) return half4(lerp(sky, _Cover.rgb * (0.80 + 0.30 * saturate(even * 0.9)) * lerp(1.15, 0.80, high), _Cover.w), 1);
                // Clouds are grey in the picture and clear sky is blue.
                if (_Stars > 0) sky += Star(way) * _Stars * smoothstep(1.35, 1.9, raw.b / max(raw.r, 0.001)) * smoothstep(0.02, 0.25, way.y);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
