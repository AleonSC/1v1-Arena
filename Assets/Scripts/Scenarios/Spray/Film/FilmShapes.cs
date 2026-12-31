using System;
using System.Collections.Generic;
using UnityEngine;

namespace SprayFilming
{
    /// <summary>Boxes, balls, rods and turned shapes gathered into one mesh that is made anew for every picture.</summary>
    sealed class Shapes
    {
        readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<Vector4> gloss = new List<Vector4>();
        readonly List<int> corners = new List<int>();

        public void Fill(Mesh mesh)
        {
            mesh.Clear();
            if (at.Count == 0) { at.Add(Vector3.zero); normals.Add(Vector3.up); colors.Add(default); gloss.Add(Vector4.zero); corners.Add(0); corners.Add(0); corners.Add(0); }
            mesh.SetVertices(at); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetUVs(0, gloss); mesh.SetTriangles(corners, 0);
            mesh.RecalculateBounds();
            at.Clear(); normals.Clear(); colors.Clear(); gloss.Clear(); corners.Clear();
        }

        void Put(Matrix4x4 m, Vector3 p, Vector3 n, Color c, float shiny) { at.Add(m.MultiplyPoint3x4(p)); normals.Add(m.MultiplyVector(n).normalized); colors.Add(c); gloss.Add(new Vector4(shiny, 0, 0, 0)); }

        static readonly Vector2[] edges = { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) };
        static readonly Vector3[] ways = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        /// <summary>size: whole edges. m has no scale.</summary>
        public void Box(Matrix4x4 m, Vector3 mid, Vector3 size, Quaternion turn, Color c, float shiny = 0.15f)
        {
            m = m * Matrix4x4.TRS(mid, turn, Vector3.one);
            foreach (var n in ways)
            {
                Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up, r = Vector3.Cross(u, n);
                int q = at.Count;
                foreach (var e in edges) Put(m, Vector3.Scale((n + r * e.x + u * e.y) * 0.5f, size), n, c, shiny);
                Tri(q, q + 1, q + 2); Tri(q, q + 2, q + 3);
            }
        }

        /// <summary>Whichever way round it has to be to be seen from outside.</summary>
        void Tri(int a, int b, int c)
        {
            var way = Vector3.Cross(at[b] - at[a], at[c] - at[a]);
            if (Vector3.Dot(way, normals[a] + normals[b] + normals[c]) < 0f) (b, c) = (c, b);
            corners.Add(a); corners.Add(b); corners.Add(c);
        }

        public void Ball(Matrix4x4 m, Vector3 mid, Vector3 size, Color c, float shiny = 0.15f, int fine = 14)
        {
            int q = at.Count, tall = fine * 2 / 3;
            m = m * Matrix4x4.TRS(mid, Quaternion.identity, Vector3.one);
            for (int j = 0; j <= tall; j++)
                for (int i = 0; i <= fine; i++)
                {
                    float a = j * Mathf.PI / tall, b = i * 2f * Mathf.PI / fine;
                    var n = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    Put(m, Vector3.Scale(n, size) * 0.5f, new Vector3(n.x / size.x, n.y / size.y, n.z / size.z), c, shiny);
                }
            Weave(q, fine, tall);
        }

        void Weave(int q, int fine, int tall)
        {
            for (int j = 0; j < tall; j++)
                for (int i = 0; i < fine; i++)
                {
                    int k = q + j * (fine + 1) + i;
                    Tri(k, k + 1, k + fine + 2); Tri(k, k + fine + 2, k + fine + 1);
                }
        }

        /// <summary>Turned round the upright axis: how wide and how high at each step, and what colour from there on up.</summary>
        public void Turned(Matrix4x4 m, float scale, (float r, float y, Color c, float shiny)[] steps, int fine = 28)
        {
            for (int j = 0; j + 1 < steps.Length; j++)
            {
                var (r0, y0, c, shiny) = steps[j]; var (r1, y1, _, _) = steps[j + 1];
                int q = at.Count;
                for (int e = 0; e < 2; e++)
                    for (int i = 0; i <= fine; i++)
                    {
                        float b = i * 2f * Mathf.PI / fine; float r = e == 0 ? r0 : r1, y = e == 0 ? y0 : y1;
                        Put(m, new Vector3(Mathf.Cos(b) * r, y, Mathf.Sin(b) * r) * scale, new Vector3(Mathf.Cos(b) * (y1 - y0), r0 - r1, Mathf.Sin(b) * (y1 - y0)), c, shiny);
                    }
                Weave(q, fine, 1);
            }
        }

        static Color Shiny(Color c, float much) { c.a = much; return c; }

        /// <summary>A can of paint, one high from its foot to its shoulder (1.3 with the button). Its nozzle looks along z.</summary>
        public void Can(Matrix4x4 m, float scale, int who, bool pressed, float bright = 0.55f)
        {
            Color steel = Shiny(Make.Hex("#8a8aa8"), 0f), dark = Shiny(Make.Hex("#1c1930"), 0f), paint = Shiny(SprayNight.Paint[who], bright), hot = Shiny(SprayNight.Hot[who], 0.85f), pale = Shiny(Color.Lerp(SprayNight.Paint[who], Color.white, 0.75f), 0.7f);
            const float R = 0.235f; float down = pressed ? -0.03f : 0f;
            Turned(m, scale, new[] {
                (0f, 0.02f, steel, 0.6f), (R * 0.9f, 0.02f, steel, 0.8f), (R * 1.03f, 0f, steel, 0.8f), (R * 1.05f, 0.03f, steel, 0.8f), (R, 0.055f, dark, 0.5f),
                (R, 0.17f, pale, 0.5f), (R, 0.20f, paint, 0.6f), (R, 0.62f, pale, 0.5f), (R, 0.65f, dark, 0.5f), (R, 0.70f, paint, 0.6f), (R, 0.86f, dark, 0.5f), (R, 0.93f, steel, 0.8f),
                (R * 1.05f, 0.95f, steel, 0.8f), (R * 1.03f, 0.98f, steel, 0.8f), (R * 0.86f, 1.04f, steel, 0.8f), (R * 0.62f, 1.085f, steel, 0.8f), (R * 0.46f, 1.10f, steel, 0.8f), (R * 0.46f, 1.125f, dark, 0.5f), (R * 0.2f, 1.125f, dark, 0.5f), (R * 0.2f, 1.17f, dark, 0f) });
            Turned(m, scale, new[] { (0f, 1.15f + down, hot, 0.3f), (R * 0.40f, 1.15f + down, hot, 0.3f), (R * 0.40f, 1.27f + down, hot, 0.3f), (R * 0.33f, 1.30f + down, hot, 0.3f), (0f, 1.29f + down, hot, 0f) }, 18);
            Ball(m, new Vector3(0, 1.225f + down, R * 0.40f) * scale, Vector3.one * 0.045f * scale, dark, 0.2f, 8);
        }

        public static Vector3 Nozzle(Matrix4x4 m, float scale) => m.MultiplyPoint3x4(new Vector3(0, 1.225f, 0.10f) * scale);
    }

    /// <summary>Quads that face the camera: mist, drops and the cone out of a can.</summary>
    sealed class Mist
    {
        struct Sheet { public Vector3 A, B, C, D; public Color32 Color; public float Kind, Bright, Far; }
        readonly List<Sheet> all = new List<Sheet>();
        readonly List<Vector3> at = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<Vector4> uv = new List<Vector4>();
        readonly List<int> corners = new List<int>();
        public Vector3 Eye, Right, Up;

        void Add(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float kind, float bright) => all.Add(new Sheet { A = a, B = b, C = c, D = d, Color = color, Kind = kind, Bright = bright });

        public void Dot(Vector3 at, float size, Color c, float alpha, float kind = 0f, float bright = 1f)
        {
            if (alpha <= 0.003f || size <= 0f) return;
            c.a = Mathf.Clamp01(alpha);
            Vector3 r = Right * (size * 0.5f), u = Up * (size * 0.5f);
            Add(at - r - u, at + r - u, at + r + u, at - r + u, c, kind, bright);
        }

        /// <summary>A drop that is smeared along the way it goes.</summary>
        public void Streak(Vector3 at, Vector3 way, float size, Color c, float alpha, float bright = 1f)
        {
            var side = Vector3.Cross(way, at - Eye).normalized * (size * 0.5f);
            var half = way * 0.5f + way.normalized * (size * 0.5f);
            c.a = Mathf.Clamp01(alpha);
            Add(at - half - side, at - half + side, at + half + side, at + half - side, c, 1f, bright);
        }

        public void Cone(Vector3 from, Vector3 to, float wide, Color c, float alpha, float bright = 1f)
        {
            c.a = Mathf.Clamp01(alpha);
            var side = Vector3.Cross(to - from, from - Eye).normalized * wide;
            if (side.sqrMagnitude < 1e-6f) side = Right * wide;
            Add(from - side, from + side, to + side, to - side, c, 2f, bright);
        }

        /// <summary>Flat on the ground: somebody's shadow.</summary>
        public void Shade(Vector3 at, float size, float alpha)
        {
            Vector3 r = Vector3.right * size, f = Vector3.forward * size;
            Add(at - r - f, at + r - f, at + r + f, at - r + f, new Color(0, 0, 0, alpha), 3f, 1f);
        }

        public void Fill(Mesh mesh)
        {
            // Nothing sorts the inside of a mesh but this.
            for (int i = 0; i < all.Count; i++) { var s = all[i]; s.Far = ((s.A + s.C) * 0.5f - Eye).sqrMagnitude; all[i] = s; }
            all.Sort((a, b) => b.Far.CompareTo(a.Far));
            foreach (var s in all)
            {
                int q = at.Count;
                at.Add(s.A); at.Add(s.B); at.Add(s.C); at.Add(s.D);
                for (int k = 0; k < 4; k++) { colors.Add(s.Color); uv.Add(new Vector4(k == 1 || k == 2 ? 1f : 0f, k > 1 ? 1f : 0f, s.Kind, s.Bright)); }
                corners.Add(q); corners.Add(q + 1); corners.Add(q + 2); corners.Add(q); corners.Add(q + 2); corners.Add(q + 3);
            }
            if (at.Count == 0) { at.Add(Vector3.zero); colors.Add(default); uv.Add(Vector4.zero); corners.Add(0); corners.Add(0); corners.Add(0); }
            mesh.Clear(); mesh.SetVertices(at); mesh.SetColors(colors); mesh.SetUVs(0, uv); mesh.SetTriangles(corners, 0); mesh.RecalculateBounds();
            all.Clear(); at.Clear(); colors.Clear(); uv.Clear(); corners.Clear();
        }
    }
}
