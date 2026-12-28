using Tiny.Sim;
using UnityEngine;

namespace Tiny
{
    /// <summary>
    /// Everything it takes to draw and hear the game at one moment. The host copies it out of TownSim; online, the same
    /// numbers go to the joiner, who draws from them too.
    /// </summary>
    public sealed class TownState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        /// <summary>Which player is the giant.</summary>
        public int Big;
        public float Clock = Rules.Seconds;
        public int Outcome;

        // The same boxes the simulation keeps its numbers in; only what is seen is filled in.
        public readonly Runner Runner = new Runner();
        public readonly Giant Giant = new Giant();
        public readonly Sim.Train Train = new Sim.Train();
        public readonly Decoy Decoy = new Decoy();
        public readonly Hint Hint = new Hint();
        public readonly bool[] Broken = new bool[Town.Things.Length], Got = new bool[Rules.Gems];
        public readonly int[] Gems = new int[Rules.Gems];

        /// <summary>The house whose roof the giant could lift, the wagon the tiny one could climb into, or -1.</summary>
        public int Liftable = -1, Boardable = -1;

        /// <summary>The latest things that happened: number n is at [n % TownSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[TownSim.Kept];
        public int MomentCount;

        public int Small => 1 - Big;
        public bool Indoors(Vector2 p) { int h = Town.HouseAt(p); return h >= 0 && h != Giant.Open; }

        /// <summary>Where a gem is, and how high up.</summary>
        public Vector3 GemAt(int gem)
        {
            if (Gems[gem] < Town.GemSpots.Length) { var at = Town.GemSpots[Gems[gem]].At; return new Vector3(at.x, 0.5f, at.y); }
            Train.Wagon(Town.GemWagon, out var on, out float yaw);
            on -= TownSim.Heading(yaw) * 1.1f;
            return new Vector3(on.x, 1.95f, on.y);
        }

        public void Take(TownSim s, int big, float pace)
        {
            Time = s.Time; Pace = pace; Big = big; Clock = s.Clock; Outcome = s.Outcome;
            Runner a = Runner, b = s.Runner;
            a.At = b.At; a.Going = b.Going; a.Yaw = b.Yaw; a.Pitch = b.Pitch; a.Duck = b.Duck; a.Low = b.Low; a.Sunk = b.Sunk; a.Crack = b.Crack; a.Hop = b.Hop;
            a.Dive = b.Dive; a.DiveRest = b.DiveRest; a.Down = b.Down; a.Shield = b.Shield; a.Riding = b.Riding; a.Gems = b.Gems; a.Decoys = b.Decoys; a.Digging = b.Digging; a.Dug = b.Dug;
            a.Seen = b.Seen; a.Shown = b.Shown; a.Heat = b.Heat; a.Exposed = b.Exposed; a.Posing = b.Posing;
            Giant g = Giant, h = s.Giant;
            g.Round = h.Round; g.Rise = h.Rise; g.Pace = h.Pace; g.Aim = h.Aim; g.Spot = h.Spot; g.Firing = h.Firing; g.Warm = h.Warm; g.Charge = h.Charge; g.Spent = h.Spent;
            g.Glass = h.Glass; g.GlassLeft = h.GlassLeft; g.GlassRest = h.GlassRest; g.Burning = h.Burning; g.Burnt = h.Burnt; g.Roof = h.Roof; g.Lift = h.Lift;
            Train.S = s.Train.S; Train.Speed = s.Train.Speed; Train.Waiting = s.Train.Waiting; Train.Off = s.Train.Off; Train.Heat = s.Train.Heat;
            Decoy.At = s.Decoy.At; Decoy.Yaw = s.Decoy.Yaw; Decoy.Left = s.Decoy.Left;
            Hint.At = s.Hint.At; Hint.Left = s.Hint.Left;
            s.Broken.CopyTo(Broken, 0); s.Got.CopyTo(Got, 0); s.Gems.CopyTo(Gems, 0); s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
            Liftable = s.Outcome == 0 && g.Roof < 0 ? s.Liftable() : -1;
            Boardable = s.Outcome == 0 && a.Riding < 0 && !a.InCrack ? s.Boardable(a.At) : -1;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(TownState a, TownState b, float t)
        {
            Copy(b);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t); Clock = Mathf.Lerp(a.Clock, b.Clock, t);
            Runner r = Runner, p = a.Runner, q = b.Runner;
            r.At = Near(p.At, q.At, t); r.Going = Vector2.Lerp(p.Going, q.Going, t); r.Yaw = Mathf.LerpAngle(p.Yaw, q.Yaw, t); r.Pitch = Mathf.Lerp(p.Pitch, q.Pitch, t);
            r.Low = Mathf.Lerp(p.Low, q.Low, t); r.Sunk = Mathf.Lerp(p.Sunk, q.Sunk, t); r.Seen = Mathf.Lerp(p.Seen, q.Seen, t); r.Heat = Mathf.Lerp(p.Heat, q.Heat, t);
            if (p.Digging == q.Digging) r.Dug = Mathf.Lerp(p.Dug, q.Dug, t);
            Giant g = Giant, h = a.Giant, k = b.Giant;
            g.Round = Mathf.Repeat(Mathf.LerpAngle(h.Round, k.Round, t), 360f); g.Rise = Mathf.Lerp(h.Rise, k.Rise, t); g.Pace = Mathf.Lerp(h.Pace, k.Pace, t);
            g.Aim = Vector2.Lerp(h.Aim, k.Aim, t); g.Charge = Mathf.Lerp(h.Charge, k.Charge, t);
            if (h.Firing == k.Firing) { g.Spot = Vector2.Lerp(h.Spot, k.Spot, t); g.Warm = Mathf.Lerp(h.Warm, k.Warm, t); }
            if (h.Roof == k.Roof) g.Lift = Mathf.Lerp(h.Lift, k.Lift, t);
            float on = Mathf.Repeat(b.Train.S - a.Train.S, Town.RailLong);
            if (on < 5f) Train.S = Mathf.Repeat(a.Train.S + on * t, Town.RailLong);
            Decoy.At = Near(a.Decoy.At, b.Decoy.At, t); Decoy.Yaw = Mathf.LerpAngle(a.Decoy.Yaw, b.Decoy.Yaw, t);
            if (a.Hint.Left > b.Hint.Left) Hint.Left = Mathf.Lerp(a.Hint.Left, b.Hint.Left, t);
        }

        static Vector2 Near(Vector2 a, Vector2 b, float t) => (b - a).sqrMagnitude > 9f ? b : Vector2.Lerp(a, b, t);

        float[] scratch;
        void Copy(TownState from) { scratch = from.Write(scratch); Read(scratch); }

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        static int Size
        {
            get
            {
                if (size == 0) { var s = new TownState { data = new float[1024], writing = true }; s.Walk(); size = s.at; }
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
            Pass(ref Time); Pass(ref Pace); Pass(ref Big); Pass(ref Clock); Pass(ref Outcome);
            var r = Runner;
            Pass(ref r.At); Pass(ref r.Going); Pass(ref r.Yaw); Pass(ref r.Pitch); Pass(ref r.Duck); Pass(ref r.Low); Pass(ref r.Sunk); Pass(ref r.Crack); Pass(ref r.Hop);
            Pass(ref r.Dive); Pass(ref r.DiveRest); Pass(ref r.Down); Pass(ref r.Shield); Pass(ref r.Riding); Pass(ref r.Gems); Pass(ref r.Decoys); Pass(ref r.Digging); Pass(ref r.Dug);
            Pass(ref r.Seen); Pass(ref r.Shown); Pass(ref r.Heat); Pass(ref r.Exposed); Pass(ref r.Posing);
            var g = Giant;
            Pass(ref g.Round); Pass(ref g.Rise); Pass(ref g.Pace); Pass(ref g.Aim); Pass(ref g.Spot); Pass(ref g.Firing); Pass(ref g.Warm); Pass(ref g.Charge); Pass(ref g.Spent);
            Pass(ref g.Glass); Pass(ref g.GlassLeft); Pass(ref g.GlassRest); Pass(ref g.Burning); Pass(ref g.Burnt); Pass(ref g.Roof); Pass(ref g.Lift);
            Pass(ref Train.S); Pass(ref Train.Speed); Pass(ref Train.Waiting); Pass(ref Train.Off); Pass(ref Train.Heat);
            Pass(ref Decoy.At); Pass(ref Decoy.Yaw); Pass(ref Decoy.Left);
            Pass(ref Hint.At); Pass(ref Hint.Left);
            Pass(Broken); Pass(Got);
            for (int i = 0; i < Gems.Length; i++) Pass(ref Gems[i]);
            Pass(ref Liftable); Pass(ref Boardable);
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                int kind = (int)Moments[i].Kind;
                Pass(ref kind);
                Moments[i].Kind = (Happening)kind;
                Pass(ref Moments[i].At); Pass(ref Moments[i].What);
            }
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref bool v) { float f = v ? 1f : 0f; Pass(ref f); v = f > 0.5f; }
        void Pass(ref Vector2 v) { Pass(ref v.x); Pass(ref v.y); }

        /// <summary>Twenty of them to a number: that many a float holds exactly.</summary>
        void Pass(bool[] all)
        {
            for (int from = 0; from < all.Length; from += 20)
            {
                int bits = 0, to = Mathf.Min(all.Length, from + 20);
                if (writing) for (int i = from; i < to; i++) if (all[i]) bits |= 1 << i - from;
                Pass(ref bits);
                if (!writing) for (int i = from; i < to; i++) all[i] = (bits >> i - from & 1) != 0;
            }
        }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own looking about isn't delayed: see TownView.
    /// </summary>
    public sealed class TownStream
    {
        const float Delay = 0.06f, Lost = 0.3f;
        readonly TownState[] ring = new TownState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public TownStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new TownState(); }

        TownState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public TownState Newest => count > 0 ? Back(0) : null;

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
        public bool Sample(TownState into, float dt)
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
            TownState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
