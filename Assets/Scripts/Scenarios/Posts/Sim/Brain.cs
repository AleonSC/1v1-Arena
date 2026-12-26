using System.Collections.Generic;
using UnityEngine;

namespace Posts.Sim
{
    /// <summary>
    /// Plays Post Haste with the same buttons as everybody else. It sees a blow only a moment after it has begun, and then bends,
    /// hops, holds its arms up or doesn't: the better it is, the sooner and the surer. In between it strings blows together, and goes
    /// for whoever has just hit nothing.
    /// </summary>
    public sealed class Brain
    {
        enum Reply { None, Dodge, Aim, Block }

        readonly float skill;
        readonly System.Random dice;

        // The blow that is coming, and what it makes of it
        int about = -1;
        float since, sees;
        Reply reply;
        Vector2 lean;
        float from, letGo;
        // What it wants to throw: a kind, and 3 more for the right hand, or -1 - 1 and -1 - 2 for only pretending
        readonly Queue<int> plan = new Queue<int>();
        float rest = 1.2f, pause;
        int now = -99;
        // In between
        float mood;
        bool covers, sways;
        float swayTo;

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        bool Chance(float c) => dice.NextDouble() < c;
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Game g, int who)
        {
            const float dt = Rules.Frame;
            var me = g.F[who]; var foe = g.F[1 - who];
            var s = new Stick();
            rest -= dt; pause -= dt; since += dt; letGo -= dt;
            if ((mood -= dt) <= 0f) { mood = Any(0.5f, 1.3f); covers = Chance(By(0.28f, 0.40f)); sways = !covers && me.Strain < 0.4f && Chance(0.35f); swayTo = Chance(0.5f) ? 1f : -1f; }

            Watch(me, foe);
            bool busy = Defend(me, foe, ref s);
            if (!busy) Attack(me, foe, ref s);
            if (busy || s.Left || s.Right || s.High || s.Low || plan.Count > 0 || me.Act == Act.Blow) return s;

            // Nothing to do: arms up, or a little to and fro
            if (covers) s.Block = true;
            else if (sways) { s.Dodge = true; s.Move = new Vector2(swayTo * 0.42f * Mathf.Sin(mood * 6f), 0f); }
            return s;
        }

        // ---------------------------------------------------------------- what comes

        /// <summary>Something new on its way? Then what to do about it, and when.</summary>
        void Watch(Fighter me, Fighter foe)
        {
            if (!foe.Hitting) { about = -1; return; }
            ref var l = ref foe.Limbs[foe.Hand];
            int n = (int)l.Kind + 3 * foe.Hand;
            if (about == n && l.T > since - 0.5f) return;
            about = n;
            since = l.T;
            // Hooks and kicks give themselves away: there is a button more to them
            sees = By(0.27f, 0.13f) + Any(-0.04f, 0.05f) - (l.Kind != Blow.Jab ? 0.05f : 0f);
            var kind = l.Kind;
            if (!Chance(By(0.62f, 0.97f))) kind = (Blow)dice.Next(3); // took it for something else
            float tired = me.Strain;
            float dodge = By(0.34f, 0.62f) * Mathf.Clamp01(1.6f - 1.6f * tired), aim = By(0.08f, 0.22f), none = By(0.34f, 0.05f), die = (float)dice.NextDouble();
            reply = die < none ? Reply.None : die < none + dodge ? Reply.Dodge : die < none + dodge + aim ? Reply.Aim : Reply.Block;
            float lands = Rules.Lands[(int)l.Kind];
            if (reply == Reply.Dodge)
            {
                if (kind == Blow.Kick) { lean = Vector2.up; from = lands - By(0.17f, 0.20f) + Any(-1f, 1f) * By(0.09f, 0.03f); }
                else
                {
                    lean = kind == Blow.Hook || Chance(0.25f) ? new Vector2(Any(-0.2f, 0.2f), -1f) : new Vector2(Chance(0.5f) ? 1f : -1f, Any(-0.3f, 0f));
                    from = lands - By(0.17f, 0.21f) + Any(-1f, 1f) * By(0.10f, 0.03f);
                }
            }
            else
            {
                lean = reply == Reply.Aim ? kind == Blow.Kick ? Vector2.down : new Vector2(foe.Hand == Fighter.Left ? 1f : -1f, 0f) : Vector2.zero;
                from = 0f;
            }
        }

        bool Defend(Fighter me, Fighter foe, ref Stick s)
        {
            if (about >= 0)
            {
                ref var l = ref foe.Limbs[foe.Hand];
                // It lands first itself: then it doesn't have to be afraid of it
                bool first = me.Hitting && Rules.Lands[(int)me.Limbs[me.Hand].Kind] - me.T < Rules.Lands[(int)l.Kind] - l.T;
                if (l.T < sees || reply == Reply.None || first) return false;
                plan.Clear(); now = -99;
                rest = Mathf.Max(rest, By(0.35f, 0.10f));
                if (l.T < from) return true;
                letGo = 0.09f;
            }
            if (letGo <= 0f) return false;
            if (reply == Reply.Dodge)
            {
                s.Dodge = true;
                s.Move = lean.y > 0f && me.Act != Act.Dodge && me.Act != Act.Hop ? Vector2.zero : lean;
            }
            else if (reply != Reply.None) { s.Block = true; s.Move = lean; }
            return true;
        }

        // ---------------------------------------------------------------- what goes

        void Attack(Fighter me, Fighter foe, ref Stick s)
        {
            if (me.Act == Act.Hurt || me.Act == Act.Wobble) { plan.Clear(); now = -99; return; }
            bool late = foe.Act == Act.Blow && foe.Limbs[foe.Hand].Went != Went.Coming || foe.Act == Act.Wobble || foe.Act == Act.Hurt && foe.T > 0.1f;
            if (plan.Count == 0 && now == -99)
            {
                if (me.Act != Act.Stand && me.Act != Act.Dodge && me.Act != Act.Blow) return;
                if (me.Edge > 0.3f && late && Chance(By(0.04f, 0.45f))) { int h = dice.Next(2) * 3; plan.Enqueue(foe.Act == Act.Wobble || Chance(By(0.1f, 0.35f)) ? 1 + h : h); }
                else if (rest <= 0f && me.Strain < 0.75f) Choose(foe);
                else return;
                pause = 0f;
            }
            if (now == -99)
            {
                if (me.Act == Act.Blow && me.Limbs[me.Hand].Went == Went.Coming || pause > 0f) return; // one after the other
                now = plan.Dequeue();
                pause = now < 0 || Game.Kind(now) != Blow.Jab ? By(0.17f, 0.07f) + Any(0f, 0.06f) : 0f;
            }
            if (now < 0)
            {
                // Only pretending
                s.High = now == -2; s.Low = now == -3;
                if (pause <= 0f) { now = -99; pause = Any(0.1f, 0.3f); }
            }
            else
            {
                var kind = Game.Kind(now);
                if (pause > 0f) { s.High = kind == Blow.Hook; s.Low = kind == Blow.Kick; }
                else
                {
                    if (Game.Hand(now) == Fighter.Left) s.Left = true; else s.Right = true;
                    now = -99;
                    pause = By(0.12f, 0.03f);
                }
            }
            if (plan.Count == 0 && now == -99) rest = Any(By(0.7f, 0.25f), By(1.7f, 0.95f));
        }

        void Choose(Fighter foe)
        {
            int h = dice.Next(2) * 3, o = 3 - h;
            float die = (float)dice.NextDouble();
            // Somebody who hides behind the arms gets their legs and their ears looked after
            if (foe.Guard > 0.5f) die = Mathf.Lerp(die, 1f, 0.35f);
            if (die < 0.14f) plan.Enqueue(h);
            else if (die < 0.30f) { plan.Enqueue(h); plan.Enqueue(o); }
            else if (die < 0.46f) { plan.Enqueue(h); plan.Enqueue(o); plan.Enqueue(1 + h); }
            else if (die < 0.60f) plan.Enqueue(1 + h);
            else if (die < 0.71f) { plan.Enqueue(h); plan.Enqueue(2 + o); }
            else if (die < 0.84f) plan.Enqueue(2 + h);
            else if (die < 0.93f) { plan.Enqueue(2 + h); plan.Enqueue(1 + o); }
            else { bool high = Chance(0.5f); plan.Enqueue(high ? -2 : -3); plan.Enqueue(Chance(0.5f) ? h : high ? 2 + h : 1 + h); }
        }
    }
}
