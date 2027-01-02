using Sunder.Sim;
using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// How the two stand, fly and hit. A pose is a row of angles in degrees, so any two can be mixed. An arm or a leg has four:
    /// how far it is raised forward (0 hangs down, 90 straight ahead, 180 up), how far out to the side, how far the elbow or
    /// knee is turned inward, and how far that is bent.
    /// </summary>
    public static class SunderPose
    {
        /// <summary>Whole body: up or down in metres, leaning forward, turned right, tipped left. Then chest and head, and the limbs.</summary>
        public const int Lift = 0, Lean = 1, Turn = 2, Tip = 3, Chest = 4, Head = 7, ArmR = 10, ArmL = 14, LegR = 18, LegL = 22, Toe = 26, Count = 27;

        static float[] P(float[] body, float[] chest, float[] head, float[] armR, float[] armL, float[] legR, float[] legL, float toe = 30f)
        {
            var p = new float[Count];
            body.CopyTo(p, 0); chest.CopyTo(p, Chest); head.CopyTo(p, Head); armR.CopyTo(p, ArmR); armL.CopyTo(p, ArmL); legR.CopyTo(p, LegR); legL.CopyTo(p, LegL);
            p[Toe] = toe;
            return p;
        }
        static float[] A(params float[] v) => v;

        /// <summary>One fighter's own way of doing everything.</summary>
        sealed class Style
        {
            public float[] Idle, Stand, Dash, Guard, Draw, Pour, PourDrawn, Gather, Curl, Burst, Raise, Slam, Hurt, HurtLeft, HurtLow, Thrown, Lying, Won, CastR, CastL, Wound, Heavy, HeavyUp, HeavyDown, Hunt, HuntHit, Step;
            /// <summary>Each blow of the combo: drawn back, and landed.</summary>
            public float[][] Back, Land;
        }

        // KILN boxes: fists low, elbows out, all from the shoulder.
        static readonly Style Kiln = new Style
        {
            Idle = P(A(0, 8, 10, 0), A(4, -6, 0), A(-6, -4, 0), A(28, 26, 30, 78), A(46, 22, 26, 88), A(6, 14, -8, 34), A(34, 12, -8, 66), 28),
            Stand = P(A(-0.05f, 6, 12, 0), A(6, -6, 0), A(-6, -6, 0), A(26, 26, 30, 80), A(44, 22, 26, 88), A(-18, 16, -10, 20), A(24, 14, -10, 26), 0),
            Dash = P(A(0, 0, 0, 0), A(12, -14, 0), A(-52, 0, 0), A(-24, 24, 0, 40), A(96, 6, 40, 104), A(-6, 7, 0, 14), A(18, 8, 0, 50), 46),
            Guard = P(A(0, 10, 0, 0), A(12, 0, 0), A(10, 0, 0), A(78, 2, 34, 112), A(84, 0, 34, 104), A(22, 12, 0, 48), A(40, 12, 0, 72), 24),
            Draw = P(A(-0.04f, 4, 0, 0), A(10, 0, 0), A(-4, 0, 0), A(38, 30, 52, 106), A(38, 30, 52, 106), A(4, 18, -8, 40), A(26, 18, -8, 58), 26),
            Pour = P(A(0, -4, 0, 0), A(-16, 0, 0), A(-4, 0, 0), A(-34, 52, -10, 44), A(-34, 52, -10, 44), A(24, 20, -8, 46), A(-10, 16, -8, 36), 30),
            PourDrawn = P(A(-0.05f, 12, 0, 0), A(20, 0, 0), A(-8, 0, 0), A(50, 28, 58, 112), A(50, 28, 58, 112), A(12, 18, -8, 52), A(34, 18, -8, 66), 26),
            Gather = P(A(-0.03f, 4, 0, 0), A(-4, 0, 0), A(6, 0, 0), A(4, 36, 40, 96), A(4, 36, 40, 96), A(14, 24, -14, 44), A(14, 24, -14, 44), 26),
            Curl = P(A(-0.06f, 22, 0, 0), A(30, 0, 0), A(26, 0, 0), A(68, 6, 40, 122), A(68, 6, 40, 122), A(64, 10, 0, 96), A(48, 10, 0, 84), 34),
            Burst = P(A(0.12f, -8, 0, 0), A(-22, 0, 0), A(-20, 0, 0), A(-8, 62, 10, 70), A(-8, 62, 10, 70), A(-6, 24, -10, 30), A(10, 24, -10, 40), 36),
            Raise = P(A(0.1f, -10, 0, 0), A(-18, 0, 0), A(-14, 0, 0), A(166, 14, 20, 40), A(166, 14, 20, 40), A(-10, 14, 0, 34), A(16, 12, 0, 56), 34),
            Slam = P(A(-0.1f, 34, 0, 0), A(30, 0, 0), A(-14, 0, 0), A(40, 8, 20, 14), A(40, 8, 20, 14), A(44, 18, -8, 82), A(6, 18, -8, 60), 24),
            Hurt = P(A(0, -14, -12, 0), A(-18, 22, 0), A(-22, 26, 8), A(-10, 40, 0, 30), A(24, 44, 10, 40), A(18, 10, 0, 30), A(34, 12, 0, 56), 34),
            HurtLeft = P(A(0, -10, 12, 0), A(-8, -30, 0), A(-10, -34, -8), A(30, 44, 10, 50), A(-14, 40, 0, 30), A(34, 12, 0, 50), A(14, 10, 0, 30), 34),
            HurtLow = P(A(0, 20, 0, 0), A(34, 0, 0), A(20, 0, 0), A(50, 14, 30, 70), A(44, 16, 30, 76), A(30, 10, 0, 40), A(46, 10, 0, 60), 34),
            Thrown = P(A(0, 0, 0, 0), A(28, 0, 0), A(24, 0, 0), A(74, 34, 0, 20), A(88, 26, 0, 26), A(62, 14, 0, 30), A(78, 10, 0, 44), 34),
            Lying = P(A(0, 0, 0, 0), A(-4, 0, 0), A(-8, 20, 0), A(10, 74, 0, 26), A(-4, 58, 0, 34), A(4, 16, 0, 12), A(22, 14, 0, 46), 24),
            Won = P(A(0, -2, 0, 0), A(-8, 0, 0), A(-10, 0, 0), A(158, 16, 10, 34), A(-6, 34, 40, 84), A(-4, 16, -10, 12), A(8, 16, -10, 18), 14),
            CastR = P(A(0, 10, 0, 0), A(6, -38, 0), A(-4, 34, 0), A(90, 4, 0, 4), A(8, 34, 30, 96), A(-6, 14, 0, 40), A(36, 12, 0, 60), 28),
            CastL = P(A(0, 10, 0, 0), A(6, 38, 0), A(-4, -34, 0), A(8, 34, 30, 96), A(90, 4, 0, 4), A(36, 12, 0, 60), A(-6, 14, 0, 40), 28),
            Wound = P(A(-0.02f, 4, 34, 0), A(-4, 44, 0), A(-2, -60, 0), A(-46, 40, 20, 112), A(74, 16, 30, 60), A(-14, 18, 0, 46), A(40, 14, 0, 62), 28),
            Heavy = P(A(0, 26, -16, 0), A(16, -58, 0), A(-20, 58, 0), A(92, 6, 0, 2), A(-34, 42, 20, 92), A(-28, 12, 0, 22), A(48, 12, 0, 66), 34),
            HeavyUp = P(A(0.06f, -10, -10, 0), A(-14, -40, 0), A(-24, 30, 0), A(164, 6, 0, 14), A(-10, 38, 20, 90), A(-16, 10, 0, 20), A(52, 10, 0, 84), 40),
            HeavyDown = P(A(0, 40, 0, 0), A(30, 0, 0), A(-24, 0, 0), A(56, 4, 26, 12), A(56, 4, 26, 12), A(-18, 14, 0, 40), A(30, 14, 0, 74), 34),
            Hunt = P(A(0, -10, 0, 0), A(-20, 0, 0), A(6, 0, 0), A(172, 2, 30, 60), A(172, 2, 30, 60), A(-14, 12, 0, 60), A(24, 12, 0, 80), 34),
            HuntHit = P(A(0, 38, 0, 0), A(32, 0, 0), A(-22, 0, 0), A(58, 2, 26, 10), A(58, 2, 26, 10), A(-20, 14, 0, 34), A(28, 14, 0, 70), 34),
            Step = P(A(0, 0, 0, 0), A(6, 0, 0), A(0, 0, 0), A(40, 24, 30, 90), A(52, 20, 30, 90), A(26, 10, 0, 60), A(48, 10, 0, 90), 38),
            Back = new[]
            {
                P(A(0, 6, 22, 0), A(0, 40, 0), A(0, -48, 0), A(-22, 54, 30, 104), A(60, 18, 30, 84), A(-6, 16, 0, 40), A(36, 12, 0, 62), 28),
                P(A(0, 6, -22, 0), A(0, -40, 0), A(0, 48, 0), A(60, 18, 30, 84), A(-22, 54, 30, 104), A(36, 12, 0, 62), A(-6, 16, 0, 40), 28),
                P(A(-0.06f, 18, 16, 0), A(18, 34, 0), A(-14, -36, 0), A(-30, 24, 20, 86), A(56, 20, 30, 90), A(10, 16, 0, 60), A(44, 12, 0, 78), 28),
                P(A(-0.04f, 14, -20, 0), A(14, -36, 0), A(-10, 42, 0), A(56, 20, 30, 90), A(-26, 38, 30, 100), A(40, 12, 0, 74), A(4, 16, 0, 52), 28),
                P(A(0.04f, -14, 0, 0), A(-22, 0, 0), A(4, 0, 0), A(168, 4, 34, 74), A(168, 4, 34, 74), A(-14, 14, 0, 56), A(20, 12, 0, 74), 34),
            },
            Land = new[]
            {
                P(A(0, 14, -18, 0), A(8, -52, 0), A(-8, 58, 0), A(88, 22, 62, 40), A(20, 30, 30, 100), A(-16, 14, 0, 26), A(40, 12, 0, 60), 32),
                P(A(0, 14, 18, 0), A(8, 52, 0), A(-8, -58, 0), A(20, 30, 30, 100), A(88, 22, 62, 40), A(40, 12, 0, 60), A(-16, 14, 0, 26), 32),
                P(A(0.06f, -8, -20, 0), A(-12, -44, 0), A(-14, 44, 0), A(128, 8, 10, 56), A(16, 34, 30, 100), A(-14, 12, 0, 18), A(50, 10, 0, 80), 38),
                P(A(0, 22, 20, 0), A(18, 50, 0), A(-22, -52, 0), A(20, 32, 30, 104), A(70, 6, 10, 16), A(44, 12, 0, 66), A(-16, 14, 0, 30), 32),
                P(A(-0.04f, 34, 0, 0), A(30, 0, 0), A(-24, 0, 0), A(62, 2, 28, 12), A(62, 2, 28, 12), A(-20, 14, 0, 34), A(32, 14, 0, 72), 34),
            },
        };

        // TARN fences: narrow, one hand ahead, the fins on its forearms are the blades, and half of it is kicks.
        static readonly Style Tarn = new Style
        {
            Idle = P(A(0, 3, 32, 0), A(0, -4, 0), A(0, -26, 0), A(-6, 24, 20, 62), A(62, 12, 10, 44), A(-14, 6, 0, 22), A(38, 4, 0, 74), 54),
            Stand = P(A(-0.03f, 3, 34, 0), A(2, -6, 0), A(-2, -26, 0), A(-6, 24, 20, 62), A(60, 12, 10, 46), A(-16, 10, -12, 14), A(20, 8, 0, 22), 0),
            Dash = P(A(0, 0, 0, 0), A(-6, 0, 0), A(-58, 0, 0), A(-22, 18, 0, 8), A(-22, 18, 0, 8), A(-4, 3, 0, 8), A(8, 3, 0, 26), 66),
            Guard = P(A(0, 0, 24, 0), A(6, 0, 0), A(6, -18, 0), A(92, 6, 74, 78), A(62, 4, 70, 84), A(4, 8, 0, 34), A(44, 6, 0, 80), 50),
            Draw = P(A(0, -4, 46, 0), A(-4, 30, 0), A(0, -72, 0), A(-54, 34, 10, 82), A(86, 14, 0, 6), A(-14, 10, 0, 30), A(40, 6, 0, 70), 54),
            Pour = P(A(0, 12, -20, 0), A(4, -40, 0), A(-8, 54, 0), A(90, 4, 0, 2), A(74, 0, 66, 72), A(-22, 6, 0, 10), A(34, 6, 0, 62), 58),
            PourDrawn = P(A(0, -6, 52, 0), A(-6, 38, 0), A(0, -84, 0), A(-66, 38, 10, 92), A(88, 14, 0, 4), A(-16, 10, 0, 34), A(44, 6, 0, 74), 54),
            Gather = P(A(0.04f, -4, 0, 0), A(-10, 0, 0), A(-14, 0, 0), A(24, 46, -40, 40), A(24, 46, -40, 40), A(-8, 5, 0, 14), A(20, 4, 0, 50), 60),
            Curl = P(A(-0.02f, 16, 0, 0), A(26, 0, 0), A(34, 0, 0), A(78, 2, 74, 98), A(70, 4, 74, 104), A(76, 4, 0, 116), A(66, 4, 0, 106), 56),
            Burst = P(A(0.2f, -10, 0, 0), A(-20, 0, 0), A(-26, 0, 0), A(8, 84, -30, 14), A(8, 84, -30, 14), A(-10, 6, 0, 10), A(4, 6, 0, 26), 66),
            Raise = P(A(0.14f, -6, 40, 0), A(-12, 30, 0), A(-22, -40, 0), A(172, 8, 0, 12), A(20, 60, -20, 20), A(-14, 4, 0, 14), A(30, 4, 0, 64), 60),
            Slam = P(A(0, 14, -30, 0), A(12, -46, 0), A(6, 50, 0), A(62, 30, 0, 6), A(-20, 58, 0, 20), A(-20, 8, 0, 18), A(48, 6, 0, 84), 56),
            Hurt = P(A(0, -18, -10, 0), A(-22, 20, 0), A(-26, 24, 10), A(-20, 46, 0, 24), A(20, 52, 0, 30), A(14, 6, 0, 30), A(36, 8, 0, 60), 54),
            HurtLeft = P(A(0, -12, 14, 0), A(-10, -34, 0), A(-12, -38, -10), A(26, 50, 0, 40), A(-22, 44, 0, 22), A(38, 8, 0, 56), A(10, 6, 0, 26), 54),
            HurtLow = P(A(0, 24, 0, 0), A(38, 0, 0), A(24, 0, 0), A(48, 16, 20, 50), A(56, 14, 20, 56), A(26, 6, 0, 36), A(48, 6, 0, 64), 54),
            Thrown = P(A(0, 0, 0, 0), A(32, 0, 0), A(28, 0, 0), A(84, 30, 0, 12), A(98, 22, 0, 18), A(70, 8, 0, 22), A(88, 6, 0, 40), 60),
            Lying = P(A(0, 0, 0, 0), A(-4, 0, 0), A(-6, -24, 0), A(-4, 62, 0, 20), A(30, 70, 0, 40), A(2, 8, 0, 8), A(26, 10, 0, 56), 40),
            Won = P(A(0, -2, 24, 0), A(-4, -8, 0), A(4, -14, 0), A(-8, 16, 0, 10), A(66, 6, 78, 118), A(-6, 5, 0, 8), A(14, 4, 0, 34), 50),
            CastR = P(A(0, 6, -10, 0), A(2, -34, 0), A(-2, 40, 0), A(90, 8, 0, 6), A(-20, 36, 10, 50), A(-18, 6, 0, 16), A(36, 6, 0, 66), 56),
            CastL = P(A(0, 6, 34, 0), A(2, 24, 0), A(-2, -52, 0), A(-20, 36, 10, 50), A(90, 8, 0, 6), A(-18, 6, 0, 16), A(36, 6, 0, 66), 56),
            Wound = P(A(0, -6, 60, 0), A(-4, 34, 0), A(0, -84, 0), A(-40, 46, 0, 40), A(58, 14, 40, 70), A(24, 20, 0, 104), A(6, 6, 0, 30), 52),
            Heavy = P(A(0, -18, -34, 24), A(10, -20, 0), A(-4, 46, -14), A(-30, 48, 0, 26), A(40, 40, 20, 60), A(98, 26, 0, 4), A(-14, 8, 0, 26), 40),
            HeavyUp = P(A(0.06f, -34, 0, 0), A(4, 0, 0), A(10, 0, 0), A(-40, 40, 0, 20), A(-30, 46, 0, 30), A(150, 4, 0, 4), A(-20, 6, 0, 20), 60),
            HeavyDown = P(A(0, 18, 0, 0), A(24, 0, 0), A(-10, 0, 0), A(-44, 40, 0, 30), A(-36, 46, 0, 30), A(58, 4, 0, 2), A(-14, 8, 0, 54), 20),
            Hunt = P(A(0, -26, 0, 0), A(-8, 0, 0), A(14, 0, 0), A(-30, 52, 0, 30), A(-20, 56, 0, 30), A(152, 4, 0, 10), A(-10, 6, 0, 40), 50),
            HuntHit = P(A(0, 14, 0, 0), A(22, 0, 0), A(-8, 0, 0), A(-46, 40, 0, 24), A(-40, 46, 0, 24), A(48, 4, 0, 2), A(-18, 8, 0, 50), 16),
            Step = P(A(0, 0, 20, 0), A(0, 0, 0), A(0, -10, 0), A(-14, 30, 0, 30), A(30, 26, 10, 50), A(4, 4, 0, 40), A(40, 4, 0, 90), 60),
            Back = new[]
            {
                P(A(0, 0, 50, 0), A(0, 40, 0), A(0, -82, 0), A(20, 70, 0, 96), A(64, 12, 10, 50), A(-14, 6, 0, 24), A(38, 4, 0, 70), 54),
                P(A(0, 4, -26, 0), A(4, -44, 0), A(0, 64, 0), A(30, 24, 20, 60), A(64, 6, 84, 110), A(-16, 6, 0, 20), A(36, 4, 0, 66), 54),
                P(A(0, -4, 64, 0), A(-4, 30, 0), A(0, -84, 0), A(-26, 44, 0, 40), A(50, 16, 40, 70), A(30, 34, 0, 112), A(-6, 6, 0, 24), 50),
                P(A(0, 6, -10, 0), A(10, -10, 0), A(-4, 18, 0), A(70, 26, 10, 40), A(80, 22, 10, 40), A(-16, 6, 0, 20), A(-20, 6, 0, 80), 54),
                P(A(0, -4, 100, 0), A(-4, 50, 0), A(4, -90, 0), A(-14, 54, 0, 40), A(30, 40, 0, 60), A(50, 20, 0, 118), A(-8, 6, 0, 30), 50),
            },
            Land = new[]
            {
                P(A(0, 10, -20, 0), A(6, -50, 0), A(-4, 64, 0), A(78, -14, 0, 10), A(-10, 34, 10, 50), A(-22, 6, 0, 12), A(38, 4, 0, 64), 56),
                P(A(0, 6, 34, 0), A(0, 44, 0), A(-2, -74, 0), A(-14, 34, 10, 50), A(84, 46, 0, 8), A(-20, 6, 0, 14), A(40, 4, 0, 68), 56),
                P(A(0, -16, -30, 26), A(8, -20, 0), A(-2, 48, -16), A(-30, 46, 0, 30), A(36, 40, 20, 60), A(94, 30, 0, 6), A(-14, 8, 0, 24), 40),
                P(A(0.05f, -10, 6, 0), A(18, 0, 0), A(-4, -6, 0), A(30, 20, 30, 60), A(36, 18, 30, 60), A(-18, 6, 0, 14), A(104, 2, 0, 116), 60),
                P(A(0, -22, -60, 20), A(6, -30, 0), A(0, 80, -10), A(-36, 50, 0, 26), A(26, 56, 0, 40), A(104, 16, 0, 2), A(-18, 8, 0, 20), 34),
            },
        };

        static readonly Style[] Styles = { Kiln, Tarn };

        static void Copy(float[] from, float[] to) => System.Array.Copy(from, to, Count);
        static void Mix(float[] a, float[] b, float t, float[] to) { for (int k = 0; k < Count; k++) to[k] = Mathf.LerpUnclamped(a[k], b[k], t); }
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>How the body gets into a pose. SunderFighter puts every joint on a spring, see there.</summary>
        public struct Feel
        {
            /// <summary>How soon it is there, for each step; how much of that the legs have, which trail behind unless they kick; and how little it swings past.</summary>
            public float Quick, Legs, Damp;
            /// <summary>How much it trembles, in degrees, and how much it leans into speeding up and slowing down.</summary>
            public float Shiver, Sway;
        }

        /// <summary>The pose fighter i is on its way to. now: its own clock. turn: which way the whole body faces and leans.</summary>
        public static Feel Of(Duel d, int i, float now, float[] p, out Quaternion turn)
        {
            Fighter f = d.P[i], o = d.P[1 - i];
            var s = Styles[i];
            var feel = new Feel { Quick = 0.42f, Legs = 0.7f, Damp = 0.88f };
            Vector3 to = o.Pos - f.Pos;
            to = to.sqrMagnitude > 0.05f ? to.normalized : f.Face;
            var look = Quaternion.LookRotation(f.Face.sqrMagnitude > 0.01f ? f.Face : Vector3.forward);
            turn = look;

            switch (f.St)
            {
                case St.Dash: case St.Rush:
                    Copy(s.Dash, p);
                    float kick = Mathf.Sin(now * (i == 1 ? 15f : 9f)), roll = Mathf.Sin(now * 4.2f);
                    if (i == 1) { p[LegR] += kick * 12f; p[LegL] += kick * 14f - 4f; p[LegR + 3] += 12f - kick * 12f; p[LegL + 3] += 6f - kick * 14f; p[Chest] -= kick * 5f; }
                    else { p[LegR] += kick * 4f; p[LegL] -= kick * 4f; p[LegL + 3] += kick * 6f; p[ArmR + 1] += roll * 4f; }
                    p[Chest + 1] += roll * 4f; p[Head + 1] -= roll * 4f;
                    turn = Along(look, f.Way, f.St == St.Rush ? 0.82f : 0.74f);
                    feel.Quick = 0.5f; feel.Sway = 0.4f;
                    break;
                case St.Strike:
                    Blow(p, s.Back[f.Combo], s.Land[f.Combo], s.Idle, f.F, Rules.StrikeAt[f.Combo], Rules.StrikeEnd[f.Combo], ref feel);
                    turn = Facing(look, to, 0.8f);
                    break;
                case St.Smash:
                    var land = Duel.High(f) ? s.HeavyUp : Duel.Low(f) ? s.HeavyDown : s.Heavy;
                    var wound = land == s.HeavyDown ? s.Hunt : s.Wound;
                    turn = Facing(look, to, 0.8f);
                    if (f.Dur == 0 && f.F < Duel.Tap(f) && !f.Quick) { Copy(s.Back[f.Combo], p); feel.Quick = 0.8f; feel.Damp = 0.85f; feel.Legs = 1f; } // it may still be a light blow
                    else if (f.Dur == 0)
                    {
                        Copy(wound, p);
                        p[Turn] += 14f * f.Charge; p[Chest + 1] += 10f * f.Charge;
                        feel.Shiver = 2.5f * f.Charge; feel.Quick = 0.55f; feel.Legs = 0.85f;
                    }
                    else Blow(p, wound, land, s.Idle, f.F, Rules.SmashAt, Rules.SmashEnd, ref feel);
                    break;
                case St.Guard: Copy(s.Guard, p); turn = Facing(look, to, 0.6f); feel.Quick = 0.85f; feel.Damp = 0.8f; feel.Sway = 0.6f; break;
                case St.Sense: // loose, one hand out, and nothing gets past it
                    Mix(s.CastL, s.Gather, 0.35f, p);
                    p[Lift] += 0.03f * Mathf.Sin(now * 4f);
                    turn = Facing(look, to, 0.6f); feel.Quick = 0.7f; feel.Sway = 0.8f;
                    break;
                case St.Step:
                    // Thrown into it, and upright again by the time it runs out.
                    float over = Ease((f.F - 7) / 9f);
                    Mix(s.Step, s.Idle, over, p);
                    turn = Along(look, f.Way, 0.42f * (1f - over));
                    feel.Quick = Mathf.Lerp(0.8f, 0.45f, over); feel.Sway = over;
                    break;
                case St.Aim:
                    Mix(s.Draw, s.PourDrawn, f.F > Rules.TapTime ? Ease(f.Charge) : 0f, p);
                    if (f.F > Rules.TapTime) feel.Shiver = 1f + 2f * f.Charge;
                    turn = Facing(look, to, 0.7f);
                    feel.Quick = 0.6f; feel.Sway = 0.4f;
                    break;
                case St.Cast:
                    Mix(f.Combo == 0 ? s.CastR : s.CastL, s.Idle, 0.6f * Ease((f.F - 6) / 9f), p);
                    turn = Facing(look, to, 0.7f);
                    feel.Quick = f.F < 6 ? 1f : 0.5f; feel.Damp = 0.75f; feel.Sway = 0.4f;
                    break;
                case St.Beam: case St.Clash:
                    Copy(f.St == St.Beam && f.F < Rules.BeamAt - 2 ? s.PourDrawn : s.Pour, p);
                    feel.Shiver = f.St == St.Clash ? 3f : 1.6f;
                    turn = Facing(look, f.Way, 0.85f);
                    feel.Quick = f.St == St.Beam && f.F < Rules.BeamAt + 6 ? 0.9f : 0.6f; feel.Damp = 0.8f;
                    break;
                case St.Gather:
                    Copy(s.Gather, p);
                    float deep = Mathf.Clamp01((f.F - 6) / 16f);
                    p[Lift] += 0.04f * Mathf.Sin(now * 5f) * deep;
                    feel.Shiver = 1.3f * deep; feel.Sway = 0.6f;
                    break;
                case St.Ascend: Rise(s, f, p, ref feel); break;
                case St.Unleash:
                    if (f.F < 34) { Copy(s.Raise, p); feel.Shiver = f.F / 14f; feel.Quick = 0.3f; }
                    else if (f.F < f.Dur - 24) { Copy(s.Slam, p); if (i == 1 && f.F > 60) Mix(s.Slam, s.Gather, 0.7f, p); feel.Quick = f.F < 46 ? 0.9f : 0.35f; feel.Damp = 0.78f; }
                    else Copy(s.Idle, p);
                    break;
                case St.Stagger:
                    int which = f.Chain % 3;
                    bool broken = f.Dur >= Rules.BreakStun;
                    Mix(broken || which == 0 ? s.HurtLow : which == 1 ? s.Hurt : s.HurtLeft, s.Idle, 0.55f * Ease((f.F - f.Dur * 0.45f) / (f.Dur * 0.55f)), p); // knocked back, and already pulling itself together
                    if (broken) { p[Tip] = 8f * Mathf.Sin(now * 5f); p[Head + 2] = 14f * Mathf.Sin(now * 5f + 1f); }
                    turn = Facing(look, to, 0.5f);
                    feel.Quick = f.F < 6 ? 0.95f : 0.5f; feel.Damp = 0.7f;
                    break;
                case St.Flung: case St.Ko:
                    if (f.St == St.Ko && f.F > 8 && d.Under(f.Pos, 0.5f) < 0.15f) { Copy(s.Lying, p); turn = Flat(look); feel.Quick = 0.45f; break; }
                    Copy(s.Thrown, p);
                    turn = Along(Quaternion.LookRotation(Away(f, look)), f.Way, 0.52f);
                    // Head over heels, slower and slower.
                    if (f.F > 7) turn = turn * Quaternion.AngleAxis(-Mathf.Min(360f, 420f * (1f - Mathf.Exp(-(f.F - 7) / 27f))), Vector3.right);
                    feel.Quick = 0.7f; feel.Legs = 0.6f; feel.Damp = 0.78f;
                    break;
                case St.Down:
                    Copy(s.Lying, p);
                    turn = Flat(look);
                    if (f.F > Rules.DownTime - 10) { Copy(s.Curl, p); turn = Quaternion.Slerp(turn, look, 0.7f); }
                    feel.Quick = 0.5f; feel.Legs = 0.85f;
                    break;
                case St.Chase:
                    turn = Facing(look, to, 0.8f);
                    Blow(p, s.Hunt, s.HuntHit, s.Idle, f.F, Rules.ChaseHit, Rules.ChaseEnd, ref feel);
                    break;
                default: Hover(s, f, i, p, now, Mathf.Clamp01(1f - d.Under(f.Pos, 0.8f) / 0.8f), ref turn); feel.Sway = 1f; break;
            }
            if (d.Over && i == d.Winner) { Copy(s.Won, p); turn = look; p[Lift] += 0.03f * Mathf.Sin(now * 2f); feel = new Feel { Quick = 0.17f, Legs = 0.9f, Damp = 0.95f }; }
            return feel;
        }

        /// <summary>Hanging in the air, or standing on a stone: leans into the way it is going.</summary>
        static void Hover(Style s, Fighter f, int i, float[] p, float now, float ground, ref Quaternion turn)
        {
            Mix(s.Idle, s.Stand, ground, p);
            float breath = Mathf.Sin(now * 2.1f + i * 1.7f);
            p[Lift] += 0.05f * breath * (1f - ground);
            p[Turn] += 2.5f * Mathf.Sin(now * 0.9f + i) * (1f - ground); p[Tip] += 1.5f * Mathf.Sin(now * 1.3f + i * 2f) * (1f - ground);
            p[Chest] += 1.6f * breath; p[ArmR + 1] += 2f * breath; p[ArmL + 1] += 2f * breath;
            p[LegR + 3] += 5f * Mathf.Sin(now * 1.7f + 1f) * (1f - ground); p[LegL + 3] += 5f * Mathf.Sin(now * 1.7f + 2.4f) * (1f - ground);
            Vector3 v = Quaternion.Inverse(turn) * f.Vel;
            float ahead = Mathf.Clamp(v.z / 16f, -1f, 1f), side = Mathf.Clamp(v.x / 16f, -1f, 1f), up = Mathf.Clamp(v.y / 16f, -1f, 1f);
            p[Lean] += ahead * 26f; p[Tip] -= side * 24f; p[Head] -= ahead * 20f; p[Head + 2] += side * 14f;
            // Legs trail behind.
            float trail = ahead * 26f - up * 12f;
            p[LegR] -= trail; p[LegL] -= trail; p[LegR + 1] += -side * 14f; p[LegL + 1] += side * 14f;
            p[LegR + 3] -= Mathf.Max(0f, up) * 18f; p[LegL + 3] -= Mathf.Max(0f, up) * 34f;
            p[Toe] += Mathf.Max(0f, up) * 20f;
        }

        /// <summary>Going up a form: it curls up round what it has gathered, shakes, and throws itself open.</summary>
        static void Rise(Style s, Fighter f, float[] p, ref Feel feel)
        {
            int open = Rules.AscendAt;
            feel.Quick = 0.3f; feel.Legs = 0.85f;
            if (f.F < open)
            {
                Mix(s.Gather, s.Curl, Ease(f.F / 20f), p);
                feel.Shiver = 5f * Mathf.Pow(f.F / (float)open, 2f);
                p[Lift] += 0.25f * Ease(f.F / (float)open);
                return;
            }
            float shut = Ease((f.F - (f.Dur - 24)) / 24f);
            Mix(s.Burst, s.Idle, shut, p);
            feel.Shiver = 4f * Mathf.Exp(-(f.F - open) / 14f);
            if (f.F < open + 10) { feel.Quick = 0.75f; feel.Damp = 0.62f; }
            p[Lift] += 0.25f * (1f - shut);
        }

        /// <summary>A blow: drawn back, through where it lands on frame `at`, a little further, and back to rest without a stop.</summary>
        static void Blow(float[] p, float[] back, float[] land, float[] idle, int t, int at, int end, ref Feel feel)
        {
            feel.Legs = 1f;
            int swing = at > 7 ? 4 : 3; // the heavier, the longer it takes to come round
            if (t < at - swing) { Copy(back, p); feel.Quick = 0.8f; feel.Damp = 0.85f; }
            else if (t < at + 5) { Copy(land, p); feel.Quick = t > at + 1 ? 0.7f : swing > 3 ? 0.95f : 1.25f; feel.Damp = 0.74f; }
            else { Mix(land, idle, Ease((t - at - 5) / (float)Mathf.Max(1, end - at - 5)), p); feel.Quick = 0.55f; feel.Legs = 0.8f; }
        }

        /// <summary>Trembling, laid over a pose just before it is drawn.</summary>
        public static void Shiver(float[] p, float now, float how)
        {
            if (how <= 0.01f) return;
            how *= 0.6f;
            p[Chest + 1] += how * Mathf.Sin(now * 91f); p[Head + 1] += how * 0.8f * Mathf.Sin(now * 83f + 1f);
            p[ArmR] += how * Mathf.Sin(now * 97f + 2f); p[ArmL] += how * Mathf.Sin(now * 89f + 3f);
            p[ArmR + 3] += how * Mathf.Sin(now * 103f); p[ArmL + 3] += how * Mathf.Sin(now * 101f + 4f);
        }

        /// <summary>Leaning into speeding up and against slowing down, while the legs swing on. by: how much faster it goes than a moment ago, in metres a second, seen from itself.</summary>
        public static void Sway(float[] p, Vector3 by, float how)
        {
            float ahead = Mathf.Clamp(by.z, -26f, 26f) * how, side = Mathf.Clamp(by.x, -26f, 26f) * how, up = Mathf.Clamp(by.y, -20f, 20f) * how;
            p[Lean] += ahead * 0.8f; p[Tip] -= side * 0.9f;
            p[Head] -= ahead * 0.6f; p[Head + 2] += side * 0.6f;
            p[LegR] -= ahead * 1.1f + up * 0.5f; p[LegL] -= ahead * 0.8f + up * 0.5f;
            p[LegR + 1] -= side * 0.6f; p[LegL + 1] += side * 0.6f;
            p[ArmR + 1] += Mathf.Abs(ahead) * 0.3f; p[ArmL + 1] += Mathf.Abs(ahead) * 0.3f;
        }

        /// <summary>Turned up or down towards something as well.</summary>
        static Quaternion Facing(Quaternion look, Vector3 to, float how)
        {
            float up = Mathf.Asin(Mathf.Clamp(to.y / Mathf.Max(to.magnitude, 1e-4f), -1f, 1f)) * Mathf.Rad2Deg;
            return look * Quaternion.AngleAxis(-up * how, Vector3.right);
        }

        /// <summary>The head pointed along `way`, by so much.</summary>
        static Quaternion Along(Quaternion look, Vector3 way, float how)
        {
            if (way.sqrMagnitude < 0.01f) return look;
            return Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, way.normalized, 0.97f)), how) * look;
        }

        /// <summary>Whoever is thrown looks back at where it came from.</summary>
        static Vector3 Away(Fighter f, Quaternion look)
        {
            var back = new Vector3(-f.Way.x, 0f, -f.Way.z);
            return back.sqrMagnitude > 0.04f ? back.normalized : look * Vector3.forward;
        }

        /// <summary>On its back.</summary>
        static Quaternion Flat(Quaternion look) => look * Quaternion.AngleAxis(-84f, Vector3.right);
    }
}
