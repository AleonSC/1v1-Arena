using UnityEngine;

namespace Tiny.Sim
{
    /// <summary>
    /// The computer players. They press the same buttons as a person, and only act on what someone in their place could see or hear.
    /// </summary>
    public abstract class Brain
    {
        protected readonly TownSim sim;
        /// <summary>0 = easy, 1 = hard.</summary>
        protected readonly float skill;
        protected readonly System.Random luck;
        protected int heard;

        protected Brain(TownSim sim, float skill, int seed) { this.sim = sim; this.skill = Mathf.Clamp01(skill); luck = new System.Random(seed); }

        public abstract Pad Think(float dt);

        protected float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        protected float Roll() => (float)luck.NextDouble();
        protected float Roll(float a, float b) => a + (b - a) * Roll();
    }

    /// <summary>Plays the tiny one: from cover to cover to the nearest gems, out from under the hand, and into hiding once it's noticed.</summary>
    public sealed class TinyBrain : Brain
    {
        readonly Paths route = new Paths();
        float think, hide, patience = 2f, react, stuckFor, sidestep, sideways = 1f, linger;
        Vector2 stuckAt;
        Strike minding;
        bool brace;

        public TinyBrain(TownSim sim, float skill, int seed) : base(sim, skill, seed) { }

        public override Pad Think(float dt)
        {
            var me = sim.Runner;
            var pad = new Pad();
            think -= dt; hide -= dt;
            if (me.Down > 0f || me.Hop > 0f) return pad;
            bool covered = !me.Exposed && (me.InCrack || sim.Indoors(me.At) || Town.Under(me.At, sim.Broken) >= 0);

            if (me.Riding >= 0)
            {
                linger += dt;
                pad.Fire = linger > 1.2f && Roll() < 0.1f;
                Steer(ref pad, null, me.At + TownSim.Heading(me.Yaw), dt);
                return pad;
            }
            linger = 0f;

            if (Dodge(ref pad, dt)) return pad;

            if (think <= 0f)
            {
                think = By(0.5f, 0.3f);
                Decide(covered);
            }
            if (me.Digging >= 0 && me.Shown <= 0f && (!me.Exposed || me.Seen < 0.95f)) { Steer(ref pad, null, sim.GemAt(me.Digging), dt); return pad; }
            bool sit = hide > 0f && covered && (route.Done || me.Seen < 0.9f && me.Shown <= 0f);
            if (me.Shown > 0f && me.Decoys > 0 && !covered && Roll() < dt * By(0.3f, 0.9f)) pad.Fire = sim.Boardable(me.At) < 0;
            if (sit || route.Done) { Steer(ref pad, null, me.At + TownSim.Heading(me.Yaw), dt); return pad; }
            var next = route.Next(me.At, me.InCrack);
            Steer(ref pad, next, next, dt);
            return pad;
        }

        /// <summary>Out from under a hand that comes down.</summary>
        bool Dodge(ref Pad pad, float dt)
        {
            var me = sim.Runner;
            var it = sim.Giant;
            if (it.Doing == Strike.None || it.Landed || it.T < 0f) { minding = Strike.None; return false; }
            if (minding == Strike.None) { minding = it.Doing; react = By(0.34f, 0.17f) * Roll(0.8f, 1.35f); brace = Roll() < By(0.35f, 0.9f); }
            if (it.T < react || me.InCrack) return false;
            if (it.Doing == Strike.Fist && (me.At - it.Target).magnitude > Rules.FistWide + 2.5f)
            {
                pad.Crouch = brace;
                return brace;
            }
            if (sim.Indoors(me.At) || sim.Beside(me.At, it.Doing, it.Target) > 0.7f) return false;
            // Whichever way is out of there soonest.
            Vector2 best = Vector2.up;
            float most = float.MinValue;
            for (int i = 0; i < 12; i++)
            {
                var way = TownSim.Heading(i * 30f);
                float good = 0f;
                for (int k = 1; k <= 3; k++)
                {
                    var p = me.At + way * k * 1.1f;
                    if (!Town.Free(p, Rules.Radius, true, sim.Broken)) { good -= 4f; break; }
                    good = sim.Beside(p, it.Doing, it.Target) + k * 0.1f;
                    if (Town.ToCrack(p, out _, out _) < 0.3f) good += 2f;
                }
                if (good > most) { most = good; best = way; }
            }
            Head(ref pad, best);
            pad.Jump = me.DiveRest <= 0f && me.Dive <= 0f;
            return true;
        }

        void Decide(bool covered)
        {
            var me = sim.Runner;
            float shy = Mathf.Lerp(2.2f, 0.5f, Mathf.InverseLerp(90f, 20f, sim.Clock));
            route.Measure(me.At, me.InCrack, shy, sim);
            float afraid = By(0.85f, 0.62f) + 0.2f * Mathf.InverseLerp(60f, 15f, sim.Clock);
            bool noticed = me.Shown > 0f || me.Seen > afraid;
            if (noticed && !covered)
            {
                int spot = route.Cover(sim);
                if (spot >= 0) { route.Take(spot); hide = Roll(1f, 2.4f) * (me.Shown > 0f ? 1.5f : 1f); return; }
            }
            if (hide > 0f && covered) { if (me.Seen < 0.12f && me.Shown <= 0f && Roll() < 0.3f) hide = 0f; else { route.Drop(); return; } }
            // The gem that costs least to get to.
            int best = -1;
            float least = Paths.Far;
            for (int i = 0; i < sim.Gems.Length; i++)
            {
                if (sim.Got[i] || sim.Gems[i] == Town.TrainGem) continue;
                float f = route.To(sim.GemAt(i)) + Roll(0f, 2f);
                if (f < least) { least = f; best = i; }
            }
            if (best < 0) return;
            int to = Paths.Nearest(sim.GemAt(best));
            // Not while they're looking: better wait a moment.
            if (covered && patience > 0f && route.Barest(to, sim) > By(0.75f, 0.35f)) { patience -= By(0.5f, 0.3f); route.Drop(); return; }
            if (!covered) patience = By(3f, 6f) * Mathf.InverseLerp(20f, 90f, sim.Clock);
            route.Take(to);
        }

        void Head(ref Pad pad, Vector2 way)
        {
            Vector2 ahead = TownSim.Heading(sim.Runner.Yaw), right = new Vector2(ahead.y, -ahead.x);
            pad.Move = new Vector2(Vector2.Dot(way, right), Vector2.Dot(way, ahead));
        }

        void Steer(ref Pad pad, Vector2? walk, Vector2 look, float dt)
        {
            var me = sim.Runner;
            var aim = look - me.At;
            float turn = 420f * dt;
            if (aim.sqrMagnitude > 0.02f) pad.Look.x = Mathf.Clamp(Mathf.DeltaAngle(me.Yaw, TownSim.Bearing(aim)) * Mathf.Min(1f, dt * 9f), -turn, turn);
            if (!walk.HasValue || aim.sqrMagnitude < 0.01f) { stuckFor = 0f; return; }
            var way = aim.normalized;
            stuckFor += dt;
            if ((me.At - stuckAt).sqrMagnitude > 0.09f) { stuckFor = 0f; stuckAt = me.At; }
            if (stuckFor > 0.7f) { stuckFor = 0f; sidestep = 0.35f; sideways = -sideways; think = 0f; }
            if (sidestep > 0f) { sidestep -= dt; way = (way * 0.3f + new Vector2(way.y, -way.x) * sideways).normalized; }
            Head(ref pad, way);
            // On tiptoe where they could be seen, when there's no hurry.
            pad.Crouch = !me.InCrack && me.Exposed && me.Seen > 0.45f && me.Shown <= 0f && sim.Clock > 60f && skill > 0.5f && aim.magnitude < 0.2f;
        }
    }

    /// <summary>Plays the giant: sweeps the town with its eyes, slaps where the tiny one is going to be, and looks under roofs.</summary>
    public sealed class GiantBrain : Brain
    {
        Vector2 last = new Vector2(0f, 10f), going, watch, miss;
        float age = 99f, aware, dwell, wander, peek, thump, wait;
        int house = -1;
        bool fooled, tried;

        public GiantBrain(TownSim sim, float skill, int seed) : base(sim, skill, seed) { thump = Roll(8f, 20f); }

        public override Pad Think(float dt)
        {
            var it = sim.Giant;
            var pad = new Pad();
            Notice(dt);
            thump -= dt; wait -= dt;
            bool sees = age < 0.12f;
            Vector2 want;
            float lean = 0.35f;

            if (sees)
            {
                tried = false;
                float lead = Rules.Windup(sim.Fits(it.InReach(last)) ? Strike.Palm : Strike.Finger) * By(0.2f, 0.62f);
                want = last + going * lead + miss;
                if (it.Doing == Strike.None && wait <= 0f && (it.Aim - want).magnitude < By(2.2f, 1.2f) && (it.InReach(want) - want).magnitude < 0.6f)
                {
                    pad.Fire = true;
                    wait = it.Hurt + By(1.1f, 0.25f) * Roll(0.6f, 1.4f);
                    miss = new Vector2(Roll(-1f, 1f), Roll(-1f, 1f)) * By(3.6f, 1.7f);
                }
                // Someone in an opened house: keep the lid off.
                if (it.Roof >= 0 && Town.Houses[it.Roof].Has(last)) { pad.Aim = true; lean = 1f; }
            }
            else if (age < By(3.5f, 6f) && !tried)
            {
                want = last;
                int h = Town.HouseAt(last);
                if (h >= 0 && !Town.Houses[h].Fixed)
                {
                    if (house != h) { house = h; peek = 0f; }
                    peek += dt;
                    lean = 1f;
                    want = Town.Houses[h].Mid;
                    pad.Aim = it.Roof == h || sim.Liftable() == h;
                    if (it.Open == h && it.Doing == Strike.None && wait <= 0f && Roll() < dt * By(0.4f, 1.2f))
                    {
                        // A guess: under one of the tables.
                        for (int i = 0; i < Town.Things.Length; i++) if (Town.Things[i].In == h && !sim.Broken[i] && Town.Of(Town.Things[i].What).Shelter && Roll() < 0.6f) want = Town.Things[i].At;
                        if ((it.Aim - want).magnitude < 1.4f) { pad.Fire = true; wait = 0.6f; }
                    }
                    if (peek > By(3f, 4.2f)) tried = true; else age = Mathf.Min(age, 1f);
                }
                else
                {
                    int cover = Town.Under(last, sim.Broken);
                    bool crack = Town.ToCrack(last, out _, out _) < 0.7f;
                    if (cover >= 0 && !crack)
                    {
                        want = Town.Things[cover].At;
                        if (it.Doing == Strike.None && wait <= 0f && (it.Aim - want).magnitude < 1.2f) { pad.Fire = true; wait = By(1.2f, 0.5f); tried = Roll() < 0.3f; }
                    }
                    else if (it.FistRest <= 0f && it.Doing == Strike.None && age > 0.5f) { pad.Jump = Roll() < dt * 3f; }
                }
            }
            else
            {
                // Nothing to go on: keep the eyes moving, over the gems that are left.
                dwell -= dt;
                if (dwell <= 0f)
                {
                    dwell = Roll(1.2f, 2.8f);
                    watch = new Vector2(Roll(-26f, 26f), Roll(-18f, 18f));
                    for (int tries = 0; tries < 4; tries++)
                    {
                        int g = luck.Next(sim.Gems.Length);
                        if (sim.Got[g] || sim.Gems[g] < Town.GemSpots.Length && Town.GemSpots[sim.Gems[g]].In >= 0 && Roll() < 0.6f) continue;
                        watch = sim.GemAt(g); break;
                    }
                }
                want = watch;
                if (thump <= 0f && it.FistRest <= 0f && it.Doing == Strike.None) { pad.Jump = true; thump = Roll(3f, 12f); }
            }
            Turn(ref pad, want, lean, dt);
            return pad;
        }

        void Turn(ref Pad pad, Vector2 want, float lean, float dt)
        {
            var it = sim.Giant;
            var eye = it.Eye;
            Vector2 flat = new Vector2(eye.x, eye.z), now = it.Aim - flat, then = want - flat;
            float speed = By(70f, 170f) * dt;
            pad.Look = new Vector2(
                Mathf.Clamp(Mathf.DeltaAngle(TownSim.Bearing(now), TownSim.Bearing(then)) * Mathf.Min(1f, dt * 10f), -speed, speed),
                Mathf.Clamp((Mathf.Atan2(eye.y, now.magnitude) - Mathf.Atan2(eye.y, then.magnitude)) * Mathf.Rad2Deg * Mathf.Min(1f, dt * 10f), -speed, speed));
            // To the side of the table it's nearest to.
            float best = Mathf.Atan2(want.x / (Town.East + Rules.StandOff), want.y / (Town.North + Rules.StandOff)) * Mathf.Rad2Deg, off = Mathf.DeltaAngle(it.Round, best);
            float gap = (want - it.Stand).magnitude;
            if (gap > Rules.Reach - 6f || Mathf.Abs(off) > 70f && gap > 34f) pad.Move.x = -Mathf.Sign(off);
            pad.Move.y = Mathf.Clamp((lean - it.Lean) * 6f, -1f, 1f);
        }

        void Notice(float dt)
        {
            var r = sim.Runner;
            age += dt;
            for (; heard < sim.MomentCount; heard++)
            {
                if (heard < sim.MomentCount - TownSim.Kept) continue;
                var m = sim.Moments[heard % TownSim.Kept];
                if (m.Kind == Happening.Gem || m.Kind == Happening.Rattle) { if (age > 0.3f) { last = m.Kind == Happening.Gem ? sim.Hint.At : m.At; going = Vector2.zero; age = 0.2f; tried = false; } }
                if (m.Kind == Happening.Windup) fooled = Roll() < By(0.9f, 0.35f);
            }
            bool sure = r.Shown > 0f || r.Rattled > 0f;
            if (r.Exposed)
            {
                float speed = r.Going.magnitude, rate = speed < 0.3f ? 0.12f : r.Duck ? 0.4f : 1.3f;
                aware = Mathf.Min(1.4f, aware + dt * rate * By(0.35f, 0.85f) * (r.Posing ? 0f : 1f) * sim.Watched(r.At, 0.6f));
            }
            else aware = Mathf.Max(0f, aware - dt * 0.8f);
            if (fooled && sim.Decoy.Left > 0f && sim.Watched(sim.Decoy.At, 0.5f) > 0f) { last = sim.Decoy.At; going = TownSim.Heading(sim.Decoy.Yaw) * Rules.DecoySpeed; age = 0f; return; }
            if (!(sure || r.Exposed && aware >= 1f)) return;
            last = r.At;
            going = Vector2.Lerp(going, r.Going, Mathf.Clamp01(dt * By(3f, 8f)));
            age = 0f;
        }
    }
}
