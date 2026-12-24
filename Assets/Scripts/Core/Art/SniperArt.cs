using System;
using UnityEngine;
using static ArtParts;
using static SniperTower;
using static Sculptor;

/// <summary>Everything to look at in Sniper Showdown. Where people can walk and what stops bullets is up to SniperTower.</summary>
public static class SniperArt
{
    public enum Theme { Lounge, Office, Servers, Showroom }

    static readonly Color Limestone = new Color(0.63f, 0.595f, 0.55f), Bronze = new Color(0.45f, 0.38f, 0.31f), Gunmetal = new Color(0.27f, 0.28f, 0.31f), Cream = new Color(0.9f, 0.87f, 0.81f);
    static readonly Color Walnut = new Color(0.48f, 0.32f, 0.21f), Oak = new Color(0.66f, 0.49f, 0.32f), DarkMarble = new Color(0.2f, 0.27f, 0.25f), Black = new Color(0.1f, 0.1f, 0.11f), White = new Color(0.92f, 0.92f, 0.9f);
    const float Storey = FloorHeight, Ceiling = Storey - 0.3f, Top = Floors * Storey, E = 0.004f;

    // ---------------------------------------------------------------- numbers that stand for a version of something

    /// <summary>The order of the floors as one number, which both the world model and its light need.</summary>
    public static int Order(int[] themes) => themes[0] | themes[1] << 2 | themes[2] << 4 | themes[3] << 6;
    public static int FloorCode(int theme, int floor, int player) => theme | floor << 2 | player << 4;

    // ---------------------------------------------------------------- light

    /// <summary>Late afternoon: the sun runs along the gap, so it blinds neither side and falls in through the side windows.</summary>
    public static readonly Vector3 SunAngles = new Vector3(15f, 9f, 0f);

    public static Color LampTint(Theme t) => t == Theme.Lounge ? new Color(1f, 0.72f, 0.42f) : t == Theme.Office ? new Color(1f, 0.93f, 0.82f) : t == Theme.Servers ? new Color(0.42f, 0.72f, 1f) : new Color(1f, 0.74f, 0.7f);

    public static Backdrop.Mood Mood(int order)
    {
        var m = new Backdrop.Mood
        {
            SunAngles = SunAngles,
            Sun = new Vector3(2.45f, 1.36f, 0.62f), Zenith = new Vector3(0.1f, 0.2f, 0.47f), Horizon = new Vector3(0.74f, 0.5f, 0.42f), Ground = new Vector3(0.36f, 0.27f, 0.29f),
            Glow = new Vector3(1.7f, 0.66f, 0.18f), GlowTight = 5f, Haze = 0.0017f, Exposure = 0.82f, WindowLight = 1.6f,
            Mist = new Vector3(0.66f, 0.47f, 0.45f), MistTop = -16f, MistDensity = 0.045f,
            Clouds = new Vector4(0.46f, 0.62f, 0.34f, 0.004f), Fill = new Vector3(0.3f, 0.26f, 0.24f), Wind = 0.6f,
            Lamps = new Backdrop.Lamp[8], Rooms = new Backdrop.Room[2],
        };
        for (int p = 0; p < 2; p++)
        {
            float side = p == 0 ? -1f : 1f, x = side * (SniperShowdown.Gap / 2f + FrontZ);
            for (int f = 0; f < Floors; f++)
            {
                var c = LampTint((Theme)(order >> f * 2 & 3));
                m.Lamps[p * 4 + f] = new Backdrop.Lamp { Pos = new Vector3(x - side * 0.5f, f * Storey + 2.9f, 0f), Light = new Vector3(c.r * c.r, c.g * c.g, c.b * c.b) * 13f, Range = 17f, Storey = 1.9f };
            }
            float back = x + side * 6.7f, front = x - side * 6.5f;
            m.Rooms[p] = new Backdrop.Room
            {
                Min = new Vector3(Mathf.Min(back, front), -0.3f, -11.2f), Max = new Vector3(Mathf.Max(back, front), Top - 0.02f, 11.2f),
                Open = new Vector3(-side, 0f, 0f), Storey = Storey, Deep = 7f,
            };
        }
        return m;
    }

    // ----------------------------------------------------------------

    public static void Sculpt(Art art, int which, Sculptor s)
    {
        switch (art)
        {
            case Art.SniperWorld: World(s); break;
            case Art.Tower: Tower(s, Make.PlayerColors[which]); break;
            case Art.TowerFloor: OneFloor(s, (Theme)(which & 3), which >> 2 & 3, which >> 4); break;
            case Art.LiftCar: LiftCar(s); break;
            case Art.LiftDoor: LiftDoor(s); break;
            case Art.LiftLamp: LiftLamp(s, which); break;
            case Art.Fan: Fan(s); break;
            case Art.Mannequin: Mannequin(s, which); break;
            case Art.Pane: Pane(s, which); break;
            case Art.Shade: Shade(s, Make.PlayerColors[which & 1], which > 1); break;
            case Art.Rifle: Rifle(s, Make.PlayerColors[which]); break;
            case Art.RifleBolt: RifleBolt(s); break;
            case Art.RifleHands: RifleHands(s, Make.PlayerColors[which]); break;
            case Art.Glint: Glint(s); break;
        }
    }

    // ---------------------------------------------------------------- outside

    static void World(Sculptor s)
    {
        Sky(s);
        // The sea of clouds: fine near the towers, coarse far away.
        s.Use(Skin.CloudSea, Color.white);
        s.Sheet(110, 74, (u, v) =>
        {
            float a = u * Mathf.PI * 2f, r = 2f + 900f * Mathf.Pow(v, 2.1f);
            return new Vector3(Mathf.Cos(a) * r, -40f, Mathf.Sin(a) * r);
        }, Vector3.up);

        // The rest of the city, rising out of it. Kept lower straight behind the towers, so windows stand out against sky.
        for (int i = 0; i < 120; i++)
        {
            float a = i * 2.399963f, d = 105f + 520f * Mathf.Sqrt((i + 0.5f) / 120f);
            float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d, behind = Mathf.Clamp01(1.6f - Mathf.Abs(z) / Mathf.Max(1f, Mathf.Abs(x)) * 2.2f);
            float top = Rand(-26f, 34f) + Rand(0f, 1f) * Rand(0f, 1f) * 90f * (1f - behind) - behind * 16f;
            Skyscraper(s, new Vector3(x, top, z), Rand(9f, 19f), Rand(9f, 17f), Rand(0f, 90f), i % 5);
        }
    }

    static void Skyscraper(Sculptor s, Vector3 top, float w, float d, float turn, int kind)
    {
        var stone = Color.Lerp(new Color(0.62f, 0.56f, 0.52f), new Color(0.42f, 0.46f, 0.55f), Rand(0f, 1f));
        s.Push(top, new Vector3(0, turn, 0));
        float bottom = -56f - top.y, y = 0f;
        int steps = kind == 0 ? 3 : kind < 3 ? 2 : 1;
        for (int i = 0; i < steps; i++)
        {
            float k = 1f - (steps - 1 - i) * 0.24f, down = i == steps - 1 ? bottom : y - Rand(9f, 17f);
            Windows(s, -w * k, w * k, down, y, -d * k, d * k, 3.4f, 3.8f, stone);
            s.Use(Skin.Concrete, stone).Box(-w * k - 0.4f, w * k + 0.4f, y, y + 1.1f, -d * k - 0.4f, d * k + 0.4f, 0f);
            for (int c = 0; c < 4 && kind != 4; c++) // buttresses on the corners
                s.Box((c & 1) * 2 * w * k - w * k - 0.7f, (c & 1) * 2 * w * k - w * k + 0.7f, down, y + 1.8f, (c >> 1) * 2 * d * k - d * k - 0.7f, (c >> 1) * 2 * d * k - d * k + 0.7f, 0f);
            y = down;
        }
        float small = 1f - (steps - 1) * 0.24f;
        s.Use(Skin.Metal, Gunmetal).Box(-w * small * 0.4f, w * small * 0.3f, 1f, 3.4f, -d * small * 0.4f, d * small * 0.4f, 0f);
        if (kind < 2)
        {
            s.Lathe(8, w * small * 0.42f, 1f, w * small * 0.3f, 4f, w * small * 0.12f, 9f, 0.35f, 14f, 0.12f, 27f, 0f, 27f);
            s.Lamp(new Color(1f, 0.25f, 0.18f), 9f).Ball(new Vector3(0, 27.3f, 0), 0.55f, 6);
        }
        s.Pop();
    }

    /// <summary>One player's tower without what stands on its floors. Same space as SniperTower.</summary>
    static void Tower(Sculptor s, Color accent)
    {
        // Closed storeys below, down into the clouds.
        Windows(s, -11.2f, 11.2f, -52.3f, -0.3f, -6.7f, 6.44f, 2.2f, 4f, new Color(0.46f, 0.42f, 0.39f));
        for (int i = 0; i < 6; i++) // fins running the whole height, with the pillars of the open floors behind them
        {
            float x = -HalfWidth + i * 4.4f;
            float x0 = i == 0 ? -11.2f : x - 0.4f, x1 = i == 5 ? 11.2f : x + 0.4f, mid = (x0 + x1) / 2f;
            s.Use(Skin.Concrete, Limestone).Box(x0, x1, -52f, Top, 5.95f, FrontZ, 0.03f);
            s.Use(Skin.Metal, Bronze, 0.62f).Box(mid - 0.11f, mid + 0.11f, -52f, Top + 1.6f, FrontZ - 0.02f, FrontZ + 0.2f, 0.03f);
        }
        s.Use(Skin.Metal, Bronze, 0.62f);
        for (int s2 = -1; s2 <= 1; s2 += 2)
            for (int i = 0; i < 3; i++) s.Box(s2 * 11.18f, s2 * 11.38f, -52f, Top + 0.4f, -6.6f + i * 2.5f, -6.3f + i * 2.5f, 0.03f);
        for (int i = 1; i <= 6; i++) s.Box(-11.3f, 11.3f, -i * 8f - 0.42f, -i * 8f - 0.18f, -6.8f, 6.6f, 0.03f);

        // Slabs, sills and window frames of the open floors.
        for (int f = 0; f <= Floors; f++)
        {
            float y = f * Storey;
            s.Use(Skin.Concrete, new Color(0.62f, 0.6f, 0.57f));
            s.Box(-HalfWidth, HalfWidth, y - 0.3f + E, y - E, HallZ, FrontZ - 0.06f, 0f);
            if (f == Floors) s.Box(-HalfWidth, HalfWidth, y - 0.3f + E, y - E, BackZ, HallZ, 0f);
            else if (f == 0) s.Box(-HalfWidth, LiftX - LiftHalf, y - 0.3f + E, y - E, BackZ, HallZ, 0f);
            else s.Box(-HalfWidth, -7.9f, y - 0.3f + E, y - E, BackZ, HallZ, 0f).Box(-3.8f, LiftX - LiftHalf, y - 0.3f + E, y - E, BackZ, HallZ, 0f);
            for (int i = 0; i < 5; i++) // the band between one row of windows and the next
            {
                float x = -8.8f + i * 4.4f, up = f == Floors ? 0f : SillHeight - 0.04f;
                s.Use(Skin.Metal, Gunmetal, 0.55f).Box(x - 1.8f, x + 1.8f, y - 0.3f, y + up, 6.44f, FrontZ - 0.02f, 0.01f);
                s.Use(Skin.Metal, Bronze, 0.62f).Box(x - 1.8f, x + 1.8f, y - 0.32f, y - 0.24f, 6.44f, FrontZ + 0.03f, 0.01f);
                for (int k = -3; k <= 3 && f < Floors; k++) s.Box(x + k * 0.5f - 0.03f, x + k * 0.5f + 0.03f, y - 0.24f, y + SillHeight - 0.1f + (3 - Mathf.Abs(k)) * 0.02f, FrontZ - 0.03f, FrontZ + 0.01f, 0.008f);
            }
            if (f == Floors) break;
            for (int i = 0; i < 5; i++)
            {
                float x = -8.8f + i * 4.4f;
                s.Use(Skin.Wood, Walnut, 0.6f).Box(x - 1.8f, x + 1.8f, y, y + SillHeight - 0.05f, 6.25f, 6.44f, 0.01f);
                s.Use(Skin.Marble, Cream, 0.6f).Box(x - 1.8f, x + 1.8f, y + SillHeight - 0.05f, y + SillHeight, 6.2f, FrontZ - 0.01f, 0.015f);
                s.Use(Skin.Metal, Bronze, 0.6f);
                Frame(s, x - 1.8f, x + 1.8f, y + SillHeight, y + Ceiling, 6.36f, 6.45f, 0.045f);
                ShadeBox(s, x, y + Ceiling, accent);
            }
            for (int k = -1; k <= 1; k += 2)
            {
                s.Use(Skin.Concrete, Limestone).Box(k * 11f, k * 11.2f, y - 0.3f, y + SillHeight - 0.05f, -1.5f, 5.95f, 0.01f);
                s.Use(Skin.Marble, Cream, 0.6f).Box(k * 10.95f, k * 11.22f, y + SillHeight - 0.05f, y + SillHeight, -1.5f, 5.95f, 0.015f);
                s.Push(new Vector3(k * 11.1f, 0, 0), new Vector3(0, 90, 0));
                s.Use(Skin.Metal, Bronze, 0.6f);
                Frame(s, -5.95f, 1.5f, y + SillHeight, y + Ceiling, -0.05f, 0.05f, 0.045f);
                s.Pop();
                s.Use(Skin.Metal, Gunmetal, 0.55f).Box(k * 11f, k * 11.2f, y + Ceiling, y + Storey - 0.3f + 0.01f, -1.5f, 5.95f, 0f);
            }
        }

        // Solid walls: back, sides, and the one that hides the hallway.
        s.Use(Skin.Concrete, Limestone);
        for (int k = -1; k <= 1; k += 2) s.Box(k * 11f, k * 11.2f, -0.3f, Top, -6.7f, -1.5f, 0.02f);
        s.Use(Skin.Plaster, Cream).Box(-11f, 11f, 0f, Top, -6.7f, BackZ, 0f).Box(0.9f, 5.6f, 0f, Top, HallZ - 0.1f, HallZ + 0.1f, 0f);
        Stairs(s);
        Shaft(s);
        Crown(s, accent);
    }

    static void Stairs(Sculptor s)
    {
        const float x0 = -9.4f, x1 = -3.8f, hole = -7.9f, z1 = -4.4f, run = (x1 - x0) / 12f;
        for (int f = 0; f < Floors; f++)
        {
            float y = f * Storey, from = f == Floors - 1 ? hole : x0 + 0.2f;
            // A solid balustrade: it stops bullets, so it has to look it.
            s.Use(Skin.Wood, Walnut, 0.62f).Box(from, x1, y, y + 0.95f, z1, z1 + 0.1f, 0.01f);
            s.Use(Skin.Metal, Brass, 0.62f).Bar(new Vector3(from, y + 1f, z1 + 0.05f), new Vector3(x1, y + 1f, z1 + 0.05f), 0.035f, 12).Box(from, x1, y + 0.02f, y + 0.12f, z1 - 0.008f, z1 + 0.108f, 0.005f);
            for (float x = from + 0.05f; x < x1; x += 0.55f) s.Box(x - 0.012f, x + 0.012f, y + 0.1f, y + 0.95f, z1 - 0.008f, z1 + 0.108f, 0.004f);
            s.Rod(new Vector3(x1, y, z1 + 0.05f), 0.06f, 1.06f, 14).Ball(new Vector3(x1, y + 1.11f, z1 + 0.05f), 0.075f, 14);
            if (f == Floors - 1)
            {
                s.Use(Skin.Wood, Walnut, 0.62f).Box(hole - 0.1f, hole, y, y + 0.95f, BackZ, z1 + 0.1f, 0.01f);
                s.Use(Skin.Metal, Brass, 0.62f).Bar(new Vector3(hole - 0.05f, y + 1f, BackZ), new Vector3(hole - 0.05f, y + 1f, z1 + 0.05f), 0.035f, 12);
                break;
            }
            for (int i = 0; i < 12; i++)
            {
                float x = x0 + i * run, top = y + (i + 0.5f) * Storey / 12f;
                s.Use(Skin.Marble, Cream, 0.6f).Box(x - 0.03f, x + run, top - 0.05f, top, BackZ, z1, 0.01f);
                s.Use(Skin.Marble, DarkMarble, 0.55f).Box(x, x + run, top - 0.42f, top - 0.05f, BackZ, z1 - 0.01f, 0f);
                s.Use(Skin.Metal, Brass, 0.6f).Box(x - 0.034f, x + 0.02f, top - 0.012f, top + 0.003f, BackZ + 0.1f, z1 - 0.1f, 0.002f);
            }
            s.Use(Skin.Plaster, Cream).Beam(new Vector3(x0 + 0.2f, y - 0.12f, (BackZ + z1) / 2f), new Vector3(x1, y + Storey - 0.36f, (BackZ + z1) / 2f), 2.06f, 0.12f, 0.01f);
            s.Use(Skin.Metal, Brass, 0.62f).Bar(new Vector3(x0 + 0.1f, y + 0.98f, BackZ + 0.08f), new Vector3(x1, y + Storey + 0.98f, BackZ + 0.08f), 0.028f, 12); // handrail on the wall
            for (int i = 1; i < 6; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / 6f), h = y + 0.92f + Storey * i / 6f;
                s.Tube(0.012f, 8, new Vector3(x, h - 0.05f, BackZ), new Vector3(x, h - 0.05f, BackZ + 0.07f), new Vector3(x, h + 0.02f, BackZ + 0.08f));
            }
        }
    }

    static void Shaft(Sculptor s)
    {
        const float l = LiftX - LiftHalf, r = LiftX + LiftHalf;
        s.Use(Skin.Concrete, new Color(0.45f, 0.45f, 0.46f)).Box(l - 0.28f, l, 0f, Top, BackZ, HallZ - 0.02f, 0f).Box(r, 11f, -0.3f, Top, BackZ, HallZ - 0.02f, 0f);
        for (int f = 0; f < Floors; f++)
        {
            float y = f * Storey;
            s.Use(Skin.Marble, DarkMarble, 0.62f);
            s.Box(l - 0.3f, l - 0.08f, y, y + Ceiling, HallZ - 0.05f, HallZ, 0.006f).Box(r + 0.08f, 11f, y, y + Ceiling, HallZ - 0.05f, HallZ, 0.006f).Box(l - 0.3f, l - 0.28f, y, y + Ceiling, BackZ, HallZ, 0.004f);
            s.Box(l - 0.08f, r + 0.08f, y + DoorHeight + 0.08f, y + Ceiling, HallZ - 0.1f, HallZ + 0.1f, 0.006f);
            s.Use(Skin.Metal, Brass, 0.62f); // round the doors
            s.Box(l - 0.09f, l, y, y + DoorHeight + 0.09f, HallZ - 0.1f, HallZ + 0.12f, 0.012f).Box(r, r + 0.09f, y, y + DoorHeight + 0.09f, HallZ - 0.1f, HallZ + 0.12f, 0.012f).Box(l, r, y + DoorHeight, y + DoorHeight + 0.09f, HallZ - 0.1f, HallZ + 0.12f, 0.012f);
            s.Box(l, r, y - 0.02f, y + 0.006f, HallZ - 0.1f, HallZ + 0.12f, 0.002f);
            for (int k = 0; k < 3; k++) s.Box(LiftX - 0.75f + k * 0.12f, LiftX + 0.75f - k * 0.12f, y + 3.42f + k * 0.07f, y + 3.45f + k * 0.07f, HallZ + 0.095f, HallZ + 0.112f, 0.004f);
            // Call button, and which floor this is.
            s.Box(r + 0.25f, r + 0.39f, y + 1.05f, y + 1.3f, HallZ, HallZ + 0.015f, 0.006f);
            s.Lamp(new Color(1f, 0.75f, 0.4f), 2.2f).Bar(new Vector3(r + 0.32f, y + 1.21f, HallZ + 0.012f), new Vector3(r + 0.32f, y + 1.21f, HallZ + 0.024f), 0.022f, 12).Bar(new Vector3(r + 0.32f, y + 1.13f, HallZ + 0.012f), new Vector3(r + 0.32f, y + 1.13f, HallZ + 0.024f), 0.022f, 12);
            s.Use(Skin.Metal, Brass, 0.65f).Push(new Vector3(r + 0.62f, y + 2.05f, HallZ));
            Digit(s, f + 1, 0.62f, 0f, 0.025f);
            s.Pop();
        }
    }

    /// <summary>The storeys above: stepped, finned and lit in the player's colour, with a spire.</summary>
    static void Crown(Sculptor s, Color accent)
    {
        s.Use(Skin.Concrete, Limestone).Box(-11.4f, 11.4f, Top, Top + 0.6f, -6.9f, 6.7f, 0.05f);
        s.Use(Skin.Metal, Bronze, 0.62f).Box(-11.46f, 11.46f, Top + 0.6f, Top + 0.72f, -6.96f, 6.76f, 0.03f);
        for (int i = 0; i < 38; i++) s.Box(-11.1f + i * 0.6f, -10.85f + i * 0.6f, Top + 0.1f, Top + 0.48f, 6.68f, 6.76f, 0.02f);
        var dark = new Color(0.46f, 0.42f, 0.39f);
        Windows(s, -9f, 9f, Top + 0.6f, Top + 8.6f, -5.5f, 5f, 1.8f, 4f, dark);
        Windows(s, -5f, 5f, Top + 9f, Top + 13f, -3.5f, 3f, 1.67f, 4f, dark);
        s.Use(Skin.Concrete, Limestone).Box(-9.2f, 9.2f, Top + 8.6f, Top + 9.3f, -5.7f, 5.2f, 0.05f).Box(-5.2f, 5.2f, Top + 13f, Top + 13.6f, -3.7f, 3.2f, 0.05f);
        for (int i = 0; i < 6; i++)
        {
            float x = -9f + i * 3.6f, up = 2.6f - Mathf.Abs(i - 2.5f) * 0.6f;
            s.Use(Skin.Concrete, Limestone).Box(x - 0.3f, x + 0.3f, Top + 0.6f, Top + 9.2f + up, 4.8f, 5.35f, 0.04f);
            s.Use(Skin.Metal, Bronze, 0.62f).Box(x - 0.1f, x + 0.1f, Top + 0.6f, Top + 9.7f + up, 5.3f, 5.55f, 0.03f);
            if (i % 5 != 0) continue;
            s.Use(Skin.Concrete, Limestone).Box(x - 0.3f, x + 0.3f, Top + 0.6f, Top + 9.2f + up, -5.85f, -5.3f, 0.04f);
        }
        for (int i = 0; i < 4; i++) s.Use(Skin.Concrete, Limestone).Box(-5f + i * 3.33f - 0.25f, -5f + i * 3.33f + 0.25f, Top + 9f, Top + 14.4f - Mathf.Abs(i - 1.5f) * 0.6f, 2.8f, 3.3f, 0.04f);
        s.Use(Skin.Metal, Bronze, 0.62f).Push(new Vector3(0, Top + 13.6f, -0.2f));
        s.Lathe(8, 2.6f, 0f, 2.6f, 0.5f, 2.1f, 0.6f, 1.5f, 3.2f, 1.7f, 3.3f, 1.6f, 3.7f, 1.0f, 3.8f, 0.55f, 7.2f, 0.7f, 7.3f, 0.6f, 7.7f, 0.28f, 7.8f, 0.1f, 15f, 0f, 15f);
        s.Lamp(Color.Lerp(accent, Color.white, 0.15f), 14f).Ball(new Vector3(0, 15.2f, 0), 0.3f, 10);
        s.Pop();

        // Neon in the player's colour: up the corners, round the crown.
        s.Lamp(accent, 3.4f);
        for (int k = -1; k <= 1; k += 2) s.Box(k * 11.2f - 0.05f, k * 11.2f + 0.05f, -46f, Top + 0.55f, FrontZ - 0.02f, FrontZ + 0.08f, 0.01f);
        s.Box(-9.28f, 9.28f, Top + 8.85f, Top + 9.05f, -5.78f, 5.28f, 0.01f).Box(-5.28f, 5.28f, Top + 13.2f, Top + 13.36f, -3.78f, 3.28f, 0.01f);
    }

    static void Pane(Sculptor s, int which)
    {
        // 0: front, 1 and 2: left and right side. The face that points out of the building counts as the front.
        float half = which == 0 ? 1.8f : 3.725f;
        s.Push(Vector3.zero, new Vector3(0, which == 0 ? 0 : which == 1 ? -90 : 90, 0));
        s.Use(Skin.Glass, White);
        Plate(s, -half, half, -1.5f, 1.5f, 0f);
        s.Pop();
    }

    /// <summary>What a window shade is wound up in, above the window, with its pull cord.</summary>
    static void ShadeBox(Sculptor s, float x, float top, Color c)
    {
        s.Use(Skin.Metal, Bronze, 0.62f).Box(x - 1.79f, x + 1.79f, top - 0.105f, top - 0.004f, 6.262f, 6.362f, 0.018f);
        s.Use(Skin.Canvas, Cream, 0.4f).Box(x - 1.74f, x + 1.74f, top - 0.118f, top - 0.1f, 6.308f, 6.322f, 0.003f);
        s.Use(Skin.Plain, Make.Shade(c, 0.85f), 0.6f).Box(x - 1.74f, x + 1.74f, top - 0.14f, top - 0.114f, 6.3f, 6.33f, 0.01f);
        s.Use(Skin.Cloth, Cream, 0.4f).Bar(new Vector3(x + 1.55f, top - 0.1f, 6.29f), new Vector3(x + 1.55f, top - 1.25f, 6.29f), 0.0045f, 6);
        s.Use(Skin.Wood, Walnut, 0.7f).Loft(10, new Ring(x + 1.55f, top - 1.33f, 6.29f, 0.008f, 0.008f), new Ring(x + 1.55f, top - 1.31f, 6.29f, 0.014f, 0.014f), new Ring(x + 1.55f, top - 1.25f, 6.29f, 0.006f, 0.006f));
    }

    /// <summary>A window shade hanging down from the origin: all of its cloth, to be squeezed while it's on its way, or the bar in its hem.</summary>
    static void Shade(Sculptor s, Color c, bool bar)
    {
        const float half = SniperShade.Width / 2f;
        if (bar)
        {
            s.Use(Skin.Plain, Make.Shade(c, 0.85f), 0.6f).Box(-half, half, -0.02f, 0.02f, -0.014f, 0.014f, 0.01f);
            s.Use(Skin.Metal, Bronze, 0.65f);
            foreach (float x in new[] { -half, half }) s.Box(x - 0.012f, x + 0.012f, -0.023f, 0.023f, -0.017f, 0.017f, 0.005f);
            s.Tube(0.0045f, 8, new Vector3(-0.045f, -0.016f, -0.012f), new Vector3(-0.045f, -0.05f, -0.014f), new Vector3(-0.032f, -0.074f, -0.015f), new Vector3(0, -0.084f, -0.015f), new Vector3(0.032f, -0.074f, -0.015f), new Vector3(0.045f, -0.05f, -0.014f), new Vector3(0.045f, -0.016f, -0.012f));
            return;
        }
        // Hangs almost flat, with a slight curl along its sides and a woven border.
        const float border = 0.09f;
        Vector3 At(float x, float y) => new Vector3(x, -y, 0.007f * Mathf.Sin(x * 5f) * y / SniperShade.Length - 0.012f * Mathf.Pow(Mathf.Abs(x) / half, 14f));
        void Piece(float x0, float x1, float y0, float y1, int across, int down) => s.Sheet(across, down, (u, v) => At(Mathf.Lerp(x0, x1, u), Mathf.Lerp(y0, y1, v)), Vector3.forward);
        s.Use(Skin.Canvas, Cream, 0.4f);
        Piece(-half + border, half - border, 0f, SniperShade.Length - border, 32, 20);
        s.Use(Skin.Canvas, Color.Lerp(Cream, c, 0.75f), 0.4f);
        Piece(-half, -half + border, 0f, SniperShade.Length, 3, 20);
        Piece(half - border, half, 0f, SniperShade.Length, 3, 20);
        Piece(-half + border, half - border, SniperShade.Length - border, SniperShade.Length, 32, 1);
    }

    // ---------------------------------------------------------------- the elevator

    static void LiftCar(Sculptor s)
    {
        const float h = LiftHalf - 0.01f;
        s.Use(Skin.Marble, new Color(0.3f, 0.32f, 0.32f), 0.65f).Box(-h, h, -0.2f, 0f, -1.05f, 1.05f, 0.004f);
        s.Use(Skin.Metal, Brass, 0.62f).Box(-h, h, 0f, 0.09f, -1.05f, -1.02f, 0.004f).Bar(new Vector3(-0.8f, 0.95f, -0.97f), new Vector3(0.8f, 0.95f, -0.97f), 0.02f, 12);
        s.Use(Skin.Wood, Walnut, 0.68f).Box(-h, h, 0.09f, 2.7f, -1.05f, -1.03f, 0.004f).Box(-h, -h + 0.02f, 0f, 2.7f, -1.05f, 0.85f, 0.004f).Box(h - 0.02f, h, 0f, 2.7f, -1.05f, 0.85f, 0.004f);
        s.Use(Skin.Metal, Steel, 0.8f).Box(-0.62f, 0.62f, 1.05f, 2.4f, -1.03f, -1.02f, 0.004f); // mirror
        s.Use(Skin.Metal, Gunmetal, 0.6f).Box(-h, h, 2.7f, 2.8f, -1.05f, 1.05f, 0.01f);
        s.Lamp(new Color(1f, 0.86f, 0.66f), 3.2f).Box(-0.6f, 0.6f, 2.68f, 2.71f, -0.6f, 0.6f, 0.005f);
    }

    /// <summary>One metre wide: the elevator squeezes it.</summary>
    static void LiftDoor(Sculptor s)
    {
        s.Use(Skin.Metal, Steel, 0.62f).Box(-0.5f, 0.5f, -DoorHeight / 2f, DoorHeight / 2f, -0.04f, 0.03f, 0.004f);
        s.Use(Skin.Metal, Brass, 0.62f);
        for (int i = 0; i < 3; i++) s.Box(-0.5f, 0.5f, -0.9f + i * 0.9f - 0.02f, -0.9f + i * 0.9f + 0.02f, 0.03f, 0.04f, 0.003f);
        for (int k = -1; k <= 1; k++) s.Box(k * 0.3f - 0.012f, k * 0.3f + 0.012f, -DoorHeight / 2f + 0.05f, DoorHeight / 2f - 0.05f, 0.03f, 0.038f, 0.003f);
    }

    /// <summary>0: off, 1: the car is here, 2: it is on its way.</summary>
    static void LiftLamp(Sculptor s, int state)
    {
        s.Use(Skin.Metal, Brass, 0.62f).Box(-0.5f, 0.5f, -0.15f, 0.15f, -0.03f, 0.02f, 0.01f);
        s.Lamp(state == 1 ? new Color(0.3f, 1f, 0.4f) : state == 2 ? new Color(1f, 0.6f, 0.12f) : new Color(0.3f, 0.1f, 0.06f), state == 0 ? 0.5f : 5f);
        for (int k = -1; k <= 1; k += 2) s.Cutout(0.02f, 0.032f, new Vector2(k * 0.12f, -0.08f), new Vector2(k * 0.4f, 0f), new Vector2(k * 0.12f, 0.08f));
        s.Box(-0.07f, 0.07f, -0.07f, 0.07f, 0.02f, 0.032f, 0.004f);
    }

    // ---------------------------------------------------------------- floors

    struct Look { public Skin Floor, Upper, Lower, Roof; public Color FloorC, UpperC, LowerC, RoofC, Trim; public bool MetalTrim; }

    static Look LookOf(Theme t)
    {
        switch (t)
        {
            case Theme.Lounge: return new Look { Floor = Skin.Parquet, FloorC = new Color(0.62f, 0.42f, 0.26f), Upper = Skin.Plaster, UpperC = new Color(0.2f, 0.33f, 0.35f), Lower = Skin.Wood, LowerC = Walnut, Roof = Skin.Plaster, RoofC = Cream, Trim = Brass, MetalTrim = true };
            case Theme.Office: return new Look { Floor = Skin.Carpet, FloorC = new Color(0.32f, 0.38f, 0.45f), Upper = Skin.Plaster, UpperC = new Color(0.82f, 0.81f, 0.77f), Lower = Skin.Plaster, LowerC = new Color(0.42f, 0.52f, 0.52f), Roof = Skin.Ceiling, RoofC = White, Trim = White };
            case Theme.Servers: return new Look { Floor = Skin.TechFloor, FloorC = new Color(0.4f, 0.43f, 0.48f), Upper = Skin.Plaster, UpperC = new Color(0.27f, 0.31f, 0.37f), Lower = Skin.Metal, LowerC = new Color(0.36f, 0.4f, 0.46f), Roof = Skin.Plaster, RoofC = new Color(0.2f, 0.22f, 0.26f), Trim = Gunmetal, MetalTrim = true };
            default: return new Look { Floor = Skin.Marble, FloorC = new Color(0.8f, 0.77f, 0.75f), Upper = Skin.Plaster, UpperC = new Color(0.8f, 0.62f, 0.58f), Lower = Skin.Plaster, LowerC = new Color(0.9f, 0.86f, 0.82f), Roof = Skin.Plaster, RoofC = Cream, Trim = Brass, MetalTrim = true };
        }
    }

    /// <summary>One storey's floor, ceiling, wall coverings and furniture. Y = 0 is its floor.</summary>
    static void OneFloor(Sculptor s, Theme theme, int f, int player)
    {
        var look = LookOf(theme);
        const float l = LiftX - LiftHalf;
        s.Use(look.Floor, look.FloorC, 0.55f);
        Floor(s, -11f, 11f, HallZ, 6.25f, 0f);
        if (f == 0) Floor(s, -11f, l, BackZ, HallZ, 0f);
        else { Floor(s, -11f, -7.9f, BackZ, HallZ, 0f); Floor(s, -3.8f, l, BackZ, HallZ, 0f); }
        s.Use(look.Roof, look.RoofC);
        Floor(s, -11f, 11f, HallZ, 6.44f, Ceiling, true);
        if (f == Floors - 1) Floor(s, -11f, l, BackZ, HallZ, Ceiling, true);
        else { Floor(s, -11f, -7.9f, BackZ, HallZ, Ceiling, true); Floor(s, -3.8f, l, BackZ, HallZ, Ceiling, true); }

        void Cover(Vector3 a, Vector3 b, Vector3 n, bool rails = true) => Wall(s, a, b, n, half =>
        {
            float dado = theme == Theme.Office ? 0f : theme == Theme.Lounge ? 1.05f : 0.9f;
            s.Use(look.Upper, look.UpperC);
            Plate(s, -half, half, dado, Ceiling, E);
            if (dado > 0f)
            {
                s.Use(look.Lower, look.LowerC, 0.55f);
                Plate(s, -half, half, 0f, dado, E);
                int panels = Mathf.Max(1, Mathf.RoundToInt(half * 2f / 0.9f));
                for (int i = 0; i < panels && rails && theme != Theme.Servers; i++)
                {
                    float w = half * 2f / panels, x = -half + i * w;
                    Frame(s, x + 0.08f, x + w - 0.08f, 0.2f, dado - 0.1f, E, 0.02f, 0.03f, 0.006f);
                }
            }
            s.Use(look.MetalTrim ? Skin.Metal : Skin.Plaster, look.Trim, 0.6f);
            if (dado > 0f) s.Box(-half, half, dado - 0.02f, dado + 0.025f, 0f, 0.03f, 0.008f);
            s.Use(look.Lower == Skin.Wood ? Skin.Wood : Skin.Plaster, look.Lower == Skin.Wood ? Walnut : theme == Theme.Servers ? Gunmetal : White, 0.6f).Box(-half, half, 0f, 0.13f, 0f, 0.022f, 0.008f);
            if (theme == Theme.Lounge || theme == Theme.Showroom) s.Use(Skin.Plaster, Cream).Box(-half, half, Ceiling - 0.09f, Ceiling, 0f, 0.07f, 0.02f).Box(-half, half, Ceiling - 0.16f, Ceiling - 0.09f, 0f, 0.03f, 0.01f);
        });
        Cover(new Vector3(-11f, 0, BackZ), new Vector3(l - 0.3f, 0, BackZ), Vector3.forward);
        Cover(new Vector3(-11f, 0, BackZ), new Vector3(-11f, 0, -1.5f), Vector3.right);
        Cover(new Vector3(11f, 0, HallZ), new Vector3(11f, 0, -1.5f), Vector3.left);
        Cover(new Vector3(0.9f, 0, HallZ + 0.1f), new Vector3(5.6f, 0, HallZ + 0.1f), Vector3.forward);
        Cover(new Vector3(0.9f, 0, HallZ - 0.1f), new Vector3(5.6f, 0, HallZ - 0.1f), Vector3.back);
        Cover(new Vector3(0.9f, 0, HallZ - 0.1f), new Vector3(0.9f, 0, HallZ + 0.1f), Vector3.left, false);
        Cover(new Vector3(5.6f, 0, HallZ - 0.1f), new Vector3(5.6f, 0, HallZ + 0.1f), Vector3.right, false);

        // Wall lights along the back hallway.
        for (int i = 0; i < 2; i++)
        {
            float x = -1.4f + i * 4.6f;
            s.Use(Skin.Metal, Brass, 0.62f).Box(x - 0.05f, x + 0.05f, 1.75f, 2.05f, BackZ, BackZ + 0.05f, 0.01f);
            s.Lamp(LampTint(theme), 2.6f).Rod(new Vector3(x, 1.83f, BackZ + 0.12f), 0.045f, 0.3f, 12, 0.075f);
        }

        switch (theme)
        {
            case Theme.Lounge: Lounge(s); break;
            case Theme.Office: Office(s); break;
            case Theme.Servers: Servers(s); break;
            default: Showroom(s); break;
        }
    }

    static void Rug(Sculptor s, float x, Color field, Color border)
    {
        s.Use(Skin.Carpet, border, 0.4f).Box(x - 4f, x + 4f, 0f, 0.02f, -2.6f, 4.4f, 0.006f);
        s.Use(Skin.Carpet, field, 0.4f).Box(x - 3.7f, x + 3.7f, 0.01f, 0.023f, -2.3f, 4.1f, 0.002f);
        s.Use(Skin.Carpet, Color.Lerp(border, White, 0.45f), 0.4f);
        for (int i = 0; i < 2; i++) // two thin lines round it
        {
            float d = 0.32f + i * 0.16f;
            s.Box(x - 4f + d, x + 4f - d, 0.01f, 0.0245f, -2.6f + d, -2.56f + d, 0f).Box(x - 4f + d, x + 4f - d, 0.01f, 0.0245f, 4.36f - d, 4.4f - d, 0f);
            s.Box(x - 4f + d, x - 3.96f + d, 0.01f, 0.0245f, -2.6f + d, 4.4f - d, 0f).Box(x + 3.96f - d, x + 4f - d, 0.01f, 0.0245f, -2.6f + d, 4.4f - d, 0f);
        }
    }

    /// <summary>A long lamp under the ceiling.</summary>
    static void Strip(Sculptor s, float x, float z, float half, Color c, float strength, Color body, Skin skin = Skin.Metal)
    {
        s.Use(skin, body, 0.6f).Box(x - half - 0.03f, x + half + 0.03f, Ceiling - 0.1f, Ceiling, z - 0.13f, z + 0.13f, 0.01f);
        s.Lamp(c, strength).Box(x - half, x + half, Ceiling - 0.112f, Ceiling - 0.08f, z - 0.09f, z + 0.09f, 0.004f);
    }

    static void Plant(Sculptor s, float x, float z, Color pot)
    {
        s.Push(new Vector3(x, 0, z));
        s.Use(Skin.Plaster, pot, 0.6f).Lathe(20, 0f, 0f, 0.27f, 0f, 0.3f, 0.03f, 0.38f, 0.64f, 0.4f, 0.66f, 0.4f, 0.7f, 0.36f, 0.7f, 0.35f, 0.62f);
        s.Use(Skin.Dirt, new Color(0.3f, 0.22f, 0.16f)).Rod(new Vector3(0, 0.55f, 0), 0.35f, 0.08f, 16);
        s.Use(Skin.Bark, new Color(0.45f, 0.34f, 0.25f));
        for (int i = 0; i < 4; i++)
        {
            float a = i * 1.7f;
            s.Tube(0.022f, 7, new Vector3(Mathf.Cos(a) * 0.06f, 0.6f, Mathf.Sin(a) * 0.06f), new Vector3(Mathf.Cos(a) * 0.1f, 1f, Mathf.Sin(a) * 0.12f), new Vector3(Mathf.Cos(a + 0.5f) * 0.26f, 1.45f + i * 0.08f, Mathf.Sin(a + 0.5f) * 0.26f));
        }
        Foliage(s, new Vector3(0, 1.38f, 0), new Vector3(0.6f, 0.78f, 0.6f), 90, 0.2f, new Color(0.3f, 0.52f, 0.24f), 0f);
        s.Pop();
    }

    /// <summary>A picture in a frame. `paint` gives its colours: across and up, 0..1.</summary>
    static void Picture(Sculptor s, Color frame, Func<float, float, Color> paint)
    {
        const float x0 = 2f, x1 = 4.5f, y0 = 1.2f, y1 = 2.9f, z = HallZ + 0.1f;
        s.Use(Skin.Metal, frame, 0.6f);
        Frame(s, x0, x1, y0, y1, z, z + 0.06f, 0.07f, 0.015f);
        s.Use(Skin.Cloth, White, 0.5f).Sheet(48, 32, (u, v) => new Vector3(Mathf.Lerp(x0 + 0.06f, x1 - 0.06f, u), Mathf.Lerp(y0 + 0.06f, y1 - 0.06f, v), z + 0.03f), Vector3.forward, paint);
        s.Use(Skin.Metal, Brass, 0.62f).Bar(new Vector3(2.9f, 3f, z + 0.16f), new Vector3(3.6f, 3f, z + 0.16f), 0.025f, 10).Bar(new Vector3(3.25f, 2.98f, z), new Vector3(3.25f, 3f, z + 0.16f), 0.01f, 8);
        s.Lamp(new Color(1f, 0.8f, 0.55f), 2.4f).Box(2.92f, 3.58f, 2.965f, 2.98f, z + 0.145f, z + 0.175f, 0.003f);
    }

    static void Lounge(Sculptor s)
    {
        Rug(s, -5f, new Color(0.5f, 0.2f, 0.17f), new Color(0.2f, 0.16f, 0.17f));
        Rug(s, 5f, new Color(0.17f, 0.3f, 0.34f), new Color(0.2f, 0.17f, 0.16f));
        for (int k = -1; k <= 1; k += 2) Strip(s, k * 5f, 1.1f, 3.4f, new Color(1f, 0.78f, 0.5f), 2.6f, Walnut, Skin.Wood);

        // Sofa, its back to the windows.
        var leather = new Color(0.5f, 0.27f, 0.15f);
        s.Use(Skin.Leather, leather, 0.62f).Box(-7.2f, -2.8f, 0.12f, 0.3f, 1.02f, 2.3f, 0.03f).Box(-7.2f, -2.8f, 0.12f, 1.08f, 2.08f, 2.35f, 0.07f);
        for (int k = 0; k < 2; k++) s.Box(k == 0 ? -7.2f : -3.08f, k == 0 ? -6.92f : -2.8f, 0.12f, 0.62f, 1f, 2.3f, 0.08f);
        for (int i = 0; i < 3; i++)
        {
            float x = -6.23f + i * 1.23f;
            s.Box(x - 0.6f, x + 0.6f, 0.28f, 0.46f, 0.98f, 1.95f, 0.07f);
            s.Push(new Vector3(x, 0.44f, 2.1f), new Vector3(12f, 0, 0)).Box(-0.59f, 0.59f, 0f, 0.7f, -0.22f, 0f, 0.09f).Pop();
        }
        s.Use(Skin.Cloth, new Color(0.85f, 0.68f, 0.35f)).Push(new Vector3(-6.55f, 0.66f, 1.72f), new Vector3(-18f, 12f, 8f)).Loft(4, new Ring(0, -0.2f, 0, 0.01f, 0.01f), new Ring(0, -0.17f, 0, 0.2f, 0.05f), new Ring(0, 0f, 0, 0.26f, 0.13f), new Ring(0, 0.17f, 0, 0.2f, 0.05f), new Ring(0, 0.2f, 0, 0.01f, 0.01f)).Pop();
        s.Use(Skin.Metal, Brass, 0.62f);
        for (int i = 0; i < 4; i++) s.Rod(new Vector3(i % 2 == 0 ? -7.05f : -2.95f, 0f, i < 2 ? 1.15f : 2.2f), 0.022f, 0.13f, 8);

        // Coffee table: a thick slab on brass, with magazines and two glasses.
        s.Use(Skin.Wood, Walnut, 0.68f).Box(-6f, -4f, 0.35f, 0.42f, -0.8f, 0.2f, 0.02f);
        s.Use(Skin.Metal, Brass, 0.62f).Box(-5.9f, -5.84f, 0f, 0.35f, -0.65f, 0.05f, 0.008f).Box(-4.16f, -4.1f, 0f, 0.35f, -0.65f, 0.05f, 0.008f).Box(-5.9f, -4.1f, 0f, 0.03f, -0.33f, -0.27f, 0.008f);
        s.Use(Skin.Wood, Make.Shade(Walnut, 0.75f)).Box(-5.8f, -4.2f, 0.1f, 0.14f, -0.6f, 0f, 0.008f);
        s.Use(Skin.Plain, new Color(0.8f, 0.3f, 0.2f)).Push(new Vector3(-5.4f, 0.42f, -0.4f), new Vector3(0, 18f, 0)).Box(-0.14f, 0.14f, 0f, 0.012f, -0.19f, 0.19f, 0.002f).Use(Skin.Plain, new Color(0.25f, 0.4f, 0.55f)).Push(new Vector3(0.02f, 0.012f, 0.02f), new Vector3(0, -30f, 0)).Box(-0.14f, 0.14f, 0f, 0.012f, -0.19f, 0.19f, 0.002f).Pop().Pop();
        for (int i = 0; i < 2; i++) s.Use(Skin.Plain, new Color(0.75f, 0.42f, 0.14f), 1f).Rod(new Vector3(-4.6f + i * 0.2f, 0.42f, -0.2f - i * 0.25f), 0.034f, 0.09f, 14);

        // Television on a wall of slats.
        s.Use(Skin.Wood, Make.Shade(Walnut, 0.7f), 0.55f).Box(-6.7f, -3.3f, 0f, 2.5f, -2.4f, -2.2f, 0.015f);
        for (int i = 0; i < 34; i++) s.Use(Skin.Wood, Make.Vary(Oak, 0.1f), 0.6f).Box(-6.68f + i * 0.1f, -6.62f + i * 0.1f, 0.02f, 2.49f, -2.21f, -2.165f, 0.008f);
        s.Use(Skin.Plain, Black, 0.8f).Box(-6.4f, -3.6f, 0.85f, 2.35f, -2.17f, -2.11f, 0.012f);
        s.Lamp(Color.white, 1.5f, 1, 0.37f).Fitted(new Vector3(-6.36f, 0.89f, -2.105f), new Vector3(-3.64f, 0.89f, -2.105f), new Vector3(-3.64f, 2.31f, -2.105f), new Vector3(-6.36f, 2.31f, -2.105f), Vector3.forward);
        s.Use(Skin.Wood, Walnut, 0.6f).Box(-6.3f, -3.7f, 0.3f, 0.62f, -2.17f, -2.02f, 0.012f);

        // Bar with stools, and a lit shelf of bottles behind it.
        s.Use(Skin.Wood, Walnut, 0.62f).Box(2.4f, 7.6f, 0.1f, 1.1f, 1.2f, 1.9f, 0.012f);
        for (int side = 0; side < 2; side++)
            for (int i = 0; i < 7; i++)
            {
                float x = 2.46f + i * 0.73f, z = side == 0 ? 1.9f : 1.2f;
                s.Push(new Vector3(x + 0.35f, 0, z), new Vector3(0, side == 0 ? 0 : 180, 0));
                Frame(s, -0.31f, 0.31f, 0.18f, 1.02f, 0f, 0.022f, 0.05f, 0.008f);
                s.Pop();
            }
        s.Use(Skin.Marble, DarkMarble, 0.68f).Box(2.3f, 7.7f, 1.1f, 1.18f, 1.05f, 2.05f, 0.02f);
        s.Use(Skin.Metal, Brass, 0.62f).Bar(new Vector3(2.5f, 0.2f, 2.06f), new Vector3(7.5f, 0.2f, 2.06f), 0.025f, 12).Box(2.42f, 7.58f, 0f, 0.1f, 1.22f, 1.88f, 0.008f);
        for (int i = 0; i < 4; i++) s.Bar(new Vector3(2.8f + i * 1.46f, 0.2f, 1.9f), new Vector3(2.8f + i * 1.46f, 0.2f, 2.06f), 0.012f, 8);
        for (int i = 0; i < 3; i++)
        {
            s.Push(new Vector3(3.4f + i * 1.6f, 0, 2.8f));
            s.Use(Skin.Metal, Brass, 0.62f).Lathe(18, 0f, 0f, 0.21f, 0f, 0.21f, 0.015f, 0.06f, 0.035f, 0.028f, 0.06f, 0.028f, 0.68f, 0f, 0.68f).Lathe(18, 0.16f, 0.26f, 0.17f, 0.27f, 0.16f, 0.28f, 0.15f, 0.27f, 0.16f, 0.26f);
            for (int k = 0; k < 3; k++) s.Bar(new Vector3(0, 0.27f, 0), new Vector3(Mathf.Cos(k * 2.09f) * 0.16f, 0.27f, Mathf.Sin(k * 2.09f) * 0.16f), 0.007f, 6);
            s.Use(Skin.Leather, leather, 0.62f).Lathe(20, 0f, 0.67f, 0.2f, 0.67f, 0.225f, 0.7f, 0.225f, 0.76f, 0.19f, 0.79f, 0f, 0.8f);
            s.Pop();
            // Lamps over the bar, above eye level.
            float hang = Ceiling - 0.72f;
            s.Push(new Vector3(3.4f + i * 1.6f, 0, 1.55f));
            s.Use(Skin.Metal, Brass, 0.62f).Bar(new Vector3(0, hang + 0.2f, 0), new Vector3(0, Ceiling, 0), 0.006f, 6).Lathe(18, 0.15f, hang, 0.155f, hang + 0.01f, 0.05f, hang + 0.18f, 0.03f, hang + 0.22f, 0f, hang + 0.22f).Lathe(18, 0.03f, hang + 0.19f, 0.145f, hang + 0.005f);
            s.Lamp(new Color(1f, 0.74f, 0.42f), 6f).Ball(new Vector3(0, hang + 0.04f, 0), 0.05f, 12);
            s.Pop();
        }
        s.Use(Skin.Wood, Make.Shade(Walnut, 0.7f), 0.55f).Box(3f, 7f, 0f, 2.4f, -2.4f, -2.3f, 0.012f).Box(3f, 3.06f, 0f, 2.4f, -2.32f, -2f, 0.01f).Box(6.94f, 7f, 0f, 2.4f, -2.32f, -2f, 0.01f);
        foreach (float y in new[] { 0.02f, 0.5f, 0.95f, 1.45f, 1.95f, 2.36f }) s.Box(3.02f, 6.98f, y - 0.02f, y + 0.02f, -2.32f, -2f, 0.006f);
        s.Lamp(new Color(1f, 0.7f, 0.38f), 1.5f);
        foreach (float y in new[] { 0.98f, 1.48f, 1.98f }) s.Box(3.08f, 6.92f, y - 0.01f, y + 0.004f, -2.3f, -2.27f, 0.002f);
        s.Lamp(new Color(1f, 0.62f, 0.3f), 0.55f);
        foreach (float y in new[] { 0.975f, 1.475f }) s.Fitted(new Vector3(3.08f, y, -2.295f), new Vector3(6.92f, y, -2.295f), new Vector3(6.92f, y + 0.44f, -2.295f), new Vector3(3.08f, y + 0.44f, -2.295f), Vector3.forward);
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 19; i++)
            {
                float hue = Rand(0f, 1f), tall = Rand(0.22f, 0.32f), r = Rand(0.035f, 0.048f);
                var c = hue < 0.35f ? new Color(0.12f, 0.24f, 0.13f) : hue < 0.65f ? new Color(0.6f, 0.3f, 0.08f) : hue < 0.82f ? new Color(0.7f, 0.75f, 0.76f) : new Color(0.14f, 0.24f, 0.45f);
                s.Push(new Vector3(3.2f + i * 0.2f + Rand(-0.02f, 0.02f), 0.97f + row * 0.5f, -2.14f + Rand(-0.05f, 0.05f)));
                s.Use(Skin.Plain, c, 1f).Lathe(10, 0f, 0f, r, 0f, r, tall * 0.6f, r * 0.35f, tall * 0.76f, r * 0.32f, tall, 0f, tall);
                s.Use(Skin.Plain, i % 3 == 0 ? Brass : White, 0.6f).Lathe(10, r * 1.02f, tall * 0.18f, r * 1.02f, tall * 0.46f);
                s.Pop();
            }
        for (int i = 0; i < 9; i++) s.Use(Skin.Plain, new Color(0.8f, 0.85f, 0.88f), 1f).Rod(new Vector3(3.3f + i * 0.42f, 1.97f, -2.14f), 0.035f, 0.1f, 10, 0.04f);

        Plant(s, -8.4f, 3.7f, new Color(0.3f, 0.32f, 0.34f));
        Plant(s, 8.4f, 3.7f, new Color(0.3f, 0.32f, 0.34f));
        Color[] warm = { new Color(0.85f, 0.35f, 0.2f), new Color(0.93f, 0.74f, 0.4f), new Color(0.16f, 0.25f, 0.33f), new Color(0.75f, 0.55f, 0.42f) };
        Picture(s, Brass, (u, v) => // dunes under a low sun
        {
            if (new Vector2((u - 0.68f) * 1.5f, v - 0.66f).magnitude < 0.13f) return warm[1];
            float a = 0.52f + 0.13f * Mathf.Sin(u * 5f + 0.6f), b = 0.34f + 0.12f * Mathf.Sin(u * 4f + 3f), c = 0.16f + 0.1f * Mathf.Sin(u * 6f + 1.4f);
            return v < c ? warm[2] : v < b ? Make.Shade(warm[0], 0.6f) : v < a ? warm[0] : Color.Lerp(warm[3], warm[1], v);
        });
    }

    static void Office(Sculptor s)
    {
        for (int k = -1; k <= 1; k += 2)
        {
            Strip(s, k * 5f, 1.1f, 3.4f, new Color(1f, 0.95f, 0.86f), 3f, White, Skin.Plain);
            s.Use(Skin.Carpet, new Color(0.24f, 0.44f, 0.46f), 0.4f).Box(k * 5f - 4f, k * 5f + 4f, 0f, 0.012f, -2.6f, 4.4f, 0.003f);
            s.Use(Skin.Carpet, new Color(0.62f, 0.64f, 0.6f), 0.4f).Box(k * 5f - 4f, k * 5f + 4f, 0.004f, 0.014f, 1.2f, 1.35f, 0f);
        }
        for (int k = -1; k <= 1; k += 2)
            for (int row = 0; row < 2; row++) Desk(s, k * 5f, row * 3.4f, k);
        for (int k = 0; k < 2; k++) // filing cabinets
        {
            s.Push(new Vector3(k == 0 ? -8.35f : 8.35f, 0, k == 0 ? -1.25f : 2.95f), new Vector3(0, k == 0 ? 90 : -90, 0));
            s.Use(Skin.Plain, new Color(0.5f, 0.56f, 0.58f), 0.6f).Box(-0.34f, 0.34f, 0.03f, 1.58f, -0.44f, 0.41f, 0.012f);
            for (int i = 0; i < 4; i++)
            {
                s.Use(Skin.Plain, new Color(0.58f, 0.64f, 0.66f), 0.6f).Box(-0.32f, 0.32f, 0.06f + i * 0.38f, 0.42f + i * 0.38f, 0.4f, 0.44f, 0.01f);
                s.Use(Skin.Metal, Steel, 0.7f).Box(-0.09f, 0.09f, 0.27f + i * 0.38f, 0.29f + i * 0.38f, 0.44f, 0.465f, 0.005f);
                s.Use(Skin.Plain, White).Box(-0.06f, 0.06f, 0.32f + i * 0.38f, 0.37f + i * 0.38f, 0.44f, 0.444f, 0f);
            }
            s.Use(Skin.Plain, new Color(0.72f, 0.56f, 0.36f), 0.3f).Box(-0.24f, 0.2f, 1.58f, 1.6f, -0.25f, 0.1f, 0.006f);
            s.Pop();
        }
        Plant(s, -8.4f, 3.7f, White);
        Plant(s, 8.4f, -1.6f, White);

        // A whiteboard that somebody planned something on.
        const float z = HallZ + 0.1f;
        s.Use(Skin.Metal, Steel, 0.6f);
        Frame(s, 2f, 4.5f, 1.2f, 2.9f, z, z + 0.045f, 0.045f);
        s.Box(2.4f, 4.1f, 1.14f, 1.19f, z, z + 0.1f, 0.01f);
        s.Use(Skin.Plain, new Color(0.95f, 0.95f, 0.94f), 0.8f).Box(2.03f, 4.47f, 1.23f, 2.87f, z, z + 0.02f, 0f);
        s.Use(Skin.Plain, new Color(0.15f, 0.3f, 0.65f)).Box(2.25f, 2.27f, 1.5f, 2.6f, z + 0.02f, z + 0.024f, 0f).Box(2.25f, 3.5f, 1.5f, 1.52f, z + 0.02f, z + 0.024f, 0f);
        float[] trend = { 1.62f, 1.75f, 1.7f, 1.98f, 2.1f, 2.05f, 2.45f };
        for (int i = 0; i < 6; i++) s.Use(Skin.Plain, new Color(0.8f, 0.2f, 0.15f)).Beam(new Vector3(2.35f + i * 0.18f, trend[i], z + 0.023f), new Vector3(2.35f + (i + 1) * 0.18f, trend[i + 1], z + 0.023f), 0.006f, 0.02f, 0f);
        for (int i = 0; i < 9; i++)
        {
            var note = new[] { new Color(1f, 0.85f, 0.3f), new Color(0.5f, 0.85f, 0.6f), new Color(1f, 0.55f, 0.55f), new Color(0.5f, 0.75f, 1f) }[i * 5 % 4];
            s.Use(Skin.Plain, note, 0.3f).Push(new Vector3(3.75f + i % 3 * 0.24f, 1.7f + i / 3 * 0.33f, z + 0.024f), new Vector3(0, 0, Rand(-7f, 7f))).Box(-0.08f, 0.08f, -0.08f, 0.08f, 0f, 0.004f, 0f).Pop();
        }
    }

    static void Desk(Sculptor s, float x, float z, int k)
    {
        s.Push(new Vector3(x, 0, z));
        s.Use(Skin.Cloth, new Color(0.35f, 0.47f, 0.5f), 0.4f).Box(-2.58f, 2.58f, 0.08f, 1.42f, -0.865f, -0.755f, 0.012f);
        s.Use(Skin.Metal, Steel, 0.6f).Box(-2.6f, 2.6f, 1.42f, 1.45f, -0.87f, -0.75f, 0.006f).Box(-2.6f, 2.6f, 0.02f, 0.08f, -0.87f, -0.75f, 0.006f);
        for (int i = 0; i < 3; i++) s.Box(-2.6f + i * 2.585f, -2.57f + i * 2.585f, 0f, 1.45f, -0.872f, -0.748f, 0.006f);
        s.Use(Skin.Wood, new Color(0.78f, 0.62f, 0.44f), 0.62f).Box(-2.5f, 2.5f, 0.71f, 0.76f, -0.75f, 0.1f, 0.01f);
        s.Use(Skin.Plain, White, 0.6f).Box(-2.48f, 2.48f, 0.12f, 0.71f, -0.75f, -0.72f, 0.004f).Box(-0.24f, 0.24f, 0.04f, 0.66f, -0.6f, 0.02f, 0.01f);
        s.Use(Skin.Metal, Steel, 0.7f);
        for (int i = 0; i < 3; i++) s.Box(-0.08f, 0.08f, 0.16f + i * 0.2f, 0.175f + i * 0.2f, 0.02f, 0.035f, 0.004f);
        s.Use(Skin.Metal, Gunmetal, 0.55f);
        for (int i = 0; i < 2; i++) s.Box(-2.44f + i * 4.82f, -2.38f + i * 4.82f, 0f, 0.71f, -0.7f, 0.04f, 0.01f);
        for (int side = -1; side <= 1; side += 2)
        {
            s.Push(new Vector3(side * 1.2f, 0, 0));
            s.Use(Skin.Plain, Black, 0.65f).Box(-0.45f, 0.45f, 0.85f, 1.4f, -0.5f, -0.46f, 0.012f).Box(-0.03f, 0.03f, 0.77f, 1.05f, -0.55f, -0.5f, 0.006f).Box(-0.13f, 0.13f, 0.76f, 0.775f, -0.6f, -0.38f, 0.006f);
            Desktop(s, side * k);
            s.Use(Skin.Plain, new Color(0.2f, 0.21f, 0.23f), 0.5f).Box(-0.24f, 0.2f, 0.76f, 0.785f, -0.22f, -0.07f, 0.006f).Box(0.28f, 0.34f, 0.76f, 0.785f, -0.2f, -0.1f, 0.012f);
            s.Use(Skin.Plain, new Color(0.34f, 0.36f, 0.38f), 0.5f);
            for (int i = 0; i < 4; i++) s.Box(-0.225f, 0.185f, 0.784f, 0.79f, -0.212f + i * 0.036f, -0.184f + i * 0.036f, 0.002f);
            s.Use(Skin.Plain, side > 0 ? new Color(0.8f, 0.35f, 0.25f) : White, 0.75f).Rod(new Vector3(-0.42f, 0.76f, -0.12f), 0.042f, 0.1f, 14);
            s.Use(Skin.Plain, White, 0.3f).Push(new Vector3(0.62f, 0.76f, -0.2f), new Vector3(0, side * 12f, 0)).Box(-0.1f, 0.1f, 0f, 0.02f, -0.14f, 0.14f, 0f).Pop();
            for (int i = 0; i < 4; i++) s.Use(Skin.Plain, Color.HSVToRGB(Rand(0f, 1f), 0.45f, 0.65f), 0.4f).Box(0.8f + i * 0.05f, 0.845f + i * 0.05f, 0.76f, 0.98f + Rand(0f, 0.05f), -0.68f, -0.48f, 0.004f);
            s.Pop();
        }
        Chair(s, k * 0.8f, 0.42f);
        s.Pop();
    }

    /// <summary>What an office monitor shows: a window with a list, some text and a small chart.</summary>
    static void Desktop(Sculptor s, int kind)
    {
        void Patch(float x0, float x1, float y0, float y1, Color c, float k, float z) => s.Lamp(c, k).Fitted(new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), Vector3.forward);
        var back = kind > 0 ? new Color(0.88f, 0.92f, 0.96f) : new Color(0.1f, 0.13f, 0.19f);
        var ink = kind > 0 ? new Color(0.35f, 0.45f, 0.6f) : new Color(0.5f, 0.85f, 0.75f);
        Patch(-0.42f, 0.42f, 0.88f, 1.37f, back, 0.9f, -0.458f);
        Patch(-0.42f, 0.42f, 1.34f, 1.37f, kind > 0 ? new Color(0.2f, 0.4f, 0.75f) : new Color(0.24f, 0.28f, 0.38f), 1f, -0.456f);
        Patch(-0.42f, -0.28f, 0.88f, 1.34f, Color.Lerp(back, ink, 0.25f), 0.9f, -0.456f);
        for (int i = 0; i < 9; i++) Patch(-0.23f, -0.23f + Rand(0.12f, 0.34f), 1.285f - i * 0.042f, 1.3f - i * 0.042f, Color.Lerp(ink, back, Rand(0f, 0.5f)), 1f, -0.455f);
        for (int i = 0; i < 6; i++) Patch(0.2f + i * 0.033f, 0.224f + i * 0.033f, 0.93f, 0.97f + Rand(0f, 0.2f), i % 2 == 0 ? new Color(0.95f, 0.55f, 0.25f) : new Color(0.3f, 0.65f, 0.95f), 1.1f, -0.455f);
    }

    static void Chair(Sculptor s, float x, float z)
    {
        var cloth = new Color(0.2f, 0.22f, 0.25f);
        s.Push(new Vector3(x, 0, z));
        s.Use(Skin.Plain, Black, 0.55f);
        for (int i = 0; i < 5; i++)
        {
            float a = i * 1.2566f + 0.3f;
            var foot = new Vector3(Mathf.Cos(a) * 0.27f, 0.05f, Mathf.Sin(a) * 0.27f);
            s.Beam(new Vector3(0, 0.1f, 0), foot + Vector3.up * 0.02f, 0.04f, 0.03f, 0.008f).Ball(foot - Vector3.up * 0.02f, 0.03f, 8);
        }
        s.Use(Skin.Metal, Steel, 0.7f).Rod(new Vector3(0, 0.08f, 0), 0.025f, 0.32f, 10);
        s.Use(Skin.Cloth, cloth, 0.4f).Box(-0.26f, 0.26f, 0.39f, 0.46f, -0.26f, 0.23f, 0.03f);
        s.Sheet(8, 6, (u, v) => { float a = (u - 0.5f) * 2f; return new Vector3(a * 0.24f, 0.55f + v * 0.55f, 0.24f - a * a * 0.05f + v * 0.05f); }, Vector3.back).Sheet(8, 6, (u, v) => { float a = (u - 0.5f) * 2f; return new Vector3(a * 0.24f, 0.55f + v * 0.55f, 0.275f - a * a * 0.05f + v * 0.05f); }, Vector3.forward);
        s.Use(Skin.Plain, Black, 0.55f);
        Vector3 Edge(float a, float v) => new Vector3(a * 0.24f, 0.55f + v * 0.55f, 0.258f - a * a * 0.05f + v * 0.05f);
        s.Tube(0.02f, 8, Edge(-1, 0), Edge(-1, 0.5f), Edge(-1, 1), Edge(-0.5f, 1), Edge(0, 1), Edge(0.5f, 1), Edge(1, 1), Edge(1, 0.5f), Edge(1, 0), Edge(0.5f, 0), Edge(0, 0), Edge(-0.5f, 0), Edge(-1, 0));
        s.Beam(new Vector3(0, 0.4f, 0.1f), new Vector3(0, 0.62f, 0.28f), 0.06f, 0.02f, 0.006f);
        for (int k = -1; k <= 1; k += 2) s.Tube(0.014f, 8, new Vector3(k * 0.24f, 0.42f, 0.05f), new Vector3(k * 0.31f, 0.46f, 0.05f), new Vector3(k * 0.31f, 0.62f, 0.03f)).Box(k * 0.31f - 0.03f, k * 0.31f + 0.03f, 0.62f, 0.645f, -0.12f, 0.13f, 0.01f);
        s.Pop();
    }

    static void Servers(Sculptor s)
    {
        var cold = new Color(0.45f, 0.75f, 1f);
        for (int k = -1; k <= 1; k += 2)
        {
            Strip(s, k * 5f, 1.1f, 3.4f, cold, 3.4f, Gunmetal);
            // Light in the floor along the aisles.
            s.Lamp(new Color(0.2f, 0.65f, 1f), 1.7f).Box(k * 1.2f - 0.025f, k * 1.2f + 0.025f, 0f, 0.008f, -2.6f, 4.6f, 0.002f);
            for (int i = 0; i < 3; i++) Rack(s, k * (2.4f + i * 2.6f), i % 2 == 0 ? -1f : 2.2f, i + (k + 1) * 2);
            Case(s, k * 5f);
            // Cable trays below the ceiling.
            s.Use(Skin.Metal, Steel, 0.55f);
            float z = k < 0 ? -1f : 2.2f;
            for (int side = -1; side <= 1; side += 2) s.Box(-10.6f, 10.6f, 3.25f, 3.33f, z + side * 0.22f - 0.01f, z + side * 0.22f + 0.01f, 0.003f);
            for (int i = 0; i < 43; i++) s.Box(-10.5f + i * 0.5f, -10.46f + i * 0.5f, 3.25f, 3.27f, z - 0.22f, z + 0.22f, 0f);
            for (int i = 0; i < 6; i++) s.Bar(new Vector3(-10f + i * 4f, 3.3f, z + 0.22f), new Vector3(-10f + i * 4f, Ceiling, z + 0.22f), 0.008f, 6).Bar(new Vector3(-10f + i * 4f, 3.3f, z - 0.22f), new Vector3(-10f + i * 4f, Ceiling, z - 0.22f), 0.008f, 6);
            for (int i = 0; i < 6; i++) s.Use(Skin.Plain, new[] { Black, new Color(0.1f, 0.35f, 0.65f), new Color(0.75f, 0.45f, 0.1f) }[i % 3], 0.5f).Bar(new Vector3(-10.6f, 3.29f, z - 0.15f + i * 0.055f), new Vector3(10.6f, 3.29f, z - 0.15f + i * 0.055f), 0.024f, 7);
        }
        // Status wall.
        const float wall = HallZ + 0.1f;
        s.Use(Skin.Plain, Black, 0.8f).Box(2f, 4.5f, 1.2f, 2.9f, wall, wall + 0.05f, 0.012f);
        s.Lamp(new Color(0.03f, 0.09f, 0.16f), 1f).Fitted(new Vector3(2.05f, 1.25f, wall + 0.052f), new Vector3(4.45f, 1.25f, wall + 0.052f), new Vector3(4.45f, 2.85f, wall + 0.052f), new Vector3(2.05f, 2.85f, wall + 0.052f), Vector3.forward);
        s.Lamp(Color.white, 2.2f, 2, 3f).Fitted(new Vector3(2.2f, 1.35f, wall + 0.056f), new Vector3(4.3f, 1.35f, wall + 0.056f), new Vector3(4.3f, 1.8f, wall + 0.056f), new Vector3(2.2f, 1.8f, wall + 0.056f), Vector3.forward);
        float last = 2.2f;
        for (int i = 0; i < 26; i++)
        {
            float next = 2.3f + 0.32f * Mathf.Sin(i * 0.7f) * Mathf.Sin(i * 0.23f + 1f) + Rand(-0.05f, 0.05f);
            s.Lamp(cold, 2f).Beam(new Vector3(2.2f + i * 0.081f, last, wall + 0.056f), new Vector3(2.281f + i * 0.081f, next, wall + 0.056f), 0.004f, 0.02f, 0f);
            last = next;
        }
    }

    static void Rack(Sculptor s, float x, float z, int n)
    {
        s.Push(new Vector3(x, 0, z));
        s.Use(Skin.Plain, new Color(0.15f, 0.16f, 0.19f), 0.62f).Box(-0.75f, 0.75f, 0.05f, 2.3f, -0.55f, 0.5f, 0.015f);
        s.Use(Skin.Metal, Gunmetal, 0.55f);
        for (int i = 0; i < 4; i++) s.Box(i % 2 == 0 ? -0.72f : 0.62f, i % 2 == 0 ? -0.62f : 0.72f, 0f, 0.05f, i < 2 ? -0.5f : 0.4f, i < 2 ? -0.4f : 0.5f, 0.004f);
        Frame(s, -0.75f, 0.75f, 0.05f, 2.3f, 0.49f, 0.55f, 0.07f);
        s.Box(-0.02f, 0.02f, 0.1f, 2.25f, 0.5f, 0.55f, 0.006f);
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 15; i++)
            {
                float y = 0.16f + i * 0.138f, m = side * 0.35f;
                bool drives = (i * 7 + n * 3 + side) % 3 == 0;
                s.Use(Skin.Metal, drives ? Steel : new Color(0.24f, 0.25f, 0.28f), 0.55f).Box(m - 0.31f, m + 0.31f, y, y + 0.12f, 0.46f, 0.522f, 0.006f);
                if (drives) for (int j = 0; j < 6; j++) s.Use(Skin.Plain, Black, 0.5f).Box(m - 0.28f + j * 0.085f, m - 0.205f + j * 0.085f, y + 0.015f, y + 0.105f, 0.52f, 0.527f, 0.002f);
                s.Lamp(Color.white, 2.6f, 2, n * 3.1f + i * 0.7f + side).Fitted(new Vector3(m + (drives ? 0.24f : -0.27f), y + 0.02f, 0.5275f), new Vector3(m + 0.29f, y + 0.02f, 0.5275f), new Vector3(m + 0.29f, y + 0.085f, 0.5275f), new Vector3(m + (drives ? 0.24f : -0.27f), y + 0.085f, 0.5275f), Vector3.forward);
            }
        // Vents in the back and sides, a light on top, cables going up.
        s.Use(Skin.Metal, Gunmetal, 0.5f);
        for (int i = 0; i < 16; i++) s.Box(-0.66f, 0.66f, 0.25f + i * 0.12f, 0.29f + i * 0.12f, -0.565f, -0.545f, 0.003f);
        s.Lamp(n % 3 == 1 ? new Color(1f, 0.6f, 0.15f) : new Color(0.25f, 0.75f, 1f), 3f).Box(-0.6f, 0.6f, 2.3f, 2.312f, 0.46f, 0.5f, 0.002f);
        for (int i = 0; i < 4; i++) s.Use(Skin.Plain, i % 2 == 0 ? Black : new Color(0.1f, 0.35f, 0.65f), 0.5f).Tube(0.02f, 7, new Vector3(-0.3f + i * 0.2f, 2.28f, -0.3f), new Vector3(-0.3f + i * 0.2f, 2.7f, -0.28f + i * 0.02f), new Vector3(-0.28f + i * 0.16f, 3.25f, -0.1f + i * 0.05f));
        s.Pop();
    }

    /// <summary>A flight case, low enough to shoot over when crouching.</summary>
    static void Case(Sculptor s, float x)
    {
        s.Push(new Vector3(x, 0, -0.15f));
        s.Use(Skin.Plain, new Color(0.16f, 0.17f, 0.2f), 0.5f).Box(-0.88f, 0.88f, 0.1f, 0.88f, -0.53f, 0.53f, 0.006f);
        s.Use(Skin.Metal, Steel, 0.65f);
        for (int i = 0; i < 4; i++) s.Box((i & 1) * 1.76f - 0.9f, (i & 1) * 1.76f - 0.86f, 0.1f, 0.9f, (i >> 1) * 1.06f - 0.55f, (i >> 1) * 1.06f - 0.51f, 0.008f);
        foreach (float y in new[] { 0.1f, 0.6f, 0.86f })
        {
            for (int k = -1; k <= 1; k += 2) s.Box(-0.9f, 0.9f, y, y + 0.04f, k * 0.55f, k * 0.51f, 0.008f).Box(k * 0.9f, k * 0.86f, y, y + 0.04f, -0.55f, 0.55f, 0.008f);
        }
        for (int i = 0; i < 8; i++) s.Ball(new Vector3((i & 1) * 1.76f - 0.88f, (i >> 1 & 1) * 0.76f + 0.12f, (i >> 2) * 1.06f - 0.53f), 0.034f, 8);
        for (int k = -1; k <= 1; k += 2) s.Box(k * 0.45f - 0.07f, k * 0.45f + 0.07f, 0.52f, 0.7f, 0.545f, 0.562f, 0.006f).Box(k * 0.45f - 0.07f, k * 0.45f + 0.07f, 0.52f, 0.7f, -0.562f, -0.545f, 0.006f);
        s.Use(Skin.Plain, Black, 0.5f);
        for (int i = 0; i < 4; i++) s.Ball(new Vector3((i & 1) * 1.5f - 0.75f, 0.05f, (i >> 1) * 0.8f - 0.4f), 0.05f, 10);
        s.Use(Skin.Plain, new Color(0.95f, 0.75f, 0.2f), 0.4f).Box(-0.3f, 0.02f, 0.22f, 0.45f, 0.53f, 0.534f, 0f).Box(-0.3f, 0.02f, 0.22f, 0.45f, -0.534f, -0.53f, 0f);
        s.Pop();
    }

    static void Showroom(Sculptor s)
    {
        Rug(s, -5f, new Color(0.62f, 0.45f, 0.47f), new Color(0.88f, 0.82f, 0.78f));
        Rug(s, 5f, new Color(0.62f, 0.45f, 0.47f), new Color(0.88f, 0.82f, 0.78f));
        for (int k = -1; k <= 1; k += 2)
        {
            Strip(s, k * 5f, 1.1f, 3.4f, new Color(1f, 0.82f, 0.76f), 2.8f, Brass);
            // Spotlights on a rail.
            s.Use(Skin.Metal, Black, 0.5f).Box(k * 5f - 3.6f, k * 5f + 3.6f, Ceiling - 0.03f, Ceiling, 2.78f, 2.82f, 0.004f);
            for (int i = 0; i < 5; i++)
            {
                s.Push(new Vector3(k * 5f - 3.2f + i * 1.6f, Ceiling - 0.03f, 2.8f), new Vector3(28f, i * 50f, 0));
                s.Use(Skin.Metal, Black, 0.55f).Rod(new Vector3(0, -0.24f, 0), 0.05f, 0.2f, 12);
                s.Lamp(new Color(1f, 0.85f, 0.72f), 8f).Rod(new Vector3(0, -0.246f, 0), 0.04f, 0.01f, 12);
                s.Pop();
            }
            // Counter with folded shirts and a bag.
            s.Push(new Vector3(k * 5.2f, 0, 1.15f));
            s.Use(Skin.Plaster, new Color(0.9f, 0.86f, 0.83f), 0.65f).Box(-1.57f, 1.57f, 0.08f, 1.22f, -0.23f, 0.23f, 0.01f);
            s.Use(Skin.Metal, Brass, 0.62f).Box(-1.55f, 1.55f, 0f, 0.08f, -0.21f, 0.21f, 0.006f);
            for (int i = 0; i < 17; i++) for (int f = -1; f <= 1; f += 2) s.Bar(new Vector3(-1.52f + i * 0.19f, 0.1f, f * 0.232f), new Vector3(-1.52f + i * 0.19f, 1.2f, f * 0.232f), 0.012f, 7);
            s.Use(Skin.Marble, White, 0.66f).Box(-1.6f, 1.6f, 1.22f, 1.3f, -0.25f, 0.25f, 0.015f);
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++) s.Use(Skin.Cloth, new[] { Make.PlayerColors[0], Cream, Make.PlayerColors[1] }[(i + j) % 3], 0.4f).Box(-1.35f + i * 0.42f, -1.03f + i * 0.42f, 1.3f + j * 0.022f, 1.32f + j * 0.022f, -0.17f, 0.15f, 0.008f);
            s.Pop();
            // Tall mirror in a brass frame.
            s.Push(new Vector3(k * 5.2f, 0, -2.3f));
            s.Use(Skin.Wood, Walnut, 0.6f).Box(-1.18f, 1.18f, 0f, 2.38f, -0.1f, 0.06f, 0.01f);
            s.Use(Skin.Metal, Brass, 0.65f);
            Frame(s, -1.2f, 1.2f, 0f, 2.4f, 0.04f, 0.12f, 0.1f, 0.02f);
            s.Use(Skin.Metal, new Color(0.86f, 0.88f, 0.9f), 0.95f).Box(-1.1f, 1.1f, 0.1f, 2.3f, 0.05f, 0.09f, 0f);
            s.Pop();
        }
        // Mirror ball that somebody left running.
        s.Use(Skin.Metal, Steel, 0.6f).Bar(new Vector3(0, 3.4f, 2f), new Vector3(0, Ceiling, 2f), 0.012f, 8);
        for (int row = 0; row < 11; row++)
        {
            float t0 = (row / 11f - 0.5f) * Mathf.PI, t1 = ((row + 0.9f) / 11f - 0.5f) * Mathf.PI, tm = (t0 + t1) / 2f;
            int tiles = Mathf.Max(5, Mathf.RoundToInt(24f * Mathf.Cos(tm)));
            for (int i = 0; i < tiles; i++)
            {
                float a = i * 2f * Mathf.PI / tiles, b = (i + 0.9f) * 2f * Mathf.PI / tiles;
                Vector3 P(float t, float w) => new Vector3(Mathf.Cos(t) * Mathf.Cos(w), Mathf.Sin(t), Mathf.Cos(t) * Mathf.Sin(w)) * 0.27f + new Vector3(0, 3.2f, 2f);
                if ((row * 5 + i * 3) % 7 == 0) s.Lamp(Color.white, 5f, 4, (row * 13 + i * 7) % 10 * 0.17f); else s.Use(Skin.Metal, Steel, 0.9f);
                s.Face(P(t0, a), P(t0, b), P(t1, b), P(t1, a), P(tm, (a + b) / 2f) - new Vector3(0, 3.2f, 2f));
            }
        }
        Color[] poster = { new Color(0.93f, 0.85f, 0.78f), new Color(0.85f, 0.35f, 0.32f), new Color(0.2f, 0.22f, 0.3f), new Color(0.95f, 0.72f, 0.45f) };
        Picture(s, Brass, (u, v) => // a coat of arms for shoppers: overlapping discs
        {
            float a = new Vector2((u - 0.36f) * 1.47f, v - 0.52f).magnitude, b = new Vector2((u - 0.62f) * 1.47f, v - 0.46f).magnitude;
            return a < 0.3f && b < 0.3f ? poster[2] : a < 0.3f ? poster[1] : b < 0.3f ? poster[3] : v < 0.12f ? poster[2] : poster[0];
        });
    }

    static void Mannequin(Sculptor s, int player)
    {
        s.Use(Skin.Plaster, White, 0.7f).Lathe(36, 0f, 0f, 0.7f, 0f, 0.75f, 0.03f, 0.75f, 0.17f, 0.72f, 0.2f, 0f, 0.2f);
        s.Use(Skin.Metal, Brass, 0.65f).Lathe(36, 0.752f, 0.05f, 0.765f, 0.06f, 0.765f, 0.075f, 0.752f, 0.085f);
        s.Lamp(new Color(1f, 0.85f, 0.7f), 2.2f).Lathe(36, 0.62f, 0.201f, 0.66f, 0.204f, 0.66f, 0.201f);
        s.Push(new Vector3(0, 0.2f, 0));
        FigureArt.Statue(s, Make.PlayerColors[player]);
        s.Pop();
    }

    static void Fan(Sculptor s)
    {
        s.Use(Skin.Metal, Brass, 0.62f).Rod(new Vector3(0, 0.05f, 0), 0.02f, 0.22f, 10).Lathe(20, 0f, -0.07f, 0.06f, -0.06f, 0.13f, -0.03f, 0.15f, 0.03f, 0.1f, 0.08f, 0f, 0.09f);
        for (int i = 0; i < 4; i++)
        {
            s.Push(Vector3.zero, new Vector3(0, i * 90f, 0));
            s.Use(Skin.Metal, Brass, 0.62f).Box(-0.02f, 0.02f, -0.005f, 0.005f, 0.1f, 0.32f, 0.002f);
            s.Use(Skin.Wood, Walnut, 0.6f).Push(Vector3.zero, new Vector3(0, 0, 10f)).Loft(8, new Ring(0, 0, 0.26f, 0.06f, 0.006f, 0.6f), new Ring(0, 0, 0.45f, 0.085f, 0.008f, 0.6f), new Ring(0, 0, 1.1f, 0.1f, 0.008f, 0.6f), new Ring(0, 0, 1.28f, 0.075f, 0.006f, 0.4f)).Pop();
            s.Pop();
        }
    }

    // ---------------------------------------------------------------- the rifle. Barrel along +Z; see SniperShowdown for where the hands go.

    static readonly Vector3 AlongZ = new Vector3(90f, 0f, 0f);

    static void Rifle(Sculptor s, Color c)
    {
        var steel = new Color(0.2f, 0.205f, 0.22f);
        s.Push(new Vector3(0, 0.045f, 0), AlongZ); // everything turned about the barrel's line
        s.Use(Skin.Metal, steel, 0.62f);
        s.Lathe(20, 0.026f, 0.2f, 0.027f, 0.26f, 0.0215f, 0.34f, 0.0185f, 0.98f, 0f, 0.98f);
        s.Lathe(20, 0.0185f, 0.955f, 0.029f, 0.965f, 0.03f, 0.985f, 0.024f, 0.995f, 0.024f, 1.005f, 0.031f, 1.01f, 0.031f, 1.03f, 0.024f, 1.035f, 0.024f, 1.045f, 0.031f, 1.05f, 0.031f, 1.07f, 0.024f, 1.075f, 0.024f, 1.085f, 0.028f, 1.09f, 0.026f, 1.105f, 0.012f, 1.107f, 0.011f, 1.05f);
        s.Pop();
        s.Use(Skin.Plain, new Color(0.02f, 0.02f, 0.02f), 0.2f).Push(new Vector3(0, 0.045f, 1.06f), AlongZ).Rod(Vector3.zero, 0.0115f, 0.002f, 12).Pop();
        s.Use(Skin.Metal, steel, 0.55f);
        for (int i = 0; i < 6; i++) // flutes
        {
            float a = i * 60f * Mathf.Deg2Rad;
            var o = new Vector3(Mathf.Cos(a) * 0.018f, 0.045f + Mathf.Sin(a) * 0.018f, 0);
            s.Bar(o + Vector3.forward * 0.42f, o + Vector3.forward * 0.9f, 0.0042f, 6, 0.0036f);
        }

        // Receiver, rail, magazine.
        s.Loft(16, new Ring(0, 0.042f, -0.17f, 0.02f, 0.022f, 0.4f), new Ring(0, 0.042f, -0.15f, 0.028f, 0.03f, 0.4f), new Ring(0, 0.042f, 0.23f, 0.03f, 0.031f, 0.4f), new Ring(0, 0.043f, 0.25f, 0.026f, 0.027f, 0.2f));
        s.Use(Skin.Plain, new Color(0.03f, 0.03f, 0.03f), 0.5f).Box(0.018f, 0.0305f, 0.036f, 0.062f, -0.02f, 0.1f, 0.003f); // where spent cases come out
        s.Use(Skin.Metal, Brass, 0.65f).Bar(new Vector3(0.02f, 0.048f, 0f), new Vector3(0.02f, 0.048f, 0.075f), 0.0085f, 10);
        s.Use(Skin.Metal, steel, 0.5f).Box(-0.0105f, 0.0105f, 0.07f, 0.082f, -0.13f, 0.27f, 0.002f);
        for (int i = 0; i < 20; i++) s.Box(-0.0115f, 0.0115f, 0.08f, 0.0855f, -0.128f + i * 0.02f, -0.117f + i * 0.02f, 0.0015f);
        s.Use(Skin.Plain, new Color(0.12f, 0.12f, 0.13f), 0.5f).Push(new Vector3(0, -0.055f, 0.05f), new Vector3(-7f, 0, 0)).Box(-0.0165f, 0.0165f, -0.085f, 0.03f, -0.045f, 0.045f, 0.005f).Box(-0.0185f, 0.0185f, -0.095f, -0.082f, -0.05f, 0.05f, 0.004f).Pop();

        // Walnut stock: fore-end, grip and butt with a raised cheek.
        s.Use(Skin.Wood, new Color(0.47f, 0.28f, 0.15f), 0.68f);
        s.Loft(18, new Ring(0, 0.005f, 0.46f, 0.012f, 0.014f, 0.2f), new Ring(0, 0.003f, 0.452f, 0.024f, 0.026f, 0.3f), new Ring(0, 0f, 0.42f, 0.029f, 0.031f, 0.35f), new Ring(0, -0.004f, 0.28f, 0.034f, 0.034f, 0.35f), new Ring(0, -0.006f, 0.12f, 0.035f, 0.037f, 0.4f), new Ring(0, -0.006f, -0.06f, 0.034f, 0.036f, 0.4f),
               new Ring(0, -0.014f, -0.13f, 0.028f, 0.033f, 0.3f), new Ring(0, -0.022f, -0.2f, 0.024f, 0.032f, 0.2f), new Ring(0, -0.034f, -0.28f, 0.025f, 0.047f, 0.25f), new Ring(0, -0.045f, -0.4f, 0.025f, 0.062f, 0.3f), new Ring(0, -0.05f, -0.47f, 0.024f, 0.066f, 0.35f));
        s.Loft(14, new Ring(0, -0.02f, -0.12f, 0.02f, 0.012f), new Ring(0, -0.055f, -0.125f, 0.022f, 0.026f, 0.2f), new Ring(0, -0.1f, -0.15f, 0.021f, 0.026f, 0.2f), new Ring(0, -0.14f, -0.175f, 0.02f, 0.024f, 0.2f), new Ring(0, -0.146f, -0.18f, 0.012f, 0.014f));
        s.Use(Skin.Leather, Black, 0.5f).Loft(14, new Ring(0, 0.012f, -0.27f, 0.02f, 0.012f, 0.2f), new Ring(0, 0.014f, -0.29f, 0.027f, 0.02f, 0.3f), new Ring(0, 0.01f, -0.4f, 0.027f, 0.022f, 0.3f), new Ring(0, 0.004f, -0.42f, 0.02f, 0.014f, 0.2f)).Box(-0.025f, 0.025f, -0.118f, 0.018f, -0.49f, -0.468f, 0.008f);
        s.Use(Skin.Metal, steel, 0.6f).Tube(0.0045f, 7, new Vector3(0, -0.04f, 0.005f), new Vector3(0, -0.068f, -0.005f), new Vector3(0, -0.074f, -0.045f), new Vector3(0, -0.066f, -0.09f), new Vector3(0, -0.045f, -0.1f)).Tube(0.0035f, 6, new Vector3(0, -0.035f, -0.045f), new Vector3(0, -0.052f, -0.042f), new Vector3(0, -0.064f, -0.03f));

        // Folded bipod under the fore-end.
        s.Use(Skin.Metal, steel, 0.55f).Box(-0.022f, 0.022f, -0.052f, -0.032f, 0.385f, 0.425f, 0.004f);
        for (int k = -1; k <= 1; k += 2) s.Bar(new Vector3(k * 0.02f, -0.046f, 0.41f), new Vector3(k * 0.024f, -0.046f, 0.2f), 0.007f, 8).Bar(new Vector3(k * 0.024f, -0.046f, 0.2f), new Vector3(k * 0.024f, -0.046f, 0.17f), 0.01f, 8);

        // Scope: rings, turrets, lenses.
        s.Push(new Vector3(0, 0.13f, 0), AlongZ);
        s.Use(Skin.Metal, new Color(0.17f, 0.175f, 0.19f), 0.6f);
        s.Lathe(24, 0.022f, -0.092f, 0.0245f, -0.095f, 0.0255f, -0.09f, 0.0255f, -0.05f, 0.023f, -0.04f, 0.0225f, -0.015f, 0.0155f, 0.005f, 0.0155f, 0.155f, 0.0165f, 0.165f, 0.0285f, 0.215f, 0.0285f, 0.285f, 0.027f, 0.29f, 0.025f, 0.288f, 0.025f, 0.27f);
        s.Lathe(24, 0.0262f, -0.082f, 0.0275f, -0.08f, 0.0275f, -0.06f, 0.0262f, -0.058f);
        s.Use(Skin.Plain, new Color(0.03f, 0.02f, 0.05f), 1f).Rod(new Vector3(0, -0.088f, 0), 0.023f, 0.004f, 18).Rod(new Vector3(0, 0.268f, 0), 0.0255f, 0.004f, 18);
        s.Pop();
        s.Use(Skin.Metal, new Color(0.17f, 0.175f, 0.19f), 0.6f).Rod(new Vector3(0, 0.14f, 0.08f), 0.0135f, 0.028f, 16).Push(new Vector3(0.01f, 0.13f, 0.08f), new Vector3(0, 0, -90f)).Rod(Vector3.zero, 0.0135f, 0.028f, 16).Pop().Ball(new Vector3(0, 0.13f, 0.08f), new Vector3(0.02f, 0.02f, 0.026f), 14);
        foreach (float z in new[] { 0.028f, 0.135f })
        {
            s.Push(new Vector3(0, 0.13f, z), AlongZ).Lathe(20, 0.0155f, 0f, 0.0195f, 0f, 0.0195f, 0.02f, 0.0155f, 0.02f).Pop();
            s.Box(-0.011f, 0.011f, 0.084f, 0.115f, z, z + 0.02f, 0.003f).Box(-0.02f, -0.012f, 0.085f, 0.1f, z + 0.004f, z + 0.016f, 0.002f);
        }

        // The player's colour: a band of paint and a thin light.
        for (int k = -1; k <= 1; k += 2)
        {
            s.Lamp(c, 2.4f).Box(k * 0.0305f, k * 0.0325f, 0.036f, 0.043f, 0.1f, 0.225f, 0.001f);
            s.Use(Skin.Plain, c, 0.75f).Box(k * 0.0252f, k * 0.0262f, -0.06f, -0.028f, -0.44f, -0.32f, 0.0008f);
        }
        s.Use(Skin.Plain, c, 0.7f).Push(new Vector3(0, 0.045f, 0.5f), AlongZ).Lathe(18, 0.0205f, 0f, 0.0215f, 0.002f, 0.021f, 0.035f, 0.02f, 0.037f).Pop();
    }

    static void RifleBolt(Sculptor s)
    {
        s.Use(Skin.Metal, Steel, 0.72f).Bar(new Vector3(-0.03f, -0.002f, -0.09f), new Vector3(-0.03f, -0.002f, 0.06f), 0.0145f, 14);
        s.Bar(new Vector3(-0.03f, -0.002f, -0.12f), new Vector3(-0.03f, -0.002f, -0.09f), 0.011f, 12).Tube(0.0055f, 8, new Vector3(-0.026f, -0.002f, 0f), new Vector3(0f, -0.004f, -0.002f), new Vector3(0.022f, -0.014f, -0.008f), new Vector3(0.038f, -0.032f, -0.014f));
        s.Use(Skin.Plain, Black, 0.75f).Ball(new Vector3(0.042f, -0.038f, -0.016f), 0.0145f, 14);
    }

    /// <summary>Gloves and sleeves that only the player holding the rifle sees.</summary>
    static void RifleHands(Sculptor s, Color c)
    {
        var sleeve = Make.Shade(c, 0.8f);
        // Right hand round the grip, finger along the trigger.
        s.Use(Skin.Leather, Black, 0.52f);
        s.Loft(12, new[] { new Ring(0.03f, -0.13f, -0.235f, 0.034f, 0.03f, 0.3f), new Ring(0.03f, -0.105f, -0.19f, 0.038f, 0.036f, 0.3f), new Ring(0.026f, -0.085f, -0.155f, 0.036f, 0.04f, 0.4f), new Ring(0.018f, -0.07f, -0.12f, 0.024f, 0.03f, 0.3f) });
        for (int i = 0; i < 3; i++) s.Loft(8, new Ring(0.04f, -0.075f - i * 0.024f, -0.13f - i * 0.012f, 0.012f, 0.012f), new Ring(0.036f, -0.078f - i * 0.024f, -0.1f - i * 0.013f, 0.0125f, 0.0125f), new Ring(0.012f, -0.08f - i * 0.024f, -0.086f - i * 0.013f, 0.012f, 0.012f), new Ring(-0.016f, -0.08f - i * 0.024f, -0.094f - i * 0.013f, 0.011f, 0.011f), new Ring(-0.026f, -0.08f - i * 0.024f, -0.112f - i * 0.013f, 0.009f, 0.009f));
        s.Loft(8, new Ring(0.04f, -0.055f, -0.135f, 0.012f, 0.012f), new Ring(0.038f, -0.048f, -0.09f, 0.011f, 0.011f), new Ring(0.03f, -0.047f, -0.045f, 0.0095f, 0.0095f), new Ring(0.012f, -0.05f, -0.03f, 0.008f, 0.008f));
        s.Loft(8, new Ring(0.012f, -0.045f, -0.17f, 0.014f, 0.014f), new Ring(-0.014f, -0.03f, -0.16f, 0.0125f, 0.0125f), new Ring(-0.03f, -0.035f, -0.135f, 0.011f, 0.011f), new Ring(-0.032f, -0.045f, -0.115f, 0.008f, 0.008f));
        s.Use(Skin.Leather, new Color(0.17f, 0.17f, 0.18f), 0.5f).Loft(14, new Ring(0.03f, -0.128f, -0.228f, 0.04f, 0.036f), new Ring(0.033f, -0.145f, -0.262f, 0.043f, 0.039f));
        s.Use(Skin.Cloth, sleeve).Loft(16, new Ring(0.032f, -0.138f, -0.25f, 0.041f, 0.038f), new Ring(0.034f, -0.146f, -0.27f, 0.05f, 0.046f), new Ring(0.05f, -0.2f, -0.4f, 0.058f, 0.054f), new Ring(0.08f, -0.29f, -0.6f, 0.07f, 0.066f));

        // Left hand under the fore-end, fingers up the far side, thumb on this one.
        s.Use(Skin.Leather, Black, 0.52f);
        s.Loft(12, new Ring(-0.062f, -0.1f, 0.205f, 0.032f, 0.03f, 0.3f), new Ring(-0.045f, -0.078f, 0.235f, 0.036f, 0.032f, 0.3f), new Ring(-0.022f, -0.06f, 0.27f, 0.04f, 0.026f, 0.4f), new Ring(0.006f, -0.052f, 0.3f, 0.036f, 0.02f, 0.4f), new Ring(0.02f, -0.046f, 0.318f, 0.02f, 0.013f, 0.2f));
        for (int i = 0; i < 4; i++) s.Loft(8, new Ring(0f, -0.054f, 0.255f + i * 0.025f, 0.0125f, 0.0125f), new Ring(0.03f, -0.042f, 0.262f + i * 0.026f, 0.0125f, 0.0125f), new Ring(0.045f, -0.014f, 0.266f + i * 0.026f, 0.0115f, 0.0115f), new Ring(0.04f, 0.014f, 0.268f + i * 0.026f, 0.0095f, 0.0095f));
        s.Loft(8, new Ring(-0.05f, -0.07f, 0.245f, 0.016f, 0.016f), new Ring(-0.052f, -0.035f, 0.265f, 0.014f, 0.014f), new Ring(-0.043f, -0.002f, 0.29f, 0.0125f, 0.0125f), new Ring(-0.036f, 0.018f, 0.312f, 0.0095f, 0.0095f));
        s.Use(Skin.Leather, new Color(0.17f, 0.17f, 0.18f), 0.5f).Loft(14, new Ring(-0.06f, -0.098f, 0.21f, 0.037f, 0.035f), new Ring(-0.078f, -0.122f, 0.178f, 0.041f, 0.038f));
        s.Use(Skin.Cloth, sleeve).Loft(16, new Ring(-0.072f, -0.114f, 0.188f, 0.038f, 0.036f), new Ring(-0.084f, -0.13f, 0.166f, 0.048f, 0.045f), new Ring(-0.16f, -0.215f, 0.03f, 0.057f, 0.053f), new Ring(-0.27f, -0.33f, -0.16f, 0.068f, 0.064f));
        s.Use(Skin.Cloth, Make.Shade(c, 0.34f)).Loft(16, new Ring(-0.112f, -0.162f, 0.115f, 0.0535f, 0.05f), new Ring(-0.13f, -0.182f, 0.082f, 0.0555f, 0.052f));
    }

    /// <summary>Sun on the scope lens, as the rival sees it.</summary>
    static void Glint(Sculptor s)
    {
        s.Puff(Vector3.zero, 0.62f, 0.62f, new Color(1f, 0.93f, 0.75f, 1f), 2, 1.6f);
        s.Puff(Vector3.zero, 0.75f, 0.75f, new Color(1f, 0.97f, 0.88f, 1f), 1, 1.1f, 0.3f);
        s.Puff(Vector3.zero, 1.3f, 0.028f, new Color(1f, 0.95f, 0.8f, 1f), 2, 5f);
        s.Puff(Vector3.zero, 0.028f, 0.8f, new Color(1f, 0.95f, 0.8f, 1f), 2, 5f);
    }
}
