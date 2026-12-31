// 달빛 줄기와 떠다니는 먼지. 더하기 혼합이라 뒤쪽을 가리지 않는다.
Shader "EscapeRoom/LightShaft"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.4, 0.55, 0.9, 0.05)
        [Toggle] _Dot ("Dust", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; half _Dot;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float3 world : TEXCOORD1; };
            V Vert(A v) { V o; o.world = TransformObjectToWorld(v.p.xyz); o.p = TransformWorldToHClip(o.world); o.uv = v.uv; o.color = v.color; return o; }
            half4 Frag(V i) : SV_Target
            {
                half near = saturate(distance(i.world, _WorldSpaceCameraPos) * 1.2 - 0.3);   // 눈앞에서는 사라진다.
                half beam = smoothstep(0.0, 0.18, i.uv.x) * smoothstep(1.0, 0.82, i.uv.x) * pow(saturate(1.0 - i.uv.y), 1.6) * smoothstep(0.0, 0.05, i.uv.y);
                half dust = smoothstep(0.5, 0.0, length(i.uv - 0.5)); dust *= dust;
                return half4(_BaseColor.rgb * _BaseColor.a * i.color.rgb * i.color.a * near * lerp(beam, dust, _Dot), 0);
            }
            ENDHLSL
        }
    }
}
