using Pursuit.Sim;
using UnityEngine;

namespace Pursuit
{
    /// <summary>
    /// Everything it takes to draw and hear the chase at one moment. The host copies it out of ChaseSim; online, the same numbers
    /// go to the joiner, who draws from them too. Lists by car: 0 is the police car, 1 the robber's, whichever player is in it.
    /// </summary>
    public sealed class GetawayState
    {
        /// <summary>One of the two players' cars.</summary>
        public struct Ride
        {
            public Vector2 At, Going;
            public float Yaw, High, Rising, Turning, Wheel, Throttle, Slide, Nitro, Health, Flat, Slip, Dead, Wet;
            public bool Boosting, Drifting, Flying;
            public float Speed => Going.magnitude;
            public float Forward => Vector2.Dot(Going, Car.Nose(Yaw));
        }
        /// <summary>One of the others on the road. Speed: along its nose.</summary>
        public struct Other { public Vector2 At; public float Yaw, High, Speed, Wheel; public bool Wrecked, Pulled; }

        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        /// <summary>Which player is the cop.</summary>
        public int Cop;
        public float Clock = Rules.Seconds;
        public Ending Outcome;

        public readonly Ride[] Rides = new Ride[2];
        public readonly Other[] Others = new Other[Rules.Traffic];

        public int Emptied, Got, Loading = -1;
        public float Loaded, Bust;
        public bool Seen = true;
        public Vector2 LastSeen;

        public readonly float[,] Rest = new float[2, 3];
        public readonly Sim.Strip[] Spikes = new Sim.Strip[ChaseSim.Strips];
        public readonly Puddle[] Oil = new Puddle[ChaseSim.Puddles];
        public int Block = -1;
        public float BlockLeft, BlockWarn, HeliLeft, Smoking, Disguise;
        public bool BlockBroken, Lit;
        public Vector2 Heli;

        // Which lamps, bins and so on have been driven over, 24 to a number: a float keeps those exactly.
        const int Bits = 24;
        public readonly int[] Broken = new int[(City.Props.Length + Bits - 1) / Bits];

        /// <summary>The latest things that happened: number n is at [n % ChaseSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[ChaseSim.Kept];
        public int MomentCount;

        public bool Open => Got >= Rules.Bags;
        public bool Has(int site) => (Emptied >> site & 1) != 0;
        public bool Smashed(int prop) => (Broken[prop / Bits] >> prop % Bits & 1) != 0;
        /// <summary>Which car a player sits in.</summary>
        public int CarOf(int player) => player == Cop ? Rules.Cop : Rules.Robber;
        public int PlayerOf(int car) => car == Rules.Cop ? Cop : 1 - Cop;

        public GetawayState() { for (int i = 0; i < 2; i++) { Rides[i].Health = 100f; } }

        public void Take(ChaseSim s, int cop, float pace)
        {
            Time = s.Time; Pace = pace; Cop = cop; Clock = s.Clock; Outcome = s.Outcome;
            for (int i = 0; i < 2; i++)
            {
                var c = s.Cars[i];
                Rides[i] = new Ride
                {
                    At = c.At, Going = c.Going, Yaw = c.Yaw, High = c.High, Rising = c.Rising, Turning = c.Turning, Wheel = c.Wheel, Throttle = c.Throttle, Slide = c.Slide,
                    Nitro = c.Nitro, Health = c.Health, Flat = c.Flat, Slip = c.Slip, Dead = c.Dead, Wet = c.Wet, Boosting = c.Boosting, Drifting = c.Drifting, Flying = c.Flying,
                };
            }
            for (int i = 0; i < Others.Length; i++)
            {
                var d = s.Drivers[i];
                Others[i] = new Other { At = d.Car.At, Yaw = d.Car.Yaw, High = d.Car.High, Speed = d.Car.Forward, Wheel = d.Car.Wheel, Wrecked = d.Stunned > 1.5f, Pulled = d.Pulled };
            }
            Emptied = 0;
            for (int i = 0; i < s.Emptied.Length; i++) if (s.Emptied[i]) Emptied |= 1 << i;
            Got = s.Got; Loading = s.Loading; Loaded = s.Loaded; Bust = s.Bust; Seen = s.Seen; LastSeen = s.LastSeen;
            System.Array.Copy(s.Rest, Rest, Rest.Length);
            s.Spikes.CopyTo(Spikes, 0); s.Oil.CopyTo(Oil, 0);
            Block = s.Block; BlockLeft = s.BlockLeft; BlockWarn = s.BlockWarn; BlockBroken = s.BlockBroken;
            HeliLeft = s.HeliLeft; Heli = s.Heli; Lit = s.Lit; Smoking = s.Smoking; Disguise = s.Disguise;
            System.Array.Clear(Broken, 0, Broken.Length);
            for (int i = 0; i < s.Broken.Length; i++) if (s.Broken[i]) Broken[i / Bits] |= 1 << i % Bits;
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(GetawayState a, GetawayState b, float t)
        {
            Copy(b);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t); Clock = Mathf.Lerp(a.Clock, b.Clock, t);
            for (int i = 0; i < 2; i++)
            {
                Ride p = a.Rides[i], q = b.Rides[i];
                ref var r = ref Rides[i];
                r.At = Near(p.At, q.At, t); r.Going = Vector2.Lerp(p.Going, q.Going, t);
                r.Yaw = Turn(p.Yaw, q.Yaw, t); r.High = Mathf.Lerp(p.High, q.High, t); r.Rising = Mathf.Lerp(p.Rising, q.Rising, t); r.Turning = Mathf.Lerp(p.Turning, q.Turning, t);
                r.Wheel = Mathf.Lerp(p.Wheel, q.Wheel, t); r.Slide = Mathf.Lerp(p.Slide, q.Slide, t); r.Nitro = Mathf.Lerp(p.Nitro, q.Nitro, t);
            }
            for (int i = 0; i < Others.Length; i++)
            {
                Other p = a.Others[i], q = b.Others[i];
                ref var r = ref Others[i];
                r.At = Near(p.At, q.At, t); r.Yaw = Turn(p.Yaw, q.Yaw, t); r.High = Mathf.Lerp(p.High, q.High, t); r.Speed = Mathf.Lerp(p.Speed, q.Speed, t); r.Wheel = Mathf.Lerp(p.Wheel, q.Wheel, t);
            }
            if (a.Loading == b.Loading) Loaded = Mathf.Lerp(a.Loaded, b.Loaded, t);
            Bust = Mathf.Lerp(a.Bust, b.Bust, t); Heli = (b.Heli - a.Heli).sqrMagnitude > 400f ? b.Heli : Vector2.Lerp(a.Heli, b.Heli, t); HeliLeft = a.HeliLeft < b.HeliLeft ? b.HeliLeft : Mathf.Lerp(a.HeliLeft, b.HeliLeft, t);
            for (int i = 0; i < Spikes.Length; i++) if (a.Spikes[i].At == b.Spikes[i].At) Spikes[i].Flight = Mathf.Lerp(a.Spikes[i].Flight, b.Spikes[i].Flight, t);
        }

        static Vector2 Near(Vector2 a, Vector2 b, float t) => (b - a).sqrMagnitude > 36f ? b : Vector2.Lerp(a, b, t);
        static float Turn(float a, float b, float t) => a + Car.Wrap(b - a) * t;

        float[] scratch;
        void Copy(GetawayState from) { scratch = from.Write(scratch); Read(scratch); }

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        static int Size
        {
            get
            {
                if (size == 0) { var s = new GetawayState { data = new float[2048], writing = true }; s.Walk(); size = s.at; }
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
            int outcome = (int)Outcome;
            Pass(ref Time); Pass(ref Pace); Pass(ref Cop); Pass(ref Clock); Pass(ref outcome); Outcome = (Ending)outcome;
            for (int i = 0; i < 2; i++)
            {
                ref var r = ref Rides[i];
                Pass(ref r.At); Pass(ref r.Going); Pass(ref r.Yaw); Pass(ref r.High); Pass(ref r.Rising); Pass(ref r.Turning); Pass(ref r.Wheel); Pass(ref r.Throttle); Pass(ref r.Slide);
                Pass(ref r.Nitro); Pass(ref r.Health); Pass(ref r.Flat); Pass(ref r.Slip); Pass(ref r.Dead); Pass(ref r.Wet); Pass(ref r.Boosting); Pass(ref r.Drifting); Pass(ref r.Flying);
                for (int g = 0; g < 3; g++) Pass(ref Rest[i, g]);
            }
            for (int i = 0; i < Others.Length; i++)
            {
                ref var r = ref Others[i];
                Pass(ref r.At); Pass(ref r.Yaw); Pass(ref r.High); Pass(ref r.Speed); Pass(ref r.Wheel);
                int how = (r.Wrecked ? 1 : 0) | (r.Pulled ? 2 : 0);
                Pass(ref how); r.Wrecked = (how & 1) != 0; r.Pulled = (how & 2) != 0;
            }
            Pass(ref Emptied); Pass(ref Got); Pass(ref Loading); Pass(ref Loaded); Pass(ref Bust); Pass(ref Seen); Pass(ref LastSeen);
            for (int i = 0; i < Spikes.Length; i++) { ref var s = ref Spikes[i]; Pass(ref s.From); Pass(ref s.At); Pass(ref s.Yaw); Pass(ref s.Flight); Pass(ref s.Left); }
            for (int i = 0; i < Oil.Length; i++) { ref var o = ref Oil[i]; Pass(ref o.At); Pass(ref o.Left); }
            Pass(ref Block); Pass(ref BlockLeft); Pass(ref BlockWarn); Pass(ref BlockBroken);
            Pass(ref HeliLeft); Pass(ref Heli); Pass(ref Lit); Pass(ref Smoking); Pass(ref Disguise);
            for (int i = 0; i < Broken.Length; i++) Pass(ref Broken[i]);
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                ref var m = ref Moments[i];
                int kind = (int)m.Kind;
                Pass(ref kind); m.Kind = (Happening)kind;
                Pass(ref m.At); Pass(ref m.What); Pass(ref m.Who);
            }
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref bool v) { float f = v ? 1f : 0f; Pass(ref f); v = f > 0.5f; }
        void Pass(ref Vector2 v) { Pass(ref v.x); Pass(ref v.y); }
    }

    /// <summary>Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.</summary>
    public sealed class GetawayStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly GetawayState[] ring = new GetawayState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public GetawayStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new GetawayState(); }

        GetawayState Back(int n) => ring[(count - 1 - n) % ring.Length];

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data)) return;
            count++;
            if (count > 1 && next.Time < Back(1).Time - 0.01f) // a new round: forget the old one
            {
                int here = (count - 1) % ring.Length;
                (ring[0], ring[here]) = (ring[here], ring[0]);
                count = 1;
                clock = next.Time;
            }
            since = 0f;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(GetawayState into, float dt)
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
            GetawayState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
