using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>What a surface looks like up close. Grit.shader knows these by number, so keep the order.</summary>
public enum Grit { Plain, Cloth, Flesh, Gore, Metal, Rust, Wood, Concrete, Asphalt, Earth, Glass, Glow, Distant, Grass }

/// <summary>
/// Builds a mesh out of boxes, tubes and blobs, each painted with a colour and a Grit. Used by the models in Model.cs.
/// Set the paint with Paint(), move the pen with At(), then add shapes; Bake() makes the mesh.
/// Everything is random but repeatable: the same seed always gives the same mesh, on both machines when online.
/// </summary>
public sealed class ModelBuilder
{
    /// <summary>One cross-section of a Tube: centre, half-width (x), half-depth (z).</summary>
    public struct Ring
    {
        public Vector3 At;
        public float X, Z;
        public Color? Colour;
        public Ring(float x, float y, float z, float halfWidth, float halfDepth, Color? colour = null) { At = new Vector3(x, y, z); X = halfWidth; Z = halfDepth; Colour = colour; }
        public Ring(float y, float radius) : this(0f, y, 0f, radius, radius) { }
    }

    readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
    readonly List<Color> colours = new List<Color>();
    readonly List<Vector2> kinds = new List<Vector2>();
    readonly List<int> triangles = new List<int>();
    readonly System.Random dice;

    Matrix4x4 pen = Matrix4x4.identity;
    Color colour = Color.white;
    Vector2 kind;

    public ModelBuilder(int seed = 0) => dice = new System.Random(seed * 7919 + 17);

    // ---------------------------------------------------------------- pen

    /// <summary>tint: how much of the colour given to the model (Model.Tint) this part takes on.</summary>
    public ModelBuilder Paint(Color c, Grit grit, float glow = 0f, float tint = 0f)
    {
        colour = new Color(c.r, c.g, c.b, tint);
        kind = new Vector2((float)grit, glow);
        return this;
    }

    public ModelBuilder At(Vector3 position, Quaternion rotation, Vector3 scale) { pen = Matrix4x4.TRS(position, rotation, scale); return this; }
    public ModelBuilder At(Vector3 position, Quaternion rotation) => At(position, rotation, Vector3.one);
    public ModelBuilder At(float x, float y, float z, float pitch = 0f, float yaw = 0f, float roll = 0f) => At(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, roll), Vector3.one);
    public ModelBuilder Home() { pen = Matrix4x4.identity; return this; }

    public float Range(float a, float b) => a + (b - a) * (float)dice.NextDouble();
    public int Pick(int count) => dice.Next(count);
    public bool Chance(float p) => dice.NextDouble() < p;
    /// <summary>The colour, a little lighter or darker.</summary>
    public Color Vary(Color c, float amount) => Make.Shade(c, 1f + Range(-amount, amount));

    // ---------------------------------------------------------------- shapes

    int Point(Vector3 p, Vector3 normal, Color c)
    {
        points.Add(pen.MultiplyPoint3x4(p));
        normals.Add(normal);
        colours.Add(c);
        kinds.Add(kind);
        return points.Count - 1;
    }

    int Point(Vector3 p) => Point(p, Vector3.zero, colour); // normal worked out by Bake

    /// <summary>Corners clockwise as seen from the front.</summary>
    public ModelBuilder Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool bothSides = false)
    {
        int i = Point(a); Point(b); Point(c); Point(d);
        Face(i, i + 1, i + 2); Face(i, i + 2, i + 3);
        if (bothSides) Quad(d, c, b, a);
        return this;
    }

    public ModelBuilder Triangle(Vector3 a, Vector3 b, Vector3 c, bool bothSides = false)
    {
        int i = Point(a); Point(b); Point(c);
        Face(i, i + 1, i + 2);
        if (bothSides) Triangle(c, b, a);
        return this;
    }

    void Face(int a, int b, int c) { triangles.Add(a); triangles.Add(b); triangles.Add(c); }

    /// <summary>A box with worn, light-catching edges.</summary>
    public ModelBuilder Box(Vector3 centre, Vector3 size, float bevel = 0.01f)
    {
        var half = size * 0.5f;
        bevel = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.9f);
        int first = points.Count;
        var middle = pen.MultiplyPoint3x4(centre);
        // Each corner gets three points, one per face it touches, pulled in by the bevel on the other two axes.
        for (int corner = 0; corner < 8; corner++)
        {
            var s = new Vector3((corner & 1) != 0 ? 1 : -1, (corner & 2) != 0 ? 1 : -1, (corner & 4) != 0 ? 1 : -1);
            for (int axis = 0; axis < 3; axis++)
            {
                var p = half - Vector3.one * bevel;
                p[axis] = half[axis];
                Point(centre + Vector3.Scale(p, s));
            }
        }
        int P(int corner, int axis) => first + corner * 3 + axis;
        for (int axis = 0; axis < 3; axis++)
        {
            int u = 1 << (axis + 1) % 3, v = 1 << (axis + 2) % 3, n = 1 << axis;
            // The two faces across this axis...
            Side(P(n, axis), P(n | u, axis), P(n | u | v, axis), P(n | v, axis));
            Side(P(v, axis), P(u | v, axis), P(u, axis), P(0, axis));
            // ...and the four edges that run along it.
            int ua = (axis + 1) % 3, va = (axis + 2) % 3;
            Side(P(u, ua), P(u | n, ua), P(u | n, va), P(u, va));
            Side(P(0, va), P(n, va), P(n, ua), P(0, ua));
            Side(P(v, va), P(v | n, va), P(v | n, ua), P(v, ua));
            Side(P(u | v, ua), P(u | v | n, ua), P(u | v | n, va), P(u | v, va));
        }
        for (int corner = 0; corner < 8; corner++) Outward(P(corner, 0), P(corner, 1), P(corner, 2), middle);
        return this;

        void Side(int a, int b, int c, int d) { Outward(a, b, c, middle); Outward(a, c, d, middle); }
    }

    /// <summary>Adds a triangle, wound so it faces away from `inside` (a point in model space).</summary>
    void Outward(int a, int b, int c, Vector3 inside)
    {
        var n = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
        if (Vector3.Dot(n, points[a] + points[b] + points[c] - inside * 3f) >= 0f) Face(a, b, c); else Face(a, c, b);
    }

    /// <summary>
    /// A skin stretched over a stack of rings: limbs, bodies, barrels, branches. square: 0 = round, 1 = nearly a box.
    /// With `from` and `to` (degrees, 0 = +Z, 90 = +X) it only goes part of the way round, seen from both sides.
    /// </summary>
    public ModelBuilder Tube(int sides, Ring[] rings, float square = 0f, bool caps = true, float from = 0f, float to = 360f)
    {
        bool open = to - from < 359f;
        int across = open ? sides + 1 : sides, first = points.Count;
        float power = 1f / (1f + square * 5f);
        var overall = rings[rings.Length - 1].At - rings[0].At;
        bool down = overall.y < 0f; // built from the top: start upside down, so every ring stays in step with the last
        var start = down ? Quaternion.Euler(180f, 0f, 0f) : Quaternion.identity;
        for (int r = 0; r < rings.Length; r++)
        {
            // Lean each ring to follow the line through its neighbours.
            var along = rings[Mathf.Min(r + 1, rings.Length - 1)].At - rings[Mathf.Max(r - 1, 0)].At;
            if (Vector3.Dot(along, overall) < 0f) along = -along; // a rim folding back on itself
            var turn = along.sqrMagnitude > 1e-8f ? Quaternion.FromToRotation(down ? Vector3.down : Vector3.up, along.normalized) * start : start;
            var paint = rings[r].Colour ?? colour;
            if (rings[r].Colour.HasValue) paint.a = colour.a;
            for (int i = 0; i < across; i++)
            {
                float a = (from + (to - from) * i / sides) * Mathf.Deg2Rad, x = Mathf.Sin(a), z = Mathf.Cos(a);
                if (square > 0f)
                {
                    x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), power);
                    z = Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), power);
                }
                Point(rings[r].At + turn * new Vector3(x * rings[r].X, 0f, z * rings[r].Z), Vector3.zero, paint);
            }
        }
        for (int r = 0; r + 1 < rings.Length; r++)
            for (int i = 0; i < sides; i++)
            {
                int a = first + r * across + i, b = first + r * across + (i + 1) % across, c = a + across, d = b + across;
                Face(a, d, c); Face(a, b, d);
            }
        if (open) { Reverse(first); return this; }
        if (caps) { Cap(rings[0], first, sides, false); Cap(rings[rings.Length - 1], first + (rings.Length - 1) * sides, sides, true); }
        return this;
    }

    void Cap(Ring ring, int first, int sides, bool top)
    {
        // Its own points, so the rim stays a crisp edge.
        int start = points.Count;
        for (int i = 0; i < sides; i++) Copy(first + i);
        int middle = Point(ring.At, Vector3.zero, ring.Colour.HasValue ? UI.Alpha(ring.Colour.Value, colour.a) : colour);
        for (int i = 0; i < sides; i++)
            if (top) Face(start + i, start + (i + 1) % sides, middle);
            else Face(start + (i + 1) % sides, start + i, middle);
    }

    void Copy(int i) { points.Add(points[i]); normals.Add(Vector3.zero); colours.Add(colours[i]); kinds.Add(kinds[i]); }

    /// <summary>The back of everything added since `firstPoint`.</summary>
    void Reverse(int firstPoint)
    {
        int count = points.Count, faces = triangles.Count;
        for (int i = firstPoint; i < count; i++) Copy(i);
        for (int t = 0; t < faces; t += 3)
            if (triangles[t] >= firstPoint) Face(triangles[t] + count - firstPoint, triangles[t + 2] + count - firstPoint, triangles[t + 1] + count - firstPoint);
    }

    /// <summary>A stretch of ground, about `step` metres to a square, shaped and painted by position. Neighbouring sheets join up.</summary>
    public ModelBuilder Sheet(float x0, float x1, float z0, float z1, float step, Func<float, float, float> height, Func<float, float, Color> paint)
    {
        int across = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / step)), up = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / step)), first = points.Count;
        for (int j = 0; j <= up; j++)
            for (int i = 0; i <= across; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)across), z = Mathf.Lerp(z0, z1, j / (float)up);
                Point(new Vector3(x, height(x, z), z), Vector3.zero, UI.Alpha(paint(x, z), colour.a));
            }
        for (int j = 0; j < up; j++)
            for (int i = 0; i < across; i++)
            {
                int a = first + j * (across + 1) + i, b = a + 1, c = a + across + 1, d = c + 1;
                Face(a, c, d); Face(a, d, b);
            }
        return this;
    }

    /// <summary>A straight tube from a to b.</summary>
    public ModelBuilder Rod(Vector3 a, Vector3 b, float radiusA, float radiusB = -1f, int sides = 6)
    {
        var d = b - a;
        var old = pen;
        pen = old * Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, d.normalized), Vector3.one);
        Tube(sides, new[] { new Ring(0f, radiusA), new Ring(d.magnitude, radiusB < 0f ? radiusA : radiusB) });
        pen = old;
        return this;
    }

    /// <summary>A ball pulled into shape: `shape` maps each direction to a point, `paint` (optional) colours it.</summary>
    public ModelBuilder Blob(int around, int up, Func<Vector3, Vector3> shape, Func<Vector3, Color> paint = null)
    {
        int first = points.Count;
        for (int j = 0; j <= up; j++)
            for (int i = 0; i < around; i++)
            {
                float a = i * Mathf.PI * 2f / around, b = j * Mathf.PI / up;
                var d = new Vector3(Mathf.Sin(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Cos(a) * Mathf.Sin(b));
                var c = paint != null ? UI.Alpha(paint(d), colour.a) : colour;
                Point(shape(d), Vector3.zero, c);
            }
        for (int j = 0; j < up; j++)
            for (int i = 0; i < around; i++)
            {
                int a = first + j * around + i, b = first + j * around + (i + 1) % around;
                if (j > 0) Face(a, b + around, b);
                if (j < up - 1) Face(a, a + around, b + around);
            }
        return this;
    }

    public ModelBuilder Ball(Vector3 centre, Vector3 radius, int around = 10, int up = 7) => Blob(around, up, d => centre + Vector3.Scale(d, radius));

    // ---------------------------------------------------------------- finishing touches

    /// <summary>Dent and warp everything so far. Points in the same place move together, so nothing tears.</summary>
    public ModelBuilder Rough(float amount, float detail)
    {
        for (int i = 0; i < points.Count; i++)
        {
            var p = points[i] * detail;
            points[i] += new Vector3(Wobble(p, 1.7f), Wobble(p, 9.2f), Wobble(p, 21.4f)) * amount;
        }
        return this;
    }

    /// <summary>Smooth noise, about -1 to 1.</summary>
    public static float Wobble(Vector3 p, float seed)
    {
        float a = Mathf.PerlinNoise(p.x + seed * 3.1f + 100f, p.y + p.z * 0.7f + seed + 100f), b = Mathf.PerlinNoise(p.z + seed * 1.3f + 100f, p.y * 1.1f - p.x * 0.6f + seed * 2.3f + 100f);
        return a + b - 1f;
    }

    /// <summary>Repaint everything so far, given each point and its colour. Good for grime and shadowed corners.</summary>
    public ModelBuilder Recolour(Func<Vector3, Color, Color> paint)
    {
        for (int i = 0; i < points.Count; i++) colours[i] = UI.Alpha(paint(points[i], colours[i]), colours[i].a);
        return this;
    }

    public Mesh Bake(string name)
    {
        for (int t = 0; t < triangles.Count; t += 3)
        {
            int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
            var n = Vector3.Cross(points[b] - points[a], points[c] - points[a]); // longer for bigger triangles, so they count for more
            normals[a] += n; normals[b] += n; normals[c] += n;
        }
        for (int i = 0; i < normals.Count; i++) normals[i] = normals[i].sqrMagnitude > 1e-16f ? (normals[i] * 1e4f).normalized : Vector3.up;

        var mesh = new Mesh { name = name };
        if (points.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetColors(colours);
        mesh.SetUVs(0, kinds);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>A flat card facing -Z whose uv runs 0 to 1, for Haze.shader.</summary>
    public static Mesh Card(string name, bool flat = false)
    {
        var mesh = new Mesh { name = name };
        var corners = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
        mesh.SetVertices(new List<Vector3>(Array.ConvertAll(corners, c => flat ? new Vector3(c.x - 0.5f, 0f, c.y - 0.5f) : new Vector3(c.x - 0.5f, c.y - 0.5f, 0f))));
        var facing = flat ? Vector3.up : Vector3.back;
        mesh.SetNormals(new List<Vector3> { facing, facing, facing, facing });
        mesh.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
        mesh.SetUVs(0, new List<Vector2>(corners));
        mesh.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1.5f); // cards turn in the shader, so allow for every way round
        return mesh;
    }
}
