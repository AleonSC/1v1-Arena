using System.Collections.Generic;
using UnityEngine;

namespace Laser.Sim
{
    /// <summary>The bot. It walks a grid of squares a metre wide, and only knows what it has seen or heard.</summary>
    public sealed class Brain
    {
        enum Mode { None, Hide, Home, Fight, Siege, Hunt, Roam }

        const int W = 30, H = 46;
        /// <summary>How high the floor of each square is, or -1 where nobody can stand.</summary>
        public static readonly float[] Floor = Squares();

        readonly System.Random dice;
        // How good it is: how fast it turns, how long until it shoots, how far off it aims, how far round it sees, from one shot to the next, how fast it goes
        readonly float turn, react, wobble, sight, pause, run;
        readonly List<Vector2> path = new List<Vector2>();
        readonly float[] cost = new float[W * H];
        readonly int[] from = new int[W * H];
        readonly bool[] done = new bool[W * H];
        readonly List<int> open = new List<int>();

        Mode mode;
        Vector2 goal, at;
        bool planned, knows, set;
        float t, saw = -9f, heard = -9f, seeing, side = 1f, flip, again, next, offX, offY, stuck, duck, hop, hold, yaw, pitch;

        /// <param name="skill">0 is easy, 1 is hard.</param>
        public Brain(float skill, int seed)
        {
            dice = new System.Random(seed);
            float Of(float easy, float normal, float hard) => skill < 0.5f ? Mathf.Lerp(easy, normal, skill * 2f) : Mathf.Lerp(normal, hard, skill * 2f - 1f);
            turn = Of(195f, 370f, 570f); react = Of(0.95f, 0.42f, 0.22f); wobble = Of(7.4f, 3.3f, 1.6f); sight = Of(54f, 69f, 86f); pause = Of(1.05f, 0.5f, 0.34f); run = Of(0.75f, 0.95f, 1f);
        }

        float Any() => (float)dice.NextDouble();
        float Any(float a, float b) => a + (b - a) * Any();

        static float[] Squares()
        {
            var all = new float[W * H];
            for (int n = 0; n < all.Length; n++)
            {
                var p = Middle(n);
                float y = 0f;
                bool free = true;
                foreach (var o in Field.Solids)
                {
                    bool inside = o.Inside(p);
                    if (o.Ramp || o.Walk && o.High == Field.Deck) { if (inside) y = Mathf.Max(y, o.Top(p)); continue; }
                    if (o.Low > 0f && o.Low != Field.Deck) continue; // over their heads, or on top of something that is in the way already
                    if (inside || (o.Nearest(p) - p).magnitude < 0.42f) free = false;
                }
                all[n] = free ? y : -1f;
            }
            return all;
        }

        static Vector2 Middle(int n) => new Vector2(n % W + 0.5f - Rules.HalfWide, n / W + 0.5f - Rules.HalfLong);

        static int Square(Vector2 p)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(p.x + Rules.HalfWide), 0, W - 1), z = Mathf.Clamp(Mathf.FloorToInt(p.y + Rules.HalfLong), 0, H - 1);
            if (Floor[z * W + x] >= 0f) return z * W + x;
            int best = z * W + x, least = 99;
            for (int a = -3; a <= 3; a++) for (int b = -3; b <= 3; b++)
            {
                int u = x + a, v = z + b;
                if (u < 0 || v < 0 || u >= W || v >= H || Floor[v * W + u] < 0f || a * a + b * b >= least) continue;
                least = a * a + b * b; best = v * W + u;
            }
            return best;
        }

        /// <summary>The way there, a square at a time. Nothing if there is none.</summary>
        public bool Route(Vector2 a, Vector2 b)
        {
            path.Clear(); open.Clear();
            int start = Square(a), end = Square(b);
            for (int i = 0; i < cost.Length; i++) { cost[i] = 1e9f; from[i] = -1; done[i] = false; }
            cost[start] = 0f; open.Add(start);
            float Left(int n) => (Middle(n) - Middle(end)).magnitude;
            while (open.Count > 0)
            {
                int m = 0;
                for (int i = 1; i < open.Count; i++) if (cost[open[i]] + Left(open[i]) < cost[open[m]] + Left(open[m])) m = i;
                int n = open[m];
                open[m] = open[open.Count - 1]; open.RemoveAt(open.Count - 1);
                if (n == end) break;
                if (done[n]) continue;
                done[n] = true;
                int x = n % W, z = n / W;
                bool Steps(int u, int v) => u >= 0 && v >= 0 && u < W && v < H && Floor[v * W + u] >= 0f && Mathf.Abs(Floor[v * W + u] - Floor[n]) <= 0.55f;
                for (int u = -1; u <= 1; u++) for (int v = -1; v <= 1; v++)
                {
                    if (u == 0 && v == 0 || !Steps(x + u, z + v) || u != 0 && v != 0 && !(Steps(x + u, z) && Steps(x, z + v))) continue;
                    int q = (z + v) * W + x + u;
                    float c = cost[n] + (u != 0 && v != 0 ? 1.414f : 1f);
                    if (c >= cost[q]) continue;
                    cost[q] = c; from[q] = n; open.Add(q);
                }
            }
            if (cost[end] >= 1e9f) return false;
            for (int n = end; n != start; n = from[n]) path.Add(Middle(n));
            path.Reverse();
            return true;
        }

        static float Round(float degrees) => Mathf.Repeat(degrees + 180f, 360f) - 180f;
        static Vector2 Toward(Vector3 eye, Vector3 spot) { var d = spot - eye; return new Vector2(Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude)) * Mathf.Rad2Deg; }

        public Stick Think(Match g, int who)
        {
            const float dt = Rules.Frame;
            Player p = g.P[who], q = g.P[1 - who];
            if (!set) { set = true; yaw = p.Yaw; pitch = p.Pitch; }
            t += dt;
            var s = new Stick { Yaw = yaw, Pitch = pitch };
            if (g.Over) return s;

            Vector2 to = q.Flat - p.Flat, home = Field.Tower(who), away = Field.Tower(1 - who);
            float far = Mathf.Max(0.01f, to.magnitude), off = Mathf.Abs(Round(Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg - yaw));
            Vector3 eye = p.Eye;
            bool see = (off < sight || far < 3f) && Field.Open(eye, q.Chest);
            if (see) { seeing += dt; saw = t; at = q.Flat; knows = true; }
            else
            {
                seeing = Mathf.Max(0f, seeing - dt * 2f);
                if (q.Loud > 0.2f && far < 26f && t - heard > 0.6f) { heard = t; if (Any() < 0.75f) { saw = t - 0.8f; at = q.Flat + new Vector2(Any(-1.5f, 1.5f), Any(-1.5f, 1.5f)); knows = true; } }
            }

            // What to do
            var now = p.Out > 0f ? Mode.Hide
                : p.Power < 2 || mode == Mode.Home && p.Power < Rules.Shots ? see && p.Power > 0 ? Mode.Fight : Mode.Home
                : see && q.Out <= 0f ? Mode.Fight
                : q.Out > 0.6f && g.Down[1 - who] <= 0f || mode == Mode.Siege && g.Down[1 - who] <= 0f && p.Power > 2 ? Mode.Siege
                : t - saw < 3.5f && knows ? Mode.Hunt : Mode.Roam;
            if (now != mode) { mode = now; planned = false; }
            if (t > again || !planned)
            {
                again = t + (mode == Mode.Hunt ? 0.7f : mode == Mode.Fight ? 0.6f : 9f);
                planned = true;
                goal = Goal(g, p, q, home, away, to / far, far);
                Route(p.Flat, goal);
            }
            if (mode == Mode.Fight && t > flip)
            {
                flip = t + Any(0.45f, 1.35f);
                if (Any() < 0.7f) side = -side;
                duck = Any() < 0.22f ? t + 0.7f : 0f;
                if (Any() < 0.12f) hop = t + 0.1f;
                planned = false;
            }
            while (path.Count > 0 && (path[0] - p.Flat).magnitude < 0.55f) path.RemoveAt(0);
            bool goes = path.Count > 0;
            if (!goes && (mode == Mode.Roam || mode == Mode.Hide || mode == Mode.Hunt)) { planned = false; if (mode == Mode.Hunt) saw = -9f; }

            // Where to look: at them, else at their tower, else where it is going
            if (t > next) { next = t + 0.28f; offX = (Any() + Any() - 1f) * wobble * 1.6f; offY = (Any() + Any() - 1f) * wobble * 0.8f; }
            Vector2 look;
            bool ready = false;
            var up = new Vector3(away.x, 2.2f, away.y);
            if (see)
            {
                look = Toward(eye, q.At - q.Speed * 0.05f + Vector3.up * (q.Tall * 0.66f)) + new Vector2(offX, offY);
                ready = q.Out <= 0f && q.Safe <= 0f && seeing > react;
            }
            else if (mode == Mode.Siege && (p.Flat - away).magnitude < Rules.Reach - 0.5f && Field.Trace(eye, (up - eye).normalized, out int met) > 0f && met >= 0 && Field.Solids[met].Tower == 1 - who)
            {
                look = Toward(eye, up);
                ready = true; goes = false;
            }
            else if (goes) { var n = path[Mathf.Min(3, path.Count - 1)] - p.Flat; look = new Vector2(Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg + Mathf.Sin(t * 1.7f) * 20f, 0f); }
            else look = new Vector2(yaw + Mathf.Sin(t * 0.9f) * dt * 170f, 0f);
            float most = turn * dt * (see ? 1f : 0.7f), left = Round(look.x - yaw);
            yaw = Round(yaw + Mathf.Clamp(left, -most, most));
            pitch += Mathf.Clamp(look.y - pitch, -most, most);
            if (ready && p.Cool <= 0f && p.Power >= 1 && t > hold && Mathf.Abs(Round(look.x - yaw)) < 1.7f && !p.Held.Fire) { s.Fire = true; hold = t + pause * Any(0.7f, 1.3f); }

            if (goes)
            {
                var way = (path[0] - p.Flat).normalized;
                float sin = Mathf.Sin(yaw * Mathf.Deg2Rad), cos = Mathf.Cos(yaw * Mathf.Deg2Rad);
                s.Move = new Vector2(way.x * cos - way.y * sin, way.x * sin + way.y * cos) * run;
                stuck = new Vector2(p.Speed.x, p.Speed.z).magnitude < 0.7f ? stuck + dt : 0f;
                if (stuck > 0.5f) { stuck = 0f; planned = false; side = -side; hop = t + 0.1f; }
            }
            s.Duck = t < duck; s.Jump = t < hop; s.Yaw = yaw; s.Pitch = pitch;
            return Stick.Unpack(s.Pack());
        }

        Vector2 Goal(Match g, Player p, Player q, Vector2 home, Vector2 away, Vector2 to, float far)
        {
            switch (mode)
            {
                case Mode.Hide:
                    var best = p.Flat;
                    float most = float.MinValue;
                    for (int n = 0; n < 14; n++)
                    {
                        var spot = new Vector2(Any(-1f, 1f) * (Rules.HalfWide - 2f), Any(-1f, 1f) * (Rules.HalfLong - 2f));
                        float v = (Field.Open(q.At + Vector3.up * 1.5f, new Vector3(spot.x, 1.2f, spot.y)) ? 0f : 12f) - Mathf.Abs((spot - p.Flat).magnitude - 9f) + (spot - q.Flat).magnitude * 0.4f;
                        if (v > most) { most = v; best = spot; }
                    }
                    return best;
                case Mode.Home: return new Vector2(home.x + Any(-2.5f, 2.5f), home.y - Mathf.Sign(home.y) * 2f);
                case Mode.Siege: return new Vector2(away.x + Any(-6f, 6f), away.y - Mathf.Sign(away.y) * Any(7f, 11f));
                case Mode.Hunt: return at;
                case Mode.Fight:
                    float near = far < 6f ? -1f : far > 13f ? 1f : 0f;
                    return p.Flat + to * (4f * near) + new Vector2(to.y, -to.x) * (3f * side);
                default: return Any() < 0.45f && g.Down[1 - p.Who] <= 0f ? new Vector2(away.x + Any(-5f, 5f), away.y - Mathf.Sign(away.y) * 8f) : new Vector2(Any(-11f, 11f), Any(-12f, 12f));
            }
        }
    }
}
