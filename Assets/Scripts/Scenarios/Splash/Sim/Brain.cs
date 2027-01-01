using System.Collections.Generic;
using UnityEngine;

namespace Splash.Sim
{
    /// <summary>The bot. It only presses buttons, and only sees what the other one does a moment late.</summary>
    public sealed class Brain
    {
        struct Look { public Act Act; public Move Move; public int F, Part; public float Y; }

        readonly System.Random dice;
        readonly float skill;
        readonly int late, idle;
        readonly float guards, sharp, follows, punishes, catches;
        readonly Queue<int> plan = new Queue<int>();
        readonly Queue<Look> seen = new Queue<Look>();
        int decided = -1, answered = -1, flight; // flight: what it does about being in the air. 0 nothing yet, below: it lets itself fall, above: so many steps to go

        /// <param name="skill">0 to 1.</param>
        public Brain(float skill, int seed)
        {
            dice = new System.Random(seed);
            this.skill = skill = Mathf.Clamp01(skill);
            late = Mathf.RoundToInt(Mathf.Lerp(24f, 11f, skill));
            idle = Mathf.RoundToInt(Mathf.Lerp(34f, 4f, skill));
            guards = Mathf.Lerp(0.3f, 0.86f, skill);
            sharp = Mathf.Lerp(0f, 0.3f, skill);
            follows = Mathf.Lerp(0.25f, 0.95f, skill);
            punishes = Mathf.Lerp(0.2f, 0.92f, skill);
            catches = Mathf.Lerp(0.15f, 0.8f, skill);
        }

        bool Yes(float p) => dice.NextDouble() < p;
        void Hold(int keys, int steps) { for (int i = 0; i < steps; i++) plan.Enqueue(keys); }
        void Tap(int key, int with = 0) { Hold(key | with, 2); Hold(with, 1); }

        public int Think(Game g, int i)
        {
            Fighter me = g.P[i], o = g.P[1 - i];
            seen.Enqueue(new Look { Act = o.Act, Move = o.Move, F = o.F, Part = o.Part, Y = o.Y });
            if (seen.Count > late) seen.Dequeue();
            if (g.Over) return 0;
            var v = seen.Peek();
            int to = o.X > me.X ? Keys.Right : Keys.Left, away = to ^ 3;
            float gap = Mathf.Abs(o.X - me.X);
            // The panels give them all the time in the world to get their guard up
            if (g.Cut > 0 && g.CutBy != i) { plan.Clear(); return g.Cut < 30 && decided != -7 && Yes(guards * 0.2f) || decided == -7 ? Block() : 0; }
            if (decided == -7 && g.Cut == 0) decided = -1;
            if (me.Catches)
            {
                // Now or a little later, so that nobody can count on it. Mostly away from them, sometimes over their head
                if (flight == 0) { plan.Clear(); flight = Yes(catches) ? 1 + dice.Next(1, 9) : -1; }
                else if (flight > 1 && --flight == 1) Tap(Keys.Dash, Yes(0.7f) ? away : Yes(0.5f) ? to : 0);
                return Now();
            }
            flight = 0;
            if (me.Helpless || me.Act == Act.Down || me.Act == Act.Recover) { plan.Clear(); return 0; }

            // A blow has landed: what next? Decided once for each.
            if (me.Act == Act.Attack && me.Touch > 0)
            {
                int now = me.Used << 2 | me.Touch;
                if (decided != now)
                {
                    decided = now;
                    plan.Clear();
                    if (me.Move == Move.Hail) Hold(Keys.Hail, Yes(follows) ? 44 : 8);
                    int next = Follow(me, o);
                    if (next != 0 && Yes(follows)) { if (me.Move != Move.Hail) Hold(0, 3); Tap(next); }
                }
                return Now();
            }
            if (plan.Count > 0) return Now();
            if (me.Act == Act.Jump)
            {
                if (me.VY > 2f && gap < Rules.DropReach + 20f && Yes(0.4f)) Tap(Keys.Crescent);
                return Now();
            }
            if (me.Act != Act.Free && me.Act != Act.Guard) return 0;

            // Gone: they come from behind, so the guard has to go up now
            if (v.Act == Act.Attack && v.Move == Move.Vanish && v.Part == 0 && v.F >= Rules.VanishGone)
            {
                if (answered != 1) { answered = 1; if (Yes(guards)) { Hold(0, 1); Hold(Keys.Down, 26); } else Hold(0, 12); }
                return Now();
            }
            if (v.Act != Act.Attack) answered = -1;
            bool comes = v.Act == Act.Attack && gap < 520f && !(v.Part == 1);
            if (comes && answered != (int)v.Move + 10)
            {
                answered = (int)v.Move + 10;
                if (Yes(guards)) { Hold(Keys.Down, v.Move == Move.Hail ? 26 : 16); return Now(); }
                if (me.Meter >= Rules.VanishCost && Yes(0.3f * skill)) { Tap(Keys.Vanish); return Now(); }
            }
            else if (comes && me.Act == Act.Guard && Yes(0.9f)) return Keys.Down;
            if (o.Act == Act.Attack && o.F == 9 && o.Move == Move.Crescent && gap < 480f && Yes(sharp)) { Hold(0, 3); Hold(Keys.Down, 8); return Now(); }

            // They have missed, or their guard is down: that's the moment
            bool open = v.Act == Act.Broken || v.Act == Act.Attack && v.Part == 1 || v.Act == Act.Attack && v.Move == Move.Crescent && v.F > Rules.CrescentAt + 4;
            if (open && gap < 520f && Yes(punishes))
            {
                if (me.Meter >= Rules.SplashCost && Yes(0.7f)) Tap(Keys.Splash);
                else if (gap > 430f) { Tap(Keys.Dash, to); Tap(Keys.Hail); }
                else Tap(v.Act == Act.Broken && Yes(0.5f) ? Keys.Crescent : Keys.Hail);
                return Now();
            }
            if (v.Y < -120f && gap < 260f && o.VY > 0f && Yes(0.5f * punishes)) { Tap(Keys.Riser); return Now(); }

            float r = (float)dice.NextDouble();
            if (o.Act == Act.Down || o.Act == Act.Rise)
            {
                if (r < 0.4f) Hold(gap > 380f ? to : 0, 10); else if (r < 0.6f) Hold(away, 8); else Hold(0, 8);
            }
            else if (gap > 560f)
            {
                if (r < 0.5f) Hold(to, 16); else if (r < 0.72f) Tap(Keys.Dash, to); else if (r < 0.8f) Hold(to | Keys.Up, 4);
                else if (r < 0.86f && me.Meter >= Rules.VanishCost * 2f) Tap(Keys.Vanish); else Hold(0, 12);
            }
            else if (gap > 420f)
            {
                if (r < 0.26f) Hold(to, 9); else if (r < 0.42f) Hold(away, 10); else if (r < 0.56f) Tap(Keys.Crescent); else if (r < 0.68f) Tap(Keys.Hail);
                else if (r < 0.78f) Hold(to | Keys.Up, 4); else if (r < 0.86f) Tap(Keys.Dash, to); else if (r < 0.92f) Hold(Keys.Down, 14); else Hold(0, 6);
            }
            else
            {
                if (r < 0.36f) Tap(Keys.Hail); else if (r < 0.5f) Tap(Keys.Crescent); else if (r < 0.56f) Tap(Keys.Riser); else if (r < 0.7f) Hold(Keys.Down, 16);
                else if (r < 0.82f) Tap(Keys.Dash, away); else if (r < 0.9f) Hold(away, 10); else if (me.Meter >= Rules.VanishCost && Yes(skill)) Tap(Keys.Vanish); else Hold(0, 5);
            }
            Hold(0, (int)(dice.NextDouble() * idle));
            return Now();
        }

        int Block() { decided = -7; return Keys.Down; }
        int Now() => plan.Count > 0 ? plan.Dequeue() : 0;

        /// <summary>What goes on from the move that has just landed.</summary>
        int Follow(Fighter me, Fighter o)
        {
            bool on = me.Touch == 2, rich = me.Meter >= Rules.SplashCost;
            switch (me.Move)
            {
                case Move.Hail: return on || Yes(0.4f) ? Keys.Crescent : 0;
                case Move.Crescent: return on ? rich && Yes(0.5f) ? Keys.Splash : Keys.Riser : me.Meter >= Rules.VanishCost && Yes(0.25f) ? Keys.Vanish : 0;
                case Move.Riser: return !on ? 0 : rich ? Keys.Splash : me.Meter >= Rules.VanishCost && Yes(0.75f) ? Keys.Vanish : Keys.Crescent;
                case Move.Drop: return on && o.Act == Act.Hurt ? Keys.Hail : 0;
                default: return 0;
            }
        }
    }
}
