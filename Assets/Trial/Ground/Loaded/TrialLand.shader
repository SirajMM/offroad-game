// Trial: ground and hills. What grows and lies where comes from one map of the land (1 m), so no picture is seen to repeat, and far hills keep
// layers, gullies and clumps instead of one enlarged photo. Dull ground gets sun and soft light only, no reflection is read.
Shader "Trial/Land"
{
    Properties
    {
        [NoScaleOffset] _AlbedoA("Gravel colour", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _NormalA("Gravel normal", 2D) = "bump" {}
        [NoScaleOffset] _AlbedoB("Earth colour", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _NormalB("Earth normal", 2D) = "bump" {}
        [NoScaleOffset] _RockAlbedo("Rock colour", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _RockNormal("Rock normal", 2D) = "bump" {}
        _SizeA("Gravel size, m", Float) = 2
        _SizeB("Earth size, m", Float) = 3.15
        _Tint("Tint", Color) = (1, 1, 1, 1)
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
            #pragma target 3.0
            #pragma multi_compile_local _ _LAND
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "../Shaders/TrialGround.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _SizeA, _SizeB;
            half4 _Tint;
            CBUFFER_END

            Seen Vert(Corner i) { return See(i); }

            half4 Frag(Seen i) : SV_Target
            {
                Ground g = GroundAt(i, StepsAt(i.positionWS), _SizeA, _SizeB, _Tint.rgb, 9);
                return Lit(i, g);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
