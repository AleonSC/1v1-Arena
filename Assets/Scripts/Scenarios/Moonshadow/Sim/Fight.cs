using UnityEngine;

namespace Moon.Sim
{
    public sealed partial class Ninja
    {
        float lightAsked = 9f, heavyAsked = 9f, chainLeft, flowLeft, guardWait, guardFor, guardUp = 9f, held, safe, peak;
        bool guardWas, sharp, struck, dashCut;
        int hitsDone, nextStep;
        /// <summary>Which way the blow goes, and how fast it takes its owner along.</summary>
        Vector3 strike = Vector3.forward;
        float lunge;

        public Vector3 Strike => strike;
        /// <summary>Close behind (or over) somebody who has no idea.</summary>
        public bool CanKill;
        public bool Safe => safe > 0f;
        public Blow Blow => Act == Act.Heavy ? Rules.Heavy(Kit.Weapon, heavyFlow) : Rules.Light(Kit.Weapon, Step);
        int heavyFlow;
        /// <summary>How many hits led up to the heavy that is going on.</summary>
        public int HeavyFlow => heavyFlow;
        /// <summary>How far it has come down since the highest point of this jump or fall.</summary>
        public float Fell => Mode == Mode.Air ? Mathf.Max(0f, peak - Pos.y) : 0f;

        void ResetFight()
        {
            lightAsked = heavyAsked = guardUp = 9f;
            chainLeft = flowLeft = guardWait = guardFor = held = safe = lunge = 0f;
            guardWas = sharp = struck = CanKill = false;
            hitsDone = nextStep = 0;
            throwing = -1;
        }

        void Do(Act act)
        {
            Act = act;
            ActFor = 0f;
            lunge = 0f;
            hitsDone = 0;
            struck = false;
        }

        /// <summary>One step of what the arms do.</summary>
        public void Fight(in Pad pad, float dt)
        {
            ActFor += dt;
            lightAsked = pad.Light ? 0f : lightAsked + dt;
            heavyAsked = pad.Heavy ? 0f : heavyAsked + dt;
            chainLeft -= dt;
            safe = Mathf.Max(0f, safe - dt);
            if ((flowLeft -= dt) <= 0f) Flow = 0;
            Hobbled = Mathf.Max(0f, Hobbled - dt);
            Firm = Mathf.Max(0f, Firm - dt);
            peak = Mode == Mode.Air ? Mathf.Max(peak, Pos.y) : Pos.y;
            lunge = 0f;
            Calm += dt;
            if (!Alive) return;
            if (Poison > 0f)
            {
                Poison -= dt;
                Health = Mathf.Max(1f, Health - Rules.PoisonRate * dt);
            }

            if (Held)
            {
                held += dt;
                if (ActFor >= Stun) { if (Act == Act.Downed || held > Rules.MostHeld * 0.8f) safe = Rules.Safe; Do(Act.None); }
            }
            else if (Act != Act.Killed && (held = Mathf.Max(0f, held - dt * 1.5f)) <= 0f) Shaken = 0;

            Guards(pad, dt);
            if (Attacking) Swing(dt);
            else if (Act == Act.Throw) Throwing();
            else if (Act == Act.Cast) { if (ActFor > 0.32f) Do(Act.None); }
            else if (Act == Act.Kill) { if (ActFor > Rules.KillTime) Do(Act.None); }

            bool rest = Attacking && ActFor > Blow.Wind + Blow.Live + Blow.Rest * (Act == Act.Heavy ? 0.75f : 0.3f);
            if (dodges && ModeFor < Rules.DodgeStrike) return;
            if (IsShadow || Aiming || !(Act == Act.None || rest) || !(Mode == Mode.Ground || Mode == Mode.Air || Mode == Mode.Line || Mode == Mode.Slide || Mode == Mode.Roll)) return;
            bool light = lightAsked < 0.22f, heavy = heavyAsked < 0.22f;
            if (!light && !heavy) return;
            if (sim.TryKill(this)) { lightAsked = heavyAsked = 9f; return; }
            if (heavy) Begin(Act.Heavy); else Begin(Act.Light);
        }

        void Begin(Act act)
        {
            bool fast = Dashing || Mode == Mode.Roll || Across(Vel) > Rules.Run + 1.5f;
            lightAsked = heavyAsked = 9f;
            if (act == Act.Light) { Step = chainLeft > 0f ? nextStep : 0; nextStep = (Step + 1) % Rules.Chain(Kit.Weapon); }
            else { heavyFlow = Flow; nextStep = 0; }
            Do(act);
            dashCut = fast;
            strike = sim.Toward(this);
            Guarding = false;
            var b = Blow;
            chainLeft = b.Whole + 0.45f;
            sim.Cue(act == Act.Heavy ? CueKind.HeavySwing : CueKind.Swing, Who, Chest, Step);
        }

        void Swing(float dt)
        {
            var b = Blow;
            float into = ActFor - b.Wind;
            // It goes along with the blow, but not into somebody.
            if (ActFor > b.Wind * 0.35f && into < b.Live && !sim.UpAgainst(this))
                lunge = (b.Lunge + (dashCut ? Rules.DashLunge : 0f)) / (b.Wind * 0.65f + b.Live);
            // On the way it still turns with its target a little.
            if (into < 0f) strike = Vector3.RotateTowards(strike, sim.Toward(this), 5f * dt, 0f);
            if (into >= 0f && into < b.Live + dt)
            {
                int due = Mathf.Min(b.Hits, 1 + (int)(into / b.Live * b.Hits));
                if (due > hitsDone) { hitsDone = due; struck = false; sim.Cut(this, b, Act == Act.Heavy); }
                if (!struck) struck = sim.Strike(this, b, Act == Act.Heavy, dashCut);
            }
            if (ActFor < b.Whole) return;
            Do(Act.None);
            if (Eyed) sim.Engage(Who, true);
        }

        /// <summary>A hit has landed: the next heavy comes quicker and harder.</summary>
        public void Landed()
        {
            Flow = Mathf.Min(Flow + 1, Rules.Flow);
            flowLeft = Rules.FlowFor;
        }

        void Guards(in Pad pad, float dt)
        {
            bool can = !IsShadow && !Aiming && (Act == Act.None || Attacking && ActFor > Blow.Wind + Blow.Live + Blow.Rest * 0.35f) && (Mode == Mode.Ground || Mode == Mode.Line || Mode == Mode.Air);
            guardUp += dt;
            if (pad.Guard && !guardWas)
            {
                // It only looked like a heavy.
                if (Act == Act.Heavy && ActFor < Blow.Wind * Rules.Feint) { Do(Act.None); chainLeft = 0f; can = Mode == Mode.Ground || Mode == Mode.Line || Mode == Mode.Air; sim.Cue(CueKind.Feint, Who, Chest); }
                // Only a fresh press parries, and not when it's hammered.
                sharp = guardUp > Rules.ParryAgain;
                guardUp = 0f;
            }
            guardWas = pad.Guard;
            if (pad.Guard && can && (Guarding || Guard > 0.08f))
            {
                if (Attacking) Do(Act.None);
                if (!Guarding) { guardFor = 0f; sim.Cue(CueKind.Raise, Who, Chest); }
                Guarding = true;
                guardFor += dt;
                guardWait = Rules.GuardWait;
                Guard -= dt / Rules.GuardFor;
                if (Guard <= 0f) Break();
            }
            else
            {
                Guarding = false;
                if ((guardWait -= dt) <= 0f && !Held) Guard = Mathf.Min(1f, Guard + dt / Rules.GuardBack);
            }
        }

        public bool Parries => Guarding && sharp && guardUp < Rules.Parry;

        /// <summary>Its guard is facing whatever is over there.</summary>
        public bool Covers(Vector3 from) => Guarding && Vector3.Angle(Forward, Flat(from - Pos)) < Rules.GuardAngle;

        public void Drain(float by)
        {
            Guard -= by;
            guardWait = Rules.GuardWait;
            if (Guard <= 0f) Break();
        }

        void Break()
        {
            Guard = 0f;
            Guarding = false;
            guardWait = 1.2f;
            sim.Cue(CueKind.Break, Who, Chest);
            Daze(Rules.BreakStun, Act.Broken);
        }

        /// <summary>A click while it can't do anything. Enough of them in one go and it's out of it, and nothing stuns it for a while.</summary>
        public void Struggle()
        {
            if (!Held || ++Shaken < Rules.Shakes) return;
            if (Act == Act.Downed) safe = Rules.Safe;
            Shaken = 0;
            held = 0f;
            Firm = Rules.Firm;
            Do(Act.None);
            sim.Cue(CueKind.Freed, Who, Chest);
        }

        /// <summary>Unable to do anything for a while; but never for too long in one go.</summary>
        public void Daze(float time, Act how)
        {
            if (!Alive) return;
            // Not now; but a blow of its own that was met is over all the same.
            if (Firm > 0f) { if (Attacking) Do(Act.None); return; }
            time = Mathf.Min(time, Mathf.Max(0.12f, Rules.MostHeld - held));
            // A flinch doesn't cut short something worse.
            if (Held && how == Act.Stunned && Stun - ActFor > time) return;
            Stun = time;
            Guarding = Dashing = Aiming = false;
            Do(how);
            if (Mode != Mode.Ground && Mode != Mode.Air && Mode != Mode.Line) { jumped = true; offGround = 9f; Vel = Vector3.zero; Go(Mode.Air); }
        }

        public void Hurt(float damage, float stun, Vector3 push, bool down = false)
        {
            if (!Alive) return;
            Health = Mathf.Max(0f, Health - damage);
            Shadow = 0f;
            if (Health <= 0f) { Die(push); return; }
            if (stun > 0f && Firm <= 0f) Daze(down ? Rules.Downed : stun, down ? Act.Downed : Act.Stunned);
            Vel += push;
        }

        public void Die(Vector3 push)
        {
            Health = 0f;
            Guarding = Dashing = Aiming = false;
            Shadow = 0f;
            Do(Act.Dead);
            Vel += push;
            sim.Cue(CueKind.Die, Who, Chest);
        }

        /// <summary>Its blow met another one: back it goes, and so does the other.</summary>
        public void Clashes(Vector3 back)
        {
            Daze(Rules.ClashStun, Act.Stunned);
            Vel = back * Rules.ClashPush;
        }

        /// <summary>Taken from behind: nothing to be done about it any more.</summary>
        public void Taken(float face)
        {
            Health = 0f;
            Guarding = Dashing = Aiming = false;
            Shadow = 0f;
            Face = face;
            Vel = Vector3.zero;
            Do(Act.Killed);
        }

        public void Take(Vector3 at, float face)
        {
            Pos = at;
            Vel = Vector3.zero;
            Face = face;
            strike = Solid.Dir(face);
            Go(Mode.Ground);
            Do(Act.Kill);
        }
    }

    public sealed partial class MoonSim
    {
        /// <summary>Which way a blow goes: where its owner looks, but at the other one if that's nearly there.</summary>
        internal Vector3 Toward(Ninja n)
        {
            Vector3 best = n.Forward;
            float near = 5.5f;
            foreach (var at in Targets(n))
            {
                Vector3 off = at - n.Pos;
                float d = off.magnitude;
                if (d < near && Mathf.Abs(off.y) < 2f && Vector3.Angle(World.Flat(off), n.Forward) < 65f) { near = d; best = World.Flat(off); }
            }
            return best;
        }

        readonly System.Collections.Generic.List<Vector3> targets = new System.Collections.Generic.List<Vector3>();

        /// <summary>Everything a ninja could take for the other one.</summary>
        System.Collections.Generic.List<Vector3> Targets(Ninja n)
        {
            targets.Clear();
            var o = Ninjas[1 - n.Who];
            if (o.Alive && !o.IsShadow) targets.Add(o.Pos);
            foreach (var t in Things) if (t.On && t.Kind == ThingKind.Double && t.Owner != n.Who) targets.Add(t.Pos);
            return targets;
        }

        internal bool UpAgainst(Ninja n)
        {
            foreach (var at in Targets(n)) { Vector3 off = at - n.Pos; if (Mathf.Abs(off.y) < 1.5f && new Vector2(off.x, off.z).magnitude < Rules.Near(n.Kit.Weapon) && Vector3.Dot(off, n.Strike) > 0f) return true; }
            return false;
        }

        static bool Within(Ninja n, Vector3 at, float reach, float arc)
        {
            Vector3 off = at - n.Pos;
            float far = new Vector2(off.x, off.z).magnitude;
            return off.y > -1.9f && off.y < 1.7f && far - Rules.Radius <= reach && (far < 0.6f || Vector3.Angle(n.Strike, World.Flat(off)) <= arc);
        }

        /// <summary>A blow that is live: does it hit? True once it has met somebody.</summary>
        internal bool Strike(Ninja n, Blow b, bool heavy, bool dashed)
        {
            foreach (var t in Things)
                if (t.On && t.Kind == ThingKind.Double && t.Owner != n.Who && Within(n, t.Pos, b.Reach, b.Arc)) { Pop(t, n); return true; }
            var o = Ninjas[1 - n.Who];
            if (!o.Alive || o.IsShadow || o.Safe || !Within(n, o.Pos, b.Reach, b.Arc) || !World.Clear(n.Chest, o.Chest, Through.Paper)) return false;
            bool sneaks = !Combat;
            Engage(n.Who);
            Vector3 way = World.Flat(o.Pos - n.Pos), at = Vector3.Lerp(n.Chest, o.Chest, 0.6f);
            if (way == Vector3.zero) way = n.Strike;
            // The sai's heavy, on its way back, takes hold of whatever comes at it.
            if (o.Act == Act.Heavy && o.Kit.Weapon == Weapon.Sai && o.ActFor > Rules.CatchFrom && o.ActFor < o.Blow.Wind && Vector3.Dot(o.Strike, way) < -0.4f)
            {
                o.ActFor = o.Blow.Wind - 0.1f;
                n.Daze(Rules.CatchStun, Act.Stunned);
                Cue(CueKind.Catch, o.Who, at, 1f, -way);
                Noise(o.Who, at, Rules.HearLand);
                return true;
            }
            // Blade on blade. A heavy goes right through a light one.
            if (o.Act == n.Act && o.ActFor > o.Blow.Wind - Rules.ClashEarly && o.ActFor < o.Blow.Wind + o.Blow.Live && Vector3.Dot(o.Strike, way) < -0.5f && Within(o, n.Pos, o.Blow.Reach, o.Blow.Arc))
            {
                n.Clashes(-way);
                o.Clashes(way);
                Cue(CueKind.Clash, n.Who, Vector3.Lerp(n.Chest, o.Chest, 0.5f), heavy ? 1f : 0.5f, way);
                Noise(n.Who, at, Rules.HearDash);
                return true;
            }
            if (o.Covers(n.Pos))
            {
                Noise(n.Who, at, Rules.HearDash);
                if (o.Parries)
                {
                    n.Daze(Rules.ParryStun, Act.Stunned);
                    n.Vel = -way * 2.5f;
                    o.Guard = Mathf.Min(1f, o.Guard + 0.35f);
                    Cue(CueKind.Parry, o.Who, at, 1f, -way);
                    return true;
                }
                Cue(CueKind.Block, o.Who, at, heavy ? 1f : 0.5f, -way);
                o.Vel += way * (b.Push * 1.3f);
                o.Drain(b.Guard);
                return true;
            }
            n.Landed();
            // Out of nowhere it hits like nothing else.
            float damage = b.Damage + (sneaks ? Rules.Ambush : 0f);
            Cue(heavy || sneaks ? CueKind.HeavyHit : CueKind.Hit, o.Who, at, damage, way);
            if (sneaks) Cue(CueKind.Ambush, n.Who, at, damage, way);
            // The full combo ends with the other one on the floor, and so does that.
            bool down = sneaks || heavy && b.Hits == 1 && n.Flow >= Rules.Flow;
            o.Hurt(damage + (dashed ? Rules.DashDamage : 0f), b.Stun, way * b.Push, down);
            return true;
        }

        readonly int[] leaves = new int[8];

        /// <summary>What else a blow goes through: paper walls, and lamps.</summary>
        internal void Cut(Ninja n, Blow b, bool heavy)
        {
            Vector3 a = n.Chest;
            for (int s = -1; s <= 1; s++)
            {
                if (s != 0 && b.Arc < 40f) continue;
                Vector3 to = a + Quaternion.Euler(0f, s * Mathf.Min(b.Arc, 60f) * 0.6f, 0f) * n.Strike * b.Reach;
                int c = World.Leaves(a, to, leaves);
                for (int i = 0; i < c; i++) Tear(leaves[i], a, to, heavy ? 2 : 1, heavy ? 1f : 0.7f, n.Who);
            }
            for (int i = 0; i < World.Lit.Length; i++)
                if (World.Lit[i] && Village.Place.Lamps[i].Kind != LampKind.Stone && Within(n, Village.Place.Lamps[i].At - Vector3.up * 0.9f, b.Reach, Mathf.Max(b.Arc, 30f))
                    && World.Clear(a, Village.Place.Lamps[i].At, Through.Paper)) Light(i, false, n.Who);
        }

        // ------------------------------------------------------------------ assassinations

        bool Behind(Ninja n, Ninja o)
        {
            Vector3 off = o.Pos - n.Pos;
            float far = new Vector2(off.x, off.z).magnitude;
            return Mathf.Abs(off.y) < 1.1f && far < Rules.KillReach && Vector3.Angle(-Solid.Dir(o.Face), World.Flat(-off)) < Rules.KillAngle
                   && Vector3.Angle(n.Forward, World.Flat(off)) < 75f && World.Clear(n.Chest, o.Chest, Through.Paper);
        }

        static bool Above(Ninja n, Ninja o)
        {
            Vector3 off = o.Pos - n.Pos;
            return n.Mode == Mode.Air && n.Fell > Rules.DropFrom - 1.2f && n.Vel.y < -3f && off.y < 0.2f && off.y > -3f && new Vector2(off.x, off.z).magnitude < 1.7f;
        }

        void Chances()
        {
            for (int i = 0; i < 2; i++)
            {
                var n = Ninjas[i];
                var o = Ninjas[1 - i];
                n.CanKill = n.Alive && o.Alive && !n.IsShadow && !o.IsShadow && !o.Safe && n.Act == Act.None && !Combat && (Behind(n, o) || Above(n, o));
            }
        }

        internal bool TryKill(Ninja n)
        {
            var o = Ninjas[1 - n.Who];
            if (!o.Alive || o.IsShadow || o.Safe || n.IsShadow || n.Act == Act.Kill) return false;
            bool above = Above(n, o);
            if (!Combat && (above || Behind(n, o)))
            {
                float face = above ? n.Face : o.Face;
                Vector3 at = o.Pos - Solid.Dir(face) * 0.62f;
                at.y = Mathf.Max(o.Pos.y, World.Top(at.x, at.z, o.Pos.y + 0.6f));
                if (o.Mode == Mode.Line || at.y > o.Pos.y + 0.5f) at = o.Pos - Solid.Dir(face) * 0.3f;
                o.Taken(face);
                n.Take(at, face);
                Cue(CueKind.Kill, n.Who, o.Chest, above ? 2f : 1f, Solid.Dir(face));
                return true;
            }
            if (!above || !World.Clear(n.Chest, o.Chest, Through.Paper)) return false;
            // It knew: still a heavy blow, unless it's met.
            Vector3 way = World.Flat(o.Pos - n.Pos);
            Engage(n.Who);
            if (o.Covers(n.Pos))
            {
                bool parried = o.Parries;
                Cue(parried ? CueKind.Parry : CueKind.Block, o.Who, o.Head, 1f, -way);
                if (parried) n.Daze(Rules.ParryStun, Act.Stunned); else { o.Drain(0.5f); n.Daze(0.25f, Act.Stunned); }
                n.Vel = -way * 4f + Vector3.up * 3f;
                return true;
            }
            Cue(CueKind.HeavyHit, o.Who, o.Head, 26f, way);
            o.Hurt(26f, 0.8f, way * 3f, true);
            n.Vel = Vector3.up * 4f + way * 1.5f;
            n.Landed();
            return true;
        }

        /// <summary>Sliding into somebody's legs.</summary>
        internal void SlideInto(Ninja n)
        {
            var o = Ninjas[1 - n.Who];
            Vector3 off = o.Pos - n.Pos;
            if (!o.Alive || o.IsShadow || o.Safe || o.Held || Mathf.Abs(off.y) > 0.6f || off.magnitude > 1.05f || Vector3.Dot(off, n.Vel) < 0f || o.Mode != Mode.Ground) return;
            Engage(n.Who);
            Cue(CueKind.Hit, o.Who, o.Pos + Vector3.up * 0.4f, 5f, World.Flat(n.Vel));
            o.Hurt(5f, 0.55f, World.Flat(n.Vel) * 3f + Vector3.up * 2f, true);
        }
    }
}
