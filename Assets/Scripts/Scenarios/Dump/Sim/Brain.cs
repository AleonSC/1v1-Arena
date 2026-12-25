using System.Collections.Generic;
using UnityEngine;

namespace Dump.Sim
{
    /// <summary>
    /// The bot. It follows the flies to a heap, throws rubbish aside until the banana shows, and carries it off; and when the
    /// other one gets in its way, or has a banana, it throws things and grabs. It plays with the same buttons as everybody.
    /// </summary>
    public sealed class Brain
    {
        enum Job { Search, Dig, Carry, Fight, Loose }

        readonly DumpSim sim;
        readonly Trails trails;
        readonly int me;
        readonly float skill;
        readonly System.Random dice;
        readonly List<Vector3> way = new List<Vector3>();
        readonly bool[] visited = new bool[Pit.Drifts.Length];

        Job job;
        Vector3 goal, wobble, lastAt;
        int target = -1, drift = -1, thrown;
        float since, think, routed, wait, stuck, anger, dodge, side, unstick, missed;
        bool grab, hit, jump;
        Pad pad;

        public Brain(DumpSim sim, int me, float skill, int seed)
        {
            this.sim = sim; this.me = me; this.skill = skill;
            dice = new System.Random(seed);
            trails = new Trails(sim.Pit);
            anger = 4f;
        }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Dice(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        Diver Me => sim.Divers[me];
        Diver Foe => sim.Divers[1 - me];
        Heap Heap => sim.Heap;

        public Pad Think(float dt)
        {
            pad = default;
            jump = false;
            if (sim.Outcome != 0 || Me.Busy) { grab = hit = false; way.Clear(); routed = 0f; return pad; }
            since += dt; think -= dt; routed -= dt; wait -= dt; anger -= dt; unstick -= dt; missed -= dt;
            Decide();
            switch (job)
            {
                case Job.Search: Search(dt); break;
                case Job.Dig: Dig(dt); break;
                case Job.Carry: Carry(dt); break;
                case Job.Fight: Fight(dt); break;
                case Job.Loose: Loose(dt); break;
            }
            Unstick(dt);
            pad.Grab = grab; pad.Hit = hit; pad.Jump = jump;
            return pad;
        }

        void Go(Job next) { if (job == next) return; job = next; since = 0f; hit = false; way.Clear(); routed = 0f; }

        // ---------------------------------------------------------------- what now?

        void Decide()
        {
            if (Foe.Holding) { Go(Job.Loose); return; }
            if (sim.HasBanana(me)) { Go(Job.Carry); return; }
            float gap = (Foe.At - Me.At).magnitude;
            bool theyHave = sim.HasBanana(1 - me);
            if (job == Job.Fight)
            {
                if (since > (theyHave ? By(6f, 12f) : By(2.5f, 4f)) || Foe.Down > 0f && !theyHave) { anger = theyHave ? By(3f, 1f) : By(9f, 5f); grab = Me.Item >= 0 && grab; Go(Job.Search); target = -1; }
                return;
            }
            if (Foe.Busy || Foe.Safe > 0f) { }
            // Somebody with a banana is worth running after, unless they are nearly there and it is far.
            else if (theyHave && anger < By(0f, 5f) && gap < By(10f, 26f)) { Go(Job.Fight); return; }
            else if (anger < 0f && gap < By(5f, 9f) && Me.Item < 0) { Go(Job.Fight); return; }
            if (job == Job.Carry || job == Job.Loose) Go(Job.Search);
            if (think > 0f) return;
            think = By(0.5f, 0.2f);
            // A banana that lies about in the open, or one whose flies are near.
            int best = -1;
            float least = By(11f, 26f);
            for (int i = 0; i < Rules.Bananas; i++)
            {
                if (!There(i)) continue;
                float far = Geo.FlatGap(Heap.Things[i].At, Me.At), see = sim.Known[i] || sim.Clock < Rules.Hints ? 60f : By(2.2f, 5f);
                if (far < see && far < least) { least = far; best = i; }
            }
            if (best >= 0 && best != target) { target = best; thrown = 0; wait = sim.Known[best] ? 0.3f : By(3f, 0.6f); }
            if (target >= 0 && !There(target)) target = -1;
            Go(target >= 0 ? Job.Dig : Job.Search);
        }

        bool There(int i) => Heap.Things[i].Kind == Kind.Banana && !Heap.Things[i].Gone && Heap.Things[i].Hand < 0;

        // ---------------------------------------------------------------- jobs

        void Search(float dt)
        {
            if (drift < 0 || visited[drift]) Choose();
            var d = Pit.Drifts[drift];
            var to = new Vector3(d.X, 0f, d.Z);
            if (Geo.FlatGap(to, Me.At) > d.Wide * 0.8f) { if (Me.Item >= 0) Toss(dt); Walk(to, dt, true); return; }
            // Nothing buzzes here, but the easy bot digs about for a while all the same.
            if (thrown >= By(6f, 2f) || since > By(22f, 7f)) { visited[drift] = true; thrown = 0; since = 0f; return; }
            if (Me.Item >= 0) { Toss(dt); return; }
            Reach(to + new Vector3(Mathf.Sin(sim.Time * 1.3f), sim.Pit.Ground(to) + 0.3f, Mathf.Cos(sim.Time * 0.9f)), dt, -1);
        }

        void Choose()
        {
            // Flies can be seen from afar, for those who look.
            int best = -1;
            float least = 1e9f;
            bool looks = Dice(0f, 1f) < By(0.12f, 0.85f);
            for (int i = 0; i < Pit.Drifts.Length; i++)
            {
                if (visited[i]) continue;
                var at = new Vector3(Pit.Drifts[i].X, 0f, Pit.Drifts[i].Z);
                float far = Geo.FlatGap(at, Me.At) + Dice(0f, By(16f, 6f));
                bool flies = false;
                for (int k = 0; k < Rules.Bananas; k++) flies |= There(k) && Geo.FlatGap(Heap.Things[k].At, at) < Pit.Drifts[i].Wide + 0.6f;
                if (looks && !flies) far += 100f;
                if (far < least) { least = far; best = i; }
            }
            if (best < 0) { for (int i = 0; i < visited.Length; i++) visited[i] = false; best = dice.Next(visited.Length); }
            drift = best;
            thrown = 0; since = 0f;
        }

        void Dig(float dt)
        {
            if (Me.Item >= 0) { Toss(dt); return; }
            var at = Heap.Things[target].At;
            if (since > 16f) { since = 0f; target = -1; think = 1.5f; if (drift >= 0) visited[drift] = true; drift = -1; return; }
            Reach(at, dt, target);
        }

        /// <summary>Goes near something, looks at it and takes hold of whatever is there. want: the one it is after, or -1.</summary>
        void Reach(Vector3 at, float dt, int want)
        {
            float far = Geo.FlatGap(at, Me.At);
            if (far > 1.35f || far > 0.9f && Mathf.Abs(at.y - Me.At.y) > 1.2f) { grab = false; Walk(at, dt, far > 4f); if (far > 2.5f) return; }
            float off = Look(at, dt, By(300f, 620f));
            if (off > 7f) { grab = false; return; }
            int i = sim.Pick(me, out _);
            if (i < 0 || want < 0 && i < Rules.Bananas && !There(i))
            {
                // Out of reach after all: a step closer, or round to the other side.
                grab = false;
                pad.Move = new Vector2(0.5f * Mathf.Sin(sim.Time * 1.7f), far > 0.5f ? 0.7f : -0.5f);
                return;
            }
            if (Me.Load > 1f && far < 1f) pad.Move = new Vector2(0f, -0.2f);
            // Pressing again every now and then: a grab that caught nothing has to be let go of.
            if (wait > 0f) { grab = false; return; }
            grab = true;
            if (Me.Item < 0 && Me.SinceReach > 0.45f && missed <= 0f) { missed = 0.7f; wait = By(0.25f, 0.08f); }
        }

        /// <summary>Out of the way with it: over the shoulder, or at the other one if they are near.</summary>
        void Toss(float dt)
        {
            grab = true;
            bool foe = !Foe.Busy && (Foe.At - Me.At).magnitude < By(5f, 9f) && Foe.Safe <= 0f;
            float off;
            if (foe) off = LookThrow(dt);
            else
            {
                if (side == 0f) side = Dice(0f, 1f) < 0.5f ? -1f : 1f;
                var from = target >= 0 ? Heap.Things[target].At : new Vector3(Pit.Drifts[Mathf.Max(0, drift)].X, 0f, Pit.Drifts[Mathf.Max(0, drift)].Z);
                var away = Geo.Flat(Me.At - from);
                if (away.sqrMagnitude < 0.01f) away = Vector3.right;
                off = Look(Me.Eye + Geo.Way(Geo.YawOf(away) + side * 50f, 12f) * 5f, dt, By(330f, 700f));
            }
            if (!hit) { if (off < (foe ? 25f : 60f)) hit = true; return; }
            if (Me.Wind >= (foe ? 0.95f : 0.15f) && off < (foe ? By(9f, 4f) : 40f)) { hit = false; side = 0f; thrown++; wait = foe ? 0.3f : Dice(0.6f, 1.4f) * By(1.5f, 0.25f); }
        }

        void Carry(float dt)
        {
            grab = true;
            float far = Geo.FlatGap(Pit.AtButton, Me.At);
            if (far > 0.35f) Walk(Pit.AtButton, dt, true);
            // Somebody in the way gets a tap on the arm: the hand with the banana stays shut.
            if (far > 1.6f) { hit = false; return; }
            Look(Pit.Button, dt, By(300f, 600f));
            if (sim.OnButton(me) && wait <= 0f) { hit = !hit; wait = hit ? 0.06f : 0.3f; }
        }

        void Fight(float dt)
        {
            float gap = (Foe.At - Me.At).magnitude;
            if (Me.Item >= 0)
            {
                if (gap > 3f) Walk(Foe.At, dt, false);
                Toss(dt);
                return;
            }
            if (Me.Holding)
            {
                // Has them: hold on, and work on the arm that carries.
                grab = true;
                var limb = sim.HasBanana(1 - me) ? Limb.RightArm : Mathf.Sin(sim.Time * 2f) > 0f ? Limb.LeftLeg : Limb.Head;
                Foe.Stick(limb, Me.At, out var a, out var b);
                float off = Look(Vector3.Lerp(a, b, 0.6f), dt, By(260f, 520f));
                pad.Move = new Vector2(0f, gap > 0.95f ? 1f : -0.4f);
                Hit(off < By(14f, 9f), By(0.62f, 0.4f));
                return;
            }
            if (gap > 2.6f)
            {
                // Something to throw on the way.
                int i = Nearest(2.2f);
                if (i >= 0 && gap < 9f && gap > 3.2f) { Reach(Heap.Things[i].At, dt, i); return; }
                grab = false;
                Walk(Foe.At, dt, true);
                return;
            }
            float miss = Look(Foe.At + Vector3.up * 1.2f, dt, By(300f, 600f));
            pad.Move = new Vector2(Mathf.Sin(sim.Time * 2.3f) * 0.5f, gap > 1.2f ? 1f : 0f);
            if (Me.NoHold <= 0f && Foe.Down <= 0f && Foe.Safe <= 0f && miss < 12f && wait <= 0f) { grab = !grab; if (!grab) wait = By(0.7f, 0.25f); }
            else { grab = false; Hit(miss < 14f, By(0.7f, 0.42f)); }
        }

        int Nearest(float within)
        {
            int best = -1;
            float least = within;
            var w = Heap.Near(Me.At, within);
            for (int i = w.Next(); i >= 0; i = w.Next())
            {
                var t = Heap.Things[i];
                if (t.Hand >= 0 || t.Gone || t.Kind == Kind.Banana || Junk.Of(t.Kind).Mass < 0.5f) continue;
                float far = Geo.FlatGap(t.At, Me.At) - Mathf.Min(1f, Junk.Of(t.Kind).Mass * 0.12f);
                if (far < least && Mathf.Abs(t.At.y - Me.At.y) < 1f) { least = far; best = i; }
            }
            return best;
        }

        /// <summary>Somebody has hold of it: away from them, and at the arm.</summary>
        void Loose(float dt)
        {
            grab = Me.Item >= 0;
            Foe.Stick(Limb.RightArm, Me.At, out var a, out var b);
            float off = Look(Vector3.Lerp(a, b, 0.45f), dt, By(260f, 560f));
            pad.Move = new Vector2(0.4f, -1f);
            if (since > By(0.7f, 0.25f)) Hit(off < By(20f, 14f), By(0.75f, 0.42f));
        }

        void Hit(bool now, float every)
        {
            if (hit) { hit = false; return; }
            if (!now || dodge > sim.Time) return;
            hit = true;
            dodge = sim.Time + every;
        }

        // ---------------------------------------------------------------- legs and eyes

        void Walk(Vector3 to, float dt, bool run)
        {
            if (routed <= 0f || Geo.FlatGap(goal, to) > 1.2f)
            {
                routed = 1.4f; goal = to;
                if (!trails.Find(Me.At, to, way)) way.Add(to);
            }
            while (way.Count > 1 && (Geo.FlatGap(way[0], Me.At) < 0.55f || trails.Clear(Me.At, way[1]))) way.RemoveAt(0);
            var next = way.Count > 0 ? way[0] : to;
            var go = Geo.Flat(next - Me.At);
            if (go.sqrMagnitude < 0.01f) return;
            go.Normalize();
            // Walks where it wants to go, and looks there too once there is nothing better to look at.
            if (Geo.FlatGap(to, Me.At) > 2.6f || Me.Item >= 0) Look(Me.Eye + go * 6f + Vector3.down * 0.8f, dt, By(260f, 460f));
            pad.Move = new Vector2(Vector3.Dot(go, Geo.Right(Me.Yaw)), Vector3.Dot(go, Geo.Ahead(Me.Yaw)));
            pad.Run = run && skill > 0.2f;
        }

        void Unstick(float dt)
        {
            if (unstick > 0f) { pad.Move = new Vector2(side >= 0f ? 1f : -1f, 0.3f); return; }
            if (pad.Move.sqrMagnitude < 0.2f || Foe.Holding || Me.Holding) { stuck = 0f; lastAt = Me.At; return; }
            stuck += dt;
            if (stuck < 0.8f) return;
            if (Geo.FlatGap(lastAt, Me.At) < 0.35f) { jump = true; unstick = 0.35f; side = Dice(-1f, 1f); routed = 0f; }
            stuck = 0f; lastAt = Me.At;
        }

        /// <summary>Turns towards something; says how many degrees are left.</summary>
        float Look(Vector3 at, float dt, float speed)
        {
            wobble = Vector3.Lerp(wobble, new Vector3(Dice(-1f, 1f), Dice(-1f, 1f), 0f) * By(2.6f, 0.7f), dt * 5f);
            var to = at - Me.Eye;
            float yaw = Geo.Wrap(Geo.YawOf(to) + wobble.x - Me.Yaw), pitch = Geo.PitchOf(to) + wobble.y - Me.Pitch;
            float left = Mathf.Sqrt(yaw * yaw + pitch * pitch);
            float turn = Mathf.Min(left, Mathf.Min(speed, left * By(9f, 15f)) * dt);
            if (left > 1e-3f) pad.Look = new Vector2(yaw, pitch) * (turn / left);
            return left;
        }

        /// <summary>The same, ahead of the other one and above them, for a throw that comes down where they'll be.</summary>
        float LookThrow(float dt)
        {
            var j = Junk.Of(Heap.Things[Me.Item].Kind);
            float speed = Rules.ThrowSpeed / (1f + j.Mass / Rules.ThrowWeight);
            var at = Foe.At + Vector3.up * (sim.HasBanana(1 - me) ? 1.15f : 1.0f);
            float far = (at - Me.Eye).magnitude, time = far / speed;
            at += Geo.Flat(Foe.Going) * (time * By(0.5f, 0.95f));
            // A throw already leaves a few degrees higher than it is aimed.
            at.y += 0.5f * Rules.Gravity * time * time - far * Mathf.Tan(Rules.ThrowUp * Mathf.Deg2Rad);
            return Look(at, dt, By(280f, 560f));
        }
    }
}
