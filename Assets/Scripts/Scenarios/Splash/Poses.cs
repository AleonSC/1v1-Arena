using System.Collections.Generic;
using UnityEngine;

namespace Splash
{
    public enum Face { Set, Grit, Shout, Hurt }

    /// <summary>
    /// A key drawing. All angles are from the page: 0 ahead, 90 down, -90 up. N is the arm or the leg nearer to us, F the far one.
    /// </summary>
    public sealed class Pose
    {
        // Lean, bend, how the head sits, how far the chest is turned to us, the arms, the legs with their feet, and how much larger and longer each is drawn
        public const int T = 0, B = 1, Ht = 2, Tw = 3, ArmN = 4, ArmF = 6, LegN = 8, LegF = 11, BigN = 14, BigF = 15, BigLegN = 16, BigLegF = 17, LongN = 18, LongF = 19, LongLegN = 20, LongLegF = 21, Many = 22;
        public readonly float[] V = new float[Many];
        public Face Face;
        /// <summary>The near leg goes over the body, not behind it.</summary>
        public bool Over;
        /// <summary>A hand that is open, not a fist.</summary>
        public bool OpenN, OpenF;

        public Pose() { for (int i = BigN; i < Many; i++) V[i] = 1f; }

        public Pose(Face face, float t, float b, float ht, float tw, float an, float an2, float af, float af2, float ln, float ln2, float ln3, float lf, float lf2, float lf3) : this()
        {
            Face = face;
            var v = new[] { t, b, ht, tw, an, an2, af, af2, ln, ln2, ln3, lf, lf2, lf3 };
            v.CopyTo(V, 0);
        }

        Pose With(int i, float v) { V[i] = v; return this; }
        public Pose Arm(float big, float longer = 1f) => With(BigN, big).With(LongN, longer);
        public Pose Far(float big, float longer = 1f) => With(BigF, big).With(LongF, longer);
        public Pose Leg(float big, float longer = 1f) => With(BigLegN, big).With(LongLegN, longer);
        public Pose Open(bool near = true, bool far = true) { OpenN = near; OpenF = far; return this; }
        public Pose Front() { Over = true; return this; }

        public void Mix(Pose a, Pose b, float t)
        {
            for (int i = 0; i < Many; i++) V[i] = Mathf.LerpUnclamped(a.V[i], b.V[i], t);
            Face = b.Face; Over = b.Over; OpenN = b.OpenN; OpenF = b.OpenF;
        }

        public void Take(Pose p) => Mix(p, p, 0f);

        // ---------------------------------------------------------------- the drawings

        const Face S = Face.Set, G = Face.Grit, X = Face.Shout, H = Face.Hurt;
        /// <summary>How each of them stands, breathing in and out.</summary>
        public static readonly Pose[][] Idle =
        {
            new[] { new Pose(S, 10, 12, 4, .7f, 128, -42, 66, -38, 122, 116, 6, 44, 102, 0), new Pose(S, 13, 14, 5, .7f, 132, -36, 70, -34, 126, 113, 6, 39, 106, 0) },
            new[] { new Pose(S, 20, 16, -4, .72f, 124, 66, 52, 6, 126, 108, 0, 40, 104, 0).Open(), new Pose(S, 24, 18, -4, .72f, 120, 72, 56, 12, 130, 105, 0, 35, 108, 0).Open() },
        };
        public static readonly Pose
            // Walking: the near leg ahead, then the far one, and in between
            Step1 = new Pose(S, 14, 10, 2, .72f, 134, -30, 60, -40, 58, 96, 0, 124, 140, 30), Step2 = new Pose(S, 10, 10, 3, .7f, 126, -40, 66, -36, 96, 118, 10, 76, 98, 0),
            Step3 = new Pose(S, 14, 10, 2, .72f, 120, -44, 74, -30, 128, 142, 34, 54, 94, 0), Step4 = new Pose(S, 10, 10, 3, .7f, 126, -40, 66, -36, 78, 100, 0, 90, 124, 14),
            Guard = new Pose(G, 4, 20, 14, .3f, 62, -70, 40, -92, 124, 110, 4, 40, 108, 0), GuardHit = new Pose(G, -8, 20, 18, .2f, 70, -84, 50, -104, 116, 104, 2, 48, 112, 0),
            Dash = new Pose(G, 46, 8, 22, .5f, 172, 196, 160, 184, 140, 172, 70, 28, 118, 20),
            HopBack = new Pose(G, -22, 12, 18, .6f, 60, -20, 30, -30, 58, 84, -20, 96, 128, 30).Open(),
            KickWind = new Pose(G, 24, 14, 4, -.2f, 40, -60, 150, 60, 150, 196, 100, 62, 112, 0),
            Kick = new Pose(X, -34, -14, -4, .7f, 172, 196, 92, -40, -10, -16, -52, 84, 104, 0).Leg(1.5f, 1.18f).Front(),
            KickEnd = new Pose(G, -8, 6, 8, -.6f, 60, 120, 170, 130, 58, 84, 20, 108, 104, 4).Leg(1.15f).Open(false),
            JabWind = new Pose(G, 6, 6, 6, .9f, 160, -10, 70, -40, 118, 122, 8, 46, 100, 0),
            JabN = new Pose(X, 26, 14, 2, -.85f, -2, -4, 120, -50, 146, 136, 34, 34, 100, 0).Arm(1.55f, 1.16f),
            JabF = new Pose(X, 20, 10, 4, .95f, 140, -40, 4, -6, 138, 128, 24, 34, 104, 0).Far(1.4f, 1.16f),
            UpWind = new Pose(G, 44, 22, -4, .2f, 118, 92, 40, -20, 92, 158, 40, 12, 122, 0),
            Up = new Pose(X, -10, -20, -24, -.6f, -74, -86, 122, 96, 104, 128, 66, 24, 122, 50).Arm(1.7f, 1.1f),
            Jump = new Pose(S, 8, 6, -6, .6f, 150, 110, 30, -20, 96, 150, 50, 20, 118, 30).Open(false),
            Fall = new Pose(S, 12, 10, 6, .6f, 200, 230, -20, -50, 84, 130, 40, 40, 112, 30).Open(),
            AxeWind = new Pose(G, -14, -10, 22, .5f, 170, 210, 20, -30, -66, -84, -120, 100, 150, 60).Leg(1.2f, 1.05f).Front(),
            Axe = new Pose(X, 22, 20, 20, .4f, 206, 226, 186, 214, 52, 62, 40, 128, 196, 96).Leg(1.55f, 1.15f).Front().Open(),
            Land = new Pose(S, 40, 20, -10, .5f, 196, 214, 60, 84, 96, 168, 50, 8, 120, 0).Open(false),
            Charge = new Pose(G, 6, 14, 10, 1f, 170, 14, 36, -24, 138, 112, 4, 34, 100, 0),
            BigPunch = new Pose(X, 40, 14, -8, -1f, 2, 0, 196, 216, 152, 150, 40, 18, 96, 0).Arm(2.6f, 1.24f),
            Proud = new Pose(S, 0, -4, -4, .8f, 104, 86, 78, 66, 104, 98, 0, 74, 92, 0),
            Won = new Pose(X, -8, -8, -4, .5f, -118, -76, 118, 62, 108, 100, 0, 70, 92, 0).Arm(1.15f),
            // Over once in the air, all rolled up
            Tuck = new Pose(G, 34, 40, 62, .5f, 44, 120, 30, 110, 4, 142, 60, -14, 128, 50),
            // What a blow does to them
            Head = new Pose(H, -26, -18, -34, .4f, 60, 26, -6, -34, 118, 106, 0, 58, 84, -18).Open(), Gut = new Pose(H, 40, 34, 30, .3f, 40, 60, 20, 40, 104, 128, 20, 30, 96, -10),
            Air = new Pose(H, -74, -22, -100, .3f, 30, 60, -20, 10, 44, 78, 40, 10, 58, 20).Open(), Fly = new Pose(H, 52, 26, 40, .3f, -6, 10, -20, -6, 16, 40, 10, -6, 14, -20).Open(),
            Down = new Pose(H, -86, -4, -84, .3f, 150, 178, 60, 20, -24, 60, 10, 6, 24, -40).Open(),
            Dizzy1 = new Pose(H, 16, 16, 26, .4f, 100, 84, 84, 70, 120, 104, 0, 56, 100, 0).Open(), Dizzy2 = new Pose(H, -8, 4, -20, .4f, 96, 100, 80, 88, 112, 104, 0, 62, 96, 0).Open();
    }

    /// <summary>How a fighter is built: how large, the lengths of their bones, the width of their shoulders, and how much muscle.</summary>
    public sealed class Build
    {
        public float K, Torso, Thigh, Shin, Upper, Fore, Wide, Much;
        public bool Big;
        public static readonly Build[] Of =
        {
            new Build { K = 1f, Torso = 122, Thigh = 96, Shin = 98, Upper = 62, Fore = 60, Wide = 33, Much = 1f },
            new Build { K = 1.12f, Torso = 140, Thigh = 90, Shin = 90, Upper = 76, Fore = 76, Wide = 60, Much = 1.95f, Big = true },
        };
    }

    /// <summary>Where all the joints are, for a pose and a build. The hip is at 0, 0; Low is the lowest there is.</summary>
    public struct Bones
    {
        public Vector2 Mid, Chest, F1, F2, U2, SN, SF, HN, HF, EN, WN, EF, WF, KN, NN, KF, NF, Head;
        public float Low;

        public static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));

        public static Bones Of(Pose p, Build c)
        {
            var v = p.V; float k = c.K, t = v[Pose.T], b = v[Pose.B];
            var j = new Bones { F1 = Dir(t), F2 = Dir(t + b), U2 = Dir(-90f + t + b) };
            j.Mid = Dir(-90f + t) * (c.Torso * 0.5f * k);
            j.Chest = j.Mid + j.U2 * (c.Torso * 0.5f * k);
            Vector2 neck = j.Chest - j.U2 * (17f * k);
            j.SN = neck - j.F2 * (c.Wide * k * v[Pose.Tw]); j.SF = neck + j.F2 * (0.9f * c.Wide * k * v[Pose.Tw]);
            j.HN = j.F1 * (-11f * k); j.HF = j.F1 * (11f * k);
            j.EN = j.SN + Dir(v[Pose.ArmN]) * (c.Upper * k * v[Pose.LongN]); j.WN = j.EN + Dir(v[Pose.ArmN + 1]) * (c.Fore * k * v[Pose.LongN]);
            j.EF = j.SF + Dir(v[Pose.ArmF]) * (c.Upper * k * v[Pose.LongF]); j.WF = j.EF + Dir(v[Pose.ArmF + 1]) * (c.Fore * k * v[Pose.LongF]);
            j.KN = j.HN + Dir(v[Pose.LegN]) * (c.Thigh * k * v[Pose.LongLegN]); j.NN = j.KN + Dir(v[Pose.LegN + 1]) * (c.Shin * k * v[Pose.LongLegN]);
            j.KF = j.HF + Dir(v[Pose.LegF]) * (c.Thigh * k * v[Pose.LongLegF]); j.NF = j.KF + Dir(v[Pose.LegF + 1]) * (c.Shin * k * v[Pose.LongLegF]);
            j.Head = j.Chest + j.U2 * (10f * k) + j.F2 * (7f * k);
            float Toe(Vector2 n, float a) => Mathf.Max(n.y + 15f * k, n.y + Dir(a).y * 34f * k + 11f * k);
            j.Low = Mathf.Max(Mathf.Max(Toe(j.NN, v[Pose.LegN + 2]), Toe(j.NF, v[Pose.LegF + 2])), Mathf.Max(j.Chest.y + 30f * k, Mathf.Max(j.Head.y + 8f * k, 26f * k)));
            return j;
        }
    }
}
