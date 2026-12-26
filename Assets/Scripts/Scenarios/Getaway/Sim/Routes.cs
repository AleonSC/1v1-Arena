using System.Collections.Generic;
using UnityEngine;

namespace Pursuit.Sim
{
    /// <summary>
    /// The streets as dots and lines between them, for traffic, roadblocks and the bots: every crossing, the middle of every
    /// street, and the ways through alleys, the park, the places to rob and the ways out.
    /// </summary>
    public static class Streets
    {
        public struct Link
        {
            public int To;
            public float Long;
            /// <summary>Street: wide enough for traffic. Jump: over an open bridge.</summary>
            public bool Street, Jump;
        }

        public static readonly Vector2[] Dots;
        public static readonly List<Link>[] Links;
        /// <summary>The dots in front of the places to rob, and of the ways out.</summary>
        public static readonly int[] SiteDots, ExitDots;
        /// <summary>Where a roadblock can stand: a quarter of the way along each street, and which way the street runs.</summary>
        public static readonly (Vector2 At, bool North)[] Blocks;

        public static int Crossing(int column, int row) => row * City.Lines + column;
        public const int Crossings = City.Lines * City.Lines;
        static int East(int column, int row) => Crossings + row * City.Wide + column;
        static int North(int column, int row) => Crossings + City.Lines * City.Wide + row * City.Lines + column;

        static Streets()
        {
            var dots = new List<Vector2>();
            for (int r = 0; r < City.Lines; r++) for (int c = 0; c < City.Lines; c++) dots.Add(City.Crossing(c, r));
            for (int r = 0; r < City.Lines; r++) for (int c = 0; c < City.Wide; c++) dots.Add(City.Crossing(c, r) + new Vector2(City.Pitch / 2f, 0f));
            for (int r = 0; r < City.Wide; r++) for (int c = 0; c < City.Lines; c++) dots.Add(City.Crossing(c, r) + new Vector2(0f, City.Pitch / 2f));
            var links = new List<List<Link>>();
            while (links.Count < dots.Count) links.Add(new List<Link>());
            var blocks = new List<(Vector2, bool)>();

            int Dot(Vector2 at) { dots.Add(at); links.Add(new List<Link>()); return dots.Count - 1; }
            void Join(int a, int b, bool street = false, bool jump = false)
            {
                float far = (dots[a] - dots[b]).magnitude;
                links[a].Add(new Link { To = b, Long = far, Street = street, Jump = jump }); links[b].Add(new Link { To = a, Long = far, Street = street, Jump = jump });
                if (street && !jump) blocks.Add(((dots[a] + dots[b]) / 2f, Mathf.Abs(dots[a].y - dots[b].y) > 1f));
            }

            for (int r = 0; r < City.Lines; r++)
                for (int c = 0; c < City.Lines; c++)
                {
                    if (c < City.Wide && City.RoadEast(c, r)) { Join(Crossing(c, r), East(c, r), true); Join(East(c, r), Crossing(c + 1, r), true); }
                    if (r < City.Wide && City.RoadNorth(c, r)) { bool jump = City.Jump(c, r); Join(Crossing(c, r), North(c, r), true, jump); Join(North(c, r), Crossing(c, r + 1), true, jump); }
                }

            SiteDots = new int[City.Sites.Length];
            for (int r = 0; r < City.Wide; r++)
                for (int c = 0; c < City.Wide; c++)
                {
                    var ward = City.At(c, r);
                    int west = North(c, r), east = North(c + 1, r), south = East(c, r), north = East(c, r + 1);
                    Vector2 mid = City.Block(c, r);
                    if (ward == Ward.AlleyEast) Join(west, east);
                    if (ward == Ward.AlleyNorth) Join(south, north);
                    if (ward == Ward.Cross) { int m = Dot(mid); Join(west, m); Join(m, east); Join(south, m); Join(m, north); }
                    if (ward == Ward.Lot || ward == Ward.Works) { int m = Dot(mid); Join(west, m); Join(m, east); }
                    if (ward == Ward.Market) { int a = Dot(mid + new Vector2(-13f, 7f)), b = Dot(mid + new Vector2(13f, -2f)); Join(west, a); Join(a, b); Join(b, east); }
                    if (ward == Ward.Gas) { int m = Dot(mid + new Vector2(8f, -7f)); Join(south, m); Join(m, east); }
                    if (ward == Ward.Diner) { int m = Dot(mid + new Vector2(-9f, -6f)); Join(south, m); Join(west, m); }
                    if (ward == Ward.Docks) { int a = Dot(mid + new Vector2(-25f, -8f)), b = Dot(mid + new Vector2(25f, -8f)); Join(west, a); Join(a, b); Join(b, east); }
                    if (ward == Ward.Park && c == 2)
                    {
                        int a = Dot(mid + new Vector2(8f, 0f)), b = Dot(mid + new Vector2(City.Pitch - 8f, 0f)), up = Dot(mid + new Vector2(City.Pitch / 2f, 9f)), down = Dot(mid + new Vector2(City.Pitch / 2f, -9f));
                        Join(west, a); Join(b, North(c + 2, r)); Join(a, up); Join(up, b); Join(a, down); Join(down, b);
                        Join(up, Crossing(3, 3)); Join(down, Crossing(3, 2));
                    }
                    for (int s = 0; s < City.Sites.Length; s++)
                    {
                        if (City.Sites[s].Block != r * City.Wide + c) continue;
                        bool top = City.Sites[s].At.y > mid.y;
                        int m = Dot(City.Sites[s].At);
                        SiteDots[s] = m;
                        Join(m, top ? north : south);
                        // Along the front of it, over the pavement at both ends.
                        Join(m, Crossing(c, top ? r + 1 : r)); Join(m, Crossing(c + 1, top ? r + 1 : r));
                    }
                }

            ExitDots = new int[City.Exits.Length];
            for (int e = 0; e < City.Exits.Length; e++)
            {
                var x = City.Exits[e];
                int m = Dot(x.At + x.Way * 4f), c = Nearest(dots, x.At - x.Way * 36f);
                ExitDots[e] = m;
                Join(m, c);
            }
            Dots = dots.ToArray(); Links = links.ToArray(); Blocks = blocks.ToArray();
        }

        static int Nearest(List<Vector2> dots, Vector2 p)
        {
            int best = 0;
            for (int i = 1; i < dots.Count; i++) if ((dots[i] - p).sqrMagnitude < (dots[best] - p).sqrMagnitude) best = i;
            return best;
        }

        /// <summary>The nearest dot there's a clear way to.</summary>
        public static int Nearest(Vector2 p)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < Dots.Length; i++)
            {
                float far = (Dots[i] - p).sqrMagnitude;
                if (far >= least || far > 6400f || !City.Clear(p, Dots[i], 0.8f)) continue;
                least = far; best = i;
            }
            return best >= 0 ? best : Nearest(new List<Vector2>(Dots), p);
        }
    }

    /// <summary>The way from A to B. Every bot has its own, since each has its own idea of what's too dangerous.</summary>
    public sealed class Route
    {
        public readonly float[] Cost = new float[Streets.Dots.Length];
        readonly int[] from = new int[Streets.Dots.Length];
        readonly bool[] done = new bool[Streets.Dots.Length];
        /// <summary>What it costs extra to go by a dot, in metres.</summary>
        public readonly float[] Fear = new float[Streets.Dots.Length];
        public readonly List<int> Way = new List<int>();

        /// <summary>Works out how far everything is from here. first: a dot, or -1 for the nearest. ahead: which way it's going, to not count on turning round.</summary>
        public void Measure(Vector2 at, Vector2 going, bool jumps)
        {
            for (int i = 0; i < Cost.Length; i++) { Cost[i] = float.MaxValue; from[i] = -1; done[i] = false; }
            // A tighter squeeze if there's nothing else, and as the crow flies if there's no way at all.
            bool any = false;
            for (int go = 0; go < 3 && !any; go++)
                for (int i = 0; i < Cost.Length; i++)
                {
                    Vector2 d = Streets.Dots[i] - at;
                    float far = d.magnitude;
                    if (far > 62f || go < 2 && !City.Clear(at, Streets.Dots[i], 1f - go)) continue;
                    float back = far > 6f ? Mathf.Max(0f, -Vector2.Dot(d / far, going)) : 0f; // behind it
                    Cost[i] = far + back * 26f + Fear[i] * Mathf.Clamp01(far / 12f);
                    any = true;
                }
            for (; ; )
            {
                int best = -1;
                for (int i = 0; i < Cost.Length; i++) if (!done[i] && Cost[i] < float.MaxValue && (best < 0 || Cost[i] < Cost[best])) best = i;
                if (best < 0) return;
                done[best] = true;
                foreach (var l in Streets.Links[best])
                {
                    if (l.Jump && !jumps) continue;
                    float cost = Cost[best] + l.Long * (l.Street ? 1f : 1.12f) + Fear[l.To] + 4f;
                    if (cost < Cost[l.To]) { Cost[l.To] = cost; from[l.To] = best; }
                }
            }
        }

        /// <summary>The dots on the way there, the last one first. After Measure.</summary>
        public bool To(int dot)
        {
            Way.Clear();
            if (Cost[dot] == float.MaxValue) return false;
            for (int i = dot, n = 0; i >= 0 && n < 200; i = from[i], n++) Way.Add(i);
            return true;
        }
    }
}
