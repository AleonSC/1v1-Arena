using TrafficStop.Sim;
using UnityEngine;

namespace TrafficStop
{
    public enum Bone { Torso, Head, HandL, HandR, ThighL, ThighR, ShinL, ShinR, FootL, FootR, Count }
    /// <summary>Which of the modelled hands to show: POSES in Art/ProbableCause/people.py, in the same order.</summary>
    public enum Grasp { Open, Grip, Fist, Point, Wave, Pinch, Count }

    /// <summary>What a pose has to know that isn't in the state: how long ago something happened, in seconds, and where the car is.</summary>
    public sealed class CauseMood
    {
        /// <summary>Since the driver shrugged, pointed out of the window, was made to jump, had a spot in their hands that they chose; and since it was all over.</summary>
        public float Shrug = 9f, Points = 9f, Over;
        /// <summary>The officer has their notebook out; types at the cruiser; waves something off.</summary>
        public float Note, Types;
        public Vector3 Car, Cruiser;
        public Quaternion CarTurn = Quaternion.identity;
        /// <summary>The officer had to step out of the way.</summary>
        public Vector2 Aside;
    }

    /// <summary>
    /// How the driver sits, fumbles and sweats, and how the officer walks, leans in and writes things down: where every part of a body
    /// goes, and the hands that players see of themselves. Nobody has arms. To animate a hand, say where it should be, which way its
    /// fingers and its back point and which grasp it has (DriverHand, OfficerHand): Float takes it there. Parts are measured in
    /// Art/ProbableCause/people.py.
    /// </summary>
    public sealed class CausePose
    {
        const float Thigh = 0.42f, Shin = 0.42f, Hip = 0.93f, Shoulder = 0.43f, Wide = 0.215f, Neck = 0.525f, Hips = 0.095f, Ankle = 0.09f, Pace = 0.82f;
        /// <summary>From the joint of the head to between the eyes.</summary>
        static readonly Vector3 EyesFrom = new Vector3(0f, 0.142f, 0.112f);

        public readonly Vector3[] At = new Vector3[(int)Bone.Count];
        public readonly Quaternion[] Turn = new Quaternion[(int)Bone.Count];
        public readonly Grasp[] Hands = new Grasp[2];
        /// <summary>How much bigger than they are the hands look: they pop when they change their grasp.</summary>
        public readonly float[] Size = { 1f, 1f };
        readonly Vector3[] hand = new Vector3[2], drift = new Vector3[2]; // where the hands are, seen from the hips (or the eyes), and how fast they go
        readonly Quaternion[] lies = { Quaternion.identity, Quaternion.identity };
        readonly Vector3[] shove = new Vector3[2]; // how far they are kept off things
        readonly float[] pop = new float[2];
        readonly bool[] along = new bool[2]; // they go where their owner looks
        Quaternion gazed = Quaternion.identity;
        Vector3 lower, upper; // how far the hips and the neck are kept out of things
        float pane, nod; // where along the car they lean in, and hold their head
        bool rear; // at the window behind the post
        readonly CauseRoom.Around around = new CauseRoom.Around();
        int open = -1; // the hiding spot that they are at, whose lid is in the way
        float step, amp, stretch, twist, leaning, across, away, faces, aside, hover;
        Vector3 goal;
        bool begun;

        static readonly Vector3 up = Vector3.up;

        /// <summary>How far they are through their stride, for the bobbing of the eyes.</summary>
        public float Beat => step * Mathf.PI / Pace;
        public float Moving => amp;
        /// <summary>How far they are in at a window, from 0 to 1.</summary>
        public float Leaning => leaning;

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
        public static readonly Vector3 Palm = new Vector3(0f, -0.052f, 0.108f);
        public static readonly Quaternion TorchLies = Quaternion.LookRotation(Vector3.left, Vector3.up);

        /// <summary>And the crowbar: the same way as a hammer, so that its end isn't in the cuff.</summary>
        public static readonly Vector3 BarLies = new Vector3(-0.75f, 0f, 0.66f);

        /// <summary>The middle of a package that is held; the tip of the pointing finger; the middle of a flat hand. All from the wrist.</summary>
        public static readonly Vector3 Pack = new Vector3(-0.026f, -0.078f, 0.118f), Fingertip = new Vector3(-0.043f, 0f, 0.225f), Flat = new Vector3(0f, -0.03f, 0.075f);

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
            /// <summary>It's meant to be on something. Otherwise it keeps clear of the car, and hovers.</summary>
            public bool Touches;
            /// <summary>There's a torch in it, which sticks out at both ends.</summary>
            public bool Torch;
            public Want(Vector3 at, Vector3 fingers, Vector3 back, Grasp grasp, float quick) { At = at; Fingers = fingers; Back = back; Grasp = grasp; Quick = quick; Touches = Torch = false; }
            /// <summary>The same, but `part` of the hand is where its wrist would have been.</summary>
            public Want By(Vector3 part) { At -= Aim(Fingers, Back) * part; return this; }
            public Want On() { Touches = true; return this; }
        }

        /// <summary>
        /// Takes a hand to where it should be: it swings there like something on a spring, goes a little too far, trails its fingers and
        /// pops when it changes its grasp. from: what the hand is remembered from. loose: as fast as it likes, which only its owner sees.
        /// car: whether that is in the way.
        /// </summary>
        void Float(int s, Vector3 from, Want w, bool loose, bool car, float dt)
        {
            var to = w.At - from;
            bool still = dt <= 0f || !begun;
            along[s] = loose && !w.Touches;
            if (!w.Touches && !w.Torch)
            {
                float t = hover + s * 2.1f;
                to += new Vector3(0.004f * Mathf.Sin(t * 1.3f), 0.008f * Mathf.Sin(t * 2.1f), 0.003f * Mathf.Sin(t * 1.7f + 1f));
            }
            if (still) { hand[s] = to; drift[s] = Vector3.zero; }
            else
            {
                float pull = 1.9f * w.Quick, much = w.Touches || w.Torch ? 0.86f : 0.60f, most = loose ? 30f : 0.5f * w.Quick;
                for (float rest = Mathf.Min(dt, 0.1f); rest > 1e-5f; rest -= 1f / 240f)
                {
                    float h = Mathf.Min(rest, 1f / 240f);
                    drift[s] = Vector3.ClampMagnitude(drift[s] + ((to - hand[s]) * (pull * pull) - drift[s] * (2f * much * pull)) * h, most);
                    hand[s] += drift[s] * h;
                }
            }
            var turn = Aim(w.Fingers, w.Back);
            lies[s] = still ? turn : Quaternion.Slerp(lies[s], turn, Quick(1.2f * w.Quick, dt));
            turn = lies[s];
            if (!w.Torch)
            {
                // The wrist leads, and the fingers come after it.
                var fingers = turn * Vector3.forward;
                var trails = drift[s] - fingers * Vector3.Dot(drift[s], fingers);
                float fast = trails.magnitude;
                if (fast > 0.05f) turn = Quaternion.AngleAxis((w.Touches ? 10f : 26f) * (1f - Mathf.Exp(-0.8f * (fast - 0.05f))), Vector3.Cross(fingers, -trails)) * turn;
            }

            Vector3 free = from + hand[s], wrist = free;
            Vector3 palm = turn * new Vector3(0f, -0.005f, 0.10f), points = turn * Vector3.right;
            var room = Mathf.Abs(from.x) > Car.HalfWide + 0.06f ? CauseRoom.Hull : CauseRoom.Cabin;
            for (int n = 0; n < 3; n++)
            {
                var last = wrist;
                wrist = around.Off(wrist, w.Torch ? 0.085f : 0.055f);
                if (w.Torch)
                {
                    // It sticks out at both ends, and one of them is near their chest.
                    var tail = wrist + turn * Palm - points * 0.15f;
                    wrist += around.Off(tail, 0.035f) - tail;
                }
                else if (!w.Touches) wrist += around.Off(wrist + palm, 0.050f) - (wrist + palm);
                // Through a door is worse than against their chest.
                if (car && !w.Touches) { wrist += room.Out(wrist, w.Torch ? 0.075f : 0.060f); wrist += room.Out(wrist + palm, 0.055f); }
                if ((wrist - last).sqrMagnitude < 1e-6f) break;
            }
            // The way out of something can change all at once, but no hand does.
            shove[s] = Vector3.Lerp(shove[s], wrist - free, Quick(18f, dt));
            wrist = free + shove[s];
            if (w.Torch) { palm = wrist + turn * Palm; around.Add(palm - points * 0.15f, palm + points * 0.15f, 0.022f, 0.030f); }

            if (Hands[s] != w.Grasp) pop[s] = still ? 0f : 1f;
            pop[s] = Mathf.MoveTowards(pop[s], 0f, dt * 5.5f);
            Size[s] = 1f + 0.16f * Mathf.Sin(Mathf.PI * pop[s] * pop[s]);
            Hands[s] = w.Grasp;
            Put(s == 1 ? Bone.HandR : Bone.HandL, wrist, turn);
        }

        // ---------------------------------------------------------------- bodies

        /// <summary>A trunk as a few balls: where they are from the hips, and how big. The last four are the shoulders.</summary>
        static readonly Vector4[] trunk =
        {
            new Vector4(-0.04f, 0f, 0f, 0.115f), new Vector4(0.04f, 0f, 0f, 0.115f), new Vector4(-0.035f, 0.13f, 0.035f, 0.138f), new Vector4(0.035f, 0.13f, 0.035f, 0.138f),
            new Vector4(-0.050f, 0.28f, 0.005f, 0.120f), new Vector4(0.050f, 0.28f, 0.005f, 0.120f), new Vector4(-0.05f, 0.42f, 0f, 0.085f), new Vector4(0.05f, 0.42f, 0f, 0.085f), new Vector4(-0.13f, 0.42f, 0f, 0.085f), new Vector4(0.13f, 0.42f, 0f, 0.085f),
        };
        /// <summary>And a head, from its joint.</summary>
        static readonly Vector4[] skull = { new Vector4(0f, 0.160f, -0.012f, 0.136f), new Vector4(0f, 0.052f, 0.026f, 0.105f) };

        /// <summary>A trunk along `top`, turned to look to `yaw`.</summary>
        static Quaternion Trunk(Vector3 top, float yaw)
        {
            var right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            return Quaternion.LookRotation(Vector3.Cross(right, top), top);
        }

        /// <summary>Moves a trunk and its head to where they fit. give: how easily the hips move, next to the shoulders.</summary>
        void Fit(CauseRoom room, ref Vector3 hips, ref Vector3 top, float yaw, Quaternion look, float give, float dt)
        {
            Vector3 low = hips, high = hips + top * Neck;
            Squeeze(room, ref hips, ref top, yaw, look, give);
            // No faster than a body goes, whichever way out it was.
            lower = Vector3.Lerp(lower, hips - low, Quick(16f, dt));
            upper = Vector3.Lerp(upper, hips + top * Neck - high, Quick(16f, dt));
            hips = low + lower;
            top = (high + upper - hips).normalized;
        }

        static void Squeeze(CauseRoom room, ref Vector3 hips, ref Vector3 top, float yaw, Quaternion look, float give)
        {
            for (int n = 0; n < 5; n++)
            {
                bool free = true;
                for (int i = 0; i < trunk.Length + skull.Length; i++)
                {
                    bool body = i < trunk.Length;
                    var q = body ? trunk[i] : skull[i - trunk.Length];
                    var neck = hips + top * Neck;
                    var push = room.Out(body ? hips + Trunk(top, yaw) * (Vector3)q : neck + look * (Vector3)q, q.w);
                    if (push.sqrMagnitude < 1e-7f) continue;
                    free = false;
                    float t = body ? Mathf.Clamp01(q.y / Neck) : 1f, low = (1f - t) * give, by = 1f / (low * (1f - t) + t * t);
                    neck += push * (t * by); hips += push * (low * by);
                    top = (neck - hips).normalized;
                }
                if (free) return;
            }
        }

        /// <summary>What of themselves their hands have to stay out of.</summary>
        void Flesh(Vector3 hips, Quaternion back, bool head)
        {
            around.Clear();
            Vector3 L(float x, float y, float z) => hips + back * new Vector3(x, y, z);
            around.Add(L(-0.045f, 0.02f, 0f), L(0.045f, 0.02f, 0f), 0.120f, 0.120f);
            around.Add(L(-0.035f, 0.14f, 0.035f), L(0.035f, 0.14f, 0.035f), 0.140f, 0.140f);
            around.Add(L(-0.055f, 0.30f, 0.010f), L(0.055f, 0.30f, 0.010f), 0.118f, 0.118f);
            if (head) around.Add(Of(Bone.Head) + Turn[(int)Bone.Head] * new Vector3(0f, 0.04f, 0.035f), Of(Bone.Head) + Turn[(int)Bone.Head] * new Vector3(0f, 0.165f, -0.005f), 0.105f, 0.128f);
            for (int k = 0; k < 2; k++)
            {
                Vector3 hip = Of(k == 0 ? Bone.ThighL : Bone.ThighR), knee = Of(k == 0 ? Bone.ShinL : Bone.ShinR), foot = Of(k == 0 ? Bone.FootL : Bone.FootR);
                around.Add(hip, knee, 0.098f, 0.074f); around.Add(knee, foot, 0.070f, 0.058f);
            }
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
        /// <summary>A hand over it there, turned so that its owner sees the back of it and not just a cuff.</summary>
        static Want Steers(float round, Vector3 off)
        {
            var outer = (Rim(round) - Car.Spots[Car.Horn].At).normalized;
            return new Want(Rim(round) + off, outer - fromWheel * 0.42f + up * 0.35f, fromWheel + outer * 0.4f, Grasp.Fist, 11f).By(new Vector3(0f, -0.040f, 0.100f)).On();
        }

        /// <summary>Where the driver's hands want to be, before the car has gone anywhere. shoulder: where that arm would begin.</summary>
        static Want DriverHand(CauseState s, CauseMood m, int k, Vector3 shoulder)
        {
            var d = s.Driver;
            float side = k == 0 ? -1f : 1f, t = s.Time, nerves = s.Phase == Phase.Look ? 1.2f - d.Nerve : s.Phase == Phase.Stop ? 0.25f + 0.5f * s.Suspicion : 0.05f;
            var shiver = new Vector3(Mathf.Sin(t * 43f + k), Mathf.Sin(t * 37f + k * 2f), Mathf.Sin(t * 31f)) * (0.0035f * nerves);
            // At rest: both on the wheel, innocent.
            var w = Steers(k == 0 ? -58f : d.Low < 0.5f && !d.Holding && s.Phase != Phase.Look ? 26f : 52f, shiver);

            if (s.Outcome == 1)
                return new Want(shoulder + new Vector3(0.14f * side, 0.10f + 0.018f * Mathf.Sin(t * 9f + k), 0.27f), up + new Vector3(0.25f * side, 0f, 0.3f), Vector3.back, Grasp.Wave, 9f); // where I can see them
            if (s.Outcome == 2)
                return k == 0 && m.Over < 4f ? new Want(new Vector3(-1.10f, 1.20f + 0.02f * Mathf.Sin(t * 11f), 0.24f), new Vector3(-0.2f, 1f, 0.55f * Mathf.Sin(t * 11f)), Vector3.right, Grasp.Wave, 12f) : w; // and a good night to you
            if (d.Startled > 0f)
                return new Want(shoulder + new Vector3(0.12f * side, 0.10f, 0.32f) + new Vector3(Mathf.Sin(t * 41f + k), Mathf.Sin(t * 47f), 0f) * 0.02f, up + new Vector3(0.3f * side, 0f, 0.3f), Vector3.back, Grasp.Wave, 26f);
            if (d.Flinching > 0f)
                return new Want(shoulder + new Vector3(-0.10f * side, 0.09f, 0.30f) + shiver * 5f, new Vector3(-0.30f * side, 1f, 0f), Vector3.forward, Grasp.Open, 22f); // hides behind their hands

            int spot = Busy(s);
            if (spot >= 0) return Spot(k, spot, shoulder, t, d.Progress, w, d.Doing == Job.Stash);
            if (d.Doing == Job.Take)
            {
                // The left hand gets what lies on its side of the wheel, the right one everything else.
                var at = StopSim.Place(d.Which);
                float down = Mathf.Clamp01(d.Progress * 1.6f);
                if (k == (at.x < -0.5f ? 0 : 1)) return new Want(at + up * (0.09f * (1f - down)), new Vector3(-0.2f * side, -0.8f, 0.6f), new Vector3(0.2f * side, 0.6f, 0.8f), down < 0.5f ? Grasp.Wave : Grasp.Grip, 20f).By(new Vector3(-0.01f, -0.055f, 0.125f)).On();
            }
            else if (d.Doing == Job.Throw && k == 1)
            {
                // On the flat of their hand, back a little, and out with it.
                float swing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, d.Progress));
                return new Want(Vector3.Lerp(new Vector3(-0.06f, 1.06f, 0.24f), Car.FarWindow + new Vector3(-0.34f, 0.05f, -0.02f), swing), new Vector3(0.75f, 0.15f + 0.25f * swing, 0.55f - 0.5f * swing), new Vector3(0.35f * swing, -1f, -0.1f), swing > 0.93f ? Grasp.Wave : Grasp.Grip, 22f);
            }
            if (d.Holding || d.Low > 0.3f)
            {
                var at = Vector3.Lerp(Car.Held, Car.Lap + new Vector3(0f, 0.19f, 0.05f), d.Low); // on top of their legs
                if (k == 1 && d.Holding) return new Want(at, new Vector3(-0.45f, 0.2f, 0.85f), new Vector3(0.55f, -0.75f, -0.1f), Grasp.Grip, 18f).By(Pack);
                if (d.Low > 0.3f) return new Want(at + new Vector3((d.Holding ? 0.01f : 0.045f) * side, d.Holding ? 0.075f : 0.030f, 0f), new Vector3(-0.6f * side, 0f, 0.7f), up, Grasp.Open, 16f).By(Flat); // nothing to see here
            }
            var way = V(StopSim.Heading(s.Officer.AwayYaw));
            if (m.Points < 1.3f && k == (way.x > 0.2f && !d.Holding ? 1 : 0))
            {
                return new Want(shoulder + way * 0.42f + up * (0.10f + 0.02f * Mathf.Sin(t * 14f)) + Vector3.forward * (k == 0 ? 0.12f : 0.25f), way * 2f + up * 0.2f, up, Grasp.Point, 18f);
            }
            if (m.Shrug < 1.1f && s.Step != Step.Papers)
                return new Want(shoulder + new Vector3(0.13f * side, -0.05f + 0.05f * Mathf.Sin(Mathf.Clamp01(m.Shrug / 0.4f) * Mathf.PI * 0.5f), 0.34f), new Vector3(0.7f * side, 0.2f, 0.7f), Vector3.down, Grasp.Wave, 13f);
            return w;
        }

        /// <summary>The way a hand goes into each of the hiding spots, once that is open; none: straight on from the shoulder, and a bit from below.</summary>
        static readonly Vector3[] into =
        {
            new Vector3(0f, 0.8f, 0.5f), Vector3.zero, new Vector3(0f, -0.30f, 1f), new Vector3(0f, -0.10f, 1f), Vector3.zero, new Vector3(0f, 1f, 0.1f), new Vector3(0f, -1f, -0.15f), new Vector3(-0.15f, -1f, 0f),
            new Vector3(0f, -0.05f, -1f), new Vector3(0f, -0.05f, -1f), Vector3.zero, Vector3.zero, new Vector3(0f, -1f, 0f), new Vector3(0.15f, -1f, 0f), new Vector3(0f, -1f, -0.1f), Vector3.zero,
        };
        /// <summary>And how far from its middle the wrist stays.</summary>
        static readonly float[] stops = { 0.16f, 0.20f, 0.25f, 0.16f, 0.145f, 0.15f, 0.17f, 0.18f, 0.20f, 0.20f, 0.16f, 0.16f, 0.26f, 0.18f, 0.19f, 0.16f };

        /// <summary>Where hands go in there. Doors are only just thicker than a hand, and nothing should come out on the other side.</summary>
        static Vector3 In(int which)
        {
            var at = Car.Spots[which].At;
            return which == Car.Door || which == Car.OtherDoor ? at - Vector3.right * (0.05f * Mathf.Sign(at.x)) : at;
        }

        static Vector3 Into(int which, Vector3 shoulder)
        {
            if (into[which] != Vector3.zero) return into[which].normalized;
            var to = Car.Spots[which].At - shoulder;
            return to.sqrMagnitude < 1e-6f ? Vector3.forward : (to.normalized + up * 0.45f).normalized;
        }

        /// <summary>At one of the hiding spots: one hand to open it, the other to put something in.</summary>
        static Want Spot(int k, int which, Vector3 shoulder, float t, float progress, Want rest, bool goods)
        {
            bool other = which == Car.Visor || which == Car.Horn || which == Car.Dome || which == Car.Mirror; // the left hand gets there too
            if (k == 0 && !other && which != Car.Door || k == 1 && which == Car.Door && !goods) return rest;
            Vector3 at = In(which) + (goods && which == Car.Door ? Vector3.right * 0.045f : Vector3.zero), to = Into(which, shoulder), back = Mathf.Abs(to.y) > 0.7f ? Vector3.back * Mathf.Sign(to.y) : up - to * 0.2f;
            var beside = which == Car.Door ? Vector3.back : Mathf.Abs(to.y) > 0.7f ? Vector3.right : Vector3.Cross(up, to).normalized;
            float busy = Mathf.Sin(t * 19f + k * 2f), stop = stops[which];
            if (k == 0) return new Want(at - to * (stop + 0.015f) - beside * (which == Car.Door ? 0.14f : 0.09f) + up * (0.02f + 0.012f * busy), to * 2f, back, Grasp.Grip, 15f).On();
            float near = goods ? Mathf.Clamp01(progress * 3f) : 1f;
            return new Want(Vector3.Lerp(Car.Held + new Vector3(0.06f, 0f, -0.08f), at - to * (stop - 0.03f * progress) + beside * 0.02f + new Vector3(0.008f * busy, 0.010f * Mathf.Sin(t * 23f), 0f), near), to * 2f, back, Grasp.Grip, 18f).On();
        }

        /// <summary>The hiding spot the driver is at, or -1.</summary>
        static int Busy(CauseState s) => s.Driver.Doing != Job.None && s.Driver.Which < StopSim.LooseAim ? s.Driver.Which : -1;

        /// <summary>What they stretch for, or nothing.</summary>
        static bool Reaches(CauseState s, out Vector3 at)
        {
            var d = s.Driver;
            at = Car.Held;
            if (s.Outcome != 0) return false;
            int which = Busy(s);
            if (which >= 0) { at = Car.Spots[which].At - Into(which, new Vector3(-0.30f, 1.03f, 0.03f)) * (stops[which] - 0.15f); return true; }
            if (d.Doing == Job.Take) { at = StopSim.Place(d.Which) + up * 0.10f; return true; }
            if (d.Doing == Job.Throw && d.Progress > 0.4f) { at = Car.FarWindow + new Vector3(-0.30f, 0.02f, 0f); return true; }
            return false;
        }

        public void DriverBody(CauseState s, CauseMood m, float dt)
        {
            var d = s.Driver;
            float t = s.Time;
            open = Busy(s);
            bool reaches = Reaches(s, out var want);
            if (reaches) goal = Vector3.Lerp(goal, want, stretch < 0.05f ? 1f : Quick(12f, dt));
            stretch = Mathf.Lerp(stretch, reaches ? 1f : 0f, Quick(reaches ? 9f : 7f, dt));
            float yaw = Mathf.Clamp(d.Yaw, -100f, 150f), look = Mathf.Sign(yaw) * Mathf.Max(0f, Mathf.Abs(yaw) - 30f) * 0.42f;
            if (s.Outcome != 0) look = 0f;

            var hips = new Vector3(-0.38f, 0.605f, 0.040f);
            var bow = Quaternion.Euler(-2f, 0f, 0f) * up;
            // Leans towards what they reach for, and gets up from the seat if that isn't enough.
            var to = goal - hips;
            to.z = Mathf.Max(to.z, 0.02f); // what's behind them they get at between the seats
            float need = Mathf.Max(0f, (goal - (hips + bow * Shoulder)).magnitude - 0.40f) * stretch;
            var top = Vector3.RotateTowards(bow, to.normalized, Mathf.Clamp(need * 1.7f, 0f, 0.66f), 0f);
            hips += to.normalized * Mathf.Clamp(need - 0.40f, 0f, 0.16f) + up * (0.05f * Mathf.Clamp01((need - 0.40f) * 4f));
            twist = Mathf.Lerp(twist, Mathf.Lerp(look, Mathf.Clamp(StopSim.Bearing(new Vector2(goal.x + 0.38f, goal.z)) * 0.55f, -50f, 70f), stretch), Quick(9f, dt));
            if (d.Startled > 0f) hips += up * (0.05f * Mathf.Sin(Mathf.Clamp01(d.Startled / Rules.StartleTime) * Mathf.PI));
            float sweat = s.Phase == Phase.Look && s.Outcome == 0 ? 1.1f - d.Nerve : 0f;
            if (d.Flinching > 0f && s.Outcome == 0) top = Quaternion.Euler(14f, 0f, 3f * Mathf.Sin(t * 27f)) * top;
            float face = s.Outcome != 0 ? -38f : twist + Mathf.Clamp(Mathf.DeltaAngle(twist, d.Yaw), -84f, 84f), nod = s.Outcome != 0 ? 4f : Mathf.Clamp(d.Pitch, -48f, 40f) * 0.85f;
            if (d.Flinching > 0f && s.Outcome == 0) nod = -30f;
            var looks = Quaternion.Euler(-nod + 1.5f * Mathf.Sin(t * 1.4f), face, 0f);
            Fit(CauseRoom.Seat, ref hips, ref top, twist, looks, 0.5f, dt);
            var back = Trunk(top, twist) * Quaternion.Euler(0f, 0f, 0.6f * Mathf.Sin(t * 1.1f) + sweat * Mathf.Sin(t * 33f));
            Put(Bone.Torso, hips, back);
            Put(Bone.Head, hips + back * new Vector3(0f, Neck, 0.005f), looks);
            Legs(s, hips, back, dt);
            Flesh(hips, back, true);
            hover = t;
            for (int k = 0; k < 2; k++) Float(k, hips, DriverHand(s, m, k, hips + back * new Vector3(k == 0 ? -Wide : Wide, Shoulder, 0f)), false, true, dt);
            Move(m);
            begun = true;
        }

        /// <summary>The driver's, with one foot that can't keep still.</summary>
        void Legs(CauseState s, Vector3 hips, Quaternion back, float dt)
        {
            // They make way for a hand that has to go under the seat.
            bool under = s.Outcome == 0 && Busy(s) == Car.UnderMine;
            away = Mathf.Lerp(away, under ? 1f : 0f, Quick(10f, dt));
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f, tap = k == 1 ? 10f * Mathf.Max(0f, Mathf.Sin(s.Time * 9f)) * (s.Phase == Phase.Hide ? 0f : 1f) : 0f;
                Leg(k, hips + back * new Vector3(Hips * side, 0f, 0f), new Vector3(-0.38f + (k == 0 ? -0.15f - 0.08f * away : 0.10f + 0.03f * away), 0.435f, 0.72f), up + Vector3.right * ((0.32f + (k == 0 ? 0.7f : 0.15f) * away) * side), Quaternion.Euler(-28f + tap, 8f * side, 0f));
            }
        }

        /// <summary>Everything goes where the car has gone.</summary>
        void Move(CauseMood m)
        {
            if (m.Car.sqrMagnitude < 1e-8f && Quaternion.Angle(m.CarTurn, Quaternion.identity) < 0.01f) return;
            for (int i = 0; i < At.Length; i++) { At[i] = m.Car + m.CarTurn * At[i]; Turn[i] = m.CarTurn * Turn[i]; }
        }

        /// <summary>Their hands and lap as they see them. eye, turn: the camera, which looks wherever it likes: the body only goes some of the way with it.</summary>
        public void DriverHands(CauseState s, CauseMood m, Vector3 eye, Quaternion turn, float dt)
        {
            open = Busy(s);
            var f = turn * Vector3.forward;
            faces = Mathf.LerpAngle(faces, StopSim.Bearing(new Vector2(f.x, f.z)), Quick(12f, dt));
            twist = Mathf.Clamp((faces < -140f ? faces + 360f : faces) * 0.75f, -60f, 60f);
            // Their neck stays behind their eyes, or they'd see it when they look round.
            var top = Quaternion.Euler(-8f, 0f, 0f) * up;
            var back = Trunk(top, twist);
            var hips = eye + Quaternion.Euler(0f, faces, 0f) * new Vector3(0f, -0.235f, -0.135f) - top * Shoulder;
            Put(Bone.Torso, hips, back);
            Put(Bone.Head, eye, turn);
            Legs(s, new Vector3(-0.38f, 0.605f, -0.02f), Quaternion.Euler(-4f, 0f, 0f), dt);
            Flesh(hips, back, false);
            hover = s.Time;
            Gaze(turn);
            for (int k = 0; k < 2; k++) Float(k, Car.Eye, DriverHand(s, m, k, hips + back * new Vector3(k == 0 ? -Wide : Wide, Shoulder, 0f)), true, true, dt);
            Move(m);
            begun = true;
        }

        /// <summary>What they hold in front of them comes along when they look round, nearly.</summary>
        void Gaze(Quaternion turn)
        {
            var round = Quaternion.Slerp(Quaternion.identity, turn * Quaternion.Inverse(gazed), 0.86f);
            for (int k = 0; k < 2 && begun; k++) if (along[k]) { hand[k] = round * hand[k]; drift[k] = round * drift[k]; lies[k] = round * lies[k]; }
            gazed = turn;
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
            var rest = own ? new Want(L(0.27f * side, -0.30f, 0.40f) + f * (0.09f * sway) + top * (0.02f * Mathf.Sin(t * 1.7f)), f * 0.9f + top * 0.25f, top * 0.6f + r * (0.8f * side), Grasp.Open, 13f)
                : new Want(eye + Vector3.Cross(up, flat) * ((0.33f + 0.07f * o.Low) * side) + up * (-0.74f + 0.16f * o.Low) + flat * (0.06f + 0.10f * o.Low + 0.24f * sway), flat * (0.4f + 0.5f * sway) - up * 0.6f, r * side, Grasp.Open, 13f);

            if (s.Outcome == 2)
                return k == 1 ? new Want(L(0.075f, -0.29f + 0.012f * Mathf.Sin(t * 13f), 0.11f), top - r * 0.35f, f, Grasp.Grip, 7f) : rest; // rubs their chin
            if (s.Outcome == 1)
                return k == 1 ? new Want(L(0.20f, 0.05f + 0.03f * Mathf.Sin(t * 6f), 0.36f), top + f * 0.3f, r, Grasp.Grip, 8f) : Torch(L(-0.24f, -0.24f, 0.34f), f, r, top);

            if (m.Types > 0.5f)
                return new Want(m.Cruiser + new Vector3(-0.945f, 1.135f + 0.035f * Mathf.Abs(Mathf.Sin(t * 9f + k * 1.7f)), 0.25f - 0.07f * side), new Vector3(1f, -0.45f, 0f), up, Grasp.Point, 24f).By(Fingertip).On(); // with two fingers
            bool search = s.Phase == Phase.Look && o.Progress > 0f && o.Aim >= 0;
            if (k == 1)
            {
                if (o.SlapAgo < 0.42f) return new Want(new Vector3(Mathf.Clamp(o.At.x, -0.62f, 0.62f), 1.575f + 0.16f * Mathf.Clamp01((o.SlapAgo - 0.10f) * 5f), Mathf.Clamp(o.At.y, -1.9f, 0.5f)) - flat * 0.08f, flat, up, Grasp.Wave, 34f).On();
                if (search)
                {
                    var at = In(o.Aim);
                    bool bar = s.Tool == Tool.Crowbar;
                    var to = bar ? (Below(o, o.Aim) ? new Vector3(0.6f * at.x, -0.6f, at.x < 0f ? 0.30f : -0.08f) : at - (eye - up * 0.25f)).normalized : Into(o.Aim, eye - up * 0.25f);
                    var pull = new Vector3(Mathf.Sin(t * 17f), Mathf.Sin(t * 21f + 1f), 0f) * (bar ? 0.022f : 0.012f);
                    if (bar) return new Want(at - to * 0.35f + pull, Barred(to, up), up - to * 0.2f, Grasp.Fist, 16f).On();
                    return new Want(at - to * stops[o.Aim] + pull, to * 2f, Mathf.Abs(to.y) > 0.7f ? -flat * Mathf.Sign(-to.y) : up - to * 0.2f, Grasp.Grip, 16f).On();
                }
                if (o.Lean.magnitude > 0.5f * Rules.LeanReach && s.Outcome == 0)
                {
                    // On the sill of the window, to lean on.
                    float inwards = o.At.x > 0f ? -1f : 1f;
                    var sill = new Vector3(-0.90f * inwards, 1.115f, Mathf.Clamp(o.At.y, o.At.y > -0.28f ? 0.12f : -0.88f, o.At.y > -0.28f ? 0.44f : -0.62f) - 0.27f * inwards);
                    if (s.Phase != Phase.Look || s.Tool != Tool.Crowbar) return new Want(sill, new Vector3(inwards, -0.2f, 0f), up, Grasp.Open, 13f).On();
                }
                if (s.Trouble == Nuisance.Radio) return new Want(L(0.05f, -0.24f, 0.20f), -r * 0.8f + top * 0.6f, f, Grasp.Fist, 13f);
                if (s.Trouble == Nuisance.Car || s.Trouble == Nuisance.Truck) return new Want(L(0.17f, 0.02f, 0.26f), -r + top * 0.25f, f, Grasp.Open, 17f);
                if (s.Trouble == Nuisance.Siren && o.Progress > 0f) return s.Tool == Tool.Headset ? new Want(L(0.27f, -0.12f, 0.09f), top - r * 0.8f, r + top * 0.8f, Grasp.Point, 14f) : new Want(m.Cruiser + new Vector3(-0.86f, 1.24f, 0.42f), Vector3.right, up, Grasp.Point, 14f).By(Fingertip);
                if (s.Reach == Reach.Hat) return new Want(L(0.10f, -0.40f, 0.42f), f - top * 0.5f, up, Grasp.Open, 12f);
                if (s.Phase == Phase.Stop && o.PressAgo < 0.9f)
                {
                    // You. Yes, you.
                    float jab = Mathf.Abs(Mathf.Sin(o.PressAgo * 10.5f));
                    return new Want(L(0.17f, -0.13f, 0.33f + 0.09f * jab), f + top * 0.12f, top + r * 0.3f, Grasp.Point, 20f);
                }
                if (m.Note > 0.5f)
                {
                    float writes = s.Step == Step.Write && !s.Interrupted ? 1f : 0.12f;
                    return new Want(L(0.118f + 0.026f * writes * Mathf.Sin(t * 7f), -0.085f + 0.008f * Mathf.Sin(t * 29f) * writes, 0.31f), -r * 0.6f + f * 0.5f - top * 0.5f, r * 0.8f + top * 0.5f - f * 0.1f, Grasp.Pinch, 13f);
                }
                if (s.Phase == Phase.Look && s.Tool == Tool.Crowbar) return new Want(L(0.28f, -0.27f, 0.38f), Barred(f * 0.3f - r * 0.25f + top, r), r * 0.9f + f * 0.3f, Grasp.Fist, 13f);
                return rest;
            }
            if (s.Phase == Phase.Hide) return rest;
            if (m.Note > 0.5f) return new Want(L(-0.130f, -0.245f, 0.30f), f * 0.8f + r * 0.6f, -top + f * 0.25f, Grasp.Open, 13f);
            if (s.Trouble == Nuisance.Radio) return Torch(L(-0.30f, -0.42f, 0.26f), f, r, top);
            if (o.Lean.magnitude > 0.5f * Rules.LeanReach && s.Outcome == 0)
            {
                // In between the seat and what's ahead of it. If there's no room for it there, they hold it by their ear.
                bool front = o.At.y > -0.28f, below = Below(o, search ? o.Aim : -1);
                var light = search ? own ? L(-0.27f, -0.18f, 0.31f) : L(below && o.At.x < 0f ? 0.20f : -0.21f, -0.10f, 0.26f) : L(-0.25f, -0.16f, 0.32f);
                float z = Mathf.Clamp(light.z, front ? -0.02f : -0.94f, front ? 0.68f : -0.34f), off = Mathf.Abs(z - light.z);
                light = own ? Vector3.Lerp(light, L(-0.19f, 0.03f, -0.11f), below ? 1f : Mathf.Clamp01(off * 6f)) : new Vector3(light.x + (o.At.x > 0f ? -0.6f : 0.6f) * off, light.y, z);
                return Torch(light, f, r, top);
            }
            if (search) return Torch(own ? L(-0.27f, -0.18f, 0.31f) : L(-0.21f, -0.10f, 0.26f), f, r, top);
            return Torch(own ? L(-0.27f, -0.21f - 0.008f * amp * Mathf.Abs(Mathf.Sin(beat)), 0.38f) : L(-0.30f, -0.17f, 0.28f), f, r, top);
        }

        /// <summary>Which way the fingers point when the crowbar in them points along `to`: it lies across the palm.</summary>
        static Vector3 Barred(Vector3 to, Vector3 back)
        {
            to = to.normalized;
            return (to * BarLies.z - Vector3.Cross(back, to).normalized * BarLies.x) * 5f;
        }

        static Want Torch(Vector3 at, Vector3 f, Vector3 r, Vector3 top) => new Want(at, (r * 0.95f + top * 0.3f) * 8f, -top, Grasp.Grip, 20f) { Torch = true };

        void Stride(Vector2 going, float dt)
        {
            float speed = going.magnitude;
            step += speed * dt;
            amp = Mathf.Lerp(amp, Mathf.Clamp01(speed / Rules.WalkSpeed), Quick(10f, dt));
        }

        /// <summary>Whether that's a hiding spot in the door that the officer leans on.</summary>
        static bool Below(Officer o, int spot) => spot >= 0 && Mathf.Abs(Car.Spots[spot].At.x) > 0.7f && Car.Spots[spot].At.x * o.At.x > 0f;

        /// <summary>
        /// Leaning in at a window: how far, and where along the car they have their chest, between the posts of it. low, high: the room
        /// for their head. To get to the next window they have to come out first.
        /// </summary>
        void Window(Officer o, float lean, float dt, out float low, out float high)
        {
            rear = o.At.y < (rear ? -0.24f : -0.32f);
            low = rear ? -0.90f : 0.09f; high = rear ? -0.62f : 0.44f;
            // What's in the door itself they get at from beside it.
            aside = Mathf.Lerp(aside, Below(o, open) ? 1f : 0f, Quick(8f, dt));
            float to = Mathf.Lerp(Mathf.Clamp(o.At.y, low, high), low, aside), off = Mathf.Abs(to - pane);
            bool other = off > 0.45f && begun && dt > 0f;
            leaning = Mathf.Lerp(leaning, other ? 0f : lean, Quick(14f, dt));
            if (leaning < 0.06f) pane = to;
            else if (!other) pane = Mathf.Lerp(pane, to, Quick(10f, dt));
        }

        public void OfficerBody(CauseState s, CauseMood m, float dt)
        {
            var o = s.Officer;
            open = s.Phase == Phase.Look && o.Progress > 0f ? o.Aim : -1;
            Stride(s.Outcome == 0 ? o.Going : Vector2.zero, dt);
            float t = s.Time, side = Mathf.Sign(o.At.x), lean = s.Outcome != 0 ? 0f : Mathf.Clamp01(o.Lean.magnitude / Rules.LeanReach);
            Window(o, lean, dt, out float low, out float high);
            float yaw = o.Yaw, pitch = o.Pitch;
            if (s.Outcome != 0) { yaw = StopSim.Bearing(s.Outcome == 2 ? new Vector2(m.Car.x, m.Car.z) - o.At - m.Aside : new Vector2(-0.3f, 0.2f) - o.At); pitch = s.Outcome == 2 ? 0f : -8f; }
            var at = V(o.At + m.Aside);
            bool car = s.Outcome != 2; // it's gone, then
            float duck = s.Outcome != 0 ? 0f : Mathf.Lerp(o.Low, 0f, leaning);
            // Going sideways, their hips and feet turn the way they go, or away from it, and only their eyes stay where they were.
            float turns = Mathf.DeltaAngle(yaw, StopSim.Bearing(o.Going));
            if (Mathf.Abs(turns) > 100f) turns = Mathf.DeltaAngle(180f, turns);
            across = Mathf.Lerp(across, amp > 0.1f && leaning < 0.5f ? Mathf.Clamp(turns, -90f, 90f) * amp : 0f, Quick(9f, dt));
            // Leaning in, they face the car whichever way they look.
            float stands = Mathf.LerpAngle(yaw + across * 0.5f, side > 0f ? -90f : 90f, leaning);
            Vector3 f = Quaternion.Euler(0f, stands, 0f) * Vector3.forward, r = Vector3.Cross(up, f), feet = Quaternion.Euler(0f, across * 0.5f, 0f) * r;
            var going = V(o.Going);
            going = going.sqrMagnitude > 0.01f ? going.normalized : f;
            at -= f * (0.16f * m.Types);
            float bow = 3f + 6f * amp * Vector3.Dot(going, f) + 16f * duck + 20f * m.Types + 8f * m.Note;
            var hips = at + up * (Hip - 0.03f - 0.04f * amp + 0.03f * amp * Mathf.Cos(Beat * 2f) - 0.40f * duck);
            var top = Quaternion.AngleAxis(bow, r) * up;
            float trunkYaw = stands + 6f * amp * Mathf.Cos(Beat);
            var turn = Quaternion.Euler(-Mathf.Clamp(pitch, -55f, 55f) * 0.9f, yaw, s.Trouble == Nuisance.Radio ? -12f : 0f);
            void Stand()
            {
                var pelvis = Trunk(top, trunkYaw);
                for (int k = 0; k < 2; k++)
                {
                    float sideways = k == 0 ? -1f : 1f, phase = Beat + (k == 0 ? 0f : Mathf.PI);
                    var foot = at + feet * ((Hips + 0.03f + 0.05f * duck) * sideways) + up * (Ankle + 0.05f * leaning + 0.20f * amp * Mathf.Max(0f, Mathf.Sin(phase))) - going * (Pace * 0.42f * amp * Mathf.Cos(phase)) + f * (0.12f * duck * sideways - 0.10f * leaning * k);
                    Leg(k, hips + pelvis * new Vector3(Hips * sideways, 0f, 0f), foot, f + r * ((0.12f + 0.3f * duck) * sideways), Quaternion.Euler(24f * amp * Mathf.Max(0f, Mathf.Sin(phase - 0.6f)) + 22f * leaning, stands + across * 0.5f + 8f * sideways, 0f));
                }
            }
            if (car && s.Outcome == 0)
            {
                // Knees need room too: near the car they stand back from it, and bend over to it.
                Stand();
                float in_ = 0f;
                for (int k = 0; k < 2; k++)
                {
                    Vector3 knee = Of(k == 0 ? Bone.ShinL : Bone.ShinR), toes = Of(k == 0 ? Bone.FootL : Bone.FootR) + Turn[(int)(k == 0 ? Bone.FootL : Bone.FootR)] * new Vector3(0f, 0f, 0.13f);
                    if (Mathf.Abs(at.z) < 2.7f) in_ = Mathf.Max(in_, Mathf.Max(0.995f - side * knee.x, 0.96f - side * toes.x));
                }
                in_ = Mathf.Min(in_, 0.5f) * (1f - leaning);
                at.x += side * in_; hips.x += side * in_;
                var neck = new Vector3(o.At.x + o.Lean.x * leaning, o.EyeHigh, o.At.y + o.Lean.y) - turn * EyesFrom;
                if (in_ > 0f) top = Vector3.Slerp(top, (neck - hips).normalized, Mathf.Clamp01(in_ * 8f)).normalized;
                if (leaning > 0.01f)
                {
                    // The head goes in at the window, between its posts, and the rest follows as well as it can: over the sill, on their toes.
                    var sill = new Vector3(side * 1.28f, 0.965f, pane);
                    nod = Mathf.Lerp(nod, pane + Mathf.Lerp(Mathf.Clamp(neck.z, low + 0.03f, high + 0.02f) - Mathf.Clamp(o.At.y, low, high), 0.06f, aside), leaning < 0.06f ? 1f : Quick(12f, dt));
                    neck.z = nod;
                    hips = Vector3.Lerp(hips, sill, leaning);
                    top = Vector3.Slerp(top, (neck - hips).normalized, leaning).normalized;
                    at.z = Mathf.Lerp(at.z, sill.z, leaning); at.x = Mathf.Lerp(at.x, side * 1.24f, leaning);
                }
                Fit(CauseRoom.Hull, ref hips, ref top, trunkYaw, turn, 0.35f, dt);
            }
            var back = Trunk(top, trunkYaw);
            Put(Bone.Torso, hips, back);
            Put(Bone.Head, hips + back * new Vector3(0f, Neck, 0.005f), turn);
            var eye = Of(Bone.Head) + turn * EyesFrom;
            var gaze = Quaternion.Euler(-Mathf.Clamp(pitch, -60f, 60f), yaw, 0f);
            Stand();
            Flesh(hips, back, true);
            if (m.Note > 0.5f || m.Types > 0.5f) around.Add(hips + back * new Vector3(-0.115f, 0.33f, -0.02f), hips + back * new Vector3(-0.115f, 0.33f, 0.30f), 0.03f, 0.03f); // the torch, clipped on
            hover = t;
            for (int n = 0; n < 2; n++)
            {
                int k = open >= 0 ? 1 - n : n; // the torch makes way for the hand that searches
                Float(k, hips, OfficerHand(s, m, k, eye, gaze, false, amp, Beat), false, car, dt);
            }
            begun = true;
        }

        /// <summary>Their hands as they see them.</summary>
        public void OfficerHands(CauseState s, CauseMood m, Vector3 eye, Quaternion turn, float dt)
        {
            var o = s.Officer;
            open = s.Phase == Phase.Look && o.Progress > 0f ? o.Aim : -1;
            Stride(o.Going, dt);
            Window(o, Mathf.Clamp01(o.Lean.magnitude / Rules.LeanReach), dt, out _, out _);
            around.Clear();
            hover = s.Time;
            Gaze(turn);
            for (int n = 0; n < 2; n++)
            {
                int k = open >= 0 ? 1 - n : n;
                Float(k, eye, OfficerHand(s, m, k, eye, turn, true, amp, Beat), true, s.Outcome != 2, dt);
                Size[k] *= 1f - 0.24f * leaning; // in at a window their hands are right in front of their eyes, and there has to be something left to see
            }
            begun = true;
        }
    }
}
