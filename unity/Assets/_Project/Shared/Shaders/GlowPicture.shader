// 빛으로 그린 문양. 더하기 혼합이라 검은 곳은 투명하다.
Shader "EscapeRoom/GlowPicture"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "black" {}
        [HDR] _BaseColor ("Color", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(A v) { V o; o.p = TransformObjectToHClip(v.p.xyz); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); return o; }
            half4 Frag(V i) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                return half4(c * c * _BaseColor.rgb * (0.92 + 0.08 * sin(_Time.y * 2.2)), 0);
            }
            ENDHLSL
        }
    }
}
