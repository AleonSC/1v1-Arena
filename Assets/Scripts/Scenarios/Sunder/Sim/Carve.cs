using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sunder.Sim
{
    /// <summary>One flat side of something solid, its corners clockwise as seen from outside.</summary>
    public sealed class Face
    {
        public Vector3[] Corners;
        public Vector3 Mid, Out;
        /// <summary>As the eye picks it. Heat: 0 stone, 0.5 stone with fire in its cracks, 1 fire itself.</summary>
        public Vector3 Color;
        public float Heat;
        /// <summary>Which of its sides are real edges, from each corner to the next. Null: all of them.</summary>
        public bool[] Edges;
        /// <summary>Only seen once the thing is in pieces.</summary>
        public bool Inner;
    }

    /// <summary>A solid without hollows: what there is to see of it, and what there is to run into.</summary>
    public sealed class Hull
    {
        public readonly List<Face> Faces = new List<Face>();
        /// <summary>The flats it is cut by: which way each faces, and how far out it is. Null: it is a rod, or nothing that stops anybody.</summary>
        public Vector4[] Flats;
        /// <summary>A round rod from A to B. Radius 0: there is none.</summary>
        public Vector3 A, B;
        public float Radius;
        /// <summary>It is hollow, like a link of a chain: it can't be cut up any further.</summary>
        public bool Whole;
        /// <summary>A ball that all of it is in.</summary>
        public Vector3 Mid;
        public float Reach;

        public bool Solid => Flats != null || Radius > 0f;

        internal Hull Measured()
        {
            if (Faces.Count == 0) { Mid = (A + B) * 0.5f; Reach = (B - A).magnitude * 0.5f + Radius; return this; }
            int n = 0;
            Mid = Vector3.zero; Reach = 0f;
            foreach (var f in Faces) foreach (var p in f.Corners) { Mid += p; n++; }
            Mid /= n;
            foreach (var f in Faces) foreach (var p in f.Corners) Reach = Mathf.Max(Reach, (p - Mid).magnitude);
            if (Radius > 0f) Reach = Mathf.Max(Reach, Mathf.Max((A - Mid).magnitude, (B - Mid).magnitude) + Radius);
            return this;
        }

        /// <summary>How far a spot is from it, and which way is out. Less than nought: inside.</summary>
        public float Away(Vector3 p, out Vector3 way)
        {
            way = Vector3.up;
            if (Flats == null)
            {
                Vector3 along = B - A, off = p - (A + along * Mathf.Clamp01(Vector3.Dot(p - A, along) / Mathf.Max(1e-6f, along.sqrMagnitude)));
                float far = off.magnitude;
                if (far > 1e-4f) way = off / far;
                return far - Radius;
            }
            float most = Worst(p, out way);
            if (most <= 0f) return most;
            // The nearest spot on it: back onto whichever flat it is furthest beyond, until it is beyond none.
            var q = p;
            for (int k = 0; k < 6; k++)
            {
                float by = Worst(q, out var n);
                if (by < 0.002f) break;
                q -= n * by;
            }
            float gap = (p - q).magnitude;
            if (gap > 1e-4f) way = (p - q) / gap;
            return gap;
        }

        float Worst(Vector3 p, out Vector3 n)
        {
            float most = float.MinValue; int at = 0;
            for (int i = 0; i < Flats.Length; i++)
            {
                var f = Flats[i];
                float by = f.x * p.x + f.y * p.y + f.z * p.z - f.w;
                if (by > most) { most = by; at = i; }
            }
            n = new Vector3(Flats[at].x, Flats[at].y, Flats[at].z);
            return most;
        }

        /// <summary>Where a line gets into it, if that is before `far`. One that starts inside doesn't count.</summary>
        internal bool Cut(Vector3 from, Vector3 way, float extra, ref float far, ref Vector3 n)
        {
            if (Flats == null) return CutRod(from, way, Radius + extra, ref far, ref n);
            float into = float.MinValue, out_ = far; int at = -1;
            for (int i = 0; i < Flats.Length; i++)
            {
                var f = Flats[i];
                float off = f.x * from.x + f.y * from.y + f.z * from.z - f.w - extra, by = f.x * way.x + f.y * way.y + f.z * way.z;
                if (Mathf.Abs(by) < 1e-7f) { if (off > 0f) return false; continue; }
                float t = -off / by;
                if (by < 0f) { if (t > into) { into = t; at = i; } } else if (t < out_) out_ = t;
                if (into > out_) return false;
            }
            if (at < 0 || into < 0f || into >= far) return false;
            far = into; n = new Vector3(Flats[at].x, Flats[at].y, Flats[at].z);
            return true;
        }

        bool CutRod(Vector3 from, Vector3 way, float r, ref float far, ref Vector3 n)
        {
            Vector3 ba = B - A, oa = from - A;
            float baba = Vector3.Dot(ba, ba), best = far;
            if (Away(from, out _) < r - Radius) return false;
            bool hit = false;
            if (baba > 1e-6f)
            {
                float bard = Vector3.Dot(ba, way), baoa = Vector3.Dot(ba, oa), rdoa = Vector3.Dot(way, oa), oaoa = Vector3.Dot(oa, oa);
                float a = baba - bard * bard, b = baba * rdoa - baoa * bard, c = baba * oaoa - baoa * baoa - r * r * baba, h = b * b - a * c;
                if (h >= 0f && a > 1e-6f)
                {
                    float t = (-b - Mathf.Sqrt(h)) / a, y = baoa + t * bard;
                    if (t >= 0f && t < best && y > 0f && y < baba) { best = t; hit = true; }
                }
            }
            for (int k = 0; k < 2; k++) // its round ends
            {
                var o = k == 0 ? oa : from - B;
                float b = Vector3.Dot(way, o), h = b * b - Vector3.Dot(o, o) + r * r;
                if (h < 0f) continue;
                float t = -b - Mathf.Sqrt(h);
                if (t >= 0f && t < best) { best = t; hit = true; }
            }
            if (!hit) return false;
            far = best;
            Away(from + way * best, out n);
            return true;
        }

        /// <summary>In pieces no bigger than so much across, more or less.</summary>
        public List<Hull> Broken(float size, System.Random luck)
        {
            var done = new List<Hull>();
            void Cut(Hull h, int deep)
            {
                if (deep == 0 || h.Reach < size || h.Whole) { done.Add(h); return; }
                float Any() => (float)luck.NextDouble() * 2f - 1f;
                // Across the way it is longest, more or less.
                var longest = Vector3.zero;
                foreach (var f in h.Faces) foreach (var p in f.Corners) if ((p - h.Mid).sqrMagnitude > longest.sqrMagnitude) longest = p - h.Mid;
                var n = (longest.normalized + new Vector3(Any(), Any(), Any()) * 0.45f).normalized;
                float d = Vector3.Dot(n, h.Mid + longest * (0.25f * Any()));
                Hull a = h.Side(n, d), b = h.Side(-n, -d);
                if (a == null || b == null) { done.Add(h); return; }
                Cut(a, deep - 1); Cut(b, deep - 1);
            }
            if (Faces.Count > 0) Cut(this, 4);
            return done;
        }

        /// <summary>What is left of it on this side of a flat.</summary>
        Hull Side(Vector3 n, float d)
        {
            var h = new Hull();
            var rim = new List<Vector3>();
            foreach (var f in Faces)
            {
                var kept = Carve.Clip(f.Corners, n, d, rim);
                if (kept.Length > 2) h.Faces.Add(Carve.Flat(kept, f.Color, f.Heat, f.Inner));
            }
            var cap = Carve.Ring(rim, n);
            if (h.Faces.Count < 3 || cap == null) return null;
            h.Faces.Add(Carve.Flat(cap, Faces[0].Color * 0.72f, Faces[0].Heat, false));
            return h.Measured();
        }
    }

    /// <summary>One thing in a stage: a boulder, a rib, a cluster of crystals. It stands or breaks as a whole.</summary>
    public sealed class Piece
    {
        public string Name;
        public bool Breaks;
        public readonly List<Hull> Hulls = new List<Hull>();
        public Vector3 Mid;
        public float Reach;
    }

    /// <summary>
    /// Cuts the stages out of nothing: boulders, splinters, crystals, blocks, ribs and chains, all with flat sides. The same numbers
    /// always make the same thing, so both machines of an online fight have the same stones without sending any.
    /// </summary>
    public sealed class Carve
    {
        public const float Turn = 6.28318f;

        uint seed;
        readonly float lift;
        Piece here;
        public readonly List<Piece> Pieces = new List<Piece>();
        /// <summary>Crumbs that only hang there, for depth. Nobody gets that far, or minds.</summary>
        public readonly List<Hull> Dust = new List<Hull>();
        bool dusty;

        /// <param name="lift">Added to every height.</param>
        public Carve(int seed, float lift) { this.seed = (uint)seed; this.lift = lift; }

        // ---- luck and directions

        public float Luck() { seed = seed * 1664525u + 1013904223u; return (float)(seed / 4294967296.0); }
        public float Span(float a, float b) => a + (b - a) * Luck();

        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public static Vector3 Unit(Vector3 v) => v / Mathf.Max(1e-9f, v.magnitude);

        /// <summary>A way across, one up and the way itself.</summary>
        public static void Frame(Vector3 way, out Vector3 x, out Vector3 y, out Vector3 z)
        {
            z = Unit(way);
            x = Unit(Vector3.Cross(Mathf.Abs(z.y) > 0.9f ? Vector3.right : Vector3.up, z));
            y = Vector3.Cross(z, x);
        }

        static Vector3[] Axes(Vector3 up, float spin)
        {
            Frame(up, out var x, out var y, out var z);
            float c = Mathf.Cos(spin), s = Mathf.Sin(spin);
            return new[] { x * c + y * s, z, y * c - x * s };
        }

        // ---- putting it together

        /// <summary>What comes next is one thing.</summary>
        public void Begin(string name, bool breaks = false) { here = new Piece { Name = name, Breaks = breaks }; Pieces.Add(here); dusty = false; }

        void Add(Hull h)
        {
            h.Measured();
            if (dusty) Dust.Add(h); else here.Hulls.Add(h);
        }

        internal static Face Flat(Vector3[] p, Vector3 color, float heat, bool inner, bool[] edges = null)
        {
            Vector3 mid = Vector3.zero, n = Vector3.zero;
            foreach (var q in p) mid += q;
            mid /= p.Length;
            for (int i = 0; i < p.Length; i++) n += Vector3.Cross(p[i] - mid, p[(i + 1) % p.Length] - mid);
            return new Face { Corners = p, Mid = mid, Out = Unit(n), Color = color, Heat = heat, Inner = inner, Edges = edges };
        }

        /// <summary>from: a spot inside, so that it looks outwards.</summary>
        Face Side(Vector3[] p, Vector3 color, float heat, bool[] edges, Vector3 from, bool inner = false)
        {
            for (int i = 0; i < p.Length; i++) p[i].y += lift;
            from.y += lift;
            var f = Flat(p, color, heat, inner, edges);
            if (Vector3.Dot(f.Out, f.Mid - from) >= 0f) return f;
            Array.Reverse(p);
            if (edges != null) { Array.Reverse(edges, 0, edges.Length - 1); }
            return Flat(p, color, heat, inner, edges);
        }

        /// <summary>What is left of a flat on this side of another one. rim: where the two meet.</summary>
        internal static Vector3[] Clip(Vector3[] f, Vector3 n, float d, List<Vector3> rim)
        {
            var kept = new List<Vector3>(f.Length + 1);
            for (int i = 0; i < f.Length; i++)
            {
                Vector3 a = f[i], b = f[(i + 1) % f.Length];
                float da = Vector3.Dot(a, n) - d, db = Vector3.Dot(b, n) - d;
                if (da <= 0f) kept.Add(a);
                if (da * db >= 0f) continue;
                var m = a + (b - a) * (da / (da - db));
                kept.Add(m); rim.Add(m);
            }
            return kept.ToArray();
        }

        /// <summary>The new flat where something was cut: its corners in order, or null if there isn't one.</summary>
        internal static Vector3[] Ring(List<Vector3> rim, Vector3 n)
        {
            if (rim.Count < 3) return null;
            var c = Vector3.zero;
            foreach (var p in rim) c += p;
            c /= rim.Count;
            Frame(n, out var x, out var y, out _);
            float At(Vector3 p) => Mathf.Atan2(Vector3.Dot(p - c, y), Vector3.Dot(p - c, x));
            rim.Sort((a, b) => At(a).CompareTo(At(b)));
            var ring = new List<Vector3>();
            for (int i = 0; i < rim.Count; i++) if ((rim[i] - rim[(i + 1) % rim.Count]).magnitude > 1e-4f) ring.Add(rim[i]);
            return ring.Count < 3 ? null : ring.ToArray();
        }

        struct Cutting { public Vector3 N; public float D; public Cutting(Vector3 n, float d) { N = n; D = d; } }

        /// <summary>A box cut by flats; then stretched, turned and put in its place.</summary>
        void Cut(List<Cutting> cuts, Vector3 at, Vector3 size, Vector3[] axes, Func<Vector3, (Vector3 Color, float Heat)> paint)
        {
            const float s = 1.6f;
            var sides = new List<Vector3[]>();
            for (int a = 0; a < 3; a++)
                for (int q = -1; q <= 1; q += 2)
                {
                    Vector3 P(float u, float v) { var o = Vector3.zero; o[a] = q * s; o[(a + 1) % 3] = u * s; o[(a + 2) % 3] = v * s; return o; }
                    sides.Add(q > 0 ? new[] { P(-1, -1), P(1, -1), P(1, 1), P(-1, 1) } : new[] { P(-1, 1), P(1, 1), P(1, -1), P(-1, -1) });
                }
            foreach (var c in cuts)
            {
                var next = new List<Vector3[]>(); var rim = new List<Vector3>();
                foreach (var f in sides) { var kept = Clip(f, c.N, c.D, rim); if (kept.Length > 2) next.Add(kept); }
                var ring = Ring(rim, c.N);
                if (ring != null) next.Add(ring);
                sides = next;
            }
            Vector3 Put(Vector3 p) => at + axes[0] * (p.x * size.x) + axes[1] * (p.y * size.y) + axes[2] * (p.z * size.z);
            var h = new Hull();
            foreach (var f in sides)
            {
                var n = Vector3.zero;
                for (int i = 0; i < f.Length; i++) n += Vector3.Cross(f[i] - f[0], f[(i + 1) % f.Length] - f[0]);
                var (color, heat) = paint(Unit(n));
                float v = 0.88f + 0.2f * Luck();
                h.Faces.Add(Side(Array.ConvertAll(f, Put), color * v, heat, null, at));
            }
            h.Flats = new Vector4[h.Faces.Count];
            for (int i = 0; i < h.Flats.Length; i++) { var f = h.Faces[i]; h.Flats[i] = new Vector4(f.Out.x, f.Out.y, f.Out.z, Vector3.Dot(f.Out, f.Mid)); }
            Add(h);
        }

        // ---- the shapes

        /// <summary>A boulder. flat: cut level on top, where it has the colour `top`. taper: runs to a point below. under: the heat of its underside.</summary>
        public void Rock(Vector3 at, Vector3 size, Vector3 color, bool flat = false, Vector3? top = null, float taper = 0.35f, Vector3? lean = null, int flats = 16, float under = 0f)
        {
            var cuts = new List<Cutting>();
            for (int i = 0; i < flats; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / flats, a = i * 2.39996f + Luck() * 0.8f, q = Mathf.Sqrt(1f - y * y);
                var n = Unit(V(Mathf.Cos(a) * q, y + (flat && y < 0.2f ? taper * -0.9f : 0f), Mathf.Sin(a) * q));
                cuts.Add(new Cutting(n, flat && y < 0f ? 0.62f + 0.25f * Luck() : 0.80f + 0.22f * Luck()));
            }
            if (flat)
            {
                cuts.Add(new Cutting(Vector3.up, 0.22f));
                for (int i = 0; i < 4; i++) { float a = Luck() * Turn; cuts.Add(new Cutting(Unit(V(Mathf.Cos(a) * 0.35f, 1f, Mathf.Sin(a) * 0.35f)), 0.42f + 0.1f * Luck())); }
            }
            Cut(cuts, at, size, Axes(lean ?? Vector3.up, Luck() * Turn), n => (flat && n.y > 0.9f && top.HasValue ? top.Value : color, n.y < -0.25f ? under : 0f));
        }

        /// <summary>A splinter from a to b, thickest a third of the way along.</summary>
        public void Shard(Vector3 a, Vector3 b, float wide, Vector3 color, float heat = 0f)
        {
            const int flats = 7;
            var d = b - a;
            var cuts = new List<Cutting>();
            for (int i = 0; i < flats; i++)
            {
                float t = (i + Luck() * 0.6f) / flats * Turn;
                float y = 0.20f + 0.1f * Luck(), far = 0.62f + 0.18f * Luck(), y2 = -0.75f - 0.5f * Luck(), far2 = 0.78f + 0.15f * Luck();
                cuts.Add(new Cutting(Unit(V(Mathf.Cos(t), y, Mathf.Sin(t))), far));
                cuts.Add(new Cutting(Unit(V(Mathf.Cos(t + 0.4f), y2, Mathf.Sin(t + 0.4f))), far2));
            }
            Cut(cuts, a + d * 0.36f, V(wide, d.magnitude * 0.42f, wide), Axes(d, Luck() * Turn), n => (color, heat));
        }

        /// <summary>A six-sided crystal that ends in a point.</summary>
        public void Crystal(Vector3 a, Vector3 d, float length, float wide, Vector3 color)
        {
            var cuts = new List<Cutting>();
            float t0 = Luck(), half = length * 0.5f;
            for (int i = 0; i < 6; i++)
            {
                float t = t0 + i / 6f * Turn;
                cuts.Add(new Cutting(V(Mathf.Cos(t), 0f, Mathf.Sin(t)), 0.70f + 0.20f * Luck()));
                var n = Unit(V(Mathf.Cos(t) * half, wide * (1.3f + 0.8f * Luck()), Mathf.Sin(t) * half));
                cuts.Add(new Cutting(n, wide / Mathf.Sqrt(half * half + wide * wide * 2.56f) * (1.25f + 0.25f * Luck())));
            }
            cuts.Add(new Cutting(Vector3.down, 1f));
            Cut(cuts, a + Unit(d) * half, V(wide, half, wide), Axes(d, 0f), n => (color, 0f));
        }

        /// <summary>A hewn block with some of its corners knocked off.</summary>
        public void Block(Vector3 at, Vector3 half, Vector3[] axes, Vector3 color, float chip = 0.1f, float heat = 0f)
        {
            var cuts = new List<Cutting>();
            for (int a = 0; a < 3; a++) for (int q = 1; q >= -1; q -= 2) { var n = Vector3.zero; n[a] = q; cuts.Add(new Cutting(n, 1f)); }
            for (int i = 0; i < 5; i++)
            {
                float One() { float v = Luck() - 0.5f; return Mathf.Sign(v) * (0.5f + Mathf.Abs(v)); }
                float x = One(), y = One(), z = One();
                var n = Unit(V(x, y, z));
                cuts.Add(new Cutting(n, Mathf.Abs(n.x) + Mathf.Abs(n.y) + Mathf.Abs(n.z) - chip * (1f + 3f * Luck())));
            }
            Cut(cuts, at, half, axes, n => (color, heat));
        }

        /// <summary>A bent rod along these points, `sides` flats round it. rings: each length of it is set off from the next.</summary>
        public void Tube(List<Vector3> at, Func<int, float> radius, int sides, Vector3 color, float flatX = 1f, float flatY = 1f, bool closed = false, bool rings = false, bool solid = true)
        {
            int n = at.Count, last = closed ? n : n - 1;
            var round = new Vector3[n][];
            Vector3 Way(int i) => Unit(at[closed ? (i + 1) % n : Mathf.Min(n - 1, i + 1)] - at[closed ? (i + n - 1) % n : Mathf.Max(0, i - 1)]);
            Frame(Way(0), out var x, out _, out _);
            for (int i = 0; i < n; i++)
            {
                var t = Way(i);
                x = Unit(x - t * Vector3.Dot(x, t));
                var y = Vector3.Cross(t, x);
                round[i] = new Vector3[sides];
                for (int k = 0; k < sides; k++) { float a = (k + 0.5f) / sides * Turn; round[i][k] = at[i] + x * (Mathf.Cos(a) * radius(i) * flatX) + y * (Mathf.Sin(a) * radius(i) * flatY); }
            }
            bool along = sides < 7;
            var whole = new Hull { Whole = true };
            for (int i = 0; i < last; i++)
            {
                int j = (i + 1) % n;
                var h = closed ? whole : new Hull();
                var mid = (at[i] + at[j]) * 0.5f;
                for (int k = 0; k < sides; k++) { int m = (k + 1) % sides; h.Faces.Add(Side(new[] { round[i][k], round[i][m], round[j][m], round[j][k] }, color * (0.94f + 0.1f * Luck()), 0f, new[] { rings, along, rings, along }, mid)); }
                if (closed) continue;
                h.Faces.Add(Side((Vector3[])round[i].Clone(), color * 0.8f, 0f, null, mid, i > 0)); h.Faces.Add(Side((Vector3[])round[j].Clone(), color * 0.8f, 0f, null, mid, i < last - 1));
                if (solid) { h.A = at[i] + Vector3.up * lift; h.B = at[j] + Vector3.up * lift; h.Radius = (radius(i) + radius(j)) * 0.25f * (flatX + flatY); }
                Add(h);
            }
            if (closed) Add(whole);
        }

        /// <summary>A length of chain that sags in the middle, its links turned a quarter each time.</summary>
        public void Chain(Vector3 a, Vector3 b, float size, Vector3 color, float sag)
        {
            int n = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / (size * 2.15f)));
            Vector3 On(float u) => a + (b - a) * u + Vector3.down * (sag * 4f * u * (1f - u));
            for (int i = 0; i < n; i++)
            {
                Vector3 p = On((i + 0.5f) / n), d = Unit(On((i + 1f) / n) - On(i / (float)n));
                Frame(d, out var x, out var y, out _);
                var q = i % 2 == 1 ? x : y;
                var w = new List<Vector3>();
                for (int k = 0; k < 14; k++)
                {
                    float t = k / 14f * Turn, c = Mathf.Cos(t), s = Mathf.Sin(t);
                    w.Add(p + d * (c * size * 0.55f + Mathf.Sign(c) * size * 0.85f * Mathf.Min(1f, Mathf.Abs(c) * 3f)) + q * (s * size * 0.78f));
                }
                Tube(w, k => size * 0.25f, 4, color, closed: true);
                Add(new Hull { A = On(i / (float)n) + Vector3.up * lift, B = On((i + 1f) / n) + Vector3.up * lift, Radius = size * 0.7f });
            }
        }

        /// <summary>Something round that is drawn in another way: only there to run into.</summary>
        public void Ball(Vector3 at, float radius) => Add(new Hull { A = at + Vector3.up * lift, B = at + Vector3.up * lift, Radius = radius });

        /// <summary>A belt of small stuff. where: a spot, and how many times as big as the others it is there.</summary>
        public void Crumbs(int n, Vector3 color, Func<(Vector3 At, float Size)> where, float low, float high)
        {
            dusty = true;
            for (int i = 0; i < n; i++)
            {
                var (at, k) = where();
                float s = Span(low, high) * k, x = s * Span(0.6f, 1.6f), y = s * Span(0.5f, 1.1f), z = s * Span(0.6f, 1.6f), lx = Luck() - 0.5f, ly = Luck() - 0.5f, lz = Luck() - 0.5f;
                Rock(at, V(x, y, z), color, lean: V(lx, ly, lz), flats: 8);
            }
        }

        /// <summary>Small crystals instead.</summary>
        public void Splinters(int n, Vector3[] colors, Func<(Vector3 At, float Size)> where)
        {
            dusty = true;
            for (int i = 0; i < n; i++)
            {
                var at = where().At;
                float l = Span(0.6f, 3.4f), x = Luck() - 0.5f, y = Luck() - 0.5f, z = Luck() - 0.5f;
                Crystal(at, V(x, y, z), l, l * 0.2f, colors[i % colors.Length]);
            }
        }

        /// <summary>Somewhere between two circles and two heights. Further out things are bigger.</summary>
        public Func<(Vector3, float)> Around(float near, float far, float low, float high) => () =>
        {
            float a = Luck() * Turn, d = near + (far - near) * Mathf.Sqrt(Luck());
            return (V(Mathf.Cos(a) * d, low + (high - low) * Luck(), Mathf.Sin(a) * d), 1f + Mathf.Max(0f, d - 60f) * 0.02f);
        };
    }
}
