using Robbery.Sim;
using UnityEngine;

namespace Robbery
{
    /// <summary>
    /// Everything it takes to draw and hear the game at one moment. The host copies it out of HeistSim; online, the same
    /// numbers go to the joiner, who draws from them too.
    /// </summary>
    public sealed class HeistState
    {
        public const int Clouds = 3;
        static readonly int Cases = Museum.Cases.Length, Watchers = Museum.Watchers.Length, Exits = Museum.Exits.Length;

        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        /// <summary>Which player is the thief.</summary>
        public int Thief;
        public float Clock, Lockdown, Dark, Alert;
        public int Outcome, SeenBy, Fallen;
        public Vector2 AlertAt, FallenAt;
        public bool Lasers;

        // The thief.
        public Vector2 At, Going;
        public float Yaw, Pitch, Duck, Slide, SlideWait, Stun, Safe, Rush, Seen;
        public int Smokes, Flashbangs, Carried, Cutting, Forcing, Reach;
        public bool Blackout;

        // The guard.
        public Vector2 GuardAt, GuardGoing;
        public float GuardYaw, GuardPitch, DartWait, Lunge, LungeWait, Stumble, Dazed, LockWait;
        public int Screen;
        public bool OnScreens, Torch;

        // The building. The ints hold one bit for each.
        public int OnShow, Gone, Usable, Sealed, Falling, InView;
        public readonly float[] Cut = new float[Cases], Shut = new float[Museum.Doors], Forced = new float[Exits], WatcherYaw = new float[Watchers];
        public readonly Vector2[] CloudAt = new Vector2[Clouds];
        public readonly float[] CloudLeft = new float[Clouds];
        public bool DartInAir;
        public Vector3 DartAt, DartWay;

        /// <summary>The latest things that happened: number n is at [n % HeistSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[HeistSim.Kept];
        public int MomentCount;

        public bool Locked => Lockdown >= 0f;
        public float Tall => Mathf.Lerp(Rules.StandTall, Rules.DuckTall, Duck);
        public float Eye => Mathf.Lerp(Rules.StandEye, Rules.DuckEye, Duck);
        public static bool Has(int bits, int i) => (bits >> i & 1) != 0;
        public int Worth { get { int n = 0; for (int i = 0; i < Cases; i++) if (Has(Carried, i)) n += HeistSim.Worth(i); return n; } }
        public int CarriedCount { get { int n = 0; for (int i = 0; i < Cases; i++) if (Has(Carried, i)) n++; return n; } }

        public void Take(HeistSim s, int thief, float pace)
        {
            Time = s.Time; Pace = pace; Thief = thief;
            Clock = s.Clock; Lockdown = s.Lockdown; Dark = s.Dark; Alert = s.Alert;
            Outcome = s.Outcome; SeenBy = s.SeenBy; Fallen = s.Fallen;
            AlertAt = s.AlertAt; FallenAt = s.FallenAt; Lasers = s.LasersOn;

            var t = s.Thief;
            At = t.At; Going = t.Going; Yaw = t.Yaw; Pitch = t.Pitch; Duck = t.Duck; Slide = t.Slide; SlideWait = t.SlideWait;
            Stun = t.Stun; Safe = t.Safe; Rush = t.Rush; Seen = t.Seen; Smokes = t.Smokes; Flashbangs = t.Flashbangs;
            Cutting = t.Cutting; Forcing = t.Forcing; Blackout = t.Blackout; Reach = s.CaseInReach();
            Carried = 0;
            foreach (int l in t.Carried) Carried |= 1 << l;

            var g = s.Guard;
            GuardAt = g.At; GuardGoing = g.Going; GuardYaw = g.Yaw; GuardPitch = g.Pitch; DartWait = g.DartWait; Lunge = g.Lunge; LungeWait = g.LungeWait;
            Stumble = g.Stumble; Dazed = g.Dazed; LockWait = g.LockWait; Screen = g.Screen; OnScreens = g.OnScreens; Torch = g.TorchOn;

            OnShow = Bits(s.OnShow); Gone = Bits(s.Gone); Usable = Bits(s.Usable);
            Sealed = Falling = InView = 0;
            for (int i = 0; i < Museum.Doors; i++)
            {
                if (s.Sealed(i)) Sealed |= 1 << i;
                if (s.Dark <= 0f && (s.Hold[i] > 0f || s.Sealed(i))) Falling |= 1 << i;
                Shut[i] = s.Shut[i];
            }
            for (int i = 0; i < Watchers; i++) { if (s.InView(i)) InView |= 1 << i; WatcherYaw[i] = s.WatcherYaw[i]; }
            s.Cut.CopyTo(Cut, 0); s.Forced.CopyTo(Forced, 0); s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
            for (int i = 0; i < Clouds; i++)
            {
                bool there = i < s.Clouds.Count;
                CloudAt[i] = there ? s.Clouds[i].At : Vector2.zero;
                CloudLeft[i] = there ? s.Clouds[i].Left : 0f;
            }
            DartInAir = s.DartInAir; DartAt = s.Flying.At; DartWay = s.Flying.Way;
        }

        static int Bits(bool[] all)
        {
            int b = 0;
            for (int i = 0; i < all.Length; i++) if (all[i]) b |= 1 << i;
            return b;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(HeistState a, HeistState b, float t)
        {
            Copy(b);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            At = Slip(a.At, b.At, t); GuardAt = Slip(a.GuardAt, b.GuardAt, t);
            Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t); GuardYaw = Mathf.LerpAngle(a.GuardYaw, b.GuardYaw, t);
            Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t); GuardPitch = Mathf.Lerp(a.GuardPitch, b.GuardPitch, t);
            Duck = Mathf.Lerp(a.Duck, b.Duck, t);
            for (int i = 0; i < Shut.Length; i++) Shut[i] = Mathf.Lerp(a.Shut[i], b.Shut[i], t);
            for (int i = 0; i < WatcherYaw.Length; i++) WatcherYaw[i] = Mathf.LerpAngle(a.WatcherYaw[i], b.WatcherYaw[i], t);
            if (a.DartInAir && b.DartInAir) DartAt = Vector3.Lerp(a.DartAt, b.DartAt, t);
        }

        static Vector2 Slip(Vector2 a, Vector2 b, float t) => (b - a).sqrMagnitude > 9f ? b : Vector2.Lerp(a, b, t);

        float[] scratch;
        void Copy(HeistState from) { scratch = from.Write(scratch); Read(scratch); }

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        static int Size
        {
            get
            {
                if (size == 0) { var s = new HeistState { data = new float[1024], writing = true }; s.Walk(); size = s.at; }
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
            Pass(ref Time); Pass(ref Pace); Pass(ref Thief); Pass(ref Clock); Pass(ref Lockdown); Pass(ref Dark); Pass(ref Alert);
            Pass(ref Outcome); Pass(ref SeenBy); Pass(ref Fallen); Pass(ref AlertAt); Pass(ref FallenAt); Pass(ref Lasers);
            Pass(ref At); Pass(ref Going); Pass(ref Yaw); Pass(ref Pitch); Pass(ref Duck); Pass(ref Slide); Pass(ref SlideWait); Pass(ref Stun); Pass(ref Safe); Pass(ref Rush); Pass(ref Seen);
            Pass(ref Smokes); Pass(ref Flashbangs); Pass(ref Carried); Pass(ref Cutting); Pass(ref Forcing); Pass(ref Reach); Pass(ref Blackout);
            Pass(ref GuardAt); Pass(ref GuardGoing); Pass(ref GuardYaw); Pass(ref GuardPitch); Pass(ref DartWait); Pass(ref Lunge); Pass(ref LungeWait); Pass(ref Stumble); Pass(ref Dazed); Pass(ref LockWait);
            Pass(ref Screen); Pass(ref OnScreens); Pass(ref Torch);
            Pass(ref OnShow); Pass(ref Gone); Pass(ref Usable); Pass(ref Sealed); Pass(ref Falling); Pass(ref InView);
            Pass(Cut); Pass(Shut); Pass(Forced); Pass(WatcherYaw); Pass(CloudLeft);
            for (int i = 0; i < Clouds; i++) Pass(ref CloudAt[i]);
            Pass(ref DartInAir); Pass(ref DartAt.x); Pass(ref DartAt.y); Pass(ref DartAt.z); Pass(ref DartWay.x); Pass(ref DartWay.y); Pass(ref DartWay.z);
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
    /// Their own turning isn't delayed: see HeistView.
    /// </summary>
    public sealed class HeistStream
    {
        const float Delay = 0.06f, Lost = 0.3f;
        readonly HeistState[] ring = new HeistState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public HeistStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new HeistState(); }

        HeistState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public HeistState Newest => count > 0 ? Back(0) : null;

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
        public bool Sample(HeistState into, float dt)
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
            HeistState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
