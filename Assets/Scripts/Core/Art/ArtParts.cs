using System;
using UnityEngine;

/// <summary>Things both duels are built from: buildings with windows, plants, sky and far-off landscape.</summary>
public static class ArtParts
{
    public static readonly Color Brass = new Color(0.86f, 0.64f, 0.34f), Iron = new Color(0.2f, 0.2f, 0.215f), Steel = new Color(0.7f, 0.72f, 0.75f);

    public static float Rand(float a, float b) => UnityEngine.Random.Range(a, b);

    /// <summary>The four sides of a building. Rows of windows are counted down from the top edge.</summary>
    public static void Windows(Sculptor s, float x0, float x1, float y0, float y1, float z0, float z1, float bay, float storey, Color c)
    {
        s.Use(Skin.TowerBlock, c);
        float rows = Mathf.Max(1f, Mathf.Round((y1 - y0) / storey));
        void Side(Vector3 a, Vector3 b, Vector3 n)
        {
            float bays = Mathf.Max(1f, Mathf.Round((b - a).magnitude / bay)), from = Mathf.Floor(Rand(0, 900)), top = Mathf.Floor(Rand(0, 900));
            Vector3 u = (b - a).normalized, up = Vector3.up * (y1 - y0);
            s.Quad(s.Point(a, n, u, Vector3.up, from, top - rows), s.Point(b, n, u, Vector3.up, from + bays, top - rows),
                   s.Point(b + up, n, u, Vector3.up, from + bays, top), s.Point(a + up, n, u, Vector3.up, from, top));
        }
        Side(new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), Vector3.forward);
        Side(new Vector3(x1, y0, z0), new Vector3(x0, y0, z0), Vector3.back);
        Side(new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), Vector3.right);
        Side(new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), Vector3.left);
    }

    /// <summary>A dome that the sky is painted on.</summary>
    public static void Sky(Sculptor s) => s.Use(Skin.Sky, Color.white).Ball(Vector3.zero, 470f, 24);

    /// <summary>Works in a wall's own space: x along it, y up, z out of it. Origin: its foot, in the middle.</summary>
    public static void Wall(Sculptor s, Vector3 from, Vector3 to, Vector3 outward, Action<float> build)
    {
        s.Push((from + to) / 2f, Quaternion.LookRotation(outward), Vector3.one);
        build((to - from).magnitude / 2f);
        s.Pop();
    }

    /// <summary>A flat piece of wall in the XY plane, facing +Z.</summary>
    public static Sculptor Plate(Sculptor s, float x0, float x1, float y0, float y1, float z)
    {
        s.Face(new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), Vector3.forward);
        return s;
    }

    /// <summary>A level piece of floor (or ceiling).</summary>
    public static Sculptor Floor(Sculptor s, float x0, float x1, float z0, float z1, float y, bool down = false)
    {
        s.Face(new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), down ? Vector3.down : Vector3.up);
        return s;
    }

    /// <summary>A border round a rectangle in the XY plane.</summary>
    public static Sculptor Frame(Sculptor s, float x0, float x1, float y0, float y1, float z0, float z1, float wide, float bevel = 0.008f)
    {
        s.Box(x0, x1, y0, y0 + wide, z0, z1, bevel).Box(x0, x1, y1 - wide, y1, z0, z1, bevel);
        return s.Box(x0, x0 + wide, y0 + wide, y1 - wide, z0, z1, bevel).Box(x1 - wide, x1, y0 + wide, y1 - wide, z0, z1, bevel);
    }

    /// <summary>Leaves filling an egg shape, all facing outwards so the light rolls round it like it does round a real crown.</summary>
    public static void Foliage(Sculptor s, Vector3 middle, Vector3 radii, int count, float size, Color c, float sway = 0.03f, float bottom = -1f)
    {
        var keep = s.Sway;
        for (int i = 0; i < count; i++)
        {
            float y = Mathf.Lerp(1f, bottom, (i + 0.5f) / count), a = i * 2.399963f + Rand(-0.3f, 0.3f), r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            var p = middle + Vector3.Scale(d, radii) * Rand(0.62f, 0.98f);
            // Cards lean every way; what they are lit by is the shape of the crown.
            var turn = Quaternion.LookRotation(Vector3.Slerp(d, UnityEngine.Random.onUnitSphere, 0.45f)) * Quaternion.Euler(0, 0, Rand(0f, 360f));
            float k = size * Rand(0.75f, 1.25f), shade = Mathf.Lerp(0.72f, 1.12f, (y + 1f) / 2f) * Rand(0.88f, 1.12f);
            s.Use(Skin.Leaves, Make.Shade(c, shade));
            s.Sway = new Vector4(sway, p.x * 0.7f + p.z * 0.9f, 0f, 1.6f);
            s.Leaf(p, turn * Vector3.right * k, turn * Vector3.up * k, (d + Vector3.up * 0.25f).normalized);
        }
        s.Sway = keep;
    }

    /// <summary>A number made of bars, `tall` metres high, centred on the origin of the XY plane.</summary>
    public static void Digit(Sculptor s, int n, float tall, float z0, float z1)
    {
        // Which bars each digit needs, one bit each: top, upper right, lower right, bottom, lower left, upper left, middle.
        int bars = new[] { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F }[n % 10];
        float w = tall * 0.27f, h = tall * 0.5f, t = tall * 0.14f;
        if ((bars & 1) != 0) s.Box(-w, w, h - t, h, z0, z1);
        if ((bars & 2) != 0) s.Box(w - t, w, 0, h, z0, z1);
        if ((bars & 4) != 0) s.Box(w - t, w, -h, 0, z0, z1);
        if ((bars & 8) != 0) s.Box(-w, w, -h, -h + t, z0, z1);
        if ((bars & 16) != 0) s.Box(-w, -w + t, -h, 0, z0, z1);
        if ((bars & 32) != 0) s.Box(-w, -w + t, 0, h, z0, z1);
        if ((bars & 64) != 0) s.Box(-w, w, -t / 2f, t / 2f, z0, z1);
    }
}
