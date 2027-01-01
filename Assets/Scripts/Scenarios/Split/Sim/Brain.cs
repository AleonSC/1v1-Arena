using System;
using System.Collections.Generic;

namespace Split.Sim
{
    /// <summary>
    /// Plays the monsters, and the heroes of a bot. Think does one thing and returns; it says false once it has nothing better to do.
    /// Slips: 0 always does what it thinks best, 1 doesn't think of half of it.
    /// </summary>
    public sealed class Brain
    {
        readonly double slips;
        readonly Random luck;
        public Brain(double slips = 0, int seed = 1) { this.slips = slips; luck = new Random(seed); }

        public bool Think(Game g)
        {
            var u = g.Now;
            return u != null && !g.Over && (u.Side == 2 ? Monster(g, u) : Hero(g, u));
        }

        static bool Step(Game g, Unit u, Way p) { var q = g.Clip(u, p); return q != null && g.Go(q.Spots); }

        /// <summary>Goes there, and then does it if they still can.</summary>
        static void Then(Game g, Unit u, Way p, Action what)
        {
            if (p.Cost > 0.1) g.Go(p.Spots);
            if (g.Now == u && u.Up) what();
        }

        static bool Monster(Game g, Unit u)
        {
            var f = g.Field(u);
            var seen = g.Units.FindAll(t => t.Side != u.Side && t.Up && t.Hero);
            if (seen.Count == 0) return false;
            Way way = null; Unit at = null; double best = 0;
            if (u.Kind == Kind.Dragon && u.Act && u.Fire > 0)
            {
                foreach (var t in seen)
                {
                    var p = g.Stand(f, 8, true, t);
                    if (p == null || p.Far) continue;
                    var e = p.End;
                    double a = Math.Atan2(t.Y - e.Y, t.X - e.X), s = -p.Cost * 0.2;
                    foreach (var o in seen)
                    {
                        double b = Math.Atan2(o.Y - e.Y, o.X - e.X) - a;
                        if (Spot.Far(e, o.At) < 10 && Math.Abs(Math.Atan2(Math.Sin(b), Math.Cos(b))) < 0.6) s += 8 + o.Carry * 0.1;
                    }
                    if (way == null || s > best) { best = s; way = p; at = t; }
                }
                if (way != null)
                {
                    Then(g, u, way, () => { if (u.Act) { g.Use(Act.Breath, null, at.At); u.Fire = -1; } });
                    return true;
                }
            }
            var id = u.Kit[0];
            if (u.Act)
                foreach (var t in seen)
                {
                    var p = g.Stand(f, Deed.Of(id), t);
                    if (p == null) continue;
                    double s = t.Carry * 0.22 - p.Cost * (p.Far ? 1.6 : 0.7) - (p.Far ? 14 : 0) + (t.Max - t.Hp) * 0.15 + (t.Kind == Kind.Wizard ? 1 : 0);
                    if (way == null || s > best) { best = s; way = p; at = t; }
                }
            if (way != null)
            {
                if (way.Far) Step(g, u, way);
                else
                {
                    bool did = false;
                    Then(g, u, way, () =>
                    {
                        if (!u.Act || !g.Reaches(u.At, Deed.Of(id).Range, at)) return;
                        g.Use(id, at);
                        if (u.Kind == Kind.Dragon) u.Fire++;
                        did = true;
                    });
                    if (did) return true;
                }
            }
            if (u.Kind == Kind.Dragon) u.Fire = 1;
            return false;
        }

        bool Hero(Game g, Unit u)
        {
            var f = g.Field(u);
            var foes = g.Units.FindAll(t => t.Side != u.Side && t.Up && !t.Asleep);
            bool asleep = g.Units.Exists(t => t.Asleep);
            double nap = asleep ? Math.Min(12, g.Doze * 0.8 + u.Carry * 0.03) : 0, need = (double)u.Hp / u.Max;
            double best = 0; Action what = null;
            void Add(double s, Action f2)
            {
                if (s <= 0) return;
                if (slips > 0) { if (luck.NextDouble() < slips * 0.45) return; s *= 1 - slips * 0.8 * luck.NextDouble(); }
                if (s > best) { best = s; what = f2; }
            }
            double Risk(Way p) => g.Threats(u, p.Spots).Count * (u.Hp < 9 ? 9 : 4);
            bool Has(Act a) => Array.IndexOf(u.Kit, a) >= 0;

            // Things lying around
            foreach (var l in g.Loot)
            {
                var p = g.Walk(f, l.X, l.Y);
                if (p != null)
                {
                    if (!p.Far) Add(l.Value + 9 - p.Cost * 0.6 - Risk(p) - nap, () => g.Go(p.Spots));
                    else if (u.Act && p.Cost < u.Left + u.Is.Speed) Add(l.Value * 0.7 - p.Cost * 0.4 - Risk(p) - nap, () => g.Use(Act.Dash, null));
                    else if (u.Left > 1 && !u.Act) Add(l.Value * 0.1 - p.Cost * 0.05, () => Step(g, u, p));
                }
                if (Has(Act.Fetch) && g.Can(u, Act.Fetch) && g.Reaches(u.At, Deed.Of(Act.Fetch).Range, l)) Add(l.Value * 0.8 - nap + (p != null && !p.Far ? -12 : 6), () => g.Use(Act.Fetch, l));
            }
            foreach (var c in g.Chests)
            {
                // One of a pair bites: if that has shown itself, the other one does too
                if (c.Open || c.Gone || g.Chests.Exists(o => o.Gone && Math.Abs(o.Y - c.Y) < 0.1)) continue;
                var p = g.Stand(f, 1.8, false, c);
                if (p == null) continue;
                if (!p.Far && u.Act) Add(c.Value * (g.Lock(u).Percent / 100.0) * 0.95 + 5 - p.Cost * 0.4 - Risk(p), () => Then(g, u, p, () => g.Open(c)));
                else if (p.Far && u.Left > 1) Add(c.Value * 0.3 - p.Cost * 0.3 - Risk(p), () => Step(g, u, p));
            }

            // Everybody there is
            double Worth(Unit t, double n) => Math.Min(n, t.Hp) * 1.1 + (n >= t.Hp ? 9 + (t.Carry + t.Is.Purse) * 0.6 : 0) + t.Carry * 0.12 + (t.Hero ? 1 : 2) - (t.Kind == Kind.Dragon ? 9 : 0);
            foreach (var id in new[] { u.Kit[0], u.Kit[1], u.Kit[2], Act.Shove })
            {
                if (!g.Can(u, id)) continue;
                var d = Deed.Of(id);
                if (d.Dice.Any && d.At == Aim.Foe)
                {
                    foreach (var t in foes)
                    {
                        var p = g.Stand(f, d, t);
                        if (p == null || p.Far) continue;
                        var o = g.Odds(u, id, t, p.End);
                        double n = d.Dice.Mean;
                        if (d.Sneak.Any && g.Helped(u, t, o)) n += 7;
                        Add(o.Percent / 100.0 * Worth(t, n) + (d.Hold ? 3 + t.Carry * 0.1 : 0) - (d.Uses > 0 ? 2 : 0) - p.Cost * 0.2 - Risk(p), () => Then(g, u, p, () => g.Use(id, t)));
                    }
                    if (d.Fire)
                        foreach (var b in g.Barrels)
                        {
                            if (!g.Reaches(u.At, d.Range, b)) continue;
                            double s = -3;
                            foreach (var t in g.Units) if (t.Up && Spot.Far(t.At, b.At) < 3) s += (t.Side == u.Side ? -1.6 : 1) * Worth(t, 9);
                            Add(s * 0.9, () => g.Use(id, b));
                        }
                }
                switch (id)
                {
                    case Act.Swing:
                    {
                        double s = 0; int many = 0;
                        foreach (var t in g.Units) if (t != u && t.Up && g.Reaches(u.At, d.Range, t)) { many++; s += (t.Side == u.Side ? -1.5 : 0.7) * Worth(t, 9); }
                        if (many > 1) Add(s, () => g.Use(id, null));
                        break;
                    }
                    case Act.Fireball:
                        foreach (var c in foes)
                        {
                            if (Spot.Far(u.At, c.At) > d.Range || !g.Lands(u, id, c.X, c.Y)) continue;
                            double s = asleep ? -14 : -5;
                            foreach (var t in g.Units) if (t.Up && Spot.Far(t.At, c.At) < 3) s += (t.Side == u.Side ? -1.8 : 0.85) * Worth(t, 11);
                            Add(s, () => g.Use(id, null, c.At));
                        }
                        break;
                    case Act.Pocket: case Act.Command:
                        foreach (Unit t in g.Targets(u, id))
                        {
                            var p = g.Stand(f, d, t);
                            if (p == null || p.Far) continue;
                            Add(g.Odds(u, id, t).Percent / 100.0 * t.Carry * (id == Act.Pocket ? 0.9 : 0.55) - p.Cost * 0.2 - Risk(p), () => Then(g, u, p, () => g.Use(id, t)));
                        }
                        break;
                    case Act.Word:
                        foreach (Unit t in g.Targets(u, id)) if (g.Reaches(u.At, d.Range, t)) Add(t.Hp > 0 ? (1 - (double)t.Hp / t.Max) * 16 - 6 : 26, () => g.Use(id, t));
                        break;
                    case Act.Wind: Add((1 - need) * 16 - 6, () => g.Use(id, null)); break;
                    case Act.Shove:
                        foreach (var t in foes)
                        {
                            if (t.Is.Brawn >= 30 || !g.Reaches(u.At, d.Range, t)) continue;
                            double a = Math.Atan2(t.Y - u.Y, t.X - u.X), s = 0.6;
                            for (double k = 0.4; k <= 3.4; k += 0.4)
                            {
                                double x = t.X + Math.Cos(a) * k, y = t.Y + Math.Sin(a) * k;
                                if (g.Solid(x, y)) break;
                                if (g.Hole(x, y)) { s = 16 + t.Carry * 0.8; break; }
                                if (g.Height(x, y) < g.Height(t.At) - 0.9) { s = 6; break; }
                            }
                            Add(s * g.Odds(u, id, t).Percent / 100.0, () => g.Use(id, t));
                        }
                        break;
                }
            }

            // Over there without walking
            void Hop(Act id, double far, double worth)
            {
                if (!g.Can(u, id)) return;
                foreach (var l in g.Loot)
                {
                    if (Spot.Far(u.At, l.At) > far || l.Value < 20) continue;
                    var p = g.Walk(f, l.X, l.Y);
                    if (p != null && !p.Far) continue;
                    if (g.Lands(u, id, l.X, l.Y)) Add(l.Value * worth - nap, () => g.Use(id, null, l.At));
                }
            }
            Hop(Act.Jump, 4.4, 1);
            if (Has(Act.Blink)) Hop(Act.Blink, 99, 0.9);
            if (u.Act)
                foreach (var t in g.Units)
                {
                    if (t.Side != u.Side || t.Hp > 0 || t.Out) continue;
                    var p = g.Stand(f, 1.8, false, t);
                    if (p != null && !p.Far) Add(13 - p.Cost * 0.3 - Risk(p), () => Then(g, u, p, () => g.Help(t)));
                }

            if (what == null)
            {
                // At least towards something
                if (u.Left > 2 && !u.Idle)
                {
                    u.Idle = true;
                    Way near = null;
                    void Nearer(Thing t, double range) { var p = g.Stand(f, range, false, t); if (p != null && p.Far && (near == null || p.Cost < near.Cost)) near = p; }
                    foreach (var c in g.Chests) if (!c.Open && !c.Gone) Nearer(c, 1.8);
                    foreach (var t in foes) Nearer(t, 2);
                    if (near != null && need > 0.3) return Step(g, u, near);
                }
                u.Idle = false;
                return false;
            }
            int was = g.Log.Count;
            if (best >= 1) what();
            if (g.Log.Count != was) return true;
            u.Idle = false;
            return false;
        }
    }
}
