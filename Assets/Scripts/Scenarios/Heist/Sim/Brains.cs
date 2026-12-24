using System;
using System.Collections.Generic;
using UnityEngine;

namespace Robbery.Sim
{
    /// <summary>
    /// What both computer players have in common: finding the way, turning like a person and not getting stuck.
    /// They press the same buttons as a player, and only act on what someone in their place could see or hear.
    /// </summary>
    public abstract class Brain
    {
        protected readonly HeistSim sim;
        /// <summary>0 = easy, 1 = hard.</summary>
        protected readonly float skill;
        protected readonly System.Random luck;
        protected readonly Paths route = new Paths(), mine = new Paths(), theirs = new Paths();

        float stuckFor, sidestep, sideways;
        Vector2 stuckAt;

        protected Brain(HeistSim sim, float skill, int seed) { this.sim = sim; this.skill = Mathf.Clamp01(skill); luck = new System.Random(seed); }

        public abstract Pad Think(float dt);

        protected float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        protected float Roll() => (float)luck.NextDouble();
        protected float Roll(float a, float b) => a + (b - a) * Roll();

        /// <summary>The buttons that look at one place while walking towards another.</summary>
        protected Pad Steer(Vector2 at, float yaw, float pitch, Vector3 look, Vector2? walk, float turn, float eye, float dt)
        {
            var pad = new Pad();
            var to = new Vector2(look.x, look.z) - at;
            if (to.sqrMagnitude > 0.01f)
            {
                float off = Mathf.DeltaAngle(yaw, HeistSim.Bearing(to)), up = Mathf.Atan2(look.y - eye, to.magnitude) * Mathf.Rad2Deg - pitch;
                pad.Look = new Vector2(Mathf.Clamp(off * Mathf.Min(1f, dt * 14f), -turn * dt, turn * dt), Mathf.Clamp(up * Mathf.Min(1f, dt * 12f), -turn * dt, turn * dt));
            }
            if (walk == null || (walk.Value - at).sqrMagnitude < 0.02f) { stuckFor = 0f; stuckAt = at; return pad; }

            var way = (walk.Value - at).normalized;
            stuckFor += dt;
            if ((at - stuckAt).sqrMagnitude > 0.16f) { stuckFor = 0f; stuckAt = at; }
            if (stuckFor > 0.55f) { stuckFor = 0f; sidestep = 0.35f; sideways = Roll() < 0.5f ? -1f : 1f; }
            if (sidestep > 0f) { sidestep -= dt; way = (way * 0.2f + new Vector2(way.y, -way.x) * sideways).normalized; }
            Vector2 ahead = HeistSim.Heading(yaw + pad.Look.x), right = new Vector2(ahead.y, -ahead.x);
            pad.Move = new Vector2(Vector2.Dot(way, right), Vector2.Dot(way, ahead));
            return pad;
        }

    }

    /// <summary>Plays the thief: picks a case, cuts it if there's time, and runs for it when there isn't.</summary>
    public sealed class ThiefBrain : Brain
    {
        /// <summary>Where the guard is thought to be, and how old that is.</summary>
        Vector2 guardAt;
        float guardAge = 99f, think, hunted, hideFor, wary;
        Vector2 goal, hideAt;
        int target = -1, exit = -1;
        bool cut;
        readonly float[] danger = new float[Paths.Cells];
        /// <summary>How many cameras can turn to each cell.</summary>
        static float[] watched;

        public ThiefBrain(HeistSim sim, float skill, int seed) : base(sim, skill, seed)
        {
            wary = By(0.7f, 1.05f);
            if (watched != null) return;
            watched = new float[Paths.Cells];
            foreach (int c in Paths.Floor)
                foreach (var w in Museum.Watchers)
                {
                    var to = Paths.Point(c) - w.At;
                    if (to.magnitude < Rules.WatcherRange && Mathf.Abs(Mathf.DeltaAngle(w.Turn, HeistSim.Bearing(to))) < w.Swing + Rules.WatcherHalfAngle
                        && Museum.Sees(HeistSim.Up(w.At, Museum.WatcherTall), HeistSim.Up(Paths.Point(c), 1.5f))) watched[c]++;
                }
        }

        public override Pad Think(float dt)
        {
            var me = sim.Thief; var guard = sim.Guard;
            float gap = (guard.At - me.At).magnitude;
            bool open = Museum.Sees(HeistSim.Up(me.At, me.Eye), HeistSim.Up(guard.At, 1.4f)) && !sim.Smoky(me.At, guard.At);
            bool sees = open && gap < 24f && (Mathf.Abs(Mathf.DeltaAngle(me.Yaw, HeistSim.Bearing(guard.At - me.At))) < 60f || gap < 7f); // they carry a bright torch
            bool hears = gap < By(7f, 11f) && guard.Going.magnitude > 2f;
            guardAge += dt;
            if (sees || hears) { guardAt = guard.At; guardAge = 0f; }

            bool facing = Mathf.Abs(Mathf.DeltaAngle(guard.Yaw, HeistSim.Bearing(me.At - guard.At))) < 65f;
            bool chased = guard.Dazed <= 0f && !guard.OnScreens && (sees || hears) && (open && facing && gap < 13f || gap < 3.6f);
            hunted = chased ? By(1.0f, 1.8f) : hunted - dt;

            think -= dt;
            if (think <= 0f) { think = By(0.4f, 0.16f); Decide(gap, open); }

            var next = route.Next(me.At);
            bool running = hunted > 0f;
            Vector3 look = HeistSim.Up(next, 1.3f);
            Vector2? walk = next;
            bool arrived = (goal - me.At).magnitude < 0.8f;
            bool fire = false;

            if (cut && target >= 0)
            {
                var to = Museum.Cases[target] - me.At;
                if (to.magnitude < Rules.Reach + 0.5f) look = HeistSim.Up(Museum.Cases[target], 1.1f);
                if (sim.CaseInReach() == target && to.magnitude < Rules.Reach - 0.12f) { fire = true; walk = null; }
                else if (to.magnitude < 2f) walk = Museum.Cases[target];
            }
            else if (exit >= 0 && !running || exit >= 0 && (Museum.Exits[exit].At - me.At).magnitude < 3f)
            {
                var to = Museum.Exits[exit].At - me.At;
                if (to.magnitude < Rules.ExitReach - 0.25f) { fire = true; walk = null; look = HeistSim.Up(Museum.Exits[exit].At, 1.2f); }
                else if (to.magnitude < 3f) walk = Museum.Exits[exit].At;
            }
            else if (arrived) walk = null;

            var pad = Steer(me.At, me.Yaw, me.Pitch, look, walk, By(260f, 480f), me.Eye, dt);
            pad.Fire = fire;

            // Down low past the lasers and under a falling grille, and quietly past a guard who hasn't noticed.
            for (int i = 0; i < Museum.Doors; i++)
            {
                float off = (Museum.AllDoors[i].At - me.At).magnitude;
                if (off < 1.7f && sim.LasersOn && Array.IndexOf(Rules.LaserDoors, i) >= 0 && !running && (skill > 0.2f || sim.Clock % 9f < 4f)) pad.Crouch = true;
                if (off < 2.6f && sim.Shut[i] > 0.05f && !Museum.Blocks(sim.Shut[i], Rules.DuckTall)) { pad.Crouch = true; if (me.SlideWait <= 0f && walk != null) pad.Jump = true; }
            }
            if (!running && guardAge < 1f && gap < By(5f, 9f) && !fire && skill > 0.25f) pad.Crouch = true;
            if (!running && me.Seen > 0.25f && me.Seen < 1f) pad.Crouch = skill > 0.6f;

            if (running && guardAge < 0.5f && guard.Dazed <= 0f)
            {
                if ((guard.Lunge > 0f && gap < 4f || gap < 3.1f || me.Stun > 0f && gap < 4f) && walk != null && Roll() < By(1.6f, 9f) * dt) pad.Jump = true;
                if (gap < 5f && open && sim.Clouds.Count == 0 && me.Smokes > 0 && Roll() < By(0.5f, 2.2f) * dt) pad.Reload = true;
                bool trapped = false;
                foreach (float h in sim.Hold) trapped |= h > 2f;
                if (me.Blackout && (gap < 4.5f && me.Smokes == 0 || trapped && gap < 8f || me.Flashbangs == 0 && gap < 5f) && Roll() < By(0.5f, 2.6f) * dt) pad.Aim = true;
            }
            return pad;
        }

        void Decide(float gap, bool open)
        {
            var me = sim.Thief;
            // Keep away from where the guard was last known to be, and out of the cameras' reach when there's a choice.
            float fear = Mathf.Clamp01(1f - guardAge / 5f) * (sim.Guard.Dazed > 0.4f ? 0.3f : 1f), eyes = sim.Dark > 0f || hunted > 0f ? 0f : 0.9f * skill;
            foreach (int c in Paths.Floor)
            {
                float off = (Paths.Point(c) - guardAt).magnitude;
                danger[c] = watched[c] * eyes + (off < 9f ? fear * 5f * (1f - off / 9f) * (1f - off / 9f) : 0f);
            }
            mine.Measure(me.At, sim.Shut, danger);
            theirs.Measure(guardAt, sim.Shut);
            hideFor -= think;

            float reach = guardAge > 6f ? 8f : Mathf.Max(0f, theirs.To(me.At) / Rules.GuardSpeed - guardAge * 0.5f); // seconds until the guard could be here
            cut = false;

            // Finish what's nearly done, even with footsteps coming.
            int near = sim.CaseInReach();
            if (near >= 0 && sim.Guard.Dazed <= 0f)
            {
                float left = (1f - sim.Cut[near]) * (near == Museum.Star ? Rules.StarTime : Rules.CutTime);
                if (left * wary < reach || hunted <= 0f && reach > 1.2f) { target = near; cut = true; goal = Museum.Cases[near]; hideFor = 0f; }
            }
            else if (near >= 0) { target = near; cut = true; goal = Museum.Cases[near]; }

            exit = -1;
            if (sim.Locked && me.Worth >= Rules.Need)
            {
                float best = float.MaxValue;
                for (int i = 0; i < Museum.Exits.Length; i++)
                {
                    if (!sim.Usable[i]) continue;
                    float far = mine.To(Museum.Exits[i].At), them = guardAge < 6f ? theirs.To(Museum.Exits[i].At) : 14f;
                    float cost = far + Mathf.Max(0f, far + 9f * (1f - sim.Forced[i]) - them) * 0.9f;
                    if (cost < best) { best = cost; exit = i; }
                }
                goal = Museum.Exits[exit].At;
                cut = false;
                bool last = sim.Clock < 12f;
                if (hunted > 0f && !last && (Museum.Exits[exit].At - me.At).magnitude > 2.5f * sim.Forced[exit] + 1f) Hide();
            }
            else if (!cut)
            {
                if (hunted > 0f) Hide();
                else if (hideFor > 0f && guardAge < 2f) goal = hideAt;
                else
                {
                    hideFor = 0f;
                    if (sim.Fallen >= 0 && mine.To(sim.FallenAt) < theirs.To(sim.FallenAt) + 2f) { target = -1; goal = sim.FallenAt; }
                    else Choose();
                }
            }
            route.Measure(goal, sim.Shut, danger);
        }

        /// <summary>The case that's quickest to rob, all in all.</summary>
        void Choose()
        {
            float best = float.MaxValue;
            int was = target;
            target = -1;
            for (int i = 0; i < Museum.Cases.Length; i++)
            {
                if (!sim.OnShow[i] || sim.Gone[i]) continue;
                float far = mine.To(Museum.Cases[i]);
                if (far >= Paths.Far) continue;
                float them = guardAge < 8f ? theirs.To(Museum.Cases[i]) : 16f;
                float cost = far + (1f - sim.Cut[i]) * (i == Museum.Star ? 16f : 12f) + Mathf.Max(0f, 14f - them) * 1.4f - (i == Museum.Star ? 9f : 0f) - (i == was ? 5f : 0f) + (i * 7 + sim.MomentCount) % 5;
                if (cost < best) { best = cost; target = i; }
            }
            if (target < 0) { goal = sim.Thief.At; return; }
            cut = true;
            goal = Museum.Cases[target];
        }

        /// <summary>Somewhere out of sight that the guard can't cut off.</summary>
        void Hide()
        {
            cut = false;
            if (hideFor > 0f && (hideAt - sim.Thief.At).magnitude > 1.5f && theirs.To(hideAt) > mine.To(hideAt)) { goal = hideAt; return; }
            float best = float.MinValue;
            for (int k = 0; k < 70; k++)
            {
                int c = Paths.Floor[luck.Next(Paths.Floor.Count)];
                float far = mine.Map[c], them = theirs.Map[c];
                if (far >= Paths.Far) continue;
                var p = Paths.Point(c);
                float score = Mathf.Clamp(them - far, -14f, 9f) * 1.3f - Mathf.Abs(far - 14f) * 0.35f + (Museum.RoomAt(p) != Museum.RoomAt(sim.Thief.At) ? 4f : 0f)
                    + (Museum.Sees(HeistSim.Up(guardAt, 1.6f), HeistSim.Up(p, 1.2f)) ? 0f : 4f) + Roll() * By(8f, 1f);
                if (score > best) { best = score; hideAt = p; }
            }
            hideFor = By(1.6f, 2.6f);
            goal = hideAt;
        }
    }

    /// <summary>Plays the guard: walks the rounds, flips through the cameras, and goes after whatever it notices.</summary>
    public sealed class GuardBrain : Brain
    {
        Vector2 thiefAt, thiefGoing, goal, noise;
        /// <summary>Seconds since the thief was last seen, and since something else gave them away.</summary>
        float seenAge = 99f, noiseAge = 99f, noticed, think, screensIn, screensFor, flip, sweep, dartIn, lungeIn, searchFor;
        int heard, post = -1;
        readonly float[] visited = new float[Museum.Cases.Length];
        bool lockIt;

        public GuardBrain(HeistSim sim, float skill, int seed) : base(sim, skill, seed)
        {
            goal = sim.Guard.At;
            screensIn = Roll(4f, 9f);
            for (int i = 0; i < visited.Length; i++) visited[i] = -Roll(10f, 60f);
        }

        bool Looks(out float gap)
        {
            var me = sim.Guard; var thief = sim.Thief;
            var to = thief.At - me.At;
            gap = to.magnitude;
            if (me.OnScreens)
            {
                var w = Museum.Watchers[me.Screen];
                return (thief.At - w.At).magnitude < 14f && Mathf.Abs(Mathf.DeltaAngle(sim.WatcherYaw[me.Screen], HeistSim.Bearing(thief.At - w.At))) < 34f
                    && !sim.Smoky(w.At, thief.At) && Museum.Sees(HeistSim.Up(w.At, Museum.WatcherTall), HeistSim.Up(thief.At, thief.Tall - 0.2f));
            }
            float range = (sim.Dark > 0f ? me.TorchOn ? 7f : 2.5f : 15f) * (thief.Duck > 0.5f ? 0.72f : 1f);
            return gap < range && (Mathf.Abs(Mathf.DeltaAngle(me.Yaw, HeistSim.Bearing(to))) < 52f || gap < 1.8f)
                && !sim.Smoky(me.At, thief.At) && Museum.Sees(HeistSim.Up(me.At, Rules.GuardEye), HeistSim.Up(thief.At, thief.Tall - 0.2f));
        }

        public override Pad Think(float dt)
        {
            var me = sim.Guard; var thief = sim.Thief;
            bool looks = Looks(out float gap);
            // It takes a moment to realise what one is seeing.
            noticed = looks ? noticed + dt : Mathf.Max(0f, noticed - dt * 0.8f);
            bool sees = looks && noticed > By(0.5f, 0.16f) * (me.OnScreens ? 1.4f : 1f);
            seenAge += dt; noiseAge += dt;
            if (sees) { seenAge = 0f; thiefAt = thief.At; thiefGoing = thief.Going; }

            // Everything that went off since last time.
            for (heard = Mathf.Max(heard, sim.MomentCount - HeistSim.Kept); heard < sim.MomentCount; heard++)
            {
                var m = sim.Moments[heard % HeistSim.Kept];
                float off = (m.At - me.At).magnitude;
                bool loud = m.Kind == Happening.Spotted || m.Kind == Happening.LaserTrip || m.Kind == Happening.CaseAlarm || m.Kind == Happening.ExitForced || m.Kind == Happening.Lockdown || m.Kind == Happening.DartHit;
                bool step = (m.Kind == Happening.Footstep || m.Kind == Happening.Slide || m.Kind == Happening.GlassCut) && off < Rules.HearRange * By(0.55f, 0.9f);
                if (!loud && !step) continue;
                noise = m.At + new Vector2(Roll(-1f, 1f), Roll(-1f, 1f)) * (loud ? 0.5f : 1.5f);
                noiseAge = 0f;
                searchFor = 0f;
            }

            think -= dt;
            if (think <= 0f) { think = By(0.35f, 0.14f); Decide(gap); }
            screensIn -= dt; dartIn -= dt; lungeIn -= dt; sweep += dt;

            bool chasing = seenAge < 2.2f;
            var next = route.Next(me.At);
            if (chasing && gap < 5f && seenAge < 0.3f && Paths.Straight(me.At, thief.At)) next = thiefAt + thiefGoing * Mathf.Clamp(gap / 9f, 0f, 0.4f);
            Vector3 look = HeistSim.Up(next, 1.4f);
            Vector2? walk = (goal - me.At).magnitude < 0.9f && !chasing ? (Vector2?)null : next;
            bool aiming = seenAge < 0.25f && !me.OnScreens;
            if (aiming) look = HeistSim.Up(thiefAt + thiefGoing * (gap / Rules.DartSpeed), Mathf.Lerp(1.2f, 0.55f, thief.Duck));
            else if (walk == null || !chasing && noiseAge > 3f && (int)(sweep / 1.7f) % 3 == 0) look = HeistSim.Up(me.At + HeistSim.Heading(me.Yaw + 55f * Mathf.Sign(Mathf.Sin(sweep * 1.9f))) * 4f, 1.4f);

            var pad = Steer(me.At, me.Yaw, me.Pitch, look, walk, By(230f, 430f), Rules.GuardEye, dt);

            if (aiming && me.Dazed <= 0f)
            {
                float off = Mathf.Abs(Mathf.DeltaAngle(me.Yaw, HeistSim.Bearing(thiefAt + thiefGoing * (gap / Rules.DartSpeed) - me.At)));
                if (gap < Rules.FireGrabReach - 0.1f && off < 40f) pad.Fire = Roll() < 0.5f;
                else if (gap > 2.2f && gap < By(8f, 10f) && off < By(5f, 2.2f) && me.DartWait <= 0f && dartIn <= 0f)
                {
                    if (thief.Safe <= 0f) { pad.Fire = true; pad.Look += new Vector2(Roll(-1f, 1f) * By(6f, 2.4f), 0f); }
                    dartIn = By(1.4f, 0.8f);
                }
                if (gap < By(2.4f, 2.9f) && gap > 1.1f && off < 12f && me.LungeWait <= 0f && lungeIn <= 0f && thief.Safe <= 0.1f)
                {
                    if (Roll() < By(0.45f, 0.7f)) pad.Jump = true;
                    lungeIn = 0.3f;
                }
            }
            if (lockIt) { pad.Reload = true; lockIt = false; }

            // Nothing going on: have a look at the screens.
            bool calm = seenAge > 5f && noiseAge > 3f && sim.Dark <= 0f && !sim.Locked;
            if (screensFor > 0f)
            {
                screensFor -= dt;
                pad = new Pad { Aim = true, Reload = pad.Reload };
                flip -= dt;
                if (flip <= 0f && !looks) { flip = By(0.75f, 0.5f); pad.Fire = true; }
                if (sees && me.OnScreens)
                {
                    noise = thief.At; noiseAge = 0f; screensFor = 0f; seenAge = 99f;
                    if (me.LockWait <= 0f && Roll() < By(0.25f, 0.8f)) pad.Reload = true;
                }
                if (screensFor <= 0f) { screensIn = Roll(9f, 15f); noticed = 0f; }
            }
            else if (calm && screensIn <= 0f) { screensFor = By(2.4f, 3.4f); flip = 0.5f; }
            return pad;
        }

        void Decide(float gap)
        {
            var me = sim.Guard; var thief = sim.Thief;
            mine.Measure(me.At, sim.Shut);
            for (int i = 0; i < visited.Length; i++) if ((Museum.Cases[i] - me.At).magnitude < 4.5f) visited[i] = sim.Time;

            if (seenAge < 2.2f)
            {
                goal = thiefAt + thiefGoing * Mathf.Min(seenAge + 0.25f, 1.1f);
                searchFor = 7f;
                // Shut the room with both of them in it.
                if (seenAge < 0.3f && me.LockWait <= 0f && Museum.RoomAt(me.At) == Museum.RoomAt(thiefAt) && gap > 2.5f && Roll() < By(0.08f, 0.5f)) lockIt = true;
            }
            else if (noiseAge < 5f) { goal = noise; if ((goal - me.At).magnitude < 1.5f) { noiseAge = 99f; thiefAt = noise; thiefGoing = Vector2.zero; seenAge = Mathf.Max(seenAge, 2.5f); searchFor = 6f; } }
            else if (sim.Locked)
            {
                // Wait by the way out that the thief is likeliest to try.
                if (post < 0 || !sim.Usable[post] || (goal - me.At).magnitude < 2f && Roll() < 0.12f)
                {
                    float best = float.MaxValue;
                    for (int i = 0; i < Museum.Exits.Length; i++)
                    {
                        if (!sim.Usable[i]) continue;
                        float cost = mine.To(Museum.Exits[i].At) * 0.6f + (Museum.Exits[i].At - thiefAt).magnitude * 0.6f + Roll() * 16f;
                        if (cost < best) { best = cost; post = i; }
                    }
                }
                goal = Museum.Exits[post].At + HeistSim.Heading(Museum.Exits[post].In) * 3f;
            }
            else if (searchFor > 0f)
            {
                searchFor -= think;
                if ((goal - me.At).magnitude < 1.5f || mine.To(goal) >= Paths.Far)
                {
                    // Where could they have got to by now?
                    theirs.Measure(thiefAt, sim.Shut);
                    float best = float.MaxValue;
                    for (int k = 0; k < 40; k++)
                    {
                        int c = Paths.Floor[luck.Next(Paths.Floor.Count)];
                        float cost = Mathf.Abs(theirs.Map[c] - Mathf.Min(seenAge * 3f, 16f)) + mine.Map[c] * 0.35f;
                        if (cost < best) { best = cost; goal = Paths.Point(c); }
                    }
                }
            }
            else if ((goal - me.At).magnitude < 2.4f || mine.To(goal) >= Paths.Far || Roll() < 0.01f)
            {
                float best = float.MinValue;
                for (int i = 0; i < visited.Length; i++)
                {
                    if (!sim.OnShow[i] || sim.Gone[i] || mine.To(Museum.Cases[i]) >= Paths.Far) continue;
                    float score = Mathf.Min(sim.Time - visited[i], 60f) - mine.To(Museum.Cases[i]) * 0.8f + (i == Museum.Star ? 8f : 0f) + Roll() * 18f;
                    if (score > best) { best = score; goal = Museum.Cases[i]; }
                }
            }
            route.Measure(goal, sim.Shut);
        }
    }
}
