using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sunder.Sim
{
    /// <summary>The computer's fighter. It only presses buttons, and sees what the other one does a moment late.</summary>
    public sealed class Brain
    {
        struct Look { public St St; public int F, Dur, Combo; public float Charge, Gap; public bool Locked; }

        readonly int late, idle, mash;
        readonly float block, parry, dodge, chase, counter, greed, finale;
        readonly Queue<Look> seen = new Queue<Look>();
        readonly Queue<int> plan = new Queue<int>();
        readonly System.Random luck;
        int wait, drift = Btn.R, driftLeft, answered = -1;
        bool over;

        /// <summary>skill: 0 = easy, 1 = hard.</summary>
        public Brain(float skill, int seed)
        {
            luck = new System.Random(seed);
            float By(float easy, float hard) => easy + (hard - easy) * skill;
            late = (int)By(26f, 11f);   // frames it takes to notice anything
            idle = (int)By(46f, 9f);    // how long it dawdles between ideas
            mash = (int)By(13f, 6f);    // frames between presses when beams lock
            block = By(0.3f, 0.82f);
            parry = By(0.02f, 0.2f);
            dodge = By(0.2f, 0.75f);
            chase = By(0.3f, 0.95f);
            counter = By(0.08f, 0.55f);
            greed = By(0.3f, 0.75f);    // how much it likes to gather when there is room
            finale = By(0.35f, 0.2f);   // a finale rather than the next form
        }

        bool Yes(float p) => luck.NextDouble() < p;
        void Hold(int mask, int frames) { for (int i = 0; i < frames; i++) plan.Enqueue(mask); }
        void Tap(int button, int with = 0) { Hold(with | button, 3); Hold(with, 2); }
        int Side() => Yes(0.5f) ? Btn.L : Btn.R;
        /// <summary>Where to send them: mostly away, sometimes up, down or aside.</summary>
        int Aim(float high) { double r = luck.NextDouble(); return r < 0.35 ? 0 : r < 0.6 && high > 4f ? Btn.Sink : r < 0.85 ? Btn.Rise : Side(); }

        public int Think(Duel d, int i)
        {
            Fighter me = d.P[i], o = d.P[1 - i];
            seen.Enqueue(new Look { St = o.St, F = o.F, Dur = o.Dur, Combo = o.Combo, Charge = o.Charge, Gap = d.Gap, Locked = d.Locked });
            if (seen.Count > late) seen.Dequeue();
            if (d.Over || d.Star >= 0) { plan.Clear(); return 0; }
            if (d.Stop > 0) return plan.Count > 0 ? plan.Peek() : 0;
            if (d.Locked) { plan.Clear(); return d.LockT % mash < 2 ? Btn.Blast : 0; }
            var v = seen.Peek();
            float gap = d.Gap;

            // Flying through the air, and someone is coming after it.
            if (me.St == St.Flung)
            {
                plan.Clear();
                if (o.St == St.Chase)
                {
                    int one = d.Tick - o.F;
                    if (answered == one || me.Energy < Rules.CounterCost) return 0;
                    int from = Rules.CounterFrom + Mathf.Min(5, d.Volley);
                    if (o.F < from + 2) return 0;
                    answered = one;
                    return Yes(counter) ? Btn.Guard : 0;
                }
                return me.F > Rules.Recover + late / 2 && me.F % 6 < 2 && Yes(0.3f + chase * 0.5f) ? Btn.Dash : 0;
            }
            if (me.St == St.Stagger)
            {
                plan.Clear();
                return me.Dur < Rules.BreakStun && me.Chain >= 3 && me.Energy > Rules.RevengeCost + 8f && me.F % 6 == 4 && Yes(dodge * 0.35f) ? Btn.Revenge : 0;
            }
            if (me.Helpless) { plan.Clear(); return 0; }

            // Carry on with whatever landed.
            if (me.St == St.Strike && me.Met && plan.Count == 0)
            {
                bool guarded = o.St == St.Guard;
                if (me.F == Rules.StrikeAt[me.Combo] + 3)
                {
                    if (!guarded && me.Combo >= 2 && Yes(chase * 0.6f)) { int way = Aim(me.Pos.y); Hold(Btn.Blast | way, 4); Hold(way, 9); }
                    else if (guarded && Yes(0.25f)) Hold(Btn.D, 8);
                    else if (Yes(0.55f + chase * 0.4f)) Tap(Btn.Strike);
                }
            }
            if ((me.St == St.Smash || me.St == St.Chase || me.St == St.Strike && me.Combo == Rules.Combo - 1) && me.Met && plan.Count == 0)
            {
                int at = me.St == St.Smash ? Rules.SmashAt : me.St == St.Strike ? Rules.StrikeAt[me.Combo] : Rules.ChaseHit;
                if (me.F == at + 5 && o.St == St.Flung && me.Energy > Rules.ChaseCost + 5f && Yes(me.St == St.Smash ? chase : chase * 0.5f))
                {
                    double how = luck.NextDouble();
                    if (how < 0.2 && o.Chain <= Rules.HomingMost) Tap(Btn.Dash); // flies after them
                    else if (how < 0.4 && o.Pos.y > 5f) Tap(Btn.Sense); // and down
                    else { Tap(Btn.Blast); Hold(Aim(me.Pos.y), 20); }
                }
            }
            if (plan.Count > 0) return plan.Dequeue();

            // Something is coming.
            int id = d.Tick - v.F;
            bool blow = (v.St == St.Strike && v.F < Rules.StrikeAt[v.Combo] + 3 || v.St == St.Rush || v.St == St.Smash && v.Dur != 0 && v.F < Rules.SmashAt) && gap < 9f;
            bool beam = v.St == St.Beam || v.St == St.Aim && v.F > Rules.TapTime + 16;
            if (me.Free && blow && answered != id)
            {
                answered = id;
                if (Yes(parry)) { Hold(0, 2); Hold(Yes(0.5f) ? Btn.Guard : Btn.Sense, 14); return 0; }
                if (Yes(block)) { if (v.St == St.Smash && v.Charge > 0.9f) Tap(Btn.Dash, Side()); else Hold(Btn.Guard, 26); return plan.Dequeue(); }
                if (Yes(dodge * 0.4f)) { Tap(Btn.Dash, Side()); return plan.Dequeue(); }
            }
            if (me.Free && beam && answered != id)
            {
                answered = id;
                if (v.St == St.Beam && Yes(dodge)) { Tap(Btn.Dash, Yes(0.5f) ? Side() : Btn.Rise); Tap(Btn.Dash, Side()); return plan.Dequeue(); }
                if (v.St == St.Aim && me.Energy > 42f && Yes(0.65f)) { Hold(Btn.Power | Btn.Blast, 34 + luck.Next(16)); return plan.Dequeue(); }
                if (Yes(block)) { Hold(Btn.Guard, 50); return plan.Dequeue(); }
            }
            // Out of a finale.
            if (d.Zone == 1 - i && me.Free)
            {
                var from = me.Pos - d.ZoneAt; from.y *= i == 1 ? 0f : 1f;
                if (from.magnitude < (i == 1 ? Rules.EruptRadius + 2f : Rules.SwirlRadius) && (i == 0 || d.ZoneT > Rules.EruptFollow - 8 + late / 2) && Yes(0.05f + dodge * 0.2f)) { Hold(Btn.Power | Btn.Dash | drift, 3); Hold(drift, 26); return plan.Dequeue(); }
            }

            if (wait > 0) { wait--; return Roam(d, me, gap); }
            if (!me.Free && me.St != St.Cast) return 0;
            wait = luck.Next(idle / 2, idle + 6);

            // A full surge: up a form, or now and then a finale. Better with some room.
            bool room = gap > 13f || v.St == St.Flung || v.St == St.Down;
            if (me.Surge >= Rules.Full && d.Zone < 0)
            {
                bool end = me.Form >= Rules.Top || Yes(finale);
                if (room || Yes(0.35f)) { Hold(Btn.Power, 6); if (end) Hold(Btn.Power | Btn.Sense, 3); else Hold(Btn.Change, 3); return plan.Dequeue(); }
                Tap(Btn.Dash, Btn.D); return plan.Dequeue();
            }
            if (me.Energy < 22f && gap > 7f || room && me.Energy < 75f && Yes(greed)) { Hold(Btn.Power, 34 + luck.Next(50)); return plan.Dequeue(); }

            if (gap < Rules.Reach + 0.6f)
            {
                if ((o.St == St.Guard || o.St == St.Sense) && Yes(0.35f)) { Hold(Btn.Strike, Rules.Tap + Rules.SmashHold + 2); return plan.Dequeue(); }
                if (Yes(0.75f)) Tap(Btn.Strike); else Hold(Btn.Strike, Rules.Tap + 1 + luck.Next(20));
                return plan.Dequeue();
            }
            double pick = luck.NextDouble();
            if (pick < 0.07 && gap < Rules.AssaultReach && me.Energy > 40f) { Hold(Btn.Strike | Btn.Dash, 3); Hold(0, Rules.ChaseHide); }
            else if (pick < 0.34) Tap(Btn.Strike);
            else if (pick < 0.52) { int shots = 1 + luck.Next(4); for (int k = 0; k < shots; k++) { Hold(Btn.Blast | drift, 4); Hold(drift, 9); } }
            else if (pick < 0.68 && me.Energy > 45f) { Hold(Yes(0.7f) ? Btn.Power | Btn.Blast : Btn.Blast, 22 + luck.Next(40)); Hold(0, 4); }
            else if (pick < 0.9) { Hold(Btn.Power | Btn.Dash, 3); Hold(0, 5 + luck.Next(24)); if (Yes(0.6f)) Tap(Btn.Strike); else Hold(Btn.Strike, Rules.Tap + 8); }
            else Hold(Btn.D | Btn.Rise, 14);
            return plan.Dequeue();
        }

        /// <summary>Never quite still: circles, keeps its distance, and looks for a way round whatever is in between.</summary>
        int Roam(Duel d, Fighter me, float gap)
        {
            if (driftLeft-- <= 0) { drift = Side(); driftLeft = 30 + luck.Next(70); }
            int m = me.St == St.Fly ? drift : 0;
            if (gap > 26f) m |= Btn.U;
            if (me.Pos.y < 9f) m |= Btn.Rise; else if (me.Pos.y > 37f) m |= Btn.Sink;
            else if (driftLeft % 8 == 0) { Vector3 to = d.P[1 - Array.IndexOf(d.P, me)].Heart - me.Heart; over = d.Stage.Along(d.Standing, me.Heart, to / Mathf.Max(0.1f, gap), Mathf.Min(gap, 14f), 0.4f) < Mathf.Min(gap, 14f) - 0.1f; }
            if (over && (m & (Btn.Rise | Btn.Sink)) == 0) m |= Btn.Rise; // there is a stone in between
            return m;
        }
    }
}
