using Tapes.Sim;
using UnityEngine;

namespace Tapes
{
    /// <summary>What a kid is up to when the yard doesn't say it.</summary>
    public enum Act { None, Ready, Film, Cheer, Slump }

    /// <summary>
    /// How a kid stands for one moment, in front of their own feet: x to their right, z ahead, metres and degrees. Hands and feet are
    /// places, not angles: Kid.cs bends arms and legs to get there. "out" always is away from the middle, so left and right read the same.
    /// </summary>
    public struct KidPose
    {
        public struct Limb
        {
            public Vector3 At;
            /// <summary>Hands: 0 from the shoulder and turning with the chest, 1 in the yard.</summary>
            public float Fixed;
            public float Pitch, Roll, Out;
        }

        public Vector3 Hips, HipsTurn, ChestTurn, HeadTurn;
        public Limb HandR, HandL, FootR, FootL;
        /// <summary>Which of the faces: see KidLook.Head.</summary>
        public int Face;

        const float Tau = Mathf.PI * 2f, Hip = 0.70f, Ankle = KidLook.Ankle;

        static float Sin(float cycles) => Mathf.Sin(cycles * Tau);
        static float Smooth(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3f - 2f * v); }

        void Hand(int side, float out_, float up, float ahead, float fixed_ = 0f, float elbow = 0.2f, float pitch = 0f, float roll = 0f)
        {
            var l = new Limb { At = new Vector3(side == 0 ? out_ : -out_, up, ahead), Fixed = fixed_, Out = elbow, Pitch = pitch, Roll = side == 0 ? roll : -roll };
            if (side == 0) HandR = l; else HandL = l;
        }
        void Foot(int side, float out_, float up, float ahead, float pitch = 0f, float knee = 0.12f, float roll = 0f)
        {
            var l = new Limb { At = new Vector3(side == 0 ? out_ : -out_, up, ahead), Out = knee, Pitch = pitch, Roll = side == 0 ? roll : -roll };
            if (side == 0) FootR = l; else FootL = l;
        }

        // ================================================================ running

        /// <summary>Where a foot is in a stride, 0 to 1: it lands at 0, pushes off at `down`, and is swung through. x: ahead, y: up, z: how far the toes point down.</summary>
        static readonly Vector3[] swing = { new Vector3(-0.37f, 0.17f, 42f), new Vector3(-0.44f, 0.42f, 82f), new Vector3(-0.16f, 0.50f, 66f), new Vector3(0.24f, 0.42f, 18f), new Vector3(0.40f, 0.24f, -14f), new Vector3(0.27f, 0.09f, -10f) };
        static Vector3 Step(float p, float down)
        {
            p = Mathf.Repeat(p, 1f);
            if (p < down)
            {
                float t = p / down, off = Smooth(0.45f, 1f, t);
                return new Vector3(Mathf.Lerp(0.27f, -0.37f, t), Mathf.Lerp(0.09f, Ankle, Mathf.Min(1f, t * 5f)) + off * 0.09f, Mathf.Lerp(-10f, 0f, Mathf.Min(1f, t * 4f)) + off * 42f);
            }
            float u = (p - down) / (1f - down) * (swing.Length - 1); int k = Mathf.Min((int)u, swing.Length - 2); u -= k;
            Vector3 a = swing[Mathf.Max(k - 1, 0)], b = swing[k], c = swing[k + 1], d = swing[Mathf.Min(k + 2, swing.Length - 1)];
            return 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * (u * u) + (3f * b - a - 3f * c + d) * (u * u * u));
        }

        /// <summary>The arms of somebody running, against the legs. far: how wide, 0 to 1.</summary>
        void Arms(float p, float far)
        {
            for (int s = 0; s < 2; s++)
            {
                float q = -Mathf.Cos((p + s * 0.5f - 0.95f) * Tau), t = 0.5f + 0.5f * q * far; // 1: in front
                Hand(s, Mathf.Lerp(0.13f, -0.06f, t), Mathf.Lerp(-0.27f, -0.05f, t * t), Mathf.Lerp(-0.25f, 0.31f, t), 0f, 0.35f, Mathf.Lerp(-10f, 20f, t));
            }
        }

        void Run(float stride, float speed, float time, float turn)
        {
            float p = stride / Tau, k = Mathf.Clamp01(speed / 6.5f), go = Smooth(0.02f, 0.28f, k);
            const float down = 0.2f;
            Stand(time, false);
            if (go <= 0f) return;
            var still = this;
            for (int s = 0; s < 2; s++)
            {
                var f = Step(p + s * 0.5f, down); float wide = Mathf.Lerp(0.6f, 1f, k);
                Foot(s, 0.075f, Ankle + (f.y - Ankle) * Mathf.Lerp(0.5f, 1f, k), f.x * wide, f.z * k, 0.06f);
            }
            Arms(p, Mathf.Lerp(0.5f, 1f, k));
            float q = Mathf.Cos((p - 0.95f) * Tau), bob = Mathf.Cos((p - 0.35f) * 2f * Tau); // highest while neither foot is down
            Hips = new Vector3(0.012f * Sin(p - 0.1f), Hip - 0.035f + 0.045f * k * bob, 0.02f);
            HipsTurn = new Vector3(9f + 9f * k, 9f * q * k, 4f * Sin(p - 0.1f) * k - turn);
            ChestTurn = new Vector3(5f + 3f * bob * k, -22f * q * k, -3f * Sin(p - 0.1f) * k - turn * 0.3f);
            HeadTurn = new Vector3(-11f - 6f * k, 11f * q * k + turn * 0.7f, turn * 0.8f);
            this = Lerp(still, this, go);
        }

        void Stand(float time, bool busy)
        {
            float b = Sin(time * 0.36f), sway = Sin(time * 0.13f);
            Hips = new Vector3(0.016f * sway, Hip - 0.012f + 0.006f * b, 0f); HipsTurn = new Vector3(2f, 8f, 2.5f * sway);
            ChestTurn = new Vector3(3f + 1.5f * b, -6f, -3f * sway); HeadTurn = new Vector3(-3f - b, busy ? 0f : 16f * Sin(time * 0.07f), 2f * sway);
            Foot(0, 0.12f, Ankle, -0.05f, 0f, 0.25f); Foot(1, 0.125f, Ankle, 0.09f, 0f, 0.25f);
            Hand(0, 0.07f, -0.40f + 0.008f * b, 0.05f, 0f, 0.6f, 8f); Hand(1, 0.07f, -0.40f + 0.008f * b, 0.07f, 0f, 0.6f, 8f);
        }

        // ================================================================ everything

        /// <param name="time">Seconds, for whatever goes by itself.</param>
        /// <param name="turn">Degrees they lean into a bend.</param>
        /// <param name="odd">Changes from one time to the next: some things are done in two ways.</param>
        public static KidPose Of(in Frame f, Act act, float time, float turn, int odd)
        {
            var p = new KidPose();
            float m = f.Since, near = f.Side >= 0 ? 0 : 1; int n = (int)near, o = 1 - n; float side = n == 0 ? 1f : -1f;
            if (act != Act.None) { p.Do(act, f, time); return p; }
            if (f.Flip >= 0f && f.Mode != Mode.Roll) { p.Over(f, side); return p; }
            switch (f.Mode)
            {
                case Mode.Run: p.Run(f.Stride, f.Speed, time, turn); break;
                case Mode.Air: p.Air(f, time, odd); break;
                case Mode.Wall:
                {
                    float c = f.Stride / Tau;
                    for (int s = 0; s < 2; s++)
                    {
                        var t = Step(c + s * 0.5f, 0.26f); // the wall is their ground
                        p.Foot(s, 0f, 0.20f + (s == n ? 0.02f : 0.07f), t.x * 0.95f, t.z * 0.7f, 0.05f);
                        var at = new Vector3(side * (0.27f - (t.y - Ankle) * 0.62f), 0.20f + (s == n ? 0f : 0.05f) + (t.y - Ankle) * 0.55f, t.x * 0.95f);
                        if (s == 0) { p.FootR.At = at; p.FootR.Roll = side * 52f; } else { p.FootL.At = at; p.FootL.Roll = side * 52f; }
                    }
                    float bob = Mathf.Cos((c - 0.35f) * 2f * Tau), q = Mathf.Cos((c - 0.95f) * Tau);
                    p.Hips = new Vector3(side * -0.13f, 0.75f + 0.03f * bob, 0f); p.HipsTurn = new Vector3(12f, 8f * q, side * 31f);
                    p.ChestTurn = new Vector3(4f, -14f * q, side * -9f); p.HeadTurn = new Vector3(-10f, side * -8f, side * -15f);
                    p.Hand(n, 0.26f, 1.22f + 0.04f * bob, 0.30f, 1f, 0.6f, -50f); p.Hand(o, 0.34f, -0.05f + 0.06f * q, -0.12f, 0f, 0.6f, 0f, -30f);
                    p.Face = 2;
                    break;
                }
                case Mode.Up:
                {
                    float c = f.Stride / Tau;
                    for (int s = 0; s < 2; s++)
                    {
                        float t = Mathf.Repeat(c + s * 0.5f, 1f), on = t < 0.5f ? t / 0.5f : 1f, back = t < 0.5f ? 0f : (t - 0.5f) / 0.5f; // down the wall, then up through the air
                        p.Foot(s, 0.10f, t < 0.5f ? Mathf.Lerp(0.62f, 0.10f, on) : Mathf.Lerp(0.10f, 0.62f, Smooth(0f, 1f, back)), 0.20f - 0.20f * Mathf.Sin(back * Mathf.PI), -58f + 30f * on, 0.35f);
                        p.Hand(s, 0.20f, 1.36f + 0.22f * Mathf.Cos((t + 0.1f) * Tau), 0.25f, 1f, 0.7f, -60f);
                    }
                    p.Hips = new Vector3(0f, 0.72f, -0.10f); p.HipsTurn = new Vector3(-6f, 7f * Sin(c), 0f); p.ChestTurn = new Vector3(6f, -12f * Sin(c), 0f); p.HeadTurn = new Vector3(-32f, 0f, 0f);
                    p.Face = 2;
                    break;
                }
                case Mode.Mantle:
                {
                    float q = Mathf.Clamp01(m / Mathf.Max(0.05f, f.Long)), up = Mathf.Min(1f, q / 0.75f), on = Mathf.Clamp01((q - 0.55f) / 0.45f), high = Mathf.Max(0.2f, f.High);
                    float edge = high * (1f - up), push = Smooth(0.30f, 0.8f, q), stand = Smooth(0.72f, 1f, q), z = 0.32f - on * 0.62f;
                    for (int s = 0; s < 2; s++) { p.Hand(s, 0.23f, edge + 0.05f, z, 1f - stand, 1.1f * push + 0.2f, -70f * (1f - push) - 20f * push); if (stand > 0f) { var t = s == 0 ? p.HandR : p.HandL; t.At = Vector3.Lerp(t.At, new Vector3(s == 0 ? 0.2f : -0.2f, -0.25f, 0.15f), stand); if (s == 0) p.HandR = t; else p.HandL = t; } }
                    p.Hips = new Vector3(0f, Hip - 0.02f - 0.16f * Mathf.Sin(push * Mathf.PI), Mathf.Lerp(-0.12f, 0f, push) - 0.05f * stand);
                    p.HipsTurn = new Vector3(Mathf.Lerp(-4f, 46f, push) * (1f - stand * 0.6f), 0f, 0f); p.ChestTurn = new Vector3(18f * push, 0f, 0f); p.HeadTurn = new Vector3(Mathf.Lerp(-34f, -30f, push), 0f, 0f);
                    float knee = Smooth(0.35f, 0.8f, q);
                    p.Foot(odd & 1, 0.13f, Mathf.Lerp(0.14f, Mathf.Max(edge + Ankle, 0.10f), knee), Mathf.Lerp(0.14f, 0.24f, knee), Mathf.Lerp(-30f, 0f, knee), 0.55f);
                    p.Foot(1 - (odd & 1), 0.10f, 0.06f + 0.22f * Mathf.Sin(Mathf.Clamp01(q * 1.2f) * Mathf.PI), Mathf.Lerp(0.16f, -0.28f, knee) , 20f * knee, 0.2f);
                    p.Face = 2;
                    break;
                }
                case Mode.Vault:
                {
                    float q = Mathf.Clamp01(m / Mathf.Max(0.05f, f.Long)), mid = Mathf.Sin(q * Mathf.PI), on = 1f - Smooth(0.62f, 0.85f, q), reach = Mathf.Lerp(0.42f, -0.50f, q);
                    if (f.High > 0.93f || (odd & 1) == 0 && f.High > 0.88f)
                    {
                        // Both hands, and the legs shot through between them
                        for (int s = 0; s < 2; s++)
                        {
                            p.Hand(s, Mathf.Lerp(0.19f, 0.16f, on), Mathf.Lerp(0f, -0.10f, on), Mathf.Lerp(0.42f, reach + 0.1f, on), on, 0.35f, -60f);
                            p.Foot(s, 0.09f, Mathf.Lerp(0.30f, 0.42f, mid), Mathf.Lerp(-0.42f, 0.52f, Smooth(0.25f, 0.95f, q)), Mathf.Lerp(60f, -20f, q), 0.35f);
                        }
                        p.Hips = new Vector3(0f, 0.70f + 0.06f * mid, -0.10f); p.HipsTurn = new Vector3(Mathf.Lerp(52f, -4f, Smooth(0.2f, 1f, q)), 0f, 0f); p.ChestTurn = new Vector3(Mathf.Lerp(4f, 26f, q), 0f, 0f); p.HeadTurn = new Vector3(-34f * mid, 0f, 0f);
                    }
                    else
                    {
                        // One hand on it, both legs round the side
                        int h = odd >> 1 & 1, w = 1 - h; float out_ = h == 0 ? 1f : -1f;
                        p.Hand(h, 0.24f, -0.10f, reach, on, 0.2f, -60f); p.Hand(w, 0.30f, 0.12f * mid, 0.20f, 0f, 0.6f);
                        p.Hips = new Vector3(-out_ * 0.10f * mid, 0.68f + 0.02f * mid, -0.04f); p.HipsTurn = new Vector3(6f - 12f * mid, -out_ * 20f * mid, -out_ * 46f * mid);
                        p.ChestTurn = new Vector3(10f, out_ * 12f * mid, out_ * 12f * mid); p.HeadTurn = new Vector3(-6f, out_ * 8f * mid, out_ * 26f * mid);
                        p.Foot(w, 0.10f + 0.44f * mid, 0.16f + 0.42f * mid, Mathf.Lerp(-0.25f, 0.42f, q), 10f, 0.2f); p.Foot(h, 0.09f - 0.40f * mid, 0.14f + 0.34f * mid, Mathf.Lerp(-0.42f, 0.22f, q), 30f * (1f - q), 0.2f);
                    }
                    break;
                }
                case Mode.Slide:
                {
                    float end = Smooth(Rules.SlideTime - 0.16f, Rules.SlideTime, m), shake = Sin(m * 9f) * 0.012f;
                    int lead = odd & 1, rear = 1 - lead; float l = lead == 0 ? 1f : -1f;
                    p.Hips = new Vector3(0f, 0.20f + 0.26f * end + shake, -0.22f); p.HipsTurn = new Vector3(-42f + 40f * end, -l * 24f, l * -7f); p.ChestTurn = new Vector3(20f, l * 14f, 0f); p.HeadTurn = new Vector3(18f - 14f * end, l * 10f, 0f);
                    p.Foot(lead, 0.09f, 0.11f + shake, 0.42f, -52f, 0.2f); p.Foot(rear, 0.10f, 0.12f, 0.10f, 26f, 1.1f, -24f);
                    p.Hand(rear, 0.36f, 0.09f, -0.42f, 1f, 0.3f, -70f); p.Hand(lead, 0.24f, 0.06f, 0.26f, 0f, 0.7f, -30f);
                    p.Face = 2;
                    break;
                }
                case Mode.Rail:
                {
                    // Side on, along the rail, with the arms doing the work
                    float w = Sin(time * 1.15f) * 0.6f + Sin(time * 2.7f) * 0.4f; int lead = odd & 1, rear = 1 - lead; float l = lead == 0 ? 1f : -1f;
                    p.Hips = new Vector3(0.02f * w, 0.53f + 0.015f * w, -0.01f); p.HipsTurn = new Vector3(8f, -l * 62f, 3f * w); p.ChestTurn = new Vector3(16f, -l * 10f, 8f * w); p.HeadTurn = new Vector3(-12f, l * 66f, -8f * w);
                    p.Foot(lead, 0f, Ankle, 0.25f, -8f, 0.7f); p.Foot(rear, 0f, Ankle, -0.24f, 10f, 0.7f);
                    p.Hand(lead, 0.34f, 0.10f + 0.12f * w, 0.04f, 0f, 0.4f, 0f, -40f); p.Hand(rear, 0.36f, 0.16f - 0.12f * w, 0.02f, 0f, 0.4f, 0f, -40f);
                    p.Face = 2;
                    break;
                }
                case Mode.Roll: p.Ball(f.Side); p.Hips.y = 0.40f - 0.10f * Mathf.Sin(Mathf.Clamp01(m / Rules.RollFor) * Mathf.PI); break;
                default: p.Down(m); break;
            }
            return p;
        }

        void Air(in Frame f, float time, int odd)
        {
            float v = f.Vel.y, up = Smooth(-2.5f, 5f, v), fall = Smooth(-3.5f, -10f, v), k = Mathf.Clamp01(f.Speed / 6f); int lead = odd & 1, rear = 1 - lead; float l = lead == 0 ? 1f : -1f;
            // Off one leg with the other knee up; on the way down the feet come together and look for the ground
            Foot(lead, 0.10f, Mathf.Lerp(0.16f, 0.47f, up), Mathf.Lerp(0.20f, 0.30f, up), Mathf.Lerp(-6f, 14f, up), 0.2f);
            Foot(rear, 0.10f, Mathf.Lerp(0.14f, 0.20f, up) + 0.06f * k, Mathf.Lerp(0.04f, -0.40f * k, up), Mathf.Lerp(6f, 58f, up), 0.15f);
            Hips = new Vector3(0f, 0.72f - 0.04f * fall, 0f); HipsTurn = new Vector3(Mathf.Lerp(4f, 10f + 6f * k, up), l * -8f * up, 0f); ChestTurn = new Vector3(8f + 8f * fall, l * 14f * up, 0f); HeadTurn = new Vector3(Mathf.Lerp(18f, -12f, up), 0f, 0f);
            float w = Sin(time * 2.1f) * fall;
            Hand(rear, Mathf.Lerp(0.30f, 0.06f, up), Mathf.Lerp(0.16f, 0.10f, up) + 0.10f * w, Mathf.Lerp(0.08f, 0.32f, up) + 0.08f * w, 0f, 0.5f, 0f, -30f * (1f - up));
            Hand(lead, Mathf.Lerp(0.30f, 0.24f, up), Mathf.Lerp(0.16f, -0.12f, up) - 0.10f * w, Mathf.Lerp(0.02f, -0.24f, up) - 0.08f * w, 0f, 0.5f, 0f, -30f);
            Face = fall > 0.55f ? 5 : 0;
        }

        /// <summary>Rolled up small.</summary>
        void Ball(int side)
        {
            float l = side < 0 ? -1f : 1f;
            Hips = new Vector3(0f, 0.46f, -0.06f); HipsTurn = new Vector3(30f, 0f, l * 10f); ChestTurn = new Vector3(48f, 0f, 0f); HeadTurn = new Vector3(44f, 0f, 0f);
            for (int s = 0; s < 2; s++) { Foot(s, 0.10f, 0.30f, 0.12f, 30f, 0.3f); Hand(s, -0.02f, -0.30f, 0.26f, 0f, 0.7f); }
            Face = 2;
        }

        /// <summary>Head over heels: how they hold themselves. Kid.cs turns all of them.</summary>
        void Over(in Frame f, float side)
        {
            float q = Mathf.Clamp01(f.Flip), tuck = Mathf.Sin(Mathf.Clamp01(q * 1.08f) * Mathf.PI), open = 1f - tuck;
            tuck = Mathf.Min(1f, tuck * 1.25f); open = 1f - tuck;
            Hips = new Vector3(0f, 0.76f, 0f); Face = q > 0.7f ? 3 : 2;
            if (f.FlipKind == Kind.SideFlip)
            {
                // A wheel without hands: long legs, one after the other
                HipsTurn = new Vector3(6f, 0f, 0f); ChestTurn = new Vector3(8f, 0f, -side * 14f * tuck); HeadTurn = new Vector3(0f, side * 18f * tuck, 0f);
                for (int s = 0; s < 2; s++) { bool first = (s == 0) == (side < 0f); Foot(s, 0.12f + 0.44f * tuck, Mathf.Lerp(0.14f, first ? 0.42f : 0.34f, tuck), first ? 0.05f : -0.04f, 45f * tuck, 0.3f); Hand(s, Mathf.Lerp(0.2f, 0.30f, tuck), Mathf.Lerp(-0.10f, 0.14f, tuck), 0.10f, 0f, 0.6f, 0f, -30f); }
                return;
            }
            bool back = f.FlipKind != Kind.FrontFlip, wall = f.FlipKind == Kind.WallFlip; float small = wall ? 0.72f : 1f;
            HipsTurn = new Vector3(back ? -10f * open : 14f, 0f, 0f); ChestTurn = new Vector3(Mathf.Lerp(back ? -14f : 6f, 38f * small, tuck), 0f, 0f); HeadTurn = new Vector3(Mathf.Lerp(back ? -24f : 0f, 26f * small, tuck), 0f, 0f);
            for (int s = 0; s < 2; s++)
            {
                float late = wall && s == 1 ? 0.5f : 1f;
                Foot(s, 0.10f, Mathf.Lerp(0.10f, 0.56f, tuck * small * late), Mathf.Lerp(back ? 0.08f : -0.10f, 0.24f, tuck * small), 34f, 0.35f);
                Hand(s, Mathf.Lerp(0.10f, 0.02f, tuck), Mathf.Lerp(q < 0.5f ? 0.30f : 0.02f, -0.36f, tuck), Mathf.Lerp(0.22f, 0.30f, tuck), 0f, 0.8f);
            }
        }

        /// <summary>Flat on the ground, and up again.</summary>
        void Down(float m)
        {
            float fall = Smooth(0f, 0.20f, m), up = Smooth(Rules.BailTime - 0.42f, Rules.BailTime - 0.02f, m), hop = Mathf.Abs(Mathf.Sin(Mathf.Clamp01((m - 0.18f) / 0.42f) * Mathf.PI * 2f)) * (1f - Smooth(0.2f, 0.6f, m)) * 0.16f, kick = Sin(m * 3.2f) * (1f - Smooth(0.2f, 0.75f, m));
            var flat = new KidPose { Hips = new Vector3(0f, 0.20f + hop, -0.05f), HipsTurn = new Vector3(78f, 10f, 14f * kick), ChestTurn = new Vector3(6f + 40f * hop, 0f, 10f * kick), HeadTurn = new Vector3(-34f, 14f * kick, 0f), Face = 4 };
            flat.Hand(0, 0.30f, 0.09f, 0.95f, 1f, 0.8f, -80f); flat.Hand(1, 0.34f, 0.09f, 0.62f, 1f, 1f, -80f);
            flat.Foot(0, 0.16f, 0.12f + Mathf.Max(0f, kick) * 0.4f, -0.62f, 78f, 0.3f); flat.Foot(1, 0.22f, 0.12f + Mathf.Max(0f, -kick) * 0.4f, -0.52f, 78f, 0.5f);
            var knee = new KidPose { Hips = new Vector3(0f, 0.36f, -0.12f), HipsTurn = new Vector3(44f, 0f, 0f), ChestTurn = new Vector3(20f, 0f, 0f), HeadTurn = new Vector3(-20f, 0f, 0f), Face = 4 };
            knee.Hand(0, 0.2f, 0.09f, 0.42f, 1f, 0.6f, -80f); knee.Hand(1, 0.2f, 0.09f, 0.40f, 1f, 0.6f, -80f); knee.Foot(0, 0.12f, Ankle, 0.10f, 0f, 0.3f); knee.Foot(1, 0.12f, 0.14f, -0.34f, 56f, 0.3f);
            var stand = new KidPose(); stand.Stand(0f, true); stand.Face = 4; stand.HeadTurn = new Vector3(6f, 0f, 12f);
            var start = new KidPose { Hips = new Vector3(0f, 0.62f, 0.1f), HipsTurn = new Vector3(40f, 0f, 0f), ChestTurn = new Vector3(-10f, 0f, 0f), HeadTurn = new Vector3(-20f, 0f, 0f), Face = 5 };
            start.Hand(0, 0.24f, 0.10f, 0.36f, 0f); start.Hand(1, 0.24f, 0.16f, 0.32f, 0f); start.Foot(0, 0.1f, 0.12f, -0.30f, 50f); start.Foot(1, 0.12f, 0.16f, -0.12f, 40f);
            this = fall < 1f ? Lerp(start, flat, fall) : up < 0.5f ? Lerp(flat, knee, Smooth(0f, 0.5f, up)) : Lerp(knee, stand, Smooth(0.5f, 1f, up));
            Face = m < 0.16f ? 5 : 4;
        }

        void Do(Act act, in Frame f, float time)
        {
            switch (act)
            {
                case Act.Ready: // on their toes, before it starts
                {
                    float b = Mathf.Abs(Sin(time * 0.85f)), l = Sin(time * 0.85f);
                    Hips = new Vector3(0.025f * l, Hip - 0.12f + 0.05f * b, -0.03f); HipsTurn = new Vector3(20f, 6f * l, 2f * l); ChestTurn = new Vector3(10f - 5f * b, -8f * l, 0f); HeadTurn = new Vector3(-24f, 0f, 0f);
                    Foot(0, 0.13f, Ankle + 0.05f * Mathf.Max(0f, l) * b, 0.10f, 14f * Mathf.Max(0f, l), 0.35f); Foot(1, 0.13f, Ankle + 0.05f * Mathf.Max(0f, -l) * b, -0.18f, 26f, 0.35f);
                    Hand(0, 0.08f, -0.24f + 0.05f * b, 0.24f, 0f, 0.7f); Hand(1, 0.10f, -0.26f + 0.05f * b, -0.10f, 0f, 0.7f);
                    Face = 2;
                    break;
                }
                case Act.Film: // the right eye at the camcorder
                    Run(f.Stride, Mathf.Min(f.Speed, 4.5f), time, 0f);
                    HipsTurn = new Vector3(6f, 14f, 0f); ChestTurn = new Vector3(2f, 4f, 0f); HeadTurn = new Vector3(0f, -14f, -6f);
                    Hand(0, -0.02f, 0.14f, 0.27f, 0f, 0.75f, -96f); Hand(1, -0.13f, 0.12f, 0.30f, 0f, 0.7f, -100f);
                    break;
                case Act.Cheer:
                {
                    float t = Mathf.Repeat(time * 1.25f, 1f), jump = Mathf.Max(0f, Sin(t * 0.72f - 0.06f)) * (t < 0.76f ? 1f : 0f), dip = Smooth(0.72f, 0.88f, t) * (1f - Smooth(0.9f, 1f, t)), arm = Sin(time * 2.5f);
                    Hips = new Vector3(0f, Hip + 0.26f * jump - 0.12f * dip, 0f); HipsTurn = new Vector3(4f - 8f * jump, 8f * Sin(time * 0.6f), 0f); ChestTurn = new Vector3(-8f * jump + 8f * dip, 0f, 4f * arm); HeadTurn = new Vector3(-12f * jump, 0f, -4f * arm);
                    Foot(0, 0.13f, Ankle + 0.30f * jump, 0.02f - 0.14f * jump, 40f * jump, 0.4f); Foot(1, 0.13f, Ankle + 0.26f * jump, -0.02f + 0.02f * jump, 30f * jump, 0.4f);
                    Hand(0, 0.10f + 0.03f * arm, 0.40f, 0.08f, 0f, 1f, 0f, -150f); Hand(1, 0.10f - 0.03f * arm, 0.38f, 0.08f, 0f, 1f, 0f, -150f);
                    Face = 3;
                    break;
                }
                default: // bent over, hands on the knees, shaking their head
                {
                    float b = Sin(time * 0.45f);
                    Hips = new Vector3(0f, Hip - 0.07f, -0.13f); HipsTurn = new Vector3(44f, 0f, 0f); ChestTurn = new Vector3(16f + 5f * b, 0f, 0f); HeadTurn = new Vector3(6f, 14f * Sin(time * 0.9f), 0f);
                    Foot(0, 0.16f, Ankle, 0.02f, 0f, 0.4f); Foot(1, 0.16f, Ankle, -0.02f, 0f, 0.4f);
                    Hand(0, 0.17f, 0.46f, 0.17f, 1f, 1f, -40f); Hand(1, 0.17f, 0.46f, 0.15f, 1f, 1f, -40f);
                    Face = Mathf.Repeat(time, 3f) < 1.2f ? 1 : 4;
                    break;
                }
            }
        }

        // ================================================================ between two

        static Limb Mix(in Limb a, in Limb b, float t) => new Limb { At = Vector3.LerpUnclamped(a.At, b.At, t), Fixed = a.Fixed + (b.Fixed - a.Fixed) * t, Pitch = a.Pitch + (b.Pitch - a.Pitch) * t, Roll = a.Roll + (b.Roll - a.Roll) * t, Out = a.Out + (b.Out - a.Out) * t };
        public static KidPose Lerp(in KidPose a, in KidPose b, float t) => new KidPose
        {
            Hips = Vector3.LerpUnclamped(a.Hips, b.Hips, t), HipsTurn = Vector3.LerpUnclamped(a.HipsTurn, b.HipsTurn, t), ChestTurn = Vector3.LerpUnclamped(a.ChestTurn, b.ChestTurn, t), HeadTurn = Vector3.LerpUnclamped(a.HeadTurn, b.HeadTurn, t),
            HandR = Mix(a.HandR, b.HandR, t), HandL = Mix(a.HandL, b.HandL, t), FootR = Mix(a.FootR, b.FootR, t), FootL = Mix(a.FootL, b.FootL, t), Face = t < 0.5f ? a.Face : b.Face,
        };

        // ================================================================ from one thing to the next

        static Limb Plus(in Limb a, in Limb b, float k) => new Limb { At = a.At + b.At * k, Fixed = Mathf.Clamp01(a.Fixed + b.Fixed * k), Pitch = a.Pitch + b.Pitch * k, Roll = a.Roll + b.Roll * k, Out = a.Out + b.Out * k };
        /// <summary>a and so much of b on top.</summary>
        public static KidPose Plus(in KidPose a, in KidPose b, float k) => new KidPose
        {
            Hips = a.Hips + b.Hips * k, HipsTurn = a.HipsTurn + b.HipsTurn * k, ChestTurn = a.ChestTurn + b.ChestTurn * k, HeadTurn = a.HeadTurn + b.HeadTurn * k,
            HandR = Plus(a.HandR, b.HandR, k), HandL = Plus(a.HandL, b.HandL, k), FootR = Plus(a.FootR, b.FootR, k), FootL = Plus(a.FootL, b.FootL, k), Face = a.Face,
        };
        static Limb Less(in Limb a, in Limb b) => new Limb { At = a.At - b.At, Fixed = a.Fixed - b.Fixed, Pitch = a.Pitch - b.Pitch, Roll = a.Roll - b.Roll, Out = a.Out - b.Out };
        public static KidPose Less(in KidPose a, in KidPose b) => new KidPose
        {
            Hips = a.Hips - b.Hips, HipsTurn = a.HipsTurn - b.HipsTurn, ChestTurn = a.ChestTurn - b.ChestTurn, HeadTurn = a.HeadTurn - b.HeadTurn,
            HandR = Less(a.HandR, b.HandR), HandL = Less(a.HandL, b.HandL), FootR = Less(a.FootR, b.FootR), FootL = Less(a.FootL, b.FootL),
        };
    }
}
