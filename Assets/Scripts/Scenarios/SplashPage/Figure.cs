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

    /// <summary>
    /// Draws Rai and Gozu: one of them, in a pose, on a sheet. Whatever they wear is laid onto their limbs (Sheet.Part with a Limb), so it
    /// bends along with them: in those shapes the first number is how far along the limb a point is, and the second how far across.
    /// </summary>
    public sealed class Figure
    {
        const int Steps = 15;
        /// <summary>Dots on a fighter are this much closer together than on the sky: they have to read as a shade.</summary>
        const float Fine = 0.56f;
        readonly Vector2[] a = new Vector2[Steps + 1], b = new Vector2[Steps + 1], few = new Vector2[8];
        Sheet g;
        Look look;
        Cloth c;
        float line;

        static Vector2 V(float x, float y) => new Vector2(x, y);

        void Begin(Sheet sheet, Look l, int who, float wide) { g = sheet; look = l; c = l.Of[who]; line = wide; g.Fine = Fine; }

        // ---------------------------------------------------------------- limbs

        void Strip(in Limb l, float from, float to, in Pair pair, float sx, float sy, float wide)
        {
            for (int i = 0; i <= Steps; i++) { float t = Mathf.Lerp(from, to, i / (float)Steps); a[i] = l.At(t, -1f); b[i] = l.At(t, 1f); }
            g.Part(a, b, Steps + 1, pair, look.Ink, sx, sy, wide);
        }

        void Pen(in Limb l, float t0, float s0, float t1, float s1, float t2, float s2, float wide, in Fill f) => g.Pen(l.At(t0, s0), l.At(t1, s1), l.At(t2, s2), wide, f);

        static readonly float[]
            ArmWide = { -.2f, 4, 4, -.08f, 13, 13, .2f, 19, 18, .5f, 15.5f, 17.5f, .9f, 11, 12, 1.06f, 11.5f, 12.5f, 1.3f, 15.5f, 14, 1.65f, 11.5f, 11, 2, 8.5f, 8.5f },
            LegWide = { -.08f, 26, 26, .28f, 32, 30, .7f, 27, 26, 1f, 24, 22, 1.25f, 25, 29, 1.48f, 25, 31, 1.62f, 15, 18 },
            ShinWide = { 1.4f, 14, 17, 1.6f, 13.5f, 17, 1.85f, 11, 12.5f, 2, 12, 12 },
            WideLeg = { -.08f, 29, 29, .3f, 33, 32, .7f, 30, 30, 1.05f, 29, 32, 1.4f, 31, 37, 1.72f, 33, 41, 1.9f, 33, 42 },
            Broad = { -.12f, 24, 24, .35f, 23, 24, .8f, 27, 28.5f, 1.4f, 35, 41, 1.72f, 28, 36, 2, 11, 16 }, Body = { -.12f, 24, 24, .35f, 23, 24, .8f, 27, 28.5f, 1.4f, 37, 41, 1.72f, 36, 37, 2, 19, 18 }, Neck = { 0, 14, 14, 2, 11, 11 };

        static readonly Shape
            // The side of an arm away from the light: below the shoulder, and along the forearm
            ArmShade = Shape.Poly(.02f, 1.2f, .1f, .55f, .3f, .28f, .52f, .5f, .72f, .18f, .98f, .42f, 1.1f, .02f, 1.3f, .3f, 1.62f, .2f, 2f, .35f, 2f, 1.2f, 1f, 1.3f),
            Sleeve = Shape.Poly(-.24f, -1.2f, .04f, -1.16f, .28f, -1.18f, .2f, -.55f, .31f, -.1f, .19f, .35f, .27f, .8f, .1f, 1.16f, -.24f, 1.2f),
            SleeveEdge = Shape.Poly(.22f, -1.2f, .3f, -1.2f, .22f, -.55f, .33f, -.1f, .21f, .35f, .29f, .85f, .22f, 1.2f, .18f, 1.2f, .21f, .8f, .13f, .35f, .25f, -.1f, .14f, -.55f),
            // Black flames round an oni's shoulder, and the iron on his forearm
            FlameA = Shape.Poly(-.06f, -1.1f, .2f, -1.15f, .56f, -.86f, .28f, -.62f, .62f, -.3f, .3f, -.28f, .5f, .12f, .16f, -.02f, .18f, .34f, -.02f, .1f),
            FlameB = Shape.Poly(.62f, -1.15f, .84f, -1.15f, .9f, -.5f, .8f, -.1f, .92f, .4f, .7f, 0f, .74f, -.6f),
            Iron = Shape.Poly(1.22f, -1.16f, 1.5f, -1.2f, 1.88f, -1.22f, 1.94f, -.4f, 1.84f, 0f, 1.94f, .4f, 1.88f, 1.22f, 1.5f, 1.18f, 1.2f, 1.14f, 1.3f, .5f, 1.08f, 0f, 1.3f, -.5f),
            // Folds: where the cloth hangs away from the light, jagged as a brush leaves it
            FoldBack = Shape.Poly(-.1f, 1.2f, -.06f, .5f, .14f, .74f, .34f, .34f, .46f, .72f, .74f, .56f, .96f, -.12f, 1.02f, .46f, 1.2f, .2f, 1.24f, .6f, 1.46f, .1f, 1.5f, .52f, 1.64f, .1f, 1.64f, 1.2f),
            FoldKnee = Shape.Poly(.95f, 1.2f, .94f, .6f, .98f, .02f, 1.03f, .55f, 1.12f, .34f, 1.08f, .8f, 1.09f, 1.2f),
            FoldHip = Shape.Poly(-.1f, -.7f, .12f, -.3f, .44f, -.34f, .16f, -.12f, .3f, .2f, .04f, .02f, -.1f, .1f),
            Hem = Shape.Poly(1.6f, -1f, 1.8f, -1.04f, 1.93f, -1.1f, 1.84f, -.78f, 1.96f, -.6f, 1.85f, -.34f, 1.98f, -.08f, 1.86f, .16f, 1.97f, .44f, 1.85f, .62f, 1.95f, .88f, 1.84f, 1.06f, 1.6f, 1f);

        void Arm(Build c0, Vector2 s, Vector2 e, Vector2 w, float big, bool open)
        {
            float k = c0.K; var ink = look.Ink;
            if (c0.Big) big = 1f + (big - 1f) * 0.6f; // it is large enough as it is
            var l = new Limb(s, e, w, ArmWide, c0.Much * k, big);
            Strip(l, -.2f, 2f, c.Skin, 3, 3, line);
            g.Fixed(ArmShade, l, c.Skin.Shade);
            Pen(l, .46f, -1f, .4f, -.3f, .14f, .3f, 3.6f * k, ink); Pen(l, .4f, -.1f, .5f, .26f, .46f, .7f, 2.8f * k, ink);
            Pen(l, .52f, .2f, .76f, .36f, .96f, .1f, 2.6f * k, ink); Pen(l, 1f, -.5f, 1.05f, .1f, 1f, .6f, 2.4f * k, ink);
            if (c0.Big)
            {
                Pen(l, .56f, -.66f, .74f, -.42f, .94f, -.62f, 3.2f * k, ink);
                g.Fixed(FlameA, l, c.Mark); g.Fixed(FlameB, l, c.Mark);
                g.Part(Iron, l, c.Iron, ink, 5, 6, line * .9f);
                Pen(l, 1.34f, -.9f, 1.3f, -.5f, 1.16f, 0f, 3f * k, c.Gleam); Pen(l, 1.5f, -.95f, 1.66f, -.82f, 1.82f, -.95f, 4f * k, c.Gleam);
                for (int i = 0; i < 3; i++) { var q = l.At(1.42f + .18f * i, i % 2 == 0 ? .1f : .12f); g.Oval(q.x, q.y, 5.4f, 5.4f, c.Gleam, true); g.Oval(q.x - 1f, q.y - 1.3f, 3f, 3f, c.White, true); }
            }
            else
            {
                g.Part(Sleeve, l, c.Jacket, ink, 2, 2, line * .8f);
                g.Fixed(SleeveEdge, l, c.Trim.Lit);
                Pen(l, -.05f, -.5f, .04f, -.2f, .1f, .3f, 2.6f, c.Sheen); Pen(l, 0f, -.9f, .1f, -.8f, .14f, -.55f, 2.4f, c.Sheen);
                Strip(l, 1.24f, 2f, c.Wrap, 4, 5, line * .7f);
                for (float t = 1.3f; t < 1.95f; t += .13f) Pen(l, t, -1.1f, t + .09f, 0f, t + .05f, 1.1f, 2.1f, ink);
                Pen(l, 1.42f, -.9f, 1.6f, .1f, 1.82f, .9f, 2.1f, ink);
            }
            float turn = Mathf.Atan2(w.y - e.y, w.x - e.x) * Mathf.Rad2Deg, size = (c0.Big ? 1.72f : 1.04f) * big;
            if (open) Palm(w, turn, size); else Fist(w, turn, size);
        }

        static readonly Shape
            Back = Shape.Round(.14f, -9, -10, 0, -12, 10, -14, 16, -12, 17, 0, 15, 11, 6, 13, -9, 10),
            Knuckle = Shape.Round(.15f, 7, -3.6f, 16, -4.4f, 23, -3.4f, 24.5f, 0, 23, 3.3f, 15, 3.8f, 7, 3.4f),
            Thumb = Shape.Round(.16f, -4, 1, 3, -3, 9, -1, 15, 1, 18.5f, 5, 17, 9.5f, 11, 9, 4, 9, -3, 9),
            Nail = Shape.Round(.16f, 13.5f, 3.4f, 17, 4.6f, 16.6f, 8, 13.2f, 7),
            Cuff = Shape.Poly(-12, -10.5f, -2, -12.4f, 1, -5, -3, 2, 0, 11, -12, 10),
            Hand = Shape.Round(.14f, -9, -8, 4, -11, 14, -10, 17, -2, 14, 8, 4, 10, -9, 8),
            Finger = Shape.Round(.16f, -2, -3.2f, 8, -3.6f, 17, -2.4f, 20, 0, 17, 2.4f, 8, 3.2f, -2, 3.2f),
            Claw = Shape.Poly(15, -2.6f, 27, 1.2f, 15, 2.6f);

        /// <summary>Only the fist, for the panels and for what a flurry leaves in the air.</summary>
        public void Fist(Sheet sheet, Look l, int who, float size) { Begin(sheet, l, who, size > 4f ? 3.8f : 2.6f / Mathf.Max(1f, size * 0.42f)); g.Fine = size > 4f ? 1f : Fine; Fist(Vector2.zero, 0f, size); g.Fine = 1f; }

        void Fist(Vector2 at, float turn, float big)
        {
            float l = line / Mathf.Max(1f, big * 0.75f); Fill ink = look.Ink;
            g.Save(); g.Move(at); g.Turn(turn); g.Size(big, big);
            g.Part(Back, c.Skin, ink, 2, 3, l);
            // Four fingers, rolled up, the lowest first
            for (int i = 3; i >= 0; i--)
            {
                g.Save(); g.Move(i == 0 ? -1f : i == 3 ? -2.6f : 0f, -9.6f + i * 6.3f); g.Turn(-4f + i * 3.5f);
                g.Part(Knuckle, c.Skin, ink, 2.4f, 1.8f, l * .8f);
                g.Pen(V(17.5f, -4), V(18.6f, 0), V(17.5f, 3.6f), 1.5f, ink);
                g.Restore();
            }
            g.Part(Thumb, c.Skin, ink, 1.6f, 2.4f, l * .85f);
            g.Pen(V(8, -1.6f), V(9.6f, 2), V(8.6f, 5), 1.5f, ink);
            g.Part(Nail, c.Skin, ink, 0, 0, l * .4f);
            g.Part(Cuff, c.Wrap, ink, 2, 3, l * .6f);
            g.Pen(V(-12, -3.4f), V(-6, -4.4f), V(0, -6), 1.6f, ink); g.Pen(V(-12, 3.6f), V(-6, 3.4f), V(-1, 4.6f), 1.6f, ink);
            g.Restore();
        }

        /// <summary>A hand that isn't closed.</summary>
        void Palm(Vector2 at, float turn, float big)
        {
            float l = line / Mathf.Max(1f, big * 0.75f); Fill ink = look.Ink;
            bool claws = !c.Claw.Flat || c.Claw.Lit.Dots > 0f;
            g.Save(); g.Move(at); g.Turn(turn); g.Size(big, big);
            for (int i = 3; i >= 0; i--)
            {
                g.Save(); g.Move(11f - (i == 3 ? 3f : 0f), -7f + i * 4.9f); g.Turn(-20f + i * 13f); float far = i == 0 || i == 2 ? .96f : i == 1 ? 1.06f : .8f; g.Size(far, 1f);
                if (claws) g.Part(Claw, c.Claw, ink, 1, 1, l * .6f);
                g.Part(Finger, c.Skin, ink, 1.6f, 1.8f, l * .8f);
                g.Pen(V(9, -3), V(10, 0), V(9, 3), 1.3f, ink);
                g.Restore();
            }
            g.Part(Hand, c.Skin, ink, 2, 3, l);
            g.Pen(V(3, 3), V(8, -1), V(13, -2), 1.6f, ink);
            g.Save(); g.Move(1f, 5f); g.Turn(52f); g.Size(.82f, 1.25f); g.Part(Finger, c.Skin, ink, 1.6f, 1.8f, l * .8f); g.Restore();
            g.Part(Cuff, c.Wrap, ink, 2, 3, l * .6f);
            g.Restore();
        }

        static readonly Shape
            Boot = Shape.Round(.14f, -13, -12, 0, -15, 11, -13, 17, -4, 27, 0, 37, 4, 40, 10, 38, 15, 8, 15, -13, 15, -16, 6),
            Sole = Shape.Poly(-17, 10.5f, 2, 11.5f, 12, 9.5f, 40.5f, 10.5f, 40, 16, -15, 16),
            Cleft = Shape.Poly(26, 1, 30, 1, 33, 10, 30, 10),
            Foot = Shape.Round(.14f, -12, -12, 0, -14, 11, -11, 22, -4, 32, 1, 37, 7, 37, 13, 8, 14, -12, 14, -17, 5),
            Toe = Shape.Round(.16f, -6, -4, 2, -5, 7, -1, 7, 4, -6, 4), Talon = Shape.Poly(5, -2.5f, 15, 3.5f, 5, 4);

        void Leg(Build c0, Vector2 h, Vector2 kn, Vector2 n, float foot, float big)
        {
            float m = c0.K * (c0.Big ? 1.2f : 1f), k = c0.K; Fill ink = look.Ink;
            g.Save(); g.Move(n); g.Turn(foot); float s = k * (c0.Big ? 1.2f : 1f) * big; g.Size(s, s);
            if (c0.Big)
            {
                // Bare, with talons, on a sole of straw
                g.Part(Sole, c.Wrap, ink, 1, 2, line * .8f);
                g.Part(Foot, c.Skin, ink, 3, 5, line);
                for (int i = 0; i < 3; i++) { g.Save(); g.Move(23f + i * 5.5f, 3f + i * 3f); g.Part(Talon, c.Claw, ink, 1, 1, line * .5f); g.Part(Toe, c.Skin, ink, 1, 2, line * .6f); g.Restore(); }
                g.Pen(V(-4, -10), V(8, -4), V(19, 9), 5f, ink, .1f, false); g.Pen(V(-13, 1), V(0, 2), V(17, 9), 4f, ink, .1f, false);
            }
            else
            {
                g.Part(Boot, c.Shoe, ink, 3, 4, line);
                g.Fixed(Sole, c.Wrap.Lit, true); g.Fixed(Cleft, c.Sheen, true);
                g.Pen(V(-15, 9.8f), V(8, 10.4f), V(40, 9.8f), 2f, ink, .05f);
                g.Pen(V(-2, -11), V(8, -8), V(14, -1), 3f, c.Sheen); g.Pen(V(-12, -2), V(-8, 3), V(-2, 5), 2.4f, c.Sheen);
            }
            g.Restore();
            if (c0.Big)
            {
                var shin = new Limb(h, kn, n, ShinWide, m * 1.06f, big);
                Strip(shin, 1.55f, 2f, c.Wrap, 4, 5, line * .8f);
                for (float t = 1.78f; t < 2f; t += .07f) Pen(shin, t, -1f, t + .04f, 0f, t, 1f, 2.6f, ink);
                var l = new Limb(h, kn, n, WideLeg, m, big);
                g.Part(Hem, l, c.Pants, ink, 8, 6, line);
                Strip(l, -.08f, 1.74f, c.Pants, 9, 6, line);
                Strip2(l, 1.7f, 1.78f, c.Pants.Shade);
                // Pleats: long, and straighter than the leg is
                Pen(l, .1f, -.55f, .7f, -.5f, 1.72f, -.66f, 4.6f * k, c.Gleam); Pen(l, .18f, -.1f, .8f, -.14f, 1.8f, -.2f, 4.2f * k, c.Gleam); Pen(l, .9f, .1f, 1.2f, .22f, 1.82f, .2f, 3.6f * k, c.Gleam);
                Pen(l, .05f, .3f, .4f, .36f, .86f, .2f, 3.4f * k, c.Gleam); Pen(l, 1.02f, -.95f, 1.06f, -.4f, .96f, -.05f, 3.6f * k, c.Gleam); Pen(l, 1.16f, .9f, 1.4f, .62f, 1.8f, .6f, 3.4f * k, c.Gleam);
            }
            else
            {
                var shin = new Limb(h, kn, n, ShinWide, m, big);
                Strip(shin, 1.42f, 1.98f, c.Shoe, 3, 4, line);
                for (float t = 1.58f; t < 1.94f; t += .1f) { Pen(shin, t, -1f, t + .06f, 0f, t + .1f, 1f, 4f, c.Wrap.Lit); Pen(shin, t + .1f, -1f, t + .05f, 0f, t, 1f, 2.6f, c.Wrap.Lit); }
                var l = new Limb(h, kn, n, LegWide, m, big);
                Strip(l, -.08f, 1.62f, c.Pants, 4, 4, line);
                g.Fixed(FoldBack, l, c.Pants.Shade); g.Fixed(FoldKnee, l, c.Fold); g.Fixed(FoldHip, l, c.Fold);
                Pen(l, .2f, -.75f, .5f, -.52f, .9f, -.7f, 3f, ink); Pen(l, 1.24f, -.95f, 1.36f, -.4f, 1.56f, -.2f, 4f, ink); Pen(l, 1.56f, -.75f, 1.46f, -.5f, 1.3f, -.55f, 3.4f, ink);
                Pen(l, 1.6f, .3f, 1.46f, .36f, 1.3f, .7f, 4.4f, ink); Pen(l, 1.6f, -.1f, 1.5f, .02f, 1.38f, .04f, 3.4f, ink); Pen(l, .5f, .9f, .62f, .5f, .86f, .3f, 3.6f, ink); Pen(l, .02f, .36f, .22f, .5f, .4f, .9f, 3.4f, ink);
            }
        }

        /// <summary>A strip of shade that stays inside of the last part.</summary>
        void Strip2(in Limb l, float from, float to, in Fill f)
        {
            for (int i = 0; i < 2; i++) { float t = i == 0 ? from : to; a[i] = l.At(t, -1.1f); b[i] = l.At(t, 1.1f); }
            g.Band(a, b, 2, f, true);
        }

        // ---------------------------------------------------------------- heads

        static readonly Shape
            // Rai: three layers of hair, each in front of the one before
            Mane = Shape.Spikes(6, -30, 0, -20, 4, .7f, -18, -24, 0, -56, 2, 1f, -34, -34, 0, -92, -26, 1.3f, -44, -50, 0, -104, -66, 1.4f, -44, -70, 0, -84, -110, 1.4f, -28, -88, 0, -44, -138, 1.3f, -6, -92, 0, 6, -140, 1.2f, 20, -88, 0, 46, -124, 1, 30, -56, 0),
            Tuft = Shape.Spikes(-20, -44, 0, -52, -34, .8f, -32, -52, 0, -74, -66, 1.1f, -36, -66, 0, -62, -96, 1.1f, -22, -80, 0, -22, -120, 1.1f, 0, -84, 0, 22, -118, 1, 18, -80, 0, 44, -98, .8f, 30, -62, 0),
            Fringe = Shape.Spikes(-17, -46, 0, -22, -70, 0, 0, -84, 0, 24, -78, 0, 30, -62, 0, 44, -44, .4f, 26, -58, 0, 25, -44, .3f, 17, -60, 0, 11, -43, .3f, 6, -60, 0, -4, -41, .3f, -6, -56, 0, -14, -14, .4f),
            Jaw = Shape.Round(.14f, -15, -58, 6, -70, 24, -62, 28, -49, 25.6f, -40, 28, -32, 26, -20, 20, -6, 14.5f, -.5f, 9, -1, -4, -12, -13, -24, -18, -40),
            JawOpen = Shape.Round(.14f, -15, -58, 6, -70, 24, -62, 28, -49, 25.6f, -40, 28.4f, -32, 26.4f, -17, 20, 1, 13, 6, 5.5f, 3.6f, -6, -9, -14, -22, -18, -40),
            FaceShade = Shape.Poly(-24, -74, 32, -74, 30, -50, 22, -53, 16, -47, 8, -54, 2, -46, -5, -52, -9, -34, -4, -20, 1, -9, 8, -3, 15, -3, 13, 9, -24, 4),
            CheekShade = Shape.Poly(29, -31, 24.6f, -24, 23.5f, -14, 18, -3, 26, -6, 31, -20),
            Ear = Shape.Round(.16f, -19, -39, -13, -43, -8, -37, -9.5f, -28, -14, -23, -17.5f, -28),
            EyeNear = Shape.Poly(-3.4f, -38.5f, 1, -42.4f, 8, -41, 12.6f, -35, 11, -29.4f, 4, -28, -1.6f, -31), EyeFar = Shape.Poly(18.2f, -35, 20.6f, -40, 24.8f, -40.6f, 26.4f, -36, 25, -30, 20.6f, -28.8f, 18.8f, -31),
            Plaster = Shape.Poly(14.6f, -32, 23.6f, -30.6f, 23.3f, -27.2f, 14.3f, -28.4f),
            Shout = Shape.Poly(6, -18, 13, -19.6f, 22, -19, 22.5f, -9, 17, 1, 10, .4f, 6, -8), UpperTeeth = Shape.Poly(6, -19, 13, -20.6f, 23, -20, 22.4f, -15.6f, 13, -15.4f, 7, -14.6f), Tongue = Shape.Round(.16f, 9, -3, 13, -7, 18, -6.6f, 20, -2, 14, 2), Teeth = Shape.Poly(6.6f, -16, 13, -17.4f, 22, -17.6f, 21, -9.4f, 13, -8.4f, 8, -8.6f);
        static readonly Pair Throat = new Pair(Fill.Hex(0x4a0a10)), Bone = new Pair(Look.White);
        static readonly Color32 Meat = Fill.Hex(0xb8323a);
        static readonly float[][]
            ManeLines =
            {
                new float[] { -36, -44, -58, -42, -82, -30 }, new float[] { -44, -60, -70, -66, -94, -66 }, new float[] { -38, -78, -58, -94, -76, -106 }, new float[] { -20, -90, -32, -114, -41, -130 }, new float[] { 6, -92, 6, -114, 6, -130 }, new float[] { 24, -86, 34, -104, 42, -118 },
            },
            TuftLines =
            {
                new float[] { -22, -56, -40, -62, -62, -65 }, new float[] { -18, -68, -36, -80, -54, -91 }, new float[] { -8, -78, -16, -96, -21, -112 }, new float[] { 8, -78, 14, -96, 20, -110 }, new float[] { -16, -50, -30, -46, -42, -38 }, new float[] { 22, -74, 30, -84, 39, -94 },
            },
            FringeLines = { new float[] { -8, -76, -12, -60, -12, -34 }, new float[] { 2, -76, 2, -60, -2, -45 }, new float[] { 12, -76, 13, -62, 10, -47 }, new float[] { 20, -74, 24, -62, 25, -50 } };

        void Hairs(float[][] lines, Vector2 v, float wide, in Fill f, bool inside)
        {
            foreach (var p in lines) g.Pen(V(p[0], p[1]), V(p[2], p[3]) - v * .35f, V(p[4], p[5]) - v * .7f, wide, f, .35f, inside);
        }

        void Rai(Face face, Vector2 v, float l)
        {
            var ink = look.Ink; bool hurt = face == Face.Hurt, shout = face == Face.Shout;
            g.Part(Mane, c.Under, ink, 6, 8, l, v);
            Hairs(ManeLines, v, 2.6f, ink, true);
            g.Part(shout ? JawOpen : Jaw, c.Skin, ink, 1, 1, l);
            g.Fixed(FaceShade, c.Skin.Shade, true); g.Fixed(CheekShade, c.Skin.Shade, true);
            g.Part(Ear, c.Skin, ink, 2, 2, l * .7f);
            g.Pen(V(-16, -37), V(-12, -36), V(-13, -28), 1.8f, ink);
            if (hurt)
            {
                g.Pen(V(-2, -41), V(7, -36), V(12, -35), 4.4f, ink, .1f, false); g.Pen(V(-1, -30), V(6, -33), V(12, -35), 3.4f, ink, .1f, false);
                g.Pen(V(27, -40), V(22, -36), V(18.5f, -35), 3.8f, ink, .1f, false); g.Pen(V(26, -30.5f), V(22, -33), V(18.5f, -35), 3f, ink, .1f, false);
                g.Pen(V(-5, -47), V(4, -48), V(12, -44), 5f, ink, .3f, false); g.Pen(V(28, -46), V(23, -47), V(18, -43), 4.2f, ink, .3f, false);
            }
            else
            {
                Eye(EyeNear, 6.4f, 4.3f, 6.3f); Eye(EyeFar, 22.6f, 2.9f, 5.6f);
                // Lashes as one heavy stroke, and brows that come down to the nose
                g.Pen(V(-6.5f, -38), V(3, -43.6f), V(13.8f, -34), 5.2f, ink, .25f, false); g.Pen(V(28.4f, -40), V(23, -42), V(17.4f, -34.6f), 4.4f, ink, .25f, false);
                g.Pen(V(-1, -29.6f), V(5, -27), V(10.6f, -28.6f), 1.8f, ink, .35f, false); g.Pen(V(20, -28.2f), V(23, -27.6f), V(25.4f, -29.6f), 1.5f, ink, .35f, false);
            }
            g.Pen(V(20.4f, -36), V(25.4f, -25.6f), V(20, -23.4f), 2.2f, ink, .3f, false); g.Pen(V(17.6f, -24.6f), V(19, -23.6f), V(20, -24), 1.6f, ink, .35f, false);
            g.Part(Plaster, c.Wrap, ink, 0, 1, l * .45f);
            if (shout)
            {
                g.Part(Shout, Throat, ink, 0, 0, l * .7f); g.Fixed(Tongue, Meat, true); g.Fixed(UpperTeeth, Look.White, true);
                g.Pen(V(2, -19), V(3.6f, -12), V(2.4f, -4), 2f, ink, .35f, false);
            }
            else if (hurt || face == Face.Grit)
            {
                g.Part(Teeth, Bone, ink, 0, 0, l * .7f); g.Pen(V(7, -12.4f), V(14, -13), V(21.6f, -13.6f), 1.5f, ink);
                for (float x = 9.6f; x < 21f; x += 3.2f) g.Pen(V(x, -18), V(x + .2f, -13), V(x, -8), 1.2f, ink, .05f);
                g.Pen(V(3, -19), V(4, -14), V(5, -10), 2f, ink, .35f, false);
            }
            else { g.Pen(V(7, -11), V(14, -13.4f), V(22, -15.6f), 2.8f, ink, .2f, false); g.Pen(V(12, -7.4f), V(15, -7), V(18, -8), 1.6f, ink, .35f, false); }
            g.Part(Tuft, c.Hair, ink, 7, 9, l, v);
            Hairs(TuftLines, v, 2.3f, ink, true);
            g.Part(Fringe, c.Hair, ink, 3, 5, l, v);
            Hairs(FringeLines, Vector2.zero, 2f, ink, true);
            // Brows show through the hair, as they always do in a manga
            if (!hurt) { g.Pen(V(-8, -47), V(4, -50), V(15.4f, -40.6f), 6.6f, ink, .3f, false); g.Pen(V(30, -47), V(24, -47.4f), V(17.8f, -40.8f), 5.4f, ink, .3f, false); }
            g.Fixed(Crown, c.Hair.Lit);
        }
        /// <summary>Goes over where the fringe begins: it grows out of the rest.</summary>
        static readonly Shape Crown = Shape.Round(.17f, -24, -56, -25, -72, -4, -86, 18, -84, 29, -72, 20, -68, 2, -70, -14, -62);

        void Eye(Shape white, float x, float w, float h)
        {
            g.Part(white, new Pair(c.White), look.Ink, 0, 0, 0f);
            g.Oval(x, -35, w, h, look.Ink, true); g.Oval(x, -34.6f, w * .78f, h * .8f, c.Iris, true);
            g.Oval(x + .2f, -35, w * .36f, h * .42f, look.Ink, true); g.Oval(x - w * .34f, -37.6f, w * .32f, h * .26f, c.White, true);
        }

        static readonly Shape
            // Gozu: a mane, horns that curl forward, and the mask between them
            Shag = Shape.Spikes(14, -30, 0, 4, 34, .8f, -10, 0, 0, -30, 24, 1, -28, -8, 0, -78, 10, 1.1f, -42, -22, 0, -108, -14, 1.2f, -50, -38, 0, -118, -48, 1.3f, -50, -58, 0, -110, -94, 1.3f, -38, -76, 0, -72, -126, 1.2f, -14, -84, 0, -18, -124, 1, 16, -76, 0),
            Mask = Shape.Round(.14f, -18, -54, -4, -68, 14, -68, 30, -60, 36, -50, 31, -42, 42, -30, 37, -20, 39, -6, 30, 5, 14, 8, -2, 3, -14, -10, -20, -32),
            MaskOpen = Shape.Round(.14f, -18, -54, -4, -68, 14, -68, 30, -60, 36, -50, 31, -42, 42, -30, 37, -20, 40, 2, 31, 16, 14, 19, -2, 13, -14, -6, -20, -32),
            MaskShade = Shape.Poly(-26, -74, -4, -70, -8, -56, 2, -46, -10, -40, -4, -24, -12, -14, 2, -6, 4, 4, 14, 8, 30, 2, 34, 24, -26, 22),
            Horn = Shape.Round(.12f, -11, 6, -16, -10, -15, -28, -5, -48, 15, -62, 44, -68, 26, -54, 12, -40, 5, -25, 5, -10, 9, 5),
            Ridge = Shape.Poly(-16, -50, -4, -58, 8, -52, 17, -43, 27, -53, 35, -53, 31, -44, 19, -36, 15, -36, 4, -44, -10, -42),
            HoleN = Shape.Poly(-9, -42, 4, -43, 14.5f, -35, 12, -27.5f, 1, -27, -7, -33), HoleF = Shape.Poly(32, -42, 25, -42, 19.6f, -35, 21, -28, 28, -28, 32.6f, -33),
            EyeN = Shape.Poly(-4, -37, 11.6f, -33.4f, 9.4f, -29.4f, 1, -30), EyeF = Shape.Poly(30.6f, -37, 21.4f, -33.4f, 22.4f, -29.6f, 28.4f, -30.4f),
            Snout = Shape.Round(.1f, 11, -20, 16, -27, 19, -35, 24, -33, 30, -27, 39, -23, 35, -17.5f, 24, -19, 13, -16.5f),
            Maw = Shape.Poly(-3, -15, 8, -18, 20, -15, 36, -17, 35, -6, 30, 1, 16, 4, 2, -1), MawOpen = Shape.Poly(-3, -15, 8, -18, 20, -15, 36, -17, 36, 2, 30, 12, 16, 15, 2, 9),
            TuskN = Shape.Round(.14f, 3, 3, 1, -8, -3, -22, 9, -14, 12, -3, 11, 4), TuskF = Shape.Round(.14f, 27, 1, 29, -9, 36, -22, 37, -9, 33, 2);
        static readonly float[][] ShagLines =
        {
            new float[] { -34, -18, -62, -19, -94, -14 }, new float[] { -34, -36, -66, -44, -102, -47 }, new float[] { -32, -54, -62, -72, -96, -88 }, new float[] { -24, -70, -44, -92, -66, -118 }, new float[] { -20, -6, -42, -2, -66, 7 }, new float[] { -4, -74, -10, -96, -16, -116 }, new float[] { -4, -2, -12, 8, -24, 19 },
        };
        static readonly Color32 Hollow = Fill.Hex(0x0b070c);

        void Gozu(Face face, Vector2 v, float l)
        {
            var ink = look.Ink; bool open = face == Face.Shout || face == Face.Hurt; float o = open ? 11f : 0f;
            g.Part(Shag, c.Hair, ink, 7, 7, l * 1.1f, v);
            Hairs(ShagLines, v, 4f, c.Gleam, true);
            Horns(25, -59, .8f, 14f, l);
            g.Part(open ? MaskOpen : Mask, c.Mask, ink, 2, 2, l);
            g.Fixed(MaskShade, c.Mask.Shade, true);
            // War paint down the cheek
            g.Pen(V(-4, -26), V(-2, -14), V(4, 0), 6f, c.Paint, .2f, true); g.Pen(V(-13, -28), V(-11, -18), V(-6, -8), 4.6f, c.Paint, .2f, true);
            g.Fixed(HoleN, Hollow); g.Fixed(HoleF, Hollow);
            if (face == Face.Hurt) { g.Pen(V(-4, -34), V(3, -32), V(11, -33), 3.4f, c.Iris, .2f, false); g.Pen(V(30, -34), V(26, -32), V(22, -33), 3f, c.Iris, .2f, false); }
            else
            {
                g.Fixed(EyeN, c.Iris); g.Fixed(EyeF, c.Iris);
                g.Oval(6.6f, -32, 3f, 2.2f, c.White); g.Oval(24.4f, -32, 2.3f, 2f, c.White);
            }
            g.Part(Ridge, c.Horn, ink, 1, 3, l * .9f);
            g.Pen(V(4, -66), V(11, -58), V(13, -50), 3f, ink, .35f, false); g.Pen(V(26, -64), V(21, -58), V(20, -50), 2.6f, ink, .35f, false); g.Pen(V(-9, -51), V(0, -52), V(9, -45), 2f, ink, .35f, false);
            g.Part(Snout, c.Mask, ink, 2, 4, l * .8f);
            g.Pen(V(15, -19.4f), V(19, -22.4f), V(23, -19.6f), 2.8f, ink, .3f, false); g.Pen(V(29, -19.6f), V(32, -21.8f), V(35.4f, -19.6f), 2.4f, ink, .3f, false);
            g.Part(open ? MawOpen : Maw, new Pair(Hollow), ink, 0, 0, l * .9f);
            for (int i = 0; i < 6; i++) { float x = 1.5f + i * 5.8f, y = i == 1 ? -17 : i == 3 ? -14.6f : i > 3 ? -16f : -15.4f; g.Tri(V(x - 2.8f, y - .6f), V(x + 2.8f, y - .6f), V(x + .4f, y + (i % 2 == 0 ? 7f : 5.4f)), Look.White); }
            for (int i = 0; i < 4; i++) { float x = 13f + i * 4.8f, y = 3.4f - i * .8f + o; g.Tri(V(x - 2.4f, y), V(x + 2.4f, y - .4f), V(x, y - 5.6f), Look.White); }
            g.Save(); g.Move(0, o * .8f); g.Part(TuskN, c.Horn, ink, 2, 1, l * .7f); g.Part(TuskF, c.Horn, ink, 2, 1, l * .7f); g.Restore();
            Horns(-5, -60, 1.04f, -14f, l);
        }

        void Horns(float x, float y, float s, float turn, float l)
        {
            g.Save(); g.Move(x, y); g.Turn(turn); g.Size(s, s);
            g.Part(Horn, c.Horn, look.Ink, 5, 4, l);
            for (int i = 0; i < 4; i++) { float q = i / 4f; g.Pen(V(-17 + q * q * 6, -5 - 38 * q), V(-5 - q * 1, 1 - 36 * q), V(9 + q * 2, -3 - 32 * q), 3.4f - q * 1.2f, look.Ink, .2f); }
            g.Restore();
        }

        /// <summary>Only the head, for the panels and the portraits. wide: how thick the lines are.</summary>
        public void Head(Sheet sheet, Look l, int who, Face face, float wide)
        {
            Begin(sheet, l, who, wide);
            if (sheet.Much > 2.5f) g.Fine = 1f;
            if (who == 0) Rai(face, Vector2.zero, wide); else Gozu(face, Vector2.zero, wide);
            g.Fine = 1f;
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

        static readonly Shape
            // Rai's jacket: the side nearer to us with its lapel, and the far one
            CoatNear = Shape.Poly(-.16f, -1.14f, .35f, -1.12f, .8f, -1.08f, 1.4f, -1.06f, 1.75f, -1.06f, 2.02f, -1f, 2.02f, .02f, 1.7f, -.04f, 1.3f, .16f, .8f, .24f, .2f, .2f, -.16f, .1f),
            CoatFar = Shape.Poly(2.02f, .78f, 1.6f, .84f, 1.2f, .74f, .7f, .68f, .2f, .6f, -.16f, .58f, -.16f, 1.14f, .35f, 1.12f, .8f, 1.1f, 1.4f, 1.06f, 1.75f, 1.08f, 2.02f, 1f),
            Chest = Shape.Poly(1.34f, .1f, 1.24f, .3f, 1.28f, .46f, 1.22f, .7f, 1.3f, .9f, 1.06f, .9f, 1.02f, .48f, 1.1f, .3f, 1.06f, .1f),
            Belly = Shape.Poly(1f, .46f, .8f, .62f, .74f, .5f, .52f, .64f, .46f, .5f, .16f, .6f, .16f, .9f, 1.04f, .9f),
            // Gozu's: what the light leaves out below his chest and along his back
            PecShade = Shape.Poly(1.44f, -.96f, 1.24f, -.56f, 1.2f, -.1f, 1.3f, .28f, 1.2f, .6f, 1.3f, .96f, 1.04f, 1f, 1.08f, .62f, 1.14f, .3f, 1.04f, 0f, 1.08f, -.5f, 1.2f, -1.1f),
            BackShade = Shape.Poly(1.9f, -1.1f, 1.5f, -.7f, 1.16f, -.82f, .9f, -.5f, .78f, -.66f, .6f, -.42f, .5f, -.62f, .2f, -.4f, -.1f, -.5f, -.1f, -1.2f, 1.2f, -1.2f),
            SideShade = Shape.Poly(1.1f, .82f, .9f, .66f, .84f, .8f, .64f, .64f, .58f, .8f, .36f, .62f, .1f, .66f, .1f, 1.2f, 1.1f, 1.2f),
            Pelt = Shape.Spikes(-62, 34, 0, -104, 62, .5f, -78, 22, 0, -122, 22, .6f, -80, -6, 0, -106, -34, .6f, -62, -30, 0, -58, -56, .4f, -22, -40, 0, 8, -56, .2f, 28, -34, 0, 62, -44, .3f, 58, -14, 0, 88, 0, .3f, 62, 12, 0, 82, 42, .3f, 50, 30, 0, 50, 68, .3f, 30, 40, 0, 16, 84, .3f, 6, 44, 0, -16, 88, .3f, -24, 46, 0, -52, 92, .4f, -46, 42, 0),
            Coat = Shape.Poly(-13, -6, 14, -6, 20, 26, 26, 58, 22, 92, 10, 82, 2, 100, -10, 84, -20, 92, -18, 40),
            CoatEdge = Shape.Poly(26, 58, 23, 96, 10, 84, 2, 102, -10, 86, -21, 95, -20.5f, 84, -10, 77, 2, 92, 10, 74, 19, 82, 21, 58),
            Plait = Shape.Poly(-6, 0, 6, 0, 10, 30, 7, 62, 0, 54, -8, 62, -9, 30);
        static readonly float[][] PeltLines =
        {
            new float[] { -54, 14, -72, 32, -92, 52 }, new float[] { -60, 4, -84, 12, -108, 18 }, new float[] { -60, -14, -76, -22, -94, -30 }, new float[] { -40, 22, -44, 52, -50, 78 }, new float[] { -20, 18, -18, 48, -17, 74 }, new float[] { 4, 16, 10, 44, 15, 70 }, new float[] { 28, 12, 40, 34, 47, 54 }, new float[] { 44, 2, 60, 18, 73, 34 }, new float[] { -30, 8, -38, 24, -36, 40 }, new float[] { 14, 2, 20, 18, 28, 28 },
        };

        /// <summary>Something that hangs from them: down, unless they're on the move.</summary>
        void Hang(Shape s, Vector2 at, float turn, float k, in Pair pair, float sx)
        {
            g.Save(); g.Move(at); g.Turn(turn); g.Size(k, k);
            g.Part(s, pair, look.Ink, sx, 4, line);
        }

        /// <param name="who">0 Rai, 1 Gozu.</param>
        /// <param name="x">Where the lowest point of them stands, and which way they look (1 or -1).</param>
        /// <param name="wind">What pulls at their hair.</param>
        /// <param name="over">How far they have turned over, in degrees.</param>
        public Bones Draw(Sheet sheet, Look l, int who, Pose p, float x, float y, int face, Vector2 wind, float over = 0f)
        {
            var o = Build.Of[who]; var v = p.V; float k = o.K; bool big = o.Big;
            Begin(sheet, l, who, 2.7f * (big ? 1.12f : 1f));
            Fill ink = look.Ink;
            var j = Bones.Of(p, o);
            g.Anchor(x, y);
            g.Save(); g.Move(x, y - j.Low); g.Size(face, 1f);
            if (over != 0f) { g.Move(j.Mid); g.Turn(over); g.Move(-j.Mid); }
            var pull = V(wind.x * face, wind.y);

            float w = big ? 1.72f : 1f;
            var t = new Limb(Vector2.zero, j.Mid, j.Chest, big ? Broad : Body, w * k, 1f, .4f);
            void Q(float t0, float s0, float t1, float s1, float t2, float s2, float wide, in Fill f) => g.Pen(t.At(t0, s0), t.At(t1, s1), t.At(t2, s2), wide * k, f);
            // Cloth hangs down whichever way they lean, and blows back when they move
            float lean = Mathf.Clamp(v[Pose.T], -90f, 90f), sway = Mathf.Clamp(pull.x * 2.6f, -58f, 58f) + lean * Mathf.Lerp(.35f, 1f, (Mathf.Abs(lean) - 45f) / 30f);

            Arm(o, j.SF, j.EF, j.WF, v[Pose.BigF], p.OpenF);
            if (!big) { Hang(Coat, t.At(.05f, .5f), sway * .8f - 12f, .86f * k, c.Jacket, 3); g.Fixed(CoatEdge, c.Trim.Lit, true); g.Restore(); }
            Leg(o, j.HF, j.KF, j.NF, v[Pose.LegF + 2], v[Pose.BigLegF]);
            if (!p.Over) Leg(o, j.HN, j.KN, j.NN, v[Pose.LegN + 2], v[Pose.BigLegN]);

            if (!big)
            {
                Strip(t, -.12f, 2f, c.Skin, 2, 2, line);
                g.Fixed(Chest, t, c.Skin.Shade); g.Fixed(Belly, t, c.Skin.Shade);
                Q(1.44f, .12f, 1.24f, .42f, 1.34f, .84f, 3.8f, ink); Q(1.26f, .5f, .9f, .48f, .3f, .42f, 2.8f, ink); Q(1.02f, .28f, .98f, .46f, 1.03f, .66f, 2.4f, ink); Q(.74f, .28f, .7f, .44f, .75f, .62f, 2.4f, ink); Q(1.72f, .2f, 1.62f, .4f, 1.66f, .66f, 2.2f, ink);
                g.Part(CoatFar, t, c.Jacket, ink, 1, 1, line * .7f);
                g.Part(CoatNear, t, c.Jacket, ink, 3, 2, line);
                Q(1.6f, -.86f, 1.3f, -.5f, 1.04f, -.66f, 3.4f, c.Sheen); Q(1.2f, -.95f, .9f, -.5f, .6f, -.62f, 3.4f, c.Sheen); Q(.8f, -.95f, .56f, -.62f, .36f, -.66f, 3f, c.Sheen); Q(.34f, -.1f, .7f, -.16f, 1.1f, -.1f, 2.4f, c.Sheen);
                few[0] = t.At(2f, .02f); few[1] = t.At(1.7f, -.04f); few[2] = t.At(1.3f, .16f); few[3] = t.At(.8f, .24f); few[4] = t.At(.1f, .18f); g.Pen(few, 5, 7.5f, c.Trim.Lit, .06f, false);
                few[0] = t.At(2f, .8f); few[1] = t.At(1.6f, .85f); few[2] = t.At(1.2f, .75f); few[3] = t.At(.7f, .69f); few[4] = t.At(.1f, .61f); g.Pen(few, 5, 5.5f, c.Trim.Lit, .06f, false);
            }
            else
            {
                Strip(t, 0f, 2f, c.Skin, 3, 2, line);
                g.Fixed(BackShade, t, c.Skin.Shade); g.Fixed(SideShade, t, c.Skin.Shade); g.Fixed(PecShade, t, c.Skin.Shade);
                Q(1.72f, .3f, 1.5f, .32f, 1.24f, .28f, 4.6f, ink); Q(1.34f, -.8f, 1.12f, -.24f, 1.28f, .28f, 7f, ink); Q(1.28f, .28f, 1.1f, .62f, 1.28f, .94f, 6f, ink); Q(1.1f, .3f, .7f, .34f, .2f, .3f, 4.4f, ink);
                for (int i = 0; i < 3; i++) { float at = .92f - .24f * i; Q(at, -.16f, at - .09f, .08f, at, .28f, 4.4f, ink); Q(at, .34f, at - .09f, .5f, at, .7f, 4f, ink); }
                Q(1.08f, -.85f, .92f, -.5f, .96f, -.26f, 4f, ink); Q(.86f, -.9f, .72f, -.55f, .76f, -.3f, 4f, ink); Q(.64f, -.9f, .46f, -.5f, .2f, -.35f, 4f, ink);
                Q(1.62f, -.5f, 1.4f, -.2f, 1.2f, .16f, 5.5f, c.Mark); Q(1.3f, -.56f, 1.44f, -.2f, 1.58f, .1f, 5.5f, c.Mark); // an old cross-shaped scar
            }

            // What is tied round the waist
            float from = big ? -.13f : -.02f; a[0] = t.At(from, -1.14f); a[1] = t.At(from + .04f, 0f); a[2] = t.At(from, 1.14f); b[0] = t.At(.32f, -1.12f); b[1] = t.At(.35f, 0f); b[2] = t.At(.32f, 1.12f);
            g.Part(a, b, 3, c.Scarf, ink, 2, 6, line);
            Q(.22f, -1.1f, .18f, 0f, .24f, 1.1f, 3f, ink); Q(.1f, -1.1f, .07f, -.3f, .14f, .4f, 2.6f, ink);
            if (!big) { Hang(Coat, t.At(.03f, -.62f), sway + 14f, k, c.Jacket, 5); g.Fixed(CoatEdge, c.Trim.Lit, true); g.Pen(V(-4, 2), V(0, 30), V(-4, 62), 3.4f, c.Sheen); g.Pen(V(8, 4), V(12, 30), V(13, 56), 3f, c.Sheen); g.Restore(); }
            if (p.Over) Leg(o, j.HN, j.KN, j.NN, v[Pose.LegN + 2], v[Pose.BigLegN]);
            for (int i = 0; i < 2; i++)
            {
                Hang(Plait, t.At(.14f, big ? .5f : .5f), sway * 1.1f + (i == 0 ? -14f : 12f), (big ? 1.5f : .86f) * (i == 0 ? 1f : .82f), c.Scarf, 3);
                g.Pen(V(-3, 4), V(-1, 24), V(-3, 46), 2.2f, ink); g.Pen(V(3, 4), V(4, 24), V(3, 44), 2f, ink);
                g.Restore();
            }
            Vector2 knot = t.At(.16f, .5f); g.Save(); g.Move(knot); g.Turn(lean * .5f); g.Size(big ? 1.5f : .8f, big ? 1.5f : .8f); g.Part(Knot, c.Scarf, ink, 2, 4, line * .8f); g.Pen(V(-4, -7), V(0, 0), V(-3, 8), 2f, ink); g.Restore();

            float turn = v[Pose.Ht];
            var neck = new Limb(j.Chest - j.U2 * (14f * k), j.Chest, j.Head + Bones.Dir(turn - 90f) * (14f * k), Neck, w * k);
            for (int i = 0; i < 4; i++) { a[i] = neck.At(i * 2f / 3f, -1f); b[i] = neck.At(i * 2f / 3f, 1f); }
            g.Part(a, b, 4, c.Skin, ink, 5, 0, line);
            float hs = k * (big ? 1.1f : 1.2f), cr = Mathf.Cos(-turn * Mathf.Deg2Rad), sr = Mathf.Sin(-turn * Mathf.Deg2Rad);
            var blown = V(pull.x * cr - pull.y * sr, pull.x * sr + pull.y * cr);
            if (big)
            {
                // A pelt over the shoulders, and the beads on top of it
                g.Save(); g.Move(j.Chest); g.Skew(j.F2.x, j.F2.y, -j.U2.x, -j.U2.y); g.Size(k * .98f, k * .9f);
                g.Part(Pelt, c.Fur, ink, 5, 9, line, pull * .6f);
                Hairs(PeltLines, pull * .3f, 3f, ink, true);
                g.Restore();
                for (int i = 0; i < 9; i++)
                {
                    float u = i / 8f; var q = t.At(Mathf.Lerp(1.78f, 1.02f, Mathf.Pow(Mathf.Sin(u * Mathf.PI), .8f)), Mathf.Lerp(-.66f, .86f, u));
                    g.Save(); g.Move(q); g.Size(k * 1.06f, k * 1.06f); g.Part(Bead, c.Beads, ink, 3, 4, 2.2f); g.Oval(-3f, -3.4f, 2.4f, 2f, c.White, true); g.Restore();
                }
            }
            g.Save(); g.Move(j.Head); g.Turn(turn); g.Size(hs, hs);
            if (big) Gozu(p.Face, blown, line); else Rai(p.Face, blown, line);
            g.Restore();
            if (!big)
            {
                g.Save(); g.Move(j.Chest); g.Skew(j.F2.x, j.F2.y, -j.U2.x, -j.U2.y); g.Move(0f, 2f);
                g.Part(Drape, c.Scarf, ink, 3, 7, line);
                g.Pen(V(-28, 6), V(-4, 14), V(26, 6), 3.4f, ink); g.Pen(V(-14, 14), V(6, 19), V(22, 12), 2.6f, ink);
                g.Part(Collar, c.Scarf, ink, 3, 5, line);
                g.Pen(V(-24, -3), V(-2, -3), V(27, -8), 3.2f, ink); g.Pen(V(-16, 4), V(2, 3), V(18, -1), 2.4f, ink); g.Pen(V(-14, -11), V(4, -11), V(20, -13), 2.2f, ink);
                g.Restore();
            }
            Arm(o, j.SN, j.EN, j.WN, v[Pose.BigN], p.OpenN);
            g.Restore();
            g.Fine = 1f;
            return j;
        }

        static readonly Shape Collar = Shape.Round(.16f, -25, -9, -28, 2, -20, 9, -2, 8, 18, 5, 29, -4, 27, -14, 10, -17, -12, -17),
            Drape = Shape.Round(.15f, -33, 2, -30, 14, -12, 22, 8, 26, 24, 18, 36, 4, 30, -6, 6, 2, -16, 0), Bead = Shape.Round(.18f, 9.5f, 0, 6.7f, 6.7f, 0, 9.5f, -6.7f, 6.7f, -9.5f, 0, -6.7f, -6.7f, 0, -9.5f, 6.7f, -6.7f),
            Knot = Shape.Round(.15f, -11, -7, 0, -10, 11, -7, 12, 4, 4, 11, -8, 9);
    }
}
