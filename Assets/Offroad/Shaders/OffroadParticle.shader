// Mud clods and dust, lit simply by the sun and the sky.
Shader "Offroad/Particle"
{
    Properties { [NoScaleOffset] _MainTex("Picture", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex VertP
            #pragma fragment FragP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../../Trial/Day/Shaders/TrialLamps.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };
            V VertP(A i)
            {
                V o;
                o.p = TransformObjectToHClip(i.p.xyz);
                o.c = i.c;
                o.c.rgb *= _MainLightColor.rgb * 0.45 + SampleSH(float3(0, 1, 0)) + LampLight(TransformObjectToWorld(i.p.xyz), 0) * 3;
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.p.z);
                return o;
            }
            half4 FragP(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.c;
                c.rgb = MixFog(c.rgb, i.fog);
                return c;
            }
            ENDHLSL
        }
    }
}
