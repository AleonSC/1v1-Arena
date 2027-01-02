using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pointed
{
    /// <summary>Corners and faces for a mesh. Every corner has two numbers with it, which the shader makes a colour of.</summary>
    public sealed class Clay
    {
        /// <summary>Added to a colour: it gives off its own light.</summary>
        public const int Glow = 100;
        public static readonly Vector3[] Faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        public readonly List<Vector3> Spots = new List<Vector3>(), Normals = new List<Vector3>();
        public readonly List<Vector2> Marks = new List<Vector2>();
        public readonly List<int> Corners = new List<int>();
        readonly float size;

        public Clay(float size = 1f) { this.size = size; }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, float u, float v = 0f)
        {
            int at = Spots.Count;
            Spots.Add(a * size); Spots.Add(b * size); Spots.Add(c * size); Spots.Add(d * size);
            for (int i = 0; i < 4; i++) { Normals.Add(n); Marks.Add(new Vector2(u, v)); }
            Corners.Add(at); Corners.Add(at + 1); Corners.Add(at + 2); Corners.Add(at); Corners.Add(at + 2); Corners.Add(at + 3);
        }
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 n, float u)
        {
            int at = Spots.Count;
            Spots.Add(a * size); Spots.Add(b * size); Spots.Add(c * size);
            for (int i = 0; i < 3; i++) { Normals.Add(n); Marks.Add(new Vector2(u, 0f)); Corners.Add(at + i); }
        }

        /// <summary>One side of a box round a place.</summary>
        public void Face(Vector3 mid, Vector3 wide, int face, Vector3 normal, float u, float v = 0f)
        {
            Vector3 n = Faces[face], a = face < 2 ? Vector3.up : face < 4 ? Vector3.forward : Vector3.right, t = Vector3.Cross(n, a), half = wide * 0.5f;
            Vector3 At(float i, float j) => mid + Vector3.Scale(n + a * i + t * j, half);
            Quad(At(-1f, -1f), At(1f, -1f), At(1f, 1f), At(-1f, 1f), normal, u, v);
        }
        public void Cube(Vector3 mid, Vector3 wide, float u, float v = 0f) { for (int f = 0; f < 6; f++) Face(mid, wide, f, Faces[f], u, v); }

        /// <summary>x, z: the middle, y: the bottom. turn: radians. top: another colour there.</summary>
        public void Box(float x, float y, float z, float w, float h, float d, int ink, float turn = 0f, int top = -1)
        {
            float s = Mathf.Sin(turn), k = Mathf.Cos(turn);
            Vector3 Turned(Vector3 a) => new Vector3(a.x * k + a.z * s, a.y, -a.x * s + a.z * k);
            int from = Spots.Count;
            for (int f = 0; f < 6; f++) Face(Vector3.zero, new Vector3(w, h, d), f, Faces[f], f == 2 && top >= 0 ? top : ink);
            for (int i = from; i < Spots.Count; i++) { Spots[i] = Turned(Spots[i]) + new Vector3(x, y + h / 2f, z); Normals[i] = Turned(Normals[i]); }
        }

        /// <summary>Round, from r0 wide at y0 to r1 at y1. The colours take turns round it.</summary>
        public void Drum(float x, float z, float y0, float r0, float y1, float r1, int[] inks, int n = 16, int cap = -1)
        {
            float slant = Mathf.Sqrt((r0 - r1) * (r0 - r1) + (y1 - y0) * (y1 - y0)), ny = slant > 0f ? (r0 - r1) / slant : 0f, nh = Mathf.Sqrt(1f - ny * ny);
            Vector3 P(float r, float t, float y) => new Vector3(x + Mathf.Cos(t) * r, y, z + Mathf.Sin(t) * r);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * 2f * Mathf.PI, b = (i + 1) / (float)n * 2f * Mathf.PI, m = (a + b) / 2f;
                int ink = inks[i % inks.Length];
                Quad(P(r0, a, y0), P(r1, a, y1), P(r1, b, y1), P(r0, b, y0), new Vector3(Mathf.Cos(m) * nh, ny, Mathf.Sin(m) * nh), ink);
                if (r1 > 0.02f) Tri(new Vector3(x, y1, z), P(r1, b, y1), P(r1, a, y1), Vector3.up, cap >= 0 ? cap : ink);
            }
        }
        public void Drum(float x, float z, float y0, float r0, float y1, float r1, int ink, int n = 16, int cap = -1) => Drum(x, z, y0, r0, y1, r1, new[] { ink }, n, cap);

        /// <summary>A sculpture out of cubes v wide. what: how far outside it a place is, and its colour there.</summary>
        public void Sculpt(Func<Vector3, (float Far, int Ink)> what, Vector3 low, Vector3 high, float v, Vector3 at)
        {
            int nx = Mathf.CeilToInt((high.x - low.x) / v), ny = Mathf.CeilToInt((high.y - low.y) / v), nz = Mathf.CeilToInt((high.z - low.z) / v);
            var far = new float[nx * ny * nz];
            var ink = new int[far.Length];
            Vector3 Mid(int i, int j, int k) => low + new Vector3(i + 0.5f, j + 0.5f, k + 0.5f) * v;
            for (int k = 0, q = 0; k < nz; k++) for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++, q++) (far[q], ink[q]) = what(Mid(i, j, k));
            float At(int i, int j, int k) => i < 0 || j < 0 || k < 0 || i >= nx || j >= ny || k >= nz ? 9f : far[i + nx * (j + ny * k)];
            float Up(int i, int j, int k) => Mathf.Min(1f, At(i, j, k));
            for (int k = 0, q = 0; k < nz; k++)
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < nx; i++, q++)
                    {
                        if (far[q] > 0f) continue;
                        var slope = Vector3.zero;
                        bool known = false;
                        for (int f = 0; f < 6; f++)
                        {
                            var n = Faces[f];
                            if (At(i + (int)n.x, j + (int)n.y, k + (int)n.z) <= 0f) continue;
                            if (!known) { known = true; slope = new Vector3(Up(i + 1, j, k) - Up(i - 1, j, k), Up(i, j + 1, k) - Up(i, j - 1, k), Up(i, j, k + 1) - Up(i, j, k - 1)).normalized; }
                            Face(at + Mid(i, j, k), Vector3.one * v, f, (slope * 0.75f + n * 0.35f).normalized, ink[q]);
                        }
                    }
        }

        /// <summary>Seen from the other side of z: left becomes right.</summary>
        public Clay Flipped()
        {
            for (int i = 0; i < Spots.Count; i++) { var p = Spots[i]; p.z = -p.z; Spots[i] = p; p = Normals[i]; p.z = -p.z; Normals[i] = p; }
            return this;
        }

        public Mesh Mesh(string name)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave, indexFormat = Spots.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(Spots); m.SetNormals(Normals); m.SetUVs(0, Marks); m.SetTriangles(Corners, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
            m.UploadMeshData(true);
            return m;
        }
    }
}
