using UnityEngine;

namespace Splash
{
    /// <summary>What a stroke goes along: a line, bowed or not, or part of an oval. t from 0 to 1 along it, off sideways.</summary>
    public struct Path
    {
        bool oval;
        Vector2 a, b, side;
        float bow, rx, ry, a0, a1, c, s, face;

        public static Path Line(Vector2 a, Vector2 b, float bow = 0f)
        {
            Vector2 d = b - a; float l = Mathf.Max(0.001f, d.magnitude);
            return new Path { a = a, b = b, side = new Vector2(-d.y / l, d.x / l), bow = bow };
        }

        /// <summary>From a0 to a1 degrees round an oval that is turned by so much. face -1: the other way round.</summary>
        public static Path Arc(float x, float y, float rx, float ry, float turn, float a0, float a1, float face = 1f) => new Path
        {
            oval = true, a = new Vector2(x, y), rx = rx, ry = ry, a0 = a0, a1 = a1, c = Mathf.Cos(turn * Mathf.Deg2Rad), s = Mathf.Sin(turn * Mathf.Deg2Rad), face = face,
        };

        public Vector2 At(float t, float off)
        {
            if (!oval) return a + (b - a) * t + side * (off + (bow != 0f ? bow * Mathf.Sin(t * Mathf.PI) : 0f));
            float g = Mathf.LerpUnclamped(a0, a1, t) * Mathf.Deg2Rad, x = Mathf.Cos(g) * (rx + off), y = Mathf.Sin(g) * (ry + off * (ry / rx * 0.5f + 0.5f));
            return new Vector2(a.x + (x * c - y * s) * face, a.y + x * s + y * c);
        }
    }

    /// <summary>How a smear is made: how many hairs, how many black ones between them, how far to the front it is thickest, and whether it narrows to where it came from.</summary>
    public struct Brush
    {
        public int Hairs, Lines;
        public float Lead;
        public bool Even;
        public static readonly Brush Usual = new Brush { Hairs = 30, Lines = 7, Lead = 1.9f };
    }

    /// <summary>Everything that is only there for a moment: smears, bursts, dust, speed lines, sounds in letters. p goes from 0 to 1 while it lasts.</summary>
    public static class Marks
    {
        const int Steps = 14;
        static readonly Vector2[] a = new Vector2[64], b = new Vector2[64];
        static readonly int[] order = new int[64];
        static readonly Color32 Mist = Fill.Hex(0xd9d9d6), Stone = Fill.Hex(0x55555a);

        static Vector2 V(float x, float y) => new Vector2(x, y);

        static void Hair(Sheet g, in Path f, float w, in Brush o, float off, float s0, float s1, float thick, in Fill c)
        {
            for (int i = 0; i <= Steps; i++)
            {
                float u = i / (float)Steps, s = Mathf.Lerp(s0, s1, u), narrow = o.Even ? 1f : 0.2f + 0.8f * Mathf.Pow(s, 0.75f);
                float h = thick * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(u, o.Lead))), 0.6f) * 0.5f;
                a[i] = f.At(s, off * narrow - h); b[i] = f.At(s, off * narrow + h);
            }
            g.Band(a, b, Steps + 1, c);
        }

        /// <summary>The way of a blow through the air, w wide, in hairs of these colours: the first at the outer edge.</summary>
        public static void Smear(Sheet g, in Path f, float w, Color32[] cols, float p, int seed, in Brush o, Fill ink)
        {
            var R = new Dice(seed);
            float cut = p * p * 0.85f;
            int m = cols.Length;
            if (p < 0.75f)
            {
                Hair(g, f, w, o, -0.04f * w, Mathf.Min(1f, cut + 0.12f), 1.015f, w * 1.1f * (1f - p), cols[m - 1]);
                Hair(g, f, w, o, 0.06f * w, Mathf.Min(1f, cut + 0.2f), 1f, w * 0.85f * (1f - p), cols[m - 3]);
                Hair(g, f, w, o, 0.2f * w, Mathf.Min(1f, cut + 0.34f), 0.995f, w * 0.5f * (1f - p), cols[1]);
            }
            int n = o.Hairs;
            for (int i = 0; i < n; i++) order[i] = i;
            for (int i = n - 1; i > 0; i--) { int j = (int)(R.Next() * (i + 1)); (order[i], order[j]) = (order[j], order[i]); }
            for (int k = 0; k < n; k++)
            {
                float q = order[k] / (n - 1f), r1 = R.Next(), r2 = R.Next(), r3 = R.Next(), r4 = R.Next();
                float s0 = Mathf.Clamp01(cut + r1 * r1 * 0.62f * (1f - q * 0.4f)), s1 = 1f - r2 * 0.1f - p * r3 * 0.35f;
                if (s1 - s0 < 0.06f) continue;
                Hair(g, f, w, o, (q - 0.5f) * w, s0, s1, w / n * (1f + r4 * 2.1f) * (1f - p * 0.55f), cols[Mathf.Clamp(Mathf.FloorToInt((1f - q) * m + (r4 - 0.5f) * 1.4f), 0, m - 1)]);
            }
            for (int i = 0; i < o.Lines; i++)
            {
                float r1 = R.Next(), r2 = R.Next(), s0 = Mathf.Clamp01(cut + r1 * 0.45f), s1 = Mathf.Clamp01(s0 + 0.25f + r2 * 0.45f), off = (R.Next() * 1.5f - 0.75f) * w, thick = 3f + R.Next() * 4f;
                if (s1 - s0 > 0.1f) Hair(g, f, w, o, off, s0, s1, thick, ink);
            }
        }

        /// <summary>Where it hits.</summary>
        public static void Burst(Sheet g, float x, float y, float r, Color32[] cols, Fill ink, float p, int seed)
        {
            var R = new Dice(seed);
            float grow = Mathf.Min(1f, 0.55f + p * 2.4f), h = 1f - Mathf.Clamp01((p - 0.35f) / 0.65f);
            if (h <= 0f) return;
            g.Save(); g.Move(x, y); g.Size(grow, grow);
            for (int i = 0; i < 26; i++)
            {
                float at = R.Next() * 7f, l = r * (1.1f + R.Next() * 1.3f), s = r * (0.55f + p * 0.9f), w = (3f + R.Next() * 7f) * h;
                Vector2 u = V(Mathf.Cos(at), Mathf.Sin(at)), n = V(-u.y, u.x) * w, mid = u * (s + (l - s) * 0.3f);
                g.Quad(u * s, mid + n, u * (l * (1f + p * 0.4f)), mid - n, i % 3 != 0 ? cols[2] : ink);
            }
            const int Points = 13;
            float o = R.Next() * 6f;
            for (int i = 0; i < Points * 2; i++)
            {
                float t = o + i / (float)Points * Mathf.PI + R.Off() * 0.16f, far = i % 2 != 0 ? r * 0.5f * (0.8f + R.Next() * 0.4f) : r * 1.15f * (0.5f + R.Next() * 0.7f);
                a[i] = V(Mathf.Cos(t) * far, Mathf.Sin(t) * far);
            }
            for (int k = 0; k < 5; k++)
            {
                float size = k == 0 ? 1.12f : k == 1 ? 1f : k == 2 ? 0.82f : k == 3 ? 0.66f : 0.5f;
                g.Star(Vector2.zero, a, Points * 2, h * size, k == 0 ? ink : k == 1 ? cols[3] : k == 2 ? cols[2] : k == 3 ? cols[1] : Look.White);
            }
            g.Restore();
        }

        /// <summary>The air it pushes away.</summary>
        public static void Ring(Sheet g, float x, float y, float r, float ry, Fill ink, Color32 col, float p, int seed)
        {
            var R = new Dice(seed);
            float e = 1f - (1f - p) * (1f - p) * (1f - p);
            for (int i = 0; i < 9; i++)
            {
                float from = R.Next() * 360f, l = 30f + R.Next() * 70f, w = (1f - p) * (5f + R.Next() * 13f), k = 0.92f + R.Next() * 0.16f;
                var f = Path.Arc(x, y, r * e * k + 1f, ry * e * (0.92f + R.Next() * 0.16f) + 1f, 0f, from, from + l);
                for (int j = 0; j <= Steps; j++) { float t = j / (float)Steps, h = Mathf.Sin(t * Mathf.PI) * w * 0.5f; a[j] = f.At(t, -h); b[j] = f.At(t, h); }
                g.Band(a, b, Steps + 1, i % 3 != 0 ? (Fill)col : ink);
            }
        }

        /// <summary>Dust off the ground. way: where it is blown.</summary>
        public static void Puffs(Sheet g, Fill ink, float x, float y, float w, float p, int seed, float way = 0f)
        {
            const int Many = 11;
            var R = new Dice(seed);
            var size = b;
            for (int i = 0; i < Many; i++)
            {
                float s = R.Off() * 2f, u = R.Next();
                a[i] = V(x + s * w * (0.4f + p * 0.9f) + way * p * w * 0.8f, y - (8f + u * 34f) * (0.6f + p));
                size[i].x = (16f + R.Next() * 24f) * (1f - p) * (p < 0.15f ? p / 0.15f : 1f);
            }
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < Many; i++)
                {
                    float r = size[i].x;
                    if (r < 1f) continue;
                    if (pass == 0) g.Oval(a[i].x, a[i].y, r + 3f, r + 3f, ink);
                    else if (pass == 1) g.Oval(a[i].x, a[i].y, r, r, Mist);
                    else g.Oval(a[i].x - r * 0.16f, a[i].y - r * 0.2f, r * 0.8f, r * 0.8f, Look.P);
                }
        }

        /// <summary>Bits of the floor. age: steps since they flew up.</summary>
        public static void Rocks(Sheet g, Fill ink, float x, float y, float power, float age, int seed, int n)
        {
            var R = new Dice(seed);
            for (int i = 0; i < n; i++)
            {
                float vx = R.Off() * 17f * power, vy = -(5f + R.Next() * 15f) * power, s = (5f + R.Next() * 15f) * Mathf.Min(1.3f, power), px = x + vx * age, py = y + vy * age + 0.38f * age * age, turn = age * R.Off() * 0.5f;
                for (int j = 0; j < 6; j++) { float t = j / 6f * 6.2832f + turn, r = s * (0.7f + R.Next() * 0.5f); a[j] = V(px + Mathf.Cos(t) * r, py + Mathf.Sin(t) * r); }
                if (py > y + 6f) continue;
                (b[0], b[1], b[2], a[3], a[4], a[5]) = (a[5], a[4], a[3], a[3], a[4], a[5]);
                g.Part(a, b, 3, new Pair(Look.P, Stone), ink, s * 0.3f, s * 0.4f, 2f);
            }
        }

        /// <summary>Lines from all around to one spot. r: how far off they end.</summary>
        public static void Focus(Sheet g, float x, float y, float r, Fill c, int seed, int n, float flat = 0.62f, float far = 1700f, bool inside = false)
        {
            var R = new Dice(seed);
            for (int i = 0; i < n; i++)
            {
                float t = (i + R.Next() * 0.9f) / n * Mathf.PI * 2f, s = r * (1f + R.Next() * 0.55f), w = R.Next(); w = 0.004f + w * w * 0.022f;
                g.Tri(V(x + Mathf.Cos(t) * s, y + Mathf.Sin(t) * flat * s), V(x + Mathf.Cos(t - w) * far, y + Mathf.Sin(t - w) * far * flat), V(x + Mathf.Cos(t + w) * far, y + Mathf.Sin(t + w) * far * flat), c, inside);
            }
        }

        /// <summary>Lines rushing past.</summary>
        public static void Rush(Sheet g, Fill c, int seed, int n, float wide, float high, bool inside = false)
        {
            var R = new Dice(seed);
            for (int i = 0; i < n; i++)
            {
                float y = R.Next() * high, l = 200f + R.Next() * 800f, x = R.Next() * (wide + 400f) - 200f - l / 2f, h = R.Next(); h = 1f + h * h * 9f;
                g.Quad(V(x, y), V(x + l * 0.5f, y - h / 2f), V(x + l, y), V(x + l * 0.5f, y + h / 2f), c, inside);
            }
        }

        /// <summary>A sound, as large as it is loud. across, down: from one letter to the next, in parts of their size.</summary>
        public static void Letters(Sheet g, string text, float x, float y, float size, float turn, Fill col, Fill ink, float p, int seed, float across = 0.86f, float down = 0.1f)
        {
            float pop = p < 0.1f ? 1.7f - p * 7f : 1f, going = Mathf.Clamp01((p - 0.8f) / 0.2f);
            if (going >= 1f) return;
            int n = text.Length;
            g.Save(); g.Move(x, y); g.Turn(turn); g.Size(pop, pop * (1f - going * going));
            for (int pass = 0; pass < 3; pass++)
            {
                var R = new Dice(seed);
                for (int i = 0; i < n; i++)
                {
                    float at = i - (n - 1) / 2f, dy = R.Off() * size * 0.16f, tilt = R.Off() * 0.22f * Mathf.Rad2Deg, big = 0.84f + R.Next() * 0.3f + i * 0.05f;
                    var glyph = Glyph.Of(text[i]);
                    if (glyph == null) continue;
                    g.Save();
                    g.Move(at * size * across, at * size * down + dy); g.Turn(tilt); g.Skew(big, 0f, -0.2f, big * 1.12f);
                    if (pass == 0) g.Move(size * 0.03f, size * 0.04f);
                    g.Move(-glyph.Wide1 * size / 2f, size * 0.38f); g.Size(size, size);
                    g.Letter(glyph, pass == 0 ? ink : pass == 1 ? Look.White : col, pass == 0 ? 0.12f : pass == 1 ? 0.06f : 0f);
                    g.Restore();
                }
            }
            g.Restore();
        }

        static readonly float[] BeamWide = { 1.22f, 1.08f, 0.9f, 0.74f, 0.56f, 0.42f }, BeamRough = { 1.7f, 1.2f, 1f, 0.8f, 0.6f, 0.4f };

        /// <summary>The whole page. From x on, that way.</summary>
        public static void Beam(Sheet g, float x, float y, float way, Color32[] cols, Fill ink, float p, int seed)
        {
            float late = Mathf.Max(0f, (p - 0.55f) / 0.45f), much = 1f - late * late;
            if (much <= 0f) return;
            Vector2 from = V(x - 40f * way, y), to = V(x + 2100f * way, y - 34f);
            var f = Path.Line(from, to);
            float h = 250f * much;
            const int N = 30;
            for (int k = 0; k < 6; k++)
            {
                var R = new Dice(seed + Mathf.FloorToInt(p * 12f) * 7 + k);
                for (int i = 0; i <= N; i++)
                {
                    float u = i / (float)N, q = h * BeamWide[k] * Mathf.Min(1f, 0.28f + Mathf.Sqrt(u) * 1.7f) * 0.5f;
                    a[i] = f.At(u, -(q + R.Next() * 26f * BeamRough[k])); b[i] = f.At(u, q + R.Next() * 26f * BeamRough[k]);
                }
                g.Band(a, b, N + 1, k == 0 ? ink : k == 1 ? cols[4] : k == 2 ? cols[3] : k == 3 ? cols[2] : k == 4 ? cols[1] : Look.White);
            }
            stripes[0] = cols[2]; stripes[1] = Look.White; stripes[2] = ink.C; stripes[3] = cols[3];
            Smear(g, Path.Line(to, from), h * 1.12f, stripes, p * 0.6f, seed + Mathf.FloorToInt(p * 14f), new Brush { Hairs = 24, Lines = 14, Lead = 1.9f, Even = true }, ink);
        }
        static readonly Color32[] stripes = new Color32[4];

        public static void Crack(Sheet g, float x, float grown, float left, Fill ink, int seed)
        {
            var R = new Dice(seed);
            for (int i = 0; i < 13; i++)
            {
                float t = R.Next() * 6.28f, l = (70f + R.Next() * 170f) * grown;
                Vector2 e = V(x + Mathf.Cos(t) * l, 22f + Mathf.Sin(t) * l * 0.24f), mid = Vector2.Lerp(V(x, 14f), e, 0.5f) + V(R.Off() * 26f, R.Off() * 10f);
                g.Pen(V(x, 14f), mid, e, 9f * left, ink, 0.05f, false);
            }
        }
    }
}
