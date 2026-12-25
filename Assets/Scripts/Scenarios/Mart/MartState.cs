using Mart.Sim;
using UnityEngine;

namespace Mart
{
    /// <summary>One shopper as they are seen: what MartState needs of a Shopper.</summary>
    public sealed class Pushing
    {
        public Vector2 At, Vel;
        public float Yaw, Spin, Breath = 1f, Silly, Safe, Stride, HandFor, ScanFor;
        public bool Riding;
        public readonly int[] List = new int[Rules.Items];
        public readonly bool[] Has = new bool[Rules.Items];
        public int Hand = -1, Near = -1, NearLoose = -1, Lane = -1, Scanned;
        public Vector3 HandFrom;

        /// <summary>Things in the cart. Not sent: counted.</summary>
        public int Count;
        public bool Full => Count == Has.Length;

        public Vector2 Forward => new Vector2(Mathf.Sin(Yaw * Mathf.Deg2Rad), Mathf.Cos(Yaw * Mathf.Deg2Rad));
        public Vector2 Right => new Vector2(Mathf.Cos(Yaw * Mathf.Deg2Rad), -Mathf.Sin(Yaw * Mathf.Deg2Rad));
        public Vector2 Cart => At + Forward * Rules.CartAt;
        public Vector2 Body => At + Forward * Rules.ShopperAt;
        public float Speed => Vector2.Dot(Vel, Forward);

        public void Count_()
        {
            Count = 0;
            foreach (bool has in Has) if (has) Count++;
        }
    }

    /// <summary>
    /// Everything it takes to draw and hear the shop at one moment. The host copies it out of MartSim; online, the same numbers go
    /// to the joiner. What stands on which shelf isn't sent: Seed is enough.
    /// </summary>
    public sealed class MartState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        public float Clock = Rules.Seconds;
        public int Seed = -1, Outcome;
        Shop shop;
        /// <summary>What stands where: worked out from Seed. Null until there is one.</summary>
        public Shop Shop => Seed < 0 ? null : shop != null && shop.Seed == Seed ? shop : shop = new Shop(Seed);
        public readonly Pushing[] Shoppers = { new Pushing(), new Pushing() };
        public readonly Loose[] Floor = new Loose[Rules.MostLoose];
        public readonly float[] Fell = { -1f, -1f }, FellTo = new float[2];

        /// <summary>The latest things that happened: number n is at [n % MartSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[MartSim.Kept];
        public int MomentCount;

        public MartState() { for (int i = 0; i < Floor.Length; i++) Floor[i].Product = -1; }

        public void Take(MartSim s, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Seed = s.Shop.Seed; Outcome = s.Outcome; shop = s.Shop;
            for (int p = 0; p < 2; p++)
            {
                Shopper a = s.Shoppers[p];
                var c = Shoppers[p];
                c.At = a.At; c.Vel = a.Vel; c.Yaw = a.Yaw; c.Spin = a.Spin; c.Breath = a.Breath; c.Silly = a.Silly; c.Safe = a.Safe; c.Stride = a.Stride;
                c.Riding = a.Riding; c.Hand = a.Hand; c.HandFrom = a.HandFrom; c.HandFor = a.HandFor; c.Near = a.Near; c.NearLoose = a.NearLoose;
                c.Lane = a.Lane; c.Scanned = a.Scanned; c.ScanFor = a.ScanFor;
                a.List.CopyTo(c.List, 0); a.Has.CopyTo(c.Has, 0);
                c.Count_();
            }
            s.Floor.CopyTo(Floor, 0); s.Fell.CopyTo(Fell, 0); s.FellTo.CopyTo(FellTo, 0);
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(MartState a, MartState b, float t)
        {
            float k = a == b ? 1f : Mathf.Clamp01(t);
            Time = Mathf.Lerp(a.Time, b.Time, k);
            Pace = b.Pace; Clock = b.Clock; Seed = b.Seed; Outcome = b.Outcome;
            for (int p = 0; p < 2; p++) Blend(Shoppers[p], a.Shoppers[p], b.Shoppers[p], k);
            for (int i = 0; i < Floor.Length; i++)
            {
                Loose from = a.Floor[i], to = b.Floor[i];
                if (from.Product == to.Product && (from.At - to.At).sqrMagnitude < 4f)
                {
                    from.At = Vector3.Lerp(from.At, to.At, k);
                    from.Turn = Turn(from.Turn, to.Turn, k);
                    from.Vel = to.Vel; from.Age = to.Age;
                    Floor[i] = from;
                }
                else Floor[i] = to;
            }
            for (int i = 0; i < 2; i++) { Fell[i] = a.Fell[i] < 0f ? b.Fell[i] : Mathf.Lerp(a.Fell[i], b.Fell[i], k); FellTo[i] = b.FellTo[i]; }
            b.Moments.CopyTo(Moments, 0);
            MomentCount = b.MomentCount;
        }

        static void Blend(Pushing c, Pushing a, Pushing b, float t)
        {
            c.At = Vector2.Lerp(a.At, b.At, t); c.Vel = Vector2.Lerp(a.Vel, b.Vel, t);
            c.Yaw = Turn(a.Yaw, b.Yaw, t); c.Spin = Mathf.Lerp(a.Spin, b.Spin, t); c.Breath = Mathf.Lerp(a.Breath, b.Breath, t);
            c.Silly = Mathf.Lerp(a.Silly, b.Silly, t); c.Safe = b.Safe; c.Stride = Mathf.Lerp(a.Stride, b.Stride, t);
            c.Riding = b.Riding; c.Hand = b.Hand; c.HandFrom = b.HandFrom; c.HandFor = a.Hand == b.Hand ? Mathf.Lerp(a.HandFor, b.HandFor, t) : b.HandFor;
            c.Near = b.Near; c.NearLoose = b.NearLoose; c.Lane = b.Lane; c.Scanned = b.Scanned; c.ScanFor = b.ScanFor;
            b.List.CopyTo(c.List, 0); b.Has.CopyTo(c.Has, 0);
            c.Count = b.Count;
        }

        static float Turn(float a, float b, float t) => a + (Mathf.Repeat(b - a + 180f, 360f) - 180f) * t;

        // ---------------------------------------------------------------- over the wire

        // Read and Write walk the same fields in the same order; a float array is what the network carries. How long it gets
        // depends on how much lies on the floor.
        float[] data = new float[200];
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
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Seed); Pass(ref Outcome);
            Pass(Shoppers[0]); Pass(Shoppers[1]);
            for (int i = 0; i < 2; i++) { Pass(ref Fell[i]); Pass(ref FellTo[i]); }
            int lying = 0;
            for (int i = 0; i < Floor.Length; i++) if (Floor[i].Product >= 0) lying |= 1 << i;
            Pass(ref lying);
            for (int i = 0; i < Floor.Length; i++) { if ((lying >> i & 1) != 0) Pass(ref Floor[i]); else Floor[i].Product = -1; }
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                int kind = (int)Moments[i].Kind | Moments[i].Who << 6;
                Pass(ref kind);
                Moments[i].Kind = (Happening)(kind & 63); Moments[i].Who = kind >> 6;
                Pass(ref Moments[i].At); Pass(ref Moments[i].Much);
            }
        }

        void Pass(Pushing c)
        {
            Pass(ref c.At.x); Pass(ref c.At.y); Pass(ref c.Vel.x); Pass(ref c.Vel.y); Pass(ref c.Yaw); Pass(ref c.Spin);
            Pass(ref c.Breath); Pass(ref c.Silly); Pass(ref c.Safe); Pass(ref c.Stride); Pass(ref c.HandFor); Pass(ref c.ScanFor); Pass(ref c.HandFrom);
            int has = c.Riding ? 1 : 0;
            for (int i = 0; i < c.Has.Length; i++) if (c.Has[i]) has |= 2 << i;
            Pass(ref has);
            c.Riding = (has & 1) != 0;
            for (int i = 0; i < c.Has.Length; i++) c.Has[i] = (has & 2 << i) != 0;
            // Five bits each: -1 is sent as 0.
            int which = c.Hand + 1 | c.Near + 1 << 5 | c.NearLoose + 1 << 10 | c.Lane + 1 << 15 | c.Scanned << 18;
            Pass(ref which);
            c.Hand = (which & 31) - 1; c.Near = (which >> 5 & 31) - 1; c.NearLoose = (which >> 10 & 31) - 1; c.Lane = (which >> 15 & 7) - 1; c.Scanned = which >> 18;
            for (int i = 0; i < c.List.Length; i += 4) // four things in one number: a float holds 24 bits exactly
            {
                int four = 0;
                for (int k = 0; k < 4 && i + k < c.List.Length; k++) four |= c.List[i + k] << k * 6;
                Pass(ref four);
                for (int k = 0; k < 4 && i + k < c.List.Length; k++) c.List[i + k] = four >> k * 6 & 63;
            }
            if (!writing) c.Count_();
        }

        /// <summary>Something on the floor, to within a centimetre, in two numbers.</summary>
        void Pass(ref Loose it)
        {
            const float reach = 26f, steps = 4095f;
            int Pack(float v, float most, float n) => Mathf.RoundToInt(Mathf.Clamp01(v / most) * n);
            int where = Pack(it.At.x + reach / 2f, reach, steps) | Pack(it.At.z + 1f, reach, steps) << 12;
            int what = it.Product | Pack(it.At.y, 5f, 511f) << 6 | Pack(Mathf.Repeat(it.Turn, 360f), 360f, 255f) << 15 | (it.Age >= Rules.PickAfter ? 1 << 23 : 0);
            Pass(ref where); Pass(ref what);
            if (writing) return;
            it.Product = what & 63;
            it.At = new Vector3((where & 4095) / steps * reach - reach / 2f, (what >> 6 & 511) / 511f * 5f, (where >> 12) / steps * reach - 1f);
            it.Turn = (what >> 15 & 255) / 255f * 360f;
            it.Age = (what >> 23) != 0 ? Rules.PickAfter : 0f;
        }

        void Pass(ref float v) { if (writing) { if (at == data.Length) System.Array.Resize(ref data, at * 2); data[at++] = v; } else v = at < data.Length ? data[at++] : 0f; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }
    }

    /// <summary>Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.</summary>
    public sealed class MartStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly MartState[] ring = new MartState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public MartStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new MartState(); }

        MartState Back(int n) => ring[(count - 1 - n) % ring.Length];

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
        public bool Sample(MartState into, float dt)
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
            MartState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
