using UnityEngine;
using static ArtParts;
using Land = Siege.Sim.Field;

/// <summary>
/// The four battlefields of Castle Siege: a strip of land cut open at the front, like a slice of cake, with the country
/// going on behind it all the way to the mountains.
/// </summary>
public static partial class SiegeArt
{
    /// <summary>Where the land is cut off, towards the camera.</summary>
    public const float CutZ = -4.6f;
    const int Green = 0, Ridge = 1, Gorge = 2, Winter = 3;
    /// <summary>How high the river stands.</summary>
    public const float River = -5.7f;

    static readonly Color[] turf = { new Color(0.42f, 0.57f, 0.24f), new Color(0.56f, 0.55f, 0.25f), new Color(0.44f, 0.48f, 0.23f), new Color(0.9f, 0.93f, 0.98f) };
    static readonly Color[] wood = { new Color(0.3f, 0.46f, 0.18f), new Color(0.47f, 0.42f, 0.16f), new Color(0.6f, 0.34f, 0.14f), new Color(0.5f, 0.58f, 0.62f) };
    static readonly Color path = new Color(0.55f, 0.43f, 0.29f), soil = new Color(0.31f, 0.21f, 0.14f), clay = new Color(0.5f, 0.35f, 0.22f), bedrock = new Color(0.34f, 0.3f, 0.29f);

    public static Vector3 SunAngles(int map) => map == Ridge ? new Vector3(24f, 58f, 0f) : map == Gorge ? new Vector3(20f, -52f, 0f) : map == Winter ? new Vector3(33f, 40f, 0f) : new Vector3(44f, 32f, 0f);
    /// <summary>For Make.Sun, which lights what isn't sculpted and casts the shadows.</summary>
    public static Color SunColor(int map) => map == Ridge ? new Color(1f, 0.84f, 0.6f) : map == Gorge ? new Color(1f, 0.72f, 0.52f) : map == Winter ? new Color(0.94f, 0.96f, 1f) : new Color(1f, 0.95f, 0.84f);

    public static Backdrop.Mood Mood(int map)
    {
        var m = new Backdrop.Mood
        {
            SunAngles = SunAngles(map), ShadowDistance = 190f, GlowTight = 6f, Exposure = 0.82f,
            Lamps = new Backdrop.Lamp[8],
        };
        float glow = 1f;
        switch (map)
        {
            case Ridge: // late in a golden afternoon
                m.Sun = new Vector3(2.75f, 1.75f, 0.92f); m.Zenith = new Vector3(0.13f, 0.27f, 0.58f); m.Horizon = new Vector3(0.82f, 0.68f, 0.5f); m.Ground = new Vector3(0.34f, 0.27f, 0.17f);
                m.Glow = new Vector3(1.2f, 0.7f, 0.3f); m.Fill = new Vector3(0.27f, 0.22f, 0.18f); m.Haze = 0.0013f; m.Clouds = new Vector4(0.48f, 0.7f, 0.3f, 0.005f);
                glow = 1.3f;
                break;
            case Gorge: // the sun is about to go
                m.Sun = new Vector3(2.35f, 1.12f, 0.6f); m.Zenith = new Vector3(0.1f, 0.15f, 0.38f); m.Horizon = new Vector3(0.86f, 0.48f, 0.38f); m.Ground = new Vector3(0.3f, 0.23f, 0.24f);
                m.Glow = new Vector3(1.6f, 0.6f, 0.25f); m.Fill = new Vector3(0.27f, 0.22f, 0.25f); m.Haze = 0.0014f; m.Clouds = new Vector4(0.52f, 0.62f, 0.32f, 0.005f);
                m.Mist = new Vector3(0.6f, 0.42f, 0.42f); m.MistTop = -1f; m.MistDensity = 0.004f;
                glow = 2.2f;
                break;
            case Winter:
                m.Sun = new Vector3(1.75f, 1.62f, 1.42f); m.Zenith = new Vector3(0.2f, 0.32f, 0.55f); m.Horizon = new Vector3(0.7f, 0.76f, 0.86f); m.Ground = new Vector3(0.42f, 0.45f, 0.52f);
                m.Glow = new Vector3(0.6f, 0.55f, 0.45f); m.Fill = new Vector3(0.22f, 0.22f, 0.24f); m.Haze = 0.0021f; m.Clouds = new Vector4(0.62f, 0.85f, 0.35f, 0.006f); m.Exposure = 0.76f;
                glow = 1.4f;
                break;
            default:
                m.Sun = new Vector3(2.6f, 2.2f, 1.6f); m.Zenith = new Vector3(0.1f, 0.28f, 0.7f); m.Horizon = new Vector3(0.58f, 0.73f, 0.88f); m.Ground = new Vector3(0.3f, 0.28f, 0.18f);
                m.Glow = new Vector3(0.7f, 0.5f, 0.3f); m.Fill = new Vector3(0.24f, 0.21f, 0.17f); m.Haze = 0.0011f; m.Clouds = new Vector4(0.5f, 0.75f, 0.27f, 0.006f);
                break;
        }
        for (int p = 0; p < 2; p++) // torchlight in the lower halls, and a campfire by each tent
        {
            float side = p == 0 ? -1f : 1f;
            for (int i = 0; i < 3; i++) m.Lamps[p * 4 + i] = new Backdrop.Lamp { Pos = new Vector3(side * (28.5f + i * 6f), i == 1 ? 7.5f : 1.9f, 0.1f), Light = new Vector3(2.6f, 1.25f, 0.45f) * glow, Range = 7.5f };
            m.Lamps[p * 4 + 3] = new Backdrop.Lamp { Pos = new Vector3(side * (Land.Camp + 3.1f), 1.1f, 2.4f), Light = new Vector3(3f, 1.3f, 0.4f) * glow, Range = 7f };
        }
        return m;
    }

    // ---------------------------------------------------------------- the lie of the land

    static float Rise(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

    /// <summary>The river winds on its way to the mountains.</summary>
    static float Bend(int map, float z) => map == Gorge ? Rise(4f, 40f, z) * 13f * Mathf.Sin(z * 0.031f - 0.4f) : 0f;

    static float Height(int map, float x, float z)
    {
        float back = Mathf.Max(0f, z - 4.5f), y = Land.Ground(map, (x - Bend(map, z)) / (1f + (map == Gorge ? back * 0.008f : back * 0.02f)));
        if (map != Gorge) y *= 1f - 0.75f * Rise(0f, 60f, back);
        float hills = Rise(3f, 85f, back) * (ArcheryArt.Noise(x + map * 57f, z, 58f) * 24f + ArcheryArt.Noise(x, z + map * 31f, 19f) * 4f - 6f);
        if (map == Gorge) hills *= Rise(9f, 42f + back * 0.12f, Mathf.Abs(x - Bend(map, z)));
        float peaks = Rise(170f, 380f, z);
        if (peaks > 0f) hills += peaks * Mathf.Max(0f, ArcheryArt.Peaks(x + map * 210f, z)) * (map == Green ? 0.8f : 1.15f);
        return y + hills;
    }

    static Vector3 On(int map, float x, float z) => new Vector3(x, Height(map, x, z), z);

    static void World(Sculptor s, int map)
    {
        s.Push(new Vector3(0, 0, -60f));
        Sky(s);
        s.Pop();
        Turf(s, map);
        Mountains(s, map);
        Cut(s, map);
        Fringe(s, map);
        Woods(s, map);
        for (int side = 0; side < 2; side++) // where the troops come from
        {
            float x = -Land.Way(side) * Land.Camp;
            s.Push(new Vector3(x, Land.Ground(map, x), 0f), Quaternion.Euler(0f, 0f, 0f), new Vector3(Land.Way(side), 1f, 1f));
            Tent(s, ArcheryArt.Dye(side), side);
            s.Pop();
        }
        if (map == Green) Village(s, map, 34f, 82f, 12, true);
        if (map == Winter) Village(s, map, -30f, 74f, 9, true);
        if (map == Ridge) { StoneRing(s, map); Village(s, map, 70f, 110f, 6, false); }
        if (map == Gorge) { Water(s); Bridge(s); Village(s, map, -62f, 96f, 7, true); }
    }

    static void Turf(Sculptor s, int map)
    {
        const float wide = 125f;
        const int near = 9;
        float Z(float v) { float k = v * 46f; return k < near ? Mathf.Lerp(CutZ, 5f, k / near) : 5f + 195f * Mathf.Pow((k - near) / (46f - near), 1.8f); }
        float X(float u, float z) => (u * 2f - 1f) * (wide + Mathf.Max(0f, z) * 0.95f);
        s.FromAbove = true;
        s.Use(Skin.Grass, turf[map], 0.3f).Sheet(250, 46, (u, v) => { float z = Z(v); return On(map, X(u, z), z); }, Vector3.up, (u, v) =>
        {
            float z = Z(v), x = X(u, z), n = ArcheryArt.Noise(x, z, 6f), y = Height(map, x, z);
            var c = Make.Shade(turf[map], 0.9f + 0.25f * ArcheryArt.Noise(x, z, 17f));
            // Fields in the distance, and darker ground where the woods are.
            if (map == Green && z > 40f) c = Color.Lerp(c, Mathf.Repeat(Mathf.Floor(x / 26f + 0.3f) * 3f + Mathf.Floor(z / 22f) * 5f, 7f) < 3f ? new Color(0.72f, 0.64f, 0.3f) : c, 0.8f * Rise(40f, 60f, z) * Rise(150f, 120f, z));
            c = Color.Lerp(c, Make.Shade(wood[map], 0.8f), 0.8f * Rise(0.5f, 0.62f, ArcheryArt.Noise(x, z, 40f)) * Rise(24f, 45f, z));
            // Trodden bare where the castles and the armies are.
            float a = Mathf.Abs(x), bare = Mathf.Max(Rise(Land.Front - 1.5f, Land.Front + 1f, a) * Rise(Land.Back + 2.5f, Land.Back, a) * Rise(4.6f, 2.8f, z), 0.85f * Rise(Land.Front + 2f, Land.Front, a) * Rise(2.6f, 0.6f, Mathf.Abs(z + 0.9f)));
            c = Color.Lerp(c, map == Winter ? new Color(0.62f, 0.56f, 0.52f) : Make.Shade(path, 0.9f + 0.2f * n), bare * Mathf.Clamp01(0.45f + n));
            float steep = Mathf.Abs(Height(map, x + 0.8f, z) - y) / 0.8f;
            if (map == Gorge) c = Color.Lerp(c, new Color(0.52f, 0.42f, 0.35f), Rise(0.45f, 0.95f, steep) + Rise(River + 0.8f, River, y));
            else if (map == Winter) c = Color.Lerp(c, new Color(0.6f, 0.62f, 0.68f), 0.6f * Rise(0.5f, 1.1f, steep));
            return c;
        });
        s.FromAbove = false;
    }

    static void Mountains(Sculptor s, int map)
    {
        s.FromAbove = true;
        s.Use(Skin.Rock, Color.white, 0.4f);
        Vector3 At(float u, float v) { float z = 190f + 215f * v; return On(map, (u * 2f - 1f) * (115f + z * 0.95f), z); }
        s.Sheet(230, 34, At, Vector3.up, (u, v) =>
        {
            var p = At(u, v);
            float steep = (Mathf.Abs(Height(map, p.x + 3f, p.z) - p.y) + Mathf.Abs(Height(map, p.x, p.z + 3f) - p.y)) / 3f, patch = ArcheryArt.Noise(p.x, p.z, 13f), snow = map == Winter ? 14f : map == Green ? 60f : 74f;
            var c = Color.Lerp(Make.Shade(wood[map], 0.95f), Color.Lerp(new Color(0.4f, 0.37f, 0.36f), new Color(0.56f, 0.51f, 0.47f), patch), Mathf.Clamp01((p.y - 26f) / 26f + steep * 0.35f - 0.3f + (patch - 0.5f) * 0.8f));
            return Color.Lerp(c, Color.white, Mathf.Clamp01((p.y - snow - steep * 12f + patch * 14f) / 9f));
        });
        s.FromAbove = false;
    }

    /// <summary>The slice through the ground, in layers, with what has ended up in it.</summary>
    static void Cut(Sculptor s, int map)
    {
        const float wide = 125f, deep = 36f;
        float Down(float v) => v * v * deep;
        Vector3 At(float u, float v)
        {
            float x = (u * 2f - 1f) * wide, d = Down(v);
            return new Vector3(x, Land.Ground(map, x) * Mathf.Lerp(1f, 0.6f, d / 20f) - d, CutZ - 0.02f + (v > 0f ? 0.5f * (ArcheryArt.Noise(x, d, 1.7f) - 0.5f) * Mathf.Min(1f, d) - 0.2f * Mathf.Min(1f, d) : 0f));
        }
        s.Use(Skin.Dirt, soil, 0.25f).Sheet(300, 24, At, Vector3.back, (u, v) =>
        {
            float x = (u * 2f - 1f) * wide, d = Down(v), wave = (ArcheryArt.Noise(x, 3f, 9f) - 0.5f) * 2.2f + (ArcheryArt.Noise(x, d, 1.3f) - 0.5f) * 0.9f, n = ArcheryArt.Noise(x + 40f, d * 2.5f, 2.6f);
            var c = Color.Lerp(soil, clay, Rise(1f, 1.9f, d + wave * 0.5f));
            c = Color.Lerp(c, Make.Shade(soil, 1.25f), Rise(4f, 5f, d + wave));
            c = Color.Lerp(c, bedrock, Rise(7.2f, 8.4f, d + wave * 1.4f));
            if (map == Winter) c = Color.Lerp(Color.white, c, Rise(0.25f, 0.5f, d + wave * 0.12f));
            return Make.Shade(c, 0.82f + 0.36f * n);
        });
        // Stones, thicker the deeper you go.
        for (int i = 0; i < 420; i++)
        {
            float x = Rand(-70f, 70f), d = 0.8f + 15f * Mathf.Sqrt(Random.value), r = Rand(0.1f, 0.24f) * (1f + d * 0.09f);
            s.Use(Skin.Rock, Make.Shade(Color.Lerp(DarkAshlar, bedrock, d / 14f), Rand(0.8f, 1.25f))).Push(new Vector3(x, Land.Ground(map, x) * Mathf.Lerp(1f, 0.6f, d / 20f) - d, CutZ - 0.05f), new Vector3(0, 0, Rand(-25f, 25f)));
            s.Ball(Vector3.zero, new Vector3(r * Rand(1.1f, 1.9f), r, 0.22f), 9);
            s.Pop();
        }
        // And some of the losers of earlier sieges.
        for (int i = 0; i < 9; i++)
        {
            float x = -52f + i * 13f + Rand(-3f, 3f);
            s.Push(new Vector3(x, Land.Ground(map, x) * 0.85f - Rand(2.4f, 4.4f), CutZ - 0.3f), new Vector3(0, 0, Rand(-40f, 40f)));
            if (i % 3 == 0)
            {
                s.Use(Skin.Plaster, new Color(0.86f, 0.82f, 0.7f), 0.4f).Ball(Vector3.zero, new Vector3(0.24f, 0.26f, 0.2f), 12).Box(-0.13f, 0.13f, -0.36f, -0.16f, -0.13f, 0.1f, 0.04f);
                s.Use(Skin.Plain, Hole, 0f).Ball(new Vector3(-0.09f, -0.02f, -0.17f), new Vector3(0.06f, 0.07f, 0.05f), 8).Ball(new Vector3(0.09f, -0.02f, -0.17f), new Vector3(0.06f, 0.07f, 0.05f), 8);
            }
            else if (i % 3 == 1)
            {
                s.Use(Skin.Plaster, new Color(0.86f, 0.82f, 0.7f), 0.4f).Bar(new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 0, 0), 0.05f, 7);
                for (int k = 0; k < 4; k++) s.Ball(new Vector3(k < 2 ? -0.52f : 0.52f, k % 2 == 0 ? 0.06f : -0.06f, 0), 0.085f, 7);
            }
            else s.Use(Skin.Metal, new Color(0.45f, 0.33f, 0.24f), 0.35f).Cutout(-0.03f, 0.03f, new Vector2(-0.9f, -0.05f), new Vector2(0.4f, -0.07f), new Vector2(0.4f, 0.07f), new Vector2(-0.9f, 0.05f), new Vector2(-1.1f, 0f)).Box(0.4f, 0.48f, -0.28f, 0.28f, -0.06f, 0.06f, 0.02f).Bar(new Vector3(0.45f, 0, 0), new Vector3(0.8f, 0, 0), 0.04f, 6);
            s.Pop();
        }
    }

    /// <summary>Grass hanging over the edge, tufts and flowers; in winter a lip of snow.</summary>
    static void Fringe(Sculptor s, int map)
    {
        var flowers = new[] { new Color(1f, 0.95f, 0.9f), new Color(1f, 0.82f, 0.25f), new Color(0.9f, 0.3f, 0.25f), new Color(0.6f, 0.45f, 0.9f) };
        if (map == Winter)
            s.Use(Skin.Plaster, new Color(0.93f, 0.95f, 1f), 0.5f).Sheet(300, 5, (u, v) =>
            {
                float x = (u * 2f - 1f) * 80f, a = v * 3.4f, r = 0.22f + 0.12f * ArcheryArt.Noise(x, 0f, 1.6f);
                return new Vector3(x, Land.Ground(map, x) - 0.1f + Mathf.Cos(a) * r * 0.75f, CutZ + 0.05f - Mathf.Sin(a) * r);
            }, new Vector3(0, 1f, -1f));
        for (int i = 0; i < (map == Winter ? 260 : 1500); i++)
        {
            float x = Rand(-72f, 72f), z = i % 3 != 0 ? CutZ + Rand(-0.05f, 0.35f) : Rand(CutZ, 9f);
            bool trodden = Mathf.Abs(x) < Land.Back + 1f && z > -3.4f && z < 3.2f;
            if (trodden && i % 5 != 0) continue;
            var foot = On(map, x, z);
            if (map == Gorge && foot.y < River + 0.3f) continue;
            float h = Rand(0.22f, 0.5f) * (trodden ? 0.6f : 1f), droop = z < CutZ + 0.4f ? 0.25f : 0f;
            var side = Quaternion.Euler(0, Rand(-50f, 50f), 0) * Vector3.right;
            s.Use(Skin.Canvas, map == Winter ? new Color(0.62f, 0.56f, 0.42f) : Make.Vary(Make.Shade(turf[map], 1.05f), 0.2f), 0.3f);
            s.Sway = new Vector4(0.06f, x + z, 0f, 2.2f);
            for (int b = -2; b <= 2; b++)
            {
                Vector3 p = foot + side * b * 0.055f + Vector3.down * 0.03f, tip = p + side * b * 0.09f + Vector3.up * h * (1f - Mathf.Abs(b) * 0.13f) + Vector3.back * (droop + Rand(0f, 0.1f)), n = Vector3.Cross(Vector3.up, side);
                s.Tri(s.Point(p - side * 0.03f, n, side, Vector3.up, 0, 0), s.Point(p + side * 0.03f, n, side, Vector3.up, 0.04f, 0), s.Point(tip, (n + Vector3.up).normalized, side, Vector3.up, 0.02f, h));
            }
            if (map != Winter && i % 11 == 0)
            {
                s.Use(Skin.Plain, flowers[(int)Mathf.Repeat(x / 7f, 4f)], 0.4f);
                for (int b = 0; b < 3; b++) s.Ball(foot + new Vector3(Rand(-0.16f, 0.16f), h * Rand(0.8f, 1.2f), Rand(-0.1f, 0.1f) - droop * 0.5f), new Vector3(0.05f, 0.035f, 0.05f), 6);
            }
            s.Sway = Vector4.zero;
        }
    }

    static void Woods(Sculptor s, int map)
    {
        int Kind(int i) => map == Winter || map == Ridge && i % 2 == 0 ? 1 : map == Green && i % 4 == 1 ? 1 : 0;
        for (int i = 0; i < 26; i++) // proper trees nearby, clear of the middle, where the view is
        {
            float x = Rand(-88f, 88f), z = 17f + 34f * Mathf.Sqrt((i + 0.5f) / 26f);
            if (map == Gorge && Mathf.Abs(x - Bend(map, z)) < 19f || Mathf.Abs(Mathf.Abs(x) - Land.Camp) < 6f && z < 21f) continue;
            float h = Rand(6.5f, 10.5f);
            if (Kind(i) == 1) { if (map == Winter) SnowFir(s, On(map, x, z), h * 1.2f, 46); else ArcheryArt.Fir(s, On(map, x, z), h * 1.25f, 46); }
            else Round(s, On(map, x, z), h, Make.Vary(wood[map], 0.16f));
        }
        for (int i = 0; i < 700; i++) // woods on the hills: a solid shape in a few sprays of leaves
        {
            float z = 46f + 165f * Mathf.Sqrt(Random.value), x = Rand(-1f, 1f) * (100f + z * 0.8f);
            if (ArcheryArt.Noise(x, z, 40f) < 0.52f || map == Gorge && Mathf.Abs(x - Bend(map, z)) < 24f) continue;
            float h = Rand(8f, 14f);
            var foot = On(map, x, z);
            if (Kind(i) == 1) FarFir(s, foot, h * 1.15f, map == Winter);
            else
            {
                var c = Make.Vary(wood[map], 0.2f);
                s.Use(Skin.Grass, Make.Shade(c, 0.5f), 0.1f).Ball(foot + Vector3.up * h * 0.5f, new Vector3(h * 0.25f, h * 0.33f, h * 0.25f), 8);
                Foliage(s, foot + Vector3.up * h * 0.52f, new Vector3(h * 0.31f, h * 0.38f, h * 0.31f), 44, h * 0.19f, c, 0f);
            }
        }
    }

    static void Round(Sculptor s, Vector3 foot, float h, Color c)
    {
        s.Use(Skin.Bark, new Color(0.45f, 0.37f, 0.3f), 0.3f).Loft(9, new Sculptor.Ring(foot + Vector3.down * 0.3f, h * 0.06f), new Sculptor.Ring(foot + Vector3.up * h * 0.1f, h * 0.036f), new Sculptor.Ring(foot + new Vector3(h * 0.02f, h * 0.5f, 0), h * 0.022f));
        Foliage(s, foot + Vector3.up * h * 0.64f, new Vector3(0.28f, 0.32f, 0.28f) * h, 80, h * 0.12f, c, 0.05f, -0.85f);
        for (int i = 0; i < 4; i++)
        {
            float a = i * 1.57f + Rand(-0.4f, 0.4f), k = h * Rand(0.15f, 0.2f);
            Foliage(s, foot + new Vector3(Mathf.Cos(a) * h * 0.21f, h * Rand(0.48f, 0.62f), Mathf.Sin(a) * h * 0.21f), new Vector3(k, k * 0.82f, k), 26, h * 0.1f, Make.Shade(c, Rand(0.86f, 1.12f)), 0.05f);
        }
    }

    static void SnowFir(Sculptor s, Vector3 foot, float h, int cards)
    {
        ArcheryArt.Fir(s, foot, h, cards);
        for (int i = 0; i < cards / 2; i++)
        {
            float t = (i + 0.5f) / (cards / 2), a = i * 2.399963f + 0.7f, r = h * 0.2f * (1f - t) + 0.05f, k = Mathf.Lerp(h * 0.15f, h * 0.06f, t) * (cards > 20 ? 1f : 1.4f);
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            s.Use(Skin.Leaves, new Color(0.92f, 0.95f, 1f), 0.4f);
            s.Leaf(foot + Vector3.up * h * (0.17f + 0.84f * t) + d * r * 0.62f, Vector3.Cross(Vector3.up, d) * k, (d * 0.85f + Vector3.down * 0.4f).normalized * k, (d * 0.6f + Vector3.up).normalized);
        }
    }

    /// <summary>For the hills: four skirts, one above the other.</summary>
    static void FarFir(Sculptor s, Vector3 foot, float h, bool snow)
    {
        var c = Make.Vary(new Color(0.17f, 0.31f, 0.17f), 0.15f);
        float lean = Rand(0f, 60f);
        for (int i = 0; i < 4; i++)
        {
            float y = h * (0.08f + 0.2f * i), r = h * (0.2f - 0.036f * i);
            s.Push(foot, new Vector3(0, lean + i * 25f, 0));
            s.Use(Skin.Grass, Make.Shade(c, 0.85f + 0.12f * i), 0.1f).Lathe(8, r * 0.35f, y + h * 0.05f, r, y, r * 0.5f, y + h * 0.17f, 0f, y + h * 0.36f);
            if (snow) s.Use(Skin.Plaster, new Color(0.93f, 0.96f, 1f), 0.4f).Lathe(8, r * 0.78f, y + h * 0.095f, r * 0.5f, y + h * 0.19f, 0f, y + h * 0.375f);
            s.Pop();
        }
    }

    static void Village(Sculptor s, int map, float x, float z, int houses, bool church)
    {
        for (int i = 0; i < houses; i++)
        {
            float a = i * 2.399963f, d = 5f + 6.5f * Mathf.Sqrt(i);
            float hx = x + Mathf.Cos(a) * d * 1.5f, hz = z + Mathf.Sin(a) * d;
            if (map == Gorge && Mathf.Abs(hx - Bend(map, hz)) < 20f) continue;
            ArcheryArt.House(s, On(map, hx, hz), Rand(4.5f, 7f), Rand(3.8f, 5f), Rand(-35f, 35f), church && i == 0, map == Winter ? new Color(0.92f, 0.94f, 1f) : (Color?)null);
        }
    }

    /// <summary>Older than any castle.</summary>
    static void StoneRing(Sculptor s, int map)
    {
        for (int i = 0; i < 11; i++)
        {
            float a = i * Mathf.PI * 2f / 11f, x = -4f + Mathf.Cos(a) * 11f, z = 34f + Mathf.Sin(a) * 7f;
            s.Use(Skin.Rock, Make.Shade(new Color(0.6f, 0.57f, 0.53f), Shades(0.1f))).Push(On(map, x, z), new Vector3(Rand(-5f, 5f), -a * Mathf.Rad2Deg + 90f, Rand(-7f, 7f)));
            s.Box(-0.95f, 0.95f, -1f, Rand(3.6f, 4.6f), -0.4f, 0.4f, 0.2f);
            s.Pop();
            if (i % 4 == 1) s.Push(new Vector3(-4f + Mathf.Cos(a + 0.28f) * 11f, Height(map, x, z) + 4.4f, 34f + Mathf.Sin(a + 0.28f) * 7f), new Vector3(0, -(a + 0.28f) * Mathf.Rad2Deg + 90f, 0)).Block(Vector3.zero, new Vector3(6.6f, 0.75f, 0.9f), 0.15f).Pop();
        }
    }

    static void Water(Sculptor s)
    {
        s.FromAbove = true;
        s.Use(Skin.Water, new Color(0.2f, 0.32f, 0.36f), 0.9f).Sheet(10, 60, (u, v) =>
        {
            float z = Mathf.Lerp(CutZ, 190f, v * v);
            return new Vector3(Bend(Gorge, z) + (u * 2f - 1f) * (6f + z * 0.06f), River + 0.002f * z, z);
        }, Vector3.up);
        s.FromAbove = false;
        s.Use(Skin.Water, new Color(0.24f, 0.38f, 0.42f), 0.8f).Face(new Vector3(-6f, -7f, CutZ - 0.02f), new Vector3(6f, -7f, CutZ - 0.02f), new Vector3(6f, River, CutZ - 0.02f), new Vector3(-6f, River, CutZ - 0.02f), Vector3.back);
        s.Use(Skin.Rock, new Color(0.45f, 0.42f, 0.4f));
        for (int i = 0; i < 22; i++) { float z = Rand(CutZ + 0.5f, 26f), r = Rand(0.2f, 0.6f); s.Ball(new Vector3(Bend(Gorge, z) + Rand(-5f, 5f), River - 0.1f, z), new Vector3(r * 1.4f, r * 0.8f, r), 8); }
    }

    /// <summary>The old bridge, further up the river. Nobody thought to take it.</summary>
    static void Bridge(Sculptor s)
    {
        float z = 30f, x = Bend(Gorge, z);
        s.Push(new Vector3(x, 0.5f, z), new Vector3(0, -8f, 0));
        s.Use(Skin.Stone, Make.Shade(Ashlar, 0.95f));
        const int n = 22;
        for (int i = 0; i < n; i++) // the wall above two arches
        {
            float a = Mathf.Lerp(-17f, 17f, i / (float)n), b = Mathf.Lerp(-17f, 17f, (i + 1f) / n);
            float Under(float at) { float k = (Mathf.Abs(at) - 6.6f) / 5.4f; return Mathf.Abs(k) < 1f ? -7f + 6.2f * Mathf.Sqrt(1f - k * k) : -9f; }
            s.Cutout(-1.6f, 1.6f, new Vector2(a, Under(a + 0.01f)), new Vector2(b, Under(b - 0.01f)), new Vector2(b, 0.6f - b * b * 0.002f), new Vector2(a, 0.6f - a * a * 0.002f));
        }
        for (int k = -1; k <= 1; k += 2) s.Use(Skin.Plaster, Pale, 0.45f).Beam(new Vector3(-17f, 0.9f, k * 1.55f), new Vector3(17f, 0.9f, k * 1.55f), 0.35f, 0.9f, 0.05f);
        s.Pop();
    }
}
