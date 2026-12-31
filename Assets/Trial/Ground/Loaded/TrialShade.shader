// Trial: where a thing meets the ground less light arrives. A flat round that darkens what lies below it; no picture is read.
Shader "Trial/Shade"
{
    Properties { _Deep("How dark in the middle", Range(0, 1)) = 0.50 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "AlphaTest+20" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off
            Cull Off
            Offset -1, -2
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_fog
            #include "../Shaders/TrialLight.hlsl"
            #include "../Shaders/TrialPiece.hlsl"
            float _End;
            CBUFFER_START(UnityPerMaterial)
            half _Deep;
            CBUFFER_END

            struct Seen { float4 positionCS : SV_POSITION; centroid half2 dark : TEXCOORD0; }; // centroid: these lie flat, and a point at their edge is else read far outside

            Seen Vert(float3 p : POSITION, half4 color : COLOR, uint index : SV_InstanceID)
            {
                Piece piece = _Pieces[index + (uint)_First];
                Seen o;
                float3 at = piece.at + Turned(piece, p) * piece.size;
                o.positionCS = TransformWorldToHClip(at);
                half gone = saturate((_End - distance(_WorldSpaceCameraPos, piece.at)) / (_End * 0.25));
                o.dark = half2(color.a, _Deep * gone * AirOrFog(at, o.positionCS.z).a);
                return o;
            }

            half4 Frag(Seen i) : SV_Target
            {
                half a = saturate(i.dark.x); // below 0 or above 1 the next line gives anything, and it is multiplied with the picture
                a = a * a * (3 - 2 * a);
                return half4((1 - a * saturate(i.dark.y)).xxx, 1);
            }
            ENDHLSL
        }
    }
}
