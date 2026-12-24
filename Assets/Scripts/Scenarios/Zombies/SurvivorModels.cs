using UnityEngine;
using Ring = ModelBuilder.Ring;

/// <summary>The players of Zombie Survival and what they hold. Tint: the player's colour. The rifle points along +Z.</summary>
public static class SurvivorModels
{
    static readonly Color Leather = new Color(0.13f, 0.11f, 0.1f), Canvas = new Color(0.2f, 0.2f, 0.17f), Trousers = new Color(0.19f, 0.2f, 0.23f);
    static readonly Color Steel = new Color(0.2f, 0.2f, 0.22f), Polymer = new Color(0.085f, 0.085f, 0.09f);

    public static Mesh Build(Shape shape, int variant)
    {
        var s = new ModelBuilder(variant * 13 + (int)shape);
        switch (shape)
        {
            case Shape.SurvivorTorso: Torso(s); break;
            case Shape.SurvivorHead: Head(s); break;
            case Shape.SurvivorThigh: Thigh(s); break;
            case Shape.SurvivorShin: Shin(s); break;
            case Shape.Rifle: Rifle(s); break;
            case Shape.Magazine: Magazine(s); break;
            case Shape.Gloves: Gloves(s); break;
            case Shape.Casing:
                s.Paint(new Color(0.85f, 0.6f, 0.22f), Grit.Metal);
                s.Tube(7, new[] { new Ring(-0.02f, 0.0065f), new Ring(-0.017f, 0.0065f), new Ring(0.01f, 0.006f), new Ring(0.014f, 0.004f), new Ring(0.02f, 0.004f) });
                break;
        }
        return s.Bake(shape.ToString());
    }

    /// <summary>Origin at the hips.</summary>
    static void Torso(ModelBuilder s)
    {
        s.Paint(Color.white, Grit.Cloth, 0f, 1f); // jacket
        s.Tube(14, new[]
        {
            new Ring(0, -0.1f, 0, 0.18f, 0.135f), new Ring(0, 0.04f, 0, 0.165f, 0.12f), new Ring(0, 0.2f, 0.005f, 0.175f, 0.125f), new Ring(0, 0.38f, 0.01f, 0.215f, 0.14f),
            new Ring(0, 0.52f, 0, 0.215f, 0.13f), new Ring(0, 0.6f, -0.005f, 0.15f, 0.105f), new Ring(0, 0.66f, 0, 0.09f, 0.09f), new Ring(0, 0.7f, 0, 0.085f, 0.085f),
        }, 0.12f);
        foreach (int side in new[] { -1, 1 }) // upper arms, down to the elbows; the forearms belong to the gloves
        {
            var shoulder = new Vector3(side * 0.225f, 0.5f, 0f);
            var elbow = side > 0 ? new Vector3(0.33f, 0.26f, 0.17f) : new Vector3(-0.2f, 0.29f, 0.29f);
            s.Ball(shoulder, new Vector3(0.082f, 0.085f, 0.085f), 9, 6);
            s.Rod(shoulder, elbow, 0.075f, 0.058f, 9).Ball(elbow, Vector3.one * 0.06f, 8, 6);
        }
        s.Rough(0.012f, 8f);

        s.Paint(Canvas, Grit.Cloth); // plate carrier
        s.Tube(12, new[] { new Ring(0, 0.1f, 0.008f, 0.19f, 0.148f), new Ring(0, 0.14f, 0.01f, 0.198f, 0.162f), new Ring(0, 0.42f, 0.012f, 0.215f, 0.168f), new Ring(0, 0.5f, 0.006f, 0.17f, 0.15f) }, 0.3f);
        for (int i = -1; i <= 1; i++) s.Box(new Vector3(i * 0.098f, 0.2f, 0.182f), new Vector3(0.082f, 0.13f, 0.05f), 0.012f).Box(new Vector3(i * 0.098f, 0.262f, 0.186f), new Vector3(0.086f, 0.03f, 0.056f), 0.008f);
        s.Box(new Vector3(0.1f, 0.4f, 0.175f), new Vector3(0.07f, 0.09f, 0.03f), 0.01f);
        foreach (int side in new[] { -1, 1 }) s.Box(new Vector3(side * 0.12f, 0.53f, 0.02f), new Vector3(0.06f, 0.05f, 0.27f), 0.015f);
        s.Paint(Make.Shade(Canvas, 0.75f), Grit.Cloth); // backpack and bedroll
        s.Box(new Vector3(0, 0.3f, -0.235f), new Vector3(0.33f, 0.4f, 0.18f), 0.05f).Box(new Vector3(0, 0.22f, -0.335f), new Vector3(0.22f, 0.18f, 0.06f), 0.02f);
        s.Paint(Color.white, Grit.Cloth, 0f, 0.8f).Rod(new Vector3(-0.2f, 0.545f, -0.23f), new Vector3(0.2f, 0.545f, -0.23f), 0.062f, -1f, 9);
        s.Paint(Color.white, Grit.Glow, 1.2f, 1f).Box(new Vector3(-0.1f, 0.42f, 0.186f), new Vector3(0.05f, 0.012f, 0.012f), 0.003f).Box(new Vector3(0, 0.3f, -0.367f), new Vector3(0.1f, 0.014f, 0.01f), 0.003f); // tells players apart in the dark
        s.Paint(Leather, Grit.Plain).Tube(12, new[] { new Ring(0, -0.05f, 0, 0.185f, 0.14f), new Ring(0, 0f, 0, 0.182f, 0.137f) }, 0.12f);
        s.Box(new Vector3(0.2f, -0.1f, 0.01f), new Vector3(0.05f, 0.17f, 0.09f), 0.015f).Box(new Vector3(-0.18f, -0.04f, 0.06f), new Vector3(0.06f, 0.09f, 0.08f), 0.012f);
    }

    /// <summary>Origin in the middle of the skull.</summary>
    static void Head(ModelBuilder s)
    {
        s.Paint(new Color(0.6f, 0.43f, 0.33f), Grit.Plain).Ball(new Vector3(0, 0, 0.005f), new Vector3(0.093f, 0.125f, 0.112f), 14, 10);
        s.Rod(new Vector3(0, -0.19f, -0.015f), new Vector3(0, -0.06f, 0), 0.058f, 0.055f, 9);
        s.Paint(Make.Shade(Color.white, 0.75f), Grit.Cloth, 0f, 1f); // scarf over nose and mouth
        s.Blob(14, 9, d => d.y < 0f ? new Vector3(d.x * 0.102f, d.y * 0.145f - 0.012f, d.z * 0.124f + 0.004f) : new Vector3(d.x * 0.09f, -0.012f, d.z * 0.11f));
        s.Tube(12, new[] { new Ring(0, -0.2f, -0.01f, 0.1f, 0.1f), new Ring(0, -0.155f, -0.005f, 0.112f, 0.115f), new Ring(0, -0.11f, 0, 0.09f, 0.095f) });
        s.Rough(0.005f, 14f);
        s.Paint(Make.Shade(Color.white, 0.4f), Grit.Rust, 0f, 1f); // helmet
        s.Blob(18, 10, d => d.y > 0.05f ? new Vector3(d.x * 0.132f, 0.025f + d.y * 0.145f, d.z * 0.152f - 0.008f) : new Vector3(d.x * 0.1f, 0.035f, d.z * 0.12f - 0.008f));
        foreach (int side in new[] { -1, 1 }) s.Box(new Vector3(side * 0.122f, -0.005f, -0.005f), new Vector3(0.028f, 0.085f, 0.08f), 0.012f);
        s.Paint(Polymer, Grit.Plain); // goggles, and a head torch
        s.Tube(14, new[] { new Ring(0, 0.022f, 0.002f, 0.125f, 0.145f), new Ring(0, 0.056f, 0.002f, 0.128f, 0.148f) }, 0f, false);
        s.Box(new Vector3(0, 0.022f, 0.115f), new Vector3(0.17f, 0.062f, 0.04f), 0.016f);
        s.Paint(Color.Lerp(Color.white, Color.black, 0.05f), Grit.Glow, 1.1f, 0.75f).Box(new Vector3(0, 0.024f, 0.136f), new Vector3(0.145f, 0.036f, 0.01f), 0.005f);
    }

    /// <summary>Origin at the hip, knee at -0.46.</summary>
    static void Thigh(ModelBuilder s)
    {
        s.Paint(Trousers, Grit.Cloth);
        s.Tube(10, new[] { new Ring(0, 0.06f, 0, 0.085f, 0.1f), new Ring(0, -0.04f, 0, 0.1f, 0.115f), new Ring(0, -0.24f, 0.01f, 0.086f, 0.098f), new Ring(0, -0.46f, 0.005f, 0.066f, 0.074f), new Ring(0, -0.5f, 0, 0.05f, 0.055f) });
        s.Box(new Vector3(0.085f, -0.2f, 0), new Vector3(0.035f, 0.13f, 0.1f), 0.012f).Rough(0.01f, 9f);
        s.Paint(Polymer, Grit.Plain).Ball(new Vector3(0, -0.46f, 0.045f), new Vector3(0.06f, 0.075f, 0.045f), 9, 6);
    }

    /// <summary>Origin at the knee, sole at -0.49.</summary>
    static void Shin(ModelBuilder s)
    {
        s.Paint(Trousers, Grit.Cloth).Tube(10, new[] { new Ring(0, 0.03f, 0, 0.055f, 0.062f), new Ring(0, -0.12f, -0.012f, 0.066f, 0.075f), new Ring(0, -0.29f, -0.004f, 0.06f, 0.066f) });
        s.Rough(0.008f, 9f);
        s.Paint(Leather, Grit.Plain).Tube(10, new[] { new Ring(0, -0.25f, -0.002f, 0.06f, 0.067f), new Ring(0, -0.3f, -0.002f, 0.064f, 0.07f), new Ring(0, -0.42f, 0, 0.052f, 0.06f) });
        s.Blob(12, 8, d => new Vector3(d.x * 0.055f * (1f + 0.12f * d.z), -0.44f + d.y * (d.y > 0 ? 0.065f * (1f - 0.45f * Mathf.Max(0f, d.z)) : 0.03f), 0.045f + d.z * 0.145f));
        s.Paint(Polymer, Grit.Plain).Box(new Vector3(0, -0.475f, 0.045f), new Vector3(0.108f, 0.03f, 0.29f), 0.012f);
    }

    static void Rifle(ModelBuilder s)
    {
        var worn = new Color(0.4f, 0.4f, 0.41f);
        // Receiver: upper and lower, with the ejection port and a bolt.
        s.Paint(Steel, Grit.Metal);
        s.Box(new Vector3(0, 0.022f, 0.01f), new Vector3(0.058f, 0.062f, 0.36f), 0.009f);
        s.Box(new Vector3(0, -0.03f, 0.03f), new Vector3(0.05f, 0.06f, 0.25f), 0.008f);
        s.Box(new Vector3(0, -0.075f, 0.1f), new Vector3(0.054f, 0.05f, 0.09f), 0.008f); // magazine well
        s.Paint(Polymer, Grit.Plain).Box(new Vector3(0.0285f, 0.025f, 0.04f), new Vector3(0.006f, 0.028f, 0.09f), 0.002f);
        s.Paint(worn, Grit.Metal).Box(new Vector3(0.031f, 0.025f, 0.03f), new Vector3(0.004f, 0.02f, 0.055f), 0.001f);
        s.Rod(new Vector3(0.03f, 0.044f, -0.02f), new Vector3(0.056f, 0.044f, -0.02f), 0.006f, 0.007f, 6);
        foreach (var pin in new[] { new Vector3(0, -0.03f, -0.07f), new Vector3(0, -0.035f, 0.05f), new Vector3(0, -0.02f, 0.145f) })
            s.Rod(pin - Vector3.right * 0.0275f, pin + Vector3.right * 0.0275f, 0.0055f, -1f, 6);
        s.Box(new Vector3(-0.0275f, -0.012f, -0.05f), new Vector3(0.006f, 0.008f, 0.03f), 0.002f);

        // Handguard with cooling slots, showing the barrel inside.
        s.Paint(Polymer, Grit.Plain);
        s.At(0, 0.022f, 0, 90f);
        s.Tube(8, new[] { new Ring(0, 0.185f, 0, 0.031f, 0.031f), new Ring(0, 0.2f, 0, 0.035f, 0.035f), new Ring(0, 0.41f, 0, 0.032f, 0.032f), new Ring(0, 0.42f, 0, 0.028f, 0.028f) }, 0.25f);
        s.Home();
        s.Paint(new Color(0.02f, 0.02f, 0.02f), Grit.Plain);
        for (int i = 0; i < 5; i++)
            foreach (int side in new[] { -1, 1 }) s.Box(new Vector3(side * 0.0335f, 0.026f, 0.225f + i * 0.039f), new Vector3(0.004f, 0.014f, 0.024f), 0.0015f);
        s.Paint(Steel, Grit.Metal);
        s.Rod(new Vector3(0, 0.03f, 0.4f), new Vector3(0, 0.03f, 0.55f), 0.0115f, 0.0105f, 10);
        s.Box(new Vector3(0, 0.03f, 0.475f), new Vector3(0.034f, 0.036f, 0.03f), 0.006f); // gas block
        s.Paint(worn, Grit.Metal); // muzzle brake
        s.At(0, 0.03f, 0, 90f).Tube(10, new[] { new Ring(0.535f, 0.015f), new Ring(0.54f, 0.0185f), new Ring(0.6f, 0.0185f), new Ring(0.605f, 0.0165f) }).Home();
        s.Paint(new Color(0.02f, 0.02f, 0.02f), Grit.Plain);
        for (int i = 0; i < 3; i++) s.Box(new Vector3(0, 0.03f, 0.554f + i * 0.017f), new Vector3(0.0385f, 0.012f, 0.0075f), 0.001f);
        s.Box(new Vector3(0, 0.03f, 0.6045f), new Vector3(0.012f, 0.012f, 0.003f), 0.001f);

        // Rail, front post and a red-dot sight you look through.
        s.Paint(Steel, Grit.Metal).Box(new Vector3(0, 0.057f, 0.12f), new Vector3(0.018f, 0.01f, 0.58f), 0.002f);
        for (int i = 0; i < 24; i++) s.Box(new Vector3(0, 0.0635f, -0.15f + i * 0.0235f), new Vector3(0.021f, 0.006f, 0.012f), 0.0015f);
        s.Rod(new Vector3(0, 0.06f, 0.475f), new Vector3(0, 0.1f, 0.475f), 0.0035f, 0.0025f, 5);
        foreach (int side in new[] { -1, 1 }) s.At(side * 0.014f, 0.085f, 0.475f, 0, 0, side * -14f).Box(Vector3.zero, new Vector3(0.004f, 0.04f, 0.014f), 0.001f).Home();
        s.Paint(Polymer, Grit.Plain);
        s.Box(new Vector3(0, 0.074f, 0.03f), new Vector3(0.036f, 0.02f, 0.075f), 0.004f);
        foreach (int side in new[] { -1, 1 }) s.Box(new Vector3(side * 0.0215f, 0.107f, 0.05f), new Vector3(0.005f, 0.056f, 0.03f), 0.002f);
        s.Box(new Vector3(0, 0.136f, 0.05f), new Vector3(0.048f, 0.005f, 0.034f), 0.002f);
        s.Paint(new Color(1f, 0.12f, 0.08f), Grit.Glow, 2.6f).Ball(new Vector3(0, 0.107f, 0.052f), Vector3.one * 0.0028f, 6, 4);

        // Grip, trigger, stock.
        s.Paint(Polymer, Grit.Plain);
        s.At(0, -0.055f, -0.085f, 18f).Tube(8, new[] { new Ring(0, 0.02f, 0, 0.018f, 0.028f), new Ring(0, -0.05f, 0, 0.0195f, 0.026f), new Ring(0, -0.115f, 0, 0.021f, 0.03f), new Ring(0, -0.122f, 0, 0.018f, 0.027f) }, 0.2f).Home();
        s.Rod(new Vector3(0, -0.06f, -0.045f), new Vector3(0, -0.093f, -0.03f), 0.0035f, -1f, 5).Rod(new Vector3(0, -0.093f, -0.03f), new Vector3(0, -0.09f, 0.04f), 0.0035f, -1f, 5).Rod(new Vector3(0, -0.062f, -0.012f), new Vector3(0, -0.084f, -0.004f), 0.003f, -1f, 5);
        s.Paint(Steel, Grit.Metal).Rod(new Vector3(0, 0.018f, -0.16f), new Vector3(0, 0.018f, -0.32f), 0.017f, -1f, 10);
        s.Paint(Polymer, Grit.Plain);
        s.At(0, 0.018f, 0, 90f).Tube(8, new[] { new Ring(0, -0.4f, 0.05f, 0.017f, 0.05f), new Ring(0, -0.38f, 0.05f, 0.019f, 0.052f), new Ring(0, -0.27f, 0.012f, 0.02f, 0.03f), new Ring(0, -0.25f, 0.004f, 0.019f, 0.023f) }, 0.3f).Home();

        // Cloth tape round the handguard, and a painted stripe in the player's colour.
        s.Paint(Make.Shade(Color.white, 0.6f), Grit.Cloth, 0f, 1f);
        s.At(0, 0.022f, 0, 90f).Tube(10, new[] { new Ring(0, 0.352f, 0, 0.0365f, 0.0365f), new Ring(0, 0.358f, 0, 0.038f, 0.038f), new Ring(0, 0.385f, 0, 0.037f, 0.037f), new Ring(0, 0.39f, 0, 0.034f, 0.034f) }, 0.2f).Home();
        s.Paint(Color.white, Grit.Glow, 1f, 1f);
        foreach (int side in new[] { -1, 1 }) s.Box(new Vector3(side * 0.0292f, 0.042f, -0.085f), new Vector3(0.002f, 0.006f, 0.12f), 0.0008f);
    }

    /// <summary>Origin in the middle of the magazine.</summary>
    static void Magazine(ModelBuilder s)
    {
        s.Paint(new Color(0.12f, 0.12f, 0.125f), Grit.Metal);
        s.Tube(8, new[] { new Ring(0, 0.1f, 0, 0.017f, 0.034f), new Ring(0, 0.02f, 0.002f, 0.017f, 0.034f), new Ring(0, -0.05f, 0.012f, 0.017f, 0.034f), new Ring(0, -0.105f, 0.027f, 0.017f, 0.034f) }, 0.6f);
        s.Paint(new Color(0.07f, 0.07f, 0.07f), Grit.Plain).At(0, -0.106f, 0.028f, -14f).Box(Vector3.zero, new Vector3(0.042f, 0.014f, 0.08f), 0.004f).Home();
        s.Paint(new Color(0.85f, 0.6f, 0.22f), Grit.Metal).Rod(new Vector3(0, 0.106f, -0.022f), new Vector3(0, 0.106f, 0.02f), 0.007f, 0.004f, 6);
        s.Paint(Color.white, Grit.Cloth, 0f, 1f).Tube(8, new[] { new Ring(0, -0.04f, 0.0105f, 0.0185f, 0.0355f), new Ring(0, -0.066f, 0.0165f, 0.0185f, 0.0355f) }, 0.6f); // coloured tape
    }

    /// <summary>Both hands on the rifle and the forearms behind them, in the rifle's space.</summary>
    static void Gloves(ModelBuilder s)
    {
        var glove = new Color(0.12f, 0.11f, 0.1f);

        // Right hand round the grip, finger along the trigger.
        s.Paint(glove, Grit.Cloth);
        s.Ball(new Vector3(0.012f, -0.105f, -0.105f), new Vector3(0.037f, 0.05f, 0.04f), 10, 7);
        for (int i = 0; i < 4; i++)
        {
            float y = -0.075f - i * 0.022f, z = -0.068f - i * 0.0065f;
            if (i == 0) { s.Rod(new Vector3(0.032f, y, z - 0.02f), new Vector3(0.03f, y + 0.004f, z + 0.03f), 0.0115f, 0.0105f, 6).Rod(new Vector3(0.03f, y + 0.004f, z + 0.03f), new Vector3(0.008f, y - 0.002f, z + 0.062f), 0.0105f, 0.0085f, 6); continue; }
            s.Rod(new Vector3(0.034f, y, z - 0.03f), new Vector3(0.027f, y, z + 0.016f), 0.0125f, 0.0115f, 6).Rod(new Vector3(0.027f, y, z + 0.016f), new Vector3(-0.022f, y - 0.002f, z + 0.018f), 0.0115f, 0.0095f, 6);
        }
        s.Rod(new Vector3(0.0f, -0.068f, -0.128f), new Vector3(-0.026f, -0.058f, -0.075f), 0.014f, 0.0105f, 6); // thumb
        s.Paint(Make.Shade(glove, 1.7f), Grit.Plain).Ball(new Vector3(0.042f, -0.098f, -0.1f), new Vector3(0.01f, 0.03f, 0.022f), 7, 5); // knuckle guard

        // Left hand cupped under the handguard.
        s.Paint(glove, Grit.Cloth);
        s.Ball(new Vector3(-0.014f, -0.03f, 0.275f), new Vector3(0.036f, 0.026f, 0.05f), 10, 7);
        for (int i = 0; i < 4; i++)
        {
            float z = 0.238f + i * 0.0235f;
            s.Rod(new Vector3(0.0f, -0.03f, z), new Vector3(0.038f, -0.012f, z + 0.006f), 0.0125f, 0.0115f, 6).Rod(new Vector3(0.038f, -0.012f, z + 0.006f), new Vector3(0.036f, 0.024f, z + 0.01f), 0.0115f, 0.009f, 6);
        }
        s.Rod(new Vector3(-0.034f, -0.024f, 0.25f), new Vector3(-0.044f, 0.004f, 0.285f), 0.014f, 0.0125f, 6).Rod(new Vector3(-0.044f, 0.004f, 0.285f), new Vector3(-0.037f, 0.026f, 0.32f), 0.0125f, 0.01f, 6);
        s.Paint(Make.Shade(glove, 1.7f), Grit.Plain).Ball(new Vector3(-0.036f, -0.036f, 0.262f), new Vector3(0.016f, 0.016f, 0.032f), 7, 5);

        // Forearms: glove cuff, then a sleeve in the player's colour, creased.
        Forearm(s, glove, new Vector3(0.016f, -0.125f, -0.135f), new Vector3(0.085f, -0.31f, -0.5f));
        Forearm(s, glove, new Vector3(-0.024f, -0.05f, 0.232f), new Vector3(-0.36f, -0.3f, -0.22f));
    }

    static void Forearm(ModelBuilder s, Color glove, Vector3 wrist, Vector3 elbow)
    {
        Vector3 On(float t) => Vector3.Lerp(wrist, elbow, t);
        s.Paint(glove, Grit.Cloth).Rod(wrist, On(0.16f), 0.031f, 0.037f, 9);
        s.Paint(Make.Shade(glove, 0.6f), Grit.Plain).Rod(On(0.1f), On(0.135f), 0.0385f, 0.039f, 9);
        s.Paint(Color.white * 0.85f, Grit.Cloth, 0f, 1f);
        var d = elbow - wrist;
        s.At(wrist, Quaternion.FromToRotation(Vector3.up, d.normalized));
        var rings = new Ring[9];
        for (int i = 0; i < rings.Length; i++)
        {
            float t = i / (rings.Length - 1f), crease = i % 2 == 0 ? 0.0035f : -0.002f, r = Mathf.Lerp(0.042f, 0.062f, t) + crease;
            rings[i] = new Ring(0, d.magnitude * Mathf.Lerp(0.15f, 1f, t), 0, r, r * 0.95f);
        }
        s.Tube(11, rings).Home();
    }
}
