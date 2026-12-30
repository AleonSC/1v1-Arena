using UnityEngine;

namespace Bull.Sim
{
    /// <summary>
    /// Rides with the same keys as everybody else, and sees no more than what is on the screen. Before every call it is decided how well its
    /// hands are up to it: a better one presses closer to the right moment, faster, and gets it wrong less often. The later, the more often.
    /// </summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        int call = -1, step;
        float error, speed, next, round, start;
        bool fumbles, down;

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        float Bell() => (Any(-1f, 1f) + Any(-1f, 1f) + Any(-1f, 1f)) / 1.6f;
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Match g, int who)
        {
            var s = new Stick();
            if (g.Rider != who || g.Phase != Phase.Ride || !g.Call.On) { call = -1; down = false; return s; }
            var c = g.Call;
            const float dt = Rules.Frame;
            float hard = Rules.Hard(g.Ride);
            if (call != g.Calls)
            {
                call = g.Calls; step = 0; down = false; round = 0f;
                fumbles = dice.NextDouble() < By(0.78f, 0.12f) + hard * By(0.7f, 0.75f);
                error = Bell() * By(0.085f, 0.035f);
                start = Any(0.28f, 0.45f) * By(1.5f, 0.9f);
                speed = Any(0.9f, 1.1f) * By(5.2f, 7.6f);
                next = start;
            }
            if (c.Also >= 0 && c.T > start * 0.7f && !(fumbles && c.T > 1.2f)) s.Held |= 1 << c.Also;
            switch (c.Kind)
            {
                case Kind.Tap: if (c.T >= c.Lasts + error + (fumbles ? c.Wide * 1.6f : 0f)) s.Held |= 1 << c.Key; break;
                case Kind.Hold:
                    if (c.Down ? c.Done < c.Mark + c.Wide * 0.5f + error * 0.6f + (fumbles ? -c.Wide : 0f) : c.Loose > start) s.Held |= 1 << c.Key;
                    break;
                case Kind.Mash:
                    if (c.T > start && (next -= dt * speed * (fumbles ? 0.5f : 1f) * 2f) <= 0f) { next += 1f; down = !down; }
                    if (down) s.Held |= 1 << c.Key;
                    break;
                case Kind.Lean:
                {
                    float off = c.Gold - c.Needle;
                    if (c.T > start && !(fumbles && c.T > 0.9f)) s.Lean = Mathf.Clamp(off * 6f, -1f, 1f);
                    break;
                }
                case Kind.Row:
                    if (step != c.Step) { step = c.Step; next = c.T + Any(0.7f, 1.3f) * By(0.34f, 0.2f) * (fumbles ? 2.6f : 1f); }
                    if (c.T >= next) s.Arrows = 1 << c.Arrow(c.Step);
                    break;
                case Kind.Spin:
                    if (c.T < start) break;
                    s.Goes = true;
                    round = Mathf.Repeat(round + c.Way * 360f * By(1.9f, 2.7f) * (fumbles ? 0.5f : 1f) * dt, 360f);
                    s.Round = round;
                    break;
                case Kind.Dont: if (fumbles && c.T > start + 0.2f) s.Held |= 1 << c.Key; break;
            }
            return s;
        }
    }
}
