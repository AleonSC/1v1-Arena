using System;
using System.Collections.Generic;
using UnityEngine;
using Stage = Den.Sim.VectorSector.Stage;
using Foe = Den.Sim.VectorSector.Foe;
using Mark = Den.Sim.VectorSector.Mark;

namespace Den.Sim
{
    /// <summary>
    /// Draws the arcade's game as nothing but coloured triangles, the way Vector Sector draws itself from above: a grid that bends round
    /// the shooter, orange tracers, pink teeth. DenArcade puts them on the glass. Places are in the picture's own pixels, from its
    /// middle, with y up: 760 by 427.5.
    /// </summary>
    public sealed class VectorPicture
    {
        /// <summary>One corner of a triangle. Soft: x and y are how far it is from the middle of a glow (0 for whatever is solid), z how much it only adds light.</summary>
        public struct Corner { public Vector3 At; public Vector4 Tint; public Vector3 Soft; }

        public Corner[] Corners = new Corner[24000];
        /// <summary>How many of them there are, three for each triangle.</summary>
        public int Count;

        /// <summary>Where the player's mouse points, if they aim with one.</summary>
        public Vector2? Cross;

        const float W = VectorSector.ViewWide / 2f, H = VectorSector.ViewTall / 2f, Tau = Mathf.PI * 2f, Cell = 60f;
        static readonly Vector4 White = new Vector4(1f, 1f, 1f, 1f), Gold = new Vector4(1f, 0.85f, 0.30f, 1f), Ink = new Vector4(0.02f, 0.03f, 0.08f, 1f), Neon = new Vector4(0.32f, 0.78f, 1f, 1f), Lost = new Vector4(1f, 0.25f, 0.30f, 1f),
            Orange = VectorSector.Orange, Red = VectorSector.Red, Cyan = VectorSector.Cyan;

        VectorSector s;
        Vector2 eye;
        float adds; // whatever is drawn while this is 1 only adds light

        static Vector4 A(Vector4 c, float a) => new Vector4(c.x, c.y, c.z, c.w * a);
        static Vector4 Mix(Vector4 a, Vector4 b, float t) { t = Mathf.Clamp01(t); return new Vector4(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t); }
        static Vector2 Way(float a) => VectorSector.Way(a);
        static Vector2 Left(Vector2 v) => new Vector2(-v.y, v.x);
        Vector2 On(Vector2 world) => world - eye;
        static bool Seen(Vector2 p, float r) => Mathf.Abs(p.x) < W + r && Mathf.Abs(p.y) < H + r;

        // ------------------------------------------------------------------ shapes

        void Point(Vector2 p, Vector4 c, float u, float v)
        {
            if (Count == Corners.Length) Array.Resize(ref Corners, Count * 2);
            ref var to = ref Corners[Count++];
            to.At = new Vector3(p.x, p.y, 0f); to.Tint = c; to.Soft = new Vector3(u, v, adds);
        }

        void Tri(Vector2 a, Vector2 b, Vector2 c, Vector4 col) { Point(a, col, 0f, 0f); Point(b, col, 0f, 0f); Point(c, col, 0f, 0f); }
        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector4 col) { Tri(a, b, c, col); Tri(a, c, d, col); }
        /// <summary>From one colour at a and b to another at c and d.</summary>
        void Fade(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector4 near, Vector4 far)
        {
            Point(a, near, 0f, 0f); Point(b, near, 0f, 0f); Point(c, far, 0f, 0f); Point(a, near, 0f, 0f); Point(c, far, 0f, 0f); Point(d, far, 0f, 0f);
        }
        void Box(float x0, float y0, float x1, float y1, Vector4 col) => Quad(new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1), col);
        void Line(Vector2 a, Vector2 b, float wide, Vector4 col) => Line(a, b, wide, col, col);
        void Line(Vector2 a, Vector2 b, float wide, Vector4 near, Vector4 far)
        {
            Vector2 way = b - a;
            float l = way.magnitude;
            if (l < 1e-3f) return;
            Vector2 n = Left(way / l) * (wide / 2f);
            Fade(a + n, a - n, b - n, b + n, near, far);
        }
        void Disc(Vector2 c, float r, Vector4 col, int n = 14)
        {
            Vector2 last = c + new Vector2(r, 0f);
            for (int i = 1; i <= n; i++) { Vector2 next = c + Way(Tau * i / n) * r; Tri(c, last, next, col); last = next; }
        }
        void Arc(Vector2 c, float r, float wide, Vector4 col, float from, float sweep, int n)
        {
            float a = r - wide / 2f, b = r + wide / 2f;
            Vector2 last = Way(from);
            for (int i = 1; i <= n; i++) { Vector2 next = Way(from + sweep * i / n); Quad(c + last * a, c + last * b, c + next * b, c + next * a, col); last = next; }
        }
        void Ring(Vector2 c, float r, float wide, Vector4 col, int n = 24) => Arc(c, r, wide, col, 0f, Tau, n);
        void Glow(Vector2 c, float r, Vector4 col)
        {
            float was = adds;
            adds = 1f;
            Point(c + new Vector2(-r, -r), col, -1f, -1f); Point(c + new Vector2(r, -r), col, 1f, -1f); Point(c + new Vector2(r, r), col, 1f, 1f);
            Point(c + new Vector2(-r, -r), col, -1f, -1f); Point(c + new Vector2(r, r), col, 1f, 1f); Point(c + new Vector2(-r, r), col, -1f, 1f);
            adds = was;
        }

        // ------------------------------------------------------------------ letters, five dots by seven

        static readonly Dictionary<char, byte[]> Font = Letters(
            "A0E11111F111111 B1E11111E11111E C0E11101010110E D1E11111111111E E1F10101E10101F F1F10101E101010 G0E11101711110F H1111111F111111 I0E04040404040E J0702020202120C K11121418141211 L1010101010101F " +
            "M111B1515111111 N11111915131111 O0E11111111110E P1E11111E101010 Q0E11111115120D R1E11111E141211 S0F10100E01011E T1F040404040404 U1111111111110E V11111111110A04 W1111111515150A X11110A040A1111 " +
            "Y1111110A040404 Z1F01020408101F 00E11131519110E 1040C040404040E 20E11010204081F 31F02040201110E 402060A121F0202 51F101E0101110E 60608101E11110E 71F010204080808 80E11110E11110E 90E11110F01020C " +
            ".00000000000C0C :000C0C000C0C00 -0000001F000000 +0004041F040400 !04040404040004 /00010204081000 *00000004000000");

        static Dictionary<char, byte[]> Letters(string all)
        {
            var font = new Dictionary<char, byte[]>();
            foreach (string one in all.Split(' '))
            {
                var rows = new byte[7];
                for (int i = 0; i < 7; i++) rows[i] = Convert.ToByte(one.Substring(1 + i * 2, 2), 16);
                font[one[0]] = rows;
            }
            return font;
        }

        /// <summary>Whether it has a letter: for the tests.</summary>
        public static bool Has(char c) => c == ' ' || Font.ContainsKey(c);
        static float Long(string words, float dot) => (words.Length * 6 - 1) * dot;

        /// <summary>align: 0 from x on, 0.5 round it, 1 up to it. y: the middle of the line. low: another colour for its lower half.</summary>
        void Text(string words, float x, float y, float dot, Vector4 col, float align = 0f, Vector4? low = null)
        {
            x -= Long(words, dot) * align; y += 3.5f * dot;
            foreach (char c in words)
            {
                if (Font.TryGetValue(c, out var rows))
                    for (int r = 0; r < 7; r++)
                        for (int k = 0; k < 5; k++)
                        {
                            if ((rows[r] >> 4 - k & 1) == 0) continue;
                            int from = k;
                            while (k < 4 && (rows[r] >> 3 - k & 1) != 0) k++;
                            Box(x + from * dot, y - (r + 1) * dot, x + (k + 1) * dot, y - r * dot, low.HasValue && r > 3 ? low.Value : col);
                        }
                x += 6f * dot;
            }
        }

        void Shadowed(string words, float x, float y, float dot, Vector4 col, float align = 0f) { Text(words, x + dot * 0.8f, y - dot * 0.8f, dot, A(Ink, 0.9f * col.w), align); Text(words, x, y, dot, col, align); }

        static string Six(int n) => n.ToString("000000");
        static bool Blink(float t, float seconds) => Mathf.Repeat(t, seconds) < seconds * 0.6f;

        // ------------------------------------------------------------------ the whole picture

        /// <summary>manned: somebody stands at the cabinet.</summary>
        public void Draw(VectorSector of, bool manned)
        {
            s = of; Count = 0; adds = 0f;
            float t = s.Age, k = s.Shake;
            eye = s.Eye + new Vector2(Mathf.Sin(t * 71f), Mathf.Sin(t * 83f + 1f)) * (k * 0.8f);
            Ground();
            foreach (var b in s.Bits) if (b.Kind == Mark.Case) Brass(b);
            foreach (var w in VectorSector.Walls) Wall(w);
            foreach (var e in s.Enemies) Under(e);
            if (s.Alive) Sight();
            foreach (var e in s.Enemies) Enemy(e);
            foreach (var b in s.Theirs) Orb(b);
            foreach (var b in s.Shots) Tracer(b);
            if (s.Alive) Soldier();
            foreach (var b in s.Bits) if (b.Kind != Mark.Case) Bit(b);
            Edges();
            // The picture darkens towards the corners, and reddens when it hurts.
            float hurt = s.Alive ? Mathf.Max(Mathf.Clamp01(1f - s.SinceHurt / 0.45f) * 0.55f, s.Health < 35f ? 0.16f + 0.08f * Mathf.Sin(t * 7f) : 0f) : 0.3f;
            Frame(new Vector4(0f, 0f, 0.02f, 0.55f), 90f);
            if (hurt > 0f) Frame(A(Lost, hurt), 70f);
            if (Cross is Vector2 aim && s.Now != Stage.Attract)
            {
                Ring(aim, 9f, 1.8f, White, 20); Disc(aim, 1.6f, White, 8);
                for (int i = 0; i < 4; i++) Line(aim + Way(i * Tau / 4f) * 7f, aim + Way(i * Tau / 4f) * 13f, 1.8f, Orange);
            }
            if (s.Busy) Panel();
            Words(manned);
        }

        void Frame(Vector4 c, float deep)
        {
            Vector4 none = A(c, 0f);
            Vector2 a = new Vector2(-W, -H), b = new Vector2(W, -H), d = new Vector2(W, H), e = new Vector2(-W, H), x = new Vector2(deep, 0f), y = new Vector2(0f, deep);
            Fade(a, b, b + y, a + y, c, none); Fade(e, d, d - y, e - y, c, none); Fade(a, e, e + x, a + x, c, none); Fade(b, d, d - x, b - x, c, none);
        }

        // ------------------------------------------------------------------ the arena

        /// <summary>The floor bulges round whoever shoots.</summary>
        Vector2 Bent(Vector2 world)
        {
            Vector2 d = world - s.At;
            float far = d.magnitude;
            if (!s.Alive || far > 260f || far < 0.1f) return On(world);
            return On(world + d * (0.17f * Mathf.Exp(-far * far / 9000f)));
        }

        void Ground()
        {
            Box(-W, -H, W, H, new Vector4(0.030f, 0.036f, 0.070f, 1f)); // what's outside
            float x = VectorSector.Wide / 2f, y = VectorSector.Tall / 2f;
            Vector2 lo = On(new Vector2(-x, -y)), hi = On(new Vector2(x, y));
            lo = new Vector2(Mathf.Max(lo.x, -W), Mathf.Max(lo.y, -H)); hi = new Vector2(Mathf.Min(hi.x, W), Mathf.Min(hi.y, H));
            Box(lo.x, lo.y, hi.x, hi.y, new Vector4(0.066f, 0.088f, 0.132f, 1f));
            // The light they carry.
            float shot = s.Alive ? Mathf.Clamp01(1f - s.SinceShot / 0.12f) : 0f;
            if (s.Alive) { Glow(On(s.At), 400f, new Vector4(0.70f, 0.56f, 0.46f, 0.26f)); if (shot > 0f) Glow(On(s.At + Way(s.Aim) * 60f), 210f, new Vector4(1f, 0.62f, 0.30f, 0.17f * shot)); }
            foreach (var e in s.Enemies) if (e.Ready && Seen(On(e.At), 90f)) Glow(On(e.At), 60f + e.Size * 4f, A(VectorSector.Colours[(int)e.Kind], e.Kind == Foe.Swarmer ? 0.10f : 0.17f));

            Vector4 dark = new Vector4(0.043f, 0.046f, 0.088f, 1f), pale = new Vector4(0.55f, 0.55f, 0.60f, 1f);
            const float part = Cell / 3f;
            for (int way = 0; way < 2; way++)
            {
                float across = way == 0 ? eye.x : eye.y, along = way == 0 ? eye.y : eye.x, a = way == 0 ? W : H, b = way == 0 ? H : W, edge = way == 0 ? x : y, end = way == 0 ? y : x;
                for (int i = Mathf.CeilToInt(Mathf.Max(-edge, across - a - 20f) / Cell); i * Cell <= Mathf.Min(edge, across + a + 20f); i++)
                {
                    float from = Mathf.Max(-end, Mathf.Floor((along - b - 20f) / part) * part), to = Mathf.Min(end, along + b + 20f);
                    Vector2 At(float q) => Bent(way == 0 ? new Vector2(i * Cell, q) : new Vector2(q, i * Cell));
                    bool twin = (i & 1) != 0;
                    for (float q = from; q < to - 0.1f;)
                    {
                        float next = q + part;
                        // Far from the shooter it's straight: no need for so many pieces.
                        while (next < to && Mathf.Abs(next - (way == 0 ? s.At.y : s.At.x)) > 270f && Mathf.Abs(q - (way == 0 ? s.At.y : s.At.x)) > 270f && Mathf.Sign(next - (way == 0 ? s.At.y : s.At.x)) == Mathf.Sign(q - (way == 0 ? s.At.y : s.At.x))) next += part;
                        next = Mathf.Min(next, to);
                        Vector2 c = At(q), d = At(next);
                        if (!twin) Line(c, d, 3.4f, dark);
                        else
                        {
                            Vector2 n = Left((d - c).normalized) * 1.9f;
                            Line(c, d, 2.4f, A(pale, 0.10f)); Line(c + n, d + n, 1.3f, dark); Line(c - n, d - n, 1.3f, dark);
                        }
                        q = next;
                    }
                }
            }
            for (int i = Mathf.CeilToInt((eye.x - W) / Cell); i * Cell < eye.x + W; i++)
                for (int k = Mathf.CeilToInt((eye.y - H) / Cell); k * Cell < eye.y + H; k++)
                {
                    var p = new Vector2(i, k) * Cell;
                    if ((i & 1) == 0 || (k & 1) == 0 || Mathf.Abs(p.x) > x || Mathf.Abs(p.y) > y) continue;
                    Vector2 c = Bent(p);
                    float near = Mathf.Clamp01(1f - (p - s.At).magnitude / 420f);
                    Box(c.x - 2.6f, c.y - 2.6f, c.x + 2.6f, c.y + 2.6f, A(pale, 0.20f + 0.45f * near));
                }
            // Its edge.
            Vector2 p0 = On(new Vector2(-x, -y)), p1 = On(new Vector2(x, -y)), p2 = On(new Vector2(x, y)), p3 = On(new Vector2(-x, y));
            Rim(p0, p1, Vector2.up); Rim(p3, p2, Vector2.down); Rim(p0, p3, Vector2.right); Rim(p1, p2, Vector2.left);
        }

        void Rim(Vector2 a, Vector2 b, Vector2 inside)
        {
            adds = 1f;
            Fade(a, b, b + inside * 34f, a + inside * 34f, A(Cyan, 0.20f), A(Cyan, 0f));
            adds = 0f;
            Line(a, b, 3f, A(Cyan, 0.85f)); Line(a - inside * 6f, b - inside * 6f, 1.2f, A(Cyan, 0.35f));
        }

        void Wall(Vector4 w)
        {
            Vector2 c = On(new Vector2(w.x, w.y));
            if (!Seen(c, Mathf.Max(w.z, w.w) + 30f)) return;
            float x0 = c.x - w.z, x1 = c.x + w.z, y0 = c.y - w.w, y1 = c.y + w.w;
            adds = 1f;
            float g = 16f;
            Vector4 on = A(Cyan, 0.26f), off = A(Cyan, 0f);
            Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y0), d = new Vector2(x1, y1), e = new Vector2(x0, y1);
            Fade(a, b, new Vector2(x1 + g, y0 - g), new Vector2(x0 - g, y0 - g), on, off); Fade(e, d, new Vector2(x1 + g, y1 + g), new Vector2(x0 - g, y1 + g), on, off);
            Fade(a, e, new Vector2(x0 - g, y1 + g), new Vector2(x0 - g, y0 - g), on, off); Fade(b, d, new Vector2(x1 + g, y1 + g), new Vector2(x1 + g, y0 - g), on, off);
            adds = 0f;
            Box(x0, y0, x1, y1, new Vector4(0.05f, 0.24f, 0.34f, 0.92f));
            for (float q = 10f + Mathf.Repeat(s.Age * 9f, 14f); q < w.z * 2f + w.w * 2f; q += 14f) // light runs through it
            {
                Vector2 low = new Vector2(x0 + Mathf.Min(q, w.z * 2f), y0 + Mathf.Max(0f, q - w.z * 2f)), high = new Vector2(x0 + Mathf.Max(0f, q - w.w * 2f), y0 + Mathf.Min(q, w.w * 2f));
                Line(low, high, 2f, A(Cyan, 0.20f));
            }
            Line(a, b, 2.2f, Cyan); Line(b, d, 2.2f, Cyan); Line(d, e, 2.2f, Cyan); Line(e, a, 2.2f, Cyan);
        }

        // ------------------------------------------------------------------ the Soldier

        /// <summary>Where the gun points, and how far it sprays.</summary>
        void Sight()
        {
            float spray = Mathf.Lerp(VectorSector.LooseSpray, VectorSector.TightSpray, s.Spin);
            Vector2 from = s.At + Way(s.Aim) * 30f;
            VectorSector.Wall(from, from + Way(s.Aim) * 330f, 0f, out float share);
            for (int side = -1; side <= 1; side += 2) Line(On(from), On(from + Way(s.Aim + side * spray) * 330f), 1.4f, A(Orange, 0.42f), A(Orange, 0f));
            Line(On(from), On(from + Way(s.Aim) * (330f * share)), 1.6f, A(Orange, 0.34f), A(Orange, 0.05f));
            for (float d = 44f - Mathf.Repeat(-s.Age * 40f, 38f); d < 330f * share; d += 38f) if (d > 6f) Disc(On(from + Way(s.Aim) * d), 2.6f, A(Mix(Orange, White, 0.3f), 0.55f * (1f - d / 400f)), 8);
        }

        void Soldier()
        {
            Vector2 c = On(s.At), f = Way(s.Aim), n = Left(f);
            Vector2 P(float ahead, float left) => c + f * ahead + n * left;
            float kick = Mathf.Clamp01(1f - s.SinceShot / 0.05f) * 2f, t = s.Age;
            Vector4 cloth = new Vector4(0.27f, 0.33f, 0.21f, 1f), deep = new Vector4(0.18f, 0.22f, 0.15f, 1f), helmet = new Vector4(0.48f, 0.50f, 0.32f, 1f), steel = new Vector4(0.27f, 0.28f, 0.34f, 1f), black = new Vector4(0.13f, 0.13f, 0.17f, 1f);
            Disc(c, 16.5f, A(Orange, 0.14f), 24);
            Ring(c, 25f, 2f, A(White, 0.16f), 32);
            // The outer ring fills as the barrels spin up, and glows red while they cool.
            bool hot = s.HotLeft > 0f && s.DumpLeft <= 0f;
            float full = hot ? s.HotLeft / VectorSector.HotFor : s.Spin;
            if (full > 0.01f) Arc(c, 25f, 3.2f, hot ? Blink(t, 0.18f) ? Lost : A(Lost, 0.5f) : s.DumpLeft > 0f ? Gold : Orange, s.Aim + Mathf.PI, -Tau * full, 28);
            Ring(c, 16f, 2.8f, Orange, 28);
            // Headband, rucksack, shoulders.
            for (int k = -1; k <= 1; k += 2)
            {
                float wave = Mathf.Sin(t * 9f + k) * 1.6f;
                Line(P(-6f, k * 2.4f), P(-12f, k * 2.6f + wave * 0.5f), 2.2f, Orange); Line(P(-12f, k * 2.6f + wave * 0.5f), P(-18f, k * 3f + wave), 2f, Orange, A(Orange, 0.6f));
            }
            Quad(P(-10f, -5.5f), P(-3f, -5.5f), P(-3f, 5.5f), P(-10f, 5.5f), deep);
            Disc(P(0f, 7.5f), 4.6f, deep, 10); Disc(P(0f, -7.5f), 4.6f, deep, 10); Disc(c, 9.4f, cloth, 18);
            // The Burst SMG, in both hands.
            float back = -kick;
            Quad(P(5f + back, -5.6f), P(21f + back, -5.6f), P(21f + back, 0f), P(5f + back, 0f), steel);
            Quad(P(12f + back, -9.5f), P(16f + back, -9.5f), P(16f + back, -5f), P(12f + back, -5f), black);
            Quad(P(20f + back, -4.9f), P(26f + back, -4.9f), P(26f + back, -3.1f), P(20f + back, -3.1f), Mix(steel, new Vector4(1f, 0.72f, 0.62f, 1f), s.Spin)); Quad(P(20f + back, -2.4f), P(26f + back, -2.4f), P(26f + back, -0.6f), P(20f + back, -0.6f), Mix(steel, new Vector4(1f, 0.72f, 0.62f, 1f), s.Spin));
            Line(P(2f, 7f), P(15f + back, -1f), 3.6f, cloth); Disc(P(15f + back, -1.4f), 2.4f, black, 8); Disc(P(8f + back, -4.6f), 2.4f, black, 8);
            Disc(P(0.5f, 0.5f), 6.8f, helmet, 16); Ring(P(0.5f, 0.5f), 6.4f, 1.2f, deep, 16); Disc(P(-0.6f, 0.5f), 2.1f, Orange, 10);
            for (int k = -1; k <= 1; k += 2) { Glow(P(5f, 0.5f + k * 2.3f), 5f, new Vector4(0.4f, 0.85f, 1f, 0.6f)); Disc(P(5f, 0.5f + k * 2.3f), 1.5f, new Vector4(0.65f, 0.95f, 1f, 1f), 8); }
            if (s.SinceHurt < 0.12f) Disc(c, 12f, A(White, 0.6f), 18);
            // How they are.
            float share = s.Health / VectorSector.FullHealth;
            Box(c.x - 24f, c.y + 31f, c.x + 24f, c.y + 36f, A(Ink, 0.8f));
            Box(c.x - 24f, c.y + 31f, c.x - 24f + 48f * share, c.y + 36f, share > 0.55f ? new Vector4(0.36f, 1f, 0.42f, 1f) : share > 0.3f ? Gold : Lost);
        }

        void Tracer(VectorSector.Bullet b)
        {
            Vector2 c = On(b.At), way = b.Speed / VectorSector.BulletSpeed;
            if (!Seen(c, 40f)) return;
            float old = VectorSector.BulletLife - b.Life;
            adds = 1f;
            Line(c, c - way * Mathf.Min(46f, old * VectorSector.BulletSpeed), 4.4f, A(Orange, 0.8f), A(Orange, 0f)); Glow(c, 14f, A(Orange, 0.65f));
            adds = 0f;
            Line(c, c - way * Mathf.Min(20f, old * VectorSector.BulletSpeed), 2f, new Vector4(1f, 0.86f, 0.62f, 1f), A(Orange, 0f));
            Disc(c, 3f, new Vector4(1f, 0.98f, 0.92f, 1f), 8);
        }

        void Brass(VectorSector.Bit b)
        {
            Vector2 c = On(b.At), f = Way(b.Turn) * b.Size, n = Left(f) * 0.42f;
            float a = Mathf.Clamp01(b.Life * 5f);
            Quad(c - f - n, c + f - n, c + f + n, c - f + n, A(b.Tint, a)); Quad(c + f * 0.5f - n, c + f - n, c + f + n, c + f * 0.5f + n, new Vector4(1f, 0.95f, 0.75f, a));
        }

        void Bit(VectorSector.Bit b)
        {
            Vector2 c = On(b.At);
            if (!Seen(c, b.Size + 20f)) return;
            float left = Mathf.Clamp01(b.Life / b.Full);
            switch (b.Kind)
            {
                case Mark.Spark:
                    adds = 1f;
                    Line(c, c - b.Speed * 0.045f, b.Size, A(Mix(b.Tint, White, 0.35f), left), A(b.Tint, 0f));
                    adds = 0f;
                    break;
                case Mark.Shard:
                    Vector2 f = Way(b.Turn) * b.Size, n = Left(f) * 0.6f;
                    Tri(c + f, c - f + n, c - f - n, A(Mix(b.Tint, White, 0.25f), left));
                    break;
                case Mark.Ring:
                    float r = b.Size * (1f - left * left);
                    Ring(c, r, 1f + 4f * left, A(b.Tint, left), 28); Glow(c, b.Size * 1.3f, A(b.Tint, 0.55f * left * left));
                    if (left > 0.6f) for (int k = 0; k < 4; k++) { Vector2 d = Way(b.Size + k * Tau / 4f); Tri(c + d * b.Size * 0.75f, c + Left(d) * b.Size * 0.16f, c - Left(d) * b.Size * 0.16f, new Vector4(1f, 0.96f, 0.8f, (left - 0.6f) * 2.5f)); }
                    break;
                case Mark.Flash:
                    Vector2 way = Way(b.Turn);
                    Glow(c, 26f, A(Orange, 0.8f)); Disc(c, 4.5f, new Vector4(1f, 0.97f, 0.85f, 1f), 8);
                    Tri(c + way * 16f, c + Left(way) * 4f, c - Left(way) * 4f, new Vector4(1f, 0.90f, 0.6f, 0.95f));
                    break;
            }
        }

        // ------------------------------------------------------------------ the others

        /// <summary>What lies under them: where the next ones will be, and where a Grunt is about to shoot.</summary>
        void Under(VectorSector.Enemy e)
        {
            Vector2 c = On(e.At);
            Vector4 col = VectorSector.Colours[(int)e.Kind];
            if (!e.Ready)
            {
                float k = Mathf.Clamp01(e.Age / VectorSector.Arrival);
                Ring(c, e.Size * (3.4f - 2.2f * k), 1.6f, A(col, 0.2f + 0.7f * k), 20); Glow(c, e.Size * 3f, A(col, 0.35f * k));
                return;
            }
            if (e.Aims <= 0f) return;
            for (int k = -1; k <= 1; k++)
            {
                Vector2 way = Way(e.Face + k * VectorSector.Fan), n = Left(way) * 3f, from = c + way * e.Size, tip = from + way * 215f, head = Vector2.Lerp(from, tip, e.Aims * e.Aims);
                float a = k == 0 ? 1f : 0.6f;
                Vector4 lane = Mix(col, White, 0.35f);
                Quad(from + n, tip + n, tip - n, from - n, A(lane, 0.08f * a)); Line(from + n, tip + n, 1f, A(lane, 0.32f * a)); Line(from - n, tip - n, 1f, A(lane, 0.32f * a));
                Fade(from + n, from - n, head - n, head + n, A(lane, 0.10f * a), A(lane, 0.60f * a));
            }
        }

        void Enemy(VectorSector.Enemy e)
        {
            Vector2 c = On(e.At), f = Way(e.Face), n = Left(f);
            if (!Seen(c, 40f)) return;
            float a = e.Ready ? 1f : 0.35f * Mathf.Clamp01(e.Age / VectorSector.Arrival), r = e.Size, t = s.Age;
            Vector4 col = VectorSector.Colours[(int)e.Kind], white = new Vector4(1f, 0.97f, 0.95f, a);
            bool hit = e.Hit > 0f;
            Vector2 P(float ahead, float left) => c + f * (ahead * r) + n * (left * r);
            if (e.Kind == Foe.Swarmer)
            {
                // All teeth: three of them, opening and closing, and what they were a moment ago.
                float chew = 1f + 0.16f * Mathf.Sin(t * 13f + e.Id * 1.7f);
                for (int ghost = 2; ghost >= 0; ghost--)
                {
                    float b = -0.42f * ghost;
                    Vector4 body = hit && ghost == 0 ? white : A(col, a * (ghost == 0 ? 1f : 0.32f / ghost));
                    for (int k = -1; k <= 1; k++) Tri(P(1.25f + b - 0.18f * k * k, k * 0.98f * chew), P(-0.95f + b + 0.28f * k * k, (k + 0.62f) * 0.72f), P(-0.95f + b + 0.28f * k * k, (k - 0.62f) * 0.72f), body);
                    if (ghost == 0) Quad(P(-0.95f, -0.45f), P(-0.1f, -0.7f), P(-0.1f, 0.7f), P(-0.95f, 0.45f), body);
                }
                for (int k = -1; k <= 1; k++) Tri(P(1.25f - 0.18f * k * k, k * 0.98f * chew), P(0.10f, k * 0.86f * chew + 0.25f), P(0.10f, k * 0.86f * chew - 0.25f), white);
            }
            else if (e.Kind == Foe.Grunt)
            {
                Vector4 body = hit ? white : A(col, a), dark = new Vector4(0.30f, 0.07f, 0.11f, a);
                Ring(c, r * 1.22f, 2f, A(col, 0.75f * a), 24); Disc(c, r * 1.1f, A(dark, 0.55f), 18);
                Tri(P(1.15f, 0f), P(-0.75f, 0.92f), P(-0.75f, -0.92f), body); Tri(P(0.62f, 0f), P(-0.45f, 0.52f), P(-0.45f, -0.52f), dark);
                Disc(P(-0.05f, 0f), 2.6f, Mix(A(Gold, a), white, e.Aims), 10);
                if (e.Aims > 0f) Glow(P(1.2f, 0f), 8f + 16f * e.Aims, A(Red, 0.8f * e.Aims));
            }
            else
            {
                Vector4 body = hit ? white : A(col, a), dark = new Vector4(0.23f, 0.05f, 0.20f, a);
                for (int k = 0; k < 10; k++) { Vector2 d = Way(t * 0.6f + Tau * k / 10f), q = Left(d); Tri(c + d * (r * 1.36f), c + d * (r * 0.9f) + q * (r * 0.26f), c + d * (r * 0.9f) - q * (r * 0.26f), Mix(body, white, 0.35f)); }
                Disc(c, r, body, 24); Disc(c, r * 0.74f, dark, 22);
                for (int k = -1; k <= 1; k += 2) { Disc(P(0.95f, k * 0.62f), r * 0.34f, Mix(body, white, 0.3f), 12); Line(P(0.10f, k * 0.12f), P(0.42f, k * 0.50f), 3f, A(Gold, a)); }
            }
            float left = e.Health / e.Full;
            if (e.Kind == Foe.Swarmer || left > 0.99f || !e.Ready) return;
            Box(c.x - r, c.y + r * 1.6f, c.x + r, c.y + r * 1.6f + 3f, A(Ink, 0.8f)); Box(c.x - r, c.y + r * 1.6f, c.x - r + 2f * r * left, c.y + r * 1.6f + 3f, Lost);
        }

        void Orb(VectorSector.Bullet b)
        {
            Vector2 c = On(b.At);
            if (!Seen(c, 30f)) return;
            Glow(c, 20f, A(Red, 0.75f)); Disc(c, VectorSector.ShotSize, Red, 12); Disc(c, VectorSector.ShotSize * 0.5f, new Vector4(1f, 0.92f, 0.86f, 1f), 8);
        }

        /// <summary>Red arrows for whoever is out of sight.</summary>
        void Edges()
        {
            int n = 0;
            foreach (var e in s.Enemies)
            {
                Vector2 c = On(e.At);
                if (!e.Ready || Seen(c, e.Size) || ++n > 16) continue;
                float x = W - 14f, y = H - 14f, k = Mathf.Min(x / Mathf.Max(1f, Mathf.Abs(c.x)), y / Mathf.Max(1f, Mathf.Abs(c.y)));
                Vector2 at = c * k, f = c.normalized, l = Left(f);
                Tri(at + f * 7f, at - f * 5f + l * 6f, at - f * 5f - l * 6f, A(Red, 0.85f));
            }
        }

        // ------------------------------------------------------------------ words and numbers

        void Panel()
        {
            float y = -H + 17f, t = s.Age;
            // Their health.
            Brackets(-W + 10f, -H + 7f, -W + 196f, -H + 41f);
            Text("HEALTH", -W + 17f, y + 13f, 1.5f, Neon); Text(Mathf.CeilToInt(s.Health) + "/110", -W + 189f, y + 13f, 1.5f, White, 1f);
            const int parts = 22;
            for (int i = 0; i < parts; i++) { bool on = i < s.Health / VectorSector.FullHealth * parts; Box(-W + 17f + i * 7.9f, y - 4f, -W + 23f + i * 7.9f, y + 5f, on ? s.Health < 35f ? Lost : Neon : new Vector4(0.10f, 0.16f, 0.28f, 0.9f)); }
            // Mag Dump.
            bool ready = s.DumpWait <= 0f;
            Brackets(W - 196f, -H + 7f, W - 10f, -H + 41f);
            Text("MAG DUMP", W - 189f, y + 13f, 1.5f, Gold); Text(s.DumpLeft > 0f ? "GO!" : s.HotLeft > 0f ? "HOT!" : ready ? "READY" : Mathf.CeilToInt(s.DumpWait).ToString(), W - 17f, y + 13f, 1.5f, s.HotLeft > 0f && s.DumpLeft <= 0f ? Lost : ready ? Blink(t, 0.8f) ? White : Gold : White, 1f);
            Box(W - 189f, y - 4f, W - 17f, y + 5f, new Vector4(0.22f, 0.17f, 0.07f, 0.9f)); Box(W - 189f, y - 4f, W - 189f + 172f * (1f - s.DumpWait / VectorSector.DumpEvery), y + 5f, ready ? Gold : A(Gold, 0.55f));
            // Momentum.
            if (s.Stacks > 0)
            {
                Text("MOMENTUM", 0f, y + 13f, 1.5f, Orange, 0.5f);
                for (int i = 0; i < VectorSector.MostStacks; i++) Quad(new Vector2(-39f + i * 16f, y - 4f), new Vector2(-28f + i * 16f, y - 4f), new Vector2(-24f + i * 16f, y + 5f), new Vector2(-35f + i * 16f, y + 5f), i < s.Stacks ? A(Orange, 0.45f + 0.55f * Mathf.Clamp01(s.StackLeft / VectorSector.StackFor * 1.5f)) : new Vector4(0.25f, 0.16f, 0.10f, 0.7f));
            }
        }

        void Brackets(float x0, float y0, float x1, float y1)
        {
            Box(x0, y0, x1, y1, new Vector4(0.02f, 0.04f, 0.10f, 0.62f));
            for (int k = 0; k < 4; k++)
            {
                float x = (k & 1) == 0 ? x0 : x1, y = (k & 2) == 0 ? y0 : y1, dx = (k & 1) == 0 ? 9f : -9f, dy = (k & 2) == 0 ? 9f : -9f;
                Line(new Vector2(x, y), new Vector2(x + dx, y), 1.6f, A(Neon, 0.9f)); Line(new Vector2(x, y), new Vector2(x, y + dy), 1.6f, A(Neon, 0.9f));
            }
        }

        void Words(bool manned)
        {
            float t = s.Age, top = H - 17f;
            Fade(new Vector2(-W, H), new Vector2(W, H), new Vector2(W, H - 46f), new Vector2(-W, H - 46f), new Vector4(0f, 0f, 0.02f, 0.75f), new Vector4(0f, 0f, 0.02f, 0f));
            Shadowed("1UP", -W + 14f, top, 2f, Lost); Shadowed(Six(s.Score), -W + 58f, top, 2f, Gold);
            Shadowed(Six(s.Hi), W - 14f, top, 2f, Gold, 1f); Shadowed("HI", W - 98f, top, 2f, Lost, 1f);
            switch (s.Now)
            {
                case Stage.Attract:
                    bool title = manned || Mathf.Repeat(t, 16f) < 9f;
                    if (title)
                    {
                        Dim(0.42f);
                        Title("VECTOR SECTOR", 62f, 8f);
                        Shadowed("ONE WAVE * DPS SOLDIER * BURST SMG", 0f, 8f, 2f, Orange, 0.5f);
                    }
                    if (Blink(t, 0.9f)) Shadowed(manned ? "PRESS START" : "INSERT COIN", 0f, title ? -62f : -H + 30f, title ? 4f : 2.5f, Gold, 0.5f);
                    if (title) Shadowed(manned ? "CREDIT 01" : "CREDIT 00", 0f, -H + 16f, 1.5f, White, 0.5f);
                    break;
                case Stage.Coin:
                    Dim(0.42f);
                    Title("VECTOR SECTOR", 62f, 8f);
                    Shadowed("CREDIT 01", 0f, -62f, 4f, White, 0.5f);
                    Box(-W, -H, W, H, A(White, 0.8f * Mathf.Clamp01(1f - s.Clock / 0.25f)));
                    break;
                case Stage.Ready:
                    Dim(0.30f);
                    Text("WAVE 01", 0f, 114f, 3f, Neon, 0.5f);
                    if (s.Clock > 0.15f) Split("GET READY", 0f, 72f, 6f, Gold);
                    Shadowed("DPS SOLDIER * BURST SMG", 0f, -58f, 2f, Orange, 0.5f);
                    break;
                case Stage.Wave:
                    Shadowed("WAVE 01", 0f, top, 2f, Neon, 0.5f);
                    Shadowed(s.Left + " LEFT", 0f, top - 17f, 1.5f, s.Left <= 10 ? Gold : White, 0.5f);
                    if (s.Clock < 0.9f) Split("GO!", 0f, 60f, 8f * (1f + 0.25f * Mathf.Clamp01(1f - s.Clock * 6f)), A(White, Mathf.Clamp01((0.9f - s.Clock) * 4f)));
                    break;
                case Stage.Cleared:
                    Dim(Mathf.Clamp01(s.Clock * 2f) * 0.5f);
                    Title("WAVE CLEARED", 74f, 7f);
                    if (s.Clock > 0.7f) Shadowed("HEALTH BONUS  +" + s.Bonus, 0f, 24f, 2f, White, 0.5f);
                    Ending();
                    break;
                case Stage.Over:
                    Dim(Mathf.Clamp01(s.Clock * 2f) * 0.55f);
                    Split("GAME OVER", 0f, 74f, 9f, Lost);
                    if (s.Clock > 0.7f) Shadowed(s.Left + " LEFT", 0f, 24f, 2f, White, 0.5f);
                    Ending();
                    break;
            }
        }

        void Ending()
        {
            if (s.Clock < 1f) return;
            bool best = s.Score > 0 && s.Score >= s.Hi;
            Shadowed("SCORE " + Six(s.Score), 0f, -8f, 3.5f, Gold, 0.5f);
            if (best && Blink(s.Age, 0.4f)) Shadowed("NEW HIGH SCORE!", 0f, -44f, 2.5f, Neon, 0.5f);
            if (s.Clock > VectorSector.AskAfter && Blink(s.Age, 0.9f)) Shadowed("PRESS START", 0f, -90f, 3f, White, 0.5f);
        }

        void Dim(float a) => Box(-W, -H, W, H, new Vector4(0.01f, 0.012f, 0.04f, a));

        /// <summary>Chrome, as in the menu: pale above, blue below, and deep blue behind it.</summary>
        void Title(string words, float y, float dot)
        {
            for (int k = 6; k >= 1; k--) Text(words, k * 0.8f, y - k * 1.1f, dot, Mix(Ink, new Vector4(0.03f, 0.10f, 0.34f, 1f), k / 6f), 0.5f);
            Glow(new Vector2(0f, y), 300f, A(Neon, 0.20f));
            Text(words, 0f, y, dot, new Vector4(0.93f, 0.98f, 1f, 1f), 0.5f, new Vector4(0.45f, 0.74f, 1f, 1f));
        }

        /// <summary>The colours don't quite meet, as in the intro.</summary>
        void Split(string words, float x, float y, float dot, Vector4 col)
        {
            Text(words, x + dot * 0.7f, y - dot * 0.7f, dot, A(Ink, 0.9f * col.w), 0.5f);
            Text(words, x - 2.2f, y, dot, new Vector4(1f, 0.2f, 0.5f, 0.55f * col.w), 0.5f); Text(words, x + 2.2f, y, dot, new Vector4(0.2f, 0.9f, 1f, 0.55f * col.w), 0.5f);
            Text(words, x, y, dot, col, 0.5f);
        }
    }
}
