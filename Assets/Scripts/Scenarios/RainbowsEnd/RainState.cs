using Rainbow.Sim;
using UnityEngine;

namespace Rainbow
{
    /// <summary>One carrier as they are seen: what RainState needs of a Runner and their sack.</summary>
    public sealed class Carrier
    {
        public Doing Doing;
        public float DoingFor;
        public Vector3 At, Vel;
        public float Yaw, Pitch, Face, Hug, Stunned, Stride;
        public bool Glance, Sliding, Braking;
        public int Flag, Banked = -1;
        public float EmptyFor, Climbing, Pouring;
        public Vector3 SackAt, SackUp = Vector3.up;
        public float Open = 1f, Tall = 1f;
        public readonly float[] Lean = new float[RainState.Seesaws];
        public readonly Vector3[] Coin = new Vector3[Rules.Most];
        public readonly Sack.Is[] Is = new Sack.Is[Rules.Most];

        /// <summary>Coins in the sack. Not sent: counted.</summary>
        public int Count;

        public void Count_()
        {
            Count = 0;
            for (int i = 0; i < Is.Length; i++) if (Is[i] == Sack.Is.In) Count++;
        }
    }

    /// <summary>
    /// Everything it takes to draw and hear the race at one moment. The host copies it out of RainbowSim; online, the same
    /// numbers go to the joiner. What moves by the clock (hammers, wheel, wind) isn't sent: Time is enough.
    /// </summary>
    public sealed class RainState
    {
        public const int Seesaws = 2;

        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        public float Clock = Rules.Seconds, LastCall = -1f;
        public int First = -1, Outcome;
        public readonly Carrier[] Carriers = { new Carrier(), new Carrier() };

        /// <summary>The latest things that happened: number n is at [n % RainbowSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[RainbowSim.Kept];
        public int MomentCount;

        /// <summary>What a player's gold counts for.</summary>
        public int Total(int p) => Carriers[p].Banked < 0 ? 0 : Carriers[p].Banked + (First == p ? Rules.FirstBonus : 0);

        public void Take(RainbowSim s, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; LastCall = s.LastCall; First = s.First; Outcome = s.Outcome;
            for (int p = 0; p < 2; p++)
            {
                Runner r = s.Runners[p];
                var c = Carriers[p];
                c.Doing = r.Doing; c.DoingFor = r.DoingFor; c.At = r.At; c.Vel = r.Vel;
                c.Yaw = r.Yaw; c.Pitch = r.Pitch; c.Face = r.Face; c.Hug = r.Hug; c.Stunned = r.Stunned; c.Stride = r.Stride;
                c.Glance = r.Glance; c.Sliding = r.Sliding; c.Braking = r.Braking; c.Flag = r.Flag; c.Banked = r.Banked;
                c.EmptyFor = r.EmptyFor; c.Climbing = r.Climbing; c.Pouring = r.Pouring;
                c.SackAt = r.Sack.At; c.SackUp = r.Sack.Up; c.Open = r.Sack.Open; c.Tall = r.Sack.Tall;
                int n = 0;
                foreach (var solid in r.Course.Solids) if (solid.Way == Way.Tip && n < Seesaws) c.Lean[n++] = solid.Lean;
                r.Sack.X.CopyTo(c.Coin, 0);
                r.Sack.State.CopyTo(c.Is, 0);
                c.Count = r.Sack.Count;
            }
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(RainState a, RainState b, float t)
        {
            float k = a == b ? 1f : Mathf.Clamp01(t);
            Time = Mathf.Lerp(a.Time, b.Time, k);
            Pace = b.Pace; Clock = b.Clock; LastCall = b.LastCall; First = b.First; Outcome = b.Outcome;
            for (int p = 0; p < 2; p++) Blend(Carriers[p], a.Carriers[p], b.Carriers[p], k);
            b.Moments.CopyTo(Moments, 0);
            MomentCount = b.MomentCount;
        }

        static void Blend(Carrier c, Carrier a, Carrier b, float t)
        {
            // Put back at a flag: there is no way from one to the other.
            if ((a.At - b.At).sqrMagnitude > 9f) t = 1f;
            c.Doing = b.Doing; c.Glance = b.Glance; c.Sliding = b.Sliding; c.Braking = b.Braking; c.Flag = b.Flag; c.Banked = b.Banked;
            c.DoingFor = a.Doing == b.Doing ? Mathf.Lerp(a.DoingFor, b.DoingFor, t) : b.DoingFor;
            c.At = Vector3.Lerp(a.At, b.At, t); c.Vel = Vector3.Lerp(a.Vel, b.Vel, t);
            c.Yaw = Turn(a.Yaw, b.Yaw, t); c.Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t); c.Face = Turn(a.Face, b.Face, t);
            c.Hug = Mathf.Lerp(a.Hug, b.Hug, t); c.Stunned = Mathf.Lerp(a.Stunned, b.Stunned, t); c.Stride = Mathf.Lerp(a.Stride, b.Stride, t);
            c.EmptyFor = b.EmptyFor; c.Climbing = Mathf.Lerp(a.Climbing, b.Climbing, t); c.Pouring = Mathf.Lerp(a.Pouring, b.Pouring, t);
            c.SackAt = Vector3.Lerp(a.SackAt, b.SackAt, t); c.SackUp = Vector3.Lerp(a.SackUp, b.SackUp, t).normalized;
            c.Open = Mathf.Lerp(a.Open, b.Open, t); c.Tall = Mathf.Lerp(a.Tall, b.Tall, t);
            for (int i = 0; i < Seesaws; i++) c.Lean[i] = Mathf.Lerp(a.Lean[i], b.Lean[i], t);
            for (int i = 0; i < c.Coin.Length; i++)
            {
                c.Is[i] = b.Is[i];
                c.Coin[i] = a.Is[i] == Sack.Is.Gone ? b.Coin[i] : Vector3.Lerp(a.Coin[i], b.Coin[i], t);
            }
            c.Count = b.Count;
        }

        static float Turn(float a, float b, float t) => a + (Mathf.Repeat(b - a + 180f, 360f) - 180f) * t;

        // ---------------------------------------------------------------- over the wire

        // Read and Write walk the same fields in the same order; a float array is what the network carries. How long it gets
        // depends on how many coins are out of the sacks.
        float[] data = new float[600];
        int at;
        bool writing;

        public float[] Write(float[] into)
        {
            at = 0; writing = true;
            Walk();
            if (into == null || into.Length != at) into = new float[at];
            System.Array.Copy(data, into, at);
            return into;
        }

        public bool Read(float[] from)
        {
            if (from == null || from.Length < 60) return false;
            if (data.Length < from.Length) data = new float[from.Length];
            System.Array.Copy(from, data, from.Length);
            at = 0; writing = false;
            Walk();
            return at == from.Length;
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref LastCall); Pass(ref First); Pass(ref Outcome);
            Pass(Carriers[0]); Pass(Carriers[1]);
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                int kind = (int)Moments[i].Kind | Moments[i].Who << 6;
                Pass(ref kind);
                Moments[i].Kind = (Happening)(kind & 63); Moments[i].Who = kind >> 6;
                Pass(ref Moments[i].At); Pass(ref Moments[i].Much);
            }
        }

        void Pass(Carrier c)
        {
            int all = (int)c.Doing | (c.Glance ? 8 : 0) | (c.Sliding ? 16 : 0) | (c.Braking ? 32 : 0) | c.Flag << 6;
            Pass(ref all);
            c.Doing = (Doing)(all & 7); c.Glance = (all & 8) != 0; c.Sliding = (all & 16) != 0; c.Braking = (all & 32) != 0; c.Flag = all >> 6;
            Pass(ref c.DoingFor); Pass(ref c.At); Pass(ref c.Vel); Pass(ref c.Yaw); Pass(ref c.Pitch); Pass(ref c.Face); Pass(ref c.Hug); Pass(ref c.Stunned); Pass(ref c.Stride);
            Pass(ref c.Banked); Pass(ref c.EmptyFor); Pass(ref c.Climbing); Pass(ref c.Pouring);
            Pass(ref c.SackAt); Pass(ref c.SackUp); Pass(ref c.Open); Pass(ref c.Tall);
            for (int i = 0; i < Seesaws; i++) Pass(ref c.Lean[i]);
            for (int i = 0; i < c.Is.Length; i += 8) // eight coins' states in one number
            {
                int states = 0;
                for (int k = 0; k < 8 && i + k < c.Is.Length; k++) states |= (int)c.Is[i + k] << k * 3;
                Pass(ref states);
                for (int k = 0; k < 8 && i + k < c.Is.Length; k++) c.Is[i + k] = (Sack.Is)(states >> k * 3 & 7);
            }
            Vector3 middle = c.SackAt + c.SackUp * (0.265f * c.Tall);
            for (int i = 0; i < c.Is.Length; i++)
                switch (c.Is[i])
                {
                    case Sack.Is.In: Near(ref c.Coin[i], middle, 0.8f * Mathf.Max(1f, c.Tall)); break;
                    case Sack.Is.Gone: break;
                    default: Far(ref c.Coin[i], c.At); break;
                }
            if (!writing) c.Count_();
        }

        /// <summary>A coin in the sack, to within three millimetres (a taller sack: a little more), in one number: a float holds 24 bits exactly.</summary>
        void Near(ref Vector3 v, Vector3 from, float reach)
        {
            const float steps = 255f;
            int Pack(float d) => Mathf.RoundToInt(Mathf.Clamp01((d + reach) / (2f * reach)) * steps);
            float Unpack(int n) => (n & 255) / steps * 2f * reach - reach;
            int all = Pack(v.x - from.x) | Pack(v.y - from.y) << 8 | Pack(v.z - from.z) << 16;
            Pass(ref all);
            if (!writing) v = from + new Vector3(Unpack(all), Unpack(all >> 8), Unpack(all >> 16));
        }

        /// <summary>A coin that has got out, to within a centimetre, in two.</summary>
        void Far(ref Vector3 v, Vector3 from)
        {
            const float reach = 270f, steps = 65535f; // some are left far behind
            int Pack(float d) => Mathf.RoundToInt(Mathf.Clamp01((d + reach) / (2f * reach)) * steps);
            float Unpack(int n) => n / steps * 2f * reach - reach;
            int x = Pack(v.x - from.x), y = Pack(v.y - from.y), z = Pack(v.z - from.z), a = x | (y & 255) << 16, b = z | y >> 8 << 16;
            Pass(ref a); Pass(ref b);
            if (!writing) v = from + new Vector3(Unpack(a & 65535), Unpack(a >> 16 | b >> 16 << 8), Unpack(b & 65535));
        }

        void Pass(ref float v) { if (writing) { if (at == data.Length) System.Array.Resize(ref data, at * 2); data[at++] = v; } else v = at < data.Length ? data[at++] : 0f; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own turning isn't delayed: see RainView.
    /// </summary>
    public sealed class RainStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly RainState[] ring = new RainState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public RainStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new RainState(); }

        RainState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public RainState Newest => count > 0 ? Back(0) : null;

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
        public bool Sample(RainState into, float dt)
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
            RainState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
