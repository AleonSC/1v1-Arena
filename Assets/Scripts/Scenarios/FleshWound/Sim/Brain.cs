using System;
using System.Collections.Generic;

namespace Flesh.Sim
{
    /// <summary>
    /// The bot. It plays through the same inputs as a person: a point to aim at, steps, hand height, a lunge and the shield.
    /// Late: seconds behind what it sees. Sloppy: metres off. Eager: seconds between attacks. Quick: how fast it moves its aim.
    /// Cover: how often it moves its blade between itself and wherever theirs could come from. Evade: how often it springs back from a
    /// strike. Shields: how often it puts its shield in the way. Parry, Riposte: how often it does. Open: how much it prefers an
    /// uncovered target. Wise: how much it prefers the attacks that work best. Arm: how strong it is.
    /// </summary>
    public sealed class Level
    {
        public double Late, Sloppy, Eager, Quick, Cover, Evade, Shields, Parry, Riposte, Open, Wise, Arm;

        /// <summary>Easy, medium, hard.</summary>
        public static readonly Level[] All =
        {
            new Level { Late = 0.34, Sloppy = 0.16, Eager = 2.1, Quick = 13, Cover = 0.1, Evade = 0.05, Shields = 0.2, Parry = 0.4, Riposte = 0.15, Open = 0.3, Wise = -2, Arm = 0.6 },
            new Level { Late = 0.2, Sloppy = 0.07, Eager = 1.1, Quick = 24, Cover = 0.6, Evade = 0.35, Shields = 0.5, Parry = 0.8, Riposte = 0.5, Open = 0.8, Wise = 0.6, Arm = 0.85 },
            new Level { Late = 0.03, Sloppy = 0.02, Eager = 1, Quick = 34, Cover = 1, Evade = 0.3, Shields = 0.7, Parry = 0.95, Riposte = 0.85, Open = 0.4, Wise = 7, Arm = 1 },
        };
    }

    public sealed class Brain
    {
        /// <summary>Steps of the rules between two thoughts.</summary>
        public const int Every = 10;

        enum Mood { Wait, Ready, Go, Back, Parry }
        struct Sight { public double T, Hx, Hy, Hvx, Hvy, A, W, X, Sx, Sy; public bool Boarded; public Seg Board; }
        struct Aim { public double X, Y, High, Score; }
        sealed class Plan { public double Y, Good; public bool Thrust, Near, Up; }

        readonly Duel duel;
        readonly Fighter me, foe;
        readonly Level l;
        readonly List<Sight> seen = new List<Sight>();
        readonly double sway;
        double seed, left = 0.8, ax, ay = 1.3, hold, up, look, spring;
        Mood mood = Mood.Wait;
        Plan plan;
        Aim? aside, stance;
        int sore;
        bool alarm;

        public Brain(Duel duel, int who, int level = 1, int seed = 7)
        {
            this.duel = duel; this.seed = seed;
            me = duel.Fighters[who]; foe = duel.Fighters[1 - who]; l = Level.All[level];
            me.Build = l.Arm; sway = Rnd() * 6;
            ax = me.X + me.Face * 1.3;
        }

        double Rnd() { seed = seed * 48271 % 2147483647; return seed / 2147483647; }

        /// <summary>Call every `Every` steps.</summary>
        public void Think(double dt = Rules.Step * Every)
        {
            Fighter m = me, f = foe;
            var i = m.Pad;
            double k = m.Face;
            bool board = f.Raised > 0.5;
            seen.Add(new Sight { T = duel.Time, Hx = f.Hx, Hy = f.Hy, Hvx = f.Hvx, Hvy = f.Hvy, A = f.A, W = f.W, X = f.X, Sx = f.Sx, Sy = f.Sy, Boarded = board, Board = board ? f.ShieldLine : default });
            while (seen.Count > 1 && seen[1].T <= duel.Time - l.Late) seen.RemoveAt(0);
            var o = seen[0];
            double gap = (o.X - m.X) * k;
            left -= dt; hold -= dt; i.Lunge = false; up -= dt; i.Shield = up > 0;
            if (f.Down || m.Down) { i.Move = f.Down ? -k * 0.4 : 0; i.X = m.X + k * 1.2; i.Y = 0.6; i.High = 0; return; }
            // Hurt? Get away first.
            if (m.Wounds.Count > sore) { sore = m.Wounds.Count; if (mood != Mood.Go) { mood = Mood.Back; left = 0.45; } }
            double plainY = 1.36 + 0.09 * Math.Sin(duel.Time * 2.1 + sway * 1.7);
            look -= dt;
            if (look <= 0)
            {
                look = 0.12;
                // A point held in line keeps people away by itself. Only leave it when their blade is drawn back to swing.
                bool drawn = Math.Abs(Geo.Turn(o.A - (k > 0 ? Math.PI : 0))) > 0.7;
                if (gap > 2.5 || !drawn) stance = null;
                else if (Rnd() < l.Cover * 0.6)
                {
                    stance = Block(o, Swings(o), 0.15);
                    if (stance.HasValue) { var c = stance.Value; c.X = (c.X - m.X) * k; stance = c; }
                }
            }
            void Guard() { var g = stance ?? new Aim { X = 1.34, Y = plainY }; Go(m.X + k * g.X, g.Y, g.High, dt, stance.HasValue); }

            // Stuck in them? Work it loose: pull hard, ease off, pull again, stepping away.
            if (m.Stuck != null && m.Stuck.Wedged && mood != Mood.Go)
            {
                double beat = duel.Time * 4.5 % 1 < 0.6 ? 1 : -0.3;
                var p = m.Tip(0.5);
                Go(p.X - m.Dx * beat * 0.9, p.Y - m.Dy * beat * 0.9 + 0.25 * beat, 0, dt, true);
                i.Move = -k; up = 0.1; mood = Mood.Back; left = 0.3;
                return;
            }
            // Is their blade about to be where I am?
            if (mood != Mood.Go)
            {
                bool danger = Danger(o);
                if (danger && !alarm && gap > 1 && Rnd() < l.Evade) spring = 0.12;
                alarm = danger;
                Aim? cover = danger && hold <= 0 && m.CanShield && m.Breath > 0.1 && Rnd() < l.Shields ? CoverUp(o) : null;
                if (cover.HasValue) { aside = cover; hold = 0.16; mood = Mood.Parry; left = 0.24; up = 0.3; }
                else if (danger && hold <= 0 && Rnd() < l.Parry) { var p = Block(o, Soon(o), 0.45); hold = 0.16; if (p.HasValue) { aside = p; mood = Mood.Parry; left = 0.2; } }
                else if (danger && hold <= 0) hold = 0.16;
            }
            bool tired = m.Breath < 0.3;
            if (mood == Mood.Parry)
            {
                var p = aside.Value;
                Go(p.X, p.Y, p.High, dt, true);
                i.Move = gap < 1.9 ? -k : 0;
                if (left <= 0)
                {
                    // They're open now: strike straight back, if there's the nerve for it.
                    if (gap < 2 && !tired && Rnd() < l.Riposte) { plan = Choose(o, true); mood = Mood.Go; left = 0.3; i.Lunge = gap > 1.5; }
                    else { mood = Mood.Wait; left = l.Eager * 0.5; }
                }
            }
            else if (mood == Mood.Wait)
            {
                Guard();
                double want = tired ? 2.5 : 2.05 + 0.2 * Math.Sin(duel.Time * 1.3 + sway);
                i.Move = Geo.Clamp((gap - want) * 4, -1, 1) * k;
                if (left <= 0 && !tired) { plan = Choose(o, false); mood = Mood.Ready; left = 0.75; }
            }
            else if (mood == Mood.Ready)
            {
                var p = plan;
                double ahead = p.Near ? Math.Max(0, (o.X - o.Hx) * k - 0.12) : 0, near = (p.Thrust ? 2.05 : 1.95) + ahead;
                if (p.Thrust) Go(o.X - k * 0.5, Geo.Lerp(1.3, p.Y, 0.7), 0, dt); else if (p.Up) Go(m.X + k * 0.55, 0.12, 0, dt); else Go(m.X + k * 0.12, 2.35, 1, dt);
                i.Move = gap > near ? k : 0;
                if ((gap < near + 0.12 && left < 0.5) || left <= 0)
                {
                    if (gap > near + 0.35) { mood = Mood.Wait; left = 0.25; } else { mood = Mood.Go; left = p.Thrust ? 0.3 : 0.34; i.Lunge = gap - ahead > 1.5; }
                }
            }
            else if (mood == Mood.Go)
            {
                var p = plan;
                if (p.Thrust) Go(o.X + k * 0.35, p.Y + (p.Y - m.Hy) * 0.25, 0, dt, true);
                else Go((p.Near ? o.Hx + k * 0.1 : o.X) - k * (p.Up ? 0.15 : 0.05), p.Up ? p.Y + 0.95 : p.Y - 0.95, p.Up ? 0 : 0.2, dt, true);
                i.Move = p.Near ? 0 : gap > 1.35 ? k : gap < 1.1 ? -k : 0;
                if (left <= 0) { mood = Mood.Back; left = 0.5; }
            }
            else
            {
                Guard(); i.Move = -k;
                if (left <= 0) { mood = Mood.Wait; left = l.Eager * (0.4 + Rnd()); }
            }
            spring -= dt;
            if (spring > 0 && mood != Mood.Go) { i.Move = -k; i.Lunge = true; }
        }

        /// <summary>Moves the aim like a hand on a mouse: quick, not instant.</summary>
        void Go(double x, double y, double high, double dt, bool fast = false)
        {
            double k = 1 - Math.Exp(-dt * (fast ? l.Quick : Math.Min(13, l.Quick * 0.7)));
            ax += (x - ax) * k; ay += (y - ay) * k;
            me.Pad.X = ax; me.Pad.Y = ay; me.Pad.High = high;
        }

        static readonly double[] Ahead = { 0.05, 0.11, 0.17, 0.23 };
        static Seg Later(Sight o, double t)
        {
            double x = o.Hx + o.Hvx * t, y = o.Hy + o.Hvy * t, a = o.A + o.W * t;
            return new Seg(x, y, x + Math.Cos(a) * Rules.Blade, y + Math.Sin(a) * Rules.Blade);
        }
        /// <summary>Where their blade is about to be.</summary>
        List<Seg> Soon(Sight o)
        {
            var all = new List<Seg>();
            foreach (double t in Ahead) all.Add(Later(o, t + l.Late * 0.6));
            return all;
        }

        bool Danger(Sight o)
        {
            var m = me;
            if (Geo.Hypot(o.Hvx, o.Hvy) + Math.Abs(o.W) * 0.8 < 2.6) return false;
            foreach (double t in Ahead)
            {
                var b = Later(o, t + l.Late * 0.6);
                if (Geo.Nearest(b.Ax, b.Ay, b.Bx, b.By, m.X, 0.5, m.Sx, m.Sy + 0.33).D < 0.2 || Geo.Nearest(b.Ax, b.Ay, b.Bx, b.By, m.Sx, m.Sy, m.Hx, m.Hy).D < 0.07) return true;
            }
            return false;
        }

        static readonly double[] Along = { 0.35, 0.6, 0.8, 1 };
        /// <summary>Where their blade would go if they struck at me right now, from where it is.</summary>
        List<Seg> Swings(Sight o)
        {
            var m = me;
            double by = Geo.Turn(Math.Atan2(1.2 - o.Hy, m.X - o.Hx) - o.A);
            var all = new List<Seg>();
            foreach (double u in Along)
            {
                double a = o.A + by * u, x = o.Hx - m.Face * 0.7 * u, y = Geo.Lerp(o.Hy, 1.35, u * 0.6);
                all.Add(new Seg(x, y, x + Math.Cos(a) * Rules.Blade, y + Math.Sin(a) * Rules.Blade));
            }
            return all;
        }

        /// <summary>Where to aim the shield so that it meets most of the ways their blade could come.</summary>
        Aim? CoverUp(Sight o)
        {
            var m = me;
            const double h = Rules.ShieldHalf, far = Rules.ShieldOut + 0.05;
            var theirs = Soon(o);
            theirs.AddRange(Swings(o));
            var best = new Aim { Score = double.MinValue };
            for (double g = -55; g <= 70; g += 12.5)
            {
                double x = Math.Cos(g * Math.PI / 180) * m.Face, y = Math.Sin(g * Math.PI / 180), cx = m.Sx + x * far, cy = m.Sy + y * far, score = Rnd() * 0.2;
                var line = new Seg(cx + y * h, cy - x * h, cx - y * h, cy + x * h);
                foreach (var b in theirs) if (Geo.Cross(line, b)) score++;
                if (score > best.Score) best = new Aim { Score = score, X = m.Sx + x * 1.3, Y = m.Sy + y * 1.3 };
            }
            return best.Score > 0.5 ? best : (Aim?)null;
        }

        /// <summary>Tries a fan of blade positions and takes the one that meets theirs nearest my hilt, with the least turning.</summary>
        Aim? Block(Sight o, List<Seg> theirs, double effort)
        {
            var m = me;
            double k = m.Face, mine = k > 0 ? m.A : Geo.Turn(Math.PI - m.A);
            var best = new Aim { Score = double.MinValue };
            for (int high = -1; high <= 1; high++)
            {
                double x = m.Sx + k * (0.34 - 0.08 * Math.Max(0, high)), y = m.Sy - 0.18 + 0.48 * Math.Max(0, high) + 0.22 * Math.Min(0, high);
                for (int g = -75; g <= 120; g += 15)
                {
                    double r = g * Math.PI / 180, tx = x + k * Math.Cos(r) * Rules.Blade, ty = y + Math.Sin(r) * Rules.Blade;
                    double score = -effort * Math.Abs(Geo.Turn(r - mine)) - 0.2 * Math.Abs(high - m.Height) + (Math.Abs(g) < 40 ? 0.15 : 0);
                    var line = new Seg(x, y, tx, ty);
                    foreach (var b in theirs) if (Geo.Cross(line, b, out double t, out _)) { score += 2 - 1.2 * t; break; }
                    if (score > best.Score) best = new Aim { Score = score, X = tx + (Rnd() - 0.5) * l.Sloppy * 2, Y = ty + (Rnd() - 0.5) * l.Sloppy * 2, High = high };
                }
            }
            return best.Score > 0.3 ? best : (Aim?)null;
        }

        /// <summary>Picks a target that neither their blade nor their shield is covering. After a parry, only a thrust is quick enough.</summary>
        Plan Choose(Sight o, bool back)
        {
            var m = me;
            var foeLine = Later(o, 0);
            // Good: wins less losses when a bot did nothing else, over 60 fights against the medium one.
            var all = new[]
            {
                new Plan { Y = 1.62, Thrust = true, Good = 0.2 }, new Plan { Y = 1.28, Thrust = true, Good = 0.2 }, new Plan { Y = 0.98, Thrust = true, Good = 0.28 }, new Plan { Y = 0.72, Thrust = true, Good = 0.02 },
                new Plan { Y = 1.6, Good = -0.23 }, new Plan { Y = o.Hy, Near = true, Good = 0.38 }, new Plan { Y = 0.7, Good = -0.13 }, new Plan { Y = 0.45, Good = -0.33 },
                new Plan { Y = o.Hy, Up = true, Near = true, Good = -0.32 }, new Plan { Y = 1.0, Up = true, Good = -0.37 },
            };
            Plan best = null;
            double most = double.MinValue;
            for (int n = 0; n < (back ? 4 : all.Length); n++)
            {
                var p = all[n];
                bool open = !Geo.Cross(new Seg(m.Hx, m.Hy, o.X, p.Y), foeLine)
                    && !(o.Boarded && !p.Near && Geo.Cross(new Seg(m.Sx, p.Thrust ? m.Sy - 0.1 : p.Y + 0.5, o.X, p.Y), o.Board));
                double score = Rnd() + (open ? l.Open * (o.Boarded ? 2 : 1) : 0) + l.Wise * p.Good;
                if (score <= most) continue;
                most = score; best = p;
                p.Y += (Rnd() - 0.5) * l.Sloppy * 2;
            }
            return best;
        }
    }
}
