using UnityEngine;

namespace Lunar.Sim
{
    /// <summary>
    /// Races to the moon with the same buttons as everybody else, and sees what everybody sees. The better it is, the later and the more
    /// exactly it burns, the better it judges what is worth digging up and how much of it the tank will lift, when more fuel pays off, and the less it dawdles.
    /// </summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        readonly float[] taste = new float[Luna.Samples];
        readonly float greed, late, bold;
        int target = -1;
        float think, dawdle, stuck, wander, off, mood, wait, hope;
        Vector2 was, aside, drift;
        Stage last = Stage.Land;
        bool pressed;

        public Brain(float skill, int seed)
        {
            this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
            for (int i = 0; i < taste.Length; i++) taste[i] = 1f + Any(-1f, 1f) * By(0.5f, 0.1f);
            greed = Any(By(0.45f, 0.9f), By(0.8f, 1f));
            late = Any(0.9f, 1.1f);
            bold = Any(0f, 1f);
            mood = Any(20f, 45f);
        }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        bool Chance(float c) => dice.NextDouble() < c;
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Game g, int who)
        {
            const float dt = Rules.Frame;
            var me = g.P[who];
            var s = new Stick();
            think -= dt; mood -= dt;
            if (me.Stage != last)
            {
                // It takes a moment to see what's next
                if (me.Stage == Stage.Foot && last == Stage.Out) dawdle = Any(0.3f, 1f) * By(3f, 0.5f);
                else if (me.Stage == Stage.Foot) dawdle = Any(0f, 1f) * By(1.6f, 0.15f);
                // With an empty bag there may be time for more
                if (last == Stage.Stow) think = 0f;
                last = me.Stage;
            }
            if (g.Over) return s;
            switch (me.Stage)
            {
                case Stage.Land: Down(g, me, ref s, dt); break;
                case Stage.Lift: Up(g, me, ref s, dt); break;
                case Stage.Foot: if ((dawdle -= dt) <= 0f) Out(g, me, ref s, dt); break;
                case Stage.Dig: case Stage.Plant: case Stage.In: case Stage.Stow: s.Use = true; break;
            }
            pressed = s.Use;
            return s;
        }

        // ---------------------------------------------------------------- flying

        /// <summary>Leans so that it gets from here to there, and stops there.</summary>
        void Steer(Racer me, Vector2 to, float most, float eager, ref Stick s, float dt)
        {
            if ((wait -= dt) <= 0f) { wait = Any(0.4f, 1.1f); drift = new Vector2(Any(-1f, 1f), Any(-1f, 1f)) * By(0.35f, 0.04f); }
            var gap = to - me.Flat;
            var want = Vector2.ClampMagnitude(gap * eager, most) + drift;
            var push = (want - new Vector2(me.Vel.x, me.Vel.z)) * 0.9f;
            s.Move = push.sqrMagnitude < 0.004f ? Vector2.zero : Vector2.ClampMagnitude(push, 1f);
        }

        void Down(Game g, Racer me, ref Stick s, float dt)
        {
            float high = g.High(me.Who), fall = -me.Vel.y;
            if (off == 0f) off = Any(0.2f, 1f) * By(3.6f, 0.5f);
            var to = Luna.Pads[me.Who] + new Vector2(Mathf.Cos(bold * 6.28f), Mathf.Sin(bold * 6.28f)) * off;
            float far = (to - me.Flat).magnitude;
            Steer(me, to, By(3f, 4.5f), 0.32f, ref s, dt);
            if (high < 3f) s.Move *= 0.35f; // straight up for the last bit
            // As fast as it can still be stopped: a good one leaves it till later
            float brake = (Rules.Push - Rules.Gravity) * By(0.32f, 0.62f), down = Mathf.Sqrt(2f * brake * Mathf.Max(0f, high - 1.5f * late)) + By(1.15f, 0.65f);
            down = Mathf.Min(down, By(5f, 9f));
            if (far > 4f && high < 12f) down = Mathf.Min(down, 1.2f);
            Hold(fall, down, Rules.Gentle, ref s);
        }

        void Hold(float fall, float down, float gentle, ref Stick s)
        {
            if (fall > down + 0.35f) { s.Burn = true; return; }
            if (fall > down - 0.1f && gentle > 0f) s.Gentle = true;
        }

        void Up(Game g, Racer me, ref Stick s, float dt)
        {
            var hoop = g.Hoops[me.Who];
            float gap = hoop.y - me.Pos.y - 1f, up = me.Vel.y;
            float far = (new Vector2(hoop.x, hoop.z) - me.Flat).magnitude;
            Steer(me, new Vector2(hoop.x, hoop.z), By(3.5f, 5f), 0.5f, ref s, dt);
            // As far as it goes by itself from here
            float coast = up > 0f ? up * up / (2f * Rules.Gravity) : -1f;
            if (coast < gap + By(4f, 1.5f)) s.Burn = up < By(9f, 12f) || gap > 25f;
            if (far > 3.4f && gap < 9f) { s.Burn = up < 0.6f; s.Gentle = !s.Burn && up < 1.4f; }
            if (me.Fuel < 6f && coast < gap && g.Last(me.Who) >= 0 && skill > 0.4f) s.Drop = !me.Held.Drop;
        }

        // ---------------------------------------------------------------- on foot

        void Out(Game g, Racer me, ref Stick s, float dt)
        {
            int who = me.Who, kilos = g.Kilos(who);
            var foe = g.P[1 - who];
            // What still fits into the bag, and what the tank still lifts
            int bag = Rules.Bag - kilos, room = Mathf.Min(bag, Mathf.RoundToInt(Game.Lifts(g.Tank(who) + Rules.Can * g.Cans(who)) * greed + By(1.5f, 0f)) - g.Cargo(who));
            float home = Mathf.Max(0f, (me.Site - me.Flat).magnitude - Rules.Ladder) / Walks(kilos), way = By(26f, 19f);

            // Somebody with something in their bag, right there
            var gap = foe.Flat - me.Flat;
            if (mood <= 0f && foe.Stage != Stage.Down && foe.Walks && foe.Safe <= 0f && g.Many(who ^ 1) > 0 && gap.magnitude < By(4f, 8f) && g.Left > home + way + 6f)
            {
                if ((hope += dt) > 4f) { hope = 0f; mood = Any(12f, 24f); }
                if (me.Air && gap.magnitude < 1.6f) mood = Any(12f, 26f);
                s.Move = (gap + new Vector2(foe.Vel.x, foe.Vel.z) * 0.5f).normalized;
                s.Burn = !me.Air && gap.magnitude < 6.5f && !me.Held.Burn;
                return;
            }

            if (think <= 0f || target >= 0 && g.Samples[target].By >= 0) { think = By(1.6f, 0.5f); target = Choose(g, who, room, bag, home + way); }
            bool flag = g.Flagged < 0 && g.Left > home + way + 10f && (me.Flat - Luna.Hill).magnitude < (target < 0 ? 40f : By(6f, 12f));
            if (flag && g.AtHill(who)) { if (!me.Air && g.Nearest(who) < 0) s.Use = !pressed; else s.Move = (Luna.Hill - me.Flat).normalized * 0.5f; return; }
            if (flag) { Walk(me, g, Luna.Hill, ref s, dt); return; }
            if (target >= 0)
            {
                if (g.Nearest(who) == target && (g.Samples[target].Pos - me.Flat).sqrMagnitude < 1.3f * 1.3f) { if (!me.Air) s.Use = !pressed; return; }
                Walk(me, g, g.Samples[target].Pos, ref s, dt);
                return;
            }
            // Enough, or the bag is full. Once that's empty it may go on
            if (g.AtLadder(who) && g.Nearest(who) < 0 && !me.Air) { s.Use = !pressed; return; }
            Walk(me, g, me.Site, ref s, dt);
        }

        static float Walks(int kilos) => 4.6f * (1f - Rules.Heavy * kilos / Rules.Bag);

        /// <summary>What brings the most points for its weight and the time it takes, and still leaves time to get home.</summary>
        int Choose(Game g, int who, int room, int bag, float back)
        {
            var me = g.P[who];
            int best = -1;
            float most = By(0.6f, 0.9f), pace = Walks(g.Kilos(who));
            for (int i = 0; i < g.Samples.Length; i++)
            {
                if (g.Samples[i].By >= 0) continue;
                var what = Luna.Stuffs[(int)g.Samples[i].Kind];
                bool fuel = g.Samples[i].Kind == Kind.Fuel;
                if (what.Kilos > (fuel ? bag : room)) continue;
                // Fuel is only good for what it lets them lift, and fetching that takes a while
                if (fuel && g.Left < back + 40f) continue;
                float there = (g.Samples[i].Pos - me.Flat).magnitude / pace + Rules.Dig + Rules.DigKilo * what.Kilos + 0.4f;
                float then = there + (g.Samples[i].Pos - me.Site).magnitude / pace;
                if (then + back > g.Left) continue;
                // A detour that costs more time than it is worth, with somebody else on their way home
                float worth = (fuel ? By(25f, 60f) : what.Points) * taste[i] / (there + (fuel ? 0f : 0.55f * what.Kilos) + 1.2f) * (i == target ? 1.2f : 1f);
                if (worth > most) { most = worth; best = i; }
            }
            return best;
        }

        void Walk(Racer me, Game g, Vector2 to, ref Stick s, float dt)
        {
            var gap = to - me.Flat;
            var way = gap.normalized;
            // Round the landers
            foreach (var p in g.P)
            {
                if (!p.Landed || (p.Site - to).sqrMagnitude < 0.01f) continue;
                var c = p.Site - me.Flat;
                float along = Vector2.Dot(c, way), wide = Rules.Wide + 0.5f, side = way.x * c.y - way.y * c.x;
                if (along < 0f || along > Mathf.Min(gap.magnitude, wide + 4f) || Mathf.Abs(side) > wide) continue;
                way = (way * 0.5f + new Vector2(-way.y, way.x) * (side > 0f ? -1f : 1f)).normalized;
                break;
            }
            float far = gap.magnitude;
            s.Move = way * (me.Air ? 1f : Mathf.Clamp01(far * 1.2f + 0.2f));
            // Hopping is faster, as long as they don't hop past it
            float leap = Rules.Hop * 2f * Rules.HopUp / Rules.HopGravity;
            if (!me.Air && far > leap * By(1.4f, 0.98f) && !me.Held.Burn && (skill > 0.35f || Chance(0.02f))) s.Burn = true;
            if (me.Air && far < 1.5f) s.Move = -new Vector2(me.Vel.x, me.Vel.z).normalized;
            if ((me.Flat - was).sqrMagnitude < 1e-5f) { if ((stuck += dt) > 0.5f) { stuck = 0f; wander = 0.5f; aside = new Vector2(Any(-1f, 1f), Any(-1f, 1f)); } } else stuck = 0f;
            was = me.Flat;
            if ((wander -= dt) > 0f) s.Move = aside;
        }
    }
}
