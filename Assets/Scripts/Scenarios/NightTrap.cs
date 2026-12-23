using UnityEngine;

/// <summary>
/// A trap in Until Sunrise. It lies about loose until the survivor picks it up, then waits where it was set.
/// Bear traps hold the monster and leave it limping; tar slows it for as long as it's wading through.
/// </summary>
public class NightTrap : MonoBehaviour
{
    public enum Kind { Bear, Tar }
    public enum Stage { Loose, Set, Sprung }

    public const float BearReach = 0.85f, TarRadius = 2f;
    const float DryTime = 5f;

    public Kind Type { get; private set; }
    public Stage State { get; private set; }
    public float Reach => Type == Kind.Bear ? BearReach : TarRadius;
    /// <summary>The bot monster spotted this one and will walk around it.</summary>
    public bool Noticed { get; set; }

    UntilSunrise owner;
    Transform jawA, jawB, puddle, marker;
    float age, shut, wet = 1f;
    bool touched;

    static readonly Color Steel = new Color(0.3f, 0.29f, 0.29f), Rust = new Color(0.33f, 0.2f, 0.13f), Pitch = new Color(0.025f, 0.022f, 0.025f);
    static readonly Color FindMe = new Color(1f, 0.85f, 0.45f), Armed = new Color(0.45f, 1f, 0.6f);

    /// <summary>`viewer` is the survivor, the only one who sees the glow around it.</summary>
    public static NightTrap Create(UntilSunrise owner, Vector3 at, Kind kind, Stage stage, int viewer)
    {
        var t = new GameObject(kind + "Trap").AddComponent<NightTrap>();
        t.transform.SetParent(owner.transform, false);
        t.transform.localPosition = new Vector3(at.x, 0f, at.z);
        t.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        t.owner = owner; t.Type = kind; t.State = stage;
        t.Build(viewer);
        return t;
    }

    void Build(int viewer)
    {
        bool set = State == Stage.Set;
        if (Type == Kind.Bear)
        {
            BearModel(transform, out jawA, out jawB);
            shut = set ? 0f : 1f;
            PoseJaws();
        }
        else if (set) BuildPuddle();
        else BucketModel(transform);

        marker = NightActor.Pivot(transform, Vector3.zero, "Marker");
        var c = set ? Armed : FindMe;
        float size = set ? Reach * 2f : 1.5f;
        Make.Glow(PrimitiveType.Cylinder, marker, new Vector3(0, 0.035f, 0), new Vector3(size, 0.004f, size), UI.Alpha(c, set ? 0.16f : 0.22f), "Ring");
        if (!set) Make.Glow(PrimitiveType.Cylinder, marker, new Vector3(0, 0.9f, 0), new Vector3(0.07f, 0.9f, 0.07f), UI.Alpha(c, 0.2f), "Beam");
        foreach (Transform m in marker) m.gameObject.layer = Make.PrivateLayer(viewer);
    }

    /// <summary>Two toothed half rings that hinge on the ground.</summary>
    public static void BearModel(Transform parent, out Transform jawA, out Transform jawB)
    {
        Make.Look(Make.Prim(PrimitiveType.Cylinder, parent, new Vector3(0, 0.03f, 0), new Vector3(0.42f, 0.02f, 0.42f), Rust, "Pan", false), 0.4f, 0.4f);
        Make.Look(Make.Prim(PrimitiveType.Cube, parent, new Vector3(0, 0.02f, 0), new Vector3(1.35f, 0.03f, 0.1f), Steel, "Spring", false), 0.5f, 0.6f);
        jawA = Jaw(parent);
        jawB = Jaw(parent);
    }

    static Transform Jaw(Transform parent)
    {
        var jaw = NightActor.Pivot(parent, new Vector3(0, 0.05f, 0), "Jaw");
        for (int i = 0; i < 3; i++)
        {
            float a = (30f + i * 60f) * Mathf.Deg2Rad;
            var at = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.48f;
            var turn = Quaternion.LookRotation(at);
            Make.Look(Make.Prim(PrimitiveType.Cube, jaw, at, new Vector3(0.56f, 0.04f, 0.06f), Steel, "Bar", false), 0.55f, 0.6f).transform.localRotation = turn;
            Make.Look(Make.Prim(PrimitiveType.Cube, jaw, at + Vector3.up * 0.08f, new Vector3(0.05f, 0.16f, 0.05f), Steel, "Tooth", false), 0.6f, 0.6f).transform.localRotation = turn;
        }
        return jaw;
    }

    void PoseJaws()
    {
        jawA.localRotation = Quaternion.Euler(-82f * shut, 0, 0);
        jawB.localRotation = Quaternion.Euler(0, 180f, 0) * Quaternion.Euler(-82f * shut, 0, 0);
    }

    public static void BucketModel(Transform parent)
    {
        Make.Look(Make.Prim(PrimitiveType.Cylinder, parent, new Vector3(0, 0.24f, 0), new Vector3(0.44f, 0.24f, 0.44f), Rust, "Bucket", false), 0.35f, 0.4f);
        Make.Look(Make.Prim(PrimitiveType.Cylinder, parent, new Vector3(0, 0.46f, 0), new Vector3(0.48f, 0.02f, 0.48f), Steel, "Rim", false), 0.5f, 0.6f);
        Make.Look(Make.Prim(PrimitiveType.Cylinder, parent, new Vector3(0, 0.485f, 0), new Vector3(0.4f, 0.005f, 0.4f), Pitch, "Tar", false), 0.95f);
        Make.Look(Make.Prim(PrimitiveType.Cube, parent, new Vector3(0.18f, 0.3f, 0.12f), new Vector3(0.1f, 0.36f, 0.1f), Pitch, "Drip", false), 0.95f);
    }

    void BuildPuddle()
    {
        puddle = NightActor.Pivot(transform, Vector3.zero, "Puddle");
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f * Mathf.Deg2Rad, off = i == 0 ? 0f : TarRadius * 0.45f, size = i == 0 ? TarRadius * 1.5f : TarRadius * Random.Range(0.8f, 1.1f);
            Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Cylinder, puddle, new Vector3(Mathf.Cos(a) * off, 0.018f + i * 0.001f, Mathf.Sin(a) * off), new Vector3(size, 0.004f, size), Pitch, "Tar", false), 0.95f));
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (Type == Kind.Bear)
        {
            float to = State == Stage.Set ? 0f : 1f;
            if (shut != to) { shut = Mathf.MoveTowards(shut, to, dt / 0.06f); PoseJaws(); }
        }
        else if (puddle != null)
        {
            if (touched) wet -= dt / DryTime;
            float grow = Mathf.Clamp01(age / 0.25f) * Mathf.Clamp01(wet * 5f);
            puddle.localScale = new Vector3(grow, 1f, grow);
            if (wet <= 0f) Destroy(gameObject);
        }
        if (State == Stage.Loose && marker != null) marker.localScale = new Vector3(1f + 0.12f * Mathf.Sin(age * 3f), 1f, 1f + 0.12f * Mathf.Sin(age * 3f));
    }

    /// <summary>Something just stepped here. Returns true the first time.</summary>
    public bool Trigger()
    {
        bool first = !touched;
        touched = true;
        if (Type == Kind.Bear)
        {
            State = Stage.Sprung;
            if (marker != null) Destroy(marker.gameObject);
            Sfx.Play(Sound.Snap);
            Fx.Burst(owner.transform, transform.position + Vector3.up * 0.3f, new Color(1f, 0.8f, 0.45f), 10, 5f, 0.06f, 0.35f, 10f, glow: true);
        }
        return first;
    }

    /// <summary>Wrenched open, clawed to bits or rusted through.</summary>
    public void Break()
    {
        Sfx.Play(Sound.Clash, 0.5f, 1.4f);
        Fx.Burst(owner.transform, transform.position + Vector3.up * 0.2f, Type == Kind.Bear ? Steel : Pitch, 12, 5f, 0.12f, 0.8f, 14f);
        Destroy(gameObject);
    }
}
