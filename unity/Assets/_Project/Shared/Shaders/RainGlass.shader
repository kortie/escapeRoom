// 비가 흐르는 창문. 바깥 풍경 그림을 물방울의 기울기만큼 비틀어 보여준다. 화면 복사가 필요 없어 모바일에서도 가볍다.
Shader "EscapeRoom/RainGlass"
{
    Properties
    {
        _BaseMap ("Outside", 2D) = "black" {}
        _Brightness ("Brightness", Range(0, 6)) = 2
        _Aspect ("Width / Height", Float) = 0.6
        _Parallax ("Parallax", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half _Brightness; float _Aspect; half _Parallax;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; };

            V Vert(A v)
            {
                V o; o.world = TransformObjectToWorld(v.p.xyz); o.p = TransformWorldToHClip(o.world); o.uv = v.uv; o.normal = TransformObjectToWorldNormal(v.n); return o;
            }

            float2 Hash(float2 c) { float3 q = frac(float3(c.xyx) * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }

            // 맺혀 있는 물방울: 칸마다 하나씩, 천천히 생겼다 마른다.
            float2 Beads(float2 uv, float cells, float t)
            {
                float2 g = uv * cells, id = floor(g), r = Hash(id), d = frac(g) - 0.5 - (r - 0.5) * 0.6;
                float life = frac(t * 0.05 + r.x * 7.0), size = lerp(0.06, 0.20, r.y * r.y) * smoothstep(0.0, 0.1, life) * smoothstep(1.0, 0.7, life);
                return d / max(size, 1e-3) * smoothstep(1.0, 0.75, length(d) / max(size, 1e-3));
            }

            // 흘러내리는 물줄기: 멈칫거리며 내려오는 방울과 꼬리.
            float2 Trails(float2 uv, float columns, float t, out float wet)
            {
                float col = floor(uv.x * columns); float2 r = Hash(float2(col, 7.0));
                float fall = t * lerp(0.05, 0.13, r.y) + r.x * 5.0; fall += 0.05 * sin(fall * 21.0);
                float y = frac(uv.y + fall), x = frac(uv.x * columns) - 0.5 - (r.y - 0.5) * 0.5 - 0.10 * sin(uv.y * 26.0 + r.x * 6.0);
                float2 d = float2(x / 0.16, (y - 0.12) * columns / 0.16 * 0.55);
                float tail = smoothstep(0.12, 0.16, y) * smoothstep(0.75, 0.16, y) * smoothstep(0.10, 0.03, abs(x)) * step(0.35, r.x);
                wet = tail; return d * smoothstep(1.0, 0.7, length(d)) * step(0.35, r.x) + float2(x * 6.0, 0) * tail;
            }

            half4 Frag(V i) : SV_Target
            {
                float2 uv = float2(i.uv.x * _Aspect, i.uv.y); float t = _Time.y, w1, w2;
                float2 n = Beads(uv, 26.0, t) * 0.7 + Beads(uv + 3.7, 47.0, t * 1.3) * 0.45 + Trails(uv, 15.0, t, w1) + Trails(uv + 0.37, 24.0, t * 1.2, w2) * 0.6;
                float3 view = normalize(i.world - _WorldSpaceCameraPos); float3 side = normalize(cross(float3(0, 1, 0), i.normal));
                float2 far = float2(dot(view, side), view.y) * _Parallax;
                half3 c = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw + far - n * 0.10, 0).rgb;
                half drop = saturate(dot(n, n)); half glint = pow(saturate(dot(normalize(half3(n * 0.9, 1)), normalize(half3(-0.35, 0.6, 0.55)))), 24) * drop;
                c = c * _Brightness * (1.0 - 0.25 * drop) + glint * half3(0.45, 0.6, 0.8);
                c += half3(0.010, 0.016, 0.026) * (1.0 + w1 + w2);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
