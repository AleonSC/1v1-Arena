using UnityEngine;
using static Sculptor;

/// <summary>
/// The people of the two duels, part by part (see Figure): snipers, archers, office robots and squires.
/// Limbs start at their upper joint and hang down -Y; everyone faces +Z.
/// </summary>
public static class FigureArt
{
    static readonly Color SkinTone = new Color(0.86f, 0.66f, 0.53f), Black = new Color(0.1f, 0.1f, 0.115f), Charcoal = new Color(0.2f, 0.215f, 0.24f);
    static readonly Color Leather = new Color(0.36f, 0.23f, 0.14f), DarkLeather = new Color(0.23f, 0.15f, 0.1f), Steel = new Color(0.72f, 0.74f, 0.78f), Gold = new Color(0.9f, 0.68f, 0.28f);
    static readonly Color Shell = new Color(0.86f, 0.87f, 0.88f), Mail = new Color(0.46f, 0.48f, 0.52f), Linen = new Color(0.88f, 0.84f, 0.74f);

    public static void Sculpt(int which, Sculptor s)
    {
        var costume = (Figure.Costume)(which >> 4);
        var part = (Figure.Part)(which >> 1 & 7);
        var c = Make.PlayerColors[which & 1];
        switch (costume)
        {
            case Figure.Costume.Sniper: Sniper(part, c, s); break;
            case Figure.Costume.Archer: Archer(part, c, s); break;
            case Figure.Costume.Robot: Robot(part, c, s); break;
            default: Squire(part, c, s); break;
        }
    }

    static Color Dark(Color c, float k) => Make.Shade(c, k);

    /// <summary>Hips to collar. Origin at the hips; the neck is 0.58 up.</summary>
    static void Trunk(Sculptor s, float wide = 1f, float deep = 1f) => s.Loft(20,
        new Ring(0, -0.11f, 0, 0.12f * wide, 0.1f * deep), new Ring(0, -0.06f, 0, 0.172f * wide, 0.128f * deep, 0.2f), new Ring(0, 0.02f, 0, 0.178f * wide, 0.13f * deep, 0.2f),
        new Ring(0, 0.12f, 0.004f, 0.16f * wide, 0.118f * deep, 0.2f), new Ring(0, 0.22f, 0.008f, 0.172f * wide, 0.124f * deep, 0.2f), new Ring(0, 0.33f, 0.01f, 0.2f * wide, 0.134f * deep, 0.25f),
        new Ring(0, 0.43f, 0f, 0.218f * wide, 0.126f * deep, 0.2f), new Ring(0, 0.49f, -0.01f, 0.2f * wide, 0.108f * deep, 0.1f), new Ring(0, 0.535f, -0.012f, 0.13f * wide, 0.088f * deep),
        new Ring(0, 0.57f, -0.01f, 0.074f, 0.074f), new Ring(0, 0.6f, -0.005f, 0.064f, 0.066f));

    static void Face(Sculptor s, Color skin)
    {
        s.Use(Skin.Plain, skin, 0.42f);
        s.Loft(18, new Ring(0, -0.02f, -0.01f, 0.056f, 0.058f), new Ring(0, 0.07f, -0.004f, 0.056f, 0.06f), new Ring(0, 0.088f, 0.026f, 0.05f, 0.062f), new Ring(0, 0.115f, 0.022f, 0.066f, 0.08f),
               new Ring(0, 0.16f, 0.014f, 0.077f, 0.094f), new Ring(0, 0.215f, 0.008f, 0.084f, 0.1f), new Ring(0, 0.27f, 0.002f, 0.084f, 0.1f), new Ring(0, 0.32f, -0.004f, 0.072f, 0.086f),
               new Ring(0, 0.355f, -0.006f, 0.044f, 0.054f), new Ring(0, 0.368f, -0.006f, 0.001f, 0.001f));
        s.Loft(8, new Ring(0, 0.232f, 0.098f, 0.008f, 0.008f), new Ring(0, 0.205f, 0.112f, 0.011f, 0.012f), new Ring(0, 0.183f, 0.12f, 0.016f, 0.014f), new Ring(0, 0.175f, 0.108f, 0.01f, 0.008f)); // nose
        for (int k = -1; k <= 1; k += 2)
        {
            s.Ball(new Vector3(k * 0.086f, 0.2f, 0f), new Vector3(0.012f, 0.03f, 0.02f), 8);
            s.Use(Skin.Plain, new Color(0.95f, 0.94f, 0.92f), 0.8f).Ball(new Vector3(k * 0.034f, 0.221f, 0.096f), new Vector3(0.016f, 0.009f, 0.008f), 8);
            s.Use(Skin.Plain, new Color(0.12f, 0.09f, 0.07f), 0.9f).Ball(new Vector3(k * 0.034f, 0.221f, 0.101f), new Vector3(0.008f, 0.009f, 0.005f), 8);
            s.Beam(new Vector3(k * 0.016f, 0.243f, 0.103f), new Vector3(k * 0.055f, 0.244f, 0.092f), 0.01f, 0.009f, 0.003f);
            s.Use(Skin.Plain, skin, 0.42f);
        }
        s.Use(Skin.Plain, Dark(skin, 0.72f), 0.45f).Ball(new Vector3(0, 0.148f, 0.103f), new Vector3(0.026f, 0.006f, 0.008f), 8);
    }

    static void ThighShape(Sculptor s, float k = 1f) => s.Loft(14, new Ring(0, 0.05f, 0, 0.075f * k, 0.085f * k), new Ring(0, 0f, 0, 0.092f * k, 0.105f * k), new Ring(0, -0.12f, 0.006f, 0.09f * k, 0.1f * k),
        new Ring(0, -0.28f, 0.004f, 0.074f * k, 0.08f * k), new Ring(0, -0.4f, 0.004f, 0.062f * k, 0.068f * k), new Ring(0, -0.45f, 0, 0.05f * k, 0.055f * k));

    static void ShinShape(Sculptor s, float k = 1f) => s.Loft(14, new Ring(0, 0.04f, 0, 0.052f * k, 0.056f * k), new Ring(0, -0.02f, 0, 0.062f * k, 0.066f * k), new Ring(0, -0.12f, -0.012f, 0.063f * k, 0.072f * k),
        new Ring(0, -0.26f, -0.006f, 0.05f * k, 0.056f * k), new Ring(0, -0.4f, 0, 0.044f * k, 0.05f * k));

    static void Boot(Sculptor s, Skin skin, Color c, Color sole, float top)
    {
        s.Use(skin, c, 0.6f);
        s.Loft(14, new Ring(0, top, -0.006f, 0.068f, 0.076f), new Ring(0, top - 0.03f, -0.006f, 0.066f, 0.074f), new Ring(0, -0.36f, 0, 0.055f, 0.062f), new Ring(0, -0.42f, 0.004f, 0.054f, 0.066f), new Ring(0, -0.47f, 0.008f, 0.054f, 0.072f));
        s.Loft(12, Vector3.right, new[] { new Ring(0, -0.445f, -0.075f, 0.036f, 0.036f), new Ring(0, -0.44f, -0.045f, 0.05f, 0.046f), new Ring(0, -0.445f, 0.04f, 0.052f, 0.046f), new Ring(0, -0.452f, 0.12f, 0.056f, 0.036f), new Ring(0, -0.458f, 0.18f, 0.045f, 0.028f), new Ring(0, -0.462f, 0.205f, 0.02f, 0.016f) });
        s.Use(Skin.Plain, sole, 0.3f);
        s.Box(-0.052f, 0.052f, -0.5f, -0.474f, -0.09f, 0.09f, 0.012f).Box(-0.056f, 0.056f, -0.5f, -0.476f, 0.08f, 0.2f, 0.012f);
    }

    static void UpperArmShape(Sculptor s, float k = 1f) => s.Loft(12, new Ring(0, 0.075f, 0, 0.03f * k, 0.04f * k), new Ring(0, 0.05f, 0, 0.058f * k, 0.068f * k), new Ring(0, 0f, 0, 0.068f * k, 0.078f * k), new Ring(0, -0.1f, 0, 0.06f * k, 0.066f * k),
        new Ring(0, -0.24f, 0, 0.049f * k, 0.053f * k), new Ring(0, -0.3f, 0, 0.045f * k, 0.049f * k), new Ring(0, -0.33f, 0, 0.026f * k, 0.03f * k));

    static void ForearmShape(Sculptor s, float k = 1f) => s.Loft(12, new Ring(0, 0.052f, 0, 0.012f * k, 0.014f * k), new Ring(0, 0.044f, 0, 0.03f * k, 0.033f * k), new Ring(0, 0.022f, 0, 0.045f * k, 0.048f * k), new Ring(0, -0.03f, 0, 0.05f * k, 0.052f * k), new Ring(0, -0.1f, 0, 0.048f * k, 0.05f * k), new Ring(0, -0.24f, 0, 0.034f * k, 0.036f * k));

    /// <summary>A loosely closed hand at the end of a forearm.</summary>
    static void Hand(Sculptor s)
    {
        s.Loft(10, new Ring(0, -0.22f, 0, 0.03f, 0.032f), new Ring(0, -0.26f, 0, 0.034f, 0.04f, 0.3f), new Ring(0, -0.31f, 0.004f, 0.036f, 0.046f, 0.4f), new Ring(0, -0.35f, 0.01f, 0.03f, 0.04f, 0.4f), new Ring(0, -0.365f, 0.014f, 0.016f, 0.024f, 0.3f));
        s.Loft(8, new Ring(0, -0.26f, 0.036f, 0.012f, 0.012f), new Ring(0.004f, -0.3f, 0.06f, 0.013f, 0.013f), new Ring(0.006f, -0.335f, 0.062f, 0.009f, 0.009f));
    }

    // ---------------------------------------------------------------- Sniper Showdown

    static void Sniper(Figure.Part part, Color c, Sculptor s)
    {
        switch (part)
        {
            case Figure.Part.Torso:
                s.Use(Skin.Cloth, c, 0.52f);
                Trunk(s, 1.06f, 1.05f);
                s.Loft(14, new Ring(0, 0.5f, -0.012f, 0.105f, 0.1f), new Ring(0, 0.56f, -0.01f, 0.092f, 0.09f), new Ring(0, 0.6f, -0.012f, 0.088f, 0.088f)); // collar
                s.Use(Skin.Cloth, Charcoal, 0.45f); // trousers and belt
                s.Loft(20, new Ring(0, -0.13f, 0, 0.126f, 0.106f), new Ring(0, -0.07f, 0, 0.194f, 0.15f, 0.2f), new Ring(0, 0f, 0, 0.199f, 0.153f, 0.2f), new Ring(0, 0.035f, 0, 0.19f, 0.146f, 0.2f));
                s.Use(Skin.Leather, Black, 0.6f);
                s.Loft(20, new Ring(0, 0.03f, 0, 0.19f, 0.146f, 0.2f), new Ring(0, 0.075f, 0, 0.182f, 0.14f, 0.2f));
                // Armour vest with pouches, straps over the shoulders and a radio on the back.
                s.Use(Skin.Cloth, Dark(c, 0.34f), 0.4f);
                s.Loft(16, Vector3.right, new[] { new Ring(0, 0.15f, 0.045f, 0.152f, 0.105f, 0.75f), new Ring(0, 0.17f, 0.048f, 0.16f, 0.112f, 0.75f), new Ring(0, 0.4f, 0.045f, 0.158f, 0.112f, 0.75f), new Ring(0, 0.44f, 0.03f, 0.13f, 0.1f, 0.7f) });
                s.Loft(16, Vector3.right, new[] { new Ring(0, 0.14f, -0.045f, 0.152f, 0.1f, 0.75f), new Ring(0, 0.16f, -0.048f, 0.16f, 0.106f, 0.75f), new Ring(0, 0.42f, -0.05f, 0.155f, 0.1f, 0.75f), new Ring(0, 0.46f, -0.04f, 0.13f, 0.085f, 0.7f) });
                for (int k = -1; k <= 1; k++) s.Box(k * 0.092f - 0.038f, k * 0.092f + 0.038f, 0.16f, 0.27f, 0.14f, 0.185f, 0.012f);
                s.Use(Skin.Leather, Black, 0.55f);
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Loft(8, new Ring(k * 0.115f, 0.41f, 0.13f, 0.024f, 0.012f), new Ring(k * 0.122f, 0.5f, 0.07f, 0.024f, 0.014f), new Ring(k * 0.122f, 0.515f, -0.03f, 0.024f, 0.014f), new Ring(k * 0.11f, 0.44f, -0.135f, 0.024f, 0.012f));
                    s.Box(k * 0.092f - 0.03f, k * 0.092f + 0.03f, 0.235f, 0.275f, 0.18f, 0.192f, 0.005f);
                }
                s.Box(-0.1f, 0.1f, 0.2f, 0.4f, -0.21f, -0.14f, 0.02f).Bar(new Vector3(0.075f, 0.38f, -0.18f), new Vector3(0.085f, 0.72f, -0.2f), 0.005f, 6, 0.003f);
                s.Lamp(c, 2.5f).Block(new Vector3(-0.05f, 0.35f, -0.212f), new Vector3(0.06f, 0.012f, 0.004f), 0.001f);
                break;
            case Figure.Part.Head:
                Face(s, SkinTone);
                s.Use(Skin.Cloth, Dark(c, 0.42f), 0.45f); // cap
                s.Loft(20, new Ring(0, 0.255f, -0.004f, 0.093f, 0.11f), new Ring(0, 0.29f, -0.004f, 0.096f, 0.112f), new Ring(0, 0.345f, -0.008f, 0.084f, 0.098f), new Ring(0, 0.385f, -0.01f, 0.05f, 0.06f), new Ring(0, 0.396f, -0.01f, 0.002f, 0.002f));
                s.Sheet(10, 3, (u, v) => { float a = Mathf.Lerp(-62f, 62f, u) * Mathf.Deg2Rad, r = 1f + v * 0.62f; return new Vector3(Mathf.Sin(a) * 0.094f * (1f + v * 0.1f), 0.264f - v * v * 0.02f - Mathf.Abs(u - 0.5f) * 0.03f * v, Mathf.Cos(a) * 0.112f * r - 0.004f); }, Vector3.up);
                s.Sheet(10, 3, (u, v) => { float a = Mathf.Lerp(-62f, 62f, u) * Mathf.Deg2Rad, r = 1f + v * 0.62f; return new Vector3(Mathf.Sin(a) * 0.094f * (1f + v * 0.1f), 0.259f - v * v * 0.02f - Mathf.Abs(u - 0.5f) * 0.03f * v, Mathf.Cos(a) * 0.112f * r - 0.004f); }, Vector3.down);
                s.Use(Skin.Plain, Black, 0.75f); // headset
                s.Tube(0.009f, 8, new Vector3(-0.1f, 0.22f, 0), new Vector3(-0.106f, 0.31f, -0.01f), new Vector3(-0.07f, 0.39f, -0.012f), new Vector3(0, 0.412f, -0.012f), new Vector3(0.07f, 0.39f, -0.012f), new Vector3(0.106f, 0.31f, -0.01f), new Vector3(0.1f, 0.22f, 0));
                for (int k = -1; k <= 1; k += 2) s.Bar(new Vector3(k * 0.082f, 0.205f, 0), new Vector3(k * 0.118f, 0.205f, 0), 0.036f, 14);
                s.Tube(0.004f, 6, new Vector3(-0.108f, 0.19f, 0.01f), new Vector3(-0.095f, 0.15f, 0.07f), new Vector3(-0.04f, 0.142f, 0.115f)).Ball(new Vector3(-0.034f, 0.142f, 0.117f), 0.009f, 8);
                s.Use(Skin.Plain, new Color(0.16f, 0.13f, 0.12f), 0.4f); // hair below the cap
                s.Loft(16, new Ring(0, 0.13f, -0.03f, 0.05f, 0.066f), new Ring(0, 0.19f, -0.022f, 0.082f, 0.086f), new Ring(0, 0.265f, -0.012f, 0.088f, 0.1f));
                break;
            case Figure.Part.Thigh:
                s.Use(Skin.Cloth, Charcoal, 0.45f);
                ThighShape(s);
                s.Box(-0.03f, 0.05f, -0.28f, -0.16f, -0.06f, 0.06f, 0.02f); // pocket
                s.Use(Skin.Leather, Black, 0.6f);
                s.Loft(14, new Ring(0, -0.09f, 0.006f, 0.096f, 0.106f), new Ring(0, -0.12f, 0.006f, 0.095f, 0.105f));
                break;
            case Figure.Part.Shin:
                s.Use(Skin.Cloth, Charcoal, 0.45f);
                ShinShape(s, 1.06f);
                s.Use(Skin.Plain, Black, 0.55f).Loft(12, new Ring(0, 0.05f, 0.03f, 0.04f, 0.03f, 0.4f), new Ring(0, 0.02f, 0.036f, 0.056f, 0.044f, 0.4f), new Ring(0, -0.05f, 0.03f, 0.05f, 0.04f, 0.4f), new Ring(0, -0.08f, 0.02f, 0.03f, 0.03f, 0.4f)); // knee pad
                Boot(s, Skin.Leather, Black, new Color(0.07f, 0.07f, 0.07f), -0.24f);
                break;
            case Figure.Part.UpperArm:
                s.Use(Skin.Cloth, c, 0.52f);
                UpperArmShape(s, 1.04f);
                s.Use(Skin.Cloth, Dark(c, 0.34f), 0.45f).Loft(12, new Ring(0, -0.09f, 0, 0.067f, 0.073f), new Ring(0, -0.13f, 0, 0.064f, 0.07f)); // armband
                break;
            default:
                s.Use(Skin.Cloth, c, 0.52f);
                ForearmShape(s, 1.06f);
                s.Loft(12, new Ring(0, -0.2f, 0, 0.044f, 0.046f), new Ring(0, -0.235f, 0, 0.043f, 0.045f));
                s.Use(Skin.Leather, Black, 0.55f);
                Hand(s);
                break;
        }
    }

    /// <summary>A decoy: the player's colours, but a square head with one bright eye slit.</summary>
    static void Robot(Figure.Part part, Color c, Sculptor s)
    {
        switch (part)
        {
            case Figure.Part.Torso:
                s.Use(Skin.Plain, Charcoal, 0.6f);
                s.Loft(16, new Ring(0, -0.09f, 0, 0.1f, 0.09f, 0.4f), new Ring(0, 0f, 0, 0.14f, 0.11f, 0.4f), new Ring(0, 0.06f, 0, 0.11f, 0.09f, 0.3f), new Ring(0, 0.16f, 0, 0.1f, 0.085f, 0.3f), new Ring(0, 0.6f, 0, 0.05f, 0.05f));
                s.Use(Skin.Plain, Shell, 0.8f).Loft(20, new Ring(0, -0.08f, 0, 0.13f, 0.11f, 0.6f), new Ring(0, -0.05f, 0, 0.17f, 0.13f, 0.6f), new Ring(0, 0.03f, 0, 0.178f, 0.134f, 0.6f), new Ring(0, 0.05f, 0, 0.16f, 0.12f, 0.6f));
                s.Use(Skin.Plain, c, 0.8f).Loft(20, new Ring(0, 0.13f, 0.004f, 0.13f, 0.1f, 0.5f), new Ring(0, 0.16f, 0.006f, 0.17f, 0.128f, 0.6f), new Ring(0, 0.3f, 0.01f, 0.205f, 0.146f, 0.6f), new Ring(0, 0.42f, 0.004f, 0.22f, 0.14f, 0.6f), new Ring(0, 0.49f, 0f, 0.19f, 0.115f, 0.5f), new Ring(0, 0.515f, 0f, 0.1f, 0.08f, 0.3f));
                s.Use(Skin.Plain, Shell, 0.8f).Loft(16, Vector3.right, new[] { new Ring(0, 0.2f, 0.13f, 0.07f, 0.02f, 0.6f), new Ring(0, 0.22f, 0.136f, 0.1f, 0.026f, 0.6f), new Ring(0, 0.4f, 0.13f, 0.115f, 0.026f, 0.6f), new Ring(0, 0.42f, 0.12f, 0.09f, 0.02f, 0.6f) });
                s.Lamp(new Color(0.3f, 1f, 0.9f), 2.5f).Bar(new Vector3(0, 0.33f, 0.15f), new Vector3(0, 0.33f, 0.162f), 0.022f, 14);
                s.Use(Skin.Metal, Charcoal, 0.6f).Box(-0.12f, 0.12f, 0.18f, 0.42f, -0.19f, -0.12f, 0.02f);
                for (int i = 0; i < 4; i++) s.Box(-0.09f, 0.09f, 0.21f + i * 0.05f, 0.23f + i * 0.05f, -0.198f, -0.18f, 0.004f);
                break;
            case Figure.Part.Head:
                s.Use(Skin.Metal, Charcoal, 0.6f).Rod(new Vector3(0, -0.02f, 0), 0.05f, 0.12f, 14);
                s.Use(Skin.Plain, Shell, 0.85f).Loft(24, new Ring(0, 0.075f, 0.01f, 0.13f, 0.11f, 0.8f), new Ring(0, 0.1f, 0.01f, 0.165f, 0.14f, 0.85f), new Ring(0, 0.34f, 0.005f, 0.165f, 0.14f, 0.85f), new Ring(0, 0.375f, 0f, 0.135f, 0.11f, 0.8f), new Ring(0, 0.38f, 0f, 0.02f, 0.02f));
                s.Use(Skin.Plain, Black, 1f).Box(-0.135f, 0.135f, 0.15f, 0.31f, 0.1f, 0.158f, 0.03f);
                s.Lamp(new Color(0.3f, 1f, 0.9f), 4.5f).Box(-0.095f, 0.095f, 0.215f, 0.25f, 0.15f, 0.163f, 0.006f);
                s.Use(Skin.Plain, c, 0.8f);
                for (int k = -1; k <= 1; k += 2) s.Bar(new Vector3(k * 0.15f, 0.22f, 0), new Vector3(k * 0.19f, 0.22f, 0), 0.05f, 16);
                s.Box(-0.02f, 0.02f, 0.36f, 0.395f, -0.08f, 0.09f, 0.008f);
                s.Use(Skin.Metal, Charcoal, 0.7f).Bar(new Vector3(0.1f, 0.36f, -0.04f), new Vector3(0.115f, 0.54f, -0.06f), 0.006f, 8, 0.003f);
                s.Lamp(new Color(1f, 0.35f, 0.2f), 4f).Ball(new Vector3(0.116f, 0.55f, -0.061f), 0.014f, 8);
                break;
            case Figure.Part.Thigh:
                s.Use(Skin.Metal, Charcoal, 0.6f).Rod(new Vector3(0, -0.42f, 0), 0.036f, 0.44f, 12).Bar(new Vector3(-0.08f, 0, 0), new Vector3(0.08f, 0, 0), 0.055f, 16);
                s.Use(Skin.Plain, Shell, 0.8f).Loft(14, new Ring(0, -0.03f, 0, 0.06f, 0.07f, 0.4f), new Ring(0, -0.08f, 0, 0.082f, 0.092f, 0.4f), new Ring(0, -0.26f, 0, 0.074f, 0.08f, 0.4f), new Ring(0, -0.34f, 0, 0.055f, 0.06f, 0.4f));
                break;
            case Figure.Part.Shin:
                s.Use(Skin.Metal, Charcoal, 0.6f).Rod(new Vector3(0, -0.44f, 0), 0.032f, 0.46f, 12).Bar(new Vector3(-0.055f, 0, 0), new Vector3(0.055f, 0, 0), 0.05f, 16);
                s.Use(Skin.Plain, Shell, 0.8f).Loft(14, new Ring(0, -0.06f, 0, 0.055f, 0.06f, 0.4f), new Ring(0, -0.1f, -0.004f, 0.075f, 0.082f, 0.4f), new Ring(0, -0.3f, 0, 0.062f, 0.068f, 0.4f), new Ring(0, -0.38f, 0, 0.05f, 0.056f, 0.4f));
                s.Use(Skin.Plain, c, 0.8f).Box(-0.06f, 0.06f, -0.48f, -0.41f, -0.08f, 0.17f, 0.03f);
                s.Use(Skin.Plain, Black, 0.3f).Box(-0.064f, 0.064f, -0.5f, -0.47f, -0.09f, 0.185f, 0.01f);
                break;
            case Figure.Part.UpperArm:
                s.Use(Skin.Plain, Shell, 0.8f).Ball(new Vector3(0, 0.005f, 0), new Vector3(0.078f, 0.082f, 0.085f), 16);
                s.Use(Skin.Metal, Charcoal, 0.6f).Rod(new Vector3(0, -0.3f, 0), 0.03f, 0.28f, 12);
                s.Use(Skin.Plain, c, 0.8f).Loft(12, new Ring(0, -0.09f, 0, 0.05f, 0.054f, 0.4f), new Ring(0, -0.12f, 0, 0.056f, 0.06f, 0.4f), new Ring(0, -0.22f, 0, 0.05f, 0.054f, 0.4f), new Ring(0, -0.25f, 0, 0.04f, 0.044f, 0.4f));
                break;
            default:
                s.Use(Skin.Metal, Charcoal, 0.6f).Ball(Vector3.zero, 0.044f, 14).Rod(new Vector3(0, -0.28f, 0), 0.025f, 0.28f, 12);
                s.Use(Skin.Plain, Shell, 0.8f).Loft(12, new Ring(0, -0.05f, 0, 0.042f, 0.046f, 0.4f), new Ring(0, -0.08f, 0, 0.053f, 0.056f, 0.4f), new Ring(0, -0.2f, 0, 0.042f, 0.046f, 0.4f), new Ring(0, -0.23f, 0, 0.034f, 0.038f, 0.4f));
                s.Use(Skin.Plain, Black, 0.6f);
                Hand(s);
                break;
        }
    }

    /// <summary>A shop-window dummy in a player's clothes, standing still.</summary>
    public static void Statue(Sculptor s, Color c)
    {
        var pale = new Color(0.9f, 0.86f, 0.81f);
        void At(Vector3 joint, Vector3 euler, System.Action build) { s.Push(joint, euler); build(); s.Pop(); }
        At(new Vector3(0, Figure.HipHeight, 0), default, () =>
        {
            s.Use(Skin.Cloth, c, 0.5f);
            Trunk(s, 1.05f, 1.05f);
            s.Use(Skin.Cloth, Charcoal, 0.45f).Loft(20, new Ring(0, -0.13f, 0, 0.126f, 0.106f), new Ring(0, -0.07f, 0, 0.194f, 0.15f, 0.2f), new Ring(0, 0f, 0, 0.199f, 0.153f, 0.2f), new Ring(0, 0.035f, 0, 0.19f, 0.146f, 0.2f));
            s.Use(Skin.Leather, Black, 0.6f).Loft(20, new Ring(0, 0.03f, 0, 0.19f, 0.146f, 0.2f), new Ring(0, 0.075f, 0, 0.182f, 0.14f, 0.2f));
        });
        At(new Vector3(0, Figure.NeckHeight, 0), new Vector3(0, 12f, 0), () => s.Use(Skin.Plain, pale, 0.85f).Loft(18, new Ring(0, -0.03f, -0.01f, 0.054f, 0.056f), new Ring(0, 0.08f, -0.004f, 0.05f, 0.054f), new Ring(0, 0.11f, 0.014f, 0.062f, 0.074f),
            new Ring(0, 0.18f, 0.01f, 0.08f, 0.098f), new Ring(0, 0.26f, 0.002f, 0.085f, 0.102f), new Ring(0, 0.33f, -0.006f, 0.066f, 0.08f), new Ring(0, 0.368f, -0.006f, 0.001f, 0.001f)));
        for (int k = -1; k <= 1; k += 2)
        {
            float side = k;
            At(new Vector3(side * Figure.HipHalf, Figure.HipHeight, 0), new Vector3(side > 0 ? -7f : 2f, 0, side * 3f), () =>
            {
                s.Use(Skin.Cloth, Charcoal, 0.45f);
                ThighShape(s);
                At(new Vector3(0, -Figure.ThighLength, 0), new Vector3(side > 0 ? 10f : 1f, 0, 0), () => { s.Use(Skin.Cloth, Charcoal, 0.45f); ShinShape(s, 1.06f); Boot(s, Skin.Leather, Black, new Color(0.07f, 0.07f, 0.07f), -0.3f); });
            });
            At(new Vector3(side * Figure.ShoulderHalf, Figure.ShoulderHeight, 0), side > 0 ? new Vector3(25f, 0, 38f) : new Vector3(-6f, 0, -9f), () =>
            {
                s.Use(Skin.Cloth, c, 0.5f);
                UpperArmShape(s, 1.04f);
                At(new Vector3(0, -Figure.UpperArmLength, 0), side > 0 ? new Vector3(-20f, 0, -95f) : new Vector3(-14f, 0, 4f), () => { s.Use(Skin.Cloth, c, 0.5f); ForearmShape(s, 1.06f); s.Use(Skin.Plain, pale, 0.85f); Hand(s); });
            });
        }
    }

    // ---------------------------------------------------------------- Archery Duel

    static void Archer(Figure.Part part, Color c, Sculptor s)
    {
        switch (part)
        {
            case Figure.Part.Torso:
                s.Use(Skin.Cloth, c, 0.4f);
                Trunk(s, 1.04f, 1.04f);
                s.Loft(22, Vector3.right, new[] { new Ring(0, -0.24f, 0.004f, 0.24f, 0.19f), new Ring(0, -0.2f, 0.002f, 0.232f, 0.182f), new Ring(0, -0.08f, 0, 0.206f, 0.158f, 0.1f), new Ring(0, 0.03f, 0, 0.184f, 0.138f, 0.2f), new Ring(0, 0.08f, 0, 0.176f, 0.132f, 0.2f) }); // skirt of the tunic
                s.Use(Skin.Cloth, Gold, 0.55f).Loft(22, new Ring(0, -0.246f, 0.004f, 0.243f, 0.193f), new Ring(0, -0.215f, 0.004f, 0.238f, 0.188f)); // hem
                s.Use(Skin.Leather, Leather, 0.6f).Loft(20, new Ring(0, 0.045f, 0, 0.188f, 0.142f, 0.2f), new Ring(0, 0.1f, 0.002f, 0.18f, 0.136f, 0.2f));
                s.Use(Skin.Metal, Gold, 0.7f).Box(-0.028f, 0.028f, 0.045f, 0.1f, 0.136f, 0.15f, 0.006f);
                s.Use(Skin.Leather, Leather, 0.55f).Loft(10, new Ring(0.12f, 0.02f, 0.115f, 0.045f, 0.03f, 0.5f), new Ring(0.125f, -0.09f, 0.13f, 0.05f, 0.036f, 0.5f)); // pouch
                s.Sheet(10, 2, (u, v) => { float a = Mathf.Lerp(0f, Mathf.PI, u); return new Vector3(Mathf.Lerp(-0.17f, 0.15f, u) + v * 0.03f, Mathf.Lerp(0.14f, 0.5f, u) - v * 0.035f, 0.148f + 0.012f * Mathf.Sin(a)); }, Vector3.forward); // strap across the chest
                Quiver(s, c);
                // Short cloak over the shoulders, open at the front.
                s.Use(Skin.Canvas, Dark(c, 0.62f), 0.4f).Sheet(22, 8, (u, v) =>
                {
                    float a = Mathf.Lerp(38f, 322f, u) * Mathf.Deg2Rad, fold = Mathf.Sin(u * 40f) * 0.012f * v;
                    float w = Mathf.Lerp(0.1f, 0.275f, Mathf.Sqrt(v)) + fold, d = Mathf.Lerp(0.09f, 0.185f, Mathf.Sqrt(v)) + fold;
                    return new Vector3(Mathf.Sin(a) * w, 0.555f - v * 0.26f - 0.03f * v * v, Mathf.Cos(a) * d - 0.012f);
                }, Vector3.up);
                break;
            case Figure.Part.Head:
                Face(s, SkinTone);
                s.Use(Skin.Plain, new Color(0.36f, 0.22f, 0.12f), 0.4f); // beard and fringe
                s.Loft(14, new Ring(0, 0.075f, 0.05f, 0.03f, 0.036f), new Ring(0, 0.1f, 0.036f, 0.062f, 0.072f), new Ring(0, 0.135f, 0.022f, 0.076f, 0.088f), new Ring(0, 0.18f, 0.0f, 0.083f, 0.092f));
                Hood(s, Dark(c, 0.62f));
                break;
            case Figure.Part.Thigh:
                s.Use(Skin.Cloth, new Color(0.34f, 0.27f, 0.2f), 0.4f);
                ThighShape(s, 0.98f);
                break;
            case Figure.Part.Shin:
                s.Use(Skin.Cloth, new Color(0.34f, 0.27f, 0.2f), 0.4f);
                ShinShape(s);
                Boot(s, Skin.Leather, Leather, DarkLeather, -0.08f);
                s.Use(Skin.Leather, DarkLeather, 0.55f);
                for (int i = 0; i < 3; i++) s.Loft(12, new Ring(0, -0.15f - i * 0.09f, -0.004f, 0.069f - i * 0.004f, 0.076f - i * 0.004f), new Ring(0, -0.17f - i * 0.09f, -0.004f, 0.068f - i * 0.004f, 0.075f - i * 0.004f));
                s.Loft(14, new Ring(0, -0.07f, -0.006f, 0.076f, 0.084f), new Ring(0, -0.11f, -0.006f, 0.074f, 0.082f)); // turned-over top
                break;
            case Figure.Part.UpperArm:
                s.Use(Skin.Cloth, c, 0.4f);
                UpperArmShape(s, 1.1f);
                break;
            default:
                s.Use(Skin.Cloth, Linen, 0.4f);
                ForearmShape(s, 1.12f);
                Bracer(s);
                s.Use(Skin.Leather, DarkLeather, 0.5f);
                Hand(s);
                break;
        }
    }

    /// <summary>Laced leather round the lower arm, which hangs down -Y.</summary>
    public static void Bracer(Sculptor s)
    {
        s.Use(Skin.Leather, Leather, 0.6f).Loft(14, new Ring(0, -0.07f, 0, 0.056f, 0.058f), new Ring(0, -0.09f, 0, 0.057f, 0.06f), new Ring(0, -0.21f, 0, 0.044f, 0.046f), new Ring(0, -0.225f, 0, 0.041f, 0.043f));
        s.Use(Skin.Leather, DarkLeather, 0.5f);
        for (int i = 0; i < 3; i++) s.Loft(12, new Ring(0, -0.095f - i * 0.045f, 0, 0.0585f - i * 0.0045f, 0.0615f - i * 0.0045f), new Ring(0, -0.107f - i * 0.045f, 0, 0.0575f - i * 0.0045f, 0.0605f - i * 0.0045f));
        s.Use(Skin.Metal, Gold, 0.7f).Ball(new Vector3(0.052f, -0.13f, 0), 0.01f, 8);
    }

    static void Hood(Sculptor s, Color c)
    {
        s.Use(Skin.Cloth, c, 0.35f);
        // Two shells, a finger apart: one seen from outside, one from inside, joined round the opening.
        for (int side = 0; side < 2; side++)
        {
            float k = side == 0 ? 1f : 0.93f;
            s.Sheet(22, 12, (u, v) =>
            {
                float open = Mathf.Lerp(52f, 30f, v), a = Mathf.Lerp(open, 360f - open, u) * Mathf.Deg2Rad;
                float up = v * Mathf.PI * 0.5f, r = Mathf.Cos(up);
                float w = 0.108f * Mathf.Pow(r, 0.55f) + 0.012f * (1f - v), d = 0.128f * Mathf.Pow(r, 0.55f) + 0.012f * (1f - v);
                float peak = Mathf.Pow(Mathf.Clamp01(-Mathf.Cos(a)), 2f) * Mathf.Sin(v * Mathf.PI) * 0.055f; // droops at the back
                return new Vector3(Mathf.Sin(a) * w * k, 0.02f + 0.385f * Mathf.Sin(up) * (0.985f + 0.015f * k), Mathf.Cos(a) * d * k - 0.008f - peak + 0.045f * v * Mathf.Clamp01(Mathf.Cos(a)));
            }, side == 0 ? Vector3.up + Vector3.back * 0.5f : Vector3.down + Vector3.forward * 0.5f);
        }
        s.Use(Skin.Cloth, Gold, 0.5f);
        var rim = new Vector3[17];
        for (int i = 0; i < rim.Length; i++)
        {
            float t = i / 16f * 2f - 1f, v = 1f - Mathf.Abs(t), open = Mathf.Lerp(52f, 30f, v) * Mathf.Deg2Rad * (t < 0f ? -1f : 1f), up = v * Mathf.PI * 0.5f, r = Mathf.Cos(up);
            float w = 0.108f * Mathf.Pow(r, 0.55f) + 0.012f * (1f - v), d = 0.128f * Mathf.Pow(r, 0.55f) + 0.012f * (1f - v);
            rim[i] = new Vector3(Mathf.Sin(open) * w, 0.02f + 0.385f * Mathf.Sin(up), Mathf.Cos(open) * d - 0.008f + 0.045f * v * Mathf.Cos(open));
        }
        s.Tube(0.0065f, 8, rim);
    }

    /// <summary>On the back, slanting up to the right shoulder.</summary>
    static void Quiver(Sculptor s, Color c)
    {
        s.Push(new Vector3(0.05f, 0.3f, -0.2f), new Vector3(8f, 0, -24f));
        s.Use(Skin.Leather, Leather, 0.6f).Lathe(14, 0f, -0.29f, 0.05f, -0.29f, 0.056f, -0.27f, 0.07f, 0.24f, 0.074f, 0.26f, 0.064f, 0.26f, 0.06f, 0.2f, 0f, 0.2f);
        s.Use(Skin.Metal, Gold, 0.65f);
        foreach (float y in new[] { -0.26f, 0.0f, 0.22f }) s.Lathe(14, 0.058f + (y + 0.27f) * 0.028f, y, 0.0625f + (y + 0.27f) * 0.028f, y + 0.004f, 0.0625f + (y + 0.27f) * 0.028f, y + 0.022f, 0.058f + (y + 0.27f) * 0.028f, y + 0.026f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.05f, r = i == 0 ? 0f : 0.036f;
            s.Push(new Vector3(Mathf.Cos(a) * r, 0.36f + (i % 3) * 0.02f, Mathf.Sin(a) * r), new Vector3((i % 3 - 1) * 5f, a * 50f, (i % 2 * 2 - 1) * 4f));
            s.Use(Skin.Wood, new Color(0.8f, 0.66f, 0.44f)).Rod(new Vector3(0, -0.2f, 0), 0.0055f, 0.28f, 6);
            Feathers(s, i % 3 == 0 ? Linen : Color.Lerp(c, Color.white, 0.2f), 0.028f, 0.1f);
            s.Pop();
        }
        s.Pop();
    }

    /// <summary>Three vanes round a shaft along Y, the nock at the top.</summary>
    public static void Feathers(Sculptor s, Color c, float wide, float length)
    {
        s.Use(Skin.Canvas, c, 0.4f);
        for (int i = 0; i < 3; i++)
        {
            float a = i * 2.094f;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            s.Sheet(2, 5, (u, v) => d * (0.004f + u * wide * Mathf.Sin(Mathf.Pow(v, 0.6f) * Mathf.PI * 0.92f)) + Vector3.up * (-0.035f + v * length - u * 0.012f), Vector3.Cross(d, Vector3.up));
        }
    }

    /// <summary>A decoy: the archer's colours, but a steel helmet and a shield.</summary>
    static void Squire(Figure.Part part, Color c, Sculptor s)
    {
        switch (part)
        {
            case Figure.Part.Torso:
                s.Use(Skin.Metal, Mail, 0.4f);
                Trunk(s, 1.03f, 1.03f);
                s.Use(Skin.Canvas, c, 0.4f); // tabard, front and back, with a pale cross
                for (int f = -1; f <= 1; f += 2)
                {
                    float side = f;
                    s.Use(Skin.Canvas, c, 0.4f).Sheet(12, 12, (u, v) =>
                    {
                        float x = (u - 0.5f) * 2f, y = Mathf.Lerp(0.53f, -0.33f, v), w = Mathf.Lerp(0.15f, 0.2f, v);
                        float bulge = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x * 0.62f)), flare = Mathf.Max(0f, v - 0.55f) * 0.09f + Mathf.Sin(x * 7f) * 0.012f * v;
                        return new Vector3(x * w, y, side * ((0.128f + 0.022f * Mathf.Sin(v * 4f)) * bulge + 0.012f + flare));
                    }, new Vector3(0, 0, side));
                    s.Use(Skin.Canvas, Linen, 0.4f).Sheet(2, 10, (u, v) => new Vector3((u - 0.5f) * 0.05f, Mathf.Lerp(0.44f, 0.12f, v), side * (0.147f + 0.022f * Mathf.Sin(Mathf.Lerp(0.42f, 1.9f, v)))), new Vector3(0, 0, side));
                    s.Sheet(8, 2, (u, v) => new Vector3((u - 0.5f) * 0.2f, 0.36f - v * 0.05f, side * (0.151f - (u - 0.5f) * (u - 0.5f) * 0.075f + 0.012f)), new Vector3(0, 0, side));
                }
                s.Use(Skin.Leather, DarkLeather, 0.6f).Loft(20, new Ring(0, 0.04f, 0, 0.196f, 0.168f, 0.1f), new Ring(0, 0.09f, 0, 0.192f, 0.166f, 0.1f));
                s.Use(Skin.Metal, Gold, 0.7f).Box(-0.028f, 0.028f, 0.04f, 0.09f, 0.16f, 0.178f, 0.006f);
                break;
            case Figure.Part.Head:
                s.Use(Skin.Metal, Mail, 0.4f).Loft(16, new Ring(0, -0.05f, -0.005f, 0.135f, 0.115f), new Ring(0, 0f, -0.005f, 0.105f, 0.1f), new Ring(0, 0.06f, 0, 0.088f, 0.09f), new Ring(0, 0.12f, 0, 0.09f, 0.1f));
                s.Use(Skin.Metal, Steel, 0.85f); // great helm: a bucket with a slightly pointed front
                s.Loft(24, new Ring(0, 0.055f, 0.008f, 0.104f, 0.124f, 0.15f), new Ring(0, 0.075f, 0.008f, 0.11f, 0.13f, 0.15f), new Ring(0, 0.215f, 0.004f, 0.113f, 0.13f, 0.15f), new Ring(0, 0.33f, 0f, 0.106f, 0.122f, 0.15f), new Ring(0, 0.385f, 0f, 0.09f, 0.104f, 0.1f), new Ring(0, 0.405f, 0f, 0.05f, 0.056f), new Ring(0, 0.41f, 0f, 0.002f, 0.002f));
                s.Use(Skin.Metal, Gold, 0.75f);
                s.Loft(24, new Ring(0, 0.232f, 0.004f, 0.118f, 0.136f, 0.15f), new Ring(0, 0.25f, 0.004f, 0.118f, 0.136f, 0.15f)).Box(-0.012f, 0.012f, 0.07f, 0.35f, 0.115f, 0.142f, 0.005f);
                s.Use(Skin.Plain, new Color(0.02f, 0.02f, 0.025f), 0.3f);
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Beam(new Vector3(k * 0.016f, 0.212f, 0.136f), new Vector3(k * 0.092f, 0.216f, 0.092f), 0.012f, 0.018f, 0.002f);
                    for (int i = 0; i < 6; i++) s.Ball(new Vector3(k * (0.03f + i % 3 * 0.02f), 0.12f + i / 3 * 0.028f, 0.13f - i % 3 * 0.009f), 0.0055f, 6);
                }
                s.Use(Skin.Canvas, c, 0.4f).Loft(8, new Ring(0, 0.4f, 0f, 0.02f, 0.026f), new Ring(0, 0.46f, -0.02f, 0.03f, 0.04f), new Ring(0, 0.5f, -0.08f, 0.03f, 0.036f), new Ring(0, 0.46f, -0.15f, 0.018f, 0.024f), new Ring(0, 0.4f, -0.18f, 0.004f, 0.006f)); // plume
                break;
            case Figure.Part.Thigh:
                s.Use(Skin.Metal, Mail, 0.4f);
                ThighShape(s);
                break;
            case Figure.Part.Shin:
                s.Use(Skin.Metal, Mail, 0.4f);
                ShinShape(s);
                s.Use(Skin.Metal, Steel, 0.8f).Ball(new Vector3(0, 0.005f, 0.026f), new Vector3(0.06f, 0.062f, 0.055f), 14);
                s.Loft(14, new Ring(0, -0.06f, 0.006f, 0.066f, 0.072f), new Ring(0, -0.14f, 0f, 0.069f, 0.078f), new Ring(0, -0.36f, 0.004f, 0.056f, 0.062f), new Ring(0, -0.4f, 0.006f, 0.062f, 0.07f));
                Boot(s, Skin.Metal, Steel, DarkLeather, -0.38f);
                break;
            case Figure.Part.UpperArm:
                s.Use(Skin.Metal, Mail, 0.4f);
                UpperArmShape(s, 1.05f);
                s.Use(Skin.Metal, Steel, 0.8f).Ball(new Vector3(0, 0.02f, 0), new Vector3(0.086f, 0.075f, 0.092f), 16);
                s.Loft(14, new Ring(0, -0.02f, 0, 0.082f, 0.088f), new Ring(0, -0.09f, 0, 0.074f, 0.08f));
                break;
            default:
                s.Use(Skin.Metal, Mail, 0.4f);
                ForearmShape(s);
                s.Use(Skin.Metal, Steel, 0.8f).Loft(14, new Ring(0, -0.04f, 0, 0.056f, 0.058f), new Ring(0, -0.08f, 0, 0.057f, 0.06f), new Ring(0, -0.2f, 0, 0.044f, 0.046f), new Ring(0, -0.235f, 0, 0.052f, 0.054f));
                s.Use(Skin.Leather, DarkLeather, 0.5f);
                Hand(s);
                break;
        }
    }

    /// <summary>A heater shield. Its back is at the origin, its face towards +Z.</summary>
    public static void Shield(Sculptor s, Color c, float size = 0.4f)
    {
        Vector3 P(float u, float v, float lift)
        {
            float x = u * 2f - 1f, half = v < 0.42f ? 1f : Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((v - 0.42f) / 0.58f, 1.9f)));
            return new Vector3(x * half * size * 0.5f, size * (0.55f - v * 1.2f), (1f - x * x * half * half) * size * 0.16f + lift);
        }
        s.Use(Skin.Plain, c, 0.62f).Sheet(14, 14, (u, v) => P(u, v, 0.012f), Vector3.forward);
        s.Use(Skin.Planks, Leather).Sheet(14, 14, (u, v) => P(u, v, 0f), Vector3.back);
        s.Use(Skin.Plain, Linen, 0.62f).Sheet(3, 14, (u, v) => { var p = P(0.5f + (u - 0.5f) * 0.2f, v * 0.985f, 0.014f); return p; }, Vector3.forward);
        s.Sheet(14, 3, (u, v) => P(u, 0.3f + v * 0.17f, 0.0145f), Vector3.forward);
        var rim = new Vector3[29];
        for (int i = 0; i < rim.Length; i++)
        {
            float t = i / 28f;
            rim[i] = t < 0.25f ? P(t * 4f, 0f, 0.006f) : t < 0.625f ? P(1f, (t - 0.25f) / 0.375f, 0.006f) : P(0f, 1f - (t - 0.625f) / 0.375f, 0.006f);
        }
        s.Use(Skin.Metal, Steel, 0.75f).Tube(size * 0.022f, 8, rim);
        s.Use(Skin.Metal, Gold, 0.75f).Ball(P(0.5f, 0.385f, 0.014f), new Vector3(0.12f, 0.12f, 0.08f) * size, 14);
    }
}
