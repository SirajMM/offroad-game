// Trial: prints the tread of one wheel into the picture of a patch of mud: slope (r, g), height (b), how clear (a).
Shader "Trial/Print"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Stamp;    // from and to, 0 to 1 over the patch
            float4 _StampWay; // width and length of the patch, half the tyre's width (m), how clear
            float4 _Piece;    // how far the tread had run, how far it runs here (m)

            struct Seen { float4 positionCS : SV_POSITION; float2 tread : TEXCOORD0; float2 way : TEXCOORD1; };

            Seen Vert(float3 corner : POSITION)
            {
                float2 a = _Stamp.xy * _StampWay.xy, b = _Stamp.zw * _StampWay.xy, way = b - a;
                float length_ = max(length(way), 0.001);
                way /= length_;
                // A little longer at both ends, so that prints join.
                float along = corner.y * (length_ + 0.04) - 0.02;
                float2 p = a + way * along + float2(way.y, -way.x) * corner.x * _StampWay.z;
                p /= _StampWay.xy;
                Seen o;
                o.positionCS = float4(p * 2 - 1, 0.5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.positionCS.y = -o.positionCS.y;
                #endif
                o.tread = float2(corner.x, _Piece.x + (corner.y * 1.0) * _Piece.y);
                o.way = way;
                return o;
            }

            // Lugs in a V, 18 on each side of the tyre, as on the wheels of the truck. A lug leaves a hollow.
            float Tread(float2 t)
            {
                const float pitch = 0.217;
                float across = abs(t.x), along = t.y / pitch + (t.x > 0 ? 0.5 : 0) + across * 0.45;
                float lug = abs(frac(along) - 0.5) * 2; // 0 in the middle of a lug
                float hollow = smoothstep(0.62, 0.40, lug) * smoothstep(0.02, 0.12, across);
                return 0.75 - 0.6 * hollow;
            }

            float4 Frag(Seen i) : SV_Target
            {
                float half_ = _StampWay.z, step_ = 0.012;
                float h = Tread(i.tread), across = Tread(i.tread + float2(step_ / half_, 0)) - h, along = Tread(i.tread + float2(0, step_)) - h;
                float2 slope = -(across * float2(i.way.y, -i.way.x) + along * i.way) * 1.1;
                float clear = _StampWay.w * smoothstep(1.0, 0.86, abs(i.tread.x));
                return float4(saturate(slope * 0.5 + 0.5), h, clear);
            }
            ENDHLSL
        }
    }
}
