using Train.Sim;
using UnityEngine;

namespace Train
{
    /// <summary>
    /// Everything it takes to draw and hear the fight at one moment. The host copies it out of TrainSim; online, the same
    /// numbers go to the joiner.
    /// </summary>
    public sealed class TrainState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        public float Clock = Rules.Seconds, Since, Over;
        public Stage Stage;
        public int Turn, Carriage, Tunnel = -1, Outcome, BeatCount;
        public bool NextHit;
        /// <summary>While a turn plays out this is already how it ends: see Now, HeartsNow and LoadedNow.</summary>
        public Board Board = Board.Fresh;
        public readonly int[] Picked = new int[2];
        /// <summary>The joiner gets None for what the host has picked, until it plays out.</summary>
        public readonly Move[][] Plans = { new Move[Rules.Beats], new Move[Rules.Beats] };
        public readonly Beat[] Beats = new Beat[Rules.Beats];

        /// <summary>The latest things that happened: number n is at [n % TrainSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[TrainSim.Kept];
        public int MomentCount;

        public float PlanTime => Turn == 0 ? Rules.FirstPlanTime : Rules.PlanTime;
        public bool Showing => Stage == Stage.Show && BeatCount > 0;

        /// <summary>Which move is playing out and how many seconds into it they are: less than 0 before the first, and more than a move's length after the last.</summary>
        public int Beat(out float t)
        {
            int k = Mathf.Clamp(Mathf.FloorToInt((Since - Rules.Lead) / Rules.Beat), 0, Mathf.Max(0, BeatCount - 1));
            t = Since - Rules.Lead - k * Rules.Beat;
            return k;
        }

        public int HeartsNow(int who)
        {
            if (!Showing) return Board.Hearts(who);
            var b = Beats[Beat(out float t)];
            return (b.Hurt(who) == Hurt.None || t < Sim.Beat.When(b.Hurt(who)) ? b.Before : b.After).Hearts(who);
        }

        public bool LoadedNow(int who)
        {
            if (!Showing) return Board.Loaded(who);
            var b = Beats[Beat(out float t)];
            return (t < (b.Move(who) == Move.Duck ? Rules.LoadAt : Rules.ShotAt) ? b.Before : b.After).Loaded(who);
        }

        /// <summary>As TrainSim.CanPick has it.</summary>
        public bool CanPick(int who, Move m)
        {
            bool loaded = Board.Loaded(who), switched = false;
            for (int i = 0; i < Picked[who]; i++) { var p = Plans[who][i]; loaded = p == Move.Duck || loaded && p != Move.Shoot; switched |= p == Move.Switch; }
            return Stage == Stage.Plan && Picked[who] < Rules.Beats && (m != Move.Shoot || loaded) && (m != Move.Switch || !switched);
        }

        /// <summary>Seconds until the tunnel gets here (less than 0 once it has), as long as nobody is quicker than the clock. No tunnel: a long time.</summary>
        public float UntilTunnel
        {
            get
            {
                if (Tunnel < 0 || Stage == Stage.Shift || Stage == Stage.Show && Tunnel >= BeatCount) return 999f;
                float at = Rules.Lead + Tunnel * Rules.Beat + Rules.TunnelAt;
                return Stage == Stage.Plan ? PlanTime - Since + at : at - Since;
            }
        }

        public void Take(TrainSim s, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Since = s.Since; Over = s.Over; Stage = s.Stage;
            Turn = s.Turn; Carriage = s.Carriage; Tunnel = s.Tunnel; Outcome = s.Outcome; BeatCount = s.BeatCount; NextHit = s.NextHit;
            Board = s.Board;
            for (int i = 0; i < 2; i++) { Picked[i] = s.Picked[i]; s.Plans[i].CopyTo(Plans[i], 0); }
            s.Beats.CopyTo(Beats, 0);
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(TrainState a, TrainState b, float t)
        {
            scratch = b.Write(scratch);
            Read(scratch);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            Clock = Mathf.Lerp(a.Clock, b.Clock, t);
            if (a.Stage == b.Stage && a.Turn == b.Turn && b.Since - a.Since < 0.5f) Since = Mathf.Lerp(a.Since, b.Since, t);
            if (a.Outcome == b.Outcome) Over = Mathf.Lerp(a.Over, b.Over, t);
        }
        float[] scratch;

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing, hiding;
        static int size;

        static int Size
        {
            get
            {
                if (size == 0) { var s = new TrainState { data = new float[256], writing = true }; s.Walk(); size = s.at; }
                return size;
            }
        }

        /// <summary>secret: leaves out what Player 1 has picked and nobody has seen yet.</summary>
        public float[] Write(float[] into, bool secret = false)
        {
            if (into == null || into.Length != Size) into = new float[Size];
            data = into; at = 0; writing = true; hiding = secret && Stage == Stage.Plan;
            Walk();
            hiding = false;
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
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Since); Pass(ref Over);
            int stage = (int)Stage;
            Pass(ref stage);
            Stage = (Stage)stage;
            Pass(ref Turn); Pass(ref Carriage); Pass(ref Tunnel); Pass(ref Outcome); Pass(ref BeatCount); Pass(ref NextHit);
            Pass(ref Board);
            for (int i = 0; i < 2; i++)
            {
                Pass(ref Picked[i]);
                int plan = 0;
                if (!hiding || i != 0) for (int k = 0; k < Rules.Beats; k++) plan |= (int)Plans[i][k] << k * 3;
                Pass(ref plan);
                if (!writing) for (int k = 0; k < Rules.Beats; k++) Plans[i][k] = (Move)(plan >> k * 3 & 7);
            }
            for (int i = 0; i < Beats.Length; i++) Pass(ref Beats[i]);
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                // Three small numbers in one.
                int all = (int)Moments[i].Kind | Moments[i].Who << 5 | Moments[i].What << 6;
                if (hiding && Moments[i].Kind == Happening.Refused) all &= 63;
                Pass(ref all);
                if (!writing) Moments[i] = new Moment { Kind = (Happening)(all & 31), Who = all >> 5 & 1, What = all >> 6 };
            }
        }

        // A number holds 24 bits exactly.
        void Pass(ref Board b)
        {
            int all = b.Hearts0 | b.Hearts1 << 2 | (b.Loaded0 ? 16 : 0) | (b.Loaded1 ? 32 : 0) | b.At0 << 6 | b.At1 << 9 | b.Room << 12 | (b.Side0 > 0 ? 1 << 14 : 0) | (b.Side1 > 0 ? 1 << 15 : 0);
            Pass(ref all);
            if (writing) return;
            b.Hearts0 = all & 3; b.Hearts1 = all >> 2 & 3; b.Loaded0 = (all & 16) != 0; b.Loaded1 = (all & 32) != 0;
            b.At0 = all >> 6 & 7; b.At1 = all >> 9 & 7; b.Room = all >> 12 & 3; b.Side0 = (all & 1 << 14) != 0 ? 1 : -1; b.Side1 = (all & 1 << 15) != 0 ? 1 : -1;
        }

        void Pass(ref Beat b)
        {
            int all = (int)b.Move0 | (int)b.Move1 << 3 | (int)b.Hurt0 << 6 | (int)b.Hurt1 << 8 | (b.Fired0 ? 1 << 10 : 0) | (b.Fired1 ? 1 << 11 : 0) | (b.Met ? 1 << 12 : 0) | (b.Clash ? 1 << 13 : 0)
                | (b.Spared ? 1 << 14 : 0) | (b.Tunnel ? 1 << 15 : 0) | b.Met0 << 16 | b.Met1 << 19;
            Pass(ref all);
            Pass(ref b.Before); Pass(ref b.After);
            if (writing) return;
            bool Is(int bit) => (all & 1 << bit) != 0;
            b.Move0 = (Move)(all & 7); b.Move1 = (Move)(all >> 3 & 7); b.Hurt0 = (Hurt)(all >> 6 & 3); b.Hurt1 = (Hurt)(all >> 8 & 3);
            b.Fired0 = Is(10); b.Fired1 = Is(11); b.Met = Is(12); b.Clash = Is(13); b.Spared = Is(14); b.Tunnel = Is(15);
            b.Met0 = all >> 16 & 7; b.Met1 = all >> 19 & 7;
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref bool v) { float f = v ? 1f : 0f; Pass(ref f); v = f > 0.5f; }
    }

    /// <summary>Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.</summary>
    public sealed class TrainStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly TrainState[] ring = new TrainState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public TrainStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new TrainState(); }

        TrainState Back(int n) => ring[(count - 1 - n) % ring.Length];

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
        public bool Sample(TrainState into, float dt)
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
            TrainState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
