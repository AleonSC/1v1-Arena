// A summer afternoon: blue, paler towards the roofs, and a few fat clouds that drift. The box round every camera is only there to be drawn on.
Shader "Arena/Foam Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Foam.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 60, 1));
                return o;
            }

            float Cloud(float2 p)
            {
                float v = 0, much = 0.5;
                for (int k = 0; k < 5; k++) { v += Noise(p) * much; p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 3.7; much *= 0.5; }
                return v;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.way);
                half3 c = Blue(d.y);
                half sun = saturate(dot(d, SUN));
                c += SUNNY * (0.30 * pow(sun, 8) + 0.9 * pow(sun, 90) + 14 * smoothstep(0.9994, 0.9997, sun));
                // The clouds lie in a sheet high above. How thick they are towards the sun says how dark they are here
                float2 p = d.xz / (max(d.y, 0) + 0.16) * 0.95 + float2(_FoamClock.x * 0.006, 0);
                float thick = Cloud(p), there = smoothstep(0.52, 0.66, thick) * smoothstep(0.02, 0.12, d.y);
                float shade = smoothstep(0.50, 0.80, Cloud(p + float2(0.16, -0.05)));
                half3 cloud = lerp(half3(1.30, 1.24, 1.14), half3(0.62, 0.70, 0.84), shade * 0.75);
                c = lerp(c, cloud, there * 0.94);
                return Out(c, 1);
            }
            ENDCG
        }
    }
}
