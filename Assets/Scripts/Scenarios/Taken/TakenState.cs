using Abduction.Sim;
using UnityEngine;

namespace Abduction
{
    /// <summary>
    /// Everything it takes to draw and hear the game at one moment. The host copies it out of TakenSim; online, the same
    /// numbers go to the joiner, who draws from them too.
    /// </summary>
    public sealed class TakenState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        /// <summary>Which player is the alien.</summary>
        public int Pilot;
        public float Clock = Rules.Seconds;
        public int Outcome, Gun;

        // The same boxes the simulation keeps its numbers in; only what is seen is filled in.
        public readonly Farmer Farmer = new Farmer();
        public readonly Alien Alien = new Alien();
        public readonly Ship Ship = new Ship();
        public readonly Cow[] Cows = new Cow[Farm.CowStarts.Length];

        /// <summary>What the farmer could do where they stand; the hideout the alien could look into; what the beam would take hold of. -1: nothing.</summary>
        public Job Reach;
        public int ReachWhich = -1, Searchable = -1, Grip = -1;
        public float Glare;

        // One bit for each.
        public int Ripped, Gone;
        public readonly float[] Warm = new float[Farm.Hideouts.Length], Noise = new float[Farm.Rackets.Length];

        /// <summary>The latest things that happened: number n is at [n % TakenSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[TakenSim.Kept];
        public int MomentCount;

        public TakenState() { for (int i = 0; i < Cows.Length; i++) Cows[i] = new Cow { At = Farm.CowStarts[i] }; }

        public static bool Has(int bits, int i) => (bits >> i & 1) != 0;
        public bool Flying => Ship.State != ShipPhase.Parked;
        public bool Loud(int racket) => Noise[racket] > 0f && Noise[racket] <= Rules.NoiseTime;
        /// <summary>How near morning is, 0 to 1, while the game goes on: it starts late and only gets halfway.</summary>
        public float Morning => 0.42f * Mathf.Pow(Mathf.Clamp01(1f - Clock / Rules.Seconds), 5f);

        public void Take(TakenSim s, int pilot, float pace)
        {
            Time = s.Time; Pace = pace; Pilot = pilot; Clock = s.Clock; Outcome = s.Outcome; Gun = s.Gun;
            Farmer f = Farmer, g = s.Farmer;
            f.At = g.At; f.Going = g.Going; f.Yaw = g.Yaw; f.Pitch = g.Pitch; f.Duck = g.Duck; f.Breath = g.Breath; f.Torch = g.Torch;
            f.Winded = g.Winded; f.Flat = g.Flat; f.TorchOn = g.TorchOn; f.Sprinting = g.Sprinting; f.Shells = g.Shells; f.Hidden = g.Hidden; f.In = g.In;
            f.Doing = g.Doing; f.Which = g.Which; f.Progress = g.Progress; f.Held = g.Held; f.Loose = g.Loose; f.Grabs = g.Grabs;
            f.Safe = g.Safe; f.Stun = g.Stun; f.Shown = g.Shown; f.InBeam = g.InBeam; f.Tag = g.Tag; f.Calls = g.Calls;
            Alien a = Alien, b = s.Alien;
            a.At = b.At; a.Going = b.Going; a.Yaw = b.Yaw; a.Pitch = b.Pitch; a.Out = b.Out; a.RayWait = b.RayWait; a.PulseWait = b.PulseWait; a.LeapWait = b.LeapWait;
            a.Leaping = b.Leaping; a.Stumbling = b.Stumbling; a.Dazzled = b.Dazzled; a.Down = b.Down; a.Carrying = b.Carrying; a.Searching = b.Searching; a.Progress = b.Progress;
            a.PulseAge = b.PulseAge; a.PulseAt = b.PulseAt; a.RayOn = b.RayOn; a.RayAt = b.RayAt; a.RayWay = b.RayWay; a.RayGone = b.RayGone;
            Glare = b.Glare;
            Ship p = Ship, q = s.Ship;
            p.At = q.At; p.Going = q.Going; p.Yaw = q.Yaw; p.View = q.View; p.Pitch = q.Pitch; p.State = q.State; p.Battery = q.Battery; p.Beam = q.Beam; p.Heat = q.Heat;
            p.Landed = q.Landed; p.Lifting = q.Lifting; p.Lift = q.Lift; p.Wired = q.Wired;
            for (int i = 0; i < Cows.Length; i++) { Cow c = Cows[i], d = s.Cows[i]; c.At = d.At; c.Yaw = d.Yaw; c.Speed = d.Speed; c.Fear = d.Fear; c.Gone = d.Gone; }

            Reach = s.Outcome == 0 ? s.InReach(out ReachWhich) : Job.None;
            Searchable = a.Out && !a.Carrying && a.Down <= 0f && a.Dazzled <= 0f ? s.Searchable() : -1;
            Grip = p.State == ShipPhase.Flying ? s.Grip(p.At) : -1;
            Ripped = Bits(s.Ripped); Gone = Bits(s.Gone);
            s.Warm.CopyTo(Warm, 0); s.Noise.CopyTo(Noise, 0); s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        static int Bits(bool[] all)
        {
            int b = 0;
            for (int i = 0; i < all.Length; i++) if (all[i]) b |= 1 << i;
            return b;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(TakenState a, TakenState b, float t)
        {
            Copy(b);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t); Clock = Mathf.Lerp(a.Clock, b.Clock, t);
            Farmer.At = Near(a.Farmer.At, b.Farmer.At, t);
            Farmer.Yaw = Mathf.LerpAngle(a.Farmer.Yaw, b.Farmer.Yaw, t); Farmer.Pitch = Mathf.Lerp(a.Farmer.Pitch, b.Farmer.Pitch, t);
            Farmer.Duck = Mathf.Lerp(a.Farmer.Duck, b.Farmer.Duck, t); Farmer.In = Mathf.Lerp(a.Farmer.In, b.Farmer.In, t);
            if (a.Farmer.Doing == b.Farmer.Doing) Farmer.Progress = Mathf.Lerp(a.Farmer.Progress, b.Farmer.Progress, t);
            Alien.At = Near(a.Alien.At, b.Alien.At, t);
            Alien.Yaw = Mathf.LerpAngle(a.Alien.Yaw, b.Alien.Yaw, t); Alien.Pitch = Mathf.Lerp(a.Alien.Pitch, b.Alien.Pitch, t);
            Alien.PulseAge = a.Alien.PulseAge > b.Alien.PulseAge ? b.Alien.PulseAge : Mathf.Lerp(a.Alien.PulseAge, b.Alien.PulseAge, t);
            if (a.Alien.RayOn && b.Alien.RayOn) Alien.RayAt = Vector2.Lerp(a.Alien.RayAt, b.Alien.RayAt, t);
            Ship.At = Near(a.Ship.At, b.Ship.At, t); Ship.Going = Vector2.Lerp(a.Ship.Going, b.Ship.Going, t);
            Ship.Yaw = Mathf.LerpAngle(a.Ship.Yaw, b.Ship.Yaw, t); Ship.View = Mathf.LerpAngle(a.Ship.View, b.Ship.View, t); Ship.Pitch = Mathf.Lerp(a.Ship.Pitch, b.Ship.Pitch, t);
            Ship.Landed = Mathf.Lerp(a.Ship.Landed, b.Ship.Landed, t);
            if (a.Ship.Lifting == b.Ship.Lifting) Ship.Lift = Mathf.Lerp(a.Ship.Lift, b.Ship.Lift, t);
            for (int i = 0; i < Cows.Length; i++) { Cows[i].At = Near(a.Cows[i].At, b.Cows[i].At, t); Cows[i].Yaw = Mathf.LerpAngle(a.Cows[i].Yaw, b.Cows[i].Yaw, t); }
        }

        static Vector2 Near(Vector2 a, Vector2 b, float t) => (b - a).sqrMagnitude > 9f ? b : Vector2.Lerp(a, b, t);

        float[] scratch;
        void Copy(TakenState from) { scratch = from.Write(scratch); Read(scratch); }

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        static int Size
        {
            get
            {
                if (size == 0) { var s = new TakenState { data = new float[1024], writing = true }; s.Walk(); size = s.at; }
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
            Pass(ref Time); Pass(ref Pace); Pass(ref Pilot); Pass(ref Clock); Pass(ref Outcome); Pass(ref Gun);
            var f = Farmer;
            Pass(ref f.At); Pass(ref f.Going); Pass(ref f.Yaw); Pass(ref f.Pitch); Pass(ref f.Duck); Pass(ref f.Breath); Pass(ref f.Torch);
            Pass(ref f.Winded); Pass(ref f.Flat); Pass(ref f.TorchOn); Pass(ref f.Sprinting); Pass(ref f.Shells); Pass(ref f.Hidden); Pass(ref f.In);
            int doing = (int)f.Doing, reach = (int)Reach, state = (int)Ship.State;
            Pass(ref doing); f.Doing = (Job)doing;
            Pass(ref f.Which); Pass(ref f.Progress); Pass(ref f.Held); Pass(ref f.Loose); Pass(ref f.Grabs);
            Pass(ref f.Safe); Pass(ref f.Stun); Pass(ref f.Shown); Pass(ref f.InBeam); Pass(ref f.Tag); Pass(ref f.Calls);
            var a = Alien;
            Pass(ref a.At); Pass(ref a.Going); Pass(ref a.Yaw); Pass(ref a.Pitch); Pass(ref a.Out); Pass(ref a.RayWait); Pass(ref a.PulseWait); Pass(ref a.LeapWait);
            Pass(ref a.Leaping); Pass(ref a.Stumbling); Pass(ref a.Dazzled); Pass(ref a.Down); Pass(ref a.Carrying); Pass(ref a.Searching); Pass(ref a.Progress);
            Pass(ref a.PulseAge); Pass(ref a.PulseAt); Pass(ref a.RayOn); Pass(ref a.RayAt); Pass(ref a.RayWay); Pass(ref a.RayGone);
            var p = Ship;
            Pass(ref p.At); Pass(ref p.Going); Pass(ref p.Yaw); Pass(ref p.View); Pass(ref p.Pitch); Pass(ref state); p.State = (ShipPhase)state;
            Pass(ref p.Battery); Pass(ref p.Beam); Pass(ref p.Heat); Pass(ref p.Landed); Pass(ref p.Lifting); Pass(ref p.Lift); Pass(ref p.Wired);
            foreach (var c in Cows) { Pass(ref c.At); Pass(ref c.Yaw); Pass(ref c.Speed); Pass(ref c.Fear); Pass(ref c.Gone); }
            Pass(ref reach); Reach = (Job)reach;
            Pass(ref ReachWhich); Pass(ref Searchable); Pass(ref Grip); Pass(ref Glare); Pass(ref Ripped); Pass(ref Gone);
            for (int i = 0; i < Warm.Length; i++) Pass(ref Warm[i]);
            for (int i = 0; i < Noise.Length; i++) Pass(ref Noise[i]);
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
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own looking about isn't delayed: see TakenView.
    /// </summary>
    public sealed class TakenStream
    {
        const float Delay = 0.06f, Lost = 0.3f;
        readonly TakenState[] ring = new TakenState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public TakenStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new TakenState(); }

        TakenState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public TakenState Newest => count > 0 ? Back(0) : null;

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
        public bool Sample(TakenState into, float dt)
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
            TakenState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
