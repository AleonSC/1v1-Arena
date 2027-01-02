using System;
using UnityEngine;

namespace Push.Sim
{
    /// <summary>
    /// All there is to see of the game at one moment, and what goes over the line. The host takes one after each step of the game;
    /// the joiner gets them through Stream. Whoever draws it can't tell the difference.
    /// </summary>
    public sealed class Scene
    {
        public const int Most = Rules.MostBodies;
        public enum Is : byte { Nothing, Coin, Big }

        /// <summary>One end of the table, as far as it can be seen.</summary>
        public struct Side
        {
            public float X, RamX, Out, GateZ, GateUp, Tray, Magnet, Tilt;
            /// <summary>How ready each Act is, 0 to 1.</summary>
            public float Ram, Gate, Pull, Lean, Big;
            public float this[Act a] => a == Act.Ram ? Ram : a == Act.Gate ? Gate : a == Act.Magnet ? Pull : a == Act.Tilt ? Lean : a == Act.Big ? Big : 1f;
        }

        public float Time, Lean, Shake, Clink, Slide, Hit;
        public bool Over, Rushed;
        public int Winner = -1;
        public readonly Side[] Sides = new Side[2];
        /// <summary>Everything on the table. Number 0 is the statue.</summary>
        public readonly Vector3[] At = new Vector3[Most];
        public readonly Quaternion[] Turn = new Quaternion[Most];
        public readonly Is[] What = new Is[Most];
        public readonly float[] Speed = new float[Most];
        public int Count;

        public Vector3 Statue => At[0];
        public float Left => Mathf.Max(0f, Rules.Seconds - Time);
        /// <summary>How far the statue is towards a player's edge: 0 in the middle, 1 on the edge.</summary>
        public float Danger(int who) => -Game.Way(who) * At[0].z / Rules.HalfLong;

        public Scene() { for (int i = 0; i < Most; i++) Turn[i] = Quaternion.identity; }

        public void Take(Game g)
        {
            Time = g.Time; Lean = g.Lean; Shake = g.Shake; Over = g.Over; Rushed = g.Rushed; Winner = g.Winner;
            Clink = g.Pile.Clink; Slide = g.Pile.Slide; Hit = g.Pile.StatueHit;
            for (int p = 0; p < 2; p++)
            {
                var e = g.Ends[p];
                Sides[p] = new Side
                {
                    X = e.X, RamX = e.RamX, Out = e.Out, GateZ = e.GateZ, GateUp = e.GateUp, Tray = e.Tray, Magnet = e.Magnet, Tilt = e.Tilt,
                    Ram = e.Ready(Act.Ram), Gate = e.Ready(Act.Gate), Pull = e.Ready(Act.Magnet), Lean = e.Ready(Act.Tilt), Big = e.Ready(Act.Big),
                };
            }
            Count = g.Pile.Count;
            for (int i = 0; i < Most; i++)
            {
                if (i >= Count || !g.Pile.D[i].On) { What[i] = Is.Nothing; Speed[i] = 0f; continue; }
                ref var d = ref g.Pile.D[i];
                At[i] = d.At; Turn[i] = d.Turn; What[i] = d.R > 1f && i > 0 ? Is.Big : Is.Coin;
                Speed[i] = d.Awake ? d.Going.magnitude + d.Spin.magnitude * d.R + 0.01f : 0f;
            }
        }

        /// <summary>What there is between two moments. Things that have jumped from one place to another don't glide.</summary>
        public void Glide(Scene a, Scene b, float t)
        {
            Between(a, b, t);
            Count = b.Count;
            for (int i = 0; i < b.Count; i++) { What[i] = b.What[i]; Speed[i] = b.Speed[i]; if (What[i] != Is.Nothing) Move(i, a.At[i], a.Turn[i], b.At[i], b.Turn[i], a.What[i] == b.What[i] ? t : 1f); }
        }

        void Move(int i, Vector3 from, Quaternion was, Vector3 to, Quaternion now, float t)
        {
            if (t >= 1f || (from - to).sqrMagnitude > 9f) { At[i] = to; Turn[i] = now; }
            else { At[i] = Vector3.Lerp(from, to, t); Turn[i] = Mix(was, now, t); }
        }

        /// <summary>All but what lies on the table.</summary>
        void Between(Scene a, Scene b, float t)
        {
            Time = Mathf.Lerp(a.Time, b.Time, t); Lean = Mathf.Lerp(a.Lean, b.Lean, t); Shake = Mathf.Lerp(a.Shake, b.Shake, t);
            Clink = b.Clink; Slide = b.Slide; Hit = b.Hit; Over = b.Over; Rushed = b.Rushed; Winner = b.Winner;
            for (int p = 0; p < 2; p++)
            {
                Side s = b.Sides[p], o = a.Sides[p];
                s.X = Mathf.Lerp(o.X, s.X, t);
                if (o.RamX == s.RamX || s.Out <= 0f) s.RamX = Mathf.Lerp(o.RamX, s.RamX, t);
                s.Out = Mathf.Lerp(o.Out, s.Out, t);
                if (o.GateUp > 0f && s.GateUp > 0f || s.GateZ == o.GateZ) s.GateUp = Mathf.Lerp(o.GateUp, s.GateUp, t);
                Sides[p] = s;
            }
        }

        static Quaternion Mix(Quaternion a, Quaternion b, float t)
        {
            float s = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0f ? -1f : 1f, u = 1f - t;
            float x = a.x * u + b.x * s * t, y = a.y * u + b.y * s * t, z = a.z * u + b.z * s * t, w = a.w * u + b.w * s * t, l = 1f / Mathf.Sqrt(x * x + y * y + z * z + w * w + 1e-12f);
            return new Quaternion(x * l, y * l, z * l, w * l);
        }

        // ---------------------------------------------------------------- on the line

        const int PerSide = 13;
        /// <summary>How many numbers all but the coins take, and how many a coin takes.</summary>
        public const int Header = 11 + 7 + 2 * PerSide, Each = 3;

        void Write(float[] d, int at)
        {
            d[at++] = Time; d[at++] = Lean; d[at++] = Shake; d[at++] = Clink; d[at++] = Slide; d[at++] = Hit; d[at++] = Over ? 1f : 0f; d[at++] = Rushed ? 1f : 0f; d[at++] = Winner; d[at++] = Count; d[at++] = 0f;
            d[at++] = At[0].x; d[at++] = At[0].y; d[at++] = At[0].z; d[at++] = Turn[0].x; d[at++] = Turn[0].y; d[at++] = Turn[0].z; d[at++] = Turn[0].w;
            foreach (var s in Sides)
            {
                d[at++] = s.X; d[at++] = s.RamX; d[at++] = s.Out; d[at++] = s.GateZ; d[at++] = s.GateUp; d[at++] = s.Tray; d[at++] = s.Magnet; d[at++] = s.Tilt;
                d[at++] = s.Ram; d[at++] = s.Gate; d[at++] = s.Pull; d[at++] = s.Lean; d[at++] = s.Big;
            }
        }

        bool Read(float[] d, int at)
        {
            if (d.Length < at + Header) return false;
            for (int i = at; i < d.Length; i++) if (float.IsNaN(d[i]) || float.IsInfinity(d[i])) return false;
            Time = d[at++]; Lean = d[at++]; Shake = d[at++]; Clink = d[at++]; Slide = d[at++]; Hit = d[at++]; Over = d[at++] != 0f; Rushed = d[at++] != 0f; Winner = Mathf.Clamp((int)d[at++], -1, 1); Count = Mathf.Clamp((int)d[at++], 1, Most); at++;
            At[0] = new Vector3(d[at++], d[at++], d[at++]); Turn[0] = new Quaternion(d[at++], d[at++], d[at++], d[at++]); What[0] = Is.Coin;
            for (int p = 0; p < 2; p++)
                Sides[p] = new Side
                {
                    X = d[at++], RamX = d[at++], Out = d[at++], GateZ = d[at++], GateUp = d[at++], Tray = d[at++], Magnet = d[at++], Tilt = d[at++],
                    Ram = d[at++], Gate = d[at++], Pull = d[at++], Lean = d[at++], Big = d[at++],
                };
            return true;
        }

        const float Wide = 5.2f, Long = 13f, Low = -2f, Tall = 7f, Third = 0.70711f;
        static ulong Bits(float v, float from, float to, int bits) => (ulong)Mathf.RoundToInt(Mathf.Clamp01((v - from) / (to - from)) * ((1 << bits) - 1));
        static float Value(ulong all, int from, int bits, float low, float high) => low + (high - low) * (all >> from & (1ul << bits) - 1) / ((1 << bits) - 1);

        /// <summary>A coin in three numbers, 24 bits in each: a float holds no more whole ones.</summary>
        void Put(int i, float[] d, int at)
        {
            ulong one = (uint)i | (ulong)What[i] << 10 | Bits(At[i].x, -Wide, Wide, 12) << 12 | Bits(At[i].z, -Long, Long, 12) << 24 | Bits(At[i].y, Low, Tall, 10) << 36;
            // Three of the four numbers of a turn say what the largest one is
            var q = Turn[i];
            int big = 0;
            for (int k = 1; k < 4; k++) if (Mathf.Abs(q[k]) > Mathf.Abs(q[big])) big = k;
            float sign = q[big] < 0f ? -1f : 1f;
            ulong two = (ulong)big;
            for (int k = 0, bit = 2; k < 4; k++) if (k != big) { two |= Bits(q[k] * sign, -Third, Third, 8) << bit; bit += 8; }
            one |= (two & 3) << 46;
            d[at] = one & 0xFFFFFF; d[at + 1] = one >> 24; d[at + 2] = two >> 2;
        }

        static int Get(float[] d, int at, out Is what, out Vector3 spot, out Quaternion turn)
        {
            ulong one = (ulong)Mathf.Max(0f, d[at]) | (ulong)Mathf.Max(0f, d[at + 1]) << 24, two = (ulong)Mathf.Max(0f, d[at + 2]);
            what = (Is)Mathf.Min(2, (int)(one >> 10 & 3));
            spot = new Vector3(Value(one, 12, 12, -Wide, Wide), Value(one, 36, 10, Low, Tall), Value(one, 24, 12, -Long, Long));
            int big = (int)(one >> 46 & 3);
            float u = Value(two, 0, 8, -Third, Third), v = Value(two, 8, 8, -Third, Third), w = Value(two, 16, 8, -Third, Third), most = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u - v * v - w * w));
            turn = big == 0 ? new Quaternion(most, u, v, w) : big == 1 ? new Quaternion(u, most, v, w) : big == 2 ? new Quaternion(u, v, most, w) : new Quaternion(u, v, w, most);
            return (int)(one & 1023);
        }

        /// <summary>
        /// Host: decides which coins go into an update. The fast ones always, the slow ones every other time, and what lies still now
        /// and then, since any update may get lost.
        /// </summary>
        public sealed class Post
        {
            const int AtMost = 230;
            readonly float[] owed = new float[Most];
            readonly Is[] was = new Is[Most];
            readonly int[] send = new int[AtMost];
            float[] data;
            int start;

            public Post() { for (int i = 0; i < Most; i++) owed[i] = 1f; }

            /// <summary>before: how many numbers to leave free at the front.</summary>
            public float[] Write(Scene s, int before)
            {
                int n = 0;
                for (int k = 0; k < Most; k++)
                {
                    int i = (start + k) % Most;
                    if (i == 0) continue;
                    if (s.What[i] != was[i]) { was[i] = s.What[i]; owed[i] = 4f; } // told a few times over
                    owed[i] = Mathf.Min(4f, owed[i] + (s.What[i] == Is.Nothing ? 0.02f : s.Speed[i] > 0.7f ? 1f : s.Speed[i] > 0f ? 0.5f : 0.07f));
                    if (owed[i] < 1f || n >= AtMost) continue;
                    owed[i] -= 1f;
                    send[n++] = i;
                }
                start = (start + 211) % Most;
                int size = before + Header + n * Each;
                if (data == null || data.Length != size) data = new float[size];
                s.Write(data, before);
                for (int k = 0; k < n; k++) s.Put(send[k], data, before + Header + k * Each);
                return data;
            }
        }

        /// <summary>Joiner: plays the host's updates back a moment late, so that there is nearly always one on either side to glide between.</summary>
        public sealed class Stream
        {
            const float Delay = 0.06f, Lost = 0.4f, Beat = 0.034f;
            const int Back_ = 4;
            struct Spot { public float Time; public Vector3 At; public Quaternion Turn; public Is What; }

            readonly Scene[] ring = new Scene[8];
            readonly Spot[] spots = new Spot[Most * Back_];
            readonly int[] told = new int[Most];
            int count;
            float clock, since;

            public Stream() { for (int i = 0; i < ring.Length; i++) ring[i] = new Scene(); }
            Scene Back(int n) => ring[(count - 1 - n) % ring.Length];
            /// <summary>The last update as it came, or null. It says nothing about the coins.</summary>
            public Scene Newest => count > 0 ? Back(0) : null;

            public void Clear() { count = 0; Array.Clear(told, 0, told.Length); Array.Clear(spots, 0, spots.Length); }

            public bool Add(float[] d, int before)
            {
                var next = ring[count % ring.Length];
                if (!next.Read(d, before)) return false;
                if (count > 0 && next.Time < Back(0).Time && next.Time > Back(0).Time - 1f) return false; // overtaken on the way
                count++;
                if (count == 1) clock = next.Time;
                since = 0f;
                for (int at = before + Header; at + Each <= d.Length; at += Each)
                {
                    int i = Get(d, at, out var what, out var spot, out var turn);
                    if (i < 1 || i >= Most) continue;
                    ref int n = ref told[i];
                    var last = spots[i * Back_ + (n + Back_ - 1) % Back_];
                    if (n > 0 && next.Time <= last.Time) continue;
                    // It has been lying there until just now
                    if (n > 0 && next.Time - last.Time > Beat * 4f) { last.Time = next.Time - Beat; spots[i * Back_ + n++ % Back_] = last; }
                    spots[i * Back_ + n++ % Back_] = new Spot { Time = next.Time, At = spot, Turn = turn, What = what };
                }
                return true;
            }

            /// <summary>What it looks like now. False until something has arrived.</summary>
            public bool Sample(Scene into, float dt, float pace)
            {
                if (count == 0) return false;
                var newest = Back(0);
                since += dt;
                float target = newest.Time + (since - Delay) * pace;
                clock += dt * pace;
                if (Mathf.Abs(target - clock) > Lost) clock = target;
                clock = Mathf.Min(Mathf.Lerp(clock, target, 1f - Mathf.Exp(-4f * dt)), newest.Time);
                int older = 1, most = Mathf.Min(count, ring.Length) - 1;
                while (older < most && Back(older).Time > clock) older++;
                Scene a = most == 0 ? newest : Back(older), b = most == 0 ? newest : Back(older - 1);
                float part = b.Time > a.Time ? Mathf.Clamp01((clock - a.Time) / (b.Time - a.Time)) : 1f;
                into.Between(a, b, part);
                into.What[0] = Is.Coin;
                into.Move(0, a.At[0], a.Turn[0], b.At[0], b.Turn[0], part);
                into.Count = Most;
                for (int i = 1; i < Most; i++)
                {
                    int n = told[i], row = i * Back_;
                    if (n == 0) { into.What[i] = Is.Nothing; continue; }
                    Spot q = spots[row + (n - 1) % Back_], p = q;
                    for (int k = 2; k <= Back_ && k <= n && p.Time > clock; k++) { q = p; p = spots[row + (n - k) % Back_]; }
                    float t = q.Time > p.Time ? Mathf.Clamp01((clock - p.Time) / (q.Time - p.Time)) : 1f;
                    into.What[i] = t < 1f && q.What == Is.Nothing ? p.What : q.What;
                    if (q.What == Is.Nothing) { q.At = p.At; q.Turn = p.Turn; }
                    if (into.What[i] != Is.Nothing) into.Move(i, p.At, p.Turn, q.At, q.Turn, p.What == Is.Nothing ? 1f : t);
                    into.Speed[i] = clock - q.Time < 0.1f ? 1f : 0f;
                }
                return true;
            }
        }
    }
}
