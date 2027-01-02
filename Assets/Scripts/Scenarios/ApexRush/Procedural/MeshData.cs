using System.Collections.Generic;
using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>Which material a mesh gets. Look.cs has them.</summary>
    public enum Surface { Road, Solid, Tower, Streets, Flare, Pad, Beam, Land, Water, Count }

    /// <summary>What a point on a solid thing is made of. The same numbers as in ApexSurface.shader.</summary>
    public enum Stuff { Plain, Light, Barrier, Arrows, Chequers, Crowd, Screen, Concrete, Container, Windows, Panels, Snowy, Rock, Cactus, Cells }

    /// <summary>What a point on a car, a mine or a rocket is made of. The same numbers as in ApexCar.shader.</summary>
    public enum Part { Paint, Glass, Plain, HeadLight, TailLight, Neon, Exhaust, Rim, Blink }

    /// <summary>
    /// Accumulates geometry on the CPU. Choose a paint with Use, then add shapes: every vertex remembers it.
    /// Quads are listed clockwise as seen from their front.
    /// </summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> Vertices = new List<Vector3>(), Normals = new List<Vector3>();
        public readonly List<Color32> Colors = new List<Color32>();
        /// <summary>The three sets of four numbers each shader reads from uv0, uv1 and uv2.</summary>
        public readonly List<Vector4> First = new List<Vector4>(), Second = new List<Vector4>(), Third = new List<Vector4>();
        public readonly List<int> Triangles = new List<int>();

        Color32 color = new Color32(128, 128, 128, 255);
        float kind, rough = 0.6f;
        Vector4 more;
        Frame road;
        float roadAt, roadHalf;

        public bool Empty => Triangles.Count == 0;

        /// <param name="open">How much of the sky reaches it, 0 to 1.</param>
        public MeshData Use(Stuff stuff, Color paint, float roughness = 0.6f, float metal = 0, float glow = 0, float seed = 0, float open = 1)
        {
            kind = (float)stuff;
            paint.a = open;
            color = paint;
            rough = roughness;
            more = new Vector4(glow, metal, seed, more.w);
            return this;
        }

        public MeshData Use(Part part, Color paint = default, float roughness = 0.5f, float metal = 0, float open = 1)
        {
            kind = (float)part;
            paint.a = 1;
            color = paint;
            rough = roughness;
            more = new Vector4(metal, open, 0, 0);
            return this;
        }

        /// <summary>A light: how bright, in a colour. A seed above 0.86 makes it flicker.</summary>
        public MeshData Light(Color c, float glow, float seed = 0) => Use(Stuff.Light, c, 0.5f, 0, glow, seed);

        /// <summary>From here on, points are next to this bit of road, so its lamps, neon and cars light them.</summary>
        public MeshData Beside(in Frame f, float s, float half, float cover = 0)
        {
            road = f;
            roadAt = s;
            roadHalf = half;
            more.w = cover;
            return this;
        }

        public MeshData Away()
        {
            roadHalf = more.w = 0;
            return this;
        }

        /// <summary>Everything that is in another one.</summary>
        public void Add(MeshData other)
        {
            int first = Vertices.Count;
            Vertices.AddRange(other.Vertices);
            Normals.AddRange(other.Normals);
            Colors.AddRange(other.Colors);
            First.AddRange(other.First);
            Second.AddRange(other.Second);
            Third.AddRange(other.Third);
            foreach (int i in other.Triangles) Triangles.Add(first + i);
        }

        /// <summary>A vertex with its numbers written out, for shaders that don't use a paint.</summary>
        public int Raw(Vector3 p, Vector3 n, Color32 c, Vector4 first, Vector4 second = default, Vector4 third = default)
        {
            Vertices.Add(p);
            Normals.Add(n);
            Colors.Add(c);
            First.Add(first);
            Second.Add(second);
            Third.Add(third);
            return Vertices.Count - 1;
        }

        public int Vertex(Vector3 p, Vector3 n, float u = 0, float v = 0)
        {
            Vector4 place = default;
            if (roadHalf > 0)
            {
                Vector3 d = p - road.pos;
                place = new Vector4(Vector3.Dot(d, road.right), Vector3.Dot(d, road.up), roadAt + Vector3.Dot(d, road.forward), roadHalf);
            }
            return Raw(p, n, color, new Vector4(u, v, kind, rough), more, place);
        }

        public void Triangle(int a, int b, int c)
        {
            Triangles.Add(a); Triangles.Add(b); Triangles.Add(c);
        }

        public void Quad(int a, int b, int c, int d)
        {
            Triangle(a, b, c);
            Triangle(a, c, d);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u = 1, float v = 1)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-8f) n = Vector3.Cross(c - a, d - a);
            n = n.normalized;
            Quad(Vertex(a, n, 0, 0), Vertex(b, n, 0, v), Vertex(c, n, u, v), Vertex(d, n, u, 0));
        }

        /// <summary>A flat quad turned to face away from <paramref name="inside"/>.</summary>
        public void QuadFacingOut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
        {
            Vector3 n = Vector3.Cross(c - a, d - b);
            if (Vector3.Dot(n, a + b + c + d - inside * 4f) >= 0) Quad(a, b, c, d);
            else Quad(d, c, b, a);
        }

        /// <summary>A picture or a panel, seen from the side `x` runs to the right on.</summary>
        public void Panel(Vector3 centre, Vector3 x, Vector3 y, float u = 1, float v = 1) =>
            Quad(centre - x - y, centre - x + y, centre + x + y, centre + x - y, u, v);

        /// <summary>A box from its centre and three half-axes.</summary>
        public void Box(Vector3 centre, Vector3 x, Vector3 y, Vector3 z)
        {
            Side(centre + z, x, y, centre);
            Side(centre - z, x, y, centre);
            Side(centre + x, z, y, centre);
            Side(centre - x, z, y, centre);
            Side(centre + y, x, z, centre);
            Side(centre - y, x, z, centre);
        }

        void Side(Vector3 c, Vector3 x, Vector3 y, Vector3 inside)
        {
            if (Vector3.Dot(Vector3.Cross(y, x), c - inside) < 0) x = -x;
            Panel(c, x, y, x.magnitude * 2, y.magnitude * 2);
        }

        /// <summary>A round bar between two points, with a taper if `end` is given.</summary>
        public void Bar(Vector3 a, Vector3 b, float radius, int sides = 6, float end = -1)
        {
            if (end < 0) end = radius;
            Vector3 way = (b - a).normalized, x = Vector3.Cross(way, Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.right).normalized, y = Vector3.Cross(x, way);
            float length = Vector3.Distance(a, b);
            int first = Vertices.Count;
            for (int i = 0; i <= sides; i++)
            {
                float t = i * Mathf.PI * 2 / sides;
                Vector3 n = x * Mathf.Cos(t) + y * Mathf.Sin(t);
                Vertex(a + n * radius, n, (float)i / sides, 0);
                Vertex(b + n * end, n, (float)i / sides, length);
                if (i > 0) Quad(first + i * 2 - 2, first + i * 2 - 1, first + i * 2 + 1, first + i * 2);
            }
        }

        /// <summary>A glare in front of a lamp. Goes on a Flare mesh.</summary>
        public void Flare(Vector3 at, float size, Color c, float pull = 1f)
        {
            int k = Vertices.Count;
            var more = new Vector4(size, pull, 0, 0);
            for (int i = 0; i < 4; i++) Raw(at, Vector3.up, c, new Vector4(i % 2 * 2 - 1, i / 2 * 2 - 1, 0, 0), more);
            Quad(k, k + 2, k + 3, k + 1);
        }

        /// <summary>A cone of light. Goes on a Beam mesh.</summary>
        public void Cone(Vector3 from, Vector3 to, float radius, float end, Color c, int sides = 14)
        {
            Vector3 way = (to - from).normalized, x = Vector3.Cross(way, Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.right).normalized, y = Vector3.Cross(x, way);
            int first = Vertices.Count;
            for (int i = 0; i <= sides; i++)
            {
                float t = i * Mathf.PI * 2 / sides;
                Vector3 n = x * Mathf.Cos(t) + y * Mathf.Sin(t);
                Raw(from + n * radius, n, c, new Vector4((float)i / sides, 0, 0, 0));
                Raw(to + n * end, n, c, new Vector4((float)i / sides, 1, 0, 0));
                if (i > 0) Quad(first + i * 2 - 2, first + i * 2 - 1, first + i * 2 + 1, first + i * 2);
            }
        }
    }
}
