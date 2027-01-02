using TrafficStop.Sim;
using UnityEngine;

namespace TrafficStop
{
    /// <summary>
    /// Everything it takes to draw and hear the game at one moment. The host copies it out of StopSim; online, the same
    /// numbers go to the joiner, who draws from them too.
    /// </summary>
    public sealed class CauseState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        /// <summary>Which player is the officer.</summary>
        public int Cop;
        public Phase Phase;
        public float Clock = Rules.HideSeconds, Since;
        public int Outcome;
        public Ending Ending;

        // The same boxes the simulation keeps its numbers in; only what is seen is filled in.
        public readonly Driver Driver = new Driver();
        public readonly Officer Officer = new Officer();

        // One bit for each spot; and one for each piece that lies about.
        public int Crooked, Opened, Loose;
        public readonly int[] Inside = new int[Car.Spots.Length];
        /// <summary>How many went out of the window, and how long until each is in the river.</summary>
        public int Gone;
        public readonly float[] Falls = new float[Rules.Pieces];
        public bool DriverReady, OfficerReady, Stalled, PapersDone, WindowsDown;
        public Tool Tool;
        public readonly int[] Story = new int[Talk.Topics.Length], Options = new int[3], Code = new int[Rules.CallLength];

        public Step Step;
        public int Answered, Topic, Said = -1, CodeAt, CodeLong, Budget, SniffSaid = -1;
        public float Speaking, AnswerLeft, Writing, Papers, SaidAgo = 9f;
        public Nuisance Trouble, Coming;
        public float TroubleFor, ComingIn, LookFor;
        public Vector2 HatAt;
        public float Suspicion, Sure, Watching;
        /// <summary>What the officer could do; how much of the goods can be seen; how near the officer is to something while they have a look.</summary>
        public Reach Reach;
        public float Shows, Warm;
        public bool Interrupted, Blind, Thinking, CanPress, CanSlap;

        /// <summary>The latest things that happened: number n is at [n % StopSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[StopSim.Kept];
        public int MomentCount;

        public static bool Has(int bits, int i) => (bits >> i & 1) != 0;
        /// <summary>How many are in the open or in hand; and put away.</summary>
        public int Left { get { int n = Driver.Holding ? 1 : 0; for (int i = 0; i < Rules.Pieces; i++) if (Has(Loose, i)) n++; return n; } }
        public int Hidden { get { int n = 0; foreach (int i in Inside) n += i; return n; } }
        public bool Settling => Phase == Phase.Look && LookFor < Rules.WindowsDown;
        public bool CanThrow => WindowsDown && (Phase == Phase.Stop || Settling);
        /// <summary>There's room for another one.</summary>
        public bool Free(int spot) => Inside[spot] < Car.Spots[spot].Holds;

        public void Take(StopSim s, int cop, float pace)
        {
            Time = s.Time; Pace = pace; Cop = cop; Phase = s.Phase; Clock = s.Clock; Since = s.Since; Outcome = s.Outcome; Ending = s.Ending;
            Driver d = Driver, e = s.Driver;
            d.Yaw = e.Yaw; d.Pitch = e.Pitch; d.Aim = e.Aim; d.Doing = e.Doing; d.Which = e.Which; d.Progress = e.Progress; d.Holding = e.Holding; d.Low = e.Low;
            d.LooksLeft = e.LooksLeft; d.LookWait = e.LookWait; d.Startled = e.Startled; d.Beat = e.Beat; d.BeatLasts = e.BeatLasts; d.Nerve = e.Nerve; d.Flinching = e.Flinching;
            Officer o = Officer, q = s.Officer;
            o.At = q.At; o.Going = q.Going; o.Lean = q.Lean; o.Yaw = q.Yaw; o.Pitch = q.Pitch; o.Low = q.Low; o.HatOff = q.HatOff; o.SlapWait = q.SlapWait; o.SlapAgo = q.SlapAgo; o.PressWait = q.PressWait; o.PressAgo = q.PressAgo;
            o.LookAway = q.LookAway; o.AwayYaw = q.AwayYaw; o.Progress = q.Progress; o.Aim = q.Aim;

            Crooked = Bits(s.Crooked); Opened = Bits(s.Opened); Loose = Bits(s.Loose); Gone = s.Gone;
            s.Inside.CopyTo(Inside, 0); s.Falls.CopyTo(Falls, 0); s.Story.CopyTo(Story, 0); s.Options.CopyTo(Options, 0); s.Code.CopyTo(Code, 0);
            DriverReady = s.DriverReady; OfficerReady = s.OfficerReady; Stalled = s.Stalled; PapersDone = s.PapersDone; WindowsDown = s.WindowsDown; Tool = s.Tool;
            Step = s.Step; Answered = s.Answered; Topic = s.Topic; Said = s.Said; CodeAt = s.CodeAt; CodeLong = s.CodeLong; Budget = s.Budget; SniffSaid = s.SniffSaid;
            Speaking = s.Speaking; AnswerLeft = s.AnswerLeft; Writing = s.Writing; Papers = s.Papers; SaidAgo = s.SaidAgo;
            Trouble = s.Trouble; TroubleFor = s.TroubleFor; Coming = s.Coming; ComingIn = s.ComingIn; LookFor = s.LookFor; HatAt = s.HatAt; Suspicion = s.Suspicion; Sure = s.Sure; Watching = s.Watching;
            Reach = s.InReach(); Shows = Phase == Phase.Stop || s.Settling ? s.Exposed(out _) : 0f; Warm = Phase == Phase.Look ? s.Warm() : 0f;
            Interrupted = s.Interrupted; Blind = s.Blind; Thinking = s.Thinking; CanPress = s.CanPress; CanSlap = s.CanSlap;
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        static int Bits(bool[] all)
        {
            int b = 0;
            for (int i = 0; i < all.Length; i++) if (all[i]) b |= 1 << i;
            return b;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(CauseState a, CauseState b, float t)
        {
            Copy(b);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            if (a.Phase == b.Phase) { Clock = Mathf.Lerp(a.Clock, b.Clock, t); Since = Mathf.Lerp(a.Since, b.Since, t); }
            Driver d = Driver, e = a.Driver, f = b.Driver;
            d.Yaw = Mathf.Lerp(e.Yaw, f.Yaw, t); d.Pitch = Mathf.Lerp(e.Pitch, f.Pitch, t); d.Low = Mathf.Lerp(e.Low, f.Low, t);
            if (e.Doing == f.Doing && e.Which == f.Which) d.Progress = Mathf.Lerp(e.Progress, f.Progress, t);
            d.Beat = Mathf.Repeat(Mathf.LerpAngle(e.Beat * 360f, f.Beat * 360f, t) / 360f, 1f);
            Officer o = Officer, p = a.Officer, q = b.Officer;
            if ((q.At - p.At).sqrMagnitude < 4f) o.At = Vector2.Lerp(p.At, q.At, t);
            o.Lean = Vector2.Lerp(p.Lean, q.Lean, t); o.Low = Mathf.Lerp(p.Low, q.Low, t);
            o.Yaw = Mathf.LerpAngle(p.Yaw, q.Yaw, t); o.Pitch = Mathf.Lerp(p.Pitch, q.Pitch, t);
            if (p.Progress <= q.Progress) o.Progress = Mathf.Lerp(p.Progress, q.Progress, t);
            if (p.SlapAgo <= q.SlapAgo) o.SlapAgo = Mathf.Lerp(p.SlapAgo, q.SlapAgo, t);
            if (a.Trouble == b.Trouble) { TroubleFor = Mathf.Lerp(a.TroubleFor, b.TroubleFor, t); HatAt = Vector2.Lerp(a.HatAt, b.HatAt, t); }
            if (a.Coming == b.Coming) ComingIn = Mathf.Lerp(a.ComingIn, b.ComingIn, t);
            if (a.LookFor <= b.LookFor) LookFor = Mathf.Lerp(a.LookFor, b.LookFor, t);
            for (int i = 0; i < Mathf.Min(a.Gone, b.Gone); i++) Falls[i] = Mathf.Lerp(a.Falls[i], b.Falls[i], t);
            Suspicion = Mathf.Lerp(a.Suspicion, b.Suspicion, t); Sure = Mathf.Lerp(a.Sure, b.Sure, t);
        }

        float[] scratch;
        void Copy(CauseState from) { scratch = from.Write(scratch); Read(scratch); }

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        static int Size
        {
            get
            {
                if (size == 0) { var s = new CauseState { data = new float[1024], writing = true }; s.Walk(); size = s.at; }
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
            int phase = (int)Phase, ending = (int)Ending, tool = (int)Tool, step = (int)Step, trouble = (int)Trouble, coming = (int)Coming, reach = (int)Reach, doing = (int)Driver.Doing;
            Pass(ref Time); Pass(ref Pace); Pass(ref Cop); Pass(ref phase); Pass(ref Clock); Pass(ref Since); Pass(ref Outcome); Pass(ref ending);
            var d = Driver;
            Pass(ref d.Yaw); Pass(ref d.Pitch); Pass(ref d.Aim); Pass(ref doing); Pass(ref d.Which); Pass(ref d.Progress); Pass(ref d.Holding); Pass(ref d.Low);
            Pass(ref d.LooksLeft); Pass(ref d.LookWait); Pass(ref d.Startled); Pass(ref d.Beat); Pass(ref d.BeatLasts); Pass(ref d.Nerve); Pass(ref d.Flinching);
            var o = Officer;
            Pass(ref o.At); Pass(ref o.Going); Pass(ref o.Lean); Pass(ref o.Yaw); Pass(ref o.Pitch); Pass(ref o.Low); Pass(ref o.HatOff); Pass(ref o.SlapWait); Pass(ref o.SlapAgo); Pass(ref o.PressWait); Pass(ref o.PressAgo);
            Pass(ref o.LookAway); Pass(ref o.AwayYaw); Pass(ref o.Progress); Pass(ref o.Aim);
            Pass(ref Crooked); Pass(ref Opened); Pass(ref Loose); Pass(ref Gone);
            for (int i = 0; i < Falls.Length; i++) Pass(ref Falls[i]);
            Pass(Inside); Pass(Story); Pass(Options); Pass(Code);
            Pass(ref DriverReady); Pass(ref OfficerReady); Pass(ref Stalled); Pass(ref PapersDone); Pass(ref WindowsDown); Pass(ref tool);
            Pass(ref step); Pass(ref Answered); Pass(ref Topic); Pass(ref Said); Pass(ref CodeAt); Pass(ref CodeLong); Pass(ref Budget); Pass(ref SniffSaid);
            Pass(ref Speaking); Pass(ref AnswerLeft); Pass(ref Writing); Pass(ref Papers); Pass(ref SaidAgo);
            Pass(ref trouble); Pass(ref TroubleFor); Pass(ref coming); Pass(ref ComingIn); Pass(ref LookFor); Pass(ref HatAt); Pass(ref Suspicion); Pass(ref Sure); Pass(ref Watching);
            Pass(ref reach); Pass(ref Shows); Pass(ref Warm); Pass(ref Interrupted); Pass(ref Blind); Pass(ref Thinking); Pass(ref CanPress); Pass(ref CanSlap);
            Phase = (Phase)phase; Ending = (Ending)ending; Tool = (Tool)tool; Step = (Step)step; Trouble = (Nuisance)trouble; Coming = (Nuisance)coming; Reach = (Reach)reach; d.Doing = (Job)doing;
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                int kind = (int)Moments[i].Kind;
                Pass(ref kind);
                Moments[i].Kind = (Happening)kind;
                Pass(ref Moments[i].At.x); Pass(ref Moments[i].At.y); Pass(ref Moments[i].At.z); Pass(ref Moments[i].What);
            }
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref bool v) { float f = v ? 1f : 0f; Pass(ref f); v = f > 0.5f; }
        void Pass(ref Vector2 v) { Pass(ref v.x); Pass(ref v.y); }
        void Pass(int[] v) { for (int i = 0; i < v.Length; i++) Pass(ref v[i]); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own looking about isn't delayed: see CauseView.
    /// </summary>
    public sealed class CauseStream
    {
        const float Delay = 0.06f, Lost = 0.3f;
        readonly CauseState[] ring = new CauseState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public CauseStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new CauseState(); }

        CauseState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public CauseState Newest => count > 0 ? Back(0) : null;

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
        public bool Sample(CauseState into, float dt)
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
            CauseState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
