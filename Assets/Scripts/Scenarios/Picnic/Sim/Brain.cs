using System.Collections.Generic;
using UnityEngine;

namespace Picnic.Sim
{
    /// <summary>The other child. Builds a wall with one gap, then the next with its gap at the other end, and sends whatever it can spare the sugar for.</summary>
    public sealed class Brain
    {
        readonly Game g;
        readonly int side;
        readonly float skill, greed;
        readonly List<Vector2Int> plan = new List<Vector2Int>();
        Luck luck;
        float wait, hand = 1f, built, sent;
        int guns;

        static readonly Tool[] wanted =
        {
            Tool.Ketchup, Tool.Ketchup, Tool.Salt, Tool.Ketchup, Tool.Soda, Tool.Swatter, Tool.Glass, Tool.Ketchup, Tool.Soda,
            Tool.Glass, Tool.Salt, Tool.Swatter, Tool.Glass, Tool.Ketchup, Tool.Soda, Tool.Glass, Tool.Swatter,
        };

        /// <param name="skill">0 to 1: how fast and how often its hand goes, and how long it thinks.</param>
        /// <param name="greed">How much of its sugar goes on bugs, or below 0 for as much as usual.</param>
        public Brain(Game game, int side, float skill, int seed, float greed = -1f)
        {
            g = game; this.side = side; this.skill = Mathf.Clamp01(skill);
            luck = new Luck(seed * 31 + side * 7);
            wait = 1f + luck.Next();
            float usual = 0.4f + luck.Next() * 0.14f;
            this.greed = greed < 0f ? usual : greed;
            bool flip = luck.Next() < 0.5f;
            foreach (var (c, gap) in new[] { (1, Rules.Rows - 1), (4, 0), (6, Rules.Rows - 1) })
                for (int off = 0; off < Rules.Rows; off++)
                    for (int way = -1; way <= 1; way += 2)
                    {
                        int r = Rules.Gate + off * way;
                        if (off == 0 && way > 0 || r < 0 || r >= Rules.Rows || r == gap) continue;
                        plan.Add(new Vector2Int(c, flip ? Rules.Rows - 1 - r : r));
                    }
        }

        bool Order(Order o) => g.Do(side, o) == Answer.Done;

        public void Think(float dt)
        {
            if (g.Over) return;
            var s = g.Sides[side];
            if ((hand -= dt) < 0f) Reach(s);
            if ((wait -= dt) > 0f) return;
            wait = 0.55f + luck.Next() * 0.5f + (1f - skill) * 0.9f;

            int high = 0;
            bool danger = s.Bugs.Count > 9;
            foreach (var b in s.Bugs) { if (Rules.Of(b.What).Over) high++; danger |= b.Has.Count > 0; }
            if (!danger && built > 80f && sent / (built + sent + 1f) < greed)
            {
                if (g.Time > 110f && s.Sugar > 75 && s.Sugar < 160 && luck.Next() < 0.5f) return; // it saves up for the raccoon
                int can = 0;
                for (int i = 0; i < Rules.Breeds; i++) if (g.CanSend(side, (Pest)i) == Answer.Done) can = i + 1;
                if (can > 0)
                {
                    var what = can == Rules.Breeds ? Pest.Raccoon : (Pest)(int)(Mathf.Pow(luck.Next(), 0.7f) * can);
                    if (Order(Sim.Order.Send(what))) { sent += Rules.Of(what).Cost; return; }
                }
            }

            int walls = 0, shooters = 0;
            foreach (var t in s.Towers) if (t.What == Tool.Juice) walls++; else shooters++;
            if (shooters > 4 && luck.Next() < 0.45f)
            {
                Tower best = null;
                float most = float.NegativeInfinity;
                foreach (var t in s.Towers)
                {
                    int cost = Game.Price(t);
                    if (cost < 0 || cost > s.Sugar) continue;
                    float worth = Rules.Of(t.What).Cost * (3 - t.Level) + t.Id * 37 % 11;
                    if (worth > most) { most = worth; best = t; }
                }
                int paid = best != null ? Game.Price(best) : 0;
                if (best != null && Order(Sim.Order.Stronger(best.Id))) { built += paid; return; }
            }
            var kind = wanted[guns % wanted.Length];
            if (high > 2 && luck.Next() < 0.5f) kind = Tool.Swatter;
            if (shooters > 1 && walls < shooters * 1.6f && luck.Next() < 0.75f) kind = Tool.Juice;
            if (s.Sugar < Rules.Of(kind).Cost) return;
            foreach (var p in plan)
            {
                if (!Order(Sim.Order.Build(kind, p.x, p.y))) continue;
                built += Rules.Of(kind).Cost;
                if (kind != Tool.Juice) guns++;
                return;
            }
        }

        /// <summary>Puts back what was dropped, or slaps whoever is nearly home with something.</summary>
        void Reach(Side s)
        {
            hand = 1.9f - skill * 1.2f + luck.Next() * 0.5f;
            foreach (var f in s.Food) if (f.At == Lies.Ground) { Order(Sim.Order.PutBack(f.Id)); return; }
            if (s.Bugs.Count == 0 || luck.Next() >= skill) return;
            var at = s.Bugs[0];
            foreach (var b in s.Bugs) if (b.Has.Count > 0 || b.At.x > Rules.Cols - 2.5f) { at = b; break; }
            Order(Sim.Order.Slap(at.At));
        }
    }
}
