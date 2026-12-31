using UnityEngine;

/// <summary>
/// The models of Until Sunrise: bear traps, bats, and whatever is alive (that's in NightBodies). Each is built once, from code.
/// Online only a model's number is sent, and the joiner builds the same one.
/// </summary>
public static partial class NightModels
{
    /// <summary>Sent over the network as a byte.</summary>
    public enum Id : byte
    {
        MonsterTorso, MonsterSkull, MonsterJaw, AntlerLeft, AntlerRight, MonsterArm, MonsterForearm, MonsterLeg, ClawLeft, ClawRight,
        Jacket, Sleeve, Gear, Leg, Hand, HeldSleeve, HeldTorch, BearBase, BearJaw, BatBody, BatLeft, BatRight,
        Ring, Shaft, Footprint, Puddle, Bucket,
        MonsterShin, MonsterHoof, Shroud, Boot, Cuff, HeldSleeveLeft, FistLeft, BearChain, DroppedTorch
    }

    const string Prefix = "Night:";
    static readonly Mesh[] meshes = new Mesh[System.Enum.GetValues(typeof(Id)).Length];

    static readonly System.Lazy<Sculpt>[] shaped = Shapes(); // worked out, but not yet handed to Unity
    static System.Threading.Thread worker;

    static readonly Color Void = new Color(0.012f, 0.01f, 0.012f);
    static readonly Color Steel = new Color(0.52f, 0.5f, 0.49f), Rust = new Color(0.36f, 0.2f, 0.12f);

    static System.Lazy<Sculpt>[] Shapes()
    {
        var all = new System.Lazy<Sculpt>[System.Enum.GetValues(typeof(Id)).Length];
        for (int i = 0; i < all.Length; i++) { var id = (Id)i; all[i] = new System.Lazy<Sculpt>(() => Build(id)); }
        return all;
    }

    /// <summary>Shapes them all quietly in the background, while people are still in the living room: it takes a few seconds.</summary>
    public static void Prepare()
    {
        if (worker != null) return;
        worker = new System.Threading.Thread(() => { for (int i = 0; i < shaped.Length; i++) { var _ = shaped[i]?.Value; } })
        {
            IsBackground = true, Name = "Night models", Priority = System.Threading.ThreadPriority.BelowNormal
        };
        worker.Start();
    }

    public static Mesh Get(Id id)
    {
        int i = (int)id;
        if (meshes[i] == null)
        {
            // Not ready yet? Then everybody helps.
            if (shaped[i] != null && !shaped[i].IsValueCreated) System.Threading.Tasks.Parallel.For(0, shaped.Length, k => { var _ = shaped[k]?.Value; });
            meshes[i] = (shaped[i]?.Value ?? Build(id)).Build(Prefix + i);
            shaped[i] = null;
        }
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
            case Id.MonsterShin: Shin(s); break;
            case Id.MonsterHoof: Hoof(s); break;
            case Id.Shroud: Shroud(s); break;
            case Id.ClawLeft: Claw(s, -1f); break;
            case Id.ClawRight: Claw(s, 1f); break;
            case Id.Jacket: Jacket(s); break;
            case Id.Sleeve: Sleeve(s); break;
            case Id.Gear: Gear(s); break;
            case Id.Leg: Leg(s); break;
            case Id.Boot: Boot(s); break;
            case Id.Cuff: Cuff(s); break;
            case Id.Hand: Hand(s); break;
            case Id.HeldSleeve: HeldSleeve(s, 1f); break;
            case Id.HeldSleeveLeft: HeldSleeve(s, -1f); break;
            case Id.FistLeft: Fist(s, -1f, 0.012f, 0.0055f); break;
            case Id.HeldTorch: HeldTorch(s); break;
            case Id.DroppedTorch: Torch(s); break;
            case Id.BearBase: BearBase(s); break;
            case Id.BearJaw: BearJaw(s); break;
            case Id.BearChain: BearChain(s); break;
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

    // ---------------------------------------------------------------- props

    /// <summary>The plate and the springs either side. Lies on the ground at the origin.</summary>
    static void BearBase(Sculpt s)
    {
        s.Tube(new[] { V(0, 0.02f, 0), V(0, 0.045f, 0) }, new[] { 0.2f, 0.17f }, Rust, 14);
        s.Box(V(0, 0.018f, 0), V(1.04f, 0.026f, 0.07f), Steel);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Tube(new[] { V(k * 0.5f, 0.02f, -0.06f), V(k * 0.74f, 0.05f, 0), V(k * 0.5f, 0.02f, 0.06f) }, new[] { 0.022f, 0.026f, 0.022f }, Steel, 6);
            s.Tube(new[] { V(k * 0.5f, 0.03f, -0.07f), V(k * 0.5f, 0.03f, 0.07f) }, new[] { 0.045f, 0.045f }, Rust, 8);
        }
    }

    /// <summary>A length of chain staked to the ground, for a trap that isn't being carried.</summary>
    static void BearChain(Sculpt s)
    {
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
