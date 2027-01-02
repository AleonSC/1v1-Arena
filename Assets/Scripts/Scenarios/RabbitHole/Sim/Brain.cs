using UnityEngine;

namespace Rabbit.Sim
{
    /// <summary>
    /// The bot. It looks at the next thing in the way, works out what that will look like when it gets there, and heads for the nearest gap.
    /// The less skill, the more often it misjudges one, and the deeper, the more.
    /// </summary>
    public sealed class Brain
    {
        const int Looks = 150;
        const float Again = 0.12f;
        readonly float slip;
        readonly System.Random random;
        Vector2 aim, off;
        float wait;
        int seen = -1;

        /// <param name="skill">0 to 1. 2 never misjudges anything.</param>
        public Brain(float skill, int seed) { slip = skill > 1.5f ? 0f : Mathf.Lerp(0.34f, 0.07f, skill); random = new System.Random(seed); }

        float Any() => (float)random.NextDouble();

        public Stick Think(Tumble f, int who)
        {
            ref var me = ref f.P[who];
            if ((wait -= Rules.Dt) <= 0f) { wait = Again; Look(f, who); }
            return new Stick { Move = Vector2.ClampMagnitude((aim - me.At) * (7f / Rules.Speed), 1f) };
        }

        void Look(Tumble f, int who)
        {
            Vector2 at = f.P[who].At, rival = f.P[1 - who].At;
            int n = 0;
            while (n < f.Count && f.Walls[n].Depth < f.Depth - 1f) n++;
            if (n >= f.Count) { aim = at; return; }
            ref var w = ref f.Walls[n];
            float speed = Rules.Falling(f.Depth), there = Mathf.Max(0f, w.Depth - f.Depth) / speed, half = (Rules.Thick * 0.5f + 0.5f) / speed, best = float.MinValue;
            var to = at;
            for (int k = 0; k < Looks; k++)
            {
                float r = Rules.Reach * Mathf.Sqrt((k + 0.5f) / Looks), a = k * 2.39996f;
                var p = k == 0 ? at : new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                float room = Mathf.Min(Mathf.Min(w.Room(p, f.Time + there - half), w.Room(p, f.Time + there)), Mathf.Min(w.Room(p, f.Time + there + half), Rules.Radius - 0.4f - p.magnitude));
                float way = (p - at).magnitude, late = Mathf.Max(0f, way - Rules.Speed * 0.8f * there);
                float good = Mathf.Min(room, 2f) * 5f - way * 0.22f - late * 4f - (f.P[1 - who].Out ? 0f : Mathf.Max(0f, 2.2f - (p - rival).magnitude) * 1.2f);
                if (good <= best) continue;
                best = good; to = p;
            }
            if (w.Number != seen)
            {
                seen = w.Number;
                off = Any() < slip * (0.5f + Rules.Hard(f.Depth)) ? new Vector2(Any() - 0.5f, Any() - 0.5f) * 7f : Vector2.zero;
            }
            aim = Vector2.ClampMagnitude(to + off, Rules.Reach);
        }
    }
}
