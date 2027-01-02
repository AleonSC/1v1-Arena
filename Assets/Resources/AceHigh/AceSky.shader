// The sky, on the inside of a big ball: blue, the sun, thin high cloud, and the heaps along the horizon from Blender.
Shader "Arena/Ace Sky"
{
    Properties { _MainTex ("Horizon", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Geometry+20" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Ace.cginc"

            sampler2D _MainTex;

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 p = mul((float3x3)unity_ObjectToWorld, vertex.xyz);
                o.way = p;
                o.pos = mul(UNITY_MATRIX_VP, float4(p + _WorldSpaceCameraPos, 1));
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way);
                half3 c = Day(way);
                float close = saturate(dot(way, _AceSun.xyz));

                // Wisps, very high up
                if (way.y > 0.02)
                {
                    float2 p = way.xz / (way.y + 0.16) + _AceSun.w * 0.0015;
                    float w = Heaps(float2(p.x * 1.1 + p.y * 0.5, p.y * 3.4) + Heaps(p * 2.1) * 0.9);
                    c = lerp(c, half3(0.95, 0.97, 1.0), smoothstep(0.50, 0.92, w) * 0.42 * smoothstep(0.06, 0.4, way.y));
                }
                c += SUNLIGHT * (smoothstep(0.99962, 0.99978, close) * 6 + pow(close, 1400) * 1.2);

                // The heaps: 360 degrees across, 31 up, the lowest 3 of them under the horizon
                float turn = atan2(way.x, way.z) / 6.2831853, up = (asin(clamp(way.y, -1, 1)) * 57.29578 + 3) / 30.94;
                if (up > 0 && up < 1)
                {
                    half4 h = tex2Dlod(_MainTex, float4(turn, up, 0, 0));
                    half3 lit = h.rgb * h.rgb * 1.35;
                    lit = lerp(lit, Day(float3(way.x, 0.03, way.z)), lerp(0.62, 0.22, smoothstep(0.1, 0.6, up)));
                    c = lerp(c, lit, h.a * smoothstep(0, 0.02, up));
                }
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
