using UnityEngine;
using static ArtParts;
using Ring = Sculptor.Ring;

/// <summary>The weapons, workshops and people of Castle Siege, in the parts that move on their own. Everything faces +X.</summary>
public static partial class SiegeArt
{
    /// <summary>Parts that turn do so round their own origin. Which part goes where is up to SiegeView.</summary>
    public enum EnginePart
    {
        Throne, King,
        Screen,
        BallistaStand, BallistaStock, BallistaDrawn, BallistaSlack,
        CatapultFrame, CatapultArm, CatapultStone,
        Carriage, Barrel,
        FireFrame, FireArm, FirePot,
        OilFrame, Cauldron,
        MintPress, MintWheel,
        Workshop,
        FlagPole, Flag, Rubble,
    }

    public enum ManPart { Swords, Leg, SwordArm, ShieldArm, Sapper, RamShed, RamLog, RamWheel, Archer, Bow, Crew, Hammer }

    public static int Of(EnginePart part, int side) => (int)part | side << 5;
    public static int Of(ManPart part, int side) => (int)part | side << 5;

    static void Part(Sculptor s, EnginePart part, Color c, int side)
    {
        switch (part)
        {
            case EnginePart.Throne: Throne(s, c, side); break;
            case EnginePart.King: King(s, c); break;
            case EnginePart.Screen: Screen(s, c); break;
            case EnginePart.BallistaStand: BallistaStand(s, c); break;
            case EnginePart.BallistaStock: BallistaStock(s); break;
            case EnginePart.BallistaDrawn: BowString(s, true); break;
            case EnginePart.BallistaSlack: BowString(s, false); break;
            case EnginePart.CatapultFrame: Mangonel(s, c, false); break;
            case EnginePart.CatapultArm: Arm(s, false); break;
            case EnginePart.CatapultStone: Shot(s, Siege.Sim.Shot.Boulder); break;
            case EnginePart.Carriage: Carriage(s, c); break;
            case EnginePart.Barrel: Barrel(s); break;
            case EnginePart.FireFrame: Mangonel(s, c, true); break;
            case EnginePart.FireArm: Arm(s, true); break;
            case EnginePart.FirePot: Shot(s, Siege.Sim.Shot.Pot); break;
            case EnginePart.OilFrame: OilFrame(s, c); break;
            case EnginePart.Cauldron: Cauldron(s); break;
            case EnginePart.MintPress: Mint(s, c); break;
            case EnginePart.MintWheel: MintWheel(s); break;
            case EnginePart.Workshop: Workshop(s, c); break;
            case EnginePart.FlagPole:
                s.Use(Skin.Wood, Oak).Rod(Vector3.zero, 0.055f, 2.6f, 8, 0.04f);
                s.Use(Skin.Metal, Gold, 0.7f).Ball(new Vector3(0, 2.66f, 0), 0.1f, 10);
                break;
            case EnginePart.Flag: // streams along +X from its pole
                ArcheryArt.Flag(s, Vector3.zero, 1.9f, 0.85f, c);
                break;
            default: // a heap where a castle came down
                for (int i = 0; i < 16; i++)
                {
                    float a = Rand(0f, 6.28f), r = Rand(0f, 0.8f), k = Rand(0.14f, 0.34f) * (1.1f - r * 0.6f);
                    s.Use(Skin.Rock, Make.Shade(Ashlar, Shades(0.15f) * 0.85f)).Push(new Vector3(Mathf.Cos(a) * r, k * 0.4f + (0.8f - r) * 0.35f, Mathf.Sin(a) * r), new Vector3(Rand(0, 90), Rand(0, 90), Rand(0, 90))).Block(Vector3.zero, new Vector3(k * 1.5f, k, k * 1.2f), 0.05f).Pop();
                }
                break;
        }
    }

    // ---------------------------------------------------------------- his Majesty

    static void Throne(Sculptor s, Color c, int side)
    {
        s.Use(Skin.Plaster, Pale, 0.5f).Box(-1.05f, 1.05f, 0f, 0.14f, -0.8f, 0.8f, 0.03f).Box(-0.8f, 0.8f, 0.14f, 0.27f, -0.62f, 0.62f, 0.03f);
        s.Use(Skin.Canvas, c, 0.4f).Box(-0.45f, 0.86f, 0.262f, 0.285f, -0.36f, 0.36f, 0.005f).Box(0.79f, 0.83f, 0.14f, 0.28f, -0.36f, 0.36f, 0.005f).Box(0.8f, 1.09f, 0.132f, 0.155f, -0.36f, 0.36f, 0.005f);
        // The seat, side on, with a high carved back.
        s.Use(Skin.Wood, new Color(0.45f, 0.26f, 0.15f), 0.6f).Box(-0.62f, -0.5f, 0.27f, 2.1f, -0.42f, 0.42f, 0.03f).Box(-0.55f, 0.18f, 0.62f, 0.74f, -0.42f, 0.42f, 0.03f);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Box(0.06f, 0.17f, 0.27f, 0.64f, k * 0.4f - 0.05f, k * 0.4f + 0.05f, 0.02f).Box(-0.55f, 0.22f, 1.0f, 1.08f, k * 0.42f - 0.06f, k * 0.42f + 0.06f, 0.025f).Box(0.08f, 0.17f, 0.7f, 1.02f, k * 0.42f - 0.045f, k * 0.42f + 0.045f, 0.02f);
            s.Use(Skin.Metal, Gold, 0.75f).Ball(new Vector3(0.2f, 1.06f, k * 0.42f), 0.075f, 10).Ball(new Vector3(-0.56f, 2.2f, k * 0.38f), 0.1f, 10);
            s.Use(Skin.Wood, new Color(0.45f, 0.26f, 0.15f), 0.6f);
        }
        s.Use(Skin.Metal, Gold, 0.75f).Box(-0.66f, -0.46f, 2.06f, 2.13f, -0.46f, 0.46f, 0.02f);
        s.Use(Skin.Cloth, c, 0.45f).Box(-0.5f, -0.46f, 0.8f, 1.95f, -0.33f, 0.33f, 0.015f).Box(-0.48f, 0.12f, 0.73f, 0.8f, -0.34f, 0.34f, 0.03f);
        // Two tall candlesticks.
        for (int k = -1; k <= 1; k += 2)
        {
            s.Push(new Vector3(0.72f + 0.1f * k, 0.14f, k * 0.62f));
            s.Use(Skin.Metal, Gold, 0.7f).Lathe(10, 0f, 0f, 0.14f, 0f, 0.13f, 0.04f, 0.03f, 0.1f, 0.025f, 0.95f, 0.1f, 1f, 0.1f, 1.03f, 0f, 1.03f);
            s.Use(Skin.Plain, Linen, 0.5f).Rod(new Vector3(0, 1.03f, 0), 0.035f, 0.2f, 8);
            s.Puff(new Vector3(0, 1.33f, 0), 0.07f, 0.14f, Color.white, 3, 1f, k);
            s.Puff(new Vector3(0, 1.3f, 0), 0.4f, 0.4f, new Color(1f, 0.6f, 0.25f), 2, 0.4f);
            s.Pop();
        }
    }

    static void King(Sculptor s, Color c)
    {
        var robe = Make.Shade(c, 0.95f);
        // Seated: a wide robe with a fur hem, boots out in front.
        s.Use(Skin.Cloth, robe, 0.4f).Loft(12, new Ring(-0.14f, 0.78f, 0, 0.3f, 0.34f), new Ring(-0.12f, 1.02f, 0, 0.3f, 0.32f), new Ring(-0.13f, 1.28f, 0, 0.24f, 0.3f), new Ring(-0.12f, 1.44f, 0, 0.12f, 0.15f));
        s.Loft(10, new Ring(-0.1f, 0.88f, 0, 0.2f, 0.32f), new Ring(0.18f, 0.9f, 0, 0.17f, 0.32f), new Ring(0.36f, 0.78f, 0, 0.15f, 0.33f), new Ring(0.4f, 0.42f, 0, 0.17f, 0.36f));
        s.Use(Skin.Cloth, Linen, 0.3f).Loft(10, new Ring(0.4f, 0.45f, 0, 0.2f, 0.39f), new Ring(0.405f, 0.33f, 0, 0.2f, 0.39f));
        for (int k = -1; k <= 1; k += 2)
        {
            s.Use(Skin.Leather, Hide).Ball(new Vector3(0.52f, 0.33f, k * 0.16f), new Vector3(0.17f, 0.075f, 0.085f), 10);
            s.Use(Skin.Cloth, robe, 0.4f).Loft(8, new Ring(new Vector3(-0.12f, 1.34f, k * 0.27f), 0.11f), new Ring(new Vector3(-0.02f, 1.12f, k * 0.4f), 0.1f), new Ring(new Vector3(0.18f, 1.14f, k * 0.42f), 0.085f));
            s.Use(Skin.Cloth, Linen, 0.3f).Ball(new Vector3(0.2f, 1.14f, k * 0.42f), new Vector3(0.05f, 0.105f, 0.105f), 8);
            s.Use(Skin.Plain, Flesh, 0.4f).Ball(new Vector3(0.28f, 1.14f, k * 0.42f), 0.075f, 8);
        }
        s.Use(Skin.Cloth, Linen, 0.3f).Loft(12, new Ring(-0.13f, 1.3f, 0, 0.28f, 0.34f), new Ring(-0.12f, 1.4f, 0, 0.21f, 0.25f), new Ring(-0.12f, 1.47f, 0, 0.13f, 0.15f));
        // A big head: white beard, red nose, and the crown everyone is after.
        s.Use(Skin.Plain, Flesh, 0.45f).Ball(new Vector3(-0.08f, 1.66f, 0), new Vector3(0.2f, 0.22f, 0.2f), 14).Ball(new Vector3(0.14f, 1.65f, 0), new Vector3(0.055f, 0.05f, 0.05f), 8);
        s.Use(Skin.Cloth, new Color(0.93f, 0.92f, 0.9f), 0.3f).Loft(10, new Ring(0.0f, 1.66f, 0, 0.17f, 0.2f), new Ring(0.05f, 1.54f, 0, 0.165f, 0.19f), new Ring(0.08f, 1.42f, 0, 0.12f, 0.13f), new Ring(0.1f, 1.28f, 0, 0.03f, 0.03f));
        s.Ball(new Vector3(-0.14f, 1.68f, 0), new Vector3(0.18f, 0.2f, 0.215f), 12);
        s.Use(Skin.Plain, Hole, 0.6f);
        for (int k = -1; k <= 1; k += 2) s.Ball(new Vector3(0.09f, 1.72f, k * 0.09f), 0.025f, 6);
        s.Push(new Vector3(-0.09f, 1.78f, 0), new Vector3(0, 0, 4f));
        s.Use(Skin.Metal, Gold, 0.85f).Lathe(16, 0.19f, 0f, 0.215f, 0f, 0.225f, 0.12f, 0.2f, 0.12f, 0.19f, 0f);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            var p = new Vector3(Mathf.Cos(a) * 0.21f, 0.1f, Mathf.Sin(a) * 0.21f);
            s.Use(Skin.Metal, Gold, 0.85f).Bar(p, p * 1.12f + Vector3.up * 0.14f, 0.05f, 5, 0.012f).Ball(p * 1.12f + Vector3.up * 0.25f, 0.028f, 6);
            if (i % 2 == 0) s.Use(Skin.Plain, new Color(0.8f, 0.1f, 0.14f), 0.95f).Ball(new Vector3(Mathf.Cos(a + 0.39f) * 0.217f, 0.06f, Mathf.Sin(a + 0.39f) * 0.217f), 0.03f, 6);
        }
        s.Use(Skin.Cloth, robe, 0.5f).Ball(new Vector3(0, 0.1f, 0), new Vector3(0.17f, 0.14f, 0.17f), 10);
        s.Pop();
    }

    // ---------------------------------------------------------------- weapons

    /// <summary>What archers stand behind: a wattle screen, a barrel of arrows and a brazier.</summary>
    static void Screen(Sculptor s, Color c)
    {
        for (int k = 0; k < 7; k++)
        {
            float z = -0.95f + k * 0.317f;
            s.Use(Skin.Wood, Make.Shade(DarkOak, 1.2f)).Rod(new Vector3(1.12f, 0f, z), 0.04f, 1.02f, 6);
        }
        for (int i = 0; i < 8; i++)
            for (int k = 0; k < 6; k++)
            {
                float z = -0.95f + k * 0.317f, d = (i + k) % 2 == 0 ? 0.05f : -0.05f, y = 0.08f + i * 0.11f;
                s.Use(Skin.Wood, Make.Shade(Straw, Shades(0.12f) * 0.72f)).Loft(5, new Ring(new Vector3(1.12f, y, z - 0.02f), 0.042f), new Ring(new Vector3(1.12f + d, y, z + 0.16f), 0.048f), new Ring(new Vector3(1.12f, y, z + 0.34f), 0.042f));
            }
        s.Push(new Vector3(-0.95f, 0f, 0.1f), default, 0.72f);
        ArcheryArt.Barrel(s, Vector3.zero, 1);
        for (int i = 0; i < 9; i++)
        {
            s.Push(new Vector3(Rand(-0.18f, 0.18f), 1.25f, Rand(-0.18f, 0.18f)), new Vector3(Rand(-9f, 9f), Rand(0f, 90f), Rand(-9f, 9f)));
            s.Use(Skin.Wood, new Color(0.8f, 0.66f, 0.44f)).Rod(new Vector3(0, -0.3f, 0), 0.014f, 0.5f, 5);
            FigureArt.Feathers(s, i % 3 == 0 ? Linen : c, 0.06f, 0.2f);
            s.Pop();
        }
        s.Pop();
    }

    static void BallistaStand(Sculptor s, Color c)
    {
        s.Use(Skin.Wood, Oak);
        for (int k = -1; k <= 1; k += 2) s.Box(-1.05f, 0.85f, 0f, 0.16f, k * 0.5f - 0.09f, k * 0.5f + 0.09f, 0.025f);
        s.Box(-0.95f, -0.75f, 0.12f, 0.24f, -0.62f, 0.62f, 0.025f).Box(0.5f, 0.7f, 0.12f, 0.24f, -0.62f, 0.62f, 0.025f);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Use(Skin.Wood, Make.Shade(Oak, 0.95f)).Beam(new Vector3(-0.85f, 0.2f, k * 0.46f), new Vector3(0f, 1.2f, k * 0.2f), 0.14f, 0.13f, 0.02f).Beam(new Vector3(0.62f, 0.2f, k * 0.46f), new Vector3(0f, 1.2f, k * 0.2f), 0.14f, 0.13f, 0.02f);
            s.Use(Skin.Metal, Iron, 0.55f).Bar(new Vector3(0, 1.28f, k * 0.12f), new Vector3(0, 1.28f, k * 0.3f), 0.09f, 10);
        }
        s.Use(Skin.Wood, DarkOak).Box(-0.11f, 0.11f, 0.2f, 1.18f, -0.11f, 0.11f, 0.02f);
        s.Use(Skin.Metal, Iron, 0.5f).Rod(new Vector3(0, 1.1f, 0), 0.16f, 0.1f, 12);
        // Bolts lying ready.
        for (int i = 0; i < 3; i++) { s.Push(new Vector3(-0.1f, 0.3f, -0.28f + i * 0.24f), default, 0.62f); Shot(s, Siege.Sim.Shot.Bolt); s.Pop(); }
        s.Use(Skin.Canvas, c, 0.4f).Box(-0.3f, 0.3f, 0.5f, 0.92f, -0.36f, -0.345f, 0.004f);
    }

    /// <summary>Like a crossbow lying on its side, so the bow can be seen from where the camera is.</summary>
    static void BallistaStock(Sculptor s)
    {
        s.Use(Skin.Wood, Oak, 0.55f).Box(-1.15f, 1.05f, -0.1f, 0.07f, -0.1f, 0.1f, 0.025f);
        s.Use(Skin.Wood, DarkOak).Box(0.72f, 1.02f, -0.3f, 0.3f, -0.16f, 0.16f, 0.03f);
        s.Use(Skin.Metal, Iron, 0.55f).Box(0.7f, 1.04f, 0.27f, 0.35f, -0.18f, 0.18f, 0.015f).Box(0.7f, 1.04f, -0.35f, -0.27f, -0.18f, 0.18f, 0.015f).Box(0.02f, 0.1f, -0.13f, 0.1f, -0.12f, 0.12f, 0.01f);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Use(Skin.Cloth, new Color(0.72f, 0.58f, 0.36f), 0.3f).Rod(new Vector3(0.87f, k * 0.31f - 0.1f, 0f), 0.11f, 0.2f, 10);
            s.Use(Skin.Wood, new Color(0.68f, 0.42f, 0.2f), 0.75f).Loft(8, new Ring(new Vector3(0.87f, k * 0.28f, 0), 0.075f), new Ring(new Vector3(0.82f, k * 0.62f, 0), 0.065f), new Ring(new Vector3(0.62f, k * 0.95f, 0), 0.05f), new Ring(new Vector3(0.55f, k * 1.14f, 0), 0.034f));
            s.Use(Skin.Metal, Iron, 0.55f).Ball(new Vector3(0.55f, k * 1.13f, 0), 0.05f, 8);
        }
        // The winch.
        s.Use(Skin.Wood, DarkOak).Bar(new Vector3(-1.02f, -0.02f, -0.3f), new Vector3(-1.02f, -0.02f, 0.3f), 0.07f, 10);
        for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2f + 0.4f; s.Bar(new Vector3(-1.02f, -0.02f, k * 0.28f), new Vector3(-1.02f + Mathf.Cos(a) * 0.24f, -0.02f + Mathf.Sin(a) * 0.24f, k * 0.28f), 0.022f, 5); }
    }

    static void BowString(Sculptor s, bool drawn)
    {
        var nock = new Vector3(drawn ? -0.72f : 0.5f, 0.02f, 0f);
        s.Use(Skin.Cloth, Linen, 0.4f);
        for (int k = -1; k <= 1; k += 2) s.Bar(new Vector3(0.55f, k * 1.13f, 0), nock, 0.02f, 5, -1f, 0f);
        if (!drawn) return;
        s.Push(new Vector3(0.38f, 0.12f, 0));
        Shot(s, Siege.Sim.Shot.Bolt);
        s.Pop();
    }

    /// <summary>The frame of a catapult. The one for fire pots is iron-bound and has a brazier. The arm hangs at (-0.15, 0.62).</summary>
    static void Mangonel(Sculptor s, Color c, bool fire)
    {
        var wood = fire ? new Color(0.33f, 0.24f, 0.18f) : Oak;
        for (int k = -1; k <= 1; k += 2)
        {
            float z = k * 0.6f;
            s.Use(Skin.Wood, Make.Shade(wood, Shades(0.05f))).Box(-1.15f, 1.15f, 0.3f, 0.5f, z - 0.1f, z + 0.1f, 0.03f);
            s.Beam(new Vector3(0.42f, 0.42f, z), new Vector3(0.42f, 1.72f, z), 0.17f, 0.17f, 0.025f).Beam(new Vector3(-0.55f, 0.46f, z), new Vector3(0.36f, 1.5f, z), 0.13f, 0.13f, 0.02f).Beam(new Vector3(1.02f, 0.46f, z), new Vector3(0.46f, 1.3f, z), 0.12f, 0.12f, 0.02f);
            s.Use(Skin.Metal, Iron, 0.55f).Box(0.31f, 0.53f, 1.6f, 1.78f, z - 0.12f, z + 0.12f, 0.02f).Box(-1.18f, -1.02f, 0.28f, 0.52f, z - 0.12f, z + 0.12f, 0.02f).Box(1.02f, 1.18f, 0.28f, 0.52f, z - 0.12f, z + 0.12f, 0.02f);
            s.Rod(new Vector3(-0.15f, 0.45f, z - 0.02f), 0.17f, 0.34f, 12); // the drum of the twisted ropes
            for (int e = -1; e <= 1; e += 2)
            {
                s.Push(new Vector3(e * 0.82f, 0.3f, z + k * 0.2f), default, 0.62f);
                ArcheryArt.Wheel(s, Vector3.zero, k);
                s.Pop();
            }
        }
        s.Use(Skin.Leather, Hide, 0.45f).Bar(new Vector3(0.34f, 1.56f, -0.58f), new Vector3(0.34f, 1.56f, 0.58f), 0.12f, 12); // what the arm hits
        s.Use(Skin.Wood, Make.Shade(wood, 0.85f)).Box(-1.1f, -0.92f, 0.32f, 0.46f, -0.55f, 0.55f, 0.02f).Box(0.95f, 1.12f, 0.32f, 0.46f, -0.55f, 0.55f, 0.02f);
        s.Use(Skin.Cloth, new Color(0.72f, 0.58f, 0.36f), 0.3f).Bar(new Vector3(-0.15f, 0.62f, -0.52f), new Vector3(-0.15f, 0.62f, 0.52f), 0.12f, 12);
        s.Use(Skin.Canvas, c, 0.4f).Sheet(4, 6, (u, v) => new Vector3(0.6f + u * 0.42f - v * 0.04f, 1.18f - v * (0.55f + 0.12f * Mathf.Abs(u - 0.5f)) + (1f - u) * 0.16f, -0.72f), Vector3.back, null, (u, v) => new Vector4(0.03f * v, u * 3f, 0f, 2f));
        if (!fire)
        {
            for (int i = 0; i < 3; i++) { s.Push(new Vector3(0.95f - i * 0.09f, 0.62f + (i == 2 ? 0.28f : 0f), -0.2f + i * 0.24f), new Vector3(i * 40f, i * 80f, 0), 0.75f); Shot(s, Siege.Sim.Shot.Boulder); s.Pop(); }
            return;
        }
        s.Push(new Vector3(0.88f, 0.5f, 0.05f));
        s.Use(Skin.Metal, Iron, 0.5f).Lathe(10, 0.1f, 0f, 0.24f, 0.2f, 0.27f, 0.3f, 0.23f, 0.3f, 0.12f, 0.12f);
        s.Lamp(new Color(1f, 0.38f, 0.07f), 3f, 3, 0.4f).Ball(new Vector3(0, 0.24f, 0), new Vector3(0.19f, 0.08f, 0.19f), 10);
        s.Puff(new Vector3(0, 0.56f, 0), 0.24f, 0.4f, Color.white, 3, 1f, 0.7f);
        s.Puff(new Vector3(0, 0.45f, 0), 0.9f, 0.9f, new Color(1f, 0.5f, 0.16f), 2, 0.4f);
        s.Pop();
    }

    /// <summary>Stands straight up. The stone sits at (0, 1.86).</summary>
    static void Arm(Sculptor s, bool fire)
    {
        s.Use(Skin.Wood, fire ? new Color(0.38f, 0.27f, 0.19f) : Make.Shade(Oak, 1.08f), 0.55f).Loft(8, new Ring(0, -0.25f, 0, 0.085f, 0.11f, 0.6f), new Ring(0, 0.5f, 0, 0.085f, 0.1f, 0.6f), new Ring(0, 1.55f, 0, 0.06f, 0.075f, 0.6f));
        s.Use(Skin.Cloth, new Color(0.72f, 0.58f, 0.36f), 0.3f);
        foreach (float y in new[] { 0.35f, 0.9f, 1.4f }) s.Rod(new Vector3(0, y, 0), 0.115f, 0.1f, 8);
        // The spoon opens towards the back.
        s.Push(new Vector3(0.02f, 1.86f, 0), new Vector3(0, 0, 90f));
        s.Use(fire ? Skin.Metal : Skin.Wood, fire ? Iron : DarkOak, 0.5f).Lathe(14, 0f, -0.2f, 0.2f, -0.17f, 0.34f, -0.02f, 0.38f, 0.12f, 0.33f, 0.12f, 0.27f, 0f, 0.14f, -0.1f, 0f, -0.12f);
        s.Pop();
    }

    static void Carriage(Sculptor s, Color c)
    {
        for (int k = -1; k <= 1; k += 2)
        {
            s.Use(Skin.Wood, Make.Shade(Oak, Shades(0.05f))).Push(new Vector3(0, 0, k * 0.36f));
            s.Cutout(-0.09f, 0.09f, new Vector2(-1.2f, 0.18f), new Vector2(0.72f, 0.24f), new Vector2(0.72f, 0.62f), new Vector2(0.3f, 0.98f), new Vector2(-0.18f, 0.98f), new Vector2(-0.45f, 0.7f), new Vector2(-1.2f, 0.42f));
            s.Pop();
            s.Use(Skin.Metal, Iron, 0.55f).Box(-0.2f, 0.32f, 0.95f, 1.03f, k * 0.36f - 0.11f, k * 0.36f + 0.11f, 0.015f).Box(0.66f, 0.75f, 0.22f, 0.64f, k * 0.36f - 0.11f, k * 0.36f + 0.11f, 0.015f);
            for (int e = 0; e < 2; e++)
            {
                s.Push(new Vector3(e == 0 ? 0.38f : -0.78f, 0.34f, k * 0.58f), default, e == 0 ? 0.76f : 0.66f);
                ArcheryArt.Wheel(s, Vector3.zero, k);
                s.Pop();
            }
        }
        s.Use(Skin.Wood, DarkOak).Box(-0.95f, -0.75f, 0.26f, 0.4f, -0.34f, 0.34f, 0.02f).Box(0.3f, 0.5f, 0.28f, 0.46f, -0.34f, 0.34f, 0.02f);
        s.Use(Skin.Metal, Iron, 0.6f); // cannon balls, in a pile
        for (int i = 0; i < 4; i++) s.Ball(i < 3 ? new Vector3(-1.02f + (i % 2) * 0.24f, 0.56f, -0.24f + i * 0.2f) : new Vector3(-0.9f, 0.74f, -0.04f), 0.14f, 10);
        s.Use(Skin.Canvas, c, 0.4f).Box(-0.55f, 0.15f, 0.44f, 0.72f, -0.468f, -0.455f, 0.004f);
    }

    /// <summary>Lies along +X from its trunnions, the muzzle at 1.5.</summary>
    static void Barrel(Sculptor s)
    {
        s.Push(Vector3.zero, new Vector3(0, 0, -90f)); // up becomes forward
        s.Use(Skin.Metal, Bronze, 0.72f).Lathe(20, 0f, -0.96f, 0.05f, -0.93f, 0.07f, -0.87f, 0.045f, -0.8f, 0.2f, -0.76f, 0.3f, -0.66f, 0.3f, -0.58f, 0.27f, -0.56f, 0.265f, -0.2f, 0.29f, -0.18f, 0.29f, -0.1f, 0.25f, -0.08f, 0.2f, 0.9f, 0.23f, 0.92f, 0.23f, 1f, 0.2f, 1.02f, 0.2f, 1.28f, 0.27f, 1.36f, 0.28f, 1.46f, 0.23f, 1.5f, 0.14f, 1.5f);
        s.Use(Skin.Plain, Hole, 0.1f).Lathe(14, 0.145f, 1.495f, 0.13f, 1.2f, 0f, 1.2f);
        s.Use(Skin.Metal, Make.Shade(Bronze, 1.15f), 0.8f).Bar(new Vector3(0, 0, -0.44f), new Vector3(0, 0, 0.44f), 0.09f, 12);
        for (int k = -1; k <= 1; k += 2) s.Tube(0.03f, 6, new Vector3(-0.24f, 0.05f, k * 0.1f), new Vector3(-0.36f, 0.12f, k * 0.1f), new Vector3(-0.36f, 0.3f, k * 0.1f), new Vector3(-0.22f, 0.38f, k * 0.1f));
        s.Pop();
    }

    static void OilFrame(Sculptor s, Color c)
    {
        for (int k = -1; k <= 1; k += 2)
        {
            s.Use(Skin.Metal, Iron, 0.5f).Beam(new Vector3(0.05f, 0f, k * 0.72f), new Vector3(0.45f, 1.5f, k * 0.62f), 0.1f, 0.1f, 0.015f).Beam(new Vector3(0.95f, 0f, k * 0.72f), new Vector3(0.55f, 1.5f, k * 0.62f), 0.1f, 0.1f, 0.015f);
            s.Rod(new Vector3(0.5f, 1.4f, k * 0.62f), 0.1f, 0.16f, 8);
        }
        // A fire of logs underneath, and more to feed it.
        for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; s.Use(Skin.Bark, new Color(0.34f, 0.25f, 0.19f)).Bar(new Vector3(0.5f + Mathf.Cos(a) * 0.42f, 0.05f, Mathf.Sin(a) * 0.42f), new Vector3(0.5f, 0.26f, 0), 0.06f, 6, 0.045f); }
        s.Lamp(new Color(1f, 0.38f, 0.07f), 3f, 3, 0.2f).Ball(new Vector3(0.5f, 0.12f, 0), new Vector3(0.26f, 0.09f, 0.26f), 10);
        for (int i = 0; i < 3; i++) s.Puff(new Vector3(0.34f + i * 0.16f, 0.42f, -0.12f + i * 0.1f), 0.18f, 0.34f, Color.white, 3, 1f, i * 0.31f);
        s.Puff(new Vector3(0.5f, 0.45f, -0.2f), 1f, 0.9f, new Color(1f, 0.5f, 0.16f), 2, 0.4f);
        for (int i = 0; i < 6; i++) s.Use(Skin.Bark, Make.Shade(new Color(0.42f, 0.32f, 0.24f), Shades(0.1f))).Bar(new Vector3(-0.98f + (i % 3) * 0.2f + (i / 3) * 0.1f, 0.1f + (i / 3) * 0.17f, -0.5f), new Vector3(-0.98f + (i % 3) * 0.2f + (i / 3) * 0.1f, 0.1f + (i / 3) * 0.17f, 0.45f), 0.095f, 8);
        s.Use(Skin.Canvas, c, 0.4f).Box(0.3f, 0.7f, 0.86f, 1.3f, -0.74f, -0.73f, 0.004f);
    }

    /// <summary>Hangs from the origin and tips forward.</summary>
    static void Cauldron(Sculptor s)
    {
        s.Use(Skin.Metal, new Color(0.17f, 0.165f, 0.17f), 0.55f).Lathe(20, 0f, -0.62f, 0.2f, -0.6f, 0.4f, -0.44f, 0.5f, -0.18f, 0.47f, 0.06f, 0.56f, 0.12f, 0.56f, 0.17f, 0.46f, 0.17f, 0.42f, 0.04f);
        s.Use(Skin.Plain, new Color(0.13f, 0.08f, 0.03f), 1f).Lathe(20, 0.44f, 0.05f, 0f, 0.06f);
        for (int i = 0; i < 7; i++) s.Ball(new Vector3(Rand(-0.28f, 0.28f), 0.06f, Rand(-0.28f, 0.28f)), Rand(0.03f, 0.07f), 6);
        s.Use(Skin.Metal, Iron, 0.5f).Bar(new Vector3(0, 0, -0.64f), new Vector3(0, 0, -0.44f), 0.05f, 8).Bar(new Vector3(0, 0, 0.44f), new Vector3(0, 0, 0.64f), 0.05f, 8);
    }

    // ---------------------------------------------------------------- workshops

    static void Coins(Sculptor s, Vector3 at, float r, int n)
    {
        s.Use(Skin.Metal, Gold, 0.8f).Push(at).Lathe(12, r, 0f, r * 0.72f, r * 0.3f, r * 0.34f, r * 0.55f, 0f, r * 0.62f);
        for (int i = 0; i < n; i++)
        {
            float a = Rand(0f, 6.28f), d = Mathf.Sqrt(Rand(0f, 1f)) * r;
            s.Push(new Vector3(Mathf.Cos(a) * d, (1f - d / r) * r * 0.62f + 0.01f, Mathf.Sin(a) * d), new Vector3(Rand(-40f, 40f), 0, Rand(-40f, 40f)));
            s.Rod(Vector3.zero, 0.055f, 0.02f, 9);
            s.Pop();
        }
        s.Pop();
    }

    static void Mint(Sculptor s, Color c)
    {
        // A heavy screw press on a stone block.
        s.Use(Skin.Stone, DarkAshlar).Box(-0.42f, 0.42f, 0f, 0.5f, -0.42f, 0.42f, 0.04f);
        s.Use(Skin.Wood, DarkOak).Box(-0.46f, -0.28f, 0.5f, 1.62f, -0.16f, 0.16f, 0.03f).Box(0.28f, 0.46f, 0.5f, 1.62f, -0.16f, 0.16f, 0.03f).Box(-0.55f, 0.55f, 1.5f, 1.74f, -0.19f, 0.19f, 0.03f);
        s.Use(Skin.Metal, Iron, 0.55f).Box(-0.24f, 0.24f, 0.5f, 0.62f, -0.2f, 0.2f, 0.02f).Rod(new Vector3(0, 0.68f, 0), 0.07f, 1.35f, 10).Rod(new Vector3(0, 0.66f, 0), 0.15f, 0.12f, 12);
        for (int i = 0; i < 9; i++) s.Rod(new Vector3(0, 0.84f + i * 0.075f, 0), 0.085f, 0.03f, 10);
        s.Use(Skin.Metal, Gold, 0.8f).Rod(new Vector3(0, 0.62f, 0), 0.09f, 0.035f, 12);
        Coins(s, new Vector3(-0.92f, 0f, -0.3f), 0.42f, 34);
        Coins(s, new Vector3(0.62f, 0f, -0.62f), 0.26f, 16);
        // A chest that no longer shuts.
        s.Push(new Vector3(0.88f, 0f, 0.1f), new Vector3(0, 14f, 0));
        s.Use(Skin.Planks, new Color(0.5f, 0.3f, 0.17f)).Box(-0.36f, 0.36f, 0f, 0.42f, -0.26f, 0.26f, 0.02f);
        s.Use(Skin.Metal, Iron, 0.5f).Box(-0.38f, -0.28f, 0f, 0.44f, -0.28f, 0.28f, 0.01f).Box(0.28f, 0.38f, 0f, 0.44f, -0.28f, 0.28f, 0.01f);
        Coins(s, new Vector3(0, 0.38f, 0), 0.3f, 22);
        s.Push(new Vector3(0, 0.44f, 0.26f), new Vector3(-62f, 0, 0));
        s.Use(Skin.Planks, new Color(0.5f, 0.3f, 0.17f)).Box(-0.36f, 0.36f, -0.05f, 0.06f, -0.02f, 0.5f, 0.02f);
        s.Use(Skin.Metal, Iron, 0.5f).Box(-0.38f, -0.28f, -0.06f, 0.08f, -0.02f, 0.52f, 0.01f).Box(0.28f, 0.38f, -0.06f, 0.08f, -0.02f, 0.52f, 0.01f);
        s.Pop().Pop();
        s.Use(Skin.Canvas, c, 0.4f).Box(-0.3f, 0.3f, 0.12f, 0.4f, -0.44f, -0.425f, 0.004f);
    }

    /// <summary>The bar with weights that turns the screw. Spins round Y.</summary>
    static void MintWheel(Sculptor s)
    {
        s.Use(Skin.Metal, Iron, 0.6f).Bar(new Vector3(-0.8f, 0, 0), new Vector3(0.8f, 0, 0), 0.045f, 8).Rod(new Vector3(0, -0.08f, 0), 0.12f, 0.16f, 10);
        for (int k = -1; k <= 1; k += 2) s.Ball(new Vector3(k * 0.8f, 0, 0), 0.15f, 12);
    }

    static void Workshop(Sculptor s, Color c)
    {
        // A crane with a stone on its hook, a bench, and stone waiting to be cut.
        s.Use(Skin.Wood, Oak).Box(-1f, -0.84f, 0f, 2.05f, -0.08f, 0.08f, 0.025f).Beam(new Vector3(-0.92f, 1.95f, 0), new Vector3(0.25f, 2.28f, 0), 0.13f, 0.13f, 0.02f).Beam(new Vector3(-0.92f, 1.2f, 0), new Vector3(-0.3f, 2.06f, 0), 0.1f, 0.1f, 0.02f);
        s.Box(-1.2f, -0.6f, 0f, 0.1f, -0.4f, 0.4f, 0.02f);
        s.Use(Skin.Cloth, new Color(0.72f, 0.58f, 0.36f), 0.3f).Bar(new Vector3(0.2f, 2.22f, 0), new Vector3(0.2f, 1.45f, 0), 0.02f, 5, -1f, 0f).Bar(new Vector3(0.2f, 1.45f, 0), new Vector3(0.02f, 1.3f, 0), 0.018f, 5, -1f, 0f).Bar(new Vector3(0.2f, 1.45f, 0), new Vector3(0.38f, 1.3f, 0), 0.018f, 5, -1f, 0f);
        s.Use(Skin.Plaster, Pale, 0.4f).Box(0f, 0.4f, 1.04f, 1.3f, -0.16f, 0.16f, 0.03f);
        for (int i = 0; i < 6; i++) s.Use(Skin.Plaster, Make.Shade(Pale, Shades(0.08f) * 0.95f), 0.4f).Box(-0.5f + i % 3 * 0.46f + i / 3 * 0.2f, -0.08f + i % 3 * 0.46f + i / 3 * 0.2f, i / 3 * 0.27f, 0.25f + i / 3 * 0.27f, 0.2f, 0.62f, 0.03f);
        s.Use(Skin.Planks, Oak).Box(0.45f, 1.2f, 0.55f, 0.63f, -0.62f, -0.1f, 0.015f);
        s.Use(Skin.Wood, DarkOak);
        for (int i = 0; i < 4; i++) s.Box(0.5f + i % 2 * 0.58f, 0.58f + i % 2 * 0.58f, 0f, 0.56f, i < 2 ? -0.6f : -0.2f, i < 2 ? -0.52f : -0.12f, 0.01f);
        s.Use(Skin.Plaster, Make.Shade(Pale, 1.03f), 0.4f).Box(0.62f, 0.98f, 0.63f, 0.85f, -0.5f, -0.2f, 0.03f);
        s.Use(Skin.Canvas, c, 0.4f).Box(0.5f, 1.15f, 0.2f, 0.55f, -0.632f, -0.62f, 0.004f);
    }

    /// <summary>Where a side's troops come from.</summary>
    static void Tent(Sculptor s, Color c, int side)
    {
        s.Push(new Vector3(0, 0, 4.2f), new Vector3(0, 0f, 0));
        ArcheryArt.Pavilion(s, Vector3.zero, 2.3f, c);
        s.Pop();
        s.Use(Skin.Wood, Oak); // a rack of spears, and a campfire
        s.Box(2.6f, 2.7f, 0f, 1.1f, 2.6f, 2.7f, 0.01f).Box(3.9f, 4f, 0f, 1.1f, 2.6f, 2.7f, 0.01f).Box(2.6f, 4f, 0.95f, 1.03f, 2.61f, 2.69f, 0.01f);
        for (int i = 0; i < 5; i++)
        {
            s.Use(Skin.Wood, Oak).Bar(new Vector3(2.75f + i * 0.27f, 0f, 2.35f), new Vector3(2.8f + i * 0.27f, 2.1f, 2.68f), 0.022f, 5);
            s.Use(Skin.Metal, Steel, 0.7f).Bar(new Vector3(2.8f + i * 0.27f, 2.08f, 2.68f), new Vector3(2.81f + i * 0.27f, 2.36f, 2.72f), 0.045f, 5, 0.003f);
        }
        s.Push(new Vector3(-3.1f, 0.02f, 2.8f));
        for (int i = 0; i < 9; i++) { float a = i * 0.7f; s.Use(Skin.Rock, DarkAshlar).Ball(new Vector3(Mathf.Cos(a) * 0.55f, 0.05f, Mathf.Sin(a) * 0.55f), new Vector3(0.15f, 0.11f, 0.12f), 7); }
        for (int i = 0; i < 5; i++) { float a = i * 1.26f; s.Use(Skin.Bark, new Color(0.34f, 0.25f, 0.19f)).Bar(new Vector3(Mathf.Cos(a) * 0.4f, 0.04f, Mathf.Sin(a) * 0.4f), new Vector3(0, 0.42f, 0), 0.055f, 6, 0.04f); }
        s.Puff(new Vector3(0, 0.5f, 0), 0.28f, 0.5f, Color.white, 3, 1f, side * 0.4f);
        s.Puff(new Vector3(0, 0.45f, 0), 1.2f, 1.1f, new Color(1f, 0.5f, 0.16f), 2, 0.4f);
        s.Pop();
    }

    // ---------------------------------------------------------------- people: small, with big heads, so they read from far away

    /// <summary>The hips are 0.6 up, the shoulders 1.08.</summary>
    static void Body(Sculptor s, Color shirt, Color belt)
    {
        s.Use(Skin.Cloth, shirt, 0.35f).Loft(12, new Ring(0, 0.4f, 0, 0.2f, 0.25f), new Ring(0, 0.62f, 0, 0.17f, 0.22f), new Ring(0, 0.92f, 0, 0.19f, 0.25f), new Ring(0, 1.1f, 0, 0.14f, 0.2f), new Ring(0, 1.18f, 0, 0.07f, 0.09f));
        s.Use(Skin.Leather, belt).Loft(12, new Ring(0, 0.62f, 0, 0.185f, 0.235f), new Ring(0, 0.7f, 0, 0.185f, 0.235f));
        s.Use(Skin.Metal, Gold, 0.7f).Box(0.16f, 0.2f, 0.61f, 0.71f, -0.06f, 0.06f, 0.01f);
    }

    static void Head(Sculptor s)
    {
        s.Use(Skin.Plain, Flesh, 0.45f).Ball(new Vector3(0.01f, 1.36f, 0), new Vector3(0.185f, 0.2f, 0.18f), 14).Ball(new Vector3(0.2f, 1.34f, 0), 0.042f, 6);
        s.Use(Skin.Plain, Hole, 0.6f);
        for (int k = -1; k <= 1; k += 2) s.Ball(new Vector3(0.165f, 1.4f, k * 0.075f), new Vector3(0.02f, 0.032f, 0.022f), 6);
    }

    /// <summary>From the hip, at the origin.</summary>
    static void Leg(Sculptor s)
    {
        s.Use(Skin.Cloth, new Color(0.3f, 0.26f, 0.24f), 0.3f).Loft(8, new Ring(0, 0.02f, 0, 0.1f, 0.1f), new Ring(0.01f, -0.28f, 0, 0.075f, 0.08f), new Ring(0, -0.5f, 0, 0.06f, 0.065f));
        s.Use(Skin.Leather, DarkOak).Loft(8, new Ring(0, -0.3f, 0, 0.085f, 0.085f), new Ring(0, -0.54f, 0, 0.075f, 0.075f)).Ball(new Vector3(0.05f, -0.545f, 0), new Vector3(0.14f, 0.06f, 0.075f), 8);
    }

    static void Legs(Sculptor s)
    {
        for (int k = -1; k <= 1; k += 2) { s.Push(new Vector3(k * -0.05f, 0.6f, k * 0.11f), new Vector3(0, 0, k * 7f)); Leg(s); s.Pop(); }
    }

    /// <summary>An arm from the shoulder, at the origin, to a hand.</summary>
    static void ArmTo(Sculptor s, Color sleeve, Vector3 elbow, Vector3 hand)
    {
        s.Use(Skin.Cloth, sleeve, 0.35f).Loft(8, new Ring(Vector3.zero, 0.085f), new Ring(elbow, 0.07f), new Ring(hand, 0.055f));
        s.Use(Skin.Leather, Hide).Ball(hand, 0.072f, 8);
    }

    static void Man(Sculptor s, ManPart part, Color c, int side)
    {
        var mail = new Color(0.48f, 0.5f, 0.54f);
        switch (part)
        {
            case ManPart.Swords:
                Body(s, c, Hide);
                s.Use(Skin.Canvas, Linen, 0.4f).Box(0.185f, 0.2f, 0.74f, 1.04f, -0.035f, 0.035f, 0.004f).Box(0.185f, 0.2f, 0.88f, 0.95f, -0.12f, 0.12f, 0.004f);
                s.Use(Skin.Metal, mail, 0.45f).Loft(12, new Ring(0, 1.06f, 0, 0.18f, 0.24f), new Ring(0, 1.16f, 0, 0.14f, 0.17f), new Ring(-0.03f, 1.32f, 0, 0.19f, 0.195f), new Ring(-0.04f, 1.46f, 0, 0.18f, 0.195f));
                Head(s);
                s.Use(Skin.Metal, Steel, 0.75f).Lathe(16, 0.3f, 1.44f, 0.31f, 1.455f, 0.2f, 1.5f, 0.19f, 1.58f, 0.13f, 1.66f, 0f, 1.7f); // kettle hat
                break;
            case ManPart.Leg: Leg(s); break;
            case ManPart.SwordArm: // held forward; swings round the shoulder
                ArmTo(s, mail, new Vector3(0.16f, -0.16f, -0.05f), new Vector3(0.38f, -0.08f, -0.06f));
                s.Push(new Vector3(0.39f, -0.06f, -0.06f), new Vector3(0, 0, -28f));
                s.Use(Skin.Leather, Hide).Rod(new Vector3(0, -0.12f, 0), 0.026f, 0.22f, 6);
                s.Use(Skin.Metal, Gold, 0.7f).Ball(new Vector3(0, -0.14f, 0), 0.042f, 8).Box(-0.15f, 0.15f, 0.09f, 0.13f, -0.03f, 0.03f, 0.01f);
                s.Use(Skin.Metal, Steel, 0.85f).Cutout(-0.014f, 0.014f, new Vector2(-0.045f, 0.13f), new Vector2(0.045f, 0.13f), new Vector2(0.036f, 0.8f), new Vector2(0f, 0.94f), new Vector2(-0.036f, 0.8f));
                s.Pop();
                break;
            case ManPart.ShieldArm:
                ArmTo(s, mail, new Vector3(0.1f, -0.2f, 0.06f), new Vector3(0.3f, -0.14f, 0.06f));
                s.Push(new Vector3(0.35f, -0.1f, 0.05f), new Vector3(0, 90f, 0));
                FigureArt.Shield(s, c, 0.72f);
                s.Pop();
                break;
            case ManPart.Sapper: // carries a powder keg on the shoulder
                Body(s, Color.Lerp(c, Hide, 0.45f), DarkOak);
                Head(s);
                s.Use(Skin.Cloth, c, 0.4f).Loft(10, new Ring(-0.03f, 1.12f, 0, 0.2f, 0.21f), new Ring(-0.05f, 1.32f, 0, 0.185f, 0.2f), new Ring(-0.05f, 1.5f, 0, 0.17f, 0.19f), new Ring(-0.1f, 1.62f, 0, 0.05f, 0.06f));
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Push(new Vector3(0, 1.06f, k * 0.24f));
                    ArmTo(s, Color.Lerp(c, Hide, 0.45f), new Vector3(0.12f, 0.1f, k * 0.08f), new Vector3(0.1f, 0.46f, k * 0.04f));
                    s.Pop();
                }
                s.Push(new Vector3(-0.33f, 1.86f, 0), new Vector3(0, 0, -90f), 0.74f);
                ArcheryArt.Barrel(s, Vector3.zero, 2);
                s.Pop();
                s.Use(Skin.Cloth, Linen, 0.3f).Tube(0.018f, 5, new Vector3(-0.3f, 1.9f, 0), new Vector3(-0.44f, 1.98f, 0), new Vector3(-0.52f, 2.12f, 0));
                s.Lamp(new Color(1f, 0.7f, 0.3f), 5f, 3, 0.3f).Ball(new Vector3(-0.53f, 2.15f, 0), 0.035f, 6);
                s.Puff(new Vector3(-0.53f, 2.16f, 0), 0.3f, 0.3f, new Color(1f, 0.65f, 0.25f), 1, 1f);
                break;
            case ManPart.RamShed: RamShed(s, c); break;
            case ManPart.RamLog: // swings along X, hung from above
                s.Use(Skin.Bark, new Color(0.5f, 0.38f, 0.28f)).Bar(new Vector3(-1.35f, 0, 0), new Vector3(1.35f, 0, 0), 0.19f, 12);
                s.Use(Skin.Metal, Iron, 0.6f).Bar(new Vector3(1.2f, 0, 0), new Vector3(1.5f, 0, 0), 0.23f, 12, 0.2f).Bar(new Vector3(1.48f, 0, 0), new Vector3(1.78f, 0, 0), 0.2f, 12, 0.06f).Bar(new Vector3(-0.6f, 0, 0), new Vector3(-0.5f, 0, 0), 0.205f, 12).Bar(new Vector3(0.5f, 0, 0), new Vector3(0.6f, 0, 0), 0.205f, 12);
                s.Use(Skin.Cloth, new Color(0.72f, 0.58f, 0.36f), 0.3f);
                foreach (float x in new[] { -0.55f, 0.55f }) for (int k = -1; k <= 1; k += 2) s.Bar(new Vector3(x, 0.1f, k * 0.15f), new Vector3(x, 0.92f, k * 0.12f), 0.025f, 5, -1f, 0f);
                break;
            case ManPart.RamWheel: ArcheryArt.Wheel(s, Vector3.zero, -1f); break;
            case ManPart.Archer:
                Legs(s);
                Body(s, Color.Lerp(c, new Color(0.3f, 0.36f, 0.2f), 0.25f), Hide);
                Head(s);
                s.Use(Skin.Cloth, Make.Shade(c, 0.85f), 0.4f).Loft(10, new Ring(0, 1.06f, 0, 0.21f, 0.26f), new Ring(-0.02f, 1.18f, 0, 0.14f, 0.16f), new Ring(-0.05f, 1.34f, 0, 0.18f, 0.195f), new Ring(-0.05f, 1.5f, 0, 0.165f, 0.185f), new Ring(-0.16f, 1.6f, 0, 0.06f, 0.07f));
                s.Use(Skin.Leather, Hide).Bar(new Vector3(-0.24f, 0.62f, -0.12f), new Vector3(-0.2f, 1.18f, 0.1f), 0.075f, 8);
                break;
            case ManPart.Bow: // both arms and the bow, drawn; turns round the shoulders
            {
                var sleeve = Color.Lerp(c, new Color(0.3f, 0.36f, 0.2f), 0.25f);
                s.Push(new Vector3(0, 0, -0.2f));
                ArmTo(s, sleeve, new Vector3(0.25f, -0.02f, -0.02f), new Vector3(0.5f, 0.02f, 0f));
                s.Pop();
                s.Push(new Vector3(0, 0, 0.2f));
                ArmTo(s, sleeve, new Vector3(-0.12f, 0.02f, 0.16f), new Vector3(0.06f, 0.05f, -0.22f));
                s.Pop();
                s.Use(Skin.Wood, new Color(0.62f, 0.38f, 0.18f), 0.7f).Loft(6, new Ring(new Vector3(0.3f, -0.68f, -0.2f), 0.018f), new Ring(new Vector3(0.46f, -0.34f, -0.2f), 0.032f), new Ring(new Vector3(0.53f, 0.02f, -0.2f), 0.036f), new Ring(new Vector3(0.46f, 0.38f, -0.2f), 0.032f), new Ring(new Vector3(0.3f, 0.72f, -0.2f), 0.018f));
                s.Use(Skin.Cloth, Linen, 0.4f).Bar(new Vector3(0.3f, -0.68f, -0.2f), new Vector3(0.08f, 0.05f, -0.2f), 0.01f, 4, -1f, 0f).Bar(new Vector3(0.3f, 0.72f, -0.2f), new Vector3(0.08f, 0.05f, -0.2f), 0.01f, 4, -1f, 0f);
                s.Use(Skin.Wood, new Color(0.8f, 0.66f, 0.44f)).Bar(new Vector3(0.05f, 0.05f, -0.2f), new Vector3(0.78f, 0.05f, -0.2f), 0.014f, 5);
                break;
            }
            case ManPart.Crew:
                Legs(s);
                Body(s, Make.Shade(c, 0.9f), Hide);
                Head(s);
                s.Use(Skin.Cloth, Linen, 0.35f).Loft(10, new Ring(-0.02f, 1.42f, 0, 0.195f, 0.195f), new Ring(-0.03f, 1.54f, 0, 0.18f, 0.185f), new Ring(-0.05f, 1.6f, 0, 0.09f, 0.1f)); // a coif
                s.Use(Skin.Leather, Hide).Box(0.17f, 0.215f, 0.46f, 1f, -0.14f, 0.14f, 0.02f); // an apron
                s.Push(new Vector3(0, 1.06f, 0.24f));
                ArmTo(s, Make.Shade(c, 0.9f), new Vector3(0.1f, -0.2f, 0.06f), new Vector3(0.28f, -0.22f, 0f));
                s.Pop();
                break;
            default: // the hammer and its arm, round the shoulder
                ArmTo(s, Make.Shade(c, 0.9f), new Vector3(0.16f, -0.14f, -0.04f), new Vector3(0.36f, -0.04f, -0.05f));
                s.Use(Skin.Wood, Oak).Bar(new Vector3(0.36f, -0.14f, -0.05f), new Vector3(0.36f, 0.42f, -0.05f), 0.024f, 6);
                s.Use(Skin.Metal, Iron, 0.6f).Box(0.24f, 0.5f, 0.36f, 0.5f, -0.12f, 0.02f, 0.02f);
                break;
        }
    }

    /// <summary>A roof of hides on wheels. The log hangs at 0.95 up.</summary>
    static void RamShed(Sculptor s, Color c)
    {
        s.Use(Skin.Wood, Oak);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Box(-1.5f, 1.35f, 0.42f, 0.58f, k * 0.72f - 0.08f, k * 0.72f + 0.08f, 0.025f);
            for (int e = -1; e <= 1; e++) s.Box(e * 1.25f - 0.08f, e * 1.25f + 0.08f, 0.5f, 1.6f, k * 0.7f - 0.07f, k * 0.7f + 0.07f, 0.02f).Beam(new Vector3(e * 1.25f, 1.55f, k * 0.72f), new Vector3(e * 1.25f, 2.1f, 0), 0.11f, 0.11f, 0.015f);
        }
        s.Use(Skin.Wood, DarkOak).Box(-1.6f, 1.6f, 2.04f, 2.18f, -0.07f, 0.07f, 0.02f);
        for (int k = -1; k <= 1; k += 2)
            for (int i = 0; i < 5; i++) // hides, overlapping, with ragged ends
            {
                float x0 = -1.65f + i * 0.66f, x1 = x0 + 0.7f, lift = i % 2 * 0.03f, tatter = Rand(0f, 6f);
                s.Use(Skin.Leather, i == 2 ? c : Make.Shade(new Color(0.5f, 0.36f, 0.24f), Shades(0.18f)), 0.35f).Sheet(6, 6, (u, v) => new Vector3(Mathf.Lerp(x0, x1, u), Mathf.Lerp(2.2f, 1.28f, v) + lift - 0.07f * v * Mathf.Abs(Mathf.Sin(u * 7f + tatter)) - 0.05f * Mathf.Sin(v * 3.14f), k * (0.04f + v * 0.94f + lift)), new Vector3(0, 1f, k));
                s.Use(Skin.Leather, Hide, 0.3f).Sheet(3, 3, (u, v) => new Vector3(Mathf.Lerp(x0, x1, u), Mathf.Lerp(2.14f, 1.22f, v), k * (0.02f + v * 0.9f)), new Vector3(0, -1f, -k));
            }
    }

    // ---------------------------------------------------------------- what flies

    /// <summary>Pointing along +X, and a little bigger than life so they can be followed.</summary>
    static void Shot(Sculptor s, Siege.Sim.Shot kind)
    {
        switch (kind)
        {
            case Siege.Sim.Shot.Arrow:
                s.Use(Skin.Wood, new Color(0.8f, 0.66f, 0.44f)).Bar(new Vector3(-0.55f, 0, 0), new Vector3(0.5f, 0, 0), 0.022f, 5);
                s.Use(Skin.Metal, Steel, 0.7f).Bar(new Vector3(0.48f, 0, 0), new Vector3(0.66f, 0, 0), 0.05f, 5, 0.004f);
                s.Use(Skin.Canvas, Linen, 0.4f).Box(-0.56f, -0.28f, -0.075f, 0.075f, -0.004f, 0.004f, 0f).Box(-0.56f, -0.28f, -0.004f, 0.004f, -0.075f, 0.075f, 0f);
                break;
            case Siege.Sim.Shot.Bolt:
                s.Use(Skin.Wood, Oak).Bar(new Vector3(-1f, 0, 0), new Vector3(0.7f, 0, 0), 0.055f, 8);
                s.Use(Skin.Metal, Iron, 0.7f).Bar(new Vector3(0.62f, 0, 0), new Vector3(1.05f, 0, 0), 0.12f, 6, 0.006f).Bar(new Vector3(0.5f, 0, 0), new Vector3(0.64f, 0, 0), 0.075f, 8);
                s.Use(Skin.Canvas, new Color(0.75f, 0.3f, 0.22f), 0.4f).Cutout(-0.008f, 0.008f, new Vector2(-1f, -0.2f), new Vector2(-0.9f, -0.2f), new Vector2(-0.5f, 0f), new Vector2(-0.9f, 0.2f), new Vector2(-1f, 0.2f));
                break;
            case Siege.Sim.Shot.Boulder:
                s.Use(Skin.Rock, new Color(0.62f, 0.58f, 0.53f)).Loft(9, new Ring(-0.02f, -0.34f, 0.03f, 0.13f, 0.12f), new Ring(0.02f, -0.22f, 0, 0.29f, 0.27f), new Ring(-0.02f, 0.02f, 0.02f, 0.35f, 0.34f), new Ring(0.03f, 0.22f, -0.02f, 0.27f, 0.29f), new Ring(0, 0.34f, 0, 0.12f, 0.14f));
                break;
            case Siege.Sim.Shot.Ball:
                s.Use(Skin.Metal, new Color(0.24f, 0.24f, 0.26f), 0.65f).Ball(Vector3.zero, 0.24f, 14);
                break;
            default: // a clay pot of burning pitch
                s.Use(Skin.Plain, new Color(0.6f, 0.33f, 0.2f), 0.5f).Push(new Vector3(0, -0.3f, 0)).Lathe(14, 0f, 0f, 0.16f, 0f, 0.31f, 0.2f, 0.3f, 0.38f, 0.16f, 0.54f, 0.2f, 0.62f, 0.13f, 0.62f, 0.11f, 0.52f).Pop();
                s.Use(Skin.Cloth, new Color(0.3f, 0.2f, 0.14f), 0.3f).Rod(new Vector3(0, 0.02f, 0), 0.21f, 0.05f, 12);
                s.Lamp(new Color(1f, 0.42f, 0.08f), 4f, 3, 0.6f).Ball(new Vector3(0, 0.3f, 0), new Vector3(0.12f, 0.05f, 0.12f), 8);
                s.Puff(new Vector3(0, 0.55f, 0), 0.24f, 0.4f, Color.white, 3, 1f, 0.2f);
                s.Puff(new Vector3(0, 0.4f, 0), 1f, 1f, new Color(1f, 0.5f, 0.16f), 2, 0.6f);
                break;
        }
    }
}
