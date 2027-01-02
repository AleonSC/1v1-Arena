using System.Collections.Generic;
using UnityEngine;
using Ring = ModelBuilder.Ring;

/// <summary>
/// The undead, in six kinds of part so they can shamble: torso (origin at the hips), head (middle of the skull), thigh
/// (hip), shin (knee), and arms that reach forward along +Z: upper arm (shoulder) and forearm with hand (elbow).
/// A variant packs the kind of zombie, its skin and its outfit; see Variant(). Tint: clothes, or skin for heads.
/// </summary>
public static class ZombieModels
{
    public const int Walker = 0, Runner = 1, Brute = 2, Outfits = 6, Skins = 3;
    /// <summary>Walker outfits.</summary>
    const int Shirt = 0, Suit = 1, Hoodie = 2, Worker = 3, Bare = 4, Patient = 5;

    public static readonly Color[] SkinTones = { new Color(0.36f, 0.43f, 0.29f), new Color(0.39f, 0.41f, 0.4f), new Color(0.43f, 0.36f, 0.26f) };
    static readonly Color Blood = new Color(0.3f, 0.02f, 0.015f), Meat = new Color(0.42f, 0.07f, 0.05f), Bone = new Color(0.74f, 0.68f, 0.54f), Dark = new Color(0.06f, 0.05f, 0.05f);

    public static int Variant(int kind, int skin, int outfit) => kind * 32 + skin * 8 + outfit;

    public static Mesh Build(Shape shape, int variant)
    {
        int kind = variant / 32, skin = variant / 8 % 4, outfit = variant % 8;
        var s = new ModelBuilder(variant * 31 + (int)shape);
        switch (shape)
        {
            case Shape.ZombieTorso: if (kind == Brute) BruteTorso(s, SkinTones[skin]); else Torso(s, SkinTones[skin], kind == Runner, outfit); break;
            case Shape.ZombieHead: Head(s, kind, outfit); break;
            case Shape.ZombieThigh: Thigh(s, kind); break;
            case Shape.ZombieShin: Shin(s, kind, SkinTones[skin], outfit); break;
            case Shape.ZombieArm: Arm(s, kind, SkinTones[skin], outfit); break;
            case Shape.ZombieHand: Hand(s, kind, SkinTones[skin], outfit); break;
        }
        return s.Bake(shape + " " + variant);
    }

    // ---------------------------------------------------------------- body

    static void Torso(ModelBuilder s, Color skin, bool runner, int outfit)
    {
        float thin = runner ? 0.8f : 1f;
        bool bare = !runner && outfit == Bare;
        var cloth = runner ? new Color(0.5f, 0.12f, 0.1f) : Color.white;
        float tint = runner ? 0f : 1f;

        // Neck and chest underneath, wasted away.
        s.Paint(skin, Grit.Flesh);
        s.Tube(10, new[]
        {
            new Ring(0, -0.05f, 0, 0.15f * thin, 0.1f), new Ring(0, 0.1f, 0.01f, 0.13f * thin, 0.085f), new Ring(0, 0.24f, 0.01f, 0.135f * thin, 0.085f),
            new Ring(0, 0.42f, 0.02f, 0.185f * thin, 0.115f), new Ring(0, 0.58f, 0.01f, 0.2f * thin, 0.115f), new Ring(0, 0.67f, 0, 0.13f * thin, 0.085f),
            new Ring(0, 0.72f, 0.005f, 0.065f, 0.062f), new Ring(0, 0.86f, 0.03f, 0.055f, 0.055f),
        }, 0.12f);
        s.Paint(new Color(0.11f, 0.11f, 0.13f), Grit.Cloth); // seat of the trousers, joining the legs
        s.Tube(12, new[] { new Ring(0, 0.03f, 0, 0.15f * thin, 0.105f), new Ring(0, -0.04f, 0, 0.18f * thin, 0.125f), new Ring(0, -0.11f, 0, 0.165f * thin, 0.115f), new Ring(0, -0.18f, 0, 0.05f, 0.07f) }, 0.1f);
        if (bare || runner) Ribs(s, skin, thin);

        if (!bare)
        {
            // Shirt or jacket, hanging loose, open at the front for some.
            bool open = outfit == Suit && !runner, hood = outfit == Hoodie || runner;
            if (open)
            {
                s.Paint(new Color(0.62f, 0.6f, 0.55f), Grit.Cloth);
                Shell(s, 1.06f * thin, 0.02f, 0, 360);
                s.Paint(new Color(0.42f, 0.06f, 0.06f), Grit.Cloth); // tie
                s.At(0.01f, 0.5f, 0.128f, 6f).Box(new Vector3(0, -0.12f, 0), new Vector3(0.055f, 0.3f, 0.012f)).Box(new Vector3(0, 0.05f, 0), new Vector3(0.05f, 0.05f, 0.025f)).Home();
            }
            s.Paint(cloth, Grit.Cloth, 0f, tint);
            float gap = open ? 32f : runner ? 24f : 0f;
            Shell(s, (open ? 1.2f : 1.12f) * thin, open || outfit == Patient ? -0.24f : -0.07f, gap, 360f - gap);
            Rags(s, (open ? 0.19f : 0.175f) * thin, open || outfit == Patient ? -0.23f : -0.06f, gap, 14);

            if (hood) // bunched up behind the neck
                s.Tube(10, new[] { new Ring(0, 0.66f, -0.02f, 0.155f, 0.125f), new Ring(0, 0.72f, -0.05f, 0.15f, 0.13f), new Ring(0, 0.78f, -0.075f, 0.115f, 0.1f), new Ring(0, 0.8f, -0.07f, 0.075f, 0.065f) }, 0f, false);
            if (outfit == Worker && !runner)
            {
                s.Paint(new Color(0.95f, 0.36f, 0.06f), Grit.Cloth);
                Shell(s, 1.2f, 0.06f, 14f, 346f);
                s.Paint(new Color(0.8f, 0.85f, 0.7f), Grit.Plain, 0.35f); // reflective bands
                s.Tube(12, new[] { new Ring(0, 0.25f, 0.012f, 0.188f, 0.13f), new Ring(0, 0.3f, 0.012f, 0.192f, 0.133f) }, 0.12f, false, 14f, 346f);
                foreach (int side in new[] { -1, 1 }) s.At(side * 0.115f, 0.48f, 0.142f, -6f).Box(Vector3.zero, new Vector3(0.05f, 0.34f, 0.012f)).Home();
            }
            if (!open && !runner) Wound(s, s.Range(-0.1f, 0.1f), s.Range(0.22f, 0.48f), 0.125f, s.Range(0.055f, 0.09f));
        }
        if (outfit != Patient || runner)
        {
            s.Paint(new Color(0.09f, 0.07f, 0.06f), Grit.Plain); // belt
            s.Tube(12, new[] { new Ring(0, -0.055f, 0, 0.172f * thin, 0.122f), new Ring(0, -0.01f, 0, 0.17f * thin, 0.12f) }, 0.12f, false);
            s.Paint(new Color(0.6f, 0.55f, 0.4f), Grit.Metal);
            s.Box(new Vector3(0, -0.033f, 0.122f), new Vector3(0.05f, 0.038f, 0.012f), 0.003f);
        }
        s.Rough(0.012f, 7f);
        Grime(s, -0.1f, 0.3f);
    }

    /// <summary>Clothing around the chest, from `bottom` up to the collar.</summary>
    static void Shell(ModelBuilder s, float size, float bottom, float from, float to) => s.Tube(14, new[]
    {
        new Ring(0, bottom, 0.004f, 0.165f * size, 0.118f * size), new Ring(0, Mathf.Max(bottom + 0.06f, 0.08f), 0.01f, 0.152f * size, 0.108f * size), new Ring(0, 0.26f, 0.01f, 0.155f * size, 0.107f * size),
        new Ring(0, 0.42f, 0.015f, 0.19f * size, 0.122f * size), new Ring(0, 0.58f, 0.005f, 0.205f * size, 0.12f * size), new Ring(0, 0.665f, 0, 0.15f * size, 0.092f * size), new Ring(0, 0.7f, 0.004f, 0.085f * size, 0.075f * size),
    }, 0.12f, false, from, to);

    /// <summary>A torn hem: strips of cloth of different lengths.</summary>
    static void Rags(ModelBuilder s, float radius, float y, float gap, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float a = (gap + (360f - gap * 2f) * i / count) * Mathf.Deg2Rad, b = (gap + (360f - gap * 2f) * (i + 1.15f) / count) * Mathf.Deg2Rad, length = s.Range(0.03f, 0.15f);
            Vector3 Around(float angle, float drop) => new Vector3(Mathf.Sin(angle) * radius, y - drop, Mathf.Cos(angle) * radius * 0.72f);
            s.Quad(Around(b, -0.02f), Around(b, length * s.Range(0.5f, 1f)), Around(a, length), Around(a, -0.02f), true);
        }
    }

    static void Ribs(ModelBuilder s, Color skin, float thin)
    {
        // The belly has been got at: ribs over a dark red hollow.
        s.Paint(Meat, Grit.Gore);
        s.Ball(new Vector3(0.03f, 0.27f, 0.05f), new Vector3(0.1f * thin, 0.15f, 0.06f));
        s.Paint(Bone, Grit.Plain);
        for (int i = 0; i < 4; i++)
            foreach (int side in new[] { -1, 1 })
            {
                float y = 0.31f + i * 0.055f, w = (0.128f + i * 0.012f) * thin, z = 0.112f + i * 0.004f;
                s.Rod(new Vector3(side * w, y + 0.03f, 0.045f), new Vector3(side * w * 0.72f, y + 0.01f, z - 0.012f), 0.0105f, 0.011f, 5);
                s.Rod(new Vector3(side * w * 0.72f, y + 0.01f, z - 0.012f), new Vector3(side * 0.02f, y + 0.02f, z + 0.012f), 0.011f, 0.009f, 5);
            }
        s.Rod(new Vector3(0, 0.3f, 0.116f), new Vector3(0, 0.53f, 0.132f), 0.014f, 0.017f, 5);
        s.Paint(Make.Shade(skin, 0.7f), Grit.Flesh); // collarbones
        foreach (int side in new[] { -1, 1 }) s.Rod(new Vector3(side * 0.17f * thin, 0.63f, 0.05f), new Vector3(side * 0.02f, 0.6f, 0.105f), 0.013f, 0.012f, 5);
    }

    /// <summary>A bite: torn edges around raw flesh, a rib showing.</summary>
    static void Wound(ModelBuilder s, float x, float y, float z, float size)
    {
        s.At(new Vector3(x, y, z - 0.012f), Quaternion.Euler(-4f, x * 150f, s.Range(0f, 180f)));
        s.Paint(Blood, Grit.Gore).Ball(Vector3.zero, new Vector3(size, size * 0.75f, 0.022f), 9, 5);
        s.Paint(Meat, Grit.Gore).Ball(new Vector3(0, 0, 0.012f), new Vector3(size * 0.6f, size * 0.42f, 0.02f), 7, 4);
        s.Home();
    }

    static void BruteTorso(ModelBuilder s, Color skin)
    {
        // A slab of a body: huge shoulders, a heavy gut, a head sunk between them.
        s.Paint(skin, Grit.Flesh);
        s.Tube(16, new[]
        {
            new Ring(0, -0.09f, 0, 0.25f, 0.2f), new Ring(0, 0.06f, 0.06f, 0.31f, 0.27f), new Ring(0, 0.22f, 0.075f, 0.33f, 0.29f), new Ring(0, 0.38f, 0.045f, 0.34f, 0.25f),
            new Ring(0, 0.54f, 0.01f, 0.41f, 0.24f), new Ring(0, 0.68f, -0.03f, 0.42f, 0.22f), new Ring(0, 0.78f, -0.05f, 0.29f, 0.18f), new Ring(0, 0.84f, -0.04f, 0.14f, 0.13f), new Ring(0, 0.92f, 0f, 0.11f, 0.11f),
        }, 0.14f);
        s.Rough(0.025f, 4f);

        // A burst seam down the gut, stitched shut, and boils that glow a sickly green.
        s.Paint(Blood, Grit.Gore);
        s.Tube(6, new[] { new Ring(0.07f, 0.02f, 0.312f, 0.012f, 0.012f), new Ring(0.05f, 0.14f, 0.36f, 0.03f, 0.018f), new Ring(0.04f, 0.27f, 0.356f, 0.032f, 0.018f), new Ring(0.07f, 0.4f, 0.29f, 0.012f, 0.012f) });
        s.Paint(new Color(0.1f, 0.09f, 0.08f), Grit.Plain);
        for (int i = 0; i < 5; i++) { float y = 0.08f + i * 0.065f; s.Rod(new Vector3(-0.015f, y, 0.348f - Mathf.Abs(i - 2) * 0.013f), new Vector3(0.12f, y + 0.02f, 0.35f - Mathf.Abs(i - 2) * 0.016f), 0.007f, -1f, 4); }
        for (int i = 0; i < 9; i++)
        {
            float a = s.Range(-1.2f, 1.2f) + (i % 3 == 0 ? Mathf.PI : 0f), y = s.Range(0.3f, 0.7f), size = s.Range(0.022f, 0.05f), w = y > 0.5f ? 0.4f : 0.33f;
            s.Paint(new Color(0.5f, 0.56f, 0.16f), Grit.Gore, s.Range(0.05f, 0.35f));
            s.Ball(new Vector3(Mathf.Sin(a) * w * 0.94f, y, Mathf.Cos(a) * (y > 0.5f ? 0.2f : 0.25f)), Vector3.one * size, 7, 5);
        }

        // Scrap armour chained to the shoulders.
        foreach (int side in new[] { -1, 1 })
        {
            s.Paint(new Color(0.34f, 0.33f, 0.33f), Grit.Rust);
            s.At(new Vector3(side * 0.37f, 0.72f, -0.02f), Quaternion.Euler(0, 0, side * -24f));
            s.Tube(10, new[] { new Ring(0, -0.09f, 0, 0.19f, 0.22f), new Ring(0, 0.03f, 0, 0.175f, 0.2f), new Ring(0, 0.1f, 0, 0.11f, 0.13f), new Ring(0, 0.125f, 0, 0.03f, 0.04f) }, 0.2f);
            s.Paint(new Color(0.4f, 0.4f, 0.42f), Grit.Metal);
            for (int k = -1; k <= 1; k++) s.Tube(6, new[] { new Ring(side * 0.05f, 0.06f, k * 0.1f, 0.026f, 0.026f), new Ring(side * 0.11f, 0.24f, k * 0.12f, 0.002f, 0.002f) });
            s.Home();
        }
        s.Paint(new Color(0.3f, 0.29f, 0.28f), Grit.Metal);
        for (int i = 0; i < 13; i++) // chain across the chest
        {
            float t = i / 12f, x = Mathf.Lerp(-0.34f, 0.3f, t), y = Mathf.Lerp(0.68f, 0.42f, t) - Mathf.Sin(t * Mathf.PI) * 0.05f, z = 0.2f + Mathf.Sin(t * Mathf.PI) * 0.095f;
            s.At(x, y, z, i % 2 * 90f, 0, -22f).Box(Vector3.zero, new Vector3(0.062f, 0.03f, 0.014f), 0.007f);
        }
        s.Home();
        s.Paint(new Color(0.16f, 0.13f, 0.1f), Grit.Cloth); // what's left of a leather apron
        s.Tube(12, new[] { new Ring(0, -0.3f, 0.05f, 0.27f, 0.24f), new Ring(0, -0.08f, 0.03f, 0.275f, 0.235f), new Ring(0, 0.03f, 0.05f, 0.315f, 0.268f) }, 0.12f, false, -115f, 115f);
        Grime(s, -0.3f, 0.35f);
    }

    static void Grime(ModelBuilder s, float low, float high) => s.Recolour((p, c) =>
        Make.Shade(c, Mathf.Lerp(0.62f, 1f, Mathf.InverseLerp(low, high, p.y)) * (0.86f + 0.14f * ModelBuilder.Wobble(p * 9f, 4f))));

    // ---------------------------------------------------------------- head

    static float Near(Vector3 d, float x, float y, float z, float size)
    {
        var n = new Vector3(x, y, z).normalized;
        return Mathf.Exp(-(d - n).sqrMagnitude / (size * size));
    }

    static void Head(ModelBuilder s, int kind, int style)
    {
        bool brute = kind == Brute, runner = kind == Runner;
        float wide = brute ? 1.04f : runner ? 0.9f : 1f, gape = s.Range(0.7f, 1.15f), lopsided = s.Range(-0.25f, 0.25f);

        Vector3 Skull(Vector3 d)
        {
            float side = Mathf.Abs(d.x);
            var m = new Vector3(side, d.y, d.z);
            var p = new Vector3(d.x * 0.185f * wide, d.y * 0.235f, d.z * 0.215f);
            if (d.y < 0f) { p.x *= 1f + d.y * (brute ? 0.05f : 0.34f); p.z *= 1f + d.y * 0.12f; } // narrows to the chin
            if (d.z < 0f && d.y < -0.2f) p.z *= 0.8f;
            float push = 0.022f * Near(m, 0.3f, 0.36f, 0.9f, 0.26f)         // brow
                       + 0.018f * Near(m, 0.72f, -0.08f, 0.7f, 0.22f)       // cheekbones
                       + 0.026f * Near(m, 0f, -0.05f, 1f, 0.1f)             // what's left of the nose
                       - 0.062f * Near(m, 0.36f, 0.1f, 0.92f, 0.17f)        // eye sockets
                       - 0.03f * Near(m, 0.62f, -0.42f, 0.66f, 0.24f)       // hollow cheeks
                       - 0.075f * gape * Near(m, 0f, -0.5f, 0.86f, 0.24f);  // open mouth
            return p + d * push;
        }

        Color Face(Vector3 d)
        {
            var m = new Vector3(Mathf.Abs(d.x), d.y, d.z);
            var c = Color.white * 0.92f;
            c = Color.Lerp(c, new Color(0.2f, 0.15f, 0.16f), Mathf.Clamp01(1.5f * Near(m, 0.36f, 0.1f, 0.92f, 0.2f)));
            c = Color.Lerp(c, new Color(0.24f, 0.03f, 0.03f), Mathf.Clamp01(1.7f * Near(m, 0f, -0.5f, 0.86f, 0.23f)));
            return Color.Lerp(c, new Color(0.62f, 0.5f, 0.5f), 0.6f * Near(m, 0.62f, -0.42f, 0.66f, 0.3f));
        }

        s.Paint(Color.white, Grit.Flesh, 0f, 1f).Blob(20, 16, Skull, Face);
        s.Rough(0.008f, 11f);

        // Eyes burning in the dark: the first thing you see of them.
        var glow = runner ? new Color(1f, 0.62f, 0.1f) : brute ? new Color(1f, 0.2f, 0.06f) : new Color(1f, 0.1f, 0.05f);
        s.Paint(glow, Grit.Glow, 2.4f);
        foreach (int side in new[] { -1, 1 })
            s.Ball(new Vector3(side * 0.068f * wide, 0.02f + side * lopsided * 0.02f, 0.158f), Vector3.one * (brute ? 0.03f : 0.025f) * (1f + side * lopsided), 8, 6);

        // Teeth, and a jaw hanging by a thread.
        s.Paint(new Color(0.66f, 0.6f, 0.42f), Grit.Plain);
        for (int i = 0; i < 7; i++)
        {
            float a = (i - 3) * 0.2f;
            if (s.Chance(0.16f)) continue;
            s.At(new Vector3(Mathf.Sin(a) * 0.082f * wide, -0.077f, 0.1f + Mathf.Cos(a) * 0.076f), Quaternion.Euler(0, a * Mathf.Rad2Deg, s.Range(-9f, 9f)));
            s.Tube(4, new[] { new Ring(0, 0.012f, 0, 0.0105f, 0.007f), new Ring(0, -0.02f * s.Range(0.7f, 1.2f), 0, 0.005f, 0.004f) });
        }
        float drop = -0.155f - 0.03f * gape;
        for (int i = 0; i < 6; i++)
        {
            float a = (i - 2.5f) * 0.22f;
            if (s.Chance(0.16f)) continue;
            s.At(new Vector3(Mathf.Sin(a) * 0.076f * wide, drop + 0.018f, 0.083f + Mathf.Cos(a) * 0.07f), Quaternion.Euler(0, a * Mathf.Rad2Deg, s.Range(-9f, 9f)));
            s.Tube(4, new[] { new Ring(0, -0.012f, 0, 0.01f, 0.007f), new Ring(0, 0.018f * s.Range(0.7f, 1.2f), 0, 0.005f, 0.004f) });
        }
        s.Home().Paint(Color.white * 0.8f, Grit.Flesh, 0f, 1f);
        float jaw = brute ? 0.125f : 0.095f * wide;
        s.Blob(12, 7, d => new Vector3(d.x * jaw, drop - 0.012f + d.y * (brute ? 0.05f : 0.034f) - 0.012f * Mathf.Max(0f, d.z), 0.055f + d.z * (brute ? 0.13f : 0.108f)),
                      d => d.y > 0.35f ? new Color(0.3f, 0.05f, 0.05f) : Color.white * 0.8f);
        foreach (int side in new[] { -1, 1 })
        {
            s.Ball(new Vector3(side * 0.183f * wide, -0.01f, -0.01f), new Vector3(0.018f, 0.042f, 0.028f), 7, 5); // ears
            s.Paint(Meat, Grit.Gore).Rod(new Vector3(side * 0.12f * wide, -0.06f, 0.06f), new Vector3(side * jaw * 0.85f, drop, 0.045f), 0.017f, 0.02f, 5).Paint(Color.white * 0.8f, Grit.Flesh, 0f, 1f);
        }

        if (brute)
        {
            s.Paint(new Color(0.38f, 0.37f, 0.36f), Grit.Rust); // a steel plate bolted over the scalp
            s.Blob(14, 9, d => { var p = Skull(d); return d.y > 0.42f + 0.1f * d.x ? p * 1.07f : p * 0.88f; });
            s.Paint(new Color(0.55f, 0.55f, 0.55f), Grit.Metal);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; s.Ball(new Vector3(Mathf.Sin(a) * 0.15f, 0.148f + Mathf.Sin(a) * 0.012f, Mathf.Cos(a) * 0.175f), Vector3.one * 0.014f, 6, 4); }
        }
        else if (runner) Hood(s);
        else Hair(s, style, Skull);
        s.Recolour((p, c) => Make.Shade(c, 0.9f + 0.1f * ModelBuilder.Wobble(p * 20f, 2f)));
    }

    static void Hair(ModelBuilder s, int outfit, System.Func<Vector3, Vector3> skull)
    {
        var hair = new[] { new Color(0.13f, 0.09f, 0.06f), new Color(0.2f, 0.19f, 0.18f), new Color(0.09f, 0.08f, 0.08f), new Color(0.26f, 0.17f, 0.08f), new Color(0.3f, 0.28f, 0.24f), new Color(0.16f, 0.08f, 0.05f) }[outfit % 6];
        if (outfit == Worker)
        {
            s.Paint(new Color(0.85f, 0.6f, 0.08f), Grit.Rust); // hard hat
            s.Blob(16, 10, d => d.y > 0.2f ? new Vector3(d.x * 0.215f, 0.04f + d.y * 0.225f, d.z * 0.25f) : new Vector3(d.x * 0.18f, 0.07f, d.z * 0.2f));
            s.Tube(16, new[] { new Ring(0, 0.075f, 0.018f, 0.232f, 0.285f), new Ring(0, 0.09f, 0.014f, 0.222f, 0.27f) });
            return;
        }
        if (outfit == Bare) // scalped
        {
            s.Paint(Blood, Grit.Gore).Blob(14, 9, d => { var p = skull(d); return d.y > 0.55f + 0.25f * d.x ? p * 1.025f : p * 0.88f; });
            s.Paint(Bone, Grit.Plain).Blob(12, 8, d => { var p = skull(d); return d.y > 0.78f + 0.3f * d.x ? p * 1.045f : p * 0.86f; });
            return;
        }
        s.Paint(hair, Grit.Cloth);
        s.Blob(16, 11, d => { var p = skull(d); return d.y > (d.z > 0.1f ? 0.5f : -0.12f) + 0.1f * ModelBuilder.Wobble(d * 4f, 3f) ? p * (1.045f + 0.03f * ModelBuilder.Wobble(d * 7f, 6f)) : p * 0.86f; });
        int strands = outfit == Patient ? 26 : 9; // long and lank, or a few loose ends
        for (int i = 0; i < strands; i++)
        {
            float a = outfit == Patient ? s.Range(0.75f, 5.5f) : s.Range(0f, 6.28f), length = outfit == Patient ? s.Range(0.2f, 0.42f) : s.Range(0.04f, 0.1f), w = 0.013f;
            var at = new Vector3(Mathf.Sin(a) * 0.185f, outfit == Patient ? 0.1f : 0.12f, Mathf.Cos(a) * 0.2f);
            var tip = new Vector3(at.x * 1.12f, at.y - length, at.z * 1.05f + 0.02f);
            var across = new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)) * w;
            s.Triangle(at + across, tip, at - across, true);
        }
    }

    static void Hood(ModelBuilder s)
    {
        // Pulled up over the head, open at the front.
        s.Paint(new Color(0.5f, 0.12f, 0.1f), Grit.Cloth);
        s.Tube(14, new[]
        {
            new Ring(0, -0.24f, -0.05f, 0.15f, 0.13f), new Ring(0, -0.12f, -0.02f, 0.205f, 0.2f), new Ring(0, 0.04f, 0.005f, 0.22f, 0.235f),
            new Ring(0, 0.16f, 0f, 0.2f, 0.225f), new Ring(0, 0.25f, -0.03f, 0.13f, 0.16f), new Ring(0, 0.285f, -0.06f, 0.02f, 0.03f),
        }, 0f, false, 48f, 312f);
        s.Tube(8, new[] { new Ring(0, 0.17f, 0.02f, 0.185f, 0.215f), new Ring(0, 0.262f, -0.01f, 0.11f, 0.15f), new Ring(0, 0.285f, -0.06f, 0.01f, 0.02f) }, 0f, false, -50f, 50f);
    }

    // ---------------------------------------------------------------- limbs

    static void Thigh(ModelBuilder s, int kind)
    {
        float k = kind == Brute ? 1.45f : kind == Runner ? 0.82f : 1f;
        s.Paint(Color.white, Grit.Cloth, 0f, 1f);
        s.Tube(9, new[] { new Ring(0, 0.05f, 0, 0.085f * k, 0.09f * k), new Ring(0, -0.04f, 0, 0.1f * k, 0.105f * k), new Ring(0, -0.24f, 0.012f, 0.088f * k, 0.096f * k), new Ring(0, -0.42f, 0.008f, 0.07f * k, 0.078f * k), new Ring(0, -0.5f, 0, 0.06f * k, 0.066f * k) });
        s.Rough(0.012f, 8f);
        s.Recolour((p, c) => Make.Shade(c, 0.86f + 0.14f * ModelBuilder.Wobble(p * 9f, 1f)));
    }

    static void Shin(ModelBuilder s, int kind, Color skin, int outfit)
    {
        float k = kind == Brute ? 1.45f : kind == Runner ? 0.8f : 1f;
        bool shoe = kind != Brute && outfit != Patient && outfit != Bare;
        s.Paint(skin, Grit.Flesh);
        s.Tube(8, new[] { new Ring(0, 0.03f, 0, 0.055f * k, 0.06f * k), new Ring(0, -0.12f, -0.012f, 0.056f * k, 0.064f * k), new Ring(0, -0.32f, 0, 0.038f * k, 0.042f * k), new Ring(0, -0.44f, 0.01f, 0.038f * k, 0.046f * k) });
        if (outfit == Bare || kind == Runner) // gnawed to the bone
        {
            s.Paint(Meat, Grit.Gore).Ball(new Vector3(0.012f, -0.23f, 0.02f), new Vector3(0.043f * k, 0.09f, 0.045f * k), 8, 6);
            s.Paint(Bone, Grit.Plain).Rod(new Vector3(0.008f, -0.13f, 0.042f * k), new Vector3(0.004f, -0.34f, 0.03f * k), 0.014f, 0.013f, 6);
        }
        float hem = kind == Runner ? -0.12f : outfit == Bare ? -0.1f : s.Range(-0.4f, -0.3f);
        s.Paint(Color.white, Grit.Cloth, 0f, 1f);
        s.Tube(9, new[] { new Ring(0, 0.055f, 0, 0.06f * k, 0.066f * k), new Ring(0, 0f, 0.012f, 0.074f * k, 0.082f * k), new Ring(0, hem * 0.55f, -0.004f, 0.072f * k, 0.08f * k), new Ring(0, hem, 0.002f, 0.07f * k, 0.078f * k) }, 0f, false, 0f, 358f);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.7f, b = a + 0.72f, r = 0.071f * k, length = s.Range(0.01f, 0.07f);
            s.Quad(new Vector3(Mathf.Sin(b) * r, hem + 0.01f, Mathf.Cos(b) * r * 1.1f), new Vector3(Mathf.Sin(b) * r, hem - length * 0.6f, Mathf.Cos(b) * r * 1.1f), new Vector3(Mathf.Sin(a) * r, hem - length, Mathf.Cos(a) * r * 1.1f), new Vector3(Mathf.Sin(a) * r, hem + 0.01f, Mathf.Cos(a) * r * 1.1f), true);
        }
        if (shoe)
        {
            s.Paint(new Color(0.1f, 0.08f, 0.07f), Grit.Plain);
            s.Blob(12, 8, d => new Vector3(d.x * 0.056f * (1f + 0.12f * d.z), -0.425f + d.y * (d.y > 0 ? 0.062f * (1f - 0.5f * Mathf.Max(0f, d.z)) : 0.03f), 0.052f + d.z * 0.145f));
            s.Paint(new Color(0.3f, 0.28f, 0.25f), Grit.Plain).At(0, -0.462f, 0.052f).Box(Vector3.zero, new Vector3(0.1f, 0.03f, 0.28f), 0.012f).Home();
        }
        else
        {
            s.Paint(Make.Shade(skin, 0.8f), Grit.Flesh);
            s.Blob(12, 8, d => new Vector3(d.x * 0.05f * k * (1f + 0.25f * d.z), -0.44f + d.y * (d.y > 0 ? 0.045f * k * (1f - 0.55f * Mathf.Max(0f, d.z)) : 0.034f), 0.045f + d.z * 0.135f * k));
            for (int i = -2; i <= 2; i++) s.Ball(new Vector3(i * 0.021f * k, -0.455f, (0.175f - Mathf.Abs(i - 0.6f) * 0.012f) * (k > 1f ? 1.35f : 1f)), Vector3.one * 0.016f * k, 6, 4);
        }
        s.Rough(0.008f, 9f);
        s.Recolour((p, c) => Make.Shade(c, Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(-0.48f, -0.05f, p.y)))); // muddy to the knee
    }

    static readonly Quaternion Forward = Quaternion.Euler(90f, 0f, 0f); // stands a Tube's +Y along +Z

    static void Arm(ModelBuilder s, int kind, Color skin, int outfit)
    {
        float k = kind == Brute ? 1.75f : kind == Runner ? 0.8f : 1f;
        s.At(Vector3.zero, Forward);
        s.Paint(skin, Grit.Flesh);
        s.Tube(8, new[] { new Ring(0, -0.05f, 0, 0.04f * k, 0.045f * k), new Ring(0, 0f, 0, 0.058f * k, 0.062f * k), new Ring(0, 0.12f, 0, 0.05f * k, 0.053f * k), new Ring(0, 0.24f, 0, 0.041f * k, 0.043f * k), new Ring(0, 0.32f, 0, 0.041f * k, 0.042f * k) });
        if (kind != Brute && outfit != Bare)
        {
            bool full = outfit == Suit || outfit == Hoodie || kind == Runner;
            s.Paint(kind == Runner ? new Color(0.5f, 0.12f, 0.1f) : outfit == Suit || outfit != Worker ? Color.white : new Color(0.3f, 0.32f, 0.36f), Grit.Cloth, 0f, kind == Runner || outfit == Worker ? 0f : 1f);
            float end = full ? 0.34f : 0.17f, loose = full ? 0.056f : 0.068f;
            s.Tube(9, new[] { new Ring(0, -0.075f, 0, 0.03f * k, 0.04f * k), new Ring(0, -0.045f, 0, 0.066f * k, 0.07f * k), new Ring(0, 0.03f, 0, 0.074f * k, 0.077f * k), new Ring(0, end, 0, loose * k, (loose + 0.004f) * k) }, 0f, false, 0f, 358f);
        }
        else if (kind == Brute)
        {
            s.Paint(new Color(0.32f, 0.31f, 0.3f), Grit.Metal); // shackle
            s.Tube(10, new[] { new Ring(0, 0.2f, 0, 0.085f, 0.09f), new Ring(0, 0.25f, 0, 0.087f, 0.092f) });
        }
        s.Home().Rough(0.012f, 9f);
        s.Recolour((p, c) => Make.Shade(c, 0.88f + 0.12f * ModelBuilder.Wobble(p * 9f, 5f)));
    }

    static void Hand(ModelBuilder s, int kind, Color skin, int outfit)
    {
        float k = kind == Brute ? 1.7f : kind == Runner ? 0.82f : 1f, claw = kind == Runner ? 1.5f : kind == Brute ? 1.1f : 1f;
        s.At(Vector3.zero, Forward);
        s.Paint(skin, Grit.Flesh);
        s.Tube(8, new[] { new Ring(0, -0.025f, 0, 0.038f * k, 0.04f * k), new Ring(0, 0.06f, 0, 0.044f * k, 0.044f * k), new Ring(0, 0.2f, 0, 0.029f * k, 0.027f * k), new Ring(0, 0.265f, 0, 0.028f * k, 0.024f * k) });
        if (kind == Walker && outfit % 2 == 0)
        {
            s.Paint(Meat, Grit.Gore).Ball(new Vector3(0.01f, 0.12f, -0.016f), new Vector3(0.036f, 0.07f, 0.034f), 8, 6); // chewed
            s.Paint(Bone, Grit.Plain).Rod(new Vector3(0.008f, 0.06f, -0.036f), new Vector3(0.004f, 0.185f, -0.028f), 0.01f, 0.01f, 5);
        }
        if (kind != Brute && (outfit == Suit || outfit == Hoodie || kind == Runner))
        {
            s.Paint(kind == Runner ? new Color(0.5f, 0.12f, 0.1f) : Color.white, Grit.Cloth, 0f, kind == Runner ? 0f : 1f);
            s.Tube(9, new[] { new Ring(0, -0.03f, 0, 0.052f * k, 0.055f * k), new Ring(0, 0.05f, 0, 0.056f * k, 0.057f * k), new Ring(0, 0.15f, 0, 0.05f * k, 0.05f * k) }, 0f, false, 0f, 358f);
        }
        // Palm and grasping fingers, bent down at the knuckles.
        float length = kind == Brute ? 0.31f : 0.3f;
        s.Home().Paint(Make.Shade(skin, 0.85f), Grit.Flesh);
        s.Blob(10, 7, d => new Vector3(d.x * 0.045f * k, d.y * 0.02f * k, length + d.z * 0.052f * k));
        for (int i = 0; i < 5; i++)
        {
            bool thumb = i == 4;
            float x = thumb ? -0.045f * k : (i - 1.5f) * 0.0235f * k, splay = thumb ? -48f : (i - 1.5f) * 8f, curl = s.Range(12f, 40f), size = (thumb ? 0.8f : 1f - Mathf.Abs(i - 1.4f) * 0.1f) * k * claw;
            var root = new Vector3(x, 0f, length + (thumb ? -0.01f : 0.04f) * k);
            var first = Quaternion.Euler(-12f, splay, 0) * Vector3.forward * 0.048f * size;
            var second = Quaternion.Euler(curl, splay * 0.8f, 0) * Vector3.forward * 0.036f * size;
            var third = Quaternion.Euler(curl * 1.7f, splay * 0.7f, 0) * Vector3.forward * 0.03f * size;
            s.Paint(Make.Shade(skin, 0.8f), Grit.Flesh);
            s.Rod(root, root + first, 0.0105f * k, 0.0098f * k, 5).Rod(root + first, root + first + second, 0.0102f * k, 0.008f * k, 5);
            s.Paint(new Color(0.2f, 0.17f, 0.12f), Grit.Plain).Rod(root + first + second, root + first + second + third, 0.0078f * k, 0.0015f, 5); // nail
        }
        s.Rough(0.006f, 12f);
        s.Recolour((p, c) => Color.Lerp(c, Make.Shade(Blood, 0.9f), 0.75f * Mathf.InverseLerp(0.24f, 0.4f, p.z) * Mathf.Clamp01(0.6f + ModelBuilder.Wobble(p * 14f, 7f)))); // bloody to the wrist
    }
}
