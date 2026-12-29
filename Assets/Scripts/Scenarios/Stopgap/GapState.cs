using System;
using Gap.Sim;
using UnityEngine;

namespace Gap
{
    /// <summary>
    /// Everything it takes to draw and hear the canyon at one moment. The host copies it out of GapSim. Online, the joiner builds
    /// the same canyon from the same number, so what has to be sent is the two in a hurry, the junk, and the tape.
    /// </summary>
    public sealed class GapState
    {
        /// <summary>One of the two, as far as anybody can see.</summary>
        public sealed class Man
        {
            public Vector3 At, Going;
            public float Yaw, Pitch, Pace, Wind, Reel, Best;
            /// <summary>What everything in their hands weighs.</summary>
            public float Heft;
            public float SinceShove = 9f, SinceThrow = 9f, SinceGrab = 9f, SinceTape = 9f;
            public bool Grounded, Fallen, Relieved, CanTape;
            /// <summary>What they hold, and what they could take hold of or, with full hands, tape to it. By slot, or -1.</summary>
            public int Held = -1, Near = -1;
            /// <summary>Where what they hold would lie if they let go.</summary>
            public Plan Plan;
            public Hold Hold;
            public int End = 1, Tape, Rock = -1;
            public Vector3 Eye => At + new Vector3(0f, Rules.Eye, 0f);
            public Vector3 Look => Geo.Way(Yaw, Pitch);
            public bool Free => !Fallen && !Relieved;
        }

        /// <summary>A strip of tape: on which thing, where on it, which way it faces, and how near to ripping.</summary>
        public struct Strip { public int On; public Vector3 Own, Out; public float Strain; }

        public const int MostStrips = 24;
        /// <summary>Kind of an empty slot.</summary>
        public const byte None = 63;

        /// <summary>Counts from before the start. Pace: how fast it goes by.</summary>
        public float Time, Pace, Clock = Rules.Seconds, Plane;
        public int Seed, Outcome, Drops;
        public readonly Man[] Men = { new Man(), new Man() };

        /// <summary>The latest things that happened: number n is at [n % GapSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[GapSim.Kept];
        public int MomentCount;

        /// <summary>The junk, by slot.</summary>
        public readonly byte[] Kinds = new byte[Rules.MostThings];
        public readonly Vector3[] At = new Vector3[Rules.MostThings];
        public readonly Quaternion[] Turn = new Quaternion[Rules.MostThings];
        public readonly bool[] Chute = new bool[Rules.MostThings];
        public readonly float[] Wear = new float[Rules.MostThings];
        public readonly Strip[] Strips = new Strip[MostStrips];
        public int StripCount;

        public bool Going => Outcome == 0;
        public bool Is(int slot) => slot >= 0 && Kinds[slot] < Junk.Kinds;
        public Junk Load(int who) => Is(Men[who].Held) ? Junk.Of(Kinds[Men[who].Held]) : null;

        public GapState() { for (int i = 0; i < Kinds.Length; i++) { Kinds[i] = None; Turn[i] = Quaternion.identity; } }

        public void Take(GapSim s, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Plane = s.Plane; Seed = s.Seed; Outcome = s.Outcome; Drops = s.Drops;
            for (int i = 0; i < 2; i++)
            {
                var h = s.Haulers[i];
                var m = Men[i];
                m.At = h.At; m.Going = h.Going; m.Yaw = h.Yaw; m.Pitch = h.Pitch; m.Pace = h.Pace; m.Wind = h.Wind; m.Reel = h.Reel; m.Best = h.Best; m.Heft = h.Heft; m.Plan = h.Plan;
                m.SinceShove = h.SinceShove; m.SinceThrow = h.SinceThrow; m.SinceGrab = h.SinceGrab; m.SinceTape = h.SinceTape;
                m.Grounded = h.Grounded; m.Fallen = h.Fallen; m.Relieved = h.Relieved; m.Hold = h.Hold; m.End = h.End; m.Tape = h.Tape; m.Rock = h.Rock;
                m.Held = s.SlotOf(h.Held);
                m.Near = s.Outcome != 0 ? -1 : s.SlotOf(h.Held == null ? s.InReach(i) : h.Tape > 0 ? s.TapeTo(i) : null);
                m.CanTape = s.Outcome == 0 && h.Tape > 0 && s.CanTape(i);
            }
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
            for (int i = 0; i < Kinds.Length; i++)
            {
                var t = s.Things[i];
                Kinds[i] = t == null ? None : (byte)t.Kind;
                if (t == null) continue;
                At[i] = t.Body.At; Turn[i] = t.Body.Face; Chute[i] = t.Chute; Wear[i] = t.Wear;
            }
            StripCount = 0;
            foreach (var j in s.World.Joints)
                if (j is Weld w && StripCount < MostStrips) Strips[StripCount++] = new Strip { On = s.SlotOf(w.A), Own = w.OwnA, Out = w.Out, Strain = Mathf.Clamp01(w.Strain) };
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(GapState a, GapState b, float t)
        {
            scratch = b.Write(scratch);
            Read(scratch);
            for (int i = 0; i < Kinds.Length; i++)
            {
                // Not by way of the scratch: that is rounded off.
                At[i] = b.At[i]; Turn[i] = b.Turn[i];
                if (a == b || t >= 1f || a.Kinds[i] != b.Kinds[i] || b.Kinds[i] == None || (a.At[i] - b.At[i]).sqrMagnitude > 9f) continue;
                At[i] = Vector3.Lerp(a.At[i], b.At[i], t);
                Turn[i] = Geo.Mix(a.Turn[i], b.Turn[i], t);
            }
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            Clock = Mathf.Lerp(a.Clock, b.Clock, t);
            for (int i = 0; i < 2; i++)
            {
                Man m = Men[i], p = a.Men[i], q = b.Men[i];
                if ((p.At - q.At).sqrMagnitude < 9f) m.At = Vector3.Lerp(p.At, q.At, t); // or they are back on the rim
                m.Going = Vector3.Lerp(p.Going, q.Going, t);
                m.Yaw = Geo.Wrap(p.Yaw + Geo.Wrap(q.Yaw - p.Yaw) * t); m.Pitch = Mathf.Lerp(p.Pitch, q.Pitch, t);
                m.Pace = Mathf.Lerp(p.Pace, q.Pace, t); m.Reel = Mathf.Lerp(p.Reel, q.Reel, t);
                if (q.Wind >= p.Wind) m.Wind = Mathf.Lerp(p.Wind, q.Wind, t);
                if (q.SinceShove >= p.SinceShove) m.SinceShove = Mathf.Lerp(p.SinceShove, q.SinceShove, t);
                if (q.SinceThrow >= p.SinceThrow) m.SinceThrow = Mathf.Lerp(p.SinceThrow, q.SinceThrow, t);
                if (q.SinceGrab >= p.SinceGrab) m.SinceGrab = Mathf.Lerp(p.SinceGrab, q.SinceGrab, t);
                if (q.SinceTape >= p.SinceTape) m.SinceTape = Mathf.Lerp(p.SinceTape, q.SinceTape, t);
            }
        }
        float[] scratch;

        // ---------------------------------------------------------------- on the line

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;
        public static int Size
        {
            get
            {
                if (size == 0) { var s = new GapState { data = new float[4096], writing = true }; s.Walk(); size = s.at; }
                return size;
            }
        }

        public float[] Write(float[] into)
        {
            if (into == null || into.Length != Size) into = new float[Size];
            data = into; at = 0; writing = true;
            Walk();
            return into;
        }

        public bool Read(float[] from)
        {
            if (from == null || from.Length != Size) return false;
            data = from; at = 0; writing = false;
            Walk();
            return true;
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Plane); Pass(ref Seed); Pass(ref Outcome); Pass(ref Drops);
            foreach (var m in Men)
            {
                Pass(ref m.At); Pass(ref m.Going); Pass(ref m.Yaw); Pass(ref m.Pitch); Pass(ref m.Pace); Pass(ref m.Wind); Pass(ref m.Reel); Pass(ref m.Best);
                Pass(ref m.Heft); Pass(ref m.Plan.Near); Pass(ref m.Plan.Far);
                Pass(ref m.SinceShove); Pass(ref m.SinceThrow); Pass(ref m.SinceGrab); Pass(ref m.SinceTape);
                Pass(ref m.Held); Pass(ref m.Near);
                int bits = (m.Grounded ? 1 : 0) | (m.Fallen ? 2 : 0) | (m.Relieved ? 4 : 0) | (m.CanTape ? 8 : 0) | (int)m.Hold << 4 | (m.End > 0 ? 64 : 0) | m.Tape << 7 | m.Rock + 1 << 11 | (int)m.Plan.How << 14;
                Pass(ref bits);
                m.Grounded = (bits & 1) != 0; m.Fallen = (bits & 2) != 0; m.Relieved = (bits & 4) != 0; m.CanTape = (bits & 8) != 0;
                m.Hold = (Hold)(bits >> 4 & 3); m.End = (bits & 64) != 0 ? 1 : -1; m.Tape = bits >> 7 & 15; m.Rock = (bits >> 11 & 7) - 1; m.Plan.How = (Laid)(bits >> 14 & 3);
            }
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                // Three small numbers in one. Who and What can be a little below nothing.
                int all = (int)Moments[i].Kind | Moments[i].Who + 1 << 5 | Moments[i].What + 4 << 7;
                Pass(ref all);
                Moments[i].Kind = (Happening)(all & 31); Moments[i].Who = (all >> 5 & 3) - 1; Moments[i].What = (all >> 7) - 4;
                Pass(ref Moments[i].At); Pass(ref Moments[i].Way);
            }
            for (int i = 0; i < Kinds.Length; i++)
            {
                if (writing) Packed.Put(this, i, data, at); else Packed.Get(this, i, data, at);
                at += Packed.Floats;
            }
            Pass(ref StripCount);
            for (int i = 0; i < MostStrips; i++) { Pass(ref Strips[i].On); Pass(ref Strips[i].Own); Pass(ref Strips[i].Out); Pass(ref Strips[i].Strain); }
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }

        /// <summary>
        /// One piece of junk on the line: what it is, whether it hangs on a parachute, how cracked it is, where it is to about two
        /// millimetres, and how it lies. That is 96 bits, in four floats of 24 whole ones each.
        /// </summary>
        static class Packed
        {
            public const int Floats = 4;
            const float Wide = 16f, Low = -30f, High = 24f, Near = -18f, Far = 40f, Third = 0.70711f;

            static ulong Bits(float v, float from, float to, int bits) => (ulong)Mathf.RoundToInt(Mathf.Clamp01((v - from) / (to - from)) * ((1 << bits) - 1));
            static float Value(ulong all, int from, int bits, float low, float high) => low + (high - low) * (all >> from & (1ul << bits) - 1) / ((1 << bits) - 1);

            public static void Put(GapState s, int i, float[] into, int at)
            {
                Vector3 p = s.At[i];
                ulong one = s.Kinds[i] | (s.Chute[i] ? 64ul : 0) | Bits(s.Wear[i], 0f, 1f, 5) << 7 | Bits(p.x, -Wide, Wide, 14) << 12 | Bits(p.y, Low, High, 15) << 26;
                // Three of the four numbers of a turn say what the largest one is.
                var q = Geo.Even(s.Turn[i]);
                int big = 0;
                for (int k = 1; k < 4; k++) if (Mathf.Abs(q[k]) > Mathf.Abs(q[big])) big = k;
                float sign = q[big] < 0f ? -1f : 1f;
                // z goes where there is room: some of it here, some there.
                ulong z = Bits(p.z, Near, Far, 15), two = z >> 7 | (ulong)big << 8;
                one |= (z & 127) << 41;
                for (int k = 0, bit = 10; k < 4; k++) if (k != big) { two |= Bits(q[k] * sign, -Third, Third, 12) << bit; bit += 12; }
                into[at] = one & 0xFFFFFF; into[at + 1] = one >> 24;
                into[at + 2] = two & 0xFFFFFF; into[at + 3] = two >> 24;
            }

            public static void Get(GapState s, int i, float[] from, int at)
            {
                ulong one = (ulong)from[at] | (ulong)from[at + 1] << 24, two = (ulong)from[at + 2] | (ulong)from[at + 3] << 24;
                s.Kinds[i] = (byte)(one & 63);
                s.Chute[i] = (one & 64) != 0;
                s.Wear[i] = Value(one, 7, 5, 0f, 1f);
                ulong z = one >> 41 & 127 | (two & 255) << 7;
                s.At[i] = new Vector3(Value(one, 12, 14, -Wide, Wide), Value(one, 26, 15, Low, High), Value(z, 0, 15, Near, Far));
                int big = (int)(two >> 8 & 3);
                float rest = 1f;
                var q = new Quaternion(0f, 0f, 0f, 0f);
                for (int k = 0, bit = 10; k < 4; k++) if (k != big) { float v = Value(two, bit, 12, -Third, Third); Set(ref q, k, v); rest -= v * v; bit += 12; }
                Set(ref q, big, Mathf.Sqrt(Mathf.Max(0f, rest)));
                s.Turn[i] = Geo.Even(q);
            }
            static void Set(ref Quaternion q, int k, float v) { if (k == 0) q.x = v; else if (k == 1) q.y = v; else if (k == 2) q.z = v; else q.w = v; }
        }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own turning isn't delayed: see GapView.
    /// </summary>
    public sealed class GapStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly GapState[] ring = new GapState[8];
        int count;
        float clock, since;

        public GapStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new GapState(); }

        GapState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public GapState Newest => count > 0 ? Back(0) : null;

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data)) return;
            count++;
            if (count > 1 && (next.Seed != Back(1).Seed || next.Time < Back(1).Time - 0.01f))
            {
                // A new round: forget the old one.
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
            }
            if (count == 1) clock = next.Time;
            since = 0f;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(GapState into, float dt)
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
            if (most == 0) { into.Blend(newest, newest, 1f); return true; }
            GapState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
