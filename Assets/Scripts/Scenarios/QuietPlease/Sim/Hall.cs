using System.Collections.Generic;
using UnityEngine;

namespace Quiet.Sim
{
    /// <summary>A case of books, or a piece of furniture. Turn: degrees, 0 faces the front door.</summary>
    public struct Piece
    {
        public string Kind;
        public Vector2 At;
        public float Turn, High;
        public Vector2 Front => Hall.Way(Turn);
    }

    /// <summary>Something nobody walks through, and how tall it is.</summary>
    public struct Block { public float X0, X1, Y0, Y1, Tall; }

    /// <summary>A shelf that a book of theirs can stand on, and where to stand to take it.</summary>
    public struct Place { public Vector2 At, Stand; public float Turn; }

    /// <summary>
    /// The library, the same on both sides of the carpet, and the way through it. Everything is flat here: x to the right and y towards the
    /// front door, which is z in the world.
    /// </summary>
    public static class Hall
    {
        /// <summary>From the middle to the walls.</summary>
        public const float Wide = 12f, Deep = 9.6f;
        const float CaseWide = 1.66f, CaseDeep = 0.41f;

        public static readonly List<Piece> Cases = new List<Piece>(), Props = new List<Piece>();
        public static readonly List<Block> Blocks = new List<Block>();
        /// <summary>Boards that creak.</summary>
        public static readonly List<Vector2> Creaks = new List<Vector2>();
        public const float CreakWide = 0.62f;
        /// <summary>Where there is something to throw.</summary>
        public static readonly List<Vector2> Spots = new List<Vector2>();
        public static readonly Place[] Places;
        public static readonly Vector2[] Doors = { new Vector2(-2.4f, 8.7f), new Vector2(2.4f, 8.7f) };
        /// <summary>Where the books are stamped, and where to stand for it.</summary>
        public static readonly Vector2 Stamp = new Vector2(0f, 6.4f), Desk = new Vector2(0f, 7.3f), Clock = new Vector2(0f, -8.5f);

        // A grid to find the way on
        const float G = 0.4f, Fat = 0.36f;
        const int NX = 60, NY = 48;
        static readonly bool[] shut = new bool[NX * NY];

        public static Vector2 Way(float degrees) { float a = degrees * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }
        public static float Turn(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;

        static void Solid(float x, float y, float w, float d, float tall) => Blocks.Add(new Block { X0 = x - w / 2f, X1 = x + w / 2f, Y0 = y - d / 2f, Y1 = y + d / 2f, Tall = tall });
        static void Case(float x, float y, float turn, float high = 0f) => Cases.Add(new Piece { Kind = ((Cases.Count + 1) * 7 + 3) % 5 == 0 ? "messy" : "case", At = new Vector2(x, y), Turn = turn, High = high });

        static void Prop(string kind, float x, float y, float turn, float w, float d, float tall)
        {
            Props.Add(new Piece { Kind = kind, At = new Vector2(x, y), Turn = turn });
            float c = Mathf.Abs(Mathf.Cos(turn * Mathf.Deg2Rad)), s = Mathf.Abs(Mathf.Sin(turn * Mathf.Deg2Rad));
            Solid(x, y, w * c + d * s, w * s + d * c, tall);
        }

        static Hall()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                foreach (float y in new[] { -5.6f, -2.2f, 1.2f, 4.6f })
                {
                    for (int i = 0; i < 4; i++) { float x = s * (3.9f + CaseWide * (i + 0.5f)); Case(x, y - CaseDeep / 2f, 180f); Case(x, y + CaseDeep / 2f, 0f); }
                    Solid(s * (3.9f + CaseWide * 2f), y, CaseWide * 4f, CaseDeep * 2f, 2.2f);
                }
                for (int i = 0; i < 11; i++) for (int k = 0; k < 2; k++) Case(s * (Wide - CaseDeep / 2f), -Deep + 0.4f + CaseWide * (i + 0.5f), -s * 90f, k * 2.3f);
                Solid(s * (Wide - CaseDeep / 2f), 0f, CaseDeep, Deep * 2f, 4.5f);
                for (int i = 0; i < 4; i++) for (int k = 0; k < 2; k++) Case(s * (4.6f + CaseWide * (i + 0.5f)), -Deep + CaseDeep / 2f, 0f, k * 2.3f);
                Solid(s * (4.6f + CaseWide * 2f), -Deep + CaseDeep / 2f, CaseWide * 4f, CaseDeep, 4.5f);
                foreach (var c in new[] { new Vector2(3f, -3.9f), new Vector2(7.6f, -0.5f), new Vector2(10.9f, 2.9f), new Vector2(3f, 2.9f), new Vector2(10.9f, -3.9f) }) Creaks.Add(new Vector2(s * c.x, c.y));
                Prop("cart", s * 9.2f, -7.9f, s * 9f, 1.3f, 0.5f, 1.3f);
                Prop("globe", s * 3.15f, -7.9f, 0f, 0.7f, 0.7f, 1f);
                Prop("ladder", s * 5.6f, 7.9f, s * 34f, 0.9f, 0.9f, 2.4f);
                Prop("bust", s * 10.6f, 8.2f, 180f - s * 29f, 0.95f, 0.95f, 1.7f);
                Spots.Add(new Vector2(s * 9.2f, -7.2f)); Spots.Add(new Vector2(s * 1f, 2f));
            }
            foreach (float y in new[] { -4.3f, 0.2f })
            {
                Prop("table", 0f, y, 0f, 1f, 1.9f, 0.8f);
                for (int s = -1; s <= 1; s += 2) Prop("chair", s * 0.95f, y + s * 0.35f, -s * 101f, 0.42f, 0.42f, 0.5f);
            }
            Prop("desk", 0f, 6f, 180f, 2.86f, 1.15f, 1.2f);
            Prop("clock", 0f, -9.15f, 0f, 0.8f, 0.55f, 3.1f);
            Spots.Add(new Vector2(0f, -2.6f));

            // A book can stand in any case that somebody can walk up to
            var all = new List<Place>();
            foreach (var c in Cases) if (c.High == 0f && Mathf.Abs(c.At.x) < 11f && Mathf.Abs(c.At.y) < 9f) all.Add(new Place { At = c.At, Turn = c.Turn, Stand = c.At + c.Front * 0.62f });
            Places = all.ToArray();
            for (int j = 0; j < NY; j++)
                for (int i = 0; i < NX; i++)
                {
                    var p = Middle(j * NX + i);
                    bool no = Mathf.Abs(p.x) > Wide - Fat || Mathf.Abs(p.y) > Deep - Fat;
                    foreach (var b in Blocks) no |= p.x > b.X0 - Fat && p.x < b.X1 + Fat && p.y > b.Y0 - Fat && p.y < b.Y1 + Fat;
                    shut[j * NX + i] = no;
                }
        }

        // ---------------------------------------------------------------- the way

        static Vector2 Middle(int cell) => new Vector2(-Wide + (cell % NX + 0.5f) * G, -Deep + (cell / NX + 0.5f) * G);

        /// <summary>The square this is in, or the nearest one that somebody can stand in.</summary>
        static int Cell(Vector2 p)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt((p.x + Wide) / G), 0, NX - 1), j = Mathf.Clamp(Mathf.FloorToInt((p.y + Deep) / G), 0, NY - 1);
            if (!shut[j * NX + i]) return j * NX + i;
            int best = j * NX + i;
            float near = 1e9f;
            for (int b = Mathf.Max(0, j - 5); b <= Mathf.Min(NY - 1, j + 5); b++)
                for (int a = Mathf.Max(0, i - 5); a <= Mathf.Min(NX - 1, i + 5); a++)
                {
                    if (shut[b * NX + a]) continue;
                    float d = (Middle(b * NX + a) - p).sqrMagnitude;
                    if (d < near) { near = d; best = b * NX + a; }
                }
            return best;
        }

        public static bool Free(Vector2 p)
        {
            int i = Mathf.FloorToInt((p.x + Wide) / G), j = Mathf.FloorToInt((p.y + Deep) / G);
            return i >= 0 && j >= 0 && i < NX && j < NY && !shut[j * NX + i];
        }

        /// <summary>The nearest spot on the floor that isn't under a shelf.</summary>
        public static Vector2 Floor(Vector2 p)
        {
            p = new Vector2(Mathf.Clamp(p.x, 0.8f - Wide, Wide - 0.8f), Mathf.Clamp(p.y, 0.8f - Deep, Deep - 0.8f));
            return Free(p) ? p : Middle(Cell(p));
        }

        static bool Clear(Vector2 a, Vector2 b)
        {
            int n = Mathf.CeilToInt((b - a).magnitude / 0.2f);
            for (int k = 1; k <= n; k++) if (!Free(a + (b - a) * (k / (float)n))) return false;
            return true;
        }

        const int Kept = 160;
        [System.ThreadStatic] static Dictionary<int, float[]> flows; // the tests play several nights at once
        [System.ThreadStatic] static Queue<int> order;
        [System.ThreadStatic] static int[] line;
        static readonly int[] sideX = { 1, -1, 0, 0, 1, 1, -1, -1 }, sideY = { 0, 0, 1, -1, 1, -1, 1, -1 };

        /// <summary>How far every square is from one of them. The latest are kept, because people keep going to the same places.</summary>
        static float[] Flow(int goal)
        {
            if (flows == null) { flows = new Dictionary<int, float[]>(); order = new Queue<int>(); line = new int[NX * NY * 4]; }
            if (flows.TryGetValue(goal, out var f)) return f;
            if (flows.Count >= Kept) { int oldest = order.Dequeue(); f = flows[oldest]; flows.Remove(oldest); } else f = new float[NX * NY];
            for (int i = 0; i < f.Length; i++) f[i] = 1e9f;
            f[goal] = 0f;
            int from = 0, to = 0;
            line[to++] = goal;
            while (from != to)
            {
                int c = line[from++], i = c % NX, j = c / NX;
                if (from == line.Length) from = 0;
                for (int k = 0; k < 8; k++)
                {
                    int p = i + sideX[k], q = j + sideY[k], n = q * NX + p;
                    if (p < 0 || q < 0 || p >= NX || q >= NY || shut[n] || k > 3 && (shut[j * NX + p] || shut[q * NX + i])) continue;
                    float d = f[c] + (k > 3 ? 1.41f : 1f);
                    if (d >= f[n] - 1e-3f) continue;
                    f[n] = d;
                    line[to++] = n;
                    if (to == line.Length) to = 0;
                }
            }
            flows[goal] = f; order.Enqueue(goal);
            return f;
        }

        /// <summary>How far it is to walk.</summary>
        public static float Far(Vector2 a, Vector2 b) => Flow(Cell(b))[Cell(a)] * G;

        /// <summary>Which way to go from here to there.</summary>
        public static Vector2 Go(Vector2 a, Vector2 b)
        {
            if ((b - a).sqrMagnitude < 0.25f || Clear(a, b)) return (b - a).normalized;
            var f = Flow(Cell(b));
            int c = Cell(a);
            var to = Middle(c);
            for (int k = 0; k < 7; k++)
            {
                int i = c % NX, j = c / NX, n = c;
                for (int s = 0; s < 8; s++)
                {
                    int p = i + sideX[s], q = j + sideY[s];
                    if (p < 0 || q < 0 || p >= NX || q >= NY || s > 3 && (shut[j * NX + p] || shut[q * NX + i])) continue;
                    if (f[q * NX + p] < f[n]) n = q * NX + p;
                }
                if (n == c) break;
                c = n;
                if (k > 0 && !Clear(a, Middle(c))) break;
                to = Middle(c);
            }
            return (to - a).normalized;
        }

        /// <summary>Out of the walls and the furniture.</summary>
        public static Vector2 Keep(Vector2 p, float wide)
        {
            for (int k = 0; k < 2; k++)
            {
                foreach (var b in Blocks)
                {
                    var near = new Vector2(Mathf.Clamp(p.x, b.X0, b.X1), Mathf.Clamp(p.y, b.Y0, b.Y1));
                    var off = p - near;
                    float d = off.magnitude;
                    if (d >= wide) continue;
                    if (d > 1e-5f) { p = near + off * (wide / d); continue; }
                    float l = p.x - b.X0, r = b.X1 - p.x, u = p.y - b.Y0, o = b.Y1 - p.y, least = Mathf.Min(Mathf.Min(l, r), Mathf.Min(u, o));
                    if (least == l) p.x = b.X0 - wide; else if (least == r) p.x = b.X1 + wide; else if (least == u) p.y = b.Y0 - wide; else p.y = b.Y1 + wide;
                }
                p = new Vector2(Mathf.Clamp(p.x, wide - Wide, Wide - wide), Mathf.Clamp(p.y, wide - Deep, Deep - wide));
            }
            return p;
        }
    }
}
