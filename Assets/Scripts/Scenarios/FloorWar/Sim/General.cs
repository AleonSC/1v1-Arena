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
        readonly Map map;
        readonly int side;
        readonly float skill;
        readonly System.Random dice;
        /// <summary>Where each squad is wanted: a spot, or -1 for home.</summary>
        readonly int[] job = { 1, 2, 0 };
        readonly float[] since = new float[3], dodging = new float[3];
        readonly int[] pass = { -1, -1, -1 };
        float busy, throwing, reaction;
        bool froze, asleep;

        /// <param name="skill">0 is easy, 1 is hard.</param>
        public General(War war, int side, float skill, int seed)
        {
            this.war = war; map = war.Map; this.side = side; this.skill = Mathf.Clamp01(skill);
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
            for (int i = 0; i < 3; i++) { since[i] += dt; dodging[i] -= dt; }
            busy -= dt; throwing -= dt;
            Water();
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

        Vector2 Home(int s) => map.Gate(side) + map.By(side, 0f, (1 - s) * 0.17f);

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
            bool heat = map.Lit >= 0 && (Sim.War.LampOn(played) || Sim.War.LampT(played) > -BySkill(0f, 2.5f) && Sim.War.LampT(played) < 0f);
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

                if (dodging[s] > 0f || squad.Rides && war.TrainRuns) continue;
                if (job[s] < 0) { Go(s, Careful(s, Home(s))); continue; }
                Vector2 spot = map.Spots[job[s]], at = spot + map.By(side, -0.05f, 0f);
                // Out of the lamp's light, but still at the spot.
                if (job[s] == map.Lit && heat) at = spot + map.By(side, -0.36f, 0.05f);
                // Rockets stay a little behind.
                if (squad.Kind == Kind.Rockets && Others(s, job[s])) at = spot + map.By(side, -0.42f, 0f);
                // Out of the vacuum cleaner's way, if it's quick enough to see it.
                if (war.VacuumWakes > 0f || war.Vacuum >= 0f)
                {
                    float room = Rules.Lane + BySkill(0.12f, 0.24f);
                    if (dice.NextDouble() < BySkill(0.35f, 0.95f)) at.x = Field.Mid + (side == 0 ? -room : room) - (side == 0 ? 0.2f : -0.2f);
                }
                if (!Ride(s, spot)) Go(s, Careful(s, at));
            }
        }

        /// <summary>Not over the rails while the train comes, or is about to: the better it is, the more often it thinks of that.</summary>
        Vector2 Careful(int s, Vector2 to)
        {
            if (!map.Train || war.TrainWait > 1.6f || dice.NextDouble() > BySkill(0.3f, 0.97f)) return to;
            var from = war.Middle(side, s);
            float here = Rails.Inside(from, out var out_);
            if (here * Rails.Inside(to, out _) > 0f || Mathf.Abs(here) > 0.5f || Mathf.Abs(here) < 0.05f) return to;
            float room = Rails.Clear + 0.14f - Mathf.Abs(here);
            return room > 0f ? from + out_ * (Mathf.Sign(here) * room) : from;
        }

        /// <summary>Takes the train if it's about to leave and if that's a lot closer to where the squad is wanted.</summary>
        bool Ride(int s, Vector2 to)
        {
            if (!map.Train || war.TrainRuns || skill < 0.35f) return false;
            if (war.Sides[side].Squads[s].Rides) return true;
            var from = war.Middle(side, s);
            Vector2 wagons = Rails.Seat(war.TrainAt, 1, out _), next = map.Other(wagons);
            float walk = (wagons - from).magnitude, speed = Rules.Speed[s];
            if (walk / speed > war.TrainWait - 1.5f || (to - from).magnitude < walk + (next - to).magnitude + 0.35f) return false;
            return war.Do(side, Order.Go(s, wagons)) == Answer.Done;
        }

        /// <summary>Running through the sprinkler's water, against the way it goes, is over before it does any harm.</summary>
        void Water()
        {
            if (war.Water < 0f) { for (int s = 0; s < 3; s++) pass[s] = -1; return; }
            float line = Sim.War.WaterAt(war.Water, out int way);
            for (int s = 0; s < 3; s++)
            {
                if (pass[s] == way + 1 || war.Alive(side, s) == 0) continue;
                var at = war.Middle(side, s);
                float left = (at.y - line) * way / Rules.WaterSpeed;
                if (left > BySkill(0.5f, 1.0f) || Mathf.Abs(at.x - Field.Mid) > Rules.WaterWide + 0.1f) continue;
                pass[s] = way + 1;
                if (left < 0f || dice.NextDouble() > BySkill(0.2f, 0.95f)) continue;
                dodging[s] = 2.2f;
                war.Do(side, Order.Go(s, at - new Vector2(0f, way * 0.55f)));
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
                Count(map.Spots[i], 0.55f, out int us, out int them);
                float worth = -(map.Spots[i] - from).magnitude * 0.8f;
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
                        if ((map.Spots[i] - middle).magnitude > 0.3f) continue;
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
