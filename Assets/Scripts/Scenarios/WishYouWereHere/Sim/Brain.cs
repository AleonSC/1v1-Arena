using UnityEngine;

namespace Beach.Sim
{
    /// <summary>
    /// Takes water with the same buttons as everybody else, and sees what everybody sees: also which way the pelican looks, but not where it
    /// will look next. The better it is, the better it judges what is worth carrying, the sooner it stops when it is looked at, and the more
    /// often it goes for the other one.
    /// </summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        readonly float[] taste = new float[Shore.Vessels.Length];
        int target = -1;
        float think, dawdle, late, slow = 0.3f, stuck, wander, mood, hunt, spot, enough = 1f, spite, prank;
        Vector2 was, aside;
        bool scared, pressed;

        public Brain(float skill, int seed)
        {
            this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
            for (int i = 0; i < taste.Length; i++) taste[i] = 1f + Any(-1f, 1f) * By(0.5f, 0.08f);
            mood = Any(4f, 9f);
            dawdle = Any(0.2f, 0.5f) * By(2.5f, 1f);
            spite = Any(8f, 20f);
        }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        bool Chance(float c) => dice.NextDouble() < c;
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Game g, int who)
        {
            const float dt = Rules.Frame;
            var me = g.P[who]; var foe = g.P[1 - who];
            var s = new Stick();
            think -= dt; mood -= dt; spite -= dt; prank -= dt;
            if (g.Over || me.Act != Act.Free) { pressed = false; return s; }

            // The other one, with something to lose
            var off = foe.Pos - me.Pos;
            float far = off.magnitude;
            if (g.CanHit(who) && foe.Act == Act.Free && foe.Safe <= 0f && foe.Holds >= 0 && g.Items[foe.Holds].Water > By(5f, 3f) && mood <= 0f)
            {
                if (far < Rules.SwingReach * 0.85f)
                {
                    s.Move = off.normalized;
                    if (Vector2.Dot(off.normalized, me.Ahead) > 0.5f && !me.Held.Hit) { s.Hit = true; mood = Any(1f, 2f) * By(8f, 3f); hunt = 0f; }
                    return s;
                }
                // Worth a detour
                float lose = g.Items[foe.Holds].Water;
                if (g.Fullness(who) < 0.3f && far < (Shore.Wet(foe.Pos) || foe.Pours || lose < 8f ? By(2f, 3f) : By(5f, 9f)))
                {
                    // But not for ever
                    if ((hunt += dt) > 3.2f) { hunt = 0f; mood = Any(1f, 2f) * By(9f, 6f); }
                    Walk(me, foe.Pos + foe.Vel * 0.3f, ref s, dt);
                    s.Run = true;
                    return s;
                }
            }
            if ((dawdle -= dt) > 0f) return s;

            // A hole in what the other one has there, or in something large that it doesn't want itself
            int hole = spite <= 0f ? g.Target(who) : -1;
            if (hole >= 0 && hole != target && Shore.Vessels[hole].Litres >= (hole == foe.Holds ? 10f : By(8f, 20f)) && !me.Held.Poke) { s.Poke = true; spite = Any(12f, 25f) * By(1.6f, 0.8f); return s; }
            // The pelican sleeps, and the other one helps itself
            if (prank <= 0f && g.Dozes && Shore.Wet(foe.Pos) && !g.CanFill(who) && !g.CanPour(who) && (me.Pos - Shore.Tower).magnitude < By(2.4f, 3.6f))
            {
                if (g.CanWake(who)) { prank = Any(10f, 20f) * By(2f, 1f); return Press(me, s); }
                Walk(me, Shore.Tower + new Vector2((me.Pos.x < 0f ? -1f : 1f) * 0.5f, -1.2f), ref s, dt);
                s.Run = true;
                return s;
            }

            float water = me.Holds < 0 ? 0f : g.Items[me.Holds].Water;
            bool watched = Mathf.Abs(me.Pos.x - g.Gaze) < Rules.GazeHalf + By(-0.1f, 0.35f) && !g.Dozes;

            // Pour
            if (g.CanPour(who)) { late = 0f; return Press(me, s); }
            // Bring it home
            if (water > 0f && (scared || g.Fullness(who) >= enough || !Shore.Wet(me.Pos) && g.Fullness(who) > 0.3f || g.Left < 7f))
            {
                Walk(me, Shore.Tanks[who], ref s, dt);
                // Whoever runs spills. It is worth it with a hole in it, with somebody behind you, with a lid on it, or with no time left
                s.Run = me.Holds >= 0 && (Shore.Vessels[me.Holds].Slosh < 0.5f || g.Items[me.Holds].Holed) || g.Left < 9f || far < 2f && foe.Safe <= 0f || skill < 0.4f && mood > 3f;
                if (!Shore.Wet(me.Pos)) scared = false;
                return s;
            }
            if (think <= 0f) { think = By(1.5f, 0.6f); int had = target; Choose(g, who); if (target != had) dawdle = Any(0f, 0.5f) * By(1.2f, 0f); }
            // Something better to carry it in
            if (target >= 0 && target != me.Holds && g.Items[target].By < 0)
            {
                Walk(me, g.Items[target].Pos, ref s, dt);
                s.Run = true;
                if (g.Nearest(who) == target && !(me.Holds >= 0 && Shore.Wet(me.Pos))) { s.Move *= 0.4f; return Press(me, s); }
                return s;
            }
            if (me.Holds < 0) return s;

            // To the water, a little away from where it is looking
            if (!Shore.Deep(me.Pos) || spot == 0f)
            {
                if (spot == 0f) { spot = Stretch(g, me, who); enough = Any(0.8f, 1f) * By(0.85f, 1f); }
                Walk(me, new Vector2(spot, Shore.Edge(spot) + Rules.Deep + 0.3f), ref s, dt);
                s.Run = true;
                return s;
            }
            if (watched)
            {
                // It takes a moment to see that somebody looks
                if ((late += dt) > slow)
                {
                    if (g.Fullness(who) > 0.6f) scared = true;
                    else s.Move = new Vector2(Mathf.Sign(me.Pos.x - g.Gaze), 0f);
                    return s;
                }
            }
            else { late = 0f; slow = Any(0.3f, 1f) * By(1f, 0.65f); }
            s.Use = true; // held
            return s;
        }

        /// <summary>One press after the other.</summary>
        Stick Press(Swimmer me, Stick s) { s.Use = me.Pours || !me.Held.Use; return s; }

        /// <summary>Where along the shore to fill it.</summary>
        float Stretch(Game g, Swimmer me, int who)
        {
            float home = Mathf.Sign(Shore.Tanks[who].x), best = home * 3f, least = 99f, look = g.Gaze;
            for (float x = 1.4f; x < 7.2f; x += 0.4f)
                foreach (float side in new[] { home, -home })
                {
                    float cost = Mathf.Abs(x * side - me.Pos.x) + 0.7f * Mathf.Abs(x * side - Shore.Tanks[who].x) + (Mathf.Abs(x * side - look) < Rules.GazeHalf + 0.6f && !g.Dozes ? By(1f, 5f) : 0f) + Any(0f, By(3f, 0.6f));
                    if (cost < least) { least = cost; best = x * side; }
                }
            return best;
        }

        /// <summary>What brings the most litres a second, from where it lies now.</summary>
        void Choose(Game g, int who)
        {
            var me = g.P[who];
            spot = 0f;
            float most = 0f; int had = target;
            target = me.Holds;
            for (int i = 0; i < g.Items.Length; i++)
            {
                if (g.Items[i].By == 1 - who) continue;
                var v = Shore.Vessels[i];
                bool mine = i == me.Holds;
                var from = mine ? me.Pos : g.Items[i].Pos;
                const float road = 5f;
                float there = mine ? 0f : (from - me.Pos).magnitude / Rules.Run;
                float trip = road / (Rules.Run * v.Pace) + v.Litres / v.Fill + road / (Rules.Walk * v.Pace * (1f - Rules.Heavy)) + v.Litres / Rules.Pour + 1f;
                float keeps = g.Items[i].Holed ? Mathf.Exp(-Rules.Leak * road / (Rules.Run * v.Pace * (1f - Rules.Heavy))) * 0.9f : 1f;
                float trips = Mathf.Max(0f, g.Left - there) / trip;
                float worth = v.Litres * keeps * (trips < 3f ? Mathf.Floor(trips + 0.15f) : trips) * taste[i] * (mine ? 1.25f : i == had ? 1.1f : 1f) + (mine ? 0f : g.Items[i].Water * 0.8f);
                if (v.Big) worth *= By(0.8f, 0.78f); // slow, and an easy mark
                if (worth > most) { most = worth; target = i; }
            }
        }

        void Walk(Swimmer me, Vector2 to, ref Stick s, float dt)
        {
            var off = to - me.Pos;
            var way = off.normalized;
            // Round whatever stands in the way
            foreach (var b in Shore.Blocks)
            {
                var c = new Vector2(b.x, b.y) - me.Pos;
                float along = Vector2.Dot(c, way), wide = b.z + Rules.Body + 0.12f, side = way.x * c.y - way.y * c.x;
                if (along < 0f || along > Mathf.Min(off.magnitude, wide + 1.1f) || Mathf.Abs(side) > wide) continue;
                if ((new Vector2(b.x, b.y) - to).sqrMagnitude < 0.01f) continue; // that's where it is going
                var past = new Vector2(-way.y, way.x) * (side > 0f ? -1f : 1f);
                way = (way * 0.35f + past).normalized;
                break;
            }
            s.Move = way * Mathf.Clamp01(off.magnitude * 2.5f + 0.2f);
            if ((me.Pos - was).sqrMagnitude < 1e-5f) { if ((stuck += dt) > 0.4f) { stuck = 0f; wander = 0.4f; aside = new Vector2(Any(-1f, 1f), Any(-1f, 1f)); } } else stuck = 0f;
            was = me.Pos;
            if ((wander -= dt) > 0f) s.Move = aside;
        }
    }
}
