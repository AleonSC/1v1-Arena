using UnityEngine;

namespace Gods.Sim
{
    /// <summary>The computer's god. It only turns its head, spins its planet and pushes the buttons a person has, and sees no more than they do.</summary>
    public sealed class Brain
    {
        enum Goal { None, Tend, Strike, Inspire }

        readonly System.Random luck;
        readonly float turn, wobble, patience, malice, reflex, slack, wits, thrift;
        Goal goal;
        Act how;
        int lot = -1, seen = -1;
        float yaw, pitch, off0, off1, offTo0, offTo1, offIn, think, stuck, notice, rest, still;
        bool started, awake, busy;

        /// <summary>skill: 0 = easy, 1 = hard.</summary>
        public Brain(float skill, int seed)
        {
            luck = new System.Random(seed);
            float By(float easy, float hard) => easy + (hard - easy) * skill;
            turn = By(90f, 260f);       // degrees a second it turns its head
            wobble = By(2.6f, 0.7f);    // degrees it aims wide by
            patience = By(1.7f, 0.25f); // seconds it takes to decide what to do next
            malice = By(0.5f, 1.15f);   // how gladly it gets at the other planet
            reflex = By(1.5f, 0.35f);   // seconds until it sees a meteor
            wits = By(0.35f, 0.7f);     // how often it sees one at all
            slack = By(0.24f, 0.06f);   // how far off just right it leaves the weather
            thrift = By(24f, 6f);       // how much faith it likes to keep
        }

        float Any(float from, float to) => from + (to - from) * (float)luck.NextDouble();
        bool Yes(float p) => luck.NextDouble() < p;

        /// <summary>0 at the edge of what this god can see of a planet, 1 in the middle of it.</summary>
        static float Facing(Creation c, int who, int planet, int lot)
        {
            Vector3 way = c.Way(planet, lot), to = (Table.Eye(who) - (Table.Planet(planet) + way * Table.Radius)).normalized;
            return Vector3.Dot(way, to);
        }

        /// <summary>How much people would be better off if it looked after this lot.</summary>
        static float Need(Creation c, int me, int i)
        {
            var g = c.G[me];
            var l = g.Lots[i];
            float off = Mathf.Abs(l.Wet), worth = l.Folk;
            if (l.Folk <= 0f)
            {
                // Somewhere to go for the ones next door
                float next = 0f;
                foreach (int n in Globe.Near[i]) next = Mathf.Max(next, g.Lots[n].Folk);
                if (next < 0.7f || l.Scar > 0.6f) return 0f;
                worth = 0.9f;
                if (l.Green && !l.Frozen) return 0f;
            }
            if (l.Frozen) return worth * 1.6f + (i == g.Pad ? 6f : 0f);
            return worth * Mathf.Max(0f, off - 0.18f) * (off > Rules.Green - 0.08f ? 2f : 0.8f);
        }

        void Choose(Creation c, int me)
        {
            var g = c.G[me];
            var o = c.G[1 - me];
            goal = Goal.None; lot = -1;
            float best = 0.12f;
            for (int i = 0; i < Globe.Lots; i++)
            {
                float now = Need(c, me, i) * (0.55f + 0.45f * Mathf.Clamp01(Facing(c, me, me, i) + 0.5f)) * Any(0.8f, 1.2f);
                if (now > best) { best = now; goal = Goal.Tend; lot = i; }
            }
            float spare = g.Faith - (o.Count > 0f ? 0f : thrift);
            // They are about to leave: whatever it takes
            if (o.Count > 0f)
            {
                if (g.Faith >= c.MeteorCost(me)) { goal = Goal.Strike; how = Act.None; lot = o.Pad; return; }
            }
            int silly = 0; foreach (var l in g.Lots) if (l.Silly) silly++;
            if (g.Faith >= Rules.GoodCosts && (silly >= 3 || g.Pad >= 0 && g.Lots[g.Pad].Silly || spare > Rules.GoodCosts + 12f && g.Age == 3 && Yes(0.25f)) && 3f > best)
            {
                int where = -1; float most = 0.2f;
                for (int i = 0; i < Globe.Lots; i++) { float v = Facing(c, me, me, i) * (g.Lots[i].Silly ? 1f : 0.3f) * (i == g.Pad ? 2f : 1f); if (v > most) { most = v; where = i; } }
                if (where >= 0) { goal = Goal.Inspire; lot = where; return; }
            }
            if (spare < 0f && g.Ember == 0 || best > 1.5f / malice) return;
            // What would hurt most, of what it can see
            for (int i = 0; i < Globe.Lots; i++)
            {
                if (Facing(c, me, 1 - me, i) < 0.28f) continue;
                var l = o.Lots[i];
                float around = l.Folk; foreach (int n in Globe.Near[i]) around += o.Lots[n].Folk * 0.4f;
                void Offer(Act what, float cost, float worth)
                {
                    if (g.Faith < cost) return;
                    float now = worth * malice * Any(0.5f, 1.3f) * (g.Faith > 60f ? 2f : 1f) * (o.Work > g.Work ? 1.4f : 1f);
                    if (now > best) { best = now; goal = Goal.Strike; how = what; lot = i; }
                }
                if (l.Folk > 0f || i == o.Pad) Offer(Act.None, c.MeteorCost(me), l.Folk * 0.32f + (i == o.Pad ? 2.6f : 0f) + (g.Ember > 0 ? 0.5f : 0f));
                if (around > 3f && !l.Frozen) Offer(Act.Ice, Rules.IceCosts, around * 0.15f + (i == o.Pad ? 1.2f : 0f));
                if (l.Folk > 0f && l.Idea == 0f) Offer(Act.Bad, Rules.BadCosts, around * 0.19f + (i == o.Pad ? 1f : 0f));
            }
        }

        public Gesture Think(Creation c, int me)
        {
            const float dt = Rules.Frame;
            var g = c.G[me];
            if (!started) { started = true; yaw = g.Yaw; pitch = g.Pitch; think = Any(0.4f, 1.1f); }
            var s = new Gesture { Yaw = yaw, Pitch = pitch };
            if (c.Over) return s;
            if ((offIn -= dt) <= 0f) { offIn = Any(0.3f, 0.8f); offTo0 = Any(-1f, 1f) * wobble; offTo1 = Any(-1f, 1f) * wobble; }
            off0 += (offTo0 - off0) * 4f * dt; off1 += (offTo1 - off1) * 4f * dt;
            rest -= dt; stuck += dt;
            int before = g.Held.Buttons;

            // Something's coming
            int rock = -1; float near = 99f;
            for (int k = 0; k < Creation.Rocks; k++) if (!c.R[k].Free && c.R[k].From != me && c.R[k].Flight - c.R[k].Age < near) { near = c.R[k].Flight - c.R[k].Age; rock = k; }
            if (rock != seen) { seen = rock; notice = reflex * Any(0.6f, 1.5f); awake = Yes(g.Count > 0f ? wits + 0.4f * (1f - wits) + 0.1f : wits); }
            if (rock >= 0 && awake && (notice -= dt) <= 0f)
            {
                Aim(ref s, me, c.R[rock].At, 1.4f);
                // It may have to let go of the sun first
                if (c.Catchable(me) == rock && rest <= 0f) { if ((before & 1) == 0) { s.Use = true; rest = 0.25f; } }
                return s;
            }

            think -= dt;
            if (think <= 0f || goal == Goal.None && think > patience)
            {
                Goal was = goal; int l0 = lot;
                Choose(c, me);
                think = goal == Goal.None ? patience * Any(0.6f, 1.2f) : Any(1.6f, 2.6f);
                if (was != goal || l0 != lot) { stuck = 0f; busy = false; still = patience * Any(0.3f, 0.8f); }
            }
            if (stuck > 6f) { goal = Goal.None; think = 0f; stuck = 0f; }
            if (goal == Goal.None || (still -= dt) > 0f)
            {
                // Meanwhile it keeps an eye on what comes over the table
                Aim(ref s, me, Table.Planet(me) + Vector3.up * 0.2f, 0.4f);
                return s;
            }

            int planet = goal == Goal.Strike ? 1 - me : me;
            Vector3 at = c.Place(planet, lot);
            float seenBy = Facing(c, me, planet, lot);
            if (planet == me && seenBy < 0.6f)
            {
                // Round with it, where it can be seen
                Vector3 d = c.Way(me, lot), e = (Table.Eye(me) - Table.Planet(me)).normalized, round = Vector3.Cross(d, e);
                if (round.sqrMagnitude < 0.04f && seenBy < 0f) round = Table.Right(me);
                s.Spin = Vector2.ClampMagnitude(new Vector2(-round.y, Vector3.Dot(round, Table.Right(me))) * 3f, 1f);
            }
            if (planet != me && seenBy < 0.2f && lot != c.G[planet].Pad) { goal = Goal.None; think = Any(0.1f, 0.4f); return s; }
            Aim(ref s, me, seenBy < 0.15f ? Table.Planet(me) + Vector3.up * 0.1f : at, 1f);
            var on = g.On;
            bool there = on.Planet == planet && on.Lot == lot && (seenBy > 0.15f || planet != me);
            if (goal == Goal.Tend)
            {
                var l = g.Lots[lot];
                bool close = on.Planet == me && Vector3.Angle(on.At - Table.Planet(me), c.Way(me, lot)) < 24f;
                if (l.Ice <= 0f && Mathf.Abs(l.Wet) < slack) { goal = Goal.None; think = patience * Any(0.3f, 0.9f); return s; }
                if (!close) return s;
                stuck = Mathf.Max(0f, stuck - dt);
                if (l.Ice > 0f || l.Wet > 0f) s.Use = rest <= 0f || (before & 1) != 0; else s.Cool = true;
                return s;
            }
            if (goal == Goal.Strike && how == Act.None)
            {
                if (there && rest <= 0f && (before & 1) == 0) { s.Use = true; rest = 0.25f; think = Mathf.Min(think, c.G[1 - me].Count > 0f ? 0.1f : 0.35f); }
                return s;
            }
            Act want = goal == Goal.Inspire ? Act.Good : how;
            bool did = busy;
            busy = g.Act == want;
            if (did && !busy) { goal = Goal.None; think = patience * Any(0.4f, 1f); rest = 0.3f; return s; } // done, or it came to nothing
            if (g.Faith < c.Cost(me, want)) { goal = Goal.None; return s; }
            if (!busy && (!there || rest > 0f || g.Wait > 0f)) return s;
            if (want == Act.Ice) s.Cool = busy || (before & 2) == 0; else s.Say = busy || (before & 4) == 0;
            think = Mathf.Max(think, 0.1f);
            return s;
        }

        void Aim(ref Gesture s, int me, Vector3 at, float quick)
        {
            Table.Look(me, at, out float toYaw, out float toPitch);
            float step = turn * quick * Rules.Frame;
            // Fast at first, then slower: that's how a mouse is moved
            yaw += Mathf.Clamp((toYaw + off0 * 0.5f - yaw) * 0.17f, -step, step);
            pitch += Mathf.Clamp((toPitch + off1 * 0.5f - pitch) * 0.17f, -step, step);
            yaw = Mathf.Clamp(yaw, -Rules.Widest, Rules.Widest); pitch = Mathf.Clamp(pitch, -Rules.Down, Rules.Up);
            s.Yaw = yaw; s.Pitch = pitch;
        }
    }
}
