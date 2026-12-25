// Rain: a box of falling streaks that goes round with whichever camera is drawing.
Shader "Broadside/Rain"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Ships.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; }; // vertex: where in the box, 0..1; uv: which corner
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 uv : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                const float3 box = float3(22.0, 14.0, 22.0);
                float3 fall = float3(3.2, -17.0, 1.6), eye = _WorldSpaceCameraPos;
                float3 p = frac(v.vertex.xyz + (fall * _ShipsSea.x - eye) / box) * box - box * 0.5 + eye;
                float3 way = normalize(fall), side = normalize(cross(way, p - eye));
                float near = length(p - eye);
                p += side * (v.uv.x - 0.5) * 0.012 * (1.0 + near * 0.08) + way * (v.uv.y - 0.5) * 0.62;
                o.world = p;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1.0));
                o.uv = float3(v.uv, smoothstep(0.6, 2.0, near) * smoothstep(11.0, 7.0, near));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float a = _ShipsSea.z * i.uv.z * 0.34 * (1.0 - abs(i.uv.x * 2.0 - 1.0)) * smoothstep(0.0, 0.3, i.uv.y) * smoothstep(1.0, 0.7, i.uv.y);
                return float4(ArtOut(_ArtHorizon.rgb * 1.5) * a, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
