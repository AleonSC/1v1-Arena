using Cursed.Sim;
using UnityEngine;

namespace Cursed
{
    /// <summary>
    /// Everything it takes to draw and hear the game at one moment. The host copies it out of CurseSim; online, the same
    /// numbers go to the joiner, who draws from them too.
    /// </summary>
    public sealed class CurseState
    {
        static readonly int Doors = House.Doors.Length;

        /// <summary>One of the two players.</summary>
        public sealed class Body
        {
            public Vector2 At, Going;
            public float Yaw, Pitch, Lunge, LungeWait, Miss, Shock, Safe, Rush, Push;
            /// <summary>The door they're up against, and the open one they could slam, or -1.</summary>
            public int Door = -1, Slam = -1;
            /// <summary>See Guest.</summary>
            public float Pulse, PulseWait, Sprint, TrickWait;
            public Vector2 PulseFrom;
        }

        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        public float Clock, Flash, Held, Pause, Frozen, ItYaw;
        public int Holder, Passes, Outcome;
        public Vector2 It, ItGoing;
        public readonly Body[] Bodies = { new Body(), new Body() };
        public readonly float[] Shut = new float[Doors];

        /// <summary>The latest things that happened: number n is at [n % CurseSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[CurseSim.Kept];
        public int MomentCount;

        public Body Cursed => Bodies[Holder];
        /// <summary>How close it is to whoever it's after.</summary>
        public float Gap => (Cursed.At - It).magnitude;

        /// <summary>How well a player's pulse shows them something at this place, 0 to 1.</summary>
        public float Shows(int who, Vector2 at) => Outcome != 0 ? 0f : CurseSim.Shows(Bodies[who].Pulse, Bodies[who].PulseFrom, at);

        public void Take(CurseSim s, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Flash = s.Flash; Held = s.Held; Pause = s.Pause; Frozen = s.Frozen; ItYaw = s.ItYaw;
            Holder = s.Holder; Passes = s.Passes; Outcome = s.Outcome; It = s.It; ItGoing = s.ItGoing;
            for (int i = 0; i < 2; i++)
            {
                var g = s.Guests[i];
                var b = Bodies[i];
                b.At = g.At; b.Going = g.Going; b.Yaw = g.Yaw; b.Pitch = g.Pitch; b.Lunge = g.Lunge; b.LungeWait = g.LungeWait; b.Miss = g.Miss;
                b.Shock = g.Shock; b.Safe = g.Safe; b.Rush = g.Rush; b.Push = g.Push; b.Door = g.Door; b.Slam = s.DoorInReach(g.At);
                b.Pulse = g.Pulse; b.PulseWait = g.PulseWait; b.Sprint = g.Sprint; b.TrickWait = g.TrickWait; b.PulseFrom = g.PulseFrom;
            }
            s.Shut.CopyTo(Shut, 0); s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(CurseState a, CurseState b, float t)
        {
            Copy(b);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            It = Slip(a.It, b.It, t); ItYaw = Mathf.LerpAngle(a.ItYaw, b.ItYaw, t);
            for (int i = 0; i < 2; i++)
            {
                Body p = a.Bodies[i], q = b.Bodies[i], mine = Bodies[i];
                mine.At = Slip(p.At, q.At, t); mine.Yaw = Mathf.LerpAngle(p.Yaw, q.Yaw, t); mine.Pitch = Mathf.Lerp(p.Pitch, q.Pitch, t);
                if (p.Pulse > q.Pulse) mine.Pulse = Mathf.Lerp(p.Pulse, q.Pulse, t); // the wave glides
            }
            for (int i = 0; i < Doors; i++) Shut[i] = Mathf.Lerp(a.Shut[i], b.Shut[i], t);
        }

        static Vector2 Slip(Vector2 a, Vector2 b, float t) => (b - a).sqrMagnitude > 9f ? b : Vector2.Lerp(a, b, t);

        float[] scratch;
        void Copy(CurseState from) { scratch = from.Write(scratch); Read(scratch); }

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        static int Size
        {
            get
            {
                if (size == 0) { var s = new CurseState { data = new float[1024], writing = true }; s.Walk(); size = s.at; }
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
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Flash); Pass(ref Held); Pass(ref Pause); Pass(ref Frozen); Pass(ref ItYaw);
            Pass(ref Holder); Pass(ref Passes); Pass(ref Outcome); Pass(ref It); Pass(ref ItGoing);
            foreach (var b in Bodies)
            {
                Pass(ref b.At); Pass(ref b.Going); Pass(ref b.Yaw); Pass(ref b.Pitch); Pass(ref b.Lunge); Pass(ref b.LungeWait); Pass(ref b.Miss);
                Pass(ref b.Shock); Pass(ref b.Safe); Pass(ref b.Rush); Pass(ref b.Push); Pass(ref b.Door); Pass(ref b.Slam);
                Pass(ref b.Pulse); Pass(ref b.PulseWait); Pass(ref b.Sprint); Pass(ref b.TrickWait); Pass(ref b.PulseFrom);
            }
            for (int i = 0; i < Shut.Length; i++) Pass(ref Shut[i]);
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
        void Pass(ref Vector2 v) { Pass(ref v.x); Pass(ref v.y); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own turning isn't delayed: see CurseView.
    /// </summary>
    public sealed class CurseStream
    {
        const float Delay = 0.06f, Lost = 0.3f;
        readonly CurseState[] ring = new CurseState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public CurseStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new CurseState(); }

        CurseState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public CurseState Newest => count > 0 ? Back(0) : null;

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
        public bool Sample(CurseState into, float dt)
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
            CurseState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
