// Beams, sparks, flames, dust, lines. ClaimGlow.cs builds the mesh from single points, and each camera turns them to face itself
// here, so both halves of a split screen can share it.
//   vertex = the point.  color.rgb = colour, color.a = how it is put up: 0 faces the camera, 0.5 runs along axis, 1 lies across axis
//   uv = where in the shape (-1..1), how bright, kind.  uv1 = axis, size
//   uv2 = seed; age (0..1), or for what runs along: metres from its beginning; how solid (0 adds light, 1 covers); metres along the whole of it
Shader "Arena/Claim Glow"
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
            #include "Claim.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 axis : TEXCOORD1; float4 more : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; float3 color : COLOR; float3 sun : TEXCOORD2; float3 world : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz, side, up, to = _WorldSpaceCameraPos - p;
                float far = length(to), size = v.axis.w;
                o.uv = v.uv;
                if (v.color.a < 0.25)
                {
                    side = UNITY_MATRIX_V[0].xyz; up = UNITY_MATRIX_V[1].xyz;
                    float turn = v.uv.w > 9.5 ? v.more.x * 40 + _ClaimSun.w * (3 + v.more.x * 5) : v.uv.w > 5.5 ? 0 : v.more.x * 6.283, s = sin(turn), c = cos(turn); // each its own way
                    float3 keep = side;
                    side = side * c + up * s; up = up * c - keep * s;
                    size = max(size, far * 0.0009);
                }
                else if (v.color.a < 0.75)
                {
                    up = normalize(v.axis.xyz + float3(0, 1e-5, 0));
                    side = cross(up, to);
                    side /= max(length(side), 1e-4);
                    up = 0; // the two ends are points of their own
                    float least = far * 0.0011; // never thinner than a pixel or so, but fainter then
                    o.uv.z *= lerp(1, saturate(size / least), v.more.z < 0.5 ? 0.6 : 0);
                    size = max(size, least);
                }
                else
                {
                    up = normalize(v.axis.xyz + float3(1e-5, 0, 0));
                    side = normalize(cross(up, abs(up.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0)));
                    up = cross(side, up);
                }
                p += (side * v.uv.x + up * v.uv.y) * size;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.more = v.more; o.color = v.color.rgb; o.world = p;
                o.sun = float3(dot(_ClaimSun.xyz, side), dot(_ClaimSun.xyz, up), dot(_ClaimSun.xyz, to / max(far, 1e-3)));
                // What is right in front of the eye thins out
                if (v.color.a < 0.25) o.uv.z *= smoothstep(0.3, 1.8, far / max(size, 0.4));
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 p = clamp(i.uv.xy, -1, 1); // with anti-aliasing the edges read a little past it, and pow() of less than nothing isn't a number
                float d = length(p), away = saturate(1 - d), kind = i.uv.w, seed = i.more.x, age = i.more.y, t = _ClaimSun.w, light, core = 0, shade = 1;
                if (kind < 0.5) light = away * away * (0.5 + 0.5 * away);                                      // 0 a soft ball
                else if (kind < 1.5)                                                                            // 1 a spark: a hot thread in a soft one, brightest at its head
                {
                    float x = abs(p.x), y = p.y * 0.5 + 0.5;
                    core = smoothstep(0.45, 0.05, x) * y;
                    light = (1 - x) * (1 - x) * y * smoothstep(1, 0.9, y) + core;
                }
                else if (kind < 2.5) { float r = (d - 0.86) * lerp(8, 26, age); light = exp(-r * r) * saturate((1 - d) * 14); }  // 2 a ring
                else if (kind < 3.5)                                                                            // 3 the cutter's beam
                {
                    float x = abs(p.x), along = i.more.w, waves = 0.78 + 0.22 * sin(along * 5 - t * 70) + 0.25 * (Noise(float2(along * 1.4 - t * 46, seed * 9)) - 0.5);
                    core = smoothstep(0.30, 0.10, x) * waves * 1.5;
                    light = pow(1 - x, 2.4) * waves + core * 0.6;
                }
                else if (kind < 4.5)                                                                            // 4 smoke and dust, with the sun on one side
                {
                    float puff = Heaps(p * 1.6 + seed * 31 + age * 0.5), more = Heaps(p * 3.4 - seed * 17 + age);
                    light = smoothstep(0.12, 0.72, away * 1.45 + (puff - 0.5) * 1.3);
                    float3 n = float3(p + (float2(puff, more) - 0.5) * 1.1, sqrt(saturate(1 - d * d)) * 0.8);
                    shade = 0.55 + 0.6 * dot(normalize(n), i.sun) + (more - 0.5) * 0.35;
                }
                else if (kind < 5.5)                                                                            // 5 a ball of fire that burns out from its rim
                {
                    float roll = Heaps(p * 2.1 + seed * 23 + float2(0, -age * 1.6)), body = away * 1.6 + (roll - 0.5) * 1.5;
                    light = smoothstep(0.1, 0.55, body);
                    core = smoothstep(0.35 + age * 0.9, 1.0 + age * 0.9, body + (1 - age) * 0.35);
                    float3 hot = lerp(Pick(i.color) * float3(0.95, 0.3, 0.3), Pick(i.color), saturate(core * 1.6));
                    hot = lerp(hot, float3(1, 0.95, 0.85), saturate(core * 2 - 1));
                    float burnt = smoothstep(0.35, 0.95, age + (0.5 - roll) * 0.7), a = saturate(light) * (1 - smoothstep(0.7, 1, age)) * i.uv.z;
                    half3 smoke = half3(0.05, 0.048, 0.05) * (0.6 + 0.8 * roll);
                    half3 c5 = lerp(hot * (0.8 + 1.9 * core), smoke, burnt);
                    return half4(Out(c5, 0).rgb * a, a * lerp(0.7, 1, burnt));
                }
                else if (kind < 6.5)                                                                            // 6 a glint: four points
                {
                    float star = saturate(1 - abs(p.x) * 18 * (abs(p.y) + 0.06)) * saturate(1 - abs(p.y)) + saturate(1 - abs(p.y) * 18 * (abs(p.x) + 0.06)) * saturate(1 - abs(p.x));
                    light = star * star + away * away * away * away * 1.5;
                }
                else if (kind < 7.5)                                                                            // 7 a line: braided, with a thread of the player's colour that runs to its owner
                {
                    float x = p.x, along = i.more.w, twist = 0.5 + 0.5 * sin(along * 11 + x * 2.2), pulse = pow(saturate(0.5 + 0.5 * sin(along * 2.4 + t * 9)), 6);
                    half round = sqrt(saturate(1 - x * x)), a = smoothstep(1, 0.8, abs(x));
                    half3 cable = lerp(half3(0.20, 0.205, 0.22), half3(0.50, 0.50, 0.52), twist) * (0.3 + 0.9 * saturate(i.sun.x * x + i.sun.z * round));
                    half3 c7 = cable + Pick(i.color) * (0.55 + 2.2 * pulse) * smoothstep(0.65, 0.1, abs(x)) * i.uv.z;
                    return half4(Out(Dust(c7, i.world, 0.5), 0).rgb * a, a);
                }
                else if (kind < 8.5)                                                                            // 8 drawing something in: arcs that run home
                {
                    float x = p.x, run = frac(i.more.y * 0.34 + t * 2.1 - x * x * 0.45);
                    light = smoothstep(0.55, 0.95, run) * smoothstep(1, 0.96, run) * smoothstep(1, 0.75, abs(x)) * 0.9 + pow(1 - abs(x), 3) * 0.10;
                    light *= smoothstep(-1, -0.6, p.y) * smoothstep(1, 0.8, p.y);
                }
                else if (kind < 9.5)                                                                            // 9 a flame out of a nozzle
                {
                    float y = p.y * 0.5 + 0.5, wide = (0.42 + 0.58 * sin(saturate(y * 1.6 + 0.12) * 3.1416)) * (1 - y * 0.75), x = abs(p.x) / max(wide, 0.05);
                    float lick = Noise(float2(p.x * 2 + seed * 7, y * 5 - t * 26));
                    light = saturate(1 - x) * (1 - y) * (0.7 + 0.6 * lick);
                    core = pow(saturate(1 - x * 1.5), 2) * pow(1 - y, 2.2) * 1.4;
                }
                else                                                                                            // 10 a splinter of rock
                {
                    float3 cut = abs(p.x * float3(1, 0.42, -0.55) + p.y * float3(0.2, 0.95, 0.8));
                    half a = step(max(cut.x * 1.25, max(cut.y * 1.4, cut.z * 1.3)), 0.72) * saturate(i.uv.z * 4);
                    half3 stone = Pick(i.color) * (SUNLIGHT * saturate(dot(normalize(float3(p * 1.3, 0.55)), i.sun)) + 0.22);
                    return half4(Out(stone, 0).rgb * a, a);
                }
                light *= i.uv.z;
                half3 c = Pick(i.color);
                if (i.more.z > 0.001) // it covers what is behind it
                {
                    half a = saturate(light) * i.more.z;
                    c *= SUNLIGHT * 0.55 * saturate(shade) + half3(0.16, 0.18, 0.24);
                    return half4(Out(c, 0).rgb * a, a);
                }
                c = c * light + core * i.uv.z * 0.6;
                half top = max(c.r, max(c.g, c.b));
                c /= 1 + top * 0.25;
                half4 shown = Out(c, 0);
                #ifdef UNITY_COLORSPACE_GAMMA
                shown.rgb *= 0.45 + 0.55 * saturate(top); // light adds up too fast once it has its gamma: less where it is faint
                #endif
                return half4(shown.rgb, saturate(max(shown.r, max(shown.g, shown.b)) * 0.55));
            }
            ENDCG
        }
    }
    Fallback Off
}
