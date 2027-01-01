using System;
using System.Collections.Generic;

namespace Split.Sim
{
    /// <summary>A way to somewhere, and what it costs in metres: rubble counts twice.</summary>
    public sealed class Way
    {
        public readonly List<Spot> Spots;
        public double Cost;
        /// <summary>Further than the legs still carry.</summary>
        public bool Far;
        public Way(List<Spot> spots, double cost) { Spots = spots; Cost = cost; }
        public Spot End => Spots[Spots.Count - 1];
    }

    /// <summary>How far everything is for somebody, from where they stand.</summary>
    public sealed class Field
    {
        public readonly float[] Cost = new float[Rules.NX * Rules.NY];
        public readonly short[] Prev = new short[Rules.NX * Rules.NY];
        /// <summary>0 free, 1 to pass but not to stop at, 2 blocked, 3 a hole.</summary>
        public byte[] Grid;
        public int Start;
        public Unit Who;
        public const float Never = 1e9f;
    }

    /// <summary>The ground of a room, and finding ways over it.</summary>
    public sealed partial class Game
    {
        const int NX = Rules.NX, NY = Rules.NY, W = Rules.W, H = Rules.H;
        const double C = Rules.C;
        static readonly double Slant = C * 1.4142;

        string[] ground;
        byte[] floor; // the grid, without anybody on it
        readonly float[] high = new float[NX * NY];

        /// <summary>The letter that stands for the ground there: see Room.</summary>
        public char Cell(double x, double y)
        {
            int i = (int)Math.Floor(x), j = (int)Math.Floor(y);
            return i < 0 || j < 0 || i >= W || j >= H ? '#' : ground[j][i];
        }
        static double Height(char c) => c == '^' ? 1.2 : c == '/' ? 0.6 : c == ' ' ? -4 : 0;
        public double Height(double x, double y) => Height(Cell(x, y));
        public double Height(Spot s) => Height(Cell(s.X, s.Y));
        static bool Solid(char c) => c == '#' || c == 'P' || c == 'S' || c == 'F';
        static bool Tall(char c) => c == '#' || c == 'P' || c == 'S';
        public bool Solid(double x, double y) => Solid(Cell(x, y));
        public bool Hole(double x, double y) => Cell(x, y) == ' ';

        void Lay()
        {
            floor = new byte[NX * NY];
            for (int j = 0; j < NY; j++)
                for (int i = 0; i < NX; i++)
                {
                    double x = (i + 0.5) * C, y = (j + 0.5) * C;
                    byte v = 0;
                    if (Solid(x, y) || Solid(x + 0.2, y) || Solid(x - 0.2, y) || Solid(x, y + 0.2) || Solid(x, y - 0.2)) v = 2;
                    if (v < 2 && Hole(x, y)) v = 3;
                    if (v == 0 && (x < 0.4 || y < 0.4 || x > W - 0.4 || y > H - 0.4)) v = 1;
                    floor[j * NX + i] = v;
                    high[j * NX + i] = (float)Height(x, y);
                }
        }

        static void Block(byte[] g, Spot o, double r, byte v)
        {
            for (int j = Math.Max(0, (int)Math.Floor((o.Y - r) / C)); j < Math.Min(NY, (o.Y + r) / C + 1); j++)
                for (int i = Math.Max(0, (int)Math.Floor((o.X - r) / C)); i < Math.Min(NX, (o.X + r) / C + 1); i++)
                    if (Spot.Far(Middle(i, j), o) < r && g[j * NX + i] < v) g[j * NX + i] = v;
        }
        static Spot Middle(int i, int j) => new Spot((i + 0.5) * C, (j + 0.5) * C);
        public static Spot Middle(int k) => Middle(k % NX, k / NX);

        /// <summary>What stands in the way of this one: see Field.Grid.</summary>
        byte[] Grid(Unit u)
        {
            double r = Math.Min(u.R, 0.8);
            var g = (byte[])floor.Clone();
            foreach (var c in Chests) if (!c.Gone) Block(g, c.At, 0.45 + r * 0.8, 2);
            foreach (var b in Barrels) Block(g, b.At, 0.3 + r * 0.8, 2);
            foreach (var t in Units) if (t != u && t.Up) Block(g, t.At, t.R + r * 0.85, (byte)(t.Side == u.Side ? 1 : 2));
            return g;
        }

        float[] heapCost = new float[512];
        int[] heapCell = new int[512];

        public Field Field(Unit u)
        {
            var f = new Field { Grid = Grid(u), Who = u };
            var g = f.Grid;
            for (int k = 0; k < f.Cost.Length; k++) { f.Cost[k] = Sim.Field.Never; f.Prev[k] = -1; }
            int i0 = Math.Min(NX - 1, (int)Math.Floor(u.X / C)), j0 = Math.Min(NY - 1, (int)Math.Floor(u.Y / C)), many = 1;
            f.Start = j0 * NX + i0;
            f.Cost[f.Start] = heapCost[0] = (float)(Spot.Far(Middle(i0, j0), u.At) * 0.5);
            heapCell[0] = f.Start;
            while (many > 0)
            {
                // the nearest one that is left
                float c = heapCost[0]; int k = heapCell[0];
                many--;
                float lastCost = heapCost[many]; int lastCell = heapCell[many];
                if (many > 0)
                {
                    int at = 0;
                    for (; ; )
                    {
                        int l = 2 * at + 1;
                        if (l >= many) break;
                        if (l + 1 < many && heapCost[l + 1] < heapCost[l]) l++;
                        if (heapCost[l] >= lastCost) break;
                        heapCost[at] = heapCost[l]; heapCell[at] = heapCell[l]; at = l;
                    }
                    heapCost[at] = lastCost; heapCell[at] = lastCell;
                }
                if (c > f.Cost[k] + 1e-4 || c > 42) continue;
                int i = k % NX, j = k / NX;
                float h = high[k];
                for (int dj = -1; dj < 2; dj++)
                    for (int di = -1; di < 2; di++)
                    {
                        if (di == 0 && dj == 0) continue;
                        int a = i + di, e = j + dj;
                        if (a < 0 || e < 0 || a >= NX || e >= NY) continue;
                        int n = e * NX + a;
                        if (g[n] > 1 || Math.Abs(high[n] - h) > 0.7) continue;
                        if (di != 0 && dj != 0 && (g[j * NX + a] > 1 || g[e * NX + i] > 1 || Math.Abs(high[j * NX + a] - h) > 0.7 || Math.Abs(high[e * NX + i] - h) > 0.7)) continue;
                        float d = (float)(c + (di != 0 && dj != 0 ? Slant : C) * (Cell((a + 0.5) * C, (e + 0.5) * C) == '~' ? 2 : 1));
                        if (d >= f.Cost[n] - 1e-4) continue;
                        f.Cost[n] = d; f.Prev[n] = (short)k;
                        if (many == heapCost.Length) { Array.Resize(ref heapCost, many * 2); Array.Resize(ref heapCell, many * 2); }
                        int p = many++;
                        while (p > 0) { int o = (p - 1) >> 1; if (heapCost[o] <= d) break; heapCost[p] = heapCost[o]; heapCell[p] = heapCell[o]; p = o; }
                        heapCost[p] = d; heapCell[p] = n;
                    }
            }
            return f;
        }

        /// <summary>Whether it is straight ahead, with nothing in the way, no step and no change from floor to rubble.</summary>
        bool Clear(Field f, Spot a, Spot b)
        {
            int n = (int)Math.Ceiling(Spot.Far(a, b) / 0.12);
            double h = Height(a);
            bool slow = Cell(a.X, a.Y) == '~';
            for (int i = 1; i <= n; i++)
            {
                double x = a.X + (b.X - a.X) * i / n, y = a.Y + (b.Y - a.Y) * i / n, e = Height(x, y);
                int k = (int)Math.Floor(y / C) * NX + (int)Math.Floor(x / C);
                if (k < 0 || k >= f.Grid.Length || f.Grid[k] > 1 && k != f.Start || Math.Abs(e - h) > 0.7 || Cell(x, y) == '~' != slow) return false;
                h = e;
            }
            return true;
        }

        public double Length(Spot a, Spot b) => Spot.Far(a, b) * (Cell((b.X + a.X) / 2, (b.Y + a.Y) / 2) == '~' ? 2 : 1);
        public double Length(IReadOnlyList<Spot> way)
        {
            double c = 0;
            for (int i = 1; i < way.Count; i++) c += Length(way[i - 1], way[i]);
            return c;
        }

        /// <summary>The way to a square of the grid, and from there to `end` if that is straight on. Corners are cut.</summary>
        Way Route(Field f, int k, Spot? end)
        {
            if (f.Cost[k] >= Sim.Field.Never) return null;
            var raw = new List<Spot>();
            for (int i = k; i >= 0; i = f.Prev[i]) raw.Add(Middle(i));
            raw.Reverse();
            raw[0] = f.Who.At;
            if (end.HasValue && raw.Count > 1 && Clear(f, raw[raw.Count - 1], end.Value)) raw[raw.Count - 1] = end.Value;
            if (raw.Count == 1) return end.HasValue ? new Way(new List<Spot> { raw[0], end.Value }, Spot.Far(raw[0], end.Value)) : new Way(raw, 0);
            var way = new List<Spot> { raw[0] };
            for (int i = 0; i < raw.Count - 1;)
            {
                int j = raw.Count - 1;
                while (j > i + 1 && !Clear(f, raw[i], raw[j])) j--;
                way.Add(raw[j]);
                i = j;
            }
            return new Way(way, Length(way));
        }

        static int Index(double x, double y) => Math.Min(NY - 1, Math.Max(0, (int)Math.Floor(y / C))) * NX + Math.Min(NX - 1, Math.Max(0, (int)Math.Floor(x / C)));

        /// <summary>The way to a spot, or to the nearest one where somebody can stand. Null: there is none.</summary>
        public Way Walk(Field f, double x, double y)
        {
            int k = Index(x, y);
            Spot? end = new Spot(x, y);
            if (f.Grid[k] != 0 || f.Cost[k] >= Sim.Field.Never)
            {
                double best = 1e9; int n = -1;
                for (int i = 0; i < f.Grid.Length; i++)
                {
                    if (f.Grid[i] != 0 || f.Cost[i] >= Sim.Field.Never) continue;
                    double d = Spot.Far(Middle(i), end.Value) + f.Cost[i] * 0.02;
                    if (d < best) { best = d; n = i; }
                }
                if (n < 0 || best > 2) return null;
                k = n; end = null;
            }
            var way = Route(f, k, end);
            if (way != null) way.Far = way.Cost > f.Who.Left + 0.05;
            return way;
        }

        /// <summary>As much of a way as the legs still manage. Null: not worth going.</summary>
        public Way Clip(Unit u, Way p)
        {
            double left = u.Left - 0.05;
            var end = p.Spots[0];
            for (int i = 1; i < p.Spots.Count; i++)
            {
                Spot a = p.Spots[i - 1], b = p.Spots[i];
                double c = Length(a, b);
                if (c <= left) { end = b; left -= c; continue; }
                end = Spot.Between(a, b, left / c);
                break;
            }
            var q = Walk(Field(u), end.X, end.Y);
            return q == null || q.Far || q.Cost < 0.4 ? null : q;
        }

        public bool Sees(Spot a, Spot b)
        {
            int n = (int)Math.Ceiling(Spot.Far(a, b) / 0.2);
            for (int i = 1; i < n; i++) if (Tall(Cell(a.X + (b.X - a.X) * i / n, a.Y + (b.Y - a.Y) * i / n))) return false;
            return true;
        }

        /// <summary>From somebody to the outside of something.</summary>
        public static double Gap(Spot from, Thing t) => Spot.Far(from, t.At) - (t.R > 0 ? t.R - 0.42 : 0);

        public bool Reaches(Spot from, double range, Thing t) =>
            Gap(from, t) <= range + 0.05 && (range < 3 || Sees(from, t.At)) && (range > 3 || Math.Abs(Height(from) - Height(t.At)) < 1);

        /// <summary>The nearest place to do it from, and the way there. Whoever shoots would rather stand on a ledge, and with nobody next to them.</summary>
        public Way Stand(Field f, double range, bool far, Thing t)
        {
            var u = f.Who;
            if (Reaches(u.At, range, t)) return new Way(new List<Spot> { u.At }, 0);
            double best = 1e9; int n = -1;
            for (int k = 0; k < f.Grid.Length; k++)
            {
                if (f.Grid[k] != 0 || f.Cost[k] >= best + 6 || f.Cost[k] >= Sim.Field.Never) continue;
                var p = Middle(k);
                if (Math.Abs(p.X - t.X) > range + 2 || Math.Abs(p.Y - t.Y) > range + 2 || !Reaches(p, range, t)) continue;
                double s = f.Cost[k];
                if (far)
                {
                    if (high[k] > 0.9) s -= 2;
                    foreach (var o in Units) if (o.Side != u.Side && o.Up && !o.Asleep && Spot.Far(o.At, p) < 2) { s += 4; break; }
                }
                if (s < best) { best = s; n = k; }
            }
            if (n < 0) return null;
            var way = Route(f, n, null);
            way.Far = way.Cost > u.Left + 0.05;
            return way;
        }
        public Way Stand(Field f, Deed d, Thing t) => Stand(f, d.Range, d.Far, t);

        /// <summary>Who gets a swing at somebody for walking away, in which part of the way, and where.</summary>
        public struct Threat { public Unit Foe; public int Part; public Spot At; }

        public List<Threat> Threats(Unit u, IReadOnlyList<Spot> way)
        {
            var all = new List<Threat>();
            if (u.Slip) return all;
            foreach (var f in Units)
            {
                if (f.Side == u.Side || !f.Up || !f.React || f.Asleep || f.Held != 0 && f.Kind != Kind.Cube || f.Kind == Kind.Archer) continue;
                double reach = Rules.Reach + (f.R - 0.42);
                bool was = Spot.Far(way[0], f.At) <= reach, hit = false;
                for (int i = 1; i < way.Count && !hit; i++)
                {
                    int n = Math.Max(1, (int)Math.Ceiling(Spot.Far(way[i - 1], way[i]) / 0.15));
                    for (int s = 1; s <= n; s++)
                    {
                        var p = new Spot(way[i - 1].X + (way[i].X - way[i - 1].X) * s / n, way[i - 1].Y + (way[i].Y - way[i - 1].Y) * s / n);
                        bool now = Spot.Far(p, f.At) <= reach;
                        if (was && !now) { all.Add(new Threat { Foe = f, Part = i, At = p }); hit = true; break; }
                        was = now;
                    }
                }
            }
            // whoever comes first. A list's own sort may mix up those that are level
            for (int i = 1; i < all.Count; i++)
                for (int j = i; j > 0 && Sooner(all[j], all[j - 1]); j--) (all[j], all[j - 1]) = (all[j - 1], all[j]);
            return all;
            bool Sooner(in Threat a, in Threat b) => a.Part != b.Part ? a.Part < b.Part : Spot.Far(way[a.Part - 1], a.At) < Spot.Far(way[b.Part - 1], b.At);
        }
    }
}
