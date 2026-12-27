using UnityEngine;
using Wire.Sim;

namespace Wire
{
    /// <summary>
    /// Everything it takes to draw and hear the fight at one moment. The host copies it out of WireSim; online, the same
    /// numbers go to the joiner.
    /// </summary>
    public sealed class WireState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        public float Clock = Rules.Seconds, Wind;
        /// <summary>0 while it goes on, 1 or 2 for who won, 3 for a draw.</summary>
        public int Outcome;
        public readonly Walker[] Walkers = { new Walker(), new Walker() };

        /// <summary>The latest things that happened: number n is at [n % WireSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[WireSim.Kept];
        public int MomentCount;

        public float Spot(int who) => WireSim.Way(who) * (Walkers[who].Along - Rules.Length * 0.5f);
        public float Gap => Rules.Length - Walkers[0].Along - Walkers[1].Along;

        public void Take(WireSim s, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Wind = s.Wind; Outcome = s.Outcome;
            for (int i = 0; i < 2; i++) Copy(s.Walkers[i], Walkers[i]);
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(WireState a, WireState b, float t)
        {
            scratch = b.Write(scratch);
            Read(scratch);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            Wind = Mathf.Lerp(a.Wind, b.Wind, t);
            for (int i = 0; i < 2; i++)
            {
                Walker w = Walkers[i], p = a.Walkers[i], q = b.Walkers[i];
                w.Along = Mathf.Lerp(p.Along, q.Along, t); w.Speed = Mathf.Lerp(p.Speed, q.Speed, t);
                w.Lean = Mathf.Lerp(p.Lean, q.Lean, t); w.Tilt = Mathf.Lerp(p.Tilt, q.Tilt, t); w.Effort = Mathf.Lerp(p.Effort, q.Effort, t);
                if (p.Side == q.Side) w.Swing = Watch(p.Swing, q.Swing, t);
                if (p.Blow == q.Blow) w.Since = Watch(p.Since, q.Since, t);
                w.Hurt = Watch(p.Hurt, q.Hurt, t);
                if (p.Guard == q.Guard) w.Raised = Mathf.Lerp(p.Raised, q.Raised, t);
                w.Jarred = Watch(p.Jarred, q.Jarred, t);
                if (!p.Up) w.Fallen = Watch(p.Fallen, q.Fallen, t);
            }
        }
        float[] scratch;

        /// <summary>In between two readings of a stopwatch, unless it was started again.</summary>
        static float Watch(float a, float b, float t) => b < a ? b : Mathf.Lerp(a, b, t);

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        static int Size
        {
            get
            {
                if (size == 0) { var s = new WireState { data = new float[256], writing = true }; s.Walk(); size = s.at; }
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

        static readonly WireState copier = new WireState { data = new float[64] };
        static void Copy(Walker from, Walker to)
        {
            copier.at = 0; copier.writing = true; copier.Pass(from);
            copier.at = 0; copier.writing = false; copier.Pass(to);
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Wind); Pass(ref Outcome);
            Pass(Walkers[0]); Pass(Walkers[1]);
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                // Three small numbers in one.
                int all = (int)Moments[i].Kind | Moments[i].Who << 4 | (Moments[i].Side + 1) << 5;
                Pass(ref all);
                Moments[i] = new Moment { Kind = (Happening)(all & 15), Who = all >> 4 & 1, Side = (all >> 5) - 1 };
            }
        }

        void Pass(Walker w)
        {
            Pass(ref w.Along); Pass(ref w.Speed); Pass(ref w.Lean); Pass(ref w.Tilt); Pass(ref w.Effort);
            Pass(ref w.Side); Pass(ref w.Swing);
            int blow = (int)w.Blow;
            Pass(ref blow);
            w.Blow = (Blow)blow;
            Pass(ref w.Since); Pass(ref w.Hurt); Pass(ref w.HurtSide); Pass(ref w.Fallen);
            Pass(ref w.Guard); Pass(ref w.Raised); Pass(ref w.Jarred);
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
    }

    /// <summary>Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.</summary>
    public sealed class WireStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly WireState[] ring = new WireState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public WireStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new WireState(); }

        WireState Back(int n) => ring[(count - 1 - n) % ring.Length];

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data)) return;
            count++;
            if (count > 1 && next.Time < Back(1).Time - 0.01f) // a new round: forget the old one
            {
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
                clock = next.Time;
            }
            since = 0f;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(WireState into, float dt)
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
            WireState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
