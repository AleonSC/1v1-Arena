using System.Collections.Generic;
using Robed.Sim;
using UnityEngine;
using P = Robed.DressPoses;
using Way = Robed.Sim.Way;

namespace Robed
{
    /// <summary>
    /// How one of the two moves: from what the rules say they do to a pose and two feet. Everything goes in curves that take their speed
    /// along from key to key and from one move into the next. Feet stay where they stand until a move, or the walk, needs them elsewhere.
    /// </summary>
    public sealed class DressMotion
    {
        /// <summary>The keys of a move for one robe, the last being how that robe stands. Spun: hands and feet go round with the body, so they are kept as the body sees them.</summary>
        sealed class Track { public float[] At; public char[] How; public float[][] Raw, Pose; public bool Spun; }

        struct Foot
        {
            public Vector3 At, From, Speed, Path, Off, OffSpeed;
            public float Turn, Toe, FromTurn, FromToe, OffTurn, OffToe, T, Long, Hold, Wait, Lift, Age, Left;
            public bool Stay;
        }

        const float Turned = Mathf.Rad2Deg, Leg = 0.84f;
        static readonly string[] moves = System.Array.ConvertAll((Move[])System.Enum.GetValues(typeof(Move)), m => m.ToString().ToLowerInvariant());
        static readonly string[] acts = System.Array.ConvertAll((Act[])System.Enum.GetValues(typeof(Act)), a => a.ToString().ToLowerInvariant());
        static readonly Dictionary<(string, string, bool), Track> tracks = new Dictionary<(string, string, bool), Track>();

        readonly int who;
        readonly Foot[] feet = new Foot[2];
        readonly float[] from = new float[P.Many], speed = new float[P.Many], older = new float[P.Many];
        float[] pose = new float[P.Many], next = new float[P.Many], before = new float[P.Many];
        float beforeFor, goX, goZ, stride;
        int n = -1, seg = -1;
        Vector3 aim;
        float aimed;

        public float[] Pose => pose;
        /// <summary>Where the feet are, for the skeleton: 0 the leading one.</summary>
        public readonly DressSkeleton.Foot[] Stand = new DressSkeleton.Foot[2];
        /// <summary>How far each hand is moved from where its pose has it, to meet what it strikes.</summary>
        public readonly Vector3[] Push = new Vector3[2];

        public DressMotion(int i) { who = i; }

        public void Start(string robe) { pose = (float[])P.Rest(robe).Clone(); n = -1; }

        // ---------------------------------------------------------------- what they do

        static string Clip(Fighter p, float face)
        {
            switch (p.Act)
            {
                case Act.Attack: return moves[(int)p.Move];
                case Act.Avoid: return p.Way == Way.Duck ? p.Other ? "lean" : "duck" : p.Way == Way.Right ? "weaveL" : p.Way == Way.Left ? "weaveR" : "hop"; // the poses call their right side L
                case Act.Parry: return p.Side > 0 ? "parryR" : "parryL";
                case Act.Dodge:
                    int q = Mathf.RoundToInt(Game.Near(p.Dash - face) / (Mathf.PI / 2f));
                    return q == 0 ? "dashF" : Mathf.Abs(q) == 2 ? "dashB" : q > 0 ? "dashL" : "dashR";
                case Act.Hurt: return p.Pain == Pain.Mid ? "mid" : p.Pain == Pain.Low ? "lowhit" : p.Pain == Pain.Blind ? "blind" : p.Side > 0 ? "highL" : "highR";
                case Act.Take: return "take" + p.Which;
                case Act.Taken: return "taken" + p.Which;
                case Act.Shaken: return "blockstun";
                case Act.Idle: return null;
                default: return acts[(int)p.Act];
            }
        }

        static bool Settles(Act a) => a == Act.Attack || a == Act.Avoid || a == Act.Dodge || a == Act.Parry || a == Act.Down || a == Act.Rise || a == Act.Hurt || a == Act.Parried || a == Act.Take;

        static Track Find(string clip, string robe, bool settles)
        {
            if (tracks.TryGetValue((clip, robe, settles), out var k)) return k;
            var keys = P.Of(clip);
            if (keys != null)
            {
                int many = keys.Length;
                k = new Track { At = new float[many], How = new char[many], Raw = new float[many][], Pose = new float[many][] };
                float least = float.MaxValue, most = float.MinValue;
                for (int i = 0; i < many; i++)
                {
                    k.At[i] = keys[i].At; k.How[i] = keys[i].How;
                    k.Raw[i] = (float[])(settles && i == many - 1 ? P.Rest(robe) : keys[i].Pose).Clone();
                    if (settles && i == many - 1 && i > 0) P.Unwind(k.Raw[i], k.Raw[i - 1]); // whoever has gone all the way round doesn't come back the same way
                    least = Mathf.Min(least, k.Raw[i][P.HipTurn + 1]); most = Mathf.Max(most, k.Raw[i][P.HipTurn + 1]);
                }
                k.Spun = most - least > 130f;
                for (int i = 0; i < many; i++) { k.Pose[i] = (float[])k.Raw[i].Clone(); if (k.Spun) P.ToBody(k.Pose[i]); }
            }
            return tracks[(clip, robe, settles)] = k;
        }

        // ---------------------------------------------------------------- between two keys

        /// <summary>How fast something goes through a key, if it comes and leaves that fast: it only stops there to turn back.</summary>
        static float Through(float s0, float h0, float s1, float h1)
        {
            if (s0 * s1 <= 0f) return 0f;
            float a = 2f * h1 + h0, b = h1 + 2f * h0;
            return (a + b) / (a / s0 + b / s1);
        }

        /// <summary>One number of a pose, some time into a move. A blow (how: i) arrives at full speed.</summary>
        float Curve(Track k, int c, int i, float t)
        {
            float a = i > 0 ? k.Pose[i - 1][c] : from[c], b = k.Pose[i][c], t0 = i > 0 ? k.At[i - 1] : 0f, h = Mathf.Max(0.0001f, k.At[i] - t0), s = (b - a) / h, m0, m1 = 0f;
            if (i == 0) m0 = Carried(c, s, h);
            else
            {
                float first = i > 1 ? k.Pose[i - 2][c] : from[c], h0 = Mathf.Max(0.0001f, t0 - (i > 1 ? k.At[i - 2] : 0f)), s0 = (a - first) / h0;
                m0 = k.How[i - 1] == 'i' ? Struck(s0, s) : Through(s0, h0, s, h);
            }
            if (i < k.At.Length - 1)
            {
                float h1 = Mathf.Max(0.0001f, k.At[i + 1] - k.At[i]), s1 = (k.Pose[i + 1][c] - b) / h1;
                m1 = k.How[i] != 'i' ? Through(s, h, s1, h1) : s * s1 > 0f ? Struck(s, s1) : s * 2.2f;
            }
            return Bend(a, b, m0, m1, h, Mathf.Clamp01((t - t0) / h));
        }
        static float Struck(float s0, float s1) => s0 * s1 <= 0f ? 0f : Mathf.Sign(s0) * Mathf.Min(1.8f * Mathf.Abs(s0), 2.6f * Mathf.Abs(s1));

        /// <summary>The speed something had already, as far as that doesn't throw it off.</summary>
        float Carried(int c, float s, float h)
        {
            bool metres = c < P.HipTurn || c >= P.HandL && c < P.FootL + 3 || c >= P.FootR && c < P.FootR + 3 || c >= P.KneeL && c < P.WristL;
            float v = speed[c], most = Mathf.Max(v * s > 0f ? 3f * Mathf.Abs(s) : 0f, (metres ? 0.16f : 20f) / h);
            return Mathf.Clamp(v, -most, most);
        }

        static float Bend(float a, float b, float m0, float m1, float h, float u)
        {
            float u2 = u * u, u3 = u2 * u;
            return (2f * u3 - 3f * u2 + 1f) * a + (u3 - 2f * u2 + u) * h * m0 + (3f * u2 - 2f * u3) * b + (u3 - u2) * h * m1;
        }

        static int At(Track k, float t) { int i = 0; while (i < k.At.Length - 1 && t > k.At[i]) i++; return i; }

        static float Smooth(float x) => Mathf.SmoothStep(0f, 1f, x);

        // ---------------------------------------------------------------- a picture

        /// <param name="t">Seconds since what they do began.</param>
        /// <param name="dt">Seconds in the fight, which can go slower than time. now: real seconds.</param>
        public void Move(Fighter p, DressLook.Robe robe, Vector3 at, float face, float t, float dt, float now, bool snap)
        {
            var rest = P.Rest(robe.Key);
            string clip = Clip(p, face);
            var k = clip == null ? null : Find(clip, robe.Key, Settles(p.Act));
            if (p.N != n || snap)
            {
                n = p.N; seg = -1;
                System.Array.Copy(pose, from, P.Many); System.Array.Copy(before, older, P.Many);
                P.Unwind(from, k != null ? k.Raw[0] : rest, older);
                if (k != null && k.Spun) { P.ToBody(from); P.ToBody(older); }
                for (int c = 0; c < P.Many; c++) speed[c] = beforeFor > 0f && !snap ? (from[c] - older[c]) / beforeFor : 0f;
            }

            float sin = Mathf.Sin(face), cos = Mathf.Cos(face), soft = snap ? 1f : 1f - Mathf.Exp(-11f * dt);
            goX += (p.MX - goX) * soft; goZ += (p.MZ - goZ) * soft;
            float quick = Mathf.Sqrt(goX * goX + goZ * goZ), ahead = goX * sin + goZ * cos, aside = goX * cos - goZ * sin, run = Smooth((ahead - 2.8f) / 2.2f);

            int i = -1;
            if (k != null)
            {
                i = At(k, t);
                // The hips go first, then the chest, then the hand: that's where a blow comes from
                float lead = p.Act == Act.Attack || p.Act == Act.Take ? Smooth(t / 0.09f) : 0f;
                int hips = At(k, t + 0.022f * lead), chest = At(k, t + 0.011f * lead);
                for (int c = 0; c < P.Many; c++) next[c] = c < P.Chest ? Curve(k, c, hips, t + 0.022f * lead) : c < P.Head ? Curve(k, c, chest, t + 0.011f * lead) : Curve(k, c, i, t);
                if (k.Spun) P.FromBody(next);
            }
            else
            {
                float u = snap ? 1f : Mathf.Clamp01(t / 0.28f);
                for (int c = 0; c < P.Many; c++) next[c] = Bend(from[c], rest[c], Carried(c, (rest[c] - from[c]) / 0.28f, 0.28f), 0f, 0.28f, u);
                Wait(next, p, now, quick, ahead, aside, run, snap ? 1f : Smooth(t / 0.28f), dt);
            }
            if (dt > 0f) { System.Array.Copy(pose, before, P.Many); beforeFor = dt; }
            (pose, next) = (next, pose);

            Walk(p, k, i, t, at, face, quick, run, snap, dt, robe.Size);
            seg = i;
        }

        /// <summary>What goes on while they only stand or walk: breath, weight that goes from foot to foot, and arms that swing against the legs.</summary>
        void Wait(float[] o, Fighter p, float now, float quick, float ahead, float aside, float run, float k, float dt)
        {
            float breath = now * 2.1f + who * 2f, sway = now * 1.15f + who * 1.7f, still = 1f - Mathf.Clamp01(quick / 1.2f);
            o[P.Hips] += 0.014f * Mathf.Sin(sway) * still * k;
            o[P.Hips + 1] += (0.007f * Mathf.Sin(breath) - 0.008f * quick * (1f - run)) * k;
            o[P.Hips + 2] += 0.010f * Mathf.Cos(sway * 0.8f) * still * k;
            o[P.HipTurn + 2] += 1.1f * Mathf.Sin(sway) * still * k;
            o[P.HandL + 1] += 0.010f * Mathf.Sin(breath - 0.6f) * k; o[P.HandR + 1] += 0.010f * Mathf.Sin(breath - 0.9f) * k;
            o[P.HandL] += 0.012f * Mathf.Sin(sway * 1.3f) * still * k; o[P.HandL + 2] += 0.012f * Mathf.Cos(sway * 1.3f) * still * k;
            o[P.HandR] += 0.010f * Mathf.Sin(sway * 1.3f + 2f) * still * k; o[P.HandR + 2] += 0.010f * Mathf.Cos(sway * 1.3f + 2f) * still * k;
            o[P.Chest] += (1.2f * Mathf.Sin(breath) + ahead * 2.2f * (1f - run) + run * 20f) * k;
            o[P.Chest + 2] -= aside * 2.4f * k; o[P.HipTurn + 2] -= aside * 1.2f * k; o[P.Head] -= ahead * (1f - run) * k;

            // The feet as they were a picture ago: which one is ahead, and which one carries
            float sin = Mathf.Sin(p.Face), cos = Mathf.Cos(p.Face), up0 = Up(feet[0]), up1 = Up(feet[1]), goes = Mathf.Clamp01(quick / 2f) * k;
            var d = feet[0].At - feet[1].At;
            float apart = (d.x * sin + d.z * cos) / 0.62f;
            stride += (apart / Mathf.Sqrt(1f + apart * apart) - stride) * (1f - Mathf.Exp(-22f * dt));
            o[P.Hips] += 0.03f * (up1 - up0) * goes;
            o[P.HipTurn + 2] += 2.5f * (up0 - up1) * goes;
            o[P.Hips + 1] += (0.018f + 0.035f * run) * Mathf.Max(up0, up1) * goes;
            float walks = Mathf.Clamp01((quick - 0.6f) / 1.6f) * (1f - run) * k * 0.4f;
            o[P.FootL + 2] -= o[P.FootL + 2] * walks; o[P.FootR + 2] -= o[P.FootR + 2] * walks;
            if (run <= 0f) return;
            run *= k;
            void To(int c, float v) => o[c] += (v - o[c]) * run;
            To(P.Hips + 1, 0.83f + 0.035f * Mathf.Max(up0, up1)); To(P.Hips, 0.03f * (up1 - up0));
            To(P.HipTurn, 10f); To(P.HipTurn + 1, -14f * stride); To(P.Chest + 1, 20f * stride); To(P.Head + 1, 0f); To(P.Head, 4f);
            To(P.HandL, 0.2f); To(P.HandL + 1, 1.12f - 0.12f * stride); To(P.HandL + 2, 0.12f - 0.34f * stride);
            To(P.HandR, -0.2f); To(P.HandR + 1, 1.12f + 0.12f * stride); To(P.HandR + 2, 0.12f + 0.34f * stride);
            To(P.ElbowL, 0.5f); To(P.ElbowL + 1, -0.6f); To(P.ElbowL + 2, -1f); To(P.ElbowR, -0.5f); To(P.ElbowR + 1, -0.6f); To(P.ElbowR + 2, -1f);
            To(P.Grip, 0.35f); To(P.Grip + 1, 0.35f); To(P.WristL, 0f); To(P.WristR, 0f);
            To(P.FootL, 0.07f); To(P.FootL + 2, 0f); To(P.FootL + 3, 3f); To(P.FootR, -0.07f); To(P.FootR + 2, 0f); To(P.FootR + 3, -3f);
            To(P.KneeL, 0.1f); To(P.KneeL + 2, 1f); To(P.KneeR, -0.1f); To(P.KneeR + 2, 1f);
        }
        static float Up(in Foot f) => f.T < 1f ? Mathf.Sin(Mathf.PI * f.T) * Mathf.Sin(Mathf.PI * f.T) : 0f;

        // ---------------------------------------------------------------- feet

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        void Walk(Fighter p, Track k, int segment, float t, Vector3 body, float face, float quick, float run, bool snap, float dt, float size)
        {
            var q = Quaternion.AngleAxis(face * Turned, Vector3.up);
            bool big = p.Act == Act.Down || p.Act == Act.Taken || p.Act == Act.Dead || p.Act == Act.Rise;
            for (int i = 0; i < 2; i++)
            {
                int c = i == 0 ? P.FootL : P.FootR;
                ref var f = ref feet[i];
                var was = f.At;
                Vector3 World(float[] o) => q * (new Vector3(o[c], o[c + 1], o[c + 2]) * size) + body;
                Vector3 path = World(pose);
                float yaw = face * Turned + pose[c + 3], toe = pose[c + 4];
                if (snap) { f = new Foot { At = path, Path = path, Turn = yaw, Toe = toe, T = 1f, Hold = 1f }; was = path; }
                bool down;
                if (k != null)
                {
                    var goal = k.Raw[segment];
                    var to = World(goal);
                    float high = goal[c + 1], since = segment > 0 ? k.At[segment - 1] : 0f, whole = Mathf.Max(0.05f, k.At[segment] - since);
                    if (seg != segment)
                    {
                        if (seg < 0) { f.OffTurn = Mathf.DeltaAngle(yaw, f.Turn); f.OffToe = f.Toe - toe; f.Age = 9f; f.Off = f.At - path; f.OffSpeed = Vector3.zero; f.T = 1f; f.Stay = true; }
                        bool stay = !big && high < 0.12f && f.At.y < 0.135f * size && Flat(to, f.At) < (f.Stay ? 0.12f : 0.06f);
                        if (f.Stay && !stay) Go(ref f, path, dt, whole);
                        f.Lift = f.At.y < 0.14f && high < 0.14f && !stay && !big ? 0.06f : 0f;
                        f.Stay = stay;
                    }
                    if (f.Stay && Flat(to, f.At) > 0.24f) { f.Stay = false; f.Lift = 0.05f; Go(ref f, path, dt, Mathf.Max(0.1f, k.At[segment] - t)); }
                    if (f.Stay) f.At.y += (path.y - f.At.y) * (1f - Mathf.Exp(-25f * dt));
                    else
                    {
                        f.Age += dt;
                        float u = Mathf.Clamp01(f.Age / Mathf.Max(0.05f, f.Left)), s = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - since) / whole));
                        f.At = path + (u >= 1f ? Vector3.zero : new Vector3(Bend(f.Off.x, 0f, f.OffSpeed.x, 0f, f.Left, u), Bend(f.Off.y, 0f, f.OffSpeed.y, 0f, f.Left, u), Bend(f.Off.z, 0f, f.OffSpeed.z, 0f, f.Left, u)));
                        f.At.y += s * s * f.Lift * size;
                    }
                    float fades = Mathf.Exp(-16f * dt);
                    f.OffTurn *= fades; f.OffToe *= fades;
                    f.Turn = yaw + f.OffTurn; f.Toe = toe + f.OffToe;
                    f.T = 1f;
                    down = high < 0.17f && f.At.y < 0.2f;
                }
                else { Tread(ref f, ref feet[1 - i], path, yaw, toe, quick, run, dt, size); down = f.T >= 1f || quick < 1f; }
                if (dt > 0f) f.Speed = (f.At - was) / dt;
                f.Path = path;
                f.Hold = snap ? 1f : Mathf.MoveTowards(f.Hold, down ? 1f : 0f, dt / 0.08f);

                // The heel comes up when the leg is too short, and nothing goes through the floor
                var hip = body + q * ((new Vector3(pose[P.Hips], pose[P.Hips + 1], pose[P.Hips + 2]) + Quaternion.Euler(pose[P.HipTurn], pose[P.HipTurn + 1], pose[P.HipTurn + 2]) * new Vector3(i == 0 ? 0.095f : -0.095f, -0.02f, 0f)) * size);
                float more = Smooth(((hip - f.At).magnitude / (Leg * size) - 0.93f) / 0.2f) * 34f * f.Hold;
                var foot = f.At;
                float bent = f.Toe + more;
                if (more > 0f)
                {
                    float a = f.Toe * Mathf.Deg2Rad, b = bent * Mathf.Deg2Rad; // round the ball of the foot
                    foot += Quaternion.AngleAxis(f.Turn, Vector3.up) * (new Vector3(0f, 0.12f * (Mathf.Sin(b) - Mathf.Sin(a)) + 0.075f * (Mathf.Cos(b) - Mathf.Cos(a)), 0.12f * (Mathf.Cos(a) - Mathf.Cos(b)) + 0.075f * (Mathf.Sin(b) - Mathf.Sin(a))) * size);
                }
                float r = bent * Mathf.Deg2Rad;
                if (!big) foot.y = Mathf.Max(foot.y, (0.078f * Mathf.Abs(Mathf.Cos(r)) + (r > 0f ? 0.12f * Mathf.Sin(r) : -0.05f * Mathf.Sin(r))) * size);
                Stand[i] = new DressSkeleton.Foot { At = foot, Turn = Quaternion.Euler(bent, f.Turn, 0f), Down = f.Hold };
            }
        }

        /// <summary>It leaves where it stood for the way its move goes, without a jerk.</summary>
        static void Go(ref Foot f, Vector3 path, float dt, float whole)
        {
            f.Off = f.At - path; f.Age = 0f; f.Left = Mathf.Max(0.08f, whole);
            f.OffSpeed = Vector3.ClampMagnitude(f.Speed - (dt > 0f ? (path - f.Path) / dt : Vector3.zero), 5f);
        }

        /// <summary>Steps: a foot stands until the body has gone past it, then swings to where the body will be.</summary>
        void Tread(ref Foot f, ref Foot o, Vector3 home, float yaw, float toe, float quick, float run, float dt, float size)
        {
            float swing = Mathf.Lerp(Mathf.Lerp(0.26f, 0.19f, Mathf.Clamp01(quick / 2.2f)), 0.29f, run), stands = Mathf.Lerp(0.2f, 0.15f, run);
            var goes = new Vector3(goX, 0f, goZ);
            var way = quick > 0.05f ? goes / quick : Vector3.zero;
            if (f.T >= 1f)
            {
                var d = home - f.At; d.y = 0f;
                float behind = Vector3.Dot(d, way), beside = (d - way * behind).magnitude, fast = Mathf.Clamp01(quick / 1.5f);
                f.Wait = Mathf.Max(behind / Mathf.Lerp(0.12f, Mathf.Max(0.12f, quick * stands * 0.5f), fast), beside / 0.14f);
                if (behind < 0f && fast < 1f) f.Wait = Mathf.Max(f.Wait, -behind / Mathf.Lerp(0.12f, 0.6f, fast));
                bool turn = Mathf.Abs(Mathf.DeltaAngle(f.Turn, yaw)) > 40f, up = f.At.y > 0.13f * size;
                if ((f.Wait > 1f || turn || up) && (o.T >= 1f || o.T > Mathf.Lerp(0.92f, 0.62f, run)) && (up || o.T < 1f || f.Wait >= o.Wait * 0.8f))
                {
                    f.T = 0f; f.From = f.At; f.FromTurn = f.Turn; f.FromToe = f.Toe; f.Long = swing;
                }
                else { f.At.y += (home.y - f.At.y) * (1f - Mathf.Exp(-20f * dt)); f.Toe = Mathf.Lerp(f.Toe, toe, 1f - Mathf.Exp(-14f * dt)); }
            }
            if (f.T >= 1f) return;
            f.T = Mathf.Min(1f, f.T + dt / f.Long);
            float s = Smooth(f.T), up2 = Mathf.Max(0f, Mathf.Sin(Mathf.PI * f.T)), kick = Mathf.Sin(Mathf.PI * Mathf.Pow(f.T, 0.72f));
            var to = home + goes * ((1f - f.T) * f.Long + stands * 0.5f);
            f.At = Vector3.Lerp(f.From, to, s);
            f.At.y += (Mathf.Pow(up2, 1.3f) * (0.05f + 0.02f * Mathf.Min(quick, 3f)) + kick * kick * 0.24f * run) * size;
            f.Turn = f.FromTurn + Mathf.DeltaAngle(f.FromTurn, yaw) * s;
            // The heel leaves first and lands first
            f.Toe = Mathf.Lerp(f.FromToe, toe, s) + up2 * Mathf.Min(quick, 3f) * (9f - 15f * f.T) + kick * kick * 48f * run * (1f - f.T);
        }

        // ---------------------------------------------------------------- what they strike

        /// <summary>Moves the striking hand or foot to what it is meant for: the poses can't know how low the other one stands.</summary>
        public void Aim(Fighter p, Fighter o, DressSkeleton own, DressSkeleton their, Vector3 at, float face, float t, float dt, float size)
        {
            Push[0] = Push[1] = Vector3.zero;
            var b = p.Act == Act.Attack ? p.Blow : null;
            if (b == null || b.Limb == Limb.Elbow) { aimed = 0f; return; }
            bool there = t >= b.At && aimed > 0f || Flat(p.At, o.At) < b.Gap + 0.5f && o.Act != Act.Avoid && o.Act != Act.Dodge && o.Act != Act.Down && o.Act != Act.Dead && o.Act != Act.Rise && o.Act != Act.Taken;
            aimed = Mathf.MoveTowards(aimed, there ? 1f : 0f, dt / 0.07f);
            if (aimed <= 0f) return;
            var q = Quaternion.AngleAxis(face * Turned, Vector3.up);
            var way = q * Vector3.forward;
            if (t < b.At)
            {
                aim = b.Height == Height.Mid ? Vector3.Lerp(their.At[DressLook.Spi], their.At[DressLook.Che], 0.55f) - way * (0.16f * size)
                    : b.Height == Height.Low ? Vector3.Lerp(their.Knees[0], their.Ankles[0], 0.45f) - way * (0.07f * size)
                    : their.Head - way * (0.10f * size) + Vector3.up * (p.Move == Sim.Move.Eyes ? 0.02f : p.Move == Sim.Move.Chin ? -0.10f : -0.02f);
            }
            float k = aimed * Smooth((t - b.At * 0.35f) / (b.At * 0.65f)) * (1f - Smooth((t - b.At - 0.03f) / 0.15f));
            if (k <= 0f) return;
            if (b.Limb == Limb.LeadFoot || b.Limb == Limb.RearFoot)
            {
                int i = b.Limb == Limb.LeadFoot ? 0 : 1;
                Stand[i].At += Vector3.ClampMagnitude(aim - Stand[i].At - way * (0.05f * size), 0.26f) * k;
                return;
            }
            Vector3 Fist(int i) { var w = q * (new Vector3(pose[i == 0 ? P.HandL : P.HandR], pose[(i == 0 ? P.HandL : P.HandR) + 1], pose[(i == 0 ? P.HandL : P.HandR) + 2]) * size) + at; return w + (w - own.At[i == 0 ? DressLook.UaL : DressLook.UaR]).normalized * (0.09f * size); }
            if (b.Limb == Limb.Both) Push[0] = Push[1] = Vector3.ClampMagnitude(aim - (Fist(0) + Fist(1)) * 0.5f, 0.24f) * k;
            else { int i = b.Limb == Limb.Lead ? 0 : 1; Push[i] = Vector3.ClampMagnitude(aim - Fist(i), 0.3f) * k; }
        }
    }
}
