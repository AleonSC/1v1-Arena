using UnityEngine;

namespace Giants.Sim
{
    /// <summary>
    /// Plays the ball with the same buttons as everybody else. Ten times a second it looks where there is room and nobody's line, and it
    /// dashes off a line it is on. Its mind wanders now and then: the better it is, the more rarely, and the sooner it sees a kick coming.
    /// </summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        float look, wander;
        Vector2 go;
        bool dash;

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); wander = -Any(1f, 2.5f); }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Game g, int who)
        {
            const float dt = Rules.Frame;
            if (g.Over || g.Who != who || g.Phase != Phase.Live) { go = Vector2.zero; return default; }
            look -= dt; wander -= dt;
            if (wander < -By(1.1f, 4.5f)) wander = Any(0.4f, 0.9f) * By(1.5f, 0.55f);
            bool awake = wander < 0f;
            if (look > 0f) return new Stick { Move = go };
            look = 0.1f; dash = false;
            float best = float.MinValue;
            var to = go;
            for (int i = 0; i < 17; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                var way = i < 16 ? new Vector2(Mathf.Cos(a), Mathf.Sin(a)) : Vector2.zero;
                var spot = g.Pos + way * 6f;
                float s = Vector2.Dot(way, go) * 0.8f - Mathf.Max(0f, Mathf.Abs(spot.x) - 32f) * 0.8f - Mathf.Max(0f, Mathf.Abs(spot.y) - 15f) * 0.9f - spot.magnitude * 0.03f;
                foreach (var m in g.Men)
                {
                    s -= Mathf.Max(0f, 11f - (spot - m.Pos - m.Vel * 0.3f).magnitude) * 0.55f;
                    if (awake && m.Busy && m.T > By(0.3f, 0.05f)) { Off(m, spot, out float ahead, out float off); if (ahead > -2f && ahead < 15f) s -= Mathf.Max(0f, 5.5f - off) * 2.4f; }
                }
                if (s > best) { best = s; to = way; }
            }
            go = to;
            if (awake) foreach (var m in g.Men) if (m.Does == Does.Wind && m.T > m.Wind * By(0.8f, 0.6f)) { Off(m, g.Pos, out float ahead, out float off); if (ahead > 0f && ahead < 12f && off < 3f) dash = true; }
            return new Stick { Move = go, Dash = dash };
        }

        /// <summary>How far along a man's line something is, and how far off it.</summary>
        static void Off(Man m, Vector2 at, out float ahead, out float off)
        {
            var r = at - m.Pos; var d = m.Way;
            ahead = Vector2.Dot(r, d); off = Mathf.Abs(r.x * d.y - r.y * d.x);
        }
    }
}
