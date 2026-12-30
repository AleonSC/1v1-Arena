using Hushed.Sim;
using UnityEngine;

namespace Hushed
{
    /// <summary>Sums with turns. No calls into the engine, so that poses can be tried out anywhere.</summary>
    public static class Bend
    {
        public static Quaternion Euler(Vector3 a) => Euler(a.x, a.y, a.z);
        /// <summary>Degrees, in Unity's order: z first, then x, then y.</summary>
        public static Quaternion Euler(float x, float y, float z)
        {
            float h = Mathf.Deg2Rad * 0.5f;
            var qx = new Quaternion(Mathf.Sin(x * h), 0f, 0f, Mathf.Cos(x * h));
            var qy = new Quaternion(0f, Mathf.Sin(y * h), 0f, Mathf.Cos(y * h));
            var qz = new Quaternion(0f, 0f, Mathf.Sin(z * h), Mathf.Cos(z * h));
            return qy * qx * qz;
        }

        public static Quaternion Back(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);

        /// <summary>The turn that takes z to `ahead` and y as close to `up` as that allows.</summary>
        public static Quaternion Frame(Vector3 ahead, Vector3 up)
        {
            Vector3 f = Even(ahead, Vector3.forward), r = Vector3.Cross(up, f);
            if (r.sqrMagnitude < 1e-8f) r = Vector3.Cross(Mathf.Abs(f.y) < 0.9f ? Vector3.up : Vector3.right, f);
            r = Even(r, Vector3.right);
            var u = Vector3.Cross(f, r);
            float t = r.x + u.y + f.z;
            if (t > 0f) { float s = Mathf.Sqrt(t + 1f) * 2f; return new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, s * 0.25f); }
            if (r.x > u.y && r.x > f.z) { float s = Mathf.Sqrt(1f + r.x - u.y - f.z) * 2f; return new Quaternion(s * 0.25f, (u.x + r.y) / s, (f.x + r.z) / s, (u.z - f.y) / s); }
            if (u.y > f.z) { float s = Mathf.Sqrt(1f + u.y - r.x - f.z) * 2f; return new Quaternion((u.x + r.y) / s, s * 0.25f, (f.y + u.z) / s, (f.x - r.z) / s); }
            { float s = Mathf.Sqrt(1f + f.z - r.x - u.y) * 2f; return new Quaternion((f.x + r.z) / s, (f.y + u.z) / s, s * 0.25f, (r.y - u.x) / s); }
        }

        public static Vector3 Even(Vector3 v, Vector3 otherwise) { float m = v.magnitude; return m > 1e-6f ? v / m : otherwise; }

        public static Quaternion Mix(Quaternion a, Quaternion b, float t)
        {
            float s = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0f ? -t : t, k = 1f - t;
            var q = new Quaternion(a.x * k + b.x * s, a.y * k + b.y * s, a.z * k + b.z * s, a.w * k + b.w * s);
            float m = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return m > 1e-6f ? new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m) : b;
        }

        /// <summary>From 0 to 1 while v goes from a to b, gently at both ends.</summary>
        public static float Ease(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3f - 2f * v); }
    }

    /// <summary>
    /// Works out how somebody stands: where the bones of one body go, as seen from between their feet (x right, y up, z ahead).
    /// The back bends by angles; hands and feet are told where to be, and arms and legs follow. Poses are written for somebody of
    /// the man's height.
    /// </summary>
    public sealed class HushPose
    {
        public static readonly string[] Names =
        {
            "Hips", "Spine", "Chest", "Neck", "Head", "UpperArmL", "ForearmL", "HandL", "UpperArmR", "ForearmR", "HandR", "ThighL", "CalfL", "FootL", "ThighR", "CalfR", "FootR",
        };
        public const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, ArmL = 5, ForeL = 6, HandL = 7, ArmR = 8, ForeR = 9, HandR = 10, LegL = 11, ShinL = 12, FootL = 13, LegR = 14, ShinR = 15, FootR = 16;

        /// <summary>Where each joint was when the body was made, and where it is now; and how far each bone has turned since.</summary>
        public readonly Vector3[] Rest, Joint = new Vector3[17];
        public readonly Quaternion[] Turn = new Quaternion[17];
        /// <summary>How tall they are, next to the man.</summary>
        public readonly float Size;

        /// <summary>What a hand or a foot is up to.</summary>
        sealed class Limb
        {
            public int From;        // the first of its three bones
            public bool Arm;
            public float Side;      // -1 left, 1 right
            public float Upper, Lower;
            public Quaternion UpperRest, LowerRest, EndRest;
            // Wanted, and where it has got to. A hand's place moves with the chest, a foot's doesn't.
            public Vector3 At, Pole, Now, PoleNow;
            public Quaternion Hold, HoldNow = Quaternion.identity;
            public float Firm, FirmNow; // 0 = the hand just follows the arm
        }

        readonly Limb[] arms = new Limb[2], legs = new Limb[2];
        readonly Vector3[] want = new Vector3[5], turn = new Vector3[5]; // hips, spine, chest, neck, head
        Vector3 shift, shiftNow;
        float stride, moving;
        bool started;

        public HushPose(Vector3[] rest)
        {
            Rest = rest;
            Size = rest[Head].y / 1.565f;
            for (int k = 0; k < 2; k++)
            {
                arms[k] = Make(k == 0 ? ArmL : ArmR, true, k == 0 ? -1f : 1f);
                legs[k] = Make(k == 0 ? LegL : LegR, false, k == 0 ? -1f : 1f);
            }
            for (int i = 0; i < Turn.Length; i++) { Turn[i] = Quaternion.identity; Joint[i] = rest[i]; }
        }

        /// <summary>The palm's own directions as it was made, arms half raised to the side: along the fingers, and out of the palm.</summary>
        public static Vector3 Fingers(float side) => new Vector3(side * 0.7071f, -0.7071f, 0f);
        public static Vector3 Palm(float side) => new Vector3(-side * 0.7071f, -0.7071f, 0f);
        /// <summary>Where the hand was made to hold something.</summary>
        public Vector3 Grip(int hand) { float s = hand == HandL ? -1f : 1f; return Rest[hand] + (Fingers(s) * 0.09f + Palm(s) * 0.034f) * Size; }

        Limb Make(int from, bool arm, float side)
        {
            var l = new Limb { From = from, Arm = arm, Side = side };
            Vector3 a = Rest[from + 1] - Rest[from], b = Rest[from + 2] - Rest[from + 1], pole = arm ? Vector3.back : Vector3.forward;
            l.Upper = a.magnitude; l.Lower = b.magnitude;
            l.UpperRest = Bend.Back(Bend.Frame(a, pole)); l.LowerRest = Bend.Back(Bend.Frame(b, pole));
            l.EndRest = Bend.Back(Bend.Frame(Fingers(side), Palm(side)));
            return l;
        }

        // ---------------------------------------------------------------- saying how to stand

        void Back_(int part, float x, float y = 0f, float z = 0f) => want[part] = new Vector3(x, y, z);
        void Lean(int part, float x, float y = 0f, float z = 0f) => want[part] += new Vector3(x, y, z);

        /// <summary>Puts a wrist somewhere, moving with the chest. Out: how far the elbow sticks out.</summary>
        void Hand(int k, float x, float y, float z, float out_ = 0.35f, float down = 0.25f)
        {
            arms[k].At = new Vector3(x, y, z);
            arms[k].Pole = new Vector3(arms[k].Side * out_, -down, -1f);
            arms[k].Firm = 0f;
        }

        /// <summary>And which way its fingers and its palm point.</summary>
        void Hold(int k, Vector3 fingers, Vector3 palm)
        {
            arms[k].Hold = Bend.Frame(fingers, palm) * arms[k].EndRest;
            arms[k].Firm = 1f;
        }

        /// <summary>An arm hanging down and swinging. swing: degrees forward.</summary>
        void Swing(int k, float swing, float bent, float off = 0.075f)
        {
            float a = swing * Mathf.Deg2Rad, b = (swing + bent) * Mathf.Deg2Rad;
            var l = arms[k];
            float u = l.Upper / Size, w = l.Lower / Size, s = l.Side;
            Hand(k, s * (0.17f + off), 1.404f - Mathf.Cos(a) * u - Mathf.Cos(b) * w + 0.012f, -0.008f + Mathf.Sin(a) * u + Mathf.Sin(b) * w, 0.12f, 0f);
        }

        void Foot(int k, float x, float y, float z, float pitch = 0f, float yaw = 0f, float knee = 0.12f)
        {
            var l = legs[k];
            l.At = new Vector3(x, y, z);
            l.Pole = new Vector3(l.Side * knee, 0f, 1f);
            l.Hold = Bend.Euler(pitch, yaw, 0f);
            l.Firm = 1f;
        }

        void Begin()
        {
            for (int i = 0; i < want.Length; i++) want[i] = Vector3.zero;
            shift = Vector3.zero;
        }

        /// <summary>
        /// Feet that stay where they are put while the body goes over them. way: which way they go, seen from themselves, and how
        /// fast; far: how far they came since the last frame; climb: how steep the way ahead is.
        /// </summary>
        void Walk(Vector2 way, float speed, float far, float dt, float own, float time, float climb = 0f, float wide = 0.095f)
        {
            moving = Mathf.Lerp(moving, Mathf.Clamp01(speed / 0.55f), 1f - Mathf.Exp(-10f * dt));
            float run = Mathf.Clamp01((speed - 1.9f) / 1.5f), length = (0.62f + 0.52f * Mathf.Min(speed, 1.9f) + 0.45f * Mathf.Max(0f, speed - 1.9f)) * Mathf.Lerp(1f, 1.05f, run) * Size;
            stride = (stride + far / length) % 1f;
            float ground = Mathf.Lerp(0.56f, 0.36f, run), half = length * ground * 0.5f / Size;
            // Going backwards the same feet run the other way.
            float ahead = way.sqrMagnitude > 0.01f ? 1f : 0f;
            for (int k = 0; k < 2; k++)
            {
                float p = (stride + own + k * 0.5f) % 1f, s, lift, pitch;
                if (p < ground)
                {
                    float t = p / ground;
                    s = half * (1f - 2f * t);
                    float off = Mathf.Max(0f, t - 0.6f) / 0.4f; // the heel comes up
                    lift = off * off * Mathf.Lerp(0.09f, 0.12f, run); pitch = off * off * 38f - Mathf.Max(0f, 0.25f - t) * 60f * (1f - run);
                }
                else
                {
                    float t = (p - ground) / (1f - ground), e = t * t * (3f - 2f * t);
                    s = half * (2f * e - 1f);
                    lift = Mathf.Sin(t * Mathf.PI) * Mathf.Lerp(0.07f, 0.26f, run) + (1f - t) * (1f - t) * Mathf.Lerp(0.09f, 0.12f, run);
                    pitch = Mathf.Lerp(38f, -15f, e) + Mathf.Sin(t * Mathf.PI) * 30f * run;
                }
                s *= ahead * moving; lift *= moving; pitch *= moving * (way.y < -0.3f ? -0.4f : 1f);
                float x = legs[k].Side * Mathf.Lerp(wide, wide * 0.75f, moving) + way.x * s;
                Foot(k, x, 0.08f + lift + climb * way.y * s, way.y * s - 0.01f + (1f - moving) * (k == 0 ? 0.03f : -0.03f) * Mathf.Sin(own * 40f), pitch, legs[k].Side * 9f);
            }
            float phase = (stride + own) * Mathf.PI * 2f, swing = Mathf.Cos(phase); // 1: the left foot is ahead
            float turn_ = Mathf.Clamp(way.x, -1f, 1f) * (way.y < -0.3f ? -1f : 1f) * 24f * moving;
            Back_(Hips, 2f + 5f * run * moving, turn_ + swing * 6f * moving, Mathf.Sin(phase) * -2f * moving);
            Back_(Spine, 1f + 5f * run * moving, -turn_ * 0.4f - swing * 5f * moving);
            Back_(Chest, 1f + 5f * run * moving, -turn_ * 0.4f - swing * 6f * moving);
            Back_(Neck, -1f - 4f * run * moving); Back_(Head, -2f - 5f * run * moving, -turn_ * 0.2f + swing * 4f * moving);
            // Waiting: from one leg to the other, breathing.
            float idle = 1f - moving, lazy = Mathf.Sin(time * 0.35f + own * 31f);
            lazy = Mathf.Clamp(lazy * 2f, -1f, 1f);
            Lean(Hips, 0f, 0f, lazy * -2.4f * idle); Lean(Spine, 0f, 0f, lazy * 2f * idle); Lean(Chest, Mathf.Sin(time * 1.6f + own * 17f) * 0.9f * idle, 0f, lazy * 0.8f * idle);
            shift = new Vector3(lazy * 0.024f * idle, -0.014f - (0.022f + 0.025f * run) * moving * (0.5f + 0.5f * Mathf.Cos(phase * 2f)) + 0.03f * run * moving * Mathf.Abs(Mathf.Sin(phase)), 0f);
            for (int k = 0; k < 2; k++) Swing(k, (k == 0 ? -swing : swing) * Mathf.Lerp(17f, 42f, run) * moving * (Mathf.Abs(way.x) > 0.7f ? 0.4f : 1f) + 2f, Mathf.Lerp(Mathf.Lerp(9f, 16f, moving), 84f, run * moving));
        }

        // ---------------------------------------------------------------- working it out

        /// <summary>quick: how fast the back and arms get there; feet that walk are always exact.</summary>
        void Solve(float dt, float quick, float step = 60f)
        {
            float k = started ? 1f - Mathf.Exp(-quick * dt) : 1f, kf = started ? 1f - Mathf.Exp(-step * dt) : 1f;
            shiftNow = Vector3.Lerp(shiftNow, shift, k);
            for (int i = 0; i < 5; i++) turn[i] = Vector3.Lerp(turn[i], want[i], k);
            Joint[Hips] = Rest[Hips] + shiftNow * Size;
            Turn[Hips] = Bend.Euler(turn[Hips]);
            for (int i = Spine; i <= Head; i++)
            {
                Joint[i] = Joint[i - 1] + Turn[i - 1] * (Rest[i] - Rest[i - 1]);
                Turn[i] = Turn[i - 1] * Bend.Euler(turn[i]);
            }
            foreach (var l in arms)
            {
                l.Now = started ? Vector3.Lerp(l.Now, l.At, k) : l.At;
                l.PoleNow = started ? Vector3.Lerp(l.PoleNow, l.Pole, k) : l.Pole;
                l.HoldNow = started && l.FirmNow > 0.01f ? Bend.Mix(l.HoldNow, l.Hold, k) : l.Hold;
                l.FirmNow = started ? Mathf.Lerp(l.FirmNow, l.Firm, k) : l.Firm;
                var c = Turn[Chest];
                Reach(l, Joint[Chest] + c * (Rest[l.From] - Rest[Chest]), Joint[Chest] + c * (l.Now * Size - Rest[Chest]), c * l.PoleNow, c * l.HoldNow);
            }
            foreach (var l in legs)
            {
                l.Now = started ? Vector3.Lerp(l.Now, l.At, kf) : l.At;
                l.PoleNow = started ? Vector3.Lerp(l.PoleNow, l.Pole, kf) : l.Pole;
                l.HoldNow = started ? Bend.Mix(l.HoldNow, l.Hold, kf) : l.Hold;
                l.FirmNow = 1f;
                var h = Turn[Hips];
                Reach(l, Joint[Hips] + h * (Rest[l.From] - Rest[Hips]), l.Now * Size, Bend.Euler(0f, turn[Hips].y * 0.5f, 0f) * l.PoleNow, l.HoldNow);
            }
            started = true;
        }

        void Reach(Limb l, Vector3 from, Vector3 to, Vector3 pole, Quaternion hold)
        {
            float a = l.Upper, b = l.Lower;
            var way = to - from;
            float far = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.02f, a + b - 0.003f);
            way = Bend.Even(way, Vector3.down);
            var side = Bend.Even(pole - way * Vector3.Dot(pole, way), l.Arm ? Vector3.back : Vector3.forward);
            float c = Mathf.Clamp((a * a + far * far - b * b) / (2f * a * far), -1f, 1f), s = Mathf.Sqrt(1f - c * c);
            Vector3 mid = from + way * (a * c) + side * (a * s), end = from + way * far;
            int i = l.From;
            Joint[i] = from; Joint[i + 1] = mid; Joint[i + 2] = end;
            Turn[i] = Bend.Frame(mid - from, side) * l.UpperRest;
            if (!l.Arm) { Turn[i + 1] = Bend.Frame(end - mid, side) * l.LowerRest; Turn[i + 2] = hold; return; }
            var loose = Bend.Frame(end - mid, side) * l.LowerRest;
            Turn[i + 2] = Bend.Mix(loose, hold, l.FirmNow);
            // The forearm takes half of the wrist's twist.
            var twisted = side + Turn[i + 2] * Vector3.back;
            Turn[i + 1] = twisted.sqrMagnitude > 0.05f ? Bend.Frame(end - mid, twisted) * l.LowerRest : loose;
        }

        // ---------------------------------------------------------------- everybody

        /// <summary>How they pass the time.</summary>
        public enum Habit { None, Pockets, Folded, Strap, Case, Loop }

        public struct Doing
        {
            public Vector2 Way;
            public float Speed, Far, Climb, Look, Time, Own;
            public Mood Mood;
            public Habit Habit;
            public bool Sits, Reads, Dozes;
            /// <summary>Shows a guard where it was.</summary>
            public bool Points;
            /// <summary>On the train: how it rocks them (right, ahead), and the loop their left hand holds on to.</summary>
            public Vector2 Rock;
            public Vector3 Loop;
        }

        public void Person(in Doing d, float dt)
        {
            Begin();
            Walk(d.Way, d.Speed, d.Far, dt, d.Own, d.Time, d.Climb);
            float quick = 8f, idle = 1f - moving;
            Lean(Spine, 0f, d.Look * 0.08f); Lean(Chest, 0f, d.Look * 0.14f); Lean(Neck, 0f, d.Look * 0.34f); Lean(Head, 0f, d.Look * 0.44f);
            bool afraid = d.Mood >= Mood.Scared;
            if (d.Sits)
            {
                shift = new Vector3(0f, -0.43f, -0.02f);
                Back_(Hips, -8f); Back_(Spine, 5f); Back_(Chest, 5f, d.Look * 0.2f); Back_(Neck, 2f, d.Look * 0.36f); Back_(Head, 0f, d.Look * 0.44f);
                for (int k = 0; k < 2; k++)
                {
                    Foot(k, (k == 0 ? -1f : 1f) * 0.12f, 0.08f, 0.40f + (k == 0 ? 0.05f : -0.03f) * Mathf.Sin(d.Own * 50f), 0f, (k == 0 ? -1f : 1f) * 8f);
                    legs[k].Pole = new Vector3(legs[k].Side * 0.1f, 0.7f, 1f);
                    Hand(k, (k == 0 ? -1f : 1f) * 0.12f, 1.05f, 0.26f, 0.5f, 0.5f);
                }
                if (d.Reads && d.Mood != Mood.Phone && !afraid)
                {
                    float low = d.Mood == Mood.Curious ? 0.1f : 0f;
                    for (int k = 0; k < 2; k++) { float s = k == 0 ? -1f : 1f; Hand(k, s * 0.235f, 1.13f - low, 0.30f - low * 0.4f, 0.8f, 0.8f); Hold(k, new Vector3(s * 0.1f, 0.75f, 0.6f), new Vector3(-s, 0f, 0.1f)); }
                    if (d.Mood == Mood.Calm) { Lean(Neck, 7f); Lean(Head, 9f); }
                }
            }
            else if (!afraid)
            {
                switch (d.Habit)
                {
                    case Habit.Pockets: for (int k = 0; k < 2; k++) Hand(k, arms[k].Side * 0.185f, 0.985f, 0.10f, 0.9f, 0f); break;
                    case Habit.Folded:
                        if (moving > 0.5f) break;
                        Hand(0, 0.035f, 1.205f, 0.20f, 0.5f, 0.6f); Hold(0, new Vector3(1f, 0.15f, -0.3f), new Vector3(-0.3f, 0f, -1f));
                        Hand(1, -0.055f, 1.165f, 0.225f, 0.5f, 0.6f); Hold(1, new Vector3(-1f, 0.2f, -0.3f), new Vector3(0.3f, 0f, -1f));
                        break;
                    case Habit.Strap: Hand(0, -0.105f, 1.33f, 0.155f, 0.4f, 1f); Hold(0, new Vector3(0.45f, 0.7f, -0.2f), new Vector3(0f, 0f, -1f)); break;
                    case Habit.Case:
                        float roll = moving;
                        Hand(1, Mathf.Lerp(0.30f, 0.25f, roll), Mathf.Lerp(1.06f, 0.885f, roll), Mathf.Lerp(0.10f, -0.10f, roll), 0.3f, 0f);
                        Hold(1, new Vector3(0.1f, -0.9f, Mathf.Lerp(0.5f, -0.2f, roll)), new Vector3(-1f, 0f, 0f));
                        break;
                }
            }
            if (d.Dozes)
            {
                // Chin on the chest; now and then it comes up a little, and sinks again.
                float nod = Mathf.Max(0f, Mathf.Sin(d.Time * 0.55f + d.Own * 30f) - 0.75f) * 4f, tilt = d.Own < 0.5f ? 9f : -9f;
                Back_(Neck, 20f - 9f * nod, 0f, tilt); Back_(Head, 22f - 12f * nod, 0f, tilt * 0.8f); Lean(Chest, 4f);
            }
            if (d.Mood == Mood.Phone)
            {
                Lean(Neck, 13f); Lean(Head, 17f); Lean(Chest, 4f);
                Hand(1, 0.085f, 1.20f, 0.24f, 0.7f, 0.8f); Hold(1, new Vector3(-0.35f, 0.66f, 0.66f), new Vector3(-0.1f, 0.7f, -0.7f));
                if (d.Own > 0.5f && d.Habit != Habit.Loop) { Hand(0, -0.075f, 1.17f, 0.24f, 0.7f, 0.8f); Hold(0, new Vector3(0.5f, 0.55f, 0.6f), new Vector3(0.3f, 0.7f, -0.7f)); }
            }
            else if (d.Points)
            {
                Hand(1, 0.20f, 1.36f, 0.50f, 0.5f, 0.6f); Hold(1, new Vector3(0f, -0.12f, 1f), new Vector3(-0.35f, -1f, 0f));
                Lean(Chest, 3f, -10f); Lean(Head, 0f, 8f);
            }
            else if (d.Mood == Mood.Curious && !d.Sits) { Lean(Neck, -2f); Lean(Hips, 0f, d.Look * 0.12f); }
            if (d.Mood == Mood.Hurt)
            {
                Lean(Spine, 12f); Lean(Chest, 14f, 8f); Lean(Neck, -8f);
                Hand(0, -0.24f, 1.17f, 0.10f, 0.4f, 0.5f);
                Hand(1, -0.15f, 1.27f, 0.15f, 0.5f, 0.7f); Hold(1, new Vector3(-1f, 0.2f, 0.1f), new Vector3(-0.2f, 0f, -1f));
                quick = 12f;
            }
            else if (d.Mood == Mood.Scared)
            {
                Lean(Spine, 9f + 6f * idle); Lean(Chest, 9f); shift.y -= 0.05f + 0.08f * idle;
                for (int k = 0; k < 2; k++) { float s = arms[k].Side; Hand(k, s * 0.17f, 1.60f, 0.13f, 1f, 0.4f); Hold(k, new Vector3(-s * 0.5f, 0.8f, -0.2f), new Vector3(-s, 0f, -0.4f)); }
                quick = 12f;
            }
            if (d.Habit == Habit.Loop)
            {
                Hand(0, d.Loop.x, d.Loop.y, d.Loop.z, 1f, 0.5f); Hold(0, new Vector3(0.1f, 0.55f, 0.8f), new Vector3(0.1f, -0.8f, 0.55f));
                Lean(Chest, 0f, 0f, 3f);
            }
            Sway(d.Rock, d.Sits ? 0.5f : d.Habit == Habit.Loop ? 1.2f : 0.9f);
            Solve(dt, quick);
        }

        /// <summary>Goes with the carriage: the hips a little, the head hardly.</summary>
        void Sway(Vector2 rock, float much)
        {
            shift += new Vector3(rock.x * 0.022f, 0f, rock.y * 0.016f) * much;
            Lean(Hips, rock.y * 1.2f * much, 0f, -rock.x * 1.6f * much); Lean(Spine, rock.y * 0.8f * much, 0f, -rock.x * 1.3f * much);
            Lean(Neck, -rock.y * 0.9f * much, 0f, rock.x * 1.2f * much); Lean(Head, -rock.y * 0.7f * much, 0f, rock.x * 1.1f * much);
        }

        // ---------------------------------------------------------------- the two players

        /// <summary>aside: how far to the right of where the body faces they look. fallen: seconds since they lost, 0 while they haven't. caught: by the police.</summary>
        public void Gunman(Seat s, float aside, Vector2 way, float speed, float far, float time, float fallen, bool caught, float dt)
        {
            Begin();
            Walk(way, speed, far, dt, 0f, time);
            float look = Mathf.Clamp(s.Pitch, -40f, 40f), quick = 14f;
            aside = Mathf.Clamp(aside, -75f, 75f);
            Lean(Neck, -look * 0.35f, aside * 0.35f); Lean(Head, -look * 0.45f, aside * 0.45f); Lean(Chest, 0f, aside * 0.12f);
            float shot = s.SinceShot, up = Mathf.Max(s.Ready, 1f - Bend.Ease(0.45f, 0.8f, shot));
            if (up > 0.01f)
            {
                // Low against the hip, where the open coat hides most of it.
                float kick = Mathf.Exp(-shot * 13f) * Mathf.Clamp01(shot * 90f);
                float a = (look + kick * 9f) * Mathf.Deg2Rad;
                Vector3 ahead = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)), at = new Vector3(0.235f, 1.115f, -0.07f - kick * 0.045f);
                Vector3 rest = arms[1].At;
                Hand(1, Mathf.Lerp(rest.x, at.x, up), Mathf.Lerp(rest.y, at.y, up), Mathf.Lerp(rest.z, at.z, up), 0.3f, 0f);
                Hold(1, Vector3.Lerp(new Vector3(0f, -1f, 0.1f), ahead, up), Vector3.left);
                arms[1].Firm = up;
                Lean(Chest, 0f, 4f * up); Lean(Spine, 3f * s.Ready); Lean(Head, 0f, -4f * up);
                if (shot < 0.3f) quick = 40f;
            }
            if (s.Reload > 0f)
            {
                float t = 1f - s.Reload / Rules.ReloadTime, there = Bend.Ease(0f, 0.18f, t) * (1f - Bend.Ease(0.85f, 1f, t));
                Hand(1, 0.17f, 1.13f, 0.13f, 0.5f, 0.3f); Hold(1, new Vector3(-0.35f, 0.35f, 0.87f), new Vector3(-0.9f, 0f, -0.35f));
                float drop = Bend.Ease(0.3f, 0.45f, t) * (1f - Bend.Ease(0.5f, 0.68f, t)); // down for the new magazine and back
                Hand(0, Mathf.Lerp(0.03f, -0.15f, drop), Mathf.Lerp(1.05f, 0.95f, drop), Mathf.Lerp(0.20f, 0.06f, drop), 0.6f, 0.6f); Hold(0, new Vector3(0.7f, 0.5f, 0.3f), new Vector3(0.5f, 0f, -0.8f));
                Lean(Neck, 9f * there); Lean(Head, 12f * there);
            }
            else if (s.Pressed > 0f || s.Bleeding)
            {
                // A hand on the wound; both, bent over it, while they press.
                bool press = s.Pressed > 0.01f;
                Hand(0, -0.105f, 1.115f, 0.15f, 0.8f, 0.4f); Hold(0, new Vector3(0.8f, -0.25f, 0.1f), new Vector3(0.2f, 0f, -1f));
                Lean(Spine, press ? 13f : 4f, 0f, press ? 4f : 2f); Lean(Chest, press ? 11f : 3f, -5f); Lean(Neck, press ? 4f : -3f); Lean(Head, press ? 7f : -2f);
                if (press) { Hand(1, -0.03f, 1.13f, 0.19f, 0.6f, 0.5f); Hold(1, new Vector3(-0.9f, -0.1f, 0.1f), new Vector3(0f, 0f, -1f)); shift.y -= 0.05f; }
            }
            if (s.Act == Act.Cut && fallen <= 0f)
            {
                // From behind: a hand over their mouth, and the knife low in the back.
                float t = s.T, on = Bend.Ease(0f, 0.2f, t), g = on * (1f - Bend.Ease(0.8f, 1.3f, t)), hush = on * (1f - Bend.Ease(0.55f, 1f, t)), stab = Bend.Ease(Rules.SneakTime - 0.14f, Rules.SneakTime + 0.02f, t);
                Vector3 l = arms[0].At, r = arms[1].At;
                Hand(0, Mathf.Lerp(l.x, -0.02f, hush), Mathf.Lerp(l.y, 1.50f, hush), Mathf.Lerp(l.z, 0.50f, hush), 0.7f, 0.5f);
                Hold(0, new Vector3(0.95f, 0.1f, 0.25f), new Vector3(0.2f, 0f, -1f)); arms[0].Firm = hush;
                Hand(1, Mathf.Lerp(r.x, 0.15f, g), Mathf.Lerp(r.y, 1.08f, g), Mathf.Lerp(r.z, Mathf.Lerp(0.02f, 0.32f, stab), g), 0.4f, 0.2f);
                var blade = Bend.Even(new Vector3(-0.12f, 0.2f, 1f), Vector3.forward); var across = Bend.Even(Vector3.left - blade * Vector3.Dot(Vector3.left, blade), Vector3.left);
                Hold(1, across, Vector3.Cross(across, blade)); arms[1].Firm = g;
                Lean(Spine, 5f * g); Lean(Chest, 5f * g, (10f - 18f * stab) * g); Lean(Head, -3f * g, (18f * stab - 10f) * 0.8f * g);
                quick = 32f;
            }
            Flinch(s.SinceHurt, 1f, ref quick);
            if (fallen > 0f) { if (caught) Surrender(fallen); else Fall(fallen, 1f); quick = 9f; }
            Solve(dt, quick, fallen > 0f ? 9f : 60f);
        }

        void Flinch(float since, float side, ref float quick)
        {
            float f = Mathf.Exp(-since * 6f) * Mathf.Clamp01(since * 40f);
            if (f < 0.02f) return;
            Lean(Spine, -10f * f, -14f * side * f); Lean(Chest, -10f * f, -18f * side * f, 8f * f); Lean(Neck, 14f * f); Lean(Head, 14f * f, 12f * f);
            quick = Mathf.Max(quick, 30f);
        }

        /// <summary>On their knees, hands up.</summary>
        void Surrender(float t)
        {
            float k = Bend.Ease(0.5f, 1.1f, t), h = Bend.Ease(0f, 0.4f, t);
            shift = new Vector3(0f, -0.44f * k, 0f);
            Back_(Hips, 2f); Back_(Spine, 4f); Back_(Chest, 4f); Back_(Neck, 6f); Back_(Head, 8f);
            for (int i = 0; i < 2; i++)
            {
                float s = arms[i].Side;
                Foot(i, s * 0.11f, Mathf.Lerp(0.08f, 0.10f, k), -0.40f * k, 80f * k);
                Hand(i, s * Mathf.Lerp(0.26f, 0.21f, h), Mathf.Lerp(1.0f, 1.66f, h), 0.06f, 1f, 0.3f); Hold(i, new Vector3(-s * 0.2f, 1f, 0f), new Vector3(0f, 0f, 1f));
            }
        }

        /// <summary>Down on their knees, and then over on to their side.</summary>
        void Fall(float t, float side)
        {
            float k = Bend.Ease(0f, 0.55f, t), o = Bend.Ease(0.5f, 1.15f, t);
            shift = new Vector3(side * 0.12f * o, -0.42f * k - 0.385f * o, -0.06f * k + 0.1f * o);
            Back_(Hips, 12f * k - 6f * o, 20f * o, -82f * side * o); Back_(Spine, 16f * k, 0f, -4f * o); Back_(Chest, 18f * k - 6f * o); Back_(Neck, 16f * k - 6f * o, 0f, 14f * o * side); Back_(Head, 18f * k - 4f * o, 0f, 8f * o * side);
            for (int i = 0; i < 2; i++)
            {
                float s = legs[i].Side, upper = s * side > 0f ? 0f : 1f; // the leg that ends up on top
                Foot(i, Mathf.Lerp(s * 0.11f, side * (0.05f + 0.03f * upper), o), Mathf.Lerp(Mathf.Lerp(0.08f, 0.1f, k), 0.08f + 0.17f * upper, o), Mathf.Lerp(-0.40f * k, -0.52f + 0.22f * upper, o), Mathf.Lerp(80f * k, 60f, o));
                Hand(i, s * 0.16f - side * 0.13f * o * (1f - upper), Mathf.Lerp(1.10f, 1.22f, o), Mathf.Lerp(0.14f, 0.34f - 0.1f * upper, o), 0.7f, 0.6f);
            }
        }

        /// <summary>
        /// With a knife, in a crowd: upright, elbows in, everything below the chest. rock: how the carriage rocks them (right, ahead);
        /// ride: seconds since the doors closed; won: seconds since they won, 0 while they haven't.
        /// </summary>
        public void Knifer(Seat s, Vector2 way, float speed, float far, float time, Vector2 rock, float ride, float won, float dt)
        {
            Begin();
            Walk(way, speed, far, dt, 0f, time, 0f, 0.11f);
            float quick = 15f, step = 60f, draw = Bend.Ease(0.35f, 1f, ride) * (1f - Bend.Ease(0.35f, 0.95f, won)), t = s.T, breath = Mathf.Sin(time * 2.3f);
            // One foot ahead, knees soft, the right side turned a little away.
            float still = 1f - moving;
            for (int k = 0; k < 2; k++) legs[k].At += new Vector3(0f, 0f, (k == 0 ? 0.11f : -0.11f) * draw * Mathf.Lerp(0.4f, 1f, still));
            shift.y -= 0.03f * draw;
            Lean(Hips, 1f * draw, 9f * draw); Lean(Spine, 2f * draw, 2f * draw); Lean(Chest, (3f + breath * 0.7f) * draw, -2f * draw); Lean(Neck, 1f * draw, -4f * draw); Lean(Head, 1f * draw, -5f * draw);
            // The knife low by the ribs, the other forearm across in front of it.
            Vector3 blade = new Vector3(-0.22f, 0.16f, 0.96f), edge = new Vector3(-1f, -0.2f, 0f), hand = new Vector3(0.175f, 1.075f + breath * 0.004f, 0.215f);
            Vector3 other = new Vector3(-0.085f, 1.165f + breath * 0.004f, 0.255f), palm = new Vector3(0.35f, -0.2f, -0.9f), fingers = new Vector3(0.9f, 0.4f, 0.1f);
            float out_ = 0.32f, outer = 0.45f;
            if (draw < 1f)
            {
                hand = Vector3.Lerp(new Vector3(0.235f, 0.90f, 0.02f), hand, draw); other = Vector3.Lerp(new Vector3(-0.235f, 0.90f, 0.02f), other, draw);
                blade = Vector3.Lerp(new Vector3(0f, -0.3f, 1f), blade, draw);
                palm = Vector3.Lerp(Vector3.right, palm, draw); fingers = Vector3.Lerp(new Vector3(0f, -1f, 0.1f), fingers, draw);
            }
            if (won <= 0f) switch (s.Act)
            {
                case Act.Cut:
                {
                    // A flick from the elbow: back by a hand's width, across, and home again.
                    float l = HushSim.Lands(s), d = s.Left ? -1f : 1f; // d 1: from the right
                    float pull = Bend.Ease(0f, l - 0.13f, t), g = Bend.Ease(l - 0.11f, l + 0.05f, t), back = Bend.Ease(l + 0.06f, l + Rules.CutAfter + 0.05f, t);
                    var from = d > 0f ? new Vector3(0.265f, 1.11f, 0.20f) : new Vector3(-0.075f, 1.15f, 0.21f);
                    var to = d > 0f ? new Vector3(-0.03f, 1.20f, 0.42f) : new Vector3(0.095f, 1.18f, 0.44f);
                    var swept = Vector3.Lerp(from, to, g) + new Vector3(0f, 0f, 0.09f * Mathf.Sin(g * Mathf.PI));
                    float a = (d > 0f ? Mathf.Lerp(48f, -30f, g) : Mathf.Lerp(-56f, 10f, g)) * Mathf.Deg2Rad;
                    float on = pull * (1f - back), twist = Mathf.Lerp(13f, -15f, g) * d * on;
                    // The arm hangs on the chest, and the chest turns: turn the hand back, so that it goes where they're facing.
                    var facing = Bend.Euler(0f, -9f * draw - twist * 1.5f, 0f);
                    swept = facing * swept;
                    hand = Vector3.Lerp(hand, swept, on);
                    blade = Vector3.Lerp(blade, facing * new Vector3(Mathf.Sin(a), 0.12f, Mathf.Cos(a)), on);
                    edge = new Vector3(-d, -0.15f, 0f);
                    Lean(Chest, 2f * g * on, twist); Lean(Spine, 2f * g * on, twist * 0.5f); Lean(Head, 0f, -twist * 1.1f); Lean(Neck, 0f, -twist * 0.4f);
                    shift.z += (0.045f * g - 0.02f * pull) * (1f - back);
                    other += new Vector3(-0.05f, 0.015f, -0.07f) * on; // out of the way
                    quick = 48f;
                    break;
                }
                case Act.Guard:
                {
                    // The forearm goes up to meet it, the blade upright behind it.
                    float jolt = Mathf.Clamp01(-Vector2.Dot(s.Vel, Geo.Heading(s.Yaw)) * 2.2f - 0.15f);
                    other = new Vector3(-0.045f, 1.275f, 0.335f - 0.06f * jolt); fingers = new Vector3(0.45f, 0.88f, 0.1f); palm = new Vector3(0.6f, -0.3f, -0.75f); outer = 0.75f;
                    hand = new Vector3(0.125f, 1.165f, 0.285f - 0.05f * jolt); blade = new Vector3(-0.42f, 0.88f, 0.22f); edge = new Vector3(-0.3f, 0f, 1f);
                    var facing = Bend.Euler(0f, -14f, 0f); // as with a cut
                    other = facing * other; hand = facing * hand;
                    Lean(Chest, 3f - 5f * jolt, 7f); Lean(Spine, 3f - 4f * jolt); Lean(Neck, 3f); shift.y -= 0.02f;
                    quick = 36f;
                    break;
                }
                case Act.Slip:
                {
                    Vector2 d = way.sqrMagnitude > 0.01f ? way : Vector2.down;
                    float g = Mathf.Sin(Mathf.Clamp01(t / Rules.SlipTime) * Mathf.PI);
                    Lean(Hips, d.y * 7f * g, 0f, -d.x * 9f * g); Lean(Spine, d.y * 5f * g, 0f, -d.x * 9f * g); Lean(Chest, 4f * g, -d.x * 14f * g, -d.x * 7f * g); Lean(Head, 0f, d.x * 12f * g, d.x * 10f * g);
                    shift += new Vector3(d.x * 0.05f, -0.05f, d.y * 0.04f) * g;
                    quick = 26f;
                    break;
                }
                case Act.Recoil:
                {
                    float g = 1f - Bend.Ease(0.08f, Rules.RecoilTime, t);
                    hand = Vector3.Lerp(hand, new Vector3(0.275f, 1.12f, 0.12f), g); blade = Vector3.Lerp(blade, new Vector3(0.35f, 0.4f, 0.8f), g);
                    Lean(Chest, -4f * g, 11f * g); Lean(Spine, -3f * g); Lean(Head, 2f * g, -8f * g);
                    quick = 40f;
                    break;
                }
                case Act.Hurt: Wince(1f - Bend.Ease(0.08f, Rules.HurtTime, t), ref hand, ref other); quick = 36f; break;
                case Act.Stagger:
                {
                    // Their arms are knocked apart.
                    float g = 1f - Bend.Ease(0.45f, Rules.StaggerTime, t), w = Mathf.Sin(t * 9f) * g;
                    hand = Vector3.Lerp(hand, new Vector3(0.335f, 1.02f, 0.03f), g); blade = Vector3.Lerp(blade, new Vector3(0.35f, -0.35f, 0.8f), g);
                    other = Vector3.Lerp(other, new Vector3(-0.31f, 1.10f, 0.10f), g);
                    Lean(Hips, -4f * g, 0f, 3f * w); Lean(Spine, -5f * g, 0f, 3f * w); Lean(Chest, -4f * g); Lean(Neck, 7f * g); Lean(Head, 6f * g, 0f, 4f * w);
                    shift += new Vector3(0.02f * w, -0.03f * g, -0.04f * g);
                    if (s.SinceHurt < 0.25f) Wince(0.7f * (1f - s.SinceHurt * 4f), ref hand, ref other);
                    quick = 26f;
                    break;
                }
            }
            else
            {
                // As if nothing had been: hands folded, eyes on the line map.
                float calm = Bend.Ease(0.9f, 1.8f, won);
                other = Vector3.Lerp(other, new Vector3(-0.02f, 0.945f, 0.185f), calm); hand = Vector3.Lerp(hand, new Vector3(0.05f, 0.93f, 0.215f), calm);
                fingers = Vector3.Lerp(fingers, new Vector3(0.7f, -0.7f, 0.1f), calm); palm = Vector3.Lerp(palm, new Vector3(0f, 0f, -1f), calm);
                Lean(Head, -6f * calm, 38f * calm); Lean(Neck, -2f * calm, 16f * calm);
                quick = 7f;
            }
            Hand(1, hand.x, hand.y, hand.z, out_, 0.8f);
            Hand(0, other.x, other.y, other.z, outer, 0.9f);
            // The blade leaves the fist beside the thumb, so the fingers go across it.
            blade = Bend.Even(blade, Vector3.forward);
            var across = Bend.Even(edge - blade * Vector3.Dot(edge, blade), Vector3.left);
            Hold(1, across, Vector3.Cross(across, blade));
            if (won > 0.9f) Hold(1, new Vector3(-0.7f, -0.7f, 0.1f), new Vector3(0f, 0f, -1f));
            Hold(0, fingers, palm);
            Sway(rock, 0.7f);
            if (s.Act == Act.Down) { Slump(t); quick = 6f; step = 8f; }
            Solve(dt, quick, step);
        }

        void Wince(float g, ref Vector3 hand, ref Vector3 other)
        {
            // A sharp breath, and the elbow over the ribs.
            Lean(Spine, 6f * g, -7f * g, -4f * g); Lean(Chest, 7f * g, -9f * g, -4f * g); Lean(Neck, 6f * g); Lean(Head, 7f * g, 8f * g);
            other = Vector3.Lerp(other, new Vector3(-0.095f, 1.07f, 0.165f), g); hand += new Vector3(0.03f, -0.03f, -0.07f) * g;
            shift += new Vector3(0f, -0.02f, -0.03f) * g;
        }

        /// <summary>Down where they stand, on to the floor, knees up and head on them. Anybody would think they had dozed off.</summary>
        void Slump(float t)
        {
            float k = Bend.Ease(0.1f, 1.3f, t), o = Bend.Ease(0.9f, 1.9f, t);
            shift = new Vector3(0f, -0.79f * k, -0.10f * k);
            Back_(Hips, 8f * Mathf.Sin(k * Mathf.PI) - 14f * k, 0f, 3f * o); Back_(Spine, 16f * k + 6f * o); Back_(Chest, 12f * k + 8f * o, 0f, 3f * o); Back_(Neck, 12f * k + 12f * o, 0f, 5f * o); Back_(Head, 12f * k + 12f * o, 0f, 6f * o);
            for (int i = 0; i < 2; i++)
            {
                float s = legs[i].Side;
                Foot(i, s * 0.12f, 0.08f, Mathf.Lerp(s * -0.05f, 0.30f - s * 0.04f, k), 0f, s * 12f, 0.3f);
                Hand(i, s * Mathf.Lerp(0.10f, 0.21f, o), Mathf.Lerp(1.10f, 1.00f, o), Mathf.Lerp(0.17f, 0.24f, o), 0.6f, 0.6f);
            }
        }
    }
}
