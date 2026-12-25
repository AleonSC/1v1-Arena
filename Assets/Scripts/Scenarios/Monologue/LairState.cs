using Lair.Sim;
using UnityEngine;

namespace Lair
{
    /// <summary>
    /// Everything it takes to draw and hear the lair at one moment. The host copies it out of LairSim; online, the same
    /// numbers go to the joiner.
    /// </summary>
    public sealed class LairState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        public float Clock = Rules.Seconds;
        /// <summary>0 while it goes on, 1 for the hero, 2 for the villain; Late: help arrived.</summary>
        public int Outcome;
        public bool Late;
        /// <summary>Which player is the hero.</summary>
        public int HeroIs;
        /// <summary>Seconds since it was decided.</summary>
        public float Over;
        public readonly Hero Hero = new Hero();
        public readonly Villain Villain = new Villain();
        public readonly TrapState[] Traps = new TrapState[Plan.Traps];
        public readonly Goon[] Goons = new Goon[Rules.Goons];

        /// <summary>The latest things that happened: number n is at [n % LairSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[LairSim.Kept];
        public int MomentCount;

        /// <summary>How high the hero is over the dock.</summary>
        public float Height => Hero.Floor * Plan.Pitch + Hero.Y;
        public float Charge => LairSim.ChargeOf(Villain);
        public Speech.Sentence Line => Speech.All[Villain.Speech][Mathf.Min(Villain.Sentence, Speech.All[Villain.Speech].Length - 1)];

        public void Take(LairSim s, int heroIs, float over, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Outcome = s.Outcome; Late = s.Late; HeroIs = heroIs; Over = over;
            copier.at = 0; copier.writing = true; copier.Pass(s.Hero); copier.Pass(s.Villain);
            copier.at = 0; copier.writing = false; copier.Pass(Hero); copier.Pass(Villain);
            s.Traps.CopyTo(Traps, 0);
            s.Goons.CopyTo(Goons, 0);
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(LairState a, LairState b, float t)
        {
            scratch = b.Write(scratch);
            Read(scratch);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            Clock = Mathf.Lerp(a.Clock, b.Clock, t);
            Over = Mathf.Lerp(a.Over, b.Over, t);
            Hero h = Hero, p = a.Hero, q = b.Hero;
            if (Mathf.Abs(p.X - q.X) < 1f && (p.Floor == q.Floor || p.Doing == Doing.Falling))
            {
                h.X = Mathf.Lerp(p.X, q.X, t);
                h.Y = Mathf.Lerp(a.Height, b.Height, t) - h.Floor * Plan.Pitch; // a fall goes on through the floor
            }
            h.Speed = Mathf.Lerp(p.Speed, q.Speed, t); h.Rise = Mathf.Lerp(p.Rise, q.Rise, t);
            if (p.Doing == q.Doing) h.Since = Watch(p.Since, q.Since, t);
            Villain v = Villain, y = a.Villain, z = b.Villain;
            if (y.Sentence == z.Sentence) v.Into = Watch(y.Into, z.Into, t);
            v.Talk = Watch(y.Talk, z.Talk, t);
            for (int i = 0; i < Traps.Length; i++) if (a.Traps[i].Phase == b.Traps[i].Phase) Traps[i].Since = Watch(a.Traps[i].Since, b.Traps[i].Since, t);
            for (int i = 0; i < Goons.Length; i++)
            {
                if (Mathf.Abs(a.Goons[i].X - b.Goons[i].X) < 1f) Goons[i].X = Mathf.Lerp(a.Goons[i].X, b.Goons[i].X, t);
                if (a.Goons[i].Doing == b.Goons[i].Doing) Goons[i].Since = Watch(a.Goons[i].Since, b.Goons[i].Since, t);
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
        static readonly LairState copier = new LairState { data = new float[64] };

        static int Size
        {
            get
            {
                if (size == 0) { var s = new LairState { data = new float[256], writing = true }; s.Walk(); size = s.at; }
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
            int ends = Outcome | (Late ? 4 : 0) | HeroIs << 3;
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Over); Pass(ref ends);
            Outcome = ends & 3; Late = (ends & 4) != 0; HeroIs = ends >> 3 & 1;
            Pass(Hero); Pass(Villain);
            for (int i = 0; i < Traps.Length; i++)
            {
                // Its phase, whether the beam is high, and the time in steps of five milliseconds.
                int all = (int)Traps[i].Phase | (Traps[i].High ? 4 : 0) | Mathf.RoundToInt(Traps[i].Since * 200f) << 3;
                Pass(ref all);
                if (!writing) Traps[i] = new TrapState { Phase = (Phase)(all & 3), High = (all & 4) != 0, Since = (all >> 3) / 200f };
            }
            for (int i = 0; i < Goons.Length; i++)
            {
                ref var g = ref Goons[i];
                int all = (int)g.Doing | g.Floor << 3 | (g.Facing > 0 ? 64 : 0) | (Mathf.RoundToInt(g.Door * 10f) + 200) << 7;
                Pass(ref all); Pass(ref g.X); Pass(ref g.Since);
                g.Doing = (GoonDoing)(all & 7); g.Floor = all >> 3 & 7; g.Facing = (all & 64) != 0 ? 1 : -1; g.Door = ((all >> 7) - 200) / 10f;
            }
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                ref var m = ref Moments[i];
                int all = (int)m.Kind | m.What << 5 | m.Floor << 9 | Mathf.RoundToInt((m.X + 20f) * 20f) << 12; // 22 bits: a float holds 24
                Pass(ref all);
                if (!writing) m = new Moment { Kind = (Happening)(all & 31), What = all >> 5 & 15, Floor = all >> 9 & 7, X = (all >> 12) / 20f - 20f };
            }
        }

        void Pass(Hero h)
        {
            int all = h.Floor | (h.Facing > 0 ? 8 : 0) | (int)h.Doing << 4 | (int)h.About << 8;
            Pass(ref all);
            h.Floor = all & 7; h.Facing = (all & 8) != 0 ? 1 : -1; h.Doing = (Doing)(all >> 4 & 15); h.About = (Trap)(all >> 8 & 7);
            Pass(ref h.X); Pass(ref h.Y); Pass(ref h.Speed); Pass(ref h.Rise); Pass(ref h.Since); Pass(ref h.From); Pass(ref h.Still); Pass(ref h.Safe); Pass(ref h.Chance);
        }

        void Pass(Villain v)
        {
            int all = v.Hand | v.Speech << 2 | v.Sentence << 4;
            Pass(ref all);
            v.Hand = all & 3; v.Speech = all >> 2 & 3; v.Sentence = all >> 4;
            Pass(ref v.Into); Pass(ref v.Roll); Pass(ref v.Talk); Pass(ref v.Lost); Pass(ref v.Busy);
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
    }

    /// <summary>Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.</summary>
    public sealed class LairStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly LairState[] ring = new LairState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public LairStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new LairState(); }

        LairState Back(int n) => ring[(count - 1 - n) % ring.Length];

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
        public bool Sample(LairState into, float dt)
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
            LairState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
