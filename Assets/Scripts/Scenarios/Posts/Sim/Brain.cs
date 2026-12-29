using System.Collections.Generic;
using UnityEngine;

namespace Posts.Sim
{
    /// <summary>
    /// Plays Post Haste with the same buttons as everybody else. It sees a blow only a moment after it has begun, and then bends,
    /// hops, lifts a foot, holds its arms up or doesn't: the better it is, the sooner and the surer. A test jab fools it like anybody else. In
    /// between it strings blows together, goes for whoever has just hit nothing, and makes another blow out of one that is seen through.
    /// Somebody who hides behind their arms gets grabbed, and somebody who lives down there gets an uppercut.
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
        // What it wants to throw, as Game.Num has it. Only pretending: -2 and -3 the buttons for a hook and a kick, -4 and -5 a jab
        readonly Queue<int> plan = new Queue<int>();
        float rest = 1.2f, pause;
        int now = -99;
        bool fakes; // whether it would make another one out of this blow
        bool follows; // whether it would jab again if this one lands
        // Whether it would make a punch out of this hop, and catch the leg of this kick; and when it gets out of this clinch
        bool leaps, catches;
        float frees = 9f;
        // In between
        float mood;
        bool covers;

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
            if ((mood -= dt) <= 0f) { mood = Any(0.5f, 1.3f); covers = Chance(By(0.28f, 0.40f)); }

            Watch(me, foe);
            if (me.Act == Act.Held)
            {
                if (me.T <= 0f) frees = Chance(By(0.20f, 0.70f)) ? By(0.36f, 0.20f) + Any(0f, 0.16f) : 9f;
                s.Left = s.Right = me.T >= frees && me.T < frees + 0.05f;
                plan.Clear(); now = -99;
                return s;
            }
            if (leaps && me.Act == Act.Hop && me.Edge > 0f) { s.Right = true; leaps = false; plan.Clear(); now = -99; return s; }
            if (catches && me.Catch > 0f && me.Catch < Rules.CatchFor - By(0.14f, 0.05f))
            {
                if (foe.Hand == Fighter.Left) s.Right = true; else s.Left = true; // the hand on that side
                catches = false;
                plan.Clear(); now = -99;
                plan.Enqueue(Game.Num(Blow.Hook, foe.Hand)); // and the other one
                return s;
            }
            bool busy = Defend(me, foe, ref s);
            if (!busy) Attack(me, foe, ref s);
            if (busy || s.Left || s.Right || s.High || s.Low || plan.Count > 0 || me.Act == Act.Blow) return s;

            if (covers) s.Arms = Vector2.up; // nothing to do
            return s;
        }

        // ---------------------------------------------------------------- what comes

        /// <summary>Something new on its way? Then what to do about it, and when.</summary>
        void Watch(Fighter me, Fighter foe)
        {
            if (!foe.Hitting) { about = -1; return; }
            ref var l = ref foe.Limbs[foe.Hand];
            int n = Game.Num(l.Kind, foe.Hand);
            if (about == n && l.T > since - 0.5f) return;
            about = n;
            since = l.T;
            leaps = Chance(By(0.10f, 0.60f)); catches = Chance(By(0.15f, 0.75f));
            if (l.Kind >= Blow.Knee) { reply = Reply.None; return; } // too late for that
            // Hooks and kicks give themselves away: there is a button more to them
            sees = By(0.27f, 0.13f) + Any(-0.04f, 0.05f) - (l.Kind != Blow.Jab ? 0.05f : 0f);
            var kind = l.Kind;
            if (!Chance(By(0.62f, 0.97f))) kind = (Blow)dice.Next(3); // took it for something else
            float dodge = By(0.24f, 0.42f), aim = By(0.08f, 0.22f), none = By(0.34f, 0.05f), die = (float)dice.NextDouble();
            reply = die < none ? Reply.None : die < none + dodge ? Reply.Dodge : die < none + dodge + aim ? Reply.Aim : Reply.Block;
            // No arms help against hands that want to hold on, and not much against what comes up between them
            if (reply == Reply.Block && (kind == Blow.Grab || kind == Blow.Uppercut) && Chance(By(0.3f, 0.8f)) || reply == Reply.Aim && kind == Blow.Grab) reply = Reply.Dodge;
            float lands = Rules.Lands[(int)l.Kind] / Pace(foe);
            if (reply == Reply.Dodge)
            {
                if (kind == Blow.Kick)
                {
                    // Over it, or only the foot it goes for. Their left leg comes from this one's right, so away from it is left
                    bool right = foe.Hand == Fighter.Left, wrong = Chance(By(0.25f, 0.04f));
                    lean = Chance(0.6f) ? Vector2.up : new Vector2(right != wrong ? -0.7f : 0.7f, 0.7f);
                    from = lands - By(0.17f, 0.20f) + Any(-1f, 1f) * By(0.09f, 0.03f);
                }
                else
                {
                    lean = kind != Blow.Uppercut && (kind != Blow.Jab || Chance(0.25f)) ? new Vector2(Any(-0.2f, 0.2f), -1f) : new Vector2(Chance(0.5f) ? 1f : -1f, Any(-0.3f, 0f));
                    from = lands - By(0.17f, 0.21f) + Any(-1f, 1f) * By(0.10f, 0.03f);
                }
            }
            else
            {
                lean = reply == Reply.Aim ? kind == Blow.Kick || kind == Blow.Uppercut ? Vector2.down : new Vector2(foe.Hand == Fighter.Left ? 1f : -1f, 0f) : Vector2.zero;
                from = 0f;
            }
        }

        /// <summary>A jab right after another one that has landed is quicker. It sees it no sooner for that.</summary>
        static float Pace(Fighter f) => f.Jabs > 1 ? Rules.Quick : 1f;

        bool Defend(Fighter me, Fighter foe, ref Stick s)
        {
            if (about >= 0)
            {
                ref var l = ref foe.Limbs[foe.Hand];
                // It lands first itself: then it doesn't have to be afraid of it
                bool first = me.Hitting && (Rules.Lands[(int)me.Limbs[me.Hand].Kind] - me.T) / Pace(me) < (Rules.Lands[(int)l.Kind] - l.T) / Pace(foe);
                float seen = l.T / Pace(foe);
                if (seen < sees || reply == Reply.None || first) return false;
                plan.Clear(); now = -99;
                rest = Mathf.Max(rest, By(0.35f, 0.10f));
                if (seen < from) return true;
                letGo = 0.09f;
            }
            if (letGo <= 0f) return false;
            if (reply == Reply.Dodge)
            {
                s.Dodge = true;
                s.Move = lean;
            }
            else if (reply != Reply.None) s.Arms = reply == Reply.Aim ? lean : Vector2.up;
            return true;
        }

        // ---------------------------------------------------------------- what goes

        void Attack(Fighter me, Fighter foe, ref Stick s)
        {
            if (me.Act == Act.Hurt) { plan.Clear(); now = -99; return; }
            if (fakes && me.CanFake && me.T > By(0.24f, 0.14f) && Instead(me, foe, ref s)) { fakes = false; plan.Clear(); now = -99; rest = Any(0.3f, 0.8f); return; }
            bool late = foe.Act == Act.Blow && foe.Limbs[foe.Hand].Went != Went.Coming || foe.Act == Act.Hurt && foe.T > 0.1f;
            if (plan.Count == 0 && now == -99)
            {
                if (me.Act != Act.Stand && me.Act != Act.Dodge && me.Act != Act.Blow) return;
                if (follows && me.Chain > 0f) plan.Enqueue(me.Hand == Fighter.Left ? 3 : 0); // it has landed: two more, and quicker
                else if (me.Edge > 0.3f && late && Chance(By(0.04f, 0.45f))) { int h = dice.Next(2) * 3; plan.Enqueue(Chance(By(0.1f, 0.35f)) ? 1 + h : h); }
                else if (rest <= 0f) Choose(foe);
                else return;
                pause = 0f;
            }
            if (now == -99)
            {
                if (me.Act == Act.Blow && me.Limbs[me.Hand].Went == Went.Coming || pause > 0f) return; // one after the other
                now = plan.Dequeue();
                pause = now < 0 || Game.Kind(now) != Blow.Jab && Game.Kind(now) != Blow.Grab ? By(0.17f, 0.07f) + Any(0f, 0.06f) : 0f;
            }
            if (now < -3)
            {
                s.Test = true;
                if (now == -4) s.Left = true; else s.Right = true;
                now = -99; pause = 0.05f;
            }
            else if (now < 0)
            {
                // Only pretending
                s.High = now == -2; s.Low = now == -3;
                if (pause <= 0f) { now = -99; pause = Any(0.1f, 0.3f); }
            }
            else
            {
                var kind = Game.Kind(now);
                // An uppercut comes out of a duck, and a superman punch out of a hop
                if (kind == Blow.Uppercut || kind == Blow.Superman) { s.Dodge = true; s.Move = kind == Blow.Uppercut ? Vector2.down : Vector2.up; }
                if (pause > 0f) { s.High = kind == Blow.Hook; s.Low = kind == Blow.Kick; }
                else
                {
                    if (kind == Blow.Grab) s.Left = s.Right = true;
                    else if (Game.Hand(now) == Fighter.Left) s.Left = true; else s.Right = true;
                    now = -99;
                    pause = By(0.12f, 0.03f);
                    fakes = Chance(By(0.15f, 0.70f));
                    follows = Chance(By(0.20f, 0.65f));
                }
            }
            if (plan.Count == 0 && now == -99) rest = Any(By(0.7f, 0.25f), By(1.7f, 0.95f));
        }

        /// <summary>They have seen through this one: something they aren't ready for.</summary>
        static bool Instead(Fighter me, Fighter foe, ref Stick s)
        {
            var kind = me.Limbs[me.Hand].Kind;
            if (Game.Meets(foe, kind, me.Hand) == Went.Hit) return false;
            if (foe.Air > 0f) { if (me.Hand == Fighter.Left) s.Right = true; else s.Left = true; }
            else if (foe.Low > Rules.Under || foe.Guard > 0.5f && kind != Blow.Kick) { if (kind == Blow.Kick) return false; s.Low = true; }
            else { if (kind == Blow.Hook) return false; s.High = true; }
            s.Fake = true;
            return true;
        }

        void Choose(Fighter foe)
        {
            int h = dice.Next(2) * 3, o = 3 - h, side = h / 3;
            float die = (float)dice.NextDouble();
            // Somebody who hides behind the arms gets their legs and their ears looked after
            if (foe.Guard > 0.5f) die = Mathf.Lerp(die, 1f, 0.35f);
            if (foe.Guard > 0.5f && Chance(By(0.08f, 0.26f))) { plan.Enqueue(Game.Num(Chance(0.65f) ? Blow.Grab : Blow.Uppercut, side)); return; }
            if (foe.Low > Rules.Under && Chance(By(0.10f, 0.45f)) || Chance(By(0.04f, 0.08f))) { plan.Enqueue(Game.Num(Blow.Uppercut, side)); return; }
            if (Chance(By(0.03f, 0.06f))) { plan.Enqueue(Game.Num(Chance(0.6f) ? Blow.Superman : Blow.Grab, side)); return; }
            // Whoever stands on one leg gets it kicked
            if (foe.Foot >= 0 && foe.Away > By(0.5f, 0.2f) && Chance(By(0.3f, 0.8f))) { plan.Enqueue(Game.Num(Blow.Kick, foe.Foot)); return; }
            // Somebody who stays down gets kicked, and somebody who stays over to a side gets a hook as well
            if (foe.Act == Act.Dodge && foe.Away > By(1.0f, 0.4f) && Chance(By(0.5f, 0.9f))) plan.Enqueue((foe.Low > Rules.Under || Chance(0.4f) ? 2 : 1) + h);
            else if (Chance(By(0.05f, 0.14f))) { plan.Enqueue(-4 - dice.Next(2)); plan.Enqueue(Chance(0.5f) ? 1 + h : Chance(0.5f) ? 2 + h : h); }
            else if (die < 0.14f) plan.Enqueue(h);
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
