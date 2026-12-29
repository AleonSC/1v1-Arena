using UnityEngine;

namespace Sumo.Sim
{
    public enum Stage { Waiting, Counting, Playing, Over }

    /// <summary>What can happen, for whatever flies about because of it.</summary>
    public enum Happening { None, Dash, Hit, Plant, Lock, Even, Beat, Shove, Splash, Rice, Grow, Shrink }

    public struct Moment
    {
        public Happening Kind;
        /// <summary>Whose doing it was: for a hit, a beat and a shove whoever got the better of it.</summary>
        public int Who;
        /// <summary>For a hit: how fast, in metres a second. For the rest from 0 to 1.</summary>
        public float Hard;
        public Vector3 At, Way;
    }

    /// <summary>One of the two, as the game has them: a ball that is pushed about.</summary>
    public sealed class Ball
    {
        /// <summary>The middle of it.</summary>
        public Vector3 At, Speed;
        public float Yaw, Squash, Grow = 1f;
        /// <summary>Seconds left of the push of a dash.</summary>
        public float Dash;
        public bool Planted;
        /// <summary>Each from 0 to 1: a dash is ready, planting is ready (or how much longer it lasts), how much longer the rice lasts.</summary>
        public float DashReady = 1f, PlantReady = 1f, Giant;
        public const float Radius = 0.6f;
        /// <summary>Where the feet are.</summary>
        public Vector3 Feet => At + Vector3.down * (Radius * Grow);
    }

    /// <summary>What there is to see of a grapple. The moves are those of SumoGrapple.Move: brace, push, yank.</summary>
    public sealed class Hold
    {
        public bool On, Showing;
        /// <summary>Above 0 player 0 is ahead, up to 1. Left: of the time to choose, from 1 to 0.</summary>
        public float Lead, Left;
        public int Played, Won = -1;
        public readonly int[] Did = new int[2], Will = new int[2];
        /// <summary>From player 0 to player 1.</summary>
        public Vector2 Axis = new Vector2(1f, 0f);
    }

    /// <summary>
    /// Everything it takes to draw a round of Sumo Ring at one moment. SumoRing fills it in on the host; online, the same numbers go to
    /// the joiner and to everybody who watches, whose machines draw it from them as well.
    /// </summary>
    public sealed class SumoState
    {
        public const int Kept = 10;

        /// <summary>Seconds, and how fast they go by (slow motion).</summary>
        public float Time, Pace = 1f;
        public Stage Stage;
        /// <summary>Seconds since that began.</summary>
        public float Since;
        /// <summary>0 or 1, or -1 for nobody (yet).</summary>
        public int Winner = -1;
        /// <summary>How large the ring is, and how much of the round is over (0 to 1).</summary>
        public float Radius = 8f, Progress;
        public readonly Ball[] Balls = { new Ball(), new Ball() };
        public readonly Hold Hold = new Hold();
        /// <summary>The rice ball.</summary>
        public bool Rice;
        public Vector3 RiceAt;
        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public readonly Moment[] Moments = new Moment[Kept];
        public int Count;

        public void Happen(Happening kind, int who, float hard, Vector3 at, Vector3 way) => Moments[Count++ % Kept] = new Moment { Kind = kind, Who = who, Hard = hard, At = at, Way = way };

        /// <summary>The moment t of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(SumoState a, SumoState b, float t)
        {
            scratch = b.Write(scratch);
            Read(scratch);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            if (a.Stage == b.Stage) Since = Mathf.Lerp(a.Since, b.Since, t);
            Radius = Mathf.Lerp(a.Radius, b.Radius, t); Progress = Mathf.Lerp(a.Progress, b.Progress, t);
            for (int i = 0; i < 2; i++)
            {
                Ball to = Balls[i], x = a.Balls[i], y = b.Balls[i];
                to.At = Vector3.Lerp(x.At, y.At, t); to.Speed = Vector3.Lerp(x.Speed, y.Speed, t); to.Yaw = Mathf.LerpAngle(x.Yaw, y.Yaw, t);
                to.Squash = Mathf.Lerp(x.Squash, y.Squash, t); to.Grow = Mathf.Lerp(x.Grow, y.Grow, t);
                if (x.Giant > y.Giant) to.Giant = Mathf.Lerp(x.Giant, y.Giant, t);
                if (x.DashReady < y.DashReady) to.DashReady = Mathf.Lerp(x.DashReady, y.DashReady, t);
                if (x.Planted == y.Planted) to.PlantReady = Mathf.Lerp(x.PlantReady, y.PlantReady, t);
            }
            if (a.Rice && b.Rice) RiceAt = Vector3.Lerp(a.RiceAt, b.RiceAt, t);
            if (a.Hold.On && b.Hold.On) { Hold.Lead = Mathf.Lerp(a.Hold.Lead, b.Hold.Lead, t); if (a.Hold.Left > b.Hold.Left) Hold.Left = Mathf.Lerp(a.Hold.Left, b.Hold.Left, t); }
        }
        float[] scratch;

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        public static int Size
        {
            get
            {
                if (size == 0) { var s = new SumoState { data = new float[256], writing = true }; s.Walk(); size = s.at; }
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
            int stage = (int)Stage;
            Pass(ref Time); Pass(ref Pace); Pass(ref stage); Pass(ref Since); Pass(ref Winner); Pass(ref Radius); Pass(ref Progress);
            Stage = (Stage)stage;
            foreach (var b in Balls)
            {
                Pass(ref b.At); Pass(ref b.Speed); Pass(ref b.Yaw); Pass(ref b.Squash); Pass(ref b.Grow); Pass(ref b.Dash); Pass(ref b.Planted);
                Pass(ref b.DashReady); Pass(ref b.PlantReady); Pass(ref b.Giant);
            }
            Pass(ref Hold.On); Pass(ref Hold.Showing); Pass(ref Hold.Lead); Pass(ref Hold.Left); Pass(ref Hold.Played); Pass(ref Hold.Won);
            for (int i = 0; i < 2; i++) { Pass(ref Hold.Did[i]); Pass(ref Hold.Will[i]); }
            Pass(ref Hold.Axis.x); Pass(ref Hold.Axis.y);
            Pass(ref Rice); Pass(ref RiceAt); Pass(ref Count);
            for (int i = 0; i < Kept; i++)
            {
                int what = (int)Moments[i].Kind | Moments[i].Who << 4; // two small numbers in one
                Pass(ref what);
                Moments[i].Kind = (Happening)(what & 15); Moments[i].Who = what >> 4 & 1;
                Pass(ref Moments[i].Hard); Pass(ref Moments[i].At); Pass(ref Moments[i].Way);
            }
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref bool v) { float f = v ? 1f : 0f; Pass(ref f); v = f > 0.5f; }
        void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so that there is nearly always one on either side to glide between.
    /// </summary>
    public sealed class SumoStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly SumoState[] ring = new SumoState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public SumoStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new SumoState(); }

        SumoState Back(int n) => ring[(count - 1 - n) % ring.Length];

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
        public bool Sample(SumoState into, float dt)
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
            SumoState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
