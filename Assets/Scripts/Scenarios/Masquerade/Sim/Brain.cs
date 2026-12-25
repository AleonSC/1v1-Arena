using System.Collections.Generic;
using UnityEngine;

namespace Masked.Sim
{
    /// <summary>
    /// The computer player. Presses the same buttons as a player and only goes by what can be seen and heard: who bowed where,
    /// the chimes, and who pulled a pistol. It never looks up who its rival is. From that it keeps a hunch about every guest,
    /// and goes after one once it is sure enough; easy bots notice less and are sure too soon.
    /// </summary>
    public sealed class Brain
    {
        struct Bowed { public int Who, Where; public float Until; }

        readonly BallSim sim;
        readonly Seat mine;
        readonly Guest me;
        /// <summary>0 = easy, 1 = hard.</summary>
        readonly float skill;
        readonly System.Random luck;
        readonly Mingler disguise;
        readonly float[] hunch = new float[Rules.Guests];
        readonly bool[] bowing = new bool[Rules.Guests];
        readonly List<Bowed> seen = new List<Bowed>();

        readonly int rival; // only for what the scoreboard shows of them: their chimes
        float time, errandIn, tap, cool, huntFor, letGoAt, react;
        int rivalDid, prey = -1;
        bool drawn;

        public Brain(BallSim sim, int player, float skill, int seed)
        {
            this.sim = sim; this.skill = Mathf.Clamp01(skill);
            mine = sim.Seats[player];
            me = sim.Guests[mine.Guest];
            rival = 1 - player;
            luck = new System.Random(seed);
            disguise = new Mingler(sim, me, luck);
            for (int i = 0; i < hunch.Length; i++) hunch[i] = i == mine.Guest ? 0f : 1f;
            errandIn = Roll(1f, By(3f, 7f));
        }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Roll() => (float)luck.NextDouble();
        float Roll(float a, float b) => a + (b - a) * Roll();

        /// <summary>How sure it is about its best guess, 0 to 1, and who that is.</summary>
        public float Sure(out int who)
        {
            float sum = 0f, most = 0f;
            who = -1;
            for (int i = 0; i < hunch.Length; i++)
            {
                sum += hunch[i];
                if (hunch[i] > most) { most = hunch[i]; who = i; }
            }
            return sum > 0f ? most / sum : 0f;
        }

        public Pad Think(float dt)
        {
            time += dt;
            Watch(dt);
            if (me.Gun > 0f || drawn) return Shoot();
            cool -= dt;

            var pad = new Pad { Move = disguise.Think(dt, out bool bow) };
            if (sim.NearestGun(me) >= 0) { prey = -1; tap = 0f; return pad; } // running, like everybody else
            if (Hunt(dt, ref pad)) return pad;

            Errands(dt);
            if (disguise.Idle) disguise.Wander();
            if (bow) tap = 0.08f;
            tap -= dt;
            pad.Action = tap > 0f;
            return pad;
        }

        // ---------------------------------------------------------------- what it makes of it all

        void Watch(float dt)
        {
            for (int i = 0; i < hunch.Length; i++)
            {
                var g = sim.Guests[i];
                if (!g.Standing) hunch[i] = 0f; // players don't go home
                bool now = g.Act > 0f;
                if (now && !bowing[i] && g.ActAt >= 0 && Roll() < By(0.4f, 0.85f)) seen.Add(new Bowed { Who = i, Where = g.ActAt, Until = time + Rules.ActTime });
                bowing[i] = now;
                if (g.Gun > 0f && g != me)
                {
                    for (int k = 0; k < hunch.Length; k++) hunch[k] = Mathf.Min(hunch[k], 0.02f);
                    hunch[i] = 1f; // caught in the act
                }
            }
            hunch[mine.Guest] = 0f;
            seen.RemoveAll(b => time - b.Until > Rules.ChimeLate + 0.3f);

            // Slowly it loses track of who was who, and fastest while everybody runs about.
            float mean = 0f;
            foreach (float h in hunch) mean += h / hunch.Length;
            float fade = 1f - Mathf.Exp(-dt * (sim.Fear > 0f ? By(0.5f, 0.12f) : By(0.05f, 0.012f)));
            for (int i = 0; i < hunch.Length; i++) if (hunch[i] > 0f) hunch[i] = Mathf.Lerp(hunch[i], mean, fade);

            int did = sim.Seats[rival].Count;
            if (did == rivalDid) return;
            rivalDid = did;
            Suspect(sim.LastChime);
        }

        /// <summary>A chime that wasn't its own: it was one of those who bowed there a moment ago.</summary>
        void Suspect(int where)
        {
            float most = 0f;
            for (int i = 0; i < hunch.Length; i++)
            {
                bool there = false;
                foreach (var b in seen) there |= b.Who == i && b.Where == where && b.Until < time - Rules.ChimeSoon + 0.25f;
                float far = (sim.Guests[i].At - Ballroom.Stations[where].At).magnitude - Ballroom.Stations[where].Reach;
                hunch[i] *= there ? 1f : far > Rules.Walk * Rules.ChimeLate + 0.3f ? By(0.03f, 0.001f) : By(0.06f, 0.008f);
                most = Mathf.Max(most, hunch[i]);
            }
            for (int i = 0; most > 0f && i < hunch.Length; i++) hunch[i] /= most;
        }

        // ---------------------------------------------------------------- what it does about it

        void Errands(float dt)
        {
            if (mine.LieLow > 0f || mine.Pending >= 0) { errandIn = Mathf.Max(errandIn, Roll(0f, By(0.4f, 2.5f))); return; }
            errandIn -= dt;
            if (errandIn > 0f || me.Act > 0f) return;
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < sim.List.Length; i++)
            {
                float far = (Ballroom.Stations[sim.List[i]].At - me.At).magnitude;
                if (!mine.Done[i] && far < least) { least = far; best = sim.List[i]; }
            }
            if (best < 0) return;
            // Good bots take their time; easy ones march up, bow and march off.
            disguise.Visit(best, Roll(0.1f, By(0.3f, 2f)), Roll(By(0.1f, 0.8f), By(0.5f, 3f)));
            errandIn = 12f;
        }

        /// <summary>Sure enough: wander over, and draw from close by.</summary>
        bool Hunt(float dt, ref Pad pad)
        {
            float sure = Sure(out int who), enough = By(0.42f, 0.6f);
            if (rivalDid >= Rules.Errands - 1) enough *= 0.75f; // now or never
            if (sim.Clock < 12f && sim.Seats[rival].Count >= mine.Count) enough *= 0.75f;
            if (who < 0 || sure < enough || cool > 0f || disguise.Fleeing || me.Act > 0f || mine.Pending >= 0) { prey = -1; return false; }
            if (who != prey) { prey = who; huntFor = 0f; react = Roll(By(3f, 0.5f), By(8f, 2f)); }
            huntFor += dt;
            if (huntFor < react) return false;

            var off = sim.Guests[prey].At - me.At;
            if (off.magnitude > By(3f, 2.3f))
            {
                if (disguise.Idle || (huntFor += dt) > react + 0.8f) { disguise.GoTo(sim.Guests[prey].At, 0.2f); huntFor = react; }
                return false;
            }
            drawn = true;
            letGoAt = Rules.DrawTime + Roll(0.02f, By(0.5f, 0.1f));
            pad = new Pad { Action = true, Move = Way(off) };
            return true;
        }

        Pad Shoot()
        {
            var pad = new Pad { Action = true };
            if (me.Gun <= 0f)
            {
                // Still reaching for it; or it has been put away again.
                if (mine.Held > Rules.HoldTime + 0.1f || prey < 0) { drawn = false; prey = -1; cool = Roll(3.5f, 6f); return default; }
                pad.Move = Way(sim.Guests[prey].At - me.At);
                return pad;
            }
            if (prey < 0 || !sim.Guests[prey].Standing) { drawn = false; return default; }
            if (me.Aim != prey) pad.Move = Way(sim.Guests[prey].At - me.At);
            if (me.Gun < letGoAt) return pad;
            if (me.Mark == prey) { pad.Action = false; pad.Move = Vector2.zero; drawn = false; cool = 4f; }
            return pad;
        }

        /// <summary>The nearest of the eight directions.</summary>
        static Vector2 Way(Vector2 v)
        {
            float a = Mathf.Round(Ballroom.YawOf(v) / 45f) * 45f;
            var h = Ballroom.Heading(a);
            return new Vector2(Mathf.RoundToInt(h.x), Mathf.RoundToInt(h.y));
        }
    }
}
