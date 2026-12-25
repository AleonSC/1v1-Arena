// Everything made of light, smoke or spray. SunderGlow.cs builds the mesh from single points, and each camera turns them
// to face itself here, so both halves of a split screen can share it.
//   vertex = the point.  color.rgb = colour, color.a = how it is put up: 0 faces the camera, 0.5 is drawn out along axis, 1 lies across axis
//   uv = where in the shape (-1..1), how bright, kind.  uv1 = axis (for 1: to the other end), size
//   uv2 = seed, age (0..1), how solid (0 adds light, 1 covers), the length over the width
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
                float3 p = v.vertex.xyz, side, up;
                if (v.color.a < 0.25) { side = UNITY_MATRIX_V[0].xyz; up = UNITY_MATRIX_V[1].xyz; }
                else if (v.color.a < 0.75)
                {
                    up = normalize(v.axis.xyz + float3(0, 1e-5, 0));
                    side = cross(up, _WorldSpaceCameraPos - p);
                    side /= max(length(side), 1e-4);
                    up *= 0; // the two ends are points of their own
                }
                else
                {
                    up = normalize(v.axis.xyz + float3(1e-5, 0, 0));
                    side = normalize(cross(up, abs(up.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0)));
                    up = cross(side, up);
                }
                if (v.color.a < 0.25) // turned a little, each its own way
                {
                    float s = sin(v.more.x * 6.283), c = cos(v.more.x * 6.283);
                    float3 keep = side;
                    side = side * c + up * s; up = up * c - keep * s;
                }
                p += (side * v.uv.x + up * v.uv.y) * v.axis.w;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.uv = v.uv; o.more = v.more; o.color = v.color.rgb;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv.xy;
                float d = length(p), away = saturate(1 - d), kind = i.uv.w, seed = i.more.x, age = i.more.y, t = _SunderSun.w, light, core = 0;
                if (kind < 0.5) light = away * away * (0.5 + 0.5 * away);                                                            // 0 a soft ball
                else if (kind < 1.5)                                                                                                  // 1 a beam, running
                {
                    float x = abs(p.x), run = Clouds(float2(p.x * 1.6 + seed * 9, p.y * i.more.w * 0.5 - t * 9));
                    float edge = 0.78 + 0.22 * run;
                    core = smoothstep(edge * 0.46, edge * 0.12, x);
                    light = smoothstep(1, edge * 0.45, x) * (0.45 + 0.75 * run) + core * 0.5;
                    float end = saturate((1 - abs(p.y)) * i.more.w * 1.8); // round at its ends
                    light *= end; core *= end;
                }
                else if (kind < 2.5) { float r = (d - 0.86) * lerp(11, 30, age); light = exp(-r * r) * saturate((1 - d) * 14); }         // 2 a ring
                else if (kind < 3.5) light = saturate(1 - abs(p.x)) * p.y * p.y;                                                       // 3 a trail, from nothing to full
                else if (kind < 4.5)                                                                                                  // 4 a flame round a body
                {
                    float y = p.y * 0.5 + 0.5, lick = Clouds(float2(p.x * 2.2 + seed * 13, y * 2.4 - t * 3.4)), tall = Noise(float2(p.x * 5 + seed * 7, t * 5));
                    float wide = (0.30 + 0.62 * sqrt(saturate(y * 3.2))) * (1 - pow(saturate(y), 1.5) * (0.62 + 0.35 * tall));
                    float x = abs(p.x) + (lick - 0.5) * 0.42 * y;
                    float inside = saturate(x / max(wide, 0.02));
                    light = smoothstep(1, 0.72, inside) * pow(inside, 2.2) * smoothstep(0, 0.10, y) * smoothstep(1, 0.7, y) * (0.55 + 0.9 * lick);
                }
                else if (kind < 5.5)                                                                                                  // 5 the same for water: ribbons going round
                {
                    float y = p.y * 0.5 + 0.5, wide = 0.34 + 0.42 * sin(saturate(y) * 3.0), x = p.x / max(wide, 0.05);
                    float turn = asin(clamp(x, -1, 1)), band = sin(turn * 2 + y * 13 - t * 6.5 + seed * 6), other = sin(-turn * 3 + y * 9 - t * 4.2);
                    light = (smoothstep(0.86, 1, band) + 0.55 * smoothstep(0.9, 1, other)) * step(abs(x), 1) + 0.5 * smoothstep(0.8, 0.98, abs(x)) * step(abs(x), 1);
                    light *= smoothstep(0, 0.16, y) * smoothstep(1, 0.55, y);
                }
                else if (kind < 6.5)                                                                                                  // 6 smoke, spray, dust
                {
                    float puff = Clouds(p * 1.7 + seed * 31 + age * 0.6);
                    light = smoothstep(0.15, 0.85, away * 1.35 + (puff - 0.55) * 1.25);
                }
                else if (kind < 7.5) light = pow(away, 1.5) * 0.25 + smoothstep(0.75, 0.97, d) * smoothstep(1, 0.985, d) + 0.6 * pow(saturate(1 - abs(d - 0.8) * 5), 2) * Clouds(p * 3 + t);  // 7 a bubble
                else if (kind < 8.5)                                                                                                  // 8 arms of a whirlpool
                {
                    float turn = atan2(p.y, p.x), arm = sin(turn * 3 + 9 * sqrt(d) + t * 9 + seed * 6);
                    light = smoothstep(0.2, 1, arm) * smoothstep(1, 0.75, d) * smoothstep(0.05, 0.3, d) * (0.5 + 0.8 * Clouds(p * 4 + t));
                }
                else                                                                                                                  // 9 a glint: four points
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
                c = c * light * 0.6 + core * i.uv.z * 0.34;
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
