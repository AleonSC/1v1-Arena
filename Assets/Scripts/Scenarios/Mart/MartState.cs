using Foresight;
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

        /// <summary>Things in the cart.</summary>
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
    /// Everything it takes to draw and hear the shop at one moment, copied out of a MartSim: the host's, or the one that the
    /// joiner's machine runs.
    /// </summary>
    public sealed class MartState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        public float Clock = Rules.Seconds;
        public int Seed = -1, Outcome;
        Shop shop;
        /// <summary>What stands where. Null until there is one.</summary>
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

        /// <summary>The joiner's: their own game, drawn smoothly over the host's corrections.</summary>
        public void Take(MartFollower f)
        {
            Take(f.Sim, f.Pace);
            Time -= (1f - f.Blend) * MartFollower.Dt;
            for (int p = 0; p < 2; p++) f.Where(p, out Shoppers[p].At, out Shoppers[p].Yaw);
            for (int i = 0; i < Floor.Length; i++) Floor[i] = f.Lying(i);
            f.Events.CopyTo(Moments, 0);
            MomentCount = f.EventCount;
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
    }

    /// <summary>
    /// Someone who only watches: plays the host's updates back a moment late, so there is nearly always one on either side to
    /// glide between. Whoever plays has a MartFollower.
    /// </summary>
    public sealed class MartStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        MartSim sim; // what the host's updates are read into
        int id;
        readonly Tape tape = new Tape();
        readonly MartState[] ring = new MartState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public MartStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new MartState(); }

        MartState Back(int n) => ring[(count - 1 - n) % ring.Length];

        public void Add(float[] data)
        {
            if (data == null || data.Length < 40) return;
            tape.Data = data;
            tape.Start(false);
            var word = new Word();
            word.Sync(tape);
            if (sim == null || word.Id != id) sim = new MartSim(id = word.Id); // the shop, and the lists
            sim.Sync(tape);
            var next = ring[count % ring.Length];
            next.Take(sim, word.Pace);
            count++;
            if (count > 1 && next.Time < Back(1).Time - 0.01f) // a new round: forget the old one
            {
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
                clock = next.Time;
            }
            since = word.Over;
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
