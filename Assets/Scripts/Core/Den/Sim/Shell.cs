using System.Collections.Generic;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// The bedroom itself: its floor, walls and ceiling, with the boards along the walls and what runs round them. Built here rather than in Blender, because walls that
    /// can be moved have no size of their own. Everything that fills a hole in them comes from Art/Den/bedroom.py.
    /// </summary>
    public static class Shell
    {
        /// <summary>
        /// One mesh of it: what it's made of, and whether it's only there for whoever is inside (the wall the camera looks through), or only for whoever
        /// looks in from where that wall is missing (the others, which go on past it as far as the camera does).
        /// </summary>
        public sealed class Part
        {
            public string Made;
            public bool Near, Past;
            public readonly List<Vector3> At = new List<Vector3>(), Out = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            /// <summary>The colour at each corner: 0xrrggbb.</summary>
            public readonly List<int> Paint = new List<int>();
            public readonly List<int> Corners = new List<int>();
        }

        /// <summary>How far they go on past the near wall: further than the camera ever is from it (see Lookout).</summary>
        public const float Beyond = 3.2f;

        /// <summary>A hole in a wall: from where to where along it, and from how low to how high.</summary>
        public struct Hole { public float From, To, Low, High; }

        const int bare = 0xcdc6b6, ceiling = 0xe6dfce, wood = 0x5a371f, field = 0xe8dfc8, carpet = 0x808080;
        /// <summary>How many metres of each there are to one picture. base.py has the same.</summary>
        static float Tile(string made) => made == "Carpet" ? 1.2f : made == "Plaster" ? 2.5f : made == "Panel" ? 0.9f : 1f;
        const float Rail = 0.86f, Board = 0.088f, Trim = 0.074f;

        /// <summary>What a model that goes into the wall needs taken out of it, half as wide as that is, and from how low to how high. bedroom.py has the same (HOLES).</summary>
        public static bool Gap(string model, out float half, out float low, out float high)
        {
            half = low = 0f; high = 2f;
            switch (model)
            {
                case "Closet": half = Floor.ClosetWide / 2f; high = Floor.ClosetTall; return true;
                case "WindowNook": half = 0.67f; return true;
                case "ReadingNook": half = 0.45f; return true;
                case "RoundWindow": half = 0.302f; low = 1.148f; high = 1.752f; return true;
                default: return false;
            }
        }

        /// <summary>One wall, seen from inside: from where it starts, on the left, along it, and out of it into the room.</summary>
        sealed class Wall
        {
            public Vector3 Start, Along, Out;
            public float Long;
            public List<Hole> Holes = new List<Hole>();
            public bool Near, Past;
            public Vector3 At(float x, float y, float off) => Start + Along * x + Vector3.up * y + Out * off;
        }

        /// <summary>The whole room, for the plan that it has and what's in its walls.</summary>
        public static List<Part> Build(Plan room, IEnumerable<Put> all)
        {
            float x0 = room.Left, x1 = Floor.BedRight, z0 = room.Near, z1 = Floor.BedFar, tall = Floor.BedTall;
            var left = new Wall { Start = new Vector3(x0, 0f, z0), Along = Vector3.forward, Out = Vector3.right, Long = z1 - z0 };
            var far = new Wall { Start = new Vector3(x0, 0f, z1), Along = Vector3.right, Out = Vector3.back, Long = x1 - x0 };
            var right = new Wall { Start = new Vector3(x1, 0f, z1), Along = Vector3.back, Out = Vector3.left, Long = z1 - z0 };
            var near = new Wall { Start = new Vector3(x1, 0f, z0), Along = Vector3.left, Out = Vector3.forward, Long = x1 - x0, Near = true };
            float z2 = z0 - Beyond;
            var pastLeft = new Wall { Start = new Vector3(x0, 0f, z2), Along = Vector3.forward, Out = Vector3.right, Long = Beyond, Past = true };
            var pastRight = new Wall { Start = new Vector3(x1, 0f, z0), Along = Vector3.back, Out = Vector3.left, Long = Beyond, Past = true };
            foreach (var p in all)
                if (Gap(p.Of.Model, out float half, out float low, out float high)) left.Holes.Add(new Hole { From = p.At.y - half - z0, To = p.At.y + half - z0, Low = low, High = high });
            left.Holes.Sort((a, b) => a.From.CompareTo(b.From));
            right.Holes.Add(new Hole { From = z1 - Floor.BedWayFar, To = z1 - Floor.BedWayNear, Low = 0f, High = Floor.BedWayTall });

            var parts = new List<Part>();
            Part Of(string made, bool isNear, bool isPast)
            {
                foreach (var p in parts) if (p.Made == made && p.Near == isNear && p.Past == isPast) return p;
                var n = new Part { Made = made, Near = isNear, Past = isPast };
                parts.Add(n);
                return n;
            }
            foreach (var (from, to, past) in new[] { (z0, z1, false), (z2, z0, true) })
            {
                Grid(Of("Carpet", false, past), new Vector3(x0, 0f, to), new Vector3(x1 - x0, 0f, 0f), new Vector3(0f, 0f, from - to), Vector3.up, carpet);
                Grid(Of("Plaster", false, past), new Vector3(x0, tall, from), new Vector3(x1 - x0, 0f, 0f), new Vector3(0f, 0f, to - from), Vector3.down, ceiling);
            }
            foreach (var w in new[] { left, far, right, near, pastLeft, pastRight })
            {
                Plain(Of("Plaster", w.Near, w.Past), w, tall);
                Dress(Of("Paint", w.Near, w.Past), Of("Panel", w.Near, w.Past), w, tall);
            }
            return parts;
        }

        /// <summary>A rectangle, in pieces small enough for the light to be worked out at their corners. a, b: its sides.</summary>
        static void Grid(Part to, Vector3 at, Vector3 a, Vector3 b, Vector3 way, int paint)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(a.magnitude / 0.7f)), m = Mathf.Max(1, Mathf.CeilToInt(b.magnitude / 0.7f));
            for (int i = 0; i < n; i++)
                for (int k = 0; k < m; k++)
                {
                    Vector3 p = at + a * ((float)i / n) + b * ((float)k / m);
                    Quad(to, p, p + a / n, p + a / n + b / m, p + b / m, way, paint);
                }
        }

        /// <summary>Four corners, either way round: it faces the way it's told to.</summary>
        static void Quad(Part to, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 way, int paint)
        {
            int n = to.At.Count;
            float tile = Tile(to.Made);
            foreach (var p in new[] { a, b, c, d })
            {
                to.At.Add(p); to.Out.Add(way); to.Paint.Add(paint);
                float ax = Mathf.Abs(way.x), ay = Mathf.Abs(way.y), az = Mathf.Abs(way.z);
                to.Uv.Add((ay >= ax && ay >= az ? new Vector2(-p.x, -p.z) : ax >= az ? new Vector2(-p.z, p.y) : new Vector2(-p.x, p.y)) / tile); // as Blender does it: the carpet goes on into the hallway
            }
            bool turned = Vector3.Dot(Vector3.Cross(b - a, c - a), way) < 0f;
            to.Corners.AddRange(turned ? new[] { n, n + 2, n + 1, n, n + 3, n + 2 } : new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }

        /// <summary>The wall itself, round its holes.</summary>
        static void Plain(Part to, Wall w, float tall)
        {
            float x = 0f;
            void Piece(float a, float b, float low, float high) { if (b - a > 1e-3f && high - low > 1e-3f) Grid(to, w.At(a, low, 0f), w.Along * (b - a), Vector3.up * (high - low), w.Out, bare); }
            foreach (var h in w.Holes)
            {
                Piece(x, h.From, 0f, tall);
                Piece(h.From, h.To, 0f, h.Low);
                Piece(h.From, h.To, h.High, tall);
                x = h.To;
            }
            Piece(x, w.Long, 0f, tall);
        }

        /// <summary>A profile, (how far out, how high) from the bottom up, along the wall.</summary>
        static void Run(Part to, Wall w, float a, float b, int paint, params (float Off, float Up)[] line)
        {
            for (int i = 0; i + 1 < line.Length; i++)
            {
                var (o0, u0) = line[i]; var (o1, u1) = line[i + 1];
                Vector3 way = (w.Out * (u1 - u0) - Vector3.up * (o1 - o0)).normalized;
                int n = Mathf.Max(1, Mathf.CeilToInt((b - a) / 0.7f));
                for (int k = 0; k < n; k++)
                {
                    float x = a + (b - a) * k / n, y = a + (b - a) * (k + 1) / n;
                    Quad(to, w.At(x, u0, o0), w.At(y, u0, o0), w.At(y, u1, o1), w.At(x, u1, o1), way, paint);
                }
            }
        }

        /// <summary>What makes a plain wall look like somebody's house: grooved boards up to a rail, a tall skirting board, and a moulding under the ceiling. As panelled() in hall.py.</summary>
        static void Dress(Part paint, Part trim, Wall w, float tall)
        {
            float x = 0f;
            foreach (var h in w.Holes)
            {
                if (h.Low > Rail) continue; // it's all above the rail
                Boards(paint, trim, w, x, h.From - Trim);
                x = h.To + Trim;
            }
            Boards(paint, trim, w, x, w.Long);
            Run(trim, w, 0f, w.Long, wood, (0f, tall - 0.092f), (0.010f, tall - 0.088f), (0.012f, tall - 0.070f), (0.026f, tall - 0.052f), (0.046f, tall - 0.030f), (0.052f, tall - 0.018f), (0.066f, tall - 0.014f), (0.066f, tall));
        }

        static void Boards(Part to, Part trim, Wall w, float a, float b)
        {
            if (b - a < 0.03f) return;
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / Board));
            float wide = (b - a) / n;
            var line = new List<(float X, float Off)>();
            for (int k = 0; k < n; k++)
            {
                float x = a + k * wide;
                line.Add((x, 0.004f)); line.Add((x + 0.005f, 0.010f)); line.Add((x + wide - 0.012f, 0.010f)); line.Add((x + wide - 0.009f, 0.013f)); line.Add((x + wide - 0.005f, 0.010f)); // each with a bead along its edge
            }
            line.Add((b, 0.004f));
            for (int k = 0; k + 1 < line.Count; k++)
            {
                var (x0, o0) = line[k]; var (x1, o1) = line[k + 1];
                Vector3 way = (w.Out * (x1 - x0) - w.Along * (o1 - o0)).normalized;
                Quad(to, w.At(x0, 0.10f, o0), w.At(x1, 0.10f, o1), w.At(x1, Rail, o1), w.At(x0, Rail, o0), way, field);
            }
            Run(trim, w, a, b, wood, (0.022f, 0f), (0.022f, 0.105f), (0.017f, 0.118f), (0.017f, 0.124f), (0.010f, 0.136f));
            Run(trim, w, a, b, wood, (0.010f, Rail - 0.030f), (0.018f, Rail - 0.024f), (0.018f, Rail - 0.006f), (0.030f, Rail), (0.034f, Rail + 0.007f), (0.030f, Rail + 0.014f), (0f, Rail + 0.016f));
            foreach (float x in new[] { a, b }) // what the ends of the boards look like, next to a hole
            {
                if (x <= 0f || x >= w.Long) continue; // in a corner nobody sees them, and past the near wall they go on
                Vector3 way = x == a ? -w.Along : w.Along;
                Quad(trim, w.At(x, 0f, 0f), w.At(x, 0f, 0.022f), w.At(x, Rail, 0.022f), w.At(x, Rail, 0f), way, wood);
            }
        }
    }
}
