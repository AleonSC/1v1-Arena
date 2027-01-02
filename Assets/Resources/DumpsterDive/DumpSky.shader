// The sky over the pit: haze over the town, low sun, torn clouds, and the smoke from the incinerator's chimney drifting off.
Shader "Dump/Sky"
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
            #include "Dump.cginc"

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
                float3 way = normalize(i.way);
                float3 c = DumpSky(way);
                float up = max(way.y, 0.0);
                float2 flat = way.xz / (up + 0.16);
                float t = _DumpSun.w * 0.012;
                float thick = Fbm(float3(flat * float2(1.1, 2.0) + t, t * 0.6)), fine = Fbm(float3(flat * float2(3.6, 6.5) + t * 2.0, 4.0));
                float cloud = smoothstep(0.46, 0.74, thick * 0.72 + fine * 0.30) * smoothstep(0.03, 0.20, up);
                float close = saturate(dot(way, _DumpSun.xyz));
                float3 lit = lerp(float3(0.62, 0.60, 0.62), float3(2.0, 1.30, 0.75), pow(close, 3.0) * 0.8 + 0.18);
                c = lerp(c, lerp(lit, float3(0.42, 0.42, 0.48), smoothstep(0.5, 0.85, thick) * 0.7), cloud * 0.8);
                c += float3(9.0, 5.6, 2.6) * smoothstep(0.99955, 0.99985, close) * (1.0 - cloud);
                return DumpOut(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
