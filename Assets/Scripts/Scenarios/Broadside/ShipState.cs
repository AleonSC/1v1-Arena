using Ships.Sim;
using UnityEngine;

namespace Ships
{
    /// <summary>
    /// Everything it takes to draw and hear the fight at one moment. The host copies it out of ShipSim; online, the same numbers
    /// go to the joiner, who works out the sea and how the ships lie in it from them as well.
    /// </summary>
    public sealed class ShipState
    {
        /// <summary>Counts from before the start, so that the sea moves while people read. Pace: how fast it goes by.</summary>
        public float Time, Pace;
        public float Clock = Rules.Seconds;
        /// <summary>0 while it goes on, 1 or 2 for who won, 3 for a draw.</summary>
        public int Outcome;
        public readonly Ship[] Ships = { new Ship(), new Ship() };
        public readonly Ball[] Balls = new Ball[ShipSim.MostBalls];

        /// <summary>The latest things that happened: number n is at [n % ShipSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[ShipSim.Kept];
        public int MomentCount;

        /// <summary>How the ships lie in the waves. Worked out here, not sent: call Settle after changing anything else.</summary>
        public readonly Berth[] Lies = new Berth[2];

        public float Squall => ShipSim.SquallOf(Clock);
        public float Swell => Sea.Swell(Squall);

        public ShipState() { for (int i = 0; i < Balls.Length; i++) Balls[i] = new Ball(); }

        public void Settle() { for (int i = 0; i < 2; i++) Lies[i] = Ships[i].Lie(Time, Swell); }

        public void Take(ShipSim s, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Outcome = s.Outcome;
            for (int i = 0; i < 2; i++) Copy(s.Ships[i], Ships[i]);
            for (int i = 0; i < Balls.Length; i++) { Balls[i].At = s.Balls[i].At; Balls[i].Going = s.Balls[i].Going; Balls[i].Who = s.Balls[i].Who; Balls[i].Flying = s.Balls[i].Flying; Balls[i].Number = s.Balls[i].Number; }
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(ShipState a, ShipState b, float t)
        {
            scratch = b.Write(scratch);
            Read(scratch);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            Clock = Mathf.Lerp(a.Clock, b.Clock, t);
            for (int i = 0; i < 2; i++) Blend(Ships[i], a.Ships[i], b.Ships[i], t);
            for (int i = 0; i < Balls.Length; i++)
                if (a.Balls[i].Flying && a.Balls[i].Number == b.Balls[i].Number) Balls[i].At = Vector3.Lerp(a.Balls[i].At, b.Balls[i].At, t);
        }
        float[] scratch;

        static void Blend(Ship s, Ship a, Ship b, float t)
        {
            s.At = Vector2.Lerp(a.At, b.At, t);
            s.Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t);
            s.Speed = Mathf.Lerp(a.Speed, b.Speed, t);
            s.Heel = Mathf.Lerp(a.Heel, b.Heel, t);
            s.Rudder = Mathf.Lerp(a.Rudder, b.Rudder, t);
            s.Sail = Mathf.Lerp(a.Sail, b.Sail, t);
            s.Flood = Mathf.Lerp(a.Flood, b.Flood, t);
            s.Sinking = Mathf.Lerp(a.Sinking, b.Sinking, t);
            s.Spot = Vector2.Lerp(a.Spot, b.Spot, t);
            s.LookYaw = Mathf.LerpAngle(a.LookYaw, b.LookYaw, t);
            s.LookPitch = Mathf.Lerp(a.LookPitch, b.LookPitch, t);
            s.Stride = Mathf.Lerp(a.Stride, b.Stride, t);
            if (b.Dip >= a.Dip) s.Dip = Mathf.Lerp(a.Dip, b.Dip, t);
            if (b.Toss <= a.Toss) s.Toss = Mathf.Lerp(a.Toss, b.Toss, t);
            if (b.Floored <= a.Floored) s.Floored = Mathf.Lerp(a.Floored, b.Floored, t);
            for (int i = 0; i < s.Guns.Length; i++)
            {
                Gun g = s.Guns[i], ga = a.Guns[i], gb = b.Guns[i];
                g.Swing = Mathf.Lerp(ga.Swing, gb.Swing, t);
                g.Up = Mathf.Lerp(ga.Up, gb.Up, t);
                if (gb.Kick <= ga.Kick) { g.Kick = Mathf.Lerp(ga.Kick, gb.Kick, t); g.Load = Mathf.Lerp(ga.Load, gb.Load, t); }
            }
        }

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        static int Size
        {
            get
            {
                if (size == 0) { var s = new ShipState { data = new float[2048], writing = true }; s.Walk(); size = s.at; }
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

        static readonly ShipState copier = new ShipState { data = new float[512] };
        static void Copy(Ship from, Ship to)
        {
            copier.at = 0; copier.writing = true; copier.Pass(from);
            copier.at = 0; copier.writing = false; copier.Pass(to);
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Outcome);
            Pass(Ships[0]); Pass(Ships[1]);
            foreach (var b in Balls)
            {
                Pass(ref b.Number); Pass(ref b.Who); Pass(ref b.Flying);
                if (!b.Flying && writing) { b.At = Vector3.zero; b.Going = Vector3.zero; } // noughts take no room on the line
                Pass(ref b.At); Pass(ref b.Going);
            }
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                // Three small numbers in one.
                int all = (int)Moments[i].Kind | Moments[i].Who << 5 | Moments[i].What << 7;
                Pass(ref all);
                Moments[i].Kind = (Happening)(all & 31); Moments[i].Who = all >> 5 & 3; Moments[i].What = all >> 7 & 127;
                Pass(ref Moments[i].At); Pass(ref Moments[i].Way);
            }
        }

        void Pass(Ship s)
        {
            Pass(ref s.At); Pass(ref s.Yaw); Pass(ref s.Speed); Pass(ref s.Spin); Pass(ref s.Heel); Pass(ref s.Rudder); Pass(ref s.Sail); Pass(ref s.SailWant); Pass(ref s.Flood); Pass(ref s.Sinking);
            Pass(ref s.HoleCount);
            for (int i = 0; i < s.Holes.Length; i++)
            {
                var h = i < s.HoleCount ? s.Holes[i] : default;
                Pass(ref h.Z); Pass(ref h.Y); Pass(ref h.Side); Pass(ref h.X); Pass(ref h.Size); Pass(ref h.Flow);
                if (!writing) s.Holes[i] = h;
            }
            Pass(ref s.RipCount);
            for (int i = 0; i < s.Rips.Length; i++) { var r = i < s.RipCount ? s.Rips[i] : default; Pass(ref r); if (!writing) s.Rips[i] = r; }
            foreach (var g in s.Guns) { Pass(ref g.Load); Pass(ref g.Swing); Pass(ref g.Up); Pass(ref g.Kick); }
            Pass(ref s.Post); Pass(ref s.Bound); Pass(ref s.Last);
            Pass(ref s.Spot); Pass(ref s.Going); Pass(ref s.LookYaw); Pass(ref s.LookPitch); Pass(ref s.Dip); Pass(ref s.Toss); Pass(ref s.Floored); Pass(ref s.Stride);
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref Post v) { float f = (int)v; Pass(ref f); v = (Post)Mathf.RoundToInt(f); }
        void Pass(ref bool v) { float f = v ? 1f : 0f; Pass(ref f); v = f > 0.5f; }
        void Pass(ref Vector2 v) { Pass(ref v.x); Pass(ref v.y); }
        void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own turning isn't delayed: see ShipView.
    /// </summary>
    public sealed class ShipStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly ShipState[] ring = new ShipState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public ShipStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new ShipState(); }

        ShipState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public ShipState Newest => count > 0 ? Back(0) : null;

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data)) return;
            count++;
            // A new round: forget the old one. Its sea doesn't start where the last one stopped, but its clock is full again.
            if (count > 1 && (next.Time < Back(1).Time - 0.01f || next.Time > Back(1).Time + 5f || next.Clock > Back(1).Clock + 0.5f))
            {
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
                clock = next.Time;
            }
            since = 0f;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(ShipState into, float dt)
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
            ShipState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
