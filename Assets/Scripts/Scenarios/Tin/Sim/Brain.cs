using UnityEngine;

namespace Tin.Sim
{
    /// <summary>The bot. It pushes a stick like everybody else, so a tilted picture throws it off as well, the more the worse it is.</summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        float think, hold, held, trick, off, tilted;
        bool aims;
        Vector2 move;

        /// <summary>skill: 0 to 1.</summary>
        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); trick = 4f; }

        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();

        public Stick Think(Game g, int who)
        {
            const float dt = Rules.Frame;
            Kid me = g.P[who], you = g.P[1 - who];
            var s = new Stick();
            if (!me.Up || g.Over) { held = -1f; aims = false; return s; }

            Vector2 can = new Vector2(g.Can.x, g.Can.z), run = new Vector2(g.Vel.x, g.Vel.z);
            think -= dt;
            tilted = g.Tilt != 0f ? tilted + dt : 0f;
            if (think <= 0f)
            {
                think = Mathf.Lerp(0.30f, 0.07f, skill) * Any(0.8f, 1.2f);
                // To where it will be by the time they get there
                float ahead = Mathf.Min(1.2f, (can - me.Pos).magnitude / Rules.Run) * Mathf.Lerp(0.3f, 0.85f, skill);
                var to = can + run * ahead * 0.7f;
                to = new Vector2(Mathf.Clamp(to.x, -Street.Kerb, Street.Kerb), Mathf.Clamp(to.y, -Street.End, Street.End));
                var way = to - me.Pos;
                // Round whatever stands in between
                foreach (var t in Street.Things)
                {
                    var d = t.At - me.Pos;
                    float size = Mathf.Max(t.Half.x, t.Half.y) + 0.5f;
                    if (d.magnitude > size + 1.2f || Vector2.Dot(d, way) <= 0f || way.magnitude < d.magnitude * 0.8f) continue;
                    var past = new Vector2(-d.y, d.x).normalized;
                    way += (Vector2.Dot(past, way) >= 0f ? past : -past) * 2f;
                }
                off = Any(-1f, 1f) * Mathf.Lerp(26f, 5f, skill);
                float a = off * Mathf.Deg2Rad;
                way = new Vector2(way.x * Mathf.Cos(a) - way.y * Mathf.Sin(a), way.x * Mathf.Sin(a) + way.y * Mathf.Cos(a));
                move = way.magnitude < 0.25f ? Vector2.zero : Vector2.ClampMagnitude(way * 1.6f, 1f);
            }
            s.Move = g.Push(move * Mathf.Lerp(0.80f, 1f, skill));
            // Until it has understood that the picture is crooked, it pushes as if it weren't
            if (g.Tilt != 0f && tilted < Mathf.Lerp(1.8f, 0.5f, skill)) { float r = g.Roll * Mathf.Deg2Rad; s.Move = new Vector2(s.Move.x * Mathf.Cos(r) - s.Move.y * Mathf.Sin(r), s.Move.x * Mathf.Sin(r) + s.Move.y * Mathf.Cos(r)); }

            // Kick: short, or long with the rival in the way
            hold -= dt;
            if (!aims && me.Rest <= 0f && me.Kicking < 0f && hold <= 0f && (can - me.Pos).magnitude < Rules.Reach + 0.5f)
            {
                aims = true; held = 0f;
                var line = you.Pos - can;
                bool floor = line.magnitude < 5f && Vector2.Angle(line, can - me.Pos) < 50f && you.Safe <= 0f && you.Up;
                hold = floor && Any(0f, 1f) < 0.25f + 0.5f * skill ? Rules.Full * 0.9f : Any(0.02f, Mathf.Lerp(0.30f, 0.10f, skill));
            }
            if (aims)
            {
                held += dt;
                bool there = g.Meets(me);
                if (held < hold || !there && held < 1.2f) s.Kick = true;
                else { aims = false; hold = Mathf.Lerp(0.40f, 0.02f, skill) * Any(0.5f, 1.3f); }
            }

            // One dirty trick at a time
            trick -= dt;
            if (trick > 0f) return s;
            float mine = (can - me.Pos).magnitude, yours = (can - you.Pos).magnitude;
            var side = g.Seen(you.Pos);
            if (g.Can_(me, Trick.String) && yours < 1.8f && mine > 2.2f) s.String = true;
            else if (g.Can_(me, Trick.Rewind) && yours < mine - 1.5f && mine > 3f) s.Rewind = true;
            else if (g.Can_(me, Trick.Thumb) && yours < 3f && Mathf.Abs(side.x) > 0.4f && Mathf.Sign(side.x) != Mathf.Sign(g.Seen(me.Pos).x)) s.Thumb = true;
            else if (g.Can_(me, Trick.Bump) && yours < mine) s.Bump = true;
            if (s.Buttons > 1) trick = Mathf.Lerp(7f, 2.2f, skill) * Any(0.7f, 1.3f);
            return s;
        }
    }
}
