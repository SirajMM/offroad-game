// Text of the interface from an atlas of distances. The name is the one TextMesh Pro asks for when it makes a font asset. This is
// not Unity's shader: only what the game needs, plain letters and bold ones, so that nothing under other terms is in the repository.
Shader "TextMeshPro/Mobile/Distance Field"
{
    Properties
    {
        _MainTex ("Font atlas", 2D) = "white" {}
        _FaceColor ("Face colour", Color) = (1,1,1,1)
        _FaceDilate ("Face dilate", Range(-1,1)) = 0
        _OutlineWidth ("Outline, not drawn", Range(0,1)) = 0
        _OutlineSoftness ("Outline softness, not drawn", Range(0,1)) = 0
        _WeightNormal ("Weight, normal", Float) = 0
        _WeightBold ("Weight, bold", Float) = 0.75
        _ScaleRatioA ("Scale ratio A", Float) = 1
        _ScaleRatioB ("Scale ratio B", Float) = 1
        _ScaleRatioC ("Scale ratio C", Float) = 1
        _TextureWidth ("Atlas width", Float) = 1024
        _TextureHeight ("Atlas height", Float) = 512
        _GradientScale ("Pixels from an edge to where the atlas ends to know it", Float) = 9
        _ScaleX ("Scale X", Float) = 1
        _ScaleY ("Scale Y", Float) = 1
        _PerspectiveFilter ("Not used", Range(0,1)) = 0
        _Sharpness ("Not used", Range(-1,1)) = 0
        _ClipRect ("Clip rect", Vector) = (-32767, -32767, 32767, 32767)
        _StencilComp ("Stencil comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil operation", Float) = 0
        _StencilWriteMask ("Stencil write mask", Float) = 255
        _StencilReadMask ("Stencil read mask", Float) = 255
        _CullMode ("Cull mode", Float) = 0
        _ColorMask ("Colour mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull [_CullMode]
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local __ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            fixed4 _FaceColor;
            float4 _ClipRect;
            float _FaceDilate, _WeightNormal, _WeightBold, _ScaleRatioA, _TextureWidth, _GradientScale;

            struct Corner { float4 at : POSITION; fixed4 color : COLOR; float4 uv : TEXCOORD0; };
            struct Point { float4 at : SV_POSITION; fixed4 color : COLOR; float3 uv : TEXCOORD0; float2 page : TEXCOORD1; };

            Point Vert(Corner v)
            {
                Point p;
                p.at = UnityObjectToClipPos(v.at);
                p.color = v.color * _FaceColor;
                // TextMesh Pro marks bold letters with a negative number here.
                float weight = lerp(_WeightNormal, _WeightBold, step(v.uv.w, 0)) * 0.25;
                p.uv = float3(v.uv.xy, 0.5 - (weight + _FaceDilate) * _ScaleRatioA * 0.5);
                p.page = v.at.xy;
                return p;
            }

            fixed4 Frag(Point p) : SV_Target
            {
                // How many pixels of the atlas lie under one of the screen, whichever way the text stands. The atlas goes from 0 to 1
                // over twice the gradient scale.
                float under = length(float2(ddx(p.uv.x), ddy(p.uv.x))) * _TextureWidth;
                float slope = max(under / (2.0 * _GradientScale), 1e-4);
                fixed4 c = p.color;
                c.a *= saturate((tex2D(_MainTex, p.uv.xy).a - p.uv.z) / slope + 0.5);
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(p.page, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
