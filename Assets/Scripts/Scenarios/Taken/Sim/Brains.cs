using UnityEngine;

namespace Abduction.Sim
{
    /// <summary>
    /// The computer players. They press the same buttons as a person, and only act on what someone in their place could see or hear.
    /// </summary>
    public abstract class Brain
    {
        protected readonly TakenSim sim;
        /// <summary>0 = easy, 1 = hard.</summary>
        protected readonly float skill;
        protected readonly System.Random luck;
        protected readonly Paths route = new Paths();
        protected int heard;
        float stuckFor, sidestep, sideways = 1f, wobble;
        Vector2 stuckAt;

        protected Brain(TakenSim sim, float skill, int seed) { this.sim = sim; this.skill = Mathf.Clamp01(skill); luck = new System.Random(seed); }

        public abstract Pad Think(float dt);

        protected float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        protected float Roll() => (float)luck.NextDouble();
        protected float Roll(float a, float b) => a + (b - a) * Roll();

        /// <summary>Turn towards one spot while walking to another, like a person: not at once, and not exactly.</summary>
        protected void Steer(ref Pad pad, Vector2 at, float yaw, float pitch, Vector2? walk, Vector2 look, float turn, float dt)
        {
            wobble += dt;
            var aim = look - at;
            float miss = Mathf.Sin(wobble * 1.7f) * By(5f, 1.2f);
            if (aim.sqrMagnitude > 0.01f) pad.Look.x = Mathf.Clamp((Mathf.DeltaAngle(yaw, TakenSim.Bearing(aim)) + miss) * Mathf.Min(1f, dt * 13f), -turn * dt, turn * dt);
            pad.Look.y = Mathf.Clamp(-3f - pitch, -60f * dt, 60f * dt);
            if (!walk.HasValue || (walk.Value - at).sqrMagnitude < 0.02f) { stuckFor = 0f; return; }
            var way = (walk.Value - at).normalized;
            stuckFor += dt;
            if ((at - stuckAt).sqrMagnitude > 0.16f) { stuckFor = 0f; stuckAt = at; }
            if (stuckFor > 0.6f) { stuckFor = 0f; sidestep = 0.4f; sideways = -sideways; }
            if (sidestep > 0f) { sidestep -= dt; way = (way * 0.2f + new Vector2(way.y, -way.x) * sideways).normalized; }
            Vector2 ahead = TakenSim.Heading(yaw + pad.Look.x), right = new Vector2(ahead.y, -ahead.x);
            pad.Move = new Vector2(Vector2.Dot(way, right), Vector2.Dot(way, ahead));
        }
    }

    /// <summary>Plays the farmer: keeps out of the light, hides, moves on when it gets warm or loud, and goes for the ship when it's left alone.</summary>
    public sealed class FarmerBrain : Brain
    {
        enum Aim { Refuge, Gun, Racket, Ship, Away }

        readonly Paths mine = new Paths();
        readonly float[] stale = new float[Farm.Hideouts.Length];
        Aim aim = Aim.Refuge;
        int which = -1;
        Vector2 goal, alienAt;
        float think, seenAgo = 99f, tap, react, settle, shotWait, turnBack, noiseWait, theft;
        /// <summary>Sits tight this time, hoping to be missed.</summary>
        bool frozen;

        public FarmerBrain(TakenSim sim, float skill, int seed) : base(sim, skill, seed) { noiseWait = Roll(5f, 25f); theft = Roll(5f, 18f); }

        public override Pad Think(float dt)
        {
            var me = sim.Farmer;
            var it = sim.Alien;
            var pad = new Pad();
            shotWait -= dt; noiseWait -= dt; settle += dt; theft -= dt;
            for (int i = 0; i < stale.Length; i++) stale[i] = Mathf.Max(0f, stale[i] - dt);
            Notice(dt);

            if (me.Held)
            {
                tap -= dt;
                if (tap <= 0f) { tap = 1f / By(4.2f, 7.4f) * Roll(0.8f, 1.25f); pad.Fire = true; }
                return pad;
            }
            float near = it.Out ? (alienAt - me.At).magnitude : 99f;
            bool fresh = it.Out && seenAgo < 0.4f;

            if (me.Hidden >= 0) { pad.Fire = me.In >= 1f && Bolt(near, dt); return pad; }

            // Give them both barrels, or the torch, when they come close.
            bool plain = fresh && near < 12f && Farm.Clear(me.At, it.At, 1.45f, sim.Gone);
            bool gun = plain && me.Shells > 0 && near < By(5f, 7.5f) && it.Down <= 0f && me.Safe <= 0f;
            bool torch = plain && !gun && near < By(6f, 9f) && it.Tough <= 0f && it.Down <= 0f && !me.Flat && me.Torch > 0.25f;
            turnBack = gun || torch && near > 2f ? turnBack + dt : 0f;

            think -= dt;
            if (think <= 0f) { think = By(0.45f, 0.25f); Decide(fresh, near); }

            var next = route.Next(me.At);
            Vector2? walk = next;
            Vector2 look = next;
            if (gun || torch && turnBack < 1.1f)
            {
                look = it.At;
                float off = Mathf.Abs(Mathf.DeltaAngle(me.Yaw, TakenSim.Bearing(it.At - me.At)));
                if (gun && off < 7f && turnBack > By(0.5f, 0.2f) && shotWait <= 0f) { pad.Reload = true; shotWait = 1.2f; }
                pad.Aim = torch && off < 25f;
            }

            // Hands on things.
            var job = sim.InReach(out int at);
            bool here = aim == Aim.Refuge && job == Job.Hide && at == which || aim == Aim.Gun && job == Job.Gun || aim == Aim.Racket && job == Job.Racket && at == which || aim == Aim.Ship && job == Job.Wire;
            float gap = (goal - me.At).magnitude;
            if (here) { pad.Fire = me.Doing != Job.None || Roll() < 0.3f; walk = null; look = aim == Aim.Refuge ? Farm.Hideouts[which].At : aim == Aim.Ship ? sim.Ship.At : aim == Aim.Gun ? goal : Farm.Rackets[which]; }
            else if (gap < 1.6f && aim != Aim.Away) { look = aim == Aim.Refuge ? Farm.Hideouts[which].At : aim == Aim.Racket ? Farm.Rackets[which] : goal; if (gap < 0.25f) walk = null; }

            Steer(ref pad, me.At, me.Yaw, me.Pitch, walk, look, By(280f, 520f), dt);
            if (walk.HasValue)
            {
                bool chased = fresh && near < 9f, lit = me.InBeam > 0f || sim.Ship.State != ShipPhase.Parked && (sim.Ship.At - me.At).magnitude < 7f;
                pad.Jump = (chased || lit || me.Safe > 0f) && pad.Move.y > 0.4f;
                pad.Crouch = !chased && !lit && it.Out && near < By(9f, 14f) && near > 5f && !fresh && gap < 6f && skill > 0.3f;
            }
            return pad;
        }

        /// <summary>Where the alien is, as far as can be told from here.</summary>
        void Notice(float dt)
        {
            var me = sim.Farmer;
            var it = sim.Alien;
            seenAgo += dt;
            for (; heard < sim.MomentCount; heard++)
            {
                if (heard < sim.MomentCount - TakenSim.Kept) continue;
                var m = sim.Moments[heard % TakenSim.Kept];
                float far = (m.At - me.At).magnitude;
                bool loud = m.Kind == Happening.AlienStep && far < 9f || m.Kind == Happening.Searching && far < 14f || m.Kind == Happening.Leap && far < 14f || m.Kind == Happening.Pulse && far < 24f || m.Kind == Happening.Landed || m.Kind == Happening.Startled && far < 20f;
                if (loud) { alienAt = m.At; seenAgo = Mathf.Min(seenAgo, 0.8f); }
                if (m.Kind == Happening.Taken || m.Kind == Happening.Ripped) think = 0f;
            }
            if (!it.Out) return;
            float gap = (it.At - me.At).magnitude;
            if (gap < 26f && (me.Hidden < 0 || gap < 7f) && Farm.Sees(me.At, it.At, sim.Gone)) { alienAt = it.At; seenAgo = 0f; }
        }

        /// <summary>In a hideout: is it time to go?</summary>
        bool Bolt(float near, float dt)
        {
            var me = sim.Farmer;
            var s = sim.Ship;
            bool danger;
            if (s.State != ShipPhase.Parked)
            {
                // The roof goes, or the light is on this very thing.
                int over = Farm.RoofOver(Farm.Hideouts[me.Hidden].At);
                danger = s.Beam && (s.Lifting == TakenSim.HideoutGrip(me.Hidden) || over >= 0 && s.Lifting == TakenSim.RoofGrip(over) && (s.At - me.At).magnitude < 6f);
                if (s.State == ShipPhase.Landing && (s.Going - me.At).magnitude < 5f) danger = true;
            }
            else danger = sim.Alien.Searching == me.Hidden;
            if (danger && react <= 0f) frozen = s.State == ShipPhase.Parked && Roll() < By(0.5f, 0.25f);
            react = danger ? react + dt : 0f;
            if (!frozen && react > By(0.75f, 0.42f)) { react = 0f; stale[me.Hidden] = 25f; think = 0f; return true; }
            if (danger) return false;
            if (s.State != ShipPhase.Parked) return false;

            bool alone = near > By(13f, 11f) || seenAgo > 5f;
            // It gets warm in here. A good moment is when they are somewhere else.
            if (sim.Warm[me.Hidden] > By(0.85f, 0.5f) && alone && near > 8f) { stale[me.Hidden] = 20f; think = 0f; return true; }
            // Or they've left their ship alone.
            if (alone && theft <= 0f && Safe(near)) { think = 0f; return true; }
            return false;
        }

        /// <summary>Could the ship be had?</summary>
        bool Safe(float near)
        {
            if (sim.Ship.State != ShipPhase.Parked) return false;
            float theirs = (alienAt - sim.Ship.At).magnitude + Mathf.Min(seenAgo, 6f) * -0.7f, mine_ = (sim.Farmer.At - sim.Ship.At).magnitude;
            float need = By(23f, 15f);
            return sim.Alien.Down > 1.5f && mine_ < 8f || theirs > need && theirs > mine_ * 0.9f;
        }

        void Decide(bool fresh, float near)
        {
            var me = sim.Farmer;
            var it = sim.Alien;
            var s = sim.Ship;
            bool air = s.State != ShipPhase.Parked;
            Vector2? danger = air ? s.At : it.Out && seenAgo < 6f ? alienAt : (Vector2?)null;
            float reach = air ? 9f : 13f;
            mine.Measure(me.At, danger, reach, 5f);

            bool chased = !air && fresh && near < By(8f, 11f);
            if (air && (s.At - me.At).magnitude < 6.5f && !sim.Covered(me.At) && !Farm.InCorn(me.At)) chased = true;

            if (!air && !chased && (aim == Aim.Ship || theft <= 0f) && Safe(near))
            {
                Set(Aim.Ship, 0, s.At + (me.At - s.At).normalized * 1.3f, danger, reach);
                return;
            }
            if (aim == Aim.Ship) theft = By(30f, 12f);

            // The shotgun, if it's not out of the way.
            if (sim.Gun >= 0 && !chased && mine.To(Farm.GunSpots[sim.Gun]) < By(9f, 20f)) { Set(Aim.Gun, sim.Gun, Farm.GunSpots[sim.Gun], danger, reach); return; }

            if (!air && !chased && noiseWait <= 0f)
            {
                int best = -1;
                float gap = By(7f, 13f);
                for (int i = 0; i < Farm.Rackets.Length; i++) if (sim.Noise[i] == 0f && mine.To(Farm.Rackets[i]) < gap) { gap = mine.To(Farm.Rackets[i]); best = i; }
                if (best >= 0) { Set(Aim.Racket, best, Farm.Rackets[best], danger, reach); return; }
            }
            if (aim == Aim.Racket && which >= 0 && sim.Noise[which] != 0f) noiseWait = Roll(20f, 45f);

            // Somewhere to hide: near, away from them, under a roof while the ship is up, and not where they've just been.
            int hide = -1;
            float least = 1e5f;
            for (int i = 0; i < Farm.Hideouts.Length; i++)
            {
                if (sim.Gone[i]) continue;
                var h = Farm.Hideouts[i];
                float cost = mine.To(h.Door) + stale[i] * 1.5f + sim.Warm[i] * 14f - (aim == Aim.Refuge && which == i ? 3f : 0f);
                if (danger.HasValue) cost += Mathf.Max(0f, 16f - (h.At - danger.Value).magnitude) * (chased ? 2.2f : 1.1f);
                if (air && !sim.Covered(h.At)) cost += By(4f, 9f);
                if (chased && (h.At - me.At).magnitude < 8f && !air) cost += 14f;
                cost += (i * 7919 % 13) * By(0.8f, 0.3f);
                if (cost < least) { least = cost; hide = i; }
            }
            if (chased && !air)
            {
                // Just run: the open spot that is furthest from them for its distance.
                float best = -1e5f;
                Vector2 away = me.At;
                for (int n = 0; n < 36; n++)
                {
                    var p = Paths.Point(Paths.Floor[luck.Next(Paths.Floor.Count)]);
                    float walk = mine.To(p);
                    if (walk > 45f || walk < 7f) continue;
                    float good = Mathf.Min((p - alienAt).magnitude, 26f) - walk * 0.45f + (Farm.Sees(alienAt, p, sim.Gone) ? 0f : 5f);
                    if (aim == Aim.Away && (p - goal).magnitude < 5f) good += 3f;
                    if (good > best) { best = good; away = p; }
                }
                Set(Aim.Away, 0, away, danger, reach);
                return;
            }
            if (hide >= 0) Set(Aim.Refuge, hide, Farm.Hideouts[hide].Door, danger, reach);
            else Set(Aim.Away, 0, new Vector2(-20f, -20f), danger, reach);
        }

        void Set(Aim to, int i, Vector2 where, Vector2? danger, float reach)
        {
            aim = to; which = i; goal = where;
            route.Measure(where, danger, reach, 5f, sim.Farmer.At);
        }
    }

    /// <summary>
    /// Plays the alien: in the air it takes off roofs and chases whatever moves, then lands where it last saw something;
    /// on foot it goes by what it sees and hears, and searches what's left.
    /// </summary>
    public sealed class AlienBrain : Brain
    {
        /// <summary>How likely the farmer is to be in each hideout, by its reckoning.</summary>
        readonly float[] hunch = new float[Farm.Hideouts.Length], tried = new float[Farm.Hideouts.Length];
        Vector2 last, before;
        float lastAgo = 99f, seen, think, wander, heat, tired, patience, fooled, doze;
        int target = -1, look = -1;
        bool chase, knows, home;
        Vector2 spot;

        public AlienBrain(TakenSim sim, float skill, int seed) : base(sim, skill, seed)
        {
            for (int i = 0; i < hunch.Length; i++) hunch[i] = 0.6f + 0.8f * Roll();
            tired = Roll(By(30f, 6f), By(45f, 20f));
            spot = sim.Ship.At;
        }

        public override Pad Think(float dt)
        {
            lastAgo += dt;
            Listen();
            return sim.Ship.State == ShipPhase.Parked ? OnFoot(dt) : InTheAir(dt);
        }

        void Suspect(Vector2 at, float much)
        {
            last = at; lastAgo = 0f;
            for (int i = 0; i < hunch.Length; i++) hunch[i] = hunch[i] * 0.75f + much * Mathf.Clamp01(1f - (Farm.Hideouts[i].Door - at).magnitude / 9f);
        }

        void Listen()
        {
            for (; heard < sim.MomentCount; heard++)
            {
                if (heard < sim.MomentCount - TakenSim.Kept) continue;
                var m = sim.Moments[heard % TakenSim.Kept];
                switch (m.Kind)
                {
                    case Happening.Tracker: Suspect(m.At, 2.5f); think = 0f; break;
                    case Happening.Tagged: case Happening.Spilled: Suspect(m.At, 2f); break;
                    case Happening.Heard:
                        // The same racket twice in the same place is a trick; so is the first, to those who know.
                        bool racket = false;
                        for (int i = 0; i < Farm.Rackets.Length; i++) if ((Farm.Rackets[i] - m.At).magnitude < 0.5f) racket = true;
                        if (racket) { if (Roll() < By(0.9f, 0.35f) && lastAgo > 3f) { Suspect(m.At, 0.5f); fooled = 3f; } }
                        else if (Roll() < By(0.65f, 1f)) { Suspect(m.At, 1.8f); home = (m.At - sim.Ship.At).magnitude < 0.5f && sim.Ship.State == ShipPhase.Parked; }
                        think = 0f;
                        break;
                    case Happening.Empty: hunch[(int)m.What] = 0f; tried[(int)m.What] = 40f; think = 0f; break;
                    case Happening.Taken: { int n = (int)m.What - Farm.Roofs.Length; if (n < hunch.Length) hunch[n] = 0f; break; }
                }
            }
        }

        // ---------------------------------------------------------------- the ship

        Pad InTheAir(float dt)
        {
            var s = sim.Ship;
            var f = sim.Farmer;
            var pad = new Pad();
            if (s.State == ShipPhase.Landing) return pad;

            bool bare = !f.Inside && !sim.Covered(f.At);
            float gap = (f.At - s.At).magnitude;
            heat -= dt;
            if (heat <= -By(9f, 5f)) heat = By(1.2f, 1.8f);
            pad.Aim = heat > 0f && s.Battery > 20f;
            // In the open, near enough and moving, they stand out; with the heat view from further off. In the corn, only by their heat.
            bool sees = bare && gap < (pad.Aim ? 22f : Farm.InCorn(f.At) ? 3f : 11f) && (f.Going.sqrMagnitude > 1f || gap < 4f);
            seen = Mathf.Clamp(seen + (sees ? dt : -dt * 0.7f), 0f, 1.4f);
            if (seen > By(0.9f, 0.4f)) { before = last; Suspect(f.At, 1.2f); chase = true; }
            if (lastAgo > 2.5f) chase = false;

            think -= dt;
            if (chase && f.Calls == 0) { spot = last + (sees ? f.Going * By(0.1f, 0.35f) : Vector2.zero); target = -1; }
            else if (chase && think <= 0f && f.Calls > 0) { chase = false; }
            else if (target < 0 || Done(target)) { Pick(); think = By(2f, 1f); }
            if (target >= 0) spot = Aim(target);

            var to = spot - s.At;
            var want = to.magnitude > 0.35f ? Vector2.ClampMagnitude((to * 1.6f - s.Going * 0.55f) / Rules.FlySpeed * 1.8f, 1f) : -s.Going * 0.12f;
            pad.Look.x = Mathf.Clamp(Mathf.DeltaAngle(s.Yaw, TakenSim.Bearing(to)) * dt * 2f, -120f * dt, 120f * dt) * (to.magnitude > 2f ? 1f : 0f);
            Vector2 ahead = TakenSim.Heading(s.Yaw + pad.Look.x), right = new Vector2(ahead.y, -ahead.x);
            pad.Move = new Vector2(Vector2.Dot(want, right), Vector2.Dot(want, ahead));
            pad.Fire = to.magnitude < (chase ? 3.2f : 1.9f) && (target >= 0 || chase);

            // Down when the light is running out, or when they know enough.
            bool enough = f.Calls > 0 && s.Battery < By(20f, 60f) && !chase;
            if (s.Battery < tired * 0.5f + 3f || enough) { if (sim.Spot(s.At, Rules.LandReach, out _) && (last - s.At).magnitude < 16f || s.Battery < 6f || lastAgo > 30f) pad.Jump = Roll() < 0.2f; else { spot = last; target = -1; think = 1f; } }
            return pad;
        }

        bool Done(int grip) => grip < Farm.Roofs.Length ? sim.Ripped[grip] : sim.Gone[grip - Farm.Roofs.Length];
        Vector2 Aim(int grip) => grip < Farm.Roofs.Length ? Farm.Roofs[grip].Middle : Farm.Hideouts[grip - Farm.Roofs.Length].At;

        void Pick()
        {
            var s = sim.Ship;
            float best = -1e5f;
            target = -1;
            for (int i = 0; i < Farm.Roofs.Length + Farm.Hideouts.Length; i++)
            {
                if (Done(i)) continue;
                float worth;
                if (i < Farm.Roofs.Length)
                {
                    worth = 0.8f;
                    for (int h = 0; h < hunch.Length; h++) if (!sim.Gone[h] && Farm.RoofOver(Farm.Hideouts[h].At) == i) worth += hunch[h] * 1.4f;
                }
                else { int h = i - Farm.Roofs.Length; if (sim.Covered(Farm.Hideouts[h].At)) continue; worth = 0.4f + hunch[h] * 2f; }
                float good = worth * 4f - (Aim(i) - s.At).magnitude * 0.32f + Roll() * By(5f, 1.5f);
                if (good > best) { best = good; target = i; }
            }
        }

        // ---------------------------------------------------------------- on foot

        Pad OnFoot(float dt)
        {
            var me = sim.Alien;
            var f = sim.Farmer;
            var pad = new Pad();
            fooled -= dt; doze -= dt;
            for (int i = 0; i < tried.Length; i++) tried[i] = Mathf.Max(0f, tried[i] - dt);
            if (me.Down > 0f) return pad;
            if (me.Carrying)
            {
                think -= dt;
                if (think <= 0f) { think = 0.6f; route.Measure(sim.Ship.At, null, 0f, 0f, me.At); }
                Steer(ref pad, me.At, me.Yaw, me.Pitch, (sim.Ship.At - me.At).magnitude < 3f ? sim.Ship.At : route.Next(me.At), route.Next(me.At), By(200f, 330f), dt);
                return pad;
            }

            var to = f.At - me.At;
            float gap = to.magnitude;
            bool ahead = Mathf.Abs(Mathf.DeltaAngle(me.Yaw, TakenSim.Bearing(to))) < 52f;
            float sight = f.TorchOn ? 30f : f.Duck > 0.5f ? 8f : f.Going.sqrMagnitude > 1f ? 17f : 12f;
            bool sees = me.Dazzled <= 0f && (f.Hidden < 0 && gap < sight && (ahead || gap < 2f) && Farm.Sees(me.At, f.At, sim.Gone) || f.Shown > 0f && ahead && gap < 26f);
            seen = Mathf.Clamp(seen + (sees ? dt : -dt * 0.8f), 0f, 1.2f);
            knows = seen > By(0.55f, 0.2f);
            if (knows)
            {
                Suspect(f.At, 1.5f); home = false;
                if (f.Hidden >= 0 && f.Shown > 0f) hunch[f.Hidden] = 6f;
            }

            think -= dt;
            if (think <= 0f) { think = knows ? 0.25f : By(0.6f, 0.35f); Choose(); }

            var next = route.Next(me.At);
            Vector2? walk = next;
            Vector2 face = next;
            bool plain = knows && f.Hidden < 0 && Farm.Clear(me.At, f.At, 1.3f, sim.Gone);
            if (plain && gap < 9f)
            {
                face = f.At + f.Going * Mathf.Clamp(gap / Rules.RaySpeed, 0f, 0.5f) * By(0.3f, 0.9f);
                float off = Mathf.Abs(Mathf.DeltaAngle(me.Yaw, TakenSim.Bearing(face - me.At)));
                if (Paths.Straight(me.At, f.At)) walk = f.At;
                patience += dt;
                if (f.Safe <= 0f && gap < Rules.GrabReach * 0.95f) pad.Fire = Roll() < By(0.12f, 0.35f);
                else if (me.RayWait <= 0f && gap > 2f && gap < By(6f, 9f) && off < 5f && f.Stun <= 0f && patience > By(0.9f, 0.35f)) { pad.Fire = true; patience = 0f; }
                else if (me.LeapWait <= 0f && gap < 3.7f && gap > 1.7f && off < 14f && f.Safe <= 0f && patience > By(0.8f, 0.3f)) { pad.Jump = true; patience = 0f; }
            }
            else
            {
                patience = 0f;
                int box = sim.Searchable();
                bool mine = look >= 0 && (Farm.Hideouts[look].Door - me.At).magnitude < 1.5f;
                if (mine)
                {
                    face = Farm.Hideouts[look].At;
                    if ((Farm.Hideouts[look].Door - me.At).magnitude < 0.5f) walk = null;
                    if (box == look && doze <= 0f) { pad.Fire = me.Searching == look || Roll() < 0.25f; if (pad.Fire) walk = null; }
                }
                // A look round by heat when there is nothing better to go on.
                if (me.PulseWait <= 0f && me.Searching < 0 && Roll() < By(0.25f, 1.2f) * dt * (lastAgo > 3f ? 1f : 0.4f)) pad.Aim = true;
            }
            Steer(ref pad, me.At, me.Yaw, me.Pitch, walk, face, By(230f, 420f), dt);
            // Glance about on the way, since they can only see what's in front of them.
            wander += dt;
            if (!plain && look >= 0 && (Farm.Hideouts[look].Door - me.At).magnitude > 4f) pad.Look.x += Mathf.Cos(wander * 1.9f) * By(35f, 75f) * dt;
            return pad;
        }

        void Choose()
        {
            var me = sim.Alien;
            if (home && lastAgo < 12f) { look = -1; route.Measure(sim.Ship.At, null, 0f, 0f, me.At); return; }
            if (lastAgo < 2.2f && sim.Farmer.Hidden < 0 && knows || fooled > 0f || lastAgo < By(1f, 4f) && (last - me.At).magnitude > 3f)
            {
                look = -1;
                route.Measure(last, null, 0f, 0f, me.At);
                return;
            }
            route.Measure(me.At);
            float best = -1e5f;
            int pick = -1;
            for (int i = 0; i < hunch.Length; i++)
            {
                hunch[i] = Mathf.MoveTowards(hunch[i], 1f, 0.006f);
                if (sim.Gone[i]) continue;
                float good = hunch[i] * 13f - tried[i] * 0.8f - route.To(Farm.Hideouts[i].Door) * 0.55f - (lastAgo < 40f ? (Farm.Hideouts[i].At - last).magnitude * 0.2f : 0f) + (look == i ? 3f : 0f);
                if (good > best) { best = good; pick = i; }
            }
            if (pick != look) doze = Roll(0f, By(0.8f, 0.2f));
            look = pick;
            route.Measure(look >= 0 ? Farm.Hideouts[look].Door : last, null, 0f, 0f, me.At);
        }
    }
}
