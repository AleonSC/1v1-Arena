using UnityEngine;
using static Sculptor;

/// <summary>Archery Duel: the archers themselves, and the squires that pass for them.</summary>
public static partial class FigureArt
{
    static readonly Color Breeches = new Color(0.36f, 0.29f, 0.21f), Jerkin = new Color(0.3f, 0.19f, 0.12f), Beard = new Color(0.3f, 0.17f, 0.09f);

    static void Archer(Figure.Part part, bool left, Color c, Sculptor s)
    {
        var tunic = Dark(c, 0.8f);
        switch (part)
        {
            case Figure.Part.Torso: ArcherTorso(s, c, tunic); break;
            case Figure.Part.Head:
                var head = Face(s, SkinTone, Beard, 0.55f);
                ArcherBeard(s, head);
                s.Use(Skin.Plain, Beard, 0.3f); // hair under the hood
                head.Lay(s, 34, 8, 0.009f, (u, v) => { float a = Mathf.Lerp(-150f, 150f, u); return new Vector2(a, Mathf.Lerp(0.285f - 0.09f * Step(38f, 75f, Mathf.Abs(a)) + 0.008f * Mathf.Sin(a * 0.11f), 0.325f, v)); }, (u, v) => 0.0016f * Mathf.Sin(u * 130f + v * 3f));
                head.Skin(s, 40, 10, 0.306f, off: 0.0085f);
                Hood(s, Dark(c, 0.55f));
                break;
            case Figure.Part.Thigh:
                s.Use(Skin.Cloth, Breeches, 0.38f);
                // Kneeling, the top of the leg comes out from under the tunic behind, so it's in the tunic's colour.
                ThighForm(1.03f, (a, y) => Creases(a, y, -0.42f, 0.06f, 0.003f) + Folds(a, y, 0.0022f, 2f)).Skin(s, 22, 36, color: (a, y) => y > -0.12f ? tunic : Breeches);
                Skirt(s, tunic, 0.225f, Gold);
                if (left) break;
                s.Use(Skin.Leather, DarkLeather, 0.5f); // knife in its sheath
                s.Push(new Vector3(0.118f, -0.06f, -0.03f), new Vector3(-6f, 0, 7f));
                s.Loft(12, new Ring(0, -0.2f, 0, 0.003f, 0.004f), new Ring(0, -0.19f, 0, 0.007f, 0.012f), new Ring(0, -0.05f, 0, 0.01f, 0.019f), new Ring(0, 0f, 0, 0.012f, 0.021f));
                s.Use(Skin.Metal, Gold, 0.7f).Loft(12, new Ring(0, -0.006f, 0, 0.0135f, 0.0225f), new Ring(0, 0.006f, 0, 0.0135f, 0.0225f)).Block(new Vector3(0, 0.014f, 0), new Vector3(0.014f, 0.01f, 0.062f), 0.004f);
                s.Use(Skin.Wood, new Color(0.42f, 0.26f, 0.15f), 0.6f).Loft(10, new Ring(0, 0.018f, 0, 0.0085f, 0.011f), new Ring(0, 0.055f, 0, 0.0105f, 0.0135f), new Ring(0, 0.095f, 0, 0.009f, 0.0115f)).Use(Skin.Metal, Gold, 0.7f).Ball(new Vector3(0, 0.101f, 0), new Vector3(0.0125f, 0.009f, 0.0145f), 12);
                s.Pop();
                break;
            case Figure.Part.Shin:
                s.Use(Skin.Cloth, Breeches, 0.38f);
                ShinForm(1.03f, (a, y) => Creases(a, y, -0.01f, 0.05f, 0.0028f)).Skin(s, 22, 14, -0.14f);
                var boot = new Form((a, y) => Creases(a, y, -0.38f, 0.05f, 0.0032f) + Folds(a, y, 0.0014f), new Ring(0, -0.455f, 0, 0.041f, 0.047f), new Ring(0, -0.41f, 0, 0.0425f, 0.049f), new Ring(0, -0.33f, -0.003f, 0.047f, 0.054f), new Ring(0, -0.22f, -0.01f, 0.057f, 0.065f), new Ring(0, -0.12f, -0.012f, 0.064f, 0.073f), new Ring(0, -0.07f, -0.008f, 0.066f, 0.074f));
                s.Use(Skin.Leather, Leather, 0.5f);
                boot.Skin(s, 24, 28);
                s.Use(Skin.Leather, new Color(0.45f, 0.31f, 0.2f), 0.42f); // turned-over top
                boot.Drape(s, 24, 5, 0.006f, (u, v) => new Vector2(u * 360f - 180f, Mathf.Lerp(-0.072f, -0.145f - 0.012f * Mathf.Cos(u * Mathf.PI * 2f), v)), (u, v) => 0.003f + 0.007f * v, true);
                s.Use(Skin.Leather, DarkLeather, 0.5f);
                foreach (float y in new[] { -0.215f, -0.325f })
                {
                    boot.Band(s, y - 0.009f, y + 0.009f, 0.005f);
                    s.Use(Skin.Metal, Gold, 0.65f);
                    boot.Perch(s, 62f, y, 0.005f); s.Block(Vector3.zero, new Vector3(0.022f, 0.026f, 0.007f), 0.003f); s.Pop();
                    s.Use(Skin.Leather, DarkLeather, 0.5f);
                }
                break;
            case Figure.Part.Foot:
                Boot(s, Skin.Leather, Leather, DarkLeather, 0.5f);
                s.Use(Skin.Leather, DarkLeather, 0.5f); // strap over the instep
                s.Loft(20, Vector3.right, new[] { new Ring(0, 0.004f, -0.05f, 0.0445f, 0.012f, 0.3f), new Ring(0, 0f, -0.02f, 0.0485f, 0.0125f, 0.3f), new Ring(0, -0.008f, 0.04f, 0.0475f, 0.0125f, 0.3f), new Ring(0, -0.012f, 0.056f, 0.044f, 0.01f, 0.3f) });
                break;
            case Figure.Part.UpperArm:
                s.Use(Skin.Cloth, tunic, 0.38f);
                UpperArmForm(1.12f, (a, y) => Creases(a, y, -0.27f, 0.06f, 0.0036f) + Folds(a, y, 0.0028f, 1f)).Skin(s, 24, 34);
                break;
            case Figure.Part.Forearm:
                var sleeve = ForearmForm(1.1f, (a, y) => Creases(a, y, -0.03f, 0.05f, 0.0035f, 0.6f) + 0.006f * Hill(y, -0.055f, 0.025f));
                s.Use(Skin.Cloth, tunic, 0.38f);
                sleeve.Skin(s, 24, 16, -0.1f);
                s.Use(Skin.Cloth, Linen, 0.38f);
                sleeve.Skin(s, 20, 10, -99f, -0.09f, -0.002f);
                Bracer(s);
                break;
            default:
                var glove = new Color(0.42f, 0.28f, 0.18f);
                s.Use(Skin.Leather, glove, 0.45f);
                Hand(s, true, 1.04f);
                Cuff(s, glove, tunic);
                break;
        }
    }

    /// <summary>
    /// The end of a glove that floats, from the wrist up +Y: a strap, a hem in the player's colour and a rounded end,
    /// as no arm comes out of it.
    /// </summary>
    public static void Cuff(Sculptor s, Color glove, Color hem)
    {
        s.Use(Skin.Leather, glove, 0.5f).Loft(20, new Ring(0, -0.01f, 0, 0.028f, 0.028f), new Ring(0, 0.02f, 0, 0.032f, 0.032f), new Ring(0, 0.044f, 0, 0.036f, 0.036f));
        s.Use(Skin.Leather, DarkLeather, 0.5f).Loft(20, new Ring(0, -0.004f, 0, 0.029f, 0.029f), new Ring(0, 0f, 0, 0.0335f, 0.0335f), new Ring(0, 0.012f, 0, 0.035f, 0.035f), new Ring(0, 0.016f, 0, 0.031f, 0.031f));
        s.Use(Skin.Cloth, Gold, 0.6f).Loft(20, new Ring(0, 0.03f, 0, 0.033f, 0.033f), new Ring(0, 0.032f, 0, 0.0375f, 0.0375f), new Ring(0, 0.037f, 0, 0.038f, 0.038f), new Ring(0, 0.039f, 0, 0.035f, 0.035f));
        s.Use(Skin.Cloth, hem, 0.45f).Loft(20, new Ring(0, 0.036f, 0, 0.035f, 0.035f), new Ring(0, 0.04f, 0, 0.0395f, 0.0395f), new Ring(0, 0.054f, 0, 0.0405f, 0.0405f), new Ring(0, 0.06f, 0, 0.037f, 0.037f));
        s.Use(Skin.Leather, glove, 0.5f).Loft(20, new Ring(0, 0.054f, 0, 0.036f, 0.036f), new Ring(0, 0.062f, 0, 0.034f, 0.034f), new Ring(0, 0.07f, 0, 0.0285f, 0.0285f), new Ring(0, 0.076f, 0, 0.018f, 0.018f), new Ring(0, 0.078f, 0, 0.002f, 0.002f));
    }

    /// <summary>Half of a tunic's skirt. It hangs from the thigh, so it moves with the leg.</summary>
    static void Skirt(Sculptor s, Color c, float length, Color hem)
    {
        var skirt = new Form((a, y) => (0.0045f * Mathf.Sin(a * Mathf.Deg2Rad * 7f + 0.6f) + 0.003f * Mathf.Sin(a * Mathf.Deg2Rad * 4f + 2f)) * Step(-0.02f, -0.2f, y),
            new Ring(0.002f, -0.3f, 0.004f, 0.128f, 0.158f, 0.22f), new Ring(-0.002f, -0.2f, 0.003f, 0.12f, 0.147f, 0.25f), new Ring(-0.006f, -0.1f, 0.002f, 0.111f, 0.135f, 0.25f), new Ring(-0.012f, -0.03f, 0f, 0.1f, 0.12f, 0.2f), new Ring(-0.02f, 0.02f, 0f, 0.076f, 0.095f, 0.1f), new Ring(-0.022f, 0.05f, 0f, 0.05f, 0.065f));
        s.Use(Skin.Cloth, c, 0.38f);
        skirt.Drape(s, 36, 12, 0.004f, (u, v) => new Vector2(u * 360f - 180f, Mathf.Lerp(0.04f, -length, v)), round: true);
        s.Use(Skin.Cloth, hem, 0.5f);
        skirt.Drape(s, 36, 2, 0.009f, (u, v) => new Vector2(u * 360f - 180f, Mathf.Lerp(-length + 0.018f, -length - 0.003f, v)), (u, v) => -0.0025f, true);
    }

    static void ArcherTorso(Sculptor s, Color c, Color tunic)
    {
        var body = Trunk(1.05f, 1.05f, (a, y) => Folds(a, y, 0.0026f) + Creases(a, y, 0.12f, 0.05f, 0.003f) + 0.004f * Hill(Mathf.Abs(a), 32f, 24f) * Hill(y, 0.4f, 0.05f));
        s.Use(Skin.Cloth, tunic, 0.38f);
        body.Skin(s, 32, 34, 0.04f);
        body.Skin(s, 32, 14, -99f, 0.07f, 0.011f);

        // Leather jerkin: overlapping bands riveted at the front and back.
        s.Use(Skin.Leather, Jerkin, 0.48f);
        body.Drape(s, 40, 16, 0.009f, (u, v) => new Vector2(u * 360f - 180f, Mathf.Lerp(0.475f - 0.045f * Hill(Mathf.Abs(u * 360f - 180f), 90f, 26f) - 0.03f * Hill(u * 360f - 180f, 0f, 24f), -0.03f, v)), (u, v) => 0.004f + 0.017f * Step(0.74f, 1f, v), true);
        body.Base = 0.012f;
        for (int i = 0; i < 5; i++)
        {
            float y = 0.11f + i * 0.066f;
            s.Use(Skin.Leather, Jerkin, 0.52f);
            body.Lay(s, 28, 5, 0.0055f, (u, v) => new Vector2(Mathf.Lerp(-64f, 64f, u), y + v * 0.074f - 0.014f * Hill(u, 0.5f, 0.2f)), (u, v) => 0.004f * (1f - v));
            s.Use(Skin.Metal, Gold, 0.65f);
            foreach (float turn in new[] { -56f, -30f, 30f, 56f }) { body.Perch(s, turn, y + 0.018f, 0.0095f); s.Ball(Vector3.zero, new Vector3(0.0062f, 0.0062f, 0.004f), 8); s.Pop(); }
        }
        s.Use(Skin.Leather, DarkLeather, 0.5f); // lacing down the front
        for (int i = 0; i < 7; i++) { float y = 0.12f + i * 0.047f; for (int k = -1; k <= 1; k += 2) body.Strap(s, 0.006f, 0.0125f + (k > 0 ? 0.0015f : 0f), 6, new Vector2(-k * 9f, y), new Vector2(0, y + 0.018f), new Vector2(k * 9f, y + 0.036f)); }

        // Belt: a ring buckle with the loose end hanging down, a pouch and a horn of arrowheads.
        body.Base = 0.004f;
        s.Use(Skin.Leather, DarkLeather, 0.55f);
        body.Band(s, 0.03f, 0.078f, 0.018f, 30);
        body.Base = 0.02f;
        s.Use(Skin.Leather, DarkLeather, 0.55f);
        body.Strap(s, 0.03f, 0.006f, 10, new Vector2(-6f, 0.056f), new Vector2(8f, 0.05f), new Vector2(15f, 0.02f), new Vector2(17f, -0.06f));
        s.Use(Skin.Metal, Gold, 0.72f);
        body.Perch(s, 0f, 0.054f, 0.007f); s.Push(Vector3.zero, new Vector3(90f, 0, 0)).Lathe(24, 0.032f, 0f, 0.0295f, 0.005f, 0.0255f, 0.0065f, 0.0215f, 0.005f, 0.019f, 0f).Pop().Bar(new Vector3(-0.026f, 0, 0.005f), new Vector3(0.03f, 0, 0.006f), 0.0032f, 8); s.Pop();
        s.Use(Skin.Leather, Leather, 0.5f);
        body.Perch(s, -48f, 0.004f, 0f); Pouch(s, 0.088f, 0.1f, 0.045f); s.Pop();
        body.Base = 0f;

        // Baldric for the quiver.
        s.Use(Skin.Leather, Leather, 0.55f);
        body.Base = 0.017f;
        body.Strap(s, 0.036f, 0.007f, 34, new Vector2(118f, 0.52f), new Vector2(78f, 0.56f), new Vector2(38f, 0.5f), new Vector2(4f, 0.36f), new Vector2(-38f, 0.23f), new Vector2(-80f, 0.15f), new Vector2(-126f, 0.13f));
        s.Use(Skin.Metal, Gold, 0.7f);
        body.Perch(s, 15f, 0.41f, 0.007f, 40f); s.Block(Vector3.zero, new Vector3(0.05f, 0.03f, 0.007f), 0.003f); s.Pop();
        body.Base = 0f;

        // Cloak down the back, hung from a mantle over the shoulders that ends in points.
        var shade = Dark(c, 0.55f);
        var cloak = new Form((a, y) => (0.013f * Mathf.Sin(a * Mathf.Deg2Rad * 9f) + 0.007f * Mathf.Sin(a * Mathf.Deg2Rad * 5f + 1f)) * Step(0.5f, 0f, y),
            new Ring(0, -0.42f, -0.05f, 0.27f, 0.19f), new Ring(0, -0.1f, -0.04f, 0.245f, 0.175f), new Ring(0, 0.2f, -0.025f, 0.225f, 0.165f), new Ring(0, 0.4f, -0.015f, 0.225f, 0.16f), new Ring(0, 0.5f, -0.012f, 0.21f, 0.14f), new Ring(0, 0.555f, -0.014f, 0.16f, 0.11f), new Ring(0, 0.6f, -0.014f, 0.1f, 0.09f));
        s.Use(Skin.Canvas, shade, 0.36f);
        cloak.Drape(s, 40, 22, 0.004f, (u, v) => new Vector2(Mathf.Lerp(112f, 248f, u), Mathf.Lerp(0.56f, -0.4f, v)));
        s.Use(Skin.Cloth, Gold, 0.5f);
        cloak.Drape(s, 40, 2, 0.009f, (u, v) => new Vector2(Mathf.Lerp(112f, 248f, u), Mathf.Lerp(-0.38f, -0.403f, v)), (u, v) => -0.0025f);

        var mantle = new Form((a, y) => (0.007f * Mathf.Sin(a * Mathf.Deg2Rad * 8f) + 0.004f * Mathf.Sin(a * Mathf.Deg2Rad * 5f + 2f)) * Step(0.6f, 0.47f, y),
            new Ring(0, 0.36f, 0f, 0.292f, 0.2f), new Ring(0, 0.45f, -0.004f, 0.278f, 0.186f), new Ring(0, 0.51f, -0.008f, 0.276f, 0.163f), new Ring(0, 0.55f, -0.012f, 0.246f, 0.136f), new Ring(0, 0.578f, -0.012f, 0.196f, 0.116f), new Ring(0, 0.6f, -0.01f, 0.145f, 0.106f), new Ring(0, 0.62f, -0.008f, 0.118f, 0.104f), new Ring(0, 0.64f, -0.006f, 0.113f, 0.107f));
        s.Use(Skin.Cloth, shade, 0.36f);
        float Hem(float turn) => 0.445f - 0.03f * Mathf.Abs(Mathf.Sin(turn * Mathf.Deg2Rad * 4f)) + 0.035f * Hill(Mathf.Abs(turn), 90f, 30f);
        mantle.Drape(s, 64, 14, 0.005f, (u, v) => new Vector2(u * 360f - 180f, Mathf.Lerp(0.632f, Hem(u * 360f - 180f), v)), round: true);
        s.Use(Skin.Cloth, Gold, 0.5f);
        mantle.Drape(s, 64, 2, 0.0095f, (u, v) => { float a = u * 360f - 180f; return new Vector2(a, Hem(a) + 0.013f - v * 0.016f); }, (u, v) => -0.0025f, true);
        s.Use(Skin.Metal, Gold, 0.72f); // brooch
        mantle.Perch(s, 0f, 0.572f, 0.006f); s.Ball(Vector3.zero, new Vector3(0.024f, 0.024f, 0.009f), 18).Use(Skin.Plain, Color.Lerp(c, Color.white, 0.15f), 1f).Ball(new Vector3(0, 0, 0.006f), new Vector3(0.013f, 0.013f, 0.008f), 14); s.Pop();

        Quiver(s, c);
    }

    static void ArcherBeard(Sculptor s, Form head)
    {
        float Strands(float a, float y) => 0.0016f * Mathf.Sin(a * 1.05f + 2.4f * Mathf.Sin(y * 90f)) + 0.001f * Mathf.Sin(a * 0.5f + y * 160f);
        s.Use(Skin.Plain, Beard, 0.28f);
        head.Lay(s, 52, 14, 0.0075f, (u, v) =>
        {
            float a = Mathf.Lerp(-98f, 98f, u), side = Mathf.Abs(a);
            float top = 0.1405f + 0.026f * Step(9f, 30f, side) + 0.02f * Step(34f, 62f, side) + 0.05f * Step(64f, 92f, side), low = 0.086f + 0.022f * Step(30f, 80f, side) + 0.05f * Step(80f, 98f, side);
            return new Vector2(a, Mathf.Lerp(low, top, v));
        }, (u, v) =>
        {
            float a = Mathf.Lerp(-98f, 98f, u);
            return Strands(a, v * 0.06f) + 0.013f * Hill(a, 0f, 26f) * (1f - v) - 0.0045f * Step(0.55f, 1f, v) - 0.003f * Step(50f, 95f, Mathf.Abs(a));
        }, 0.03f);
        for (int k = -1; k <= 1; k += 2) s.Loft(8, Vector3.up, new[] { new Ring(head.At(k * 0.5f, 0.1705f, 0f), 0.0035f), new Ring(head.At(k * 8f, 0.1695f, 0.0018f), 0.0052f), new Ring(head.At(k * 18f, 0.164f, 0.002f), 0.005f), new Ring(head.At(k * 26f, 0.153f, 0.002f), 0.0036f), new Ring(head.At(k * 29f, 0.144f, 0.002f), 0.0012f) }); // moustache
    }

    /// <summary>A deep hood. Its sections stand across the head: +Y runs forwards to the opening, turn 180 is the top.</summary>
    static void Hood(Sculptor s, Color c)
    {
        s.Push(Vector3.zero, new Vector3(90f, 0, 0));
        var hood = new Form((a, y) => 0.004f * Mathf.Sin(a * Mathf.Deg2Rad * 6f + y * 26f) * Step(-0.17f, -0.05f, y) + 0.003f * Mathf.Sin(y * 70f + Mathf.Abs(a) * 0.03f) * Hill(Mathf.Abs(a), 60f, 50f),
            new Ring(0, -0.215f, -0.2f, 0.002f, 0.002f), new Ring(0, -0.2f, -0.205f, 0.024f, 0.03f), new Ring(0, -0.165f, -0.215f, 0.06f, 0.078f), new Ring(0, -0.12f, -0.214f, 0.09f, 0.125f), new Ring(0, -0.06f, -0.208f, 0.109f, 0.163f),
            new Ring(0, 0f, -0.204f, 0.1145f, 0.18f), new Ring(0, 0.06f, -0.2f, 0.1125f, 0.184f), new Ring(0, 0.105f, -0.198f, 0.106f, 0.18f), new Ring(0, 0.14f, -0.196f, 0.097f, 0.171f));
        // The opening leans: further forward over the brow than under the chin.
        float Rim(float turn) => 0.075f + 0.052f * Step(70f, 180f, Mathf.Abs(turn)) - 0.012f * Hill(Mathf.Abs(turn), 95f, 30f);
        s.Use(Skin.Cloth, c, 0.36f);
        hood.Drape(s, 44, 22, 0.006f, (u, v) => { float a = u * 360f - 180f; return new Vector2(a, Mathf.Lerp(-0.2145f, Rim(a), Mathf.Pow(v, 0.8f))); }, round: true);
        s.Use(Skin.Cloth, Gold, 0.5f);
        hood.Drape(s, 44, 2, 0.011f, (u, v) => { float a = u * 360f - 180f; return new Vector2(a, Rim(a) - 0.012f + v * 0.015f); }, (u, v) => -0.0025f, true);
        s.Pop();
    }

    /// <summary>On the back, slanting up to the right shoulder.</summary>
    static void Quiver(Sculptor s, Color c)
    {
        s.Push(new Vector3(0.06f, 0.29f, -0.245f), new Vector3(7f, 0, -24f));
        var tube = new Form(null, new Ring(0, -0.3f, 0, 0.044f, 0.036f, 0.1f), new Ring(0, -0.285f, 0, 0.052f, 0.043f, 0.1f), new Ring(0, 0f, 0, 0.061f, 0.05f, 0.1f), new Ring(0, 0.25f, 0, 0.071f, 0.058f, 0.1f));
        s.Use(Skin.Leather, Leather, 0.55f);
        tube.Skin(s, 26, 10);
        tube.Drape(s, 26, 3, 0.005f, (u, v) => new Vector2(u * 360f - 180f, Mathf.Lerp(0.15f, 0.25f, v)), (u, v) => 0f, true);
        s.Use(Skin.Leather, DarkLeather, 0.5f);
        tube.Band(s, -0.302f, -0.25f, 0.005f, 26); tube.Band(s, -0.03f, 0.0f, 0.005f, 26); tube.Band(s, 0.2f, 0.248f, 0.008f, 26);
        s.Use(Skin.Metal, Gold, 0.65f);
        tube.Base = 0.006f;
        for (int i = 0; i < 12; i++) { tube.Perch(s, i * 30f, 0.224f, 0.002f); s.Ball(Vector3.zero, new Vector3(0.0055f, 0.0055f, 0.0035f), 8); s.Pop(); }
        tube.Lay(s, 165f, 195f, -0.2f, -0.08f, 0.004f, 5, 5, corner: 0.5f); // badge
        tube.Base = 0f;
        s.Use(Skin.Plain, new Color(0.05f, 0.035f, 0.025f), 0.2f).Loft(20, new Ring(0, 0.2f, 0, 0.064f, 0.052f), new Ring(0, 0.205f, 0, 0.064f, 0.052f));
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.79f, r = i == 0 ? 0f : 0.038f;
            s.Push(new Vector3(Mathf.Cos(a) * r * 1.1f, 0.35f + (i * 5 % 7) * 0.009f, Mathf.Sin(a) * r * 0.85f), new Vector3((i % 3 - 1) * 4f, a * 50f, (i % 2 * 2 - 1) * 3f));
            s.Use(Skin.Wood, new Color(0.8f, 0.66f, 0.44f)).Rod(new Vector3(0, -0.15f, 0), 0.005f, 0.23f, 8);
            s.Use(Skin.Cloth, i % 3 == 0 ? Gold : c, 0.5f).Rod(new Vector3(0, -0.055f, 0), 0.0056f, 0.012f, 8);
            Feathers(s, i % 3 == 0 ? Linen : Color.Lerp(c, Color.white, 0.2f), 0.026f, 0.1f);
            s.Pop();
        }
        s.Pop();
    }

    /// <summary>Laced leather round the lower arm, which hangs down -Y.</summary>
    public static void Bracer(Sculptor s)
    {
        var arm = ForearmForm(1.12f);
        s.Use(Skin.Leather, Leather, 0.52f);
        arm.Drape(s, 26, 8, 0.0055f, (u, v) => new Vector2(u * 360f - 180f, Mathf.Lerp(-0.255f, -0.075f - 0.022f * Mathf.Cos(u * Mathf.PI * 2f), v)), (u, v) => 0.002f + 0.004f * Mathf.Abs(v - 0.45f), true);
        arm.Base = 0.006f;
        s.Use(Skin.Leather, new Color(0.45f, 0.3f, 0.19f), 0.5f);
        arm.Lay(s, 40f, 140f, -0.235f, -0.095f, 0.004f, 10, 8, corner: 0.4f);
        s.Use(Skin.Leather, DarkLeather, 0.5f);
        arm.Band(s, -0.252f, -0.236f, 0.0035f); arm.Band(s, -0.112f, -0.094f, 0.0035f);
        for (int i = 0; i < 5; i++) for (int k = -1; k <= 1; k += 2) { float y = -0.23f + i * 0.025f; arm.Strap(s, 0.005f, 0.0045f + (k > 0 ? 0.001f : 0f), 5, new Vector2(-90f - k * 18f, y), new Vector2(-90f, y + 0.01f), new Vector2(-90f + k * 18f, y + 0.02f)); }
        s.Use(Skin.Metal, Gold, 0.65f);
        arm.Base = 0.0105f;
        foreach (var p in new[] { new Vector2(52f, -0.22f), new Vector2(128f, -0.22f), new Vector2(52f, -0.125f), new Vector2(128f, -0.125f) }) { arm.Perch(s, p.x, p.y); s.Ball(Vector3.zero, new Vector3(0.005f, 0.005f, 0.0032f), 8); s.Pop(); }
        arm.Base = 0f;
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

    // ---------------------------------------------------------------- squires

    /// <summary>A decoy: the archer's colours, but a steel helmet and a tabard.</summary>
    static void Squire(Figure.Part part, Color c, Sculptor s)
    {
        var cloth = Dark(c, 0.86f);
        switch (part)
        {
            case Figure.Part.Torso:
                var body = Trunk(1.06f, 1.06f);
                s.Use(Skin.Metal, Mail, 0.4f);
                body.Skin(s, 32, 26);
                // Tabard: over the head and down both sides, with a pale cross.
                Vector2 Tabard(float u, float v, float middle) => new Vector2(middle + (u * 2f - 1f) * Mathf.Lerp(50f, 74f, Step(0f, 0.45f, v)), Mathf.Lerp(0.56f, -0.1f, v));
                foreach (float middle in new[] { 0f, 180f })
                {
                    float m = middle;
                    s.Use(Skin.Canvas, cloth, 0.38f);
                    body.Drape(s, 26, 26, 0.005f, (u, v) => Tabard(u, v, m), (u, v) => 0.006f + 0.004f * Mathf.Sin(u * 22f) * v);
                    body.Base = 0.0105f;
                    s.Use(Skin.Canvas, Linen, 0.38f);
                    body.Lay(s, 3, 16, 0.0035f, (u, v) => new Vector2(m + (u - 0.5f) * 19f, Mathf.Lerp(0.15f, 0.475f, v)), (u, v) => 0.004f);
                    body.Lay(s, 18, 3, 0.004f, (u, v) => new Vector2(m + (u - 0.5f) * 84f, Mathf.Lerp(0.335f, 0.39f, v)), (u, v) => 0.004f);
                    body.Base = 0f;
                }
                s.Use(Skin.Leather, DarkLeather, 0.55f);
                body.Band(s, 0.035f, 0.08f, 0.022f, 30);
                s.Use(Skin.Metal, Gold, 0.72f);
                body.Perch(s, 0f, 0.0575f, 0.022f); s.Block(Vector3.zero, new Vector3(0.056f, 0.05f, 0.009f), 0.004f).Use(Skin.Leather, DarkLeather, 0.5f).Block(new Vector3(0, 0, 0.002f), new Vector3(0.036f, 0.03f, 0.009f), 0.003f); s.Pop();
                s.Use(Skin.Leather, Leather, 0.5f);
                body.Perch(s, 62f, 0.01f, 0.018f); Pouch(s, 0.075f, 0.085f, 0.04f); s.Pop();
                break;
            case Figure.Part.Head:
                s.Use(Skin.Metal, Mail, 0.4f); // mail coif over the shoulders
                new Form((a, y) => 0.004f * Mathf.Sin(a * Mathf.Deg2Rad * 7f) * Step(0.05f, -0.03f, y), new Ring(0, -0.045f, -0.01f, 0.168f, 0.126f), new Ring(0, -0.01f, -0.01f, 0.152f, 0.12f), new Ring(0, 0.03f, -0.008f, 0.113f, 0.107f), new Ring(0, 0.075f, -0.002f, 0.093f, 0.1f), new Ring(0, 0.12f, 0f, 0.09f, 0.1f)).Drape(s, 36, 10, 0.006f, (u, v) => new Vector2(u * 360f - 180f, Mathf.Lerp(0.12f, -0.042f, v)), round: true);
                // Great helm: a bucket with a keel down the front.
                var helm = new Form((a, y) => 0.013f * Hill(a, 0f, 13f) * Step(0.36f, 0.3f, y), new Ring(0, 0.062f, 0.006f, 0.1f, 0.112f, 0.1f), new Ring(0, 0.072f, 0.006f, 0.106f, 0.12f, 0.1f), new Ring(0, 0.15f, 0.004f, 0.111f, 0.126f, 0.1f), new Ring(0, 0.235f, 0.002f, 0.1125f, 0.128f, 0.1f), new Ring(0, 0.32f, 0f, 0.106f, 0.12f, 0.1f), new Ring(0, 0.365f, -0.002f, 0.092f, 0.104f, 0.05f), new Ring(0, 0.388f, -0.003f, 0.062f, 0.07f), new Ring(0, 0.396f, -0.004f, 0.002f, 0.002f));
                s.Use(Skin.Metal, Steel, 0.74f);
                helm.Skin(s, 48, 26, keen: 0.4f);
                helm.Band(s, 0.06f, 0.08f, 0.004f, 40); helm.Band(s, 0.318f, 0.338f, 0.0035f, 40);
                s.Use(Skin.Plain, new Color(0.015f, 0.015f, 0.02f), 0.2f); // eye slits and breathing holes
                for (int k = -1; k <= 1; k += 2)
                {
                    helm.Lay(s, 10, 2, 0.0018f, (u, v) => new Vector2(k * Mathf.Lerp(11f, 58f, u), Mathf.Lerp(0.2155f, 0.2285f, v)));
                    for (int i = 0; i < 12; i++) { helm.Perch(s, k * (18f + i % 4 * 10f + i / 4 % 2 * 5f), 0.11f + i / 4 * 0.021f, 0.0004f); s.Ball(Vector3.zero, new Vector3(0.0042f, 0.0042f, 0.0012f), 8); s.Pop(); }
                }
                s.Use(Skin.Metal, Gold, 0.72f);
                helm.Lay(s, 24, 2, 0.0045f, (u, v) => new Vector2(Mathf.Lerp(-76f, 76f, u), Mathf.Lerp(0.236f, 0.25f, v)));
                helm.Lay(s, 24, 1, 0.0045f, (u, v) => new Vector2(Mathf.Lerp(-76f, 76f, u), Mathf.Lerp(0.198f, 0.208f, v)));
                helm.Lay(s, 2, 18, 0.0055f, (u, v) => new Vector2(Mathf.Lerp(-6.5f, 6.5f, u), Mathf.Lerp(0.085f, 0.33f, v)));
                for (int i = 0; i < 16; i++) { helm.Perch(s, i * 22.5f, 0.328f, 0.0035f); s.Ball(Vector3.zero, new Vector3(0.0045f, 0.0045f, 0.003f), 8); s.Pop(); }
                // Plume.
                s.Rod(new Vector3(0, 0.385f, -0.01f), 0.013f, 0.03f, 14, 0.009f);
                s.Use(Skin.Canvas, c, 0.4f);
                for (int i = 0; i < 5; i++) { float x = (i - 2) * 0.014f, k = 1f - Mathf.Abs(i - 2) * 0.14f; Cord(s, 8, 0.014f, 0.007f, new Vector3(x * 0.2f, 0.408f, -0.01f), new Vector3(x * 0.8f, 0.408f + 0.075f * k, -0.03f), new Vector3(x * 1.4f, 0.408f + 0.088f * k, -0.085f), new Vector3(x * 1.8f, 0.408f + 0.045f * k, -0.14f), new Vector3(x * 2f, 0.408f - 0.03f * k, -0.17f)); }
                break;
            case Figure.Part.Thigh:
                s.Use(Skin.Metal, Mail, 0.4f);
                var thigh = ThighForm(1.02f);
                thigh.Skin(s, 24, 22);
                s.Use(Skin.Metal, Steel, 0.72f);
                thigh.Lay(s, -78f, 78f, -0.4f, -0.16f, 0.009f, 14, 10, corner: 0.15f);
                Skirt(s, cloth, 0.27f, Linen);
                break;
            case Figure.Part.Shin:
                s.Use(Skin.Metal, Mail, 0.4f);
                ShinForm(1f).Skin(s, 24, 14, -0.2f);
                s.Use(Skin.Metal, Steel, 0.72f);
                new Form((a, y) => 0.005f * Hill(a, 0f, 16f), new Ring(0, -0.445f, 0.002f, 0.048f, 0.056f), new Ring(0, -0.42f, 0.001f, 0.045f, 0.052f), new Ring(0, -0.33f, -0.003f, 0.049f, 0.056f), new Ring(0, -0.2f, -0.012f, 0.062f, 0.071f), new Ring(0, -0.1f, -0.012f, 0.066f, 0.075f), new Ring(0, -0.072f, -0.008f, 0.061f, 0.069f)).Skin(s, 28, 22);
                new Form((a, y) => 0.012f * Hill(a, 0f, 26f) * Hill(y, 0f, 0.03f), new Ring(0, -0.075f, 0.006f, 0.05f, 0.052f), new Ring(0, -0.065f, 0.006f, 0.061f, 0.064f), new Ring(0, -0.02f, 0.01f, 0.069f, 0.071f), new Ring(0, 0.03f, 0.008f, 0.061f, 0.064f), new Ring(0, 0.06f, 0.004f, 0.036f, 0.04f), new Ring(0, 0.068f, 0.002f, 0.002f, 0.002f)).Skin(s, 28, 18); // knee cop
                s.Use(Skin.Metal, Gold, 0.7f);
                s.Bar(new Vector3(0.066f, -0.005f, 0.008f), new Vector3(0.076f, -0.005f, 0.008f), 0.014f, 14);
                break;
            case Figure.Part.Foot:
                Boot(s, Skin.Metal, Steel, DarkLeather, 0.72f);
                s.Push(Vector3.zero, new Vector3(90f, 0, 0));
                s.Use(Skin.Metal, Steel, 0.72f);
                for (int i = 0; i < 5; i++) // overlapping plates down the foot
                {
                    float y = 0.035f + i * 0.031f;
                    new Form(null, new Ring(0, y - 0.004f, 0.034f + i * 0.0045f, 0.044f + 0.001f * i, 0.047f - i * 0.0055f, 0.15f), new Ring(0, y, 0.034f + i * 0.0045f, 0.0495f + 0.0005f * i, 0.0505f - i * 0.006f, 0.15f), new Ring(0, y + 0.02f, 0.037f + i * 0.0045f, 0.0475f + 0.0005f * i, 0.0445f - i * 0.0055f, 0.15f)).Lay(s, 95f, 265f, y - 0.002f, y + 0.019f, 0.001f, 16, 2, corner: 0f);
                }
                s.Pop();
                break;
            case Figure.Part.UpperArm:
                s.Use(Skin.Metal, Mail, 0.4f);
                UpperArmForm(1.06f).Skin(s, 24, 22);
                s.Use(Skin.Metal, Steel, 0.72f);
                for (int i = 0; i < 3; i++) // pauldron
                {
                    float y = -0.095f + i * 0.036f, k = 1f + i * 0.045f;
                    new Form(null, new Ring(0, y - 0.018f, 0, 0.067f * k, 0.074f * k), new Ring(0, y - 0.012f, 0, 0.072f * k, 0.079f * k), new Ring(0, y + 0.03f, 0, 0.068f * k, 0.074f * k)).Skin(s, 28, 6);
                }
                new Form((a, y) => 0.003f * Hill(Mathf.Repeat(a, 60f), 30f, 6f) * Step(0f, 0.04f, y), new Ring(0.002f, -0.02f, 0, 0.075f, 0.083f), new Ring(0.002f, -0.01f, 0, 0.08f, 0.088f), new Ring(0.002f, 0.025f, 0, 0.073f, 0.081f), new Ring(0.002f, 0.055f, 0, 0.048f, 0.054f), new Ring(0.002f, 0.071f, 0, 0.002f, 0.002f)).Skin(s, 36, 16);
                break;
            case Figure.Part.Forearm:
                s.Use(Skin.Metal, Mail, 0.4f);
                ForearmForm(1.02f).Skin(s, 22, 14);
                s.Use(Skin.Metal, Steel, 0.72f);
                new Form((a, y) => 0.004f * Hill(Mathf.Abs(a), 90f, 14f), new Ring(0, -0.262f, 0, 0.034f, 0.041f), new Ring(0, -0.25f, 0, 0.035f, 0.042f), new Ring(0, -0.2f, 0, 0.0365f, 0.044f), new Ring(0, -0.1f, 0, 0.05f, 0.056f), new Ring(0, -0.055f, 0, 0.053f, 0.059f), new Ring(0, -0.045f, 0, 0.047f, 0.052f)).Skin(s, 26, 18);
                new Form((a, y) => 0.01f * Hill(Mathf.Abs(a), 180f, 30f) * Hill(y, 0f, 0.02f), new Ring(0, -0.04f, -0.004f, 0.042f, 0.045f), new Ring(0, -0.034f, -0.004f, 0.051f, 0.054f), new Ring(0, 0f, -0.004f, 0.054f, 0.057f), new Ring(0, 0.035f, -0.003f, 0.043f, 0.046f), new Ring(0, 0.055f, -0.002f, 0.002f, 0.002f)).Skin(s, 26, 14); // couter
                break;
            default:
                s.Use(Skin.Leather, DarkLeather, 0.5f);
                Hand(s, false, 1.06f);
                s.Use(Skin.Metal, Steel, 0.72f);
                new Form(null, new Ring(0, -0.03f, 0, 0.024f, 0.041f, 0.2f), new Ring(0, -0.02f, 0, 0.0275f, 0.0425f, 0.15f), new Ring(0, 0f, 0, 0.032f, 0.0425f), new Ring(0, 0.055f, 0, 0.05f, 0.058f)).Drape(s, 26, 6, 0.003f, (u, v) => new Vector2(u * 360f - 180f, Mathf.Lerp(-0.028f, 0.052f, v)), round: true);
                // Mail closes the gauntlet, as no arm comes out of it.
                s.Use(Skin.Metal, Mail, 0.4f).Loft(20, new Ring(0, 0.03f, 0, 0.04f, 0.049f), new Ring(0, 0.05f, 0, 0.0475f, 0.0555f), new Ring(0, 0.062f, 0, 0.042f, 0.049f), new Ring(0, 0.072f, 0, 0.026f, 0.031f), new Ring(0, 0.076f, 0, 0.002f, 0.002f)).Use(Skin.Metal, Steel, 0.72f);
                s.Loft(12, Vector3.forward, new[] { new Ring(0.0205f, -0.024f, 0, 0.034f, 0.005f, 0.5f), new Ring(0.0195f, -0.05f, 0, 0.0365f, 0.006f, 0.5f), new Ring(0.0165f, -0.078f, 0, 0.0365f, 0.0055f, 0.5f), new Ring(0.015f, -0.084f, 0, 0.032f, 0.003f, 0.5f) });
                for (int i = 0; i < 4; i++) s.Ball(new Vector3(0.0155f, -0.09f + (i == 3 ? 0.006f : 0f), 0.0315f - i * 0.0212f), new Vector3(0.0085f, 0.012f, 0.0098f), 10);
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
