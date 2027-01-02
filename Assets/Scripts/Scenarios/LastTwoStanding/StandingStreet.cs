using System;
using System.Collections.Generic;
using Standing.Sim;
using UnityEngine;

namespace Standing
{
    using Street = Standing.Sim.Street; // another game has one too

    /// <summary>
    /// The ruined street, one mesh for each material: what stands in Sim/Street.cs, with broken edges, rubble and the burnt-out houses all
    /// round it. Built as in the mockup, over there: see StandingLook.
    /// </summary>
    public sealed class StandingStreet
    {
        const int Brick = 0, Plaster = 1, Concrete = 2, Metal = 3, Wood = 4;

        sealed class Heap
        {
            public readonly List<Vector3> At = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<Color32> Colors = new List<Color32>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();
        }

        /// <summary>The mockup's own dice, so that the same stones lie in the same places.</summary>
        sealed class Luck
        {
            uint s;
            public Luck(int seed) => s = (uint)seed;
            public float Next()
            {
                unchecked
                {
                    s += 0x6D2B79F5u;
                    uint t = (s ^ s >> 15) * (1u | s);
                    t = t + (t ^ t >> 7) * (61u | t) ^ t;
                    return (t ^ t >> 14) / 4294967296f;
                }
            }
            public float From(float a, float b) => a + Next() * (b - a);
        }

        readonly Heap[] heaps = new Heap[StandingLook.Mats.Length];
        readonly List<Mesh> made = new List<Mesh>();
        readonly Material ground, shade;
        readonly Luck luck = new Luck(12);

        public StandingStreet(Transform parent, Material smoke)
        {
            for (int i = 0; i < heaps.Length; i++) heaps[i] = new Heap();
            foreach (var l in Street.Looks) Draw(l);
            Houses();
            Bits();
            for (int i = 0; i < heaps.Length; i++)
            {
                var h = heaps[i];
                if (h.At.Count == 0) continue;
                var m = Keep(new Mesh { name = "Street, " + StandingLook.Mats[i], indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.DontSave });
                for (int k = 0; k < h.At.Count; k++) { h.At[k] = StandingLook.Flip(h.At[k]); h.Normals[k] = StandingLook.Flip(h.Normals[k]); }
                for (int k = 0; k < h.Triangles.Count; k += 3) { int t = h.Triangles[k + 1]; h.Triangles[k + 1] = h.Triangles[k + 2]; h.Triangles[k + 2] = t; }
                m.SetVertices(h.At); m.SetNormals(h.Normals); m.SetColors(h.Colors); m.SetUVs(0, h.Uv); m.SetTriangles(h.Triangles, 0);
                m.RecalculateBounds();
                StandingLook.Put(parent, m.name, m, StandingLook.Material(i, true));
                heaps[i] = null;
            }
            ground = StandingLook.Ground();
            Flat(parent, ground);
            shade = new Material(smoke.shader) { renderQueue = 3001, hideFlags = HideFlags.DontSave };
            Shade(parent);
        }

        public void Destroy()
        {
            foreach (var m in made) UnityEngine.Object.Destroy(m);
            UnityEngine.Object.Destroy(ground); UnityEngine.Object.Destroy(shade);
        }

        Mesh Keep(Mesh m) { made.Add(m); return m; }

        // ---------------------------------------------------------------- pieces

        static Color32 Hex(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        void Quad(Heap h, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color32 paint, bool turned)
        {
            int i = h.At.Count;
            Vector2 On(Vector3 v) { var u = Mathf.Abs(n.x) > 0.5f ? new Vector2(v.z, v.y) : Mathf.Abs(n.y) > 0.5f ? new Vector2(v.x, v.z) : new Vector2(v.x, v.y); return turned ? new Vector2(u.y, u.x) : u; }
            h.At.Add(a); h.At.Add(b); h.At.Add(c); h.At.Add(d);
            h.Uv.Add(On(a)); h.Uv.Add(On(b)); h.Uv.Add(On(c)); h.Uv.Add(On(d));
            for (int k = 0; k < 4; k++) { h.Normals.Add(n); h.Colors.Add(paint); }
            h.Triangles.Add(i); h.Triangles.Add(i + 1); h.Triangles.Add(i + 2); h.Triangles.Add(i); h.Triangles.Add(i + 2); h.Triangles.Add(i + 3);
        }

        void Box(float x0, float y0, float z0, float x1, float y1, float z1, int mat, uint color, bool under = false) => Box(heaps[mat], x0, y0, z0, x1, y1, z1, mat, color, under);

        void Box(Heap h, float x0, float y0, float z0, float x1, float y1, float z1, int mat, uint color, bool under)
        {
            var c = Hex(color);
            bool w = mat == Wood;
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            Quad(h, V(x0, y0, z1), V(x1, y0, z1), V(x1, y1, z1), V(x0, y1, z1), Vector3.forward, c, w);
            Quad(h, V(x1, y0, z0), V(x0, y0, z0), V(x0, y1, z0), V(x1, y1, z0), Vector3.back, c, w);
            Quad(h, V(x1, y0, z1), V(x1, y0, z0), V(x1, y1, z0), V(x1, y1, z1), Vector3.right, c, w);
            Quad(h, V(x0, y0, z0), V(x0, y0, z1), V(x0, y1, z1), V(x0, y1, z0), Vector3.left, c, w);
            Quad(h, V(x0, y1, z1), V(x1, y1, z1), V(x1, y1, z0), V(x0, y1, z0), Vector3.up, c, w);
            if (y0 > 0.05f || under) Quad(h, V(x0, y0, z0), V(x1, y0, z0), V(x1, y0, z1), V(x0, y0, z1), Vector3.down, c, w);
        }

        /// <summary>A turned box, for beams and slabs that have come down.</summary>
        void Slab(float wide, float high, float deep, Vector3 at, Vector3 turn, int mat, uint color)
        {
            var h = new Heap();
            Box(h, -wide / 2f, -high / 2f, -deep / 2f, wide / 2f, high / 2f, deep / 2f, mat, color, true);
            Join(heaps[mat], h.At, h.Normals, h.Colors, h.Uv, h.Triangles, at, StandingPose.Euler(turn.x, turn.y, turn.z), Vector3.one, 1f);
        }

        static void Join(Heap h, IReadOnlyList<Vector3> at, IReadOnlyList<Vector3> normals, IReadOnlyList<Color32> colors, IReadOnlyList<Vector2> uv, IReadOnlyList<int> triangles, Vector3 to, Quaternion turn, Vector3 size, float tint)
        {
            int first = h.At.Count;
            for (int i = 0; i < at.Count; i++)
            {
                h.At.Add(to + turn * Vector3.Scale(at[i], size));
                h.Normals.Add((turn * new Vector3(normals[i].x / size.x, normals[i].y / size.y, normals[i].z / size.z)).normalized);
                Color32 c = colors[i];
                float k = Mathf.Pow(tint, 1f / 2.2f); // the mockup tinted light, not paint
                h.Colors.Add(new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255)); h.Uv.Add(uv[i]);
            }
            foreach (int t in triangles) h.Triangles.Add(first + t);
        }

        void Model(string name, float x, float y, float z, float turn = 0f, float size = 1f, float tint = 1f, float tiltX = 0f, float tiltZ = 0f) => Model(name, x, y, z, turn, new Vector3(size, size, size), tint, tiltX, tiltZ);

        void Model(string name, float x, float y, float z, float turn, Vector3 size, float tint = 1f, float tiltX = 0f, float tiltZ = 0f)
        {
            var r = StandingLook.Model(name);
            foreach (var g in r.Groups)
            {
                var map = new Dictionary<int, int>();
                var at = new List<Vector3>(); var normals = new List<Vector3>(); var colors = new List<Color32>(); var uv = new List<Vector2>(); var triangles = new List<int>();
                for (int j = g.From; j < g.From + g.Many; j++)
                {
                    int i = r.Triangles[j];
                    if (!map.TryGetValue(i, out int q)) { map[i] = q = at.Count; at.Add(r.At[i]); normals.Add(r.Normals[i]); colors.Add(r.Colors[i]); uv.Add(r.Uv[i]); }
                    triangles.Add(q);
                }
                Join(heaps[g.Mat], at, normals, colors, uv, triangles, new Vector3(x, y, z), StandingPose.Euler(tiltX, turn, tiltZ), size, tint);
            }
        }

        // ---------------------------------------------------------------- what stands on the street

        float R(float a, float b) => luck.From(a, b);

        void Draw(Look l)
        {
            const uint pale = 0x7f7a70, plank = 0x5b4838;
            float x = l.Spot.x, z = -l.Spot.z, t = l.Turned ? Mathf.PI : 0f, sg = l.Turned ? -1f : 1f;
            switch (l.Kind)
            {
                case "box": Box(l.Min.x, l.Min.y, -l.Max.z, l.Max.x, l.Max.y, -l.Min.z, Array.IndexOf(StandingLook.Mats, l.Mat), l.Color); break;
                case "frame":
                {
                    Span(l, out float at, out float a, out float b);
                    float w = l.Thick / 2f + 0.05f, y0 = l.Min.y, y1 = l.Max.y;
                    void Bar(float u, float v, float p, float q) { if (l.AlongX) Box(u, p, at - w, v, q, at + w, Concrete, pale, true); else Box(at - w, p, u, at + w, q, v, Concrete, pale, true); }
                    Bar(a - 0.08f, b + 0.08f, y0 - 0.09f, y0 + 0.01f);
                    if (luck.Next() < 0.6f) Bar(a - 0.06f, b + 0.06f, y1 - 0.01f, y1 + 0.13f);
                    if (luck.Next() < 0.45f)
                    {
                        float u = Mathf.Lerp(a, b, R(0.3f, 0.7f));
                        R(0.3f, 0.7f);
                        if (l.AlongX) Slab(0.1f, 0.05f, 1f, new Vector3(u, y1 - 0.12f, at + 0.1f), new Vector3(R(0.2f, 0.9f), 0f, R(-0.3f, 0.3f)), Wood, plank);
                        else Slab(1f, 0.05f, 0.1f, new Vector3(at + 0.1f, y1 - 0.12f, u), new Vector3(R(-0.3f, 0.3f), 0f, R(0.2f, 0.9f)), Wood, plank);
                    }
                    break;
                }
                case "jag": // broken bricks along the top of a wall
                {
                    Span(l, out float at, out float a, out float b);
                    float y = l.Max.y;
                    for (float u = a; u < b - 0.02f;)
                    {
                        float w = Mathf.Min(b - u, R(0.16f, 0.5f)), h = y > 3.05f && y < 3.2f ? 0f : R(0.03f, y < 3.1f ? 0.3f : 0.42f) * (luck.Next() < 0.75f ? 1f : 0.2f), T = l.Thick / 2f - R(0f, 0.05f);
                        if (h > 0.02f && y != 3f) { if (l.AlongX) Box(u, y, at - T, u + w, y + h, at + T, Brick, 0xc9a08a); else Box(at - T, y, u, at + T, y + h, u + w, Brick, 0xc9a08a); }
                        if (y > 3.5f && luck.Next() < 0.16f) Slab(0.025f, R(0.4f, 1f), 0.025f, l.AlongX ? new Vector3(u, y + 0.35f, at) : new Vector3(at, y + 0.35f, u), new Vector3(R(-0.5f, 0.5f), 0f, R(-0.5f, 0.5f)), Metal, 0x6b4634);
                        u += w;
                    }
                    break;
                }
                case "bus": Model("bus", x, -0.12f, z, t, 1f, 0.95f, 0f, 0.035f * sg); break;
                case "car": Model("car", x, -0.1f, z, t, 1f, 1f, 0.012f, -0.03f); break;
                case "tank": Model("tank", 0f, -0.04f, 0f); break;
                case "sandbags": Model("sandbags", x, 0f, z, t, new Vector3(l.Wide / 3.52f, 1f, 0.86f)); break;
                case "barrier": Model("barrier", x, 0f, z, l.Side ? Mathf.PI / 2f : t, new Vector3(l.Wide / 2.06f, 1.08f, 0.95f)); break;
                case "crate":
                {
                    int n = l.High > 1.6f ? 2 : 1;
                    for (int i = 0; i < n; i++) Model("crate", x, i * l.High / n, z, 0f, new Vector3(l.Size / 1.26f, l.High / n / 1.2f, l.Size / 1.26f), 0.8f);
                    break;
                }
                case "container":
                {
                    uint c = x < 0f ? 0x5e463cu : 0x434a46u;
                    float x0 = x - l.Wide / 2f, z0 = z - l.Long / 2f, x1 = x + l.Wide / 2f, z1 = z + l.Long / 2f, h = l.High;
                    Box(x0 + 0.05f, 0.08f, z0 + 0.05f, x1 - 0.05f, h - 0.05f, z1 - 0.05f, Metal, c);
                    for (float u = z0 + 0.14f; u < z1 - 0.1f; u += 0.3f) foreach (float v in new[] { x0, x1 - 0.05f }) Box(v, 0.16f, u, v + 0.05f, h - 0.12f, u + 0.15f, Metal, c);
                    foreach (var (u, v) in new[] { (x0, z0), (x1 - 0.14f, z0), (x0, z1 - 0.14f), (x1 - 0.14f, z1 - 0.14f) }) Box(u - 0.01f, 0f, v - 0.01f, u + 0.15f, h, v + 0.15f, Metal, 0x55483d);
                    foreach (float v in new[] { z0 - 0.02f, z1 - 0.06f }) foreach (float u in new[] { 0.35f, 0.85f, 1.6f, 2.1f }) Box(x0 + u, 0.1f, v, x0 + u + 0.05f, h - 0.1f, v + 0.08f, Metal, 0x7a6a58);
                    break;
                }
                case "heap":
                    Model("rubble", x, -0.12f, z, t + 0.6f, new Vector3(l.Size * 0.62f, 0.82f, l.Size * 0.52f));
                    Model("rubble", x + R(-0.5f, 0.5f), -0.25f, z + R(-0.4f, 0.4f), t + 3f, new Vector3(l.Size * 0.5f, 0.95f, l.Size * 0.45f), 0.8f);
                    Slab(2.6f, 0.12f, 0.16f, new Vector3(x, 0.8f, z + 0.3f), new Vector3(0.1f, R(0f, 3f), 0.35f), Wood, 0x4b3a2c);
                    break;
                case "hedgehog":
                    foreach (var q in new[] { new Vector3(0.7f, 0f, 0.78f), new Vector3(-0.7f, 0.9f, 0.78f), new Vector3(0f, 2f, 0.8f) }) Slab(0.13f, 1.75f, 0.13f, new Vector3(x, 0.6f, z), q, Metal, 0x6b4a38);
                    break;
                case "lamp":
                    if (l.Side) Model("lamp", x, 0.22f, z, t + 0.7f, 1f, 1f, -1.52f, 0f); else Model("lamp", x, 0f, z, t + 0.4f, 1f, 1f, 0.05f, 0.06f);
                    break;
                case "wire": Model("wire", x, 0f, z, t, new Vector3(1.6f, 1.1f, 1.1f)); break;
                case "thing": Model(l.Model, x + (l.Model == "tyres" ? 0.35f : 0f), l.Model == "rubble" ? -0.2f : 0f, z, t + l.Turn, l.Size * (l.Model == "rubble" ? 0.62f : 1f), l.Model == "trash" ? 0.7f : 1f); break;
            }
        }

        /// <summary>Where a wall runs, over there.</summary>
        static void Span(Look l, out float at, out float a, out float b)
        {
            at = l.AlongX ? -l.At : l.At;
            a = l.AlongX ? l.A : -l.A; b = l.AlongX ? l.B : -l.B;
            if (a > b) { float s = a; a = b; b = s; }
        }

        // ---------------------------------------------------------------- what is round it

        /// <summary>A burnt-out front, its top floors gone. z: it runs along z, on that side of the street.</summary>
        void Front(bool z, float side, float a, float b, float high, int seed)
        {
            var q = new Luck(seed);
            int kind = q.Next() < 0.5f ? Brick : Plaster;
            uint paint = new uint[] { 0xa8927c, 0x93887a, 0xb59a80, 0x8a7568 }[(int)(q.Next() * 4f)];
            float at = side * (z ? 24f : 30f);
            void Piece(float u, float v, float y0, float y1, float d0, float d1, int k, uint c)
            {
                float p = at + side * d0, o = at + side * d1, m = Mathf.Min(p, o), M = Mathf.Max(p, o);
                if (z) Box(m, y0, u, M, y1, v, k, c, true); else Box(u, y0, m, v, y1, M, k, c, true);
            }
            Piece(a, b, 0f, high + 1f, 1.3f, 1.5f, Concrete, 0x0d0b0a);
            int n = Mathf.Max(2, Mathf.RoundToInt((b - a) / 2.6f));
            float w = (b - a) / n;
            const float floor = 3.1f;
            for (int i = 0; i < n; i++)
            {
                float u = a + i * w, top = high - (q.Next() < 0.35f ? q.Next() * floor * 1.3f : q.Next() * 0.8f);
                for (float y = 0f; y < top; y += floor)
                {
                    float t = Mathf.Min(top, y + floor), s = y > 0f ? y + 0.95f : y, wh = y + (y > 0f ? 2.4f : 2.5f), ww = w * 0.24f;
                    Piece(u, u + ww, y, t, 0f, 0.5f, kind, paint); Piece(u + w - ww, u + w, y, t, 0f, 0.5f, kind, paint);
                    if (y > 0f) Piece(u + ww, u + w - ww, y, Mathf.Min(t, s), 0f, 0.5f, kind, paint);
                    if (t > wh) Piece(u + ww, u + w - ww, wh, t, 0f, 0.5f, kind, paint);
                    if (y > 0f && t > s) Piece(u + ww - 0.08f, u + w - ww + 0.08f, s - 0.1f, s, -0.08f, 0.1f, Concrete, 0x8a8274);
                    float d = q.Next();
                    if (y == 0f && t > 2f) Piece(u + ww, u + w - ww, 0f, 2.5f, 0.3f, 0.36f, d < 0.5f ? Metal : Wood, d < 0.5f ? 0x4d463eu : 0x4a3a2du);
                    else if (d < 0.3f && t > wh) for (int j = 0; j < 3; j++) Piece(u + ww - 0.1f, u + w - ww + 0.1f, s + 0.15f + j * 0.45f, s + 0.4f + j * 0.45f, -0.03f, 0.02f, Wood, 0x5b4736);
                }
                for (float v = u; v < u + w - 0.05f; v += 0.4f) Piece(v, Mathf.Min(u + w, v + 0.4f), top, top + q.Next() * 0.6f, 0f, 0.45f, Brick, 0x8d6d5d);
            }
            Piece(a, b, 2.75f, 2.95f, -0.14f, 0.1f, Concrete, 0x847c70);
        }

        void Houses()
        {
            int seed = 30;
            foreach (float side in new[] { -1f, 1f })
            {
                for (float z = -31f; z < 31f;) { float l = Mathf.Min(R(8f, 13f), 31f - z < 4f ? 99f : 31f - z), e = Mathf.Min(31f, z + l); Front(true, side, z, e, R(6.5f, 13f), seed++); z = e; }
                Front(false, side, -25f, -6f, R(7f, 11f), seed++); Front(false, side, 6f, 25f, R(8f, 12f), seed++);
                // the street goes on behind a barricade
                float at = side * 31.4f;
                for (int i = 0; i < 7; i++) Model("rubble", -5.2f + i * 1.75f, i % 2 == 1 ? -0.3f : 0.5f, at + side * R(0f, 1.6f), R(0f, 6f), new Vector3(1.15f, R(1.7f, 2.5f), 1.1f), 0.8f);
                Model("car", 1.2f, 1.5f, at + side * 0.5f, 1.2f, 1f, 0.7f, 0.2f, 0.35f); Model("wire", -2.6f, 2.3f, at - side * 0.9f, 0.1f, new Vector3(1.7f, 1.2f, 1f));
                Model("rubble", -3.8f, -0.2f, side * 29.6f, 1f, 0.7f, 0.8f); Model("bits", 3.4f, 0f, side * 28.9f, 1f, 1.8f, 0.8f);
                for (int i = 0; i < 7; i++)
                {
                    float x = -42f + i * 14f + R(-3f, 3f), d = side * R(44f, 72f), h = R(10f, 24f), w = R(4.5f, 6.5f), f = d - side * 5f;
                    if (side < 0f && Mathf.Abs(x + 9f) < 8f) continue;
                    Box(x - w, 0f, d - 5f, x + w, h, d + 5f, Concrete, new uint[] { 0x7a7064, 0x665e55, 0x80705f }[i % 3]);
                    for (float y = 2f; y < h - 1.6f; y += 3f) for (float u = x - w + 0.9f; u < x + w - 1f; u += 2.1f) if (luck.Next() < 0.86f) Box(u, y, Mathf.Min(f, f - side * 0.06f), u + 1.05f, y + 1.6f, Mathf.Max(f, f - side * 0.06f), Concrete, 0x0e0c0a, true);
                    for (float u = x - w; u < x + w - 0.2f; u += 1.3f) Box(u, h, d - 5f, u + R(0.5f, 1.3f), h + R(0.1f, 1.7f), d + 5f, Concrete, 0x665e55);
                }
            }
            Model("tower", -9f, -0.5f, -58f, 0.4f, 1.15f, 0.9f, 0.03f, -0.05f);
            foreach (float z in new[] { 45f, 60f, -46f }) Model("tree", R(-6f, 6f), 0f, z, 1f, 1.4f);
        }

        void Bits()
        {
            for (int i = 0; i < 130; i++)
            {
                float x = R(-23f, 23f), z = R(-29f, 29f);
                if (Street.Inside(x, 0.02f, -z, 0.4f, 0.3f) < 0f)
                    Slab(R(0.08f, 0.32f), R(0.06f, 0.16f), R(0.08f, 0.28f), new Vector3(x, 0.05f, z), new Vector3(R(-0.4f, 0.4f), R(0f, 3f), R(-0.4f, 0.4f)), luck.Next() < 0.55f ? Brick : Concrete, luck.Next() < 0.5f ? 0x9a7c6cu : 0x8b857bu);
            }
        }

        // ---------------------------------------------------------------- the ground

        void Flat(Transform parent, Material paint)
        {
            const float far = 200f;
            var m = Keep(new Mesh { name = "Ground", hideFlags = HideFlags.DontSave });
            m.SetVertices(new[] { new Vector3(-far, 0f, -far), new Vector3(-far, 0f, far), new Vector3(far, 0f, far), new Vector3(far, 0f, -far) });
            m.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            m.RecalculateBounds();
            StandingLook.Put(parent, "Ground", m, paint);
        }

        /// <summary>Soft dark where things meet the ground.</summary>
        void Shade(Transform parent)
        {
            var at = new List<Vector3>(); var colors = new List<Color32>(); var uv = new List<Vector4>(); var t = new List<int>();
            foreach (var s in Street.Solids)
            {
                if (s.Min.y > 0.3f || s.Edge) continue;
                const float e = 0.5f;
                int i = at.Count;
                float y = 0.012f + i / 4 % 7 * 0.0006f;
                at.Add(new Vector3(s.Min.x - e, y, s.Min.z - e)); at.Add(new Vector3(s.Min.x - e, y, s.Max.z + e)); at.Add(new Vector3(s.Max.x + e, y, s.Max.z + e)); at.Add(new Vector3(s.Max.x + e, y, s.Min.z - e));
                uv.Add(new Vector4(0f, 0f, 9f, 5f)); uv.Add(new Vector4(0f, 1f, 9f, 5f)); uv.Add(new Vector4(1f, 1f, 9f, 5f)); uv.Add(new Vector4(1f, 0f, 9f, 5f));
                for (int k = 0; k < 4; k++) colors.Add(new Color32(0, 0, 0, 158));
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            var m = Keep(new Mesh { name = "Shade", hideFlags = HideFlags.DontSave });
            m.SetVertices(at); m.SetColors(colors); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            StandingLook.Put(parent, "Shade", m, shade, false);
        }
    }
}
