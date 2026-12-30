using UnityEngine;

namespace Splash
{
    /// <summary>A limb of two bones, rounded at the joint: At(t, s) with t from 0 to 2 along it, and s from -1 to 1 across it.</summary>
    public struct Limb
    {
        public Vector2 A, B, C;
        /// <summary>How wide it is: along, to one side, to the other, and again.</summary>
        public float[] Wide;
        public float Much, End, Round;

        public Limb(Vector2 a, Vector2 b, Vector2 c, float[] wide, float much, float end = 1f, float round = 0.28f) { A = a; B = b; C = c; Wide = wide; Much = much; End = end; Round = round; }

        Vector2 Mid(float t)
        {
            if (Mathf.Abs(t - 1f) < Round)
            {
                float a = 1f - Round, u = (t - a) / (2f * Round);
                return Vector2.LerpUnclamped(A, B, a) * ((1f - u) * (1f - u)) + B * (2f * u * (1f - u)) + Vector2.LerpUnclamped(B, C, Round) * (u * u);
            }
            return t < 1f ? Vector2.LerpUnclamped(A, B, t) : Vector2.LerpUnclamped(B, C, t - 1f);
        }

        public Vector2 At(float t, float s)
        {
            int i = 0;
            while (i < Wide.Length - 6 && Wide[i + 3] < t) i += 3;
            float u = Mathf.Clamp01((t - Wide[i]) / (Wide[i + 3] - Wide[i])), v = u * u * (3f - 2f * u);
            int k = s < 0f ? 1 : 2;
            float r = Mathf.Lerp(Wide[i + k], Wide[i + 3 + k], v) * Mathf.LerpUnclamped(1f, End, t / 2f) * Much * s;
            Vector2 way = (Mid(t + 0.04f) - Mid(t - 0.04f)).normalized;
            return Mid(t) + new Vector2(-way.y, way.x) * r;
        }

        public Vector2 At(Vector2 v) => At(v.x, v.y);
    }

    /// <summary>Draws Rai and Gozu: one of them, in a pose, on a sheet.</summary>
    public sealed class Figure
    {
        const int Steps = 15;
        readonly Vector2[] a = new Vector2[Steps + 1], b = new Vector2[Steps + 1];
        Sheet g;
        Look look;
        Cloth c;
        float line;

        static Vector2 V(float x, float y) => new Vector2(x, y);

        // ---------------------------------------------------------------- limbs

        void Strip(in Limb l, float from, float to, in Pair pair, float sx, float sy, float wide)
        {
            for (int i = 0; i <= Steps; i++) { float t = Mathf.Lerp(from, to, i / (float)Steps); a[i] = l.At(t, -1f); b[i] = l.At(t, 1f); }
            g.Part(a, b, Steps + 1, pair, look.Ink, sx, sy, wide);
        }

        void Pen(in Limb l, float t0, float s0, float t1, float s1, float t2, float s2, float wide, in Fill f) => g.Pen(l.At(t0, s0), l.At(t1, s1), l.At(t2, s2), wide, f);

        static readonly float[] ArmWide = { -.2f, 3, 3, -.1f, 11, 12, .18f, 17, 17, .62f, 14, 16, 1, 11, 11, 1.28f, 14, 13, 1.7f, 10, 9.5f, 2, 8.5f, 8.5f };
        static readonly float[] LegWide = { -.08f, 27, 27, .3f, 31, 30, .8f, 25, 25, 1.05f, 23, 22, 1.45f, 25, 30, 1.78f, 20, 25, 1.9f, 11, 11 }, Ankle = { 1.82f, 15, 15, 1.98f, 13, 13 };
        static readonly float[] Body = { -.12f, 25, 25, .35f, 25, 25, .8f, 28, 29, 1.4f, 39, 41, 1.72f, 36, 35, 2, 17, 16 }, Neck = { 0, 13, 13, 2, 11, 11 };

        void Arm(Build c0, Vector2 s, Vector2 e, Vector2 w, float big)
        {
            float k = c0.K; var ink = look.Ink;
            if (c0.Big) big = 1f + (big - 1f) * 0.6f; // it is large enough as it is
            var l = new Limb(s, e, w, ArmWide, c0.Much * k, big);
            Strip(l, -.2f, 2f, c.Skin, 6, 6, line);
            Pen(l, .42f, -.95f, .36f, -.2f, .12f, .35f, 3.4f * k, ink);
            Pen(l, .45f, .3f, .75f, .45f, .98f, .1f, 2.6f * k, ink);
            if (c0.Big) { Pen(l, .5f, -.5f, .72f, -.35f, .92f, -.5f, 3f * k, ink); Pen(l, 1.05f, .1f, 1.16f, .5f, 1.27f, .4f, 3f * k, ink); }
            Strip(l, 1.3f, 2f, c.Wrap, 5, 6, 0f);
            for (float t = 1.3f; t < 1.95f; t += .15f) Pen(l, t, -1f, t + .05f, 0f, t + .1f, 1f, 2.6f * k, ink);
            Fist(w, Mathf.Atan2(w.y - e.y, w.x - e.x) * Mathf.Rad2Deg, (c0.Big ? 1.85f : 1.04f) * big);
        }

        static readonly Shape Hand = Shape.Round(.14f, -9, -11, 6, -14, 19, -11, 23, 0, 19, 11, 6, 13, -9, 10), Thumb = Shape.Round(.16f, -3, 2, 6, 0, 14, 3, 13, 9, 4, 11, -4, 9), Cuff = Shape.Poly(-12, -11, 5, -13.5f, 5, -4, -12, 1);
        static readonly Pair Grey = new Pair(Look.P, Fill.Hex(0x8f8f93));

        public void Fist(Sheet sheet, Look l, int who, float size) { g = sheet; look = l; c = l.Of[who]; line = 2.6f / Mathf.Max(1f, size * 0.42f); Fist(Vector2.zero, 0f, size); }

        void Fist(Vector2 at, float turn, float big)
        {
            // Dots would come out blotchy on it when it's drawn this large
            bool flat = look == Look.Page && big > 1.3f && big < 4f;
            Pair hand = flat ? Grey : c.Skin, wrap = flat ? Grey : c.Wrap;
            float l = line / Mathf.Max(1f, big * 0.75f);
            g.Save(); g.Move(at); g.Turn(turn); g.Size(big, big);
            g.Part(Hand, hand, look.Ink, 3, 4, l);
            for (int i = 0; i < 3; i++) { float y = i == 0 ? -5 : i == 1 ? 1 : 6.5f; g.Pen(V(23, y), V(16, y + .3f), V(9, y + .5f), 2.2f, look.Ink); }
            g.Part(Thumb, hand, look.Ink, 2, 3, l * .6f);
            g.Part(Cuff, wrap, look.Ink, 2, 3, l * .5f);
            g.Restore();
        }

        static readonly Shape Shoe = Shape.Round(.15f, -13, -8, 6, -10, 20, -3, 36, 3, 40, 10, 34, 15, 8, 15, -12, 15, -16, 4);

        void Leg(Build c0, Vector2 h, Vector2 kn, Vector2 n, float foot, float big)
        {
            float m = c0.K * (c0.Big ? 1.24f : 1f), k = c0.K;
            var l = new Limb(h, kn, n, LegWide, m, big);
            g.Save(); g.Move(n); g.Turn(foot); float s = k * (c0.Big ? 1.2f : 1f) * big; g.Size(s, s);
            g.Part(Shoe, c.Shoe, look.Ink, 3, 4, line);
            g.Pen(V(-10, 9), V(10, 10), V(36, 10), 2.4f, c.Sheen); g.Pen(V(2, -5), V(16, -1), V(28, 4), 2.4f, c.Sheen);
            g.Restore();
            Strip(l, -.08f, 1.9f, c.Pants, 9, 8, line);
            Fill f = c0.Big ? c.Sheen : look.Ink;
            Pen(l, 1f, -1f, .86f, -.35f, .62f, -.1f, 4 * k, f); Pen(l, 1.02f, .95f, .9f, .45f, .66f, .4f, 4 * k, f); Pen(l, 1.08f, -.9f, 1.22f, -.2f, 1.4f, .1f, 3.6f * k, f);
            Pen(l, 1.1f, .9f, 1.3f, .5f, 1.6f, .55f, 3.6f * k, f); Pen(l, 1.86f, -.7f, 1.66f, -.3f, 1.45f, -.45f, 3.4f * k, f); Pen(l, 1.87f, .6f, 1.72f, .25f, 1.55f, .1f, 3.2f * k, f);
            Pen(l, .05f, -.3f, .22f, -.05f, .45f, -.2f, 3.2f * k, f); Pen(l, .02f, .5f, .2f, .4f, .36f, .6f, 3 * k, f);
            var cuff = new Limb(h, kn, n, Ankle, m, big);
            a[0] = cuff.At(1.84f, -1f); a[1] = cuff.At(2f, -1f); b[0] = cuff.At(1.84f, 1f); b[1] = cuff.At(2f, 1f);
            g.Part(a, b, 2, c.Wrap, look.Ink, 4, 4, 2f);
        }

        // ---------------------------------------------------------------- heads

        static readonly Shape
            Mane = Shape.Spikes(4, -40, 0, -30, -8, .5f, -18, -34, 0, -66, -20, .9f, -42, -43, 0, -92, -60, 1.2f, -47, -68, 0, -84, -108, 1.3f, -34, -88, 0, -42, -136, 1.3f, -9, -98, 0, 2, -136, 1.2f, 18, -92, 0, 42, -114, 1, 27, -60, 0),
            Jaw = Shape.Round(.15f, -14, -56, 6, -66, 23, -56, 25.5f, -43, 23.5f, -36, 25.5f, -27, 21, -11, 14, -1, 7, 0, -6, -9, -14, -22, -17, -38),
            JawOpen = Shape.Round(.15f, -14, -56, 6, -66, 23, -56, 25.5f, -43, 23.5f, -36, 25.5f, -27, 21, -8.5f, 14, 4, 7, 5, -6, -7, -14, -22, -17, -38),
            Shaded = Shape.Poly(-20, -70, 30, -70, 27, -55, 20, -49, 10, -55, 2, -49, -8, -52, -12, -20, -22, -20),
            Ear = Shape.Round(.16f, -17, -38, -11, -41, -8, -34, -11, -25, -15, -26),
            Fringe = Shape.Spikes(-15, -46, 0, -15, -68, 0, 2, -77, 0, 20, -72, 0, 26, -62, 0, 38, -50, .3f, 23, -60, 0, 23, -47, .3f, 14, -60, 0, 8, -46, .3f, 3, -60, 0, -13, -26, .3f),
            Crown = Shape.Round(.17f, -26, -56, -20, -76, -2, -86, 14, -82, 20, -68, 0, -60, -14, -50),
            Plaster = Shape.Poly(13, -31, 24.5f, -30.5f, 24.3f, -26.5f, 13, -27),
            Shout = Shape.Poly(7, -17, 20, -18, 20.5f, -8, 15, -2, 9, -4), UpperTeeth = Shape.Poly(8, -17, 20, -18, 19.8f, -14.5f, 9, -13.8f), Teeth = Shape.Poly(7, -15, 20, -16, 19, -9, 9, -8);
        static readonly Pair Throat = new Pair(Fill.Hex(0x5a0d14)), Bone = new Pair(Look.White);
        static readonly float[][] ManeLines =
        {
            new float[] { -20, -58, -40, -66, -62, -64 }, new float[] { -16, -68, -34, -84, -54, -92 }, new float[] { -4, -76, -16, -96, -26, -112 },
            new float[] { 8, -74, 8, -92, 6, -110 }, new float[] { 18, -68, 24, -80, 31, -94 }, new float[] { -18, -48, -32, -42, -46, -34 },
        };

        void Hairs(float[][] lines, Vector2 v, float wide, in Fill f, bool inside)
        {
            foreach (var p in lines) g.Pen(V(p[0], p[1]), V(p[2], p[3]) - v * .35f, V(p[4], p[5]) - v * .7f, wide, f, .35f, inside);
        }

        void Rai(Face face, Vector2 v, float l)
        {
            var ink = look.Ink; bool hurt = face == Face.Hurt, shout = face == Face.Shout;
            g.Part(Mane, c.Hair, ink, 7, 9, l, v);
            g.Part(shout ? JawOpen : Jaw, c.Skin, ink, 5, 4, l);
            g.Fixed(Shaded, c.Skin.Shade, true);
            g.Part(Ear, c.Skin, ink, 2, 2, l * .6f);
            g.Pen(V(-14, -36), V(-11, -34), V(-12, -29), 1.6f, ink);
            void Eye(float x, float w)
            {
                if (hurt) { g.Pen(V(x - w * .5f, -39), V(x + w * .4f, -34), V(x - w * .4f, -30), 3, ink, .1f, false); return; }
                Vector2[] e = few; e[0] = V(x - w * .58f, -41); e[1] = V(x + w * .55f, -36); e[2] = V(x + w * .5f, -31.5f); e[3] = V(x - w * .1f, -29.5f); e[4] = V(x - w * .45f, -31.5f);
                Clipped(e, 5, c.White);
                g.Oval(x + w * .14f, -34.4f, w * .25f, 5.2f, c.Iris, true); g.Oval(x + w * .17f, -34.6f, w * .12f, w * .12f, ink, true);
                g.Pen(V(x - w * .8f, -42.5f), V(x, -39.6f), V(x + w * .66f, -35.2f), 4, ink, .2f, false); g.Pen(V(x - w * .3f, -29.4f), V(x + w * .1f, -28.8f), V(x + w * .45f, -31), 1.3f, ink, .35f, false);
            }
            Eye(4.5f, 15); Eye(20.5f, 8);
            g.Pen(V(-7, -50), V(4, -48), V(14, -41.5f), 5.4f, ink, .3f, false); g.Pen(V(27, -47), V(22, -45), V(16.5f, -41.5f), 4.4f, ink, .3f, false);
            g.Pen(V(20, -29), V(24, -23.5f), V(19, -22), 2, ink, .35f, false); g.Pen(V(-3, -23), V(2, -20), V(3, -15), 1.5f, ink, .35f, false);
            g.Part(Plaster, c.Wrap, ink, 0, 1, 1);
            if (shout) { g.Part(Shout, Throat, ink, 0, 0, 1.5f); g.Fixed(UpperTeeth, Look.White, true); }
            else if (hurt || face == Face.Grit)
            {
                g.Part(Teeth, Bone, ink, 0, 0, 1.4f); g.Pen(V(8, -11.5f), V(14, -12), V(20, -12.6f), 1.3f, ink);
                for (int x = 11; x < 18; x += 3) g.Pen(V(x, -16), V(x, -12), V(x + .2f, -8), 1.1f, ink);
            }
            else g.Pen(V(8, -11), V(14, -12.5f), V(20, -14), 2.4f, ink, .2f, false);
            g.Part(Fringe, c.Hair, ink, 4, 6, l, v);
            g.Fixed(Crown, c.Hair.Lit);
            Hairs(ManeLines, v, 2.4f, ink, false);
        }

        readonly Vector2[] few = new Vector2[8];

        /// <summary>Something small whose inside is drawn after it. Without a line round it.</summary>
        void Clipped(Vector2[] p, int n, in Fill f)
        {
            // The two halves of a ring are the sides of a strip
            int half = n / 2;
            for (int i = 0; i <= half; i++) { a[i] = p[i]; b[i] = p[Mathf.Max(half, n - 1 - i)]; }
            g.Part(a, b, half + 1, new Pair(f), look.Ink, 0, 0, 0f);
        }

        static readonly Shape
            Shag = Shape.Spikes(10, -44, 0, -20, 30, .8f, -22, -4, 0, -58, 26, 1, -34, -18, 0, -84, -6, 1.2f, -40, -38, 0, -96, -48, 1.3f, -36, -56, 0, -84, -92, 1.3f, -24, -70, 0, -48, -116, 1.2f, -2, -78, 0, -6, -112, 1, 16, -72, 0),
            Mask = Shape.Round(.15f, -15, -52, 4, -65, 22, -60, 31, -48, 29, -38, 37, -26, 31, -18, 30, -4, 20, 5, 4, 5, -10, -8, -17, -28),
            MaskOpen = Shape.Round(.15f, -15, -52, 4, -65, 22, -60, 31, -48, 29, -38, 37, -26, 31, -18, 30, 4, 20, 13, 4, 13, -10, -8, -17, -28),
            Horn = Shape.Round(.15f, -9, 3, -7, -16, 6, -36, 26, -48, 15, -28, 9, -10, 9, 4),
            HoleN = Shape.Poly(-7, -44, 10, -36, 13, -28, 2, -26, -7, -33), HoleF = Shape.Poly(29, -43, 20, -36, 18, -28, 25, -27, 30, -33),
            EyeN = Shape.Poly(-2, -36, 9, -32, 8, -29.5f, 1, -30), EyeF = Shape.Poly(27, -36, 20.5f, -32, 21, -29.5f, 26, -31),
            Maw = Shape.Poly(3, -14, 16, -18, 33, -15, 30, -2, 18, 1, 6, -1), MawOpen = Shape.Poly(3, -14, 16, -18, 33, -15, 30, 6, 18, 9, 6, 7),
            TuskN = Shape.Round(.14f, 5, -1, 5, -11, 2, -20, 10, -12, 11, 0), TuskF = Shape.Round(.14f, 26, -1, 27, -10, 32, -20, 32, -8, 30, 0);
        static readonly float[][] ShagLines =
        {
            new float[] { -24, -30, -46, -24, -70, -12 }, new float[] { -26, -48, -52, -52, -80, -50 }, new float[] { -20, -62, -44, -76, -68, -84 }, new float[] { -16, -14, -34, 0, -48, 16 }, new float[] { -8, -72, -22, -90, -38, -104 },
        };
        static readonly Color32 Hollow = Fill.Hex(0x0b070c);

        void Gozu(Face face, Vector2 v, float l)
        {
            var ink = look.Ink; bool open = face == Face.Shout || face == Face.Hurt; float o = open ? 8f : 0f;
            g.Part(Shag, c.Hair, ink, 7, 7, l * 1.1f, v);
            Hairs(ShagLines, v, 3.4f, c.Sheen, true);
            void Horns(float x, float y, float s)
            {
                g.Save(); g.Move(x, y); g.Size(s, s);
                g.Part(Horn, c.Horn, ink, 4, 5, l);
                for (int i = 0; i < 3; i++) { float q = i == 0 ? .2f : i == 1 ? .42f : .62f; g.Pen(V(-9 + q * 12, -36 * q), V(2 + q * 9, -38 * q + 2), V(11 + q * 6, -34 * q), 2, ink); }
                g.Restore();
            }
            Horns(22, -58, .85f);
            g.Part(open ? MaskOpen : Mask, c.Mask, ink, 6, 6, l);
            g.Pen(V(-12, -51), V(2, -46), V(14, -36), 6.5f, ink, .25f, false); g.Pen(V(33, -49), V(26, -44), V(17, -36), 5.5f, ink, .25f, false);
            g.Fixed(HoleN, Hollow); g.Fixed(HoleF, Hollow);
            g.Fixed(EyeN, c.White); g.Fixed(EyeF, c.White);
            g.Oval(5, -31.6f, 2, 2, c.Iris); g.Oval(23, -31.6f, 1.6f, 1.6f, c.Iris);
            g.Pen(V(2, -56), V(12, -50), V(16, -42), 2.4f, ink, .35f, false); g.Pen(V(24, -57), V(20, -50), V(18, -43), 2.4f, ink, .35f, false);
            g.Pen(V(14, -34), V(17, -25), V(25, -22), 2.6f, ink, .35f, false); g.Pen(V(30, -25), V(34, -23), V(31, -19), 2.6f, ink, .35f, false); g.Pen(V(-6, -22), V(0, -17), V(0, -6), 2.6f, ink, .35f, false);
            g.Part(open ? MawOpen : Maw, new Pair(Hollow), ink, 0, 0, 1.8f);
            for (int i = 0; i < 4; i++) { float x = i == 0 ? 7 : 6 + i * 6, y = i == 0 ? -14.5f : i == 2 ? -17 : -16; g.Tri(V(x - 2, y), V(x + 2.4f, y - .6f), V(x + .4f, y + 6), Look.White); }
            for (int x = 13; x < 24; x += 5) g.Tri(V(x - 2, o), V(x + 2.4f, o), V(x, -5 + o), Look.White);
            g.Save(); g.Move(0, o); g.Part(TuskN, c.Horn, ink, 1, 1, 1.4f); g.Part(TuskF, c.Horn, ink, 1, 1, 1.4f); g.Restore();
            Horns(-3, -56, 1f);
        }

        /// <summary>Only the head, for the panels and the portraits. wide: how thick the lines are.</summary>
        public void Head(Sheet sheet, Look l, int who, Face face, float wide)
        {
            g = sheet; look = l; c = l.Of[who]; line = wide;
            if (who == 0) Rai(face, Vector2.zero, wide); else Gozu(face, Vector2.zero, wide);
        }

        // ---------------------------------------------------------------- cloth in the wind

        readonly Vector2[] mid = new Vector2[5];

        /// <summary>A long end of the scarf or the sash, through these points.</summary>
        public void Ribbon(Sheet sheet, Look l, int who, Vector2[] p, int n, float wide)
        {
            g = sheet; look = l; c = l.Of[who];
            // Twice as many points, so that it bends softly
            int m = Mathf.Min(Steps, (n - 1) * 2);
            Vector2 On(float t) { int i = Mathf.Min(n - 2, (int)t); float u = t - i; Vector2 q = p[Mathf.Max(0, i - 1)], r = p[i], s = p[i + 1], w = p[Mathf.Min(n - 1, i + 2)]; return (r * 2f + (s - q) * u + (q * 2f - r * 5f + s * 4f - w) * (u * u) + (r * 3f - q - s * 3f + w) * (u * u * u)) * .5f; }
            for (int i = 0; i <= m; i++)
            {
                float t = i * (n - 1) / (float)m;
                Vector2 at = On(t), way = (On(Mathf.Min(n - 1, t + .1f)) - On(Mathf.Max(0f, t - .1f))).normalized;
                var off = new Vector2(-way.y, way.x) * (wide * (.55f + .6f * i / m));
                a[i] = at + off; b[i] = at - off;
            }
            b[m] = Vector2.Lerp(b[m], b[m - 2], .8f); // cut at a slant
            for (int i = 0; i < 5; i++) mid[i] = Vector2.zero;
            g.Part(a, b, m + 1, c.Scarf, look.Ink, 0, 6, 2.6f);
            for (int side = 0; side < 2; side++)
            {
                for (int i = 0; i < 5; i++) { int at = Mathf.Min(m, 1 + i * (m - 1) / 4); mid[i] = Vector2.Lerp(a[at], b[at], side == 0 ? .34f : .7f); }
                g.Pen(mid, 5, 2.4f, look.Ink);
            }
        }

        // ---------------------------------------------------------------- all of them

        static readonly Vector2[] Vee =
        {
            V(1.98f, .1f), V(1.7f, 0), V(1.3f, .2f), V(.8f, .3f), V(.2f, .35f), V(1.98f, .75f), V(1.6f, .82f), V(1.2f, .72f), V(.7f, .66f), V(.2f, .55f),
        };

        /// <param name="who">0 Rai, 1 Gozu.</param>
        /// <param name="x">Where the lowest point of them stands, and which way they look (1 or -1).</param>
        /// <param name="wind">What pulls at their hair.</param>
        public Bones Draw(Sheet sheet, Look l, int who, Pose p, float x, float y, int face, Vector2 wind)
        {
            g = sheet; look = l; c = l.Of[who];
            var o = Build.Of[who]; var v = p.V; float k = o.K; bool big = o.Big; Fill ink = look.Ink;
            line = 2.6f * (big ? 1.12f : 1f);
            var j = Bones.Of(p, o);
            g.Anchor(x, y);
            g.Save(); g.Move(x, y - j.Low); g.Size(face, 1f);
            var pull = V(wind.x * face, wind.y);

            Arm(o, j.SF, j.EF, j.WF, v[Pose.BigF]);
            Leg(o, j.HF, j.KF, j.NF, v[Pose.LegF + 2], v[Pose.BigLegF]);
            if (!p.Over) Leg(o, j.HN, j.KN, j.NN, v[Pose.LegN + 2], v[Pose.BigLegN]);

            float w = big ? 1.72f : 1f;
            var t = new Limb(Vector2.zero, j.Mid, j.Chest, Body, w * k, 1f, .4f);
            void Q(float t0, float s0, float t1, float s1, float t2, float s2, float wide, in Fill f, bool inside = true) => g.Pen(t.At(t0, s0), t.At(t1, s1), t.At(t2, s2), wide * k, f, .35f, inside);
            if (!big)
            {
                Strip(t, -.12f, 2f, c.Jacket, 9, 4, line);
                Q(1.5f, -.9f, 1.2f, -.5f, .9f, -.55f, 3, c.Sheen); Q(1.1f, -.95f, .85f, -.5f, .6f, -.35f, 3, c.Sheen); Q(1.75f, -.7f, 1.55f, -.4f, 1.4f, -.35f, 3, c.Sheen);
                for (int i = 0; i < 5; i++) { a[i] = t.At(Vee[i]); b[i] = t.At(Vee[i + 5]); }
                g.Part(a, b, 5, c.Skin, ink, 6, 2, 2);
                Q(1.42f, .12f, 1.3f, .45f, 1.36f, .78f, 3.4f, ink); Q(1.24f, .5f, .9f, .5f, .5f, .48f, 2.4f, ink); Q(1f, .34f, .98f, .48f, 1.02f, .62f, 2, ink); Q(.72f, .34f, .7f, .46f, .74f, .6f, 2, ink);
                few[0] = t.At(1.98f, .04f); few[1] = t.At(1.7f, -.05f); few[2] = t.At(1.3f, .15f); few[3] = t.At(.8f, .25f); few[4] = t.At(.2f, .3f); g.Pen(few, 5, 6 * k, c.Trim.Lit, .35f, false);
                few[0] = t.At(1.98f, .84f); few[1] = t.At(1.6f, .9f); few[2] = t.At(1.2f, .8f); few[3] = t.At(.7f, .73f); few[4] = t.At(.2f, .62f); g.Pen(few, 5, 5 * k, c.Trim.Lit, .35f, false);
            }
            else
            {
                Strip(t, -.12f, 2f, c.Skin, 12, 6, line);
                Q(1.72f, .3f, 1.5f, .3f, 1.24f, .28f, 4, ink); Q(1.28f, -.75f, 1.14f, -.2f, 1.26f, .28f, 6.5f, ink); Q(1.26f, .28f, 1.12f, .62f, 1.26f, .92f, 5.5f, ink); Q(1.1f, .3f, .7f, .32f, .2f, .3f, 4, ink);
                for (int i = 0; i < 3; i++) { float at = .92f - .24f * i; Q(at, -.12f, at - .07f, .1f, at, .28f, 3.6f, ink); Q(at, .33f, at - .07f, .5f, at, .68f, 3.2f, ink); }
                Q(1.05f, -.85f, .92f, -.5f, .95f, -.3f, 3.4f, ink); Q(.85f, -.88f, .72f, -.55f, .75f, -.32f, 3.4f, ink); Q(.6f, -.9f, .4f, -.5f, .15f, -.35f, 3.6f, ink); Q(1.2f, .1f, 1.17f, .02f, 1.21f, -.04f, 3, ink);
                Q(1.62f, -.5f, 1.45f, -.22f, 1.3f, .05f, 4.5f, c.Mask.Lit); Q(1.36f, -.52f, 1.46f, -.2f, 1.6f, .06f, 4.5f, c.Mask.Lit); // an old cross-shaped scar
            }
            // What is tied round the waist
            a[0] = t.At(0f, -1.12f); a[1] = t.At(.02f, 0f); a[2] = t.At(0f, 1.12f); b[0] = t.At(.27f, -1.1f); b[1] = t.At(.3f, 0f); b[2] = t.At(.27f, 1.1f);
            g.Part(a, b, 3, c.Scarf, ink, 2, 5, line);
            Q(.18f, -1f, .13f, 0f, .19f, 1f, 2.4f, ink); Q(.08f, -1f, .07f, -.3f, .12f, .3f, 2, ink);
            if (p.Over) Leg(o, j.HN, j.KN, j.NN, v[Pose.LegN + 2], v[Pose.BigLegN]);
            if (!big)
                for (int i = 0; i < 2; i++)
                {
                    float at = (i == 0 ? 118f : 96f) + pull.x * 3f; Vector2 q = t.At(.12f, .7f), e = q + Bones.Dir(at) * (i == 0 ? 48f : 40f), n = Bones.Dir(at + 90f);
                    a[0] = q + n * 5f; a[1] = e + n * 9f; b[0] = q - n * 5f; b[1] = e - n * 4f;
                    g.Part(a, b, 2, c.Scarf, ink, 3, 3, 2);
                }
            else
                for (int i = 0; i < 9; i++)
                {
                    float u = i / 8f; var q = t.At(Mathf.Lerp(1.86f, 1.1f, Mathf.Pow(Mathf.Sin(u * Mathf.PI), .8f)), Mathf.Lerp(-.62f, .82f, u));
                    g.Save(); g.Move(q); g.Size(k, k); g.Part(Bead, c.Beads, ink, 3, 4, 2.2f); g.Restore();
                }

            float turn = v[Pose.Ht];
            var neck = new Limb(j.Chest - j.U2 * (14f * k), j.Chest, j.Head + Bones.Dir(turn - 90f) * (14f * k), Neck, w * k);
            for (int i = 0; i < 4; i++) { a[i] = neck.At(i * 2f / 3f, -1f); b[i] = neck.At(i * 2f / 3f, 1f); }
            g.Part(a, b, 4, c.Skin, ink, 5, 0, line);
            float hs = k * (big ? 1.02f : 1.04f), cr = Mathf.Cos(-turn * Mathf.Deg2Rad), sr = Mathf.Sin(-turn * Mathf.Deg2Rad);
            var blown = V(pull.x * cr - pull.y * sr, pull.x * sr + pull.y * cr);
            g.Save(); g.Move(j.Head); g.Turn(turn); g.Size(hs, hs);
            if (big) Gozu(p.Face, blown, line); else Rai(p.Face, blown, line);
            g.Restore();
            if (!big)
            {
                g.Save(); g.Move(j.Chest); g.Skew(j.F2.x, j.F2.y, j.U2.x, j.U2.y);
                g.Part(Collar, c.Scarf, ink, 3, 6, line);
                g.Pen(V(-22, 2), V(0, -2), V(28, -2), 3, ink); g.Pen(V(-16, -8), V(4, -11), V(22, -8), 2.6f, ink);
                g.Restore();
            }
            Arm(o, j.SN, j.EN, j.WN, v[Pose.BigN]);
            g.Restore();
            return j;
        }

        static readonly Shape Collar = Shape.Round(.16f, -25, -6, -20, 9, -4, 12, 16, 10, 30, 2, 27, -11, 8, -18, -14, -16), Bead = Shape.Round(.18f, 9.5f, 0, 6.7f, 6.7f, 0, 9.5f, -6.7f, 6.7f, -9.5f, 0, -6.7f, -6.7f, 0, -9.5f, 6.7f, -6.7f);
    }
}
