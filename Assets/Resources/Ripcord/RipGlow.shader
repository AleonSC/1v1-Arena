// Everything made of light or dust. RipGlow.cs builds the mesh from single points; they are turned to face the camera here.
//   vertex = the point.  color.rgb = colour, color.a = how it is put up: 0 faces the camera, 0.5 is drawn out along axis, 1 lies across axis
//   uv = where in the shape (-1..1), how bright, kind.  uv1 = axis (for 1: straight out of it), size
//   uv2 = seed, age (0..1), how solid (0 adds light, 1 covers), the length over the width
Shader "Arena/Ripcord Glow"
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
            #include "Rip.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 axis : TEXCOORD1; float4 more : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; float3 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz, side, up;
                if (v.color.a < 0.25)
                {
                    // Turned a little, each its own way.
                    float s = sin(v.more.x * 6.283), c = cos(v.more.x * 6.283);
                    side = UNITY_MATRIX_V[0].xyz * c + UNITY_MATRIX_V[1].xyz * s;
                    up = UNITY_MATRIX_V[1].xyz * c - UNITY_MATRIX_V[0].xyz * s;
                }
                else if (v.color.a < 0.75)
                {
                    side = cross(normalize(v.axis.xyz + float3(0, 1e-5, 0)), _WorldSpaceCameraPos - p);
                    side /= max(length(side), 1e-4);
                    up = 0; // the two ends are points of their own
                }
                else
                {
                    float3 out_ = normalize(v.axis.xyz + float3(1e-5, 0, 0));
                    side = normalize(cross(out_, abs(out_.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0)));
                    up = cross(side, out_);
                }
                p += (side * v.uv.x + up * v.uv.y) * v.axis.w;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.uv = v.uv; o.more = v.more; o.color = v.color.rgb;
                return o;
            }

            float Cells(float2 p) // how near the edge of a six-sided cell: 0 in its middle, 1 on it
            {
                float2 s = float2(1, 1.7320508), a = (frac(p / s) - 0.5) * s, b = (frac(p / s + 0.5) - 0.5) * s;
                float2 g = abs(dot(a, a) < dot(b, b) ? a : b);
                return max(dot(g, s * 0.5), g.x) * 2;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv.xy;
                float d = length(p), away = saturate(1 - d), kind = i.uv.w, seed = i.more.x, age = i.more.y, t = _RipTime.x, light, core = 0;
                if (kind < 0.5) light = away * away * (0.5 + 0.5 * away);                                                     // 0 a soft ball
                else if (kind < 1.5)                                                                                            // 1 a spark, a streak: brightest at its head
                {
                    float x = 1 - abs(p.x), y = p.y * 0.5 + 0.5;
                    light = x * x * y; core = pow(x, 5) * y * y;
                }
                else if (kind < 2.5) { float r = (d - 0.86) * lerp(9, 26, age); light = exp(-r * r) * saturate((1 - d) * 14); } // 2 a ring
                else if (kind < 3.5) light = saturate(1 - abs(p.x)) * p.y * p.y;                                                // 3 a trail, from nothing to full
                else if (kind < 4.5)                                                                                            // 4 a gust: the curved front of it, torn
                {
                    float2 q = p * float2(1, 1.25) + float2(0, 0.55);
                    float r = length(q), front = r - 0.92, side = saturate(1 - abs(p.x) * 1.02);
                    float torn = Clouds(float2(p.x * 3.2 + seed * 17, r * 9 - t * 1.5));
                    light = smoothstep(-0.55, 0.0, front) * smoothstep(0.045, 0.0, front) * side * side * smoothstep(0.25, 0.75, torn + 0.3 * smoothstep(-0.2, 0, front)) * step(-0.55, p.y);
                    core = exp(-front * front * 900) * side * side * 0.8;
                }
                else if (kind < 5.5)                                                                                            // 5 dust, smoke
                {
                    float puff = Clouds(p * 1.7 + seed * 31 + age * 0.6);
                    light = smoothstep(0.15, 0.85, away * 1.35 + (puff - 0.55) * 1.25);
                }
                else if (kind < 6.5)                                                                                            // 6 a shell of cells
                {
                    float bulge = sqrt(saturate(1 - d * d)), rim = pow(saturate(1 - bulge), 1.6);
                    float2 q = p / (0.45 + 0.55 * bulge) * 3.1;
                    float cell = Cells(q + float2(0, t * 0.12)), line_ = smoothstep(0.80, 0.98, cell);
                    float wave = pow(0.5 + 0.5 * sin(p.y * 7 - t * 7), 4);
                    light = (rim * 1.25 + line_ * (0.32 + 0.7 * wave) + 0.06) * smoothstep(1, 0.985, d);
                }
                else                                                                                                            // 7 a glint: four points
                {
                    float star = saturate(1 - abs(p.x) * 22 * (abs(p.y) + 0.06)) * saturate(1 - abs(p.y)) + saturate(1 - abs(p.y) * 22 * (abs(p.x) + 0.06)) * saturate(1 - abs(p.x));
                    light = star * star + away * away * away * away * 1.5;
                }
                light *= i.uv.z;
                half3 c = Pick(i.color);
                if (i.more.z > 0.001) // it covers what is behind it
                {
                    half a = saturate(light) * i.more.z;
                    return float4(Out(c, 0).rgb * a, a);
                }
                c = c * light * 0.7 + core * i.uv.z * 0.4;
                // However much of it piles up it stays a colour: the brighter it is the less it lets through.
                half top = max(c.r, max(c.g, c.b));
                c /= 1 + top * 0.45;
                half4 shown = Out(c, 0);
                #ifdef UNITY_COLORSPACE_GAMMA
                shown.rgb *= 0.45 + 0.55 * saturate(top); // light adds up too fast once it has its gamma: less where it is faint
                #endif
                return float4(shown.rgb, saturate(max(shown.r, max(shown.g, shown.b)) * 0.6));
            }
            ENDCG
        }
    }
    Fallback Off
}
