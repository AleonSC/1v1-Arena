// The rainbow, close enough to walk on. u goes across it, v along it in metres.
Shader "Arena/Rain Bow"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Rainbow.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float2 uv : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                return o;
            }

            // Red to violet, each with a soft edge to the next.
            half3 Band(float u)
            {
                half3 c = half3(0.93, 0.10, 0.09);
                float w = 0.022;
                c = lerp(c, half3(1.00, 0.33, 0.03), smoothstep(-w, w, u - 1.0 / 7));
                c = lerp(c, half3(1.00, 0.76, 0.05), smoothstep(-w, w, u - 2.0 / 7));
                c = lerp(c, half3(0.17, 0.70, 0.13), smoothstep(-w, w, u - 3.0 / 7));
                c = lerp(c, half3(0.05, 0.52, 0.86), smoothstep(-w, w, u - 4.0 / 7));
                c = lerp(c, half3(0.10, 0.17, 0.80), smoothstep(-w, w, u - 5.0 / 7));
                return lerp(c, half3(0.42, 0.11, 0.72), smoothstep(-w, w, u - 6.0 / 7));
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                float t = _RainSun.w, u = i.uv.x, v = i.uv.y;
                half3 c = Band(u);
                // Light runs down it, and it is brighter at its edges.
                half flow = Noise(float2(u * 9, v * 0.32 - t * 0.9)) * Noise(float2(u * 23 + 5, v * 1.1 - t * 1.6));
                half edge = pow(abs(u - 0.5) * 2, 9);
                half below, cast = Shaded(i.world, n, below);
                half top = saturate(n.y);
                c *= 0.92 + 0.50 * flow + 0.12 * saturate(dot(n, _RainSun.xyz));
                c += half3(1.0, 0.97, 0.90) * (edge * 0.42 + flow * flow * 0.20);
                c *= lerp(0.62, 1, cast) * lerp(1, below, 0.55) * lerp(0.7, 1, top);
                c += Sky(reflect(-view, n)) * pow(1 - saturate(dot(n, view)), 5) * 0.35;
                float2 cell = floor(float2(u * 22, v * 5));
                float one = Hash(cell);
                c += step(0.94, one) * pow(saturate(sin(t * (1 + 2 * one) + one * 70)), 16) * saturate(1 - length(frac(float2(u * 22, v * 5)) - 0.5) * 3.2) * 1.6;
                half ends = saturate((v - 0.2) / 2.4);
                return Out(Haze(c, i.world), lerp(0.90, 0.98, edge) * ends);
            }
            ENDCG
        }
    }
    Fallback Off
}
