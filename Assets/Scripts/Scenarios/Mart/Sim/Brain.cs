using System.Collections.Generic;
using UnityEngine;

namespace Mart.Sim
{
    /// <summary>
    /// The bot. It knows its way round the shop on a grid, always goes for whatever is nearest on its list, and then for a
    /// register. skill (0 to 1) sets how long it looks at the shelves for, how much it rides, and how much it minds the other one.
    /// </summary>
    public sealed class Brain
    {
        const float Cell = 0.4f, Room = 0.5f;
        const int Across = 52, Down = 59;
        static readonly bool[] free = Grid();

        readonly MartSim sim;
        readonly Shopper me, rival;
        readonly float skill;
        readonly System.Random random;
        readonly float[] far = new float[Across * Down];
        readonly bool[] done = new bool[Across * Down];
        readonly List<(float far, int cell)> heap = new List<(float, int)>();

        int line = -1, lane = -1;  // what it's after, or the register it's going to
        Vector2 goal;              // where it has to stand for that
        bool loose;
        float think, browse, stuck, spinning, back, backSteer, wobble, chase;
        Vector2 was, aim;

        public Brain(MartSim sim, int who, float skill, int seed)
        {
            this.sim = sim; this.skill = Mathf.Clamp01(skill);
            me = sim.Shoppers[who]; rival = sim.Shoppers[1 - who];
            random = new System.Random(seed);
            browse = By(3.4f, 0.35f);
            was = me.At;
        }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Any() => (float)random.NextDouble();

        // ---------------------------------------------------------------- the grid

        static Vector2 At(int cell) => new Vector2((cell % Across + 0.5f) * Cell - Shop.Wide, (cell / Across + 0.5f) * Cell);
        static int CellAt(Vector2 p) => Mathf.Clamp((int)((p.x + Shop.Wide) / Cell), 0, Across - 1) + Across * Mathf.Clamp((int)(p.y / Cell), 0, Down - 1);

        static bool Clear(Vector2 p, float room)
        {
            foreach (var b in Shop.Blocks) if ((b.Nearest(p) - p).sqrMagnitude < room * room) return false;
            return true;
        }

        static bool[] Grid()
        {
            var g = new bool[Across * Down];
            for (int i = 0; i < g.Length; i++) g[i] = Clear(At(i), Room);
            return g;
        }

        bool Free(int cell)
        {
            if (!free[cell]) return false;
            Vector2 p = At(cell);
            for (int t = 0; t < 2; t++) if (sim.Fell[t] < 0f && (p - Shop.Towers[t]).sqrMagnitude < 0.72f * 0.72f) return false;
            return true;
        }

        int NearestFree(Vector2 p)
        {
            int best = CellAt(p);
            if (Free(best)) return best;
            float d = 1e9f;
            int cx = best % Across, cz = best / Across;
            for (int z = Mathf.Max(0, cz - 4); z <= Mathf.Min(Down - 1, cz + 4); z++)
                for (int x = Mathf.Max(0, cx - 4); x <= Mathf.Min(Across - 1, cx + 4); x++)
                {
                    int c = z * Across + x;
                    float q = (At(c) - p).sqrMagnitude;
                    if (q < d && Free(c)) { d = q; best = c; }
                }
            return best;
        }

        void Push(float d, int c)
        {
            heap.Add((d, c));
            int i = heap.Count - 1;
            while (i > 0 && heap[(i - 1) / 2].far > heap[i].far) { (heap[i], heap[(i - 1) / 2]) = (heap[(i - 1) / 2], heap[i]); i = (i - 1) / 2; }
        }

        (float far, int cell) Pop()
        {
            var top = heap[0];
            heap[0] = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            for (int i = 0; ;)
            {
                int l = i * 2 + 1, m = i;
                if (l < heap.Count && heap[l].far < heap[m].far) m = l;
                if (l + 1 < heap.Count && heap[l + 1].far < heap[m].far) m = l + 1;
                if (m == i) return top;
                (heap[i], heap[m]) = (heap[m], heap[i]);
                i = m;
            }
        }

        /// <summary>How far every spot in the shop is from this one, on foot.</summary>
        void Flood(Vector2 from)
        {
            for (int i = 0; i < far.Length; i++) { far[i] = 1e9f; done[i] = false; }
            heap.Clear();
            int start = NearestFree(from);
            far[start] = 0f;
            Push(0f, start);
            while (heap.Count > 0)
            {
                var (d, c) = Pop();
                if (done[c]) continue;
                done[c] = true;
                int cx = c % Across, cz = c / Across;
                for (int k = 0; k < 9; k++)
                {
                    int x = cx + k % 3 - 1, z = cz + k / 3 - 1;
                    if (k == 4 || x < 0 || z < 0 || x >= Across || z >= Down) continue;
                    int n = z * Across + x;
                    if (done[n] || !Free(n)) continue;
                    bool slant = x != cx && z != cz;
                    if (slant && (!Free(cz * Across + x) || !Free(z * Across + cx))) continue;
                    float to = d + (slant ? Cell * 1.4142f : Cell);
                    if (to < far[n]) { far[n] = to; Push(to, n); }
                }
            }
        }

        bool Open(Vector2 a, Vector2 b)
        {
            int n = Mathf.CeilToInt((b - a).magnitude / 0.2f);
            for (int i = 1; i <= n; i++) if (!Free(CellAt(Vector2.Lerp(a, b, i / (float)n)))) return false;
            return true;
        }

        // ---------------------------------------------------------------- what next

        static Vector2 Before(Bay b, Vector2 from) => b.Nearest(from) + b.Out * 1f;

        void Choose()
        {
            line = lane = -1;
            loose = false;
            Flood(me.At);
            if (me.Count + (me.Hand >= 0 ? 1 : 0) == me.List.Length)
            {
                float best = 1e9f;
                for (int i = 0; i < Shop.Lanes.Length; i++)
                {
                    var at = new Vector2(Shop.Lanes[i], (Shop.PayFrom + Shop.PayTo) / 2f);
                    float d = far[NearestFree(at)] + (Mathf.Abs(rival.Cart.x - at.x) < 1.6f && rival.Cart.y < 6f ? By(0f, 5f) : 0f);
                    if (d < best) { best = d; lane = i; goal = at; }
                }
                return;
            }
            float near = 1e9f;
            for (int i = 0; i < me.List.Length; i++)
            {
                if (me.Has[i] || me.Hand == i) continue;
                var bay = sim.Shop.BayOf(me.List[i]);
                Vector2 at = Before(bay, me.At);
                float d = far[NearestFree(at)] + Any() * By(9f, 0f); // it doesn't always see what's closest
                if (d < near) { near = d; line = i; goal = at; loose = false; }
            }
            for (int i = 0; i < sim.Floor.Length; i++)
            {
                var it = sim.Floor[i];
                if (it.Product < 0) continue;
                int l = MartSim.Needs(me, it.Product);
                if (l < 0) continue;
                var at = new Vector2(it.At.x, it.At.z);
                float d = far[NearestFree(at)];
                if (d < near) { near = d; line = l; goal = at; loose = true; }
            }
        }

        /// <summary>The furthest spot on the way to the goal that can be walked to in a straight line.</summary>
        Vector2 Ahead()
        {
            Flood(goal);
            int c = NearestFree(me.At);
            Vector2 to = At(c);
            for (int step = 0; step < 40; step++)
            {
                int cx = c % Across, cz = c / Across, best = c;
                for (int k = 0; k < 9; k++)
                {
                    int x = cx + k % 3 - 1, z = cz + k / 3 - 1;
                    if (x < 0 || z < 0 || x >= Across || z >= Down) continue;
                    int n = z * Across + x;
                    if (far[n] < far[best] - 1e-4f) best = n;
                }
                if (best == c) return Open(me.At, goal) ? goal : to;
                c = best;
                if (step > 0 && !Open(me.At, At(c))) break;
                to = At(c);
            }
            return to;
        }

        public Pad Think(float dt)
        {
            var pad = new Pad();
            think -= dt;
            chase = Mathf.Max(0f, chase - dt);
            if (me.Silly > 0f) { stuck = 0f; return pad; }
            bool wasAfter = line >= 0, got = line >= 0 && (me.Has[line] || me.Hand == line);
            if (got) { line = -1; think = 0f; browse = By(3.4f, 0.35f) * (0.6f + 0.8f * Any()); }
            if (think <= 0f)
            {
                think = 0.25f;
                if (line < 0 && lane < 0 || loose || lane >= 0 && !me.Full && me.Hand < 0) Choose();
                aim = Ahead();
                wobble = (Any() - 0.5f) * By(26f, 4f);
            }
            if (line < 0 && lane < 0) return pad;

            // Hung up on a corner, or on the other one: back off and turn.
            if (back > 0f)
            {
                back -= dt;
                pad.Brake = 1f; pad.Steer = backSteer;
                return pad;
            }

            Vector2 to = aim - me.At;
            bool there = false;
            if (line >= 0 && !loose)
            {
                var bay = sim.Shop.BayOf(me.List[line]);
                there = (bay.Nearest(me.Body) - me.Body).magnitude < Rules.Reach - 0.05f && Vector2.Dot(me.Body - bay.At, bay.Out) > 0f;
            }
            else if (loose) there = (goal - me.Body).magnitude < Rules.ReachFloor - 0.1f || (goal - me.Cart).magnitude < Rules.ReachFloor - 0.1f;
            else there = Shop.LaneAt(me.Cart) >= 0 && Mathf.Abs(me.Cart.y - goal.y) < 0.7f;

            // The other one is at a register, or simply in the way: the good ones don't let that pass.
            Vector2 other = rival.Cart - me.At;
            bool paying = rival.Lane >= 0 && rival.Full;
            if (rival.Safe <= 0f && rival.Count > 0 && other.magnitude < (paying ? By(3f, 14f) : By(1.5f, 5f)) && Open(me.At, rival.Cart) && (paying || chase <= 0f && Vector2.Dot(other.normalized, me.Forward) > 0.94f && me.Breath > 0.5f))
            {
                if (paying || skill > 0.3f) { to = other; there = false; pad.Ride = true; if (!paying && other.magnitude < 1.4f) chase = By(12f, 5f); }
            }

            if (there)
            {
                // Something on a shelf has to be found first; a register just takes its time.
                if (line >= 0) { browse -= dt; pad.Grab = browse <= 0f && me.Near >= 0; }
                stuck = 0f; was = me.At;
                if (me.Speed > 0.3f) pad.Brake = 1f;
                if (line >= 0 && browse > 0f && loose) browse = 0f;
                return pad;
            }

            float off = Mathf.DeltaAngle(me.Yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg + (to.magnitude > 1.5f ? wobble : 0f));
            pad.Steer = Mathf.Clamp(off / 22f, -1f, 1f);
            float open = Mathf.Abs(off);
            pad.Gas = open < 70f ? By(0.82f, 1f) : 0f;
            if (open < 40f && to.magnitude < 0.5f) pad.Gas = 0.5f;
            bool straight = open < 14f && to.magnitude > By(6.5f, 3.4f) && me.Breath > (me.Riding ? 0f : By(0.85f, 0.45f));
            pad.Ride |= straight && skill > 0.1f;

            // Hung up?
            stuck = (me.At - was).magnitude > 0.35f || open >= 70f && stuck < 0.5f ? 0f : stuck + dt;
            if (stuck == 0f) was = me.At;
            if (stuck > 0.8f) { stuck = 0f; was = me.At; back = 0.35f + 0.35f * Any(); backSteer = Any() < 0.5f ? -1f : 1f; think = 0f; }
            spinning = open >= 70f ? spinning + dt : 0f;
            if (spinning > 1.6f) { spinning = 0f; back = 0.4f; backSteer = 0f; }
            return pad;
        }
    }
}
