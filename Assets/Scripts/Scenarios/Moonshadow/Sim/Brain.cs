using System.Collections.Generic;
using UnityEngine;

namespace Moon.Sim
{
    /// <summary>
    /// Plays a ninja, with the same keys anybody else has. It only knows what it sees and hears: while it has no idea where
    /// the other one is it prowls, over the roofs or through the houses; it goes and looks at noises; it comes from behind
    /// if it can; and once it's in a fight it cuts, guards, parries and gets out again, the better the more skill it has.
    /// </summary>
    public sealed class Brain
    {
        readonly MoonSim sim;
        readonly int who;
        /// <summary>0 .. 1.</summary>
        readonly float skill;
        readonly System.Random random;
        Ninja Me => sim.Ninjas[who];
        Ninja Other => sim.Ninjas[1 - who];

        Vector3 last;
        /// <summary>How sure it is that the other one is where it was last.</summary>
        float sure;
        float seenFor, lostFor = 9f, aware;
        readonly List<int> path = new List<int>();
        int at;
        float replan, stuckFor, wait, react, guardFor, strafe, strafeFor, attackWait, toolWait, abilityWait, lampWait, stand;
        Vector3 stuckAt;
        int goal = -1;
        bool sneaky, creeps;
        float spotted;
        int combo;
        float readyIn;
        Kit choice;

        public Brain(MoonSim sim, int who, float skill)
        {
            this.sim = sim;
            this.who = who;
            this.skill = Mathf.Clamp01(skill);
            random = new System.Random(sim.Random.Next());
        }

        float Any(float a, float b) => a + (b - a) * (float)random.NextDouble();
        bool Chance(float p) => random.NextDouble() < p;

        public void Choose()
        {
            choice = new Kit { Weapon = (Weapon)random.Next(Kit.Weapons), Ability = (Ability)random.Next(Kit.Abilities), First = (Tool)random.Next(Kit.Tools) };
            do choice.Second = (Tool)random.Next(Kit.Tools); while (choice.Second == choice.First);
            readyIn = Any(1.5f, 4f);
            path.Clear();
            goal = -1;
            sure = 0f;
            lostFor = 9f;
            seenFor = aware = 0f;
            // It knows where the other one must have started.
            last = sim.Place.Spawn(1 - who);
            sneaky = Chance(0.6f);
            creeps = Chance(Mathf.Lerp(0.3f, 0.6f, skill));
            spotted = 0f;
            toolWait = Any(2f, 5f);
            abilityWait = Any(1f, 4f);
        }

        public void Hear(Vector3 spot, float loud)
        {
            if (lostFor < 0.4f) return;
            Vector3 off = new Vector3(Any(-1f, 1f), 0f, Any(-1f, 1f)) * (2.5f * (1f - loud));
            last = spot + off;
            sure = Mathf.Max(sure, 0.45f + 0.4f * loud);
            replan = Mathf.Min(replan, 0.3f);
        }

        // ------------------------------------------------------------------ thinking

        Pad pad;

        public void Think(float dt)
        {
            pad = default;
            if (sim.Stage == Stage.Pick)
            {
                readyIn -= dt;
                pad.Kit = choice.Pack();
                pad.Ready = readyIn <= 0f;
                sim.Pads[who] = pad;
                return;
            }
            if (sim.Stage == Stage.Fight && Me.Alive) { Play(dt); Struggle(dt); }
            sim.Pads[who] = pad;
        }

        float shake;

        /// <summary>Stunned: it hammers away, once it has got over the surprise. The worse ones are too slow for that to help much.</summary>
        void Struggle(float dt)
        {
            if (!Me.Held) { shake = Mathf.Lerp(0.45f, 0.2f, skill); return; }
            pad.Light = pad.Heavy = false;
            if ((shake -= dt) > 0f) return;
            pad.Light = true;
            shake = Any(0.8f, 1.2f) * Mathf.Lerp(0.4f, 0.15f, skill);
        }

        void Play(float dt)
        {
            var me = Me;
            Notice(dt);
            wait -= dt; replan -= dt; toolWait -= dt; abilityWait -= dt; attackWait -= dt; lampWait -= dt; strafeFor -= dt;
            Vector3 off = last - me.Pos;
            float far = off.magnitude;

            bool engage = lostFor < 0.8f && Other.Alive && !Other.IsShadow && far < 6.5f && Mathf.Abs(off.y) < 1.8f && me.Mode != Mode.Path;
            // As long as it hasn't been noticed it doesn't walk up to somebody's face: it goes round behind them.
            if (!sim.Combat && creeps && far > 2.4f && !Watched()) engage = false;
            if (me.CanKill) { Face(Other.Chest, 20f, dt); pad.Light = Chance(0.35f); if (far > 1.4f) Walk(off, 1f); return; }
            if (engage) Duel(dt, off, far);
            else Hunt(dt, off, far);
            PointOut(dt, far);
            Shift(dt);
        }

        /// <summary>What it sees: at once if it's close and in the light, only after a while if it's far off in the dark.</summary>
        void Notice(float dt)
        {
            var o = Other;
            bool sees = sim.Sees[who] && o.Alive;
            float d = (o.Pos - Me.Pos).magnitude;
            // A straw double is as good as the real thing, for a while.
            foreach (var t in sim.Things)
                if (t.On && t.Kind == ThingKind.Double && t.Owner != who && !sees && (t.Pos - Me.Pos).magnitude < 16f && Vector3.Angle(t.Pos - Me.Pos, Me.Forward) < 50f
                    && sim.World.Clear(Me.Head, t.Pos + Vector3.up * 1.4f, Through.Lattice)) { last = t.Pos; sure = 0.8f; }
            if (sees)
            {
                float bright = sim.World.Bright(o.Chest), quick = Mathf.Lerp(0.3f, 1.1f, skill) * (0.25f + bright) * Mathf.Clamp(14f / Mathf.Max(d, 1f), 0.25f, 5f) * (o.Sneaking ? 0.6f : 1f);
                aware = Mathf.Min(1f, aware + quick * dt);
                if (d < 4f) aware = Mathf.Min(1f, aware + 4f * dt);
            }
            else aware = Mathf.Max(0f, aware - 0.25f * dt);
            if (sees && aware > 0.5f || sim.Marked && lostFor > 1f) { last = o.Pos; sure = 1f; if (sees) { lostFor = 0f; seenFor += dt; } }
            else
            {
                lostFor += dt;
                seenFor = 0f;
                // It has got there, and there is nobody.
                bool there = lostFor > 0.5f && (last - Me.Pos).sqrMagnitude < 2.5f;
                sure = Mathf.Max(0f, sure - dt * (there ? 0.5f : 0.07f));
            }
        }

        /// <summary>
        /// It has seen the other one, and nobody is fighting yet. To creep up on them pays, as long as they look the other way;
        /// otherwise it had better notice them before they walk up to it.
        /// </summary>
        void PointOut(float dt, float far)
        {
            if (sim.Combat || lostFor > 0f || !Other.Alive || Other.IsShadow) { spotted = 0f; return; }
            if (far < Rules.Point || creeps && !Watched()) return;
            if ((spotted += dt) < Mathf.Lerp(1.5f, 0.45f, skill)) return;
            Face(Other.Chest, Mathf.Lerp(8f, 15f, skill), dt);
            pad.Heavy = false;
            pad.Light = sim.InSights(Me, out _) && Chance(0.25f);
        }

        void Face(Vector3 spot, float gain, float dt)
        {
            Vector3 off = spot - Me.Eye;
            Look(Mathf.Atan2(off.x, off.z) * Mathf.Rad2Deg, Mathf.Atan2(off.y, new Vector2(off.x, off.z).magnitude) * Mathf.Rad2Deg, gain, dt);
        }

        void Look(float yaw, float pitch, float gain, float dt)
        {
            float most = Mathf.Lerp(260f, 620f, skill) * dt, k = 1f - Mathf.Exp(-gain * dt);
            pad.Look = new Vector2(Mathf.Clamp(Mathf.DeltaAngle(Me.Yaw, yaw) * k, -most, most), Mathf.Clamp((pitch - Me.Pitch) * k, -most, most));
        }

        void Walk(Vector3 way, float speed)
        {
            way = World.Flat(way) * speed;
            pad.Move = new Vector2(Vector3.Dot(way, Me.Right), Vector3.Dot(way, Me.Forward));
        }

        // ------------------------------------------------------------------ face to face

        void Duel(float dt, Vector3 off, float far)
        {
            var me = Me;
            var o = Other;
            path.Clear();
            goal = -1;
            Face(o.Chest, Mathf.Lerp(7f, 14f, skill), dt);
            float reach = Rules.Light(me.Kit.Weapon, 0).Reach + 0.35f, heavyReach = Rules.Heavy(me.Kit.Weapon, 0).Reach + 0.5f;
            Vector3 side = Vector3.Cross(Vector3.up, World.Flat(off));

            // Something is coming: see it in time, and guard, parry, or get out of the way.
            bool coming = o.Attacking && o.ActFor < o.Blow.Wind + o.Blow.Live && far < o.Blow.Reach + 1f && Vector3.Dot(o.Strike, off) < 0f;
            if (coming)
            {
                react += dt;
                float slow = Mathf.Lerp(0.24f, 0.11f, skill);
                if (react > slow && guardFor <= 0f && !me.Attacking)
                {
                    float left = o.Blow.Wind - o.ActFor;
                    if (Chance(Mathf.Lerp(0.05f, 0.45f, skill))) guardFor = Any(0.35f, 0.7f);
                    // Out from under it, if there's breath for that. A heavy is worth more of it.
                    else if (me.Breath > Rules.DodgeCost && me.Mode == Mode.Ground && Chance(Mathf.Lerp(0.1f, o.Act == Act.Heavy ? 0.7f : 0.35f, skill)))
                    {
                        Walk(side * strafe - off.normalized * (o.Kit.Weapon == Weapon.Bo ? 1f : 0.4f), 1f);
                        pad.Guard = pad.Dash = true;
                        react = -0.35f;
                        return;
                    }
                    // The better ones wait for the last moment.
                    if (guardFor > 0f && left > Rules.Parry && Chance(skill)) { guardWait = left - Rules.Parry * 0.6f; }
                    else guardWait = 0f;
                    react = -0.35f;
                }
            }
            else react = Mathf.Max(0f, react - dt * 3f);
            guardFor -= dt;
            guardWait -= dt;
            if (guardFor > 0f)
            {
                pad.Guard = guardWait <= 0f && me.Guard > 0.15f;
                if (!pad.Guard && guardWait <= 0f) guardFor = 0f;
                Walk(side * strafe * 0.6f, 1f);
                return;
            }

            // Hurt, or out of breath: out of sight, if there's a way.
            bool hurt = me.Health < 30f && o.Health > me.Health + 15f;
            if (hurt && abilityWait <= 0f && me.Cool <= 0f && Chance(dt * 2f)) { Escape(); return; }

            // Smoke, to vanish in front of the other one's eyes and come out behind it
            if (me.Kit.Ability == Ability.Smoke && me.Cool <= 0f && far < 4f && me.Act == Act.None && Chance(dt * 0.35f)) { pad.Ability = pad.AbilityHeld = true; return; }
            if (strafeFor <= 0f) { strafe = Chance(0.5f) ? 1f : -1f; strafeFor = Any(0.5f, 1.4f); }
            bool open = o.Held, busy = me.Attacking;
            // A heavy that never comes, to see what the other one does about it
            if (me.Act == Act.Heavy && !open && me.ActFor > 0.1f && me.ActFor < me.Blow.Wind * Rules.Feint && Chance(dt * skill * 1.5f)) { guardFor = Any(0.3f, 0.6f); guardWait = 0f; pad.Guard = true; return; }
            float keep = reach * 0.8f;
            Vector3 way = far > keep ? World.Flat(off) : far < keep * 0.6f ? -World.Flat(off) : Vector3.zero;
            if (!busy) way += side * (strafe * (far < 3.5f ? 0.75f : 0.25f));
            Walk(way, open || far > 4f ? 1f : 0.8f);
            pad.Dash = far > 4.5f && me.Breath > 0.4f && !o.Guarding || open && far > reach;

            if (attackWait > 0f && !open)
            {
                // Its guard up while it waits for an opening
                if (far < 3.2f && me.Guard > 0.45f && attackWait > 0.25f && Chance(Mathf.Lerp(0.02f, 0.07f, skill))) { guardFor = Any(0.3f, 0.9f); guardWait = 0f; }
                Toss(far);
                return;
            }
            if (far < reach && !busy)
            {
                pad.Light = true;
                combo = 0;
                attackWait = Any(0.1f, 0.3f);
            }
            else if (busy && me.ActFor > me.Blow.Wind + me.Blow.Live && far < heavyReach)
            {
                // Light after light, and the heavy when it has got going.
                int plan = o.Guarding ? 1 : 2 + random.Next(2);
                if (me.Act == Act.Light)
                {
                    if (combo >= plan || me.Flow >= 2 && Chance(0.5f)) { pad.Heavy = true; combo = 0; attackWait = Any(0.5f, 1.2f) * Mathf.Lerp(1.7f, 0.7f, skill); }
                    else { pad.Light = true; combo++; }
                }
            }
            else if (!busy && far < heavyReach && (o.Guarding && Chance(dt * 2f) || me.Kit.Weapon == Weapon.Sai && coming && Chance(skill * 0.5f))) pad.Heavy = true;
            else Toss(far);
            if (busy && me.ActFor > me.Blow.Whole * 0.95f) attackWait = Any(0.25f, 0.9f) * Mathf.Lerp(1.8f, 0.6f, skill);
        }

        float guardWait, thought;

        void Escape()
        {
            abilityWait = 4f;
            if (Me.Kit.Ability == Ability.Blink) { blinkAway = 0.35f; return; }
            pad.Ability = pad.AbilityHeld = true;
            goal = -1;
            sure = 0.3f;
            replan = 0f;
            fleeFor = 5f;
        }

        float fleeFor, blinkAway;

        /// <summary>Something thrown, if it's the moment for it.</summary>
        void Toss(float far)
        {
            var me = Me;
            if (toolWait > 0f || me.Act != Act.None || me.Mode != Mode.Ground && me.Mode != Mode.Air) return;
            for (int s = 0; s < 2; s++)
            {
                if (me.Left[s] <= 0) continue;
                Vector3 aim = Other.Chest - me.Eye;
                bool on = sim.Sees[who] && Vector3.Angle(aim, me.Look) < 4f;
                bool now = me.Kit[s] switch
                {
                    Tool.Kunai => on && far > 3.5f && far < 18f,
                    Tool.Blowpipe => on && far > 3f && far < 14f && Other.Poison <= 0f,
                    Tool.Hook => on && far > 4f && far < 15f && !Other.Guarding && lostFor < 0.3f,
                    Tool.Caltrops => fleeFor > 0f || far < 5f && far > 2.5f && Chance(0.02f),
                    Tool.Firecrackers => far > 3f && far < 9f && Chance(0.01f),
                    _ => false,
                };
                if (!now || !Chance(0.12f)) continue;
                if (s == 0) pad.First = true; else pad.Second = true;
                toolWait = Any(1.2f, 4f) * Mathf.Lerp(1.6f, 0.8f, skill);
                return;
            }
        }

        // ------------------------------------------------------------------ looking for it

        void Hunt(float dt, Vector3 off, float far)
        {
            var me = Me;
            fleeFor -= dt;
            guardFor = 0f;
            bool knows = sure > 0.25f && fleeFor <= 0f;
            thought += dt;
            if (replan <= 0f || (goal < 0 || at >= path.Count) && thought > 0.35f)
            {
                Plan(knows);
                thought = 0f;
                replan = knows ? Any(0.8f, 1.4f) : Any(4f, 8f);
            }
            // At it from afar, if it can be seen
            if (lostFor < 0.3f && far < 18f) Toss(far);
            if (stand > 0f)
            {
                // Now and then it stops, and listens, and looks about.
                stand -= dt;
                Look(me.Yaw + Mathf.Sin(sim.Time * 1.3f + who) * 60f, 0f, 2f, dt);
                pad.Sneak = true;
                return;
            }
            Follow(dt, knows, far);
            Lamps();
            Gadgets(knows, far);
        }

        void Plan(bool knows)
        {
            var nav = Nav.Of(sim.Place);
            int here = nav.Nearest(Me.Pos);
            if (fleeFor > 0f)
            {
                int best = here;
                float most = -1f;
                for (int k = 0; k < 14; k++)
                {
                    int s = nav.Reached[random.Next(nav.Reached.Count)];
                    float d = (nav.Spots[s] - last).magnitude - (nav.Spots[s] - Me.Pos).magnitude * 0.7f + (nav.Inside[s] ? 4f : 0f);
                    if (d > most) { most = d; best = s; }
                }
                goal = best;
            }
            else if (knows)
            {
                // Behind it, if it's not looking this way.
                Vector3 to = last;
                if (sneaky && lostFor < 1f && Other.Calm > 1f && !Watched()) to -= Solid.Dir(Other.Face) * 1.3f;
                goal = nav.Nearest(to);
            }
            else
            {
                // Somewhere it hasn't been just now: roofs and houses rather than the open street, and more and more where the other one was last.
                goal = here;
                float best = float.MinValue;
                for (int k = 0; k < 24; k++)
                {
                    int s = nav.Reached[random.Next(nav.Reached.Count)];
                    Vector3 p = nav.Spots[s];
                    float d = (p - Me.Pos).magnitude, score = Any(0f, 6f) + (p.y > 2f ? 4f : 0f) + (nav.Inside[s] ? 4f : 0f) - Mathf.Abs(d - 14f) * 0.35f - (p - last).magnitude * 0.12f - (p.y < sim.Place.Water ? 8f : 0f);
                    if (score > best) { best = score; goal = s; }
                }
                if (Chance(0.3f)) stand = Any(0.6f, 1.8f);
            }
            // In the dark, and out of the other one's sight, unless it's in a hurry.
            var w = sim.World;
            bool dark = sneaky && !(knows && lostFor < 0.5f);
            if (!nav.Find(here, goal, path, i =>
            {
                if (!dark) return 0f;
                float c = nav.Spots[i].y < 0.3f && Mathf.Abs(nav.Spots[i].x) < 4f ? 0.6f : 0f;
                for (int l = 0; l < w.Lit.Length; l++) if (w.Lit[l] && (w.Place.Lamps[l].At - nav.Spots[i]).sqrMagnitude < 9f) c += 1.2f;
                return c;
            })) { goal = -1; path.Clear(); }
            at = path.Count > 1 ? 1 : 0;
        }

        /// <summary>The other one is facing this way.</summary>
        bool Watched() => Vector3.Angle(Other.Forward, World.Flat(Me.Pos - Other.Pos)) < 70f;

        void Follow(float dt, bool knows, float far)
        {
            var me = Me;
            var nav = Nav.Of(sim.Place);
            if (at >= path.Count) { if (knows) { Walk(last - me.Pos, 0.7f); Face(last + Vector3.up * 1.2f, 5f, dt); } return; }
            Vector3 to = nav.Spots[path[at]], off = to - me.Pos;
            float flat = new Vector2(off.x, off.z).magnitude;
            var how = at > 0 ? nav.Between(path[at - 1], path[at]) : Nav.How.Walk;
            if (flat < (how == Nav.How.Walk ? 0.55f : 0.45f) && Mathf.Abs(off.y) < 1f && me.Mode != Mode.Path)
            {
                at++;
                if (at >= path.Count) return;
                to = nav.Spots[path[at]];
                off = to - me.Pos;
                how = nav.Between(path[at - 1], path[at]);
            }
            // A few steps ahead is where it looks; at the other one, once it can see it.
            Vector3 ahead = nav.Spots[path[Mathf.Min(at + 3, path.Count - 1)]];
            if (lostFor < 0.5f) Face(Other.Chest, 8f, dt);
            else Look(Mathf.Atan2(ahead.x - me.Pos.x, ahead.z - me.Pos.z) * Mathf.Rad2Deg, Mathf.Clamp((ahead.y - me.Pos.y) * 6f, -30f, 30f), 5f, dt);
            // Over an edge and nearly there: it just falls. Going back for the last bit it would take hold of the edge again.
            if (how != Nav.How.Down || me.Mode != Mode.Air || flat > 0.9f) Walk(off, 1f);

            bool close = knows && far < 13f && me.Calm > 3f && sneaky && !(lostFor < 0.6f && Watched());
            pad.Sneak = close && far < 7f && how == Nav.How.Walk && me.Mode == Mode.Ground;
            pad.Dash = knows && !close && me.Breath > 0.35f && how == Nav.How.Walk && far > 8f || fleeFor > 0f && me.Breath > 0.2f;
            if (me.Mode == Mode.Ground || me.Mode == Mode.Line)
            {
                if (how == Nav.How.Over && flat < 1.5f) { pad.Jump = wait <= 0f; pad.JumpHeld = true; if (pad.Jump) wait = 0.45f; }
                if (how == Nav.How.Leap) { bool edge = me.Pos.y - sim.World.Top(me.Pos.x + World.Flat(off).x * 0.6f, me.Pos.z + World.Flat(off).z * 0.6f, me.Pos.y + 0.4f) > 0.8f; pad.Dash = me.Breath > 0.2f; if (edge && wait <= 0f) { pad.Jump = true; wait = 0.5f; } pad.JumpHeld = true; }
            }
            else pad.JumpHeld = how != Nav.How.Down;
            // Too short: once more, in the air
            if (me.Mode == Mode.Air && how == Nav.How.Leap && me.Vel.y < -2f && off.y > -0.5f && flat > 1f && wait <= 0f) { pad.Jump = true; wait = 0.5f; }

            // Getting nowhere: jump, and if that's no good, think again.
            if ((me.Pos - stuckAt).sqrMagnitude > 0.6f) { stuckAt = me.Pos; stuckFor = 0f; }
            else if ((stuckFor += dt) > 0.8f)
            {
                if (wait <= 0f && me.Mode != Mode.Air) { pad.Jump = true; wait = 0.6f; }
                if (stuckFor > 2.2f) { stuckFor = 0f; replan = 0f; goal = -1; if (Chance(0.5f)) sure *= 0.6f; }
            }
        }

        /// <summary>Lamps on its way it puts out: it knows its way in the dark.</summary>
        void Lamps()
        {
            if (lampWait > 0f || Me.Mode != Mode.Ground || Me.Act != Act.None) return;
            lampWait = 0.6f;
            int l = sim.AtHand(Me);
            if (l >= 0 && l < 100 && sim.World.Lit[l] && Chance(sneaky ? 0.6f : 0.2f)) pad.Use = true;
        }

        void Gadgets(bool knows, float far)
        {
            var me = Me;
            if (blinkAway > 0f) return;
            for (int s = 0; s < 2 && toolWait <= 0f; s++)
            {
                if (me.Left[s] <= 0 || me.Mode != Mode.Ground || me.Act != Act.None) continue;
                bool now = me.Kit[s] == Tool.Double && me.Calm > 3f && lostFor > 3f && Nav.Of(sim.Place).Inside[Nav.Of(sim.Place).Nearest(me.Pos)] && Chance(0.01f)
                           || me.Kit[s] == Tool.Caltrops && (fleeFor > 0f || lostFor > 4f && Chance(0.002f))
                           || me.Kit[s] == Tool.Firecrackers && knows && far > 7f && far < 14f && lostFor > 0.8f && Chance(0.01f);
                if (!now) continue;
                if (s == 0) pad.First = true; else pad.Second = true;
                toolWait = Any(4f, 9f);
                return;
            }
            if (me.Cool > 0f || abilityWait > 0f) return;
            if (me.Kit.Ability == Ability.Shadow && knows && far > 5f && far < 14f && Chance(0.01f)) { pad.Ability = pad.AbilityHeld = true; abilityWait = 6f; }
            if (me.Kit.Ability == Ability.Blink && knows && far > 6f && far < 13f && Chance(0.012f)) { blinkAway = 0.4f; abilityWait = 6f; }
        }

        // ------------------------------------------------------------------ keys that are held

        void Shift(float dt)
        {
            if (blinkAway <= 0f) return;
            blinkAway -= dt;
            pad.AbilityHeld = blinkAway > 0f || Me.Aiming && !Me.SpotGood && blinkAway > -0.4f;
            pad.Light = pad.Heavy = pad.Duck = false;
            // To the other one's back if it's hunting, else as far away as it looks.
            Vector3 to = fleeFor > 0f || Me.Health < 30f ? Me.Pos * 2f - Other.Pos : last - Solid.Dir(Other.Face) * 1.5f;
            Face(to + Vector3.up * 0.2f, 16f, dt);
        }
    }
}
