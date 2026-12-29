using UnityEngine;

/// <summary>
/// The models of Until Sunrise: the monster, the survivor, their hands, bear traps, bats. Each is built once, from code.
/// Online only a model's number is sent, and the joiner builds the same one.
/// </summary>
public static class NightModels
{
    /// <summary>Sent over the network as a byte.</summary>
    public enum Id : byte
    {
        MonsterTorso, MonsterSkull, MonsterJaw, AntlerLeft, AntlerRight, MonsterArm, MonsterForearm, MonsterLeg, ClawLeft, ClawRight,
        Jacket, Sleeve, Gear, Leg, Hand, HeldSleeve, HeldTorch, BearBase, BearJaw, BatBody, BatLeft, BatRight,
        Ring, Shaft, Footprint, Puddle, Bucket
    }

    const string Prefix = "Night:";
    static readonly Mesh[] meshes = new Mesh[System.Enum.GetValues(typeof(Id)).Length];

    static readonly Color Hide = new Color(0.085f, 0.085f, 0.085f), Mane = new Color(0.045f, 0.045f, 0.045f), Bone = new Color(0.74f, 0.74f, 0.71f), OldBone = new Color(0.6f, 0.6f, 0.57f);
    static readonly Color Flesh = new Color(0.07f, 0.07f, 0.07f), Horn = new Color(0.62f, 0.62f, 0.58f), Void = new Color(0.012f, 0.01f, 0.012f);
    static readonly Color Skin = new Color(0.85f, 0.65f, 0.52f), Denim = new Color(0.4f, 0.4f, 0.42f), Leather = new Color(0.14f, 0.14f, 0.14f), Canvas = new Color(0.68f, 0.68f, 0.64f), Dark = new Color(0.1f, 0.1f, 0.115f);
    static readonly Color Steel = new Color(0.52f, 0.5f, 0.49f), Rust = new Color(0.36f, 0.2f, 0.12f);

    public static Mesh Get(Id id)
    {
        int i = (int)id;
        if (meshes[i] == null) meshes[i] = Build(id).Build(Prefix + i);
        return meshes[i];
    }

    /// <summary>Is this mesh one of ours, and which?</summary>
    public static bool TryId(Mesh mesh, out byte id)
    {
        id = 0;
        var name = mesh.name;
        return name.StartsWith(Prefix) && byte.TryParse(name.Substring(Prefix.Length), out id) && id < meshes.Length;
    }

    /// <summary>
    /// `tint` multiplies the model's own colours. The ember glow is the alpha of its material's colour (see NightHide.shader):
    /// it starts at 0.
    /// </summary>
    public static GameObject Add(Id id, Transform parent, Vector3 pos, Color tint, float gloss = 0.2f, float metallic = 0f, Looks.Kind look = Looks.Kind.Hide)
    {
        var go = new GameObject(id.ToString());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh = Get(id);
        go.AddComponent<MeshRenderer>().sharedMaterial = Looks.New(look, look == Looks.Kind.Hide ? UI.Alpha(tint, 0f) : tint);
        return Looks.Solid(look) ? Make.Look(go, gloss, metallic) : Make.NoShadow(go);
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Sculpt Build(Id id)
    {
        var s = new Sculpt(40 + (int)id);
        switch (id)
        {
            case Id.MonsterTorso: Torso(s); break;
            case Id.MonsterSkull: Skull(s); break;
            case Id.MonsterJaw: Jaw(s); break;
            case Id.AntlerLeft: Antler(s, -1f); break;
            case Id.AntlerRight: Antler(s, 1f); break;
            case Id.MonsterArm: UpperArm(s); break;
            case Id.MonsterForearm: Forearm(s); break;
            case Id.MonsterLeg: HoofedLeg(s); break;
            case Id.ClawLeft: Claw(s, -1f); break;
            case Id.ClawRight: Claw(s, 1f); break;
            case Id.Jacket: Jacket(s); break;
            case Id.Sleeve: Sleeve(s); break;
            case Id.Gear: Gear(s); break;
            case Id.Leg: Leg(s); break;
            case Id.Hand: Hand(s); break;
            case Id.HeldSleeve: s.Bend(new[] { V(0.13f, -0.2f, -0.52f), V(0.1f, -0.148f, -0.37f), V(0.075f, -0.1f, -0.24f), V(0.05f, -0.066f, -0.15f), V(0.025f, -0.035f, -0.07f), V(0.02f, -0.03f, -0.05f) }, new[] { 0.1f, 0.086f, 0.09f, 0.071f, 0.068f, 0.062f }, Color.white, 16)
                                    .Tube(new[] { V(0.034f, -0.042f, -0.085f), V(0.022f, -0.032f, -0.045f) }, new[] { 0.07f, 0.069f }, Make.Shade(Color.white, 0.55f), 12); break;
            case Id.HeldTorch: HeldTorch(s); break;
            case Id.BearBase: BearBase(s); break;
            case Id.BearJaw: BearJaw(s); break;
            case Id.BatBody: s.Blob(Vector3.zero, V(0.06f, 0.06f, 0.13f), Void).Blob(V(0, 0.03f, 0.13f), V(0.05f, 0.05f, 0.05f), Void).Spike(V(-0.03f, 0.06f, 0.13f), V(-0.05f, 0.14f, 0.13f), 0.02f, Void).Spike(V(0.03f, 0.06f, 0.13f), V(0.05f, 0.14f, 0.13f), 0.02f, Void); break;
            case Id.BatLeft: Wing(s, -1f); break;
            case Id.BatRight: Wing(s, 1f); break;
            case Id.Ring: Ring(s); break;
            case Id.Shaft: Shaft(s); break;
            case Id.Footprint: Footprint(s); break;
            case Id.Puddle: Puddle(s); break;
            case Id.Bucket: Bucket(s); break;
        }
        return s;
    }

    // ---------------------------------------------------------------- the monster

    /// <summary>From the hips (origin) up to the base of the neck, leaning on whatever turns it. Starved: all ribs and spine.</summary>
    static void Torso(Sculpt s)
    {
        s.Tube(new[] { V(0, -0.12f, 0), V(0, 0f, 0), V(0, 0.16f, 0.02f), V(0, 0.32f, 0.02f), V(0, 0.6f, -0.02f), V(0, 0.82f, -0.04f), V(0, 0.95f, 0.02f), V(0, 1.08f, 0.13f) },
               new[] { 0.12f, 0.2f, 0.13f, 0.14f, 0.2f, 0.27f, 0.17f, 0.085f }, Hide, 12, 0.7f, Vector3.forward);
        s.Blob(V(0, 0.56f, 0.06f), V(0.2f, 0.25f, 0.14f), Flesh);
        for (int i = 0; i < 7; i++) // ribs, sprung wide around a hollow chest
            for (int k = -1; k <= 1; k += 2)
            {
                float y = 0.3f + i * 0.082f, wide = 0.2f + 0.085f * Mathf.Sin((i + 0.6f) / 6.4f * Mathf.PI), drop = 0.1f + i * 0.004f;
                s.Tube(new[] { V(k * 0.02f, y + 0.05f, -0.17f), V(k * wide * 0.75f, y + 0.04f, -0.13f), V(k * wide, y, 0.03f), V(k * wide * 0.78f, y - drop * 0.6f, 0.18f), V(k * 0.035f, y - drop * 0.55f, 0.235f) },
                       new[] { 0.018f, 0.02f, 0.019f, 0.017f, 0.012f }, i % 3 == 1 ? OldBone : Bone, 5);
            }
        s.Tube(new[] { V(0, 0.24f, 0.21f), V(0, 0.5f, 0.245f), V(0, 0.78f, 0.2f) }, new[] { 0.012f, 0.026f, 0.034f }, OldBone, 5);
        for (int i = 0; i < 11; i++) // the spine pushes out through the hide
        {
            float t = i / 10f, y = Mathf.Lerp(0f, 1f, t), z = -0.13f - 0.1f * Mathf.Sin(t * 2.6f), tall = 0.09f + 0.17f * Mathf.Sin(t * Mathf.PI);
            s.Spike(V(0, y, z), V(s.Range(-0.02f, 0.02f), y + tall * 0.75f, z - tall), 0.034f, OldBone, 5, Bone);
        }
        for (int k = -1; k <= 1; k += 2)
        {
            s.Blob(V(k * 0.31f, 0.86f, -0.02f), V(0.15f, 0.13f, 0.16f), Hide);
            s.Tube(new[] { V(k * 0.05f, 0.9f, 0.15f), V(k * 0.2f, 0.95f, 0.13f), V(k * 0.34f, 0.95f, 0.05f) }, new[] { 0.016f, 0.022f, 0.02f }, Bone, 5); // collarbone
        }
        for (int i = 0; i < 74; i++) // a mane over the shoulders and down the back
        {
            float a = s.Range(-1f, 1f), t = s.Range(0f, 1f);
            var root = V(a * Mathf.Lerp(0.16f, 0.42f, t), Mathf.Lerp(1.04f, 0.8f, t * t) - 0.05f * Mathf.Abs(a), -0.1f - 0.1f * (1f - Mathf.Abs(a)) + s.Range(-0.03f, 0.1f) * Mathf.Abs(a));
            var along = V(a * 0.22f, s.Range(-0.1f, 0.12f), -0.14f - 0.12f * (1f - Mathf.Abs(a))) * s.Range(0.8f, 1.5f);
            s.Tuft(root, along, V(0, -s.Range(0.1f, 0.26f), 0), s.Range(0.028f, 0.05f), s.Vary(Mane, 0.35f));
        }
        for (int i = 0; i < 26; i++) // rags of old hide around the hips
        {
            float a = i * Mathf.PI * 2f / 26f + s.Range(-0.1f, 0.1f);
            s.Tuft(V(Mathf.Cos(a) * 0.17f, 0.02f, Mathf.Sin(a) * 0.12f), V(Mathf.Cos(a) * 0.06f, -s.Range(0.1f, 0.2f), Mathf.Sin(a) * 0.06f), V(0, -s.Range(0.12f, 0.3f), 0), 0.045f, s.Vary(Mane, 0.4f));
        }
    }

    /// <summary>A long deer's skull looking along +Z, turned at the back of the head.</summary>
    static void Skull(Sculpt s)
    {
        s.Tube(new[] { V(0, 0.09f, -0.2f), V(0, 0.1f, -0.16f), V(0, 0.115f, -0.05f), V(0, 0.1f, 0.06f), V(0, 0.06f, 0.15f), V(0, 0.015f, 0.28f), V(0, -0.03f, 0.42f), V(0, -0.055f, 0.51f), V(0, -0.06f, 0.535f) },
               new[] { 0.03f, 0.1f, 0.142f, 0.135f, 0.092f, 0.066f, 0.054f, 0.038f, 0.022f }, Bone, 14, 0.92f, Vector3.up, Make.Shade(OldBone, 1.1f));
        for (int k = -1; k <= 1; k += 2)
        {
            s.Blob(V(k * 0.1f, 0.095f, 0.07f), V(0.05f, 0.054f, 0.062f), Void); // sockets
            s.Tube(new[] { V(k * 0.125f, 0.03f, -0.05f), V(k * 0.15f, 0.03f, 0.06f), V(k * 0.1f, 0.015f, 0.17f), V(k * 0.06f, 0.0f, 0.24f) }, new[] { 0.02f, 0.02f, 0.018f, 0.01f }, Bone, 5); // cheekbone
            s.Tube(new[] { V(k * 0.055f, 0.16f, 0.13f), V(k * 0.12f, 0.17f, 0.07f), V(k * 0.145f, 0.12f, 0.0f) }, new[] { 0.012f, 0.024f, 0.014f }, Bone, 5); // brow
            s.Blob(V(k * 0.013f, 0.004f, 0.455f), V(0.008f, 0.013f, 0.05f), Void, Quaternion.Euler(18f, 0, 0)); // nostrils
            for (int i = 0; i < 8; i++)
            {
                float z = 0.2f + i * 0.042f, y = -0.03f - i * 0.0075f, wide = Mathf.Lerp(0.055f, 0.03f, i / 7f);
                s.Spike(V(k * wide, y, z), V(k * wide * 1.05f, y - (i == 6 ? 0.1f : s.Range(0.035f, 0.055f)), z + 0.006f), 0.012f, OldBone, 4, Bone);
            }
            for (int i = 0; i < 9; i++) // what's left of its ruff
                s.Tuft(V(k * s.Range(0.02f, 0.12f), s.Range(-0.05f, 0.1f), -0.15f), V(k * s.Range(0.02f, 0.12f), s.Range(-0.12f, 0.02f), -s.Range(0.08f, 0.16f)), V(0, -s.Range(0.08f, 0.2f), 0), 0.035f, s.Vary(Mane, 0.35f));
        }
        s.Tube(new[] { V(0, 0.2f, 0.1f), V(0.012f, 0.17f, 0.17f), V(-0.008f, 0.11f, 0.24f) }, new[] { 0f, 0.006f, 0f }, Void, 4); // a crack across the brow
    }

    /// <summary>Hinged at the origin, under the ears.</summary>
    static void Jaw(Sculpt s)
    {
        for (int k = -1; k <= 1; k += 2)
        {
            s.Tube(new[] { V(k * 0.1f, 0.05f, -0.02f), V(k * 0.095f, -0.03f, 0.03f), V(k * 0.06f, -0.055f, 0.2f), V(k * 0.028f, -0.06f, 0.4f), V(0, -0.055f, 0.47f) }, new[] { 0.018f, 0.032f, 0.024f, 0.018f, 0.012f }, OldBone, 6);
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                var root = V(k * Mathf.Lerp(0.056f, 0.02f, t), -0.045f, Mathf.Lerp(0.18f, 0.44f, t));
                s.Spike(root, root + V(0, i == 5 ? 0.085f : s.Range(0.03f, 0.05f), 0.004f), 0.011f, OldBone, 4, Bone);
            }
        }
    }

    static void Antler(Sculpt s, float k)
    {
        Vector3 P(float x, float y, float z) => new Vector3(x * k, y, z);
        s.Tube(new[] { P(0, -0.03f, 0), P(0.06f, 0.1f, -0.06f), P(0.2f, 0.24f, -0.14f), P(0.36f, 0.42f, -0.12f), P(0.43f, 0.62f, -0.02f), P(0.4f, 0.8f, 0.1f) }, new[] { 0.04f, 0.032f, 0.028f, 0.024f, 0.018f, 0f }, Horn, 7, 1f, default, Bone);
        void Tine(Vector3 from, Vector3 bend, Vector3 to, float r) => s.Tube(new[] { from, bend, to }, new[] { r, r * 0.75f, 0f }, Horn, 5, 1f, default, Bone);
        Tine(P(0.03f, 0.05f, -0.03f), P(0.08f, 0.1f, 0.1f), P(0.07f, 0.24f, 0.2f), 0.021f);
        Tine(P(0.18f, 0.22f, -0.13f), P(0.17f, 0.36f, -0.08f), P(0.21f, 0.52f, -0.02f), 0.02f);
        Tine(P(0.33f, 0.38f, -0.13f), P(0.3f, 0.54f, -0.16f), P(0.29f, 0.7f, -0.13f), 0.019f);
        Tine(P(0.39f, 0.5f, -0.08f), P(0.5f, 0.58f, -0.12f), P(0.57f, 0.72f, -0.08f), 0.016f);
        Tine(P(0.42f, 0.66f, 0.01f), P(0.35f, 0.72f, -0.03f), P(0.31f, 0.86f, -0.03f), 0.013f);
        Tine(P(0.19f, 0.44f, -0.05f), P(0.14f, 0.48f, 0.0f), P(0.12f, 0.56f, 0.04f), 0.01f);
        for (int i = 0; i < 7; i++) // torn velvet and moss
        {
            float t = s.Range(0.15f, 0.95f);
            var at = Vector3.Lerp(P(0.1f, 0.15f, -0.09f), P(0.4f, 0.5f, -0.1f), t);
            s.Tuft(at, V(0, -0.05f, 0), V(0, -s.Range(0.06f, 0.2f), 0), 0.012f, s.Vary(new Color(0.12f, 0.13f, 0.08f), 0.4f));
        }
    }

    static void UpperArm(Sculpt s)
    {
        s.Tube(new[] { V(0, 0.06f, 0), V(0, -0.06f, 0), V(0, -0.22f, 0.01f), V(0, -0.46f, 0), V(0, -0.64f, 0), V(0, -0.71f, 0) }, new[] { 0.06f, 0.098f, 0.085f, 0.052f, 0.056f, 0.04f }, Hide, 8);
        s.Spike(V(0, -0.67f, -0.03f), V(0, -0.72f, -0.18f), 0.035f, OldBone, 5, Bone);
        for (int i = 0; i < 16; i++)
        {
            float a = s.Range(0f, 6.28f), y = s.Range(-0.5f, -0.02f);
            s.Tuft(V(Mathf.Cos(a) * 0.07f, y, Mathf.Sin(a) * 0.07f), V(Mathf.Cos(a) * 0.06f, -0.08f, Mathf.Sin(a) * 0.06f - 0.03f), V(0, -s.Range(0.06f, 0.16f), 0), 0.03f, s.Vary(Mane, 0.35f));
        }
    }

    /// <summary>From the elbow down to four hooked talons.</summary>
    static void Forearm(Sculpt s)
    {
        s.Tube(new[] { V(0, 0.02f, 0), V(0, -0.14f, 0), V(0, -0.4f, 0), V(0, -0.6f, 0.01f), V(0, -0.68f, 0.02f) }, new[] { 0.045f, 0.062f, 0.042f, 0.032f, 0.05f }, Flesh, 8, 0.85f, Vector3.forward, Hide);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * 0.036f, len = i == 0 || i == 3 ? 0.85f : 1f;
            Vector3 knuckle = V(x, -0.7f, 0.03f), joint = V(x * 2f, -0.7f - 0.15f * len, 0.075f), tip = V(x * 2.5f, -0.7f - 0.4f * len, -0.005f);
            s.Tube(new[] { knuckle, joint }, new[] { 0.02f, 0.017f }, Hide, 5);
            s.Tube(new[] { joint, Vector3.Lerp(joint, tip, 0.45f) + V(0, 0, 0.03f), tip }, new[] { 0.018f, 0.014f, 0f }, Horn, 5, 1f, default, Bone);
        }
        s.Tube(new[] { V(0.04f, -0.62f, 0.03f), V(0.1f, -0.7f, 0.1f), V(0.09f, -0.84f, 0.12f) }, new[] { 0.02f, 0.016f, 0f }, Horn, 5, 1f, default, Bone);
        for (int i = 0; i < 9; i++) s.Tuft(V(s.Range(-0.04f, 0.04f), s.Range(-0.3f, -0.02f), -0.04f), V(0, -0.07f, -0.07f), V(0, -s.Range(0.06f, 0.14f), 0), 0.024f, s.Vary(Mane, 0.35f));
    }

    /// <summary>Bent backwards like a deer's, from the hip down to a cloven hoof 1.15 metres below.</summary>
    static void HoofedLeg(Sculpt s)
    {
        s.Tube(new[] { V(0, 0.08f, 0), V(0, -0.06f, 0.02f), V(0, -0.24f, 0.09f), V(0, -0.42f, 0.17f), V(0, -0.5f, 0.17f), V(0, -0.62f, 0.05f), V(0, -0.76f, -0.09f), V(0, -0.86f, -0.08f), V(0, -1.02f, 0.0f) },
               new[] { 0.09f, 0.145f, 0.125f, 0.075f, 0.07f, 0.052f, 0.05f, 0.036f, 0.038f }, Hide, 9);
        s.Spike(V(0, -0.74f, -0.1f), V(0, -0.68f, -0.22f), 0.03f, OldBone, 5, Bone);
        for (int k = -1; k <= 1; k += 2) s.Tube(new[] { V(k * 0.025f, -1.0f, 0.0f), V(k * 0.036f, -1.08f, 0.05f), V(k * 0.034f, -1.145f, 0.13f) }, new[] { 0.034f, 0.045f, 0.018f }, Horn, 6);
        for (int i = 0; i < 22; i++)
        {
            float a = s.Range(0f, 6.28f), y = s.Range(-0.4f, 0f);
            s.Tuft(V(Mathf.Cos(a) * 0.11f, y, Mathf.Sin(a) * 0.11f + 0.08f * -y * 2f), V(Mathf.Cos(a) * 0.05f, -0.09f, Mathf.Sin(a) * 0.05f - 0.03f), V(0, -s.Range(0.06f, 0.16f), 0), 0.034f, s.Vary(Mane, 0.35f));
        }
        for (int i = 0; i < 8; i++) { float a = i * 0.785f; s.Tuft(V(Mathf.Cos(a) * 0.035f, -0.97f, Mathf.Sin(a) * 0.035f), V(Mathf.Cos(a) * 0.03f, -0.04f, Mathf.Sin(a) * 0.03f), V(0, -0.05f, 0), 0.02f, s.Vary(Mane, 0.3f)); }
    }

    /// <summary>The monster's own arm as it sees it: a wasted forearm, big knuckles and long hooked claws.</summary>
    static void Claw(Sculpt s, float k)
    {
        s.Tube(new[] { V(k * 0.12f, -0.2f, -0.42f), V(k * 0.075f, -0.09f, -0.2f), V(k * 0.02f, -0.015f, 0.04f), V(k * -0.02f, 0.01f, 0.18f), V(k * -0.045f, 0.012f, 0.26f), V(k * -0.055f, 0.01f, 0.33f) },
               new[] { 0.075f, 0.066f, 0.043f, 0.034f, 0.055f, 0.05f }, Hide, 10, 0.72f, Vector3.up, Flesh);
        s.Tube(new[] { V(k * 0.07f, -0.05f, -0.2f), V(k * 0.02f, 0.018f, 0.02f), V(k * -0.02f, 0.04f, 0.2f) }, new[] { 0.004f, 0.012f, 0.006f }, OldBone, 5); // bone showing through
        for (int i = 0; i < 5; i++)
        {
            bool thumb = i == 4;
            float spread = (i - 1.5f) * k;
            float len = thumb ? 0.7f : i == 1 || i == 2 ? 1f : 0.88f;
            var root = thumb ? V(k * -0.1f, -0.01f, 0.24f) : V(k * -0.055f + spread * 0.027f, 0.018f, 0.335f);
            var way = thumb ? V(k * -0.09f, -0.01f, 0.09f) : V(spread * 0.03f, 0.028f, 0.105f) * len;
            Vector3 mid = root + way, bend = mid + V(way.x * 0.8f, -0.012f, 0.085f * len), tip = bend + V(way.x * 0.35f, -0.085f, 0.085f * len);
            s.Blob(root, Vector3.one * 0.021f, Make.Shade(Flesh, 0.8f), null, 7, 5);
            s.Tube(new[] { root, mid, bend }, new[] { 0.017f, 0.0165f, 0.012f }, Hide, 6, 1f, default, Flesh);
            s.Blob(mid, Vector3.one * 0.018f, Make.Shade(Flesh, 0.8f), null, 7, 5);
            s.Tube(new[] { bend - way * 0.12f, Vector3.Lerp(bend, tip, 0.45f) + V(0, 0.016f, 0.01f), tip }, new[] { 0.0125f, 0.0105f, 0f }, Horn, 6, 1f, default, Bone);
        }
        for (int i = 0; i < 16; i++)
        {
            float t = s.Range(0f, 1f);
            var at = Vector3.Lerp(V(k * 0.12f, -0.17f, -0.42f), V(k * 0.02f, 0.0f, 0.02f), t);
            s.Tuft(at + V(s.Range(-0.05f, 0.05f), 0.02f, 0), V(k * s.Range(0f, 0.05f), 0.015f, -0.06f), V(0, -s.Range(0.03f, 0.08f), -0.05f), 0.016f, s.Vary(Mane, 0.4f));
        }
    }

    // ---------------------------------------------------------------- the survivor

    /// <summary>From the waist up, in white: it's tinted the player's colour.</summary>
    static void Jacket(Sculpt s)
    {
        var shade = new Color(0.62f, 0.62f, 0.62f);
        s.Tube(new[] { V(0, -0.1f, 0), V(0, -0.06f, 0), V(0, 0.08f, 0), V(0, 0.3f, 0.01f), V(0, 0.46f, 0), V(0, 0.56f, 0), V(0, 0.62f, 0) }, new[] { 0.19f, 0.215f, 0.2f, 0.235f, 0.25f, 0.17f, 0.09f }, Color.white, 14, 0.68f, Vector3.forward);
        s.Tube(new[] { V(0, -0.11f, 0), V(0, -0.05f, 0) }, new[] { 0.214f, 0.218f }, shade, 14, 0.69f, Vector3.forward);
        s.Tube(new[] { V(0, -0.05f, 0.148f), V(0, 0.2f, 0.158f), V(0, 0.46f, 0.165f) }, new[] { 0.012f, 0.012f, 0.012f }, shade, 4); // zip
        for (int i = 0; i < 11; i++) // the hood, thrown back
        {
            float a = Mathf.Lerp(-0.6f, Mathf.PI + 0.6f, i / 10f), b = Mathf.Lerp(-0.6f, Mathf.PI + 0.6f, (i + 1) / 10f);
            if (i < 10) s.Tube(new[] { V(Mathf.Cos(a) * 0.13f, 0.6f, -Mathf.Sin(a) * 0.12f), V(Mathf.Cos(b) * 0.13f, 0.6f, -Mathf.Sin(b) * 0.12f) }, new[] { 0.052f, 0.052f }, shade, 6);
        }
        for (int k = -1; k <= 1; k += 2) s.Box(V(k * 0.1f, 0.03f, 0.145f), V(0.12f, 0.12f, 0.02f), shade, Quaternion.Euler(0, k * 14f, 0));
    }

    static void Sleeve(Sculpt s)
    {
        s.Tube(new[] { V(0, 0.03f, 0), V(0, -0.04f, 0), V(0, -0.24f, 0), V(0, -0.3f, 0.01f), V(0, -0.5f, 0.01f) }, new[] { 0.05f, 0.082f, 0.066f, 0.066f, 0.055f }, Color.white, 9);
        s.Tube(new[] { V(0, -0.47f, 0.01f), V(0, -0.52f, 0.01f) }, new[] { 0.06f, 0.06f }, new Color(0.55f, 0.55f, 0.55f), 9);
    }

    /// <summary>Everything above the waist that isn't the jacket: head, backpack, straps. Same origin as the jacket.</summary>
    static void Gear(Sculpt s)
    {
        var hair = new Color(0.13f, 0.08f, 0.05f);
        s.Tube(new[] { V(0, 0.56f, 0), V(0, 0.7f, 0.01f) }, new[] { 0.06f, 0.056f }, Skin, 8);
        s.Blob(V(0, 0.81f, 0.015f), V(0.115f, 0.145f, 0.13f), Skin, null, 14, 10);
        s.Blob(V(0, 0.8f, 0.145f), V(0.018f, 0.03f, 0.026f), Skin);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Blob(V(k * 0.045f, 0.83f, 0.125f), V(0.02f, 0.014f, 0.014f), new Color(0.9f, 0.9f, 0.88f));
            s.Blob(V(k * 0.045f, 0.83f, 0.136f), V(0.009f, 0.01f, 0.008f), Dark);
            s.Box(V(k * 0.045f, 0.858f, 0.132f), V(0.05f, 0.012f, 0.02f), hair, Quaternion.Euler(0, 0, k * -12f));
            s.Blob(V(k * 0.115f, 0.8f, 0.01f), V(0.02f, 0.032f, 0.022f), Skin);
            s.Tube(new[] { V(k * 0.12f, 0.55f, -0.12f), V(k * 0.135f, 0.56f, 0.02f), V(k * 0.14f, 0.42f, 0.17f), V(k * 0.15f, 0.16f, 0.13f), V(k * 0.16f, 0.1f, -0.1f) }, new[] { 0.024f, 0.024f, 0.024f, 0.022f, 0.02f }, Leather, 5, 0.4f, Vector3.right); // straps
        }
        var wool = new Color(0.55f, 0.55f, 0.55f); // a knitted hat
        s.Tube(new[] { V(0, 0.86f, -0.005f), V(0, 0.905f, -0.005f) }, new[] { 0.135f, 0.137f }, Make.Shade(wool, 0.75f), 14);
        s.Tube(new[] { V(0, 0.9f, -0.005f), V(0, 0.95f, -0.01f), V(0, 0.99f, -0.018f), V(0, 1.005f, -0.02f) }, new[] { 0.128f, 0.112f, 0.066f, 0.02f }, wool, 14);
        s.Tube(new[] { V(0, 0.84f, -0.06f), V(0, 0.7f, -0.06f) }, new[] { 0.112f, 0.085f }, hair, 10);
        s.Box(V(0, 0.31f, -0.25f), V(0.32f, 0.4f, 0.2f), Canvas, Quaternion.Euler(-4f, 0, 0), 0.86f);
        s.Box(V(0, 0.44f, -0.27f), V(0.33f, 0.14f, 0.24f), Make.Shade(Canvas, 0.8f), Quaternion.Euler(-10f, 0, 0), 0.9f);
        s.Box(V(0, 0.22f, -0.37f), V(0.2f, 0.16f, 0.06f), Make.Shade(Canvas, 0.85f));
        s.Tube(new[] { V(-0.24f, 0.55f, -0.27f), V(0.24f, 0.55f, -0.27f) }, new[] { 0.075f, 0.075f }, new Color(0.32f, 0.17f, 0.12f), 10); // bedroll
        for (int k = -1; k <= 1; k += 2) s.Tube(new[] { V(k * 0.13f, 0.55f, -0.27f), V(k * 0.16f, 0.55f, -0.27f) }, new[] { 0.079f, 0.079f }, Leather, 10);
        s.Tube(new[] { V(0, -0.1f, 0), V(0, -0.145f, 0) }, new[] { 0.192f, 0.192f }, Leather, 14, 0.7f, Vector3.forward);
    }

    static void Leg(Sculpt s)
    {
        s.Tube(new[] { V(0, 0.06f, 0), V(0, -0.05f, 0), V(0, -0.36f, 0.01f), V(0, -0.44f, 0.015f), V(0, -0.7f, 0) }, new[] { 0.08f, 0.108f, 0.08f, 0.078f, 0.066f }, Denim, 10);
        s.Tube(new[] { V(0, -0.62f, 0), V(0, -0.82f, 0) }, new[] { 0.078f, 0.07f }, Leather, 10);
        s.Tube(new[] { V(0, -0.83f, -0.075f), V(0, -0.82f, 0.02f), V(0, -0.835f, 0.12f), V(0, -0.845f, 0.18f) }, new[] { 0.05f, 0.062f, 0.055f, 0.03f }, Leather, 8, 0.85f, Vector3.up);
        s.Box(V(0, -0.872f, 0.045f), V(0.115f, 0.026f, 0.27f), Dark);
    }

    static void Hand(Sculpt s)
    {
        s.Blob(V(0, -0.57f, 0.01f), V(0.034f, 0.055f, 0.045f), Skin, null, 8, 6);
        for (int i = 0; i < 4; i++) s.Tube(new[] { V(0.012f, -0.6f, -0.02f + i * 0.02f), V(0.0f, -0.645f, -0.02f + i * 0.02f), V(-0.02f, -0.65f, -0.015f + i * 0.018f) }, new[] { 0.011f, 0.0105f, 0.009f }, Skin, 5);
    }

    /// <summary>The torch in its owner's fist, pointing along +Z.</summary>
    static void HeldTorch(Sculpt s)
    {
        var body = new Color(0.13f, 0.13f, 0.145f);
        s.Tube(new[] { V(0, 0.018f, -0.11f), V(0, 0.018f, 0.12f), V(0, 0.018f, 0.135f), V(0, 0.018f, 0.17f), V(0, 0.018f, 0.21f) }, new[] { 0.026f, 0.026f, 0.029f, 0.044f, 0.046f }, body, 16);
        s.Tube(new[] { V(0, 0.018f, 0.205f), V(0, 0.018f, 0.218f) }, new[] { 0.049f, 0.049f }, Steel, 16);
        s.Tube(new[] { V(0, 0.018f, 0.2f), V(0, 0.018f, 0.2185f) }, new[] { 0.04f, 0.04f }, new Color(1f, 0.97f, 0.85f), 16);
        for (int i = 0; i < 5; i++) s.Tube(new[] { V(0, 0.018f, 0.055f + i * 0.013f), V(0, 0.018f, 0.061f + i * 0.013f) }, new[] { 0.0285f, 0.0285f }, Make.Shade(body, 0.6f), 16);
        s.Box(V(0, 0.047f, 0.09f), V(0.012f, 0.008f, 0.026f), new Color(0.6f, 0.12f, 0.08f));
        s.Blob(V(0.022f, -0.006f, -0.025f), V(0.036f, 0.036f, 0.056f), Skin, Quaternion.Euler(0, -8f, 20f), 10, 7); // the back of the hand
        for (int i = 0; i < 4; i++) // fingers wrapped round it
        {
            float z = 0.034f - i * 0.0235f, r = i == 3 ? 0.88f : 1f;
            s.Bend(new[] { V(0.036f, -0.006f, z - 0.004f), V(0.043f, 0.022f, z), V(0.027f, 0.05f, z + 0.003f), V(-0.004f, 0.056f, z + 0.004f), V(-0.03f, 0.036f, z + 0.002f) }, new[] { 0.0125f * r, 0.0138f * r, 0.013f * r, 0.0125f * r, 0.0085f * r }, Make.Shade(Skin, 0.94f + 0.06f * (i % 2)), 9);
        }
        s.Bend(new[] { V(0.0f, -0.018f, -0.055f), V(-0.03f, -0.008f, -0.02f), V(-0.037f, 0.012f, 0.012f), V(-0.031f, 0.026f, 0.042f) }, new[] { 0.018f, 0.016f, 0.0135f, 0.0095f }, Skin, 9);
    }

    // ---------------------------------------------------------------- props

    /// <summary>The plate, the springs either side and a length of chain. Lies on the ground at the origin.</summary>
    static void BearBase(Sculpt s)
    {
        s.Tube(new[] { V(0, 0.02f, 0), V(0, 0.045f, 0) }, new[] { 0.2f, 0.17f }, Rust, 14);
        s.Box(V(0, 0.018f, 0), V(1.04f, 0.026f, 0.07f), Steel);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Tube(new[] { V(k * 0.5f, 0.02f, -0.06f), V(k * 0.74f, 0.05f, 0), V(k * 0.5f, 0.02f, 0.06f) }, new[] { 0.022f, 0.026f, 0.022f }, Steel, 6);
            s.Tube(new[] { V(k * 0.5f, 0.03f, -0.07f), V(k * 0.5f, 0.03f, 0.07f) }, new[] { 0.045f, 0.045f }, Rust, 8);
        }
        var at = V(0.76f, 0.02f, 0);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.32f;
            var next = at + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.062f;
            s.Tube(new[] { at, Vector3.Lerp(at, next, 0.5f) + V(0, i % 2 * 0.012f, 0), next }, new[] { 0.01f, 0.02f, 0.01f }, i % 2 == 0 ? Rust : Steel, 5);
            at = next;
        }
        s.Spike(at + V(0, 0.09f, 0), at + V(0, -0.02f, 0), 0.02f, Steel);
    }

    /// <summary>One toothed half ring, open flat on +Z and hinged along X.</summary>
    static void BearJaw(Sculpt s)
    {
        const int n = 12;
        var path = new Vector3[n + 1];
        var thick = new float[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float a = i * Mathf.PI / n;
            path[i] = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.5f;
            thick[i] = 0.026f;
        }
        s.Tube(path, thick, Steel, 6);
        for (int i = 1; i < n; i++)
        {
            float a = i * Mathf.PI / n;
            var out_ = V(Mathf.Cos(a), 0, Mathf.Sin(a));
            s.Spike(out_ * 0.5f, out_ * 0.455f + V(0, i % 2 == 0 ? 0.17f : 0.13f, 0), 0.028f, Steel, 4, new Color(0.85f, 0.83f, 0.8f));
        }
    }

    /// <summary>A soft ring on the ground, 1 metre in radius. For the unlit look, like the next two.</summary>
    static void Ring(Sculpt s)
    {
        float[] radius = { 0.3f, 0.82f, 0.93f, 1f }, alpha = { 0f, 0.2f, 1f, 0f };
        const int n = 48;
        for (int i = 0; i < n; i++)
            for (int k = 0; k < 3; k++)
            {
                float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                Vector3 P(float t, int r) => V(Mathf.Cos(t), 0, Mathf.Sin(t)) * radius[r];
                Color C(int r) => new Color(1f, 1f, 1f, alpha[r]);
                s.Fan(P(a, k), P(b, k), P(b, k + 1), C(k), C(k), C(k + 1), Vector3.up).Fan(P(a, k), P(b, k + 1), P(a, k + 1), C(k), C(k + 1), C(k + 1), Vector3.up);
            }
    }

    /// <summary>A shaft of light standing on the ground, 1 metre tall, fading upwards.</summary>
    static void Shaft(Sculpt s)
    {
        Color full = Color.white, none = new Color(1f, 1f, 1f, 0f);
        for (int i = 0; i < 4; i++)
        {
            var side = Quaternion.Euler(0, i * 45f, 0) * Vector3.right * 0.5f;
            var out_ = Vector3.Cross(side, Vector3.up);
            for (int k = -1; k <= 1; k += 2) s.Fan(Vector3.zero, side * k, V(0, 1f, 0), full, none, none, out_).Fan(side * k, side * k * 0.6f + V(0, 1f, 0), V(0, 1f, 0), none, none, none, out_);
        }
    }

    /// <summary>A boot's sole and heel, 1 metre long, pointing along +Z.</summary>
    static void Footprint(Sculpt s)
    {
        void Pad(float z, float wide, float deep)
        {
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                Vector3 P(int j, float r) => V(Mathf.Cos(j * Mathf.PI * 2f / n) * wide * r, 0, z + Mathf.Sin(j * Mathf.PI * 2f / n) * deep * r);
                Color full = Color.white, none = new Color(1f, 1f, 1f, 0f);
                s.Fan(V(0, 0, z), P(i, 0.72f), P(i + 1, 0.72f), full, full, full, Vector3.up);
                s.Fan(P(i, 0.72f), P(i, 1.2f), P(i + 1, 1.2f), full, none, none, Vector3.up).Fan(P(i, 0.72f), P(i + 1, 1.2f), P(i + 1, 0.72f), full, none, full, Vector3.up);
            }
        }
        Pad(0.16f, 0.2f, 0.3f);
        Pad(-0.34f, 0.15f, 0.15f);
    }

    /// <summary>A spill 1 metre in radius, with a thick rounded edge.</summary>
    static void Puddle(Sculpt s)
    {
        const int n = 40;
        float Reach(int i) { float a = i * Mathf.PI * 2f / n; return 0.9f + 0.07f * Mathf.Sin(a * 3f + 1f) + 0.055f * Mathf.Sin(a * 5f) + 0.035f * Mathf.Sin(a * 9f + 2f); }
        Vector3 P(int i, float r, float y) { float a = i * Mathf.PI * 2f / n; return V(Mathf.Cos(a) * Reach(i) * r, y, Mathf.Sin(a) * Reach(i) * r); }
        for (int i = 0; i < n; i++)
        {
            s.Fan(V(0, 0.022f, 0), P(i, 0.96f, 0.022f), P(i + 1, 0.96f, 0.022f), Void, Void, Void, Vector3.up);
            s.Face(P(i, 0.96f, 0.022f), P(i + 1, 0.96f, 0.022f), P(i + 1, 1f, 0.002f), P(i, 1f, 0.002f), P(i, 1f, 1f), Void);
        }
    }

    static void Bucket(Sculpt s)
    {
        s.Tube(new[] { V(0, 0.01f, 0), V(0, 0.03f, 0), V(0, 0.44f, 0) }, new[] { 0.16f, 0.17f, 0.22f }, Rust, 16);
        foreach (float y in new[] { 0.1f, 0.34f }) s.Tube(new[] { V(0, y, 0), V(0, y + 0.025f, 0) }, new[] { 0.19f + y * 0.09f, 0.19f + y * 0.09f }, Steel, 16);
        s.Tube(new[] { V(0, 0.43f, 0), V(0, 0.47f, 0) }, new[] { 0.235f, 0.235f }, Steel, 16).Tube(new[] { V(0, 0.45f, 0), V(0, 0.476f, 0) }, new[] { 0.205f, 0.205f }, Void, 16);
        for (int i = 0; i < 6; i++) // it has boiled over
        {
            float a = i * 1.1f + 0.3f, low = s.Range(0.08f, 0.3f);
            Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
            s.Tube(new[] { d * 0.2f + V(0, 0.48f, 0), d * 0.245f + V(0, 0.45f, 0), d * 0.225f + V(0, low + 0.06f, 0), d * 0.215f + V(0, low, 0) }, new[] { 0.03f, 0.034f, 0.026f, 0.03f }, Void, 6);
        }
        var arc = new Vector3[9];
        for (int i = 0; i < 9; i++) arc[i] = V(Mathf.Cos(i * Mathf.PI / 8f) * 0.23f, 0.44f + Mathf.Sin(i * Mathf.PI / 8f) * 0.16f, Mathf.Sin(i * Mathf.PI / 8f) * 0.2f);
        s.Tube(arc, new[] { 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f }, Steel, 5);
    }

    static void Wing(Sculpt s, float k)
    {
        Vector3 shoulder = V(0, 0, 0.05f), wrist = V(k * 0.2f, 0.05f, 0.1f), tip = V(k * 0.5f, 0, -0.02f);
        var back = new[] { V(k * 0.02f, 0, -0.1f), V(k * 0.16f, 0, -0.13f), V(k * 0.32f, 0, -0.13f), tip };
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 3; i++)
            {
                s.Face(i == 0 ? shoulder : wrist, back[i], Vector3.Lerp(back[i], back[i + 1], 0.5f) + V(0, 0, 0.045f), back[i + 1], V(0, side, 0), Void);
                if (i == 0) s.Face(shoulder, back[1], wrist, wrist, V(0, side, 0), Void);
            }
    }
}
