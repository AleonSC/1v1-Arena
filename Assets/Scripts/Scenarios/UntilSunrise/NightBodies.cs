using UnityEngine;

/// <summary>Until Sunrise's models of whatever is alive: the monster, the survivor, and their hands. See NightFlesh for how they get their skin.</summary>
public static partial class NightModels
{
    static readonly Color Hide = new Color(0.17f, 0.17f, 0.17f), Sinew = new Color(0.25f, 0.25f, 0.245f), Mane = new Color(0.05f, 0.05f, 0.05f), Bone = new Color(0.76f, 0.76f, 0.73f), OldBone = new Color(0.58f, 0.58f, 0.55f);
    static readonly Color Horn = new Color(0.5f, 0.5f, 0.47f), Gore = new Color(0.03f, 0.028f, 0.028f), Linen = new Color(0.36f, 0.36f, 0.34f);
    static readonly Color Skin = new Color(0.8f, 0.64f, 0.54f), Cloth = new Color(0.3f, 0.3f, 0.31f), Leather = new Color(0.12f, 0.12f, 0.12f), Canvas = new Color(0.56f, 0.56f, 0.52f), Hair = new Color(0.07f, 0.06f, 0.055f), Wool = new Color(0.4f, 0.4f, 0.4f), Glove = new Color(0.2f, 0.2f, 0.2f);

    /// <summary>A pattern that never quite repeats, from -1 to 1.</summary>
    static float Wave(float x, float y, float z) => (Mathf.Sin(x + 1.7f * Mathf.Sin(y * 0.6f + z * 0.4f)) + Mathf.Sin(y * 1.3f + 1.9f * Mathf.Sin(z * 0.7f - x * 0.5f)) + Mathf.Sin(z * 1.1f + 1.5f * Mathf.Sin(x * 0.8f + y * 0.3f))) / 3f;

    // Hide drawn tight over sinew that runs down the limb, and cloth that hangs in folds.
    static float Sinews(Vector3 p) => 0.0028f * Wave(p.x * 95f, p.y * 16f, p.z * 95f) + 0.0012f * Wave(p.x * 210f, p.y * 60f, p.z * 210f);
    static float Weathered(Vector3 p) => 0.0016f * Wave(p.x * 70f, p.y * 70f, p.z * 45f) + 0.0008f * Wave(p.x * 190f, p.y * 190f, p.z * 150f);
    static float Knit(Vector3 p) => 0.0022f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 44f);

    /// <summary>A curved claw, fang or thorn: thick at its root, ending in a point.</summary>
    static void Hook(Sculpt s, Vector3 root, Vector3 bend, Vector3 tip, float thick, Color c, Color end, int sides = 7)
    {
        const int n = 5;
        var path = new Vector3[n + 1];
        var radii = new float[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            path[i] = Vector3.Lerp(Vector3.Lerp(root, bend, t), Vector3.Lerp(bend, tip, t), t);
            radii[i] = i == n ? 0f : thick * Mathf.Pow(1f - t, 0.65f);
        }
        s.Tube(path, radii, c, sides, 0.82f, default, end);
    }

    /// <summary>A lock of coarse fur: out along `way`, then falling.</summary>
    static void Lock(Sculpt s, Vector3 root, Vector3 way, float fall, float wide, float vary = 0.5f)
    {
        const int n = 4;
        var path = new Vector3[n + 1];
        var radii = new float[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            path[i] = root + way * (t * (1.6f - 0.6f * t)) + Vector3.down * (fall * t * t);
            radii[i] = i == n ? 0f : wide * (1f - 0.75f * t * t);
        }
        var c = s.Vary(Mane, vary);
        s.Tube(path, radii, c, 4, 0.4f, way, Make.Shade(c, 1.9f));
    }

    /// <summary>
    /// A torn strip of cloth hanging from the line between two spots. `fall`: where it goes, all the way down. `outward`: the side it
    /// billows to. Seen from both sides.
    /// </summary>
    static void Rag(Sculpt s, Vector3 from, Vector3 to, Vector3 fall, Vector3 outward, Color c, float torn = 0.45f, float wavy = 0.02f)
    {
        const int across = 9, down = 9;
        var at = new Vector3[(across + 1) * (down + 1)];
        var tint = new Color[at.Length];
        var ends = new float[across + 1];
        float roll = s.Range(0f, 6f);
        for (int i = 0; i <= across; i++) ends[i] = 1f - torn * s.Range(0f, 1f) * (i % 2 == 0 ? 1f : 0.45f);
        for (int j = 0; j <= down; j++)
            for (int i = 0; i <= across; i++)
            {
                float u = i / (float)across, t = j / (float)down, reach = t * ends[i];
                float fold = Mathf.Sin(u * 11f + roll + reach * 1.5f) * wavy * (0.25f + reach) + Mathf.Sin(u * 4f + roll * 2f + reach * 5f) * wavy * reach;
                at[j * (across + 1) + i] = Vector3.Lerp(from, to, 0.5f + (u - 0.5f) * (1f - 0.22f * reach)) + fall * reach + outward * fold;
                float worn = 0.75f + 0.25f * Mathf.Sin(u * 11f + roll + reach * 1.5f); // its folds are dark
                tint[j * (across + 1) + i] = Make.Shade(c, worn * Mathf.Lerp(1f, 0.55f, reach * reach) * s.Range(0.86f, 1.1f));
            }
        for (int side = -1; side <= 1; side += 2)
        {
            var normals = new Vector3[at.Length];
            var faces = new int[across * down * 4];
            for (int j = 0, f = 0; j < down; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = j * (across + 1) + i;
                    faces[f++] = a; faces[f++] = a + 1; faces[f++] = a + across + 2; faces[f++] = a + across + 1;
                }
            for (int j = 0; j <= down; j++)
                for (int i = 0; i <= across; i++)
                {
                    int a = j * (across + 1) + i, l = i > 0 ? a - 1 : a, r = i < across ? a + 1 : a, u = j > 0 ? a - across - 1 : a, d = j < down ? a + across + 1 : a;
                    var n = Vector3.Cross(at[r] - at[l], at[d] - at[u]);
                    if (Vector3.Dot(n, outward) * side < 0f) n = -n;
                    normals[a] = n.normalized;
                }
            s.Patch(at, normals, tint, faces);
        }
    }

    // ---------------------------------------------------------------- the monster

    /// <summary>From the hips (origin) up to the base of the neck, leaning on whatever turns it. Starved: hide sunk between ribs that have come through in front.</summary>
    static void Torso(Sculpt s)
    {
        var f = new NightFlesh(0.0135f) { Skin = p => Sinews(new Vector3(p.x, p.y * 1.6f, p.z)) * Mathf.Clamp01(1.3f - Mathf.Max(0f, p.z) * 11f), Rough = 0.005f }; // bone is smooth
        f.Ball(V(0, 0f, -0.01f), V(0.165f, 0.105f, 0.115f), Hide);
        f.Limb(new[] { V(0, 0f, -0.01f), V(0, 0.16f, -0.025f), V(0, 0.32f, -0.02f), V(0, 0.45f, 0f) }, new[] { 0.12f, 0.08f, 0.095f, 0.13f }, Hide, 0.06f);
        f.Ball(V(0, 0.62f, -0.005f), V(0.235f, 0.33f, 0.175f), Hide, 0.07f);
        f.Ball(V(0, 0.9f, -0.13f), V(0.23f, 0.17f, 0.13f), Hide, 0.09f); // the hump it carries its head from
        f.Limb(new[] { V(0, 0.88f, -0.07f), V(0, 1.0f, 0.02f), V(0, 1.09f, 0.15f) }, new[] { 0.13f, 0.095f, 0.078f }, Hide, 0.05f);
        for (int k = -1; k <= 1; k += 2)
        {
            f.Ball(V(k * 0.3f, 0.86f, -0.015f), V(0.13f, 0.12f, 0.135f), Hide, 0.07f);
            f.Limb(new[] { V(k * 0.05f, 1.02f, -0.02f), V(k * 0.17f, 0.96f, -0.06f), V(k * 0.31f, 0.92f, -0.03f) }, new[] { 0.06f, 0.075f, 0.055f }, Hide, 0.05f);
            f.Limb(new[] { V(k * 0.31f, 0.85f, 0.07f), V(k * 0.17f, 0.78f, 0.145f), V(k * 0.06f, 0.68f, 0.175f) }, new[] { 0.05f, 0.036f, 0.018f }, Sinew, 0.035f);
            f.Limb(new[] { V(k * 0.33f, 0.88f, 0.05f), V(k * 0.18f, 0.87f, 0.13f), V(k * 0.05f, 0.82f, 0.17f) }, new[] { 0.045f, 0.03f, 0.016f }, Sinew, 0.03f);
            f.Limb(new[] { V(k * 0.28f, 0.76f, -0.08f), V(k * 0.2f, 0.5f, -0.09f), V(k * 0.07f, 0.16f, -0.075f) }, new[] { 0.055f, 0.035f, 0.02f }, Hide, 0.04f);
            f.Ball(V(k * 0.16f, 0.8f, -0.19f), V(0.075f, 0.13f, 0.028f), Hide, 0.03f, Quaternion.Euler(-14f, k * -18f, k * 14f)); // shoulder blade
            f.Limb(new[] { V(k * 0.04f, 0.98f, 0.12f), V(k * 0.055f, 0.94f, 0.13f), V(k * 0.05f, 0.88f, 0.165f) }, new[] { 0.016f, 0.02f, 0.016f }, Sinew, 0.02f); // cords of the neck
            f.Limb(new[] { V(k * 0.05f, 0.05f, -0.1f), V(k * 0.16f, 0.085f, -0.04f), V(k * 0.165f, 0.04f, 0.06f), V(k * 0.1f, -0.04f, 0.09f) }, new[] { 0.022f, 0.028f, 0.026f, 0.016f }, Sinew, 0.03f); // hips
        }
        // Its belly has gone, and its chest has torn open.
        f.Ball(V(0, 0.245f, 0.17f), V(0.15f, 0.13f, 0.125f), Gore, 0.05f, null, true);
        f.Ball(V(0, 0.55f, 0.205f), V(0.115f, 0.215f, 0.12f), Gore, 0.018f, null, true);
        for (int i = 0; i < 8; i++)
            for (int k = -1; k <= 1; k += 2)
            {
                float t = i / 7f, y = 0.34f + i * 0.066f, wide = 0.165f + 0.085f * Mathf.Sin((i + 1.2f) / 7.6f * Mathf.PI), drop = 0.12f - 0.03f * t;
                bool broken = k > 0 && i == 3; // one is snapped off
                f.Limb(new[] { V(k * 0.03f, y + 0.07f, -0.17f), V(k * wide * 0.72f, y + 0.05f, -0.145f), V(k * wide * 1.01f, y + 0.01f, -0.01f) }, new[] { 0.013f, 0.016f, 0.016f }, Hide, 0.013f, Sinew);
                var front = broken ? new[] { V(k * wide * 1.01f, y + 0.01f, -0.01f), V(k * wide * 0.93f, y - drop * 0.4f, 0.12f), V(k * wide * 0.72f, y - drop * 0.75f, 0.2f) }
                                   : new[] { V(k * wide * 1.01f, y + 0.01f, -0.01f), V(k * wide * 0.86f, y - drop * 0.5f, 0.125f), V(k * wide * 0.5f, y - drop, 0.195f), V(k * 0.02f, y - drop * 0.72f, 0.21f) };
                f.Limb(front, broken ? new[] { 0.016f, 0.014f, 0.007f } : new[] { 0.016f, 0.0145f, 0.0135f, 0.012f }, Sinew, 0.009f, i % 3 == 1 ? OldBone : Bone);
            }
        f.Limb(new[] { V(0, 0.24f, 0.195f), V(0, 0.42f, 0.22f), V(0, 0.62f, 0.215f), V(0, 0.8f, 0.175f) }, new[] { 0.008f, 0.017f, 0.021f, 0.026f }, OldBone, 0.01f, Bone);
        // How far back its back is.
        float Back(float y) => y < 0.32f ? Mathf.Lerp(-0.118f, -0.108f, y / 0.32f) : y < 0.62f ? Mathf.Lerp(-0.108f, -0.178f, (y - 0.32f) / 0.3f) : y < 0.86f ? Mathf.Lerp(-0.178f, -0.253f, (y - 0.62f) / 0.24f) : Mathf.Lerp(-0.253f, -0.2f, (y - 0.86f) / 0.14f);
        for (int i = 0; i < 14; i++) f.Ball(V(0, i * 0.072f, Back(i * 0.072f) + 0.006f), V(0.021f, 0.027f, 0.024f), Sinew, 0.024f); // the spine, one by one
        for (int k = -1; k <= 1; k += 2) f.Limb(new[] { V(k * 0.04f, 0.85f, 0.19f), V(k * 0.12f, 0.912f, 0.186f), V(k * 0.22f, 0.94f, 0.143f), V(k * 0.325f, 0.965f, 0.058f) }, new[] { 0.018f, 0.0145f, 0.0145f, 0.016f }, Bone, 0.008f, Sinew); // collarbone, laid bare
        f.Into(s);

        for (int i = 0; i < 12; i++) // thorns of bone all down its back
        {
            float t = i / 11f, y = t * 0.936f, z = Back(y), tall = 0.045f + 0.14f * Mathf.Sin(t * Mathf.PI);
            Hook(s, V(0, y - 0.004f, z + 0.012f), V(s.Range(-0.012f, 0.012f), y - tall * 0.05f, z - tall * 0.75f), V(s.Range(-0.025f, 0.025f), y + tall * 0.6f, z - tall * 1.15f), 0.02f, Sinew, Bone);
        }
        for (int i = 0; i < 330; i++) // a mane from its neck over the hump and the shoulders
        {
            float a = s.Range(-1f, 1f), t = Mathf.Sqrt(s.Range(0f, 1f)), side = Mathf.Abs(a);
            var root = V(a * Mathf.Lerp(0.09f, 0.36f, t), Mathf.Lerp(1.07f, 0.8f, t * t) - 0.03f * side, Mathf.Lerp(0.06f, -0.2f, t) + side * side * 0.13f * t);
            var along = V(a * 0.13f, s.Range(-0.02f, 0.07f), -0.08f - 0.07f * (1f - side)) * s.Range(0.8f, 1.5f);
            Lock(s, root, along, s.Range(0.07f, 0.24f), s.Range(0.012f, 0.026f));
        }
        for (int i = 0; i < 16; i++) // shreds of hide round the hole
        {
            float a = i * Mathf.PI / 8f;
            s.Tuft(V(Mathf.Sin(a) * 0.105f, 0.54f + Mathf.Cos(a) * 0.19f, 0.15f), V(Mathf.Sin(a) * 0.01f, -0.015f, 0.035f), V(0, -s.Range(0.03f, 0.1f), 0), 0.012f, Make.Shade(Hide, s.Range(0.5f, 0.9f)));
        }
    }

    /// <summary>What's left of a shroud, round its hips. It hangs straight down whatever the back does.</summary>
    static void Shroud(Sculpt s)
    {
        for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < 9; i++)
            {
                float a = (i + layer * 0.5f) * Mathf.PI * 2f / 9f, b = a + 0.86f, m = (a + b) * 0.5f, wide = 0.175f + layer * 0.016f;
                var way = V(Mathf.Sin(m), 0, Mathf.Cos(m) * 0.85f);
                bool side = Mathf.Abs(Mathf.Sin(m)) > 0.8f; // shorter over the thighs
                float length = side ? s.Range(0.2f, 0.34f) : s.Range(0.4f, 0.68f);
                Rag(s, V(Mathf.Sin(a) * wide, 0.05f + layer * 0.012f, Mathf.Cos(a) * wide * 0.8f), V(Mathf.Sin(b) * wide, 0.05f + layer * 0.012f, Mathf.Cos(b) * wide * 0.8f), way * 0.075f + V(0, -length, 0), way, s.Vary(Linen, 0.3f), 0.55f, 0.022f);
            }
        for (int k = 0; k < 3; k++) // a rope holds it up
        {
            var loop = new Vector3[17];
            var thick = new float[17];
            for (int i = 0; i <= 16; i++) { float a = i * Mathf.PI / 8f; loop[i] = V(Mathf.Sin(a) * 0.192f, 0.03f + k * 0.017f + 0.006f * Mathf.Sin(a * 2f + k), Mathf.Cos(a) * 0.158f); thick[i] = 0.0095f; }
            s.Tube(loop, thick, OldBone, 6);
        }
        s.Bend(new[] { V(0.05f, 0.04f, 0.16f), V(0.06f, -0.06f, 0.19f), V(0.055f, -0.2f, 0.19f), V(0.07f, -0.33f, 0.185f) }, new[] { 0.012f, 0.0095f, 0.009f, 0.013f }, OldBone, 6);
    }

    /// <summary>A long deer's skull looking along +Z, turned at the back of the head.</summary>
    static void Skull(Sculpt s)
    {
        var f = new NightFlesh(0.0066f) { Skin = Weathered, Rough = 0.003f, Shade = 0.9f };
        f.Ball(V(0, 0.115f, -0.07f), V(0.108f, 0.092f, 0.13f), Bone, 0f);
        f.Ball(V(0, 0.145f, 0.045f), V(0.105f, 0.052f, 0.095f), Bone, 0.04f); // brow
        f.Limb(new[] { V(0, 0.1f, 0.06f), V(0, 0.066f, 0.2f), V(0, 0.018f, 0.36f), V(0, -0.018f, 0.5f) }, new[] { 0.082f, 0.058f, 0.042f, 0.03f }, Bone, 0.035f);
        f.Limb(new[] { V(0, 0.135f, 0.12f), V(0, 0.1f, 0.24f), V(0, 0.058f, 0.36f), V(0, 0.03f, 0.43f) }, new[] { 0.032f, 0.026f, 0.019f, 0.01f }, Bone, 0.02f); // bridge of the nose
        for (int k = -1; k <= 1; k += 2)
        {
            f.Limb(new[] { V(k * 0.06f, 0.012f, 0.13f), V(k * 0.052f, -0.012f, 0.27f), V(k * 0.034f, -0.036f, 0.42f), V(k * 0.014f, -0.044f, 0.52f) }, new[] { 0.026f, 0.025f, 0.02f, 0.014f }, OldBone, 0.025f);
            f.Limb(new[] { V(k * 0.105f, 0.045f, -0.09f), V(k * 0.147f, 0.042f, 0.0f), V(k * 0.137f, 0.036f, 0.09f), V(k * 0.075f, 0.02f, 0.2f) }, new[] { 0.014f, 0.016f, 0.02f, 0.012f }, Bone, 0.014f); // cheekbone
            f.Cone(V(k * 0.066f, 0.16f, -0.04f), V(k * 0.073f, 0.203f, -0.044f), 0.05f, 0.043f, OldBone, 0.02f); // what an antler grows from
            f.Ball(V(k * 0.12f, 0.1f, -0.045f), V(0.03f, 0.052f, 0.05f), OldBone, 0.03f, null, true); // temple
            for (int i = 0; i < 10; i++) // the rim of the socket
            {
                Vector3 On(int n) { float a = n * Mathf.PI / 5f; return V(k * (0.108f - 0.022f * Mathf.Cos(a + 0.6f)), 0.098f + Mathf.Sin(a) * 0.053f, 0.087f + Mathf.Cos(a) * 0.052f); }
                f.Cone(On(i), On(i + 1), 0.0125f, 0.0125f, Bone, 0.012f);
            }
            f.Ball(V(k * 0.118f, 0.098f, 0.092f), V(0.05f, 0.041f, 0.042f), Gore, 0.007f, null, true);
            f.Ball(V(k * 0.07f, 0.055f, 0.215f), V(0.014f, 0.016f, 0.045f), Gore, 0.015f, Quaternion.Euler(16f, k * -9f, 0), true); // hollow before the eye
            f.Ball(V(k * 0.013f, 0.026f, 0.475f), V(0.012f, 0.026f, 0.066f), Gore, 0.006f, Quaternion.Euler(15f, 0, 0), true); // nose
            f.Limb(new[] { V(k * 0.045f, -0.0f, -0.17f), V(k * 0.07f, 0.02f, -0.12f), V(k * 0.085f, 0.05f, -0.06f) }, new[] { 0.036f, 0.03f, 0.012f }, Sinew, 0.012f); // the neck still holds on
        }
        f.Ball(V(0, -0.045f, 0.2f), V(0.036f, 0.03f, 0.2f), Gore, 0.012f, Quaternion.Euler(8f, 0, 0), true); // the roof of its mouth
        f.Into(s);

        for (int k = -1; k <= 1; k += 2)
        {
            for (int i = 0; i < 9; i++) // teeth that no deer has
            {
                float t = i / 8f, z = Mathf.Lerp(0.16f, 0.5f, t), y = Mathf.Lerp(-0.012f, -0.05f, t), wide = Mathf.Lerp(0.056f, 0.018f, t);
                bool fang = i == 7;
                float tall = fang ? 0.115f : s.Range(0.032f, 0.05f);
                Hook(s, V(k * wide, y, z), V(k * wide * 1.12f, y - tall * 0.55f, z + 0.008f), V(k * wide * 0.98f, y - tall, z - (fang ? 0.026f : 0.004f)), fang ? 0.0135f : 0.0105f, OldBone, Bone, 6);
            }
            for (int i = 0; i < 26; i++) // its ruff
                Lock(s, V(k * s.Range(0.015f, 0.1f), s.Range(-0.03f, 0.13f), s.Range(-0.19f, -0.13f)), V(k * s.Range(0.02f, 0.09f), s.Range(-0.06f, 0.04f), -s.Range(0.06f, 0.14f)), s.Range(0.06f, 0.2f), s.Range(0.01f, 0.019f));
            s.Tube(new[] { V(k * 0.05f, 0.193f, 0.06f), V(k * 0.036f, 0.203f, 0.01f), V(k * 0.048f, 0.207f, -0.04f), V(k * 0.03f, 0.204f, -0.09f) }, new[] { 0f, 0.0035f, 0.003f, 0f }, Gore, 4); // cracks
        }
        s.Tube(new[] { V(0.004f, 0.183f, 0.12f), V(-0.008f, 0.196f, 0.06f), V(0.006f, 0.206f, 0f), V(-0.004f, 0.21f, -0.06f) }, new[] { 0f, 0.0045f, 0.004f, 0f }, Gore, 4);
    }

    /// <summary>Hinged at the origin, under the ears.</summary>
    static void Jaw(Sculpt s)
    {
        var f = new NightFlesh(0.0066f) { Skin = Weathered, Rough = 0.003f };
        for (int k = -1; k <= 1; k += 2)
        {
            f.Limb(new[] { V(k * 0.103f, 0.055f, -0.025f), V(k * 0.1f, -0.01f, -0.012f), V(k * 0.088f, -0.052f, 0.06f), V(k * 0.056f, -0.062f, 0.24f), V(k * 0.02f, -0.06f, 0.44f) }, new[] { 0.014f, 0.026f, 0.027f, 0.019f, 0.016f }, OldBone, 0.014f);
            f.Limb(new[] { V(k * 0.094f, 0.05f, 0.05f), V(k * 0.094f, 0f, 0.035f), V(k * 0.09f, -0.04f, 0.055f) }, new[] { 0.007f, 0.012f, 0.018f }, OldBone, 0.014f);
        }
        f.Ball(V(0, -0.058f, 0.45f), V(0.03f, 0.018f, 0.032f), OldBone, 0.014f);
        f.Into(s);
        for (int k = -1; k <= 1; k += 2)
        {
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f, tall = i == 6 ? 0.09f : s.Range(0.028f, 0.046f);
                var root = V(k * Mathf.Lerp(0.062f, 0.018f, t), -0.045f, Mathf.Lerp(0.17f, 0.46f, t));
                Hook(s, root, root + V(k * 0.005f, tall * 0.6f, 0.007f), root + V(0, tall, -0.004f), i == 6 ? 0.0115f : 0.0095f, OldBone, Bone, 6);
            }
            for (int i = 0; i < 5; i++) // strings of what used to be a cheek
                s.Tuft(V(k * 0.092f, 0.03f - i * 0.004f, 0.02f + i * 0.022f), V(k * 0.012f, -0.05f, 0.012f), V(0, -s.Range(0.05f, 0.13f), 0), 0.008f, s.Vary(Hide, 0.4f));
        }
        var tongue = new NightFlesh(0.0075f) { Rough = 0f };
        for (int k = -1; k <= 1; k += 2) tongue.Limb(new[] { V(k * 0.014f, -0.045f, 0.09f), V(k * 0.013f, -0.026f, 0.22f), V(k * 0.009f, -0.031f, 0.36f), V(k * 0.004f, -0.045f, 0.43f) }, new[] { 0.019f, 0.016f, 0.012f, 0.007f }, new Color(0.11f, 0.1f, 0.1f), 0.012f);
        tongue.Into(s);
    }

    static void Antler(Sculpt s, float k)
    {
        Vector3 P(float x, float y, float z) => V(x * k, y, z);
        // No two are the same.
        Vector3 Off(float by) => new Vector3(s.Range(-by, by), s.Range(-by, by), s.Range(-by, by));
        s.Bend(new[] { P(0, -0.035f, 0), P(0.055f, 0.09f, -0.055f), P(0.19f, 0.22f, -0.15f), P(0.37f, 0.4f, -0.15f), P(0.47f, 0.62f, -0.04f), P(0.42f, 0.84f, 0.1f) }, new[] { 0.046f, 0.037f, 0.033f, 0.029f, 0.021f, 0.002f }, Horn, 9);
        for (int i = 0; i < 34; i++) { float a = i * 0.37f; s.Blob(P(Mathf.Cos(a) * 0.041f + 0.008f, 0.006f * Mathf.Sin(a * 2.3f) + (i < 17 ? 0f : 0.013f), Mathf.Sin(a) * 0.041f - 0.006f), V(0.012f, 0.0095f, 0.012f) * s.Range(0.8f, 1.15f), Make.Shade(Horn, 0.6f), null, 6, 4); } // the burr at its root
        void Tine(Vector3 from, Vector3 bend, Vector3 to, float r) => Hook(s, from, bend, to + Off(0.03f), r, Horn, Bone, 7);
        Tine(P(0.03f, 0.05f, -0.03f), P(0.1f, 0.08f, 0.16f), P(0.07f, 0.28f, 0.25f), 0.025f);
        Tine(P(0.16f, 0.2f, -0.13f), P(0.17f, 0.38f, -0.1f), P(0.2f, 0.56f, 0.02f), 0.025f);
        Tine(P(0.33f, 0.36f, -0.16f), P(0.29f, 0.56f, -0.2f), P(0.3f, 0.76f, -0.13f), 0.024f);
        Tine(P(0.42f, 0.48f, -0.12f), P(0.58f, 0.56f, -0.16f), P(0.63f, 0.78f, -0.09f), 0.02f);
        Tine(P(0.46f, 0.66f, -0.01f), P(0.37f, 0.76f, -0.05f), P(0.33f, 0.94f, -0.04f), 0.016f);
        Tine(P(0.21f, 0.46f, -0.05f), P(0.13f, 0.5f, 0f), P(0.11f, 0.62f, 0.06f), 0.0125f);
        Tine(P(0.24f, 0.27f, -0.16f), P(0.32f, 0.22f, -0.25f), P(0.36f, 0.32f, -0.33f), 0.0145f);
        for (int i = 0; i < 13; i++) // torn velvet and moss
        {
            float t = s.Range(0.1f, 0.95f);
            var at = Vector3.Lerp(P(0.12f, 0.155f, -0.1f), P(0.43f, 0.5f, -0.12f), t);
            s.Tuft(at, V(0, -0.05f, 0), V(0, -s.Range(0.05f, 0.26f), 0), s.Range(0.005f, 0.011f), s.Vary(new Color(0.12f, 0.12f, 0.11f), 0.4f));
        }
    }

    static void UpperArm(Sculpt s)
    {
        var f = new NightFlesh(0.0115f) { Skin = Sinews, Rough = 0.005f };
        f.Limb(new[] { V(0, 0.03f, 0), V(0, -0.3f, 0), V(0, -0.67f, 0) }, new[] { 0.05f, 0.036f, 0.04f }, Hide, 0f);
        f.Ball(V(0, -0.05f, 0), V(0.092f, 0.135f, 0.1f), Hide, 0.05f);
        f.Limb(new[] { V(0, -0.12f, 0.035f), V(0, -0.29f, 0.04f), V(0, -0.45f, 0.028f), V(0, -0.62f, 0.02f) }, new[] { 0.045f, 0.05f, 0.03f, 0.013f }, Hide, 0.025f);
        f.Limb(new[] { V(0.01f, -0.1f, -0.04f), V(0.008f, -0.28f, -0.045f), V(0, -0.46f, -0.028f), V(0, -0.64f, -0.026f) }, new[] { 0.045f, 0.043f, 0.024f, 0.014f }, Hide, 0.025f);
        f.Ball(V(0, -0.68f, -0.008f), V(0.05f, 0.05f, 0.054f), Sinew, 0.025f); // a knob of an elbow
        f.Into(s);
        Hook(s, V(0, -0.665f, -0.045f), V(0, -0.67f, -0.13f), V(0, -0.6f, -0.2f), 0.026f, OldBone, Bone);
        for (int i = 0; i < 90; i++)
        {
            float a = s.Range(0f, 6.28f), t = s.Range(0f, 1f), r = Mathf.Lerp(0.085f, 0.045f, t);
            Lock(s, V(Mathf.Cos(a) * r, 0.05f - t * 0.6f, Mathf.Sin(a) * r), V(Mathf.Cos(a) * 0.04f, -0.07f, Mathf.Sin(a) * 0.04f - 0.02f), s.Range(0.05f, 0.15f), s.Range(0.008f, 0.017f));
        }
    }

    /// <summary>From the elbow down to four hooked talons.</summary>
    static void Forearm(Sculpt s)
    {
        var f = new NightFlesh(0.0088f) { Skin = Sinews, Rough = 0.005f, Paint = (p, n, c) => Make.Shade(c, Mathf.Lerp(0.4f, 1f, Mathf.Clamp01((-0.02f - p.y) * 4f))) };
        // Two bones with the hide sunk between them.
        f.Limb(new[] { V(0.012f, 0f, -0.012f), V(0.02f, -0.2f, -0.008f), V(0.022f, -0.45f, 0f), V(0.024f, -0.64f, 0.014f) }, new[] { 0.036f, 0.026f, 0.02f, 0.026f }, Hide, 0f);
        f.Limb(new[] { V(-0.012f, 0f, 0.01f), V(-0.022f, -0.2f, 0.01f), V(-0.02f, -0.45f, 0.008f), V(-0.022f, -0.64f, 0.018f) }, new[] { 0.036f, 0.024f, 0.018f, 0.022f }, Hide, 0.02f);
        f.Limb(new[] { V(0, -0.02f, 0.014f), V(0, -0.15f, 0.022f), V(0, -0.34f, 0.01f) }, new[] { 0.04f, 0.044f, 0.014f }, Hide, 0.03f);
        f.Limb(new[] { V(0, -0.04f, -0.02f), V(0, -0.18f, -0.024f), V(0, -0.42f, -0.012f) }, new[] { 0.03f, 0.03f, 0.01f }, Hide, 0.025f);
        f.Ball(V(0, -0.725f, 0.026f), V(0.058f, 0.085f, 0.03f), Hide, 0.02f);
        var claws = new System.Action<Sculpt>[5];
        for (int i = 0; i < 5; i++)
        {
            bool thumb = i == 4;
            float across = i - 1.5f, len = thumb ? 0.74f : i == 0 || i == 3 ? 0.86f : 1f;
            Vector3 knuckle = thumb ? V(0.05f, -0.69f, 0.04f) : V(across * 0.031f, -0.79f, 0.03f);
            Vector3 one = knuckle + (thumb ? V(0.055f, -0.055f, 0.045f) : V(across * 0.022f, -0.118f, 0.05f)) * len, two = one + (thumb ? V(0.012f, -0.075f, 0.01f) : V(across * 0.01f, -0.095f, 0.004f)) * len;
            Vector3 tip = two + (thumb ? V(-0.015f, -0.13f, -0.03f) : V(across * 0.006f, -0.17f, -0.07f)) * len;
            if (!thumb) f.Cone(V(across * 0.016f, -0.65f, 0.04f), knuckle + V(0, 0, 0.006f), 0.008f, 0.01f, Sinew, 0.01f);
            f.Cone(knuckle, one, 0.0155f, 0.0145f, Hide, 0.012f).Cone(one, two, 0.0145f, 0.0125f, Hide, 0.006f);
            f.Ball(knuckle, Vector3.one * 0.0205f, Sinew, 0.012f).Ball(one, Vector3.one * 0.019f, Sinew, 0.01f);
            Hook(s, two + (one - two) * 0.12f, two + (tip - two) * 0.5f + V(0, 0, 0.026f), tip, 0.0165f, Horn, Bone, 8);
        }
        f.Into(s);
        for (int i = 0; i < 60; i++)
        {
            float t = s.Range(0f, 1f), a = t < 0.25f ? s.Range(0f, 6.28f) : s.Range(2.2f, 7.2f);
            Lock(s, V(Mathf.Cos(a) * 0.038f, 0.03f - t * 0.47f, Mathf.Sin(a) * 0.034f), V(Mathf.Cos(a) * 0.025f, -0.06f, Mathf.Sin(a) * 0.03f - 0.015f), s.Range(0.04f, 0.12f), s.Range(0.007f, 0.014f));
        }
    }

    /// <summary>Hip to knee. Its legs bend backwards below that, like a deer's: see the next two.</summary>
    static void HoofedLeg(Sculpt s)
    {
        var f = new NightFlesh(0.0125f) { Skin = Sinews, Rough = 0.005f };
        f.Limb(new[] { V(0, 0.03f, 0), V(0, -0.2f, 0.075f), V(0, -0.46f, 0.17f) }, new[] { 0.09f, 0.075f, 0.05f }, Hide, 0f);
        f.Limb(new[] { V(0.012f, -0.02f, 0.05f), V(0.014f, -0.2f, 0.125f), V(0.005f, -0.4f, 0.195f) }, new[] { 0.075f, 0.07f, 0.03f }, Hide, 0.035f);
        f.Limb(new[] { V(0, -0.02f, -0.05f), V(0, -0.2f, 0.0f), V(0, -0.42f, 0.115f) }, new[] { 0.08f, 0.06f, 0.024f }, Hide, 0.035f);
        f.Ball(V(0, -0.455f, 0.185f), V(0.048f, 0.056f, 0.048f), Sinew, 0.025f);
        f.Into(s);
        for (int i = 0; i < 120; i++)
        {
            float a = s.Range(0f, 6.28f), t = s.Range(0f, 1f), r = Mathf.Lerp(0.11f, 0.07f, t);
            Lock(s, V(Mathf.Cos(a) * r, 0.03f - t * 0.36f, Mathf.Sin(a) * r + 0.02f + t * 0.13f), V(Mathf.Cos(a) * 0.04f, -0.08f, Mathf.Sin(a) * 0.04f), s.Range(0.05f, 0.15f), s.Range(0.01f, 0.02f));
        }
    }

    /// <summary>Knee (origin) to hock.</summary>
    static void Shin(Sculpt s)
    {
        var f = new NightFlesh(0.011f) { Skin = Sinews, Rough = 0.005f };
        f.Limb(new[] { V(0, 0f, 0f), V(0, -0.14f, -0.1f), V(0, -0.3f, -0.26f) }, new[] { 0.048f, 0.04f, 0.036f }, Hide, 0f);
        f.Limb(new[] { V(0, -0.02f, -0.045f), V(0, -0.1f, -0.12f), V(0, -0.22f, -0.215f), V(0, -0.29f, -0.28f) }, new[] { 0.045f, 0.05f, 0.02f, 0.014f }, Hide, 0.025f);
        f.Ball(V(0, -0.3f, -0.268f), V(0.037f, 0.042f, 0.045f), Sinew, 0.02f);
        f.Into(s);
        Hook(s, V(0, -0.285f, -0.29f), V(0, -0.23f, -0.37f), V(0, -0.15f, -0.385f), 0.021f, OldBone, Bone);
        for (int i = 0; i < 20; i++)
        {
            float a = s.Range(0f, 6.28f), t = s.Range(0f, 1f);
            Lock(s, V(Mathf.Cos(a) * 0.045f, -t * 0.2f, Mathf.Sin(a) * 0.04f - t * 0.17f), V(Mathf.Cos(a) * 0.02f, -0.06f, -0.04f), s.Range(0.04f, 0.1f), s.Range(0.007f, 0.013f));
        }
    }

    /// <summary>Hock (origin) to a cloven hoof.</summary>
    static void Hoof(Sculpt s)
    {
        var f = new NightFlesh(0.0092f) { Skin = Sinews, Rough = 0.005f };
        f.Limb(new[] { V(0, 0f, 0f), V(0, -0.12f, 0.022f), V(0, -0.27f, 0.072f) }, new[] { 0.036f, 0.026f, 0.031f }, Hide, 0f);
        f.Limb(new[] { V(0, -0.02f, -0.03f), V(0, -0.13f, -0.012f), V(0, -0.26f, 0.045f) }, new[] { 0.014f, 0.011f, 0.012f }, Sinew, 0.012f); // tendon
        f.Ball(V(0, -0.275f, 0.074f), V(0.037f, 0.034f, 0.037f), Hide, 0.02f);
        f.Into(s);
        var h = new NightFlesh(0.0085f) { Rough = 0f };
        for (int k = -1; k <= 1; k += 2)
        {
            h.Limb(new[] { V(k * 0.021f, -0.285f, 0.082f), V(k * 0.032f, -0.33f, 0.112f), V(k * 0.031f, -0.362f, 0.17f) }, new[] { 0.026f, 0.032f, 0.014f }, Horn, 0.006f, Make.Shade(Horn, 0.55f));
            Hook(s, V(k * 0.022f, -0.262f, 0.036f), V(k * 0.032f, -0.29f, 0.012f), V(k * 0.03f, -0.325f, 0.012f), 0.012f, Horn, Bone); // dewclaw
        }
        h.Box(V(0, -0.41f, 0.1f), V(0.2f, 0.0265f, 0.2f), 0f, Horn, 0f, null, true); // flat on the ground
        h.Into(s);
        for (int i = 0; i < 22; i++) { float a = i * 0.571f; Lock(s, V(Mathf.Cos(a) * 0.03f, -0.235f, 0.062f + Mathf.Sin(a) * 0.03f), V(Mathf.Cos(a) * 0.022f, -0.035f, Mathf.Sin(a) * 0.022f), s.Range(0.025f, 0.06f), 0.009f); }
    }

    /// <summary>The monster's own arm as it sees it: a wasted forearm, cords running to big knuckles, and long hooked claws.</summary>
    static void Claw(Sculpt s, float k)
    {
        var f = new NightFlesh(0.0058f) { Skin = p => 0.0016f * Wave(p.x * 130f, p.y * 130f, p.z * 24f) + 0.0007f * Wave(p.x * 300f, p.y * 300f, p.z * 130f), Rough = 0.003f, Shade = 0.85f };
        f.Limb(new[] { V(k * 0.15f, -0.25f, -0.46f), V(k * 0.085f, -0.105f, -0.2f), V(k * 0.03f, -0.028f, 0.02f), V(k * -0.012f, -0.004f, 0.16f) }, new[] { 0.07f, 0.056f, 0.036f, 0.029f }, Hide, 0f);
        f.Limb(new[] { V(k * 0.12f, -0.17f, -0.4f), V(k * 0.055f, -0.065f, -0.19f), V(k * 0.012f, -0.008f, 0.02f), V(k * -0.024f, 0.012f, 0.15f) }, new[] { 0.04f, 0.036f, 0.02f, 0.017f }, Hide, 0.022f); // the two bones of it
        f.Ball(V(k * 0.012f, 0.014f, 0.145f), Vector3.one * 0.019f, Sinew, 0.016f); // wrist
        f.Ball(V(k * -0.04f, 0f, 0.235f), V(0.052f, 0.021f, 0.075f), Hide, 0.024f, Quaternion.Euler(0, k * -12f, 0));
        f.Ball(V(k * -0.078f, -0.014f, 0.215f), V(0.022f, 0.02f, 0.045f), Hide, 0.02f, Quaternion.Euler(0, k * -38f, 0));
        for (int i = 0; i < 5; i++)
        {
            bool thumb = i == 4;
            float across = (i - 1.5f) * k, len = thumb ? 0.86f : i == 1 ? 1.05f : i == 2 ? 1f : i == 0 ? 0.92f : 0.8f;
            var root = thumb ? V(k * -0.098f, -0.012f, 0.24f) : V(k * -0.05f + across * 0.0265f, 0.01f - Mathf.Abs(across) * 0.003f, 0.305f - Mathf.Abs(i - 1.3f) * 0.008f);
            var one = root + (thumb ? V(k * -0.055f, 0.012f, 0.06f) : V(across * 0.019f, 0.026f, 0.074f)) * len;
            var two = one + (thumb ? V(k * -0.022f, -0.004f, 0.055f) : V(across * 0.011f, -0.006f, 0.062f)) * len;
            var end = two + (thumb ? V(k * -0.006f, -0.014f, 0.028f) : V(across * 0.004f, -0.018f, 0.03f)) * len;
            if (!thumb) f.Limb(new[] { V(k * -0.012f + across * 0.007f, 0.02f, 0.15f), V(k * -0.034f + across * 0.017f, 0.024f, 0.23f), root + V(0, 0.011f, 0) }, new[] { 0.006f, 0.0066f, 0.007f }, Sinew, 0.01f); // the cords
            f.Cone(root, one, 0.0135f, 0.0115f, Hide, 0.012f).Cone(one, two, 0.0118f, 0.0102f, Hide, 0.004f).Cone(two, end, 0.0104f, 0.0098f, Hide, 0.004f);
            f.Ball(root + V(0, 0.003f, 0), V(0.0165f, 0.0155f, 0.0175f), Sinew, 0.01f).Ball(one, V(0.0142f, 0.0148f, 0.0145f), Sinew, 0.007f).Ball(two, V(0.0122f, 0.0126f, 0.0125f), Sinew, 0.006f);
            var tip = end + (thumb ? V(k * 0.02f, -0.045f, 0.12f) : V(across * 0.004f, -0.058f, 0.158f)) * len;
            Hook(s, end - (end - two) * 0.55f + V(0, 0.003f, 0), end + V(across * 0.004f, 0.024f, 0.092f) * len, tip, 0.0124f, Make.Shade(Horn, 0.9f), Make.Shade(Bone, 1.25f), 9);
        }
        f.Into(s);
        for (int i = 0; i < 70; i++) // fur down to the wrist
        {
            float t = Mathf.Sqrt(s.Range(0f, 1f)), a = s.Range(-1.3f, 1.3f), r = Mathf.Lerp(0.036f, 0.062f, t);
            var at = Vector3.Lerp(V(k * 0.02f, -0.016f, 0.06f), V(k * 0.135f, -0.2f, -0.42f), t);
            s.Tuft(at + V(Mathf.Sin(a) * r, Mathf.Cos(a) * r - 0.006f, 0), V(Mathf.Sin(a) * 0.012f, 0.014f, 0.045f) * s.Range(0.7f, 1.4f), V(Mathf.Sin(a) * 0.02f, -s.Range(0.01f, 0.035f), 0.02f), s.Range(0.0035f, 0.007f), s.Vary(Mane, 0.5f));
        }
    }

    // ---------------------------------------------------------------- the survivor

    static readonly Color Worn = new Color(0.62f, 0.62f, 0.62f), Seam = new Color(0.4f, 0.4f, 0.4f);

    /// <summary>From the waist up, in white: it's tinted the player's colour. A heavy coat with its collar turned up.</summary>
    static void Jacket(Sculpt s)
    {
        var f = new NightFlesh(0.0112f)
        {
            // It creases where it's belted and under the arms.
            Skin = p => 0.0036f * Mathf.Clamp01(1.25f - Mathf.Abs(p.y - 0.06f) * 5f) * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 15f + 2f * Mathf.Sin(p.y * 13f)) + 0.0038f * Wave(p.x * 21f + p.y * 17f, p.y * 25f, p.z * 24f), Rough = 0.009f,
        };
        f.Ball(V(0, 0.33f, 0.005f), V(0.205f, 0.25f, 0.142f), Color.white, 0f);
        f.Limb(new[] { V(-0.17f, 0.475f, -0.005f), V(0f, 0.515f, -0.012f), V(0.17f, 0.475f, -0.005f) }, new[] { 0.07f, 0.078f, 0.07f }, Color.white, 0.06f);
        f.Ball(V(0, 0.08f, 0f), V(0.175f, 0.16f, 0.13f), Color.white, 0.05f);
        for (int i = 0; i < 26; i++) // its skirts
        {
            Vector3 On(float a, float r, float y) => V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r * 0.76f);
            float a0 = i * Mathf.PI / 13f, flare = 0.196f + 0.006f * Mathf.Sin(i * 1.7f);
            f.Cone(On(a0, 0.14f, 0.05f), On(a0, flare, -0.17f), 0.042f, 0.021f, Color.white, 0.022f);
        }
        f.Ball(V(0, -0.24f, 0), V(0.165f, 0.12f, 0.12f), Seam, 0.012f, null, true); // hollow below
        f.Limb(new[] { V(0.012f, 0.47f, 0.148f), V(0.014f, 0.3f, 0.158f), V(0.014f, 0.1f, 0.142f), V(0.016f, -0.16f, 0.175f) }, new[] { 0.007f, 0.007f, 0.007f, 0.007f }, Seam, 0.004f, null, true); // where it closes
        // The collar, up against the cold and open at the throat.
        for (int i = 0; i < 12; i++)
        {
            float a = Mathf.Lerp(0.5f, Mathf.PI * 2f - 0.5f, i / 12f), b = Mathf.Lerp(0.5f, Mathf.PI * 2f - 0.5f, (i + 1) / 12f);
            Vector3 On(float t, float y, float r) => V(Mathf.Sin(t) * r, y + 0.018f * Mathf.Cos(t) * -1f, Mathf.Cos(t) * r * 0.92f - 0.006f);
            f.Cone(On(a, 0.565f, 0.098f), On(b, 0.565f, 0.098f), 0.022f, 0.022f, Color.white, 0.012f);
            f.Cone(On(a, 0.615f, 0.109f), On(b, 0.615f, 0.109f), 0.015f, 0.015f, Worn, 0.012f);
        }
        for (int k = -1; k <= 1; k += 2)
        {
            f.Box(V(k * 0.112f, 0.29f, 0.124f), V(0.043f, 0.017f, 0.012f), 0.006f, Worn, 0.004f, Quaternion.Euler(4f, k * 27f, 0)); // breast pockets
            f.Box(V(k * 0.105f, -0.045f, 0.15f), V(0.052f, 0.02f, 0.013f), 0.006f, Worn, 0.004f, Quaternion.Euler(-10f, k * 24f, k * -4f));
            f.Box(V(k * 0.165f, 0.53f, -0.004f), V(0.05f, 0.008f, 0.021f), 0.005f, Worn, 0.004f, Quaternion.Euler(0, 0, k * -20f)); // shoulder straps
        }
        f.Into(s);
        for (int i = 0; i < 5; i++) s.Blob(V(-0.024f, 0.43f - i * 0.125f + (i > 2 ? 0.01f : 0f), i == 4 ? 0.165f : 0.153f - i * 0.002f), V(0.011f, 0.011f, 0.007f), new Color(0.16f, 0.16f, 0.16f), null, 10, 6);
        var belt = new Vector3[25];
        var thick = new float[25];
        for (int row = -1; row <= 1; row++)
        {
            for (int i = 0; i <= 24; i++) { float a = i * Mathf.PI / 12f; belt[i] = V(Mathf.Sin(a) * 0.196f, 0.045f + row * 0.0125f, Mathf.Cos(a) * 0.153f); thick[i] = 0.0095f; }
            s.Tube(belt, thick, new Color(0.2f, 0.2f, 0.2f), 6);
        }
        s.Box(V(0, 0.045f, 0.161f), V(0.056f, 0.052f, 0.012f), new Color(0.75f, 0.75f, 0.75f)).Box(V(0, 0.045f, 0.165f), V(0.036f, 0.032f, 0.012f), new Color(0.12f, 0.12f, 0.12f));
    }

    /// <summary>Folds round an arm, tightest at `bend`.</summary>
    static float Rumple(Vector3 p, float bend) => 0.0038f * Mathf.Exp(-(p.y - bend) * (p.y - bend) * 320f) * Mathf.Sin((p.y + 0.6f * Mathf.Abs(p.z) + 0.25f * p.x) * 125f) + 0.0042f * Wave(p.x * 26f + p.y * 14f, p.y * 13f - p.x * 18f, p.z * 27f + p.y * 9f);

    /// <summary>Shoulder to elbow. In white, like the coat.</summary>
    static void Sleeve(Sculpt s)
    {
        var f = new NightFlesh(0.0095f) { Skin = p => Rumple(p, -0.25f), Rough = 0.009f };
        f.Limb(new[] { V(0, -0.005f, 0), V(0, -0.12f, 0), V(0, -0.27f, 0) }, new[] { 0.069f, 0.064f, 0.056f }, Color.white, 0f);
        f.Into(s);
    }

    /// <summary>Elbow (origin) to a turned-back cuff.</summary>
    static void Cuff(Sculpt s)
    {
        var f = new NightFlesh(0.0095f) { Skin = p => Rumple(p, -0.02f), Rough = 0.009f };
        f.Limb(new[] { V(0, 0f, 0), V(0, -0.1f, 0.002f), V(0, -0.21f, 0.004f) }, new[] { 0.057f, 0.056f, 0.047f }, Color.white, 0f);
        f.Limb(new[] { V(0, -0.185f, 0.004f), V(0, -0.232f, 0.004f) }, new[] { 0.055f, 0.056f }, Worn, 0.004f);
        f.Into(s);
    }

    /// <summary>Everything above the waist that isn't the coat: head, hat, scarf, backpack, straps. Same origin as the coat.</summary>
    static void Gear(Sculpt s)
    {
        Head(s);

        var hat = new NightFlesh(0.0078f) { Skin = p => Knit(new Vector3(p.x, 0f, p.z - 0.002f)) * Mathf.Clamp01((0.955f - p.y) * 22f), Rough = 0.004f };
        hat.Ball(V(0, 0.893f, -0.012f), V(0.107f, 0.102f, 0.122f), Wool, 0f);
        hat.Ball(V(0, 0.978f, -0.045f), V(0.055f, 0.04f, 0.06f), Wool, 0.05f); // it's too big, and slumps
        for (int i = 0; i < 16; i++)
        {
            Vector3 On(int n) { float a = n * Mathf.PI / 8f; return V(Mathf.Sin(a) * 0.1f, 0.874f - 0.02f * Mathf.Cos(a) * -1f - 0.014f, Mathf.Cos(a) * 0.115f - 0.01f); }
            hat.Cone(On(i), On(i + 1), 0.0195f, 0.0195f, Make.Shade(Wool, 0.72f), 0.006f);
        }
        hat.Into(s);

        // A long scarf, wound round twice.
        var scarf = new NightFlesh(0.0085f) { Skin = p => 0.0026f * Mathf.Sin(p.y * 330f + Mathf.Atan2(p.x, p.z) * 9f) + 0.003f * Wave(p.x * 30f, p.y * 30f, p.z * 30f), Rough = 0.006f };
        for (int turn = 0; turn < 2; turn++)
            for (int i = 0; i < 14; i++)
            {
                Vector3 On(int n) { float a = n * Mathf.PI / 7f; return V(Mathf.Sin(a) * (0.088f - turn * 0.007f), 0.6f + turn * 0.045f + 0.02f * Mathf.Sin(a + turn * 2.2f) - 0.018f * Mathf.Cos(a), Mathf.Cos(a) * (0.086f - turn * 0.006f) + 0.004f); }
                scarf.Cone(On(i), On(i + 1), 0.031f - turn * 0.004f, 0.031f - turn * 0.004f, turn == 0 ? Glove : Make.Shade(Glove, 1.25f), 0.008f);
            }
        scarf.Into(s);
        Rag(s, V(0.03f, 0.6f, 0.108f), V(0.1f, 0.6f, 0.092f), V(0.015f, -0.36f, 0.07f), V(0.1f, 0, 1f), Glove, 0.1f, 0.012f);

        // The backpack, with everything they own.
        var pack = new NightFlesh(0.0125f) { Skin = p => 0.0045f * Wave(p.x * 17f, p.y * 22f, p.z * 19f), Rough = 0.006f };
        pack.Box(V(0, 0.3f, -0.225f), V(0.145f, 0.19f, 0.085f), 0.05f, Canvas, 0f, Quaternion.Euler(-4f, 0, 0));
        pack.Box(V(0, 0.44f, -0.24f), V(0.155f, 0.065f, 0.1f), 0.045f, Make.Shade(Canvas, 0.82f), 0.004f, Quaternion.Euler(-10f, 0, 0)); // flap
        pack.Box(V(0, 0.23f, -0.32f), V(0.09f, 0.075f, 0.04f), 0.03f, Make.Shade(Canvas, 0.9f), 0.004f, Quaternion.Euler(-4f, 0, 0));
        for (int k = -1; k <= 1; k += 2) pack.Box(V(k * 0.158f, 0.23f, -0.215f), V(0.03f, 0.08f, 0.055f), 0.025f, Make.Shade(Canvas, 0.86f), 0.004f);
        pack.Into(s);
        var roll = new NightFlesh(0.0115f) { Skin = p => 0.003f * Wave(p.x * 40f, p.y * 25f, p.z * 25f), Rough = 0.004f };
        roll.Cone(V(-0.2f, 0.565f, -0.235f), V(0.2f, 0.565f, -0.235f), 0.068f, 0.068f, Cloth, 0f);
        for (int k = -1; k <= 1; k += 2) roll.Cone(V(k * 0.12f, 0.565f, -0.235f), V(k * 0.128f, 0.565f, -0.235f), 0.071f, 0.071f, Leather, 0.003f);
        roll.Into(s);
        for (int k = -1; k <= 1; k += 2)
        {
            for (int row = 0; row < 3; row++) // straps, three cords wide
                s.Bend(new[] { V(k * (0.095f + row * 0.013f), 0.47f, -0.17f), V(k * (0.105f + row * 0.013f), 0.565f, -0.06f), V(k * (0.112f + row * 0.013f), 0.535f, 0.08f), V(k * (0.118f + row * 0.012f), 0.4f, 0.143f - row * 0.006f), V(k * (0.142f + row * 0.01f), 0.22f, 0.126f - row * 0.008f), V(k * 0.19f, 0.13f, -0.06f) },
                       new[] { 0.0085f, 0.0085f, 0.0085f, 0.0085f, 0.0085f, 0.0085f }, Leather, 6);
            s.Box(V(k * 0.134f, 0.36f, 0.153f), V(0.044f, 0.03f, 0.01f), Steel, Quaternion.Euler(4f, k * 27f, 0));
            s.Box(V(k * 0.055f, 0.35f, -0.33f), V(0.018f, 0.16f, 0.012f), Leather, Quaternion.Euler(6f, 0, 0)).Box(V(k * 0.055f, 0.31f, -0.368f), V(0.028f, 0.03f, 0.01f), Steel);
        }
        // A tin mug swings from it.
        s.Tube(new[] { V(0.205f, 0.12f, -0.23f), V(0.205f, 0.19f, -0.23f) }, new[] { 0.033f, 0.036f }, Steel, 12).Tube(new[] { V(0.205f, 0.185f, -0.23f), V(0.205f, 0.1915f, -0.23f) }, new[] { 0.03f, 0.03f }, Gore, 12);
    }

    static void Head(Sculpt s)
    {
        Color lip = Make.Shade(Skin, 0.74f), pale = Make.Shade(Skin, 1.08f);
        var f = new NightFlesh(0.0056f) { Rough = 0f, Shade = 0.8f,
            Paint = (p, n, c) => Make.Shade(c, 1f - 0.3f * Mathf.Clamp01((0.785f - p.y) * 22f) * Mathf.Clamp01(p.z * 14f) * Mathf.Clamp01((p.y - 0.69f) * 30f)) }; // days without a shave
        f.Limb(new[] { V(0, 0.58f, -0.012f), V(0, 0.74f, -0.004f) }, new[] { 0.058f, 0.054f }, Skin, 0f);
        f.Ball(V(0, 0.852f, -0.014f), V(0.089f, 0.1f, 0.107f), Skin, 0.02f);
        f.Ball(V(0, 0.79f, 0.022f), V(0.07f, 0.088f, 0.078f), Skin, 0.03f); // face
        f.Limb(new[] { V(-0.056f, 0.752f, 0.012f), V(0f, 0.722f, 0.078f), V(0.056f, 0.752f, 0.012f) }, new[] { 0.024f, 0.021f, 0.024f }, Skin, 0.024f); // jaw
        f.Ball(V(0, 0.715f, 0.086f), V(0.02f, 0.015f, 0.015f), Skin, 0.016f);
        f.Limb(new[] { V(-0.052f, 0.851f, 0.07f), V(0f, 0.856f, 0.092f), V(0.052f, 0.851f, 0.07f) }, new[] { 0.013f, 0.0125f, 0.013f }, Skin, 0.014f); // brow
        for (int k = -1; k <= 1; k += 2)
        {
            f.Ball(V(k * 0.049f, 0.794f, 0.064f), V(0.022f, 0.017f, 0.019f), Skin, 0.018f); // cheekbone
            f.Ball(V(k * 0.051f, 0.754f, 0.067f), V(0.011f, 0.018f, 0.0095f), Skin, 0.022f, null, true); // hollow cheeks
            f.Ball(V(k * 0.032f, 0.828f, 0.099f), V(0.02f, 0.0125f, 0.0165f), Make.Shade(Skin, 0.6f), 0.014f, null, true); // sockets
            f.Ball(V(k * 0.088f, 0.812f, -0.008f), V(0.012f, 0.03f, 0.02f), Skin, 0.008f, Quaternion.Euler(8f, k * 18f, 0)).Ball(V(k * 0.099f, 0.813f, 0f), V(0.007f, 0.017f, 0.011f), lip, 0.005f, null, true);
        }
        f.Limb(new[] { V(0, 0.843f, 0.093f), V(0, 0.812f, 0.111f), V(0, 0.79f, 0.121f) }, new[] { 0.0085f, 0.0098f, 0.0125f }, Skin, 0.011f); // nose
        for (int k = -1; k <= 1; k += 2) f.Ball(V(k * 0.0125f, 0.786f, 0.108f), V(0.0085f, 0.0075f, 0.0105f), Skin, 0.007f).Ball(V(k * 0.007f, 0.778f, 0.115f), V(0.0038f, 0.004f, 0.0048f), Gore, 0.003f, null, true);
        f.Limb(new[] { V(-0.023f, 0.754f, 0.09f), V(0, 0.759f, 0.1015f), V(0.023f, 0.754f, 0.09f) }, new[] { 0.0045f, 0.0072f, 0.0045f }, lip, 0.007f);
        f.Limb(new[] { V(-0.02f, 0.744f, 0.0885f), V(0, 0.742f, 0.0985f), V(0.02f, 0.744f, 0.0885f) }, new[] { 0.0045f, 0.0078f, 0.0045f }, lip, 0.007f);
        f.Limb(new[] { V(-0.024f, 0.7485f, 0.096f), V(0, 0.7505f, 0.108f), V(0.024f, 0.7485f, 0.096f) }, new[] { 0.0022f, 0.0034f, 0.0022f }, Gore, 0.003f, null, true); // out of breath
        for (int k = -1; k <= 1; k += 2) // lids
            f.Limb(new[] { V(k * 0.015f, 0.8275f, 0.0925f), V(k * 0.031f, 0.838f, 0.0985f), V(k * 0.05f, 0.8265f, 0.0835f) }, new[] { 0.004f, 0.0048f, 0.004f }, pale, 0.005f);
        f.Into(s);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Blob(V(k * 0.032f, 0.8285f, 0.0845f), V(0.0145f, 0.0135f, 0.0135f), new Color(0.92f, 0.92f, 0.9f), null, 12, 8);
            s.Blob(V(k * 0.0315f, 0.8285f, 0.0952f), V(0.0066f, 0.0068f, 0.0036f), Gore, null, 10, 6);
            s.Bend(new[] { V(k * 0.013f, 0.8535f, 0.1035f), V(k * 0.032f, 0.8625f, 0.1f), V(k * 0.055f, 0.853f, 0.082f) }, new[] { 0.0055f, 0.0058f, 0.003f }, Hair, 6);
        }
        for (int i = 0; i < 90; i++) // hair from under the hat
        {
            float a = s.Range(1.35f, 4.93f), r = s.Range(0.92f, 1f);
            var way = V(Mathf.Sin(a), 0, Mathf.Cos(a));
            s.Tuft(V(way.x * 0.088f * r, s.Range(0.8f, 0.86f), way.z * 0.105f * r - 0.012f), way * s.Range(0.008f, 0.022f) + V(0, -0.045f, 0), V(0, -s.Range(0.02f, 0.06f), 0), s.Range(0.006f, 0.012f), s.Vary(Hair, 0.5f));
        }
    }

    /// <summary>Hip to knee.</summary>
    static void Leg(Sculpt s)
    {
        var f = new NightFlesh(0.0105f) { Skin = p => Rumple(p, -0.38f), Rough = 0.009f };
        f.Limb(new[] { V(0, 0.03f, 0), V(0, -0.12f, 0.004f), V(0, -0.4f, 0.012f) }, new[] { 0.088f, 0.09f, 0.066f }, Cloth, 0f);
        f.Ball(V(0, -0.405f, 0.028f), V(0.056f, 0.06f, 0.05f), Make.Shade(Cloth, 1.25f), 0.03f); // worn at the knee
        f.Into(s);
    }

    /// <summary>Knee (origin) to the ground, 47 centimetres below: trousers stuffed into a laced boot.</summary>
    static void Boot(Sculpt s)
    {
        var f = new NightFlesh(0.0105f) { Skin = p => Rumple(p, -0.12f), Rough = 0.009f };
        f.Limb(new[] { V(0, 0.005f, 0), V(0, -0.1f, -0.006f), V(0, -0.2f, -0.002f) }, new[] { 0.065f, 0.068f, 0.066f }, Cloth, 0f);
        f.Into(s);
        var b = new NightFlesh(0.0085f) { Skin = p => 0.0028f * Mathf.Clamp01((p.y + 0.4f) * 8f) * Mathf.Sin(p.y * 120f + p.z * 30f) + 0.0012f * Wave(p.x * 60f, p.y * 60f, p.z * 60f), Rough = 0.005f };
        b.Limb(new[] { V(0, -0.18f, 0), V(0, -0.27f, 0), V(0, -0.38f, 0.002f) }, new[] { 0.064f, 0.055f, 0.053f }, Leather, 0f);
        b.Limb(new[] { V(0, -0.41f, -0.03f), V(0, -0.408f, 0.05f), V(0, -0.418f, 0.125f) }, new[] { 0.046f, 0.045f, 0.042f }, Leather, 0.025f);
        b.Ball(V(0, -0.413f, 0.135f), V(0.05f, 0.036f, 0.053f), Leather, 0.02f);
        b.Limb(new[] { V(0, -0.182f, 0), V(0, -0.196f, 0) }, new[] { 0.069f, 0.069f }, Make.Shade(Leather, 1.7f), 0.004f);
        b.Box(V(0, -0.55f, 0.05f), V(0.3f, 0.1f, 0.4f), 0f, Leather, 0.004f, null, true);
        b.Into(s);
        var sole = new NightFlesh(0.0095f) { Rough = 0f };
        sole.Limb(new[] { V(0, -0.45f, -0.034f), V(0, -0.45f, 0.05f), V(0, -0.45f, 0.137f) }, new[] { 0.05f, 0.046f, 0.054f }, Make.Shade(Leather, 0.6f), 0.01f);
        sole.Box(V(0, -0.34f, 0.05f), V(0.3f, 0.1f, 0.4f), 0f, Leather, 0.003f, null, true).Box(V(0, -0.57f, 0.05f), V(0.3f, 0.1f, 0.4f), 0f, Leather, 0.003f, null, true).Box(V(0, -0.485f, 0.04f), V(0.2f, 0.024f, 0.022f), 0f, Leather, 0.003f, null, true);
        sole.Into(s);
        for (int i = 0; i < 6; i++) // laces
        {
            float t = i / 5f, y = Mathf.Lerp(-0.365f, -0.22f, t), z = 0.057f + (i == 0 ? 0.012f : 0f) + t * 0.004f;
            s.Tube(new[] { V(-0.024f, y, z - 0.008f), V(0, y + 0.008f, z + 0.002f), V(0.024f, y + 0.014f, z - 0.008f) }, new[] { 0.0032f, 0.0032f, 0.0032f }, OldBone, 5);
        }
    }

    /// <summary>
    /// A fist in a glove without fingertips, closed round something `thick` that runs along Z through the origin. `k`: 1 for the right hand,
    /// -1 for the left. `thumb`: where that lies.
    /// </summary>
    static void Fist(Sculpt s, float k, float thick, float cell)
    {
        var f = new NightFlesh(cell) { Skin = p => 0.0007f * Mathf.Sin(p.z * 700f) + 0.0009f * Wave(p.x * 90f, p.y * 90f, p.z * 90f), Rough = 0.002f, Shade = 0.85f };
        float near = thick + 0.0115f;
        f.Limb(new[] { V(k * 0.044f, -0.05f, -0.135f), V(k * 0.04f, -0.026f, -0.085f), V(k * 0.036f, -0.012f, -0.035f) }, new[] { 0.031f, 0.029f, 0.026f }, Glove, 0f);
        f.Ball(V(k * (near + 0.006f), -0.004f, -0.018f), V(0.018f, 0.036f, 0.05f), Glove, 0.02f, Quaternion.Euler(6f, 0, k * 8f)); // the back of the hand
        f.Ball(V(k * 0.012f, 0.022f, -0.06f), V(0.022f, 0.018f, 0.034f), Glove, 0.018f); // the root of the thumb
        for (int i = 0; i < 4; i++)
        {
            float z = 0.03f - i * 0.0218f, r = i == 3 ? 0.0092f : 0.0106f;
            Vector3 On(float a, float off, float ahead = 0f) => V(k * Mathf.Cos(a) * (near + off), Mathf.Sin(a) * (near + off), z + ahead);
            Vector3 a0 = On(-0.1f, 0.007f), a1 = On(-1.05f, 0.005f, 0.003f), a2 = On(-2.0f, 0f, 0.004f), a3 = On(-2.95f, -0.001f, 0.005f), a4 = On(-3.75f, -0.002f, 0.005f);
            f.Cone(a0, a1, r * 1.13f, r * 1.12f, Glove, 0.006f).Cone(a1, a2, r * 1.14f, r * 1.1f, Glove, 0.004f);
            f.Cone(a2, a3, r * 0.95f, r * 0.92f, Skin, 0.003f).Cone(a3, a4, r * 0.92f, r * 0.8f, Skin, 0.004f);
            f.Ball(a0, Vector3.one * r * 1.3f, Glove, 0.006f);
        }
        Vector3 t0 = V(k * 0.004f, near + 0.006f, -0.045f), t1 = V(k * -0.004f, near + 0.004f, -0.004f), t2 = V(k * -0.007f, near, 0.034f);
        f.Cone(V(k * 0.02f, 0.02f, -0.075f), t0, 0.015f, 0.0135f, Glove, 0.012f).Cone(t0, t1, 0.0132f, 0.012f, Glove, 0.004f).Cone(t1, t2, 0.0106f, 0.0092f, Skin, 0.003f);
        f.Into(s);
        s.Blob(t2 + V(k * -0.001f, 0.0078f, 0.0015f), V(0.0058f, 0.0022f, 0.0072f), Make.Shade(Skin, 1.15f), null, 9, 5); // a nail
    }

    /// <summary>The free hand, hanging from the elbow (origin).</summary>
    static void Hand(Sculpt s)
    {
        var f = new NightFlesh(0.0072f) { Rough = 0f };
        f.Limb(new[] { V(0, -0.2f, 0.004f), V(0, -0.27f, 0.006f) }, new[] { 0.03f, 0.026f }, Glove, 0f);
        f.Ball(V(0, -0.305f, 0.01f), V(0.018f, 0.046f, 0.039f), Glove, 0.016f);
        for (int i = 0; i < 4; i++)
        {
            float z = -0.018f + i * 0.0185f, len = i == 0 ? 0.8f : i == 3 ? 0.92f : 1f;
            Vector3 a = V(0.002f, -0.34f, z), b = a + V(0.004f, -0.034f, 0.003f) * len, c = b + V(-0.01f, -0.026f, 0.004f) * len, d = c + V(-0.014f, -0.014f, 0.002f) * len;
            f.Cone(a, b, 0.0105f, 0.0104f, Glove, 0.008f).Cone(b, c, 0.0092f, 0.0088f, Skin, 0.003f).Cone(c, d, 0.0088f, 0.0076f, Skin, 0.003f);
        }
        f.Cone(V(-0.004f, -0.285f, 0.036f), V(-0.012f, -0.325f, 0.055f), 0.0125f, 0.0105f, Glove, 0.01f).Cone(V(-0.012f, -0.325f, 0.055f), V(-0.018f, -0.352f, 0.055f), 0.0095f, 0.0082f, Skin, 0.003f);
        f.Into(s);
    }

    /// <summary>The torch in its owner's fist, pointing along +Z.</summary>
    static void HeldTorch(Sculpt s)
    {
        Torch(s);
        Fist(s, 1f, 0.0245f, 0.0052f);
    }

    /// <summary>The torch by itself, pointing along +Z.</summary>
    static void Torch(Sculpt s)
    {
        var body = new Color(0.16f, 0.16f, 0.17f);
        void Ring(float from, float to, float r0, float r1, Color c) => s.Tube(new[] { V(0, 0, from), V(0, 0, to) }, new[] { r0, r1 }, c, 24);
        Ring(-0.115f, -0.108f, 0.02f, 0.0255f, Steel);
        Ring(-0.108f, -0.08f, 0.0265f, 0.0265f, Steel);
        for (int i = 0; i < 5; i++) Ring(-0.105f + i * 0.0052f, -0.1025f + i * 0.0052f, 0.0278f, 0.0278f, Make.Shade(Steel, 0.7f));
        Ring(-0.08f, 0.115f, 0.0245f, 0.0245f, body);
        for (int i = 0; i < 7; i++) Ring(0.052f + i * 0.0085f, 0.0565f + i * 0.0085f, 0.0265f, 0.0265f, Make.Shade(body, 0.55f));
        Ring(0.112f, 0.122f, 0.028f, 0.028f, Steel);
        s.Tube(new[] { V(0, 0, 0.12f), V(0, 0, 0.14f), V(0, 0, 0.165f), V(0, 0, 0.18f) }, new[] { 0.027f, 0.033f, 0.044f, 0.0465f }, body, 24);
        Ring(0.178f, 0.206f, 0.0485f, 0.0485f, Steel);
        for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9f; s.Box(V(Mathf.Cos(a) * 0.0485f, Mathf.Sin(a) * 0.0485f, 0.192f), V(0.005f, 0.006f, 0.022f), Make.Shade(Steel, 0.8f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg)); }
        Ring(0.2f, 0.2075f, 0.041f, 0.041f, new Color(1f, 0.98f, 0.92f));
        s.Box(V(0, 0.0255f, 0.066f), V(0.014f, 0.007f, 0.034f), Steel).Box(V(0, 0.03f, 0.07f), V(0.009f, 0.006f, 0.013f), body);
    }

    /// <summary>What a hand held out in front wears, from the wrist of a Fist back past the edge of the picture. In white, like the coat.</summary>
    static void HeldSleeve(Sculpt s, float k)
    {
        var way = (V(k * 0.044f, -0.05f, -0.135f) - V(k * 0.15f, -0.24f, -0.56f)).normalized;
        var f = new NightFlesh(0.0085f) { Rough = 0.009f, Skin = p =>
        {
            float along = Vector3.Dot(p, way), fade = Mathf.Clamp01((-0.2f - along) * 14f);
            return fade * (0.0042f * Mathf.Sin(along * 74f + 2.5f * Mathf.Sin(p.x * 26f)) + 0.0034f * Wave(p.x * 30f, p.y * 30f, p.z * 34f));
        } };
        f.Limb(new[] { V(k * 0.048f, -0.057f, -0.15f), V(k * 0.075f, -0.106f, -0.26f), V(k * 0.112f, -0.172f, -0.41f), V(k * 0.15f, -0.24f, -0.56f) }, new[] { 0.044f, 0.055f, 0.066f, 0.082f }, Color.white, 0f);
        f.Limb(new[] { V(k * 0.0505f, -0.0615f, -0.162f), V(k * 0.0625f, -0.083f, -0.21f) }, new[] { 0.0525f, 0.0565f }, Worn, 0.003f); // turned back
        f.Into(s);
        var hem = V(k * 0.0625f, -0.083f, -0.21f) + V(0, 0.054f, 0.01f);
        s.Blob(hem, V(0.0105f, 0.006f, 0.0105f), new Color(0.16f, 0.16f, 0.16f), Quaternion.Euler(-20f, 0, k * 10f), 10, 6);
    }
}
