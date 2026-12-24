using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds one mesh out of many shapes, each with its own skin and paint. Sizes are in metres and surfaces
/// line up by themselves: a texture's place follows from where the shape stands. Paint's alpha is the shine:
/// 0 = dull, 0.5 = as the skin comes, 1 = polished.
/// </summary>
public sealed class Sculptor
{
    /// <summary>A cross-section of a Loft: half its width and depth. Square: 0 = round, 1 = nearly a box.</summary>
    public struct Ring
    {
        public Vector3 At;
        public float X, Z, Square;
        public Ring(float x, float y, float z, float rx, float rz, float square = 0f) { At = new Vector3(x, y, z); X = rx; Z = rz; Square = square; }
        public Ring(Vector3 at, float r) { At = at; X = Z = r; Square = 0f; }
    }

    readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
    readonly List<Vector4> alongs = new List<Vector4>(), uvs = new List<Vector4>(), anims = new List<Vector4>();
    readonly List<Color32> paints = new List<Color32>();
    readonly List<Skin> skins = new List<Skin>();
    readonly List<List<int>> faces = new List<List<int>>();
    readonly Stack<Matrix4x4> frames = new Stack<Matrix4x4>();
    Matrix4x4 frame = Matrix4x4.identity, turn = Matrix4x4.identity; // turn: the same for normals
    List<int> into;
    Color32 paint;
    Vector4 lamp;
    bool glowing, grained;
    /// <summary>How the shapes added next move: x how far, y phase, z how quickly the wave runs along them, w speed (below 0: hops when the crowd cheers).</summary>
    public Vector4 Sway;

    public int VertexCount => points.Count;

    // ---------------------------------------------------------------- state

    public Sculptor Use(Skin skin, Color color, float shine = 0.5f)
    {
        int i = skins.IndexOf(skin);
        if (i < 0) { i = skins.Count; skins.Add(skin); faces.Add(new List<int>()); }
        into = faces[i];
        glowing = skin == Skin.Lamp;
        grained = skin == Skin.Wood || skin == Skin.Planks || skin == Skin.Metal;
        paint = new Color(color.r, color.g, color.b, shine);
        return this;
    }

    /// <summary>Another colour for the points added next, on the same skin.</summary>
    public void Paint(Color color) { byte shine = paint.a; paint = color; paint.a = shine; }

    /// <summary>The shapes added next give off light. kind: 0 steady, 1 television, 2 LEDs, 3 flame, 4 changing colours.</summary>
    public Sculptor Lamp(Color color, float strength, int kind = 0, float seed = 0f)
    {
        Use(Skin.Lamp, color);
        lamp = new Vector4(0f, seed, strength, kind);
        return this;
    }

    /// <summary>Until Pop, shapes are placed relative to this.</summary>
    public Sculptor Push(Vector3 pos, Vector3 euler = default, float scale = 1f) => Push(pos, Quaternion.Euler(euler), Vector3.one * scale);

    public Sculptor Push(Vector3 pos, Quaternion rot, Vector3 scale)
    {
        frames.Push(frame);
        frame = frame * Matrix4x4.TRS(pos, rot, scale);
        turn = frame.inverse.transpose;
        return this;
    }

    public Sculptor Pop() { frame = frames.Pop(); turn = frame.inverse.transpose; return this; }

    // ---------------------------------------------------------------- the basics

    /// <summary>u and v are the directions in which the texture runs.</summary>
    public int Point(Vector3 p, Vector3 n, Vector3 u, Vector3 v, float s, float t)
    {
        points.Add(frame.MultiplyPoint3x4(p));
        n = Unit(turn.MultiplyVector(n), Vector3.up);
        u = Unit(frame.MultiplyVector(u), Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right));
        normals.Add(n);
        float hand = Vector3.Dot(Vector3.Cross(n, u), frame.MultiplyVector(v)) < 0f ? -1f : 1f;
        alongs.Add(new Vector4(u.x, u.y, u.z, hand));
        uvs.Add(new Vector4(s, t, 0f, 0f));
        anims.Add(glowing ? lamp : Sway);
        paints.Add(paint);
        return points.Count - 1;
    }

    /// <summary>Like Vector3.normalized, which gives up on the short vectors that small curved parts come with.</summary>
    static Vector3 Unit(Vector3 v, Vector3 otherwise)
    {
        float most = Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        return most > 1e-12f ? (v / most).normalized : otherwise.normalized;
    }

    /// <summary>The front is wherever the normals point, so the order of the corners doesn't matter.</summary>
    public void Tri(int a, int b, int c)
    {
        var face = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
        if (face.sqrMagnitude < 1e-14f) return;
        into.Add(a);
        if (Vector3.Dot(face, normals[a] + normals[b] + normals[c]) >= 0f) { into.Add(b); into.Add(c); }
        else { into.Add(c); into.Add(b); }
    }

    public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

    /// <summary>A flat four-sided face, corners in order round the edge, facing `toward`.</summary>
    public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 toward)
    {
        var u = (b - a).normalized;
        var n = Vector3.Cross(b - a, d - a);
        if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - b, d - b);
        n.Normalize();
        if (Vector3.Dot(n, toward) < 0f) n = -n;
        var v = Vector3.Cross(n, u);
        if (Vector3.Dot(v, d - a) < 0f) v = -v;
        int P(Vector3 p) => Point(p, n, u, v, Vector3.Dot(p, u), Vector3.Dot(p, v));
        Quad(P(a), P(b), P(c), P(d));
    }

    /// <summary>A flat face whose texture is stretched to fit it exactly (screens, pictures).</summary>
    public void Fitted(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 toward)
    {
        var n = Vector3.Cross(b - a, d - a).normalized;
        if (Vector3.Dot(n, toward) < 0f) n = -n;
        Quad(Point(a, n, b - a, d - a, 0, 0), Point(b, n, b - a, d - a, 1, 0), Point(c, n, b - a, d - a, 1, 1), Point(d, n, b - a, d - a, 0, 1));
    }

    // ---------------------------------------------------------------- boxes

    static readonly Vector3[] Axes = { Vector3.right, Vector3.up, Vector3.forward };

    /// <summary>A box by its edges, in any order, with softened corners.</summary>
    public Sculptor Box(float x0, float x1, float y0, float y1, float z0, float z1, float bevel = 0.012f)
    {
        var lo = new Vector3(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Min(z0, z1));
        var hi = new Vector3(Mathf.Max(x0, x1), Mathf.Max(y0, y1), Mathf.Max(z0, z1));
        var size = hi - lo;
        bevel = Mathf.Min(bevel, Mathf.Min(size.x, size.y, size.z) * 0.45f);

        // Every corner has one point for each of the three faces that meet there, a bevel's width from the edge.
        int first = points.Count;
        for (int axis = 0; axis < 3; axis++)
        {
            // Texture runs along x (or z on the sides); wood and planks along the longer side.
            int ua = axis == 0 ? 2 : 0, va = axis == 1 ? 2 : 1;
            bool grain = grained && size[va] > size[ua] * 1.2f;
            if (grain) { int swap = ua; ua = va; va = swap; }
            for (int side = 0; side < 2; side++)
            {
                var n = Axes[axis] * (side == 0 ? -1f : 1f);
                for (int k = 0; k < 4; k++)
                {
                    int ku = k & 1, kv = k >> 1;
                    var p = Vector3.zero;
                    p[axis] = side == 0 ? lo[axis] : hi[axis];
                    p[ua] = ku == 0 ? lo[ua] + bevel : hi[ua] - bevel;
                    p[va] = kv == 0 ? lo[va] + bevel : hi[va] - bevel;
                    Point(p, n, Axes[ua], Axes[va], p[ua] + (grain ? lo[va] * 3.7f : 0f), p[va] + (grain ? lo[ua] * 1.3f : 0f));
                }
                int at = first + (axis * 2 + side) * 4;
                Quad(at, at + 1, at + 3, at + 2);
            }
        }
        if (bevel <= 0.0001f) return this;

        // Which point belongs to which corner: work it out again from the positions.
        int Corner(int axis, int cx, int cy, int cz)
        {
            var c = new[] { cx, cy, cz };
            int ua = axis == 0 ? 2 : 0, va = axis == 1 ? 2 : 1;
            if (grained && size[va] > size[ua] * 1.2f) { int swap = ua; ua = va; va = swap; }
            return first + (axis * 2 + c[axis]) * 4 + c[ua] + c[va] * 2;
        }
        for (int a = 0; a < 2; a++)
            for (int b = 0; b < 2; b++)
            {
                Quad(Corner(1, 0, a, b), Corner(1, 1, a, b), Corner(2, 1, a, b), Corner(2, 0, a, b)); // edges along x
                Quad(Corner(0, a, 0, b), Corner(0, a, 1, b), Corner(2, a, 1, b), Corner(2, a, 0, b)); // along y
                Quad(Corner(0, a, b, 0), Corner(0, a, b, 1), Corner(1, a, b, 1), Corner(1, a, b, 0)); // along z
                for (int c = 0; c < 2; c++) Tri(Corner(0, a, b, c), Corner(1, a, b, c), Corner(2, a, b, c));
            }
        return this;
    }

    /// <summary>A box round a middle point.</summary>
    public Sculptor Block(Vector3 middle, Vector3 size, float bevel = 0.012f)
    {
        var h = size / 2f;
        return Box(middle.x - h.x, middle.x + h.x, middle.y - h.y, middle.y + h.y, middle.z - h.z, middle.z + h.z, bevel);
    }

    /// <summary>A beam from one point to another. `wide` lies flat, `tall` stands up.</summary>
    public Sculptor Beam(Vector3 from, Vector3 to, float wide, float tall, float bevel = 0.012f, float roll = 0f)
    {
        var d = to - from;
        var up = Mathf.Abs(d.normalized.y) > 0.98f ? Vector3.forward : Vector3.up;
        Push(from, Quaternion.LookRotation(d, up) * Quaternion.Euler(0, 0, roll), Vector3.one);
        Box(-wide / 2f, wide / 2f, -tall / 2f, tall / 2f, 0f, d.magnitude, bevel);
        return Pop();
    }

    // ---------------------------------------------------------------- round things

    /// <summary>
    /// Spins an outline round the Y axis. Outline: (distance from the axis, height) pairs, from the bottom up on
    /// the outside. Corners sharper than about 40 degrees stay sharp.
    /// </summary>
    public Sculptor Lathe(int sides, params float[] outline) => Arc(sides, 0f, 360f, outline);

    /// <summary>Only part of the way round, in degrees.</summary>
    public Sculptor Arc(int sides, float from, float sweep, params float[] outline)
    {
        int n = outline.Length / 2;
        float along = 0f, widest = 0.01f;
        for (int i = 0; i < n; i++) widest = Mathf.Max(widest, outline[i * 2]);
        float round = widest * sweep * Mathf.Deg2Rad;
        Vector2 At(int i) => new Vector2(outline[i * 2], outline[i * 2 + 1]);
        for (int i = 0; i + 1 < n; i++)
        {
            Vector2 a = At(i), b = At(i + 1), d = b - a;
            float length = d.magnitude;
            if (length < 1e-5f) continue;
            var flat = new Vector2(d.y, -d.x) / length;
            Vector2 Soft(int other0, int other1)
            {
                if (other0 < 0 || other1 >= n) return flat;
                var e = At(other1) - At(other0);
                if (e.sqrMagnitude < 1e-9f) return flat;
                var m = new Vector2(e.y, -e.x).normalized;
                return Vector2.Dot(m, flat) > 0.76f ? (m + flat).normalized : flat;
            }
            Vector2 na = Soft(i - 1, i), nb = Soft(i + 1, i + 2);
            int start = points.Count;
            for (int k = 0; k <= sides; k++)
            {
                float t = (from + sweep * k / sides) * Mathf.Deg2Rad, c = Mathf.Cos(t), s = Mathf.Sin(t), u = round * k / sides;
                var run = new Vector3(-s, 0, c);
                var rise = new Vector3(c * d.x, d.y, s * d.x);
                Point(new Vector3(c * a.x, a.y, s * a.x), new Vector3(c * na.x, na.y, s * na.x), run, rise, u, along);
                Point(new Vector3(c * b.x, b.y, s * b.x), new Vector3(c * nb.x, nb.y, s * nb.x), run, rise, u, along + length);
                if (k > 0) { int p = start + k * 2; Quad(p - 2, p, p + 1, p - 1); }
            }
            along += length;
        }
        return this;
    }

    /// <summary>A closed cylinder (or cone) standing on `foot`.</summary>
    public Sculptor Rod(Vector3 foot, float radius, float height, int sides = 16, float top = -1f, float bevel = 0.006f)
    {
        if (top < 0f) top = radius;
        float b = Mathf.Min(bevel, height * 0.3f, radius * 0.4f), bt = Mathf.Min(b, top * 0.4f);
        Push(foot);
        Lathe(sides, 0f, 0f, radius - b, 0f, radius, b, top, height - bt, top - bt, height, 0f, height);
        return Pop();
    }

    /// <summary>A round bar from one point to another.</summary>
    public Sculptor Bar(Vector3 from, Vector3 to, float radius, int sides = 10, float endRadius = -1f, float bevel = 0.003f)
    {
        var d = to - from;
        Push(from, Quaternion.FromToRotation(Vector3.up, d.normalized), Vector3.one);
        Rod(Vector3.zero, radius, d.magnitude, sides, endRadius, bevel);
        return Pop();
    }

    public Sculptor Ball(Vector3 middle, Vector3 radii, int sides = 16)
    {
        int rows = Mathf.Max(4, sides / 2);
        var outline = new float[(rows + 1) * 2];
        for (int i = 0; i <= rows; i++)
        {
            float a = Mathf.PI * (i / (float)rows - 0.5f);
            outline[i * 2] = Mathf.Max(0f, Mathf.Cos(a));
            outline[i * 2 + 1] = Mathf.Sin(a);
        }
        Push(middle, Quaternion.identity, radii);
        Lathe(sides, outline);
        return Pop();
    }

    public Sculptor Ball(Vector3 middle, float radius, int sides = 16) => Ball(middle, Vector3.one * radius, sides);

    /// <summary>
    /// A skin stretched over a row of cross-sections: arms, bodies, bow limbs, ropes. Sections turn to follow the
    /// line through their middles; X stays as close as it can to the right.
    /// </summary>
    public Sculptor Loft(int sides, params Ring[] rings) => Loft(sides, Vector3.right, rings);

    public Sculptor Loft(int sides, Vector3 right, Ring[] rings)
    {
        int n = rings.Length;
        var spots = new Vector3[n, sides + 1];
        var middles = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            var way = (rings[Mathf.Min(i + 1, n - 1)].At - rings[Mathf.Max(i - 1, 0)].At).normalized;
            var x = Vector3.ProjectOnPlane(right, way);
            x = x.sqrMagnitude < 1e-4f ? Vector3.ProjectOnPlane(Vector3.forward, way).normalized : x.normalized;
            right = x;
            var z = Vector3.Cross(x, way);
            middles[i] = rings[i].At;
            for (int k = 0; k <= sides; k++)
            {
                float a = 2f * Mathf.PI * k / sides, c = Mathf.Cos(a), s = Mathf.Sin(a), q = 1f;
                if (rings[i].Square > 0f)
                {
                    float power = Mathf.Lerp(2f, 7f, rings[i].Square);
                    q = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), power) + Mathf.Pow(Mathf.Abs(s), power), -1f / power);
                }
                spots[i, k] = rings[i].At + x * (c * q * rings[i].X) + z * (s * q * rings[i].Z);
            }
        }
        float v = 0f;
        int first = points.Count;
        for (int i = 0; i < n; i++)
        {
            if (i > 0) v += (middles[i] - middles[i - 1]).magnitude;
            float u = 0f;
            for (int k = 0; k <= sides; k++)
            {
                if (k > 0) u += (spots[i, k] - spots[i, k - 1]).magnitude;
                var round = spots[i, (k + 1) % sides] - spots[i, (k + sides - 1) % sides];
                var rise = spots[Mathf.Min(i + 1, n - 1), k] - spots[Mathf.Max(i - 1, 0), k];
                var normal = Vector3.Cross(round, rise);
                var outward = spots[i, k] - middles[i];
                if (normal.sqrMagnitude < 1e-12f) normal = outward.sqrMagnitude > 1e-12f ? outward : rise;
                if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
                Point(spots[i, k], normal, round, rise, u, v);
            }
        }
        for (int i = 0; i + 1 < n; i++)
            for (int k = 0; k < sides; k++)
            {
                int p = first + i * (sides + 1) + k;
                Quad(p, p + 1, p + sides + 2, p + sides + 1);
            }
        for (int end = 0; end < 2; end++) // flat ends
        {
            int i = end == 0 ? 0 : n - 1;
            if (Mathf.Max(rings[i].X, rings[i].Z) < 0.002f) continue;
            var way = (end == 0 ? rings[0].At - rings[1].At : rings[n - 1].At - rings[n - 2].At).normalized;
            Vector3 a = (spots[i, 0] - middles[i]).normalized, b = Vector3.Cross(way, a);
            int centre = Point(middles[i], way, a, b, 0, 0);
            for (int k = 0; k <= sides; k++)
            {
                var d = spots[i, k] - middles[i];
                Point(spots[i, k], way, a, b, Vector3.Dot(d, a), Vector3.Dot(d, b));
                if (k > 0) Tri(centre, centre + k, centre + k + 1);
            }
        }
        return this;
    }

    /// <summary>A bar bent through a row of points.</summary>
    public Sculptor Tube(float radius, int sides, params Vector3[] path)
    {
        var rings = new Ring[path.Length];
        for (int i = 0; i < path.Length; i++) rings[i] = new Ring(path[i], radius);
        return Loft(sides, Vector3.right, rings);
    }

    // ---------------------------------------------------------------- sheets and outlines

    /// <summary>Lay the texture of sheets flat on the ground, rather than along the sheet.</summary>
    public bool FromAbove;

    /// <summary>A surface given by a function of (across, up), both 0..1. Its front is on the side `toward` points to.</summary>
    public Sculptor Sheet(int nu, int nv, Func<float, float, Vector3> f, Vector3 toward, Func<float, float, Color> color = null, Func<float, float, Vector4> sway = null)
    {
        const float e = 0.002f;
        int first = points.Count;
        var keepPaint = paint;
        var keepSway = Sway;
        for (int j = 0; j <= nv; j++)
            for (int i = 0; i <= nu; i++)
            {
                float s = i / (float)nu, t = j / (float)nv;
                Vector3 p = f(s, t), u = f(Mathf.Min(1f, s + e), t) - f(Mathf.Max(0f, s - e), t), v = f(s, Mathf.Min(1f, t + e)) - f(s, Mathf.Max(0f, t - e));
                var n = Vector3.Cross(u, v);
                if (n.sqrMagnitude <= 1e-8f * u.sqrMagnitude * v.sqrMagnitude) n = toward;
                if (Vector3.Dot(n, toward) < 0f) n = -n;
                if (color != null) { var c = color(s, t); paint = new Color(c.r, c.g, c.b, keepPaint.a / 255f); }
                if (sway != null) Sway = sway(s, t);
                // Measured along the middle, so textures keep their size without tracing every row.
                if (FromAbove) Point(p, n, Vector3.right, Vector3.forward, p.x, p.z);
                else Point(p, n, u, v, Span(f, true, s), Span(f, false, t));
            }
        paint = keepPaint;
        Sway = keepSway;
        for (int j = 0; j < nv; j++)
            for (int i = 0; i < nu; i++)
            {
                int a = first + j * (nu + 1) + i;
                Quad(a, a + 1, a + nu + 2, a + nu + 1);
            }
        return this;
    }

    static float Span(Func<float, float, Vector3> f, bool across, float to)
    {
        Vector3 whole = across ? f(1f, 0.5f) - f(0f, 0.5f) : f(0.5f, 1f) - f(0.5f, 0f);
        return whole.magnitude * to;
    }

    /// <summary>A flat shape cut out of a board: its outline in XY (hollows allowed), from z0 to z1.</summary>
    public Sculptor Cutout(float z0, float z1, params Vector2[] outline)
    {
        float area = 0f;
        int n = outline.Length;
        for (int i = 0; i < n; i++) area += outline[i].x * outline[(i + 1) % n].y - outline[(i + 1) % n].x * outline[i].y;
        if (area < 0f) Array.Reverse(outline = (Vector2[])outline.Clone());
        var cut = Clip(outline);
        foreach (float z in new[] { z0, z1 })
        {
            int first = points.Count;
            var toward = z == Mathf.Max(z0, z1) ? Vector3.forward : Vector3.back;
            foreach (var p in outline) Point(new Vector3(p.x, p.y, z), toward, Vector3.right, Vector3.up, p.x, p.y);
            for (int i = 0; i < cut.Count; i += 3) Tri(first + cut[i], first + cut[i + 1], first + cut[i + 2]);
        }
        float along = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % n], d = b - a;
            var side = new Vector3(d.y, -d.x, 0).normalized;
            float length = d.magnitude;
            var u = new Vector3(d.x, d.y, 0);
            Quad(Point(new Vector3(a.x, a.y, z0), side, u, Vector3.forward, along, z0), Point(new Vector3(b.x, b.y, z0), side, u, Vector3.forward, along + length, z0),
                 Point(new Vector3(b.x, b.y, z1), side, u, Vector3.forward, along + length, z1), Point(new Vector3(a.x, a.y, z1), side, u, Vector3.forward, along, z1));
            along += length;
        }
        return this;
    }

    /// <summary>Cuts an anticlockwise outline into triangles by clipping its ears.</summary>
    static List<int> Clip(Vector2[] p)
    {
        var left = new List<int>();
        var cut = new List<int>();
        for (int i = 0; i < p.Length; i++) left.Add(i);
        float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        for (int guard = 0; left.Count > 3 && guard < 5000; guard++)
        {
            bool found = false;
            for (int i = 0; i < left.Count && !found; i++)
            {
                int a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                if (Turn(p[a], p[b], p[c]) <= 1e-9f) continue;
                bool clear = true;
                foreach (int k in left)
                    if (k != a && k != b && k != c && Turn(p[a], p[b], p[k]) >= 0f && Turn(p[b], p[c], p[k]) >= 0f && Turn(p[c], p[a], p[k]) >= 0f) { clear = false; break; }
                if (!clear) continue;
                cut.Add(a); cut.Add(b); cut.Add(c);
                left.RemoveAt(i);
                found = true;
            }
            if (!found) break;
        }
        if (left.Count >= 3) for (int i = 1; i + 1 < left.Count; i++) { cut.Add(left[0]); cut.Add(left[i]); cut.Add(left[i + 1]); }
        return cut;
    }

    /// <summary>A square with a spray of leaves on it, lit as if it were part of a crown facing `outward`.</summary>
    public void Leaf(Vector3 middle, Vector3 right, Vector3 up, Vector3 outward)
    {
        Quad(Point(middle - right - up, outward, right, up, 0, 0), Point(middle + right - up, outward, right, up, 1, 0),
             Point(middle + right + up, outward, right, up, 1, 1), Point(middle - right + up, outward, right, up, 0, 1));
    }

    /// <summary>A soft square that always faces the camera. kind: 0 smoke, 1 flash, 2 glow, 3 flame. Colour's alpha is how thick it is.</summary>
    public Sculptor Puff(Vector3 middle, float halfWidth, float halfHeight, Color color, int kind, float strength = 1f, float seed = 0f)
    {
        Use(Skin.Puff, color, color.a);
        int first = points.Count;
        var keep = Sway;
        Sway = new Vector4(0f, seed, strength, kind);
        for (int k = 0; k < 4; k++)
        {
            Point(middle, Vector3.up, Vector3.right, Vector3.forward, k == 0 || k == 3 ? -1f : 1f, k < 2 ? -1f : 1f);
            var uv = uvs[uvs.Count - 1];
            uvs[uvs.Count - 1] = new Vector4(uv.x, uv.y, halfWidth, halfHeight);
        }
        Sway = keep;
        into.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        return this;
    }

    // ---------------------------------------------------------------- done

    public Mesh Bake(string name, out Material[] materials)
    {
        var mesh = new Mesh { name = name, indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetTangents(alongs);
        mesh.SetUVs(0, uvs);
        mesh.SetUVs(1, anims);
        mesh.SetColors(paints);
        mesh.subMeshCount = skins.Count;
        materials = new Material[skins.Count];
        for (int i = 0; i < skins.Count; i++)
        {
            mesh.SetTriangles(faces[i], i);
            materials[i] = Skins.Of(skins[i]);
        }
        mesh.RecalculateBounds();
        if (skins.Contains(Skin.Puff) || skins.Contains(Skin.CloudSea)) mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + Vector3.one * (skins.Contains(Skin.CloudSea) ? 80f : 1.5f));
        mesh.UploadMeshData(true);
        return mesh;
    }
}
