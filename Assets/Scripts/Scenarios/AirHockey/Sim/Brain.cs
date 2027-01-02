using UnityEngine;

namespace Hockey.Sim
{
    /// <summary>
    /// A bot. It sees the table a moment late, moves its hand no faster than a person would, stands in front of its goal while the puck
    /// is away, and goes round behind a puck it can reach to hit it at the goal, straight or off a rail. Call Think once every step.
    /// </summary>
    public sealed class Brain
    {
        const int Memory = 64;
        struct Seen { public Vector2 At, Vel; public bool On; }

        readonly int me;
        readonly float skill;
        readonly System.Random random;
        readonly Seen[] seen = new Seen[Memory * Rink.Pucks];
        int ticks;
        Vector2 hand, speed;
        // The shot being tried: which way off the line it goes, and when to think again.
        float bank, error, plan, itch, wobble;
        bool swinging;

        public Brain(int player, float skill, int seed)
        {
            me = player; this.skill = Mathf.Clamp01(skill); random = new System.Random(seed);
            hand = Mine(Rink.Home(player));
        }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Chance(float from, float to) => from + (to - from) * (float)random.NextDouble();
        /// <summary>Its own end is always at y below 0 to a bot. The same call turns a spot back.</summary>
        Vector2 Mine(Vector2 v) => me == 0 ? v : -v;

        public Pad Think(Rink rink)
        {
            const float dt = Rules.Dt;
            for (int i = 0; i < Rink.Pucks; i++)
            {
                var p = rink.Puck[i];
                seen[ticks % Memory * Rink.Pucks + i] = new Seen { On = p.On && p.Held <= 0f, At = Mine(p.At), Vel = Mine(p.Vel) };
            }
            float late = By(0.21f, 0.075f) * (rink.Ghost > 0f ? 1.8f : 1f);
            int back = Mathf.Min(Mathf.Min(ticks, Memory - 1), Mathf.RoundToInt(late * Rules.StepsPerSecond));
            int row = (ticks - back) % Memory * Rink.Pucks;
            ticks++;
            var mallet = rink.Mallet[me];
            var at = Mine(mallet.At);
            var goal = new Vector2(Mine(new Vector2(rink.Mid[me], 0f)).x, -Rules.HalfLength);

            // The puck that matters most: the one that will be at its goal first, or else the nearest.
            int pick = -1; float worst = float.MaxValue;
            for (int i = 0; i < Rink.Pucks; i++)
            {
                var s = seen[row + i];
                if (!s.On || !rink.Puck[i].On) continue;
                float danger = s.Vel.y < -0.3f ? (s.At.y - goal.y) / -s.Vel.y : 3f + s.At.y - goal.y;
                if (danger < worst) { worst = danger; pick = i; }
            }

            wobble += dt;
            var home = new Vector2(goal.x + Mathf.Sin(wobble * 1.3f) * 0.05f, By(0.22f, 0.14f) - Rules.HalfLength); // close enough that no puck gets in behind
            var want = home;
            float fast = By(1.5f, 3.4f);
            swinging = false;
            if (pick >= 0 && rink.Phase == Phase.Play)
            {
                var puck = seen[row + pick];
                // Where it must be by now.
                puck.At += puck.Vel * (back * dt * By(0.5f, 0.95f));
                puck.At.x = Fold(puck.At.x);
                bool coming = puck.Vel.y < -0.5f, here = puck.At.y < 0.03f;
                bool behind = puck.At.y < at.y - 0.03f && puck.Vel.magnitude > By(1f, 1.6f);
                if (here && !behind && puck.At.y > goal.y && (puck.Vel.magnitude < By(1.6f, 3.2f) || (!coming && puck.Vel.y < By(0.5f, 1.4f)))) Attack(rink, puck, at, goal, ref want, ref fast);
                else if (behind)
                {
                    // Past it already: it's in, or it comes back off the end. Out of its way, or it would come back off the mallet too.
                    float side = Mathf.Abs(puck.At.x) > Rules.HalfWidth - 0.35f ? -Mathf.Sign(puck.At.x) : at.x < puck.At.x ? -1f : 1f;
                    want = new Vector2(puck.At.x + side * 0.34f, Mathf.Max(at.y, 0.35f - Rules.HalfLength));
                    fast = By(2.1f, 5.2f);
                }
                else if (coming)
                {
                    // In its way, between it and the goal.
                    float line = Mathf.Min(home.y, puck.At.y - 0.12f), t = Mathf.Max(0f, (puck.At.y - line) / -puck.Vel.y);
                    float x = Fold(puck.At.x + puck.Vel.x * t), reach = rink.Gap + 0.05f;
                    want = new Vector2(Mathf.Clamp(Mathf.Lerp(x, goal.x, 0.12f) + error * 0.12f, goal.x - reach, goal.x + reach), line);
                    fast = By(2.1f, 5.2f);
                }
                else want.x = goal.x + Mathf.Clamp(puck.At.x - goal.x, 0.05f - Rules.HalfWidth, Rules.HalfWidth - 0.05f) * 0.45f;
                if (!swinging && puck.Vel.y > -1f) want = Round(at, want, puck.At, mallet.Radius + Rules.PuckRadius + 0.02f);
                plan -= dt;
                if (!swinging && plan <= 0f) { plan = Chance(0.8f, 1.6f); bank = Aim(); error = Chance(-1f, 1f) * By(1f, 0.25f); }
            }

            // The hand: no faster than its limit, and it takes time to turn round.
            var pull = Vector2.ClampMagnitude((want - hand) * 18f, fast);
            speed = Vector2.MoveTowards(speed, pull, By(16f, 60f) * dt);
            hand += speed * dt;
            hand.x = Mathf.Clamp(hand.x, -Rules.HalfWidth, Rules.HalfWidth); hand.y = Mathf.Clamp(hand.y, -Rules.HalfLength, 0f);
            if (mallet.Frozen > 0f || mallet.Stun > 0f || (hand - at).sqrMagnitude > 0.09f) { hand = at; speed = Vector2.zero; }
            return new Pad { Aim = Mine(hand), Direct = true, Use = Press(rink, mallet, pick >= 0 ? seen[row + pick] : default) };
        }

        /// <summary>0 = straight at the goal, -1 or 1 = off that rail.</summary>
        float Aim() => random.NextDouble() < By(0.15f, 0.42f) ? (random.Next(2) == 0 ? -1f : 1f) : 0f;

        static float Fold(float x)
        {
            const float wide = Rules.HalfWidth - Rules.PuckRadius;
            float t = Mathf.PingPong(x + wide, wide * 2f);
            return t - wide;
        }

        void Attack(Rink rink, Seen puck, Vector2 at, Vector2 goal, ref Vector2 want, ref float fast)
        {
            var rival = Mine(rink.Mallet[1 - me].At);
            float mouth = Mine(new Vector2(rink.Mid[1 - me], 0f)).x;
            // The open side of the goal, by hand or off a rail.
            var target = new Vector2(mouth + (rival.x > mouth ? -1f : 1f) * rink.Gap * By(0.2f, 0.55f), Rules.HalfLength);
            const float wide = Rules.HalfWidth - Rules.PuckRadius;
            if (bank != 0f) target.x = 2f * wide * bank - target.x;
            float reach = rink.Mallet[me].Radius + Rules.PuckRadius;
            float walk = Mathf.Min(0.35f, (puck.At - at).magnitude / By(2.5f, 5f));
            var next = puck.At + puck.Vel * walk * 0.8f;
            next.x = Fold(next.x);
            var way = (target - next).normalized;
            float off = error * By(0.30f, 0.16f);
            way = new Vector2(way.x * Mathf.Cos(off) - way.y * Mathf.Sin(off), way.x * Mathf.Sin(off) + way.y * Mathf.Cos(off));
            var gap = at - next;
            float behind = -Vector2.Dot(gap, way), aside = way.x * gap.y - way.y * gap.x;
            var wind = next - way * (reach + By(0.10f, 0.13f));
            if (next.y < goal.y + 0.24f && Mathf.Abs(next.x) > rink.Gap) wind = next + new Vector2(next.x > 0f ? 0.05f : -0.05f, -reach); // out of a corner
            if (behind > reach * 0.72f && Mathf.Abs(aside) < 0.045f + 0.02f * (1f - skill))
            {
                swinging = true;
                want = next + way * 0.25f;
                fast = By(2.6f, 5.6f);
            }
            else if (behind < 0.02f && gap.magnitude < reach + 0.16f)
            {
                // In front of it: round the side that is nearer, never through it.
                float side = Mathf.Abs(aside) > 0.01f ? Mathf.Sign(aside) : 1f;
                if (Mathf.Abs(next.x) > Rules.HalfWidth - 0.23f) side = next.x * -way.y > 0f ? 1f : -1f;
                want = next + new Vector2(-way.y, way.x) * side * (reach + 0.07f) - way * 0.12f;
                fast = By(2.2f, 4.6f);
            }
            else { want = wind; fast = By(2.2f, 4.8f); }
        }

        /// <summary>On the way back to its goal: past the puck, not through it, or it would knock the puck in itself.</summary>
        static Vector2 Round(Vector2 at, Vector2 want, Vector2 puck, float reach)
        {
            var path = want - at;
            float far = path.magnitude;
            if (path.y >= 0f || puck.y > at.y || far < 0.01f) return want;
            path /= far;
            var to = puck - at;
            float along = Vector2.Dot(to, path), off = to.x * path.y - to.y * path.x;
            if (along < 0f || along > far + reach || Mathf.Abs(off) > reach) return want;
            float side = Mathf.Abs(puck.x) > Rules.HalfWidth - 0.29f ? -Mathf.Sign(puck.x) : at.x < puck.x ? -1f : 1f;
            return new Vector2(puck.x + side * (reach + 0.05f), puck.y + (Mathf.Abs(at.x - puck.x) < reach ? 0.04f : -0.05f));
        }

        /// <summary>Whether to have the button down.</summary>
        bool Press(Rink rink, Mallet mallet, Seen puck)
        {
            if (mallet.Hold == Power.None || rink.Phase != Phase.Play) { itch = Chance(By(1.6f, 0.3f), By(3.2f, 0.7f)); return false; }
            itch -= Rules.Dt;
            if (itch > 0f) return false;
            bool mineToHit = puck.On && puck.At.y < 0f;
            bool now = mallet.Hold switch
            {
                Power.Fire => mineToHit && puck.Vel.magnitude < 2.5f,
                Power.Ghost => !mineToHit && puck.Vel.y > 0f,
                Power.Shield => puck.Vel.y < -1.5f || rink.Clock < 20f,
                Power.Freeze => mineToHit && swinging,
                Power.Split => puck.Vel.y > 0.5f,
                _ => true,
            };
            return now || itch < -By(9f, 6f);
        }
    }
}
