// The fight's effects as if they were drawn: torn ink with hot light in it. Each is a flat card with a hard-edged shape worked out
// on it, no textures. SunderStorm.cs builds the mesh from points and each camera puts the cards up for itself here.
//   vertex = the point.  uv = where on the card (-1..1), which shape, seed
//   uv1, uv2 = how it lies:  uv1.w 0: uv1 and uv2 are its two axes
//                            1 facing the camera: uv1 = its radius, and how far its right and its upper edge are tipped away. uv2.x = turned by
//                            2 drawn out along uv1, which is how long it is too: uv2.x = half its width
//                            3 a ray in the camera's own plane: uv1 = angle, where it starts, how long. uv2.x = half its width
// Close to the eye they thin out, and so do those between the eye and a fighter further off: whoever plays has to see the other one.
//   uv2.w = whose inks.  uv3 = what the shape needs, see each.  uv4 = how full, and how many metres further off it counts as being
Shader "Arena/Sunder Storm"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+31" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Sunder.cginc"

            #define PI 3.14159265
            #define SETS 8
            float4 _SunderInk[SETS * 4]; // of each set: white heat, its colour, the same in the dark, and the shine round it. As the eye picked them.

            float4 _SunderHeart[2]; // where the two fighters are. w: 1, or 0 for one who needn't be seen

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 x : TEXCOORD1; float4 y : TEXCOORD2; float4 k : TEXCOORD3; float2 more : TEXCOORD4; };
            // What is the same all over a card mustn't be blended between its corners: the patterns hang on every last digit of it.
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 way : TEXCOORD1; nointerpolation float2 what : TEXCOORD2; nointerpolation float4 k : TEXCOORD3; nointerpolation float4 hot : TEXCOORD4; nointerpolation float3 mid : TEXCOORD5; nointerpolation float3 low : TEXCOORD6; nointerpolation float3 halo : TEXCOORD7; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz, right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz, look = -UNITY_MATRIX_V[2].xyz;
                float2 q = v.uv.xy;
                if (v.x.w < 0.5) p += v.x.xyz * q.x + v.y.xyz * q.y;
                else if (v.x.w < 1.5)
                {
                    float s = sin(v.y.x), c = cos(v.y.x);
                    float3 a = right + look * v.x.y, b = up + look * v.x.z;
                    p += ((a * c + b * s) * q.x + (b * c - a * s) * q.y) * v.x.x;
                }
                else if (v.x.w < 2.5)
                {
                    float3 side = cross(v.x.xyz, _WorldSpaceCameraPos - (p + v.x.xyz * 0.5));
                    p += v.x.xyz * (q.y * 0.5 + 0.5) + side / max(length(side), 1e-4) * (v.y.x * q.x);
                }
                else
                {
                    float s = sin(v.x.x), c = cos(v.x.x);
                    p += (right * c + up * s) * (v.x.y + v.x.z * (q.y * 0.5 + 0.5)) + (up * c - right * s) * (v.y.x * q.x);
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                // Behind or before something, without moving on the screen.
                float3 way = p - _WorldSpaceCameraPos;
                float far = length(way), push = max(v.more.y, -0.6 * far);
                if (push != 0 && o.pos.w > 0.01)
                {
                    float4 there = mul(UNITY_MATRIX_VP, float4(p + way / max(far, 1e-3) * push, 1));
                    if (there.w > 0.01) o.pos.z = there.z / there.w * o.pos.w;
                }
                o.uv = v.uv.xy; o.what = v.uv.zw; o.way = way; o.k = v.k;
                int set = (int)(v.y.w + 0.5) * 4;
                o.hot = float4(_SunderInk[set].rgb, v.more.x);
                o.mid = _SunderInk[set + 1].rgb; o.low = _SunderInk[set + 2].rgb; o.halo = _SunderInk[set + 3].rgb;
                return o;
            }

            static const float3 BLACK = float3(0.04, 0.012, 0.04), WHITE = float3(1, 1, 1);
            float Round(float a) { return a - 2 * PI * floor(a / (2 * PI)); }

            // How far inside a brush stroke bent round the middle: sharp at both ends, smooth on the inside, torn into feathers on the outside.
            float Stroke(float2 p, float r0, float at, float span, float thick, float teeth, float lean, float s)
            {
                float r = length(p), a = Round(atan2(p.y, p.x) - at + PI) - PI, u = a / span;
                float body = pow(saturate(1 - u * u), 0.8) * (1 - 0.45 * u), x = (u * 0.5 + 0.5) * teeth + (r - r0) / thick * lean, f = frac(x), h = Hash(float2(floor(x), s));
                return abs(u) >= 1 ? -1 : min(r0 + thick * body * (0.30 + (0.25 + 1.5 * h) * f * f) - r, r - (r0 - thick * body * 0.46));
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 q = i.uv;
                float4 k = i.k, o = 0;
                float3 hot = i.hot.rgb, mid = i.mid, low = i.low, halo = i.halo;
                float d = length(q), w = length(float2(ddx(q.x), ddy(q.x))) * 0.8 + 1e-5, t = _SunderSun.w, step12 = floor(fmod(t, 600) * 12), seed = i.what.y, kind = i.what.x, turn = atan2(q.y, q.x);

                [branch] if (kind < 0.5) // 0 black ink, torn, with a line of heat along its inside. k: radius, where, half its angle, how thick
                {
                    float s = Stroke(q, k.x, k.y, k.z, k.w, 9, 1.1, seed), s2 = Stroke(q, k.x * 0.93, k.y + k.z * 0.35, k.z * 0.6, k.w * 0.45, 6, 1.4, seed + 3), a = Hard(max(s, s2), w);
                    float u = (Round(turn - k.y + PI) - PI) / k.z, lip = saturate(1 - abs(u)), edge = d - (k.x - k.w * 0.42 * pow(saturate(1 - u * u), 0.8) * (1 - 0.45 * u));
                    o = float4(lerp(float3(0.030, 0.012, 0.030), low * 0.30, smoothstep(0.10, 0, edge) * lip) * a, a);
                }
                else if (kind < 1.5) // 1 a cut of light. k as above
                {
                    float a = Round(turn - k.y + PI) - PI, u = a / k.z, full = saturate(1 - u * u), body = k.w * pow(full, 1.2), off = abs(d - k.x - 0.25 * body), on = step(abs(u), 1);
                    float core = Hard(body * 0.5 - off, w) * on, rim = Hard(body - off, w) * on, glow = exp(-max(off - body, 0) * 26) * full * 0.5 * smoothstep(1, 0.94, d);
                    o = float4(mid * glow + lerp(mid, hot, core) * rim, rim);
                }
                else if (kind < 2.5) // 2 a big ring: dabs of a dry brush, side by side. k: radius, where it is fullest, how far round, how wide
                {
                    float a = Round(turn - k.y + PI) - PI, on = smoothstep(k.z, k.z * 0.72, abs(a)), across = (d - k.x) / k.w;
                    float lump = 0.62 + 0.38 * Noise(float2(a * 9 + seed, seed)), x = abs(across) / lump, hair = Noise(float2(a * 95, d * 5 + seed)), gap = smoothstep(0.16, 0.42, Noise(float2(a * 34 + seed, across * 0.7)));
                    float band = Hard(1 - x - hair * 0.22, w / k.w) * lerp(0.22, WHITE, gap), heat = smoothstep(0.75, 0.1, x) * smoothstep(0.35, 0.8, hair);
                    float3 c = lerp(low, mid, smoothstep(1, 0.35, x));
                    c = lerp(c, lerp(mid, hot, 0.45), heat * 0.7);
                    o = float4(c * band * 0.92 + mid * exp(-abs(across) * 1.5) * 0.42 * smoothstep(1, 0.9, d), band * 0.72) * on;
                }
                else if (kind < 3.5) // 3 lightning that runs round in a circle; drawn anew twelve times a second. k: radius, how wild, how thick, how much of it is there
                {
                    const float N = 15;
                    float x = (turn / (2 * PI) + 0.5) * N, n = floor(x), f = x - n, e = fmod(n + 1, N), z = step12 + seed * 7;
                    float h0 = Hash(float2(n, z)), h1 = Hash(float2(e, z)), fine = abs(frac(x * 3) - 0.5) * (Hash(float2(floor(x * 3), z)) - 0.5);
                    float off = abs(d - k.x - (lerp(h0, h1, f) - 0.5) * k.y - fine * k.y * 0.5), on = step(Hash(float2(n, floor(step12 / 3) + seed)), k.w);
                    float ray = Hard(k.z * (0.5 + 0.9 * abs(f - 0.5)) - off, w), light = ray + 0.0045 / (off + 0.006) * 0.55 * smoothstep(1, 0.9, d) * smoothstep(0.35, 0.05, off);
                    float3 c = (mid * light + hot * ray) * on;
                    for (int j = 0; j < 2; j++) // stars where it turns
                    {
                        float m = j == 0 ? n : e, h = j == 0 ? h0 : h1, a = (m / N - 0.5) * 2 * PI;
                        float2 p = (q - float2(cos(a), sin(a)) * (k.x + (h - 0.5) * k.y)) / (k.z * 13);
                        p = float2(p.x + p.y * 0.4, p.y - p.x * 0.4);
                        c += (hot + mid) * (Hard(0.09 - abs(p.x) * abs(p.y) * 3 - 0.09 * dot(p, p), 0.03) * k.w * step(0.62, Hash(float2(m, z + 5))));
                    }
                    o = float4(c, ray * on);
                }
                else if (kind < 4.5) // 4 the ball in the hands: blown out, licked by torn white fire, in a wide shine. k: its radius, how far the fire goes, spikes, turn
                {
                    float R = k.x, z = step12, fire = -1;
                    for (int j = 0; j < 3; j++) fire = max(fire, Stroke(q, R * (1.15 + 0.42 * j) * k.y, k.w + j * 2.3 + z * 0.21, 1.5 - 0.2 * j, R * (0.46 - 0.09 * j), 7, 1.2, floor(z / 2) + j * 5));
                    float x = (turn / (2 * PI) + 0.5) * 21, h = Hash(float2(floor(x), floor(z / 2) + 3)), side = abs(frac(x) - 0.5) * 2;
                    float spike = h > 0.80 ? min((R * (1 + k.z * h * h * 3.2) - d) * 0.10, d * 0.3) - side * d * 0.15 : -1; // few, and thin
                    float ball = R * (1 + 0.05 * sin(turn * 5 + z)) - d, in_ = max(max(ball, fire), spike), body = Hard(in_, w), rim = Hard(in_ + R * 0.13, w * 2);
                    float away = max(d - R, 0) / (1 - R), fade = smoothstep(1, 0.55, d);
                    float3 shine = halo * (exp(-away * 4.2) * 0.95 + exp(-away * 12) * 0.5) + mid * exp(-away * 6) * 0.22, white = 1;
                    float3 c = lerp(lerp(halo, mid, 0.10), white, body);
                    c = lerp(c, lerp(hot, white, 0.35), Hard(ball, w) * smoothstep(R * 0.25, 0, ball) * smoothstep(-0.3, 0.9, q.x / max(d, 1e-3)));
                    o = float4(lerp(shine * fade, c, rim), max(rim, 0.25 * exp(-away * 5) * fade));
                }
                else if (kind < 5.5) // 5 a streak, thin at both ends, its head at +y. k.x: 1 is white inside
                {
                    float y = q.y * 0.5 + 0.5, s = pow(saturate(y * 1.05), 1.4) * pow(saturate((1 - y) * 9), 0.6) - abs(q.x), a = Hard(s, max(w, 0.08));
                    o = float4(lerp(mid, hot, Hard(s - 0.45, 0.2) * k.x) * a, a * 0.8);
                }
                else if (kind < 6.5) // 6 the beam. y runs along it. k: length over width, -, how wide it is open
                {
                    float along = (q.y * 0.5 + 0.5) * k.x, x = abs(q.x) / max(k.z, 0.01), side = q.x > 0 ? 1 : -1, run = along - t * 26;
                    float u = run * 0.42 + x * 0.8 + side * 3.3, f = frac(u), h = Hash(float2(floor(u), side + seed)); // barbs, swept back
                    float u2 = run * 0.85 + x * 1.3 + side * 7.1, f2 = frac(u2), h2 = Hash(float2(floor(u2), side + 9));
                    float open = smoothstep(0, 1.2, along) * 0.5 + 0.5, ends = smoothstep(0, 0.6, k.x - along), e = 0.03 + w;
                    float white = (0.20 + 0.12 * h2 * (1 - f2)) * open, color = (0.40 + 0.30 * h * (1 - f)) * open, dark = (0.56 + 0.62 * h2 * (1 - f2) * (0.4 + h)) * open;
                    float A = Hard(dark - x, e), B = Hard(color - x, e), C = Hard(white - x, e), vein = smoothstep(0.62, 0.70, Noise(float2(q.x * 7 + seed, run * 0.35)));
                    float3 c = lerp(BLACK, lerp(mid, low, smoothstep(0.35, 0.7, x)), B);
                    c = lerp(c, hot, B * (1 - C) * vein); c = lerp(c, WHITE, C);
                    float glow = exp(-max(x - color, 0) * 3.2) * smoothstep(1, 0.8, abs(q.x)) * 0.5;
                    o = float4(c * A + lerp(mid, halo, 0.5) * glow * (1 - A * 0.6), A) * ends;
                }
                else if (kind < 7.5) // 7 where something lands: a star of white, colour and ink. k: how far open
                {
                    float x = (turn / (2 * PI) + 0.5) * 23, z = floor(step12 / 2) + seed, side = abs(frac(x) - 0.5) * 2, h = Hash(float2(floor(x), z));
                    float base = k.x * (0.30 + 0.70 * h * h), A = Hard(base * (1 - side * 0.85) - d, w), B = Hard(base * 0.78 * (1 - side * 0.9) - d, w), C = Hard(k.x * (0.20 + 0.34 * h) * (1 - side * 0.5) - d, w);
                    float3 c = lerp(lerp(BLACK, lerp(low, mid, h), B), WHITE, C);
                    float far = saturate(1 - d);
                    o = float4(c * A + lerp(mid, halo, 0.35) * far * far * 0.8 * k.x, A);
                }
                else if (kind < 8.5) // 8 the guard: a pane of cells in a torn rim. k: how pressed it is, how far the last blow's wave has got
                {
                    float2 p = q / sqrt(max(1.35 - d * d, 0.2)) * 5.5, r = float2(1, 1.7320508), m = r * 0.5, a1 = p - r * floor(p / r) - m, b1 = p - m - r * floor((p - m) / r) - m, g = dot(a1, a1) < dot(b1, b1) ? a1 : b1, ab = abs(g);
                    float e = 0.5 - max(dot(ab, float2(0.5, 0.8660254)), ab.x), h = Hash(floor((p - g) * 3 + 0.5) + floor(step12 / 2)), in_ = Hard(0.78 - d, w);
                    float wave = exp(-(d - k.y) * (d - k.y) * 49) * (k.y < 0.95 ? 1 : 0), press = k.x, lit = saturate(wave + press * (0.95 - d) * 0.75);
                    float edge = Hard(0.045 + 0.035 * lit - e, 0.03), cell = step(1 - 0.75 * lit, h);
                    float3 c = mid * (0.10 + 0.35 * d * d) + mid * edge * (0.45 + 0.9 * lit) + lerp(mid, hot, 0.55) * cell * 0.55 * lit;
                    float x = (turn / (2 * PI) + 0.5) * 26 + step12 * 0.22 - d * 6, f = frac(x), n = Hash(float2(floor(x - 26 * floor(x / 26)), 4)), far = 0.80 + (0.03 + 0.17 * n * (0.35 + press)) * f * f;
                    float torn = Hard(far - d, w) * Hard(d - 0.755, w), rim = Hard(0.016 + 0.012 * press - abs(d - 0.775), w);
                    c = lerp(lerp(c * in_, mid, torn), hot, rim);
                    o = float4(c + mid * exp(-abs(d - 0.78) * 16) * 0.45 * smoothstep(1, 0.9, d), max(max(torn, rim), in_ * (0.16 + 0.5 * cell * lit + 0.4 * edge)));
                }
                else if (kind < 9.5) // 9 a splash torn off whatever is pushed aside: wide at its foot, its point at +y. k.x: length over width
                {
                    float y = q.y * 0.5 + 0.5, x = abs(q.x), side = q.x > 0 ? 1 : -1, u = (y * k.x - t * 13) * 0.55 + x * 1.1 + side * 3.3 + seed * 7, f = frac(u), h = Hash(float2(floor(u), side + seed));
                    float body = pow(saturate(1 - y), 0.8) * smoothstep(0, 0.10, y), e = w + 0.02;
                    float A = Hard((0.52 + 0.48 * h * (1 - f)) * body - x, e), B = Hard((0.36 + 0.36 * h * (1 - f)) * body - x, e), C = Hard(0.24 * body * (1 - y * 1.3) - x, e) * step(0.001, body);
                    A *= step(0.001, body);
                    o = float4(lerp(lerp(BLACK, lerp(mid, low, smoothstep(0.1, 0.8, y)), B), hot, C) * A, A);
                }
                else if (kind < 10.5) // 10 the fire round a body: ink outside, colour, a white-hot edge, and hollow within. k.x: 0 tongues of fire, 1 curling water. k.y: how wild. k.z: how much of it can be seen through, the ink and the inside first
                {
                    float y = q.y * 0.5 + 0.5, sway = (Noise(float2(y * 2.6 - t * 3.6, seed)) - 0.5) * 0.55 * y * y, x0 = q.x + sway, x = abs(x0), side = x0 > 0 ? 1 : -1;
                    float wide = (0.20 + 0.44 * sqrt(saturate(y * 3.4))) * pow(saturate(1 - y), 0.62) * 1.25 * smoothstep(0, 0.05, y);
                    float u = y * lerp(3.6, 2.8, k.x) - x * lerp(3.6, 3.4, k.x) - t * lerp(2.6, 1.9, k.x) + side * 2.7 + seed, f = frac(u), h = Hash(float2(floor(u), side + seed));
                    float torn = ((0.22 + 0.62 * h) * pow(f, 1.7) + 0.10 * Noise(float2(y * 9 - t * 7, side * 4 + seed))) * (0.5 + 0.6 * k.y) * smoothstep(0.02, 0.25, y) * lerp(1, 0.5, smoothstep(0.35, 0.95, y));
                    float e = w * 1.5, s = wide * (0.62 + torn) - x, near = 0.35 + 0.65 * smoothstep(0, 0.3, wide);
                    float A = Hard(s + 0.075 * near, e), B = Hard(s, e), C = Hard(s - 0.085 * near, e), D = Hard(s - 0.115 * near, e), wisp = smoothstep(0.60, 0.78, Noise(float2(x0 * 11 + seed, y * 2.2 - t * 5)));
                    float3 c = lerp(lerp(float3(0.035, 0.012, 0.035), lerp(low, mid, 0.35 + 0.65 * y), B), hot, C), in_ = lerp(mid, halo, 0.35) * (0.30 + 0.25 * (1 - y)) + mid * wisp * 0.45;
                    float solid = A * lerp(1 - 0.85 * k.z, WHITE, B * (1 - 0.45 * k.z)), thin = 1 - 0.75 * k.z;
                    o = float4(lerp(c * solid, in_ * thin, D), lerp(solid, (0.22 + 0.25 * wisp) * thin, D)) * smoothstep(1, 0.96, y);
                }
                else if (kind < 11.5) // 11 a splinter of rock, hot along the side that is turned to the light. k.x: where that is
                {
                    float s = 9, s2 = 9;
                    for (int j = 0; j < 5; j++)
                    {
                        float a = j * 1.2566 + Hash(float2(j, seed)) * 0.9, v = 0.38 + 0.5 * Hash(float2(j + 7, seed)) - dot(q, float2(cos(a), sin(a)));
                        s = min(s, v); if (cos(a - k.x) > 0.1) s2 = min(s2, v);
                    }
                    float A = Hard(s, w * 1.5);
                    o = float4(lerp(float3(0.05, 0.025, 0.055), lerp(mid, hot, Hard(0.05 - s2, w * 1.5)), Hard(0.13 - s2, w * 1.5)) * A, A);
                }
                else if (kind > 13.5) // 14 what is on the other side of the gate: strokes that wind inwards to something too bright to see
                {
                    float wind = turn + 1.9 * log(max(d, 0.02)) + t * 0.22, n = Noise(float2(cos(wind), sin(wind)) * 2.6 + 9) * 0.55 + Noise(float2(cos(wind) * 7 + sin(wind) * 5, d * 7 - t * 0.5)) * 0.45, x = n + (1 - d) * 0.40 - 0.50;
                    float A = Hard(1 - d - 0.05 * Noise(float2(turn * 6 + 20, t * 0.8)), w);
                    float3 c = low * 0.30;
                    c = lerp(c, low, Hard(x - 0.05, 0.015)); c = lerp(c, mid, Hard(x - 0.20, 0.015)); c = lerp(c, hot, Hard(x - 0.36, 0.015)); c = lerp(c, WHITE, Hard(x - 0.54, 0.015)) * 0.86;
                    float2 s = q * 9 + float2(t * 0.1, 0), n2 = floor(s), f = s - n2 - 0.5 - (float2(Hash(n2 + 4), Hash(n2 + 8)) - 0.5) * 0.7;
                    c += Hard(0.05 - abs(f.x) * abs(f.y) * 5 - 0.3 * dot(f, f), 0.02) * step(0.80, Hash(n2)) * step(0.35, d);
                    o = float4(c * A, A);
                }
                else if (kind > 12.5) // 13 a small sun: white, licked by torn fire. It goes half way to the edge of the card
                {
                    const float R = 0.5;
                    float fire = -1;
                    for (int j = 0; j < 5; j++) fire = max(fire, Stroke(q, R * (1.02 + 0.10 * j), j * 1.37 + t * (0.10 + 0.03 * j) * (j % 2 == 0 ? 1 : -1), 1.1 - 0.1 * j, 0.19 - 0.02 * j, 7, 1.1, j * 5));
                    float ball = R * (1 + 0.012 * sin(turn * 9 + t * 2)) - d, in_ = max(ball, fire), A = Hard(in_ + 0.018, w), boil = Clouds(q * 6 + float2(t * 0.10, t * 0.04)) + 0.45 * (1 - d * 2);
                    float3 face = lerp(lerp(low, mid, 0.55), mid, Hard(boil - 0.50, 0.02));
                    face = lerp(face, lerp(mid, hot, 0.6), Hard(boil - 0.68, 0.02)); face = lerp(face, hot, Hard(boil - 0.86, 0.02));
                    float3 c = lerp(low * 0.25, mid, Hard(in_, w));
                    c = lerp(c, face, Hard(ball - 0.012, w)); c = lerp(c, hot, Hard(fire - 0.035, w) * (1 - Hard(ball, w))); c = lerp(c, hot, Hard(0.010 - abs(ball - 0.006), w));
                    o = float4(c * A + mid * (exp(-max(d - R, 0) * 6) * smoothstep(1, 0.72, d) * 0.75) * (1 - A), A);
                }
                else // 12 an explosion: lumps of white heat that turn to colour, then to ink, and fall apart. k: radius, age (0 to 1)
                {
                    float2 n = q / max(d, 0.001);
                    float u = k.y, lump = Clouds(n * 2.1 + seed * 3.7 + u * 0.5), b0 = frac((turn / (2 * PI) + 0.5) * 13 + Noise(n * 3 + seed) * 1.6) * 2 - 1, puff = sqrt(saturate(1 - b0 * b0)), r = k.x * (0.56 + 0.34 * lump + 0.13 * puff);
                    float x = (turn / (2 * PI) + 0.5) * 19 + d * 2.4 + seed, f = frac(x), h = Hash(float2(floor(x - 19 * floor(x / 19)), seed));
                    r += k.x * 0.16 * h * f * f * (1 - u);
                    float in_ = r - d, v = in_ / k.x + (Clouds(q * 2.72 / k.x + seed * 5 - u) - 0.50) * 0.85, left = Clouds(q * 4.2 + seed * 2 + u) - lerp(0.10, 0.84, u * u) + (1 - u) * 0.25, e = w * 4;
                    float A = Hard(min(in_, left * 0.35), w), B = Hard(min(in_ - 0.035, left * 0.35 - 0.012), w);
                    float3 c = float3(0.040, 0.014, 0.040);
                    c = lerp(c, low * 0.55, Hard(v + 0.08 - u * 0.55, e) * B); c = lerp(c, mid, Hard(v - 0.04 - u * 0.72, e) * B); c = lerp(c, hot, Hard(v - 0.17 - u * 0.95, e) * B); c = lerp(c, WHITE, Hard(v - 0.27 - u * 1.6, e) * B);
                    o = float4(c * A + lerp(mid, halo, 0.4) * (exp(-max(d - r, 0) * 7) * smoothstep(1, 0.7, d) * 0.55 * (1 - u) * (1 - u)) * (1 - A), A);
                }

                float far = length(i.way), clear = smoothstep(0.7, 2.6, far);
                if (abs(kind - 6.5) > 1 && kind < 11.5) // not the beam, a blow or an explosion
                    for (int n = 0; n < 2; n++)
                    {
                        float3 to = _SunderHeart[n].xyz - _WorldSpaceCameraPos;
                        float before = smoothstep(1.8, 3.2, length(to) - far) * _SunderHeart[n].w;
                        clear *= 1 - 0.86 * before * smoothstep(1.9, 1.0, length(cross(to, i.way)) / max(far, 1e-3));
                    }
                o *= i.hot.a * clear;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.rgb = Pick(o.rgb);
                #endif
                return o;
            }
            ENDCG
        }
    }
    Fallback Off
}
