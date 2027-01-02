using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Standing.Sim
{
    /// <summary>Something solid: a box along the axes.</summary>
    public sealed class Solid
    {
        public Vector3 Min, Max;
        /// <summary>The end of the world. It can't be seen.</summary>
        public bool Edge;
    }

    /// <summary>Something to draw. What the numbers mean depends on the kind: see Street.</summary>
    public sealed class Look
    {
        public string Kind, Mat, Model;
        public Vector3 Min, Max;
        /// <summary>Along x, or along z.</summary>
        public bool AlongX;
        public float At, A, B, Thick;
        public Vector3 Spot;
        /// <summary>Half of everything is turned round.</summary>
        public bool Turned;
        public float Turn, Size = 1f, High, Wide, Long;
        public bool Side;
        public uint Color;
    }

    /// <summary>
    /// The street: what is solid, and what to draw there. Everything but the tank stands there twice, turned half a circle, so both
    /// ends are equal. Player 0 starts at the end where z is below 0.
    /// </summary>
    public static class Street
    {
        public const float HalfWide = 24f, HalfLong = 30f;
        public static readonly List<Solid> Solids = new List<Solid>();
        public static readonly List<Look> Looks = new List<Look>();
        public static readonly Vector2[][] Spawns = new Vector2[2][];

        // ---------------------------------------------------------------- what stands where

        static float half; // 1 or -1

        static Solid Put(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            float a = half * x0, b = half * x1, c = -half * z0, d = -half * z1;
            var s = new Solid { Min = new Vector3(Mathf.Min(a, b), y0, Mathf.Min(c, d)), Max = new Vector3(Mathf.Max(a, b), y1, Mathf.Max(c, d)) };
            Solids.Add(s);
            return s;
        }

        static void Box(float x0, float y0, float z0, float x1, float y1, float z1, string mat, uint color)
        {
            var s = Put(x0, y0, z0, x1, y1, z1);
            Looks.Add(new Look { Kind = "box", Min = s.Min, Max = s.Max, Mat = mat, Color = color });
        }

        static Look Prop(string kind, float x, float z)
        {
            var l = new Look { Kind = kind, Spot = new Vector3(half * x, 0f, -half * z), Turned = half < 0f };
            Looks.Add(l);
            return l;
        }

        /// <summary>A wall along an axis, from a to b. Holes are from, to, bottom and top.</summary>
        static void Wall(bool x, float at, float a, float b, float y0, float y1, uint color, string mat, params float[][] holes)
        {
            const float t = 0.36f;
            void Piece(float u, float v, float p, float q)
            {
                if (v - u < 0.01f || q - p < 0.01f) return;
                if (x) Box(u, p, at - t / 2f, v, q, at + t / 2f, mat, color); else Box(at - t / 2f, p, u, at + t / 2f, q, v, mat, color);
            }
            var cuts = new[] { a, b }.Concat(holes.SelectMany(h => new[] { h[0], h[1] })).Distinct().Where(v => v >= a && v <= b).OrderBy(v => v).ToArray();
            float from = float.NaN, to = 0f;
            void Flush() { if (!float.IsNaN(from)) { Piece(from, to, y0, y1); from = float.NaN; } }
            for (int i = 0; i + 1 < cuts.Length; i++)
            {
                float u = cuts[i], v = cuts[i + 1];
                var here = holes.Where(h => h[0] <= u && h[1] >= v).OrderBy(h => h[2]).ToArray();
                if (here.Length == 0) { if (float.IsNaN(from)) from = u; to = v; continue; }
                Flush();
                float y = y0;
                foreach (var h in here) { Piece(u, v, y, h[2]); y = h[3]; }
                Piece(u, v, y, y1);
            }
            Flush();
            Look Line(string kind, float p, float q)
            {
                float k = x ? half : -half;
                return new Look { Kind = kind, AlongX = x, At = (x ? -half : half) * at, A = Mathf.Min(p * k, q * k), B = Mathf.Max(p * k, q * k), Thick = t, Color = color, Mat = mat };
            }
            foreach (var h in holes)
                if (h[2] > y0 + 0.1f && h[3] <= y1) { var f = Line("frame", h[0], h[1]); f.Min.y = h[2]; f.Max.y = h[3]; Looks.Add(f); }
            var jag = Line("jag", a, b);
            jag.Max.y = y1;
            Looks.Add(jag);
        }

        static float[] H(float a, float b, float low, float high) => new[] { a, b, low, high };

        static void Half()
        {
            const uint c = 0xc7a27e, d = 0x8f9a94;
            const string plaster = "plaster", brick = "brick", concrete = "concrete";
            // A ruin with two floors, on the left
            const float X0 = -22f, X1 = -12f, Z0 = 5f, Z1 = 16f;
            Wall(false, X1, Z0, Z1, 0f, 3f, c, plaster, H(6.2f, 7.8f, 1f, 2.35f), H(9.2f, 10.8f, 0f, 2.4f), H(12.4f, 14.2f, 1f, 2.35f));
            Wall(false, X1, Z0, 9f, 3f, 5.9f, c, plaster, H(6.2f, 7.8f, 4.25f, 5.5f)); Wall(false, X1, 9f, 12f, 3f, 4.2f, c, brick); Wall(false, X1, 12f, Z1, 3f, 5.2f, c, plaster, H(12.8f, 14.4f, 4.25f, 5.2f));
            Wall(true, Z0, X0, X1, 0f, 3f, c, plaster, H(-20.4f, -18.8f, 1f, 2.35f), H(-16f, -14.4f, 0f, 2.4f)); Wall(true, Z0, X0, -17f, 3f, 5.9f, c, plaster, H(-20.4f, -18.8f, 4.25f, 5.5f)); Wall(true, Z0, -17f, X1, 3f, 3.9f, c, brick);
            Wall(true, Z1, X0, X1, 0f, 3f, c, plaster, H(-19f, -17.4f, 0f, 2.4f), H(-15.6f, -14f, 1f, 2.35f)); Wall(true, Z1, X0, -16f, 3f, 6.4f, c, plaster, H(-20.2f, -18.6f, 4.25f, 5.5f));
            Wall(false, X0, Z0, Z1, 0f, 6.4f, c, brick);
            for (int i = 0; i < 8; i++) Box(-21.8f, 0f, 8f + i * 0.65f, -19.9f, 0.4f * (i + 1), 8.65f + i * 0.65f, concrete, 0x8f8a80);
            Box(-19.7f, 3f, 5.2f, -12.2f, 3.22f, 15.8f, concrete, 0x9a9184); Box(-21.8f, 3f, 5.2f, -19.7f, 3.22f, 7.9f, concrete, 0x9a9184); Box(-21.8f, 3f, 13.2f, -19.7f, 3.22f, 15.8f, concrete, 0x9a9184);
            Box(-14.6f, 0f, 7.4f, -13.2f, 0.8f, 8.6f, "wood", 0x7b5a3c);
            // A shop with one floor, on the right. Its roof is a perch
            Wall(false, 11f, 9f, 19f, 0f, 3f, d, plaster, H(10.2f, 13.4f, 0.95f, 2.35f), H(15.4f, 17f, 0f, 2.4f)); Wall(true, 9f, 11f, 20f, 0f, 3f, d, plaster, H(13f, 14.6f, 0f, 2.4f), H(16.6f, 18.4f, 1f, 2.35f));
            Wall(true, 19f, 11f, 20f, 0f, 3f, d, plaster, H(14f, 15.6f, 1f, 2.35f), H(17f, 18.6f, 0f, 2.4f)); Wall(false, 20f, 9f, 19f, 0f, 3f, d, brick, H(12.6f, 14.2f, 1f, 2.35f));
            Box(10.8f, 3f, 8.8f, 20.2f, 3.2f, 14.2f, concrete, 0x8c8b84); Box(10.8f, 3f, 14.2f, 16f, 3.2f, 19.2f, concrete, 0x8c8b84); Wall(false, 11f, 9f, 14f, 3.2f, 4.1f, d, plaster);
            Box(13f, 0f, 11.4f, 17f, 0.95f, 12.1f, "wood", 0x6d4c33);
            // Beside the shop: a way up
            void Crate(float x, float z, float size, float high) { Put(x - size / 2f, 0f, z - size / 2f, x + size / 2f, high, z + size / 2f); var l = Prop("crate", x, z); l.Size = size; l.High = high; }
            Crate(21.4f, 15.3f, 1.4f, 1.25f); Crate(21.4f, 16.7f, 1.4f, 2.1f);
            // The street
            Put(-8.1f, 0f, 0.4f, -5.6f, 2.6f, 6.5f); var box = Prop("container", -6.85f, 3.45f); box.Wide = 2.5f; box.High = 2.6f; box.Long = 6.1f;
            Crate(-7f, 7.4f, 1.4f, 1.2f);
            Put(4.15f, 0f, 9.95f, 6.45f, 2.6f, 19.05f); Prop("bus", 5.3f, 14.5f);
            Put(-4.4f, 0f, 9f, -0.6f, 1.05f, 9.75f); Prop("sandbags", -2.5f, 9.375f).Wide = 3.8f;
            Put(-5.2f, 0f, 14f, -3.3f, 0.9f, 18.2f); Put(-5.05f, 0.9f, 14.9f, -3.45f, 1.42f, 17.1f); Prop("car", -4.25f, 16.1f);
            Put(0f, 0f, 13.6f, 2.6f, 0.95f, 14.2f); Prop("barrier", 1.3f, 13.9f).Wide = 2.6f;
            Put(-9.6f, 0f, 18.6f, -9f, 0.95f, 21.2f); var side = Prop("barrier", -9.3f, 19.9f); side.Wide = 2.6f; side.Side = true;
            Wall(true, 6.4f, 0.8f, 5.4f, 0f, 2.7f, 0xb9826a, brick, H(2.2f, 3.8f, 1f, 2.2f));
            Wall(true, 23.6f, -7f, -1.6f, 0f, 2.4f, 0xb9826a, brick, H(-5.2f, -3.6f, 1f, 2.05f));
            Put(3f, 0f, 22.6f, 7f, 1.05f, 23.35f); Prop("sandbags", 5f, 22.975f).Wide = 4f;
            Crate(12.2f, 23.4f, 1.6f, 1.3f); Crate(-14.2f, 21.4f, 1.6f, 1.3f);
            // Heaps of rubble that can be run over
            foreach (var v in new[] { new Vector3(-17f, 0f, 2.4f), new Vector3(14.5f, 4f, 1.9f) })
            {
                for (int i = 0; i < 3; i++) { float q = v.z - i * 0.7f; Put(v.x - q, 0f, v.y - q * 0.8f, v.x + q, 0.4f * (i + 1), v.y + q * 0.8f); }
                Prop("heap", v.x, v.y).Size = v.z;
            }
            Prop("hedgehog", -1.6f, 20.6f); Put(-2.2f, 0f, 20f, -1f, 1.1f, 21.2f); Prop("hedgehog", 9f, 3.4f); Put(8.4f, 0f, 2.8f, 9.6f, 1.1f, 4f);
            Prop("lamp", 9.2f, 21f); Prop("lamp", -10.6f, 11.5f).Side = true;
            void Thing(float x, float z, string model, float size, float turn) { var l = Prop("thing", x, z); l.Model = model; l.Size = size; l.Turn = turn; }
            Thing(-10.4f, 3.4f, "trash", 1f, 0.4f); Thing(10f, 16.6f, "trash", 0.9f, 2f); Thing(2.9f, 26.6f, "tyres", 1f, 1f); Thing(-11.2f, 24.4f, "barrel", 1f, 0f); Thing(-10.5f, 24.9f, "barrel", 1f, 1f); Thing(7.4f, 20.4f, "barrel", 1f, 0f);
            Thing(-19.4f, 19f, "rubble", 0.8f, 1f); Thing(9.9f, 8.2f, "bits", 1.2f, 0f); Thing(-1f, 6.9f, "bits", 1.3f, 2f); Thing(-11.2f, 8.3f, "bits", 1.5f, 1f); Thing(2f, 18f, "bits", 1.1f, 4f); Thing(19f, 24f, "rubble", 0.9f, 3f);
            Thing(-6.6f, 20f, "bits", 1.4f, 2.4f); Thing(17.6f, 6.2f, "bits", 1.6f, 0.4f); Thing(-22.6f, 24f, "tree", 1f, 0f); Thing(22.6f, 8f, "tree", 0.9f, 2f);
            void Stands(float x, float z, float w, float l, float h) => Put(x - w / 2f, 0f, z - l / 2f, x + w / 2f, h, z + l / 2f);
            Stands(-11.2f, 24.4f, 0.6f, 0.6f, 0.88f); Stands(-10.5f, 24.9f, 0.6f, 0.6f, 0.88f); Stands(7.4f, 20.4f, 0.6f, 0.6f, 0.88f); Stands(-22.6f, 24f, 0.4f, 0.4f, 3f); Stands(22.6f, 8f, 0.4f, 0.4f, 3f); Stands(-19.4f, 19f, 1.8f, 1.8f, 0.8f); Stands(19f, 24f, 2f, 2f, 0.8f);
            Prop("wire", -19f, 26.6f); Prop("wire", 16.5f, 27.6f);
            Prop("fire", -4.2f, 17.4f).Spot.y = 0.9f; Prop("fire", 5.4f, 11f).Spot.y = 2.6f;
        }

        static readonly Solid[][] cells;
        const int Side = 16; // squares of 2 m, from -32 to 32

        static Street()
        {
            half = 1f; Half();
            half = -1f; Half();
            half = 1f;
            Put(-1.8f, 0f, -3.4f, 1.8f, 1.35f, 3.4f); Put(-1.25f, 1.35f, -1.4f, 1.25f, 2.15f, 1.5f); Prop("tank", 0f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                Solids.Add(new Solid { Min = new Vector3(Mathf.Min(s * 24f, s * 26f), 0f, -32f), Max = new Vector3(Mathf.Max(s * 24f, s * 26f), 12f, 32f), Edge = true });
                Solids.Add(new Solid { Min = new Vector3(-26f, 0f, Mathf.Min(s * 30f, s * 32f)), Max = new Vector3(26f, 12f, Mathf.Max(s * 30f, s * 32f)), Edge = true });
            }
            Spawns[0] = new[] { new Vector2(-2f, -27.4f), new Vector2(9f, -27.4f), new Vector2(-12f, -27.4f) };
            Spawns[1] = Spawns[0].Select(v => -v).ToArray();

            var lists = new List<Solid>[2 * Side * 2 * Side];
            foreach (var s in Solids)
                for (int i = Cell(s.Min.x); i <= Cell(s.Max.x); i++)
                    for (int j = Cell(s.Min.z); j <= Cell(s.Max.z); j++) { int k = i * 2 * Side + j; (lists[k] = lists[k] ?? new List<Solid>()).Add(s); }
            cells = lists.Select(l => l?.ToArray() ?? Array.Empty<Solid>()).ToArray();
        }

        static int Cell(float v) => Mathf.Clamp(Mathf.FloorToInt(v / 2f) + Side, 0, 2 * Side - 1);
        internal static Solid[] Near(float x, float z) => cells[Cell(x) * 2 * Side + Cell(z)];

        // ---------------------------------------------------------------- questions

        /// <summary>The top of whatever a body that stands here would be inside: the highest one, or the lowest one. -1 when it is free.</summary>
        public static float Inside(float x, float y, float z, float tall, float w = Rules.Wide, bool low = false)
        {
            float t = -1f;
            for (int i = Cell(x - w), to = Cell(x + w); i <= to; i++)
                for (int j = Cell(z - w), end = Cell(z + w); j <= end; j++)
                    foreach (var s in cells[i * 2 * Side + j])
                        if (x + w > s.Min.x && x - w < s.Max.x && z + w > s.Min.z && z - w < s.Max.z && y + tall > s.Min.y && y < s.Max.y - 1e-4f)
                            t = t < 0f ? s.Max.y : low ? Mathf.Min(t, s.Max.y) : Mathf.Max(t, s.Max.y);
            return t;
        }

        /// <summary>What a ray meets first: how far away, which way that side faces, and what it is (null: the ground, or nothing).</summary>
        public static float Ray(Vector3 o, Vector3 d, float far, out Vector3 normal, out Solid what)
        {
            float t = far;
            normal = Vector3.zero; what = null;
            if (d.y < 0f) { float g = -o.y / d.y; if (g >= 0f && g < t) { t = g; normal = Vector3.up; } }
            float ix = 1f / (Mathf.Abs(d.x) < 1e-9f ? 1e-9f : d.x), iy = 1f / (Mathf.Abs(d.y) < 1e-9f ? 1e-9f : d.y), iz = 1f / (Mathf.Abs(d.z) < 1e-9f ? 1e-9f : d.z);
            int face = -1;
            for (int n = 0; n < Solids.Count; n++)
            {
                var b = Solids[n];
                float x0 = (b.Min.x - o.x) * ix, x1 = (b.Max.x - o.x) * ix, y0 = (b.Min.y - o.y) * iy, y1 = (b.Max.y - o.y) * iy, z0 = (b.Min.z - o.z) * iz, z1 = (b.Max.z - o.z) * iz;
                if (x0 > x1) { float s = x0; x0 = x1; x1 = s; }
                if (y0 > y1) { float s = y0; y0 = y1; y1 = s; }
                if (z0 > z1) { float s = z0; z0 = z1; z1 = s; }
                int m = x0 > y0 ? x0 > z0 ? 0 : 2 : y0 > z0 ? 1 : 2;
                float a = m == 0 ? x0 : m == 1 ? y0 : z0, e = Mathf.Min(x1, Mathf.Min(y1, z1));
                if (a > 0f && a < e && a < t) { t = a; what = b; face = m; }
            }
            if (what != null) normal = face == 0 ? new Vector3(d.x > 0f ? -1f : 1f, 0f, 0f) : face == 1 ? new Vector3(0f, d.y > 0f ? -1f : 1f, 0f) : new Vector3(0f, 0f, d.z > 0f ? -1f : 1f);
            return t;
        }

        public static float Ray(Vector3 o, Vector3 d, float far) => Ray(o, d, far, out _, out _);

        /// <summary>Nothing stands between these two.</summary>
        public static bool Clear(Vector3 a, Vector3 b)
        {
            float l = (b - a).magnitude;
            return l < 0.001f || Ray(a, (b - a) / l, l) >= l - 0.02f;
        }

        /// <summary>Where along a ray it passes within r of the line from a to b. -1 when it does not.</summary>
        public static float Graze(Vector3 o, Vector3 d, float far, Vector3 a, Vector3 b, float r)
        {
            float t = Pass(o, d, far, a, b, out float q, out _);
            return q < r ? Mathf.Max(0f, t - Mathf.Sqrt(r * r - q * q)) : -1f;
        }

        /// <summary>Where along a ray it comes closest to that line, how close, and where on the line that is.</summary>
        public static float Pass(Vector3 o, Vector3 d, float far, Vector3 a, Vector3 b, out float near, out Vector3 on)
        {
            Vector3 v = b - a, w = o - a;
            float B = Vector3.Dot(d, v), C = v.sqrMagnitude, D = Vector3.Dot(d, w), E = Vector3.Dot(v, w), den = C - B * B;
            float s = Mathf.Clamp01(den < 1e-9f ? 0f : (E - B * D) / den), t = Mathf.Clamp(B * s - D, 0f, far);
            if (C > 1e-9f) s = Mathf.Clamp01((E + B * t) / C);
            on = a + v * s;
            near = (o + d * t - on).magnitude;
            return t;
        }
    }
}
