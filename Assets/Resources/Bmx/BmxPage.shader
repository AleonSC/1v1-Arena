// Big Air, second half: a page from the back of an exercise book. Ballpoint round everything that ends or folds, hatching where the sun
// doesn't get, and highlighter on whatever is painted. All of it is drawn again eight times a second. Second pass: smooths the lines.
Shader "Hidden/Bmx/Page"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        #pragma target 3.0
        float4 _Size; // the picture's width and height, how big things are drawn (1 on one 600 high), which drawing this is
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            sampler2D _BmxPaint;
            sampler2D_float _BmxShape;
            float4 _Mood; // x: how fast it feels, y: how much that hurt

            static const float3 Pen = float3(0.10, 0.20, 0.62), RedPen = float3(0.80, 0.09, 0.13), BluePen = float3(0.05, 0.22, 0.85);

            struct Spot { float3 paint, facing; float whose, made, sun, far; };

            float Hash(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float Speckle(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float3 Unfold(float2 e)
            {
                e = e * 2 - 1;
                float3 n = float3(e, 1 - abs(e.x) - abs(e.y));
                if (n.z < 0) n.xy = (1 - abs(n.yx)) * float2(n.x < 0 ? -1 : 1, n.y < 0 ? -1 : 1);
                return normalize(n);
            }

            Spot At(float2 uv)
            {
                Spot s;
                float4 a = tex2Dlod(_BmxPaint, float4(uv, 0, 0)), b = tex2Dlod(_BmxShape, float4(uv, 0, 0));
                float k = floor(a.a * 255 + 0.5);
                s.whose = floor(k / 8); s.made = k - s.whose * 8;
                s.paint = a.rgb; s.facing = Unfold(b.xy); s.sun = b.z;
                s.far = s.whose < 0.5 ? 700 : b.w; // paper is as far away as anything can be
                return s;
            }

            bool Rider(float whose) { return whose > 3.5 && whose < 5.5; }

            /// Where something ends, folds or changes its paint.
            float Edge(float2 uv, float wide, Spot here)
            {
                const float2 ways[4] = { float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1) };
                float e = 0;
                for (int i = 0; i < 4; i++)
                {
                    Spot s = At(uv + ways[i] * wide / _Size.xy);
                    if (s.whose != here.whose) e += 0.6;
                    if (here.whose < 0.5 || s.whose < 0.5) continue;
                    e += smoothstep(0.03, 0.09, abs(s.far - here.far) / min(s.far, here.far)) * 0.6 * step(here.far, s.far + 0.01);
                    e += (1 - smoothstep(0.55, 0.90, dot(s.facing, here.facing))) * 0.5;
                    e += smoothstep(0.35, 0.7, length(s.paint - here.paint)) * 0.35 * step(here.far, 45);
                }
                return min(e, 1);
            }

            /// Lines next to each other, by hand: how far it is to the nearest.
            float Hatch(float2 p, float turn, float wide)
            {
                float s, c; sincos(turn, s, c);
                float2 q = float2(c * p.x + s * p.y, c * p.y - s * p.x);
                q.y += 1.6 * (Speckle(q / float2(34, 9) + wide) - 0.5);
                return abs(frac(q.y / wide) - 0.5) * wide;
            }

            float Strong(float3 c) { return max(max(c.r, c.g), c.b) - min(min(c.r, c.g), c.b); }

            float4 frag(v2f_img i) : SV_Target
            {
                float now = _Size.w, S = _Size.z;
                float2 uv = i.uv, px = uv * _Size.xy / S, one = S / _Size.xy;
                float2 wobble = (float2(Speckle(px / 26 + now * 7), Speckle(px / 26 + now * 7 + 50)) - 0.5) * 3.2;
                float2 u = uv + wobble * one, u2 = uv - wobble * 0.8 * one;

                // The page
                float3 c = float3(0.985, 0.978, 0.945) * (0.97 + 0.03 * Speckle(px / 2));
                c = lerp(c, float3(0.62, 0.76, 0.92), 0.75 * (1 - smoothstep(0.4, 1.3, abs(frac(px.y / 27) - 0.5) * 27)));
                c = lerp(c, float3(0.93, 0.45, 0.48), 0.8 * (1 - smoothstep(0.5, 1.4, abs(px.x - 46))));

                Spot g = At(u);
                bool me = Rider(g.whose);
                float3 pen = g.whose == 4 || g.whose == 7 ? RedPen : g.whose == 5 || g.whose == 8 ? BluePen : Pen;

                // Highlighter, always a little beside the lines
                Spot h = At(u + float2(3, -2) * one);
                float strong = Strong(h.paint);
                bool gold = h.whose == 1 && h.made < 0.5 || h.whose == 6;
                if (gold || h.whose == 1 && strong > 0.42 && h.far < 90)
                {
                    float3 ink = clamp(normalize(max(h.paint - 0.12, 0) + 0.02) * 1.32, 0, 1);
                    ink = lerp(1, ink, gold ? 0.95 : 0.66);
                    float strokes = 0.80 + 0.20 * smoothstep(0.2, 0.6, abs(frac(dot(px, float2(0.35, 0.94)) / 15 + 0.35 * Speckle(px / 60)) - 0.5) * 2);
                    c *= lerp(1, ink, strokes);
                }
                if (Rider(h.whose) && strong > 0.4) c *= h.whose < 4.5 ? float3(1, 0.55, 0.5) : float3(0.5, 0.72, 1);

                // Ballpoint: first the shade
                float inked = 0;
                if (g.whose > 0.5 && g.whose != 3 && g.whose < 6.5)
                {
                    float near = 1 - smoothstep(28, 110, g.far), shade = 1 - g.sun, dark = 1 - dot(g.paint, 0.333);
                    if (g.whose < 5.5)
                    {
                        inked = max(inked, near * 0.72 * smoothstep(0.62, 0.8, shade) * (1 - smoothstep(0.35, 1.15, Hatch(px, 0.8, 5.2))));
                        inked = max(inked, near * 0.7 * smoothstep(0.72, 0.86, shade) * smoothstep(0.5, 0.7, dark) * (1 - smoothstep(0.35, 1.1, Hatch(px, -0.7, 5.4))));
                    }
                    if (me) inked = max(inked, 0.9 * smoothstep(0.72, 0.8, dark) * (1 - smoothstep(0.6, 1.5, Hatch(px, 0.35, 3))));
                }
                if (g.whose == 3 || g.whose > 6.5) inked = 1; // stick figures and the like are nothing but lines

                // Then the lines, twice, as nobody hits the same place again
                float e = Edge(u, 1.05 * S, g), again = Edge(u2, 1.05 * S, At(u2));
                float lines = max(smoothstep(0.3, 0.7, e), 0.55 * smoothstep(0.3, 0.7, again));
                lines *= 1 - 0.45 * smoothstep(50, 150, g.whose < 0.5 ? 60 : g.far);
                inked = max(inked, lines * (0.8 + 0.35 * Speckle(px / 5)));

                // The riders get a firmer one, and a bit of bare paper round them so that they stand out from what is behind
                float round = 0, close = 0;
                for (int n = 0; n < 12; n++)
                {
                    float s, k; sincos(n * 0.5236, s, k);
                    float whose = At(u + float2(k, s) * (n % 2 == 0 ? 5.5 : 3.8) * one).whose;
                    if (Rider(whose)) { round += 1; close = whose; }
                }
                if (me || round > 0)
                {
                    float firm = smoothstep(0.25, 0.5, Edge(u, 1.7 * S, g));
                    if (!me)
                    {
                        float bare = smoothstep(0, 2, round) * 0.9;
                        bool mine = firm > 0.01 && (Rider(At(u + float2(1.7, 0) * one).whose) || Rider(At(u - float2(1.7, 0) * one).whose) || Rider(At(u + float2(0, 1.7) * one).whose) || Rider(At(u - float2(0, 1.7) * one).whose));
                        if (mine) { inked = max(inked, firm); pen = close < 4.5 ? RedPen : BluePen; }
                        else { inked *= 1 - bare; c = lerp(c, float3(0.985, 0.978, 0.945), bare * 0.8); }
                    }
                    else inked = max(inked, firm);
                }
                c = lerp(c, pen, saturate(inked) * 0.93);

                // Going fast: quick strokes in from the sides. Ouch: the red pen, all over the edges
                float2 out_ = uv * 2 - 1;
                float side = length(out_ * float2(0.86, 0.80));
                float ray = floor(atan2(out_.y, out_.x) * 26 + Hash(float2(now, 3)) * 5), long_ = Hash(float2(ray, now));
                float stroke = step(0.55, Hash(float2(ray + 9, now))) * smoothstep(0.5 - 0.12, 0.5, 1 - abs(frac(atan2(out_.y, out_.x) * 26 + Hash(float2(now, 3)) * 5) - 0.5) * 2 - 0.35);
                c = lerp(c, Pen, 0.6 * _Mood.x * stroke * smoothstep(0.98 - 0.12 * long_, 1.02 - 0.12 * long_, side));
                float sore = smoothstep(1.25 - 0.75 * _Mood.y, 1.35 - 0.6 * _Mood.y, side + 0.10 * Speckle(px / 14 + now)) * step(0.01, _Mood.y);
                c = lerp(c, RedPen, 0.85 * sore * (1 - smoothstep(0.5, 1.5, min(Hatch(px, 0.9, 6), Hatch(px, 0.6, 8)))));
                return float4(c, 1);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            sampler2D _MainTex;

            float3 See(float2 uv) { return tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb; }
            float Light(float2 uv) { return dot(See(uv), float3(0.3, 0.6, 0.1)); }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv, r = 1 / _Size.xy;
                float a = Light(uv + float2(-r.x, r.y)), b = Light(uv + r), c = Light(uv - r), d = Light(uv + float2(r.x, -r.y)), e = Light(uv);
                float low = min(e, min(min(a, b), min(c, d))), high = max(e, max(max(a, b), max(c, d)));
                float2 v = float2((c + d) - (a + b), (a + c) - (b + d));
                v = clamp(v / (min(abs(v.x), abs(v.y)) + max((a + b + c + d) * 0.03, 0.008)), -8, 8) * r;
                float3 p = 0.5 * (See(uv - v / 6) + See(uv + v / 6)), q = p * 0.5 + 0.25 * (See(uv - v * 0.5) + See(uv + v * 0.5));
                float k = dot(q, float3(0.3, 0.6, 0.1));
                float3 o = k < low || k > high ? p : q;
                #ifndef UNITY_COLORSPACE_GAMMA
                o = GammaToLinearSpace(o);
                #endif
                return float4(o, 1);
            }
            ENDCG
        }
    }
}
