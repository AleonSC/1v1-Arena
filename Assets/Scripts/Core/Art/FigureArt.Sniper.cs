using UnityEngine;
using static Sculptor;

/// <summary>Sniper Showdown: the snipers themselves, and the robots that pass for them.</summary>
public static partial class FigureArt
{
    static readonly Color Vest = new Color(0.17f, 0.175f, 0.185f), Webbing = new Color(0.11f, 0.112f, 0.12f), Trousers = new Color(0.27f, 0.275f, 0.29f), Sand = new Color(0.66f, 0.56f, 0.42f);
    static readonly Color Brass = new Color(0.82f, 0.62f, 0.27f), Copper = new Color(0.72f, 0.4f, 0.24f), Rubber = new Color(0.07f, 0.07f, 0.075f);

    static void Sniper(Figure.Part part, bool left, Color c, Sculptor s)
    {
        var jacket = Dark(c, 0.86f);
        switch (part)
        {
            case Figure.Part.Torso: SniperTorso(s, c, jacket); break;
            case Figure.Part.Head: SniperHead(s, c); break;
            case Figure.Part.Thigh:
                var thigh = ThighForm(1.06f, (a, y) => Creases(a, y, -0.42f, 0.06f, 0.0035f) + Creases(a, y, -0.03f, 0.06f, 0.003f, 1f) + Folds(a, y, 0.0022f, 2f));
                s.Use(Skin.Cloth, Trousers, 0.4f);
                thigh.Skin(s, 24, 44);
                // Cargo pocket with its flap.
                thigh.Lay(s, 48f, 132f, -0.33f, -0.19f, 0.014f, 10, 8, (u, v) => 0.004f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI));
                thigh.Base = 0.013f;
                thigh.Lay(s, 45f, 135f, -0.225f, -0.18f, 0.005f, 10, 3);
                thigh.Base = 0f;
                if (left) break;
                // A pistol on the right thigh.
                s.Use(Skin.Leather, Webbing, 0.5f);
                thigh.Band(s, -0.165f, -0.135f, 0.005f);
                thigh.Lay(s, 55f, 122f, -0.2f, 0.0f, 0.012f, 8, 8);
                thigh.Perch(s, 90f, -0.09f, 0.012f);
                s.Loft(16, new Ring(0.012f, -0.115f, 0.013f, 0.02f, 0.012f, 0.6f), new Ring(0.012f, -0.1f, 0.014f, 0.026f, 0.016f, 0.6f), new Ring(0.01f, 0.02f, 0.016f, 0.032f, 0.019f, 0.6f), new Ring(0.006f, 0.035f, 0.016f, 0.036f, 0.02f, 0.6f));
                s.Use(Skin.Metal, Charcoal, 0.7f).Box(-0.012f, 0.03f, 0.02f, 0.062f, 0.004f, 0.027f, 0.005f);
                s.Use(Skin.Plain, Rubber, 0.35f).Beam(new Vector3(-0.012f, 0.052f, 0.0155f), new Vector3(-0.065f, 0.078f, 0.0155f), 0.03f, 0.022f, 0.006f);
                s.Pop();
                break;
            case Figure.Part.Shin:
                // Trousers bloused over the boots.
                var shin = ShinForm(1.12f, (a, y) => Creases(a, y, -0.02f, 0.06f, 0.003f) + Creases(a, y, -0.21f, 0.05f, 0.0045f, 2f) + 0.008f * Hill(y, -0.215f, 0.028f) + Folds(a, y, 0.002f, 1f));
                s.Use(Skin.Cloth, Trousers, 0.4f);
                shin.Skin(s, 24, 36, -0.262f);
                s.Use(Skin.Leather, Rubber, 0.55f);
                var boot = new Form((a, y) => 0.0012f * Mathf.Sin(y * 300f) * Hill(Mathf.Abs(a), 180f, 50f), new Ring(0, -0.455f, 0, 0.042f, 0.047f), new Ring(0, -0.42f, 0, 0.043f, 0.049f), new Ring(0, -0.36f, -0.002f, 0.045f, 0.053f), new Ring(0, -0.28f, -0.008f, 0.053f, 0.062f), new Ring(0, -0.245f, -0.01f, 0.054f, 0.063f));
                boot.Skin(s, 24, 14);
                boot.Band(s, -0.268f, -0.246f, 0.005f);
                s.Use(Skin.Plain, new Color(0.2f, 0.19f, 0.17f), 0.3f);
                for (int i = 0; i < 6; i++)
                {
                    float y = -0.43f + i * 0.026f;
                    boot.Strap(s, 0.0045f, 0.003f, 6, new Vector2(-28f, y), new Vector2(0f, y + 0.008f), new Vector2(28f, y + 0.018f));
                    boot.Strap(s, 0.0045f, 0.003f, 6, new Vector2(28f, y), new Vector2(0f, y + 0.008f), new Vector2(-28f, y + 0.018f));
                }
                // Knee pad.
                s.Use(Skin.Leather, Webbing, 0.45f);
                shin.Band(s, -0.098f, -0.078f, 0.004f);
                shin.Lay(s, -62f, 62f, -0.095f, 0.044f, 0.01f, 12, 10);
                s.Use(Skin.Plain, new Color(0.13f, 0.132f, 0.14f), 0.6f);
                shin.Base = 0.009f;
                shin.Lay(s, 14, 10, 0.012f, (u, v) => new Vector2(Mathf.Lerp(-46f, 46f, 0.5f + (u - 0.5f) * (0.62f + 0.38f * Mathf.Sin(v * Mathf.PI))), Mathf.Lerp(-0.08f, 0.036f, v)), (u, v) => 0.006f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI) - 0.004f * Hill(v, 0.5f, 0.05f));
                break;
            case Figure.Part.Foot:
                var shoe = Boot(s, Skin.Leather, Rubber, new Color(0.045f, 0.045f, 0.045f));
                Laces(s, shoe, new Color(0.2f, 0.19f, 0.17f));
                break;
            case Figure.Part.UpperArm:
                var arm = UpperArmForm(1.12f, (a, y) => Creases(a, y, -0.27f, 0.055f, 0.0034f) + Creases(a, y, -0.02f, 0.045f, 0.0026f, 1.5f) + Folds(a, y, 0.002f));
                s.Use(Skin.Cloth, jacket, 0.42f);
                arm.Skin(s, 24, 38);
                // Shoulder pocket with a patch: a crosshair in the player's own colour.
                arm.Lay(s, 42f, 128f, -0.165f, -0.055f, 0.007f, 10, 6);
                arm.Base = 0.007f;
                s.Use(Skin.Cloth, Webbing, 0.4f);
                arm.Lay(s, 58f, 112f, -0.14f, -0.08f, 0.003f, 8, 5, corner: 0.45f);
                s.Use(Skin.Plain, Color.Lerp(c, Color.white, 0.35f), 0.5f);
                arm.Base = 0.0095f;
                arm.Lay(s, 83.5f, 86.5f, -0.132f, -0.088f, 0.0012f, 1, 3, corner: 0f);
                arm.Lay(s, 66f, 104f, -0.1115f, -0.1085f, 0.0012f, 6, 1, corner: 0f);
                break;
            case Figure.Part.Forearm:
                var sleeve = ForearmForm(1.14f, (a, y) => Creases(a, y, -0.03f, 0.055f, 0.0034f, 0.6f) + Folds(a, y, 0.0018f, 3f));
                s.Use(Skin.Cloth, jacket, 0.42f);
                sleeve.Skin(s, 24, 30, -0.232f);
                sleeve.Band(s, -0.243f, -0.212f, 0.005f); // cuff
                s.Use(Skin.Cloth, Webbing, 0.4f);
                sleeve.Lay(s, 60f, 120f, -0.238f, -0.218f, 0.0085f, 5, 2);
                if (!left) break;
                s.Use(Skin.Plain, Rubber, 0.5f); // watch
                sleeve.Band(s, -0.2f, -0.182f, 0.004f);
                sleeve.Perch(s, 90f, -0.191f, 0.003f);
                s.Block(Vector3.zero, new Vector3(0.034f, 0.036f, 0.018f), 0.005f).Lamp(new Color(0.4f, 1f, 0.75f), 0.9f).Block(new Vector3(0, 0, 0.009f), new Vector3(0.022f, 0.022f, 0.002f), 0.0006f);
                s.Pop();
                break;
            default: Glove(s, true); break;
        }
    }

    /// <summary>A tactical glove: hard knuckles, a strap at the wrist.</summary>
    static void Glove(Sculptor s, bool closed)
    {
        s.Use(Skin.Leather, Black, 0.45f);
        Hand(s, closed, 1.08f);
        s.Use(Skin.Cloth, Webbing, 0.4f);
        var wrist = new Form(null, new Ring(0, -0.02f, 0, 0.0195f, 0.036f, 0.15f), new Ring(0, 0.005f, 0, 0.0235f, 0.0335f, 0.1f), new Ring(0, 0.032f, 0, 0.026f, 0.034f));
        wrist.Skin(s, 20, 4, off: 0.001f);
        wrist.Band(s, -0.006f, 0.014f, 0.004f, 20);
        s.Use(Skin.Plain, new Color(0.16f, 0.163f, 0.17f), 0.6f);
        for (int i = 0; i < 4; i++) s.Ball(new Vector3(0.0125f - (i == 3 ? 0.002f : 0f), -0.082f + (i == 3 ? 0.007f : 0f), 0.0315f - i * 0.0212f), new Vector3(0.0085f, 0.013f, 0.0098f), 10);
        s.Loft(10, Vector3.forward, new[] { new Ring(0.0165f, -0.028f, 0, 0.016f, 0.004f, 0.4f), new Ring(0.0175f, -0.036f, 0, 0.022f, 0.006f, 0.4f), new Ring(0.0155f, -0.058f, 0, 0.026f, 0.006f, 0.4f), new Ring(0.014f, -0.066f, 0, 0.022f, 0.004f, 0.4f) });
    }

    static void SniperTorso(Sculptor s, Color c, Color jacket)
    {
        var body = Trunk(1.07f, 1.07f, (a, y) => Folds(a, y, 0.0028f) + Creases(a, y, 0.115f, 0.045f, 0.0045f) + 0.007f * Hill(y, 0.1f, 0.035f) + 0.004f * Hill(Mathf.Abs(a), 32f, 24f) * Hill(y, 0.4f, 0.05f));
        s.Use(Skin.Cloth, jacket, 0.42f);
        body.Skin(s, 36, 44, 0.03f);
        s.Use(Skin.Cloth, Trousers, 0.4f);
        body.Skin(s, 32, 12, -99f, 0.055f, 0.006f);
        for (int k = -1; k <= 1; k += 2) body.Strap(s, 0.006f, 0.0085f, 8, new Vector2(k * 38f, 0.04f), new Vector2(k * 52f, -0.02f), new Vector2(k * 76f, -0.05f)); // pockets

        // Belt with a cobra buckle and a few pouches.
        s.Use(Skin.Leather, Webbing, 0.45f);
        body.Band(s, 0.03f, 0.075f, 0.014f, 30);
        s.Use(Skin.Metal, new Color(0.3f, 0.31f, 0.33f), 0.75f);
        body.Perch(s, 0f, 0.0525f, 0.014f); s.Block(Vector3.zero, new Vector3(0.062f, 0.034f, 0.014f), 0.005f).Block(new Vector3(0, 0, 0.004f), new Vector3(0.034f, 0.026f, 0.014f), 0.004f); s.Pop();
        s.Use(Skin.Cloth, Vest, 0.38f);
        foreach (float turn in new[] { -62f, -98f, 104f }) { body.Perch(s, turn, 0.03f, 0.016f); Pouch(s, 0.064f, 0.088f, 0.034f); s.Pop(); }

        // Plate carrier: plates front and back, a cummerbund and padded straps.
        s.Use(Skin.Cloth, Vest, 0.38f);
        for (int k = -1; k <= 1; k += 2) body.Lay(s, 90f + k * 46f - 20f, 90f + k * 46f + 20f, 0.165f, 0.31f, 0.012f, 5, 6); // sides, right
        for (int k = -1; k <= 1; k += 2) body.Lay(s, -90f + k * 46f - 20f, -90f + k * 46f + 20f, 0.165f, 0.31f, 0.012f, 5, 6);
        body.Lay(s, 58f, 122f, 0.18f, 0.295f, 0.014f, 8, 5); body.Lay(s, -122f, -58f, 0.18f, 0.295f, 0.014f, 8, 5);
        Vector2 Plate(float u, float v, float middle) => new Vector2(middle + (u * 2f - 1f) * Mathf.Lerp(54f, 40f, Step(0.6f, 1f, v)) * (1f - 0.12f * Hill(v, 0f, 0.12f)), Mathf.Lerp(0.14f, 0.475f, v));
        float Flat(float u, float v) => 0.007f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI);
        body.Lay(s, 18, 14, 0.026f, (u, v) => Plate(u, v, 0f), Flat);
        body.Lay(s, 18, 14, 0.026f, (u, v) => Plate(u, v, 180f), Flat);
        for (int k = -1; k <= 1; k += 2) body.Strap(s, 0.052f, 0.02f, 22, new Vector2(k * 34f, 0.44f), new Vector2(k * 40f, 0.515f), new Vector2(k * 62f, 0.572f), new Vector2(k * 95f, 0.588f), new Vector2(k * 128f, 0.568f), new Vector2(k * 146f, 0.51f), new Vector2(k * 150f, 0.44f));

        // Webbing across the plate, magazines on it, and cartridges in reach above them.
        body.Base = 0.031f;
        s.Use(Skin.Leather, Webbing, 0.4f);
        for (int i = 0; i < 4; i++) body.Lay(s, -44f, 44f, 0.185f + i * 0.043f, 0.205f + i * 0.043f, 0.0025f, 12, 1, corner: 0f);
        for (int i = -1; i <= 1; i++) { body.Perch(s, i * 27f, 0.205f); s.Use(Skin.Cloth, Vest, 0.38f); Pouch(s, 0.066f, 0.105f, 0.034f); s.Use(Skin.Metal, new Color(0.24f, 0.25f, 0.27f), 0.6f).Block(new Vector3(0, 0.062f, 0.017f), new Vector3(0.05f, 0.03f, 0.022f), 0.004f); s.Pop(); }
        s.Use(Skin.Leather, Webbing, 0.4f);
        body.Lay(s, -38f, 6f, 0.352f, 0.372f, 0.013f, 10, 2, (u, v) => 0.0035f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 6f)));
        for (int i = 0; i < 6; i++)
        {
            body.Perch(s, -34.5f + i * 7.3f, 0.335f, 0.006f);
            s.Use(Skin.Metal, Brass, 0.8f).Rod(Vector3.zero, 0.0068f, 0.05f, 10, 0.0062f).Use(Skin.Metal, Copper, 0.75f).Loft(10, new Ring(0, 0.049f, 0, 0.0046f, 0.0046f), new Ring(0, 0.062f, 0, 0.0043f, 0.0043f), new Ring(0, 0.074f, 0, 0.0024f, 0.0024f), new Ring(0, 0.079f, 0, 0.0005f, 0.0005f));
            s.Pop();
        }
        // Radio on the other side, its aerial over the shoulder.
        body.Perch(s, 24f, 0.385f);
        s.Use(Skin.Cloth, Vest, 0.38f); Pouch(s, 0.056f, 0.1f, 0.034f, flap: false);
        s.Use(Skin.Plain, Rubber, 0.55f).Block(new Vector3(0, 0.055f, 0.017f), new Vector3(0.046f, 0.05f, 0.026f), 0.005f).Bar(new Vector3(0.012f, 0.075f, 0.014f), new Vector3(0.05f, 0.26f, -0.06f), 0.0045f, 8, 0.003f).Bar(new Vector3(-0.01f, 0.075f, 0.016f), new Vector3(-0.01f, 0.092f, 0.016f), 0.007f, 10);
        s.Lamp(c, 2.2f).Block(new Vector3(0.008f, 0.07f, 0.031f), new Vector3(0.016f, 0.006f, 0.002f), 0.0008f);
        s.Pop();
        body.Base = 0f;

        // Pack: a soft box with a lid, a bed roll and a strip of light, so your own side knows you.
        body.Perch(s, 180f, 0.32f, 0.02f);
        s.Use(Skin.Cloth, Dark(c, 0.42f), 0.38f);
        var pack = new Form((a, y) => Folds(a, y, 0.0025f, 4f), new Ring(0, -0.17f, 0.055f, 0.002f, 0.002f), new Ring(0, -0.165f, 0.055f, 0.095f, 0.04f, 0.45f), new Ring(0, -0.13f, 0.06f, 0.122f, 0.062f, 0.5f), new Ring(0, 0f, 0.062f, 0.128f, 0.068f, 0.5f), new Ring(0, 0.1f, 0.056f, 0.12f, 0.058f, 0.5f), new Ring(0, 0.145f, 0.05f, 0.095f, 0.04f, 0.45f), new Ring(0, 0.152f, 0.05f, 0.002f, 0.002f));
        pack.Skin(s, 32, 24);
        pack.Lay(s, -56f, 56f, -0.135f, 0.0f, 0.022f, 12, 8, (u, v) => 0.006f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI));
        s.Use(Skin.Cloth, Vest, 0.38f);
        pack.Lay(s, 24, 5, 0.008f, (u, v) => new Vector2(Mathf.Lerp(-105f, 105f, u), Mathf.Lerp(0.06f, 0.14f, v)));
        s.Use(Skin.Leather, Webbing, 0.4f);
        for (int k = -1; k <= 1; k += 2) pack.Strap(s, 0.018f, 0.026f, 14, new Vector2(k * 38f, 0.13f), new Vector2(k * 36f, 0.05f), new Vector2(k * 34f, -0.05f), new Vector2(k * 30f, -0.15f));
        s.Use(Skin.Cloth, Sand, 0.35f).Loft(18, Vector3.up, new[] { new Ring(-0.135f, -0.205f, 0.05f, 0.03f, 0.03f), new Ring(-0.13f, -0.205f, 0.05f, 0.043f, 0.043f), new Ring(0f, -0.207f, 0.05f, 0.046f, 0.046f), new Ring(0.13f, -0.205f, 0.05f, 0.043f, 0.043f), new Ring(0.135f, -0.205f, 0.05f, 0.03f, 0.03f) });
        s.Use(Skin.Leather, Webbing, 0.4f);
        foreach (float x in new[] { -0.075f, 0.075f }) s.Loft(18, Vector3.up, new[] { new Ring(x - 0.01f, -0.206f, 0.05f, 0.046f, 0.046f), new Ring(x - 0.008f, -0.206f, 0.05f, 0.049f, 0.049f), new Ring(x + 0.008f, -0.206f, 0.05f, 0.049f, 0.049f), new Ring(x + 0.01f, -0.206f, 0.05f, 0.046f, 0.046f) });
        s.Lamp(c, 2.5f); pack.Lay(s, -20f, 20f, 0.028f, 0.038f, 0.007f, 6, 1, corner: 0f);
        s.Pop();

        // Scarf wound round the neck, its end tucked into the vest.
        s.Use(Skin.Cloth, Sand, 0.32f);
        for (int i = 0; i < 2; i++)
        {
            float seed = i * 2.1f, up = i * 0.03f;
            new Form((a, y) => 0.0055f * Mathf.Sin(a * 0.035f * 3f + y * 190f + seed) + 0.004f * Mathf.Sin(a * 0.0175f * 2f - y * 110f + seed),
                new Ring(0, 0.555f + up, -0.012f, 0.082f, 0.07f), new Ring(0, 0.568f + up, -0.008f, 0.106f - i * 0.012f, 0.1f - i * 0.01f), new Ring(0, 0.59f + up, -0.006f, 0.112f - i * 0.014f, 0.106f - i * 0.012f), new Ring(0, 0.612f + up, -0.008f, 0.1f - i * 0.012f, 0.096f - i * 0.01f), new Ring(0, 0.622f + up, -0.01f, 0.076f, 0.074f)).Skin(s, 40, 16);
        }
        body.Base = 0.004f; // a corner of it hangs down in front
        body.Drape(s, 26, 14, 0.005f, (u, v) => new Vector2((u * 2f - 1f) * Mathf.Lerp(78f, 3f, Mathf.Pow(v, 0.85f)) + 3f, Mathf.Lerp(0.585f, 0.468f, v)), (u, v) => 0.023f + 0.011f * Mathf.Sin(u * Mathf.PI) * (1f - v) + 0.0055f * Mathf.Sin((u - 0.5f) * 26f) * (1f - v) + 0.005f * Mathf.Sin(v * 17f + Mathf.Abs(u - 0.5f) * 9f));
        body.Base = 0f;
    }

    /// <summary>A flat-backed pouch standing on the XY plane, with a flap and a popper.</summary>
    static void Pouch(Sculptor s, float wide, float tall, float deep, bool flap = true)
    {
        float w = wide / 2f, h = tall / 2f;
        s.Loft(18, new Ring(0, -h, deep * 0.45f, w * 0.86f, deep * 0.4f, 0.6f), new Ring(0, -h + 0.008f, deep * 0.5f, w, deep * 0.52f, 0.6f), new Ring(0, h - 0.012f, deep * 0.5f, w, deep * 0.5f, 0.6f), new Ring(0, h, deep * 0.45f, w * 0.9f, deep * 0.42f, 0.6f));
        if (!flap) return;
        s.Loft(18, new Ring(0, h * 0.35f, deep * 0.52f, w * 0.98f, deep * 0.52f, 0.6f), new Ring(0, h * 0.4f, deep * 0.52f, w * 1.07f, deep * 0.6f, 0.6f), new Ring(0, h, deep * 0.5f, w * 1.07f, deep * 0.58f, 0.6f), new Ring(0, h + 0.006f, deep * 0.45f, w * 0.92f, deep * 0.44f, 0.6f));
        s.Bar(new Vector3(0, h * 0.6f, deep * 1.1f), new Vector3(0, h * 0.6f, deep * 1.1f + 0.004f), 0.0055f, 10);
    }

    static void SniperHead(Sculptor s, Color c)
    {
        var hair = new Color(0.15f, 0.11f, 0.085f);
        var head = Face(s, SkinTone, hair, 0.5f);
        // Hair below the cap.
        s.Use(Skin.Plain, hair, 0.25f);
        head.Lay(s, 30, 8, 0.006f, (u, v) => { float a = Mathf.Lerp(66f, 294f, u); return new Vector2(a, Mathf.Lerp(0.185f - 0.045f * Hill(a, 180f, 60f) + 0.03f * Step(100f, 86f, Mathf.Abs(a - 180f)), 0.285f, v)); }, (u, v) => 0.0012f * Mathf.Sin(u * 160f));

        // Cap: six panels, a button and a curved peak.
        var dark = Dark(c, 0.5f);
        s.Push(new Vector3(0, 0.262f, -0.006f), new Vector3(-7f, 0, 0));
        var cap = new Form((a, y) => -0.0022f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * Mathf.Deg2Rad * 3f)), 24f) * Step(0f, 0.02f, y) + 0.0015f * Mathf.Sin(a * 0.07f) * Hill(y, 0.05f, 0.03f),
            new Ring(0, -0.012f, 0, 0.0845f, 0.107f), new Ring(0, 0.01f, 0, 0.086f, 0.109f), new Ring(0, 0.045f, 0.001f, 0.084f, 0.107f), new Ring(0, 0.078f, 0f, 0.069f, 0.09f), new Ring(0, 0.1f, -0.002f, 0.042f, 0.056f), new Ring(0, 0.108f, -0.003f, 0.002f, 0.002f));
        s.Use(Skin.Cloth, dark, 0.4f);
        cap.Skin(s, 42, 22);
        cap.Band(s, -0.013f, 0.008f, 0.0022f, 36);
        s.Ball(new Vector3(0, 0.108f, -0.003f), new Vector3(0.008f, 0.004f, 0.008f), 10);
        for (int f = 0; f < 2; f++)
        {
            float under = f * 0.0045f;
            s.Use(Skin.Cloth, f == 0 ? dark : Dark(dark, 0.6f), 0.4f).Sheet(18, 6, (u, v) =>
            {
                float a = Mathf.Lerp(-66f, 66f, u) * Mathf.Deg2Rad, x = Mathf.Sin(a) * (0.086f + 0.002f * v), reach = 0.078f * Mathf.Pow(Mathf.Cos(a * 1.2f), 0.6f) * v;
                return new Vector3(x, 0.004f - under * (1f - 0.7f * v) - 0.012f * v - 2.6f * x * x * (0.25f + v), Mathf.Cos(a) * 0.107f + reach);
            }, f == 0 ? Vector3.up : Vector3.down);
        }
        s.Pop();

        // Shooting glasses pushed up on the peak.
        s.Push(new Vector3(0, 0.292f, 0.108f), new Vector3(-24f, 0, 0));
        for (int k = -1; k <= 1; k += 2)
        {
            s.Use(Skin.Plain, new Color(0.03f, 0.03f, 0.035f), 1f);
            new Form(null, new Ring(k * 0.03f, -0.02f, 0.004f, 0.002f, 0.002f), new Ring(k * 0.031f, -0.017f, 0.005f, 0.017f, 0.006f), new Ring(k * 0.032f, -0.006f, 0.007f, 0.028f, 0.008f, 0.1f), new Ring(k * 0.032f, 0.008f, 0.007f, 0.029f, 0.008f, 0.15f), new Ring(k * 0.031f, 0.017f, 0.004f, 0.022f, 0.006f, 0.1f), new Ring(k * 0.03f, 0.0195f, 0.003f, 0.002f, 0.002f)).Skin(s, 24, 14);
            s.Use(Skin.Plain, Rubber, 0.6f).Tube(0.0024f, 6, new Vector3(k * 0.056f, 0.008f, 0.002f), new Vector3(k * 0.072f, 0.006f, -0.012f), new Vector3(k * 0.083f, 0.002f, -0.038f), new Vector3(k * 0.091f, -0.008f, -0.09f));
        }
        s.Bar(new Vector3(-0.008f, 0.004f, 0.01f), new Vector3(0.008f, 0.004f, 0.01f), 0.003f, 8);
        s.Pop();

        // Headset over the cap, its microphone in front of the mouth.
        var band = new Vector3[33];
        for (int i = 0; i < band.Length; i++) { float a = Mathf.Lerp(-104f, 104f, i / 32f) * Mathf.Deg2Rad; band[i] = new Vector3(Mathf.Sin(a) * 0.0985f, 0.272f + Mathf.Cos(a) * 0.107f, -0.018f); }
        s.Use(Skin.Plain, Rubber, 0.55f).Tube(0.0062f, 8, band);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Push(new Vector3(k * 0.078f, 0.208f, -0.01f), new Vector3(0, 0, -k * 90f));
            s.Use(Skin.Leather, Rubber, 0.4f).Loft(20, new Ring(0, 0f, 0, 0.032f, 0.026f, 0.2f), new Ring(0, 0.004f, 0, 0.04f, 0.033f, 0.2f), new Ring(0, 0.012f, 0, 0.04f, 0.033f, 0.2f), new Ring(0, 0.016f, 0, 0.034f, 0.028f, 0.2f));
            s.Use(Skin.Plain, new Color(0.3f, 0.31f, 0.29f), 0.5f).Loft(20, new Ring(0, 0.014f, 0, 0.037f, 0.031f, 0.3f), new Ring(0, 0.026f, 0, 0.036f, 0.03f, 0.3f), new Ring(0, 0.032f, 0, 0.028f, 0.023f, 0.3f), new Ring(0, 0.034f, 0, 0.002f, 0.002f));
            s.Pop();
        }
        s.Use(Skin.Plain, Rubber, 0.5f);
        Cord(s, 6, 0.0028f, 0.0026f, new Vector3(-0.1f, 0.19f, 0.008f), new Vector3(-0.092f, 0.158f, 0.05f), new Vector3(-0.06f, 0.146f, 0.094f), new Vector3(-0.03f, 0.147f, 0.114f));
        s.Ball(new Vector3(-0.025f, 0.147f, 0.116f), new Vector3(0.011f, 0.0075f, 0.0075f), 10);
    }

    // ---------------------------------------------------------------- robots

    /// <summary>A decoy: the player's colours, but a square head with one bright eye slit.</summary>
    static void Robot(Figure.Part part, Color c, Sculptor s)
    {
        var eye = new Color(0.3f, 1f, 0.9f);
        var steel = new Color(0.34f, 0.35f, 0.38f);
        switch (part)
        {
            case Figure.Part.Torso:
                var core = Trunk(0.8f, 0.82f);
                s.Use(Skin.Plain, Rubber, 0.45f);
                core.Skin(s, 24, 20, off: 0f);
                for (int i = 0; i < 6; i++) core.Band(s, 0.09f + i * 0.021f, 0.103f + i * 0.021f, 0.006f, 24, 1); // bellows
                var hull = Trunk(1.1f, 1.12f);
                s.Use(Skin.Plain, Shell, 0.75f); // pelvis
                new Form(null, new Ring(0, -0.125f, 0, 0.05f, 0.07f, 0.4f), new Ring(0, -0.115f, 0, 0.075f, 0.092f, 0.4f), new Ring(0, -0.06f, 0, 0.118f, 0.118f, 0.4f), new Ring(0, 0.02f, 0, 0.168f, 0.124f, 0.4f), new Ring(0, 0.065f, 0, 0.17f, 0.122f, 0.4f), new Ring(0, 0.08f, 0, 0.155f, 0.11f, 0.4f)).Skin(s, 28, 18);
                s.Use(Skin.Plain, c, 0.75f); // chest
                var chest = new Form(null, new Ring(0, 0.205f, 0.004f, 0.12f, 0.09f, 0.4f), new Ring(0, 0.212f, 0.004f, 0.142f, 0.112f, 0.4f), new Ring(0, 0.25f, 0.008f, 0.172f, 0.134f, 0.42f), new Ring(0, 0.36f, 0.008f, 0.198f, 0.147f, 0.42f), new Ring(0, 0.45f, 0f, 0.192f, 0.136f, 0.4f), new Ring(0, 0.52f, -0.01f, 0.155f, 0.105f, 0.3f), new Ring(0, 0.553f, -0.014f, 0.1f, 0.082f, 0.2f), new Ring(0, 0.558f, -0.014f, 0.07f, 0.07f, 0.1f));
                chest.Skin(s, 36, 26);
                s.Use(Skin.Plain, Shell, 0.75f);
                chest.Lay(s, 14, 10, 0.012f, (u, v) => new Vector2((u * 2f - 1f) * Mathf.Lerp(26f, 46f, v), Mathf.Lerp(0.245f, 0.46f, v)));
                chest.Lay(s, 132f, 228f, 0.25f, 0.48f, 0.03f, 14, 10);
                s.Use(Skin.Plain, steel, 0.6f);
                chest.Base = 0.03f;
                for (int i = 0; i < 4; i++) chest.Lay(s, 150f, 210f, 0.29f + i * 0.04f, 0.31f + i * 0.04f, 0.004f, 8, 1);
                chest.Base = 0.012f;
                chest.Perch(s, 0f, 0.37f);
                s.Use(Skin.Metal, steel, 0.7f).Push(Vector3.zero, new Vector3(90f, 0, 0)).Lathe(28, 0.024f, 0.006f, 0.03f, 0.008f, 0.037f, 0.006f, 0.04f, 0f).Pop();
                s.Lamp(eye, 2.6f).Push(Vector3.zero, new Vector3(90f, 0, 0)).Lathe(24, 0f, 0.0075f, 0.016f, 0.0065f, 0.024f, 0.003f).Pop();
                s.Pop();
                s.Use(Skin.Plain, Black, 0.6f);
                for (int i = 0; i < 3; i++) chest.Lay(s, 14f, 32f, 0.41f + i * 0.012f, 0.416f + i * 0.012f, 0.002f, 4, 1, corner: 0f);
                break;
            case Figure.Part.Head:
                s.Use(Skin.Plain, Rubber, 0.45f).Loft(18, new Ring(0, -0.03f, -0.012f, 0.05f, 0.05f), new Ring(0, 0.09f, -0.004f, 0.046f, 0.046f));
                for (int i = 0; i < 4; i++) s.Loft(18, new Ring(0, 0.002f + i * 0.02f, -0.01f, 0.049f, 0.049f), new Ring(0, 0.008f + i * 0.02f, -0.01f, 0.054f, 0.054f), new Ring(0, 0.014f + i * 0.02f, -0.01f, 0.049f, 0.049f));
                var box = new Form(null, new Ring(0, 0.078f, 0.004f, 0.075f, 0.07f, 0.5f), new Ring(0, 0.082f, 0.004f, 0.108f, 0.1f, 0.55f), new Ring(0, 0.1f, 0.004f, 0.128f, 0.12f, 0.55f), new Ring(0, 0.2f, 0.002f, 0.137f, 0.126f, 0.55f), new Ring(0, 0.3f, 0f, 0.132f, 0.122f, 0.55f), new Ring(0, 0.336f, 0f, 0.112f, 0.102f, 0.5f), new Ring(0, 0.349f, 0f, 0.07f, 0.064f, 0.4f), new Ring(0, 0.351f, 0f, 0.002f, 0.002f));
                s.Use(Skin.Plain, Shell, 0.78f);
                box.Skin(s, 40, 24);
                s.Use(Skin.Plain, new Color(0.03f, 0.035f, 0.04f), 1f); // visor
                box.Lay(s, -50f, 50f, 0.15f, 0.292f, 0.007f, 18, 8, corner: 0.35f);
                box.Base = 0.006f;
                s.Lamp(eye, 4.2f); box.Lay(s, -34f, 34f, 0.214f, 0.242f, 0.002f, 14, 2, corner: 0.5f);
                box.Base = 0f;
                s.Use(Skin.Plain, c, 0.75f);
                box.Lay(s, 162f, 198f, 0.12f, 0.33f, 0.008f, 6, 10);
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Push(new Vector3(k * 0.128f, 0.215f, 0), new Vector3(0, 0, -k * 90f));
                    s.Use(Skin.Plain, c, 0.75f).Lathe(24, 0f, 0f, 0.05f, 0f, 0.052f, 0.004f, 0.049f, 0.024f, 0.043f, 0.03f, 0.03f, 0.031f, 0f, 0.031f);
                    s.Use(Skin.Metal, steel, 0.7f).Lathe(20, 0.024f, 0.031f, 0.024f, 0.036f, 0.02f, 0.038f, 0f, 0.038f);
                    s.Pop();
                }
                s.Use(Skin.Metal, steel, 0.7f).Rod(new Vector3(0.082f, 0.335f, -0.05f), 0.014f, 0.022f, 12).Bar(new Vector3(0.082f, 0.35f, -0.05f), new Vector3(0.094f, 0.49f, -0.066f), 0.0045f, 8, 0.003f);
                s.Lamp(new Color(1f, 0.35f, 0.2f), 4f).Ball(new Vector3(0.0945f, 0.497f, -0.067f), 0.012f, 12);
                break;
            case Figure.Part.Thigh:
                s.Use(Skin.Metal, steel, 0.6f).Bar(new Vector3(-0.055f, 0, 0), new Vector3(0.075f, 0, 0), 0.058f, 24).Rod(new Vector3(0, -0.44f, 0), 0.032f, 0.44f, 16);
                var plate = new Form(null, new Ring(0, -0.375f, 0.002f, 0.04f, 0.044f, 0.3f), new Ring(0, -0.365f, 0.002f, 0.054f, 0.059f, 0.3f), new Ring(0, -0.3f, 0.003f, 0.066f, 0.073f, 0.3f), new Ring(0, -0.16f, 0.003f, 0.078f, 0.09f, 0.3f), new Ring(0, -0.07f, 0f, 0.074f, 0.088f, 0.3f), new Ring(0, -0.045f, 0f, 0.055f, 0.066f, 0.3f));
                s.Use(Skin.Plain, Shell, 0.75f);
                plate.Skin(s, 26, 20);
                s.Use(Skin.Plain, c, 0.75f); plate.Lay(s, 60f, 120f, -0.27f, -0.13f, 0.006f, 6, 6);
                break;
            case Figure.Part.Shin:
                s.Use(Skin.Metal, steel, 0.6f).Bar(new Vector3(-0.056f, 0, 0), new Vector3(0.056f, 0, 0), 0.05f, 24).Rod(new Vector3(0, -0.44f, 0), 0.028f, 0.44f, 16);
                s.Use(Skin.Plain, c, 0.75f);
                foreach (float x in new[] { -0.063f, 0.056f }) s.Bar(new Vector3(x, 0, 0), new Vector3(x + 0.007f, 0, 0), 0.036f, 20);
                var calf = new Form(null, new Ring(0, -0.385f, 0f, 0.034f, 0.038f, 0.3f), new Ring(0, -0.375f, 0f, 0.046f, 0.052f, 0.3f), new Ring(0, -0.3f, -0.003f, 0.054f, 0.063f, 0.3f), new Ring(0, -0.16f, -0.008f, 0.067f, 0.08f, 0.3f), new Ring(0, -0.085f, -0.006f, 0.062f, 0.074f, 0.3f), new Ring(0, -0.065f, -0.004f, 0.045f, 0.056f, 0.3f));
                s.Use(Skin.Plain, Shell, 0.75f);
                calf.Skin(s, 26, 20);
                calf.Lay(s, -42f, 42f, -0.33f, -0.1f, 0.009f, 8, 8);
                break;
            case Figure.Part.Foot:
                s.Use(Skin.Metal, steel, 0.6f).Bar(new Vector3(-0.04f, 0, 0), new Vector3(0.04f, 0, 0), 0.034f, 20);
                s.Push(Vector3.zero, new Vector3(90f, 0, 0));
                s.Use(Skin.Plain, c, 0.75f);
                new Form(null, new Ring(0, -0.084f, 0.05f, 0.03f, 0.012f, 0.5f), new Ring(0, -0.078f, 0.045f, 0.044f, 0.022f, 0.5f), new Ring(0, -0.03f, 0.036f, 0.052f, 0.032f, 0.5f), new Ring(0, 0.03f, 0.037f, 0.056f, 0.031f, 0.5f), new Ring(0, 0.12f, 0.047f, 0.06f, 0.022f, 0.5f), new Ring(0, 0.175f, 0.053f, 0.054f, 0.015f, 0.5f), new Ring(0, 0.19f, 0.056f, 0.036f, 0.009f, 0.5f)).Skin(s, 28, 22);
                s.Pop();
                s.Use(Skin.Plain, Rubber, 0.3f).Box(-0.056f, 0.056f, -0.08f, -0.062f, -0.084f, 0.03f, 0.008f).Box(-0.062f, 0.062f, -0.08f, -0.064f, 0.05f, 0.19f, 0.007f);
                break;
            case Figure.Part.UpperArm:
                s.Use(Skin.Metal, steel, 0.6f).Rod(new Vector3(0, -0.31f, 0), 0.027f, 0.31f, 16);
                s.Use(Skin.Plain, Shell, 0.75f);
                new Form(null, new Ring(0, -0.075f, 0, 0.05f, 0.056f), new Ring(0, -0.068f, 0, 0.062f, 0.069f), new Ring(0, -0.02f, 0.0f, 0.07f, 0.077f), new Ring(0, 0.03f, 0, 0.059f, 0.066f), new Ring(0, 0.058f, 0, 0.034f, 0.038f), new Ring(0, 0.068f, 0, 0.002f, 0.002f)).Skin(s, 26, 16);
                s.Use(Skin.Plain, c, 0.75f);
                new Form(null, new Ring(0, -0.262f, 0, 0.03f, 0.033f, 0.3f), new Ring(0, -0.254f, 0, 0.04f, 0.044f, 0.3f), new Ring(0, -0.17f, 0, 0.05f, 0.056f, 0.3f), new Ring(0, -0.105f, 0, 0.049f, 0.054f, 0.3f), new Ring(0, -0.095f, 0, 0.038f, 0.043f, 0.3f)).Skin(s, 24, 14);
                break;
            case Figure.Part.Forearm:
                s.Use(Skin.Metal, steel, 0.6f).Bar(new Vector3(-0.036f, 0, 0), new Vector3(0.036f, 0, 0), 0.037f, 20).Rod(new Vector3(0, -0.28f, 0), 0.022f, 0.28f, 14);
                s.Use(Skin.Plain, Shell, 0.75f);
                var cuff = new Form(null, new Ring(0, -0.248f, 0, 0.026f, 0.031f, 0.3f), new Ring(0, -0.242f, 0, 0.035f, 0.04f, 0.3f), new Ring(0, -0.15f, 0, 0.043f, 0.05f, 0.3f), new Ring(0, -0.075f, 0, 0.049f, 0.055f, 0.3f), new Ring(0, -0.055f, 0, 0.044f, 0.049f, 0.3f), new Ring(0, -0.045f, 0, 0.03f, 0.034f, 0.3f));
                cuff.Skin(s, 24, 18);
                s.Use(Skin.Plain, c, 0.75f); cuff.Band(s, -0.215f, -0.19f, 0.003f);
                break;
            default:
                s.Use(Skin.Plain, Rubber, 0.5f);
                Hand(s, false, 1.05f);
                s.Use(Skin.Plain, Shell, 0.75f).Loft(12, Vector3.forward, new[] { new Ring(0.017f, -0.018f, 0, 0.018f, 0.005f, 0.5f), new Ring(0.019f, -0.026f, 0, 0.026f, 0.008f, 0.5f), new Ring(0.0155f, -0.068f, 0, 0.034f, 0.0075f, 0.5f), new Ring(0.0135f, -0.076f, 0, 0.028f, 0.004f, 0.5f) });
                break;
        }
    }
}
