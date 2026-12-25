using UnityEngine;

namespace Cats.Sim
{
    /// <summary>
    /// The computer player. It presses the same buttons as a person: goes for what's worth most for the time it takes, sneaks up on it,
    /// winds up and pounces, and bowls the other cat over when that one has something and is close by.
    /// </summary>
    public sealed class Brain
    {
        readonly GiftSim sim;
        readonly int who;
        /// <summary>0 = easy, 1 = hard.</summary>
        readonly float skill;
        readonly System.Random luck;
        readonly Field way = new Field(Field.Cat);

        int prey = -1;
        bool rival;
        Vector2 goal, stuckAt, measured = new Vector2(999f, 999f);
        float think, measure, held, hold = 0.3f, rest, stuckFor, sidestep, sideways = 1f, wobble, jump, swatWait, chase, meow, dream, miss;

        public Brain(GiftSim sim, int who, float skill, int seed)
        {
            this.sim = sim; this.who = who; this.skill = Mathf.Clamp01(skill);
            luck = new System.Random(seed);
            wobble = Roll(0f, 20f); meow = Roll(4f, 20f);
        }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Roll(float a, float b) => a + (b - a) * (float)luck.NextDouble();

        public Pad Think(float dt)
        {
            var me = sim.Cats[who];
            var it = sim.Cats[1 - who];
            var pad = new Pad();
            wobble += dt; think -= dt; measure -= dt; rest -= dt; jump -= dt; swatWait -= dt; meow -= dt;
            if (me.Doing == Doing.Stun || me.Doing == Doing.Give) { held = 0f; think = dream = Roll(0f, By(3.4f, 0.1f)); return pad; }
            dream -= dt;
            if (dream > 0f) return pad; // cats do that: looks at nothing for a moment
            if (me.Doing == Doing.Leap || me.Doing == Doing.Miss) { held = 0f; rest = By(1.1f, 0.12f); return pad; }

            if (think <= 0f) { think = By(0.7f, 0.3f); Decide(me, it); }

            Vector2 look;
            float gap;
            bool slow = false;
            var gapIt = it.At - me.At;
            bool close = Mathf.Abs(it.High - me.High) < 0.5f && it.Safe <= 0f && it.Doing != Doing.Stun;

            // The other cat within reach of a paw.
            if (close && me.SwatWait <= 0f && swatWait <= 0f && gapIt.magnitude < Rules.SwatReach * 0.95f && (it.Carry >= 0 || rival || skill > 0.5f && me.Carry >= 0))
            {
                Turn(ref pad, me, gapIt, By(300f, 600f), dt);
                if (Mathf.Abs(Mathf.DeltaAngle(me.View, Garden.Bearing(gapIt))) < 45f) { pad.Swat = true; swatWait = By(1.6f, 0.4f) + Roll(0f, By(1f, 0.3f)); }
                Walk(ref pad, me, me.Carry >= 0 ? Route(me, sim.Owner.At) : gapIt.normalized, dt);
                return pad;
            }

            if (me.Carry >= 0)
            {
                held = 0f;
                var home = sim.Owner.At;
                float far = Far(me, home);
                if (meow <= 0f && me.MeowWait <= 0f && far > By(10f, 6f)) { pad.Meow = true; meow = Roll(3f, 12f); }
                var on = Route(me, home);
                // Not straight past the other cat.
                if (skill > 0.3f && close && it.Carry < 0 && gapIt.magnitude < 2.2f && Vector2.Dot(gapIt.normalized, on) > 0.3f) on = (on + new Vector2(on.y, -on.x) * (Vector2.Dot(gapIt, new Vector2(on.y, -on.x)) > 0f ? -0.9f : 0.9f)).normalized;
                Turn(ref pad, me, on, By(260f, 480f), dt);
                Walk(ref pad, me, on, dt);
                return pad;
            }

            float high, reach;
            Kind kind = Kind.Mouse;
            if (rival) { look = it.At + it.Going * 0.22f; high = it.High; reach = Rules.TackleReach; if (!close && it.Doing != Doing.Stun && it.Safe > 0.7f) { rival = false; think = 0f; } }
            else if (prey >= 0 && sim.Prey[prey].Loose)
            {
                var p = sim.Prey[prey];
                kind = p.Kind; reach = Rules.Grab[(int)kind]; high = p.High;
                look = p.At + p.Going * 0.2f;
            }
            else if (prey >= 0 && sim.Prey[prey].State != Life.Gone && sim.Prey[prey].State != Life.Carried)
            {
                // It has gone in: wait by the hole for a bit, or look for something else.
                look = sim.Prey[prey].At; high = 0f; reach = 0f;
                if (think > By(0.7f, 0.3f) * 0.5f && chase > 2f) { prey = -1; think = 0f; }
            }
            else { look = goal; high = 0f; reach = 0f; think = Mathf.Min(think, 0.1f); }
            goal = look;
            chase += dt;

            var to = look - me.At;
            gap = to.magnitude;
            bool lying = !rival && prey >= 0 && sim.Prey[prey].State == Life.Dazed;
            bool clear = Garden.Ray(new Vector3(me.At.x, me.High + 0.24f, me.At.y), new Vector3(look.x, high + 0.12f, look.y), 0.03f) >= 0.97f;
            float off = Mathf.Abs(Mathf.DeltaAngle(me.View, Garden.Bearing(to)));

            // Up to the owner's fish: a paw over the edge does it.
            if (!rival && prey >= 0 && kind == Kind.Fish && !lying && sim.Prey[prey].Loose)
            {
                var edge = Garden.Pond + Vector2.Scale((look - Garden.Pond).normalized, Garden.PondHalf) * 1.13f;
                float reachIt = (look - (me.At + Garden.Heading(me.View) * 0.35f)).magnitude;
                Turn(ref pad, me, to, By(240f, 460f), dt);
                if (reachIt < Rules.HookReach * By(0.8f, 0.95f) && off < 30f && me.SwatWait <= 0f && rest <= 0f) { pad.Swat = true; rest = By(0.7f, 0.15f); }
                if ((edge - me.At).magnitude > 0.18f) { pad.Sneak = gap < 2.2f; Walk(ref pad, me, Route(me, edge), dt); }
                if (chase > 14f) { prey = -1; think = 0f; }
                return pad;
            }

            float pounce = Mathf.Lerp(Leap(0f), Leap(1f), 0.85f);
            bool facing = false; // the rat's teeth
            if (!rival && prey >= 0 && kind == Kind.Rat && !lying)
            {
                var p = sim.Prey[prey];
                facing = Mathf.Abs(Mathf.DeltaAngle(p.Yaw, Garden.Bearing(me.At - p.At))) < Rules.RatFront + 12f;
                if (facing && skill < 0.35f && Roll(0f, 1f) < 0.3f * dt) facing = false;
            }

            if (reach > 0f && !lying && clear && gap < pounce + 0.3f && high - me.High < 1.2f && rest <= 0f && !facing)
            {
                // Down, wiggle, go.
                Turn(ref pad, me, Garden.Heading(Garden.Bearing(to) + miss), By(200f, 520f), dt);
                if (held <= 0f) hold = Mathf.Clamp(Mathf.InverseLerp(Leap(0f), Leap(1f), gap) * Rules.WindTime, 0.03f, Rules.WindTime) + Roll(0f, By(0.5f, 0.05f));
                if (held <= 0f) miss = Roll(-1f, 1f) * By(26f, 3f);
                held += dt;
                bool aimed = off < By(30f, 8f);
                pad.Fire = held < hold || !aimed && held < hold + 0.8f;
                if (!pad.Fire) { held = 0f; rest = 0.1f; }
                return pad;
            }
            held = 0f;

            slow = reach > 0f && !rival && !lying && prey >= 0 && sim.Prey[prey].State == Life.Out && gap < Rules.Ears[(int)kind] * By(0.85f, 1.1f) + 0.3f && skill > 0.15f;
            var on2 = facing && gap < 2.6f ? Round(to, sim.Prey[prey]) : Route(me, look);
            if (gap < 1.2f && clear && !facing) on2 = to.normalized;
            Turn(ref pad, me, gap < 4f && clear ? to : on2, By(260f, 480f), dt);
            pad.Sneak = slow;
            Walk(ref pad, me, on2, dt);
            // Something up on a table, or fluttering overhead.
            if (reach > 0f && high - me.High > 0.45f && gap < 1.3f && jump <= 0f && kind == Kind.Butterfly) { pad.Jump = pad.JumpHeld = true; jump = Roll(0.8f, 1.6f); }
            if (chase > By(9f, 13f)) { prey = -1; rival = false; think = 0f; }
            return pad;
        }

        static float Leap(float wind) => 2f * Mathf.Lerp(Rules.UpLow, Rules.UpFar, wind) / Rules.PounceGravity * Mathf.Lerp(Rules.PounceLow, Rules.PounceFar, wind);

        /// <summary>Round behind it.</summary>
        static Vector2 Round(Vector2 to, Prey p)
        {
            var side = new Vector2(to.y, -to.x).normalized;
            if (Vector2.Dot(side, Garden.Heading(p.Yaw)) > 0f) side = -side;
            return (side + to.normalized * (to.magnitude > 1.7f ? 0.5f : -0.2f)).normalized;
        }

        void Decide(Cat me, Cat it)
        {
            if (me.Carry >= 0) { prey = -1; rival = false; return; }
            float best = 0f; int which = -1; bool him = false;
            for (int i = 0; i < sim.Prey.Length; i++)
            {
                var p = sim.Prey[i];
                if (!p.Loose && p.State != Life.Peep || p.State == Life.Fly && p.High > 1.2f) continue;
                float d = Mathf.Max((p.At - me.At).magnitude, 0.5f);
                float hard = p.State == Life.Dazed ? 0f : p.Kind == Kind.Butterfly ? 4.5f : p.Kind == Kind.Sparrow ? 5f : p.Kind == Kind.Fish ? 4.5f : p.Kind == Kind.Rat ? 5f : 1f;
                if (p.State == Life.Flee) hard += 3f;
                float time = d / Rules.RunSpeed * 1.35f + hard + (sim.Owner.At - p.At).magnitude / (Rules.RunSpeed * Rules.Burden[(int)p.Kind]);
                float worth = Rules.Worth[(int)p.Kind] / time;
                if (p.State == Life.Dazed) worth *= 2f;
                if (i == prey) worth *= 1.5f; // sticks to it
                worth *= Roll(By(0.6f, 0.9f), 1f);
                if (worth > best) { best = worth; which = i; }
            }
            if (it.Carry >= 0 && it.Safe <= 0.3f)
            {
                // Can it be caught up with before it's there?
                float mine = (it.At - me.At).magnitude, left = (it.At - sim.Owner.At).magnitude;
                float worth = Rules.Worth[(int)sim.Prey[it.Carry].Kind];
                if (mine < By(3.5f, 7f) && mine < left * By(0.5f, 0.95f) + 1f)
                {
                    float value = worth * By(0.6f, 1.5f) / (mine / Rules.RunSpeed * 2.5f + 2f + left / Rules.RunSpeed);
                    if (rival) value *= 1.4f;
                    if (value > best) { best = value; him = true; }
                }
            }
            if (him != rival || which != prey) chase = 0f;
            rival = him; prey = him ? -1 : which;
            if (!him && which < 0) goal = new Vector2(Mathf.Sin(wobble * 0.3f) * 6f, Mathf.Cos(wobble * 0.23f) * 5f);
        }

        // ------------------------------------------------------------------ legs

        float Far(Cat me, Vector2 to) { Measure(to); return way.From(me.At); }

        void Measure(Vector2 to)
        {
            if ((to - measured).sqrMagnitude < 0.04f || measure > 0f && (to - measured).sqrMagnitude < 1f) return;
            measured = to; measure = 0.25f;
            way.Measure(to);
        }

        Vector2 Route(Cat me, Vector2 to)
        {
            var gap = to - me.At;
            if (gap.magnitude < 6f && Garden.Ray(new Vector3(me.At.x, me.High + Rules.StepUp + 0.02f, me.At.y), new Vector3(to.x, me.High + Rules.StepUp + 0.02f, to.y), Rules.Radius) >= 1f && !Wet(me.At, to)) return gap.sqrMagnitude < 0.01f ? Vector2.zero : gap.normalized;
            Measure(to);
            var on = way.Way(me.At);
            return on == Vector2.zero ? (gap.sqrMagnitude < 0.01f ? Vector2.zero : gap.normalized) : on;
        }

        static bool Wet(Vector2 a, Vector2 b)
        {
            for (int i = 1; i < 8; i++) if (Garden.Pool(Vector2.Lerp(a, b, i / 8f)) < 1.1f) return true;
            return false;
        }

        void Turn(ref Pad pad, Cat me, Vector2 way, float fast, float dt)
        {
            if (way.sqrMagnitude < 1e-5f) return;
            float miss = Mathf.Sin(wobble * 1.9f) * By(6f, 1.5f);
            pad.Look.x = Mathf.Clamp((Mathf.DeltaAngle(me.View, Garden.Bearing(way)) + miss) * Mathf.Min(1f, dt * By(9f, 15f)), -fast * dt, fast * dt);
            pad.Look.y = Mathf.Clamp(-12f - me.Pitch, -60f * dt, 60f * dt);
        }

        void Walk(ref Pad pad, Cat me, Vector2 on, float dt)
        {
            if (on == Vector2.zero) { stuckFor = 0f; return; }
            stuckFor += dt;
            if ((me.At - stuckAt).sqrMagnitude > 0.12f) { stuckFor = 0f; stuckAt = me.At; }
            if (stuckFor > (pad.Sneak ? 1.1f : 0.5f))
            {
                stuckFor = 0f; sidestep = 0.35f; sideways = -sideways;
                pad.Jump = pad.JumpHeld = true;
            }
            if (sidestep > 0f) { sidestep -= dt; on = (on * 0.3f + new Vector2(on.y, -on.x) * sideways).normalized; pad.JumpHeld = true; }
            Vector2 ahead = Garden.Heading(me.View + pad.Look.x), right = new Vector2(ahead.y, -ahead.x);
            pad.Move = new Vector2(Vector2.Dot(on, right), Vector2.Dot(on, ahead)) * (pad.Sneak ? 1f : By(0.56f, 1f));
        }
    }
}
