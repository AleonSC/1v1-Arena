using System.Collections.Generic;
using Cats.Sim;
using UnityEngine;

namespace Cats
{
    /// <summary>The owner on screen: walks, potters about, and is beside herself with joy about a dead mouse.</summary>
    public sealed class CatsOwner : CatsBones
    {
        enum B { Hips, Spine, Chest, Neck, Head, UpperArmL, ForearmL, HandL, UpperArmR, ForearmR, HandR, ThighL, CalfL, FootL, ThighR, CalfR, FootR }
        static readonly string[] names = System.Enum.GetNames(typeof(B));
        static readonly int[] parents = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };

        readonly Transform can, cup;
        readonly Vector3 nape;
        float gait, speed, high, yaw, spin, headYaw, headPitch, blend = 1f, since;
        Mood mood = Mood.Chore;
        int part;
        bool started;

        /// <summary>What her body does: blended from one to the next.</summary>
        struct Shape
        {
            /// <summary>How far she bends forward from the hips and from the chest, and how low she goes.</summary>
            public float Bow, Chest, Low;
            /// <summary>Where the hands are, from the shoulders, in arm lengths; y up, z ahead, x outwards. How far they swing along when walking.</summary>
            public Vector3 Left, Right;
            public float Swing;

            public static Shape Mix(Shape a, Shape b, float t) => new Shape { Bow = Mathf.Lerp(a.Bow, b.Bow, t), Chest = Mathf.Lerp(a.Chest, b.Chest, t), Low = Mathf.Lerp(a.Low, b.Low, t), Left = Vector3.Lerp(a.Left, b.Left, t), Right = Vector3.Lerp(a.Right, b.Right, t), Swing = Mathf.Lerp(a.Swing, b.Swing, t) };
        }
        Shape shape, before;

        /// <summary>Over her head, for what she says; and where her watering can pours, if it does.</summary>
        public Vector3 Above { get; private set; }
        public Vector3 Spout { get; private set; }
        public bool Pours { get; private set; }
        public bool Scatters { get; private set; }
        public Vector3 Hand { get; private set; }

        public CatsOwner(Transform parent) : this(CatsLook.Body("Owner", parent, out var bones), bones, parent) { }

        CatsOwner(Transform root, Dictionary<string, Transform> bones, Transform parent) : base(root, bones, names, parents)
        {
            can = CatsLook.Joint("Watering can", parent); CatsLook.Part("Prey", "Can", can);
            cup = CatsLook.Joint("Tea cup", parent); CatsLook.Part("Prey", "Cup", cup);
            shape = before = Still();
        }

        static Shape Still() => new Shape { Left = new Vector3(0.20f, -0.93f, 0.10f), Right = new Vector3(0.20f, -0.93f, 0.10f), Swing = 1f };

        /// <summary>How far she has got with it: each part has a shape of its own, and she goes from one to the next.</summary>
        static int Part(Owner o) => o.Mood != Mood.Admire || o.Since < 0.45f ? 0 : o.Last == Kind.Rat && o.Since < 1.0f ? 1 : 2;

        /// <summary>What she's doing with herself this very moment.</summary>
        static Shape What(Owner o, float t)
        {
            var s = Still();
            float w = Mathf.Sin(t * 1.7f);
            switch (o.Mood)
            {
                case Mood.Walk: case Mood.Called: return s;
                case Mood.Listen: // hands on her knees: well, what have you got?
                    s.Bow = 34f; s.Chest = 12f; s.Low = 0.10f; s.Left = s.Right = new Vector3(0.05f, -0.72f, 0.30f); s.Swing = 0f; return s;
                case Mood.Admire:
                    s.Swing = 0f;
                    if (Part(o) == 0) { s.Chest = -8f; s.Left = s.Right = new Vector3(0.52f, 0.30f, 0.30f); return s; } // oh!
                    if (Part(o) == 1) { s.Chest = -14f; s.Left = s.Right = new Vector3(-0.14f, 0.12f, 0.36f); return s; } // hands before her mouth
                    float clap = 0.5f + 0.5f * Mathf.Sin(t * 19f);
                    s.Bow = 14f; s.Chest = 8f; s.Left = s.Right = new Vector3(Mathf.Lerp(-0.20f, 0.10f, clap), -0.12f, 0.56f); return s;
            }
            switch (Garden.Chores[Mathf.Clamp(o.Chore, 0, Garden.Chores.Length - 1)].What)
            {
                case Garden.Chore.Water: s.Bow = 8f; s.Chest = 6f; s.Right = new Vector3(-0.02f + 0.10f * w, -0.34f, 0.66f); s.Left = new Vector3(-0.10f, -0.42f, 0.42f); s.Swing = 0f; break;
                case Garden.Chore.Wash: s.Chest = -6f; s.Left = new Vector3(0.10f + 0.05f * w, 0.62f, 0.52f); s.Right = new Vector3(0.12f - 0.05f * w, 0.60f + 0.04f * Mathf.Sin(t * 3f), 0.52f); s.Swing = 0f; break;
                case Garden.Chore.Weed: s.Bow = 62f; s.Chest = 20f; s.Low = 0.32f; s.Left = new Vector3(0.06f, -0.90f + 0.10f * Mathf.Max(0f, Mathf.Sin(t * 3.4f)), 0.22f); s.Right = new Vector3(0.02f, -0.92f + 0.16f * Mathf.Max(0f, Mathf.Sin(t * 3.4f + 2f)), 0.26f); s.Swing = 0f; break;
                case Garden.Chore.Feed: { float k = Mathf.Max(0f, Mathf.Sin(t * 2.6f)); s.Bow = 6f; s.Left = new Vector3(-0.10f, -0.36f, 0.38f); s.Right = Vector3.Lerp(new Vector3(-0.10f, -0.34f, 0.40f), new Vector3(0.42f, -0.10f, 0.78f), k); s.Swing = 0f; break; }
                default: { float k = Mathf.SmoothStep(0f, 1f, Mathf.Sin(t * 0.8f) * 2.5f - 1.2f); s.Left = new Vector3(0.06f, -0.52f, 0.30f); s.Right = Vector3.Lerp(new Vector3(0.0f, -0.36f, 0.44f), new Vector3(-0.17f, 0.10f, 0.31f), k); s.Chest = -3f * k; s.Swing = 0f; break; } // tea
            }
            return s;
        }

        public void Update(CatsState s, float dt)
        {
            var o = s.Owner;
            float t = s.Time;
            if (!started) { started = true; high = o.High; yaw = o.Yaw; mood = o.Mood; }
            if (o.Mood != mood || o.Since < since || Part(o) != part) { mood = o.Mood; part = Part(o); before = shape; blend = 0f; }
            since = o.Since;
            blend = Mathf.MoveTowards(blend, 1f, dt * 3.6f);
            var now = What(o, t);
            shape = Shape.Mix(before, now, Ease(blend));
            speed = Follow(speed, o.Going.magnitude, 9f, dt); high = Follow(high, o.High, 10f, dt);
            Swing(ref yaw, ref spin, yaw + Mathf.DeltaAngle(yaw, o.Yaw), 11f, 1f, dt);
            yaw = Mathf.Repeat(yaw, 360f);

            float k = Whole ? Rest[(int)B.Hips].y / 0.95f : 1f, walk = Mathf.Clamp01(speed / 0.7f), stride = Mathf.Lerp(0.95f, 1.45f, Mathf.InverseLerp(0.8f, 2.4f, speed)) * k;
            // Turning on the spot she steps from one foot to the other.
            float tread = Mathf.Clamp01(Mathf.Abs(spin) / 90f) * (1f - walk);
            gait = Mathf.Repeat(gait + (speed / stride + 1.3f * tread) * dt, 1f);
            float beat = gait * 2f * Mathf.PI, breath = Mathf.Sin(t * 1.6f), hop = o.Mood == Mood.Admire && o.Since > 0.45f && o.Since < 1.7f ? Mathf.Abs(Mathf.Sin(t * 8.5f)) * 0.045f : 0f;

            At[0] = Rest[0] + new Vector3(0.018f * Mathf.Sin(beat) * walk, -0.028f * walk + 0.020f * Mathf.Cos(beat * 2f) * walk - shape.Low * k + hop, -0.10f * Mathf.Sin(shape.Bow * Mathf.Deg2Rad));
            Turn[0] = Quaternion.Euler(shape.Bow * 0.55f + 3f * walk, 5f * Mathf.Sin(beat) * walk, 2.5f * Mathf.Cos(beat) * walk);
            Hang((int)B.Spine, Quaternion.Euler(shape.Bow * 0.45f, -4f * Mathf.Sin(beat) * walk, 0f));
            Hang((int)B.Chest, Quaternion.Euler(shape.Chest + 0.8f * breath, -5f * Mathf.Sin(beat) * walk, 0f));

            // She looks at the cat, or at what her hands do.
            var cat = o.Cat >= 0 && o.Mood != Mood.Chore && o.Mood != Mood.Walk ? s.Cats[o.Cat] : null;
            float wantYaw = 14f * Mathf.Sin(t * 0.5f) * (1f - walk), wantPitch = o.Mood == Mood.Chore ? 24f : 6f;
            if (cat != null)
            {
                var to = cat.At - o.At;
                wantYaw = Mathf.Clamp(Mathf.DeltaAngle(yaw, Garden.Bearing(to)), -65f, 65f);
                wantPitch = Mathf.Clamp(Mathf.Atan2(o.High + 1.45f * k - cat.High, Mathf.Max(0.3f, to.magnitude)) * Mathf.Rad2Deg, 0f, 58f);
            }
            else if (o.Mood == Mood.Chore && Garden.Chores[o.Chore].What == Garden.Chore.Wash) wantPitch = -16f;
            else if (o.Mood == Mood.Chore && Garden.Chores[o.Chore].What == Garden.Chore.Tea) wantPitch = 2f;
            headYaw = Follow(headYaw, wantYaw, 6f, dt); headPitch = Follow(headPitch, wantPitch, 6f, dt);
            var face = Quaternion.Euler(headPitch, headYaw, o.Mood == Mood.Listen ? 12f : 4f * Mathf.Sin(t * 0.8f));
            Point((int)B.Neck, Quaternion.Slerp(Turn[(int)B.Chest], face, 0.5f));
            Point((int)B.Head, Quaternion.Slerp(Turn[(int)B.Neck], face, 0.85f));

            Arm(true, B.UpperArmL, shape.Left, Mathf.Sin(beat) * walk * shape.Swing);
            Arm(false, B.UpperArmR, shape.Right, -Mathf.Sin(beat) * walk * shape.Swing);
            Leg(-1f, B.ThighL, gait, walk, tread, stride);
            Leg(1f, B.ThighR, Mathf.Repeat(gait + 0.5f, 1f), walk, tread, stride);

            var spot = new Vector3(o.At.x, high, o.At.y);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Place(spot, turn);
            Above = spot + turn * At[(int)B.Head] + Vector3.up * (0.42f * k);
            Hand = spot + turn * On((int)B.HandR, Rest[(int)B.HandR] + (Rest[(int)B.HandR] - Rest[(int)B.ForearmR]).normalized * (0.09f * k));

            var chore = o.Mood == Mood.Chore ? Garden.Chores[o.Chore].What : Garden.Chore.Rock;
            Show(can, chore == Garden.Chore.Water); Show(cup, chore == Garden.Chore.Tea);
            Pours = can.gameObject.activeSelf && o.Since > 0.5f; Scatters = chore == Garden.Chore.Feed && Mathf.Sin(t * 2.6f) > 0.6f;
            if (can.gameObject.activeSelf)
            {
                var tip = turn * Quaternion.Euler(26f * Ease(o.Since), 0f, 0f);
                can.SetPositionAndRotation(Hand + tip * new Vector3(0f, -0.235f, 0.02f), tip);
                Spout = can.position + tip * new Vector3(0f, 0.27f, 0.36f);
            }
            if (cup.gameObject.activeSelf) cup.SetPositionAndRotation(Hand + turn * new Vector3(-0.02f, -0.02f, 0.05f), turn);
        }

        static void Show(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }

        void Arm(bool left, B upper, Vector3 where, float swing)
        {
            int a = (int)upper;
            float side = left ? -1f : 1f, arm = (Rest[a + 1] - Rest[a]).magnitude + (Rest[a + 2] - Rest[a + 1]).magnitude;
            var from = On((int)B.Chest, Rest[a]);
            // From the shoulder, but upright: bent over, the arms hang down and don't stick out behind.
            var to = from + new Vector3(where.x * side, where.y + 0.05f * Mathf.Abs(swing), where.z + 0.34f * swing) * arm;
            Limb(a, a + 1, a + 2, to, Vector3.back, new Vector3(side * 0.55f, -0.35f, -1f));
            Turn[a + 2] = Turn[a + 1] * Quaternion.Euler(-8f, 0f, 0f);
        }

        void Leg(float side, B thigh, float phase, float walk, float tread, float stride)
        {
            int a = (int)thigh;
            const float duty = 0.60f;
            float go = Step(phase, duty, out float rise), tip;
            // Off over the toes, and down again on the heel.
            if (phase < duty) tip = Mathf.Max(0f, -go - 0.22f) * 110f - Mathf.Max(0f, go - 0.36f) * 120f;
            else tip = Mathf.Lerp(31f, -17f, Ease((phase - duty) / (1f - duty)));
            float reach = stride * duty * 0.92f * walk;
            var foot = new Vector3(Rest[a + 2].x * 0.85f, Rest[a + 2].y + 0.075f * rise * Mathf.Max(walk, 0.6f * tread) + Mathf.Max(0f, tip) * 0.0016f * walk, Rest[a + 2].z + go * reach);
            Limb(a, a + 1, a + 2, foot, Vector3.forward, new Vector3(side * 0.12f, 0f, 1f));
            Turn[a + 2] = Quaternion.Euler(tip * walk, side * 6f, 0f);
        }
    }
}
