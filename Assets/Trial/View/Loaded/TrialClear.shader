// Trial: Unity's Lit, which the firs have, with the same light and the same shadow, but it can give way between the eye and the truck: ClearView. Only the few trees that
// stand there wear it. The keywords are built in and not taken from materials, because its materials are made while the game runs.
Shader "Trial/Clear"
{
    Properties
    {
        [MainTexture] _BaseMap("Picture", 2D) = "white" {}
        [MainColor] _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _Cutoff("Cut-off", Range(0, 1)) = 0.5
        _Smoothness("Smoothness", Range(0, 1)) = 0.5
        _Metallic("Metallic", Range(0, 1)) = 0
        _SpecColor("Specular", Color) = (0.2, 0.2, 0.2)
        _BumpScale("Bumps", Float) = 1
        _BumpMap("Normal", 2D) = "bump" {}
        _OcclusionStrength("Occlusion", Range(0, 1)) = 1
        [HDR] _EmissionColor("Glow", Color) = (0, 0, 0)
        _Surface("Surface", Float) = 0
        _Cull("Cull", Float) = 2
        _AlphaToMask("Alpha to mask", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull [_Cull]
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask [_AlphaToMask]
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex LitPassVertex
            #pragma fragment Frag
            #pragma multi_compile_local _NORMALMAP _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            #include "../Shaders/TrialClear.hlsl"

            void Frag(Varyings input, out half4 color : SV_Target0)
            {
                ClearView(input.positionWS, input.positionCS.xy);
                LitPassFragment(input, color);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" // the whole tree: its shadow does not go
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_local _NORMALMAP _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
}
