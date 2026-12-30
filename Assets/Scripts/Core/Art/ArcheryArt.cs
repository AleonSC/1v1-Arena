using UnityEngine;
using static ArtParts;
using Ring = Sculptor.Ring;

/// <summary>
/// Everything to look at in Archery Duel. Where people can walk and what stops arrows is up to ArcheryFort and
/// ArcheryArena; keep the two in step.
/// </summary>
public static class ArcheryArt
{
    const float Edge = ArcheryDuel.Gap / 2f; // from the middle of the field to each castle's wall

    /// <summary>The way the sunlight travels: across the field, so it blinds neither side.</summary>
    public static readonly Vector3 SunAngles = new Vector3(38f, 14f, 0f);

    static readonly Color Stone = new Color(0.74f, 0.69f, 0.61f), DarkStone = new Color(0.58f, 0.54f, 0.49f), Pale = new Color(0.84f, 0.8f, 0.72f);
    static readonly Color Oak = new Color(0.52f, 0.37f, 0.24f), DarkOak = new Color(0.36f, 0.25f, 0.17f), Straw = new Color(0.88f, 0.73f, 0.4f), Gold = new Color(0.86f, 0.63f, 0.22f);
    static readonly Color Linen = new Color(0.93f, 0.89f, 0.79f), Leather = new Color(0.36f, 0.23f, 0.14f), DarkLeather = new Color(0.23f, 0.15f, 0.1f), Flesh = new Color(0.86f, 0.66f, 0.53f);
    static readonly Color Meadow = new Color(0.4f, 0.55f, 0.24f), Leaf = new Color(0.36f, 0.52f, 0.2f), Dark = new Color(0.03f, 0.028f, 0.026f);

    public static void Sculpt(Art art, int which, Sculptor s)
    {
        switch (art)
        {
            case Art.ArcheryWorld: World(s); break;
            case Art.Castle: Castle(s, which); break;
            case Art.Grille: Grille(s, which); break;
            case Art.BowGrip: BowGrip(s, Dye(which & 1)); break;
            case Art.BowLimb: BowLimb(s, false, Dye(which & 1)); break;
            case Art.BowTip: BowLimb(s, true, Dye(which & 1)); break;
            case Art.BowString: s.Use(Skin.Cloth, Linen, 0.4f).Bar(Vector3.back * 0.5f, Vector3.forward * 0.5f, 0.5f, 6, -1f, 0f); break;
            case Art.BowHand: BowHand(s, Dye(which & 1), (which & 2) != 0); break;
            default: Arrow(s, Dye(which & 1)); break;
        }
    }

    /// <summary>A player's colour as cloth: out in the sun the bright one of the HUD would wash out.</summary>
    public static Color Dye(int player) => player == 0 ? new Color(0.78f, 0.17f, 0.14f) : new Color(0.13f, 0.36f, 0.74f);

    public static Backdrop.Mood Mood()
    {
        var m = new Backdrop.Mood
        {
            SunAngles = SunAngles,
            Sun = new Vector3(2.55f, 2.1f, 1.5f), Zenith = new Vector3(0.1f, 0.27f, 0.68f), Horizon = new Vector3(0.56f, 0.7f, 0.86f), Ground = new Vector3(0.3f, 0.27f, 0.18f),
            Glow = new Vector3(0.75f, 0.55f, 0.3f), GlowTight = 7f, Haze = 0.0021f, Exposure = 0.8f,
            Clouds = new Vector4(0.5f, 0.8f, 0.26f, 0.006f), Fill = new Vector3(0.24f, 0.21f, 0.17f), Wind = 1f,
            Lamps = new Backdrop.Lamp[8], Rooms = new Backdrop.Room[2],
        };
        for (int p = 0; p < 2; p++)
        {
            float side = p == 0 ? -1f : 1f;
            // The castle's own space: x to its right, z towards the field.
            Vector3 At(float x, float y, float z) => new Vector3(side * (Edge + ArcheryFort.FrontZ - z), y, side * x);
            for (int i = 0; i < 4; i++)
                m.Lamps[p * 4 + i] = new Backdrop.Lamp { Pos = i < 2 ? At(i == 0 ? -5.5f : 5.5f, 2.1f, 3.7f) : At(i == 2 ? -8.2f : 8.2f, 3f, -6.4f), Light = new Vector3(3.4f, 1.5f, 0.45f), Range = 7f };
            Vector3 a = At(-9f, -0.1f, 1.9f), b = At(9f, 3.62f, 4.3f);
            m.Rooms[p] = new Backdrop.Room { Min = Vector3.Min(a, b), Max = Vector3.Max(a, b), Open = new Vector3(side, 0f, 0f), Storey = 3.6f, Deep = 3.2f };
        }
        return m;
    }

    // ---------------------------------------------------------------- land

    public static float Noise(float x, float z, float size) => Mathf.PerlinNoise(x / size + 71.3f, z / size + 33.7f);

    /// <summary>Height of the land: flat round the tournament ground, then hills, then mountains.</summary>
    static float Land(float x, float z)
    {
        float d = Mathf.Sqrt(x * x + z * z);
        float hills = Mathf.SmoothStep(0f, 1f, (d - 62f) / 90f) * (Noise(x, z, 62f) * 21f + Noise(x, z, 21f) * 4.5f - 5f);
        float rise = Mathf.SmoothStep(0f, 1f, (d - 205f) / 170f);
        return -0.06f + hills + (rise > 0f ? rise * Peaks(x, z) : 0f);
    }

    /// <summary>Sharp ridges, with smaller ones where it's already high.</summary>
    public static float Peaks(float x, float z)
    {
        float sum = 0f, height = 78f, size = 120f, keep = 1f;
        for (int i = 0; i < 4; i++)
        {
            float r = 1f - Mathf.Abs(Noise(x + i * 37f, z - i * 53f, size) * 2f - 1f);
            r *= r;
            sum += r * keep * height;
            keep = Mathf.Clamp01(r * 1.5f) * keep;
            height *= 0.46f; size *= 0.43f;
        }
        return sum - 12f;
    }

    static void World(Sculptor s)
    {
        Sky(s);
        // Meadows, darker where the woods are.
        s.FromAbove = true;
        s.Use(Skin.Grass, Meadow, 0.3f);
        s.Sheet(72, 46, (u, v) => { float a = u * Mathf.PI * 2f, r = 4f + 236f * v * v; return Ground(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }, Vector3.up, (u, v) =>
        {
            float a = u * Mathf.PI * 2f, r = 4f + 236f * v * v, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
            var c = Color.Lerp(Meadow, new Color(0.5f, 0.58f, 0.25f), Mathf.Clamp01(Noise(x, z, 17f) * 1.6f - 0.4f));
            c = Color.Lerp(c, new Color(0.3f, 0.44f, 0.2f), Mathf.Clamp01((Noise(x, z, 44f) - 0.52f) * 5f) * Mathf.Clamp01((r - 60f) / 40f));
            c.a = 0.3f;
            return c;
        });
        // Mountains, with snow where it's high and not too steep.
        s.Use(Skin.Rock, Color.white, 0.4f);
        s.Sheet(260, 46, (u, v) => { float a = u * Mathf.PI * 2f, r = 225f + 235f * v; return Ground(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }, Vector3.up, (u, v) =>
        {
            float a = u * Mathf.PI * 2f, r = 225f + 235f * v, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r, y = Land(x, z);
            float steep = (Mathf.Abs(Land(x + 3f, z) - y) + Mathf.Abs(Land(x, z + 3f) - y)) / 3f, patch = Noise(x, z, 13f);
            var c = Color.Lerp(new Color(0.33f, 0.44f, 0.2f), Color.Lerp(new Color(0.4f, 0.37f, 0.35f), new Color(0.54f, 0.5f, 0.46f), patch), Mathf.Clamp01((y - 30f) / 24f + steep * 0.35f - 0.35f + (patch - 0.5f) * 0.8f));
            return Color.Lerp(c, Color.white, Mathf.Clamp01((y - 66f - steep * 13f + patch * 14f) / 9f));
        });
        s.FromAbove = false;
        Woods(s);
        Meadows(s);
        Field(s);
        Tilt(s);
        for (int k = -1; k <= 1; k += 2)
        {
            Moat(s, k);
            Lances(s, k);
            Stand(s, k);
        }
        // Striped pavilions beyond the field's corners.
        Pavilion(s, new Vector3(-24f, 0, 23.5f), 3.1f, Dye(0));
        Pavilion(s, new Vector3(-31f, 0, 21.5f), 2.4f, Linen);
        Pavilion(s, new Vector3(-23f, 0, -24.5f), 2.7f, Dye(0));
        Pavilion(s, new Vector3(24f, 0, -23.5f), 3.1f, Dye(1));
        Pavilion(s, new Vector3(31f, 0, -21.5f), 2.4f, Linen);
        Pavilion(s, new Vector3(23f, 0, 24.5f), 2.7f, Dye(1));
        // A village in the hills, so the land looks lived in.
        for (int i = 0; i < 16; i++)
        {
            float a = i < 9 ? 1.12f + i * 0.035f : 4.0f + (i - 9) * 0.04f, d = 104f + (i * 37 % 5) * 7f;
            House(s, Ground(Mathf.Cos(a) * d, Mathf.Sin(a) * d), Rand(4.5f, 7f), Rand(3.6f, 5f), Rand(0f, 180f), i == 4);
        }
    }

    static Vector3 Ground(float x, float z) => new Vector3(x, Land(x, z), z);

    /// <summary>Whether something of this size can stand here without being in a castle, a stand, or in the way.</summary>
    static bool Free(float x, float z, float room) =>
        (Mathf.Abs(x) > 41f + room || Mathf.Abs(z) > 16.5f + room) && (Mathf.Abs(x) > 18f + room || Mathf.Abs(z) > 27f + room) && Mathf.Abs(z) + Mathf.Abs(x) > 44f + room;

    static void Woods(Sculptor s)
    {
        for (int i = 0; i < 46; i++) // proper trees nearby
        {
            float a = i * 2.399963f, d = 46f + 50f * Mathf.Sqrt((i + 0.5f) / 46f), x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
            if (Free(x, z, 4f)) Tree(s, Ground(x, z), Rand(7f, 11.5f), i % 5);
        }
        for (int i = 0; i < 620; i++) // woods on the hills: a few big sprays of leaves each
        {
            float a = i * 2.399963f, d = 92f + 145f * Mathf.Sqrt((i + 0.5f) / 620f), x = Mathf.Cos(a) * d + Rand(-5f, 5f), z = Mathf.Sin(a) * d + Rand(-5f, 5f);
            if (Noise(x, z, 44f) < 0.5f) continue;
            float h = Rand(8f, 14f);
            var c = Color.Lerp(new Color(0.24f, 0.4f, 0.17f), new Color(0.4f, 0.5f, 0.2f), Random.value);
            var foot = Ground(x, z);
            if (i % 3 == 0) Fir(s, foot, h * 1.15f, 9);
            else Foliage(s, foot + Vector3.up * h * 0.5f, new Vector3(h * 0.34f, h * 0.42f, h * 0.34f), 15, h * 0.34f, c, 0f);
        }
    }

    public static void Tree(Sculptor s, Vector3 foot, float h, int kind)
    {
        if (kind == 1) { Fir(s, foot, h * 1.25f, 46); return; }
        s.Push(foot, new Vector3(0, Rand(0f, 360f), 0));
        s.Use(Skin.Bark, new Color(0.5f, 0.42f, 0.33f), 0.3f);
        float r = h * 0.032f, lean = Rand(-0.05f, 0.05f) * h;
        s.Loft(10, new Ring(0, -0.3f, 0, r * 2.1f, r * 2f), new Ring(0, 0.35f, 0, r * 1.25f, r * 1.2f), new Ring(lean * 0.4f, h * 0.26f, 0, r, r), new Ring(lean, h * 0.55f, 0, r * 0.62f, r * 0.62f), new Ring(lean * 1.3f, h * 0.82f, 0, r * 0.2f, r * 0.2f));
        for (int i = 0; i < 5; i++)
        {
            float a = i * 1.3f + Rand(0f, 0.8f), y = h * Rand(0.3f, 0.5f), reach = h * Rand(0.2f, 0.3f);
            var end = new Vector3(Mathf.Cos(a) * reach, y + h * 0.18f, Mathf.Sin(a) * reach);
            s.Bar(new Vector3(lean * 0.6f, y, 0), end, r * 0.42f, 6, r * 0.14f);
        }
        var c = kind == 3 ? new Color(0.5f, 0.56f, 0.22f) : Make.Vary(Leaf, 0.12f);
        Foliage(s, new Vector3(lean, h * 0.66f, 0), new Vector3(h * 0.27f, h * 0.31f, h * 0.27f), 70, h * 0.115f, c, 0.05f, -0.8f);
        for (int i = 0; i < 4; i++)
        {
            float a = i * 1.57f + Rand(-0.4f, 0.4f), k = h * Rand(0.15f, 0.2f);
            Foliage(s, new Vector3(lean + Mathf.Cos(a) * h * 0.21f, h * Rand(0.48f, 0.64f), Mathf.Sin(a) * h * 0.21f), new Vector3(k, k * 0.82f, k), 26, h * 0.1f, Make.Shade(c, Rand(0.88f, 1.08f)), 0.05f);
        }
        s.Pop();
    }

    public static void Fir(Sculptor s, Vector3 foot, float h, int cards)
    {
        if (cards > 20) s.Use(Skin.Bark, new Color(0.42f, 0.34f, 0.27f), 0.3f).Rod(foot + Vector3.down * 0.2f, h * 0.026f, h * 0.9f, 8, 0.02f);
        var c = Make.Vary(new Color(0.2f, 0.34f, 0.2f), 0.12f);
        for (int i = 0; i < cards; i++)
        {
            float t = (i + 0.5f) / cards, a = i * 2.399963f, r = h * 0.21f * (1f - t) + 0.05f;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            float k = Mathf.Lerp(h * 0.17f, h * 0.07f, t) * (cards > 20 ? 1f : 1.5f);
            s.Use(Skin.Leaves, Make.Shade(c, Rand(0.8f, 1.15f)), 0.4f);
            s.Leaf(foot + Vector3.up * h * (0.14f + 0.84f * t) + d * r * 0.6f, Vector3.Cross(Vector3.up, d) * k, (d * 0.85f + Vector3.down * 0.5f).normalized * k, (d + Vector3.up * 0.5f).normalized);
        }
    }

    static void Meadows(Sculptor s)
    {
        var colors = new[] { new Color(1f, 0.95f, 0.9f), new Color(1f, 0.82f, 0.25f), new Color(0.9f, 0.3f, 0.25f), new Color(0.6f, 0.45f, 0.9f) };
        for (int i = 0; i < 900; i++)
        {
            float a = Rand(0f, 6.283f), d = Rand(28f, 78f), x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
            if (!Free(x, z, 0.3f) && !(Mathf.Abs(x) < 41f && Mathf.Abs(x) > 17f && Mathf.Abs(z) > 15.3f)) continue;
            var foot = Ground(x, z);
            float h = Rand(0.18f, 0.42f);
            var side = Quaternion.Euler(0, Rand(0f, 360f), 0) * Vector3.right;
            // A tuft: blades fanning out of one spot.
            s.Use(Skin.Canvas, Make.Vary(new Color(0.42f, 0.58f, 0.22f), 0.2f), 0.3f);
            s.Sway = new Vector4(0.05f, x + z, 0f, 2.2f);
            for (int b = -2; b <= 2; b++)
            {
                Vector3 p = foot + side * b * 0.035f, tip = p + side * b * 0.07f + Vector3.up * h * (1f - Mathf.Abs(b) * 0.13f), n = Vector3.Cross(side, Vector3.up);
                s.Tri(s.Point(p - side * 0.018f, n, side, Vector3.up, 0, 0), s.Point(p + side * 0.018f, n, side, Vector3.up, 0.04f, 0), s.Point(tip, (n + Vector3.up).normalized, side, Vector3.up, 0.02f, h));
            }
            if (i % 4 == 0)
            {
                s.Use(Skin.Plain, colors[(i / 4 + (int)(d / 9f)) % 4], 0.4f);
                for (int b = 0; b < 3; b++) s.Ball(foot + new Vector3(Rand(-0.16f, 0.16f), h * Rand(0.8f, 1.2f), Rand(-0.16f, 0.16f)), new Vector3(0.035f, 0.022f, 0.035f), 6);
            }
            s.Sway = Vector4.zero;
        }
    }

    public static void House(Sculptor s, Vector3 foot, float wide, float deep, float turn, bool church, Color? roof = null)
    {
        s.Push(foot, new Vector3(0, turn, 0));
        float h = church ? 5.5f : Rand(2.8f, 3.8f), x = wide / 2f, z = deep / 2f, top = h + deep * 0.62f;
        s.Use(Skin.Plaster, new Color(0.9f, 0.85f, 0.74f)).Box(-x, x, -2f, h, -z, z, 0f);
        s.Push(Vector3.zero, new Vector3(0, -90f, 0));
        s.Cutout(-x, x, new Vector2(-z, h), new Vector2(z, h), new Vector2(0, top)); // gables
        s.Pop();
        s.Use(Skin.RoofTiles, roof ?? new Color(0.7f, 0.38f, 0.26f));
        for (int k = -1; k <= 1; k += 2)
            s.Face(new Vector3(-x - 0.3f, h - 0.25f, k * (z + 0.35f)), new Vector3(x + 0.3f, h - 0.25f, k * (z + 0.35f)), new Vector3(x + 0.3f, top, 0), new Vector3(-x - 0.3f, top, 0), new Vector3(0, 1f, k));
        s.Use(Skin.Wood, DarkOak);
        for (int k = -1; k <= 1; k += 2)
            for (int i = 0; i <= 3; i++) s.Box(-x + i * wide / 3f - 0.09f, -x + i * wide / 3f + 0.09f, 0, h, k * z, k * (z + 0.06f), 0f);
        if (church)
        {
            s.Use(Skin.Stone, Stone).Box(x, x + 3f, -2f, 11f, -1.5f, 1.5f, 0f);
            s.Use(Skin.RoofTiles, new Color(0.4f, 0.42f, 0.46f)).Push(new Vector3(x + 1.5f, 0, 0), new Vector3(0, 45f, 0)).Lathe(4, 2.5f, 10.8f, 0.05f, 18.5f).Pop();
        }
        s.Pop();
    }

    // ---------------------------------------------------------------- the field

    static void Field(Sculptor s)
    {
        s.Use(Skin.Sand, new Color(0.86f, 0.73f, 0.52f), 0.35f);
        float x = Edge - 3.7f;
        Floor(s, -x, x, -17f, 17f, 0f);
        for (int k = -1; k <= 1; k += 2) Floor(s, k > 0 ? Edge - 0.3f : -Edge - 0.02f, k > 0 ? Edge + 0.02f : -Edge + 0.3f, -17f, 17f, 0f);
        // Chalk lines for the riders.
        s.Use(Skin.Cloth, new Color(0.95f, 0.93f, 0.88f), 0.3f);
        for (int k = -1; k <= 1; k += 2)
        {
            for (int i = 0; i < 9; i++) Floor(s, k * 3.4f - 0.05f, k * 3.4f + 0.05f, -13f + i * 3f + Rand(-0.1f, 0f), -13f + i * 3f + Rand(1.7f, 2.1f), 0.006f);
            Floor(s, k > 0 ? 0.9f : -3.4f, k > 0 ? 3.4f : -0.9f, k * 13.2f - 0.05f, k * 13.2f + 0.05f, 0.006f);
        }
        // Straw blown about, and small stones.
        for (int i = 0; i < 130; i++)
        {
            float px = Rand(-13.5f, 13.5f), pz = Rand(-16f, 16f);
            var d = Quaternion.Euler(0, Rand(0f, 360f), 0) * Vector3.right * Rand(0.06f, 0.16f);
            if (i % 5 == 0) s.Use(Skin.Rock, new Color(0.66f, 0.6f, 0.52f)).Block(new Vector3(px, 0.012f, pz), new Vector3(Rand(0.04f, 0.09f), 0.04f, Rand(0.04f, 0.08f)), 0.015f);
            else s.Use(Skin.Straw, Straw).Beam(new Vector3(px, 0.012f, pz) - d, new Vector3(px, 0.014f, pz) + d, 0.012f, 0.006f, 0f);
        }
        // Hoof prints down both lanes.
        s.Use(Skin.Dirt, new Color(0.6f, 0.48f, 0.34f), 0.2f);
        for (int k = -1; k <= 1; k += 2)
            for (int i = 0; i < 34; i++)
            {
                s.Push(new Vector3(k * (1.5f + (i % 2) * 0.35f + Rand(-0.12f, 0.12f)), 0.004f, -12f + i * 0.72f), new Vector3(0, Rand(-16f, 16f), 0));
                s.Arc(8, -130f, 260f, 0.045f, 0.001f, 0.085f, 0.004f);
                s.Pop();
            }
    }

    /// <summary>The barrier down the middle, draped in cloth. The solid part is 1.19 m high.</summary>
    static void Tilt(Sculptor s)
    {
        s.Use(Skin.Wood, Oak);
        for (int i = 0; i <= 12; i++)
        {
            float z = -12f + i * 2f;
            s.Box(-0.055f, 0.055f, 0, 1.12f, z - 0.05f, z + 0.05f, 0.01f);
            for (int k = -1; k <= 1; k += 2) s.Beam(new Vector3(k * 0.36f, 0.01f, z), new Vector3(k * 0.05f, 0.5f, z), 0.05f, 0.05f, 0.008f);
        }
        s.Box(-0.1f, 0.1f, 1.1f, 1.19f, -12.1f, 12.1f, 0.02f);
        for (int i = 0; i < 12; i++)
        {
            var c = i % 2 == 0 ? Linen : i % 4 == 1 ? Dye(0) : Dye(1);
            float z0 = -12f + i * 2f;
            for (int k = -1; k <= 1; k += 2)
            {
                float side = k;
                // Hangs from the rail with a scalloped hem, one end pinned a little higher.
                System.Func<float, float, float> hem = (u, v) => Mathf.Lerp(1.13f, 0.34f - 0.12f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f)), v);
                System.Func<float, float, float> bulge = (u, v) => 0.062f + v * 0.022f * (1f + Mathf.Sin(u * Mathf.PI * 8f + 1.5f));
                s.Use(Skin.Canvas, c, 0.4f).Sheet(32, 5, (u, v) => new Vector3(side * bulge(u, v), hem(u, v), z0 + u * 2f), new Vector3(side, 0, 0), null, (u, v) => new Vector4(0.02f * v, z0 + u * 5f, 0f, 2.4f));
                s.Use(Skin.Canvas, i % 2 == 0 ? Gold : Linen, 0.5f).Sheet(32, 1, (u, v) => new Vector3(side * (bulge(u, 1f) + 0.004f), hem(u, 1f) + v * 0.05f - 0.005f, z0 + u * 2f), new Vector3(side, 0, 0), null, (u, v) => new Vector4(0.02f, z0 + u * 5f, 0f, 2.4f));
                if (i % 2 == 0)
                {
                    s.Push(new Vector3(side * 0.1f, 0.78f, z0 + 1f), Quaternion.LookRotation(new Vector3(side, 0, 0)), Vector3.one * 0.2f);
                    Emblem(s, i / 2 % 2, i % 4 == 0 ? Dye(0) : Dye(1), 0.02f);
                    s.Pop();
                }
            }
        }
    }

    /// <summary>Each side's sign, one metre across, in the XY plane: a sun or a star of crossed lances.</summary>
    static void Emblem(Sculptor s, int player, Color c, float thick)
    {
        s.Use(Skin.Canvas, c, 0.6f);
        int points = player == 0 ? 12 : 8;
        var p = new Vector2[points * 2];
        for (int i = 0; i < p.Length; i++)
        {
            float a = i * Mathf.PI / points + Mathf.PI / 2f;
            float r = i % 2 == 1 ? player == 0 ? 0.62f : 0.36f : player == 1 && i % 4 == 2 ? 0.62f : 1f;
            p[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }
        s.Cutout(0f, thick, p);
    }

    static void Moat(Sculptor s, int k)
    {
        float x = k * (Edge - 2f);
        s.Use(Skin.Water, new Color(0.14f, 0.3f, 0.32f), 0.9f);
        Floor(s, x - 1.5f, x + 1.5f, -17f, 17f, 0.045f);
        for (int e = -1; e <= 1; e += 2) // kerb stones of uneven length
        {
            float z = -17f;
            while (z < 16.9f)
            {
                float to = Mathf.Min(17f, z + Rand(0.7f, 1.3f));
                s.Use(Skin.Stone, Make.Vary(DarkStone, 0.08f)).Box(x + e * 1.6f - 0.16f, x + e * 1.6f + 0.16f, -0.3f, 0.18f + Rand(-0.012f, 0.012f), z + 0.008f, to - 0.008f, 0.03f);
                z = to;
            }
        }
        for (int e = -1; e <= 1; e += 2) s.Use(Skin.Stone, DarkStone).Box(x - 1.8f, x + 1.8f, -0.3f, 0.2f, e * 17f, e * 17.25f, 0.02f);
        for (int i = 0; i < 26; i++) // lily pads
        {
            float z = Rand(3f, 16f) * (i % 2 == 0 ? 1f : -1f), px = x + Rand(-1.2f, 1.2f), r = Rand(0.09f, 0.2f);
            s.Push(new Vector3(px, 0.05f, z), new Vector3(0, Rand(0f, 360f), 0));
            s.Use(Skin.Plain, Make.Vary(new Color(0.3f, 0.5f, 0.2f), 0.15f), 0.7f).Arc(12, 20f, 325f, r, 0.002f, 0f, 0.006f);
            if (i % 6 == 0) { s.Use(Skin.Plain, new Color(1f, 0.86f, 0.9f), 0.5f).Ball(new Vector3(0, 0.03f, 0), new Vector3(0.05f, 0.03f, 0.05f), 8); }
            s.Pop();
        }
        for (int i = 0; i < 70; i++) // reeds along the ends
        {
            float z = (i % 2 == 0 ? 1f : -1f) * Rand(12.5f, 16.8f), px = x + (Random.value < 0.5f ? -1f : 1f) * Rand(1.05f, 1.42f), h = Rand(0.5f, 1.15f);
            s.Sway = new Vector4(0.03f, z * 2f + px, 0f, 1.8f);
            s.Use(Skin.Canvas, Make.Vary(new Color(0.44f, 0.56f, 0.26f), 0.15f), 0.3f).Bar(new Vector3(px, -0.12f, z), new Vector3(px + Rand(-0.12f, 0.12f), h, z + Rand(-0.12f, 0.12f)), 0.011f, 4, 0.004f, 0f);
            if (i % 5 == 0) s.Use(Skin.Cloth, new Color(0.4f, 0.26f, 0.15f)).Rod(new Vector3(px, h * 0.8f, z), 0.024f, 0.16f, 6);
            s.Sway = Vector4.zero;
        }

        // The drawbridge, let down, with its chains.
        float bx = k * (Edge - 1.9f);
        for (int i = 0; i < 7; i++)
        {
            float z = (i - 3) * 0.48f;
            s.Use(Skin.Wood, Make.Vary(Oak, 0.1f)).Box(bx - 2f, bx + 2f, 0.15f, 0.26f, z - 0.225f, z + 0.225f, 0.02f);
        }
        s.Use(Skin.Wood, DarkOak);
        for (int e = -1; e <= 1; e += 2) s.Box(bx - 2f, bx + 2f, -0.08f, 0.16f, e * 1.3f - 0.1f, e * 1.3f + 0.1f, 0.02f);
        s.Use(Skin.Metal, Iron, 0.55f);
        for (int e = -1; e <= 1; e++) s.Box(bx + e * 1.6f - 0.05f, bx + e * 1.6f + 0.05f, 0.255f, 0.272f, -1.68f, 1.68f, 0.004f);
        for (int e = -1; e <= 1; e += 2)
        {
            Vector3 low = new Vector3(k * (Edge - 3.6f), 0.27f, e * 1.62f), high = new Vector3(k * (Edge - 0.05f), 3.45f, e * 1.95f);
            Chain(s, low, high, 0.28f);
        }
    }

    /// <summary>Links between two points, hanging through by `sag` in the middle.</summary>
    static void Chain(Sculptor s, Vector3 a, Vector3 b, float sag)
    {
        s.Use(Skin.Metal, Iron, 0.55f);
        int n = Mathf.CeilToInt((b - a).magnitude / 0.13f);
        Vector3 At(int i) { float t = i / (float)n; return Vector3.Lerp(a, b, t) + Vector3.down * sag * 4f * t * (1f - t); }
        for (int i = 0; i < n; i++)
        {
            Vector3 p = At(i), q = At(i + 1), d = (q - p).normalized;
            s.Push((p + q) / 2f, Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, i % 2 * 90f), Vector3.one);
            float r = (q - p).magnitude * 0.62f;
            s.Tube(0.011f, 5, new Vector3(-0.03f, 0, -r * 0.6f), new Vector3(0, 0, -r), new Vector3(0.03f, 0, -r * 0.6f), new Vector3(0.03f, 0, r * 0.6f), new Vector3(0, 0, r), new Vector3(-0.03f, 0, r * 0.6f), new Vector3(-0.03f, 0, -r * 0.6f));
            s.Pop();
        }
    }

    /// <summary>Lances, shields and a helmet left by the last jousters. The rail stops arrows.</summary>
    static void Lances(Sculptor s, int k)
    {
        s.Push(new Vector3(k * 9f, 0, k * 13f), new Vector3(0, k > 0 ? 0 : 180f, 0));
        var c = Dye(k < 0 ? 0 : 1);
        s.Use(Skin.Wood, Oak).Box(-1.7f, 1.7f, 0.45f, 0.55f, -0.05f, 0.05f, 0.015f);
        for (int e = -1; e <= 1; e += 2)
        {
            s.Beam(new Vector3(e * 1.6f, 0, -0.4f), new Vector3(e * 1.6f, 1.9f, 0.05f), 0.08f, 0.08f, 0.012f).Beam(new Vector3(e * 1.6f, 0, 0.45f), new Vector3(e * 1.6f, 1.9f, -0.05f), 0.08f, 0.08f, 0.012f);
        }
        s.Box(-1.75f, 1.75f, 1.62f, 1.72f, -0.05f, 0.05f, 0.015f);
        for (int i = 0; i < 5; i++)
        {
            float x = -1.25f + i * 0.62f;
            s.Push(new Vector3(x, 0.02f, -0.28f), new Vector3(11f, 0, 0));
            var a = i % 2 == 0 ? Linen : c;
            s.Use(Skin.Wood, Color.Lerp(a, Oak, 0.15f)).Lathe(10, 0f, 0f, 0.022f, 0.01f, 0.03f, 0.35f, 0.026f, 0.55f, 0.04f, 0.72f, 0.03f, 2.2f, 0.016f, 3.25f, 0f, 3.27f);
            s.Use(Skin.Metal, Steel, 0.6f).Lathe(16, 0.032f, 0.8f, 0.12f, 0.66f, 0.125f, 0.665f, 0.034f, 0.83f); // hand guard
            s.Use(Skin.Canvas, i % 2 == 0 ? c : Linen, 0.45f);
            for (int t = 0; t < 7; t++) s.Tube(0.005f, 4, Coil(0, t), Coil(1, t), Coil(2, t), Coil(3, t), Coil(4, t));
            Vector3 Coil(int j, int t) { float y = 1f + t * 0.31f + j * 0.055f, g = j * 1.257f; return new Vector3(Mathf.Cos(g) * (0.036f - y * 0.0055f), y, Mathf.Sin(g) * (0.036f - y * 0.0055f)); }
            s.Use(Skin.Metal, Steel, 0.7f).Lathe(8, 0.018f, 3.2f, 0.022f, 3.28f, 0f, 3.36f);
            s.Pop();
        }
        s.Push(new Vector3(-1.05f, 0.42f, -0.62f), new Vector3(-20f, 180f, 0));
        FigureArt.Shield(s, c, 0.36f);
        s.Pop().Push(new Vector3(0.75f, 0.42f, -0.62f), new Vector3(-20f, 176f, 0));
        FigureArt.Shield(s, Linen, 0.36f);
        s.Pop().Pop();
    }

    public static void Pavilion(Sculptor s, Vector3 foot, float r, Color c)
    {
        s.Push(foot, new Vector3(0, Mathf.Atan2(-foot.x, -foot.z) * Mathf.Rad2Deg, 0));
        const int panels = 14;
        float wall = 2.1f, top = wall + r * 0.95f;
        for (int i = 0; i < panels; i++)
        {
            float from = i * Mathf.PI * 2f / panels, wide = Mathf.PI * 2f / panels;
            var paint = i % 2 == 0 ? Linen : c == Linen ? new Color(0.72f, 0.24f, 0.2f) : c;
            Vector3 mid = new Vector3(Mathf.Sin(from + wide / 2f), 0, Mathf.Cos(from + wide / 2f));
            bool door = i == panels - 1 || i == 0;
            if (!door) s.Use(Skin.Canvas, paint, 0.4f).Sheet(3, 3, (u, v) => new Vector3(Mathf.Sin(from + wide * u), 0, Mathf.Cos(from + wide * u)) * (r - 0.05f * Mathf.Sin(v * Mathf.PI)) + Vector3.up * wall * v, mid, null, (u, v) => new Vector4(0.03f * Mathf.Sin(v * Mathf.PI), from + u, 0f, 1.5f));
            s.Use(Skin.Canvas, paint, 0.4f).Sheet(3, 7, (u, v) =>
            {
                float a = from + wide * u, k = 1f - v;
                return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (r * 1.06f * (0.62f * k + 0.38f * k * k)) + Vector3.up * Mathf.Lerp(wall, top, v);
            }, mid + Vector3.up);
            // Scallops round the eaves.
            s.Use(Skin.Canvas, i % 2 == 0 ? paint : Linen, 0.4f).Sheet(6, 1, (u, v) => new Vector3(Mathf.Sin(from + wide * u), 0, Mathf.Cos(from + wide * u)) * (r * 1.065f) + Vector3.up * (wall + 0.02f - v * (0.1f + 0.2f * Mathf.Sin(u * Mathf.PI))), mid, null, (u, v) => new Vector4(0.02f * v, from * 3f, 0f, 2f));
        }
        s.Use(Skin.Dirt, new Color(0.16f, 0.13f, 0.1f)).Lathe(14, r * 0.98f, 0.02f, 0f, 0.03f);
        s.Use(Skin.Wood, Oak).Rod(new Vector3(0, 0, 0), 0.06f, top + 0.6f, 8);
        s.Use(Skin.Metal, Gold, 0.7f).Ball(new Vector3(0, top + 0.05f, 0), 0.1f, 10).Ball(new Vector3(0, top + 0.62f, 0), 0.08f, 10);
        Flag(s, new Vector3(0, top + 0.45f, 0), 1.1f, 0.4f, c == Linen ? Gold : c);
        s.Use(Skin.Cloth, Linen, 0.3f);
        for (int i = 0; i < panels; i += 2) { float a = (i + 0.5f) * Mathf.PI * 2f / panels; s.Bar(new Vector3(Mathf.Sin(a) * r * 1.05f, wall, Mathf.Cos(a) * r * 1.05f), new Vector3(Mathf.Sin(a) * r * 1.6f, 0f, Mathf.Cos(a) * r * 1.6f), 0.012f, 4, -1f, 0f); }
        s.Pop();
    }

    /// <summary>A swallow-tailed flag streaming along X from its pole.</summary>
    public static void Flag(Sculptor s, Vector3 at, float length, float tall, Color c)
    {
        float seed = Rand(0f, 6f);
        s.Use(Skin.Canvas, c, 0.45f).Sheet(16, 8, (u, v) =>
        {
            float half = tall / 2f * (1f - 0.35f * u), y = v * 2f - 1f;
            return at + new Vector3(u * length * (1f - 0.24f * (1f - Mathf.Abs(y)) * u), y * half - 0.06f * u * u * length, 0);
        }, Vector3.forward, (u, v) => { var k = Mathf.Abs(v - 0.5f) < 0.13f ? Color.Lerp(c, Color.white, 0.8f) : c; k.a = 0.45f; return k; },
           (u, v) => new Vector4(0.13f * length * Mathf.Pow(u, 0.8f), u * 4.2f + seed, 4.2f / length, 5.5f));
    }

    // ---------------------------------------------------------------- the stands

    static void Stand(Sculptor s, int k)
    {
        const float half = 16.5f, front = 17f, rise = 1.05f;
        const int tiers = 4;
        float back = front + 0.6f + tiers * 2f, roof = 1f + tiers * rise + 3.2f;
        s.Push(Vector3.zero, new Vector3(0, k > 0 ? 180f : 0f, 0)); // from here on the field is towards +Z, and z runs from -front backwards
        for (int t = 0; t < tiers; t++)
        {
            float top = 1f + t * rise, z1 = -(front + 0.6f + t * 2f), z0 = z1 - 2f;
            s.Use(Skin.Planks, Make.Shade(Oak, 0.8f)).Box(-half, half, t == 0 ? 0 : top - rise, top - 0.05f, z0, z1 - 0.03f, 0f);
            s.Use(Skin.Planks, Oak).Box(-half, half, top - 0.06f, top, z0, z1, 0.015f);
            for (int e = 0; e < 5; e++) // gaps for the steps between the benches
            {
                float x0 = -half + 0.3f + e * 6.6f, x1 = x0 + 5.7f;
                s.Use(Skin.Wood, Make.Vary(Oak, 0.08f)).Box(x0, x1, top + 0.36f, top + 0.42f, z0 + 0.35f, z0 + 0.72f, 0.015f);
                s.Use(Skin.Wood, DarkOak);
                for (int j = 0; j < 4; j++) s.Box(x0 + 0.2f + j * 1.75f, x0 + 0.28f + j * 1.75f, top, top + 0.36f, z0 + 0.42f, z0 + 0.66f, 0f);
            }
        }

        // Fence along the field, hung with cloth and the shields of both sides.
        s.Use(Skin.Planks, Make.Shade(Oak, 0.9f)).Box(-half, half, 0, 1.42f, -front - 0.08f, -front + 0.06f, 0f);
        s.Use(Skin.Wood, DarkOak).Box(-half - 0.05f, half + 0.05f, 1.4f, 1.5f, -front - 0.13f, -front + 0.13f, 0.02f);
        for (int i = 0; i <= 10; i++) s.Box(-half + i * 3.3f - 0.08f, -half + i * 3.3f + 0.08f, 0, 1.56f, -front - 0.1f, -front + 0.1f, 0.015f);
        for (int i = 0; i < 10; i++)
        {
            float x = (i - 4.5f) * 3.3f;
            int side = x * k < 0f ? 1 : 0; // this end of the stand roots for the castle on that side
            bool plain = i % 2 == 0;
            var c = Dye(side);
            s.Use(Skin.Canvas, plain ? Linen : c, 0.4f).Sheet(36, 5, (u, v) => new Vector3(x - 1.54f + u * 3.08f, Mathf.Lerp(1.39f, 0.6f + 0.36f * Mathf.Abs(u - 0.5f) * 2f - 0.05f * Mathf.Abs(Mathf.Sin(u * 18.85f)), v), -front + 0.085f + v * 0.02f * (1f + Mathf.Sin(u * 31f))), Vector3.forward,
                (u, v) => { var q = v > 0.85f ? Gold : plain ? Linen : c; q.a = 0.4f; return q; }, (u, v) => new Vector4(0.02f * v, x + u * 4f, 0f, 2f));
            s.Push(new Vector3(x, plain ? 0.95f : 1.03f, -front + 0.15f));
            if (plain) FigureArt.Shield(s, c, 0.42f);
            else { s.Push(Vector3.zero, default, 0.24f); Emblem(s, side, Gold, 0.05f); s.Pop(); }
            s.Pop();
        }

        // Posts, braces and the striped awning.
        for (int i = 0; i < 4; i++)
        {
            float x = -half + 0.2f + i * (half * 2f - 0.4f) / 3f;
            s.Use(Skin.Wood, Oak).Box(x - 0.1f, x + 0.1f, 0, roof + 0.6f, -front - 0.6f, -front - 0.4f, 0.02f).Box(x - 0.1f, x + 0.1f, 0, roof - 0.6f, -back, -back + 0.2f, 0.02f);
            s.Box(x - 0.15f, x + 0.15f, 1.5f, 1.62f, -front - 0.65f, -front - 0.35f, 0.02f);
            for (int e = -1; e <= 1; e += 2) if (x + e < half && x + e > -half) s.Beam(new Vector3(x, roof - 1.9f, -front - 0.5f), new Vector3(x + e * 1.1f, roof - 0.72f, -front - 0.5f), 0.1f, 0.12f, 0.015f);
            s.Use(Skin.Metal, Gold, 0.65f).Ball(new Vector3(x, roof + 0.72f, -front - 0.5f), 0.13f, 12);
            s.Use(Skin.Wood, Oak).Rod(new Vector3(x, roof + 0.7f, -front - 0.5f), 0.03f, 2.1f, 8);
            Flag(s, new Vector3(x, roof + 2.45f, -front - 0.5f), 1.7f, 0.62f, x * k < 0f ? Dye(1) : Dye(0));
        }
        s.Use(Skin.Wood, DarkOak).Box(-half, half, roof - 0.82f, roof - 0.68f, -front - 0.58f, -front - 0.42f, 0.02f);
        float mid = -(back - 3.9f), slope = 9f * Mathf.Deg2Rad;
        const int stripes = 22;
        for (int i = 0; i < stripes; i++)
        {
            float w = half * 2f / stripes, x = -half + i * w;
            var c = i % 2 == 0 ? Linen : new Color(0.74f, 0.2f, 0.18f);
            s.Use(Skin.Canvas, c, 0.4f).Sheet(3, 8, (u, v) =>
            {
                float d = (v - 0.5f) * 8.4f; // up towards the back, sagging between its ropes
                return new Vector3(x + u * w, roof - d * Mathf.Sin(slope) + 0.05f - 0.1f * Mathf.Sin(v * Mathf.PI) - 0.03f * Mathf.Sin(u * Mathf.PI), mid + d * Mathf.Cos(slope));
            }, Vector3.up, null, (u, v) => new Vector4(0.03f * Mathf.Sin(v * Mathf.PI), x * 0.8f + v * 3f, 0f, 1.6f));
            float eave = roof - 4.2f * Mathf.Sin(slope), ez = mid + 4.2f * Mathf.Cos(slope);
            s.Use(Skin.Canvas, i % 2 == 0 ? new Color(0.74f, 0.2f, 0.18f) : Linen, 0.4f).Sheet(8, 2, (u, v) => new Vector3(x + u * w, eave + 0.06f - v * (0.3f + 0.24f * Mathf.Sin(u * Mathf.PI)), ez + 0.01f), Vector3.forward, null, (u, v) => new Vector4(0.05f * v, x * 1.1f + u, 0f, 2.6f));
        }
        // Bunting looped between the posts.
        for (int i = 0; i < 3; i++)
            Bunting(s, new Vector3(-half + 0.2f + i * (half * 2f - 0.4f) / 3f, roof - 1f, -front - 0.36f), new Vector3(-half + 0.2f + (i + 1) * (half * 2f - 0.4f) / 3f, roof - 1f, -front - 0.36f), 0.7f, 19);
        s.Use(Skin.Planks, Make.Shade(Oak, 0.66f)).Box(-half, half, 0, roof, -back - 0.2f, -back, 0f);
        for (int i = 0; i < 6; i++) // tapestries on the back wall
        {
            float x = -13.75f + i * 5.5f;
            Banner(s, x, roof - 1f, -back + 0.02f, 1.7f, 2.4f, i % 2 == 0 ? Dye(x * k < 0f ? 1 : 0) : Gold, i % 2 == 0 ? (x * k < 0f ? 1 : 0) : -1);
        }

        // People. Those on each side wear their castle's colour more often than not.
        for (int t = 0; t < tiers; t++)
            for (int i = 0; i < 17; i++)
            {
                if (Random.value < 0.1f) continue;
                float x = -half + 1f + i * 1.93f + Rand(-0.35f, 0.35f);
                Spectator(s, new Vector3(x, 1f + t * rise, -(front + 0.6f + t * 2f + 0.9f + Rand(-0.25f, 0.25f))), x * k < 0f ? 1 : 0);
            }
        s.Pop();
    }

    static void Bunting(Sculptor s, Vector3 a, Vector3 b, float sag, int flags)
    {
        Vector3 At(float t) => Vector3.Lerp(a, b, t) + Vector3.down * sag * 4f * t * (1f - t);
        s.Use(Skin.Cloth, Linen);
        var rope = new Vector3[13];
        for (int i = 0; i < rope.Length; i++) rope[i] = At(i / 12f);
        s.Tube(0.01f, 4, rope);
        for (int i = 0; i < flags; i++)
        {
            Vector3 p = At((i + 0.2f) / flags), q = At((i + 0.8f) / flags), tip = (p + q) / 2f + Vector3.down * 0.34f, n = Vector3.Cross(q - p, Vector3.down).normalized, r = (q - p).normalized;
            if (n.z < 0f) n = -n;
            s.Use(Skin.Canvas, i % 3 == 0 ? Dye(0) : i % 3 == 1 ? Linen : Dye(1), 0.4f);
            s.Sway = Vector4.zero;
            int k0 = s.Point(p, n, r, Vector3.up, 0, 0.3f), k1 = s.Point(q, n, r, Vector3.up, 0.3f, 0.3f);
            s.Sway = new Vector4(0.09f, i * 0.8f, 0f, 3.2f);
            s.Tri(k0, k1, s.Point(tip, n, r, Vector3.up, 0.15f, 0));
            s.Sway = Vector4.zero;
        }
    }

    /// <summary>Someone watching, facing +Z. They hop when the crowd cheers.</summary>
    static void Spectator(Sculptor s, Vector3 at, int side)
    {
        float h = Rand(0.9f, 1.08f), turn = Rand(-22f, 22f);
        s.Sway = new Vector4(Rand(0.12f, 0.4f), Rand(0f, 10f), 0f, -Rand(7f, 9.5f));
        s.Push(at, Quaternion.Euler(0, turn, 0), Vector3.one * h);
        var cloth = Random.value < 0.5f ? Make.Vary(Dye(side), 0.16f) : Color.HSVToRGB(Random.value, Rand(0.25f, 0.55f), Rand(0.3f, 0.65f));
        var second = Random.value < 0.4f ? Linen : Make.Shade(cloth, 0.55f);
        bool gown = Random.value < 0.45f;
        var skin = Make.Vary(Flesh, 0.16f);
        s.Use(Skin.Cloth, cloth, 0.35f);
        if (gown)
            s.Loft(10, new Ring(0, 0.02f, 0, 0.3f, 0.27f), new Ring(0, 0.5f, 0, 0.215f, 0.18f), new Ring(0, 0.93f, 0, 0.15f, 0.115f), new Ring(0, 1.2f, 0, 0.2f, 0.13f), new Ring(0, 1.38f, 0, 0.17f, 0.1f), new Ring(0, 1.47f, 0, 0.05f, 0.05f));
        else
        {
            s.Loft(10, new Ring(0, 0.6f, 0, 0.22f, 0.17f), new Ring(0, 0.92f, 0, 0.17f, 0.125f), new Ring(0, 1.2f, 0, 0.21f, 0.135f), new Ring(0, 1.38f, 0, 0.18f, 0.105f), new Ring(0, 1.47f, 0, 0.055f, 0.055f));
            s.Use(Skin.Cloth, new Color(0.3f, 0.25f, 0.2f), 0.3f);
            for (int e = -1; e <= 1; e += 2) s.Loft(7, new Ring(e * 0.1f, 0.02f, 0.04f, 0.055f, 0.09f), new Ring(e * 0.1f, 0.12f, 0, 0.05f, 0.05f), new Ring(e * 0.09f, 0.66f, 0, 0.085f, 0.085f));
        }
        s.Use(Skin.Leather, Leather).Loft(10, new Ring(0, 0.9f, 0, 0.176f, 0.132f), new Ring(0, 0.96f, 0, 0.174f, 0.13f));

        // Arms: down, on the rail of the mind, or in the air, some waving a pennant.
        int pose = Random.Range(0, 5);
        for (int e = -1; e <= 1; e += 2)
        {
            bool up = pose == 0 || pose == 1 && e > 0;
            Vector3 shoulder = new Vector3(e * 0.21f, 1.35f, 0), elbow = up ? new Vector3(e * 0.36f, 1.5f, 0.12f) : new Vector3(e * 0.29f, 1.09f, 0.02f), hand = up ? new Vector3(e * 0.3f, 1.8f, 0.16f) : pose == 2 ? new Vector3(e * 0.06f, 1.12f, 0.24f) : new Vector3(e * 0.25f, 0.86f, 0.12f);
            s.Use(Skin.Cloth, pose == 3 ? second : cloth, 0.35f).Loft(6, new Ring(shoulder, 0.065f), new Ring(elbow, 0.052f), new Ring(Vector3.Lerp(elbow, hand, 0.85f), 0.045f));
            s.Use(Skin.Plain, skin, 0.4f).Ball(hand, 0.048f, 6);
            if (up && e > 0 && Random.value < 0.6f)
            {
                s.Use(Skin.Wood, Oak).Bar(hand + Vector3.down * 0.1f, hand + new Vector3(0.04f, 0.62f, 0.05f), 0.01f, 5);
                var c = Dye(side);
                Vector3 o = hand + new Vector3(0.04f, 0.6f, 0.05f);
                s.Use(Skin.Canvas, c, 0.4f).Tri(s.Point(o, Vector3.forward, Vector3.right, Vector3.up, 0, 0.3f), s.Point(o + Vector3.down * 0.26f, Vector3.forward, Vector3.right, Vector3.up, 0, 0), s.Point(o + new Vector3(0.44f, -0.13f, 0.03f), Vector3.forward, Vector3.right, Vector3.up, 0.4f, 0.15f));
            }
        }
        s.Use(Skin.Plain, skin, 0.4f).Loft(9, new Ring(0, 1.44f, 0, 0.05f, 0.05f), new Ring(0, 1.53f, 0.012f, 0.062f, 0.07f), new Ring(0, 1.62f, 0.01f, 0.085f, 0.096f), new Ring(0, 1.71f, 0, 0.078f, 0.09f), new Ring(0, 1.77f, 0, 0.03f, 0.036f));
        s.Ball(new Vector3(0, 1.6f, 0.105f), new Vector3(0.014f, 0.02f, 0.018f), 5);
        s.Use(Skin.Plain, Dark, 0.6f);
        for (int e = -1; e <= 1; e += 2) s.Ball(new Vector3(e * 0.034f, 1.64f, 0.094f), new Vector3(0.011f, 0.013f, 0.008f), 5);
        var hair = new[] { new Color(0.2f, 0.13f, 0.08f), new Color(0.45f, 0.28f, 0.14f), new Color(0.75f, 0.56f, 0.28f), new Color(0.12f, 0.1f, 0.1f), new Color(0.6f, 0.58f, 0.55f) }[Random.Range(0, 5)];
        s.Use(Skin.Plain, hair, 0.35f).Loft(9, new Ring(0, gown ? 1.38f : 1.52f, -0.045f, 0.06f, 0.05f), new Ring(0, 1.62f, -0.03f, 0.094f, 0.09f), new Ring(0, 1.72f, -0.012f, 0.093f, 0.1f), new Ring(0, 1.79f, -0.008f, 0.05f, 0.06f));
        switch (Random.Range(0, 5))
        {
            case 0: // straw hat
                s.Use(Skin.Straw, Straw).Lathe(12, 0.24f, 1.7f, 0.25f, 1.705f, 0.1f, 1.735f, 0.09f, 1.83f, 0f, 1.85f);
                break;
            case 1: // cap with a feather
                s.Use(Skin.Cloth, second, 0.4f).Loft(10, new Ring(0, 1.7f, 0, 0.112f, 0.12f), new Ring(0, 1.76f, 0, 0.115f, 0.125f), new Ring(0.02f, 1.82f, -0.01f, 0.07f, 0.08f));
                s.Use(Skin.Canvas, Linen, 0.4f).Sheet(1, 4, (u, v) => new Vector3(0.1f + v * 0.05f, 1.74f + v * 0.2f, (u - 0.5f) * 0.05f * Mathf.Sin(0.4f + v * 2.6f) - v * 0.12f), Vector3.right);
                break;
            case 2: // coif
                s.Use(Skin.Cloth, Linen, 0.35f).Loft(10, new Ring(0, 1.54f, -0.02f, 0.09f, 0.088f), new Ring(0, 1.66f, -0.02f, 0.1f, 0.105f), new Ring(0, 1.75f, -0.015f, 0.09f, 0.1f), new Ring(0, 1.8f, -0.01f, 0.03f, 0.03f));
                break;
            case 3: // hood, down on the shoulders
                s.Use(Skin.Cloth, second, 0.35f).Loft(10, new Ring(0, 1.34f, 0, 0.22f, 0.15f), new Ring(0, 1.42f, -0.01f, 0.16f, 0.13f), new Ring(0, 1.5f, -0.02f, 0.1f, 0.1f));
                break;
        }
        s.Pop();
        s.Sway = Vector4.zero;
    }

    // ---------------------------------------------------------------- a castle, seen from its owner: x to the right, z towards the field

    const float HalfWidth = ArcheryFort.HalfWidth, FrontZ = ArcheryFort.FrontZ, BackZ = ArcheryFort.BackZ, WallTop = ArcheryFort.WallTop, TowerTop = ArcheryFort.TowerTop;
    const float Sill = 0.75f, Merlon = 2.1f, GateHalf = 1.6f, GateTop = 3.2f, TowerX = 9f, WalkZ = 2.2f, WallZ = 4.2f, ParapetZ = 4.5f, TowerZ = 1f;

    static void Castle(Sculptor s, int player)
    {
        var c = Dye(player);
        FrontWall(s, c, player);
        for (int k = -1; k <= 1; k += 2) TowerAndStairs(s, k, c, player);
        Yard(s, c, player);
        Keep(s, c, player);
    }

    static Sculptor Ashlar(Sculptor s, float shade = 1f) => s.Use(Skin.Stone, Make.Shade(Stone, shade));
    static Sculptor Trim(Sculptor s) => s.Use(Skin.Plaster, Pale, 0.45f);

    /// <summary>A row of corbels carrying a ledge, along X on a wall facing +Z.</summary>
    static void Corbels(Sculptor s, float x0, float x1, float top, float z, float step = 0.62f, float deep = 0.16f)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / step));
        Trim(s).Box(x0, x1, top - 0.13f, top, z - 0.02f, z + deep, 0.02f);
        for (int i = 0; i < n; i++)
        {
            float x = Mathf.Lerp(x0, x1, (i + 0.5f) / n);
            s.Push(new Vector3(x + 0.1f, 0, z), new Vector3(0, -90f, 0));
            s.Cutout(0f, 0.2f, new Vector2(-0.02f, top - 0.5f), new Vector2(deep * 0.3f, top - 0.44f), new Vector2(deep * 0.36f, top - 0.32f), new Vector2(deep * 0.84f, top - 0.25f), new Vector2(deep * 0.9f, top - 0.12f), new Vector2(-0.02f, top - 0.12f));
            s.Pop();
        }
    }

    /// <summary>Longer and shorter stones up a corner. sx, sz: which way out the corner points.</summary>
    static void Quoins(Sculptor s, float x, float z, float y0, float y1, float sx, float sz)
    {
        int n = Mathf.RoundToInt((y1 - y0) / 0.45f);
        for (int i = 0; i < n; i++)
        {
            float y = Mathf.Lerp(y0, y1, i / (float)n), h = (y1 - y0) / n, a = i % 2 == 0 ? 0.62f : 0.36f, b = i % 2 == 0 ? 0.36f : 0.62f;
            s.Use(Skin.Plaster, Make.Vary(Pale, 0.06f), 0.45f).Box(x - sx * a, x + sx * 0.035f, y + 0.012f, y + h - 0.012f, z - sz * b, z + sz * 0.035f, 0.02f);
        }
    }

    /// <summary>A cross-shaped slit in a wall facing +Z.</summary>
    static void Slit(Sculptor s, float x, float y, float z, float tall = 1.1f)
    {
        Trim(s);
        Frame(s, x - 0.2f, x + 0.2f, y - tall / 2f - 0.1f, y + tall / 2f + 0.1f, z - 0.01f, z + 0.035f, 0.1f, 0.01f);
        s.Use(Skin.Plain, Dark, 0f);
        Plate(s, x - 0.1f, x + 0.1f, y - tall / 2f, y + tall / 2f, z + 0.012f);
        Ashlar(s, 0.6f);
        Frame(s, x - 0.1f, x + 0.1f, y - tall / 2f, y + tall / 2f, z - 0.01f, z + 0.022f, 0.045f, 0f);
    }

    /// <summary>Cloth with the player's sign, hanging from a pole on a wall that faces +Z. sign -1: none.</summary>
    public static void Banner(Sculptor s, float x, float top, float z, float width, float length, Color c, int sign)
    {
        float seed = Rand(0f, 6f), fold = 0.035f;
        Vector3 At(float u, float v)
        {
            float tail = 0.16f * width * (1f - Mathf.Abs(u - 0.5f) * 2f) * (sign == 0 ? 2f : -2f); // a point, or a notch
            return new Vector3(x + (u - 0.5f) * width, top - v * (length + tail * v), z + 0.05f + fold * (1f + Mathf.Sin(u * 9.42f + seed)) * (0.35f + 0.65f * v) * 0.6f);
        }
        s.Use(Skin.Canvas, c, 0.42f).Sheet(22, 14, At, Vector3.forward, (u, v) =>
        {
            var k = u < 0.07f || u > 0.93f || v > 0.95f ? Gold : c; k.a = 0.42f; return k;
        });
        s.Use(Skin.Wood, DarkOak).Bar(new Vector3(x - width / 2f - 0.14f, top + 0.01f, z + 0.06f), new Vector3(x + width / 2f + 0.14f, top + 0.01f, z + 0.06f), 0.03f, 8);
        s.Use(Skin.Metal, Gold, 0.65f);
        for (int e = -1; e <= 1; e += 2) s.Ball(new Vector3(x + e * (width / 2f + 0.16f), top + 0.01f, z + 0.06f), 0.05f, 8);
        if (sign < 0) return;
        s.Push(new Vector3(x, top - length * 0.44f, z + 0.115f), default, width * 0.3f);
        Emblem(s, sign, Gold, 0.03f);
        s.Pop();
    }

    /// <summary>A burning torch in an iron bracket on a wall facing -Z (or +Z if `out_`).</summary>
    public static void Torch(Sculptor s, float x, float y, float wall, float toward)
    {
        s.Use(Skin.Metal, Iron, 0.5f).Box(x - 0.05f, x + 0.05f, y - 0.42f, y - 0.12f, wall, wall + toward * 0.03f, 0.008f);
        s.Bar(new Vector3(x, y - 0.3f, wall), new Vector3(x, y - 0.3f, wall + toward * 0.15f), 0.014f, 6);
        s.Push(new Vector3(x, y - 0.4f, wall + toward * 0.13f), new Vector3(toward * 14f, 0, 0));
        s.Use(Skin.Wood, DarkOak).Rod(Vector3.zero, 0.02f, 0.4f, 8, 0.028f);
        s.Use(Skin.Metal, Iron, 0.5f).Lathe(10, 0.03f, 0.28f, 0.055f, 0.38f, 0.06f, 0.44f, 0.05f, 0.44f, 0.03f, 0.36f);
        s.Lamp(new Color(1f, 0.45f, 0.1f), 3f, 3, x).Ball(new Vector3(0, 0.43f, 0), new Vector3(0.042f, 0.03f, 0.042f), 8);
        s.Pop();
        s.Puff(new Vector3(x, y + 0.21f, wall + toward * 0.24f), 0.15f, 0.26f, Color.white, 3, 1f, x * 0.37f);
        s.Puff(new Vector3(x, y + 0.14f, wall + toward * 0.24f), 0.5f, 0.5f, new Color(1f, 0.5f, 0.16f), 2, 0.35f);
    }

    /// <summary>A roof corner, chamfered teeth with caps and a sill between them, on a front edge.</summary>
    static void Battlement(Sculptor s, float x0, float x1, float y, bool slits, params float[] teeth)
    {
        Ashlar(s).Box(x0, x1, y, y + Sill - 0.06f, ParapetZ, FrontZ, 0.01f);
        for (int i = 0; i + 3 < teeth.Length; i += 2) Trim(s).Box(teeth[i + 1] - 0.01f, teeth[i + 2] + 0.01f, y + Sill - 0.08f, y + Sill, ParapetZ - 0.05f, FrontZ + 0.05f, 0.02f);
        for (int i = 0; i < teeth.Length; i += 2)
        {
            float a = teeth[i], b = teeth[i + 1], m = (a + b) / 2f, top = y + Merlon;
            Ashlar(s, Rand(0.95f, 1.05f)).Box(a, b, y + Sill - 0.08f, top, ParapetZ, FrontZ, 0.02f);
            Trim(s).Box(a - 0.06f, b + 0.06f, top, top + 0.08f, ParapetZ - 0.06f, FrontZ + 0.06f, 0.015f);
            // A little pitched cap.
            float z0 = ParapetZ - 0.04f, z1 = FrontZ + 0.04f, zm = (z0 + z1) / 2f, peak = top + 0.17f;
            s.Face(new Vector3(a - 0.04f, top + 0.08f, z1), new Vector3(b + 0.04f, top + 0.08f, z1), new Vector3(b - 0.1f, peak, zm), new Vector3(a + 0.1f, peak, zm), new Vector3(0, 1, 1));
            s.Face(new Vector3(a - 0.04f, top + 0.08f, z0), new Vector3(b + 0.04f, top + 0.08f, z0), new Vector3(b - 0.1f, peak, zm), new Vector3(a + 0.1f, peak, zm), new Vector3(0, 1, -1));
            s.Face(new Vector3(a - 0.04f, top + 0.08f, z0), new Vector3(a - 0.04f, top + 0.08f, z1), new Vector3(a + 0.1f, peak, zm), new Vector3(a + 0.1f, peak, zm), new Vector3(-1, 1, 0));
            s.Face(new Vector3(b + 0.04f, top + 0.08f, z0), new Vector3(b + 0.04f, top + 0.08f, z1), new Vector3(b - 0.1f, peak, zm), new Vector3(b - 0.1f, peak, zm), new Vector3(1, 1, 0));
            if (slits && b - a > 1f && Mathf.Abs(m) > 1f) Slit(s, m, y + 1.42f, FrontZ, 0.7f);
        }
    }

    /// <summary>A flat arch: wedge-shaped stones over an opening, the middle one standing proud.</summary>
    static void Voussoirs(Sculptor s, float x, float y, float z, float half, int stones, float tall, float deep)
    {
        float spread = 1f + tall / (half * 1.9f); // joints all point to a spot below
        for (int i = 0; i < stones; i++)
        {
            float a = Mathf.Lerp(-half, half, i / (float)stones) + 0.008f, b = Mathf.Lerp(-half, half, (i + 1f) / stones) - 0.008f;
            bool key = i == stones / 2;
            float up = key ? tall * 1.2f : tall, w = 1f + (spread - 1f) * (key ? 1.2f : 1f);
            s.Use(Skin.Plaster, Make.Vary(key ? Linen : Pale, 0.07f), 0.45f).Cutout(z - 0.02f, z + deep * (key ? 1.6f : 1f), new Vector2(x + a, y - (key ? 0.05f : 0f)), new Vector2(x + b, y - (key ? 0.05f : 0f)), new Vector2(x + b * w, y + up), new Vector2(x + a * w, y + up));
        }
    }

    static void FrontWall(Sculptor s, Color c, int player)
    {
        // The walk along the top, on oak beams.
        s.Use(Skin.Stone, DarkStone).Box(-TowerX, TowerX, WallTop - 0.3f, WallTop, WalkZ, FrontZ, 0.02f);
        s.Use(Skin.Planks, Oak);
        Floor(s, -TowerX, TowerX, WalkZ + 0.02f, WallZ, WallTop - 0.31f, true);
        s.Use(Skin.Wood, DarkOak);
        for (int i = 0; i < 13; i++) { float x = -8.4f + i * 1.4f; s.Box(x - 0.08f, x + 0.08f, WallTop - 0.52f, WallTop - 0.3f, WalkZ + 0.04f, WallZ + 0.02f, 0.015f); }
        s.Box(-TowerX, TowerX, WallTop - 0.4f, WallTop - 0.02f, WalkZ, WalkZ + 0.07f, 0.015f);
        Corbels(s, -TowerX, TowerX, WallTop + 0.06f, FrontZ);

        for (int k = -1; k <= 1; k += 2)
        {
            Ashlar(s).Box(k * GateHalf, k * TowerX, 0, Sill - 0.05f, WallZ, FrontZ, 0f);
            Ashlar(s).Box(k * GateHalf, k * TowerX, 2.5f, WallTop - 0.3f, WallZ, FrontZ, 0f);
            Ashlar(s).Box(k * GateHalf, k * 3.3f, Sill - 0.05f, 2.5f, WallZ, FrontZ, 0.02f).Box(k * 4.7f, k * 6.3f, Sill - 0.05f, 2.5f, WallZ, FrontZ, 0.02f).Box(k * 7.7f, k * TowerX, Sill - 0.05f, 2.5f, WallZ, FrontZ, 0.02f);
            s.Use(Skin.Stone, DarkStone).Box(k * 1.9f, k * TowerX, 0, 0.42f, FrontZ - 0.01f, FrontZ + 0.11f, 0.05f); // footing
            foreach (float m in new[] { 4f, 7f })
            {
                float x = k * m;
                Trim(s).Box(x - 0.78f, x + 0.78f, Sill - 0.07f, Sill, WallZ - 0.06f, FrontZ + 0.09f, 0.02f); // window sill
                for (int e = -1; e <= 1; e += 2)
                    for (int i = 0; i < 4; i++)
                        s.Use(Skin.Plaster, Make.Vary(Pale, 0.06f), 0.45f).Box(x + e * 0.7f, x + e * (i % 2 == 0 ? 1.0f : 0.88f), Sill + i * 0.4375f + 0.01f, Sill + (i + 1) * 0.4375f - 0.01f, FrontZ - 0.02f, FrontZ + 0.045f, 0.012f);
                Voussoirs(s, x, 2.5f, FrontZ, 0.72f, 7, 0.36f, 0.06f);
                s.Use(Skin.Wood, DarkOak).Box(x - 0.95f, x + 0.95f, 2.5f, 2.68f, WallZ - 0.04f, WallZ + 0.02f, 0.015f); // lintel inside
            }
            Banner(s, k * 2.45f, 3.42f, FrontZ + 0.02f, 0.95f, 2.1f, c, player);
            Banner(s, k * 5.5f, 3.42f, FrontZ + 0.02f, 0.95f, 2.1f, Linen, -1);
            s.Push(new Vector3(k * 5.5f, 2.5f, FrontZ + 0.13f), default, 0.28f);
            Emblem(s, player, c, 0.05f);
            s.Pop();
            Torch(s, k * 5.5f, 1.7f, WallZ, -1f);
            // The gate's leaves, folded back inside.
            s.Use(Skin.Planks, Oak).Box(k * 1.66f, k * 3.2f, 0.04f, 3.1f, WallZ - 0.1f, WallZ - 0.02f, 0.01f);
            s.Use(Skin.Metal, Iron, 0.5f);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.5f + i * 1.05f;
                s.Box(k * 1.66f, k * 3f, y - 0.05f, y + 0.05f, WallZ - 0.125f, WallZ - 0.09f, 0.006f);
                for (int j = 0; j < 6; j++) s.Ball(new Vector3(k * (1.8f + j * 0.23f), y, WallZ - 0.127f), new Vector3(0.024f, 0.024f, 0.014f), 6);
            }
        }
        Battlement(s, -TowerX, TowerX, WallTop, true, -9f, -7.75f, -6.25f, -4.95f, -3.45f, -2.15f, -0.65f, 0.65f, 2.15f, 3.45f, 4.95f, 6.25f, 7.75f, 9f);

        // The gate: wedges over the opening, stone jambs and a shield above.
        Ashlar(s).Box(-GateHalf, GateHalf, GateTop, WallTop - 0.3f, WallZ, FrontZ, 0f);
        for (int k = -1; k <= 1; k += 2)
            for (int i = 0; i < 7; i++)
                s.Use(Skin.Plaster, Make.Vary(Pale, 0.06f), 0.45f).Box(k * GateHalf, k * (GateHalf + (i % 2 == 0 ? 0.42f : 0.28f)), i * GateTop / 7f + 0.012f, (i + 1) * GateTop / 7f - 0.012f, FrontZ - 0.02f, FrontZ + 0.13f, 0.02f);
        Voussoirs(s, 0f, GateTop, FrontZ, GateHalf + 0.1f, 11, 0.42f, 0.13f);
        s.Push(new Vector3(0, 5.42f, FrontZ + 0.04f));
        FigureArt.Shield(s, Gold, 0.56f);
        s.Pop();
        s.Use(Skin.Metal, Iron, 0.5f); // slot the grille runs in
        for (int k = -1; k <= 1; k += 2) s.Box(k * GateHalf, k * (GateHalf - 0.05f), 0, GateTop, 4.66f, 4.84f, 0.005f);
        for (int k = -1; k <= 1; k += 2) s.Bar(new Vector3(k * 1.95f, 3.45f, FrontZ - 0.02f), new Vector3(k * 1.95f, 3.45f, FrontZ + 0.12f), 0.07f, 10); // chains go in here
    }

    static void TowerAndStairs(Sculptor s, int k, Color c, int player)
    {
        const float lowX0 = 1.9f, lowX1 = 7.2f, lowZ0 = 0.9f, highX1 = 12.9f, highZ0 = -0.5f, highZ1 = 0.9f;
        float inner = k * TowerX, outer = k * HalfWidth;

        // Landings and the two flights. Both climb outwards.
        s.Use(Skin.Stone, DarkStone).Box(k * lowX1, k * TowerX, WallTop - 0.4f, WallTop, highZ0, WalkZ, 0.02f);
        s.Use(Skin.Wood, DarkOak).Box(k * (lowX1 + 0.05f), k * (lowX1 + 0.3f), 0, WallTop - 0.4f, highZ0 + 0.05f, highZ0 + 0.3f, 0.02f);
        s.Beam(new Vector3(k * (lowX1 + 0.18f), 2.7f, highZ0 + 0.18f), new Vector3(k * (lowX1 + 1.1f), 3.55f, highZ0 + 0.18f), 0.14f, 0.14f, 0.015f);
        Flight(s, k, lowX0, lowX1, 0f, WallTop, 0f, lowZ0, WalkZ, 12);
        Ashlar(s).Box(inner, outer, 0, WallTop - 0.3f, highZ0, TowerZ, 0f);
        Ashlar(s).Box(k * highX1, outer, WallTop - 0.3f, TowerTop - 0.06f, highZ0, TowerZ, 0f);
        s.Use(Skin.Stone, DarkStone).Box(k * highX1, outer, TowerTop - 0.07f, TowerTop, highZ0, TowerZ, 0.01f);
        Flight(s, k, TowerX, highX1, WallTop, TowerTop, WallTop - 0.3f, highZ0, highZ1, 9);
        // A rope along the wall for a handrail.
        s.Use(Skin.Cloth, new Color(0.72f, 0.6f, 0.4f)).Tube(0.022f, 6, new Vector3(k * 9.3f, 5.05f, 0.96f), new Vector3(k * 10.4f, 5.72f, 0.95f), new Vector3(k * 11.5f, 6.6f, 0.95f), new Vector3(k * 12.6f, 7.5f, 0.95f));

        // The tower: solid, with a room's worth of detail on the outside.
        Ashlar(s).Box(inner, outer, 0, TowerTop - 0.05f, TowerZ, FrontZ, 0f);
        s.Use(Skin.Planks, Oak).Box(k * (TowerX + 0.3f), k * (HalfWidth - 0.3f), TowerTop - 0.06f, TowerTop, TowerZ + 0.2f, ParapetZ, 0f);
        s.Use(Skin.Stone, DarkStone).Box(inner, outer, TowerTop - 0.06f, TowerTop - 0.002f, TowerZ, FrontZ, 0.01f);
        s.Use(Skin.Stone, DarkStone).Box(inner, k * (HalfWidth + 0.1f), 0, 0.5f, FrontZ - 0.01f, FrontZ + 0.14f, 0.06f);
        float a = Mathf.Min(inner, outer), b = Mathf.Max(inner, outer), m = k * 11.6f;
        Corbels(s, a - 0.02f, b + 0.02f, TowerTop, FrontZ, 0.52f, 0.2f);
        Trim(s).Box(a, b, 4.02f, 4.16f, FrontZ - 0.01f, FrontZ + 0.07f, 0.02f);
        Quoins(s, inner, FrontZ, 0.5f, TowerTop - 0.5f, -k, 1f);
        Quoins(s, outer, FrontZ, 0.5f, TowerTop - 0.5f, k, 1f);
        Slit(s, m - 1.75f, 2.4f, FrontZ);
        Slit(s, m + 1.75f, 2.4f, FrontZ);
        Slit(s, m - 1.75f, 5.3f, FrontZ, 0.8f);
        Slit(s, m + 1.75f, 5.3f, FrontZ, 0.8f);
        Banner(s, m, 6.3f, FrontZ + 0.05f, 1.6f, 3.6f, c, player);
        Battlement(s, a, b, TowerTop, false, a, a + 0.8f, m - 0.5f, m + 0.5f, b - 0.8f, b);
        Ashlar(s).Box(outer, k * (HalfWidth - 0.3f), TowerTop, TowerTop + 1.02f, highZ0, ParapetZ, 0.01f).Box(inner, k * (TowerX + 0.3f), TowerTop, TowerTop + 0.92f, TowerZ, ParapetZ, 0.01f).Box(inner, k * 12.6f, TowerTop, TowerTop + 0.92f, TowerZ, TowerZ + 0.25f, 0.01f);
        Trim(s).Box(k * (HalfWidth + 0.04f), k * (HalfWidth - 0.34f), TowerTop + 1.01f, TowerTop + 1.1f, highZ0 - 0.04f, ParapetZ, 0.02f).Box(k * (TowerX - 0.04f), k * (TowerX + 0.34f), TowerTop + 0.91f, TowerTop + 1f, TowerZ - 0.04f, ParapetZ, 0.02f).Box(inner, k * 12.64f, TowerTop + 0.91f, TowerTop + 1f, TowerZ - 0.04f, TowerZ + 0.29f, 0.02f);

        // Posts with braces, rafters and a tiled roof with its eaves turned up.
        for (int i = 0; i < 4; i++)
        {
            float x = k * (i % 2 == 0 ? TowerX + 0.2f : HalfWidth - 0.2f), z = i < 2 ? TowerZ + 0.2f : FrontZ - 0.3f, dx = i % 2 == 0 ? k : -k, dz = i < 2 ? 1f : -1f;
            s.Use(Skin.Wood, Oak).Box(x - 0.1f, x + 0.1f, TowerTop, TowerTop + 3f, z - 0.1f, z + 0.1f, 0.02f);
            s.Use(Skin.Wood, DarkOak).Beam(new Vector3(x, TowerTop + 2.25f, z), new Vector3(x + dx * 0.72f, TowerTop + 2.95f, z), 0.09f, 0.1f, 0.012f).Beam(new Vector3(x, TowerTop + 2.25f, z), new Vector3(x, TowerTop + 2.95f, z + dz * 0.72f), 0.09f, 0.1f, 0.012f);
        }
        s.Use(Skin.Wood, DarkOak).Box(k * (TowerX + 0.05f), k * (HalfWidth - 0.05f), TowerTop + 2.88f, TowerTop + 3.05f, 1.1f, 1.3f, 0.015f).Box(k * (TowerX + 0.05f), k * (HalfWidth - 0.05f), TowerTop + 2.88f, TowerTop + 3.05f, 4.6f, 4.8f, 0.015f);
        s.Box(k * (TowerX + 0.1f), k * (TowerX + 0.3f), TowerTop + 2.88f, TowerTop + 3.05f, 1f, 4.9f, 0.015f).Box(k * (HalfWidth - 0.3f), k * (HalfWidth - 0.1f), TowerTop + 2.88f, TowerTop + 3.05f, 1f, 4.9f, 0.015f);
        PyramidRoof(s, new Vector3(m, TowerTop + 3f, 3f), 3.2f, 2.75f, 3.5f, Color.Lerp(Make.Shade(c, 0.72f), new Color(0.45f, 0.33f, 0.3f), 0.25f));
        s.Push(new Vector3(m, TowerTop + 6.4f, 3f));
        s.Use(Skin.Metal, Gold, 0.65f).Lathe(12, 0.13f, 0f, 0.09f, 0.12f, 0.14f, 0.24f, 0.1f, 0.36f, 0.03f, 0.42f);
        s.Use(Skin.Wood, Oak).Rod(new Vector3(0, 0.3f, 0), 0.035f, 1.6f, 8);
        s.Use(Skin.Metal, Gold, 0.65f).Ball(new Vector3(0, 1.94f, 0), 0.07f, 10);
        s.Pop();
        Flag(s, new Vector3(m, TowerTop + 7.9f, 3f), 1.9f, 0.72f, c);
    }

    /// <summary>Steps with worn edges. The ramp people really walk on runs through the middle of them.</summary>
    static void Flight(Sculptor s, int k, float x0, float x1, float y0, float y1, float bottom, float z0, float z1, int steps)
    {
        float run = (x1 - x0) / steps, rise = (y1 - y0) / steps;
        for (int i = 0; i < steps; i++)
        {
            float x = x0 + i * run, top = y0 + (i + 0.5f) * rise;
            Ashlar(s, 0.94f).Box(k * x, k * (x + run + 0.004f), bottom, top - 0.07f, z0 + 0.02f, z1, 0f);
            s.Use(Skin.Plaster, Make.Vary(Pale, 0.05f), 0.4f).Box(k * (x - 0.035f), k * (x + run), top - 0.08f, top, z0 - 0.02f, z1, 0.022f);
        }
    }

    /// <summary>`half` and `deep`: from the middle to the eaves, across and along.</summary>
    static void PyramidRoof(Sculptor s, Vector3 at, float half, float deep, float tall, Color c)
    {
        s.Push(at);
        for (int i = 0; i < 4; i++)
        {
            var q = Quaternion.Euler(0, i * 90f, 0);
            float w = i % 2 == 0 ? half : deep, d = i % 2 == 0 ? deep : half;
            s.Use(Skin.RoofTiles, c, 0.5f).Sheet(6, 8, (u, v) =>
            {
                float t = 1f - v, flare = 0.86f * t + 0.14f * t * t * t; // sweeps out at the bottom
                return q * new Vector3((u - 0.5f) * 2f * w * flare, tall * v, d * flare);
            }, q * Vector3.forward + Vector3.up);
            s.Use(Skin.Planks, DarkOak); // underside
            s.Face(Vector3.up * 0.9f, q * new Vector3(-w, 0.02f, d), q * new Vector3(w, 0.02f, d), Vector3.up * 0.9f, Vector3.down);
            s.Use(Skin.Wood, Oak).Beam(q * new Vector3(-w, 0f, d), q * new Vector3(w, 0f, d), 0.07f, 0.13f, 0.01f);
            // Ridge tiles down the corners.
            s.Use(Skin.Plain, Make.Shade(c, 0.8f), 0.45f);
            for (int j = 0; j < 11; j++)
            {
                float T(int n) { float t = 1f - n / 11f; return 0.86f * t + 0.14f * t * t * t; }
                Vector3 p = q * new Vector3(w * T(j), 0, d * T(j)) + Vector3.up * tall * j / 11f, r = q * new Vector3(w * T(j + 1), 0, d * T(j + 1)) + Vector3.up * tall * (j + 1) / 11f;
                s.Bar(p, r + (r - p) * 0.12f, 0.085f, 7, 0.065f);
            }
        }
        s.Pop();
    }

    // ---------------------------------------------------------------- behind the wall

    static void Yard(Sculptor s, Color c, int player)
    {
        s.Use(Skin.Cobble, new Color(0.7f, 0.65f, 0.57f), 0.4f);
        Floor(s, -HalfWidth, HalfWidth, BackZ, FrontZ, 0f);
        // Straw trodden in around the wagon and the bales.
        s.Use(Skin.Straw, Straw, 0.3f);
        foreach (var p in new[] { new Vector3(0, 1.9f, -1.1f), new Vector3(-10.8f, 1.5f, -5.6f), new Vector3(10.8f, 1.5f, -5.6f), new Vector3(3.6f, 0.7f, -2.2f) })
        {
            float Reach(float a) => p.y * (1.05f + 0.22f * Mathf.Sin(a * 3f + p.x) + 0.12f * Mathf.Sin(a * 7f + p.z));
            s.FromAbove = true;
            s.Use(Skin.Straw, Make.Shade(Straw, 0.8f), 0.3f).Sheet(40, 3, (u, v) => { float a = u * Mathf.PI * 2f, r = v * Reach(a); return new Vector3(p.x + Mathf.Cos(a) * r * 1.5f, 0.004f + 0.022f * (1f - v), p.z + Mathf.Sin(a) * r); }, Vector3.up);
            s.FromAbove = false;
            for (int i = 0; i < 110 * p.y; i++) // a ragged edge of loose stalks
            {
                float a = Rand(0f, 6.283f), r = Reach(a) * Rand(0.72f, 1.16f);
                var at = new Vector3(p.x + Mathf.Cos(a) * r * 1.5f, 0.018f, p.z + Mathf.Sin(a) * r);
                var d = Quaternion.Euler(0, Rand(0f, 360f), 0) * Vector3.right * Rand(0.08f, 0.2f);
                s.Use(Skin.Straw, Make.Shade(Straw, Rand(0.75f, 1.1f)), 0.3f).Beam(at - d, at + d + Vector3.up * Rand(0f, 0.04f), 0.013f, 0.007f, 0f);
            }
        }
        for (int i = 0; i < 90; i++)
        {
            var at = new Vector3(Rand(-13f, 13f), 0.015f, Rand(-6.6f, 0.2f));
            var d = Quaternion.Euler(0, Rand(0f, 360f), 0) * Vector3.right * Rand(0.07f, 0.17f);
            s.Beam(at - d, at + d, 0.012f, 0.007f, 0f);
        }

        // Walls round the yard.
        Ashlar(s, 0.95f).Box(-HalfWidth - 0.4f, HalfWidth + 0.4f, 0, 4.88f, BackZ - 0.4f, BackZ, 0f);
        Trim(s).Box(-HalfWidth - 0.45f, HalfWidth + 0.45f, 4.87f, 5f, BackZ - 0.46f, BackZ + 0.06f, 0.02f);
        s.Use(Skin.Stone, DarkStone).Box(-HalfWidth, HalfWidth, 0, 0.35f, BackZ, BackZ + 0.08f, 0.03f);
        for (int k = -1; k <= 1; k += 2)
        {
            Ashlar(s, 0.95f).Box(k * HalfWidth, k * (HalfWidth + 0.4f), 0, 4.88f, BackZ, TowerZ, 0f);
            Trim(s).Box(k * (HalfWidth - 0.06f), k * (HalfWidth + 0.46f), 4.87f, 5f, BackZ, TowerZ - 1.5f, 0.02f);
            for (int i = 0; i < 2; i++) Ashlar(s).Box(k * (3.1f + i * 5.9f) - 0.35f, k * (3.1f + i * 5.9f) + 0.35f, 0, 4.4f, BackZ - 0.02f, BackZ + 0.16f, 0.05f); // pilasters
            Torch(s, k * 8.2f, 2.6f, BackZ, 1f);
            // Not in the player's colour: seen through the gaps in the wall, it could pass for the archer.
            Banner(s, k * 6.1f, 4.3f, BackZ + 0.02f, 1.3f, 2.4f, Linen, -1);
            s.Push(new Vector3(k * 6.1f, 3.25f, BackZ + 0.13f), default, 0.38f);
            Emblem(s, player, Gold, 0.05f);
            s.Pop();
            Trophy(s, new Vector3(k * 11.4f, 3.1f, BackZ + 0.05f), k > 0 ? c : Linen);

            Bale(s, k * 9.8f, k * 11.4f, 0, 0.9f, -6.6f, -5.7f, 1f);
            Bale(s, k * 11.5f, k * 13.1f, 0, 0.9f, -6.7f, -5.8f, 0.94f);
            Bale(s, k * 10.7f, k * 12.2f, 0.9f, 1.75f, -6.6f, -5.7f, 1.04f);
            for (int i = 0; i < 3; i++) Barrel(s, new Vector3(k * (4.6f + i * 0.85f), 0, i == 1 ? -5.9f : -6.3f), i);

            // A chest of arrows against the side wall.
            s.Push(new Vector3(k * 13.7f, 0, -2.6f), new Vector3(0, k > 0 ? -90f : 90f, 0));
            s.Use(Skin.Planks, Oak).Box(-0.98f, 0.98f, 0.04f, 0.95f, -0.28f, 0.28f, 0.01f);
            s.Use(Skin.Wood, DarkOak);
            for (int e = -1; e <= 1; e += 2) s.Box(e * 1f, e * 0.88f, 0, 1f, -0.3f, 0.3f, 0.015f).Box(-1f, 1f, e < 0 ? 0f : 0.9f, e < 0 ? 0.1f : 1f, -0.3f, 0.3f, 0.015f);
            s.Beam(new Vector3(-0.9f, 0.12f, 0.29f), new Vector3(0.9f, 0.88f, 0.29f), 0.03f, 0.1f, 0.008f);
            for (int i = 0; i < 11; i++)
            {
                s.Push(new Vector3(-0.72f + i * 0.145f, 1.1f, Rand(-0.14f, 0.12f)), new Vector3(Rand(-7f, 7f), Rand(0f, 90f), Rand(-7f, 7f)));
                s.Use(Skin.Wood, new Color(0.8f, 0.66f, 0.44f)).Rod(new Vector3(0, -0.2f, 0), 0.006f, 0.2f, 5);
                FigureArt.Feathers(s, i % 3 == 0 ? Linen : Color.Lerp(c, Color.white, 0.2f), 0.03f, 0.1f);
                s.Pop();
            }
            s.Pop();

            // Ivy that has got up the wall.
            Foliage(s, new Vector3(k * 13.1f, 2.9f, BackZ + 0.05f), new Vector3(1.5f, 2.5f, 0.22f), 130, 0.26f, new Color(0.26f, 0.42f, 0.18f), 0.012f);
            Foliage(s, new Vector3(k * 14.12f, 3.7f, -5.5f), new Vector3(0.2f, 1.6f, 1.5f), 70, 0.24f, new Color(0.28f, 0.44f, 0.18f), 0.012f);
        }

        Wagon(s);
        Butt(s, c);
        Bucket(s, new Vector3(-2.2f, 0, BackZ + 0.3f));
        Spears(s, 2.0f, c);
    }

    static void Bale(Sculptor s, float x0, float x1, float y0, float y1, float z0, float z1, float shade)
    {
        s.Use(Skin.Straw, Make.Shade(Straw, shade), 0.3f).Box(x0, x1, y0, y1, z0, z1, 0.07f);
        s.Use(Skin.Cloth, new Color(0.62f, 0.48f, 0.3f), 0.3f);
        for (int i = 1; i <= 2; i++)
        {
            float x = Mathf.Lerp(x0, x1, i / 3f);
            s.Tube(0.014f, 5, new Vector3(x, y0, z1 + 0.004f), new Vector3(x, y1 - 0.05f, z1 + 0.004f), new Vector3(x, y1 + 0.004f, z1 - 0.05f), new Vector3(x, y1 + 0.004f, z0 + 0.05f), new Vector3(x, y1 - 0.05f, z0 - 0.004f), new Vector3(x, y0, z0 - 0.004f));
        }
        s.Use(Skin.Straw, Make.Shade(Straw, shade * 1.08f), 0.3f); // loose stalks
        for (int i = 0; i < 34; i++)
        {
            Vector3 p = new Vector3(Rand(x0, x1), i % 3 == 0 ? y1 : Rand(y0, y1), i % 3 == 0 ? Rand(z0, z1) : z1), d = i % 3 == 0 ? Vector3.up : Vector3.forward;
            s.Bar(p, p + (d + Random.insideUnitSphere * 1.6f).normalized * Rand(0.05f, 0.12f), 0.005f, 3, 0.003f, 0f);
        }
    }

    public static void Barrel(Sculptor s, Vector3 foot, int kind)
    {
        s.Push(foot, new Vector3(0, kind * 70f, 0));
        s.Use(Skin.Wood, Make.Vary(new Color(0.55f, 0.38f, 0.24f), 0.08f));
        const int staves = 14;
        for (int i = 0; i < staves; i++) // staves, a hair apart
            s.Arc(2, i * 360f / staves + 0.7f, 360f / staves - 1.4f, 0.315f, 0.02f, 0.35f, 0.25f, 0.372f, 0.55f, 0.35f, 0.85f, 0.315f, 1.1f, 0.285f, 1.1f, 0.285f, 1.02f);
        s.Use(Skin.Planks, Make.Shade(Oak, 0.9f)).Lathe(14, 0.31f, 0.03f, 0.31f, 1.03f, 0f, 1.04f);
        s.Use(Skin.Metal, Iron, 0.55f);
        foreach (var h in new[] { 0.1f, 0.32f, 0.76f, 0.98f })
        {
            float R(float y) => 0.376f - 0.062f * Mathf.Pow(Mathf.Abs(y - 0.55f) / 0.55f, 1.7f);
            s.Lathe(20, R(h - 0.03f) - 0.01f, h - 0.03f, R(h - 0.03f) + 0.006f, h - 0.028f, R(h + 0.03f) + 0.006f, h + 0.028f, R(h + 0.03f) - 0.01f, h + 0.03f);
        }
        s.Pop();
    }

    static void Wagon(Sculptor s)
    {
        s.Use(Skin.Planks, Oak).Box(-2.4f, 2.4f, 0.8f, 0.95f, -1.6f, -0.5f, 0.01f);
        s.Use(Skin.Wood, DarkOak).Box(-2.45f, 2.45f, 0.74f, 0.86f, -0.62f, -0.48f, 0.015f).Box(-2.45f, 2.45f, 0.74f, 0.86f, -1.62f, -1.48f, 0.015f);
        for (int e = -1; e <= 1; e += 2)
        {
            float z = e > 0 ? -0.54f : -1.56f;
            s.Use(Skin.Planks, Make.Shade(Oak, 0.9f)).Box(-2.4f, 2.4f, 1f, 1.17f, z - 0.03f, z + 0.03f, 0.01f).Box(-2.4f, 2.4f, 1.21f, 1.4f, z - 0.03f, z + 0.03f, 0.01f);
            s.Use(Skin.Wood, DarkOak);
            for (int i = 0; i < 6; i++) s.Box(-2.35f + i * 0.92f, -2.25f + i * 0.92f, 0.86f, 1.52f, z + e * 0.03f, z + e * 0.09f, 0.01f);
            s.Bar(new Vector3(-2.4f, 0.8f, -1.05f + e * 0.42f), new Vector3(-4.1f, 0.12f, -1.05f + e * 0.42f), 0.05f, 8, 0.035f); // shafts, resting on the ground
        }
        s.Box(-2f, 2f, 0.62f, 0.76f, -1.15f, -0.95f, 0.02f).Box(-2.3f, 2.3f, 0.16f, 0.62f, -1.1f, -1f, 0.02f);
        for (int i = 0; i < 4; i++) Wheel(s, new Vector3(i % 2 == 0 ? -1.6f : 1.6f, 0.5f, i < 2 ? -0.42f : -1.68f), i < 2 ? 1f : -1f);
        for (int i = 0; i < 2; i++) s.Use(Skin.Wood, DarkOak).Bar(new Vector3(i == 0 ? -1.6f : 1.6f, 0.5f, -1.8f), new Vector3(i == 0 ? -1.6f : 1.6f, 0.5f, -0.3f), 0.055f, 10);
        // The load: a heap that fills what the two hidden boxes stop arrows with.
        float Heap(float x, float z)
        {
            float px = Mathf.Clamp01((2.3f - Mathf.Abs(x)) / 0.5f), pz = Mathf.Clamp01((0.56f - Mathf.Abs(z + 1.07f)) / 0.2f);
            float mid = Mathf.SmoothStep(0f, 1f, (1.75f - Mathf.Abs(x)) / 0.5f) * Mathf.SmoothStep(0f, 1f, (0.5f - Mathf.Abs(z + 1.07f)) / 0.3f);
            return 0.96f + 1.26f * Mathf.Pow(px, 0.35f) * Mathf.Pow(pz, 0.35f) + 0.32f * mid + (Mathf.PerlinNoise(x * 3f + 5f, z * 3f + 9f) - 0.5f) * 0.12f;
        }
        s.Use(Skin.Straw, Straw, 0.3f).Sheet(40, 16, (u, v) => { float x = Mathf.Lerp(-2.3f, 2.3f, u), z = Mathf.Lerp(-1.62f, -0.52f, v); return new Vector3(x, Heap(x, z), z); }, Vector3.up);
        for (int i = 0; i < 260; i++)
        {
            float x = Rand(-2.25f, 2.25f), z = Random.value < 0.5f ? Rand(-0.72f, -0.52f) : Rand(-1.6f, -0.55f), y = Heap(x, z) - 0.01f;
            s.Use(Skin.Straw, Make.Shade(Straw, Rand(0.85f, 1.12f)), 0.3f).Bar(new Vector3(x, y, z), new Vector3(x, y, z) + (Vector3.up + Random.insideUnitSphere * 1.8f).normalized * Rand(0.07f, 0.2f), 0.006f, 3, 0.004f, 0f);
        }
        s.Use(Skin.Wood, Oak).Bar(new Vector3(0.5f, 2.35f, -1f), new Vector3(1.35f, 3.35f, -0.92f), 0.018f, 8); // a pitchfork
    }

    public static void Wheel(Sculptor s, Vector3 at, float side)
    {
        s.Push(at, new Vector3(side * 90f, 0, 0));
        s.Use(Skin.Wood, Make.Shade(Oak, 0.8f)).Lathe(24, 0.4f, -0.035f, 0.485f, -0.035f, 0.485f, 0.035f, 0.4f, 0.035f, 0.4f, -0.035f);
        s.Use(Skin.Metal, Iron, 0.5f).Lathe(24, 0.482f, -0.04f, 0.5f, -0.04f, 0.5f, 0.04f, 0.482f, 0.04f);
        s.Use(Skin.Wood, Oak).Lathe(14, 0f, -0.08f, 0.09f, -0.08f, 0.1f, -0.03f, 0.1f, 0.05f, 0.07f, 0.12f, 0f, 0.13f);
        for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; s.Bar(new Vector3(Mathf.Cos(a) * 0.08f, 0, Mathf.Sin(a) * 0.08f), new Vector3(Mathf.Cos(a) * 0.42f, 0, Mathf.Sin(a) * 0.42f), 0.027f, 6); }
        s.Pop();
    }

    /// <summary>A straw target on the back wall, with some of yesterday's arrows still in it.</summary>
    static void Butt(Sculptor s, Color c)
    {
        s.Use(Skin.Wood, Oak);
        for (int e = -1; e <= 1; e += 2) s.Beam(new Vector3(e * 0.95f, 0, BackZ + 0.3f), new Vector3(e * 0.35f, 2.75f, BackZ + 0.06f), 0.1f, 0.07f, 0.012f);
        s.Box(-0.8f, 0.8f, 0.52f, 0.62f, BackZ + 0.08f, BackZ + 0.24f, 0.012f);
        s.Push(new Vector3(0, 1.6f, BackZ + 0.02f), new Vector3(90f, 0, 0));
        s.Use(Skin.Straw, Straw, 0.3f).Lathe(32, 1f, 0.02f, 1.04f, 0.06f, 1.02f, 0.16f, 0.95f, 0.2f);
        var paint = new[] { Linen, c, Linen, c, Gold };
        for (int i = 0; i < 5; i++) s.Use(Skin.Canvas, paint[i], 0.35f).Lathe(32, 0.96f - i * 0.19f, 0.2f + i * 0.0015f, Mathf.Max(0f, 0.76f - i * 0.19f), 0.202f + i * 0.0015f);
        s.Pop();
        foreach (var p in new[] { new Vector2(-0.18f, 1.72f), new Vector2(0.32f, 1.4f), new Vector2(0.05f, 1.98f), new Vector2(-0.5f, 1.3f) })
        {
            s.Push(new Vector3(p.x, p.y, BackZ + 0.86f), Quaternion.Euler(Rand(-5f, 9f), 180f + Rand(-9f, 9f), 0), Vector3.one);
            Arrow(s, p.x < 0f ? c : Linen);
            s.Pop();
        }
    }

    static void Bucket(Sculptor s, Vector3 foot)
    {
        s.Push(foot);
        s.Use(Skin.Wood, Oak).Lathe(16, 0f, 0.01f, 0.13f, 0.01f, 0.17f, 0.32f, 0.15f, 0.32f, 0.14f, 0.24f);
        s.Use(Skin.Water, new Color(0.14f, 0.3f, 0.32f), 0.9f).Lathe(16, 0.145f, 0.25f, 0f, 0.251f);
        s.Use(Skin.Metal, Iron, 0.5f).Lathe(16, 0.137f, 0.05f, 0.144f, 0.06f, 0.148f, 0.09f, 0.14f, 0.1f).Lathe(16, 0.158f, 0.22f, 0.165f, 0.23f, 0.169f, 0.26f, 0.16f, 0.27f);
        s.Tube(0.007f, 5, new Vector3(-0.17f, 0.3f, 0), new Vector3(-0.12f, 0.4f, 0.09f), new Vector3(0, 0.43f, 0.13f), new Vector3(0.12f, 0.4f, 0.09f), new Vector3(0.17f, 0.3f, 0));
        s.Pop();
    }

    static void Spears(Sculptor s, float x, Color c)
    {
        for (int i = 0; i < 4; i++)
        {
            Vector3 foot = new Vector3(x + i * 0.17f, 0.02f, BackZ + 0.32f), tip = new Vector3(x + 0.1f + i * 0.13f, 2.5f, BackZ + 0.05f), d = (tip - foot).normalized;
            s.Use(Skin.Wood, Oak).Bar(foot, tip, 0.018f, 8);
            s.Push(tip, Quaternion.FromToRotation(Vector3.up, d), Vector3.one);
            s.Use(Skin.Metal, Steel, 0.65f).Loft(8, new Ring(0, -0.08f, 0, 0.022f, 0.022f), new Ring(0, 0.02f, 0, 0.016f, 0.012f), new Ring(0, 0.08f, 0, 0.04f, 0.008f), new Ring(0, 0.28f, 0, 0.002f, 0.002f));
            s.Use(Skin.Cloth, c).Loft(8, new Ring(0, -0.16f, 0, 0.034f, 0.034f), new Ring(0, -0.08f, 0, 0.022f, 0.022f));
            s.Pop();
        }
    }

    /// <summary>A shield over crossed spears on a wall facing +Z.</summary>
    static void Trophy(Sculptor s, Vector3 at, Color c)
    {
        s.Push(at);
        for (int e = -1; e <= 1; e += 2)
        {
            s.Push(Vector3.zero, new Vector3(0, 0, e * 38f));
            s.Use(Skin.Wood, Oak).Bar(new Vector3(0, -0.95f, 0.02f), new Vector3(0, 0.85f, 0.02f), 0.018f, 8);
            s.Use(Skin.Metal, Steel, 0.65f).Loft(8, new Ring(0, 0.83f, 0.02f, 0.02f, 0.02f), new Ring(0, 0.92f, 0.02f, 0.042f, 0.008f), new Ring(0, 1.12f, 0.02f, 0.002f, 0.002f));
            s.Pop();
        }
        s.Push(new Vector3(0, 0, 0.07f));
        FigureArt.Shield(s, c, 0.42f);
        s.Pop().Pop();
    }

    // ---------------------------------------------------------------- the keep, a backdrop

    static void Keep(Sculptor s, Color c, int player)
    {
        const float front = BackZ - 1.4f, back = front - 8f;
        Ashlar(s, 0.97f).Box(-7f, 7f, 0, 11.94f, back, front, 0f);
        s.Use(Skin.Stone, DarkStone);
        Floor(s, -7f, 7f, back, front, 12f);
        Corbels(s, -6.5f, 6.5f, 12.02f, front, 0.7f, 0.24f);
        Trim(s).Box(-6.4f, 6.4f, 7.5f, 7.66f, front - 0.01f, front + 0.08f, 0.02f);
        for (int side = 0; side < 4; side++) // teeth on every side
        {
            float w = side % 2 == 0 ? 7f : 4f, d = side % 2 == 0 ? 4f : 7f;
            s.Push(new Vector3(0, 0, (front + back) / 2f), new Vector3(0, side * 90f, 0));
            Ashlar(s).Box(-w, w, 12f, 12.55f, d - 0.4f, d + 0.1f, 0.01f);
            int n = side % 2 == 0 ? 6 : 4;
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(-w + 0.6f, w - 0.6f, i / (n - 1f));
                Ashlar(s, Rand(0.95f, 1.05f)).Box(x - 0.6f, x + 0.6f, 12.5f, 13.4f, d - 0.4f, d + 0.1f, 0.02f);
                Trim(s).Box(x - 0.66f, x + 0.66f, 13.4f, 13.5f, d - 0.46f, d + 0.16f, 0.02f);
            }
            s.Pop();
        }
        // Arched windows with light behind them.
        for (int i = 0; i < 4; i++)
        {
            if (i == 0 || i == 3) ArchedWindow(s, -4.8f + i * 3.2f, 8.2f, front, 0.8f, 1.9f);
            ArchedWindow(s, -4.8f + i * 3.2f, 5.5f, front, 0.66f, 1.3f);
        }
        Banner(s, 0f, 11.1f, front + 0.06f, 2.4f, 4.6f, c, player);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Push(new Vector3(k * 8.2f, 0, front - 1.6f));
            Ashlar(s).Lathe(28, 2.3f, 0f, 2.1f, 1.2f, 2.1f, 15.2f);
            Trim(s).Lathe(28, 2.1f, 14.4f, 2.2f, 14.5f, 2.2f, 14.62f, 2.1f, 14.7f).Lathe(28, 2.09f, 7.5f, 2.17f, 7.52f, 2.17f, 7.64f, 2.09f, 7.66f);
            Ashlar(s, 1.02f).Lathe(28, 2.1f, 15f, 2.36f, 15.5f, 2.36f, 16.1f);
            var roof = Color.Lerp(Make.Shade(c, 0.72f), new Color(0.45f, 0.33f, 0.3f), 0.25f);
            s.Use(Skin.RoofTiles, roof, 0.5f).Lathe(28, 2.75f, 15.85f, 2.35f, 16.35f, 1.5f, 18.1f, 0.6f, 20.2f, 0.06f, 21.7f);
            s.Use(Skin.Planks, DarkOak).Lathe(28, 2.2f, 16.0f, 2.74f, 15.85f);
            s.Use(Skin.Metal, Gold, 0.65f).Lathe(10, 0.08f, 21.6f, 0.12f, 21.8f, 0.03f, 21.95f, 0.02f, 22.7f, 0f, 22.72f);
            for (int i = 0; i < 3; i++)
            {
                s.Push(Vector3.zero, new Vector3(0, (i - 1) * 55f, 0));
                Slit(s, 0f, 10f + i * 1.5f, 2.085f, 1f);
                s.Pop();
            }
            s.Pop();
            Flag(s, new Vector3(k * 8.2f, 22.35f, front - 1.6f), 1.7f, 0.6f, c);
        }
        s.Use(Skin.Wood, Oak).Rod(new Vector3(0, 12f, front - 3f), 0.07f, 6.2f, 10, 0.05f);
        s.Use(Skin.Metal, Gold, 0.65f).Ball(new Vector3(0, 18.25f, front - 3f), 0.12f, 12);
        Flag(s, new Vector3(0, 17.4f, front - 3f), 3.4f, 1.3f, c);
    }

    static void ArchedWindow(Sculptor s, float x, float y, float z, float wide, float tall)
    {
        const int n = 8;
        float r = wide / 2f, spring = y + tall - r;
        Trim(s).Box(x - r - 0.22f, x + r + 0.22f, y - 0.16f, y, z - 0.02f, z + 0.13f, 0.02f);
        for (int e = -1; e <= 1; e += 2) s.Box(x + e * r, x + e * (r + 0.16f), y, spring, z - 0.02f, z + 0.08f, 0.015f);
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.PI * i / n, b = Mathf.PI * (i + 1) / n, o = r + 0.18f;
            Vector2 P(float k, float t) => new Vector2(x + Mathf.Cos(t) * k, spring + Mathf.Sin(t) * k);
            s.Use(Skin.Plaster, Make.Vary(Pale, 0.06f), 0.45f).Cutout(z - 0.02f, z + 0.08f, P(r, a), P(o, a + 0.02f), P(o, b - 0.02f), P(r, b));
        }
        // Leaded glass, warm from inside.
        var pane = new Vector2[n + 3];
        pane[0] = new Vector2(x - r, y); pane[1] = new Vector2(x + r, y);
        for (int i = 0; i <= n; i++) { float a = Mathf.PI * i / n; pane[2 + i] = new Vector2(x + Mathf.Cos(a) * r, spring + Mathf.Sin(a) * r); }
        s.Use(Skin.Plain, new Color(0.5f, 0.42f, 0.26f), 1f).Cutout(z - 0.02f, z + 0.012f, pane);
        s.Use(Skin.Metal, Iron, 0.4f).Box(x - 0.02f, x + 0.02f, y, y + tall, z + 0.01f, z + 0.03f, 0f);
        for (int i = 1; i < 4; i++) s.Box(x - r, x + r, y + i * (tall - r) / 3f - 0.012f, y + i * (tall - r) / 3f + 0.012f, z + 0.01f, z + 0.03f, 0f);
    }

    /// <summary>The gate's iron grille, in parts. 0: a metre of upright, 1: a rung with rivets, 2: a spike.</summary>
    static void Grille(Sculptor s, int part)
    {
        s.Use(Skin.Metal, new Color(0.3f, 0.3f, 0.32f), 0.5f);
        if (part == 0) s.Box(-0.055f, 0.055f, -0.5f, 0.5f, -0.045f, 0.045f, 0.012f);
        else if (part == 1)
        {
            s.Box(-GateHalf, GateHalf, -0.05f, 0.05f, -0.035f, 0.035f, 0.01f);
            for (int i = 0; i < 6; i++)
                for (int e = -1; e <= 1; e += 2) s.Ball(new Vector3(-1.4f + i * 0.56f, 0, e * 0.05f), new Vector3(0.032f, 0.032f, 0.022f), 8);
        }
        else s.Loft(4, new Ring(0, 0.02f, 0, 0.055f, 0.045f), new Ring(0, -0.05f, 0, 0.07f, 0.06f), new Ring(0, -0.24f, 0, 0.004f, 0.004f));
    }

    // ---------------------------------------------------------------- bow and arrow

    static readonly Color Yew = new Color(0.62f, 0.36f, 0.18f), Sap = new Color(0.85f, 0.64f, 0.38f), Horn = new Color(0.16f, 0.13f, 0.11f);

    static void BowGrip(Sculptor s, Color c)
    {
        s.Use(Skin.Wood, Yew, 0.8f).Loft(14, new Ring(0, -0.11f, 0, 0.018f, 0.017f), new Ring(0, -0.075f, 0.002f, 0.021f, 0.024f), new Ring(0, 0f, 0.004f, 0.02f, 0.027f), new Ring(0, 0.075f, 0.002f, 0.021f, 0.024f), new Ring(0, 0.11f, 0, 0.018f, 0.017f));
        s.Use(Skin.Leather, Make.Shade(c, 0.6f), 0.5f); // wound with leather
        for (int i = 0; i < 9; i++)
        {
            float y = -0.062f + i * 0.0135f;
            s.Loft(14, new Ring(0, y - 0.006f, 0.004f, 0.0225f, 0.0285f), new Ring(0.001f, y, 0.004f, 0.0245f, 0.0305f), new Ring(0, y + 0.0065f, 0.004f, 0.0225f, 0.0285f));
        }
        s.Use(Skin.Cloth, Gold, 0.6f);
        foreach (float y in new[] { -0.078f, 0.066f }) s.Loft(12, new Ring(0, y - 0.006f, 0.002f, 0.0235f, 0.0265f), new Ring(0, y + 0.006f, 0.002f, 0.0235f, 0.0265f));
        s.Use(Skin.Plain, Horn, 0.8f).Box(0.012f, 0.05f, 0.02f, 0.026f, -0.012f, 0.014f, 0.003f); // where the arrow lies
    }

    /// <summary>Half of a limb, from its joint up along Y. The outer half ends in a horn nock.</summary>
    static void BowLimb(Sculptor s, bool outer, Color c)
    {
        const float n = 0.34f;
        float a = outer ? 0.0148f : 0.0182f, b = outer ? 0.0085f : 0.0148f;
        // Rounded belly towards the archer, pale sapwood along the flat back.
        Ring At(float t, float k, float z) => new Ring(0, n * t, -0.012f * t * (1f - t) + z, Mathf.Lerp(a, b, t) * k, Mathf.Lerp(a, b, t) * 0.95f * k);
        s.Use(Skin.Wood, Yew, 0.85f).Loft(12, At(-0.05f, 1f, 0), At(0.1f, 1f, 0), At(0.35f, 1f, 0), At(0.65f, 1f, 0), At(0.9f, 1f, 0), At(outer ? 1f : 1.04f, 1f, 0));
        s.Use(Skin.Wood, Sap, 0.8f).Loft(8, new Ring(0, 0f, a * 0.62f, a * 0.72f, a * 0.5f), new Ring(0, n * 0.5f, (a + b) * 0.31f - 0.003f, (a + b) * 0.36f, (a + b) * 0.25f), new Ring(0, n * 1.01f, b * 0.62f, b * 0.72f, b * 0.5f));
        if (!outer)
        {
            s.Use(Skin.Cloth, c, 0.6f).Loft(12, new Ring(0, 0.045f, -0.001f, 0.0192f, 0.0186f), new Ring(0, 0.075f, -0.001f, 0.019f, 0.0184f));
            s.Use(Skin.Cloth, Gold, 0.6f).Loft(12, new Ring(0, 0.078f, -0.001f, 0.0192f, 0.0186f), new Ring(0, 0.086f, -0.001f, 0.0192f, 0.0186f)).Loft(12, new Ring(0, 0.034f, -0.001f, 0.0194f, 0.0188f), new Ring(0, 0.042f, -0.001f, 0.0194f, 0.0188f));
            return;
        }
        s.Use(Skin.Cloth, c, 0.6f).Loft(12, new Ring(0, 0.272f, -0.002f, 0.0114f, 0.011f), new Ring(0, 0.3f, -0.001f, 0.0108f, 0.0104f));
        s.Use(Skin.Plain, Horn, 0.9f).Loft(10, new Ring(0, 0.305f, 0, 0.0095f, 0.0095f), new Ring(0, 0.33f, 0, 0.0125f, 0.012f), new Ring(0, 0.345f, 0.001f, 0.0085f, 0.0085f), new Ring(0, 0.358f, 0.004f, 0.0115f, 0.011f), new Ring(0, 0.385f, 0.016f, 0.0065f, 0.0065f), new Ring(0, 0.398f, 0.026f, 0.001f, 0.001f));
    }

    /// <summary>Origin at the nock, the point 0.78 m ahead along +Z.</summary>
    static void Arrow(Sculptor s, Color c)
    {
        const float n = ArcheryArrow.Length;
        s.Use(Skin.Wood, new Color(0.84f, 0.68f, 0.44f), 0.6f).Bar(new Vector3(0, 0, 0.006f), new Vector3(0, 0, n - 0.08f), 0.0062f, 8);
        s.Use(Skin.Plain, Horn, 0.8f).Bar(Vector3.zero, new Vector3(0, 0, 0.03f), 0.0078f, 8);
        s.Use(Skin.Cloth, Color.Lerp(c, Color.black, 0.25f), 0.5f).Bar(new Vector3(0, 0, 0.032f), new Vector3(0, 0, 0.05f), 0.0076f, 8).Bar(new Vector3(0, 0, 0.17f), new Vector3(0, 0, 0.2f), 0.0076f, 8);
        s.Push(new Vector3(0, 0, 0.135f), new Vector3(-90f, 0, 0));
        FigureArt.Feathers(s, Color.Lerp(c, Color.white, 0.22f), 0.042f, 0.115f);
        s.Pop();
        s.Push(new Vector3(0, 0, n - 0.1f), new Vector3(90f, 0, 0));
        s.Use(Skin.Metal, new Color(0.72f, 0.74f, 0.78f), 0.7f).Loft(8, new Ring(0, 0f, 0, 0.0085f, 0.0085f), new Ring(0, 0.03f, 0, 0.007f, 0.007f), new Ring(0, 0.042f, 0, 0.017f, 0.005f), new Ring(0, 0.06f, 0, 0.0145f, 0.0055f), new Ring(0, 0.1f, 0, 0.0005f, 0.0005f));
        s.Pop();
    }

    /// <summary>What the archer sees of themselves: two gloves that float, no arms. Origin: the middle of the grip, or the nock.</summary>
    static void BowHand(Sculptor s, Color c, bool pulling)
    {
        var glove = Leather;
        void Finger(float r, params Vector3[] p)
        {
            var rings = new Ring[p.Length + 1];
            for (int i = 0; i < p.Length; i++) rings[i] = new Ring(p[i], r * (1f - 0.09f * i));
            rings[p.Length] = new Ring(p[p.Length - 1] + (p[p.Length - 1] - p[p.Length - 2]).normalized * r * 0.7f, r * 0.35f);
            s.Loft(8, rings);
        }
        // The glove's cuff, from the wrist back: a strap, a hem in the player's colour and a rounded end, as no arm comes out of it.
        void Cuff(Vector3 wrist, Vector3 back)
        {
            s.Push(wrist, Quaternion.FromToRotation(Vector3.up, back), Vector3.one);
            s.Use(Skin.Leather, glove, 0.5f).Loft(20, new Ring(0, -0.01f, 0, 0.028f, 0.028f), new Ring(0, 0.02f, 0, 0.032f, 0.032f), new Ring(0, 0.044f, 0, 0.036f, 0.036f));
            s.Use(Skin.Leather, DarkLeather, 0.5f).Loft(20, new Ring(0, -0.004f, 0, 0.029f, 0.029f), new Ring(0, 0f, 0, 0.0335f, 0.0335f), new Ring(0, 0.012f, 0, 0.035f, 0.035f), new Ring(0, 0.016f, 0, 0.031f, 0.031f));
            s.Use(Skin.Cloth, Gold, 0.6f).Loft(20, new Ring(0, 0.03f, 0, 0.033f, 0.033f), new Ring(0, 0.032f, 0, 0.0375f, 0.0375f), new Ring(0, 0.037f, 0, 0.038f, 0.038f), new Ring(0, 0.039f, 0, 0.035f, 0.035f));
            s.Use(Skin.Cloth, c, 0.45f).Loft(20, new Ring(0, 0.036f, 0, 0.035f, 0.035f), new Ring(0, 0.04f, 0, 0.0395f, 0.0395f), new Ring(0, 0.054f, 0, 0.0405f, 0.0405f), new Ring(0, 0.06f, 0, 0.037f, 0.037f));
            s.Use(Skin.Leather, glove, 0.5f).Loft(20, new Ring(0, 0.054f, 0, 0.036f, 0.036f), new Ring(0, 0.062f, 0, 0.034f, 0.034f), new Ring(0, 0.07f, 0, 0.0285f, 0.0285f), new Ring(0, 0.076f, 0, 0.018f, 0.018f), new Ring(0, 0.078f, 0, 0.002f, 0.002f));
            s.Pop();
        }
        if (!pulling)
        {
            Cuff(new Vector3(-0.052f, -0.07f, -0.05f), new Vector3(-0.5f, -0.68f, -0.54f));
            s.Use(Skin.Leather, glove, 0.5f);
            s.Loft(14, new Ring(-0.052f, -0.07f, -0.05f, 0.028f, 0.03f), new Ring(-0.032f, -0.045f, -0.036f, 0.032f, 0.036f, 0.2f), new Ring(-0.012f, -0.012f, -0.028f, 0.028f, 0.034f, 0.3f), new Ring(-0.006f, 0.026f, -0.024f, 0.022f, 0.026f, 0.3f), new Ring(-0.004f, 0.042f, -0.022f, 0.01f, 0.012f));
            for (int i = 0; i < 4; i++) // round the front of the grip
            {
                float y = 0.026f - i * 0.021f;
                Finger(0.0118f - i * 0.0006f, new Vector3(-0.026f, y - 0.002f, -0.012f), new Vector3(-0.036f, y, 0.022f), new Vector3(-0.012f, y + 0.001f, 0.044f), new Vector3(0.018f, y, 0.04f), new Vector3(0.034f, y - 0.002f, 0.02f));
            }
            Finger(0.0128f, new Vector3(-0.004f, 0.018f, -0.034f), new Vector3(0.022f, 0.03f, -0.024f), new Vector3(0.036f, 0.036f, 0.002f));
        }
        else
        {
            Cuff(new Vector3(0.062f, -0.03f, -0.105f), new Vector3(0.36f, -0.4f, -0.84f));
            s.Use(Skin.Leather, glove, 0.5f);
            s.Loft(14, new Ring(0.062f, -0.03f, -0.105f, 0.028f, 0.024f), new Ring(0.05f, -0.018f, -0.075f, 0.036f, 0.026f, 0.2f), new Ring(0.036f, -0.006f, -0.045f, 0.038f, 0.022f, 0.3f), new Ring(0.026f, -0.002f, -0.022f, 0.032f, 0.016f, 0.3f));
            for (int i = 0; i < 4; i++) // hooked over the string, one above the arrow
            {
                float y = 0.02f - i * 0.02f - (i > 0 ? 0.008f : 0f);
                Finger(0.0112f - i * 0.0005f, new Vector3(0.036f, y, -0.034f), new Vector3(0.024f, y, 0.002f), new Vector3(0.002f, y, 0.013f), new Vector3(-0.013f, y, 0f), new Vector3(-0.008f, y, -0.014f));
            }
            Finger(0.0125f, new Vector3(0.05f, 0.012f, -0.075f), new Vector3(0.02f, 0.03f, -0.055f), new Vector3(-0.006f, 0.022f, -0.036f));
        }
    }
}
