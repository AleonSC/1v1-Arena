using Derelict.Sim;
using UnityEngine;

namespace Derelict
{
    /// <summary>
    /// Everything it takes to draw and hear the game at one moment. The host copies it out of ShipSim; online, the same
    /// numbers go to the joiner, who draws from them too.
    /// </summary>
    public sealed class DeadAirState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        /// <summary>Which player is the intruder.</summary>
        public int Intruder;
        public float Clock;
        public int Outcome, Lair;

        // The intruder.
        public Vector2 At, Going, Drag;
        public float Yaw, Pitch, Duck, Health, Grip, Hurt, Progress;
        public bool Boots, Spent;
        public int Decoys, Working, Reach;

        // The operator.
        public float Power, Blackout, SweepAge, Decoy;
        public Vector2 Cursor, DotAt, DecoyAt;
        public int Sweeps;

        // The ship. The ints hold one bit for each.
        public int Want, Opened, Used;
        public readonly float[] Shut = new float[Ship.Gaps], Jam = new float[Ship.Gaps], Cranked = new float[Ship.Booths];
        public readonly float[] Air = new float[Ship.Rooms], Dark = new float[Ship.Rooms], Steam = new float[Ship.Rooms], Wait = new float[Ship.Rooms], Klaxon = new float[Ship.Rooms], Outer = new float[Ship.Rooms];

        /// <summary>The latest things that happened: number n is at [n % ShipSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[ShipSim.Kept];
        public int MomentCount;

        public float Eye => Mathf.Lerp(Rules.StandEye, Rules.DuckEye, Duck);
        public int Room => Ship.RoomAt(At);
        public static bool Has(int bits, int i) => (bits >> i & 1) != 0;
        public bool Steaming(int room) => Steam[room] > 0f && Steam[room] <= Rules.SteamTime;
        /// <summary>How hard it is to breathe here, 0 to 1.</summary>
        public float Choking => Mathf.InverseLerp(Rules.ThinAir, Rules.NoAir, Air[Room]);
        /// <summary>How close the intruder is to the operator, 0 to 1. The screen feels it.</summary>
        public float Near => Mathf.InverseLerp(8f, 1.5f, (Ship.AllBooths[Lair].Hatch - At).magnitude);

        public void Take(ShipSim s, int intruder, float pace)
        {
            Time = s.Time; Pace = pace; Intruder = intruder; Clock = s.Clock; Outcome = s.Outcome; Lair = s.Lair;
            var r = s.Runner;
            At = r.At; Going = r.Going; Drag = r.Drag; Yaw = r.Yaw; Pitch = r.Pitch; Duck = r.Duck; Health = r.Health; Grip = r.Grip; Hurt = r.Hurt;
            Boots = r.Boots; Spent = r.Spent; Decoys = r.Decoys; Working = r.Working; Reach = s.InReach();
            Progress = s.Progress(Working);
            Power = s.Power; Blackout = s.Blackout; SweepAge = s.SweepAge; Decoy = s.Decoy; Cursor = s.Cursor; DotAt = s.DotAt; DecoyAt = s.DecoyAt; Sweeps = s.Sweeps;
            Want = Bits(s.Want); Opened = Bits(s.Opened); Used = Bits(s.Used);
            s.Shut.CopyTo(Shut, 0); s.Jam.CopyTo(Jam, 0); s.Cranked.CopyTo(Cranked, 0);
            s.Air.CopyTo(Air, 0); s.Dark.CopyTo(Dark, 0); s.Steam.CopyTo(Steam, 0); s.Wait.CopyTo(Wait, 0); s.Klaxon.CopyTo(Klaxon, 0); s.Outer.CopyTo(Outer, 0);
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
        public void Blend(DeadAirState a, DeadAirState b, float t)
        {
            Copy(b);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            At = (b.At - a.At).sqrMagnitude > 9f ? b.At : Vector2.Lerp(a.At, b.At, t);
            Cursor = Vector2.Lerp(a.Cursor, b.Cursor, t);
            Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t); Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t); Duck = Mathf.Lerp(a.Duck, b.Duck, t);
            Progress = a.Working == b.Working ? Mathf.Lerp(a.Progress, b.Progress, t) : b.Progress;
            for (int i = 0; i < Shut.Length; i++) Shut[i] = Mathf.Lerp(a.Shut[i], b.Shut[i], t);
            for (int i = 0; i < Outer.Length; i++) Outer[i] = Mathf.Lerp(a.Outer[i], b.Outer[i], t);
            for (int i = 0; i < Cranked.Length; i++) Cranked[i] = Mathf.Lerp(a.Cranked[i], b.Cranked[i], t);
        }

        float[] scratch;
        void Copy(DeadAirState from) { scratch = from.Write(scratch); Read(scratch); }

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        static int Size
        {
            get
            {
                if (size == 0) { var s = new DeadAirState { data = new float[1024], writing = true }; s.Walk(); size = s.at; }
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
            Pass(ref Time); Pass(ref Pace); Pass(ref Intruder); Pass(ref Clock); Pass(ref Outcome); Pass(ref Lair);
            Pass(ref At); Pass(ref Going); Pass(ref Drag); Pass(ref Yaw); Pass(ref Pitch); Pass(ref Duck); Pass(ref Health); Pass(ref Grip); Pass(ref Hurt); Pass(ref Progress);
            Pass(ref Boots); Pass(ref Spent); Pass(ref Decoys); Pass(ref Working); Pass(ref Reach);
            Pass(ref Power); Pass(ref Blackout); Pass(ref SweepAge); Pass(ref Decoy); Pass(ref Cursor); Pass(ref DotAt); Pass(ref DecoyAt); Pass(ref Sweeps);
            Pass(ref Want); Pass(ref Opened); Pass(ref Used);
            Pass(Shut); Pass(Jam); Pass(Cranked); Pass(Air); Pass(Dark); Pass(Steam); Pass(Wait); Pass(Klaxon); Pass(Outer);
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
        void Pass(float[] v) { for (int i = 0; i < v.Length; i++) Pass(ref v[i]); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own looking about isn't delayed: see DeadAirView.
    /// </summary>
    public sealed class DeadAirStream
    {
        const float Delay = 0.06f, Lost = 0.3f;
        readonly DeadAirState[] ring = new DeadAirState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public DeadAirStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new DeadAirState(); }

        DeadAirState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public DeadAirState Newest => count > 0 ? Back(0) : null;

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
        public bool Sample(DeadAirState into, float dt)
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
            DeadAirState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
