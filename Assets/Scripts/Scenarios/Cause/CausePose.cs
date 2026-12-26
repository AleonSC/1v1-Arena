using TrafficStop.Sim;
using UnityEngine;

namespace TrafficStop
{
    public enum Bone { Torso, Head, UpperArmL, UpperArmR, ForearmL, ForearmR, HandL, HandR, ThighL, ThighR, ShinL, ShinR, FootL, FootR, Count }
    /// <summary>Which of the three modelled hands to show.</summary>
    public enum Grasp { Open, Grip, Fist }

    /// <summary>What a pose has to know that isn't in the state: how long ago something happened, in seconds, and where the car is.</summary>
    public sealed class CauseMood
    {
        /// <summary>Since the driver shrugged, pointed out of the window, was made to jump, had a spot in their hands that they chose; and since it was all over.</summary>
        public float Shrug = 9f, Points = 9f, Touch = 9f, Over;
        public int Touched = -1;
        /// <summary>The officer has their notebook out; types at the cruiser; waves something off.</summary>
        public float Note, Types;
        public Vector3 Car, Cruiser;
        public Quaternion CarTurn = Quaternion.identity;
        /// <summary>The officer had to step out of the way.</summary>
        public Vector2 Aside;
    }

    /// <summary>
    /// How the driver sits, fumbles and sweats, and how the officer walks, leans in and writes things down: where every part of a body
    /// goes, and the arms that players see of themselves. Parts are measured in Art/Cause/people.py.
    /// </summary>
    public sealed class CausePose
    {
        const float Upper = 0.28f, Fore = 0.26f, Thigh = 0.42f, Shin = 0.42f, Hip = 0.93f, Shoulder = 0.43f, Wide = 0.215f, Neck = 0.555f, Hips = 0.095f, Ankle = 0.09f, Pace = 0.82f;
        /// <summary>From the joint of the head to between the eyes.</summary>
        static readonly Vector3 EyesFrom = new Vector3(0f, 0.115f, 0.085f);

        public readonly Vector3[] At = new Vector3[(int)Bone.Count];
        public readonly Quaternion[] Turn = new Quaternion[(int)Bone.Count];
        public readonly Grasp[] Hands = new Grasp[2];
        readonly Vector3[] hand = new Vector3[2]; // where the hands are, seen from the hips (or the eyes), so that they never jump
        float step, amp, stretch, twist, leaning;
        Vector3 goal;
        bool begun;

        static readonly Vector3 up = Vector3.up;

        /// <summary>How far they are through their stride, for the bobbing of the eyes.</summary>
        public float Beat => step * Mathf.PI / Pace;
        public float Moving => amp;

        void Put(Bone bone, Vector3 at, Quaternion turn) { At[(int)bone] = at; Turn[(int)bone] = turn; }
        public Vector3 Of(Bone bone) => At[(int)bone];

        static Vector3 V(Vector2 p, float high = 0f) => new Vector3(p.x, high, p.y);

        /// <summary>Turned so that z goes along `ahead` and y as near to `top` as it can.</summary>
        public static Quaternion Aim(Vector3 ahead, Vector3 top)
        {
            if (ahead.sqrMagnitude < 1e-8f) ahead = Vector3.forward;
            if (Vector3.Cross(ahead, top).sqrMagnitude < 1e-8f) top = Mathf.Abs(ahead.normalized.y) < 0.9f ? up : Vector3.forward;
            return Quaternion.LookRotation(ahead, top);
        }

        /// <summary>What a closed hand holds runs across its palm and out at the thumb: where that is from the wrist, and how the torch lies in there.</summary>
        public static readonly Vector3 Palm = new Vector3(0f, -0.045f, 0.085f);
        public static readonly Quaternion TorchLies = Quaternion.LookRotation(Vector3.left, Vector3.up);

        /// <summary>Two bones from a towards c, bent to the side of `bend`. c comes back within reach.</summary>
        static Vector3 Bend(Vector3 a, ref Vector3 c, float first, float second, Vector3 bend, out Vector3 side)
        {
            var to = c - a;
            float far = Mathf.Clamp(to.magnitude, 0.12f, (first + second) * 0.995f);
            to = to.sqrMagnitude < 1e-6f ? Vector3.down : to.normalized;
            c = a + to * far;
            side = bend - to * Vector3.Dot(bend, to);
            side = side.sqrMagnitude < 1e-6f ? Vector3.Cross(to, Vector3.right).normalized : side.normalized;
            float along = (first * first - second * second + far * far) / (2f * far);
            return a + to * along + side * Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
        }

        float Quick(float k, float dt) => dt <= 0f || !begun ? 1f : 1f - Mathf.Exp(-k * dt);

        /// <summary>What a hand is up to, in the world.</summary>
        struct Want
        {
            public Vector3 At, Fingers, Back;
            public Grasp Grasp;
            public float Quick;
            public Want(Vector3 at, Vector3 fingers, Vector3 back, Grasp grasp, float quick) { At = at; Fingers = fingers; Back = back; Grasp = grasp; Quick = quick; }
        }

        /// <summary>One arm: from the shoulder to where the hand should be. from: what the hand is remembered from. loose: the shoulder comes along if it's too far, which only its owner may see.</summary>
        void Arm(int s, Vector3 shoulder, Vector3 from, Want w, Vector3 bend, bool loose, float dt)
        {
            hand[s] = Vector3.Lerp(hand[s], w.At - from, Quick(w.Quick, dt));
            var wrist = from + hand[s];
            if (loose)
            {
                var arm = wrist - shoulder;
                if (arm.magnitude > (Upper + Fore) * 0.96f) shoulder = wrist - arm.normalized * ((Upper + Fore) * 0.96f);
            }
            var elbow = Bend(shoulder, ref wrist, Upper, Fore, bend, out var outer);
            Put(s == 1 ? Bone.UpperArmR : Bone.UpperArmL, shoulder, Aim(elbow - shoulder, outer));
            Put(s == 1 ? Bone.ForearmR : Bone.ForearmL, elbow, Aim(wrist - elbow, outer));
            Put(s == 1 ? Bone.HandR : Bone.HandL, wrist, Aim((wrist - elbow).normalized + w.Fingers, w.Back));
            Hands[s] = w.Grasp;
        }

        void Leg(int s, Vector3 hip, Vector3 foot, Vector3 knee, Quaternion sole)
        {
            var bent = Bend(hip, ref foot, Thigh, Shin, knee, out var front);
            Put(s == 0 ? Bone.ThighL : Bone.ThighR, hip, Aim(bent - hip, front));
            Put(s == 0 ? Bone.ShinL : Bone.ShinR, bent, Aim(foot - bent, front));
            Put(s == 0 ? Bone.FootL : Bone.FootR, foot, sole);
        }

        // ---------------------------------------------------------------- the driver

        /// <summary>A place on the rim of the wheel: degrees round from the top.</summary>
        static Vector3 Rim(float round) => Car.Spots[Car.Horn].At + new Vector3(Mathf.Sin(round * Mathf.Deg2Rad) * 0.19f, Mathf.Cos(round * Mathf.Deg2Rad) * 0.19f * 0.94f, Mathf.Cos(round * Mathf.Deg2Rad) * 0.19f * 0.342f);
        static readonly Vector3 fromWheel = new Vector3(0f, 0.342f, -0.94f);

        /// <summary>Where the driver's hands want to be, before the car has gone anywhere. shoulder: where that arm begins.</summary>
        static Want DriverHand(CauseState s, CauseMood m, int k, Vector3 shoulder)
        {
            var d = s.Driver;
            float side = k == 0 ? -1f : 1f, t = s.Time, nerves = s.Phase == Phase.Search ? 1.2f - d.Nerve : s.Phase == Phase.Stop ? 0.25f + 0.5f * s.Suspicion : 0.05f;
            var shiver = new Vector3(Mathf.Sin(t * 43f + k), Mathf.Sin(t * 37f + k * 2f), Mathf.Sin(t * 31f)) * (0.0035f * nerves);
            // At rest: both on the wheel, innocent.
            float round = k == 0 ? -58f : 52f;
            var rim = Rim(round);
            var w = new Want(rim + fromWheel * 0.060f + new Vector3(0.02f * side, -0.050f, -0.02f) + shiver, new Vector3(-0.25f * side, 0.8f, 0.55f), fromWheel * 0.8f + Vector3.right * (0.5f * side), Grasp.Fist, 11f);
            if (k == 1 && d.Low < 0.5f && !d.Holding && s.Phase != Phase.Search) { w.At = Rim(24f) + fromWheel * 0.065f + new Vector3(0.02f, -0.055f, -0.02f) + shiver; }

            if (m.Touch < 0.6f && m.Touched >= 0) return Spot(k, m.Touched, shoulder, t, 1f, w, false);
            if (s.Outcome == 1)
                return new Want(shoulder + new Vector3(0.12f * side, 0.36f + 0.015f * Mathf.Sin(t * 9f + k), 0.20f), up, Vector3.back, Grasp.Open, 9f); // where I can see them
            if (s.Outcome == 2)
                return k == 0 && m.Over < 4f ? new Want(new Vector3(-1.02f, 1.24f + 0.05f * Mathf.Sin(t * 11f), 0.22f + 0.05f * Mathf.Sin(t * 11f)), new Vector3(-0.2f, 1f, 0f), Vector3.right, Grasp.Open, 8f) : w; // and a good night to you
            if (d.Startled > 0f)
                return new Want(shoulder + new Vector3(0.10f * side, 0.24f, 0.30f) + new Vector3(Mathf.Sin(t * 41f + k), Mathf.Sin(t * 47f), 0f) * 0.02f, up + Vector3.forward * 0.3f, Vector3.back, Grasp.Open, 26f);
            if (d.Flinching > 0f)
                return new Want(shoulder + new Vector3(-0.15f * side, 0.17f, 0.21f) + shiver * 5f, new Vector3(-0.35f * side, 1f, 0f), Vector3.forward, Grasp.Open, 22f); // hides behind their hands

            if (d.Doing == Job.Stash) return Spot(k, d.Which, shoulder, t, d.Progress, w, true);
            if (k == 1 && (d.Doing == Job.Take || d.Doing == Job.Back))
                return new Want(Car.Bag + new Vector3(-0.045f, 0.155f - 0.12f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(d.Progress)), -0.02f), new Vector3(0.35f, -1f, 0.25f), new Vector3(-0.3f, 0.3f, 1f), Grasp.Grip, 20f);
            if (d.Holding || d.Low > 0.3f)
            {
                var at = Vector3.Lerp(Car.Held, Car.Lap + up * 0.10f, d.Low);
                if (k == 1 && d.Holding) return new Want(at + new Vector3(0.060f, -0.012f, -0.075f), new Vector3(-0.55f, 0.1f, 0.8f), new Vector3(0.75f, 0.45f, -0.1f), Grasp.Grip, 18f);
                if (d.Low > 0.3f) return new Want(at + new Vector3(0.10f * side, 0.040f, -0.055f), new Vector3(-0.6f * side, 0f, 0.7f), up, Grasp.Open, 16f); // nothing to see here
            }
            if (k == 0 && m.Points < 1.3f)
            {
                var way = V(StopSim.Heading(s.Officer.AwayYaw));
                return new Want(shoulder + way * 0.42f + up * (0.10f + 0.02f * Mathf.Sin(t * 14f)) + Vector3.forward * 0.12f, way * 2f + up * 0.2f, up, Grasp.Open, 18f);
            }
            if (m.Shrug < 1.1f && s.Step != Step.Papers)
                return new Want(shoulder + new Vector3(0.13f * side, -0.05f + 0.05f * Mathf.Sin(Mathf.Clamp01(m.Shrug / 0.4f) * Mathf.PI * 0.5f), 0.34f), new Vector3(0.7f * side, 0.2f, 0.7f), Vector3.down, Grasp.Open, 13f);
            return w;
        }

        /// <summary>At one of the hiding spots: one hand to open it, the other to put something in.</summary>
        static Want Spot(int k, int which, Vector3 shoulder, float t, float progress, Want rest, bool goods)
        {
            var at = Car.Spots[which].At;
            bool other = at.x < 0.05f && at.x > -0.6f && at.z > 0f;
            if (k == 0 && !other && which != Car.Door || k == 1 && which == Car.Door && !goods) return rest;
            var to = at - shoulder;
            to = to.sqrMagnitude < 1e-6f ? Vector3.forward : to.normalized;
            var beside = Vector3.Cross(up, to).normalized;
            float busy = Mathf.Sin(t * 19f + k * 2f);
            if (k == 0) return new Want(at - to * 0.13f - beside * 0.09f + up * (0.02f + 0.012f * busy), to, up - to * 0.2f, Grasp.Grip, 15f);
            float near = goods ? Mathf.Clamp01(progress * 3f) : 1f;
            return new Want(Vector3.Lerp(Car.Held + new Vector3(0.06f, 0f, -0.08f), at - to * (0.115f - 0.03f * progress) + beside * 0.02f + new Vector3(0.008f * busy, 0.010f * Mathf.Sin(t * 23f), 0f), near), to, up - to * 0.2f, Grasp.Grip, 18f);
        }

        /// <summary>What they stretch for, or nothing.</summary>
        static bool Reaches(CauseState s, CauseMood m, out Vector3 at)
        {
            var d = s.Driver;
            at = Car.Held;
            if (s.Outcome != 0) return false;
            if (m.Touch < 0.6f && m.Touched >= 0) { at = Car.Spots[m.Touched].At; return true; }
            if (d.Doing == Job.Stash) { at = Car.Spots[d.Which].At; return true; }
            if (d.Doing == Job.Take || d.Doing == Job.Back) { at = Car.Bag + up * 0.10f; return true; }
            return false;
        }

        public void DriverBody(CauseState s, CauseMood m, float dt)
        {
            var d = s.Driver;
            float t = s.Time;
            bool reaches = Reaches(s, m, out var want);
            if (reaches) goal = Vector3.Lerp(goal, want, stretch < 0.05f ? 1f : Quick(12f, dt));
            stretch = Mathf.Lerp(stretch, reaches ? 1f : 0f, Quick(reaches ? 9f : 7f, dt));
            float yaw = Mathf.Clamp(d.Yaw, -100f, 150f), look = Mathf.Sign(yaw) * Mathf.Max(0f, Mathf.Abs(yaw) - 30f) * 0.42f;
            if (s.Outcome != 0) look = 0f;

            var hips = new Vector3(-0.38f, 0.605f, -0.035f);
            var bow = Quaternion.Euler(-7f, 0f, 0f) * up;
            // Leans towards what they reach for, and gets up from the seat if that isn't enough.
            var to = goal - hips;
            float need = Mathf.Max(0f, (goal - (hips + bow * Shoulder)).magnitude - 0.40f) * stretch;
            var top = Vector3.RotateTowards(bow, to.normalized, Mathf.Clamp(need * 1.9f, 0f, 0.95f), 0f);
            hips += to.normalized * Mathf.Clamp(need - 0.42f, 0f, 0.26f) + up * (0.10f * Mathf.Clamp01((need - 0.42f) * 4f));
            twist = Mathf.Lerp(twist, Mathf.Lerp(look, Mathf.Clamp(StopSim.Bearing(new Vector2(to.x, to.z)) * 0.55f, -50f, 80f), stretch), Quick(9f, dt));
            if (d.Startled > 0f) hips += up * (0.05f * Mathf.Sin(Mathf.Clamp01(d.Startled / Rules.StartleTime) * Mathf.PI));
            float sweat = s.Phase == Phase.Search && s.Outcome == 0 ? 1.1f - d.Nerve : 0f;
            var back = Aim(Quaternion.Euler(0f, twist, 0f) * Vector3.forward, top);
            back = Quaternion.LookRotation(Vector3.Cross(back * Vector3.right, top), top) * Quaternion.Euler(0f, 0f, 0.6f * Mathf.Sin(t * 1.1f) + sweat * Mathf.Sin(t * 33f));
            if (d.Flinching > 0f && s.Outcome == 0) back = back * Quaternion.Euler(14f, 0f, 3f * Mathf.Sin(t * 27f));
            Put(Bone.Torso, hips, back);
            var neck = hips + back * new Vector3(0f, Neck, 0.005f);
            float face = s.Outcome != 0 ? -38f : twist + Mathf.Clamp(Mathf.DeltaAngle(twist, d.Yaw), -84f, 84f), nod = s.Outcome != 0 ? 4f : Mathf.Clamp(d.Pitch, -48f, 40f) * 0.85f;
            if (d.Flinching > 0f && s.Outcome == 0) nod = -30f;
            Put(Bone.Head, neck, Quaternion.Euler(-nod + 1.5f * Mathf.Sin(t * 1.4f), face, 0f));
            Legs(s, hips, back);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f;
                var shoulder = hips + back * new Vector3(Wide * side, Shoulder, 0f);
                Arm(k, shoulder, hips, DriverHand(s, m, k, shoulder), new Vector3(0.55f * side, -1f, -0.25f), false, dt);
            }
            Move(m);
            begun = true;
        }

        /// <summary>The driver's, with one foot that can't keep still.</summary>
        void Legs(CauseState s, Vector3 hips, Quaternion back)
        {
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f, tap = k == 1 ? 10f * Mathf.Max(0f, Mathf.Sin(s.Time * 9f)) * (s.Phase == Phase.Rig ? 0f : 1f) : 0f;
                Leg(k, hips + back * new Vector3(Hips * side, 0f, 0f), new Vector3(-0.38f + (k == 0 ? -0.15f : 0.10f), 0.435f, 0.72f), up + Vector3.right * (0.32f * side), Quaternion.Euler(-28f + tap, 8f * side, 0f));
            }
        }

        /// <summary>Everything goes where the car has gone.</summary>
        void Move(CauseMood m)
        {
            if (m.Car.sqrMagnitude < 1e-8f && Quaternion.Angle(m.CarTurn, Quaternion.identity) < 0.01f) return;
            for (int i = 0; i < At.Length; i++) { At[i] = m.Car + m.CarTurn * At[i]; Turn[i] = m.CarTurn * Turn[i]; }
        }

        /// <summary>Their arms and lap as they see them. eye, turn: the camera, which looks wherever it likes: the shoulders only go some of the way with it.</summary>
        public void DriverArms(CauseState s, CauseMood m, Vector3 eye, Quaternion turn, float dt)
        {
            var hips = new Vector3(-0.38f, 0.605f, -0.055f);
            Put(Bone.Torso, hips, Quaternion.Euler(-9f, 0f, 0f));
            Legs(s, hips, Quaternion.Euler(-7f, 0f, 0f));
            var f = turn * Vector3.forward;
            twist = Mathf.LerpAngle(twist, StopSim.Bearing(new Vector2(f.x, f.z)) * 0.75f, Quick(12f, dt));
            var chest = Quaternion.Euler(0f, twist, 0f);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f;
                var shoulder = eye + chest * new Vector3(0.21f * side, -0.30f, -0.09f);
                Arm(k, shoulder, Car.Eye, DriverHand(s, m, k, shoulder), chest * new Vector3(0.65f * side, -1f, -0.2f), true, dt);
            }
            Move(m);
            begun = true;
        }

        // ---------------------------------------------------------------- the officer

        /// <summary>
        /// Where the officer's hands want to be. eye, turn: their eyes and which way those look; the torch is in the left one.
        /// own: as they see it themselves, where things have to be held a bit higher to be seen at all.
        /// </summary>
        static Want OfficerHand(CauseState s, CauseMood m, int k, Vector3 eye, Quaternion turn, bool own, float amp, float beat)
        {
            var o = s.Officer;
            float side = k == 0 ? -1f : 1f, t = s.Time, phase = beat + (k == 0 ? 0f : Mathf.PI), sway = amp * Mathf.Cos(phase);
            Vector3 f = turn * Vector3.forward, r = turn * Vector3.right, top = turn * up;
            Vector3 L(float x, float y, float z) => eye + r * x + top * y + f * z;
            var flat = V(StopSim.Heading(o.Yaw));
            var rest = new Want(own ? L(0.27f * side, -0.37f, 0.36f) + f * (0.09f * sway) + top * (0.02f * Mathf.Sin(t * 1.7f)) : eye + Vector3.Cross(up, flat) * (0.30f * side) + up * -0.70f + flat * (0.06f + 0.22f * sway), own ? f * 0.6f : flat * 0.4f - up * 0.6f, own ? top * 0.6f + r * (0.8f * side) : r * side, Grasp.Grip, 13f);

            if (s.Outcome == 2)
                return k == 1 ? new Want(L(0.10f, 0.13f + 0.015f * Mathf.Sin(t * 13f), 0.02f), -r + top * 0.5f, up, Grasp.Open, 7f) : rest; // scratches their head
            if (s.Outcome == 1)
                return k == 1 ? new Want(L(0.20f, 0.05f + 0.03f * Mathf.Sin(t * 6f), 0.36f), top + f * 0.3f, r, Grasp.Grip, 8f) : Torch(L(-0.24f, -0.24f, 0.34f), f, r, top);

            if (m.Types > 0.5f)
                return new Want(m.Cruiser + new Vector3(-1.10f, 1.165f + 0.014f * Mathf.Abs(Mathf.Sin(t * 13f + k * 1.7f)), 0.25f - 0.07f * side), new Vector3(1f, -0.25f, 0f), up, Grasp.Open, 16f);
            bool search = s.Phase == Phase.Search && o.Progress > 0f && o.Aim >= 0;
            if (k == 1)
            {
                if (o.SlapAgo < 0.42f) return new Want(new Vector3(Mathf.Clamp(o.At.x, -0.62f, 0.62f), 1.575f + 0.16f * Mathf.Clamp01((o.SlapAgo - 0.10f) * 5f), Mathf.Clamp(o.At.y, -1.9f, 0.5f)) - flat * 0.06f, flat, up, Grasp.Open, 34f);
                if (search)
                {
                    var at = Car.Spots[o.Aim].At;
                    var to = (at - (eye - up * 0.25f)).normalized;
                    bool bar = s.Tool == Tool.Crowbar;
                    var pull = new Vector3(Mathf.Sin(t * 17f), Mathf.Sin(t * 21f + 1f), 0f) * (bar ? 0.022f : 0.012f);
                    return new Want(at - to * (bar ? 0.30f : 0.13f) + pull, to, up - to * 0.2f, bar ? Grasp.Fist : Grasp.Grip, 16f);
                }
                if (s.Trouble == Nuisance.Radio) return new Want(L(-0.07f, -0.17f, 0.17f), -r * 0.8f + top * 0.6f, f, Grasp.Fist, 13f);
                if (s.Trouble == Nuisance.Truck && s.TroubleFor > Rules.HornTime) return new Want(L(0.13f, 0.03f, 0.24f), -r + top * 0.25f, f, Grasp.Open, 17f);
                if (s.Trouble == Nuisance.Siren && o.Progress > 0f) return s.Tool == Tool.Headset ? new Want(L(0.11f, -0.02f, 0.02f), top - r * 0.3f, r, Grasp.Fist, 14f) : new Want(m.Cruiser + new Vector3(-1.02f, 1.24f, 0.42f), Vector3.right, up, Grasp.Fist, 14f);
                if (s.Reach == Reach.Hat) return new Want(L(0.10f, -0.40f, 0.42f), f - top * 0.5f, up, Grasp.Open, 12f);
                if (m.Note > 0.5f)
                {
                    float writes = s.Step == Step.Write && !s.Interrupted ? 1f : 0.12f;
                    return new Want(L(0.075f + 0.022f * writes * Mathf.Sin(t * 7f), -0.215f + 0.006f * Mathf.Sin(t * 29f) * writes, 0.27f), -r * 0.7f + f * 0.7f, top - f * 0.2f + r * 0.4f, Grasp.Grip, 13f);
                }
                if (s.Phase == Phase.Search && s.Tool == Tool.Crowbar) return new Want(L(0.27f, -0.27f, 0.34f), f * 0.4f - r * 0.5f + top * 0.3f, r * 0.8f + top * 0.3f, Grasp.Fist, 13f);
                return rest;
            }
            if (s.Phase == Phase.Rig) return rest;
            if (m.Note > 0.5f) return new Want(L(-0.085f, -0.275f, 0.235f), f * 0.8f + r * 0.6f, -top, Grasp.Open, 13f);
            if (s.Trouble == Nuisance.Radio) return Torch(L(-0.30f, -0.42f, 0.26f), f, r, top);
            if (search) return Torch(L(-0.21f, -0.10f, 0.26f), f, r, top);
            var held = Torch(own ? L(-0.25f, -0.20f - 0.008f * amp * Mathf.Abs(Mathf.Sin(beat)), 0.38f) : L(-0.27f, -0.17f, 0.26f), f, r, top);
            return held;
        }

        static Want Torch(Vector3 at, Vector3 f, Vector3 r, Vector3 top) => new Want(at, (r * 0.95f + top * 0.3f) * 8f, -top, Grasp.Grip, 20f);

        void Stride(Vector2 going, float dt)
        {
            float speed = going.magnitude;
            step += speed * dt;
            amp = Mathf.Lerp(amp, Mathf.Clamp01(speed / Rules.WalkSpeed), Quick(10f, dt));
        }

        public void OfficerBody(CauseState s, CauseMood m, float dt)
        {
            var o = s.Officer;
            Stride(s.Outcome == 0 ? o.Going : Vector2.zero, dt);
            float t = s.Time, side = Mathf.Sign(o.At.x), lean = s.Outcome != 0 ? 0f : Mathf.Clamp01(o.Lean.magnitude / Rules.LeanReach);
            leaning = Mathf.Lerp(leaning, lean, Quick(14f, dt));
            float yaw = o.Yaw, pitch = o.Pitch;
            if (s.Outcome != 0) { yaw = StopSim.Bearing(s.Outcome == 2 ? new Vector2(m.Car.x, m.Car.z) - o.At - m.Aside : new Vector2(-0.3f, 0.2f) - o.At); pitch = s.Outcome == 2 ? 0f : -8f; }
            var at = V(o.At + m.Aside);
            // Leaning in, they face the car whichever way they look.
            float stands = Mathf.LerpAngle(yaw, side > 0f ? -90f : 90f, leaning), duck = s.Outcome != 0 ? 0f : Mathf.Lerp(o.Low, 0.18f, leaning);
            Vector3 f = Quaternion.Euler(0f, stands, 0f) * Vector3.forward, r = Vector3.Cross(up, f);
            var going = V(o.Going);
            going = going.sqrMagnitude > 0.01f ? going.normalized : f;
            float bow = 3f + 6f * amp * Vector3.Dot(going, f) + 16f * duck + 14f * m.Types + 8f * m.Note;
            var hips = at + up * (Hip - 0.03f - 0.04f * amp + 0.03f * amp * Mathf.Cos(Beat * 2f) - 0.40f * duck);
            var back = Quaternion.Euler(bow, stands + 6f * amp * Mathf.Cos(Beat), 0f);
            if (leaning > 0.01f)
            {
                // The head goes in at the window, the rest follows as well as it can.
                var turn = Quaternion.Euler(-pitch, yaw, 0f);
                var neck_ = new Vector3(o.At.x + o.Lean.x, o.EyeHigh, o.At.y + o.Lean.y) - turn * EyesFrom;
                var top = (neck_ - hips).normalized;
                var bent = Quaternion.LookRotation(Vector3.Cross(r, top), top);
                hips = Vector3.Lerp(hips, neck_ - top * Neck, leaning);
                back = Quaternion.Slerp(back, bent, leaning);
            }
            Put(Bone.Torso, hips, back);
            var neck = hips + back * new Vector3(0f, Neck, 0.005f);
            var look = Quaternion.Euler(-Mathf.Clamp(pitch, -55f, 55f) * 0.9f, yaw, s.Trouble == Nuisance.Radio ? -12f : 0f);
            Put(Bone.Head, neck, look);
            var eye = neck + look * EyesFrom;
            var gaze = Quaternion.Euler(-Mathf.Clamp(pitch, -60f, 60f), yaw, 0f);
            for (int k = 0; k < 2; k++)
            {
                float sideways = k == 0 ? -1f : 1f, phase = Beat + (k == 0 ? 0f : Mathf.PI);
                var hip = hips + back * new Vector3(Hips * sideways, 0f, 0f);
                var foot = at + r * ((Hips + 0.03f + 0.05f * duck) * sideways) + up * (Ankle + 0.20f * amp * Mathf.Max(0f, Mathf.Sin(phase))) - going * (Pace * 0.42f * amp * Mathf.Cos(phase)) + f * (0.12f * duck * sideways - 0.10f * leaning * k);
                Leg(k, hip, foot, f + r * ((0.12f + 0.3f * duck) * sideways), Quaternion.Euler(24f * amp * Mathf.Max(0f, Mathf.Sin(phase - 0.6f)), stands + 8f * sideways, 0f));
                var shoulder = hips + back * new Vector3(Wide * sideways, Shoulder, 0f);
                Arm(k, shoulder, hips, OfficerHand(s, m, k, eye, gaze, false, amp, Beat), -f * 0.6f + r * (0.8f * sideways) - up * 0.7f, false, dt);
            }
            begun = true;
        }

        /// <summary>Their arms as they see them.</summary>
        public void OfficerArms(CauseState s, CauseMood m, Vector3 eye, Quaternion turn, float dt)
        {
            Stride(s.Officer.Going, dt);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f;
                Arm(k, eye + turn * new Vector3(0.23f * side, -0.33f, -0.07f), eye, OfficerHand(s, m, k, eye, turn, true, amp, Beat), turn * new Vector3(0.75f * side, -1f, -0.2f), true, dt);
            }
            begun = true;
        }
    }
}
