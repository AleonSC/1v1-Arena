using System.Collections.Generic;
using Dump.Sim;
using UnityEngine;

namespace Dump
{
    /// <summary>
    /// Everything it takes to draw and hear the pit at one moment. The host copies it out of DumpSim. Online, the joiner lays out
    /// the same rubbish from the same seed, so all that has to be sent is the two divers and whatever has moved.
    /// </summary>
    public sealed class DumpState
    {
        /// <summary>Counts from before the start. Pace: how fast it goes by.</summary>
        public float Time, Pace, Clock = Rules.Seconds, Fire;
        public int Seed, Outcome, FireBy;
        public readonly Diver[] Divers = { new Diver(), new Diver() };
        /// <summary>What each of them is looking at within reach: a piece of rubbish or -1, a part of the other one, the button.</summary>
        public readonly int[] Near = { -1, -1 };
        public readonly Limb[] On = new Limb[2];
        public readonly bool[] Button = new bool[2];
        public readonly int[] BurntBy = { -1, -1, -1, -1, -1 };
        public readonly bool[] Known = new bool[Rules.Bananas];

        /// <summary>The latest things that happened: number n is at [n % DumpSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[DumpSim.Kept];
        public int MomentCount;

        /// <summary>The loose rubbish. Kinds of the bananas change once they are burnt.</summary>
        public Kind[] Kinds = new Kind[0];
        public Vector3[] At = new Vector3[0];
        public Quaternion[] Turn = new Quaternion[0];
        public bool[] Gone = new bool[0], Awake = new bool[0];
        public sbyte[] Hand = new sbyte[0];

        public bool Going => Outcome == 0;
        public bool HasBanana(int who) => Divers[who].Item >= 0 && Kinds[Divers[who].Item] == Kind.Banana;

        public void Room(int things)
        {
            if (At.Length == things) return;
            Kinds = new Kind[things]; At = new Vector3[things]; Turn = new Quaternion[things];
            Gone = new bool[things]; Awake = new bool[things]; Hand = new sbyte[things];
        }

        public void Take(DumpSim s, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Fire = s.Fire; Seed = s.Seed; Outcome = s.Outcome; FireBy = s.FireBy;
            for (int i = 0; i < 2; i++)
            {
                Copy(s.Divers[i], Divers[i]);
                bool free = !s.Divers[i].Busy && s.Outcome == 0;
                Near[i] = free && s.Divers[i].Item < 0 ? s.Pick(i, out _) : -1;
                On[i] = free ? s.Aim(i, Rules.FoeReach, out _) : Limb.None;
                Button[i] = free && s.OnButton(i);
            }
            s.BurntBy.CopyTo(BurntBy, 0);
            s.Known.CopyTo(Known, 0);
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
            Room(s.Heap.Count);
            for (int i = 0; i < At.Length; i++)
            {
                ref var t = ref s.Heap.Things[i];
                Kinds[i] = t.Kind; At[i] = t.At; Turn[i] = t.Turn; Hand[i] = (sbyte)t.Hand;
                bool feeding = t.Feed != 0f && t.Feed < 1f;
                Gone[i] = t.Gone && !feeding;
                Awake[i] = t.Awake || t.Hand >= 0 || feeding;
            }
        }

        /// <summary>The moment `t` of the way from a to b, both on this machine.</summary>
        public void Blend(DumpState a, DumpState b, float t)
        {
            Glide(a, b, t);
            Room(b.At.Length);
            for (int i = 0; i < At.Length; i++)
            {
                Kinds[i] = b.Kinds[i]; Gone[i] = b.Gone[i]; Awake[i] = b.Awake[i]; Hand[i] = b.Hand[i];
                if (b.Awake[i]) { At[i] = Vector3.Lerp(a.At[i], b.At[i], t); Turn[i] = Geo.Mix(a.Turn[i], b.Turn[i], t); }
                else { At[i] = b.At[i]; Turn[i] = b.Turn[i]; }
            }
        }

        /// <summary>The same for everything but the rubbish. What doesn't move comes from b.</summary>
        public void Glide(DumpState a, DumpState b, float t)
        {
            scratch = b.Write(scratch, null);
            Read(scratch);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            Clock = Mathf.Lerp(a.Clock, b.Clock, t);
            if (b.Fire >= a.Fire) Fire = Mathf.Lerp(a.Fire, b.Fire, t);
            for (int i = 0; i < 2; i++)
            {
                Diver d = Divers[i], p = a.Divers[i], q = b.Divers[i];
                d.At = Vector3.Lerp(p.At, q.At, t); d.Going = Vector3.Lerp(p.Going, q.Going, t);
                d.Yaw = Geo.Wrap(p.Yaw + Geo.Wrap(q.Yaw - p.Yaw) * t); d.Pitch = Mathf.Lerp(p.Pitch, q.Pitch, t);
                d.Balance = Mathf.Lerp(p.Balance, q.Balance, t);
                if (p.Holding) d.FoeGrip = Mathf.Lerp(p.FoeGrip, q.FoeGrip, t);
                if (p.Item == q.Item) d.ItemGrip = Mathf.Lerp(p.ItemGrip, q.ItemGrip, t);
                d.Load = Mathf.Lerp(p.Load, q.Load, t); d.Stride = Mathf.Lerp(p.Stride, q.Stride, t);
                if (q.Down <= p.Down) d.Down = Mathf.Lerp(p.Down, q.Down, t);
                if (q.Wind >= p.Wind) d.Wind = Mathf.Lerp(p.Wind, q.Wind, t);
                if (q.SincePunch >= p.SincePunch) d.SincePunch = Mathf.Lerp(p.SincePunch, q.SincePunch, t);
                if (q.SinceReach >= p.SinceReach) d.SinceReach = Mathf.Lerp(p.SinceReach, q.SinceReach, t);
                if (q.SinceThrow >= p.SinceThrow) d.SinceThrow = Mathf.Lerp(p.SinceThrow, q.SinceThrow, t);
            }
        }
        float[] scratch;

        // ---------------------------------------------------------------- on the line

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;
        static int Size
        {
            get
            {
                if (size == 0) { var s = new DumpState { data = new float[1024], writing = true }; s.Walk(); size = s.at; }
                return size;
            }
        }

        /// <summary>moved: which rubbish to send along, or null.</summary>
        public float[] Write(float[] into, List<int> moved)
        {
            int long_ = Size + (moved == null ? 0 : moved.Count * Packed.Floats);
            if (into == null || into.Length != long_) into = new float[long_];
            data = into; at = 0; writing = true;
            Walk();
            if (moved != null) foreach (int i in moved) { Packed.Put(this, i, into, at); at += Packed.Floats; }
            return into;
        }

        public bool Read(float[] from)
        {
            if (from == null || from.Length < Size) return false;
            data = from; at = 0; writing = false;
            Walk();
            return true;
        }

        /// <summary>Where in an update the rubbish starts.</summary>
        public static int Loose => Size;

        static readonly DumpState copier = new DumpState { data = new float[128] };
        static void Copy(Diver from, Diver to)
        {
            copier.at = 0; copier.writing = true; copier.Pass(from);
            copier.at = 0; copier.writing = false; copier.Pass(to);
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Fire); Pass(ref Seed); Pass(ref Outcome); Pass(ref FireBy);
            for (int i = 0; i < 2; i++)
            {
                Pass(Divers[i]);
                int on = (int)On[i];
                Pass(ref Near[i]); Pass(ref on); Pass(ref Button[i]);
                On[i] = (Limb)on;
            }
            for (int i = 0; i < Rules.Bananas; i++) { Pass(ref BurntBy[i]); Pass(ref Known[i]); }
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                // Three small numbers in one.
                int all = (int)Moments[i].Kind | Moments[i].Who << 5 | Moments[i].What << 7;
                Pass(ref all);
                Moments[i].Kind = (Happening)(all & 31); Moments[i].Who = all >> 5 & 3; Moments[i].What = all >> 7;
                Pass(ref Moments[i].At); Pass(ref Moments[i].Way);
            }
        }

        void Pass(Diver d)
        {
            Pass(ref d.At); Pass(ref d.Going); Pass(ref d.Yaw); Pass(ref d.Pitch); Pass(ref d.Grounded); Pass(ref d.Tossed);
            Pass(ref d.Item); Pass(ref d.ItemGrip); Pass(ref d.Holding); Pass(ref d.FoeGrip); Pass(ref d.NoHold); Pass(ref d.Balance);
            Pass(ref d.Down); Pass(ref d.Stumble); Pass(ref d.Safe); Pass(ref d.Wind); Pass(ref d.SincePunch); Pass(ref d.SinceReach); Pass(ref d.SinceThrow);
            Pass(ref d.PunchLeft); Pass(ref d.Load); Pass(ref d.Stride); Pass(ref d.Score);
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref bool v) { float f = v ? 1f : 0f; Pass(ref f); v = f > 0.5f; }
        void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }
    }

    /// <summary>
    /// One piece of rubbish on the line: which it is, whether it is burnt, a peel or in somebody's hand, where it is to about three
    /// millimetres, and how it lies. That is 90 bits, in four floats of 24 whole ones each.
    /// </summary>
    public struct Packed
    {
        public const int Floats = 4;
        const float Wide = 25f, Low = -1.5f, Tall = 13.5f, Third = 0.70711f;

        public int Which;
        public bool Peel, Gone;
        public sbyte Hand;
        public Vector3 At;
        public Quaternion Turn;

        static ulong Bits(float v, float from, float to, int bits) => (ulong)Mathf.RoundToInt(Mathf.Clamp01((v - from) / (to - from)) * ((1 << bits) - 1));
        static float Value(ulong all, int from, int bits, float low, float high) => low + (high - low) * (all >> from & (1ul << bits) - 1) / ((1 << bits) - 1);

        public static void Put(DumpState s, int i, float[] into, int at)
        {
            Vector3 p = s.At[i];
            ulong one = (uint)i | (s.Kinds[i] == Kind.Peel ? 1ul << 11 : 0) | (s.Gone[i] ? 1ul << 12 : 0) | (ulong)(byte)(s.Hand[i] + 1) << 13 | Bits(p.x, -Wide, Wide, 14) << 16 | Bits(p.z, -Wide, Wide, 14) << 30;
            // Three of the four numbers of a turn say what the largest one is.
            var q = Geo.Even(s.Turn[i]);
            int big = 0;
            for (int k = 1; k < 4; k++) if (Mathf.Abs(q[k]) > Mathf.Abs(q[big])) big = k;
            float sign = q[big] < 0f ? -1f : 1f;
            ulong two = Bits(p.y, Low, Tall, 13) | (ulong)big << 13;
            for (int k = 0, bit = 15; k < 4; k++) if (k != big) { two |= Bits(q[k] * sign, -Third, Third, 11) << bit; bit += 11; }
            into[at] = one & 0xFFFFFF; into[at + 1] = one >> 24;
            into[at + 2] = two & 0xFFFFFF; into[at + 3] = two >> 24;
        }

        public static Packed Get(float[] from, int at)
        {
            ulong one = (ulong)from[at] | (ulong)from[at + 1] << 24, two = (ulong)from[at + 2] | (ulong)from[at + 3] << 24;
            var p = new Packed { Which = (int)(one & 2047), Peel = (one >> 11 & 1) != 0, Gone = (one >> 12 & 1) != 0, Hand = (sbyte)((int)(one >> 13 & 3) - 1) };
            p.At = new Vector3(Value(one, 16, 14, -Wide, Wide), Value(two, 0, 13, Low, Tall), Value(one, 30, 14, -Wide, Wide));
            int big = (int)(two >> 13 & 3);
            float rest = 1f;
            for (int k = 0, bit = 15; k < 4; k++) if (k != big) { float v = Value(two, bit, 11, -Third, Third); p.Turn[k] = v; rest -= v * v; bit += 11; }
            p.Turn[big] = Mathf.Sqrt(Mathf.Max(0f, rest));
            p.Turn = Geo.Even(p.Turn);
            return p;
        }
    }

    /// <summary>Host: decides which rubbish goes into an update. Any update may get lost, so what lies still is repeated now and then.</summary>
    public sealed class DumpPost
    {
        const int MostAwake = 110, Resting = 22;
        readonly List<int> awake = new List<int>(), rest = new List<int>(), send = new List<int>();
        readonly System.Random dice = new System.Random();
        float[] since = new float[0];
        float[] sent;
        float last;

        public float[] Write(DumpState s, Heap heap)
        {
            if (since.Length != s.At.Length) { since = new float[s.At.Length]; for (int i = 0; i < since.Length; i++) since[i] = 9f; }
            float dt = Mathf.Max(0f, s.Time - last);
            last = s.Time;
            awake.Clear(); rest.Clear(); send.Clear();
            for (int i = 0; i < s.At.Length; i++)
            {
                since[i] = s.Awake[i] ? 0f : since[i] + dt;
                // What has only just come to rest is sent a little longer.
                if (since[i] < 0.3f) { if (i < Rules.Bananas || s.Hand[i] >= 0) send.Add(i); else awake.Add(i); }
                else if (heap.Things[i].Moved) rest.Add(i);
            }
            Some(awake, MostAwake); Some(rest, Resting);
            return sent = s.Write(sent, send);
        }

        void Some(List<int> from, int most)
        {
            int n = Mathf.Min(most, from.Count), start = n < from.Count ? dice.Next(from.Count) : 0;
            for (int k = 0; k < n; k++) send.Add(from[(start + k) % from.Count]);
        }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own turning isn't delayed: see DumpView.
    /// </summary>
    public sealed class DumpStream
    {
        const float Delay = 0.05f, Lost = 0.3f, Beat = 0.034f;
        const int Back_ = 4;

        struct Spot { public float Time; public Packed Is; }

        readonly Piles piles;
        readonly DumpState[] ring = new DumpState[8];
        Spot[] spots = new Spot[0]; // the last few of every piece of rubbish
        int[] told = new int[0];
        Kind[] kinds = new Kind[0];
        int count, seed = -1; // updates received; the newest is Back(0)
        float clock, since;

        public DumpStream(Piles piles) { this.piles = piles; for (int i = 0; i < ring.Length; i++) ring[i] = new DumpState(); }

        DumpState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null. It says nothing about the rubbish.</summary>
        public DumpState Newest => count > 0 ? Back(0) : null;

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data)) return;
            count++;
            if (count > 1 && (next.Seed != seed || next.Time < Back(1).Time - 0.01f))
            {
                // A new round: forget the old one.
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
            }
            if (next.Seed != seed || count == 1) { Lay(next.Seed); clock = next.Time; }
            since = 0f;
            for (int at = DumpState.Loose; at + Packed.Floats <= data.Length; at += Packed.Floats)
            {
                var p = Packed.Get(data, at);
                if (p.Which >= told.Length) continue;
                ref int n = ref told[p.Which];
                int row = p.Which * Back_;
                var was = spots[row + (n + Back_ - 1) % Back_];
                if (next.Time <= was.Time) continue;
                // It has been lying there until just now.
                if (next.Time - was.Time > Beat * 3f) { was.Time = next.Time - Beat; spots[row + n++ % Back_] = was; }
                spots[row + n++ % Back_] = new Spot { Time = next.Time, Is = p };
            }
        }

        void Lay(int with)
        {
            seed = with;
            var laid = piles.Deal(seed);
            spots = new Spot[laid.Count * Back_]; told = new int[laid.Count]; kinds = new Kind[laid.Count];
            for (int i = 0; i < laid.Count; i++)
            {
                kinds[i] = laid[i].Kind;
                for (int k = 0; k < Back_; k++) spots[i * Back_ + k] = new Spot { Time = -1f, Is = new Packed { Which = i, Hand = -1, At = laid[i].At, Turn = laid[i].Turn } };
                told[i] = Back_;
            }
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(DumpState into, float dt)
        {
            if (count == 0) return false;
            var newest = Back(0);
            since += dt;
            float target = newest.Time + (since - Delay) * newest.Pace;
            clock += dt * newest.Pace;
            if (Mathf.Abs(target - clock) > Lost) clock = target;
            clock = Mathf.Min(Mathf.Lerp(clock, target, 1f - Mathf.Exp(-4f * dt)), newest.Time);
            int older = 1, most = Mathf.Min(count, ring.Length) - 1;
            while (older < most && Back(older).Time > clock) older++;
            if (most == 0) into.Glide(newest, newest, 1f);
            else { DumpState a = Back(older), b = Back(older - 1); into.Glide(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock))); }

            into.Room(kinds.Length);
            for (int i = 0; i < kinds.Length; i++)
            {
                int row = i * Back_, n = told[i];
                Spot b = spots[row + (n - 1) % Back_], a = b;
                for (int k = 2; k <= Back_ && a.Time > clock; k++) { b = a; a = spots[row + (n - k) % Back_]; }
                float t = b.Time > a.Time ? Mathf.Clamp01((clock - a.Time) / (b.Time - a.Time)) : 1f;
                into.At[i] = Vector3.Lerp(a.Is.At, b.Is.At, t);
                into.Turn[i] = t >= 1f ? b.Is.Turn : Geo.Mix(a.Is.Turn, b.Is.Turn, t);
                into.Kinds[i] = b.Is.Peel ? Kind.Peel : kinds[i];
                into.Gone[i] = b.Is.Gone;
                into.Awake[i] = clock - b.Time < 0.1f;
                into.Hand[i] = b.Is.Hand;
            }
            return true;
        }
    }
}
