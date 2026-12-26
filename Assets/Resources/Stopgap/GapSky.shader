// The sky over the canyon: a low sun, and long rows of small clouds.
Shader "Gap/Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Gap.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                // Always round the camera, as far away as it goes.
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 200.0, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way), c = GapSky(way);
                float up = max(way.y, 0.0), t = _GapSun.w * 0.006;
                float2 flat = way.xz / (up + 0.12);
                float field = Fbm(float3(flat * 0.35 + t, 2.0)), puff = Fbm(float3(flat * float2(1.5, 2.6) + t * 2.0, t)), fine = Fbm(float3(flat * float2(5.5, 8.0) + t * 3.0, 4.0));
                float thick = puff * 0.72 + fine * 0.28 + (field - 0.5) * 0.5;
                float cloud = smoothstep(0.52, 0.72, thick) * smoothstep(0.03, 0.22, up);
                float close = saturate(dot(way, _GapSun.xyz));
                float3 lit = lerp(float3(1.05, 0.92, 0.86), float3(2.2, 1.65, 1.10), pow(close, 3.0) * 0.8);
                c = lerp(c, lerp(lit, float3(0.60, 0.56, 0.62), smoothstep(0.62, 0.9, thick) * 0.6), cloud * 0.85);
                c += float3(10.0, 7.4, 4.4) * smoothstep(0.99950, 0.99985, close) * (1.0 - cloud);
                return GapOut(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
