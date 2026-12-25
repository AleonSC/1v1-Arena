using System.Collections.Generic;
using UnityEngine;

namespace Fall.Sim
{
    /// <summary>
    /// Plays Blockfall. It holds the same buttons as a player and knows no more than the marks on the floor tell: which columns
    /// something will land on, and how soon.
    /// </summary>
    public sealed class Brain
    {
        const int Wide = Pit.Wide, Nodes = Pit.Size;

        readonly FallSim sim;
        readonly int who;
        readonly float skill;
        readonly System.Random dice;
        readonly float[] danger = new float[Wide * Wide], cost = new float[Nodes];
        readonly int[] from = new int[Nodes];
        readonly bool[] done = new bool[Nodes];
        readonly List<int> open = new List<int>();
        readonly List<int> path = new List<int>();
        readonly HashSet<int> missed = new HashSet<int>(), judged = new HashSet<int>();
        float think, aimed, shoveIn, wander, aimAfter, stuck;
        bool jumped, shoving;
        Vector3 wanderTo, was;

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Chance => (float)dice.NextDouble();

        public Brain(FallSim sim, int who, float skill, int seed)
        {
            this.sim = sim; this.who = who; this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
        }

        static int Node(int x, int y, int z) => Pit.At(x, y, z);

        public Pad Think(float dt)
        {
            Runner me = sim.Runners[who], foe = sim.Runners[1 - who];
            var pad = new Pad();
            if (me.Dead) return pad;
            aimAfter -= dt; shoveIn -= dt; wander -= dt;
            if ((think -= dt) <= 0f) { think = By(0.26f, 0.07f); Judge(); Plan(me, foe); }

            // Where to next: the first step of the path we aren't at yet.
            var here = me.At;
            while (path.Count > 1 && At(path[0], here) && Mathf.Abs(Height(path[0]) - here.y) < 0.6f) path.RemoveAt(0);
            var goal = path.Count > 0 ? Spot(path[0]) : here;
            if (path.Count == 1 && !Blockaded(goal, here)) goal += Rest(path[0]);
            var to = Geo.Flat(goal - here);
            float far = to.magnitude, up = goal.y - here.y;
            var way = far > 0.05f ? to / far : Vector3.zero;
            float hurry = Danger(here);
            Vector3 wish = far > 0.22f ? way * Mathf.Clamp01(far * 1.6f) : Vector3.zero;

            // Up a block: jump at it, and kick off it once more if it is two high.
            bool jump = false;
            if (up > 0.35f)
            {
                wish = way;
                if (me.Grounded) jump = far < 2.4f && !jumped;
                else if (me.Climb <= 0f && up > Rules.Reach && me.Going.y < 3f && far < 1.9f) jump = !jumped;
                pad.JumpHeld = true;
            }
            else if (me.Grounded && far > 1.5f && hurry > 3f && Chance < By(0.1f, 0.6f) * dt) jump = true; // now and then, for the fun of it
            jumped = jump;
            pad.Jump = jump;
            pad.JumpHeld |= !me.Grounded && me.Going.y > 0f;

            if (hurry < By(0.35f, 0.55f) && me.DashWait <= 0f && far > 0.5f && up < 0.4f && Chance < By(2f, 30f) * dt) pad.Dash = true;

            // Stuck against something for a while: jump, and think again.
            stuck = wish != Vector3.zero && Geo.Flat(here - was).magnitude < 0.4f * dt ? stuck + dt : 0f;
            was = here;
            if (stuck > 0.45f) { stuck = 0f; pad.Jump = true; think = 0f; }

            // Eyes: on the way ahead, unless there's something better to look at.
            float yaw = way == Vector3.zero ? me.Yaw : Geo.YawOf(way), pitch = -8f, turn = By(200f, 560f);
            var foeTo = foe.At - here;
            float foeFar = foeTo.magnitude;

            if (me.Sealed)
            {
                // Walled in. Kick a way out through whatever side isn't the pit's own wall.
                int x = Pit.Column(here.x), z = Pit.Column(here.z);
                int y = Mathf.FloorToInt((here.y + 0.4f) / Rules.Cell);
                for (int i = 0; i < 4; i++)
                {
                    int a = x + (int)Runner.Ways[i].x, c = z + (int)Runner.Ways[i].z;
                    if (!Pit.Inside(a, c) || !sim.Pit.Solid(a, y, c)) continue;
                    yaw = Geo.YawOf(Runner.Ways[i]); pitch = -12f;
                    wish = Runner.Ways[i];
                    break;
                }
                if (Mathf.Abs(Geo.Wrap(yaw - me.Yaw)) < 20f && shoveIn <= 0f) { shoving = !shoving; pad.Shove = shoving; if (!shoving) shoveIn = By(0.5f, 0.05f); }
            }
            else if (!foe.Dead && foeFar < Rules.ShoveReach + 0.6f && Mathf.Abs(foeTo.y) < 1.4f && hurry > 1f && Hostile(foe))
            {
                yaw = Geo.YawOf(foeTo);
                if (foeFar < Rules.ShoveReach - 0.1f && Mathf.Abs(Geo.Wrap(yaw - me.Yaw)) < 35f && me.ShoveWait <= 0f && shoveIn <= 0f) { pad.Shove = true; shoveIn = By(1.6f, 0.2f) * (0.6f + Chance); }
                else if (hurry > 2.5f) wish = Geo.Flat(foeTo).normalized;
            }
            else if (me.Holds >= 0 && !foe.Dead && hurry > 0.9f && aimAfter <= 0f && foeFar > 5.5f)
            {
                var mark = foe.At + Geo.Flat(foe.Going) * By(0f, 0.75f);
                mark.x = Mathf.Clamp(mark.x, -7.5f, 7.5f); mark.z = Mathf.Clamp(mark.z, -7.5f, 7.5f);
                var line = mark - me.Eye;
                yaw = Geo.YawOf(line);
                pitch = Mathf.Atan2(line.y, Geo.Flat(line).magnitude) / Geo.Rad;
                bool on = Mathf.Abs(Geo.Wrap(yaw - me.Yaw)) < 7f && Mathf.Abs(pitch - me.Pitch) < 7f;
                aimed += dt;
                pad.Aim = aimed < By(1.1f, 0.45f) || !on && aimed < 3f;
                if (!pad.Aim) { aimed = 0f; aimAfter = 1f; }
            }
            else if (me.Aiming) pad.Aim = hurry < 0.9f && aimed < 3f; // hold on to it while running for it
            else aimed = 0f;

            pad.Look = new Vector2(Mathf.Clamp(Geo.Wrap(yaw - me.Yaw), -turn * dt, turn * dt), Mathf.Clamp(pitch - me.Pitch, -turn * 0.6f * dt, turn * 0.6f * dt));
            pad.Move = new Vector2(Vector3.Dot(wish, Geo.Right(me.Yaw)), Vector3.Dot(wish, Geo.Ahead(me.Yaw)));
            return pad;
        }

        /// <summary>Is it worth shoving them? Best of all under something that is about to land.</summary>
        bool Hostile(Runner foe) => skill > 0.55f ? true : Danger(foe.At) < 2.5f || foe.Holds >= 0 || (sim.Time % 7f) < By(1.5f, 6f);

        // ---------------------------------------------------------------- what it sees

        /// <summary>For every column, how long until something lands on it.</summary>
        void Judge()
        {
            for (int i = 0; i < danger.Length; i++) danger[i] = 99f;
            float beat = Rules.Beat(sim.Level), notice = By(1.5f, 9f);
            foreach (var m in sim.Bodies)
            {
                if (!m.Loose && !judged.Contains(m.Id)) { judged.Add(m.Id); if (sim.Level > 1 && Chance < By(0.13f, 0f)) missed.Add(m.Id); } // everyone overlooks something
                if (missed.Contains(m.Id)) continue;
                for (int i = 0; i < m.Count; i++)
                {
                    int x = m.X + m.Xs[i], z = m.Z + m.Zs[i], c = z * Wide + x;
                    if (m.Y + m.Ys[i] < sim.Pit.Top[c] - 0.5f) continue; // already has something over it
                    if (m.Land + m.Ys[i] - sim.Pit.Top[c] >= 0.9f && !m.Loose) continue; // it stays up there on something else
                    float left = FallSim.Until(m, i, sim.Pit.Top[c], 0.85f, beat, sim.Beat);
                    // It may still change its mind.
                    if (!m.Set && !m.Loose) left += 0.6f;
                    if (left < notice && left < danger[c]) danger[c] = left;
                }
            }
            foreach (var r in sim.Rows)
                for (int i = 0; i < Wide; i++)
                {
                    int c = r.Along == 0 ? r.At * Wide + i : i * Wide + r.At;
                    if (sim.Pit.Top[c] > r.Y + 1) danger[c] = Mathf.Min(danger[c], r.Left + 2f);
                }
        }

        float Danger(Vector3 p) 
        {
            float least = 99f;
            for (int i = 0; i < 4; i++)
                least = Mathf.Min(least, danger[Pit.Column(p.z + (i < 2 ? -0.3f : 0.3f)) * Wide + Pit.Column(p.x + (i % 2 == 0 ? -0.3f : 0.3f))]);
            return least;
        }

        // ---------------------------------------------------------------- finding the way

        static int XOf(int n) => n % Wide;
        static int ZOf(int n) => n / Wide % Wide;
        static int YOf(int n) => n / (Wide * Wide);
        static float Height(int n) => YOf(n) * Rules.Cell;
        static Vector3 Spot(int n) => new Vector3(Pit.Middle(XOf(n)), Height(n), Pit.Middle(ZOf(n)));
        static bool At(int n, Vector3 p) => Mathf.Abs(p.x - Pit.Middle(XOf(n))) < 0.65f && Mathf.Abs(p.z - Pit.Middle(ZOf(n))) < 0.65f;
        static bool Blockaded(Vector3 goal, Vector3 here) => Mathf.Abs(goal.y - here.y) > 0.6f;
        /// <summary>Not everybody stands exactly in the middle.</summary>
        Vector3 Rest(int n) => new Vector3(((n * 7919 >> 3) % 7 - 3) * 0.12f, 0f, ((n * 104729 >> 4) % 7 - 3) * 0.12f);

        bool Roofed(int n) => sim.Pit.Top[ZOf(n) * Wide + XOf(n)] > YOf(n);
        float DangerAt(int n) => Roofed(n) ? 99f : danger[ZOf(n) * Wide + XOf(n)];

        void Plan(Runner me, Runner foe)
        {
            var pit = sim.Pit;
            int x = Pit.Column(me.At.x), z = Pit.Column(me.At.z), y = Mathf.Clamp(Mathf.FloorToInt((me.At.y + 0.4f) / Rules.Cell), 0, Pit.High - 3);
            while (y > 0 && !pit.Solid(x, y - 1, z)) y--;
            for (int i = 0; i < Nodes; i++) { cost[i] = 1e9f; from[i] = -1; done[i] = false; }
            open.Clear();
            int start = Node(x, y, z);
            cost[start] = 0f;
            open.Add(start);
            float safe = By(0.10f, 0.22f);
            int best = start;
            float bestWorth = float.MinValue;
            if (wander <= 0f) { wander = By(3.5f, 1.8f); wanderTo = new Vector3(Mathf.Lerp(-6f, 6f, Chance), 0f, Mathf.Lerp(-6f, 6f, Chance)); }

            while (open.Count > 0)
            {
                int n = 0;
                for (int i = 1; i < open.Count; i++) if (cost[open[i]] < cost[open[n]]) n = i;
                int here = open[n];
                open.RemoveAt(n);
                if (done[here]) continue;
                done[here] = true;
                float t = cost[here];
                int hx = XOf(here), hy = YOf(here), hz = ZOf(here);

                float worth = Worth(here, t, me, foe);
                if (worth > bestWorth) { bestWorth = worth; best = here; }
                if (t > 3.2f) continue;

                for (int i = 0; i < 4; i++)
                {
                    int a = hx + (int)Runner.Ways[i].x, c = hz + (int)Runner.Ways[i].z;
                    if (!Pit.Inside(a, c)) continue;
                    int up = 0;
                    while (up <= 2 && pit.Solid(a, hy + up, c)) { up++; if (up <= 2 && pit.Solid(hx, hy + up, hz)) up = 9; }
                    if (up > 2 || up == 2 && skill < 0.3f) continue;
                    int to = hy + up;
                    while (up == 0 && to > 0 && !pit.Solid(a, to - 1, c)) to--;
                    float more = 0.26f + (up == 1 ? 0.38f : up == 2 ? 0.95f : (hy - to) * 0.14f);
                    int next = Node(a, to, c);
                    float when = t + more, there = DangerAt(next);
                    if (there < when + safe && there > when - 0.45f) continue; // that would be just the wrong moment
                    if (up > 0 && DangerAt(here) < t + 0.35f * up + Rules.Beat(sim.Level) * 0.7f) continue; // no headroom to jump
                    if (Roofed(next)) more += 1.2f;
                    if (t + more >= cost[next]) continue;
                    cost[next] = t + more; from[next] = here;
                    open.Add(next);
                }
            }

            path.Clear();
            for (int n = best; n >= 0; n = from[n]) path.Insert(0, n);
            if (path.Count > 1 && At(path[0], me.At)) path.RemoveAt(0);
        }

        /// <summary>How good a place is, `t` seconds away.</summary>
        float Worth(int n, float t, Runner me, Runner foe)
        {
            var p = Spot(n);
            float left = DangerAt(n) - t, v = -t * 1.1f;
            v -= left < 0.6f ? 60f : left < 1.5f ? 16f : left < 3f ? 5f : left < 6f ? 1.5f : 0f;
            if (Roofed(n)) v -= 9f + me.Roof * 8f;
            // Ways out: a hole in the ground is a bad place to be.
            int x = XOf(n), y = YOf(n), z = ZOf(n);
            for (int i = 0; i < 4; i++)
            {
                int a = x + (int)Runner.Ways[i].x, c = z + (int)Runner.Ways[i].z;
                int over = Pit.Inside(a, c) ? sim.Pit.Top[c * Wide + a] - y : 9;
                v -= over >= 3 ? 1.7f : over == 2 ? 1f : over == 1 ? 0.25f : 0f;
                if (Pit.Inside(a, c) && danger[c * Wide + a] < 1.2f) v -= 0.5f;
            }
            if (sim.HasGold && me.Holds < 0) v += By(3f, 7f) * Mathf.Clamp01(1f - (Geo.Flat(p - sim.Gold).magnitude + Mathf.Abs(p.y - sim.Gold.y) * 0.5f) / 9f) + (Geo.Flat(p - sim.Gold).magnitude < 1f ? By(1f, 4f) : 0f);
            if (!foe.Dead)
            {
                float far = Geo.Flat(p - foe.At).magnitude;
                // It goes for them when something is about to come down on them.
                if (danger[Pit.Column(foe.At.z) * Wide + Pit.Column(foe.At.x)] < 3f) v += By(0f, 1.6f) * Mathf.Clamp01(1f - far / 6f);
                else v += By(0f, 0.7f) * Mathf.Clamp01(1f - far / 8f);
            }
            v += 1.1f * Mathf.Clamp01(1f - Geo.Flat(p - wanderTo).magnitude / 8f);
            return v;
        }
    }
}
