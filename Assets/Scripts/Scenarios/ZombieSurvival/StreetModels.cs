using System.Collections.Generic;
using UnityEngine;
using Ring = ModelBuilder.Ring;

/// <summary>
/// The ruined crossroads of Zombie Survival: ground, wall, lamps, cars, clutter, gore, and the dead city beyond.
/// Everything stands on y = 0 at its own origin. The ground is a pattern in arena coordinates, cut into tiles.
/// </summary>
public static class StreetModels
{
    public const int TilesAcross = 5, WallKinds = 5, Trees = 3, Splats = 4;
    public const float TileSize = 10f, WallLength = 5f, Tall = 4f; // Tall: height of a Tree
    public const int Sedan = 0, Police = 1, Wreck = 2;             // Car
    public const int Rusty = 0, Toxic = 1;                         // Drum
    const float Arena = 25f, Road = 3.5f, Kerb = 3.78f;

    static readonly Color Concrete = new Color(0.44f, 0.43f, 0.41f), Rust = new Color(0.3f, 0.15f, 0.08f), Iron = new Color(0.22f, 0.22f, 0.24f), Black = new Color(0.035f, 0.035f, 0.04f);
    static readonly Color Blood = new Color(0.24f, 0.012f, 0.01f), Bone = new Color(0.74f, 0.68f, 0.54f), Warm = new Color(1f, 0.8f, 0.5f);

    public static Mesh Build(Shape shape, int variant)
    {
        var s = new ModelBuilder(variant * 37 + (int)shape);
        switch (shape)
        {
            case Shape.Ground: Ground(s, variant); break;
            case Shape.Wall: Wall(s, variant); break;
            case Shape.StreetLamp: if (variant == 0) Lamp(s); else s.Paint(Warm, Grit.Glow, 2.2f).Box(new Vector3(0, 5.075f, 1.12f), new Vector3(0.2f, 0.03f, 0.42f), 0.012f); break;
            case Shape.Car: Car(s, variant); break;
            case Shape.Crate: Crate(s); break;
            case Shape.Drum: Drum(s, variant == Toxic); break;
            case Shape.FireDrum: FireDrum(s); break;
            case Shape.Barricade: Barricade(s); break;
            case Shape.Tree: Tree(s); break;
            case Shape.Mound: Mound(s); break;
            case Shape.Medkit: Medkit(s); break;
            case Shape.Splat: Splat(s); break;
            case Shape.Gib: Gib(s, variant); break;
            case Shape.Spark: s.Paint(Color.white, Grit.Glow, 2.2f, 1f).Box(Vector3.zero, new Vector3(0.012f, 0.012f, 0.13f), 0.005f); break;
            case Shape.City: City(s); break;
        }
        return s.Bake(shape + " " + variant);
    }

    /// <summary>A bar with the given outline (z, y), from x0 to x1. Go up the -Z side, over the top and down the +Z side.</summary>
    static void Prism(ModelBuilder s, float x0, float x1, params Vector2[] outline)
    {
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 p = outline[i], q = outline[(i + 1) % outline.Length];
            s.Quad(new Vector3(x0, p.y, p.x), new Vector3(x0, q.y, q.x), new Vector3(x1, q.y, q.x), new Vector3(x1, p.y, p.x));
            if (i == 0 || i == outline.Length - 1) continue;
            Vector2 o = outline[0];
            s.Triangle(new Vector3(x1, o.y, o.x), new Vector3(x1, p.y, p.x), new Vector3(x1, q.y, q.x));
            s.Triangle(new Vector3(x0, o.y, o.x), new Vector3(x0, q.y, q.x), new Vector3(x0, p.y, p.x));
        }
    }

    // ---------------------------------------------------------------- ground

    static float Lumps(float x, float z) => 0.022f * ModelBuilder.Wobble(new Vector3(x * 0.5f, 0, z * 0.5f), 3f) + 0.012f * ModelBuilder.Wobble(new Vector3(x * 1.7f, 0, z * 1.7f), 8f) - 0.022f; // never above 0.012
    static float Smooth(float x, float z) => 0.005f * ModelBuilder.Wobble(new Vector3(x * 0.35f, 0, z * 0.35f), 5f) - 0.002f;

    static void Ground(ModelBuilder s, int tile)
    {
        float x0 = tile % TilesAcross * TileSize - Arena, z0 = tile / TilesAcross * TileSize - Arena, x1 = x0 + TileSize, z1 = z0 + TileSize;
        var xs = Cuts(x0, x1);
        var zs = Cuts(z0, z1);
        for (int i = 0; i + 1 < xs.Count; i++)
            for (int j = 0; j + 1 < zs.Count; j++)
            {
                float cx = Mathf.Abs(xs[i] + xs[i + 1]) * 0.5f, cz = Mathf.Abs(zs[j] + zs[j + 1]) * 0.5f;
                if (cx < Road || cz < Road)
                {
                    s.Paint(new Color(0.17f, 0.17f, 0.18f), Grit.Asphalt);
                    s.Sheet(xs[i], xs[i + 1], zs[j], zs[j + 1], 1f, Smooth, (x, z) => Make.Shade(new Color(0.17f, 0.17f, 0.18f), 0.95f + 0.3f * ModelBuilder.Wobble(new Vector3(x * 0.2f, 0, z * 0.2f), 2f)));
                }
                else if (cx < Kerb || cz < Kerb)
                {
                    s.Paint(Make.Shade(Concrete, 0.8f), Grit.Concrete);
                    bool alongX = cx >= Kerb, corner = cx < Kerb && cz < Kerb;
                    float from = alongX ? xs[i] : zs[j], to = alongX ? xs[i + 1] : zs[j + 1], mx = (xs[i] + xs[i + 1]) * 0.5f, mz = (zs[j] + zs[j + 1]) * 0.5f;
                    int stones = corner ? 1 : Mathf.CeilToInt((to - from) / 1.25f);
                    for (int k = 0; k < stones; k++) // each kerbstone settled its own way
                    {
                        float at = Mathf.Lerp(from, to, (k + 0.5f) / stones), length = corner ? Kerb - Road : (to - from) / stones - 0.02f;
                        s.Paint(s.Vary(Make.Shade(Concrete, 0.8f), 0.14f), Grit.Concrete);
                        s.At(alongX && !corner ? at : mx, 0.02f + s.Range(-0.012f, 0.012f), alongX && !corner ? mz : corner ? mz : at, s.Range(-1.2f, 1.2f), s.Range(-1f, 1f), s.Range(-1.2f, 1.2f));
                        s.Box(Vector3.zero, alongX || corner ? new Vector3(length, 0.13f, Kerb - Road) : new Vector3(Kerb - Road, 0.13f, length), 0.02f).Home();
                    }
                }
                else
                {
                    s.Paint(Color.white, Grit.Earth);
                    s.Sheet(xs[i], xs[i + 1], zs[j], zs[j + 1], 0.5f, Lumps, (x, z) =>
                        Color.Lerp(new Color(0.19f, 0.23f, 0.12f), new Color(0.27f, 0.24f, 0.13f), 0.5f + 0.8f * ModelBuilder.Wobble(new Vector3(x * 0.3f, 0, z * 0.3f), 6f)));
                }
            }
        Markings(s, x0, x1, z0, z1);
        Growth(s, x0, x1, z0, z1);
        Litter(s, x0, x1, z0, z1);
    }

    /// <summary>Where to cut a tile so the road and kerb get crisp edges.</summary>
    static List<float> Cuts(float a, float b)
    {
        var cuts = new List<float> { a };
        foreach (float c in new[] { -Kerb, -Road, Road, Kerb }) if (c > a + 0.01f && c < b - 0.01f) cuts.Add(c);
        cuts.Add(b);
        return cuts;
    }

    static void Stripe(ModelBuilder s, float x, float z, float w, float d) // broken up by wear
    {
        int parts = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(w, d) / 0.35f));
        for (int i = 0; i < parts; i++)
        {
            if (s.Chance(0.13f)) continue;
            float t = (i + 0.5f) / parts - 0.5f;
            bool wide = w > d;
            float px = x + (wide ? t * w : 0f), pz = z + (wide ? 0f : t * d), hw = (wide ? w / parts : w * s.Range(0.88f, 1f)) * 0.5f, hd = (wide ? d * s.Range(0.88f, 1f) : d / parts) * 0.5f;
            s.Quad(new Vector3(px - hw, 0.01f, pz - hd), new Vector3(px - hw, 0.01f, pz + hd), new Vector3(px + hw, 0.01f, pz + hd), new Vector3(px + hw, 0.01f, pz - hd));
        }
    }

    static void Markings(ModelBuilder s, float x0, float x1, float z0, float z1)
    {
        bool Mine(float x, float z) => x >= x0 && x < x1 && z >= z0 && z < z1;
        s.Paint(new Color(0.72f, 0.56f, 0.16f), Grit.Asphalt);
        for (float t = -23f; t <= 23f; t += 3f)
        {
            if (Mathf.Abs(t) < 6f) continue;
            if (Mine(t, 0)) Stripe(s, t, 0, 1.5f, 0.15f);
            if (Mine(0, t)) Stripe(s, 0, t, 0.15f, 1.5f);
        }
        s.Paint(new Color(0.62f, 0.62f, 0.6f), Grit.Asphalt); // zebra crossings, and lines along the edges
        for (int side = -1; side <= 1; side += 2)
            for (float t = -3f; t <= 3f; t += 0.86f)
            {
                if (Mine(side * 4.8f, t)) Stripe(s, side * 4.8f, t, 1.7f, 0.42f);
                if (Mine(t, side * 4.8f)) Stripe(s, t, side * 4.8f, 0.42f, 1.7f);
            }
        for (int side = -1; side <= 1; side += 2)
            for (float t = -24f; t < 25f; t += 2f)
            {
                if (Mathf.Abs(t) < 5f) continue;
                if (Mine(t, side * 3.2f)) Stripe(s, t, side * 3.2f, 2f, 0.09f);
                if (Mine(side * 3.2f, t)) Stripe(s, side * 3.2f, t, 0.09f, 2f);
            }
        // Dark skid marks, and a manhole.
        s.Paint(new Color(0.05f, 0.05f, 0.055f), Grit.Asphalt);
        if (Mine(-9.5f, 0.1f))
            for (int track = 0; track < 2; track++)
                for (int i = 0; i < 14; i++)
                {
                    float a = i * 0.33f, b = a + 0.34f, x = -13f;
                    float Curve(float t) => -1.4f + track * 1.4f + t * t * 0.09f;
                    s.Quad(new Vector3(x + a, 0.012f, Curve(a) - 0.09f), new Vector3(x + a, 0.012f, Curve(a) + 0.09f), new Vector3(x + b, 0.012f, Curve(b) + 0.09f), new Vector3(x + b, 0.012f, Curve(b) - 0.09f));
                }
        foreach (var hole in new[] { new Vector2(1.6f, 9.2f), new Vector2(-11.5f, 1.9f) })
            if (Mine(hole.x, hole.y))
            {
                s.Paint(new Color(0.13f, 0.12f, 0.12f), Grit.Rust).At(hole.x, 0f, hole.y).Tube(20, new[] { new Ring(-0.02f, 0.42f), new Ring(0.012f, 0.42f), new Ring(0.016f, 0.4f) });
                s.Paint(Iron, Grit.Metal);
                for (int i = -3; i <= 3; i++) s.Box(new Vector3(0, 0.018f, i * 0.1f), new Vector3(0.62f - Mathf.Abs(i) * 0.09f, 0.01f, 0.035f), 0.003f);
                s.Home();
            }
    }

    static bool OnRoad(float x, float z, float margin) => Mathf.Abs(x) < Kerb + margin || Mathf.Abs(z) < Kerb + margin;

    static void Growth(ModelBuilder s, float x0, float x1, float z0, float z1)
    {
        for (int i = 0; i < 95; i++) // tufts of dead grass, thicker along the kerb and the wall
        {
            float x = s.Range(x0, x1), z = s.Range(z0, z1);
            if (OnRoad(x, z, 0.1f) || Mathf.Abs(x) > 24.3f || Mathf.Abs(z) > 24.3f) continue;
            bool edge = Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) < Kerb + 0.8f || Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) > 23.3f;
            if (!edge && ModelBuilder.Wobble(new Vector3(x * 0.25f, 0, z * 0.25f), 12f) < -0.02f) continue;
            float tall = s.Range(0.12f, edge ? 0.42f : 0.3f);
            var c = Color.Lerp(new Color(0.23f, 0.27f, 0.12f), new Color(0.42f, 0.36f, 0.18f), s.Range(0f, 1f));
            int blades = 5 + s.Pick(5);
            for (int k = 0; k < blades; k++)
            {
                float a = s.Range(0f, 6.283f), lean = s.Range(0.02f, 0.16f), w = s.Range(0.008f, 0.018f), h = tall * s.Range(0.6f, 1.1f);
                var root = new Vector3(x + s.Range(-0.09f, 0.09f), -0.02f, z + s.Range(-0.09f, 0.09f));
                Vector3 across = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * w, bend = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * lean;
                s.Paint(Make.Shade(c, 0.55f), Grit.Grass, 0f);
                Vector3 mid = root + Vector3.up * h * 0.55f + bend * 0.35f, tip = root + Vector3.up * h + bend;
                s.Quad(root - across, mid - across * 0.8f, mid + across * 0.8f, root + across, true);
                s.Paint(c, Grit.Grass, 1f);
                s.Triangle(mid - across * 0.8f, tip, mid + across * 0.8f, true);
            }
        }
    }

    static void Litter(ModelBuilder s, float x0, float x1, float z0, float z1)
    {
        for (int i = 0; i < 16; i++) // rubble and stones
        {
            float x = s.Range(x0, x1), z = s.Range(z0, z1), size = s.Range(0.03f, 0.12f);
            s.Paint(s.Chance(0.25f) ? new Color(0.36f, 0.17f, 0.12f) : s.Vary(Concrete, 0.3f), Grit.Concrete);
            s.At(new Vector3(x, size * 0.2f, z), Quaternion.Euler(s.Range(-20f, 20f), s.Range(0f, 360f), s.Range(-20f, 20f))).Box(Vector3.zero, new Vector3(size * s.Range(1f, 2f), size, size * s.Range(0.8f, 1.4f)), size * 0.22f);
        }
        for (int i = 0; i < 9; i++) // paper and leaves
        {
            float x = s.Range(x0, x1), z = s.Range(z0, z1), size = s.Range(0.06f, 0.15f);
            s.Paint(s.Chance(0.55f) ? s.Vary(new Color(0.5f, 0.48f, 0.42f), 0.2f) : s.Vary(new Color(0.3f, 0.17f, 0.07f), 0.3f), Grit.Cloth);
            s.At(new Vector3(x, 0.02f, z), Quaternion.Euler(s.Range(-9f, 9f), s.Range(0f, 360f), s.Range(-9f, 9f)));
            s.Quad(new Vector3(-size, 0, -size * 0.7f), new Vector3(-size, 0.01f, size * 0.7f), new Vector3(0, s.Range(0f, 0.03f), size * 0.7f), new Vector3(0, s.Range(0f, 0.03f), -size * 0.7f), true);
            s.Quad(new Vector3(0, 0.015f, -size * 0.7f), new Vector3(0, 0.015f, size * 0.7f), new Vector3(size, s.Range(0f, 0.05f), size * 0.7f), new Vector3(size, 0, -size * 0.7f), true);
        }
        if (s.Chance(0.3f)) // someone didn't make it
        {
            float x = s.Range(x0 + 2f, x1 - 2f), z = s.Range(z0 + 2f, z1 - 2f);
            s.At(x, 0.004f, z, 0, s.Range(0f, 360f));
            Pool(s.Paint(Make.Shade(Blood, 0.7f), Grit.Gore), 0.9f, 0.014f, 0.75f);
        }
        s.Home();
    }

    // ---------------------------------------------------------------- wall

    /// <summary>Five metres of wall along X, its inner face at z = +0.5, with a pillar at the -X end.</summary>
    static void Wall(ModelBuilder s, int kind)
    {
        s.Paint(Concrete, Grit.Concrete);
        bool broken = kind == 2;
        const int Blocks = 5;
        for (int i = 0; i < Blocks; i++)
        {
            float w = WallLength / Blocks, x = -WallLength / 2f + (i + 0.5f) * w, top = broken ? new[] { 3.2f, 2.85f, 2.3f, 2.55f, 3.2f }[i] : 3.2f;
            s.Box(new Vector3(x, top * 0.5f, 0), new Vector3(w + (broken ? 0.01f : 0f), top, 1f), broken ? 0.05f : 0.018f);
            if (!broken) continue;
            s.Paint(s.Vary(Concrete, 0.12f), Grit.Concrete);
            for (int k = 0; k < 4; k++)
                s.At(new Vector3(x + s.Range(-0.35f, 0.35f), top + s.Range(-0.06f, 0.06f), s.Range(-0.35f, 0.35f)), Quaternion.Euler(s.Range(-30f, 30f), s.Range(0f, 90f), s.Range(-30f, 30f))).Box(Vector3.zero, new Vector3(0.34f, 0.26f, 0.3f), 0.05f).Home();
            s.Paint(Rust, Grit.Rust); // bent reinforcing bars
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = new Vector3(x + s.Range(-0.4f, 0.4f), top - 0.05f, s.Range(-0.3f, 0.3f)), b = a + new Vector3(s.Range(-0.1f, 0.1f), s.Range(0.2f, 0.4f), s.Range(-0.05f, 0.1f));
                s.Rod(a, b, 0.014f, -1f, 5).Rod(b, b + new Vector3(s.Range(-0.2f, 0.2f), s.Range(0.05f, 0.3f), s.Range(0f, 0.25f)), 0.014f, -1f, 5);
            }
            s.Paint(Concrete, Grit.Concrete);
        }
        // Plinth, cap and pillar.
        Prism(s, -2.5f, 2.5f, new Vector2(0.4f, 0f), new Vector2(0.4f, 0.42f), new Vector2(0.52f, 0.4f), new Vector2(0.6f, 0.32f), new Vector2(0.62f, 0f));
        if (!broken)
        {
            s.Paint(Make.Shade(Concrete, 0.8f), Grit.Concrete);
            Prism(s, -2.5f, 2.5f, new Vector2(-0.62f, 3.18f), new Vector2(-0.62f, 3.32f), new Vector2(0f, 3.44f), new Vector2(0.62f, 3.32f), new Vector2(0.62f, 3.18f));
        }
        s.Paint(Make.Shade(Concrete, 0.88f), Grit.Concrete);
        s.Box(new Vector3(-2.5f, 1.8f, 0), new Vector3(1.34f, 3.6f, 1.4f), 0.05f).Box(new Vector3(-2.5f, 0.2f, 0), new Vector3(1.52f, 0.4f, 1.58f), 0.05f).Box(new Vector3(-2.5f, 3.62f, 0), new Vector3(1.55f, 0.16f, 1.6f), 0.04f);

        // Bolt holes left by the casting moulds.
        s.Paint(Make.Shade(Concrete, 0.35f), Grit.Concrete);
        for (int i = 0; i < 4; i++) foreach (float y in new[] { 0.95f, 2.2f }) s.At(-1.4f + i * 1.1f, y, 0.4985f, 90f).Tube(8, new[] { new Ring(0f, 0.035f), new Ring(0.005f, 0.035f) }).Home();

        if (kind == 1) { Graffiti(s, "RUN", 0.15f, 1.55f, 0.78f, new Color(0.5f, 0.05f, 0.04f)); }
        if (kind == 3) { Graffiti(s, "HELP US", 0.1f, 1.75f, 0.52f, new Color(0.68f, 0.66f, 0.6f)); Posters(s); }
        if (kind == 4) { Graffiti(s, "NO WAY OUT", 0.1f, 1.7f, 0.4f, new Color(0.45f, 0.06f, 0.05f)); }
        if (kind == 0) Hazard(s, new Vector3(0.6f, 1.95f, 0.51f));

        if (!broken) Wire(s);
        s.Paint(Color.white, Grit.Concrete); // rubble at the foot
        for (int i = 0; i < (broken ? 16 : 5); i++)
        {
            float size = s.Range(0.07f, broken ? 0.34f : 0.16f);
            s.Paint(s.Vary(Concrete, 0.25f), Grit.Concrete).At(new Vector3(s.Range(-1.7f, 2.4f), size * 0.25f, 0.62f + s.Range(0f, broken ? 0.75f : 0.4f)), Quaternion.Euler(s.Range(-30f, 30f), s.Range(0f, 360f), s.Range(-30f, 30f))).Box(Vector3.zero, new Vector3(size * 1.4f, size, size), size * 0.2f).Home();
        }
        s.Recolour((p, c) => Make.Shade(c, Mathf.Lerp(0.62f, 1f, Mathf.InverseLerp(0f, 0.9f, p.y)))); // damp and moss creeping up
    }

    static void Wire(ModelBuilder s)
    {
        s.Paint(new Color(0.42f, 0.42f, 0.44f), Grit.Metal);
        const int Turns = 11, Steps = 9;
        Vector3 On(int i, float r) { float a = i * Mathf.PI * 2f / Steps; return new Vector3(-2.5f + i * WallLength / (Turns * Steps), 3.72f + Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
        for (int i = 0; i < Turns * Steps; i++)
        {
            float r = 0.29f;
            s.Quad(On(i, r), On(i, r + 0.016f), On(i + 1, r + 0.016f), On(i + 1, r), true);
            if (i % 3 == 0) { var p = On(i, r + 0.008f); s.Quad(p + new Vector3(-0.03f, 0.022f, 0), p + new Vector3(0, 0.006f, 0), p + new Vector3(0.03f, 0.022f, 0), p - new Vector3(0, 0.02f, 0), true); }
        }
        s.Paint(Rust, Grit.Rust);
        for (int i = 0; i < 3; i++) s.Rod(new Vector3(-1.6f + i * 1.6f, 3.35f, 0), new Vector3(-1.6f + i * 1.6f, 4.05f, 0.06f), 0.02f, -1f, 5);
        foreach (float y in new[] { 3.52f, 3.98f }) s.Rod(new Vector3(-2.5f, y, 0.02f), new Vector3(2.5f, y, 0.02f), 0.005f, -1f, 4);
    }

    /// <summary>Each letter as strokes between points on a 2 wide, 4 high grid.</summary>
    static readonly Dictionary<char, string> Letters = new Dictionary<char, string>
    {
        { 'R', "00 04 24 22 02 20" }, { 'U', "04 00 20 24" }, { 'N', "00 04 20 24" }, { 'H', "00 04 02 22 24 20" }, { 'E', "20 00 02 12 02 04 24" }, { 'L', "04 00 20" },
        { 'P', "00 04 24 22 02" }, { 'S', "00 20 22 02 04 24" }, { 'O', "00 04 24 20 00" }, { 'W', "04 00 12 20 24" }, { 'A', "00 04 24 22 02 22 20" }, { 'Y', "04 02 22 24 22 20 00" }, { 'T', "04 24 14 10" },
    };

    /// <summary>Hand-painted letters on the inner face of the wall, with drips.</summary>
    static void Graffiti(ModelBuilder s, string text, float centre, float y, float size, Color c)
    {
        float step = size * 0.72f, x = centre + (text.Length - 1) * step * 0.5f; // read from +Z, so it runs towards -X
        s.Paint(c, Grit.Concrete);
        foreach (char letter in text)
        {
            if (Letters.TryGetValue(letter, out var strokes))
            {
                var points = strokes.Split(' ');
                Vector2 Jitter(string p) => new Vector2(x - ((p[0] - '0') * 0.25f - 0.25f) * size + s.Range(-0.02f, 0.02f), y + (p[1] - '0') * 0.25f * size + s.Range(-0.025f, 0.025f));
                var a = Jitter(points[0]);
                for (int i = 1; i < points.Length; i++)
                {
                    var b = Jitter(points[i]);
                    Stroke(s, a, b, size * s.Range(0.06f, 0.085f));
                    if (s.Chance(0.25f)) Stroke(s, b, b + Vector2.down * s.Range(0.1f, 0.4f), 0.007f);
                    a = b;
                }
            }
            x -= step;
        }
    }

    static void Stroke(ModelBuilder s, Vector2 a, Vector2 b, float half)
    {
        Vector2 d = (b - a).normalized * half, n = new Vector2(-d.y, d.x);
        a -= d * 0.6f; b += d * 0.6f;
        Vector3 At(Vector2 p) => new Vector3(p.x, p.y, 0.506f);
        s.Quad(At(a + n), At(b + n), At(b - n), At(a - n));
        s.Quad(At(a - n), At(b - n), At(b + n), At(a + n)); // whichever way the stroke went
    }

    static void Posters(ModelBuilder s)
    {
        for (int i = 0; i < 4; i++)
        {
            s.At(new Vector3(-1.45f + i * 0.42f, s.Range(0.95f, 1.2f), 0.507f), Quaternion.Euler(0, 0, s.Range(-6f, 6f)));
            s.Paint(s.Vary(new Color(0.55f, 0.52f, 0.44f), 0.15f), Grit.Cloth).Box(Vector3.zero, new Vector3(0.3f, 0.42f, 0.006f), 0.001f);
            s.Paint(new Color(0.16f, 0.15f, 0.15f), Grit.Cloth).Box(new Vector3(0, 0.04f, 0.004f), new Vector3(0.17f, 0.19f, 0.003f), 0.001f);
            for (int k = 0; k < 3; k++) s.Box(new Vector3(0, -0.1f - k * 0.03f, 0.004f), new Vector3(k == 0 ? 0.24f : 0.18f, 0.012f, 0.002f), 0.0005f);
            s.Home();
        }
    }

    static void Hazard(ModelBuilder s, Vector3 at)
    {
        s.At(at, Quaternion.Euler(0, 0, 4f));
        s.Paint(new Color(0.72f, 0.52f, 0.07f), Grit.Rust).Box(Vector3.zero, new Vector3(0.75f, 0.62f, 0.015f), 0.004f);
        s.Paint(Black, Grit.Plain);
        foreach (int side in new[] { -1, 1 }) s.Box(new Vector3(0, side * 0.285f, 0.006f), new Vector3(0.72f, 0.02f, 0.01f), 0.001f).Box(new Vector3(side * 0.35f, 0, 0.006f), new Vector3(0.02f, 0.58f, 0.01f), 0.001f);
        for (int i = 0; i < 3; i++) // the biohazard sign, near enough
        {
            float a = i * Mathf.PI * 2f / 3f + Mathf.PI / 2f;
            var hub = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.1f + new Vector3(0, 0.02f, 0.01f);
            for (int k = 0; k < 10; k++)
            {
                float b = a + 0.62f + k * (Mathf.PI * 2f - 1.24f) / 10f, c = b + (Mathf.PI * 2f - 1.24f) / 10f;
                Vector3 p = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0), q = new Vector3(Mathf.Cos(c), Mathf.Sin(c), 0);
                s.Quad(hub + p * 0.075f, hub + p * 0.105f, hub + q * 0.105f, hub + q * 0.075f, true);
            }
        }
        s.At(at + new Vector3(0, 0.02f, 0.008f), Quaternion.Euler(90f, 0, 0)).Tube(12, new[] { new Ring(0, 0.035f), new Ring(0.004f, 0.035f) }).Home();
    }

    // ---------------------------------------------------------------- props

    /// <summary>The arm reaches 1.15 m along +Z, five metres up.</summary>
    static void Lamp(ModelBuilder s)
    {
        s.Paint(new Color(0.16f, 0.17f, 0.18f), Grit.Rust);
        s.Tube(10, new[] { new Ring(0f, 0.17f), new Ring(0.05f, 0.17f), new Ring(0.09f, 0.115f), new Ring(0.7f, 0.105f), new Ring(0.76f, 0.075f), new Ring(3f, 0.062f), new Ring(5.05f, 0.05f) });
        s.Tube(8, new[] { new Ring(0, 4.95f, 0, 0.045f, 0.045f), new Ring(0, 5.14f, 0.07f, 0.042f, 0.042f), new Ring(0, 5.22f, 0.32f, 0.038f, 0.038f), new Ring(0, 5.23f, 0.75f, 0.034f, 0.034f), new Ring(0, 5.2f, 0.95f, 0.03f, 0.03f) });
        s.Rod(new Vector3(0, 4.6f, 0.03f), new Vector3(0, 5.2f, 0.55f), 0.016f, -1f, 6);
        s.At(0, 5.14f, 1.12f, 90f).Tube(12, new[] { new Ring(0, -0.32f, -0.02f, 0.05f, 0.03f), new Ring(0, -0.24f, 0, 0.12f, 0.055f), new Ring(0, 0.2f, 0, 0.14f, 0.06f), new Ring(0, 0.29f, 0.01f, 0.09f, 0.035f) }, 0.15f).Home();
        s.Box(new Vector3(0, 0.45f, 0.105f), new Vector3(0.11f, 0.3f, 0.02f), 0.006f);
        s.Paint(Iron, Grit.Metal);
        for (int i = 0; i < 4; i++) s.Ball(new Vector3((i % 2 - 0.5f) * 0.24f, 0.055f, (i / 2 - 0.5f) * 0.24f) * 0.9f, Vector3.one * 0.022f, 6, 4);
        s.Paint(new Color(0.55f, 0.53f, 0.46f), Grit.Cloth).At(0.0f, 1.5f, 0.074f, 0, 0, 5f).Box(Vector3.zero, new Vector3(0.12f, 0.2f, 0.004f), 0.001f).Home(); // missing poster
        s.Recolour((p, c) => Make.Shade(c, Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(0f, 0.7f, p.y))));
    }

    static readonly Quaternion AlongX = Quaternion.Euler(0, 0, -90f), AlongZ = Quaternion.Euler(90f, 0, 0); // stand a Tube's +Y along +X or +Z

    /// <summary>Four metres long, the bonnet towards +X. Tint: paint.</summary>
    static void Car(ModelBuilder s, int kind)
    {
        bool wreck = kind == Wreck, police = kind == Police;
        void Body() { if (wreck) s.Paint(new Color(0.15f, 0.12f, 0.1f), Grit.Rust); else s.Paint(police ? new Color(0.05f, 0.06f, 0.09f) : Color.white, Grit.Rust, 0f, police ? 0f : 1f); }

        // Hull: rings of (height, along, half height, half width).
        Body();
        Ring Slice(float along, float height, float tall, float wide) => new Ring(-height, along, 0, tall, wide);
        s.At(Vector3.zero, AlongX);
        s.Tube(18, new[]
        {
            Slice(-2.02f, 0.66f, 0.14f, 0.74f), Slice(-1.98f, 0.7f, 0.24f, 0.86f), Slice(-1.8f, 0.73f, 0.31f, 0.92f), Slice(-1.2f, 0.745f, 0.335f, 0.95f), Slice(-0.4f, 0.75f, 0.345f, 0.955f),
            Slice(0.55f, 0.75f, 0.345f, 0.955f), Slice(0.95f, 0.735f, 0.315f, 0.95f), Slice(1.6f, 0.7f, 0.27f, 0.92f), Slice(1.92f, 0.665f, 0.21f, 0.86f), Slice(2.02f, 0.63f, 0.11f, 0.74f),
        }, 0.5f);
        s.Home();

        // Cabin: dark glass, or an empty shell, under a painted roof on pillars.
        Vector3 Low(int x, int z) => new Vector3(x > 0 ? 0.86f : -1.4f, 1.04f, z * 0.83f);
        Vector3 High(int x, int z) => new Vector3(x > 0 ? 0.3f : -0.98f, 1.6f, z * 0.66f);
        if (wreck) s.Paint(Black, Grit.Plain).Tube(12, new[] { new Ring(-0.27f, 1.02f, 0, 0.95f, 0.72f), new Ring(-0.27f, 1.2f, 0, 0.75f, 0.6f) }, 0.6f);
        else s.Paint(new Color(0.03f, 0.04f, 0.05f), Grit.Glass).Tube(16, new[] { new Ring(-0.27f, 1.02f, 0, 1.14f, 0.835f), new Ring(-0.34f, 1.61f, 0, 0.65f, 0.655f) }, 0.75f);
        Body();
        s.Tube(16, new[] { new Ring(-0.34f, 1.585f, 0, 0.69f, 0.68f), new Ring(-0.34f, 1.63f, 0, 0.69f, 0.68f), new Ring(-0.35f, 1.675f, 0, 0.6f, 0.6f), new Ring(-0.35f, 1.69f, 0, 0.3f, 0.3f) }, 0.7f);
        foreach (int z in new[] { -1, 1 })
        {
            s.Rod(Low(1, z), High(1, z), 0.04f, 0.034f, 6).Rod(Low(-1, z), High(-1, z), 0.055f, 0.045f, 6);
            s.Rod(new Vector3(-0.32f, 1.04f, z * 0.855f), new Vector3(-0.35f, 1.61f, z * 0.68f), 0.036f, 0.032f, 6);
        }
        if (!wreck)
        {
            s.Paint(Black, Grit.Plain); // seams of doors, bonnet and boot; handles
            foreach (int z in new[] { -1, 1 })
            {
                foreach (float x in new[] { 0.72f, -0.32f, -1.18f }) s.Box(new Vector3(x, 0.79f, z * 0.952f), new Vector3(0.012f, 0.5f, 0.012f), 0.002f);
                s.Box(new Vector3(-0.23f, 0.53f, z * 0.95f), new Vector3(1.9f, 0.012f, 0.012f), 0.002f);
                foreach (float x in new[] { 0f, -0.88f }) s.Box(new Vector3(x - 0.16f, 0.93f, z * 0.958f), new Vector3(0.16f, 0.03f, 0.022f), 0.006f);
            }
            Body();
            foreach (int z in new[] { -1, 1 }) s.Box(new Vector3(0.68f, 1.1f, z * 1.0f), new Vector3(0.1f, 0.1f, 0.17f), 0.03f);
        }

        // Bumpers, grille, lights, plates.
        s.Paint(new Color(0.1f, 0.1f, 0.105f), Grit.Plain);
        s.Box(new Vector3(1.99f, 0.47f, 0), new Vector3(0.16f, 0.17f, 1.66f), 0.05f).Box(new Vector3(-2.0f, 0.5f, 0), new Vector3(0.15f, 0.17f, 1.66f), 0.05f);
        s.Box(new Vector3(2.0f, 0.67f, 0), new Vector3(0.05f, 0.12f, 0.8f), 0.01f);
        foreach (int z in new[] { -1, 1 }) s.Box(new Vector3(1.965f, 0.7f, z * 0.62f), new Vector3(0.1f, 0.17f, 0.36f), 0.03f).Box(new Vector3(-1.995f, 0.78f, z * 0.66f), new Vector3(0.07f, 0.17f, 0.3f), 0.02f);
        if (!wreck)
        {
            s.Paint(new Color(1f, 0.93f, 0.72f), Grit.Glow, 1.9f).Box(new Vector3(2.005f, 0.7f, 0.62f), new Vector3(0.04f, 0.11f, 0.28f), 0.012f); // one still works
            s.Paint(new Color(0.3f, 0.31f, 0.32f), Grit.Glass).Box(new Vector3(2.005f, 0.7f, -0.62f), new Vector3(0.04f, 0.11f, 0.28f), 0.012f);
            s.Paint(new Color(0.9f, 0.05f, 0.03f), Grit.Glow, 1.5f);
            foreach (int z in new[] { -1, 1 }) s.Box(new Vector3(-2.02f, 0.8f, z * 0.66f), new Vector3(0.04f, 0.09f, 0.24f), 0.01f);
            s.Paint(new Color(0.62f, 0.6f, 0.5f), Grit.Plain).Box(new Vector3(2.07f, 0.47f, 0), new Vector3(0.012f, 0.1f, 0.42f), 0.003f).Box(new Vector3(-2.075f, 0.52f, 0), new Vector3(0.012f, 0.1f, 0.42f), 0.003f);
        }
        if (police)
        {
            s.Paint(new Color(0.75f, 0.75f, 0.74f), Grit.Rust);
            foreach (int z in new[] { -1, 1 }) s.Box(new Vector3(0.2f, 0.79f, z * 0.953f), new Vector3(1.0f, 0.46f, 0.012f), 0.004f).Box(new Vector3(-0.76f, 0.79f, z * 0.953f), new Vector3(0.82f, 0.46f, 0.012f), 0.004f);
            s.Paint(Black, Grit.Plain).Box(new Vector3(-0.3f, 1.72f, 0), new Vector3(0.26f, 0.06f, 1.12f), 0.02f);
            s.Paint(new Color(0.45f, 0.03f, 0.02f), Grit.Glass, 0.6f).Box(new Vector3(-0.3f, 1.79f, -0.33f), new Vector3(0.2f, 0.09f, 0.4f), 0.03f);
            s.Paint(new Color(0.02f, 0.06f, 0.5f), Grit.Glass, 0.6f).Box(new Vector3(-0.3f, 1.79f, 0.33f), new Vector3(0.2f, 0.09f, 0.4f), 0.03f);
        }

        foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Wheel(s, new Vector3(x * 1.28f - 0.02f, 0.36f, z * 0.86f), z, wreck || (x < 0 && z > 0), wreck);

        s.Paint(Black, Grit.Plain).Box(new Vector3(0, 0.36f, 0), new Vector3(3.4f, 0.22f, 1.5f), 0.04f); // underside
        if (!wreck) // a handprint of blood down the door, and more on the bonnet
        {
            s.Paint(Blood, Grit.Gore);
            s.Ball(new Vector3(0.35f, 0.95f, 0.955f), new Vector3(0.09f, 0.08f, 0.008f), 8, 5);
            for (int i = 0; i < 4; i++) s.Rod(new Vector3(0.29f + i * 0.04f, 0.93f, 0.957f), new Vector3(0.27f + i * 0.045f, s.Range(0.55f, 0.75f), 0.957f), 0.012f, 0.004f, 5);
        }
        s.Rough(wreck ? 0.045f : 0.014f, wreck ? 3f : 1.6f); // dents
        s.Recolour((p, c) => Make.Shade(c, Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(0.25f, 0.8f, p.y))));
    }

    static void Wheel(ModelBuilder s, Vector3 at, int side, bool flat, bool bare)
    {
        s.Paint(new Color(0.012f, 0.012f, 0.014f), Grit.Plain).At(new Vector3(at.x, 0.45f, side * 0.952f), AlongZ).Tube(20, new[] { new Ring(-0.006f, 0.44f), new Ring(0.006f, 0.44f) }); // shadow of the arch
        s.At(new Vector3(at.x, flat ? at.y - 0.05f : at.y, at.z), AlongZ, flat ? new Vector3(1.06f, 1f, 0.94f) : Vector3.one);
        if (!bare) s.Paint(new Color(0.045f, 0.045f, 0.05f), Grit.Plain).Tube(18, new[] { new Ring(-0.12f, 0.26f), new Ring(-0.12f, 0.33f), new Ring(-0.08f, 0.355f), new Ring(0.08f, 0.355f), new Ring(0.12f, 0.33f), new Ring(0.12f, 0.24f) });
        s.Paint(bare ? new Color(0.16f, 0.1f, 0.07f) : new Color(0.36f, 0.36f, 0.37f), bare ? Grit.Rust : Grit.Metal);
        s.Tube(16, side > 0 ? new[] { new Ring(-0.1f, 0.24f), new Ring(0.095f, 0.24f), new Ring(0.13f, 0.21f), new Ring(0.105f, 0.19f), new Ring(0.115f, 0.06f), new Ring(0.14f, 0.045f) }
                            : new[] { new Ring(-0.14f, 0.045f), new Ring(-0.115f, 0.06f), new Ring(-0.105f, 0.19f), new Ring(-0.13f, 0.21f), new Ring(-0.095f, 0.24f), new Ring(0.1f, 0.24f) });
        s.Paint(Black, Grit.Plain);
        for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; s.Box(new Vector3(Mathf.Cos(a) * 0.13f, side * 0.112f, Mathf.Sin(a) * 0.13f), new Vector3(0.05f, 0.012f, 0.05f), 0.004f); }
        s.Home();
    }

    /// <summary>One metre across, centred on the origin.</summary>
    static void Crate(ModelBuilder s)
    {
        var wood = new Color(0.56f, 0.4f, 0.24f);
        s.Paint(new Color(0.07f, 0.05f, 0.03f), Grit.Wood).Box(Vector3.zero, Vector3.one * 0.93f, 0.01f);
        var faces = new[] { Quaternion.identity, Quaternion.Euler(0, 90, 0), Quaternion.Euler(0, 180, 0), Quaternion.Euler(0, 270, 0), Quaternion.Euler(90, 0, 0), Quaternion.Euler(-90, 0, 0) };
        for (int f = 0; f < 6; f++)
        {
            s.At(Vector3.zero, faces[f]);
            for (int i = 0; i < 5; i++) // planks, one missing here and there
            {
                if (f < 4 && s.Chance(0.07f)) continue;
                s.Paint(s.Vary(wood, 0.24f), Grit.Wood).Box(new Vector3(s.Range(-0.004f, 0.004f), -0.372f + i * 0.186f, 0.468f + s.Range(0f, 0.006f)), new Vector3(0.93f, 0.172f, 0.026f), 0.006f);
            }
            s.Paint(s.Vary(Make.Shade(wood, 0.72f), 0.1f), Grit.Wood);
            foreach (int side in new[] { -1, 1 }) s.Box(new Vector3(side * 0.44f, 0, 0.485f), new Vector3(0.12f, 0.995f, 0.03f), 0.007f).Box(new Vector3(0, side * 0.44f, 0.486f), new Vector3(0.77f, 0.115f, 0.026f), 0.007f);
            if (f < 4)
            {
                s.At(Vector3.zero, faces[f] * Quaternion.Euler(0, 0, 45f)).Box(new Vector3(0, 0, 0.482f), new Vector3(0.1f, 1.02f, 0.02f), 0.006f);
                s.Paint(new Color(0.3f, 0.3f, 0.32f), Grit.Metal).At(Vector3.zero, faces[f]);
                foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) s.Ball(new Vector3(x * 0.44f, y * 0.44f, 0.5f), new Vector3(0.012f, 0.012f, 0.006f), 6, 4);
            }
        }
        s.Home();
        s.Recolour((p, c) => Make.Shade(c, Mathf.Lerp(0.66f, 1f, Mathf.InverseLerp(-0.5f, -0.1f, p.y))));
    }

    static void Barrel(ModelBuilder s, bool open)
    {
        // Rolled ribs, a lip, and dents.
        var rings = new List<Ring> { new Ring(0f, 0.425f), new Ring(0.03f, 0.445f), new Ring(0.06f, 0.43f) };
        foreach (float y in new[] { 0.4f, 0.8f }) { rings.Add(new Ring(y - 0.045f, 0.43f)); rings.Add(new Ring(y - 0.02f, 0.452f)); rings.Add(new Ring(y + 0.02f, 0.452f)); rings.Add(new Ring(y + 0.045f, 0.43f)); }
        rings.Add(new Ring(1.14f, 0.43f)); rings.Add(new Ring(1.165f, 0.448f)); rings.Add(new Ring(1.2f, 0.445f)); rings.Add(new Ring(1.2f, 0.415f)); rings.Add(new Ring(open ? 0.95f : 1.165f, 0.412f));
        s.Tube(22, rings.ToArray());
    }

    static void Drum(ModelBuilder s, bool toxic)
    {
        s.Paint(toxic ? new Color(0.66f, 0.47f, 0.06f) : Color.white, Grit.Rust, 0f, toxic ? 0f : 1f);
        Barrel(s, toxic);
        if (toxic)
        {
            s.Paint(Black, Grit.Rust); // hazard stripes
            for (int i = 0; i < 11; i++)
            {
                float a = i * Mathf.PI * 2f / 11f;
                Vector3 On(float angle, float y) => new Vector3(Mathf.Sin(angle) * 0.4345f, y, Mathf.Cos(angle) * 0.4345f);
                for (int k = 0; k < 3; k++) s.Quad(On(a + (k + 1) * 0.1f, 0.49f + k * 0.075f), On(a + (k + 2) * 0.1f, 0.565f + k * 0.075f), On(a + (k + 2) * 0.1f + 0.27f, 0.565f + k * 0.075f), On(a + (k + 1) * 0.1f + 0.27f, 0.49f + k * 0.075f), true);
            }
            var ooze = new Color(0.32f, 1f, 0.16f);
            s.Paint(ooze, Grit.Glow, 1.25f).Tube(20, new[] { new Ring(1.08f, 0.412f), new Ring(1.13f, 0.41f), new Ring(1.15f, 0.3f), new Ring(1.14f, 0.1f) });
            for (int i = 0; i < 7; i++) // running down the side
            {
                float a = i * 0.9f + s.Range(-0.25f, 0.25f), length = s.Range(0.2f, 0.95f);
                Vector3 On(float y, float r) => new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                s.Rod(On(1.17f, 0.38f), On(1.215f, 0.44f), 0.035f, 0.04f, 6).Rod(On(1.215f, 0.445f), On(1.2f - length, 0.45f), 0.034f, 0.016f, 6).Ball(On(1.2f - length, 0.45f), Vector3.one * 0.03f, 7, 5);
            }
            s.Paint(Make.Shade(ooze, 0.62f), Grit.Glow, 1f).At(0.05f, 0, 0.12f);
            Pool(s, 1.15f, 0.018f, 0.6f);
            s.Home();
        }
        s.Rough(0.018f, 3f);
        if (!toxic) s.Recolour((p, c) => Make.Shade(c, Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(0f, 0.5f, p.y))));
    }

    static void FireDrum(ModelBuilder s)
    {
        s.Paint(new Color(0.2f, 0.13f, 0.1f), Grit.Rust);
        Barrel(s, true);
        s.Paint(new Color(1f, 0.36f, 0.06f), Grit.Glow, 1.7f); // embers, and holes punched low down for air
        s.Tube(16, new[] { new Ring(0.9f, 0.41f), new Ring(1.0f, 0.39f), new Ring(1.04f, 0.2f) });
        for (int i = 0; i < 9; i++)
            foreach (float y in new[] { 0.2f, 0.3f }) { float a = (i + (y > 0.25f ? 0.5f : 0f)) * 0.698f; s.At(new Vector3(Mathf.Sin(a) * 0.427f, y, Mathf.Cos(a) * 0.427f), Quaternion.Euler(90f, a * Mathf.Rad2Deg, 0)).Tube(7, new[] { new Ring(0, 0.026f), new Ring(0.007f, 0.026f) }); }
        s.Home();
        for (int i = 0; i < 6; i++) // charred wood
        {
            float a = i * 1.05f + 0.3f;
            s.Paint(new Color(0.09f, 0.06f, 0.045f), Grit.Wood).Rod(new Vector3(Mathf.Sin(a) * -0.2f, 0.85f, Mathf.Cos(a) * -0.2f), new Vector3(Mathf.Sin(a) * 0.36f, s.Range(1.25f, 1.5f), Mathf.Cos(a) * 0.36f), 0.035f, 0.028f, 6);
        }
        s.Rough(0.02f, 3f);
        s.Recolour((p, c) => Make.Shade(c, p.y > 0.85f || c.r > 0.9f ? 1f : Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(0f, 0.5f, p.y))));
    }

    /// <summary>A concrete traffic barrier, 3 m along X.</summary>
    static void Barricade(ModelBuilder s)
    {
        s.Paint(new Color(0.52f, 0.51f, 0.48f), Grit.Concrete);
        for (int i = 0; i < 10; i++) Prism(s, -1.5f + i * 0.3f, -1.2f + i * 0.3f, new Vector2(-0.275f, 0f), new Vector2(-0.275f, 0.1f), new Vector2(-0.155f, 0.36f), new Vector2(-0.1f, 0.87f), new Vector2(-0.075f, 0.9f), new Vector2(0.075f, 0.9f), new Vector2(0.1f, 0.87f), new Vector2(0.155f, 0.36f), new Vector2(0.275f, 0.1f), new Vector2(0.275f, 0f));
        s.Paint(new Color(0.72f, 0.24f, 0.06f), Grit.Concrete);
        for (int i = 0; i < 6; i++)
            foreach (int side in new[] { -1, 1 })
            {
                float x = -1.4f + i * 0.5f;
                Vector3 On(float px, float t) => new Vector3(px, Mathf.Lerp(0.44f, 0.82f, t), side * (Mathf.Lerp(0.1465f, 0.1055f, t) + 0.004f));
                s.Quad(On(x, 0f), On(x + 0.17f, 1f), On(x + 0.4f, 1f), On(x + 0.23f, 0f), true);
            }
        s.Paint(Rust, Grit.Rust);
        foreach (int side in new[] { -1, 1 }) s.Rod(new Vector3(side * 1.4f, 0.3f, 0), new Vector3(side * 1.56f, 0.3f, 0), 0.02f, -1f, 6).Rod(new Vector3(side * 1.4f, 0.6f, 0), new Vector3(side * 1.56f, 0.6f, 0), 0.02f, -1f, 6);
        s.Paint(Color.black, Grit.Plain).Box(new Vector3(-0.6f, 0.93f, 0), new Vector3(0.14f, 0.05f, 0.12f), 0.01f); // warning lamp
        s.Paint(new Color(1f, 0.5f, 0.08f), Grit.Glow, 1.6f).Tube(10, new[] { new Ring(-0.6f, 0.95f, 0, 0.055f, 0.055f), new Ring(-0.6f, 1.02f, 0, 0.055f, 0.055f), new Ring(-0.6f, 1.05f, 0, 0.03f, 0.03f) });
        s.Rough(0.014f, 2.5f);
        s.Recolour((p, c) => c.r > 0.95f ? c : Make.Shade(c, Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0f, 0.4f, p.y))));
    }

    /// <summary>Bare and dead, about 4 m tall.</summary>
    static void Tree(ModelBuilder s)
    {
        s.Paint(new Color(0.17f, 0.135f, 0.11f), Grit.Wood);
        for (int i = 0; i < 6; i++) // roots
        {
            float a = i * 1.05f + s.Range(-0.3f, 0.3f), r = s.Range(0.35f, 0.7f);
            s.Tube(5, new[] { new Ring(Mathf.Sin(a) * 0.05f, 0.3f, Mathf.Cos(a) * 0.05f, 0.08f, 0.08f), new Ring(Mathf.Sin(a) * 0.2f, 0.09f, Mathf.Cos(a) * 0.2f, 0.065f, 0.065f), new Ring(Mathf.Sin(a) * r, -0.05f, Mathf.Cos(a) * r, 0.02f, 0.02f) });
        }
        Branch(s, Vector3.zero, Vector3.up, Tall * 0.52f, 0.175f, 0);
        s.Rough(0.05f, 1.5f);
    }

    static void Branch(ModelBuilder s, Vector3 at, Vector3 dir, float length, float radius, int depth)
    {
        const int Steps = 4;
        var rings = new Ring[Steps + 1];
        var nodes = new Vector3[Steps + 1];
        var heading = new Vector3[Steps + 1];
        for (int i = 0; i <= Steps; i++)
        {
            float r = radius * Mathf.Lerp(1f, depth < 3 ? 0.62f : 0.1f, i / (float)Steps) * (depth == 0 && i == 0 ? 1.35f : 1f);
            nodes[i] = at; heading[i] = dir;
            rings[i] = new Ring(at.x, at.y, at.z, r, r);
            dir = (dir + new Vector3(s.Range(-0.24f, 0.24f), s.Range(-0.05f, 0.16f), s.Range(-0.24f, 0.24f)) * (depth == 0 ? 0.55f : 1.1f)).normalized;
            at += dir * length / Steps;
        }
        s.Tube(depth == 0 ? 9 : depth == 1 ? 6 : 4, rings, 0f, depth < 3);
        if (depth >= 4) return;
        int count = depth == 0 ? 4 : depth == 1 ? 4 : 3;
        for (int i = 0; i < count; i++)
        {
            int from = i == 0 ? Steps : Mathf.Max(depth == 0 ? 2 : 1, Steps - s.Pick(3));
            float turn = (i + s.Range(-0.25f, 0.25f)) * Mathf.PI * 2f / count + depth;
            var side = Vector3.Cross(heading[from], Mathf.Abs(heading[from].y) > 0.8f ? Vector3.right : Vector3.up).normalized;
            var outwards = Quaternion.AngleAxis(turn * Mathf.Rad2Deg, heading[from]) * side;
            Branch(s, nodes[from], (heading[from] * s.Range(0.55f, 1.1f) + outwards * s.Range(0.6f, 1.1f) + Vector3.up * 0.12f).normalized, length * s.Range(0.52f, 0.7f), radius * Mathf.Lerp(1f, 0.62f, from / (float)Steps) * 0.68f, depth + 1);
        }
    }

    /// <summary>Earth thrown up where something dug its way out.</summary>
    static void Mound(ModelBuilder s)
    {
        var dirt = new Color(0.16f, 0.12f, 0.085f);
        s.Paint(dirt, Grit.Earth);
        s.Tube(16, new[] { new Ring(-0.02f, 1.05f), new Ring(0.05f, 0.82f), new Ring(0.15f, 0.58f), new Ring(0.13f, 0.42f), new Ring(0.02f, 0.26f), new Ring(-0.02f, 0.1f) });
        s.Rough(0.09f, 3.2f);
        for (int i = 0; i < 22; i++)
        {
            float a = s.Range(0f, 6.283f), r = s.Range(0.4f, 1.3f), size = s.Range(0.04f, 0.15f);
            s.Paint(s.Vary(dirt, 0.35f), Grit.Earth).At(new Vector3(Mathf.Sin(a) * r, Mathf.Max(0f, 0.15f - Mathf.Abs(r - 0.6f) * 0.25f) + size * 0.2f, Mathf.Cos(a) * r), Quaternion.Euler(s.Range(0f, 90f), s.Range(0f, 360f), 0)).Box(Vector3.zero, new Vector3(size, size * 0.8f, size * 1.1f), size * 0.25f);
        }
        s.Home();
    }

    /// <summary>Centred on the origin, 0.6 wide.</summary>
    static void Medkit(ModelBuilder s)
    {
        s.Paint(new Color(0.78f, 0.77f, 0.73f), Grit.Rust).Box(Vector3.zero, new Vector3(0.6f, 0.4f, 0.24f), 0.035f);
        s.Paint(new Color(0.14f, 0.14f, 0.15f), Grit.Plain).Box(Vector3.zero, new Vector3(0.61f, 0.41f, 0.018f), 0.006f);
        s.Rod(new Vector3(-0.09f, 0.2f, 0), new Vector3(-0.08f, 0.26f, 0), 0.014f, -1f, 6).Rod(new Vector3(0.09f, 0.2f, 0), new Vector3(0.08f, 0.26f, 0), 0.014f, -1f, 6).Rod(new Vector3(-0.09f, 0.26f, 0), new Vector3(0.09f, 0.26f, 0), 0.018f, -1f, 7);
        s.Paint(new Color(0.5f, 0.5f, 0.5f), Grit.Metal);
        foreach (int side in new[] { -1, 1 }) s.Box(new Vector3(side * 0.18f, 0.185f, 0), new Vector3(0.05f, 0.045f, 0.06f), 0.008f);
        s.Paint(new Color(1f, 0.07f, 0.06f), Grit.Glow, 1.9f);
        foreach (int side in new[] { -1, 1 }) s.Box(new Vector3(0, 0, side * 0.12f), new Vector3(0.25f, 0.08f, 0.012f), 0.004f).Box(new Vector3(0, 0, side * 0.12f), new Vector3(0.08f, 0.25f, 0.0125f), 0.004f);
    }

    // ---------------------------------------------------------------- gore

    /// <summary>A flat, ragged puddle with drops flung around it.</summary>
    static void Pool(ModelBuilder s, float radius, float y, float squash)
    {
        const int Around = 44;
        float shift = s.Range(0f, 50f);
        float Bulge(float a, float detail, float seed) => ModelBuilder.Wobble(new Vector3(Mathf.Cos(a) * detail + shift, 0, Mathf.Sin(a) * detail), seed);
        float Edge(float a) => radius * (0.72f + 0.26f * Bulge(a, 1.1f, 4f) + 0.24f * Bulge(a, 3f, 9f) + 0.12f * Bulge(a, 8f, 2f));
        for (int i = 0; i < Around; i++)
        {
            float a = i * Mathf.PI * 2f / Around, b = (i + 1) % Around * Mathf.PI * 2f / Around;
            Vector3 On(float angle, float k, float h) { float r = Edge(angle) * k; return new Vector3(Mathf.Sin(angle) * r, h, Mathf.Cos(angle) * r * squash); }
            s.Triangle(new Vector3(0, y, 0), On(a, 0.93f, y), On(b, 0.93f, y));
            s.Quad(On(a, 0.93f, y), On(a, 1f, y - 0.008f), On(b, 1f, y - 0.008f), On(b, 0.93f, y));
        }
        for (int i = 0; i < 14; i++)
        {
            float a = s.Range(0f, 6.283f), r = radius * s.Range(0.75f, 1.25f), size = radius * s.Range(0.015f, 0.055f), stretch = s.Range(1f, 2.4f);
            var old = new Vector3(Mathf.Sin(a) * r, y - 0.003f, Mathf.Cos(a) * r * squash);
            Vector3 along = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * size * stretch, across = new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)) * size;
            for (int k = 0; k < 8; k++)
            {
                float p = k * Mathf.PI / 4f, q = p + Mathf.PI / 4f;
                s.Triangle(old, old + along * Mathf.Cos(p) + across * Mathf.Sin(p), old + along * Mathf.Cos(q) + across * Mathf.Sin(q), true);
            }
        }
    }

    /// <summary>A metre in radius. Tint: blood, ooze or soot.</summary>
    static void Splat(ModelBuilder s) => Pool(s.Paint(Color.white, Grit.Gore, 0f, 1f), 1f, 0.01f, s.Range(0.7f, 1f));

    /// <summary>0 to 2: meat and bone. 3: a chip of whatever was hit (tint). 4: a drop of blood (tint).</summary>
    static void Gib(ModelBuilder s, int kind)
    {
        if (kind == 3) { s.Paint(Color.white, Grit.Concrete, 0f, 1f).Box(Vector3.zero, new Vector3(0.05f, 0.028f, 0.04f), 0.008f).Rough(0.012f, 30f); return; }
        if (kind == 4) { s.Paint(Color.white, Grit.Gore, 0f, 1f).Ball(Vector3.zero, new Vector3(0.018f, 0.015f, 0.032f), 6, 4); return; }
        var meat = new Color(0.4f, 0.06f, 0.045f);
        s.Paint(meat, Grit.Gore);
        if (kind == 0) s.Ball(Vector3.zero, new Vector3(0.09f, 0.06f, 0.07f), 8, 6).Rough(0.045f, 14f);
        else if (kind == 1)
        {
            s.Paint(Bone, Grit.Plain).Rod(new Vector3(0, -0.12f, 0), new Vector3(0, 0.12f, 0), 0.016f, 0.014f, 6).Ball(new Vector3(0.012f, 0.13f, 0), Vector3.one * 0.026f, 7, 5).Ball(new Vector3(-0.012f, 0.13f, 0), Vector3.one * 0.024f, 7, 5);
            s.Paint(meat, Grit.Gore).Ball(new Vector3(0, -0.08f, 0), new Vector3(0.045f, 0.075f, 0.04f), 8, 6);
        }
        else
        {
            s.Ball(Vector3.zero, new Vector3(0.05f, 0.03f, 0.1f), 8, 6).Rough(0.03f, 12f);
            s.Paint(Bone, Grit.Plain);
            for (int i = -1; i <= 1; i++) s.Rod(new Vector3(-0.02f, 0.015f, i * 0.045f), new Vector3(0.1f, 0.05f, i * 0.05f), 0.01f, 0.006f, 5);
        }
    }

    // ---------------------------------------------------------------- beyond the wall

    /// <summary>Two rings of ruined blocks around the arena. Painted, not lit: they're all silhouette in the fog.</summary>
    static void City(ModelBuilder s)
    {
        for (int layer = 0; layer < 2; layer++)
        {
            float distance = layer == 0 ? 92f : 62f;
            int count = layer == 0 ? 34 : 24;
            for (int i = 0; i < count; i++)
            {
                float a = (i + s.Range(-0.3f, 0.3f)) * Mathf.PI * 2f / count, d = distance + s.Range(-5f, 7f), w = s.Range(9f, 17f), h = layer == 0 ? s.Range(20f, 46f) : s.Range(9f, 24f);
                var wall = Make.Shade(layer == 0 ? new Color(0.085f, 0.092f, 0.14f) : new Color(0.042f, 0.046f, 0.072f), s.Range(0.88f, 1.12f));
                s.At(new Vector3(Mathf.Sin(a) * d, 0, Mathf.Cos(a) * d), Quaternion.Euler(0, a * Mathf.Rad2Deg + 180f + s.Range(-14f, 14f), 0));
                if (layer == 1 && i % 8 == 3) { WaterTower(s, wall); continue; }
                if (layer == 0 && i % 11 == 5) { Mast(s, wall); continue; }
                Block(s, w, h, wall, layer == 0 ? 0.03f : 0.05f);
            }
        }
        s.Home();
    }

    static void Block(ModelBuilder s, float w, float h, Color wall, float lights)
    {
        bool ruined = s.Chance(0.55f);
        const int Bays = 7;
        var tops = new float[Bays];
        float bite = s.Range(0f, Bays);
        for (int b = 0; b < Bays; b++)
        {
            tops[b] = ruined ? h * (1f - 0.42f * Mathf.Exp(-(b - bite) * (b - bite) * 0.35f)) - s.Range(0f, 1.6f) : h;
            s.Paint(wall, Grit.Distant).Box(new Vector3((b + 0.5f - Bays / 2f) * w / Bays, tops[b] * 0.5f, 0), new Vector3(w / Bays + 0.02f, tops[b], 7f), 0.01f);
            if (ruined && s.Chance(0.6f)) s.Rod(new Vector3((b + 0.5f - Bays / 2f) * w / Bays, tops[b] - 0.5f, 2f), new Vector3((b + 0.5f - Bays / 2f) * w / Bays + s.Range(-0.6f, 0.6f), tops[b] + s.Range(0.5f, 2.2f), 2f), 0.09f, -1f, 4);
        }
        if (!ruined) // roof clutter
        {
            s.Box(new Vector3(s.Range(-0.3f, 0.3f) * w, h + 0.9f, 0), new Vector3(w * 0.28f, 1.8f, 4f), 0.01f);
            if (s.Chance(0.6f)) s.Rod(new Vector3(w * 0.33f, h, 0), new Vector3(w * 0.33f, h + s.Range(3f, 7f), 0), 0.1f, 0.05f, 4);
        }
        for (float y = 3f; y < h - 1.5f; y += 2.6f)
            for (int b = 0; b < Bays * 2; b++)
            {
                if (y > tops[b / 2] - 1.6f || s.Chance(0.15f)) continue;
                bool lit = s.Chance(lights);
                s.Paint(lit ? Make.Shade(Warm, s.Range(0.35f, 0.8f)) : Make.Shade(wall, s.Range(0.5f, 0.75f)), Grit.Distant, lit ? 1.2f : 0f);
                float x = (b + 0.5f - Bays) * w / (Bays * 2), hw = w / Bays * 0.15f;
                s.Quad(new Vector3(x + hw, y, 3.53f), new Vector3(x + hw, y + 1.35f, 3.53f), new Vector3(x - hw, y + 1.35f, 3.53f), new Vector3(x - hw, y, 3.53f));
            }
    }

    static void WaterTower(ModelBuilder s, Color c)
    {
        s.Paint(c, Grit.Distant);
        s.Tube(14, new[] { new Ring(13f, 3.1f), new Ring(18f, 3.1f), new Ring(20f, 0.3f) });
        foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) s.Rod(new Vector3(x * 3.2f, 0, z * 3.2f), new Vector3(x * 2.3f, 13f, z * 2.3f), 0.22f, -1f, 4).Rod(new Vector3(x * 3f, 4f, z * 3f), new Vector3(-x * 2.6f, 9.5f, z * 2.6f), 0.1f, -1f, 4);
    }

    static void Mast(ModelBuilder s, Color c)
    {
        s.Paint(Make.Shade(c, 0.8f), Grit.Distant);
        foreach (int x in new[] { -1, 1 })
        {
            s.Rod(new Vector3(x * 3f, 0, 0), new Vector3(x * 0.3f, 56f, 0), 0.3f, 0.14f, 4);
            for (int i = 0; i < 9; i++) { float a = i / 9f, b = (i + 1) / 9f; s.Rod(new Vector3(x * Mathf.Lerp(3f, 0.3f, a), a * 56f, 0), new Vector3(-x * Mathf.Lerp(3f, 0.3f, b), b * 56f, 0), 0.12f, -1f, 4); }
        }
        s.Paint(new Color(1f, 0.08f, 0.04f), Grit.Distant, 1.8f);
        foreach (float y in new[] { 29f, 56.4f }) s.Ball(new Vector3(0, y, 0), Vector3.one * 0.55f, 8, 6);
    }

    /// <summary>A street lamp's cone of light, from its top at the origin down to the road.</summary>
    public static Mesh Beam()
    {
        const float Height = 5.05f;
        var s = new ModelBuilder();
        s.Paint(Color.white, Grit.Plain, 0f, 1f);
        var rings = new Ring[7];
        for (int i = 0; i < rings.Length; i++) { float t = 1f - i / (rings.Length - 1f); rings[i] = new Ring(-Height * t, Mathf.Lerp(0.16f, 2.7f, t)); }
        s.Tube(28, rings, 0f, false);
        var mesh = s.Bake("Beam");
        var points = mesh.vertices;
        var colours = new Color[points.Length];
        for (int i = 0; i < points.Length; i++) { float t = Mathf.Clamp01(-points[i].y / Height); colours[i] = new Color(1f, 1f, 1f, (1f - t) * (1f - t) * 0.9f + 0.1f * (1f - t)); }
        mesh.colors = colours;
        return mesh;
    }
}
