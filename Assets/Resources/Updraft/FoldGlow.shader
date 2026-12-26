// Everything made of light, air or dust: wind you can see, the planes' trails, steam, sparks. FoldAir.cs builds the mesh.
//   vertex = a point. axis = the way it is drawn out (0: it faces the camera), w = half its width
//   uv = across and along (-1..1), kind, a number of its own. color = colour, and how strong
//   kind 0 a soft ball  1 a streak of wind  2 a trail  3 steam  4 a ring lying flat  5 a dot with an edge
Shader "Arena/Updraft Glow"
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
            #include "Fold.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 axis : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; half4 color : COLOR; float far : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz;
                float far = length(_WorldSpaceCameraPos - p), wide = v.axis.w;
                if (v.uv.z > 3.5 && v.uv.z < 4.5) p += float3(v.uv.x, 0, v.uv.y) * wide;
                else if (dot(v.axis.xyz, v.axis.xyz) < 1e-6) p += (UNITY_MATRIX_V[0].xyz * v.uv.x + UNITY_MATRIX_V[1].xyz * v.uv.y) * wide;
                else
                {
                    float3 side = cross(normalize(v.axis.xyz), _WorldSpaceCameraPos - p);
                    // Never thinner than the screen can show.
                    p += side / max(length(side), 1e-4) * (v.uv.x * max(wide, far * 0.0011));
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.uv = v.uv; o.color = v.color; o.far = far;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv.xy;
                float d = length(p), kind = i.uv.z, away = saturate(1 - d), a, covers = 0;
                if (kind < 0.5) a = away * away;
                else if (kind < 1.5) { float x = 1 - abs(p.x), y = p.y * 0.5 + 0.5; a = x * y * y * smoothstep(1, 0.92, y); }
                else if (kind < 2.5) { a = smoothstep(1, 0.35, abs(p.x)); covers = 0.75; }
                else if (kind < 3.5) { a = smoothstep(0.1, 0.9, away * 1.3 + (Clouds(p * 1.5 + i.uv.w * 31 + _FoldTime.x * 0.1) - 0.55) * 1.2); covers = 0.5; }
                else if (kind < 4.5) { float r = (d - 0.9) * 14; a = exp(-r * r) + 0.12 * saturate(1 - d); }
                else { a = smoothstep(1, 0.8, d); covers = 0.9; }
                a *= i.color.a * smoothstep(0.3, 1.2, i.far);
                half3 c = Out(Pick(i.color.rgb), 1).rgb;
                return float4(c * a, saturate(a) * covers);
            }
            ENDCG
        }
    }
    Fallback Off
}
