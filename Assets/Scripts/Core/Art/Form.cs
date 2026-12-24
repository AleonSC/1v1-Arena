using System;
using UnityEngine;

/// <summary>
/// A rounded body to dress: a smooth skin through level cross-sections, with bumps for muscles and folds.
/// Belts, straps, plates and pouches laid on it follow its shape, so nothing pokes through.
/// Places on it are given as (turn, height): turn in degrees, 0 = front, 90 = right.
/// </summary>
public sealed class Form
{
    readonly float[][] keys; // per section: height, sideways, forwards, half width, half depth, squareness
    readonly float[][] slopes;
    readonly float[] marks; // how far along the outline each section is
    readonly Func<float, float, float> bumps;
    /// <summary>How far above the skin the next things are laid: on top of armour, say.</summary>
    public float Base;

    /// <summary>Sections from the bottom up, each higher than the last. bumps(turn, height): how far the skin stands out there.</summary>
    public Form(Func<float, float, float> bumps, params Sculptor.Ring[] rings)
    {
        this.bumps = bumps;
        int n = rings.Length;
        keys = new float[n][]; slopes = new float[n][]; marks = new float[n];
        for (int i = 0; i < n; i++)
        {
            var r = rings[i];
            keys[i] = new[] { r.At.y, r.At.x, r.At.z, r.X, r.Z, r.Square };
            if (i == 0) continue;
            float dy = keys[i][0] - keys[i - 1][0], dx = keys[i][3] - keys[i - 1][3], dz = keys[i][4] - keys[i - 1][4];
            marks[i] = marks[i - 1] + Mathf.Max(1e-4f, Mathf.Sqrt(dy * dy + (dx * dx + dz * dz) * 0.5f));
        }
        for (int i = 0; i < n; i++)
        {
            slopes[i] = new float[6];
            for (int k = 0; k < 6; k++)
            {
                float before = i > 0 ? (keys[i][k] - keys[i - 1][k]) / (marks[i] - marks[i - 1]) : 0f, after = i + 1 < n ? (keys[i + 1][k] - keys[i][k]) / (marks[i + 1] - marks[i]) : before;
                if (i == 0) before = after;
                float a = i > 0 ? marks[i] - marks[i - 1] : 1f, b = i + 1 < n ? marks[i + 1] - marks[i] : 1f;
                slopes[i][k] = (before * b + after * a) / (a + b);
                if (k == 0) slopes[i][k] = Mathf.Min(slopes[i][k], 3f * Mathf.Min(before, after)); // never turns back down
            }
            // A point at either end is a rounded tip, not a spike.
            if ((i == 0 || i == n - 1) && keys[i][3] < 0.004f) { slopes[i][0] = 0f; slopes[i][3] = slopes[i][4] = i == 0 ? 1.2f : -1.2f; }
        }
    }

    // ---------------------------------------------------------------- places

    float Value(int i, int k, float t)
    {
        float h = marks[i + 1] - marks[i], t2 = t * t, t3 = t2 * t;
        return (2f * t3 - 3f * t2 + 1f) * keys[i][k] + (t3 - 2f * t2 + t) * h * slopes[i][k] + (3f * t2 - 2f * t3) * keys[i + 1][k] + (t3 - t2) * h * slopes[i + 1][k];
    }

    void Span(float mark, out int i, out float t)
    {
        i = 0;
        while (i + 2 < marks.Length && mark > marks[i + 1]) i++;
        t = Mathf.Clamp01((mark - marks[i]) / (marks[i + 1] - marks[i]));
    }

    float Mark(float height)
    {
        int i = 0;
        while (i + 2 < keys.Length && height > keys[i + 1][0]) i++;
        float lo = 0f, hi = 1f;
        for (int k = 0; k < 18; k++) { float m = (lo + hi) * 0.5f; if (Value(i, 0, m) < height) lo = m; else hi = m; }
        return Mathf.Lerp(marks[i], marks[i + 1], (lo + hi) * 0.5f);
    }

    Vector3 Bare(float turn, float mark)
    {
        Span(mark, out int i, out float t);
        float a = turn * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a), square = Mathf.Clamp01(Value(i, 5, t)), q = 1f;
        if (square > 0.001f)
        {
            float power = Mathf.Lerp(2f, 7f, square);
            q = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), power) + Mathf.Pow(Mathf.Abs(s), power), -1f / power);
        }
        return new Vector3(Value(i, 1, t) + s * q * Mathf.Max(0f, Value(i, 3, t)), Value(i, 0, t), Value(i, 2, t) + c * q * Mathf.Max(0f, Value(i, 4, t)));
    }

    Vector3 Facing(float turn, float mark)
    {
        float end = marks[marks.Length - 1], e = end * 0.004f, m = Mathf.Clamp(mark, e, end - e);
        var n = Vector3.Cross(Bare(turn + 2f, m) - Bare(turn - 2f, m), Bare(turn, m + e) - Bare(turn, m - e));
        float most = Mathf.Max(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
        return most < 1e-12f ? (mark > end * 0.5f ? Vector3.up : Vector3.down) : (n / most).normalized;
    }

    Vector3 Spot(float turn, float mark, float off)
    {
        var p = Bare(turn, mark);
        off += Base;
        if (bumps != null)
        {
            Span(mark, out int i, out float t);
            off += bumps(Mathf.DeltaAngle(0f, turn), p.y) * Mathf.Clamp01(Mathf.Min(Value(i, 3, t), Value(i, 4, t)) * 30f); // smooth at the tips
        }
        return p + Facing(turn, mark) * off;
    }

    /// <summary>A place on the skin, or `off` above it.</summary>
    public Vector3 At(float turn, float height, float off = 0f) => Spot(turn, Mark(height), off);

    /// <summary>Which way the skin faces there.</summary>
    public Vector3 Facing(Vector2 place) => Facing(place.x, Mark(place.y));

    /// <summary>Until Pop, shapes stand on the skin there: +Z is straight out of it, +Y up along it.</summary>
    public Sculptor Perch(Sculptor s, float turn, float height, float off = 0f, float roll = 0f)
    {
        float m = Mark(height);
        return s.Push(Spot(turn, m, off), Quaternion.LookRotation(Facing(turn, m), Vector3.up) * Quaternion.Euler(0, 0, roll), Vector3.one);
    }

    // ---------------------------------------------------------------- skins

    /// <summary>
    /// The skin itself, all the way round, from one height to another. keen: 0..1, how many more of its faces to
    /// spend on the front than on the back.
    /// </summary>
    public Form Skin(Sculptor s, int sides, int rows, float from = -99f, float to = 99f, float off = 0f, float keen = 0f, Func<float, float, Color> color = null)
    {
        float a = from <= keys[0][0] ? 0f : Mark(from), b = to >= keys[keys.Length - 1][0] ? marks[marks.Length - 1] : Mark(to);
        var spots = new Vector3[rows + 1, sides + 1];
        var facing = new Vector3[rows + 1, sides + 1];
        var paints = color == null ? null : new Color[rows + 1, sides + 1];
        for (int j = 0; j <= rows; j++)
        {
            float mark = Mathf.Lerp(a, b, j / (float)rows);
            for (int i = 0; i <= sides; i++)
            {
                float t = i / (float)sides * 2f - 1f, turn = 180f * (t - keen * Mathf.Sin(t * Mathf.PI) / Mathf.PI);
                spots[j, i] = Spot(turn, mark, off);
                facing[j, i] = Facing(turn, mark);
                if (paints != null) paints[j, i] = color(turn, spots[j, i].y);
            }
        }
        Net(s, spots, facing, true, paints);
        return this;
    }

    /// <summary>A plate or a patch lying on the skin, its rounded edges sunk into it. place: (across, up), both 0..1, to (turn, height).</summary>
    public Form Lay(Sculptor s, int nu, int nv, float thick, Func<float, float, Vector2> place, Func<float, float, float> lift = null, float soft = 0.06f) =>
        Lay(s, nu, nv, thick, place, lift, soft, false);

    /// <summary>A straight-edged plate from one turn to another.</summary>
    public Form Lay(Sculptor s, float turn0, float turn1, float low, float high, float thick, int nu = 12, int nv = 6, Func<float, float, float> lift = null, float corner = 0.25f) =>
        Lay(s, nu, nv, thick, (u, v) =>
        {
            // Rounded corners: the ends of each row draw in near the top and bottom.
            float k = Mathf.Clamp01((Mathf.Abs(v * 2f - 1f) - (1f - corner * 2f)) / Mathf.Max(0.001f, corner * 2f));
            float inset = corner * (1f - Mathf.Sqrt(Mathf.Max(0f, 1f - k * k))) * 0.6f;
            return new Vector2(Mathf.Lerp(turn0, turn1, Mathf.Lerp(inset, 1f - inset, u)), Mathf.Lerp(low, high, v));
        }, lift, 0.06f, false);

    /// <summary>A belt or a cuff right round.</summary>
    public Form Band(Sculptor s, float low, float high, float thick, int sides = 24, int nv = 2, Func<float, float, float> lift = null) =>
        Lay(s, sides, nv, thick, (u, v) => new Vector2(u * 360f - 180f, Mathf.Lerp(low, high, v)), lift, 0.12f, true);

    Form Lay(Sculptor s, int nu, int nv, float thick, Func<float, float, Vector2> place, Func<float, float, float> lift, float soft, bool round)
    {
        // Two extra lines along every edge: one below the skin and one half way up.
        int across = round ? nu + 1 : nu + 5, up = nv + 5;
        var spots = new Vector3[up, across];
        var facing = new Vector3[up, across];
        void Line(int i, int n, out float t, out float k)
        {
            if (i == 0) { t = 0f; k = -1f; }
            else if (i == 1) { t = 0f; k = 0.55f; }
            else if (i == n + 3) { t = 1f; k = 0.55f; }
            else if (i == n + 4) { t = 1f; k = -1f; }
            else { t = Mathf.Lerp(soft, 1f - soft, (i - 2) / (float)n); k = 1f; }
        }
        for (int j = 0; j < up; j++)
            for (int i = 0; i < across; i++)
            {
                Line(j, nv, out float v, out float kv);
                float u = i / (float)nu, ku = 1f;
                if (!round) Line(i, nu, out u, out ku);
                float k = Mathf.Min(ku, kv);
                var at = place(u, v);
                float m = Mark(at.y);
                spots[j, i] = Spot(at.x, m, k < 0f ? -0.004f : (thick + (lift != null ? lift(u, v) : 0f)) * k);
                facing[j, i] = Facing(at.x, m);
            }
        Net(s, spots, facing, round, null);
        return this;
    }

    /// <summary>Hanging cloth with an inside: hems of tunics, capes, hoods. off: how far it hangs from the skin.</summary>
    public Form Drape(Sculptor s, int nu, int nv, float thick, Func<float, float, Vector2> place, Func<float, float, float> off = null, bool round = false)
    {
        int rows = nv * 2 + 2; // down the outside, round the hem and up the inside
        var spots = new Vector3[rows, nu + 1];
        var facing = new Vector3[rows, nu + 1];
        for (int j = 0; j < rows; j++)
        {
            bool inside = j > nv;
            float v = (inside ? rows - 1 - j : j) / (float)nv;
            for (int i = 0; i <= nu; i++)
            {
                float u = i / (float)nu, edge = round ? 1f : Mathf.Min(1f, Mathf.Min(u, 1f - u) * nu * 0.8f);
                var at = place(u, v);
                float m = Mark(at.y);
                spots[j, i] = Spot(at.x, m, (off != null ? off(u, v) : 0f) + (inside ? 0f : thick * (0.35f + 0.65f * edge) * (j == nv ? 0.75f : 1f)));
                facing[j, i] = Facing(at.x, m) * (inside ? -1f : 1f);
            }
        }
        Net(s, spots, facing, round, null);
        return this;
    }

    /// <summary>A strap over the skin through a few places. Its ends disappear into it.</summary>
    public Form Strap(Sculptor s, float wide, float thick, int steps, params Vector2[] way)
    {
        Vector2 Way(float t)
        {
            float x = t * (way.Length - 1);
            int i = Mathf.Min((int)x, way.Length - 2);
            float f = x - i;
            Vector2 p0 = way[Mathf.Max(0, i - 1)], p1 = way[i], p2 = way[i + 1], p3 = way[Mathf.Min(way.Length - 1, i + 2)];
            return 0.5f * (2f * p1 + (p2 - p0) * f + (2f * p0 - 5f * p1 + 4f * p2 - p3) * f * f + (3f * p1 - p0 - 3f * p2 + p3) * f * f * f);
        }
        float h = wide / 2f, r = Mathf.Min(h * 0.4f, thick);
        float[] x = { -h, -h, -h + r, h - r, h, h }, z = { -0.006f, thick * 0.6f, thick, thick, thick * 0.6f, -0.006f };
        var spots = new Vector3[steps + 1, x.Length];
        var facing = new Vector3[steps + 1, x.Length];
        for (int j = 0; j <= steps; j++)
        {
            float t = j / (float)steps;
            var at = Way(t);
            Vector2 a = Way(Mathf.Max(0f, t - 0.01f)), b = Way(Mathf.Min(1f, t + 0.01f));
            var n = Facing(at);
            var side = Vector3.Cross(At(b.x, b.y) - At(a.x, a.y), n).normalized;
            var p = At(at.x, at.y);
            for (int i = 0; i < x.Length; i++)
            {
                spots[j, i] = p + side * x[i] + n * (j == 0 || j == steps ? -0.004f : z[i]);
                facing[j, i] = n * (z[i] > 0f ? 1f : 0.2f) + side * Mathf.Sign(x[i]) * (i == 2 || i == 3 ? 0f : 1f);
            }
        }
        Net(s, spots, facing, false, null);
        return this;
    }

    // ---------------------------------------------------------------- meshes

    /// <summary>A smooth surface through a grid of points. facing: roughly which way it faces at each.</summary>
    public static void Net(Sculptor s, Vector3[,] spots, Vector3[,] facing, bool round, Color[,] paints)
    {
        int rows = spots.GetLength(0), across = spots.GetLength(1), first = s.VertexCount;
        float v = 0f;
        for (int j = 0; j < rows; j++)
        {
            float u = 0f;
            if (j > 0) v += (spots[j, across / 2] - spots[j - 1, across / 2]).magnitude;
            for (int i = 0; i < across; i++)
            {
                if (i > 0) u += (spots[j, i] - spots[j, i - 1]).magnitude;
                int left = i > 0 ? i - 1 : round ? across - 2 : 0, right = i + 1 < across ? i + 1 : round ? 1 : i;
                var along = spots[j, right] - spots[j, left];
                var rise = spots[Mathf.Min(j + 1, rows - 1), i] - spots[Mathf.Max(j - 1, 0), i];
                var n = Vector3.Cross(along, rise);
                if (n.sqrMagnitude < 1e-6f * along.sqrMagnitude * rise.sqrMagnitude || n.sqrMagnitude < 1e-18f) n = facing[j, i];
                else if (Vector3.Dot(n, facing[j, i]) < 0f) n = -n;
                if (paints != null) s.Paint(paints[j, i]);
                s.Point(spots[j, i], n, along, rise, u, v);
            }
        }
        for (int j = 0; j + 1 < rows; j++)
            for (int i = 0; i + 1 < across; i++)
            {
                int p = first + j * across + i;
                s.Quad(p, p + 1, p + across + 1, p + across);
            }
    }
}
