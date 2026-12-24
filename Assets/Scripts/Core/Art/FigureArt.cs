using System;
using System.Collections.Generic;
using UnityEngine;
using static Sculptor;

/// <summary>
/// The people of the two duels, part by part (see Figure): snipers, archers, office robots and squires.
/// Limbs start at their upper joint and hang down -Y; everyone faces +Z. Limbs are sculpted as the right one
/// and mirrored for the left. This file has what they share: bodies, faces, hands and boots.
/// </summary>
public static partial class FigureArt
{
    static readonly Color SkinTone = new Color(0.84f, 0.61f, 0.48f), Black = new Color(0.1f, 0.1f, 0.115f), Charcoal = new Color(0.2f, 0.215f, 0.24f);
    static readonly Color Leather = new Color(0.36f, 0.23f, 0.14f), DarkLeather = new Color(0.23f, 0.15f, 0.1f), Steel = new Color(0.72f, 0.74f, 0.78f), Gold = new Color(0.9f, 0.68f, 0.28f);
    static readonly Color Shell = new Color(0.86f, 0.87f, 0.88f), Mail = new Color(0.46f, 0.48f, 0.52f), Linen = new Color(0.88f, 0.84f, 0.74f);

    public static void Sculpt(int which, Sculptor s)
    {
        var costume = (Figure.Costume)(which >> 4 & 15);
        var part = (Figure.Part)(which >> 1 & 7);
        var c = Make.PlayerColors[which & 1];
        bool left = (which >> 8 & 1) != 0;
        if (left) s.Push(Vector3.zero, Quaternion.identity, new Vector3(-1f, 1f, 1f));
        switch (costume)
        {
            case Figure.Costume.Sniper: Sniper(part, left, c, s); break;
            case Figure.Costume.Archer: Archer(part, left, c, s); break;
            case Figure.Costume.Robot: Robot(part, c, s); break;
            default: Squire(part, c, s); break;
        }
        if (left) s.Pop();
    }

    static Color Dark(Color c, float k) => Make.Shade(c, k);

    // ---------------------------------------------------------------- curves

    /// <summary>1 at `at`, falling off to nothing over about twice `wide`.</summary>
    static float Hill(float x, float at, float wide) { x = (x - at) / wide; return Mathf.Exp(-x * x); }

    static float Step(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

    /// <summary>Wrinkles across a sleeve or a trouser leg, gathered round one height.</summary>
    static float Creases(float turn, float y, float at, float spread, float depth, float seed = 0f)
    {
        float a = turn * Mathf.Deg2Rad;
        return depth * Hill(y, at, spread) * Mathf.Sin((y - at) * 175f + 1.6f * Mathf.Sin(a + seed) + 0.8f * Mathf.Sin(a * 2f + seed * 3f)) * (0.65f + 0.35f * Mathf.Sin(a * 1f + seed * 5f));
    }

    /// <summary>Loose cloth: long shallow folds that wander.</summary>
    static float Folds(float turn, float y, float depth, float seed = 0f)
    {
        float a = turn * Mathf.Deg2Rad;
        return depth * (Mathf.Sin(a * 3f + y * 21f + seed) * 0.6f + Mathf.Sin(a * 2f - y * 33f + seed * 2.3f + 1f) * 0.4f) * (0.6f + 0.4f * Mathf.Sin(y * 13f + seed));
    }

    static Vector3 Along(Vector3[] p, float t)
    {
        float x = Mathf.Clamp01(t) * (p.Length - 1);
        int i = Mathf.Min((int)x, p.Length - 2);
        float f = x - i;
        Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
        return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
    }

    /// <summary>A soft cord through a few points, thinning from r0 to r1, with a rounded end.</summary>
    static void Cord(Sculptor s, int sides, float r0, float r1, params Vector3[] way)
    {
        int n = (way.Length - 1) * 4;
        var rings = new Ring[n + 3];
        for (int i = 0; i <= n; i++) rings[i] = new Ring(Along(way, i / (float)n), Mathf.Lerp(r0, r1, i / (float)n));
        var end = (Along(way, 1f) - Along(way, 0.97f)).normalized;
        rings[n + 1] = new Ring(way[way.Length - 1] + end * r1 * 0.6f, r1 * 0.78f);
        rings[n + 2] = new Ring(way[way.Length - 1] + end * r1 * 0.95f, r1 * 0.3f);
        s.Loft(sides, rings);
    }

    // ---------------------------------------------------------------- bodies

    /// <summary>Hips to neck, dressed. Origin between the hip joints; the shoulders are 0.505 up, the neck 0.56.</summary>
    static Form Trunk(float wide = 1f, float deep = 1f, Func<float, float, float> bumps = null) => new Form(bumps,
        new Ring(0, -0.14f, 0, 0.05f * wide, 0.045f * deep), new Ring(0, -0.105f, 0, 0.115f * wide, 0.084f * deep), new Ring(0, -0.035f, -0.002f, 0.168f * wide, 0.119f * deep, 0.12f),
        new Ring(0, 0.04f, 0f, 0.166f * wide, 0.118f * deep, 0.15f), new Ring(0, 0.12f, 0.004f, 0.152f * wide, 0.108f * deep, 0.12f), new Ring(0, 0.2f, 0.006f, 0.156f * wide, 0.112f * deep, 0.12f),
        new Ring(0, 0.29f, 0.008f, 0.173f * wide, 0.124f * deep, 0.12f), new Ring(0, 0.38f, 0.007f, 0.188f * wide, 0.13f * deep, 0.12f), new Ring(0, 0.45f, 0.002f, 0.196f * wide, 0.122f * deep, 0.1f),
        new Ring(0, 0.5f, -0.005f, 0.196f * wide, 0.108f * deep, 0.05f), new Ring(0, 0.535f, -0.011f, 0.187f * wide, 0.093f * deep), new Ring(0, 0.56f, -0.016f, 0.158f * wide, 0.08f * deep),
        new Ring(0, 0.587f, -0.017f, 0.113f, 0.071f), new Ring(0, 0.618f, -0.014f, 0.076f, 0.066f), new Ring(0, 0.66f, -0.01f, 0.064f, 0.064f));

    static Form ThighForm(float k = 1f, Func<float, float, float> bumps = null) => new Form((a, y) => 0.013f * Hill(Mathf.Abs(a), 180f, 55f) * Hill(y, -0.035f, 0.055f) + (bumps != null ? bumps(a, y) : 0f),
        new Ring(0, -0.505f, 0.004f, 0.002f, 0.002f), new Ring(0, -0.496f, 0.004f, 0.034f * k, 0.036f * k), new Ring(0, -0.47f, 0.003f, 0.052f * k, 0.055f * k), new Ring(0, -0.43f, 0.003f, 0.059f * k, 0.062f * k),
        new Ring(0, -0.34f, 0.004f, 0.065f * k, 0.071f * k), new Ring(0, -0.21f, 0.004f, 0.077f * k, 0.087f * k), new Ring(0, -0.09f, 0f, 0.085f * k, 0.099f * k), new Ring(0, -0.01f, -0.002f, 0.083f * k, 0.1f * k),
        new Ring(0, 0.05f, 0, 0.066f * k, 0.083f * k), new Ring(0, 0.085f, 0, 0.03f * k, 0.04f * k), new Ring(0, 0.095f, 0, 0.002f, 0.002f));

    static Form ShinForm(float k = 1f, Func<float, float, float> bumps = null) => new Form(bumps,
        new Ring(0, -0.45f, 0, 0.037f * k, 0.043f * k), new Ring(0, -0.4f, 0, 0.037f * k, 0.043f * k), new Ring(0, -0.33f, -0.003f, 0.041f * k, 0.047f * k), new Ring(0, -0.23f, -0.01f, 0.05f * k, 0.058f * k),
        new Ring(0, -0.13f, -0.013f, 0.057f * k, 0.066f * k), new Ring(0, -0.05f, -0.004f, 0.055f * k, 0.061f * k), new Ring(0, 0f, 0.002f, 0.056f * k, 0.061f * k), new Ring(0, 0.035f, 0.002f, 0.046f * k, 0.05f * k),
        new Ring(0, 0.055f, 0.002f, 0.024f * k, 0.026f * k), new Ring(0, 0.062f, 0.002f, 0.002f, 0.002f));

    static Form UpperArmForm(float k = 1f, Func<float, float, float> bumps = null) => new Form(bumps,
        new Ring(0, -0.35f, 0, 0.002f, 0.002f), new Ring(0, -0.343f, 0, 0.024f * k, 0.026f * k), new Ring(0, -0.32f, 0, 0.041f * k, 0.044f * k), new Ring(0, -0.28f, 0, 0.0455f * k, 0.049f * k),
        new Ring(0, -0.2f, 0.002f, 0.049f * k, 0.055f * k), new Ring(0, -0.12f, 0.003f, 0.054f * k, 0.062f * k), new Ring(0, -0.05f, 0, 0.06f * k, 0.067f * k), new Ring(0, 0f, 0, 0.062f * k, 0.067f * k),
        new Ring(0, 0.03f, 0, 0.052f * k, 0.056f * k), new Ring(0, 0.047f, 0, 0.032f * k, 0.035f * k), new Ring(0, 0.054f, 0, 0.002f, 0.002f));

    /// <summary>Elbow to wrist, which is 0.27 down.</summary>
    static Form ForearmForm(float k = 1f, Func<float, float, float> bumps = null) => new Form(bumps,
        new Ring(0, -0.285f, 0, 0.0255f * k, 0.031f * k), new Ring(0, -0.23f, 0, 0.0275f * k, 0.034f * k), new Ring(0, -0.15f, 0, 0.0365f * k, 0.042f * k), new Ring(0, -0.08f, 0, 0.0445f * k, 0.048f * k),
        new Ring(0, -0.02f, 0, 0.046f * k, 0.049f * k), new Ring(0, 0.02f, 0, 0.041f * k, 0.044f * k), new Ring(0, 0.043f, 0, 0.024f * k, 0.026f * k), new Ring(0, 0.051f, 0, 0.002f, 0.002f));

    // ---------------------------------------------------------------- heads

    /// <summary>From below the collar to the crown, without features. The eyes are 0.221 up.</summary>
    static Form Skull(Func<float, float, float> bumps = null) => new Form(bumps,
        new Ring(0, -0.07f, -0.02f, 0.061f, 0.062f), new Ring(0, 0f, -0.014f, 0.056f, 0.058f), new Ring(0, 0.05f, -0.008f, 0.0545f, 0.058f), new Ring(0, 0.08f, 0.002f, 0.055f, 0.066f),
        new Ring(0, 0.1f, 0.012f, 0.054f, 0.079f), new Ring(0, 0.12f, 0.01f, 0.06f, 0.087f), new Ring(0, 0.15f, 0.005f, 0.0665f, 0.092f), new Ring(0, 0.18f, 0.001f, 0.071f, 0.095f), new Ring(0, 0.22f, -0.003f, 0.0745f, 0.098f),
        new Ring(0, 0.26f, -0.006f, 0.0765f, 0.1f), new Ring(0, 0.295f, -0.009f, 0.073f, 0.096f), new Ring(0, 0.325f, -0.011f, 0.061f, 0.082f), new Ring(0, 0.348f, -0.013f, 0.038f, 0.053f), new Ring(0, 0.358f, -0.013f, 0.002f, 0.002f));

    static float Features(float turn, float y)
    {
        float a = Mathf.Abs(turn), h = 0f;
        h += 0.02f * Hill(a, 0f, 8f) * Hill(y, 0.186f, 0.013f) + 0.012f * Hill(a, 0f, 6.5f) * Hill(y, 0.21f, 0.02f) + 0.0065f * Hill(a, 10f, 5f) * Hill(y, 0.181f, 0.008f); // nose
        h -= 0.0115f * Hill(a, 25f, 11f) * Hill(y, 0.221f, 0.012f); // eye sockets
        h += 0.0055f * Hill(a, 22f, 17f) * Hill(y, 0.244f, 0.009f); // brow
        h += 0.0055f * Hill(a, 46f, 16f) * Hill(y, 0.197f, 0.015f) - 0.004f * Hill(a, 48f, 16f) * Hill(y, 0.157f, 0.016f); // cheeks
        h += 0.0052f * Hill(a, 0f, 13f) * Hill(y, 0.1605f, 0.0048f) + 0.0058f * Hill(a, 0f, 11f) * Hill(y, 0.1485f, 0.005f); // lips
        h -= 0.0035f * Hill(a, 0f, 16f) * Hill(y, 0.137f, 0.005f);
        h += 0.0075f * Hill(a, 0f, 17f) * Hill(y, 0.119f, 0.011f) + 0.005f * Hill(a, 78f, 20f) * Hill(y, 0.13f, 0.018f); // chin and jaw
        h -= 0.004f * Hill(a, 66f, 18f) * Hill(y, 0.25f, 0.02f);
        return h;
    }

    /// <summary>A face with eyes that look ahead. shadow: how much of a beard has grown since the morning.</summary>
    static Form Face(Sculptor s, Color skin, Color hair, float shadow)
    {
        var head = Skull(Features);
        s.Use(Skin.Plain, skin, 0.4f);
        head.Skin(s, 56, 58, keen: 0.6f, color: (turn, y) =>
        {
            float a = Mathf.Abs(turn);
            var c = Color.Lerp(skin, new Color(0.8f, 0.42f, 0.34f), 0.3f * Hill(a, 40f, 18f) * Hill(y, 0.187f, 0.018f) + 0.25f * Hill(a, 0f, 10f) * Hill(y, 0.186f, 0.01f));
            c = Color.Lerp(c, new Color(0.66f, 0.34f, 0.29f), 0.75f * Hill(a, 0f, 17f) * Hill(y, 0.154f, 0.0085f));
            c = Color.Lerp(c, Dark(skin, 0.62f), 0.45f * Hill(a, 25f, 13f) * Hill(y, 0.222f, 0.013f) + 0.6f * Hill(a, 0f, 15f) * Hill(y, 0.1545f, 0.0022f));
            float grown = (1f - Step(0.16f, 0.2f, y)) * Step(0.05f, 0.1f, y) + Hill(a, 0f, 18f) * Hill(y, 0.17f, 0.006f);
            return Color.Lerp(c, Color.Lerp(skin, hair, 0.75f), shadow * Mathf.Clamp01(grown) * (1f - 0.8f * Hill(a, 0f, 16f) * Hill(y, 0.154f, 0.011f)));
        });
        // Lips: the upper one dips in the middle, the lower one is fuller, and a dark line parts them.
        for (int k = 0; k < 3; k++)
        {
            var lip = new Ring[9];
            for (int i = 0; i < 9; i++)
            {
                float t = i / 4f - 1f, full = 1f - t * t;
                float y = 0.1548f - 0.0012f * t * t + (k == 0 ? 0.0036f * full - 0.0012f * Hill(t, 0f, 0.2f) : k == 1 ? -0.0042f * full : 0f);
                lip[i] = new Ring(head.At(t * 17f, y, k == 2 ? 0.0021f * full : 0f), k == 2 ? 0.0009f : Mathf.Lerp(0.0007f, k == 0 ? 0.0033f : 0.0041f, full));
            }
            s.Use(Skin.Plain, k == 2 ? Dark(skin, 0.35f) : Color.Lerp(skin, new Color(0.66f, 0.33f, 0.29f), k == 0 ? 0.75f : 0.6f), k == 2 ? 0.2f : 0.5f).Loft(7, Vector3.up, lip);
        }
        for (int k = -1; k <= 1; k += 2)
        {
            float side = k;
            s.Push(new Vector3(k * 0.0325f, 0.2205f, 0.0755f), new Vector3(0, k * 5f, 0));
            s.Use(Skin.Plain, new Color(0.9f, 0.88f, 0.85f), 0.85f).Ball(Vector3.zero, 0.0125f, 14);
            s.Use(Skin.Plain, new Color(0.2f, 0.33f, 0.36f), 0.95f).Ball(new Vector3(-k * 0.0006f, 0, 0.0092f), new Vector3(0.0058f, 0.0058f, 0.0042f), 12);
            s.Use(Skin.Plain, new Color(0.02f, 0.02f, 0.02f), 1f).Ball(new Vector3(-k * 0.0006f, 0, 0.0117f), new Vector3(0.0028f, 0.0028f, 0.0021f), 10);
            // Lids: two shells round the eye, leaving an almond between them.
            float Edge(float az, bool upper) => (upper ? 15f : -21f) * Mathf.Cos(az * 1.05f * Mathf.Deg2Rad) + 3f * Mathf.Sin(az * side * Mathf.Deg2Rad);
            Vector3 Lid(float az, float el, float r) { az *= Mathf.Deg2Rad; el *= Mathf.Deg2Rad; return new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el)) * r; }
            s.Use(Skin.Plain, Dark(skin, 0.88f), 0.4f);
            s.Sheet(12, 5, (u, v) => { float az = Mathf.Lerp(-84f, 84f, u); return Lid(az, Mathf.Lerp(Edge(az, true), 95f, v), 0.0139f); }, new Vector3(0, 0.7f, 1f));
            s.Sheet(12, 5, (u, v) => { float az = Mathf.Lerp(-84f, 84f, u); return Lid(az, Mathf.Lerp(Edge(az, false), -95f, v), 0.0136f); }, new Vector3(0, -0.7f, 1f));
            var lash = new Vector3[9];
            for (int i = 0; i < 9; i++) { float az = Mathf.Lerp(-78f, 78f, i / 8f); lash[i] = Lid(az, Edge(az, true), 0.014f); }
            s.Use(Skin.Plain, Dark(hair, 0.5f), 0.3f).Tube(0.0011f, 5, lash);
            s.Pop();
            s.Use(Skin.Plain, hair, 0.3f);
            var brow = new Ring[8];
            for (int i = 0; i < 8; i++) { float t = i / 7f; brow[i] = new Ring(head.At(k * Mathf.Lerp(8f, 45f, t), 0.2385f + 0.0085f * Mathf.Sin(t * 2.3f), 0.0008f), Mathf.Lerp(0.0042f, 0.0018f, t * t)); }
            s.Loft(6, Vector3.up, brow);
            // Ears.
            s.Use(Skin.Plain, Color.Lerp(skin, new Color(0.8f, 0.42f, 0.34f), 0.2f), 0.4f);
            s.Push(new Vector3(k * 0.0745f, 0.205f, -0.008f), new Vector3(8f, k * 24f, 0));
            s.Loft(8, Vector3.forward, new[] { new Ring(0, -0.03f, 0.004f, 0.006f, 0.005f), new Ring(k * 0.004f, -0.02f, 0.002f, 0.01f, 0.006f), new Ring(k * 0.006f, 0f, -0.003f, 0.013f, 0.006f), new Ring(k * 0.007f, 0.018f, -0.006f, 0.015f, 0.006f), new Ring(k * 0.004f, 0.031f, -0.005f, 0.008f, 0.004f) });
            s.Pop();
        }
        return head;
    }

    // ---------------------------------------------------------------- hands

    /// <summary>Middle of whatever the right hand is closed round, seen from its wrist. See Figure.Grips.</summary>
    public static readonly Vector3 Palm = new Vector3(-0.03f, -0.078f, 0f);

    static readonly float[] Bones = { 0.04f, 0.025f, 0.02f, 0.045f, 0.028f, 0.021f, 0.041f, 0.026f, 0.02f, 0.033f, 0.02f, 0.018f };

    /// <summary>One finger of the right hand, 0 = index, each joint bent by so many degrees towards the palm.</summary>
    static void Finger(Sculptor s, int i, float r, float a, float b, float c, float spread = 0f)
    {
        var p = new Vector3[5];
        p[1] = new Vector3(0.001f, -0.08f - (i == 1 ? 0.004f : i == 3 ? -0.006f : 0f), 0.0315f - i * 0.0212f);
        p[0] = p[1] + new Vector3(0, 0.02f, 0);
        float at = 0f;
        for (int k = 0; k < 3; k++)
        {
            at += k == 0 ? a : k == 1 ? b : c;
            float t = at * Mathf.Deg2Rad;
            p[k + 2] = p[k + 1] + new Vector3(-Mathf.Sin(t), -Mathf.Cos(t), k == 0 ? spread : 0f) * Bones[i * 3 + k];
        }
        if (i == 3) r *= 0.87f;
        Cord(s, 10, r * 1.06f, r * 0.84f, p);
    }

    /// <summary>
    /// A right hand from the wrist: fingers down -Y, palm towards -X, thumb to the front. Closed, it holds a bar
    /// that runs along Z through Palm.
    /// </summary>
    static void Hand(Sculptor s, bool closed, float thick = 1f, Action between = null)
    {
        var palm = new Form((turn, y) => 0.009f * Hill(turn, -52f, 34f) * Hill(y, -0.032f, 0.024f) + 0.003f * Hill(turn, -140f, 40f) * Hill(y, -0.03f, 0.03f),
            new Ring(0, -0.099f, 0, 0.002f, 0.002f), new Ring(0, -0.095f, 0, 0.0085f * thick, 0.03f, 0.2f), new Ring(0, -0.082f, 0, 0.0125f * thick, 0.0395f, 0.3f), new Ring(0, -0.055f, 0, 0.0145f * thick, 0.041f, 0.3f),
            new Ring(0, -0.025f, 0, 0.017f * thick, 0.036f, 0.2f), new Ring(0, 0f, 0, 0.021f * thick, 0.0305f * thick, 0.1f), new Ring(0, 0.025f, 0, 0.022f * thick, 0.0295f * thick));
        palm.Skin(s, 20, 14);
        float r = 0.0101f * thick;
        for (int i = 0; i < 4; i++)
        {
            if (closed) Finger(s, i, r, 58f + i * 4f, 84f, 42f);
            else Finger(s, i, r, 14f + i * 5f, 22f + i * 4f, 16f, 0.12f - i * 0.08f);
        }
        if (closed) Cord(s, 10, r * 1.3f, r * 0.95f, new Vector3(-0.002f, -0.02f, 0.024f), new Vector3(-0.016f, -0.042f, 0.041f), new Vector3(-0.044f, -0.062f, 0.045f), new Vector3(-0.063f, -0.086f, 0.036f));
        else Cord(s, 10, r * 1.3f, r * 0.9f, new Vector3(-0.002f, -0.016f, 0.024f), new Vector3(-0.012f, -0.046f, 0.045f), new Vector3(-0.018f, -0.078f, 0.05f), new Vector3(-0.023f, -0.104f, 0.047f));
        between?.Invoke();
    }

    // ---------------------------------------------------------------- feet

    /// <summary>A right boot from the ankle, 0.08 above the ground, forwards to the toes.</summary>
    static Form Boot(Sculptor s, Skin skin, Color c, Color sole, float shine = 0.55f)
    {
        // Up and down the foot: sections stand across it, so +Y is towards the toes and the sole is at turn 0.
        s.Push(Vector3.zero, new Vector3(90f, 0, 0));
        var shoe = new Form((turn, y) => 0.0035f * Hill(y, 0.052f, 0.012f) * Mathf.Sin(y * 420f) * Hill(Mathf.Abs(turn), 180f, 60f),
            new Ring(0, -0.084f, 0.042f, 0.002f, 0.002f), new Ring(0, -0.079f, 0.042f, 0.024f, 0.026f), new Ring(0, -0.058f, 0.034f, 0.037f, 0.042f, 0.1f), new Ring(0, -0.02f, 0.022f, 0.0425f, 0.052f, 0.15f),
            new Ring(0, 0.025f, 0.026f, 0.043f, 0.05f, 0.15f), new Ring(0, 0.07f, 0.039f, 0.0455f, 0.038f, 0.15f), new Ring(0, 0.115f, 0.048f, 0.049f, 0.0305f, 0.2f), new Ring(0, 0.155f, 0.051f, 0.0465f, 0.0275f, 0.2f),
            new Ring(0, 0.185f, 0.053f, 0.0375f, 0.0235f, 0.15f), new Ring(0, 0.203f, 0.057f, 0.02f, 0.015f), new Ring(0, 0.209f, 0.059f, 0.002f, 0.002f));
        s.Use(skin, c, shine);
        shoe.Skin(s, 24, 30);
        s.Pop();
        s.Ball(new Vector3(0, 0.004f, -0.002f), new Vector3(0.044f, 0.045f, 0.05f), 18);
        s.Use(Skin.Plain, sole, 0.3f);
        new Form((turn, y) => -0.0075f * Hill(Mathf.Abs(turn), 112f, 20f) + 0.003f * Hill(Mathf.Abs(turn), 58f, 22f),
            new Ring(0, -0.0805f, 0.061f, 0.002f, 0.002f), new Ring(0, -0.08f, 0.061f, 0.046f, 0.14f, 0.3f), new Ring(0, -0.076f, 0.061f, 0.0495f, 0.1455f, 0.3f), new Ring(0, -0.062f, 0.061f, 0.0495f, 0.1455f, 0.3f), new Ring(0, -0.056f, 0.061f, 0.046f, 0.14f, 0.3f)).Skin(s, 32, 8);
        return shoe;
    }

    /// <summary>Laces up the front of a boot, from the toes to the ankle.</summary>
    static void Laces(Sculptor s, Form shoe, Color c)
    {
        s.Use(Skin.Plain, c, 0.3f).Push(Vector3.zero, new Vector3(90f, 0, 0));
        for (int i = 0; i < 4; i++)
        {
            float y = 0.092f - i * 0.018f;
            Vector3 P(float turn, float up) => shoe.At(180f + turn, y - up, 0.0025f);
            Cord(s, 6, 0.0022f, 0.0022f, P(-24f, 0f), P(-10f, 0.004f), P(8f, 0.01f), P(24f, 0.013f));
            Cord(s, 6, 0.0022f, 0.0022f, P(24f, 0f), P(10f, 0.004f), P(-8f, 0.01f), P(-24f, 0.013f));
        }
        s.Pop();
    }

    // ---------------------------------------------------------------- shop-window dummies

    /// <summary>A shop-window dummy in a player's clothes, standing still.</summary>
    public static void Statue(Sculptor s, Color c)
    {
        var pale = new Color(0.9f, 0.86f, 0.81f);
        void At(Vector3 joint, Vector3 euler, Action build) { s.Push(joint, euler); build(); s.Pop(); }
        At(new Vector3(0, Figure.HipHeight, 0), default, () =>
        {
            var body = Trunk(1.04f, 1.04f, (a, y) => Folds(a, y, 0.0022f) + Creases(a, y, 0.1f, 0.05f, 0.003f));
            s.Use(Skin.Cloth, c, 0.5f);
            body.Skin(s, 30, 30, 0.03f);
            s.Use(Skin.Cloth, Charcoal, 0.45f);
            body.Skin(s, 30, 8, -99f, 0.05f, 0.006f);
            s.Use(Skin.Leather, Black, 0.6f);
            body.Band(s, 0.035f, 0.075f, 0.012f);
            s.Use(Skin.Cloth, Dark(c, 0.8f), 0.45f);
            Collar(s, 0.012f);
        });
        At(new Vector3(0, Figure.NeckHeight, 0), new Vector3(0, 12f, 0), () => { s.Use(Skin.Plain, pale, 0.85f); Skull((a, y) => 0.012f * Hill(a, 0f, 10f) * Hill(y, 0.19f, 0.02f) - 0.005f * Hill(Mathf.Abs(a), 25f, 14f) * Hill(y, 0.222f, 0.014f)).Skin(s, 28, 24, keen: 0.4f); });
        for (int k = -1; k <= 1; k += 2)
        {
            bool right = k > 0;
            s.Push(Vector3.zero, Quaternion.identity, new Vector3(k, 1f, 1f));
            At(new Vector3(Figure.HipHalf, Figure.HipHeight, 0), new Vector3(right ? -7f : 2f, 0, 3f), () =>
            {
                s.Use(Skin.Cloth, Charcoal, 0.45f);
                ThighForm(1.02f, (a, y) => Creases(a, y, -0.42f, 0.06f, 0.0025f)).Skin(s, 20, 26);
                At(new Vector3(0, -Figure.ThighLength, 0), new Vector3(right ? 10f : 1f, 0, 0), () =>
                {
                    s.Use(Skin.Cloth, Charcoal, 0.45f);
                    ShinForm(1.1f, (a, y) => Creases(a, y, -0.4f, 0.07f, 0.003f) + Creases(a, y, -0.02f, 0.05f, 0.002f)).Skin(s, 20, 26);
                    At(new Vector3(0, -Figure.ShinLength, 0), new Vector3(right ? -3f : -3f, 0, 0), () => Boot(s, Skin.Leather, Black, new Color(0.07f, 0.07f, 0.07f)));
                });
            });
            At(new Vector3(Figure.ShoulderHalf, Figure.ShoulderHeight, 0), right ? new Vector3(25f, 0, 34f) : new Vector3(-6f, 0, 9f), () =>
            {
                s.Use(Skin.Cloth, c, 0.5f);
                UpperArmForm(1.06f, (a, y) => Creases(a, y, -0.28f, 0.05f, 0.0022f)).Skin(s, 20, 22);
                At(new Vector3(0, -Figure.UpperArmLength, 0), right ? new Vector3(-20f, 0, -95f) : new Vector3(-16f, 0, -4f), () =>
                {
                    s.Use(Skin.Cloth, c, 0.5f);
                    ForearmForm(1.1f, (a, y) => Creases(a, y, -0.02f, 0.05f, 0.0022f)).Skin(s, 20, 20);
                    At(new Vector3(0, -Figure.ForearmLength, 0), default, () => { s.Use(Skin.Plain, pale, 0.85f); Hand(s, false); });
                });
            });
            s.Pop();
        }
    }

    /// <summary>A stand-up collar round the neck.</summary>
    static void Collar(Sculptor s, float thick) => new Form(null,
        new Ring(0, 0.57f, -0.016f, 0.1f, 0.079f), new Ring(0, 0.6f, -0.012f, 0.084f, 0.077f), new Ring(0, 0.635f, -0.012f, 0.077f, 0.076f)).Drape(s, 26, 4, thick, (u, v) => new Vector2(u * 360f - 180f, Mathf.Lerp(0.572f, 0.632f - 0.012f * Hill(Mathf.Abs(u - 0.5f), 0f, 0.06f), v)), round: true);
}
