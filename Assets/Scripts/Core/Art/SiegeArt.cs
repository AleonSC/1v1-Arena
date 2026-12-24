using UnityEngine;
using static ArtParts;
using Ring = Sculptor.Ring;

/// <summary>
/// Everything to look at in Castle Siege, seen from the side like a doll's house: x to the right, y up, and the front,
/// where the camera is, towards -Z. This file has the walls and rooms; the land is in SiegeArt.World.cs, and the weapons
/// and the people in SiegeArt.Engines.cs. Those face +X and are turned round for the side on the right.
/// </summary>
public static partial class SiegeArt
{
    /// <summary>Half the depth of a castle.</summary>
    public const float Deep = 1.1f;
    const float Cell = Siege.Sim.Field.Cell, Slant = Cell * 1.41421f;

    // Bits of a wall's number.
    public const int StoneWall = 1, Upright = 2, Slanting = 4, Cracked = 8, Ruined = 16;
    /// <summary>At the top, or open to the sky: it gets battlements. At the bottom: a wider foot.</summary>
    public const int Crown = 32, Foot = 64;
    /// <summary>The bits above this one: which of the look-alikes.</summary>
    public const int Sort = 128;

    static readonly Color Ashlar = new Color(0.74f, 0.7f, 0.63f), DarkAshlar = new Color(0.55f, 0.52f, 0.48f), Pale = new Color(0.86f, 0.82f, 0.74f), Hole = new Color(0.035f, 0.03f, 0.028f);
    static readonly Color Oak = new Color(0.56f, 0.4f, 0.26f), DarkOak = new Color(0.38f, 0.26f, 0.17f), Gold = new Color(0.9f, 0.66f, 0.24f), Linen = new Color(0.93f, 0.89f, 0.79f);
    static readonly Color Hide = new Color(0.42f, 0.28f, 0.17f), Straw = new Color(0.88f, 0.73f, 0.4f), Bronze = new Color(0.72f, 0.5f, 0.27f), Flesh = new Color(0.87f, 0.66f, 0.52f);

    public static void Sculpt(Art art, int which, Sculptor s)
    {
        switch (art)
        {
            case Art.SiegeWorld: World(s, which); break;
            case Art.SiegeWall: Wall(s, which); break;
            case Art.SiegeRoom: Room(s, which); break;
            case Art.SiegePart: Part(s, (EnginePart)(which & 31), ArcheryArt.Dye(which >> 5 & 1), which >> 5 & 1); break;
            case Art.SiegeMan: Man(s, (ManPart)(which & 15), ArcheryArt.Dye(which >> 5 & 1), which >> 5 & 1); break;
            default: Shot(s, (Siege.Sim.Shot)which); break;
        }
    }

    // ---------------------------------------------------------------- walls

    static bool Has(int which, int bit) => (which & bit) != 0;

    /// <summary>
    /// Uprights stand on the origin and floors lie along X from it, with their top at 0. So does a slanting one, but
    /// that is centred on the line.
    /// </summary>
    static void Wall(Sculptor s, int which)
    {
        bool stone = Has(which, StoneWall);
        if (Has(which, Upright)) { if (stone) Pier(s, which); else Posts(s, which); }
        else if (Has(which, Slanting)) { if (stone) Buttress(s, which); else Brace(s, which); }
        else if (stone) Slab(s, which);
        else Deck(s, which);
    }

    static float Shades(float by = 0.07f) => 1f + Rand(-by, by);

    static void Pier(Sculptor s, int which)
    {
        s.Use(Skin.Stone, Make.Shade(Ashlar, 0.93f)).Box(-0.29f, 0.29f, 0f, Cell, -Deep + 0.06f, Deep - 0.02f, 0.02f);
        // Longer and shorter stones up the front.
        const int courses = 7;
        for (int i = 0; i < courses; i++)
        {
            float y0 = i * Cell / courses + 0.012f, y1 = (i + 1) * Cell / courses - 0.012f, wide = i % 2 == 0 ? 0.36f : 0.31f, split = Rand(-0.12f, 0.12f);
            if (i % 2 == 0) s.Use(Skin.Plaster, Make.Shade(Ashlar, Shades() * 1.06f), 0.4f).Box(-wide, wide, y0, y1, -Deep, -Deep + 0.3f, 0.035f);
            else
            {
                s.Use(Skin.Plaster, Make.Shade(Ashlar, Shades() * 1.06f), 0.4f).Box(-wide, split - 0.01f, y0, y1, -Deep, -Deep + 0.3f, 0.035f);
                s.Use(Skin.Plaster, Make.Shade(Ashlar, Shades() * 1.06f), 0.4f).Box(split + 0.01f, wide, y0, y1, -Deep, -Deep + 0.3f, 0.035f);
            }
        }
        if (Has(which, Foot))
        {
            s.Use(Skin.Stone, DarkAshlar).Box(-0.55f, 0.55f, -0.6f, 0.34f, -Deep - 0.12f, Deep, 0.08f);
            s.Use(Skin.Plaster, Make.Shade(Pale, 0.9f), 0.4f).Box(-0.45f, 0.45f, 0.33f, 0.45f, -Deep - 0.07f, Deep, 0.04f);
        }
        if (Has(which, Crown)) Merlon(s, -0.44f, 0.44f, Cell - 0.05f, 0.82f, -Deep - 0.04f, Deep);
        Wounds(s, which, -0.3f, 0.3f, 0.3f, Cell - 0.3f, -Deep - 0.004f);
    }

    /// <summary>One tooth of a battlement, with its cap.</summary>
    static void Merlon(Sculptor s, float x0, float x1, float y, float tall, float z0, float z1)
    {
        s.Use(Skin.Stone, Make.Shade(Ashlar, Shades(0.05f))).Box(x0, x1, y, y + tall, z0, z1, 0.03f);
        s.Use(Skin.Plaster, Pale, 0.45f).Box(x0 - 0.06f, x1 + 0.06f, y + tall - 0.02f, y + tall + 0.1f, z0 - 0.06f, z1 + 0.06f, 0.03f);
    }

    static void Slab(Sculptor s, int which)
    {
        s.Use(Skin.Stone, Make.Shade(Ashlar, 0.9f)).Box(0f, Cell, -0.44f, -0.06f, -Deep, Deep, 0.02f);
        s.Use(Skin.Plaster, Pale, 0.45f).Box(-0.02f, Cell + 0.02f, -0.1f, 0f, -Deep - 0.07f, Deep, 0.025f);
        // Wedges along the front, and a corbel at either end, so it reads as a flat arch.
        const int stones = 9;
        for (int i = 0; i < stones; i++)
        {
            float a = i * Cell / stones, b = (i + 1) * Cell / stones, lean = (i + 0.5f) / stones * 2f - 1f;
            s.Use(Skin.Plaster, Make.Shade(Ashlar, Shades() * (i == stones / 2 ? 1.12f : 1.03f)), 0.4f).Cutout(-Deep - 0.03f, -Deep + 0.05f,
                new Vector2(a + 0.012f - lean * -0.05f, -0.46f), new Vector2(b - 0.012f + lean * 0.05f, -0.46f), new Vector2(b - 0.012f - lean * 0.05f, -0.11f), new Vector2(a + 0.012f - lean * 0.05f, -0.11f));
        }
        for (int k = 0; k < 2; k++)
        {
            float x = k * Cell, d = k == 0 ? 1f : -1f;
            s.Use(Skin.Plaster, Make.Shade(Ashlar, 0.98f), 0.4f).Cutout(-Deep + 0.02f, Deep - 0.1f, new Vector2(x + d * 0.2f, -0.42f), new Vector2(x + d * 0.95f, -0.42f), new Vector2(x + d * 0.62f, -0.6f), new Vector2(x + d * 0.42f, -0.8f), new Vector2(x + d * 0.3f, -1.05f), new Vector2(x + d * 0.2f, -1.05f));
        }
        if (Has(which, Crown))
        {
            for (int i = 0; i < 3; i++) Merlon(s, 0.22f + i * 1f, 0.78f + i * 1f, 0.38f, 0.66f, Deep - 0.34f, Deep);
            s.Use(Skin.Stone, Make.Shade(Ashlar, 0.95f)).Box(0f, Cell, -0.02f, 0.4f, Deep - 0.32f, Deep - 0.02f, 0.02f);
            s.Use(Skin.Plaster, Pale, 0.45f).Box(0f, Cell, 0f, 0.13f, -Deep - 0.05f, -Deep + 0.14f, 0.03f);
        }
        Wounds(s, which, 0.3f, Cell - 0.3f, -0.42f, -0.12f, -Deep - 0.034f);
    }

    static void Buttress(Sculptor s, int which)
    {
        s.Use(Skin.Stone, Make.Shade(Ashlar, 0.86f)).Box(0f, Slant, -0.2f, 0.2f, -Deep + 0.3f, Deep - 0.3f, 0.02f);
        const int stones = 8;
        for (int i = 0; i < stones; i++)
        {
            float a = i * Slant / stones, tall = i % 2 == 0 ? 0.27f : 0.235f;
            s.Use(Skin.Plaster, Make.Shade(Ashlar, Shades()), 0.4f).Box(a + 0.012f, a + Slant / stones - 0.012f, -tall, tall, -Deep + 0.2f, -Deep + 0.5f, 0.035f);
        }
        Wounds(s, which, 0.6f, Slant - 0.6f, -0.2f, 0.2f, -Deep + 0.194f);
    }

    /// <summary>What battle leaves on masonry: missing stones and cracks. Drawn on the front.</summary>
    static void Wounds(Sculptor s, int which, float x0, float x1, float y0, float y1, float z)
    {
        int bad = Has(which, Ruined) ? 2 : Has(which, Cracked) ? 1 : 0;
        if (bad == 0) return;
        bool tall = y1 - y0 > x1 - x0;
        float along = tall ? y1 - y0 : x1 - x0, across = tall ? x1 - x0 : y1 - y0;
        Vector2 At(float a, float b) => tall ? new Vector2(x0 + b, y0 + a) : new Vector2(x0 + a, y0 + b);
        s.Use(Skin.Rock, new Color(0.24f, 0.2f, 0.17f), 0f);
        for (int i = 0; i < bad * 2 + 1; i++) // cracks: a jagged line that gets thinner
        {
            float a = Rand(0.05f, 0.95f) * along, b = Rand(0f, 1f) * across, way = Rand(0f, 6.28f), w = 0.02f + 0.01f * bad;
            if (!tall && across < 0.5f) way = Rand(0f, 1f) < 0.5f ? 1.57f : -1.57f; // straight through something flat
            var p = At(a, b);
            for (int k = 0; k < 4; k++)
            {
                way += Rand(-0.9f, 0.9f);
                var d = new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * Rand(0.16f, 0.34f);
                var q = p + d;
                q.x = Mathf.Clamp(q.x, x0 - 0.05f, x1 + 0.05f); q.y = Mathf.Clamp(q.y, y0 - 0.05f, y1 + 0.05f);
                var n = new Vector2(-(q - p).y, (q - p).x).normalized;
                if ((q - p).magnitude > 0.04f) s.Cutout(z - 0.004f, z + 0.03f, p - n * w, q - n * w * 0.7f, q + n * w * 0.7f, p + n * w);
                p = q; w *= 0.7f;
            }
        }
        for (int i = 0; i < bad * 2 - 1; i++) // holes
        {
            var m = At(Rand(0.1f, 0.9f) * along, Rand(0.1f, 0.9f) * across);
            float r = Mathf.Min(across * 0.4f, Rand(0.14f, 0.2f) * (0.7f + 0.5f * bad));
            var hole = new Vector2[8];
            for (int k = 0; k < hole.Length; k++) { float a = k * Mathf.PI / 4f; hole[k] = m + new Vector2(Mathf.Cos(a) * 1.25f, Mathf.Sin(a)) * (r * Rand(0.7f, 1.15f)); }
            s.Cutout(z - 0.012f, z + 0.03f, hole);
        }
    }

    // ---------------------------------------------------------------- timber

    static void Posts(Sculptor s, int which)
    {
        for (int k = -1; k <= 1; k += 2)
            s.Use(Skin.Wood, Make.Shade(Oak, Shades())).Box(-0.17f, 0.17f, Has(which, Foot) ? -0.5f : 0f, Has(which, Crown) ? Cell + 0.25f : Cell, k * (Deep - 0.17f) - 0.17f, k * (Deep - 0.17f) + 0.17f, 0.03f);
        for (int i = 0; i < 7; i++) // planks between them, seen edge on, with the odd one sticking out
        {
            float y0 = 0.1f + i * 0.4f, out_ = Rand(0f, 0.03f);
            s.Use(Skin.Planks, Make.Shade(Oak, Shades(0.12f))).Box(-0.09f - out_, 0.09f + out_, y0, y0 + 0.37f, -Deep + 0.3f, Deep - 0.3f, 0.015f);
        }
        s.Use(Skin.Metal, Iron, 0.5f);
        foreach (float y in new[] { 0.32f, Cell - 0.42f }) s.Box(-0.19f, 0.19f, y, y + 0.09f, -Deep - 0.02f, -Deep + 0.36f, 0.01f);
        if (Has(which, Crown)) for (int k = -1; k <= 1; k += 2) s.Use(Skin.Wood, Make.Shade(Oak, 1.1f)).Push(new Vector3(0f, Cell + 0.24f, k * (Deep - 0.17f)), new Vector3(0, 45f, 0)).Lathe(4, 0.235f, 0f, 0f, 0.42f).Pop();
        if (Has(which, Foot)) s.Use(Skin.Rock, DarkAshlar).Box(-0.36f, 0.36f, -0.4f, 0.14f, -Deep - 0.1f, -Deep + 0.42f, 0.1f);
        Splits(s, which, 0f, Cell, true, -Deep - 0.004f);
    }

    static void Deck(Sculptor s, int which)
    {
        for (int k = -1; k <= 1; k++) s.Use(Skin.Wood, Make.Shade(Oak, Shades(0.05f) * 0.92f)).Box(0f, Cell, -0.36f, -0.09f, k * (Deep - 0.14f) - 0.12f, k * (Deep - 0.14f) + 0.12f, 0.025f);
        for (int i = 0; i < 10; i++)
        {
            float x = i * Cell / 10f;
            s.Use(Skin.Planks, Make.Shade(Oak, 1.08f * Shades(0.1f))).Box(x + 0.012f, x + Cell / 10f - 0.012f, -0.1f, 0f, -Deep - Rand(0.02f, 0.1f), Deep, 0.015f);
        }
        s.Use(Skin.Metal, Iron, 0.5f);
        for (int k = 0; k < 2; k++) s.Box(k * (Cell - 0.5f) + 0.2f, k * (Cell - 0.5f) + 0.3f, -0.38f, -0.09f, -Deep - 0.02f, -Deep + 0.1f, 0.01f);
        if (Has(which, Crown)) // a railing at the back
        {
            for (int i = 0; i < 3; i++) s.Use(Skin.Wood, Make.Shade(DarkOak, 1.15f)).Box(0.2f + i * 1.25f, 0.32f + i * 1.25f, -0.05f, 0.95f, Deep - 0.16f, Deep - 0.04f, 0.02f);
            s.Use(Skin.Wood, Oak).Box(0f, Cell, 0.42f, 0.52f, Deep - 0.2f, Deep - 0.13f, 0.02f).Box(0f, Cell, 0.86f, 0.97f, Deep - 0.21f, Deep - 0.12f, 0.02f);
        }
        Splits(s, which, 0f, Cell, false, -Deep - 0.004f);
    }

    static void Brace(Sculptor s, int which)
    {
        for (int k = -1; k <= 1; k += 2) s.Use(Skin.Wood, Make.Shade(Oak, Shades() * 0.94f)).Box(0f, Slant, -0.15f, 0.15f, k * (Deep - 0.42f) - 0.14f, k * (Deep - 0.42f) + 0.14f, 0.03f);
        s.Use(Skin.Metal, Iron, 0.5f);
        foreach (float x in new[] { 0.42f, Slant / 2f, Slant - 0.5f })
        {
            s.Box(x, x + 0.09f, -0.17f, 0.17f, -Deep + 0.26f, -Deep + 0.6f, 0.01f);
            s.Ball(new Vector3(x + 0.045f, 0f, -Deep + 0.26f), new Vector3(0.05f, 0.05f, 0.03f), 8);
        }
        Splits(s, which, 0.3f, Slant - 0.3f, false, -Deep + 0.276f, 0.12f);
    }

    /// <summary>Splintered wood: dark splits along the grain and a bite out of the edge.</summary>
    static void Splits(Sculptor s, int which, float from, float to, bool up, float z, float half = -1f)
    {
        int bad = Has(which, Ruined) ? 2 : Has(which, Cracked) ? 1 : 0;
        s.Use(Skin.Plain, Hole, 0f);
        for (int i = 0; i < bad * 3; i++)
        {
            float a = Rand(from + 0.3f, to - 0.9f), l = Rand(0.35f, 0.8f), across = half > 0f ? Rand(-half, half) : up ? Rand(-0.12f, 0.12f) : Rand(-0.32f, -0.14f), w = Rand(0.014f, 0.024f) * bad;
            Vector2 P(float x, float y) => up ? new Vector2(y, x) : new Vector2(x, y);
            s.Cutout(z - 0.012f, z + 0.02f, P(a, across), P(a + l * 0.4f, across - w), P(a + l, across + 0.02f), P(a + l * 0.5f, across + w));
        }
        if (bad < 2) return;
        s.Use(Skin.Wood, Straw);
        for (int i = 0; i < 6; i++)
        {
            float a = Rand(from + 0.4f, to - 0.4f), across = half > 0f ? half : up ? 0.15f : -0.34f;
            var p = up ? new Vector3(across * (i % 2 == 0 ? 1f : -1f), a, z + 0.06f) : new Vector3(a, across, z + 0.06f);
            s.Bar(p, p + new Vector3(Rand(-0.16f, 0.16f), Rand(-0.16f, 0.16f), -0.1f), 0.022f, 4, 0.004f, 0f);
        }
    }

    // ---------------------------------------------------------------- rooms

    // A room's number: its material, what hangs there, and whose it is.
    public const int StoneRoom = 1, RoomSide = 2, RoomSort = 4;

    /// <summary>The back of a cell with walls round it: (0, 0) is its lower left corner.</summary>
    static void Room(Sculptor s, int which)
    {
        bool stone = Has(which, StoneRoom);
        int side = Has(which, RoomSide) ? 1 : 0, sort = which / RoomSort % 6;
        var c = ArcheryArt.Dye(side);
        const float z = Deep - 0.12f, e = 0.12f;
        bool window = sort == 1 || sort == 4;
        float x0 = 1.05f, x1 = 1.95f, y0 = 1.0f, y1 = 1.85f; // the window
        if (stone) s.Use(Skin.Stone, new Color(0.47f, 0.43f, 0.39f)); else s.Use(Skin.Planks, new Color(0.4f, 0.28f, 0.18f));
        if (!window) s.Box(-e, Cell + e, -e, Cell - 0.05f, z, Deep + 0.1f, 0f);
        else
        {
            s.Box(-e, x0, -e, Cell - 0.05f, z, Deep + 0.1f, 0f).Box(x1, Cell + e, -e, Cell - 0.05f, z, Deep + 0.1f, 0f);
            s.Box(x0, x1, -e, y0, z, Deep + 0.1f, 0f).Box(x0, x1, y1, Cell - 0.05f, z, Deep + 0.1f, 0f);
            if (stone)
            {
                // A round arch over it.
                for (int i = 0; i < 7; i++)
                {
                    float a = Mathf.PI * (i + 0.04f) / 7f, b = Mathf.PI * (i + 0.96f) / 7f;
                    Vector2 P(float t, float r) => new Vector2(1.5f - Mathf.Cos(t) * r, y1 - 0.1f + Mathf.Sin(t) * r);
                    s.Use(Skin.Plaster, Make.Shade(Pale, 0.72f * Shades()), 0.4f).Cutout(z - 0.07f, z + 0.02f, P(a, 0.45f), P(b, 0.45f), P(b, 0.72f), P(a, 0.72f));
                }
                s.Use(Skin.Plaster, Make.Shade(Pale, 0.75f), 0.4f).Box(x0 - 0.1f, x1 + 0.1f, y0 - 0.1f, y0, z - 0.12f, z + 0.05f, 0.02f);
            }
            s.Use(Skin.Metal, Iron, 0.4f);
            for (int i = 1; i <= 2; i++) s.Box(Mathf.Lerp(x0, x1, i / 3f) - 0.025f, Mathf.Lerp(x0, x1, i / 3f) + 0.025f, y0, y1, z + 0.04f, z + 0.09f, 0f);
            s.Box(x0, x1, 1.4f, 1.45f, z + 0.04f, z + 0.09f, 0f);
        }
        if (stone) s.Use(Skin.Plaster, Make.Shade(Pale, 0.55f), 0.4f).Box(-e, Cell + e, 0f, 0.16f, z - 0.05f, z + 0.02f, 0.02f);
        else for (int i = 0; i < 2; i++) s.Use(Skin.Wood, DarkOak).Box(0.5f + i * 1.8f, 0.7f + i * 1.8f, 0f, Cell - 0.4f, z - 0.08f, z + 0.02f, 0.02f);
        switch (sort)
        {
            case 0: // a banner, turned to face the front
                s.Push(new Vector3(1.5f, 0f, z), new Vector3(0, 180f, 0));
                ArcheryArt.Banner(s, 0f, 2.25f, 0f, 0.9f, 1.35f, c, side);
                s.Pop();
                break;
            case 2:
            case 4:
                for (int k = -1; k <= 1; k += 2) ArcheryArt.Torch(s, 1.5f + k * (sort == 4 ? 1f : 0.85f), 1.7f, z, -1f);
                break;
            case 3: // shelves
                for (int i = 0; i < 2; i++)
                {
                    s.Use(Skin.Wood, Oak).Box(0.75f, 2.25f, 1.05f + i * 0.55f, 1.11f + i * 0.55f, z - 0.3f, z, 0.01f);
                    for (int k = 0; k < 5; k++)
                        s.Use(Skin.Plain, Make.Shade(k % 2 == 0 ? new Color(0.62f, 0.33f, 0.2f) : new Color(0.3f, 0.42f, 0.34f), Shades(0.2f)), 0.6f).Push(new Vector3(0.95f + k * 0.28f, 1.11f + i * 0.55f, z - 0.15f), default, Rand(0.8f, 1.1f)).Lathe(9, 0.06f, 0f, 0.09f, 0.08f, 0.09f, 0.16f, 0.045f, 0.24f, 0.055f, 0.28f, 0f, 0.28f).Pop();
                }
                break;
            case 5: // a shield over crossed spears
                s.Use(Skin.Wood, Oak).Bar(new Vector3(0.9f, 1f, z - 0.05f), new Vector3(2.1f, 2.2f, z - 0.05f), 0.025f, 6).Bar(new Vector3(2.1f, 1f, z - 0.05f), new Vector3(0.9f, 2.2f, z - 0.05f), 0.025f, 6);
                s.Push(new Vector3(1.5f, 1.65f, z - 0.08f), new Vector3(0, 180f, 0));
                FigureArt.Shield(s, c, 0.75f);
                s.Pop();
                break;
        }
    }
}
