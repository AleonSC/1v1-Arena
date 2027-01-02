using System.Collections.Generic;
using UnityEngine;

namespace Cursed.Sim
{
    /// <summary>
    /// The computer player. Presses the same buttons as a player, and only knows what a player in its place would: where
    /// it walks only while the bot is the cursed one (or the lamps nearby give it away), and where its rival is only while
    /// it can see or hear them. The cursed one's camera always points out the way to the other, so then it does know the way.
    /// </summary>
    public sealed class Brain
    {
        readonly CurseSim sim;
        readonly int me;
        /// <summary>0 = easy, 1 = hard.</summary>
        readonly float skill;
        readonly System.Random luck;
        readonly Paths route = new Paths(), mine = new Paths(), theirs = new Paths(), its = new Paths();

        /// <summary>Places worth running to: spread out over the whole floor, clear of the corners.</summary>
        static readonly List<Vector2> spots = new List<Vector2>();

        Vector2 rivalAt, rivalGoing, goal, escape;
        float think, seenAgo = 99f, react, stuckFor, sidestep, sideways, slamWait, glance, aimOff;
        Vector2 stuckAt;
        bool wasCursed, escaping;

        public Brain(CurseSim sim, int me, float skill, int seed)
        {
            this.sim = sim; this.me = me; this.skill = Mathf.Clamp01(skill);
            luck = new System.Random(seed);
            rivalAt = sim.Guests[1 - me].At;
            goal = sim.Guests[me].At;
            wasCursed = sim.Holder == me;
        }

        static Brain()
        {
            foreach (var d in House.Doors) spots.Add(d.At);
            foreach (int c in Paths.Floor)
            {
                var p = Paths.Point(c);
                bool near = false;
                foreach (var s in spots) near |= (s - p).sqrMagnitude < 2.6f;
                if (!near && (House.Settle(p, 0.62f, null) - p).sqrMagnitude < 1e-6f) spots.Add(p);
            }
        }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Roll() => (float)luck.NextDouble();
        float Roll(float a, float b) => a + (b - a) * Roll();

        public Pad Think(float dt)
        {
            Guest g = sim.Guests[me], rival = sim.Guests[1 - me];
            bool cursed = sim.Holder == me;
            if (cursed != wasCursed) { wasCursed = cursed; escaping = false; think = 0f; react = By(0.45f, 0.12f); }
            react -= dt; slamWait -= dt; glance -= dt; think -= dt; seenAgo += dt;

            float gap = (rival.At - g.At).magnitude;
            bool open = House.Sees(g.At, rival.At, sim.Shut);
            bool sees = open && (Mathf.Abs(Mathf.DeltaAngle(g.Yaw, CurseSim.Bearing(rival.At - g.At))) < 65f || gap < 3f);
            // So does a pulse, once it has got there.
            bool shown = CurseSim.Shows(g.Pulse, g.PulseFrom, rival.At) > 0.4f;
            if (cursed || sees || shown || gap < By(5f, 8.5f)) { rivalAt = rival.At; rivalGoing = rival.Going; seenAgo = 0f; }
            else if (seenAgo < 1.2f) rivalAt = House.Settle(rivalAt + rivalGoing * dt, Rules.Radius, null);

            if (think <= 0f)
            {
                think = By(0.26f, 0.13f);
                if (cursed) Chase(g); else Flee(g);
            }
            var pad = cursed ? Hunt(g, gap, open, dt) : Run(g, gap, open, dt);
            Tricks(g, cursed, gap, ref pad, dt);
            return pad;
        }

        /// <summary>What can be done only now and then.</summary>
        void Tricks(Guest g, bool cursed, float gap, ref Pad pad, float dt)
        {
            if (react > 0f) return;
            if (cursed) { if (sim.CanFreeze && (sim.It - g.At).magnitude < By(2.4f, 3.4f) && Roll() < By(1.2f, 7f) * dt) pad.Trick = true; }
            else
            {
                if (g.TrickWait <= 0f && g.Safe <= 0f && seenAgo < 0.3f && gap < By(3.6f, 4.6f) && Roll() < By(0.8f, 5f) * dt) pad.Trick = true;
                // Lost sight of them.
                if (g.PulseWait <= 0f && seenAgo > By(6f, 3.5f) && Roll() < By(0.15f, 0.8f) * dt) pad.Pulse = true;
            }
        }

        // ---------------------------------------------------------------- cursed

        void Chase(Guest g)
        {
            // Where they'll be by the time it gets there, round it rather than past it.
            float gap = (rivalAt - g.At).magnitude;
            goal = House.Settle(rivalAt + rivalGoing * Mathf.Min(gap / 9f, 0.55f) * skill, Rules.Radius, null);
            // No good running after someone who can't be touched yet.
            if (sim.Free.Safe > 1.5f && gap < 6f) goal = g.At;
            route.Measure(goal, sim.Shut, 4f, sim.It, By(1.6f, 4f), By(2f, 3f));

            // When it gets this close, all that counts is a way out, and sticking to it.
            its.Measure(sim.It);
            float near = its.To(g.At), pace = Mathf.Max(sim.ItSpeed, 2f);
            float closing = Vector2.Dot(g.Going, (sim.It - g.At).normalized) + sim.ItSpeed;
            if (near > (escaping ? By(4.4f, 5.6f) : By(2.4f, 3f) + Mathf.Max(0f, closing) * By(0.32f, 0.4f)) || gap < 3f && sim.Free.Safe <= 0f && near > 2f) { escaping = false; return; }
            mine.Measure(g.At, sim.Shut, 4f, sim.It, 5f, 2.2f);
            float best = float.MinValue;
            var pick = escape;
            foreach (var s in spots)
            {
                float far = mine.To(s);
                if (far > 16f || far < 1.5f) continue;
                float lead = its.To(s) / pace - far / 5f;
                float worth = Mathf.Min(lead, 2.5f) * 3f - Mathf.Min(route.To(s), 25f) * 0.25f + Roll(0f, By(1.8f, 0.6f));
                if (escaping && (s - escape).sqrMagnitude < 0.5f) worth += 3f;
                if (worth > best) { best = worth; pick = s; }
            }
            escape = pick;
            escaping = true;
            route.Measure(escape, sim.Shut, 4f, sim.It, 5f, 2.2f);
        }

        Pad Hunt(Guest g, float gap, bool open, float dt)
        {
            bool reach = open && gap < 3f;
            var next = !escaping && open && gap < 3.2f && Paths.Straight(g.At, rivalAt) ? rivalAt : route.Next(g.At, 3.2f);
            var look = reach ? rivalAt + rivalGoing * Mathf.Min(gap / Rules.LungeSpeed, 0.25f) * By(0.3f, 1f) : next;
            var pad = Steer(g, look, react > 0f ? (Vector2?)null : next, By(300f, 620f), dt);
            float off = Mathf.Abs(Mathf.DeltaAngle(g.Yaw, CurseSim.Bearing(look - g.At)));
            if (reach && react <= 0f && g.LungeWait <= 0f && sim.Free.Safe <= 0f && gap < By(2.2f, 2.75f) && off < By(24f, 11f) && Roll() < By(3f, 14f) * dt) pad.Fire = true;
            return pad;
        }

        // ---------------------------------------------------------------- not cursed

        void Flee(Guest g)
        {
            // It's on their side: the other one has to go round it. The dying lamps show where it is.
            bool feels = CurseSim.Shows(g.Pulse, g.PulseFrom, sim.It) > 0.4f || (sim.It - g.At).magnitude < By(4f, 9f) && Roll() < By(0.4f, 1f);
            theirs.Measure(rivalAt, sim.Shut, 3.8f, sim.It, feels ? 5f * skill : 0f);
            mine.Measure(g.At, sim.Shut, 3.8f);
            float best = float.MinValue, from = theirs.To(g.At);
            var pick = goal;
            foreach (var s in spots)
            {
                float a = mine.To(s), b = theirs.To(s);
                if (a > 26f) continue;
                float lead = b - a * 1.08f;
                float worth = Mathf.Min(b, 22f) + Mathf.Min(lead, 9f) * 0.8f - (lead < 0.8f ? 14f : 0f) + Roll(0f, By(5f, 1.5f));
                if (from > 12f) worth -= a * 0.7f; // no need to run about
                if ((s - goal).sqrMagnitude < 0.5f) worth += 2.2f;
                if (worth > best) { best = worth; pick = s; }
            }
            goal = pick;
            route.Measure(goal, sim.Shut, 3.8f, rivalAt, 3.2f, 3.4f);
        }

        Pad Run(Guest g, float gap, bool open, float dt)
        {
            var next = route.Next(g.At, 3.4f);
            bool there = (goal - g.At).magnitude < 0.5f, calm = there || theirs.To(g.At) > 13f;
            var look = there ? rivalAt : next;
            // A look over the shoulder now and then.
            if (!there && glance < -By(3.5f, 2.2f) && gap > 5f) glance = 0.35f;
            if (glance > 0f && gap > 4f) look = rivalAt;
            var pad = Steer(g, look, react > 0f || there ? (Vector2?)null : next, calm ? 260f : By(300f, 560f), dt);

            if (slamWait <= 0f && gap < 8.5f && gap > 1.3f && sim.Free == g)
            {
                int d = sim.DoorInReach(g.At);
                if (d >= 0)
                {
                    Vector2 door = House.Doors[d].At - g.At, to = rivalAt - g.At;
                    bool between = House.Doors[d].Across ? door.x * to.x > 0f && Mathf.Abs(to.x) > Mathf.Abs(door.x) : door.y * to.y > 0f && Mathf.Abs(to.y) > Mathf.Abs(door.y);
                    bool leaving = Vector2.Dot(g.Going, door) < 0f || g.Going.magnitude < 1f;
                    if (between && leaving && Roll() < By(1.2f, 9f) * dt) { pad.Jump = true; slamWait = By(2f, 0.6f); }
                }
            }
            return pad;
        }

        // ---------------------------------------------------------------- legs and neck

        /// <summary>The buttons that look at one place while walking towards another.</summary>
        Pad Steer(Guest g, Vector2 look, Vector2? walk, float turn, float dt)
        {
            var pad = new Pad();
            var to = look - g.At;
            aimOff = Mathf.Lerp(aimOff, Roll(-1f, 1f) * By(16f, 2f), dt * 3f);
            if (to.sqrMagnitude > 0.01f)
            {
                float off = Mathf.DeltaAngle(g.Yaw, CurseSim.Bearing(to) + aimOff);
                pad.Look = new Vector2(Mathf.Clamp(off * Mathf.Min(1f, dt * 13f), -turn * dt, turn * dt), Mathf.Clamp(-g.Pitch * dt * 5f, -turn * dt, turn * dt));
            }
            if (walk == null || (walk.Value - g.At).sqrMagnitude < 0.02f) { stuckFor = 0f; stuckAt = g.At; return pad; }

            var way = (walk.Value - g.At).normalized;
            stuckFor += dt;
            if ((g.At - stuckAt).sqrMagnitude > 0.16f) { stuckFor = 0f; stuckAt = g.At; }
            if (stuckFor > 0.9f) { stuckFor = 0f; sidestep = 0.3f; sideways = Roll() < 0.5f ? -1f : 1f; }
            if (sidestep > 0f) { sidestep -= dt; way = (way * 0.2f + new Vector2(way.y, -way.x) * sideways).normalized; }
            Vector2 ahead = CurseSim.Heading(g.Yaw + pad.Look.x), right = new Vector2(ahead.y, -ahead.x);
            pad.Move = new Vector2(Vector2.Dot(way, right), Vector2.Dot(way, ahead));
            return pad;
        }
    }
}
