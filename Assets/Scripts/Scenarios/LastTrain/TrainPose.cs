using Train.Sim;
using UnityEngine;

namespace Train
{
    /// <summary>The bones of the model: see skeleton() in Art/LastTrain/gunman.py. They have these names there too.</summary>
    public enum Bone { Hips, Spine, Chest, Neck, Head, ArmL, ForeL, HandL, ArmR, ForeR, HandR, LegL, ShinL, FootL, LegR, ShinR, FootR }

    /// <summary>
    /// A way to hold oneself, as if they stood at nought and looked along +z: x to the right, y up. Turns are over to the right, round
    /// to the right, and bent forwards, in degrees. Two of them mix into anything in between.
    /// </summary>
    public struct Figure
    {
        public Vector3 Hip, HipTurn, ChestTurn, HeadTurn;
        public Vector3 FootL, FootR, ToeL, ToeR, KneeL, KneeR;
        /// <summary>Where the gun is held, where it points, and which way its top is.</summary>
        public Vector3 Gun, Aim, Top;
        /// <summary>The left wrist, which way the hand goes from there, and its thumb.</summary>
        public Vector3 Left, LeftWay, Thumb;
        public Vector3 ElbowL, ElbowR;

        public static Figure Mix(in Figure a, in Figure b, float t)
        {
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            Vector3 L(Vector3 p, Vector3 q) => Vector3.Lerp(p, q, t);
            return new Figure
            {
                Hip = L(a.Hip, b.Hip), HipTurn = L(a.HipTurn, b.HipTurn), ChestTurn = L(a.ChestTurn, b.ChestTurn), HeadTurn = L(a.HeadTurn, b.HeadTurn),
                FootL = L(a.FootL, b.FootL), FootR = L(a.FootR, b.FootR), ToeL = L(a.ToeL, b.ToeL), ToeR = L(a.ToeR, b.ToeR), KneeL = L(a.KneeL, b.KneeL), KneeR = L(a.KneeR, b.KneeR),
                Gun = L(a.Gun, b.Gun), Aim = L(a.Aim, b.Aim), Top = L(a.Top, b.Top), Left = L(a.Left, b.Left), LeftWay = L(a.LeftWay, b.LeftWay), Thumb = L(a.Thumb, b.Thumb),
                ElbowL = L(a.ElbowL, b.ElbowL), ElbowR = L(a.ElbowR, b.ElbowR),
            };
        }
    }

    /// <summary>Where every bone of a gunman is, and their gun and hat, worked out from the state alone. Only sums in here, no scene objects.</summary>
    public sealed class TrainPose
    {
        public const int Bones = 17;
        const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, ArmL = 5, ArmR = 8, LegL = 11, LegR = 14;

        public readonly Vector3[] From = new Vector3[Bones], To = new Vector3[Bones], Pole = new Vector3[Bones];
        public Vector3 GunAt, GunAim, GunTop;
        /// <summary>How far the cylinder has turned, in degrees, and how far the hammer is back, 0 to 1. Whether the new bullet is in the left hand.</summary>
        public float Cylinder, Hammer;
        public bool Loading;
        /// <summary>Under them on the roof, and the way they look.</summary>
        public Stand Stand;
        public Vector3 HatAt => To[Neck] + (To[Head] - From[Head]).normalized * 0.0989f;
        public Quaternion HatTurn => Quaternion.LookRotation(Pole[Head], (To[Head] - From[Head]).normalized);
        public Vector3 Muzzle => GunAt + GunAim * 0.262f + GunTop * 0.071f;
        public Vector3 Fingers => From[(int)Bone.HandL] + (To[(int)Bone.HandL] - From[(int)Bone.HandL]).normalized * 0.10f;

        // Lengths, as in gunman.py.
        const float Arm = 0.2859f, Fore = 0.2506f, Thigh = 0.4454f, Shin = 0.4069f, Shoulder = 0.18f, Hip = 0.092f, Ankle = 0.089f;
        const float Grip = 0.078f, Sink = 0.022f; // where the handle runs through a fist

        /// <summary>Three directions and a place.</summary>
        struct Frame
        {
            public Vector3 O, X, Y, Z;
            public Frame(Vector3 at, Vector3 turn)
            {
                O = at;
                X = Over(Round(Vector3.right, turn.y), turn.x);
                Y = Over(Round(Bow(Vector3.up, turn.z), turn.y), turn.x);
                Z = Over(Round(Bow(Vector3.forward, turn.z), turn.y), turn.x);
            }
            public Vector3 At(float x, float y, float z) => O + X * x + Y * y + Z * z;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 Over(Vector3 v, float a) { float c = Mathf.Cos(a * Mathf.Deg2Rad), s = Mathf.Sin(a * Mathf.Deg2Rad); return new Vector3(v.x * c + v.y * s, v.y * c - v.x * s, v.z); }
        static Vector3 Round(Vector3 v, float a) { float c = Mathf.Cos(a * Mathf.Deg2Rad), s = Mathf.Sin(a * Mathf.Deg2Rad); return new Vector3(v.x * c + v.z * s, v.y, v.z * c - v.x * s); }
        static Vector3 Bow(Vector3 v, float a) { float c = Mathf.Cos(a * Mathf.Deg2Rad), s = Mathf.Sin(a * Mathf.Deg2Rad); return new Vector3(v.x, v.y * c - v.z * s, v.z * c + v.y * s); }
        static float Smooth(float t) => TrainLine.Smooth(t);
        static float Part(float a, float b, float t) => TrainLine.Part(a, b, t);
        /// <summary>From 0 to 1 between a and b, and back again between c and d.</summary>
        static float Hold(float t, float a, float b, float c, float d) => Smooth(Part(a, b, t)) * (1f - Smooth(Part(c, d, t)));
        /// <summary>The part of v that is square to n, as a direction.</summary>
        public static Vector3 Square(Vector3 v, Vector3 n)
        {
            v -= n * Vector3.Dot(v, n);
            if (v.sqrMagnitude > 1e-8f) return v.normalized;
            var other = Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.forward;
            return (other - n * Vector3.Dot(other, n)).normalized;
        }
        /// <summary>A foot flat on the roof, turned so many degrees out.</summary>
        static Vector3 Flat(float turn) => Round(new Vector3(0f, -0.357f, 0.934f), turn);

        // ---------------------------------------------------------------- the figures

        /// <summary>Waiting, gun low. hurt: how many hearts are gone.</summary>
        static Figure Ready(float time, int hurt)
        {
            float breath = Mathf.Sin(time * 2f), sway = Mathf.Sin(time * 3.7f) * 0.6f + Mathf.Sin(time * 5.9f + 1f) * 0.4f;
            var f = new Figure
            {
                Hip = V(0.012f * sway, 0.885f + 0.005f * breath, -0.02f), HipTurn = V(-1.2f * sway, -16f, 4f), ChestTurn = V(0.8f * sway, -24f, 9f - breath), HeadTurn = V(0f, 0f, 3f),
                FootL = V(-0.17f, Ankle, 0.20f), FootR = V(0.18f, Ankle, -0.19f), ToeL = Flat(-6f), ToeR = Flat(38f), KneeL = V(-0.25f, 0f, 1f), KneeR = V(0.55f, 0f, 1f),
                Gun = V(0.27f, 1.02f + 0.006f * breath, 0.27f), Aim = V(-0.10f, -0.16f, 1f), Top = V(-0.12f, 1f, 0.1f),
                Left = V(-0.34f, 0.97f + 0.008f * breath, 0.13f), LeftWay = V(-0.05f, -0.8f, 0.5f), Thumb = V(0.4f, 0.4f, 0.8f), ElbowL = V(-1f, -0.35f, -0.6f), ElbowR = V(0.8f, -0.5f, -0.7f),
            };
            if (hurt == 1) { f.Hip.y -= 0.02f; f.ChestTurn.z += 5f; f.ChestTurn.x += 3f; }
            if (hurt >= 2)
            {
                // Bent over the side they hold.
                f.Hip.y -= 0.075f; f.HipTurn.z += 6f; f.ChestTurn += V(-9f, 6f, 17f + 2f * breath); f.HeadTurn += V(-5f, 0f, -4f);
                f.Left = V(-0.06f, 1.02f, 0.21f); f.LeftWay = V(0.9f, 0.05f, -0.15f); f.Thumb = V(0f, 1f, 0.2f); f.ElbowL = V(-1f, -0.4f, 0f);
                f.Gun += V(0.02f, -0.12f, -0.03f); f.Aim.y -= 0.18f;
            }
            return f;
        }

        /// <summary>Side on, arm out. at: which way the target is.</summary>
        static Figure Aiming(Vector3 at, float kick)
        {
            float low = Mathf.Max(0f, -at.y);
            return new Figure
            {
                Hip = V(0f, 0.885f, 0.02f - 0.03f * kick), HipTurn = V(0f, -40f, 1f), ChestTurn = V(0f, -58f + 9f * kick, 2f + 24f * low - 5f * kick), HeadTurn = V(-4f, 0f, 3f + 12f * low - 5f * kick),
                FootL = V(-0.17f, Ankle, -0.24f), FootR = V(0.09f, Ankle, 0.27f), ToeL = Flat(-62f), ToeR = Flat(-4f), KneeL = V(-0.7f, 0f, 0.8f), KneeR = V(0.1f, 0f, 1f),
                Gun = V(0.05f + at.x * 0.3f, 1.39f + at.y * 0.45f + 0.13f * kick, 0.67f - 0.13f * kick), Aim = (at + V(0f, 0.62f * kick, 0f)).normalized, Top = V(0f, 1f, -0.62f * kick),
                Left = V(-0.37f, 0.99f, -0.12f), LeftWay = V(-0.35f, -0.85f, -0.1f), Thumb = V(0.3f, 0.1f, 1f), ElbowL = V(-0.8f, 0.1f, -0.8f), ElbowR = V(0.5f, -0.9f, 0f),
            };
        }

        /// <summary>Down on a knee, under any tunnel. push: the bullet goes in.</summary>
        static Figure Low(float push) => new Figure
        {
            Hip = V(0.01f, 0.385f, -0.13f), HipTurn = V(0f, -12f, 20f), ChestTurn = V(0f, -14f, 52f), HeadTurn = V(0f, 0f, 12f),
            FootL = V(-0.19f, Ankle, 0.22f), FootR = V(0.16f, 0.13f, -0.42f), ToeL = Flat(-6f), ToeR = V(0.05f, -0.95f, 0.30f), KneeL = V(-0.45f, 0.2f, 1f), KneeR = V(0.35f, -0.9f, 0.9f),
            Gun = V(0.10f, 0.60f, 0.40f), Aim = V(-0.35f, 0.72f, 0.62f), Top = V(-0.35f, 0.6f, -0.75f),
            Left = Vector3.Lerp(V(-0.22f, 0.42f, 0.10f), V(-0.055f, 0.685f, 0.30f), push), LeftWay = Vector3.Lerp(V(0.35f, -0.7f, -0.2f), V(0.88f, 0.08f, 0.45f), push), Thumb = Vector3.Lerp(V(0f, 0.3f, 1f), V(-0.1f, 1f, 0f), push), ElbowL = V(-1f, -0.2f, 0f), ElbowR = V(0.9f, -0.4f, -0.4f),
        };

        /// <summary>One leg out, along the planks, feet first.</summary>
        static readonly Figure Slide = new Figure
        {
            Hip = V(0.03f, 0.225f, -0.12f), HipTurn = V(0f, 24f, -36f), ChestTurn = V(4f, 16f, -34f), HeadTurn = V(0f, 0f, -4f),
            FootL = V(-0.24f, 0.115f, 0.16f), FootR = V(0.02f, 0.40f, 0.70f), ToeL = V(-0.55f, 0.1f, 0.75f), ToeR = V(0f, 0.86f, 0.45f), KneeL = V(-1f, 0.55f, 0.35f), KneeR = V(0.1f, 1f, 0f),
            Gun = V(0.40f, 0.66f, -0.18f), Aim = V(0.30f, 0.75f, 0.35f), Top = V(-0.4f, 0.6f, -0.7f), Left = V(-0.36f, 0.075f, -0.42f), LeftWay = V(-0.55f, -0.25f, -0.55f), Thumb = V(0.5f, 0.1f, -0.8f), ElbowL = V(-0.6f, 0.7f, -0.7f), ElbowR = V(0.8f, -0.4f, -0.7f),
        };

        /// <summary>In the air backwards, folded over somebody's boot.</summary>
        static readonly Figure Flung = new Figure
        {
            Hip = V(0f, 0.68f, -0.16f), HipTurn = V(5f, 6f, -26f), ChestTurn = V(-6f, -10f, 40f), HeadTurn = V(0f, 0f, 30f),
            FootL = V(-0.17f, 0.42f, 0.44f), FootR = V(0.16f, 0.55f, 0.50f), ToeL = V(-0.2f, 0.6f, 0.75f), ToeR = V(0.2f, 0.75f, 0.6f), KneeL = V(-0.3f, 1f, 0.2f), KneeR = V(0.3f, 1f, 0.2f),
            Gun = V(0.36f, 0.95f, 0.50f), Aim = V(0.45f, 0.35f, 0.8f), Top = V(-0.3f, 0.9f, -0.3f), Left = V(-0.32f, 1.02f, 0.44f), LeftWay = V(-0.3f, 0.2f, 0.9f), Thumb = V(0.4f, 0.9f, 0f), ElbowL = V(-1f, -0.4f, 0f), ElbowR = V(1f, -0.4f, 0f),
        };

        /// <summary>Sitting where they came down.</summary>
        static readonly Figure Seat = new Figure
        {
            Hip = V(0f, 0.135f, -0.10f), HipTurn = V(0f, 0f, -38f), ChestTurn = V(0f, 6f, -30f), HeadTurn = V(0f, 0f, -2f),
            FootL = V(-0.21f, 0.10f, 0.56f), FootR = V(0.20f, 0.10f, 0.46f), ToeL = V(-0.35f, 0.45f, 0.75f), ToeR = V(0.3f, 0.3f, 0.85f), KneeL = V(-0.3f, 1f, 0f), KneeR = V(0.3f, 1f, 0f),
            Gun = V(0.42f, 0.16f, -0.18f), Aim = V(0.45f, 0.1f, 0.85f), Top = V(-0.2f, 1f, 0f), Left = V(-0.36f, 0.075f, -0.40f), LeftWay = V(-0.5f, -0.25f, -0.6f), Thumb = V(0.6f, 0.1f, -0.7f), ElbowL = V(-0.7f, 0.5f, -0.8f), ElbowR = V(0.9f, 0.3f, -0.6f),
        };

        /// <summary>The bullet goes home: everything off one shoulder.</summary>
        static readonly Figure Jerked = new Figure
        {
            Hip = V(-0.02f, 0.84f, -0.13f), HipTurn = V(-6f, 14f, -8f), ChestTurn = V(-15f, 40f, -20f), HeadTurn = V(-14f, 16f, 6f),
            FootL = V(-0.17f, Ankle, 0.18f), FootR = V(0.20f, Ankle + 0.05f, -0.22f), ToeL = Flat(-6f), ToeR = Flat(38f), KneeL = V(-0.25f, 0f, 1f), KneeR = V(0.5f, 0f, 1f),
            Gun = V(0.52f, 1.08f, -0.05f), Aim = V(0.65f, 0.15f, 0.6f), Top = V(-0.2f, 1f, 0f), Left = V(-0.44f, 1.28f, 0.30f), LeftWay = V(-0.4f, 0.5f, 0.6f), Thumb = V(0.4f, 0.8f, 0f), ElbowL = V(-0.8f, -0.6f, -0.3f), ElbowR = V(0.9f, -0.3f, -0.6f),
        };

        /// <summary>On one knee, a hand on where it hurts.</summary>
        static readonly Figure Knelt = new Figure
        {
            Hip = V(0f, 0.41f, -0.16f), HipTurn = V(0f, 6f, 12f), ChestTurn = V(8f, 12f, 34f), HeadTurn = V(6f, 0f, 24f),
            FootL = V(-0.18f, Ankle, 0.20f), FootR = V(0.16f, 0.13f, -0.46f), ToeL = Flat(-6f), ToeR = V(0.05f, -0.95f, 0.3f), KneeL = V(-0.35f, 0.2f, 1f), KneeR = V(0.3f, -0.9f, 0.9f),
            Gun = V(0.33f, 0.32f, 0.12f), Aim = V(0.05f, -0.35f, 0.9f), Top = V(0f, 1f, 0.3f), Left = V(0.02f, 0.80f, 0.33f), LeftWay = V(0.75f, 0.45f, -0.4f), Thumb = V(-0.3f, 0.9f, 0.2f), ElbowL = V(-1f, -0.4f, 0.2f), ElbowR = V(0.9f, 0f, -0.6f),
        };

        /// <summary>Flat on their back, or on their face if it came from behind.</summary>
        static readonly Figure Floored = new Figure
        {
            Hip = V(0f, 0.13f, -0.08f), HipTurn = V(0f, 4f, -84f), ChestTurn = V(3f, -4f, -82f), HeadTurn = V(0f, 12f, -66f),
            FootL = V(-0.20f, 0.10f, 0.74f), FootR = V(0.17f, 0.10f, 0.68f), ToeL = V(-0.4f, 0.85f, 0.2f), ToeR = V(0.45f, 0.85f, 0.2f), KneeL = V(-0.4f, 1f, 0f), KneeR = V(0.4f, 1f, 0f),
            Gun = V(0.58f, 0.09f, -0.42f), Aim = V(0.85f, 0.1f, 0.2f), Top = V(-0.1f, 0.3f, 1f), Left = V(-0.54f, 0.08f, -0.62f), LeftWay = V(-0.8f, 0f, -0.4f), Thumb = V(0f, 1f, 0.1f), ElbowL = V(-0.4f, 0.2f, 1f), ElbowR = V(0.4f, 0.2f, 1f),
        };
        static readonly Figure Faced = new Figure
        {
            Hip = V(0f, 0.15f, 0.02f), HipTurn = V(0f, 0f, 84f), ChestTurn = V(-3f, 0f, 80f), HeadTurn = V(0f, 30f, 62f),
            FootL = V(-0.16f, 0.12f, -0.78f), FootR = V(0.18f, 0.12f, -0.72f), ToeL = V(-0.3f, -0.4f, -0.85f), ToeR = V(0.4f, -0.3f, -0.85f), KneeL = V(-0.2f, -1f, 0f), KneeR = V(0.2f, -1f, 0f),
            Gun = V(0.48f, 0.09f, 0.70f), Aim = V(0.35f, 0f, 0.95f), Top = V(-0.7f, 0.7f, 0f), Left = V(-0.42f, 0.075f, 0.72f), LeftWay = V(-0.2f, -0.02f, 0.95f), Thumb = V(1f, 0f, 0f), ElbowL = V(-1f, 0.1f, 0f), ElbowR = V(1f, 0.1f, 0f),
        };

        /// <summary>Where a leg is, so many metres into a run.</summary>
        static Figure Running(float run, float time)
        {
            float p = run / 1.55f * Mathf.PI * 2f, bob = Mathf.Abs(Mathf.Sin(p)), swing = Mathf.Cos(p);
            Vector3 Foot(float side, float at) { float c = Mathf.Cos(at), s = Mathf.Sin(at); return V(side * 0.09f, Ankle + 0.02f + Mathf.Max(0f, s) * 0.34f + 0.05f * Mathf.Max(0f, -c), 0.44f * c - 0.04f); }
            Vector3 Toe(float at) => Bow(Flat(0f), 48f * Mathf.Max(0f, Mathf.Sin(at)) - 14f * Mathf.Max(0f, Mathf.Cos(at)));
            return new Figure
            {
                Hip = V(0f, 0.845f + 0.05f * bob, 0f), HipTurn = V(0f, 10f * swing, 14f), ChestTurn = V(0f, -14f * swing, 24f), HeadTurn = V(0f, 0f, 6f),
                FootL = Foot(-1f, p + Mathf.PI), FootR = Foot(1f, p), ToeL = Toe(p + Mathf.PI), ToeR = Toe(p), KneeL = V(-0.1f, 0.1f, 1f), KneeR = V(0.1f, 0.1f, 1f),
                Gun = V(0.30f, 1.06f + 0.05f * bob, 0.16f - 0.26f * swing), Aim = V(-0.1f, 0.45f, 0.85f), Top = V(0f, 0.9f, -0.4f),
                Left = V(-0.29f, 1.03f + 0.05f * bob, 0.14f + 0.26f * swing), LeftWay = V(0.2f, 0.4f, 0.85f), Thumb = V(0.3f, 0.9f, -0.3f), ElbowL = V(-0.6f, -0.4f, -1f), ElbowR = V(0.6f, -0.4f, -1f),
            };
        }

        static Figure Leap(float k)
        {
            var f = Slide;
            f.Hip = V(0f, 0.90f, 0f); f.HipTurn = V(0f, 8f, 12f); f.ChestTurn = V(0f, -8f, 26f); f.HeadTurn = V(0f, 0f, 14f);
            f.FootL = V(-0.10f, 0.52f, -0.52f); f.FootR = V(0.11f, 0.42f, 0.56f); f.ToeL = V(0f, -0.8f, -0.4f); f.ToeR = V(0f, 0.1f, 1f); f.KneeL = V(-0.1f, -0.2f, 1f); f.KneeR = V(0.1f, 0.8f, 0.6f);
            f.Gun = V(0.45f, 1.42f + 0.1f * k, 0.12f); f.Aim = V(0.4f, 0.8f, 0.3f); f.Top = V(-0.5f, 0.4f, -0.7f); f.Left = V(-0.46f, 1.40f + 0.1f * k, 0.24f); f.LeftWay = V(-0.7f, 0.5f, 0.4f); f.Thumb = V(0.4f, 0.8f, 0f);
            return f;
        }

        /// <summary>To the side with both feet. way: which side.</summary>
        static Figure Hop(float way, float k)
        {
            float wide = Mathf.Sin(k * Mathf.PI);
            var f = Ready(0f, 0);
            f.Hip = V(0f, 0.80f - 0.05f * wide, 0f); f.HipTurn = V(way * 13f * wide, -12f, 8f); f.ChestTurn = V(-way * 15f * wide, -20f, 17f); f.HeadTurn = V(way * 6f * wide, 0f, 4f);
            f.FootL += V(-(0.04f + (way < 0f ? 0.24f : 0f)) * wide, (way < 0f ? 0.02f : 0.12f) * wide, 0f); f.FootR += V((0.04f + (way > 0f ? 0.24f : 0f)) * wide, (way > 0f ? 0.02f : 0.12f) * wide, 0f);
            f.Gun += V(0.13f * wide, 0.10f * wide, 0f); f.Left += V(-0.20f * wide, 0.22f * wide, 0f); f.LeftWay = V(-0.7f, -0.2f * (1f - wide), 0.5f);
            return f;
        }

        /// <summary>Nothing under them any more.</summary>
        static Figure Flailing(float t)
        {
            var f = Flung;
            float a = t * 13f;
            f.Hip = V(0f, 0.88f, 0f); f.HipTurn = V(0f, 0f, 0f); f.ChestTurn = V(0f, 0f, -8f); f.HeadTurn = V(0f, 0f, -14f);
            f.FootL = V(-0.24f, 0.24f + 0.12f * Mathf.Sin(a), 0.25f * Mathf.Cos(a)); f.FootR = V(0.24f, 0.24f - 0.12f * Mathf.Sin(a), -0.25f * Mathf.Cos(a)); f.KneeL = V(-0.4f, 0f, 1f); f.KneeR = V(0.4f, 0f, 1f);
            f.Gun = V(0.48f, 1.45f + 0.17f * Mathf.Sin(a * 1.1f), 0.2f * Mathf.Cos(a)); f.Left = V(-0.48f, 1.45f - 0.17f * Mathf.Sin(a), 0.2f * Mathf.Sin(a)); f.LeftWay = V(-0.9f, 0.4f, 0f); f.Aim = V(0.8f, 0.5f, 0.2f); f.Top = V(-0.5f, 0.8f, 0f);
            return f;
        }

        /// <summary>Blows the smoke off the gun, and then a hand to the hat. t: seconds since it was won.</summary>
        static Figure Proud(float t, float time)
        {
            var f = Ready(time, 0);
            f.Hip = V(0.04f, 0.915f, 0f); f.HipTurn = V(-4f, -8f, 0f); f.ChestTurn = V(3f, -6f, 0f); f.FootL = V(-0.19f, Ankle, 0.04f); f.FootR = V(0.17f, Ankle, -0.02f); f.ToeL = Flat(-22f); f.ToeR = Flat(16f);
            var blow = f;
            blow.Gun = V(0.06f, 1.40f, 0.29f); blow.Aim = V(-0.12f, 1f, -0.22f); blow.Top = V(0f, 0.2f, -1f); blow.ElbowR = V(1f, -0.6f, -0.1f); blow.HeadTurn = V(0f, 6f, 13f + 3f * Mathf.Sin(t * 5f));
            var tip = f;
            tip.Left = V(-0.115f, 1.63f, 0.15f); tip.LeftWay = V(0.42f, 0.55f, 0.35f); tip.Thumb = V(0.75f, -0.5f, 0f); tip.ElbowL = V(-1f, -0.2f, 0.2f); tip.HeadTurn = V(0f, 0f, 14f); tip.Gun = V(0.30f, 0.93f, 0.10f); tip.Aim = V(0f, -0.9f, 0.4f); tip.Top = V(0f, 0.4f, 0.9f);
            return Figure.Mix(Figure.Mix(f, blow, Smooth(Part(0f, 0.4f, t))), tip, Smooth(Part(1.7f, 2.2f, t)));
        }

        /// <summary>Hands up: time ran out on them.</summary>
        static Figure Beaten(float time)
        {
            var f = Knelt;
            float shake = 0.012f * Mathf.Sin(time * 23f);
            f.ChestTurn = V(0f, 0f, 6f); f.HeadTurn = V(0f, 0f, 16f); f.Gun = V(0.40f, 0.20f, 0.42f); f.Aim = V(0.3f, -0.4f, 0.8f); f.Left = V(-0.36f, 1.20f + shake, 0.16f); f.LeftWay = V(-0.1f, 1f, 0f); f.Thumb = V(1f, 0f, 0f);
            return f;
        }

        // ---------------------------------------------------------------- a move, from start to end

        /// <summary>t may go on past the end of a move: then they stand there.</summary>
        Figure Moved(TrainState s, int who, int k, float t, Vector3 aim)
        {
            var b = s.Beats[k];
            var hurt = b.Hurt(who);
            int gone = Rules.Hearts - (t < (hurt == Hurt.None ? 0f : Beat.When(hurt)) ? b.Before : b.After).Hearts(who);
            float time = s.Time + who * 1.7f, low = b.Tunnel ? 1.36f : 0f; // until then nobody gets up
            var stand = Ready(time, gone);
            var f = stand;
            switch (b.Move(who))
            {
                case Move.Shoot:
                {
                    float kick = b.Fired(who) ? Hold(t, Rules.ShotAt, Rules.ShotAt + 0.04f, Rules.ShotAt + 0.07f, Rules.ShotAt + 0.42f) : 0f, up = Hold(t, 0.02f, 0.30f, 1.05f, 1.42f);
                    var a = Aiming(aim, kick);
                    if (!b.Fired(who)) { float look = Hold(t, Rules.ShotAt + 0.12f, Rules.ShotAt + 0.35f, 1.1f, 1.4f); a.HeadTurn.z += 16f * look; a.Gun += V(0.02f, -0.12f, -0.20f) * look; a.Aim += V(-0.5f, 0.25f, 0f) * look; }
                    f = Figure.Mix(stand, a, up);
                    break;
                }
                case Move.Duck:
                {
                    float push = Hold(t, 0.42f, 0.66f, 0.92f, 1.10f);
                    f = Figure.Mix(stand, Low(push), Hold(t, 0.0f, Rules.DownAt, Mathf.Max(1.10f, low), Mathf.Max(1.44f, low + 0.4f)));
                    Loading = t > 0.40f && t < Rules.LoadAt - 0.03f && hurt == Hurt.None;
                    break;
                }
                case Move.Kick:
                {
                    float slide = Hold(t, 0.24f, 0.50f, Mathf.Max(0.92f, low), Mathf.Max(1.38f, low + 0.4f));
                    f = Figure.Mix(Figure.Mix(stand, Running(Stand.Run, time), Hold(t, 0f, 0.14f, 0.30f, 0.5f)), Slide, slide);
                    break;
                }
                case Move.Switch:
                {
                    float way = b.Before.Side(who) > 0 ? -1f : 1f, along = Part(0.04f, Rules.ThereAt + 0.06f, t);
                    f = Figure.Mix(stand, Hop(way, along), Hold(t, 0f, 0.10f, Rules.ThereAt, Rules.ThereAt + 0.3f));
                    break;
                }
                default: // no idea what to do
                    f.HeadTurn.y += 24f * Mathf.Sin(Part(0.1f, 1.2f, t) * Mathf.PI * 2f);
                    f.ChestTurn.z -= 6f * Hold(t, 0.1f, 0.4f, 0.9f, 1.3f);
                    break;
            }

            float since = t - Beat.When(hurt == Hurt.None ? Hurt.Kicked : hurt);
            float upAt = Mathf.Max(0.95f, low), upBy = Mathf.Max(1.46f, low + 0.42f);
            if (hurt == Hurt.Kicked || b.Clash && since >= 0f)
            {
                f = Figure.Mix(f, Flung, Smooth(Part(0f, 0.08f, since)));
                f = Figure.Mix(f, b.Tunnel ? Floored : Seat, Smooth(Part(0.26f, 0.44f, since)));
                f = Figure.Mix(f, stand, Smooth(Part(Mathf.Max(1.10f, low), Mathf.Max(1.52f, low + 0.42f), t)));
            }
            else if (hurt == Hurt.Shot)
            {
                f = Figure.Mix(f, Jerked, Smooth(Part(0f, 0.06f, since)));
                f = Figure.Mix(f, Knelt, Smooth(Part(0.16f, 0.42f, since)));
                f = Figure.Mix(f, stand, Smooth(Part(upAt, upBy, t)));
            }
            if (hurt == Hurt.Struck)
            {
                // The one who looks back gets it from behind.
                f = Figure.Mix(f, who == 0 ? Floored : Faced, Smooth(Part(0f, 0.17f, t - Rules.TunnelAt)));
                f = Figure.Mix(f, stand, Smooth(Part(1.36f, 1.80f, t)));
            }
            return f;
        }

        Figure Now(TrainState s, int who, float won, Vector3 aim)
        {
            float time = s.Time + who * 1.7f;
            Loading = false;
            if (s.Stage == Stage.Shift)
            {
                var f = Figure.Mix(Ready(time, Rules.Hearts - s.Board.Hearts(who)), Running(Stand.Run, time), Stand.Running);
                f = Figure.Mix(f, Leap(Stand.Leaping), Stand.Leaping);
                return s.Since < 0.35f && s.BeatCount > 0 ? Figure.Mix(Moved(s, who, s.BeatCount - 1, Rules.Beat + Rules.Tail + s.Since, aim), f, Smooth(s.Since / 0.35f)) : f;
            }
            Figure g;
            if (!s.Showing) g = Ready(time, Rules.Hearts - s.Board.Hearts(who));
            else
            {
                int k = s.Beat(out float t);
                g = t < 0f ? Ready(time, Rules.Hearts - s.Beats[0].Before.Hearts(who)) : Moved(s, who, k, t, aim);
                if (k > 0 && t < 0.28f) { bool was = Loading; g = Figure.Mix(Moved(s, who, k - 1, t + Rules.Beat, aim), g, Smooth(t / 0.28f)); Loading = was; }
            }
            if (s.Outcome == who + 1) return won > 0f ? Figure.Mix(g, Proud(won, time), Smooth(won / 0.5f)) : g;
            if (s.Outcome == 0) return g;
            if (s.HeartsNow(who) > 0) return Figure.Mix(g, Beaten(time), Smooth(s.Over / 0.5f));
            return Figure.Mix(g, Flailing(s.Over), Smooth(Part(0.22f, 0.6f, s.Over)));
        }

        // ---------------------------------------------------------------- the whole of it

        /// <summary>won: seconds since the other one was gone, or less than 0. loose: how far the carriage they are leaving has fallen behind.</summary>
        public void Build(int who, TrainState s, Stand me, Stand rival, float won)
        {
            Stand = me;
            // Where they aim, as they see it: at the other's chest, wherever that is just now.
            var to = Round(rival.At + Vector3.up * 1.22f - (me.At + Vector3.up * 1.39f), -me.Face);
            var aim = to.z > 0.4f ? to.normalized : Vector3.forward;
            if (s.Showing)
            {
                var b = s.Beats[s.Beat(out float t)];
                var it = b.Move(1 - who);
                if (it == Move.Duck || it == Move.Switch || b.Met)
                {
                    // It's already on its way: they aim at where the other one was.
                    aim = Round(new Vector3(TrainLine.Across(1 - who, b.Before.Side(1 - who)), 1.32f, TrainLine.Along(s.Carriage, b.Before, 1 - who)) - (me.At + Vector3.up * 1.39f), -me.Face).normalized;
                }
            }
            var f = Now(s, who, won, aim);
            if (s.Outcome == 2 - who && s.HeartsNow(who) <= 0) Lose(ref me, s.Over, who);
            Stand = me;

            var hips = new Frame(f.Hip, f.HipTurn);
            var chest = new Frame(default, f.ChestTurn);
            var spine = new Frame(hips.At(0f, 0.0989f, 0f), Vector3.Lerp(f.HipTurn, f.ChestTurn, 0.5f));
            chest.O = spine.At(0f, 0.1879f, 0f);
            var neck = chest.At(0f, 0.2274f, -0.01f);
            var head = new Frame(neck, f.HeadTurn);
            Set(Hips, hips.O, spine.O, hips.Z);
            Set(Spine, spine.O, chest.O, spine.Z);
            Set(Chest, chest.O, neck, chest.Z);
            Set(Neck, neck, head.At(0f, 0.0989f, 0.02f), Vector3.Lerp(chest.Z, head.Z, 0.5f));
            Set(Head, To[Neck], To[Neck] + head.Y * 0.1978f, head.Z);

            // The right hand is where the gun is; if it's too far, the gun is where the hand is.
            Vector3 way = f.Aim.normalized, top = Square(f.Top, way);
            var wrist = f.Gun - way * Grip + Vector3.Cross(top, way) * Sink;
            var held = Limb(ArmR, chest.At(Shoulder, 0.176f, -0.005f), wrist, Arm, Fore, f.ElbowR);
            Set(ArmR + 2, held, held + way * 0.14f, top);
            GunAt = f.Gun + held - wrist; GunAim = way; GunTop = top;
            way = f.LeftWay.normalized;
            wrist = Limb(ArmL, chest.At(-Shoulder, 0.176f, -0.005f), f.Left, Arm, Fore, f.ElbowL);
            Set(ArmL + 2, wrist, wrist + way * 0.14f, f.Thumb);
            for (int side = -1; side <= 1; side += 2)
            {
                bool right = side > 0;
                int leg = right ? LegR : LegL;
                var ankle = Limb(leg, hips.At(side * Hip, -0.0297f, 0f), right ? f.FootR : f.FootL, Thigh, Shin, right ? f.KneeR : f.KneeL);
                var toe = (right ? f.ToeR : f.ToeL).normalized;
                Set(leg + 2, ankle, ankle + toe * 0.17f, Square(toe.y > 0.7f || toe.y < -0.9f ? Vector3.back * Mathf.Sign(toe.y) + Vector3.up * 0.2f : Vector3.up, toe));
            }

            // Turned to where they look, and put where they are.
            float over = 0f;
            if (s.Outcome == 2 - who && s.HeartsNow(who) <= 0) over = Tumble(s.Over) * -Edge(who, s);
            Vector3 mid = f.Hip;
            Vector3 Place(Vector3 v) => Over(Round(v - mid, me.Face), over) + Round(mid, me.Face) + me.At;
            Vector3 Turned(Vector3 v) => Over(Round(v, me.Face), over);
            for (int i = 0; i < Bones; i++) { From[i] = Place(From[i]); To[i] = Place(To[i]); Pole[i] = Turned(Pole[i]); }
            GunAt = Place(GunAt); GunAim = Turned(GunAim); GunTop = Turned(GunTop);

            Hammer = 0f; Cylinder = 0f;
            if (!s.Showing) return;
            var now = s.Beats[s.Beat(out float at)];
            if (now.Move(who) == Move.Shoot) { Hammer = Hold(at, 0.16f, 0.32f, Rules.ShotAt - 0.03f, Rules.ShotAt); Cylinder = 60f * Smooth(Part(0.16f, 0.32f, at)); }
            else if (now.Move(who) == Move.Duck && now.Hurt(who) == Hurt.None) { float k = Part(Rules.LoadAt, Rules.LoadAt + 0.5f, at); Cylinder = 1080f * (1f - (1f - k) * (1f - k)); }
        }

        // ---------------------------------------------------------------- off the train

        /// <summary>Which side of the roof they fall off: the one they are on.</summary>
        static float Edge(int who, TrainState s) => TrainLine.Across(who, s.Beats[Mathf.Max(0, s.BeatCount - 1)].After.Side(who)) < 0f ? -1f : 1f;
        static float Tumble(float over) { float t = Mathf.Max(0f, over - 0.45f); return 250f * t + 160f * t * t; }

        /// <summary>To the edge, over it, and left behind.</summary>
        void Lose(ref Stand me, float t, int who)
        {
            float side = me.At.x < 0f ? -1f : 1f, fall = Mathf.Max(0f, t - 0.45f);
            me.At.x = Mathf.Lerp(me.At.x, side * 1.05f, Smooth(t / 0.5f)) + side * 2.7f * fall;
            me.At.y += 1.5f * fall - 0.5f * TrainLine.Gravity * fall * fall;
            me.At.z -= 7f * fall * fall;
            float floor = TrainLine.Ground - 0.65f; // their hips are up here, their feet aren't
            if (me.At.y >= floor) return;
            me.At.y = floor + 0.10f * Mathf.Abs(Mathf.Sin(t * 14f)) * Mathf.Exp(-(t - 1.6f) * 2f);
            me.At.z -= 11f * Mathf.Max(0f, t - 1.6f);
        }

        void Set(int bone, Vector3 from, Vector3 to, Vector3 pole)
        {
            From[bone] = from; To[bone] = to;
            Pole[bone] = Square(pole, (to - from).normalized);
        }

        /// <summary>Two bones from a towards b, bent the way `to` says. Returns where the second ends: at b, unless that's too far.</summary>
        Vector3 Limb(int bone, Vector3 a, Vector3 b, float one, float two, Vector3 to)
        {
            var line = b - a;
            float far = Mathf.Max(line.magnitude, 0.001f), d = Mathf.Clamp(far, Mathf.Abs(one - two) + 0.06f, one + two - 0.004f);
            line /= far;
            b = a + line * d;
            float first = (one * one - two * two + d * d) / (2f * d);
            var hinge = Square(to, line);
            var mid = a + line * first + hinge * Mathf.Sqrt(Mathf.Max(0f, one * one - first * first));
            Set(bone, a, mid, hinge); Set(bone + 1, mid, b, hinge);
            return b;
        }
    }
}
