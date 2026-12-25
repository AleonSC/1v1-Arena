using System.Collections.Generic;
using UnityEngine;

namespace Cursed
{
    /// <summary>What something is made of. The same numbers as in CurseLit.cginc.</summary>
    public enum Stuff { Plain, Wood, Boards, Wallpaper, Plaster, Rug, Tiles, Metal, Books, Cloth, Skin, Glow, Window, Portrait, Hair, Wax, Flame, Dial, Eye }

    /// <summary>Where something is and which way it's turned: three axes and a middle.</summary>
    public struct Pose
    {
        public Vector3 At, X, Y, Z;

        public static readonly Pose None = new Pose { X = Vector3.right, Y = Vector3.up, Z = Vector3.forward };

        /// <summary>The same turns as Quaternion.Euler: first round z, then x, then y.</summary>
        public static Pose Turn(Vector3 at, float x, float y = 0f, float z = 0f)
        {
            float sx = Mathf.Sin(x * Mathf.Deg2Rad), cx = Mathf.Cos(x * Mathf.Deg2Rad), sy = Mathf.Sin(y * Mathf.Deg2Rad), cy = Mathf.Cos(y * Mathf.Deg2Rad), sz = Mathf.Sin(z * Mathf.Deg2Rad), cz = Mathf.Cos(z * Mathf.Deg2Rad);
            return new Pose
            {
                At = at,
                X = new Vector3(cy * cz + sy * sx * sz, cx * sz, -sy * cz + cy * sx * sz),
                Y = new Vector3(-cy * sz + sy * sx * cz, cx * cz, sy * sz + cy * sx * cz),
                Z = new Vector3(sy * cx, -sx, cy * cx),
            };
        }

        /// <summary>Pointing along `way`, with its Y as close to `up` as that allows.</summary>
        public static Pose Along(Vector3 at, Vector3 way, Vector3 up)
        {
            var z = way.normalized;
            var x = Vector3.Cross(up, z).normalized;
            return new Pose { At = at, X = x, Y = Vector3.Cross(z, x), Z = z };
        }

        public Vector3 Way(Vector3 d) => X * d.x + Y * d.y + Z * d.z;
        public Vector3 Out(Vector3 p) => At + X * p.x + Y * p.y + Z * p.z;
        /// <summary>Something placed on this.</summary>
        public Pose On(Pose child) => new Pose { At = Out(child.At), X = Way(child.X), Y = Way(child.Y), Z = Way(child.Z) };
        public Pose On(Vector3 at, float x = 0f, float y = 0f, float z = 0f) => On(Turn(at, x, y, z));
    }

    /// <summary>Up to three bones that a point hangs on, and how much on each. Together that's 1.</summary>
    public struct Weight
    {
        public byte A, B, C;
        public float OnA, OnB, OnC;
        public Weight(int a) { A = (byte)a; B = C = 0; OnA = 1f; OnB = OnC = 0f; }
        /// <summary>t: how far from a to b.</summary>
        public Weight(int a, int b, float t) { A = (byte)a; B = (byte)b; C = 0; OnB = Mathf.Clamp01(t); OnA = 1f - OnB; OnC = 0f; }
    }

    /// <summary>
    /// Builds a mesh for CurseLit.shader out of boxes, turned shapes, tubes and cloth. Choose what it's made of with Use and
    /// where it goes with Place, then add shapes. Plain arrays, so it can work on another thread.
    /// </summary>
    public sealed class Carpenter
    {
        public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
        /// <summary>rgb: colour. a: how glossy.</summary>
        public readonly List<Color> Colors = new List<Color>();
        /// <summary>x, y: where on the material, in metres. z: Stuff. w: something more about it.</summary>
        public readonly List<Vector4> Paint = new List<Vector4>();
        public readonly List<int> Triangles = new List<int>();
        /// <summary>For a Rig: the bones each point hangs on. Empty unless Hang says so.</summary>
        public readonly List<Weight> Weights = new List<Weight>();
        public System.Func<Vector3, Weight> Hang;

        public Pose Place = Pose.None;
        Color color = Color.white;
        float stuff, more;

        public Carpenter Use(Stuff kind, Color c, float gloss = 0.3f, float extra = 0f)
        {
            stuff = (float)kind; more = extra;
            color = c; color.a = gloss;
            return this;
        }

        public Carpenter Put(Vector3 at, float yaw = 0f) { Place = Pose.Turn(at, 0f, yaw); return this; }
        public Carpenter Put(Pose p) { Place = p; return this; }

        public int Point(Vector3 p, Vector3 n, float u, float v) => Point(p, n, u, v, color);

        public int Point(Vector3 p, Vector3 n, float u, float v, Color c)
        {
            Points.Add(Place.Out(p)); Normals.Add(Place.Way(n)); Colors.Add(c); Paint.Add(new Vector4(u, v, stuff, more));
            if (Hang != null) Weights.Add(Hang(Points[Points.Count - 1]));
            return Points.Count - 1;
        }

        /// <summary>A triangle, turned so that it's seen from the side its points' normals are on.</summary>
        public void Triangle(int a, int b, int c)
        {
            var n = Normals[a] + Normals[b] + Normals[c];
            var face = Vector3.Cross(Points[b] - Points[a], Points[c] - Points[a]);
            if (face.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(face, n) < 0f) { int t = b; b = c; c = t; }
            Triangles.Add(a); Triangles.Add(b); Triangles.Add(c);
        }

        public void Quad(int a, int b, int c, int d) { Triangle(a, b, c); Triangle(a, c, d); }

        /// <summary>A flat rectangle: its middle, half its width along x and half its height along y. Seen from x cross y... whichever side `front` is on.</summary>
        public void Panel(Vector3 at, Vector3 x, Vector3 y, Vector3 front, float u0 = 0f, float v0 = 0f, float u1 = -1f, float v1 = -1f)
        {
            if (u1 < 0f && v1 < 0f && u0 == 0f && v0 == 0f) { u1 = x.magnitude * 2f; v1 = y.magnitude * 2f; }
            var n = front.normalized;
            Quad(Point(at - x - y, n, u0, v0), Point(at - x + y, n, u0, v1), Point(at + x + y, n, u1, v1), Point(at + x - y, n, u1, v0));
        }

        /// <summary>A box with its edges taken off. The grain runs along its longest side.</summary>
        public void Box(Vector3 at, Vector3 size, float edge = 0.008f)
        {
            Vector3 h = size / 2f, i = new Vector3(h.x - edge, h.y - edge, h.z - edge);
            float shift = (at.x * 3.7f + at.y * 5.3f + at.z * 7.1f) % 1f * 3f; // no two boards alike
            var corner = new int[8, 3];
            for (int c = 0; c < 8; c++)
            {
                Vector3 s = new Vector3((c & 1) == 0 ? -1f : 1f, (c & 2) == 0 ? -1f : 1f, (c & 4) == 0 ? -1f : 1f);
                for (int axis = 0; axis < 3; axis++)
                {
                    var n = axis == 0 ? new Vector3(s.x, 0f, 0f) : axis == 1 ? new Vector3(0f, s.y, 0f) : new Vector3(0f, 0f, s.z);
                    var p = new Vector3(axis == 0 ? h.x * s.x : i.x * s.x, axis == 1 ? h.y * s.y : i.y * s.y, axis == 2 ? h.z * s.z : i.z * s.z);
                    float a = axis == 0 ? p.y : p.x, b = axis == 2 ? p.y : p.z, sa = axis == 0 ? size.y : size.x, sb = axis == 2 ? size.y : size.z;
                    bool along = sa >= sb;
                    corner[c, axis] = Point(at + p, n, (along ? a : b) + shift, (along ? b : a) + shift);
                }
            }
            for (int axis = 0; axis < 3; axis++)
            {
                int one = 1 << (axis + 1) % 3, two = 1 << (axis + 2) % 3;
                for (int s = 0; s < 2; s++)
                {
                    int o = s << axis;
                    Quad(corner[o, axis], corner[o | one, axis], corner[o | one | two, axis], corner[o | two, axis]);
                }
                if (edge <= 0f) continue;
                // The edges that run along this axis, between the faces of the other two.
                for (int s = 0; s < 4; s++)
                {
                    int o = ((s & 1) != 0 ? one : 0) | ((s & 2) != 0 ? two : 0), e = o | 1 << axis;
                    Quad(corner[o, (axis + 1) % 3], corner[e, (axis + 1) % 3], corner[e, (axis + 2) % 3], corner[o, (axis + 2) % 3]);
                }
            }
            if (edge > 0f) for (int c = 0; c < 8; c++) Triangle(corner[c, 0], corner[c, 1], corner[c, 2]);
        }

        /// <summary>Something turned on a lathe, standing at `at`: pairs of radius and height, from the bottom up. Sharp where a pair is given twice.</summary>
        public void Lathe(Vector3 at, int sides, params float[] outline)
        {
            int n = outline.Length / 2;
            var rings = new int[n];
            float along = 0f;
            for (int i = 0; i < n; i++)
            {
                float r = outline[i * 2], y = outline[i * 2 + 1];
                int a = i, b = i;
                while (a > 0 && Same(outline, a, i)) a--;
                while (b < n - 1 && Same(outline, b, i)) b++;
                if (i > 0 && Same(outline, i - 1, i)) a = i; else if (i < n - 1 && Same(outline, i + 1, i)) b = i;
                float dr = outline[b * 2] - outline[a * 2], dy = outline[b * 2 + 1] - outline[a * 2 + 1];
                var slope = new Vector2(dy, -dr).normalized;
                if (i > 0) along += new Vector2(r - outline[i * 2 - 2], y - outline[i * 2 - 1]).magnitude;
                rings[i] = Points.Count;
                for (int s = 0; s <= sides; s++)
                {
                    float t = s * Mathf.PI * 2f / sides, c = Mathf.Cos(t), d = Mathf.Sin(t);
                    Point(at + new Vector3(c * r, y, d * r), new Vector3(c * slope.x, slope.y, d * slope.x), t * Mathf.Max(r, 0.05f), along);
                }
                if (i == 0 || Same(outline, i - 1, i)) continue;
                for (int s = 0; s < sides; s++) Quad(rings[i - 1] + s, rings[i] + s, rings[i] + s + 1, rings[i - 1] + s + 1);
            }
        }

        static bool Same(float[] o, int a, int b) => Mathf.Abs(o[a * 2] - o[b * 2]) < 1e-5f && Mathf.Abs(o[a * 2 + 1] - o[b * 2 + 1]) < 1e-5f;

        /// <summary>A round bar through these points. `flat`: how deep it is compared to how wide, seen along `front`.</summary>
        public void Tube(Vector3[] path, float[] radii, int sides = 8, float flat = 1f, Vector3 front = default, bool caps = true)
        {
            int n = path.Length, first = Points.Count;
            var side = Vector3.zero;
            float along = 0f;
            for (int i = 0; i < n; i++)
            {
                var way = (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                if (i == 0) side = Vector3.Cross(front.sqrMagnitude > 0f ? front : Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.forward, way).normalized;
                else { side = (side - way * Vector3.Dot(side, way)).normalized; along += (path[i] - path[i - 1]).magnitude; }
                var deep = Vector3.Cross(way, side);
                float slope = i > 0 && i < n - 1 ? (radii[i - 1] - radii[i + 1]) / Mathf.Max((path[i + 1] - path[i - 1]).magnitude, 0.001f) : 0f;
                for (int s = 0; s <= sides; s++)
                {
                    float t = s * Mathf.PI * 2f / sides, c = Mathf.Cos(t), d = Mathf.Sin(t);
                    Point(path[i] + (side * c + deep * (d * flat)) * radii[i], (side * (c * flat) + deep * d + way * slope).normalized, along, t * radii[i]);
                }
                if (i > 0) for (int s = 0; s < sides; s++) { int a = first + (i - 1) * (sides + 1) + s, b = a + sides + 1; Quad(a, b, b + 1, a + 1); }
            }
            if (!caps) return;
            for (int end = 0; end < 2; end++)
            {
                int i = end == 0 ? 0 : n - 1, ring = first + i * (sides + 1);
                if (radii[i] < 1e-4f) continue;
                var way = (end == 0 ? path[0] - path[1] : path[i] - path[i - 1]).normalized;
                int tip = Point(path[i] + way * radii[i] * 0.35f * flat, way, along, 0f);
                for (int s = 0; s < sides; s++) Triangle(tip, ring + s, ring + s + 1);
            }
        }

        public void Bar(Vector3 a, Vector3 b, float radius, int sides = 8, float end = -1f) => Tube(new[] { a, b }, new[] { radius, end < 0f ? radius : end }, sides);

        /// <summary>The same through rounded bends.</summary>
        public void Bend(Vector3[] path, float[] radii, int sides = 8, int steps = 4, float flat = 1f, Vector3 front = default)
        {
            int last = path.Length - 1, n = last * steps + 1;
            var at = new Vector3[n];
            var r = new float[n];
            for (int i = 0; i < n; i++)
            {
                int k = Mathf.Min(i / steps, last - 1);
                float t = i / (float)steps - k;
                at[i] = Curve(path[Mathf.Max(k - 1, 0)], path[k], path[k + 1], path[Mathf.Min(k + 2, last)], t);
                r[i] = Mathf.Lerp(radii[k], radii[k + 1], t * t * (3f - 2f * t));
            }
            Tube(at, r, sides, flat, front);
        }

        public static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);

        /// <summary>A ball, squashed to these three radii.</summary>
        public void Ball(Vector3 at, Vector3 radii, int sides = 12, int rows = 8) =>
            Skin(sides, rows, true, (u, v) =>
            {
                float a = v * Mathf.PI, b = u * Mathf.PI * 2f;
                return at + new Vector3(Mathf.Sin(a) * Mathf.Cos(b) * radii.x, -Mathf.Cos(a) * radii.y, Mathf.Sin(a) * Mathf.Sin(b) * radii.z);
            }, null, radii.x * 6f, radii.y * 3f);

        /// <summary>
        /// Any surface: where it is for u and v from 0 to 1. closed: u goes all the way round. It's seen from the side that
        /// u cross v points to. tint: its colour there, if it isn't the same all over.
        /// </summary>
        public void Skin(int across, int up, bool closed, System.Func<float, float, Vector3> at, System.Func<float, float, Color> tint = null, float wide = 1f, float tall = 1f, bool both = false)
        {
            int first = Points.Count;
            const float e = 0.004f;
            for (int j = 0; j <= up; j++)
                for (int i = 0; i <= across; i++)
                {
                    float u = i / (float)across, v = j / (float)up, u0 = u - e, u1 = u + e, v0 = Mathf.Max(0.0005f, v - e), v1 = Mathf.Min(0.9995f, v + e);
                    if (closed) { u0 = Mathf.Repeat(u0, 1f); u1 = Mathf.Repeat(u1, 1f); } else { u0 = Mathf.Max(0f, u0); u1 = Mathf.Min(1f, u1); }
                    float vm = Mathf.Clamp(v, 0.01f, 0.99f); // not quite at the ends: many surfaces come to a point there
                    var n = Unit(Vector3.Cross(at(u, v1) - at(u, v0), at(u1, vm) - at(u0, vm)));
                    Point(at(u, v), n, u * wide, v * tall, tint == null ? color : tint(u, v));
                }
            for (int j = 0; j < up; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = first + j * (across + 1) + i, b = a + across + 1;
                    Quad(a, b, b + 1, a + 1);
                }
            if (!both) return;
            // And the back of it.
            int count = (across + 1) * (up + 1), back = Points.Count;
            for (int k = 0; k < count; k++)
            {
                Points.Add(Points[first + k]); Normals.Add(-Normals[first + k]); Colors.Add(Colors[first + k]); Paint.Add(Paint[first + k]);
                if (Hang != null) Weights.Add(Weights[first + k]);
            }
            for (int j = 0; j < up; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = back + j * (across + 1) + i, b = a + across + 1;
                    Quad(a, b, b + 1, a + 1);
                }
        }

        /// <summary>Unity's own `normalized` gives up on anything as short as these.</summary>
        static Vector3 Unit(Vector3 v) { float m = v.magnitude; return m > 1e-18f ? v / m : Vector3.up; }

        /// <summary>The same number for the same i, 0 to 1.</summary>
        public static float Odd(float i, float seed = 0f)
        {
            float v = Mathf.Sin(i * 12.9898f + seed * 78.233f + 1.7f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }
    }
}
