using System;
using System.Collections.Generic;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Foosball without its looks: a ball, eight rods with men on them, and first to five. Metres and seconds, on the same table as Pool.cs: x along it,
    /// y across. Side 0 has its goal where x is below 0, and stands where y is; side 1 is the same, turned round. So everybody has their own goal at
    /// their left. Who's at it is in FoosballTable.cs.
    ///
    /// They say where they want a man (Aim), and on every rod the one who can get there goes. Held back (Hold, pull), the rod nearest to the ball
    /// swings its feet up behind it, and let go it kicks, the harder the longer. With pin the ball stays under a foot, and goes along with it. The
    /// rods in front of their own ball lift their feet by themselves.
    /// </summary>
    public sealed class TableFoosball
    {
        /// <summary>Half the pitch, half a goal, and the ball. Art/Den/pooltable.py has the same.</summary>
        public const double Long = 0.93, Wide = 0.46, Goal = 0.115, Ball = 0.021;
        /// <summary>From one rod to the next, how far a foot is below its rod, and how high the pitch and the rods are over the cloth on the other side.</summary>
        public const double Apart = 0.232, Leg = 0.106;
        public const float Low = -0.100f, High = 0.014f;
        /// <summary>The fastest that the ball and a rod ever get.</summary>
        public const double Fast = 5.5, Hand = 1.9;
        public const int To = 5, Rods = 4;
        /// <summary>So long after a goal the ball is back. How long it may be held under a foot, and how long it takes to draw back all the way.</summary>
        public const double Wait = 1.1, Holds = 4.0, Draws = 0.55;
        const double Step = 1.0 / 600.0;
        const double FootX = 0.013, FootY = 0.019, Front = 0.036; // half a foot, and how far in front of its rod a ball lies that's held there
        const double Catch = 1.25; // how fast a ball can come and still be stopped under a foot
        const double Clears = 0.82; // turned further than that, a foot is over the ball

        /// <summary>The rods from their own goal on: how many men, how far apart those are, and how far it slides either way.</summary>
        public static readonly int[] Men = { 1, 2, 5, 3 };
        public static readonly double[] Between = { 0.0, 0.42, 0.17, 0.28 }, Slides = { 0.16, 0.23, 0.10, 0.16 };
        static readonly double[] places = { -3.5, -2.5, -0.5, 1.5 };

        public struct Disc { public double X, Y, Vx, Vy; }

        /// <summary>One rod: how far it's slid along y, how fast, where to, and how far its feet are swung forward, in radians.</summary>
        public struct Rod { public double Slide, Fast, Goal, Angle; public int Man; }

        /// <summary>What one of them does.</summary>
        public sealed class Team
        {
            public readonly Rod[] Rods = new Rod[TableFoosball.Rods];
            /// <summary>They hold it back, or want the ball under a foot.</summary>
            public bool Pull, Pin;
            /// <summary>The rod that kicks, how far it's drawn, 0 to 1, how hard the last kick was, and how often they've kicked.</summary>
            public int Hand = 2, Kicks;
            public double Charge, Power;
            /// <summary>The feet are on their way through.</summary>
            public bool Swings;
            /// <summary>They've held it for too long, and have to let go of the button first.</summary>
            public bool Spent;
        }

        public enum Noise : byte { Kick, Block, Wall, Trap, Goal }
        public struct Heard { public Noise What; public float Hard; }

        public Disc At;
        public readonly Team[] Teams = { new Team(), new Team() };
        public readonly int[] Score = new int[2];
        /// <summary>Who has won, or -1. By: who touched it last, and after a goal who scored. In: whose goal it's in.</summary>
        public int Winner = -1, By, In;
        /// <summary>It's in a goal, for how much longer, and whether that has been counted.</summary>
        public bool Gone, Counted;
        public double Left;
        /// <summary>Under whose foot it is, or -1, which one that is, and for how long.</summary>
        public int Held = -1, HeldRod, HeldMan;
        public double Stuck;
        /// <summary>Nobody is on the other side: then nobody wins either.</summary>
        public bool Practice;
        /// <summary>Whose rods count at this machine: the others' only stand in the way until we hear better. And who of those touched it since that was last asked, or -1.</summary>
        public readonly bool[] Mine = { true, true };
        public int Touched = -1;
        /// <summary>Here it came off one of the others' men, whose machine hasn't said so yet.</summary>
        public bool Guessed;

        readonly System.Random dice;
        double rest;

        public TableFoosball(int? seed = null) { dice = seed.HasValue ? new System.Random(seed.Value) : new System.Random(); Start(0); }

        static double Clamp(double x, double a, double b) => x < a ? a : x > b ? b : x;
        static double Size(double x, double y) => Math.Sqrt(x * x + y * y);
        static double Toward(double x, double to, double by) => x < to ? Math.Min(to, x + by) : Math.Max(to, x - by);
        /// <summary>Which end is theirs: -1 or 1. They stand on that side of y, too.</summary>
        public static int Out(int side) => side == 0 ? -1 : 1;

        /// <summary>Where along the table a rod is.</summary>
        public static double RodX(int side, int rod) => -Out(side) * places[rod] * Apart;
        /// <summary>How far across the table that man stands while his rod is in the middle.</summary>
        public static double ManY(int rod, int man) => (man - (Men[rod] - 1) / 2.0) * Between[rod];
        public double Man(int side, int rod, int man) => ManY(rod, man) + Teams[side].Rods[rod].Slide;

        public void Start(int who)
        {
            Score[0] = Score[1] = 0; Winner = -1; By = who; rest = 0; Held = -1; Touched = -1;
            for (int s = 0; s < 2; s++)
            {
                var t = Teams[s];
                t.Pull = t.Pin = t.Swings = t.Spent = false; t.Charge = t.Power = 0; t.Hand = 2;
                for (int r = 0; r < Rods; r++) t.Rods[r] = new Rod { Man = Men[r] / 2 };
                minds[s] = new Mind();
            }
            Serve(who);
        }

        /// <summary>The ball lies in front of the middle man of that side.</summary>
        public void Serve(int side) { At = new Disc { X = RodX(side, 2) - Out(side) * Front, Y = 0 }; Gone = Counted = false; By = side; Held = -1; }

        /// <summary>There's none for a moment, and then that side has it.</summary>
        public void Pause(int side, double wait) { Gone = Counted = true; In = side; Left = wait; At = new Disc { X = Out(side) * (Long + 0.05) }; Held = -1; }

        // ------------------------------------------------------------------ what they do

        /// <summary>They want a man there, across the table: on every rod whoever can get there goes, and as long as he can he stays the one.</summary>
        public void Aim(int side, double y)
        {
            y = Clamp(y, -Wide, Wide);
            for (int r = 0; r < Rods; r++)
            {
                ref var rod = ref Teams[side].Rods[r];
                bool holds = Held == side && HeldRod == r;
                if (holds) rod.Man = HeldMan;
                else if (Math.Abs(y - ManY(r, rod.Man)) > Slides[r] + 0.012)
                {
                    double least = double.MaxValue;
                    for (int m = 0; m < Men[r]; m++)
                    {
                        double off = Math.Abs(y - ManY(r, m)), far = Math.Max(0, off - Slides[r]) * 10 + off;
                        if (far < least) { least = far; rod.Man = m; }
                    }
                }
                rod.Goal = Clamp(y - ManY(r, rod.Man), -Slides[r], Slides[r]);
            }
        }

        /// <summary>All their rods, that far to one side: -1 to 1.</summary>
        public void Slide(int side, double by) { for (int r = 0; r < Rods; r++) Teams[side].Rods[r].Goal = Clamp(by, -1, 1) * Slides[r]; }

        /// <summary>The buttons, as they are now.</summary>
        public void Hold(int side, bool pull, bool pin)
        {
            var t = Teams[side];
            t.Pin = pin;
            if (!pin) t.Spent = false;
            if (pull && !t.Pull) { int r = Nearest(side); if (r != t.Hand) t.Swings = false; t.Hand = r; t.Charge = 0; } // a swing goes all the way first
            else if (!pull && t.Pull) Kick(side, t.Hand, t.Charge);
            t.Pull = pull;
        }

        public void Kick(int side, int rod, double power)
        {
            var t = Teams[side];
            t.Hand = rod; t.Power = Clamp(power, 0, 1); t.Swings = true; t.Kicks++; t.Charge = 0;
        }

        /// <summary>The rod of theirs that's nearest to the ball, and rather behind it than past it.</summary>
        public int Nearest(int side)
        {
            if (Held == side) return HeldRod;
            int best = 0; double least = double.MaxValue;
            for (int r = 0; r < Rods; r++)
            {
                double ahead = (At.X - RodX(side, r)) * -Out(side), far = Math.Abs(ahead) + (ahead < -0.09 ? 0.1 : 0);
                if (far < least) { least = far; best = r; }
            }
            return best;
        }

        // ------------------------------------------------------------------ it goes on

        /// <summary>Goes on by so much time.</summary>
        public void Run(double dt, List<Heard> heard)
        {
            for (rest += Math.Min(dt, 0.25); rest >= Step; rest -= Step) One(Step, heard);
        }

        void One(double h, List<Heard> heard)
        {
            for (int s = 0; s < 2; s++) Turn(s, h);
            if (Winner >= 0) return;
            if (Gone) { Left -= h; if (Left <= 0 && Counted && Mine[In]) { Serve(In); Touched = In; } return; }
            Trap(h, heard);
            if (Held >= 0)
            {
                ref var rod = ref Teams[Held].Rods[HeldRod];
                double k = 1 - Math.Exp(-22 * h);
                At.X += (RodX(Held, HeldRod) - Out(Held) * Front - At.X) * k; At.Y += (Man(Held, HeldRod, HeldMan) - At.Y) * k + rod.Fast * h * (1 - k);
                At.Vx = 0; At.Vy = rod.Fast;
                return;
            }
            double fast = Size(At.Vx, At.Vy), slow = fast > 1e-9 ? Math.Max(0, fast - (0.22 + 0.22 * fast) * h) / fast : 0;
            if (fast * slow > Fast) slow = Fast / fast;
            At.Vx *= slow; At.Vy *= slow;
            Bend(fast, h);
            At.X += At.Vx * h; At.Y += At.Vy * h;
            for (int s = 0; s < 2; s++) for (int r = 0; r < Rods; r++) Feet(s, r, heard);
            Walls(heard);
        }

        /// <summary>The pitch isn't quite flat: a ball that would come to rest where nobody gets to it rolls on to where somebody does.</summary>
        void Bend(double fast, double h)
        {
            if (fast < 0.22)
            {
                double at = Math.Round(At.X / Apart - 0.5) + 0.5, off = At.X - Clamp(at, -3.5, 3.5) * Apart;
                if (Math.Abs(off) > 0.062) At.Vx -= Math.Sign(off) * 0.55 * h;
            }
            if (Math.Abs(At.X) > 0.67 && Math.Abs(At.Y) > 0.14) At.Vy -= Math.Sign(At.Y) * 0.60 * h;
        }

        /// <summary>One side's rods slide and turn.</summary>
        void Turn(int side, double h)
        {
            var t = Teams[side];
            if (t.Pull) t.Charge = Math.Min(1, t.Charge + h / Draws);
            for (int r = 0; r < Rods; r++)
            {
                ref var rod = ref t.Rods[r];
                rod.Fast = Clamp((rod.Goal - rod.Slide) * 38, -Hand, Hand);
                rod.Slide += rod.Fast * h;
                if (t.Swings && r == t.Hand)
                {
                    rod.Angle += Spin(t.Power) * h;
                    if (rod.Angle > 1.15) t.Swings = false;
                }
                else if (t.Pull && r == t.Hand) rod.Angle = Toward(rod.Angle, -0.40 - 0.75 * t.Charge, 16 * h);
                else rod.Angle = Toward(rod.Angle, Lifts(side, r) ? 1.35 : 0, 13 * h);
            }
        }

        static double Spin(double power) => 9 + 33 * power;

        /// <summary>That rod is in front of their own ball, which is about to come past, or already does.</summary>
        bool Lifts(int side, int r)
        {
            if (Gone || Winner >= 0 || By != side) return false;
            int way = -Out(side);
            if ((RodX(side, r) - At.X) * way < 0.07) return false;
            var t = Teams[side];
            return Held == side || At.Vx * way > 1.5 || t.Pull && t.Hand != r && Math.Abs(At.X - RodX(side, t.Hand)) < 0.12;
        }

        void Touch(int side) { By = side; if (Mine[side]) Touched = side; else Guessed = true; }

        /// <summary>Under a foot, or no longer.</summary>
        void Trap(double h, List<Heard> heard)
        {
            if (Held >= 0)
            {
                var t = Teams[Held];
                Stuck += h;
                bool late = Stuck > Holds, kicked = t.Swings && t.Hand == HeldRod;
                if (t.Pin && !late && !kicked) return;
                if (!Mine[Held] && !kicked) return; // they'll tell us
                int side = Held;
                Held = -1;
                At.Vx = late ? -Out(side) * 0.3 : 0; At.Vy = t.Rods[HeldRod].Fast * (kicked ? 1 : 0.5);
                if (late) t.Spent = true;
                Touch(side);
                return;
            }
            for (int s = 0; s < 2; s++)
            {
                var t = Teams[s];
                if (!t.Pin || t.Spent || t.Swings || !Mine[s]) continue;
                for (int r = 0; r < Rods; r++)
                {
                    ref var rod = ref t.Rods[r];
                    if (Math.Abs(At.X - RodX(s, r)) > 0.072 || Math.Abs(rod.Angle) > 0.5 && r != t.Hand || Size(At.Vx, At.Vy - rod.Fast) > Catch) continue;
                    for (int m = 0; m < Men[r]; m++)
                    {
                        if (Math.Abs(At.Y - Man(s, r, m)) > 0.042) continue;
                        Held = s; HeldRod = r; HeldMan = m; Stuck = 0; Touch(s);
                        heard?.Add(new Heard { What = Noise.Trap, Hard = 1f });
                        return;
                    }
                }
            }
        }

        void Feet(int side, int r, List<Heard> heard)
        {
            var t = Teams[side];
            ref var rod = ref t.Rods[r];
            bool swings = t.Swings && r == t.Hand;
            if (t.Pull && r == t.Hand && !swings || Math.Abs(rod.Angle) > (swings ? Clears : 0.16)) return;
            int way = -Out(side);
            double fx = RodX(side, r) + way * Leg * Math.Sin(rod.Angle), dx = At.X - fx;
            if (Math.Abs(dx) > FootX + Ball) return;
            double go = swings ? way * Leg * Spin(t.Power) * Math.Cos(rod.Angle) : 0;
            for (int m = 0; m < Men[r]; m++)
            {
                double dy = At.Y - Man(side, r, m), ex = dx - Clamp(dx, -FootX, FootX), ey = dy - Clamp(dy, -FootY, FootY), d = Size(ex, ey);
                if (d >= Ball || Math.Abs(dy) > FootY + Ball) continue;
                double nx, ny;
                if (d > 1e-6) { nx = ex / d; ny = ey / d; } else { nx = swings ? way : dx < 0 ? -1 : 1; ny = 0; d = 0; ex = dx; }
                At.X = fx + Clamp(dx, -FootX, FootX) + nx * Ball; if (ny != 0) At.Y = Man(side, r, m) + Clamp(dy, -FootY, FootY) + ny * Ball;
                if (d == 0) At.X = fx + nx * (FootX + Ball);
                // Its toes are a little round: off the middle of them the ball goes off to that side.
                if (Math.Abs(nx) > 0.7) { ny += 0.34 * Clamp(dy / FootY, -1, 1); double k = Size(nx, ny); nx /= k; ny /= k; }
                double vx = At.Vx - go, vy = At.Vy - rod.Fast, n = vx * nx + vy * ny;
                if (n >= 0) continue;
                // From beside it's only pushed along, and a little to the front: else two men of a rod could knock it to and fro between them for ever.
                bool beside = Math.Abs(ny) > 0.75;
                double back = beside ? 1.05 : swings ? 1.25 : 1.36, side_ = vy * nx - vx * ny; // along the foot
                At.Vx += -back * n * nx + 0.35 * side_ * ny; At.Vy += -back * n * ny - 0.35 * side_ * nx;
                if (beside && Math.Abs(At.Vx) < 0.35) At.Vx += way * 0.12;
                if (n < -0.12) heard?.Add(new Heard { What = swings ? Noise.Kick : Noise.Block, Hard = (float)-n });
                Touch(side);
            }
        }

        void Walls(List<Heard> heard)
        {
            double most = Wide - Ball;
            if (Math.Abs(At.Y) > most)
            {
                int s = Math.Sign(At.Y);
                At.Y = s * most;
                if (At.Vy * s > 0) { if (At.Vy * s > 0.15) heard?.Add(new Heard { What = Noise.Wall, Hard = (float)(At.Vy * s) }); At.Vy *= -0.74; At.Vx *= 0.96; }
            }
            double ax = Math.Abs(At.X), ay = Math.Abs(At.Y);
            if (ax < Long - Ball) return;
            int sx = Math.Sign(At.X), sy = At.Y < 0 ? -1 : 1;
            if (ay >= Goal)
            {
                At.X = sx * (Long - Ball);
                if (At.Vx * sx > 0) { if (At.Vx * sx > 0.15) heard?.Add(new Heard { What = Noise.Wall, Hard = (float)(At.Vx * sx) }); At.Vx *= -0.66; At.Vy *= 0.96; }
                return;
            }
            double px = ax - Long, py = ay - Goal, d = Size(px, py);
            if (d < Ball && px < 0 && d > 1e-9)
            {
                // Off the post.
                double nx = px / d * sx, ny = py / d * sy, n = At.Vx * nx + At.Vy * ny;
                At.X = sx * Long + nx * Ball; At.Y = sy * Goal + ny * Ball;
                if (n < 0) { At.Vx -= 1.6 * n * nx; At.Vy -= 1.6 * n * ny; if (n < -0.15) heard?.Add(new Heard { What = Noise.Wall, Hard = (float)-n }); }
                return;
            }
            if (ax > Long && ay > Goal - Ball) { At.Y = sy * (Goal - Ball); At.Vy = 0; }
            if (ax < Long + Ball) return;
            Gone = true; Counted = false; In = At.X < 0 ? 0 : 1; Left = Wait;
            if (Mine[In]) Count(heard);
        }

        /// <summary>It's in, and that counts.</summary>
        public void Count(List<Heard> heard)
        {
            Counted = true; By = 1 - In; Left = Wait; Touched = In;
            Score[By]++;
            if (!Practice && Score[By] >= To) Winner = By;
            heard?.Add(new Heard { What = Noise.Goal, Hard = 3f });
        }

        // ------------------------------------------------------------------ the bot

        sealed class Mind { public double Next, Y, Off, OffFor, Wants, Pulls, Waits, Lane; public bool Tries; }
        readonly Mind[] minds = { new Mind(), new Mind() };

        double Slips(double by) => (dice.NextDouble() + dice.NextDouble() - 1) * by;

        /// <summary>Plays that side for so long. skill: 0 to 1.</summary>
        public void Think(int side, double dt, double skill)
        {
            var mind = minds[side];
            const double every = 1.0 / 60;
            mind.Next += Math.Min(dt, 0.1);
            for (; mind.Next >= every; mind.Next -= every) Thought(side, mind, every, skill);
        }

        void Thought(int side, Mind mind, double h, double skill)
        {
            var t = Teams[side];
            int way = -Out(side), near = Nearest(side);
            // What it sees is a moment old, and it never puts a man exactly there.
            mind.Y += (At.Y - mind.Y) * (1 - Math.Exp(-h * (3.5 + 4.5 * skill)));
            mind.OffFor -= h;
            if (mind.OffFor <= 0) { mind.OffFor = 0.25 + 0.5 * dice.NextDouble(); mind.Off = Slips(0.100 - 0.065 * skill); }
            if (Gone || Winner >= 0) { Aim(side, mind.Y * 0.5); Hold(side, false, false); mind.Pulls = mind.Waits = 0; mind.Tries = false; return; }

            double fast = Size(At.Vx, At.Vy);
            if (Held == side)
            {
                // Under a foot: to where nobody stands in the way, and through there.
                mind.Waits += h; mind.Wants -= h;
                if (mind.Wants <= 0) { mind.Wants = 0.22 + 0.5 * dice.NextDouble() * (1.4 - skill); mind.Lane = Lane(side, HeldRod, skill); }
                Aim(side, mind.Lane);
                double y = Man(side, HeldRod, HeldMan);
                if (mind.Pulls > 0)
                {
                    // At the last moment to one side, where the others aren't yet.
                    if (mind.Pulls > 0.09 && mind.Pulls - h <= 0.09 && dice.NextDouble() < 0.35 + 0.5 * skill) mind.Lane = Lane(side, HeldRod, skill);
                    mind.Pulls -= h; Hold(side, mind.Pulls > 0, true); return;
                }
                bool ready = Math.Abs(y - mind.Lane) < 0.02 && Open(side, HeldRod, y) > 0.045 - 0.015 * skill || mind.Waits > 1.6;
                if (mind.Waits > 0.55 - 0.25 * skill && ready) mind.Pulls = HeldRod == 3 || dice.NextDouble() < 0.5 ? 0.22 + 0.33 * dice.NextDouble() * (0.4 + 0.6 * skill) : 0.06;
                Hold(side, mind.Pulls > 0, true);
                return;
            }
            mind.Waits = 0;
            double ahead = (At.X - RodX(side, near)) * way;
            bool there = Math.Abs(ahead) < 0.085, comes = At.Vx * way < -1.6;
            if (t.Swings) return;
            if (mind.Pulls > 0)
            {
                // It has drawn back: along with the ball, and then through it.
                mind.Pulls -= h;
                Aim(side, At.Y + mind.Off * 0.35);
                Hold(side, mind.Pulls > 0, false);
                return;
            }
            Aim(side, there && fast < 1.2 ? At.Y + mind.Off * 0.3 : mind.Y + At.Vy * 0.05 * skill + mind.Off);
            if (!there) mind.Tries = false;
            else if (!mind.Tries && !comes) { mind.Tries = true; mind.Wants = dice.NextDouble() < 0.25 + 0.6 * skill ? 1 : 0; }
            if (there && !comes && mind.Wants > 0) Hold(side, false, true);
            else if (there && !comes && fast < 1.0) { mind.Pulls = 0.05 + 0.35 * dice.NextDouble(); Hold(side, true, false); }
            else Hold(side, false, false);
        }

        /// <summary>How far the nearest of the other side's men is from the straight way to the end, from that rod on.</summary>
        double Open(int side, int rod, double y)
        {
            double least = 1; int way = -Out(side);
            for (int r = 0; r < Rods; r++)
            {
                if ((RodX(1 - side, r) - RodX(side, rod)) * way < 0) continue;
                for (int m = 0; m < Men[r]; m++) least = Math.Min(least, Math.Abs(Man(1 - side, r, m) - y));
            }
            return least;
        }

        /// <summary>Where that rod's man would rather have the ball.</summary>
        double Lane(int side, int rod, double skill)
        {
            double mid = ManY(rod, HeldMan), best = 0, most = double.MinValue;
            for (int i = 0; i < 7; i++)
            {
                double y = Clamp(mid + (i / 3.0 - 1) * Slides[rod], mid - Slides[rod], mid + Slides[rod]);
                if (rod == 3) y = Clamp(y, -0.095, 0.095);
                if (Math.Abs(y - mid) > Slides[rod] + 1e-6) y = Clamp(y, mid - Slides[rod], mid + Slides[rod]);
                double good = Math.Min(Open(side, rod, y), 0.08) + (Math.Abs(y) < Goal - Ball ? 0.02 : 0) + Slips(0.05 * (1 - skill) + 0.015);
                if (good > most) { most = good; best = y; }
            }
            return best;
        }
    }
}
