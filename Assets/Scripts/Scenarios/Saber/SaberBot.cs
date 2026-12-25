using System;
using System.Collections.Generic;
using Pad = Fighting.Pad;

namespace Saber
{
    /// <summary>The computer's duelist. It only presses buttons, and sees what the other one does a moment late.</summary>
    public class Bot
    {
        struct Look { public St St; public int Cut, F, Since, Level; public bool Open; }

        readonly int late, idle, mash;
        readonly double block, parry, nimble, punish, combo;
        readonly Queue<int> plan = new Queue<int>();
        readonly Queue<Look> seen = new Queue<Look>();
        readonly Random luck;
        int answered = -1, pressed = -1, circle = Pad.U;
        bool staysUp;

        /// <summary>skill: 0 = easy, 1 = hard.</summary>
        public Bot(float skill, int seed)
        {
            luck = new Random(seed);
            double By(double easy, double hard) => easy + (hard - easy) * skill;
            late = (int)By(24, 11);     // frames it takes to notice anything
            idle = (int)By(40, 9);      // how long it dawdles between ideas
            mash = (int)By(14, 7);      // frames between presses in a blade lock
            block = By(0.55, 0.93);
            parry = By(0.03, 0.26);
            nimble = By(0.1, 0.5);
            punish = By(0.35, 0.97);
            combo = By(0.35, 0.95);
        }

        bool Yes(double p) => luck.NextDouble() < p;
        void Hold(int mask, int frames) { for (int i = 0; i < frames; i++) plan.Enqueue(mask); }
        void Tap(int button, int with = 0) { Hold(with | button, 2); Hold(with, 1); }
        /// <summary>Hand up, then a direction: towards the other one pushes, away pulls, up lifts, down slams.</summary>
        void Force(int way) { Hold(Pad.Special, 2); Hold(Pad.Special | way << Pad.AimBy, 3); }
        /// <summary>Pull them in, and most likely cut.</summary>
        void Pull(int back) { Force(back); if (Yes(punish)) { Hold(0, Sim.PushTotal - 9); Tap(Pad.Light); } }
        /// <summary>Up into the air, and most likely a heavy that gets there as they come down.</summary>
        void Lift() { Force(Pad.U); if (Yes(punish)) { Hold(0, Sim.PushTotal - 9); Tap(Pad.Heavy); } }
        void AnyForce(int toward, int back)
        {
            double r = luck.NextDouble();
            if (r < 0.4) Pull(back); else if (r < 0.68) Lift(); else if (r < 0.88) Force(Pad.D); else Force(toward);
        }
        void Storm() => Tap(Pad.Light | Pad.Heavy);
        /// <summary>Guard up, then the Force: the blade is thrown.</summary>
        void Toss() { Hold(Pad.Weave, 3); Hold(Pad.Weave | Pad.Special, 3); }
        /// <summary>A guard before there is anything to hold off: mostly mid.</summary>
        int Stance() { double r = luck.NextDouble(); return Pad.Weave | (r < 0.2 ? Pad.U : r < 0.4 ? Pad.D : 0); }
        /// <summary>The guard that suits a cut, if it thinks of it.</summary>
        int Against(int cut) => Pad.Weave | (cut == (int)Cut.Sweep ? Pad.D : Move.All[cut].Heavy && Yes(block * 0.6) ? Pad.U : 0);
        /// <summary>Frames a thrown blade is in the air before it gets there.</summary>
        static int Flight(float gap)
        {
            float to = gap - 0.7f - Sim.TossReach;
            int t = 0;
            while (to > 0f && t < Sim.TossTime) to -= Sim.TossSpeed(++t) / 60f;
            return t;
        }
        int Next() => plan.Count > 0 ? plan.Dequeue() : 0;

        public int Think(Sim s, int i)
        {
            Fighter me = s.P[i], o = s.P[1 - i];
            seen.Enqueue(new Look { St = o.St, Cut = o.Cut, F = o.F, Since = s.Tick - o.F, Level = o.Guarding ? o.Level : 0, Open = o.St == St.Stagger && o.Dur - o.F > 12 });
            if (seen.Count > late) seen.Dequeue();
            if (s.Finisher >= 0 || me.St == St.Unleash) { plan.Clear(); return 0; }
            if (s.Over || s.Stop > 0) return s.Over ? 0 : plan.Count > 0 ? plan.Peek() : 0;
            if (s.Locked)
            {
                plan.Clear();
                return s.LockT % mash < 2 && Yes(0.9) ? Pad.Light : 0;
            }

            var v = seen.Peek();
            int toward = i == 0 ? Pad.R : Pad.L, back = toward ^ 3;
            float gap = s.Gap;
            bool free = me.St == St.Ready || me.St == St.Guard;
            // Hard mode: no dodging on one knee, no Force without the off arm.
            double sidestep = me.Lame ? 0.0 : nimble;
            bool force = me.Force >= Sim.PushCost && !me.NoOffArm;

            // Carry on with a string of cuts, deciding once for each that lands.
            if (me.St == St.Attack && me.Met > 0 && me.F > me.Move.Startup + 1 && pressed != s.Tick - me.F)
            {
                pressed = s.Tick - me.F;
                plan.Clear();
                if (me.Met == 1 && me.Meter >= Sim.Full && Yes(combo)) { Hold(0, 1); Storm(); return Next(); }
                if (Yes(me.Met == 1 ? combo : combo * 0.55)) { Hold(0, 1); Tap(me.Cut != (int)Cut.Backhand || Yes(0.5) ? Pad.Light : Yes(0.5) ? Pad.Heavy : Pad.Throw); }
            }

            if (me.St == St.Tripped && me.F <= me.Dur - Sim.Rise) // up again, most likely behind a guard
            {
                plan.Clear();
                if (me.F == me.Dur - Sim.Rise && Yes(block)) Hold(Pad.Weave, Sim.Rise + 14);
                return 0;
            }

            // Something is coming: one answer to each attack.
            bool low = v.St == St.Attack && v.Cut == (int)Cut.Sweep;
            bool coming = v.St == St.Attack && gap < (v.Cut >= (int)Cut.Lunge && !low ? 4.6f : 2.7f) || Sim.Forces(v.St) && v.F < Sim.PushAt || v.St == St.Unleash && v.F < Sim.RushTo;
            bool thrown = v.St == St.Toss && o.St == St.Toss && o.Aloft != 2 && gap < 6.2f;
            if (s.Star == 1 - i) { plan.Clear(); return me.Holds(Pad.Weave) ? Pad.Weave : 0; } // frozen: decide when it lets go
            if (coming && v.St == St.Unleash)
            {
                if (answered == v.Since) return Next();
                answered = v.Since;
                plan.Clear();
                if (me.St == St.Attack) return 0;
                int wait = (int)(Math.Max(0f, gap - 1.9f) / 13f * 60f) + 4;
                double what = luck.NextDouble();
                if (what < parry) { Hold(0, Math.Max(0, wait - 5)); Hold(Pad.Weave, 16); }
                else if (what < parry + sidestep) { Hold(0, Math.Max(0, wait - 7)); Tap(Pad.Dash, circle); Hold(0, 14); if (Yes(punish)) Tap(Pad.Light); }
                else if (Yes(block)) Hold(Pad.Weave, 30);
                return Next();
            }
            if (thrown && answered != v.Since && me.St != St.Attack && me.St != St.Toss && !me.Forcing)
            {
                answered = v.Since;
                plan.Clear();
                int left = Sim.TossAt + Flight(gap) - v.F - late;
                if (left > 3 && Yes(parry)) { Hold(0, Math.Max(0, left - 5)); Hold(Pad.Weave, 14); }
                else if (left > 1 && Yes(sidestep * 0.7)) { Hold(0, Math.Max(0, left - 7)); Tap(Pad.Dash, toward | circle); Hold(0, 13); if (Yes(punish)) Tap(Pad.Light); } // and in, while they have nothing to hold it off with
                else if (Yes(block)) Hold(Pad.Weave, Math.Max(4, left) + 14);
                else Hold(0, 8);
                return Next();
            }
            if (coming && answered != v.Since && me.St != St.Attack && !me.Forcing)
            {
                answered = v.Since;
                plan.Clear();
                bool push = v.St != St.Attack, straight = !push && !low && v.Cut >= (int)Cut.Lunge;
                int left = (push ? Sim.PushAt : Move.All[v.Cut].Startup) - v.F - late; // frames until it lands
                if (left > 3 && Yes(parry)) { Hold(0, Math.Max(0, left - 5)); Hold(Pad.Weave, 14); }
                else if ((straight || push) && left > 1 && Yes(sidestep)) { Hold(0, Math.Max(0, left - 8)); Tap(Pad.Dash, Yes(0.5) ? Pad.U : Pad.D); Hold(0, 12); if (Yes(punish)) Tap(Pad.Light); }
                else if (low && left > 1 && !me.Lame && Yes(sidestep + 0.2)) { Hold(0, Math.Max(0, left - 8)); Tap(Pad.Dash, back); Hold(0, 12); if (Yes(punish)) Tap(Pad.Light); }
                else if (Yes(push ? block * 0.3 : low ? block * 0.5 : block)) Hold(push ? Pad.Weave : Against(v.Cut), Math.Max(4, left) + 16);
                else Hold(0, 8);
                return Next();
            }
            if (me.St == St.Blocked && plan.Count == 0) // more may follow: keep it up
            {
                if (me.F == 1) staysUp = Yes(block);
                if (staysUp && me.F >= me.Dur - 2) Hold(Pad.Weave, 16);
                return staysUp ? Pad.Weave : 0;
            }
            if (plan.Count > 0) return Next();
            if (!free) return 0;

            if (v.St == St.Lofted && o.St == St.Lofted) { Hold(0, 4); return Next(); }
            if (v.St == St.Tripped && v.F + late < 40) { Hold(gap < 1.9f ? back : Yes(0.5) ? circle : 0, 8); return Next(); } // nothing to hit down there

            if (o.St == St.Toss && o.Aloft != 0 && v.St == St.Toss && Yes(punish * 0.12)) // empty hands
            {
                if (gap > (me.Lame ? 2.2f : 3.8f)) Hold(toward, 6); else Tap(Pad.Light);
                return Next();
            }

            // Make them pay for being open.
            bool whiffed = v.St == St.Attack && v.F > Move.All[v.Cut].Startup + Move.All[v.Cut].Active && gap < 2.4f && o.St == St.Attack;
            if ((v.Open && o.St == St.Stagger || whiffed || v.St == St.Reach && o.St == St.Reach) && Yes(punish * 0.4))
            {
                if (gap > (me.Lame ? 2.2f : 3.9f)) Hold(toward, 6);
                else Tap(v.Open && o.Dur - o.F > 32 && Yes(0.45) ? Pad.Heavy : Pad.Light);
                return Next();
            }

            if (me.Meter >= Sim.Full && gap < 4f && (!o.Guarding || o.Guard < 60f) && Yes(o.St == St.Ready ? 0.12 : 0.4)) { Storm(); return Next(); }

            double r = luck.NextDouble();
            if (gap > 3.9f)
            {
                if (r < 0.62) Hold(toward | (Yes(0.4) ? circle : 0), 16);
                else if (r < 0.78) Hold(circle, 20);
                else if (r < 0.87 && !me.Lame) Tap(Pad.Heavy);
                else if (force && gap < 5.3f) { if (Yes(0.7)) Toss(); else AnyForce(toward, back); }
                else Hold(0, 10);
            }
            else if (gap > 2.35f)
            {
                if (r < 0.34 || me.Lame && r < 0.62) Hold(toward, 8); // nothing it has reaches that far
                else if (r < 0.56) Hold(circle | (Yes(0.3) ? toward : 0), 22);
                else if (r < 0.7 && !me.Lame) Tap(Pad.Light);
                else if (r < 0.77 && !me.Lame) Tap(Pad.Heavy);
                else if (r < 0.88 && force) { if (Yes(0.55)) Toss(); else AnyForce(toward, back); }
                else if (r < 0.93) Hold(back, 12);
                else Hold(Pad.Weave, 16);
            }
            else if (v.St == St.Guard && r < 0.28) Tap(v.Level < 0 ? Pad.Heavy : Pad.Throw); // over it, or under it
            else if (o.Guarding && force && r < 0.38) Force(toward);
            else if (r < 0.46) Tap(Pad.Light);
            else if (r < 0.57) Tap(Pad.Heavy);
            else if (r < 0.65) Tap(Pad.Throw);
            else if (r < 0.8) Hold(Stance(), 26);
            else if (r < 0.88) Hold(circle, 14);
            else if (r < 0.93 && !me.Lame) Tap(Pad.Dash, Yes(0.5) ? back : circle);
            else Hold(back, 12);
            if (Yes(0.25)) circle ^= Pad.U | Pad.D;
            Hold(gap < 3f && Yes(block * 0.8) ? Stance() : Yes(0.5) ? circle : 0, luck.Next(idle + 1));
            return Next();
        }
    }
}
