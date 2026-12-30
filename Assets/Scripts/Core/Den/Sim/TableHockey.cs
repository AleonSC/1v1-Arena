using System;
using System.Collections.Generic;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Air hockey without its looks: a puck on a cushion of air, two mallets, and first to seven. Metres and seconds, on the same table as Pool.cs:
    /// x along it, y across. Side 0 plays from where x is below 0. Who's at it is in HockeyTable.cs.
    /// </summary>
    public sealed class TableHockey
    {
        /// <summary>Half the ice, how big the puck and the mallets are, half a goal, and how round the corners are.</summary>
        public const double Long = 1.036, Wide = 0.541, Puck = 0.038, Mallet = 0.049, Goal = 0.18, Corner = 0.11;
        /// <summary>The fastest that a puck and a hand ever get.</summary>
        public const double Fast = 4.4, Hand = 6.5;
        public const int To = 7;
        /// <summary>So long after a goal the puck lies there again.</summary>
        public const double Wait = 1.1;
        const double Step = 1.0 / 600.0;

        public struct Disc { public double X, Y, Vx, Vy; }
        /// <summary>A mallet, and where the hand that holds it wants to be.</summary>
        public struct Held { public double X, Y, Vx, Vy, Tx, Ty, Most; }
        public enum Noise : byte { Hit, Wall, Goal }
        public struct Heard { public Noise What; public float Hard; }

        public Disc At;
        public readonly Held[] Hands = new Held[2];
        public readonly int[] Score = new int[2];
        /// <summary>Who has won, or -1. By: who scored last. Next: who gets the puck after that.</summary>
        public int Winner = -1, By, Next;
        /// <summary>The puck is in a goal, and for how long it still is.</summary>
        public bool Gone;
        public double Left;
        /// <summary>Nobody is on the other side: then nobody wins either.</summary>
        public bool Practice;

        readonly System.Random dice;
        double rest, still;

        public TableHockey(int? seed = null) { dice = seed.HasValue ? new System.Random(seed.Value) : new System.Random(); Start(0); }

        static double Clamp(double x, double a, double b) => x < a ? a : x > b ? b : x;
        static double Size(double x, double y) => Math.Sqrt(x * x + y * y);
        /// <summary>Which way is out of the table on that side: -1 or 1.</summary>
        public static int Out(int side) => side == 0 ? -1 : 1;

        public void Start(int who)
        {
            Score[0] = Score[1] = 0; Winner = -1; By = 0; rest = 0;
            for (int i = 0; i < 2; i++) { Hands[i] = new Held { X = Out(i) * 0.8, Tx = Out(i) * 0.8, Most = Hand }; minds[i] = new Mind(); }
            Serve(who);
        }

        /// <summary>The puck lies before that side.</summary>
        public void Serve(int side) { At = new Disc { X = Out(side) * 0.3 }; Gone = false; Next = side; still = 0; }

        /// <summary>There's none on the ice for a moment, and then that side has it.</summary>
        public void Hold(int side, double wait) { Gone = true; Next = side; Left = wait; At = new Disc { X = Out(side) * (Long + Puck) }; }

        /// <summary>Where that side's hand wants to be. Nobody reaches over the middle.</summary>
        public void Aim(int side, double x, double y)
        {
            int s = Out(side);
            Hands[side].Tx = s * Clamp(s * x, Mallet, Long - Mallet);
            Hands[side].Ty = Clamp(y, Mallet - Wide, Wide - Mallet);
        }

        /// <summary>Goes on by so much time. decides: goals count here, and the puck comes back. Otherwise it waits in there until we're told.</summary>
        public void Run(double dt, List<Heard> heard, bool decides = true)
        {
            for (rest += Math.Min(dt, 0.25); rest >= Step; rest -= Step) One(Step, heard, decides);
        }

        void One(double h, List<Heard> heard, bool decides)
        {
            for (int i = 0; i < 2; i++)
            {
                ref var m = ref Hands[i];
                double vx = (m.Tx - m.X) * 45, vy = (m.Ty - m.Y) * 45, v = Size(vx, vy), k = v > m.Most ? m.Most / v : 1;
                m.Vx = vx * k; m.Vy = vy * k; m.X += m.Vx * h; m.Y += m.Vy * h;
            }
            if (Winner >= 0) return;
            if (Gone) { Left -= h; if (Left <= 0 && decides) Serve(Next); return; }

            double slow = Math.Exp(-0.22 * h), fast = Size(At.Vx, At.Vy) * slow;
            if (fast > Fast) slow *= Fast / fast;
            At.Vx *= slow; At.Vy *= slow; At.X += At.Vx * h; At.Y += At.Vy * h;
            // The air never lets it lie at the edge or on the middle line.
            still = fast < 0.05 ? still + h : 0;
            if (decides && still > 1.2 && Off(0) > 0.2 && Off(1) > 0.2)
            {
                if (Math.Abs(At.X) < 0.06) At.Vx += dice.NextDouble() < 0.5 ? -0.25 : 0.25;
                else if (Math.Abs(At.X) > Long - 0.2) At.Vx -= Math.Sign(At.X) * 0.2;
                if (Math.Abs(At.Y) > Wide - 0.15) At.Vy -= Math.Sign(At.Y) * 0.2;
                still = 0;
            }
            for (int i = 0; i < 2; i++)
            {
                ref var m = ref Hands[i];
                double dx = At.X - m.X, dy = At.Y - m.Y, d = Math.Max(Size(dx, dy), 1e-6), r = Puck + Mallet;
                if (d >= r) continue;
                double nx = dx / d, ny = dy / d, n = (At.Vx - m.Vx) * nx + (At.Vy - m.Vy) * ny;
                At.X = m.X + nx * r; At.Y = m.Y + ny * r;
                if (n >= 0) continue;
                At.Vx -= 1.8 * n * nx; At.Vy -= 1.8 * n * ny;
                if (n < -0.2) heard?.Add(new Heard { What = Noise.Hit, Hard = (float)-n });
            }
            Walls(heard, decides);
            // Caught between a hand and the wall: the hand gives way.
            for (int i = 0; i < 2; i++)
            {
                ref var m = ref Hands[i];
                double dx = m.X - At.X, dy = m.Y - At.Y, d = Math.Max(Size(dx, dy), 1e-6), r = Puck + Mallet;
                if (d < r - 1e-5) { m.X = At.X + dx / d * r; m.Y = At.Y + dy / d * r; }
            }
        }

        double Off(int hand) => Size(Hands[hand].X - At.X, Hands[hand].Y - At.Y);

        void Walls(List<Heard> heard, bool decides)
        {
            int sx = At.X < 0 ? -1 : 1, sy = At.Y < 0 ? -1 : 1;
            double ax = Math.Abs(At.X), ay = Math.Abs(At.Y);
            if (ax > Long - Puck && ay < Goal) // in the mouth of the goal
            {
                if (ax > Long + Puck * 0.4)
                {
                    if (!decides) { At = new Disc { X = sx * (Long + Puck * 0.4), Y = At.Y }; return; }
                    By = At.X > 0 ? 0 : 1; Next = 1 - By; Score[By]++; Gone = true; Left = Wait;
                    heard?.Add(new Heard { What = Noise.Goal, Hard = 3f });
                    if (Score[By] >= To && !Practice) Winner = By;
                    return;
                }
                double ex = ax - Long, ey = ay - Goal, e = Size(ex, ey);
                if (ax >= Long) { if (ay > Goal - Puck) Bounce(0, -sy, ay - Goal + Puck, heard); }
                else if (e < Puck) Bounce(sx * ex / e, sy * ey / e, Puck - e, heard);
                return;
            }
            double cx = ax - (Long - Corner), cy = ay - (Wide - Corner);
            if (cx > 0 && cy > 0)
            {
                double d = Size(cx, cy), r = Corner - Puck;
                if (d > r) Bounce(-sx * cx / d, -sy * cy / d, d - r, heard);
                return;
            }
            if (ax > Long - Puck) Bounce(-sx, 0, ax - Long + Puck, heard);
            if (ay > Wide - Puck) Bounce(0, -sy, ay - Wide + Puck, heard);
        }

        void Bounce(double nx, double ny, double deep, List<Heard> heard)
        {
            At.X += nx * deep; At.Y += ny * deep;
            double n = At.Vx * nx + At.Vy * ny;
            if (n >= 0) return;
            At.Vx -= 1.88 * n * nx; At.Vy -= 1.88 * n * ny;
            if (n < -0.2) heard?.Add(new Heard { What = Noise.Wall, Hard = (float)-n });
        }

        // ------------------------------------------------------------------ somebody to play against

        sealed class Mind { public double Clock, Late, Slip, AtY, Wide; public bool Aims, Saw; public int Go, Rest; }
        readonly Mind[] minds = { new Mind(), new Mind() };

        /// <summary>Moves that side's hand the way somebody with that much skill (0 to 1) would.</summary>
        public void Think(int side, double dt, double skill)
        {
            var mind = minds[side];
            ref var m = ref Hands[side];
            int s = Out(side);
            double every = 0.13 - 0.09 * skill;
            mind.Clock -= dt;
            if (mind.Clock > 0) return;
            mind.Clock = every;
            double Slips(double q) => (dice.NextDouble() + dice.NextDouble() - 1) * q;
            // As if they always played towards smaller x, from the right.
            double x = At.X * s, y = At.Y, vx = At.Vx * s, vy = At.Vy, mx = m.X * s, tx = 0.90, ty = Clamp(y * 0.4, -0.13, 0.13);
            m.Most = 1.4 + 1.8 * skill;
            if (Gone) { mind.Aims = mind.Saw = false; mind.Go = mind.Rest = 0; Aim(side, s * tx, 0); return; }
            if (vx > 1.5 && x < 0.86)
            {
                // It's coming: where does it cross? Seen a moment late, and not quite right.
                mind.Aims = false; mind.Go = 0;
                if (!mind.Saw) { mind.Saw = true; mind.Late = 0.40 - 0.34 * skill; mind.Slip = Slips(0.66 - 0.60 * skill) * Math.Min(1.3, vx / 2.4); }
                mind.Late -= every;
                if (mind.Late > 0) return;
                double t = (0.90 - x) / vx, w = Wide - Puck, q = (y + vy * t + w) % (4 * w);
                if (q < 0) q += 4 * w;
                if (q > 2 * w) q = 4 * w - q;
                ty = Clamp(q - w, -0.26, 0.26) + mind.Slip;
            }
            else
            {
                mind.Saw = false;
                if (x > -0.01 && x < 0.96 && vx > -1.2 && vx <= 1.5)
                {
                    // It lies there: get behind it, then through it.
                    double soon = mx > x ? Clamp((mx - x) / 4, 0.02, 0.12) : 0.02, px = x + vx * soon, py = Clamp(y + vy * soon, Puck - Wide, Wide - Puck);
                    if (mind.Rest > 0) mind.Rest--;
                    else if (mx < px + 0.03)
                    {
                        // Round it, not through it.
                        bool clear = Math.Abs(m.Y - py) > Puck + Mallet + 0.015;
                        mind.Go = 0;
                        tx = clear ? Math.Min(Long, px + 0.22) : mx - 0.02; ty = clear ? m.Y : py + (py > 0 ? -1 : 1) * 0.16;
                        m.Most = 2 + skill;
                    }
                    else
                    {
                        if (!mind.Aims) { mind.Aims = true; mind.AtY = (dice.NextDouble() < 0.5 ? 0 : (dice.NextDouble() < 0.5 ? -1 : 1) * 2 * (Wide - Puck)) + Slips(0.40 - 0.30 * skill); }
                        double gx = -Long - px, gy = mind.AtY - py, d = Size(gx, gy), ux = gx / d, uy = gy / d, bx = px - ux * 0.14, by = py - uy * 0.14;
                        if (mind.Go > 0 || Size(mx - bx, m.Y - by) < 0.06)
                        {
                            mind.Go = (mind.Go > 0 ? mind.Go : 4) - 1;
                            tx = px + ux * 0.2; ty = py + uy * 0.2; m.Most = 2.6 + 2.6 * skill;
                            if (mind.Go == 0) { mind.Aims = false; mind.Rest = (int)Math.Ceiling(0.35 / every); }
                        }
                        else { tx = bx; ty = by; m.Most = 2 + 1.4 * skill; }
                    }
                }
                else { mind.Aims = false; mind.Go = mind.Rest = 0; }
            }
            Aim(side, s * tx, ty);
        }
    }
}
