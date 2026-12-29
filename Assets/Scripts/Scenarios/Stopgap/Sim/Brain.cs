using UnityEngine;

namespace Gap.Sim
{
    /// <summary>
    /// The bot. It looks for something long, or tapes two short things together, lays that over the next gap and goes on; a good
    /// one takes its bridge along. Whoever comes too near gets shoved, and now and then it throws something. It plays with the same
    /// buttons as everybody.
    /// </summary>
    public sealed class Brain
    {
        enum Job { Think, Fetch, Lift, Tape, Carry, Look, Cross, Pester, Finish, Leap }

        readonly GapSim sim;
        readonly int me;
        readonly float skill;
        readonly System.Random dice;

        Job job;
        GapSim.Thing want, bridge, more, sour;
        float since, wait, stuck, dodge, side, pester, shove, look;
        int from, tries;
        Vector3 lastAt, wobble;
        Pad pad;
        bool grab, toss;

        public Brain(GapSim sim, int me, float skill, int seed)
        {
            this.sim = sim; this.me = me; this.skill = skill;
            dice = new System.Random(seed);
            pester = By(40f, 14f);
            wait = By(2.6f, 0.3f);
        }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Dice(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        Hauler Me => sim.Haulers[me];
        Hauler Foe => sim.Haulers[1 - me];
        Canyon Canyon => sim.Canyon;
        int Side => Canyon.Side(me);

        void Go(Job next) { job = next; since = 0f; stuck = 0f; }

        public Pad Think(float dt)
        {
            pad = default;
            grab = false;
            toss = false;
            if (sim.Outcome != 0 || !Me.Free) { if (want != null && from >= 0 && (job == Job.Fetch || job == Job.Lift)) sour = want; want = bridge = null; Go(Job.Think); wait = By(0.9f, 0.2f); return pad; }
            since += dt; wait -= dt; pester -= dt; shove -= dt; dodge -= dt; look -= dt;
            if (look <= 0f) { look = Dice(0.4f, 1.1f); wobble = new Vector3(Dice(-1f, 1f), Dice(-1f, 1f), Dice(-1f, 1f)) * By(0.09f, 0.015f); }
            if (Me.Held == null && (job == Job.Lift || job == Job.Carry || job == Job.Tape)) Go(Job.Think); // somebody knocked it out of my hands
            switch (job)
            {
                case Job.Think: Decide(); break;
                case Job.Fetch: Fetch(); break;
                case Job.Lift: Lift(); break;
                case Job.Carry: Carry(); break;
                case Job.Tape: Tape(); break;
                case Job.Look: if (since > By(3f, 0.35f)) Go(Job.Think); break;
                case Job.Cross: Cross(); break;
                case Job.Pester: Pester(); break;
                case Job.Finish: Finish(); break;
                case Job.Leap: Leap(); break;
            }
            Rude();
            Unstick(dt);
            pad.Grab = grab;
            pad.Throw |= toss;
            return pad;
        }

        // ---------------------------------------------------------------- the lie of the land

        /// <summary>Rocks are 0 to 2, the near rim is -1 and the far one 3.</summary>
        float Begins(int rock) => rock < 0 ? -Canyon.Behind : rock >= Canyon.Pillars ? Canyon.Width : Canyon.Right[rock].Near;
        float Ends(int rock) => rock < 0 ? 0f : rock >= Canyon.Pillars ? Canyon.Width + Canyon.Beyond : Canyon.Right[rock].Far;
        float Top(int rock) => rock < 0 || rock >= Canyon.Pillars ? 0f : Canyon.Right[rock].Top.y;
        float Mid(int rock) => rock < 0 || rock >= Canyon.Pillars ? Side * Canyon.Lane : Side * Canyon.Right[rock].Top.x;
        /// <summary>Along which line to go from this rock to the next: one that suits both.</summary>
        float Line(int rock)
        {
            if (rock < 0) return Mid(0);
            return rock >= Canyon.Pillars - 1 ? Mid(rock) : (Mid(rock) + Mid(rock + 1)) * 0.5f;
        }
        bool Within(int rock, float x) => rock < 0 || rock >= Canyon.Pillars || Mathf.Abs(x - Mid(rock)) < 0.72f;

        int Here
        {
            get
            {
                float z = Me.At.z;
                for (int i = Canyon.Pillars; i >= 0; i--) if (z > Begins(i) - 0.05f) return i;
                return -1;
            }
        }

        /// <summary>One end of it, or of all that is taped to it: 1 the far one, -1 the near one, or anywhere between.</summary>
        Vector3 End(GapSim.Thing t, float way)
        {
            sim.Ends(t.Body, out var a, out var b);
            return Vector3.LerpUnclamped(a, b, (way + 1f) * 0.5f);
        }
        float Long(GapSim.Thing t) => sim.Ends(t.Body, out _, out _);
        static bool Quiet(GapSim.Thing t) => t.Body.Going.sqrMagnitude < 0.3f && t.Body.Spin.sqrMagnitude < 0.3f;
        /// <summary>It is a bridge, or part of one: tape goes on what is picked up, not on what lies.</summary>
        bool Lies(GapSim.Thing t) => sim.Gang(t.Body).Exists(b => sim.World.Pegged(b));
        bool InHand(GapSim.Thing t) => Me.Crew.Contains(t.Body) || Foe.Crew.Contains(t.Body);

        /// <summary>What reaches from this rock to the next, and stands somebody with that many kilos in hand walking over it.</summary>
        GapSim.Thing Bridge(int rock, float load = 0f)
        {
            if (rock < -1 || rock >= Canyon.Pillars) return null;
            float a = Ends(rock), b = Begins(rock + 1);
            GapSim.Thing best = null;
            foreach (var t in sim.Things)
            {
                if (t == null || t.Chute || InHand(t) || !Quiet(t) || !Stands(t, load)) continue;
                if (Mathf.Abs(t.Body.At.z - (a + b) * 0.5f) > 4f) continue;
                Vector3 p = End(t, -1f), q = End(t, 1f);
                if (p.z > q.z) (p, q) = (q, p);
                if (p.z > a - 0.02f || q.z < b + 0.02f || Mathf.Abs(p.x) < 1f) continue;
                Vector3 pa = Vector3.LerpUnclamped(p, q, (a - p.z) / (q.z - p.z)), pb = Vector3.LerpUnclamped(p, q, (b - p.z) / (q.z - p.z));
                if (!Within(rock, pa.x) || !Within(rock + 1, pb.x) || pa.x * Side < 0f || Mathf.Abs(pa.y - Top(rock)) > 0.95f || Mathf.Abs(pb.y - Top(rock + 1)) > 0.95f) continue;
                if (best == null || Junk.Of(t.Kind).Life == 0f || t.Wear < best.Wear) best = t;
            }
            return best;
        }
        /// <summary>Whether it will not snap this time. The easy bot has a rosy view of planks.</summary>
        bool Stands(GapSim.Thing t, float load)
        {
            float life = Junk.Of(t.Kind).Life, more = 1f + load / Rules.Weight;
            return life == 0f || sim.World.Taped(t.Body) || t.Wear + 1.5f * more / life * By(0.45f, 1f) < 1f;
        }
        float Needs(int rock) => Begins(rock + 1) - Ends(rock) + Rules.Lap * 2f + 0.08f;
        bool Reaches(GapSim.Thing t, int rock) => Long(t) > Needs(rock);

        // ---------------------------------------------------------------- what now?

        void Decide()
        {
            if (wait > 0f) { Face(Me.At + new Vector3(0f, 1.2f, 6f)); return; }
            int rock = Here;
            from = rock;
            if (rock >= Canyon.Pillars) { Go(Job.Finish); return; }
            if (Me.Held != null) { Go(want != null && want.Body == Me.Held ? Job.Carry : Job.Lift); return; }

            bridge = Bridge(rock);
            if (bridge != null)
            {
                // How far does it go on, and what for the gap after that? The last bridge will do if it reaches and holds; or else something from here comes along.
                int end = rock;
                GapSim.Thing last = bridge;
                for (var b = bridge; b != null; b = Bridge(end)) { last = b; end++; }
                if (rock < 0 && end < Canyon.Pillars && !(Reaches(last, end) && Stands(last, 30f) && last != sour))
                {
                    want = Pick(rock, end);
                    if (want != null) { Go(Job.Fetch); return; }
                }
                Go(Job.Cross);
                return;
            }

            want = Pick(rock, rock);
            if (want != null) { Go(Job.Fetch); return; }
            // Nothing to be had here: the short way back for more.
            if (rock >= 0) { Go(Job.Leap); return; }
            // Wait for the plane, out of the way.
            Face(new Vector3(Mid(0), 6f, 0f));
            Walk(new Vector3(Mid(0), 0f, -2f));
            if (pester < 0f) Pestering();
        }

        bool Mine(GapSim.Thing t, int rock)
        {
            if (t == null || InHand(t) || t.Chute || !Quiet(t) || t == bridge || t.Body.At.y < -1.5f || Foe.Under == t.Body) return false;
            Vector3 a = End(t, -1f), b = End(t, 1f), near = (a - Me.At).sqrMagnitude < (b - Me.At).sqrMagnitude ? a : b;
            return rock < 0 ? Mathf.Max(a.z, b.z) < 0.4f : Mathf.Abs(near.z - Canyon.Right[rock].Top.z) < 1.25f && Mathf.Abs(near.x - Mid(rock)) < 1.3f;
        }

        /// <summary>
        /// The handiest thing on this rock that reaches over the gap behind rock `gap`, alone or with something taped to it. What
        /// that is, is in `more`.
        /// </summary>
        GapSim.Thing Pick(int rock, int gap)
        {
            GapSim.Thing best = null, with = null;
            float least = float.MaxValue, needs = Needs(gap);
            more = null;
            bool taped = Me.Tape > 0;
            foreach (var t in sim.Things)
            {
                if (!Mine(t, rock) || !Stands(t, 0f) || rock >= 0 && t == sour) continue;
                var j = Junk.Of(t.Kind);
                float reach = Long(t);
                if (reach < 1.7f) continue;
                Vector3 at = t.Body.At;
                float cost = Geo.FlatGap(at, Me.At) + j.Mass * By(0.02f, 0.05f) + (float)dice.NextDouble() * By(4f, 0.5f) + t.Wear * By(2f, 9f);
                if (at.x * Side < 0.5f) cost += at.x * Side < -2.5f ? 7f : By(2f, -1.5f); // the one in the middle is better taken than left; stealing takes time
                if (reach > needs) { if (cost < least) { least = cost; best = t; with = null; } continue; }
                if (!taped || cost > least) continue;
                foreach (var o in sim.Things)
                {
                    if (o == t || !Mine(o, rock) || reach + Long(o) < needs + 0.05f || sim.World.Taped(o.Body) || sim.World.Pegged(o.Body)) continue;
                    float both = cost + 1.5f + Geo.FlatGap(o.Body.At, at) + Junk.Of(o.Kind).Mass * By(0.02f, 0.05f) + (rock < 0 ? 0f : 2f);
                    if (both < least) { least = both; best = t; with = o; }
                }
            }
            more = with;
            return best;
        }

        // ---------------------------------------------------------------- getting hold of it

        void Fetch()
        {
            if (want == null || !want.Body.Here || InHand(want) || since > 14f) { Go(Job.Think); wait = 0.1f; return; }
            int rock = Here;
            Vector3 a = End(want, -0.8f), b = End(want, 0.8f), aim, stand;
            if (rock < 0)
            {
                // The end that is nearer; from there it needs the least swinging about.
                aim = Geo.FlatGap(a, Me.At) < Geo.FlatGap(b, Me.At) ? a : b;
                var off = Geo.Flat(Me.At - aim);
                stand = aim + (off.sqrMagnitude > 0.01f ? off.normalized : Vector3.back) * 1.25f;
            }
            else
            {
                // On a rock: from beside it, so as not to stand on it.
                a = End(want, -1f); b = End(want, 1f);
                aim = Mathf.Abs(a.z - Canyon.Right[rock].Top.z) < Mathf.Abs(b.z - Canyon.Right[rock].Top.z) ? a : b;
                var other = aim == a ? b : a;
                aim = Vector3.Lerp(aim, other, 0.06f);
                float beside = Me.At.x > aim.x ? 1f : -1f;
                stand = new Vector3(aim.x + beside * Mathf.Min(0.8f, Wide(aim) + 0.36f), Top(rock), Mathf.Clamp(aim.z + 0.8f, Begins(rock) + 0.4f, Ends(rock) - 0.3f));
            }
            Face(aim);
            float left = Geo.FlatGap(stand, Me.At);
            if (left > 0.12f && !(rock < 0 && left < 0.7f && sim.InReach(me) == want.Body)) Walk(stand, rock < 0 && left > 2f && skill > 0.35f);
            else if (Turned(aim, By(9f, 5f)) || since > 5f)
            {
                if (sim.InReach(me) == want.Body && Me.Under != want.Body && since > By(0.5f, 0.12f)) { grab = !Me.GrabWas; if (grab) Go(Job.Lift); }
                else if (since > 6f) { side = Dice(0f, 1f) < 0.5f ? -1f : 1f; dodge = 0.5f; since = 3f; if (++tries > 5) { tries = 0; Go(rock < 0 ? Job.Think : Job.Leap); } }
            }
        }

        /// <summary>Half the width of whatever has its end here.</summary>
        float Wide(Vector3 end)
        {
            float wide = 0.2f, near = float.MaxValue;
            foreach (var t in sim.Things) if (t != null) { float d = (t.Body.At - end).sqrMagnitude; if (d < near && (t == want || sim.World.Taped(t.Body))) { near = d; wide = Junk.Of(t.Kind).Half.x; } }
            return wide;
        }

        void Lift()
        {
            // Out in front, turned the way it has to go, a bit up so that it clears the wardrobes.
            var ahead = new Vector3(Me.At.x, 0f, 60f);
            Face(ahead + Vector3.up * 12f);
            int rock = Here;
            if (rock >= 0 && rock < Canyon.Pillars) Walk(new Vector3(Mid(rock), 0f, Canyon.Right[rock].Top.z), false, 0.7f); // a load that swings pushes whoever holds it about
            if (since < By(1.1f, 0.4f)) return;
            if (Me.Hold != Hold.Ahead) { pad.Turn = !Me.TurnWas; return; }
            if (more != null && Me.Hands.Lag < 0.4f) { Go(Job.Tape); return; }
            if (Me.Held.Mass > 45f && rock < 0 && Me.At.z > -4f) Walk(new Vector3(Me.At.x, 0f, -5f)); // room to swing it
            bool swung = Vector3.Dot(Me.Held.Face * Vector3.forward * Me.End, Vector3.forward) > 0.9f;
            if (swung && Me.Hands.Lag < 0.5f || since > 2.5f) Go(more != null ? Job.Tape : Job.Carry);
        }

        /// <summary>Something in hand that is too short: up to the other thing, look at it, and round goes the tape.</summary>
        void Tape()
        {
            if (Me.Hold != Hold.Ahead) { if (since > 0.15f && !Me.TurnWas) pad.Turn = true; return; }
            if (more == null || !more.Body.Here || InHand(more) || Me.Tape <= 0 || since > 8f) { more = null; Go(Job.Carry); return; }
            var at = more.Body.At;
            Face(at);
            if (sim.TapeTo(me) == more.Body && Turned(at, 25f)) { if (since > By(1.6f, 0.25f)) { pad.Tape = !Me.TapeWas; if (pad.Tape) { more = null; Go(Job.Lift); } } }
            else if (Geo.FlatGap(at, Me.At) > 1.6f) Walk(at, false, 0.9f);
        }

        // ---------------------------------------------------------------- getting it there

        void Carry()
        {
            int rock = Here;
            if (rock >= Canyon.Pillars) { Drop(); return; }
            // On the way there may be bridges that stand already: with something in hand they are crossed just the same.
            bridge = Bridge(rock, Me.Held.Mass);
            if (bridge != null) { from = rock; Go(Job.Cross); return; }
            var edge = new Vector3(Line(rock), Top(rock), Ends(rock) - (rock < 0 ? 0.9f : 0.7f));
            Face(new Vector3(edge.x, Me.At.y + 1.6f, Begins(rock + 1) + 1.5f));
            // Straight on for the last bit, or the far end swings about.
            var to = edge;
            if (rock < 0 && Mathf.Abs(Me.At.x - edge.x) > 0.5f) to.z = Mathf.Min(-2.4f, Me.At.z + 1.5f);
            Walk(to, false, By(0.55f, 1f));
            // The rules say where it would lie. A slow one takes a moment to believe it.
            if (Me.Plan.How == Laid.Safe && Mathf.Abs(Me.Plan.Near.x - edge.x) < 0.45f && Within(rock + 1, Me.Plan.Far.x)) sure += 1f / 60f; else sure = 0f;
            if (sure > By(0.7f, 0.12f)) { sure = 0f; from = rock; tries = 0; Drop(); return; }
            // Too short after all: tape something else to it, or let it be.
            if (Me.Plan.How == Laid.Short && since > 1f && Geo.FlatGap(edge, Me.At) < 0.3f)
            {
                more = null;
                if (Me.Tape > 0) foreach (var t in sim.Things) if (Mine(t, rock) && !Lies(t) && Me.Long + Long(t) > Needs(rock) && (more == null || Geo.FlatGap(t.Body.At, Me.At) < Geo.FlatGap(more.Body.At, Me.At))) more = t;
                if (more != null) { Go(Job.Tape); return; }
                Drop();
                wait = 0.5f;
                return;
            }
            if (since > 12f) { Drop(); wait = 0.5f; }
        }
        float sure;

        void Drop() { grab = !Me.GrabWas; if (grab) { want = null; Go(Job.Look); } }

        // ---------------------------------------------------------------- over it

        void Cross()
        {
            var t = bridge;
            if (t == null || !t.Body.Here) { Go(Job.Think); return; }
            Vector3 p = End(t, -1f), q = End(t, 1f);
            if (p.z > q.z) (p, q) = (q, p);
            float a = Ends(from), b = Begins(from + 1), z = Me.At.z;
            if (z > b + 0.35f && Me.Grounded) { tries = 0; Go(Job.Think); return; }
            float On(float at) => Mathf.LerpUnclamped(p.x, q.x, (at - p.z) / Mathf.Max(0.1f, q.z - p.z));
            float off = Me.At.x - On(z);
            bool holding = Me.Held != null;
            // Onto its line first, then along it.
            Vector3 to;
            bool over = z > a - 0.25f;
            if (!over && Mathf.Abs(off) > 0.08f) to = new Vector3(On(a), 0f, Mathf.Min(a - 0.3f, Mathf.Max(z, a - 0.9f)));
            else to = new Vector3(On(Mathf.Min(z + 0.6f, b + 0.6f)) - off * 0.5f, 0f, Mathf.Min(z + 0.6f, b + 0.7f));
            Face(holding ? new Vector3(On(b + 2f), Me.At.y + 2.6f, z + 6f) : new Vector3(On(b), Mathf.Lerp(Me.At.y, 0f, 0.5f) + By(0.2f, 0.9f), b + 2f));
            Walk(to, !holding && over && Mathf.Abs(off) < 0.07f && skill > 0.55f && (int)t.Kind != (int)Kind.Lamp, By(over ? 0.55f : 0.75f, 1f));
            // Up onto something thick.
            if (Me.Grounded && since > 0.4f && Geo.Flat(Me.Going).magnitude < 0.6f && (pushing += 1f / 60f) > 0.12f) { pad.Jump = !Me.JumpWas; pushing = 0f; }
            if (since > 9f) { Go(Job.Think); wait = 0.2f; }
        }
        float pushing;

        void Leap()
        {
            // Into the canyon: it is the quickest way back to the junk.
            int rock = Here;
            if (rock < 0 || rock >= Canyon.Pillars) { Go(Job.Think); return; }
            float x = Mid(rock) - Side * 3f;
            Face(new Vector3(x, -3f, Me.At.z));
            Walk(new Vector3(x, 0f, Me.At.z));
            if (Me.Held != null) grab = !Me.GrabWas;
        }

        void Finish()
        {
            var door = Canyon.Door;
            Face(door + new Vector3(0f, 1.2f, 1f));
            Walk(door + new Vector3(0f, 0f, 0.2f), true);
            if (Me.Held != null) grab = !Me.GrabWas;
        }

        // ---------------------------------------------------------------- manners

        /// <summary>Whoever stands in the way gets a push.</summary>
        void Rude()
        {
            if (Me.Held != null || shove > 0f || !Foe.Free) return;
            var off = Foe.At - Me.At;
            if (off.sqrMagnitude > 2.4f || Mathf.Abs(Geo.Wrap(Geo.YawOf(off) - Me.Yaw)) > 30f) return;
            pad.Throw = true;
            shove = By(4f, 1f);
        }

        void Pestering()
        {
            pester = By(30f, 12f);
            GapSim.Thing best = null;
            float near = 4.5f;
            foreach (var t in sim.Things)
            {
                if (t == null || t.Chute || InHand(t) || Junk.Of(t.Kind).Mass > 24f || (int)t.Kind < Junk.Long || !Quiet(t)) continue;
                float d = (t.Body.At - Me.At).magnitude;
                if (d < near) { near = d; best = t; }
            }
            if (best == null) return;
            want = best;
            Go(Job.Pester);
        }
        void Pester()
        {
            if (since > 8f || want == null || !want.Body.Here) { if (Me.Held != null) Drop(); else Go(Job.Think); return; }
            if (Me.Held == null)
            {
                if (Me.SinceThrow < 0.5f) { Go(Job.Think); want = null; return; }
                var at = want.Body.At;
                Face(at);
                if (sim.InReach(me) == want.Body) { grab = !Me.GrabWas; return; }
                Walk(at);
                return;
            }
            Vector3 off = Foe.Eye - Me.Eye;
            float speed = Mathf.Min(Rules.ThrowMost, Rules.ThrowPush * Me.Held.Light), flat = Geo.Flat(off).magnitude, time = flat / speed;
            var goal = Foe.Eye + Foe.Going * time + Vector3.up * (0.5f * Rules.Gravity * time * time - 0.6f);
            Face(goal);
            toss = Me.Wind < 1f || !Turned(goal, 4f);
        }

        // ---------------------------------------------------------------- arms and legs

        void Face(Vector3 at, float hurry = 8f)
        {
            var off = at + wobble * (at - Me.Eye).magnitude - Me.Eye;
            float fast = By(170f, 460f) / 60f, yaw = Geo.Wrap(Geo.YawOf(off) - Me.Yaw), pitch = Geo.PitchOf(off) - Me.Pitch;
            pad.Look = new Vector2(Mathf.Clamp(yaw * hurry / 60f * 1.6f, -fast, fast), Mathf.Clamp(pitch * hurry / 60f * 1.6f, -fast, fast));
        }
        bool Turned(Vector3 at, float within)
        {
            var off = at - Me.Eye;
            return Mathf.Abs(Geo.Wrap(Geo.YawOf(off) - Me.Yaw)) < within && Mathf.Abs(Geo.PitchOf(off) - Me.Pitch) < within;
        }

        void Walk(Vector3 to, bool run = false, float pace = 1f)
        {
            var way = Geo.Flat(to - Me.At);
            float far = way.magnitude;
            if (far < 0.02f) return;
            way /= far;
            if (Here < 0 && far > 0.6f && Me.At.z < -0.8f) way = Around(way, Mathf.Min(1.5f, far));
            if (dodge > 0f) way = (way * 0.3f + Vector3.Cross(Vector3.up, way) * side).normalized;
            way *= pace * Mathf.Min(1f, far * 5f);
            pad.Move = new Vector2(Vector3.Dot(way, Geo.Right(Me.Yaw)), Vector3.Dot(way, Geo.Ahead(Me.Yaw)));
            pad.Run = run;
        }

        static readonly float[] sides = { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 110f, -110f };
        /// <summary>The way nearest to this one on which nothing stands too high to step over.</summary>
        Vector3 Around(Vector3 way, float far)
        {
            foreach (float turn in sides)
            {
                var w = Geo.Ahead(Geo.YawOf(way) + turn);
                Vector3 beside = Vector3.Cross(Vector3.up, w) * 0.3f, foot = Me.At + Vector3.up * 0.55f;
                bool free = true;
                for (int i = -1; i <= 1 && free; i++)
                    free = sim.World.Cast(foot + beside * i, w, far, b => b.Player != 0 || b == Me.Held || want != null && b == want.Body, out _, out _) == null;
                if (free && (Me.At + w * 0.7f).z < -0.2f) return w;
            }
            return way;
        }

        void Unstick(float dt)
        {
            bool trying = pad.Move.sqrMagnitude > 0.2f;
            stuck = trying && Geo.FlatGap(Me.At, lastAt) < 0.35f * dt ? stuck + dt : Mathf.Max(0f, stuck - dt * 2f);
            lastAt = Me.At;
            if (stuck < 0.6f || Here >= 0 && Here < Canyon.Pillars) return;
            stuck = 0f;
            dodge = 0.7f;
            side = Dice(0f, 1f) < 0.5f ? -1f : 1f;
            if (Me.At.z < -1.5f || Me.At.z > Canyon.Width + 1f) pad.Jump = true;
        }
    }
}
