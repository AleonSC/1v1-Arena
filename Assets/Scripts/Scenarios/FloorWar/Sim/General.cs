using UnityEngine;

namespace Toys.Sim
{
    /// <summary>
    /// The computer-driven player. Gives the same orders as a person, a few at a time, and knows only what a person sees: which
    /// spot each squad should be at, when to go home for more soldiers, where to throw something, and when to hold still.
    /// </summary>
    public sealed class General
    {
        readonly War war;
        readonly int side;
        readonly float skill;
        readonly System.Random dice;
        /// <summary>Where each squad is wanted: a spot, or -1 for home.</summary>
        readonly int[] job = { 1, 2, 0 };
        readonly float[] since = new float[3];
        float busy, throwing, reaction;
        bool froze, asleep;

        /// <param name="skill">0 is easy, 1 is hard.</param>
        public General(War war, int side, float skill, int seed)
        {
            this.war = war; this.side = side; this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
            // Who goes where first differs from game to game.
            for (int i = 2; i > 0; i--) { int k = dice.Next(i + 1); (job[i], job[k]) = (job[k], job[i]); }
            busy = Range(0.1f, 0.6f); throwing = Range(4f, 9f);
            for (int i = 0; i < 3; i++) since[i] = 99f;
        }

        float Range(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        float BySkill(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public void Think(float dt)
        {
            Mom(dt);
            if (war.Sides[side].Frozen) return;
            for (int i = 0; i < 3; i++) since[i] += dt;
            busy -= dt; throwing -= dt;
            if (busy <= 0f) { busy = Range(0.7f, 1.3f) * BySkill(4.5f, 0.6f); Move(); }
            if (throwing <= 0f) { throwing = Range(0.7f, 1.3f) * BySkill(9f, 0.7f); Throw(); }
        }

        /// <summary>Holds still once she's nearly here, or once her light comes close. The worse it is, the later it does, or it forgets altogether.</summary>
        void Mom(float dt)
        {
            if (war.Mom == Sim.Mom.Away || war.Mom == Sim.Mom.Leaving)
            {
                if (froze && war.Sides[side].Frozen) war.Do(side, Order.Freeze(false));
                froze = false; asleep = false; reaction = -1f;
                return;
            }
            if (froze || asleep) return;
            if (reaction < 0f)
            {
                // Seconds before (or after) she opens the door.
                if (dice.NextDouble() < BySkill(0.3f, 0f)) { asleep = true; return; }
                reaction = Rules.MomWarn + Range(BySkill(-0.5f, -0.35f), BySkill(1.6f, 0.05f));
            }
            reaction -= dt;
            if (reaction > 0f) return;
            war.Do(side, Order.Freeze(true));
            froze = true;
        }

        void Go(int s, Vector2 at)
        {
            if ((war.Sides[side].Squads[s].Goal - at).magnitude < 0.09f) return;
            war.Do(side, Order.Go(s, at));
        }

        Vector2 Home(int s) => Field.Gate(side) + new Vector2(0f, (1 - s) * 0.17f);

        void Count(Vector2 at, float reach, out int us, out int them)
        {
            us = them = 0;
            foreach (var m in war.Men)
            {
                if (!m.Here || (m.At - at).sqrMagnitude > reach * reach) continue;
                if (m.Side == side) us++; else if (m.Seen) them++;
            }
        }

        void Move()
        {
            float played = Rules.Seconds - war.Clock;
            bool heat = Sim.War.LampOn(played) || Sim.War.LampT(played) > -BySkill(0f, 2.5f) && Sim.War.LampT(played) < 0f;
            var us = war.Sides[side];
            for (int s = 0; s < 3; s++)
            {
                var squad = us.Squads[s];
                int alive = war.Alive(side, s);
                if (alive == 0 || squad.Hand >= 0f) { if (job[s] < 0) job[s] = Pick(s); continue; }
                // Home for more, and out again.
                if (job[s] >= 0 && alive <= (skill > 0.6f ? 3 : skill > 0.3f ? 2 : 1) && us.Reserve > 0 && since[s] > 4f) { job[s] = -1; since[s] = 0f; }
                else if (job[s] < 0 && (alive >= Rules.Men || us.Reserve == 0 && squad.Coming == 0)) { job[s] = Pick(s); since[s] = 0f; }
                else if (job[s] >= 0 && since[s] > BySkill(14f, 7f)) { int k = Pick(s); if (k != job[s]) { job[s] = k; since[s] = 0f; } }

                if (job[s] < 0) { Go(s, Home(s)); continue; }
                Vector2 spot = Field.Spots[job[s]], at = spot + new Vector2(side == 0 ? -0.05f : 0.05f, 0f);
                // Out of the lamp's light, but still at the spot.
                if (job[s] == Field.Lit && heat) at = spot + new Vector2(side == 0 ? -0.36f : 0.36f, 0.05f);
                // Rockets stay a little behind.
                if (squad.Kind == Kind.Rockets && Others(s, job[s])) at = spot + new Vector2(side == 0 ? -0.42f : 0.42f, 0f);
                // Out of the vacuum cleaner's way, if it's quick enough to see it.
                if (war.VacuumWakes > 0f || war.Vacuum >= 0f)
                {
                    float room = Rules.Lane + BySkill(0.12f, 0.24f);
                    if (dice.NextDouble() < BySkill(0.35f, 0.95f)) at.x = Field.Mid + (side == 0 ? -room : room) - (side == 0 ? 0.2f : -0.2f);
                }
                Go(s, at);
            }
        }

        bool Others(int s, int spot)
        {
            for (int k = 0; k < 3; k++) if (k != s && job[k] == spot) return true;
            return false;
        }

        /// <summary>The spot that's worth going to most.</summary>
        int Pick(int s)
        {
            int best = 0;
            float most = -99f;
            var from = war.Middle(side, s);
            for (int i = 0; i < 3; i++)
            {
                Count(Field.Spots[i], 0.55f, out int us, out int them);
                float worth = -(Field.Spots[i] - from).magnitude * 0.8f;
                if (war.Owner[i] == 1 - side) worth += 1.6f;
                else if (war.Owner[i] < 0) worth += 1.3f;
                else worth += them > 0 ? 1.4f : 0.3f;
                for (int k = 0; k < 3; k++) if (k != s && job[k] == i) worth -= 0.9f;
                worth -= Mathf.Max(0, them - us - 4) * 0.12f;
                worth += Range(-1f, 1f) * BySkill(1.4f, 0.15f);
                if (worth > most) { most = worth; best = i; }
            }
            return best;
        }

        void Throw()
        {
            for (int s = 0; s < 3; s++)
            {
                var squad = war.Sides[side].Squads[s];
                if (squad.Wait > 0f || squad.Hand >= 0f || war.Alive(side, s) == 0) continue;
                var middle = war.Middle(side, s);
                if (squad.Kind == Kind.Crawlers)
                {
                    // Where people walk: near a spot, once it has nobody else to look after.
                    for (int i = 0; i < 3; i++)
                    {
                        if ((Field.Spots[i] - middle).magnitude > 0.3f) continue;
                        bool there = false;
                        foreach (var mine in war.Laid) if (mine.Here && mine.Side == side && (mine.At - middle).magnitude < 0.2f) there = true;
                        if (!there && war.Do(side, Order.Special(s, middle)) == Answer.Done) return;
                    }
                    continue;
                }
                float range = squad.Kind == Kind.Rifles ? Rules.GrenadeRange : Rules.BarrageRange, blast = Rules.GrenadeBlast;
                Vector2 best = default;
                float most = BySkill(2.6f, 1.5f);
                foreach (var m in war.Men)
                {
                    if (m.Side == side || !m.Here || m.Act == Act.Held || !m.Seen || (m.At - middle).magnitude > range) continue;
                    float n = 0f;
                    foreach (var o in war.Men) if (o.Side != side && o.Here && o.Seen && (o.At - m.At).magnitude < blast) n += o.Moves ? 0.4f : 1f;
                    if (n > most) { most = n; best = m.At; }
                }
                if (most <= BySkill(2.6f, 1.5f)) continue;
                best += new Vector2(Range(-1f, 1f), Range(-1f, 1f)) * BySkill(0.16f, 0.01f);
                if (war.Do(side, Order.Special(s, best)) == Answer.Done) return;
            }
        }
    }
}
