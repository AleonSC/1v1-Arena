using System.Collections.Generic;
using UnityEngine;

namespace Splash
{
    /// <summary>What something is filled with: a flat colour, or one with dots on it. Dots: how big, in parts of the way from one to the next.</summary>
    public struct Fill
    {
        public Color32 C;
        public float Dots;
        public Fill(Color32 c, float dots = 0f) { C = c; Dots = dots; }
        public static implicit operator Fill(Color32 c) => new Fill(c);
        /// <summary>0xRRGGBB.</summary>
        public static Color32 Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
    }

    /// <summary>Where the light falls, and where it doesn't.</summary>
    public struct Pair
    {
        public Fill Lit, Shade;
        public Pair(Fill lit, Fill shade) { Lit = lit; Shade = shade; }
        public Pair(Fill both) { Lit = Shade = both; }
        public bool Flat => Lit.C.r == Shade.C.r && Lit.C.g == Shade.C.g && Lit.C.b == Shade.C.b && Lit.Dots == Shade.Dots;
    }

    /// <summary>The same dice on every machine, from a number.</summary>
    public struct Dice
    {
        uint s;
        public Dice(int seed) { s = (uint)(seed * 7919 + 13); }
        public float Next()
        {
            s += 0x6D2B79F5u;
            uint t = s;
            t = (t ^ t >> 15) * (t | 1u);
            t ^= t + (t ^ t >> 7) * (t | 61u);
            return ((t ^ t >> 14) >> 8) / 16777216f;
        }
        public float Off() => Next() - 0.5f;
    }

    /// <summary>A shape that stays the same, cut into triangles once. Points of hair know how far they swing.</summary>
    public sealed class Shape
    {
        public readonly Vector2[] Ring;
        public readonly float[] Swing;
        public readonly int[] Tris;

        Shape(List<Vector2> ring, List<float> swing = null) { Ring = ring.ToArray(); Swing = swing?.ToArray(); Tris = Cut(Ring, Ring.Length); }

        public static Shape Poly(params float[] xy) => new Shape(Points(xy));

        static List<Vector2> Points(float[] xy)
        {
            var p = new List<Vector2>();
            for (int i = 0; i + 1 < xy.Length; i += 2) p.Add(new Vector2(xy[i], xy[i + 1]));
            return p;
        }

        /// <summary>A soft line through all of them.</summary>
        public static Shape Round(float k, params float[] xy)
        {
            var p = Points(xy);
            var ring = new List<Vector2>();
            int n = p.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[(i + n - 1) % n], b = p[i], c = p[(i + 1) % n], d = p[(i + 2) % n], u = b + (c - a) * k, v = c - (d - b) * k;
                for (int j = 0; j < 5; j++) { float t = j / 5f, s = 1f - t; ring.Add(b * (s * s * s) + u * (3f * s * s * t) + v * (3f * s * t * t) + c * (t * t * t)); }
            }
            return new Shape(ring);
        }

        /// <summary>Hair: a valley, a tip, a valley... Each is x, y, and how much it swings.</summary>
        public static Shape Spikes(params float[] xyz)
        {
            int n = xyz.Length / 3;
            var ring = new List<Vector2>(); var swing = new List<float>();
            for (int i = 0; i < n; i++)
            {
                int m = (i + 1) % n;
                Vector2 a = new Vector2(xyz[i * 3], xyz[i * 3 + 1]), b = new Vector2(xyz[m * 3], xyz[m * 3 + 1]), d = b - a;
                float s = i % 2 == 0 ? 0.13f : -0.1f, wa = xyz[i * 3 + 2], wb = xyz[m * 3 + 2];
                var mid = (a + b) / 2f + new Vector2(d.y, -d.x) * s;
                for (int j = 0; j < 4; j++) { float t = j / 4f, u = 1f - t; ring.Add(a * (u * u) + mid * (2f * u * t) + b * (t * t)); swing.Add(Mathf.Lerp(wa, wb, t)); }
            }
            return new Shape(ring, swing);
        }

        /// <summary>Cuts a ring into triangles, ear by ear.</summary>
        public static int[] Cut(Vector2[] p, int n)
        {
            float area = 0f;
            for (int i = 0; i < n; i++) { Vector2 a = p[i], b = p[(i + 1) % n]; area += a.x * b.y - b.x * a.y; }
            float side = area >= 0f ? 1f : -1f;
            var left = new List<int>(n);
            for (int i = 0; i < n; i++) left.Add(i);
            var tris = new List<int>((n - 2) * 3);
            float Turn(Vector2 a, Vector2 b, Vector2 c) => ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) * side;
            while (left.Count > 3)
            {
                int best = -1; float least = float.MinValue;
                for (int i = 0; i < left.Count; i++)
                {
                    int ia = left[(i + left.Count - 1) % left.Count], ib = left[i], ic = left[(i + 1) % left.Count];
                    Vector2 a = p[ia], b = p[ib], c = p[ic];
                    float turn = Turn(a, b, c);
                    if (turn <= 0f) { if (turn > least && best < 0) { least = turn; } continue; }
                    bool free = true;
                    foreach (int k in left)
                    {
                        if (k == ia || k == ib || k == ic) continue;
                        var q = p[k];
                        if (Turn(a, b, q) >= 0f && Turn(b, c, q) >= 0f && Turn(c, a, q) >= 0f && q != a && q != b && q != c) { free = false; break; }
                    }
                    if (free) { best = i; break; }
                }
                if (best < 0) best = 0; // a line that crosses itself: never mind
                int n0 = left.Count;
                tris.Add(left[(best + n0 - 1) % n0]); tris.Add(left[best]); tris.Add(left[(best + 1) % n0]);
                left.RemoveAt(best);
            }
            tris.Add(left[0]); tris.Add(left[1]); tris.Add(left[2]);
            return tris.ToArray();
        }
    }

    /// <summary>
    /// A sheet of paper: whatever is drawn on it ends up in one mesh, in the order it was drawn, y pointing down. Every part lies a hair
    /// above the one before. Shade and lines that must not leave their part lie at exactly its height, and are only let through where
    /// that height is what shows (see Splash.shader): that way a part can be cut out by its own outline in one go.
    /// </summary>
    public sealed class Sheet
    {
        /// <summary>From one dot to the next, on paper.</summary>
        public const float Grid = 10.08f;

        struct Xf { public float A, B, C, D, E, F; }

        public Vector3[] Verts = new Vector3[16384];
        public Color32[] Cols = new Color32[16384];
        public Vector3[] Dots = new Vector3[16384];
        public int Count;
        /// <summary>Corners of triangles: what lies on top of each other, and what is only seen inside its part.</summary>
        public int[] Solid = new int[49152], Inside = new int[16384];
        public int SolidCount, InsideCount;

        /// <summary>Where the dots start from: they go along with whoever they are on.</summary>
        public Vector2 From;
        public void Anchor(float x, float y) => From = At(new Vector2(x, y));
        /// <summary>How close together the dots are: less than 1 for whatever is small and has to read as a shade.</summary>
        public float Fine = 1f;

        /// <summary>How much of it is there still: less than 1 leaves only so many dots of everything.</summary>
        public float Left = 1f;

        readonly float top, step;
        float z;
        bool shut;
        readonly Stack<Xf> kept = new Stack<Xf>();
        Xf m;

        static readonly Dictionary<int, int[]> strips = new Dictionary<int, int[]>();
        Vector2[] w = new Vector2[512], ring = new Vector2[512];

        /// <param name="top">How far away it starts, and how much nearer it goes with each of so many parts.</param>
        public Sheet(float top, float deep, int parts) { this.top = top; step = deep / parts; Clear(); }

        public void Clear()
        {
            Left = Fine = 1f; edges = 0;
            Count = SolidCount = InsideCount = 0;
            z = top; shut = false; From = Vector2.zero;
            kept.Clear();
            m = new Xf { A = 1f, D = 1f };
        }

        // ---- where to, as on a canvas

        public void Save() => kept.Push(m);
        public void Restore() => m = kept.Pop();
        public void Move(float x, float y) { m.E += m.A * x + m.C * y; m.F += m.B * x + m.D * y; }
        public void Move(Vector2 v) => Move(v.x, v.y);
        public void Size(float x, float y) { m.A *= x; m.B *= x; m.C *= y; m.D *= y; }
        public void Turn(float degrees)
        {
            float c = Mathf.Cos(degrees * Mathf.Deg2Rad), s = Mathf.Sin(degrees * Mathf.Deg2Rad);
            Skew(c, s, -s, c);
        }
        public void Skew(float a, float b, float c, float d) => m = new Xf { A = m.A * a + m.C * b, B = m.B * a + m.D * b, C = m.A * c + m.C * d, D = m.B * c + m.D * d, E = m.E, F = m.F };
        Vector2 At(Vector2 p) => new Vector2(m.A * p.x + m.C * p.y + m.E, m.B * p.x + m.D * p.y + m.F);
        /// <summary>How much larger things are drawn just now.</summary>
        public float Much => Mathf.Sqrt(Mathf.Abs(m.A * m.D - m.B * m.C));

        // ---- the bare bones

        void Next() { z -= step; shut = false; }

        int Vert(Vector2 p, in Fill f)
        {
            if (Count == Verts.Length)
            {
                System.Array.Resize(ref Verts, Count * 2); System.Array.Resize(ref Cols, Count * 2); System.Array.Resize(ref Dots, Count * 2);
            }
            Verts[Count] = new Vector3(p.x, p.y, z);
            Cols[Count] = f.C;
            if (Left < 1f) Cols[Count].a = (byte)(254f * Mathf.Max(0f, Left));
            float grid = Grid * Fine;
            Dots[Count] = new Vector3((p.x - From.x) / grid, (p.y - From.y) / grid, f.Dots);
            return Count++;
        }

        void Tri(int a, int b, int c, bool inside)
        {
            if (edges > 0) { Cut(a, b, c, inside); return; }
            Put(a, b, c, inside);
        }

        // Only what is inside of this gets onto the page
        readonly Vector3[] edge = new Vector3[8];
        int edges;
        readonly Vector2[] p0 = new Vector2[16], p1 = new Vector2[16];

        /// <summary>From here on only what is inside of these corners is drawn: a panel. It must not have any dents.</summary>
        public void Clip(params Vector2[] corners)
        {
            edges = corners.Length;
            float area = 0f;
            for (int i = 0; i < edges; i++) { Vector2 a = At(corners[i]), b = At(corners[(i + 1) % edges]); area += a.x * b.y - b.x * a.y; }
            for (int i = 0; i < edges; i++)
            {
                Vector2 a = At(corners[i]), d = At(corners[(i + 1) % edges]) - a;
                if (area < 0f) d = -d;
                edge[i] = new Vector3(-d.y, d.x, d.y * a.x - d.x * a.y);
            }
        }
        public void Whole() => edges = 0;

        void Cut(int a, int b, int c, bool inside)
        {
            Vector2 va = Verts[a], vb = Verts[b], vc = Verts[c];
            bool all = true;
            for (int i = 0; i < edges; i++)
            {
                var e = edge[i];
                int outside = (e.x * va.x + e.y * va.y + e.z < 0f ? 1 : 0) + (e.x * vb.x + e.y * vb.y + e.z < 0f ? 1 : 0) + (e.x * vc.x + e.y * vc.y + e.z < 0f ? 1 : 0);
                if (outside == 3) return;
                if (outside > 0) all = false;
            }
            if (all) { Put(a, b, c, inside); return; }
            Vector2[] from = p0, to = p1;
            from[0] = va; from[1] = vb; from[2] = vc;
            int n = 3;
            for (int i = 0; i < edges && n > 0; i++)
            {
                var e = edge[i];
                int m = 0;
                for (int j = 0; j < n; j++)
                {
                    Vector2 p = from[j], q = from[(j + 1) % n];
                    float dp = e.x * p.x + e.y * p.y + e.z, dq = e.x * q.x + e.y * q.y + e.z;
                    if (dp >= 0f) to[m++] = p;
                    if (dp >= 0f != dq >= 0f) to[m++] = p + (q - p) * (dp / (dp - dq));
                }
                n = m;
                (from, to) = (to, from);
            }
            if (n < 3) return;
            // All of a part is filled the same way
            Vector3 dots = Dots[a]; var fill = new Fill(Cols[a], dots.z);
            int first = Count;
            for (int i = 0; i < n; i++) Vert(from[i], fill);
            for (int i = 1; i + 1 < n; i++) Put(first, first + i, first + i + 1, inside);
        }

        void Put(int a, int b, int c, bool inside)
        {
            if (inside)
            {
                if (InsideCount + 3 > Inside.Length) System.Array.Resize(ref Inside, Inside.Length * 2);
                Inside[InsideCount++] = a; Inside[InsideCount++] = b; Inside[InsideCount++] = c;
            }
            else
            {
                if (SolidCount + 3 > Solid.Length) System.Array.Resize(ref Solid, Solid.Length * 2);
                Solid[SolidCount++] = a; Solid[SolidCount++] = b; Solid[SolidCount++] = c;
            }
        }

        /// <summary>Something new that lies on top of everything so far.</summary>
        void Lay(bool inside) { if (!inside && shut) Next(); }

        void Room(int n) { if (w.Length < n) System.Array.Resize(ref w, n * 2); if (ring.Length < n) System.Array.Resize(ref ring, n * 2); }

        /// <summary>The triangles of a strip whose ring goes up one side and down the other, n points each.</summary>
        static int[] Strip(int n)
        {
            if (strips.TryGetValue(n, out var t)) return t;
            t = new int[(n - 1) * 6];
            for (int i = 0, k = 0; i + 1 < n; i++)
            {
                int a = i, b = i + 1, c = 2 * n - 2 - i, d = 2 * n - 1 - i;
                t[k++] = a; t[k++] = b; t[k++] = c; t[k++] = a; t[k++] = c; t[k++] = d;
            }
            return strips[n] = t;
        }

        // ---- plain shapes. inside: only where the last part shows

        /// <summary>Round and round from its first point: for anything without dents, or with a middle that sees all of it.</summary>
        public void Fan(Vector2[] p, int n, in Fill f, bool inside = false)
        {
            Lay(inside);
            int first = Vert(At(p[0]), f);
            for (int i = 1; i < n; i++) Vert(At(p[i]), f);
            for (int i = 1; i + 1 < n; i++) Tri(first, first + i, first + i + 1, inside);
        }

        /// <summary>Points around a middle.</summary>
        public void Star(Vector2 mid, Vector2[] p, int n, float size, in Fill f)
        {
            Lay(false);
            int c = Vert(At(mid), f);
            for (int i = 0; i < n; i++) Vert(At(mid + p[i] * size), f);
            for (int i = 0; i < n; i++) Tri(c, c + 1 + i, c + 1 + (i + 1) % n, false);
        }

        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, in Fill f, bool inside = false)
        {
            Lay(inside);
            int i = Vert(At(a), f); Vert(At(b), f); Vert(At(c), f); Vert(At(d), f);
            Tri(i, i + 1, i + 2, inside); Tri(i, i + 2, i + 3, inside);
        }

        public void Tri(Vector2 a, Vector2 b, Vector2 c, in Fill f, bool inside = false)
        {
            Lay(inside);
            int i = Vert(At(a), f); Vert(At(b), f); Vert(At(c), f);
            Tri(i, i + 1, i + 2, inside);
        }

        public void Box(float x, float y, float wide, float high, in Fill f, bool inside = false) => Quad(new Vector2(x, y), new Vector2(x + wide, y), new Vector2(x + wide, y + high), new Vector2(x, y + high), f, inside);

        /// <summary>A box whose dots grow or shrink from its upper edge to its lower one.</summary>
        public void Fade(float x, float y, float wide, float high, Fill upper, Fill lower, float grid)
        {
            Lay(false);
            float k = Grid / grid;
            int a = Vert(At(new Vector2(x, y)), upper); Vert(At(new Vector2(x + wide, y)), upper); Vert(At(new Vector2(x + wide, y + high)), lower); Vert(At(new Vector2(x, y + high)), lower);
            for (int i = a; i < Count; i++) { Dots[i].x *= k; Dots[i].y *= k; }
            Tri(a, a + 1, a + 2, false); Tri(a, a + 2, a + 3, false);
        }

        public void Oval(float x, float y, float rx, float ry, in Fill f, bool inside = false)
        {
            if (rx <= 0f || ry <= 0f) return;
            Lay(inside);
            int n = Mathf.Clamp((int)(Mathf.Max(rx, ry) * Much * 0.35f) + 10, 10, 60), first = Count;
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; Vert(At(new Vector2(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry)), f); }
            for (int i = 1; i + 1 < n; i++) Tri(first, first + i, first + i + 1, inside);
        }

        public void Fixed(Shape s, in Fill f, bool inside = false)
        {
            Lay(inside);
            int first = Count;
            foreach (var p in s.Ring) Vert(At(p), f);
            for (int i = 0; i < s.Tris.Length; i += 3) Tri(first + s.Tris[i], first + s.Tris[i + 1], first + s.Tris[i + 2], inside);
        }

        /// <summary>The same, laid onto a limb: x is how far along it, y how far across (see Limb.At).</summary>
        public void Fixed(Shape s, in Limb on, in Fill f, bool inside = true)
        {
            Lay(inside);
            int first = Count;
            foreach (var p in s.Ring) Vert(At(on.At(p)), f);
            for (int i = 0; i < s.Tris.Length; i += 3) Tri(first + s.Tris[i], first + s.Tris[i + 1], first + s.Tris[i + 2], inside);
        }

        /// <summary>From one side to the other, n points each.</summary>
        public void Band(Vector2[] a, Vector2[] b, int n, in Fill f, bool inside = false)
        {
            Lay(inside);
            int first = Count;
            for (int i = 0; i < n; i++) { Vert(At(a[i]), f); Vert(At(b[i]), f); }
            for (int i = 0; i + 1 < n; i++) { int q = first + i * 2; Tri(q, q + 2, q + 3, inside); Tri(q, q + 3, q + 1, inside); }
        }

        const int PenSteps = 9;
        readonly Vector2[] line = new Vector2[PenSteps + 1], pa = new Vector2[PenSteps + 1], pb = new Vector2[PenSteps + 1], few = new Vector2[8];

        /// <summary>A stroke of the pen: thin, thick, thin.</summary>
        public void Pen(Vector2 a, Vector2 b, Vector2 c, float wide, in Fill f, float tip = 0.35f, bool inside = true)
        {
            few[0] = a; few[1] = b; few[2] = c;
            Pen(few, 3, wide, f, tip, inside);
        }

        public void Pen(Vector2[] p, int count, float wide, in Fill f, float tip = 0.35f, bool inside = true)
        {
            int last = count - 1;
            for (int i = 0; i <= PenSteps; i++)
            {
                float t = i * last / (float)PenSteps;
                int j = Mathf.Min(last - 1, (int)t);
                float u = t - j;
                Vector2 a = p[Mathf.Max(0, j - 1)], b = p[j], c = p[j + 1], d = p[Mathf.Min(last, j + 2)];
                line[i] = (b * 2f + (c - a) * u + (a * 2f - b * 5f + c * 4f - d) * (u * u) + (b * 3f - a - c * 3f + d) * (u * u * u)) * 0.5f;
            }
            for (int i = 0; i <= PenSteps; i++)
            {
                Vector2 way = (line[Mathf.Min(PenSteps, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized;
                float s = i / (float)PenSteps, r = wide * 0.5f * Mathf.Min(1f, s / tip) * Mathf.Min(1f, (1f - s) / 0.5f);
                var off = new Vector2(-way.y, way.x) * r;
                pa[i] = line[i] + off; pb[i] = line[i] - off;
            }
            Band(pa, pb, PenSteps + 1, f, inside);
        }

        // ---- parts

        /// <summary>
        /// Something with an outline, light from the upper left and shade. sx, sy: how far the shade reaches in, line: how thick the
        /// outline is. The outline is a little heavier below and to the right.
        /// </summary>
        void Part(int n, int[] tris, int corners, in Pair pair, in Fill ink, float sx, float sy, float line)
        {
            float much = Much, area = 0f;
            for (int i = 0; i < n; i++) { Vector2 a = w[i], b = w[(i + 1) % n]; area += a.x * b.y - b.x * a.y; }
            if (line > 0f)
            {
                Next();
                float side = area > 0f ? 1f : -1f;
                int first = Count;
                Vector2 before = Vector2.zero;
                for (int i = n - 1; i >= 0 && before == Vector2.zero; i--) before = Out(w[i], w[(i + 1) % n], side);
                for (int i = 0; i < n; i++)
                {
                    Vector2 after = Out(w[i], w[(i + 1) % n], side);
                    if (after == Vector2.zero) after = before;
                    float d = 1f + before.x * after.x + before.y * after.y;
                    var way = (before + after).normalized;
                    if (way == Vector2.zero) way = after;
                    float far = Mathf.Min(2.4f, d > 0.05f ? Mathf.Sqrt(2f / d) : 2.4f) * line + Mathf.Max(0f, way.x * 1.1f + way.y * 1.7f);
                    Vert(w[i], ink); Vert(w[i] + way * (far * much), ink);
                    before = after;
                }
                for (int i = 0; i < n; i++) { int a = first + i * 2, b = first + (i + 1) % n * 2; Tri(a, b, b + 1, false); Tri(a, b + 1, a + 1, false); }
            }
            Next();
            Put(n, tris, corners, pair.Flat ? pair.Lit : pair.Shade, Vector2.zero, false);
            shut = true;
            if (!pair.Flat) Put(n, tris, corners, pair.Lit, new Vector2(-sx, -sy) * much, true);
        }

        static Vector2 Out(Vector2 a, Vector2 b, float side)
        {
            float x = b.x - a.x, y = b.y - a.y, l = Mathf.Sqrt(x * x + y * y);
            return l < 0.02f ? Vector2.zero : new Vector2(y / l * side, -x / l * side);
        }

        void Put(int n, int[] tris, int corners, in Fill f, Vector2 by, bool inside)
        {
            int first = Count;
            for (int i = 0; i < n; i++) Vert(w[i] + by, f);
            for (int i = 0; i < corners; i += 3) Tri(first + tris[i], first + tris[i + 1], first + tris[i + 2], inside);
        }

        public void Part(Shape s, in Pair pair, in Fill ink, float sx = 7f, float sy = 7f, float line = 2.6f, Vector2 swing = default)
        {
            int n = s.Ring.Length;
            Room(n);
            for (int i = 0; i < n; i++) w[i] = At(s.Swing != null ? s.Ring[i] - swing * s.Swing[i] : s.Ring[i]);
            Part(n, s.Tris, s.Tris.Length, pair, ink, sx, sy, line);
        }

        /// <summary>A part laid onto a limb: x is how far along it, y how far across (see Limb.At).</summary>
        public void Part(Shape s, in Limb on, in Pair pair, in Fill ink, float sx = 7f, float sy = 7f, float line = 2.6f)
        {
            int n = s.Ring.Length;
            Room(n);
            for (int i = 0; i < n; i++) w[i] = At(on.At(s.Ring[i]));
            Part(n, s.Tris, s.Tris.Length, pair, ink, sx, sy, line);
        }

        /// <summary>A strip from one side to the other, n points each.</summary>
        public void Part(Vector2[] a, Vector2[] b, int n, in Pair pair, in Fill ink, float sx = 7f, float sy = 7f, float line = 2.6f)
        {
            Room(n * 2);
            for (int i = 0; i < n; i++) { w[i] = At(a[i]); w[2 * n - 1 - i] = At(b[i]); }
            Part(n * 2, Strip(n), (n - 1) * 6, pair, ink, sx, sy, line);
        }

        // ---- letters

        /// <summary>One letter, its lower left corner at 0, 0, one high. line: how far its outline reaches, in the same measure; below nought: only the letter.</summary>
        public void Letter(Glyph g, in Fill f, float line)
        {
            Lay(false);
            if (line > 0f)
            {
                for (int c = 0, start = 0; c < g.Ends.Length; start = g.Ends[c++])
                {
                    int n = g.Ends[c] - start, first = Count;
                    if (n < 3) continue;
                    Vector2 before = Vector2.zero;
                    for (int i = n - 1; i >= 0 && before == Vector2.zero; i--) before = Out(g.Points[start + i], g.Points[start + (i + 1) % n], 1f);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 p = g.Points[start + i], after = Out(p, g.Points[start + (i + 1) % n], 1f);
                        if (after == Vector2.zero) after = before;
                        float d = 1f + before.x * after.x + before.y * after.y;
                        var way = (before + after).normalized;
                        if (way == Vector2.zero) way = after;
                        Vert(At(p), f); Vert(At(p + way * (Mathf.Min(1.8f, d > 0.05f ? Mathf.Sqrt(2f / d) : 1.8f) * line)), f);
                        before = after;
                    }
                    for (int i = 0; i < n; i++) { int a = first + i * 2, b = first + (i + 1) % n * 2; Tri(a, b, b + 1, false); Tri(a, b + 1, a + 1, false); }
                }
            }
            int at = Count;
            foreach (var p in g.Points) Vert(At(p), f);
            for (int i = 0; i < g.Tris.Length; i += 3) Tri(at + g.Tris[i], at + g.Tris[i + 1], at + g.Tris[i + 2], false);
        }

        /// <summary>A line of text. side: -1 starts at x, 0 has its middle there, 1 ends there. y is what the letters stand on. outline: how far each reaches, widest first.</summary>
        public void Text(string s, float x, float y, float size, int side, in Fill f, float wide = 0f, Fill round = default)
        {
            float all = Glyph.Wide(s) * size;
            x -= side < 0 ? 0f : side == 0 ? all / 2f : all;
            for (int pass = wide > 0f ? 0 : 1; pass < 2; pass++)
            {
                float at = x;
                foreach (char c in s)
                {
                    var g = Glyph.Of(c);
                    if (g == null) { at += size * 0.3f; continue; }
                    Save(); Move(at, y); Size(size, size);
                    if (pass == 0) Letter(g, round, wide / size); else Letter(g, f, 0f);
                    Restore();
                    at += g.Wide1 * size;
                }
            }
        }
    }

    /// <summary>A letter of the font the page is lettered in, already cut into triangles (Art/SplashPage/letters.py did that).</summary>
    public sealed class Glyph
    {
        public Vector2[] Points;
        public int[] Ends, Tris;
        /// <summary>How far on the next one starts.</summary>
        public float Wide1;

        static readonly Dictionary<char, Glyph> all = new Dictionary<char, Glyph>();
        public static bool Loaded => all.Count > 0;

        public static void Load(byte[] d)
        {
            if (Loaded || d == null) return;
            int at = 0;
            int Get() { int v = d[at] | d[at + 1] << 8; at += 2; return v; }
            float Signed() => (short)Get() / 1000f;
            for (int n = Get(); n > 0; n--)
            {
                char c = (char)Get();
                var g = new Glyph { Wide1 = Signed(), Points = new Vector2[Get()], Ends = new int[Get()], Tris = new int[Get()] };
                for (int i = 0; i < g.Ends.Length; i++) g.Ends[i] = Get();
                for (int i = 0; i < g.Points.Length; i++) { float x = Signed(); g.Points[i] = new Vector2(x, Signed()); }
                for (int i = 0; i < g.Tris.Length; i++) g.Tris[i] = Get();
                all[c] = g;
            }
        }

        public static Glyph Of(char c) => all.TryGetValue(c, out var g) ? g : null;
        public static float Wide(string s) { float w = 0f; foreach (char c in s) w += Of(c)?.Wide1 ?? 0.3f; return w; }
    }
}
