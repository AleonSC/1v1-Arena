// The void, on the inside of a big ball: flat washes of cloud with torn edges, stars, and the one great thing that hangs in the sky
// of this stage. Drawn after everything solid, so that it is only worked out where it can be seen.
Shader "Arena/Sunder Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+450" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Sunder.cginc"

            #define PI 3.14159265

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, vertex).xyz + _WorldSpaceCameraPos; // it goes along with the eye
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.way = world - _WorldSpaceCameraPos;
                return o;
            }

            float2 Spun(float2 p, float by) { float c = cos(by), s = sin(by); return float2(p.x * c - p.y * s, p.x * s + p.y * c); }

            // A line of light where one wash lies over the next.
            float3 Nebula(float3 w)
            {
                float seed = _SunderStage.y, t = _SunderSun.w * 0.006;
                float band = 1 - abs(dot(w, normalize(float3(0.35 * sin(seed * 2.1 + 1.5), 0.8, 0.5 * cos(seed * 1.7))))) * 1.25;
                float3 q = w * 2.1 + float3(t, 0, t * 0.6) + seed * 7.3, bend = float3(N3(q * 1.3), N3(q * 1.3 + 7), N3(q * 1.3 + 13)) - 0.5;
                float n = F3(q * float3(1, 1.9, 1) + bend * 2.2) + band * 0.30 - 0.13 + (N3(w * float3(26, 90, 26)) - 0.5) * 0.05;
                const float px = 0.006;
                float3 c = lerp(DEEP, lerp(DEEP, CLOUD, 0.45), Hard(n - 0.42, px));
                c = lerp(c, CLOUD, Hard(n - 0.55, px)); c = lerp(c, lerp(CLOUD, RIM, 0.55), Hard(n - 0.655, px));
                float lip = Hard(n - 0.55, px) * Hard(0.567 - n, px) + Hard(n - 0.655, px) * Hard(0.668 - n, px);
                c = lerp(c, RIM, lip * smoothstep(0.35, 0.7, N3(w * 9 + 3)));
                return lerp(c, DEEP * 0.5, Hard(0.30 - n, px) * 0.8);
            }

            float3 Stars(float3 w)
            {
                float3 c = 0, a = abs(w);
                float2 flat_; float face;
                if (a.x > a.y && a.x > a.z) { flat_ = w.yz / a.x; face = w.x > 0 ? 1 : 2; }
                else if (a.y > a.z) { flat_ = w.xz / a.y; face = w.y > 0 ? 3 : 4; }
                else { flat_ = w.xy / a.z; face = w.z > 0 ? 5 : 6; }
                float many = N3(w * 4 + 31 + _SunderStage.y * 5);
                for (int k = 0; k < 3; k++)
                {
                    float2 p = flat_ * (k == 0 ? 65 : k == 1 ? 31 : 10.5), i = floor(p), f = p - i - 0.5;
                    float h = Hash(i + face * 37 + k * 11);
                    if (h < (k == 2 ? 0.91 : lerp(0.97, 0.74, smoothstep(0.35, 0.7, many)))) continue;
                    f -= (float2(Hash(i + 3 + face), Hash(i + 9 + face)) - 0.5) * 0.5;
                    float d = length(f), m = frac(h * 91);
                    if (k < 2) c += Hard(0.05 + 0.09 * m - d, 0.03) * lerp(float3(0.55, 0.6, 0.8), 1, m) * (0.35 + 0.65 * m);
                    else
                    {
                        float s = 0.05 - abs(f.x) * abs(f.y) * 7 - 0.44 * dot(f, f), beat = 0.7 + 0.3 * sin(_SunderSun.w * (1 + m * 2) + m * 40);
                        c += (Hard(s - 0.03, 0.012) * step(d, 0.42) + Hard(0.05 - d, 0.02)) * beat * lerp(HOT, 1, 0.5);
                    }
                }
                return c;
            }

            // Strokes of a dry brush along a ring: hot inside, ink at the edges. r: 0 inside to 1 outside, a: the angle.
            float4 Brush(float r, float a, float s)
            {
                float2 o = float2(cos(a), sin(a));
                float v = N3(float3(o * 1.7, r * 9 + s)) * 0.62 + N3(float3(o * 4.5, r * 34 + s)) * 0.38, x = v + sin(PI * saturate(r)) * 0.75 - 0.62;
                float3 c = lerp(DEEP * 0.35, LOW, Hard(x - 0.10, 0.02));
                c = lerp(c, MID, Hard(x - 0.24 - 0.25 * r, 0.02)); c = lerp(c, HOT, Hard(x - 0.44 - 0.30 * r, 0.02));
                return float4(c, Hard(x + 0.02, 0.02) * step(0, r) * step(r, 1));
            }

            void Over(inout float4 o, float4 b) { o = float4(lerp(o.rgb, b.rgb, b.a), max(o.a, b.a)); }

            float4 Hole(float2 p)
            {
                p = Spun(p, 0.30);
                float d = length(p), t = _SunderSun.w * 0.10;
                float2 e = float2(p.x, p.y * 4.4);
                float4 disc = Brush((length(e) - 1.35) / 2.7, atan2(e.y, e.x) + t, 1), o = float4(MID * (exp(-max(d - 1, 0) * 1.7) * 0.22), 0);
                if (p.y > 0) Over(o, disc);
                float4 back = Brush((d - 1.02) / 0.62, atan2(p.y, p.x) - t, 5); // the far side, bent up over the top
                back.a *= smoothstep(-0.9, 0.1, p.y);
                Over(o, back);
                Over(o, float4(0.002, 0.001, 0.004, Hard(1 - d, 0.008)));
                Over(o, float4(HOT, Hard(0.022 - abs(d - 1.015), 0.008)));
                if (p.y <= 0) Over(o, disc);
                return o;
            }

            // A ball at c: how far off it is hit, or less than nought, and where on it.
            float Ball(float3 w, float3 c, float r, out float3 at)
            {
                float b = dot(w, c), d = b * b - dot(c, c) + r * r, t = b - sqrt(max(d, 0));
                at = w * t - c;
                return d < 0 || b < 0 ? -1 : t;
            }

            float3 Crust(float3 n, float3 base)
            {
                float3 sun = _SunderSun.xyz;
                float l = dot(n, sun) + (F3(n * 3.5) - 0.5) * 0.38, lit = Hard(l - 0.02, 0.01);
                float3 c = lerp(base * lerp(SHADE * 0.30, SHADE * 0.85, Hard(l + 0.30, 0.01)), base * KEY, lit) * (0.82 + 0.3 * Hard(F3(n * 2 + 4) - 0.5, 0.02));
                for (int k = 0; k < 2; k++) // craters: an inked lip on the dark side, a bright one on the other
                {
                    float3 p = n * (k == 0 ? 3.2 : 7.5), i = floor(p), to = float3(0, 1, 0);
                    float best = 9;
                    for (int m = 0; m < 27; m++)
                    {
                        float3 j = i + float3(m % 3, (m / 3) % 3, m / 9) - 1;
                        float h = H3(j + 3);
                        float3 q = p - j - 0.2 - 0.6 * float3(H3(j), H3(j + 5), H3(j + 9));
                        float d = h < 0.62 ? 9 : length(q) / (0.22 + 0.42 * frac(h * 17));
                        if (d < best) { best = d; to = q; }
                    }
                    c = lerp(c, lerp(DEEP * 0.4, base * KEY * 1.25, step(0, dot(normalize(to + 1e-4), sun))), Hard(0.13 - abs(best - 1), 0.03) * (0.35 + 0.65 * lit));
                    c *= 1 - 0.25 * Hard(1 - best, 0.03);
                }
                return c;
            }

            // Broken in two, and something still burning in the middle.
            float4 Moon(float3 w, float3 x, float3 y)
            {
                float3 axis = normalize(x * 0.86 - y * 0.50), c0 = _SunderLand.xyz, at;
                float R = _SunderLand.w, near = 1e3;
                float4 o = float4(MID * (exp(-length(cross(w, c0)) / R * 3.2) * 0.55), 0);
                for (int j = 0; j < 2; j++)
                {
                    float k = j * 2 - 1, t = Ball(w, c0 + axis * (R * 0.17 * k) + y * (R * 0.05 * k), R, at);
                    if (t < 0) continue;
                    float3 n = at / R;
                    float torn = (abs(frac(dot(n, normalize(cross(axis, c0))) * 3.1) - 0.5) - 0.25) * 0.30 + (N3(n * 7) - 0.5) * 0.16, in_ = dot(n, axis) * k - torn;
                    if (in_ > 0)
                    {
                        if (t >= near) continue;
                        float3 s = Crust(n, RIM * 2.6);
                        float hot = Hard(0.030 - in_, 0.006);
                        s = lerp(lerp(s, HOT, hot), MID * 0.9, Hard(0.075 - in_, 0.006) * (1 - hot));
                        s *= lerp(1, 0.25, Hard(0.10 - in_, 0.006) * Hard(in_ - 0.075, 0.006));
                        s = lerp(s, MID, Hard(0.016 * (1 - saturate(in_ * 1.3)) - abs(N3(n * 4.2 + 3) - 0.5), 0.004));
                        near = t; o = float4(s, 1);
                    }
                    else if (o.a < 0.5)
                    {
                        float3 s = lerp(MID, HOT, Hard(0.5 - N3(n * 9 + _SunderSun.w * 0.2), 0.05));
                        o = float4(lerp(s, LOW, Hard(N3(n * 5) - 0.55 + saturate(-in_ * 2.4) * 0.2, 0.02)), 0.999);
                        near = min(near, t + R);
                    }
                }
                return o;
            }

            float4 Planet(float3 w, float3 x, float3 y)
            {
                float3 at;
                float R = _SunderLand.w, t = Ball(w, _SunderLand.xyz, R, at);
                float2 p = float2(dot(w, x), dot(w, y)) / dot(w, _SunderLand.xyz) / R, e = Spun(p, -0.42);
                bool front = e.y < 0;
                e.y *= 5.2;
                float r = (length(e) - 1.45) / 1.15;
                float4 o = float4(MID * (exp(-max(length(p) - 1, 0) * 4) * 0.16 * step(1, length(p))), 0), ring = 0;
                if (r > 0 && r < 1)
                {
                    float v = N3(float3(r * 26, 1, 2)) * 0.7 + N3(float3(e * 1.3, r * 50)) * 0.3;
                    ring = float4(lerp(LOW * 0.5, lerp(MID, HOT, Hard(v - 0.70, 0.03)), Hard(v - 0.47, 0.03)), Hard(v - 0.36, 0.03));
                }
                if (!front) Over(o, ring);
                if (t > 0)
                {
                    float3 n = at / R;
                    float h = dot(n, normalize(y - x * 0.4)), band = N3(float3(h * 9 + (F3(n * 3) - 0.5) * 1.5, 1, 1)), l = dot(n, _SunderSun.xyz) + (F3(n * 6) - 0.5) * 0.2;
                    float3 c = lerp(LOW, lerp(MID, LOW, 0.45), Hard(band - 0.5, 0.02));
                    c = lerp(c * 0.10, c * 0.9, Hard(l - 0.05, 0.01)); c = lerp(c, HOT, Hard(l - 0.80, 0.01) * 0.8);
                    o = float4(c * lerp(1, 0.2, Hard(0.06 - abs(l - 0.05), 0.01) * 0.6), 1);
                }
                if (front) Over(o, ring);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 w = normalize(i.way), land = _SunderLand.xyz, x = normalize(cross(float3(0, 1, 0), land)), y = cross(land, x), c = Nebula(w) + Stars(w) * 0.9;
                float ahead = dot(w, land), kind = _SunderStage.x;
                float4 o = 0;
                [branch] if (ahead > 0.2)
                {
                    float2 p = float2(dot(w, x), dot(w, y)) / (ahead * _SunderLand.w);
                    [branch] if (kind > 0.5 && kind < 1.5) { if (length(p) < 7) o = Hole(p); }
                    else if (kind > 1.5 && kind < 2.5) { if (length(p) < 4) o = Moon(w, x, y); }
                    else if (kind > 4.5) o = Planet(w, x, y);
                }
                c = o.a > 0 ? lerp(c, o.rgb, o.a) : c + o.rgb;
                for (int k = 0; k < 2; k++)
                {
                    float near = saturate(dot(w, normalize(_SunderBlast[k].xyz - _WorldSpaceCameraPos)));
                    c += _SunderFlare[k].rgb * (_SunderBlast[k].w * (pow(near, 7) * 0.05 + pow(near, 40) * 0.07));
                }
                return Out(Stage(c), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
