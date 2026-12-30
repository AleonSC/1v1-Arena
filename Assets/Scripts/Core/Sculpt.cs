using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a mesh out of simple shapes in vertex colours: tubes, blobs, boxes, spikes, leaves. For models that would take
/// dozens of primitives. Uses its own random numbers, so the same seed makes the same mesh on both machines online.
/// </summary>
public class Sculpt
{
    readonly List<Vector3> verts = new List<Vector3>(), normals = new List<Vector3>();
    readonly List<Color> colors = new List<Color>();
    readonly List<int> tris = new List<int>();
    readonly System.Random random;

    public Sculpt(int seed = 1) => random = new System.Random(seed);

    public int Count => verts.Count;
    public float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
    public bool Chance(float p) => random.NextDouble() < p;
    public Color Vary(Color c, float amount) => Make.Shade(c, 1f + Range(-amount, amount));
    public Vector3 Direction() => new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)).normalized;

    int Vertex(Vector3 at, Vector3 normal, Color c)
    {
        verts.Add(at); normals.Add(normal); colors.Add(c);
        return verts.Count - 1;
    }

    /// <summary>A triangle seen from the side `outward` points to.</summary>
    void Triangle(int a, int b, int c, Vector3 outward)
    {
        if (Vector3.Dot(Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]), outward) < 0f) { int t = b; b = c; c = t; }
        tris.Add(a); tris.Add(b); tris.Add(c);
    }

    /// <summary>
    /// A limb, branch or bone through a list of points. `radii`: how thick it is at each. `flat`: its depth compared to
    /// its width, seen along `front`. A radius of zero makes a sharp end.
    /// </summary>
    public Sculpt Tube(Vector3[] path, float[] radii, Color c, int sides = 6, float flat = 1f, Vector3 front = default, Color? tip = null)
    {
        var rings = new int[path.Length];
        var side = Vector3.zero;
        for (int i = 0; i < path.Length; i++)
        {
            var along = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            if (i == 0)
            {
                var hint = front.sqrMagnitude > 0f ? front : Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.forward;
                side = Vector3.Cross(hint, along).normalized;
            }
            else side = (side - along * Vector3.Dot(side, along)).normalized; // carried along, so it doesn't twist
            var deep = Vector3.Cross(along, side);
            var tint = tip.HasValue ? Color.Lerp(c, tip.Value, i / (path.Length - 1f)) : c;
            float slope = i + 1 < path.Length && i > 0 ? (radii[i - 1] - radii[i + 1]) / Mathf.Max((path[i + 1] - path[i - 1]).magnitude, 0.001f) : 0f;
            rings[i] = verts.Count;
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                Vector3 across = side * Mathf.Cos(a), depth = deep * Mathf.Sin(a);
                Vertex(path[i] + (across + depth * flat) * radii[i], (across * flat + depth + along * slope).normalized, tint);
            }
            if (i == 0) continue;
            var middle = (path[i] + path[i - 1]) * 0.5f;
            for (int s = 0; s < sides; s++)
            {
                int a = rings[i - 1] + s, b = rings[i - 1] + (s + 1) % sides, d = rings[i] + s, e = rings[i] + (s + 1) % sides;
                var outward = (verts[a] + verts[b] + verts[d] + verts[e]) * 0.25f - middle;
                Triangle(a, b, d, outward);
                Triangle(b, e, d, outward);
            }
        }
        for (int end = 0; end < 2; end++)
        {
            int i = end == 0 ? 0 : path.Length - 1, ring = rings[i];
            if (radii[i] <= 0.0001f) continue;
            var outward = (end == 0 ? path[0] - path[1] : path[i] - path[i - 1]).normalized;
            int centre = Vertex(path[i] + outward * radii[i] * 0.35f, outward, colors[ring]);
            for (int s = 0; s < sides; s++) Triangle(centre, ring + s, ring + (s + 1) % sides, outward);
        }
        return this;
    }

    /// <summary>A tube through these points with rounded bends: `steps` rings between each pair.</summary>
    public Sculpt Bend(Vector3[] path, float[] radii, Color c, int sides = 8, int steps = 3)
    {
        int last = path.Length - 1, n = last * steps + 1;
        var at = new Vector3[n];
        var r = new float[n];
        for (int i = 0; i < n; i++)
        {
            int k = Mathf.Min(i / steps, last - 1);
            float t = i / (float)steps - k;
            Vector3 a = path[Mathf.Max(k - 1, 0)], b = path[k], d = path[k + 1], e = path[Mathf.Min(k + 2, last)];
            at[i] = 0.5f * (2f * b + (d - a) * t + (2f * a - 5f * b + 4f * d - e) * t * t + (3f * b - a - 3f * d + e) * t * t * t);
            r[i] = Mathf.Lerp(radii[k], radii[k + 1], t);
        }
        return Tube(at, r, c, sides);
    }

    public Sculpt Spike(Vector3 from, Vector3 to, float radius, Color c, int sides = 4, Color? tip = null) =>
        Tube(new[] { from, Vector3.Lerp(from, to, 0.5f), to }, new[] { radius, radius * 0.6f, 0f }, c, sides, 1f, default, tip);

    public Sculpt Blob(Vector3 centre, Vector3 radii, Color c, Quaternion? turn = null, int sides = 10, int rows = 7)
    {
        var rot = turn ?? Quaternion.identity;
        int start = verts.Count;
        for (int r = 0; r <= rows; r++)
            for (int s = 0; s < sides; s++)
            {
                float a = r * Mathf.PI / rows, b = s * Mathf.PI * 2f / sides;
                var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                Vertex(centre + rot * Vector3.Scale(d, radii), (rot * new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z)).normalized, c);
            }
        for (int r = 0; r < rows; r++)
            for (int s = 0; s < sides; s++)
            {
                int a = start + r * sides + s, b = start + r * sides + (s + 1) % sides, d = a + sides, e = b + sides;
                var outward = verts[a] + verts[b] + verts[d] + verts[e] - centre * 4f;
                if (r > 0) Triangle(a, b, d, outward);
                if (r < rows - 1) Triangle(b, e, d, outward);
            }
        return this;
    }

    /// <summary>`taper`: how big the top is compared to the bottom.</summary>
    public Sculpt Box(Vector3 centre, Vector3 size, Color c, Quaternion? turn = null, float taper = 1f)
    {
        var rot = turn ?? Quaternion.identity;
        Vector3 Corner(int x, int y, int z) => centre + rot * new Vector3(x * size.x * (y > 0 ? taper : 1f), y * size.y, z * size.z * (y > 0 ? taper : 1f)) * 0.5f;
        for (int axis = 0; axis < 3; axis++)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(int u, int v) => axis == 0 ? Corner(s, u, v) : axis == 1 ? Corner(u, s, v) : Corner(u, v, s);
                Face(At(-1, -1), At(1, -1), At(1, 1), At(-1, 1), At(0, 0) - centre, c);
            }
        return this;
    }

    /// <summary>A flat slab with this outline (in its own X and Y, going round), `thick` deep.</summary>
    public Sculpt Plate(Vector3 origin, Quaternion turn, Vector2[] outline, float thick, Color c)
    {
        int n = outline.Length;
        var middle = Vector2.zero;
        foreach (var p in outline) middle += p / n;
        Vector3 At(Vector2 p, float z) => origin + turn * new Vector3(p.x, p.y, z);
        for (int i = 0; i < n; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % n];
            for (int side = -1; side <= 1; side += 2) Fan(At(middle, side * thick / 2f), At(a, side * thick / 2f), At(b, side * thick / 2f), c, c, c, turn * new Vector3(0, 0, side));
            Face(At(a, -thick / 2f), At(b, -thick / 2f), At(b, thick / 2f), At(a, thick / 2f), turn * ((a + b) / 2f - middle), c);
        }
        return this;
    }

    /// <summary>A flat four-cornered face seen from one side.</summary>
    public Sculpt Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color color)
    {
        var n = Vector3.Cross(b - a, c - a).normalized;
        if (Vector3.Dot(n, outward) < 0f) n = -n;
        int i = Vertex(a, n, color);
        Vertex(b, n, color); Vertex(c, n, color); Vertex(d, n, color);
        Triangle(i, i + 1, i + 2, n);
        Triangle(i, i + 2, i + 3, n);
        return this;
    }

    /// <summary>Rolling ground: a grid of `nx` by `nz` cells whose height and colour depend on where they are.</summary>
    public Sculpt Sheet(float x0, float z0, float width, float depth, int nx, int nz, System.Func<float, float, float> height, System.Func<float, float, Color> tint)
    {
        int start = verts.Count;
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                float x = x0 + width * i / nx, z = z0 + depth * j / nz;
                const float e = 0.03f;
                var slope = new Vector3(height(x - e, z) - height(x + e, z), 2f * e, height(x, z - e) - height(x, z + e));
                Vertex(new Vector3(x, height(x, z), z), slope.normalized, tint(x, z));
            }
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = start + j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                Triangle(a, b, c, Vector3.up);
                Triangle(b, d, c, Vector3.up);
            }
        return this;
    }

    /// <summary>A surface that was worked out elsewhere. `faces`: four corners for each, going round.</summary>
    public Sculpt Patch(Vector3[] at, Vector3[] outward, Color[] tint, int[] faces)
    {
        int start = verts.Count;
        for (int i = 0; i < at.Length; i++) Vertex(at[i], outward[i], tint[i]);
        for (int i = 0; i < faces.Length; i += 4)
        {
            int a = start + faces[i], b = start + faces[i + 1], c = start + faces[i + 2], d = start + faces[i + 3];
            var n = normals[a] + normals[b] + normals[c] + normals[d];
            Triangle(a, b, c, n);
            Triangle(a, c, d, n);
        }
        return this;
    }

    /// <summary>A leaf or blade: a pointed sliver from `root` to `tip`. For two-sided looks. `sway`: how much the wind moves its tip.</summary>
    public Sculpt Leaf(Vector3 root, Vector3 tip, Vector3 width, Vector3 normal, Color c, float sway = 0f, float widest = 0.45f, float dark = 0.55f)
    {
        var middle = Vector3.Lerp(root, tip, widest);
        var low = UI.Alpha(Make.Shade(c, dark), 0f);
        int a = Vertex(root, normal, low), b = Vertex(middle - width * 0.5f, normal, UI.Alpha(c, sway * widest)),
            d = Vertex(middle + width * 0.5f, normal, UI.Alpha(c, sway * widest)), e = Vertex(tip, normal, UI.Alpha(Make.Shade(c, 1.15f), sway));
        Triangle(a, b, d, normal);
        Triangle(b, e, d, normal);
        return this;
    }

    /// <summary>One flat triangle with a colour at each corner.</summary>
    public Sculpt Fan(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc, Vector3 normal)
    {
        normal = normal.normalized;
        int i = Vertex(a, normal, ca);
        Vertex(b, normal, cb); Vertex(c, normal, cc);
        Triangle(i, i + 1, i + 2, normal);
        return this;
    }

    /// <summary>A tuft of rough hair: a flattened spike, bent halfway.</summary>
    public Sculpt Tuft(Vector3 root, Vector3 along, Vector3 droop, float width, Color c) =>
        Tube(new[] { root, root + along * 0.5f, root + along + droop }, new[] { width, width * 0.72f, 0f }, c, 4, 0.4f, Vector3.Cross(along, droop + new Vector3(0.01f, 0.02f, 0.03f)), Make.Shade(c, 1.35f));

    /// <summary>`name` must not start with a primitive's name, or the Mirror would send it as one.</summary>
    public Mesh Build(string name)
    {
        var m = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
        if (verts.Count > 65535) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        var tangents = new List<Vector4>(normals.Count); // any will do: the looks only need something square to the normal
        foreach (var n in normals)
        {
            var t = Vector3.Cross(Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right, n).normalized;
            tangents.Add(new Vector4(t.x, t.y, t.z, -1f));
        }
        m.SetVertices(verts);
        m.SetNormals(normals);
        m.SetTangents(tangents);
        m.SetColors(colors);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }
}
