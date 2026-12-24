// Sparks, rings, trails and beams: every one is a quad in one mesh (see HockeyFx.cs).
//   texcoord0: the spot on the quad (-1 to 1), which shape, and a number for it;  texcoord1: colour, brighter than 1 if need be
Shader "Arena/HockeyFx"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Hockey.cginc"

            struct appdata { float4 vertex : POSITION; float4 at : TEXCOORD0; float4 color : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 at : TEXCOORD0; float4 color : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.at = v.at;
                float over = max(1, max(v.color.r, max(v.color.g, v.color.b))); // brighter than a colour can be, in the same colour
                o.color = float4(Pick(v.color.rgb / over) * over, v.color.a);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float2 p = i.at.xy;
                float r = length(p), k;
                if (i.at.z < 0.5) { k = saturate(1 - r); k = k * k * (0.6 + 1.6 * k * k); }                              // a soft spark
                else if (i.at.z < 1.5) { float d = (r - 0.88) / max(i.at.w * 0.6, 0.01); k = exp(-d * d) * step(r, 1) * 0.7; } // a ring
                else if (i.at.z < 2.5) { float y = abs(p.y); k = pow(saturate(1 - y), 2) * (0.35 + 1.3 * pow(saturate(1 - y), 6)) * lerp(1, saturate(0.5 + p.x * 0.5), i.at.w); } // a streak
                else if (i.at.z < 3.5) { k = pow(saturate(1 - abs(p.x)), 1.5) * pow(saturate(0.5 - p.y * 0.5), 1.6); }    // a beam, from its foot up
                else k = step(max(abs(p.x), abs(p.y)), 0.98);                                                           // a scrap of paper
                half3 c = i.color.rgb * i.color.a * k;
                return Over(c / (1 + 0.35 * max(c.r, max(c.g, c.b))), 0, 0.04); // however bright, it keeps its colour
            }
            ENDCG
        }
    }
}
