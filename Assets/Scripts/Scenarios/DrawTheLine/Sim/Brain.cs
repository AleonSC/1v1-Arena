using System;
using System.Collections.Generic;
using UnityEngine;

namespace Doodle.Sim
{
    /// <summary>The bot: it runs by the map, and draws where the way ahead is narrowest. skill: 0 is easy, 1 is hard.</summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        float next, wait = 0.8f;
        int page = -1, runner = -1;
        Stick held;
        readonly List<Vector2> plan = new List<Vector2>();
        bool fresh;
        Vector2 tip = new Vector2(700f, 200f);

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); }

        float Roll => (float)dice.NextDouble();
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Game g, int me)
        {
            float now = g.Tick * Rules.Frame;
            if (g.Runner != runner || g.Page != page) { runner = g.Runner; page = g.Page; next = now; plan.Clear(); wait = now + By(1.2f, 0.7f); held = default; }
            if (g.Now != Stage.Run) return new Stick { At = tip };
            return g.Runner == me ? Run(g, now) : Draw(g, now);
        }

        // ---------------------------------------------------------------- running

        Stick Run(Game g, float now)
        {
            if (now < next) return held;
            next = now + By(0.34f, 0.12f) * (0.8f + 0.4f * Roll);
            var way = Route.Steps(Route.Find(g.Sheet, g.Strokes, g.Rubber), g.Pos, 6);
            var to = (way.Count < 2 ? g.Sheet.Exit : way[Mathf.Min(2, way.Count - 1)]) - g.Pos;
            bool rub = false;
            if (g.Rubber > 4f)
                foreach (var k in g.Strokes)
                {
                    if (k.Age < 0.3f || k.Kind == Kind.Mud) continue;
                    for (int i = 0; i < Mathf.Min(k.Kind == Kind.Wall ? 3 : 2, way.Count) && !rub; i++)
                        foreach (var p in k.Points) if (Vector2.Distance(p, way[i]) < 14f && Vector2.Distance(p, g.Pos) < Rules.RubReach) { rub = true; break; }
                }
            var move = to.normalized * By(0.86f, 1f);
            return held = new Stick { Move = new Vector2(move.x, -move.y), Act = rub };
        }

        // ---------------------------------------------------------------- drawing

        Stick Draw(Game g, float now)
        {
            if (g.Snapped > 0f) { plan.Clear(); wait = now + 0.5f; }
            if (plan.Count == 0 && now > wait && g.Lead > 58f && g.Falling <= 0f) Plan(g);
            if (plan.Count == 0) return new Stick { At = tip };
            bool down = !fresh;
            float go = By(330f, 560f) * Rules.Frame;
            while (plan.Count > 0 && go > 0f)
            {
                float d = Vector2.Distance(tip, plan[0]);
                if (d > go) { tip = Vector2.MoveTowards(tip, plan[0], go); break; }
                tip = plan[0]; go -= d; plan.RemoveAt(0);
                if (fresh) { fresh = false; break; }
            }
            if (plan.Count == 0) wait = now + By(1.1f, 0.3f) + Roll * By(1.2f, 0.5f);
            return new Stick { At = tip, Act = down };
        }

        static bool Free(Sheet s, Vector2 p)
        {
            if (p.x < 8f || p.y < 8f || p.x > Sheet.W - 8f || p.y > Sheet.H - 8f) return false;
            foreach (var w in s.Walls) for (int i = 1; i < w.Length; i++) if (Vector2.Distance(p, Shape.Near(p, w[i - 1], w[i])) < 6f) return false;
            return true;
        }

        void Plan(Game g)
        {
            var way = Route.Steps(Route.Find(g.Sheet, g.Strokes, g.Rubber), g.Pos, 18);
            float far = By(70f, 125f); // a good one closes the whole way off
            float best = float.MaxValue, up = 0f, low = 0f;
            Vector2 at = default, across = default;
            for (int i = 7; i < way.Count - 1; i += 2)
            {
                if (Vector2.Distance(way[i], g.Sheet.Exit) < 90f) continue;
                Vector2 side = Vector2.Perpendicular((way[i + 1] - way[i - 1]).normalized);
                float Reach(float sign) { float l = 0f; while (l < far && Free(g.Sheet, way[i] + side * (l * sign))) l += 5f; return l; }
                float a = Reach(1f), b = Reach(-1f), wide = a + b + Roll * By(140f, 50f) + (a < far && b < far ? 0f : By(0f, 150f));
                if (wide < best) { best = wide; at = way[i]; across = side; up = a; low = b; }
            }
            if (best == float.MaxValue) return;
            float pick = Roll;
            if (pick < 0.24f)
            {
                float from = Roll * 6.28f;
                for (int i = 0; i <= 18; i++) { float a = from + i / 18f * Mathf.PI * 2f; plan.Add(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 32f); }
            }
            else if (pick < 0.36f) for (int i = 0; i < 9; i++) plan.Add(at + new Vector2(i % 2 == 0 ? -26f : 26f, -26f + i * 6.5f));
            else for (int i = 0; i <= 12; i++) { float b = Mathf.Sin(i * 0.5f) * 3f; plan.Add(at + across * (-low + (up + low) * i / 12f) + new Vector2(b, b)); }
            for (int i = 0; i < plan.Count; i++) plan[i] = new Vector2(Mathf.Clamp(plan[i].x, 4f, Sheet.W - 4f), Mathf.Clamp(plan[i].y, 4f, Sheet.H - 4f));
            fresh = true;
        }
    }
}
