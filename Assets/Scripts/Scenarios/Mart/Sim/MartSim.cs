using Foresight;
using UnityEngine;

namespace Mart.Sim
{
    /// <summary>What just happened, for sounds and sparks. Much: a product, a number of things or a speed, whichever fits.</summary>
    public enum Happening : byte
    { None, Take, In, Spill, Drop, Bump, Ram, Crash, Topple, Ride, Short, Beep, Paid, Swept, LastCall }

    public struct Moment
    {
        public Happening Kind;
        public int Who;
        public Vector3 At;
        public float Much;
    }

    /// <summary>Something that has fallen out of a cart. Product: -1 = nothing.</summary>
    public struct Loose
    {
        public int Product;
        public Vector3 At, Vel;
        public float Age, Turn;
    }

    /// <summary>
    /// The game: two shoppers, two lists, one shop. Whoever stands at a register first with everything on their list in the
    /// cart, for as long as it takes to scan it, wins. No scene objects, so it runs just as well in a test.
    /// </summary>
    public sealed class MartSim : IGame
    {
        public const int Kept = 16;

        /// <summary>Steps taken.</summary>
        public int Tick { get; private set; }
        /// <summary>
        /// On the joiner's machine, which runs ahead of the host's (see Online.cs): the shopper who is pushed there. Who wins is for
        /// the host to say then, and whose tower falls too, if it isn't theirs. Otherwise -1.
        /// </summary>
        public int Led = -1;

        public readonly Shop Shop;
        public readonly Shopper[] Shoppers = { new Shopper(), new Shopper() };
        public readonly Loose[] Floor = new Loose[Rules.MostLoose];
        /// <summary>Which way each tower of tins fell, and how long ago. Less than 0: it still stands.</summary>
        public readonly float[] Fell = { -1f, -1f }, FellTo = new float[2];
        public float Time, Clock = Rules.Seconds;
        /// <summary>0 while it goes on, 1 or 2 for who won, 3 for a draw.</summary>
        public int Outcome;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        readonly Dice dice;
        readonly Pad[] last = new Pad[2];
        readonly float[] bumped = new float[2];
        readonly bool[] rode = new bool[2];

        public MartSim(int seed)
        {
            var random = new System.Random(seed);
            dice = new Dice(seed);
            Shop = new Shop(random.Next(1 << 24)); // so that it fits into a float, on its way to the joiner
            var lists = Shop.Lists(random.Next());
            for (int p = 0; p < 2; p++)
            {
                Shoppers[p].At = Shop.Start(p);
                Shoppers[p].List = lists[p];
            }
            for (int i = 0; i < Floor.Length; i++) Floor[i] = nothing;
        }

        float Any(float from, float to) => from + (to - from) * (float)dice.NextDouble();
        static Vector3 Up(Vector2 p, float y) => new Vector3(p.x, y, p.y);
        void Tell(Happening kind, int who, Vector3 at, float much) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, Who = who, At = at, Much = much };

        /// <summary>What somebody pressed in the latest step.</summary>
        public Pad Pressed(int who) => last[who];

        /// <summary>All but the shop and the lists: those come from the number it was made with.</summary>
        public void Sync(Tape t)
        {
            int tick = Tick;
            t.Do(ref tick);
            Tick = tick;
            t.Do(ref Time); t.Do(ref Clock); t.Do(ref Outcome);
            foreach (var s in Shoppers) s.Sync(t);
            for (int i = 0; i < 2; i++)
            {
                last[i].Sync(t);
                t.Do(ref Fell[i]);
                t.Open(); t.Rare(ref FellTo[i]); t.Rare(ref bumped[i]); t.Rare(ref rode[i]); t.Close();
            }
            dice.Sync(t);
            int lying = 0;
            for (int i = 0; i < Floor.Length; i++) if (Floor[i].Product >= 0) lying |= 1 << i;
            t.Do(ref lying);
            for (int i = 0; i < Floor.Length; i++)
            {
                ref Loose it = ref Floor[i];
                if ((lying >> i & 1) == 0) { it = nothing; continue; }
                t.Do(ref it.Product); t.Do(ref it.At); t.Do(ref it.Vel); t.Do(ref it.Age); t.Do(ref it.Turn);
            }
            t.Do(ref MomentCount);
            for (int i = 0; i < Kept; i++)
            {
                ref Moment m = ref Moments[i];
                int what = (int)m.Kind | m.Who << 6;
                t.Do(ref what); t.Do(ref m.At); t.Do(ref m.Much);
                m.Kind = (Happening)(what & 63); m.Who = what >> 6;
            }
        }
        static readonly Loose nothing = new Loose { Product = -1 };

        public void Step(in Pad a, in Pad b, float dt)
        {
            Tick++;
            last[0] = a; last[1] = b;
            Time += dt;
            for (int i = 0; i < 2; i++) if (Fell[i] >= 0f) Fell[i] += dt;
            Things(dt);
            bool over = Outcome != 0;
            for (int p = 0; p < 2; p++)
            {
                var s = Shoppers[p];
                s.Move(over ? default : p == 0 ? a : b, dt);
                if (s.Riding && !rode[p]) Tell(Happening.Ride, p, Up(s.At, 0f), s.Speed);
                rode[p] = s.Riding;
                bumped[p] = Mathf.Max(0f, bumped[p] - dt);
            }
            for (int k = 0; k < 2; k++)
            {
                Meet();
                for (int p = 0; p < 2; p++) Solid(p);
            }
            if (over) return;

            for (int p = 0; p < 2; p++) Hands(p, (p == 0 ? a : b).Grab, dt);
            float before = Clock;
            Clock = Mathf.Max(0f, Clock - dt);
            if (before > Rules.LastCall && Clock <= Rules.LastCall) Tell(Happening.LastCall, 0, default, Clock);
            bool paid0 = Register(0, dt), paid1 = Register(1, dt);
            if (Led >= 0) return;
            if (paid0 || paid1) { Outcome = paid0 && paid1 ? 3 : paid0 ? 1 : 2; return; }
            if (Clock > 0f) return;
            int ahead = Shoppers[0].Count - Shoppers[1].Count;
            Outcome = ahead == 0 ? 3 : ahead > 0 ? 1 : 2;
        }

        // ---------------------------------------------------------------- the list

        void Hands(int p, bool grab, float dt)
        {
            var s = Shoppers[p];
            if (s.Hand >= 0)
            {
                s.HandFor += dt;
                if (s.HandFor >= Rules.Toss)
                {
                    s.Has[s.Hand] = true;
                    Tell(Happening.In, p, Up(s.Cart, 0.8f), s.List[s.Hand]);
                    s.Hand = -1;
                }
            }
            Look(s);
            if (!grab || s.Near < 0 || s.Hand >= 0 || s.Silly > 0f || s.Riding) return;
            s.Hand = s.Near;
            s.HandFor = 0f;
            int product = s.List[s.Near];
            if (s.NearLoose >= 0) { s.HandFrom = Floor[s.NearLoose].At; Floor[s.NearLoose] = nothing; }
            else s.HandFrom = Up(Shop.BayOf(product).Nearest(s.Body), 1f);
            s.Near = s.NearLoose = -1;
            Tell(Happening.Take, p, s.HandFrom, product);
        }

        /// <summary>What on their list is in reach: off the floor first, then the nearest shelf.</summary>
        void Look(Shopper s)
        {
            s.Near = s.NearLoose = -1;
            float best = Rules.ReachFloor;
            for (int i = 0; i < Floor.Length; i++)
            {
                if (Floor[i].Product < 0 || Floor[i].Age < Rules.PickAfter) continue;
                int line = Needs(s, Floor[i].Product);
                if (line < 0) continue;
                var at = new Vector2(Floor[i].At.x, Floor[i].At.z);
                float far = Mathf.Min((at - s.Body).magnitude, (at - s.Cart).magnitude);
                if (far < best) { best = far; s.Near = line; s.NearLoose = i; }
            }
            if (s.Near >= 0) return;
            best = Rules.Reach;
            for (int line = 0; line < s.List.Length; line++)
            {
                if (s.Has[line] || s.Hand == line) continue;
                var bay = Shop.BayOf(s.List[line]);
                if (Vector2.Dot(s.Body - bay.At, bay.Out) < 0f) continue; // from behind
                float far = (bay.Nearest(s.Body) - s.Body).magnitude;
                if (far < best) { best = far; s.Near = line; }
            }
        }

        /// <summary>The line of their list this is on, if it isn't in the cart yet. Otherwise -1.</summary>
        public static int Needs(Shopper s, int product)
        {
            for (int i = 0; i < s.List.Length; i++) if (s.List[i] == product) return s.Has[i] || s.Hand == i ? -1 : i;
            return -1;
        }

        /// <summary>True once everything has been scanned.</summary>
        bool Register(int p, float dt)
        {
            var s = Shoppers[p];
            int lane = Shop.LaneAt(s.Cart);
            bool full = s.Full;
            if (lane != s.Lane)
            {
                s.Lane = lane;
                s.Scanned = 0; s.ScanFor = 0f;
                if (lane >= 0 && !full) Tell(Happening.Short, p, Up(s.Cart, 1f), s.List.Length - s.Count);
            }
            if (lane < 0 || !full || s.Silly > 0f) { s.Scanned = 0; s.ScanFor = 0f; return false; }
            s.ScanFor += dt;
            if (s.ScanFor < Rules.Scan || s.Scanned == s.List.Length) return false;
            s.ScanFor -= Rules.Scan;
            s.Scanned++;
            Tell(Happening.Beep, p, Up(s.Cart, 1f), s.Scanned);
            if (s.Scanned < s.List.Length) return false;
            Tell(Happening.Paid, p, Up(s.Cart, 1f), lane);
            return true;
        }

        // ---------------------------------------------------------------- crashing into each other, and into the shop

        void Meet()
        {
            Shopper a = Shoppers[0], b = Shoppers[1];
            if ((a.At - b.At).sqrMagnitude > 9f) return;
            for (int i = 0; i < Shopper.Circles; i++)
                for (int k = 0; k < Shopper.Circles; k++)
                {
                    Vector2 way = b.Circle(k) - a.Circle(i);
                    float far = way.magnitude, deep = Shopper.WideOf(i) + Shopper.WideOf(k) - far;
                    if (deep <= 0f) continue;
                    Vector2 n = far > 1e-4f ? way / far : a.Right;
                    float give = a.Give(i, n) + b.Give(k, n), each = deep / give;
                    float fromA = Vector2.Dot(a.VelOf(i), n), fromB = -Vector2.Dot(b.VelOf(k), n), closing = fromA + fromB;
                    a.Shift(i, -n, each); b.Shift(k, n, each);
                    if (closing <= 0f) continue;
                    float knock = closing * (1f + Rules.Bounce) / give;
                    a.Knock(i, -n, knock); b.Knock(k, n, knock);
                    Vector3 at = Up(a.Circle(i) + n * Shopper.WideOf(i), 0.7f);
                    bool hurtB = fromA > Rules.Ram && b.Safe <= 0f, hurtA = fromB > Rules.Ram && a.Safe <= 0f;
                    if (hurtA || hurtB) Tell(Happening.Ram, hurtB ? 0 : 1, at, closing);
                    else if (closing > 0.8f && bumped[0] <= 0f) { Tell(Happening.Bump, 0, at, closing); bumped[0] = 0.25f; }
                    int many = Mathf.Min(1 + (int)((closing - Rules.Ram) / Rules.RamMore), Rules.MostSpilled);
                    if (hurtB) Hurt(1, many, Rules.Silly, n, closing);
                    if (hurtA) Hurt(0, many, Rules.Silly, -n, closing);
                }
        }

        void Solid(int p)
        {
            var s = Shoppers[p];
            for (int i = 0; i < Shopper.Circles; i++)
            {
                float wide = Shopper.WideOf(i);
                foreach (var block in Shop.Blocks)
                {
                    Vector2 c = s.Circle(i), near = block.Nearest(c), way = c - near;
                    float far = way.magnitude;
                    if (far >= wide) continue;
                    Vector2 n = way / Mathf.Max(far, 1e-4f);
                    if (far < 1e-4f) // the middle has got in: the shortest way out
                    {
                        float l = c.x - block.Min.x, r = block.Max.x - c.x, d = c.y - block.Min.y, u = block.Max.y - c.y, m = Mathf.Min(Mathf.Min(l, r), Mathf.Min(d, u));
                        n = m == l ? Vector2.left : m == r ? Vector2.right : m == d ? Vector2.down : Vector2.up;
                        far = -m;
                    }
                    Against(p, i, n, wide - far);
                }
                for (int t = 0; t < Shop.Towers.Length; t++)
                {
                    if (Fell[t] >= 0f || Led >= 0 && Led != p) continue;
                    Vector2 way = s.Circle(i) - Shop.Towers[t];
                    float far = way.magnitude;
                    if (far >= wide + Shop.TowerWide) continue;
                    Vector2 n = way / Mathf.Max(far, 1e-4f);
                    if (-Vector2.Dot(s.VelOf(i), n) > Rules.Topple)
                    {
                        Fell[t] = 0f;
                        FellTo[t] = Mathf.Atan2(s.Vel.x, s.Vel.y) * Mathf.Rad2Deg;
                        Tell(Happening.Topple, p, Up(Shop.Towers[t], 0.7f), t);
                        s.Vel *= 1f - Rules.ToppleCost;
                    }
                    else Against(p, i, n, wide + Shop.TowerWide - far);
                }
            }
        }

        /// <summary>Out of something that doesn't move.</summary>
        void Against(int p, int circle, Vector2 n, float deep)
        {
            var s = Shoppers[p];
            float give = s.Give(circle, n), speed = -Vector2.Dot(s.VelOf(circle), n);
            s.Shift(circle, n, deep / give);
            if (speed <= 0f) return;
            s.Knock(circle, n, speed * (1f + Rules.BounceOff) / give);
            Vector3 at = Up(s.Circle(circle) - n * Shopper.WideOf(circle), 0.6f);
            if (speed > Rules.Shelf && s.Safe <= 0f)
            {
                Tell(Happening.Crash, p, at, speed);
                Hurt(p, 1, Rules.Bruised, n, speed);
            }
            else if (speed > 1.4f && bumped[p] <= 0f) { Tell(Happening.Bump, p, at, speed); bumped[p] = 0.25f; }
        }

        /// <summary>Knocked silly, and something falls out.</summary>
        void Hurt(int p, int many, float silly, Vector2 way, float speed)
        {
            var s = Shoppers[p];
            s.Silly = silly; s.Safe = Rules.Safe; s.Riding = false;
            for (int k = Mathf.Min(many, s.Count); k > 0; k--)
            {
                int which = dice.Next(s.Count);
                for (int i = 0; i < s.Has.Length; i++)
                    if (s.Has[i] && which-- == 0) { s.Has[i] = false; Spill(p, s.List[i], way, speed); break; }
            }
        }

        // ---------------------------------------------------------------- what lies on the floor

        void Spill(int p, int product, Vector2 way, float speed)
        {
            int into = 0;
            for (int i = 0; i < Floor.Length; i++)
            {
                if (Floor[i].Product < 0) { into = i; break; }
                if (Floor[i].Age > Floor[into].Age) into = i;
            }
            var s = Shoppers[p];
            Vector2 v = way * (speed * Any(0.25f, 0.5f)) + new Vector2(-way.y, way.x) * Any(-1.8f, 1.8f);
            Floor[into] = new Loose { Product = product, At = Up(s.Cart, 1f), Vel = Up(v, Any(2.4f, 3.6f)), Turn = Any(0f, 360f) };
            Tell(Happening.Spill, p, Floor[into].At, product);
        }

        /// <summary>The nearest spot beside a block that's in the shop.</summary>
        static Vector2 Off(in Block b, Vector2 p)
        {
            Vector2 best = p;
            float near = 1e9f;
            for (int i = 0; i < 4; i++)
            {
                Vector2 q = i == 0 ? new Vector2(b.Min.x - Rules.Ball, p.y) : i == 1 ? new Vector2(b.Max.x + Rules.Ball, p.y) : i == 2 ? new Vector2(p.x, b.Min.y - Rules.Ball) : new Vector2(p.x, b.Max.y + Rules.Ball);
                float far = (q - p).sqrMagnitude;
                if (far < near && Mathf.Abs(q.x) < Shop.Wide && q.y > 0f && q.y < Shop.Deep) { near = far; best = q; }
            }
            return best;
        }

        void Things(float dt)
        {
            for (int i = 0; i < Floor.Length; i++)
            {
                ref Loose it = ref Floor[i];
                if (it.Product < 0) continue;
                it.Age += dt;
                if (it.Age > Rules.SweptAfter) { Tell(Happening.Swept, 0, it.At, it.Product); it = nothing; continue; }
                it.Vel.y -= Rules.Gravity * dt;
                it.At += it.Vel * dt;
                if (it.At.y < Rules.Ball)
                {
                    it.At.y = Rules.Ball;
                    if (it.Vel.y < -0.9f) { Tell(Happening.Drop, 0, it.At, -it.Vel.y); it.Vel.y *= -Rules.Bouncy; it.Vel.x *= 0.7f; it.Vel.z *= 0.7f; }
                    else it.Vel.y = 0f;
                }
                var flat = new Vector2(it.Vel.x, it.Vel.z);
                var at = new Vector2(it.At.x, it.At.z);
                if (it.At.y < Rules.Ball + 0.02f) flat = Vector2.MoveTowards(flat, Vector2.zero, Rules.Rolling * dt);
                foreach (var block in Shop.Blocks)
                {
                    if (it.At.y > block.High) continue;
                    Vector2 way = at - block.Nearest(at);
                    float far = way.magnitude;
                    if (far >= Rules.Ball) continue;
                    if (far < 1e-4f) // over it, or in it
                    {
                        Vector2 off = Off(block, at) - at;
                        if (it.At.y > block.High - 0.3f) { it.At.y = block.High; it.Vel.y = Mathf.Abs(it.Vel.y) * Rules.Bouncy; flat += off.normalized * (6f * dt); } // rolls off
                        else { at += off; flat = off.normalized * (flat.magnitude * Rules.Bouncy); }
                        continue;
                    }
                    Vector2 n = way / far;
                    at += n * (Rules.Ball - far);
                    float into = Vector2.Dot(flat, n);
                    if (into < 0f) flat -= n * (into * (1f + Rules.Bouncy));
                }
                if (it.At.y < 0.5f)
                    foreach (var s in Shoppers)
                        for (int c = 0; c < Shopper.Circles; c++)
                        {
                            Vector2 way = at - s.Circle(c);
                            float far = way.magnitude, deep = Shopper.WideOf(c) + Rules.Ball - far;
                            if (deep <= 0f || far < 1e-4f) continue;
                            Vector2 n = way / far;
                            at += n * deep;
                            float kick = Vector2.Dot(s.VelOf(c) - flat, n);
                            if (kick > 0f) flat += n * (kick * 1.15f);
                        }
                it.Turn = Mathf.Repeat(it.Turn + flat.magnitude * dt / Rules.Ball * Mathf.Rad2Deg, 360f);
                it.At.x = at.x; it.At.z = at.y; it.Vel.x = flat.x; it.Vel.z = flat.y;
            }
        }
    }
}
