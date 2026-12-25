using System.Collections.Generic;
using UnityEngine;

namespace Cats.Sim
{
    /// <summary>How far every spot of the garden is from one place, on foot. Follow it downhill to get there.</summary>
    public sealed class Field
    {
        public const float Cell = 0.25f, Far = 9999f;
        public const int W = 114, H = 90; // a bit past the fence

        /// <summary>Who walks: how wide they are, how tall, and how much of a step they can take.</summary>
        public sealed class Walker
        {
            public readonly bool[] Free = new bool[W * H];
            public readonly float[] High = new float[W * H];
            public readonly float Step;

            public Walker(float radius, float tall, float step, bool wades)
            {
                Step = step;
                for (int c = 0; c < W * H; c++)
                {
                    var p = Point(c);
                    if (Mathf.Abs(p.x) > Garden.X - radius || p.y < -Garden.Z + radius || p.y > Garden.Z - 0.1f - radius) continue;
                    float g = 0f; // low things are walked over, one step after the other: the deck and its step, the beds
                    foreach (var b in Garden.Blocks) if (b.Top <= Garden.DeckHigh + 0.01f && b.Low <= 0f && b.Top > g && b.Under(p, 0f)) g = b.Top;
                    if (!wades && Garden.Pool(p) < 1.12f + radius * 0.4f) continue;
                    var q = p;
                    High[c] = g;
                    Free[c] = !Garden.Settle(ref q, radius, g + 0.02f, g + tall) || (q - p).sqrMagnitude < 1e-6f;
                }
                // On something high, or right at its edge, a wide walker still touches the next step: that's all right if it's low enough.
                for (int c = 0; c < W * H; c++)
                {
                    if (Free[c]) continue;
                    var p = Point(c);
                    if (Mathf.Abs(p.x) > Garden.X - radius || p.y < -Garden.Z + radius || p.y > Garden.Z - 0.1f - radius || !wades && Garden.Pool(p) < 1.12f + radius * 0.4f) continue;
                    var q = p;
                    Free[c] = !Garden.Settle(ref q, radius, High[c] + step + 0.02f, High[c] + tall);
                }
            }
        }

        static Walker small, cat, big;
        public static Walker Small => small ?? (small = new Walker(0.06f, 0.10f, 0.16f, false));
        public static Walker Cat => cat ?? (cat = new Walker(Rules.Radius + 0.03f, Rules.Tall, 0.31f, false));
        public static Walker Big => big ?? (big = new Walker(Rules.OwnerRadius, 1.7f, 0.17f, false));

        public readonly float[] Map = new float[W * H];
        readonly Walker walker;
        readonly List<int>[] rings = new List<int>[8];

        public Field(Walker walker) { this.walker = walker; for (int i = 0; i < rings.Length; i++) rings[i] = new List<int>(256); }
        public Field(Walker walker, Vector2 to) : this(walker) { Measure(to); }

        public static Vector2 Point(int c) => new Vector2((c % W - W / 2 + 0.5f) * Cell, (c / W - H / 2 + 0.5f) * Cell);
        public static int At(Vector2 p) => Mathf.Clamp(Mathf.FloorToInt(p.x / Cell) + W / 2, 1, W - 2) + W * Mathf.Clamp(Mathf.FloorToInt(p.y / Cell) + H / 2, 1, H - 2);

        /// <summary>The nearest spot to p this walker can be.</summary>
        int Near(Vector2 p)
        {
            int c = At(p), best = c;
            if (walker.Free[c]) return c;
            float least = Far;
            for (int r = 1; r < 9 && least > r * Cell * 0.99f; r++)
                for (int y = -r; y <= r; y++)
                    for (int x = -r; x <= r; x++)
                    {
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != r) continue;
                        int cx = c % W + x, cy = c / W + y;
                        if (cx < 1 || cy < 1 || cx > W - 2 || cy > H - 2 || !walker.Free[cx + cy * W]) continue;
                        float d = (Point(cx + cy * W) - p).magnitude;
                        if (d < least) { least = d; best = cx + cy * W; }
                    }
            return best;
        }

        static readonly int[] steps = { 1, -1, W, -W, W + 1, W - 1, -W + 1, -W - 1 };

        /// <summary>Works it out anew for another place.</summary>
        public void Measure(Vector2 to)
        {
            for (int i = 0; i < Map.Length; i++) Map[i] = Far;
            foreach (var r in rings) r.Clear();
            int from = Near(to), left = 1;
            Map[from] = 0f;
            rings[0].Add(from);
            // Rings of a cell's width, one after the other, are as good as sorted.
            for (int ring = 0; left > 0; ring++)
            {
                var now = rings[ring % rings.Length];
                for (int k = 0; k < now.Count; k++)
                {
                    int c = now[k];
                    left--;
                    float d = Map[c];
                    if ((int)(d / Cell) < ring) continue; // it was reached a shorter way since
                    for (int s = 0; s < 8; s++)
                    {
                        int n = c + steps[s];
                        if (n < 0 || n >= Map.Length || !walker.Free[n] || Mathf.Abs(walker.High[n] - walker.High[c]) > walker.Step) continue;
                        if (s > 3 && (!walker.Free[c + (steps[s] > 0 ? W : -W)] || !walker.Free[n - (steps[s] > 0 ? W : -W)])) continue; // not through corners
                        float e = d + (s < 4 ? Cell : Cell * 1.4142f);
                        if (e >= Map[n] - 1e-4f) continue;
                        Map[n] = e;
                        rings[(int)(e / Cell) % rings.Length].Add(n);
                        left++;
                    }
                }
                now.Clear();
            }
        }

        /// <summary>How far it is from p, on foot.</summary>
        public float From(Vector2 p) => Map[Near(p)];

        /// <summary>Which way to go from p: at a spot a few cells further on. Zero if there's no way, or p is there.</summary>
        public Vector2 Way(Vector2 p, int ahead = 3)
        {
            int c = Near(p), at = c;
            if (Map[c] >= Far) return Vector2.zero;
            for (int i = 0; i < ahead; i++)
            {
                int best = at;
                for (int s = 0; s < 8; s++)
                {
                    int n = at + steps[s];
                    if (Map[n] < Map[best] && (s < 4 || walker.Free[at + (steps[s] > 0 ? W : -W)] && walker.Free[n - (steps[s] > 0 ? W : -W)])) best = n;
                }
                if (best == at) break;
                at = best;
            }
            if (at == c) return walker.Free[At(p)] ? Vector2.zero : (Point(c) - p).normalized;
            return (Point(at) - p).normalized;
        }
    }
}
