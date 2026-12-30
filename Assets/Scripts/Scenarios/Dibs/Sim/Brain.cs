using UnityEngine;

namespace Dibs.Sim
{
    /// <summary>
    /// Shops and runs with the same buttons as everybody else. It sees what is on the screen: the ground that glows, the car that backs out, what the
    /// other one has just thrown. The better it is, the sooner it sees that, the better it knows what to put into its bag, and when to use it.
    /// </summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        readonly float[] taste = new float[Goods.Kinds];
        int target = -1;
        float dawdle, mood, hands, think, turn, stuck, wander, early;
        Vector2 was, aside;

        public Brain(float skill, int seed)
        {
            this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
            for (int i = 0; i < taste.Length; i++) taste[i] = 1f + Any(-1f, 1f) * By(0.6f, 0.2f);
            mood = Any(3f, 8f);
            dawdle = Any(0.2f, 0.5f) * By(2.5f, 0.8f);
            early = Any(0.2f, 0.6f) * By(-2f, 1f);
            turn = 90f;
        }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        /// <summary>What is worth how much.</summary>
        static readonly float[] worth = { 1.1f, 0.9f, 1.1f, 1.0f, 1.0f, 1.0f, 1.25f, 1.35f };

        public Stick Think(Game g, int who)
        {
            const float dt = Rules.Frame;
            var me = g.P[who];
            var s = new Stick();
            mood -= dt; hands -= dt; think -= dt;
            if (g.Over || me.Act != Act.Free && me.Act != Act.Shove) return s;
            if (g.Open) Run(g, me, g.P[1 - who], ref s, dt); else Shop(g, me, g.P[1 - who], ref s, dt);
            if (s.Move.sqrMagnitude > 0.1f && (me.Pos - was).sqrMagnitude < 1e-5f) { if ((stuck += dt) > 0.5f) { stuck = 0f; wander = 0.45f; aside = new Vector2(Any(-1f, 1f), Any(-1f, 1f)); } } else stuck = 0f;
            was = me.Pos;
            if ((wander -= dt) > 0f) s.Move = aside;
            return s;
        }

        // ---------------------------------------------------------------- in the shop

        void Shop(Game g, Runner me, Runner foe, ref Stick s, float dt)
        {
            if ((dawdle -= dt) > 0f) return;
            if (g.CanShove(me.Who) && mood <= 0f && !me.Held.Shove) { s.Shove = true; s.Move = (foe.Pos - me.Pos).normalized; mood = Any(5f, 9f) * By(2.5f, 1f); return; }
            // In good time to the doors
            var door = new Vector2(me.Who == 0 ? -0.7f : 0.7f, -0.8f);
            if (me.Free < 0 || g.Shopping < (door - me.Pos).magnitude / Rules.InShop * 1.25f + 0.4f + early) { Walk(me, door, ref s); return; }
            if (target < 0 || g.Items[target].By >= 0 || think <= 0f) { think = By(2f, 0.8f); target = Choose(g, me); }
            if (target < 0) { Walk(me, door, ref s); return; }
            if (g.Nearest(me.Who) == target) { s.Do = !me.Held.Do; if (s.Do) dawdle = Any(0f, 0.6f) * By(1.6f, 0.4f); return; }
            Walk(me, Beside(me.Pos, g.Items[target].Pos), ref s);
        }

        int Choose(Game g, Runner me)
        {
            int best = -1; float most = 0f;
            for (int i = 0; i < g.Items.Length; i++)
            {
                var it = g.Items[i];
                if (it.By >= 0) continue;
                float v = worth[(int)it.Kind] * taste[(int)it.Kind];
                foreach (int had in me.Bag) if (had == (int)it.Kind) v *= 0.7f;
                float far = Way(me.Pos, Beside(me.Pos, it.Pos));
                if (far / Rules.InShop + 3f > g.Shopping) continue;
                v /= far + By(4f, 7f);
                if (v > most) { most = v; best = i; }
            }
            return best;
        }

        /// <summary>Where to stand to reach that.</summary>
        static Vector2 Beside(Vector2 from, Vector2 at)
        {
            var best = at; float least = 999f;
            for (int k = 0; k < 4; k++)
            {
                var p = at + (k == 0 ? Vector2.right : k == 1 ? Vector2.left : k == 2 ? Vector2.up : Vector2.down) * 1.15f;
                if ((Place.Clear(p, Rules.Body, 0f, false) - p).sqrMagnitude > 0.01f) continue;
                float far = Way(from, p);
                if (far < least) { least = far; best = p; }
            }
            return best;
        }

        const float Front = -5.4f, Back = -13.6f;

        static bool Blocked(Vector2 a, Vector2 b)
        {
            const float body = Rules.Body + 0.04f;
            foreach (var o in Place.Shop)
            {
                // Between the four sides at the same time?
                float from = 0f, to = 1f; var d = b - a;
                for (int k = 0; k < 2; k++)
                {
                    float p = k == 0 ? a.x : a.y, v = k == 0 ? d.x : d.y, lo = (k == 0 ? o.Min.x : o.Min.y) - body, hi = (k == 0 ? o.Max.x : o.Max.y) + body;
                    if (Mathf.Abs(v) < 1e-5f) { if (p < lo || p > hi) from = 2f; continue; }
                    float x = (lo - p) / v, y = (hi - p) / v;
                    from = Mathf.Max(from, Mathf.Min(x, y)); to = Mathf.Min(to, Mathf.Max(x, y));
                }
                if (from < to) return true;
            }
            return false;
        }

        static float Way(Vector2 a, Vector2 b)
        {
            if (!Blocked(a, b)) return (b - a).magnitude;
            return Mathf.Min(Mathf.Abs(a.y - Front) + Mathf.Abs(b.y - Front), Mathf.Abs(a.y - Back) + Mathf.Abs(b.y - Back)) + Mathf.Abs(a.x - b.x);
        }

        void Walk(Runner me, Vector2 to, ref Stick s)
        {
            var next = to;
            if (Blocked(me.Pos, to))
            {
                float by = Mathf.Abs(me.Pos.y - Front) + Mathf.Abs(to.y - Front) < Mathf.Abs(me.Pos.y - Back) + Mathf.Abs(to.y - Back) ? Front : Back;
                next = new Vector2(to.x, by);
                if (Blocked(me.Pos, next)) next = new Vector2(me.Pos.x, by);
            }
            var off = next - me.Pos;
            s.Move = off.normalized * Mathf.Clamp01(off.magnitude * 4f);
        }

        // ---------------------------------------------------------------- outside

        void Run(Game g, Runner me, Runner foe, ref Stick s, float dt)
        {
            if (g.AtSeat(me.Who))
            {
                s.Move = Vector2.ClampMagnitude((Place.Seat - me.Pos) * 2f, 0.4f);
                if (g.CanShove(me.Who) && !me.Held.Shove) s.Shove = Any(0f, 1f) < By(0.03f, 0.12f);
                Hands(g, me, foe, ref s);
                return;
            }
            // Somebody is about to climb in, or in the way
            if (g.CanShove(me.Who) && !me.Held.Shove && (foe.Seat > 0f && Any(0f, 1f) < By(0.03f, 0.2f) || mood <= 0f)) { s.Shove = true; mood = Any(3f, 7f) * By(2.5f, 1f); }

            if (think <= 0f) { think = By(0.22f, 0.08f); turn = Steer(g, me); }
            float a = turn * Mathf.Deg2Rad;
            s.Move = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * By(0.93f, 1f);
            if (me.High <= 0f && !me.Held.Do && Hop(g, me, s.Move)) s.Do = Any(0f, 1f) < By(0.16f, 0.6f);
            Hands(g, me, foe, ref s);
        }

        /// <summary>The way that gets it furthest and into the least trouble.</summary>
        float Steer(Game g, Runner me)
        {
            float best = 90f, least = 1e9f, fast = Mathf.Max(3f, me.Vel.magnitude), sees = By(0.75f, 1.35f);
            var home = Place.Seat - me.Pos;
            float straight = Mathf.Atan2(home.y, home.x) * Mathf.Rad2Deg;
            for (int k = -8; k <= 8; k++)
            {
                float yaw = (Mathf.Abs(home.x) < 4f && home.y > 8f ? 90f : straight) + k * 11f, a = yaw * Mathf.Deg2Rad;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float cost = Mathf.Abs(k) * 0.05f + Mathf.Abs(Mathf.DeltaAngle(yaw, turn)) * 0.002f + Any(0f, By(0.8f, 0.05f));
                for (float t = 0.12f; t < sees; t += 0.12f)
                {
                    var at = me.Pos + way * (fast * t);
                    float near = 1.4f - t / sees;
                    if ((Place.Clear(at, Rules.Body + 0.1f, me.High, true, g.WreckIn < 0f ? g.Wreck : Vector2.zero) - at).sqrMagnitude > 0.0004f && (at - Place.Seat).magnitude > 1.2f) { cost += 2.5f * near; }
                    foreach (var b in g.Bolts) if (b.T > 0f && (at - b.At).magnitude < Rules.BoltWide + 0.3f && Mathf.Abs(b.T - t) < 0.35f) cost += 2.2f * near;
                    if (g.WreckIn > 0f && (at - g.Wreck).magnitude < Rules.WreckWide + 0.2f && Mathf.Abs(g.WreckIn - t) < 0.5f) cost += 3f * near;
                    for (int n = 0; n < Place.Moving; n++)
                    {
                        var m = Place.Move(g.Seed, n, g.Since + t);
                        if (m.On && Mathf.Abs(at.x - m.At.x) < m.Half.x + 0.55f && Mathf.Abs(at.y - m.At.y) < m.Half.y + 0.6f) cost += (m.High < 1f ? 0.5f : 3f) * near;
                    }
                    foreach (var h in Place.Hurdles) if (Mathf.Abs(at.x - h.At.x) < h.Half.x + 0.3f && Mathf.Abs(at.y - h.At.y) < h.Half.y + 0.3f) cost += 0.25f * near;
                    foreach (var m in g.Milk) if (m.z > 0f && (at - new Vector2(m.x, m.y)).magnitude < Rules.Milk + 0.2f) cost += 1.2f * near;
                }
                // How far it still is from there
                cost += ((me.Pos + way * (fast * sees) - Place.Seat).magnitude - home.magnitude) * 0.35f;
                if (cost < least) { least = cost; best = yaw; }
            }
            return best;
        }

        /// <summary>There is something to jump over right in front of it.</summary>
        static bool Hop(Game g, Runner me, Vector2 way)
        {
            var at = me.Pos + way.normalized * (me.Vel.magnitude * 0.16f);
            foreach (var h in Place.Hurdles) if (Mathf.Abs(at.x - h.At.x) < h.Half.x + 0.3f && Mathf.Abs(at.y - h.At.y) < h.Half.y + 0.35f) return true;
            foreach (var m in g.Milk) if (m.z > 0f && (at - new Vector2(m.x, m.y)).magnitude < Rules.Milk + 0.1f) return true;
            for (int n = 7; n < Place.Moving; n++) { var m = Place.Move(g.Seed, n, g.Since + 0.25f); if (Mathf.Abs(at.x - m.At.x) < m.Half.x + 0.5f && Mathf.Abs(at.y - m.At.y) < m.Half.y + 0.7f) return true; }
            return false;
        }

        void Hands(Game g, Runner me, Runner foe, ref Stick s)
        {
            if (hands > 0f) return;
            float gap = foe.Pos.y - me.Pos.y, far = (foe.Pos - me.Pos).magnitude, left = g.Away(me.Who), his = g.Away(foe.Who);
            bool open = foe.Shield <= 0f && foe.Safe <= 0.2f && foe.Act != Act.In;
            bool danger = me.Aerial > 0f && me.Aerial < 1.2f || me.Geese > 0f;
            foreach (var x in g.Shots) if (x.Kind >= 0 && x.By != me.Who) danger = true;
            foreach (var b in g.Bolts) if (b.T > 0f && b.T < 0.4f && (b.At - me.Pos).magnitude < 1.6f) danger = true;
            for (int k = 0; k < Rules.Slots; k++)
            {
                if (me.Bag[k] < 0 || me.Held.Slot(k)) continue;
                bool now = false;
                switch ((Good)me.Bag[k])
                {
                    case Good.Melon: now = open && far < 11f && (gap > -2f || left < 25f) && foe.High < 0.5f; break;
                    case Good.Milk: now = gap < -1.2f && gap > -8f && Mathf.Abs(foe.Pos.x - me.Pos.x) < 2.5f || left < 12f && gap < 0f; break;
                    case Good.Drink: now = me.Fast <= 0f && me.Vel.magnitude > 4f && left > 8f && g.Since > 1f; break;
                    case Good.Umbrella: now = me.Shield <= 0f && danger || left < 9f; break;
                    case Good.Bread: now = open && foe.Geese <= 0f && (gap > 1f || his < 28f) && g.Since > 2f; break;
                    case Good.Balloons: now = me.Float <= 0f && me.Vel.magnitude > 3f && (me.Pos.y > Place.RoadFrom - 5f && me.Pos.y < Place.RoadFrom || g.WreckIn > 0f || me.Pos.y > 50f && me.Pos.y < 58f); break;
                    case Good.Key: now = his < 7f && his < left + 3f || foe.Seat > 0f; break;
                    case Good.Aerial: now = open && foe.Aerial <= 0f && far > 2.5f && (gap > 0f || his < 35f) && g.Since > 2f; break;
                }
                if (!now) continue;
                // It takes a moment, and one thing after the other
                hands = Any(0.3f, 1f) * By(1.8f, 0.5f);
                if (Any(0f, 1f) < By(0.45f, 0.95f)) s.Push(k);
                return;
            }
            hands = By(0.3f, 0.06f);
        }
    }
}
