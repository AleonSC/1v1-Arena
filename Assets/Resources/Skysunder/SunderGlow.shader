// Smoke, dust, spray, and the ribbons behind hands and feet. SunderGlow.cs builds the mesh from single points, and each camera turns
// them to face itself here.
//   vertex = the point.  color = colour
//   uv = where in the shape (-1..1), how bright, kind: 0 a ribbon, 1 a cloud.  uv1 = which way a ribbon runs there, size
//   uv2 = seed, age (0..1), how solid a cloud is
Shader "Arena/Sunder Glow"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+30" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Sunder.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 axis : TEXCOORD1; float4 more : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; float3 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz;
                if (v.uv.w < 0.5) // its two ends are points of their own
                {
                    float3 side = cross(v.axis.xyz, _WorldSpaceCameraPos - p);
                    p += side / max(length(side), 1e-4) * (v.uv.x * v.axis.w);
                }
                else // turned a little, each its own way
                {
                    float s = sin(v.more.x * 6.283), c = cos(v.more.x * 6.283);
                    float3 side = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                    p += ((side * c + up * s) * v.uv.x + (up * c - side * s) * v.uv.y) * v.axis.w;
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.uv = v.uv; o.more = v.more; o.color = v.color.rgb;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv.xy;
                if (i.uv.w > 0.5)
                {
                    float puff = Clouds(p * 1.7 + i.more.x * 31 + i.more.y * 0.6), away = saturate(1 - length(p));
                    half a = saturate(smoothstep(0.15, 0.85, away * 1.35 + (puff - 0.55) * 1.25) * i.uv.z) * i.more.z;
                    return float4(Out(Pick(i.color), 0).rgb * a, a);
                }
                half3 c = Pick(i.color) * (saturate(1 - abs(p.x)) * p.y * p.y * i.uv.z * 0.6); // from nothing to full
                // However much of it piles up it stays a colour: the brighter it is the less it lets through, and it never gets far past white.
                half top = max(c.r, max(c.g, c.b));
                c /= 1 + top * 0.55;
                half4 shown = Out(c, 0);
                #ifdef UNITY_COLORSPACE_GAMMA
                shown.rgb *= 0.45 + 0.55 * saturate(top); // light adds up too fast once it has its gamma: less where it is faint
                #endif
                return float4(shown.rgb, saturate(max(shown.r, max(shown.g, shown.b)) * 0.7));
            }
            ENDCG
        }
    }
    Fallback Off
}
