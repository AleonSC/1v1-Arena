using System.Collections.Generic;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>Every kind of surface in the game. Look.cs gives each one its material.</summary>
    public enum Surface
    {
        Road, Concrete, NeonLeft, NeonRight, Pad, Arrow, Checker, Lamp,
        TowerA, TowerB, Ground, Paint, Trim, Glass, Tyre, Rim, HeadLight, TailLight, Glow, Count
    }

    /// <summary>Accumulates geometry on the CPU. Quads are listed clockwise as seen from their front.</summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Vector2> Uvs = new List<Vector2>();
        public readonly List<int>[] Triangles = new List<int>[(int)Surface.Count];

        public int Vertex(Vector3 p, Vector3 n, float u = 0, float v = 0)
        {
            Vertices.Add(p);
            Normals.Add(n);
            Uvs.Add(new Vector2(u, v));
            return Vertices.Count - 1;
        }

        public void Quad(Surface m, int a, int b, int c, int d)
        {
            var t = Triangles[(int)m] ??= new List<int>();
            t.Add(a); t.Add(b); t.Add(c);
            t.Add(a); t.Add(c); t.Add(d);
        }

        public void Quad(Surface m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u = 1, float v = 1)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-8f) n = Vector3.Cross(c - a, d - a);
            n = n.normalized;
            Quad(m, Vertex(a, n, 0, 0), Vertex(b, n, 0, v), Vertex(c, n, u, v), Vertex(d, n, u, 0));
        }

        /// <summary>A flat quad turned to face away from <paramref name="inside"/>.</summary>
        public void QuadFacingOut(Surface m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
        {
            Vector3 n = Vector3.Cross(c - a, d - b);
            if (Vector3.Dot(n, a + b + c + d - inside * 4f) >= 0) Quad(m, a, b, c, d);
            else Quad(m, d, c, b, a);
        }

        /// <summary>A box from its centre and three half-axes. UVs repeat once per <paramref name="tile"/> metres.</summary>
        public void Box(Surface m, Vector3 center, Vector3 x, Vector3 y, Vector3 z, float tile = 0, Surface? cap = null)
        {
            Side(m, center + z, x, y, center, tile);
            Side(m, center - z, x, y, center, tile);
            Side(m, center + x, z, y, center, tile);
            Side(m, center - x, z, y, center, tile);
            Side(cap ?? m, center + y, x, z, center, tile);
            Side(cap ?? m, center - y, x, z, center, tile);
        }

        void Side(Surface m, Vector3 c, Vector3 x, Vector3 y, Vector3 inside, float tile)
        {
            float u = tile > 0 ? Mathf.Max(1, Mathf.RoundToInt(x.magnitude * 2 / tile * 8)) / 8f : 1;
            float v = tile > 0 ? Mathf.Max(1, Mathf.RoundToInt(y.magnitude * 2 / tile * 8)) / 8f : 1;
            if (Vector3.Dot(Vector3.Cross(y, x), c - inside) < 0) x = -x;
            Quad(m, c - x - y, c - x + y, c + x + y, c + x - y, u, v);
        }
    }
}
