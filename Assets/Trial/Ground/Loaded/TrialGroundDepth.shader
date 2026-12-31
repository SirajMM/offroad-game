// Trial: only how far away the ground is, drawn before everything else. Trees behind a hill are then left out, and the ground itself, whose colour is
// the dearest of the picture, can be drawn after all that stands on it. A little further back than it is, so that its colour is never held back by itself.
Shader "Trial/GroundDepth"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry-10" }
        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "UniversalForward" }
            ColorMask 0
            Offset 1, 1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformWorldToHClip(TransformObjectToWorld(p.xyz)); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
