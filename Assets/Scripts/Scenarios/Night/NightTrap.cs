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
    Material ring, shaft;
    int viewer;
    float age, shut, wet = 1f, twinkle, bubble;
    bool touched;

    static readonly Color Steel = new Color(0.3f, 0.29f, 0.29f), Pitch = new Color(0.025f, 0.022f, 0.025f);
    static readonly Color FindMe = Color.white, Armed = Color.white;

    /// <summary>`viewer` is the survivor, the only one who sees the glow around it.</summary>
    public static NightTrap Create(UntilSunrise owner, Vector3 at, Kind kind, Stage stage, int viewer)
    {
        var t = new GameObject(kind + "Trap").AddComponent<NightTrap>();
        t.transform.SetParent(owner.transform, false);
        t.transform.localPosition = new Vector3(at.x, 0f, at.z);
        t.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        t.owner = owner; t.Type = kind; t.State = stage; t.viewer = viewer;
        t.Build();
        return t;
    }

    void Build()
    {
        bool set = State == Stage.Set;
        if (Type == Kind.Bear)
        {
            BearModel(transform, out jawA, out jawB);
            NightModels.Add(NightModels.Id.BearChain, transform, Vector3.zero, Color.white, 0.5f, 0.55f);
            shut = set ? 0f : 1f;
            PoseJaws();
        }
        else if (set)
        {
            puddle = NightModels.Add(NightModels.Id.Puddle, transform, Vector3.zero, Color.white, 0.97f).transform;
            Make.NoShadow(puddle.gameObject);
        }
        else BucketModel(transform);

        marker = NightActor.Pivot(transform, Vector3.zero, "Marker");
        var c = set ? Armed : FindMe;
        float size = set ? Reach : 0.75f;
        var onGround = NightModels.Add(NightModels.Id.Ring, marker, new Vector3(0, 0.035f, 0), UI.Alpha(c, set ? 0.4f : 0.5f), look: Looks.Kind.Unlit);
        onGround.transform.localScale = new Vector3(size, 1f, size);
        ring = onGround.GetComponent<Renderer>().material;
        if (!set)
        {
            var up = NightModels.Add(NightModels.Id.Shaft, marker, new Vector3(0, 0.02f, 0), UI.Alpha(c, 0.3f), look: Looks.Kind.Unlit);
            up.transform.localScale = new Vector3(0.7f, 2f, 0.7f);
            shaft = up.GetComponent<Renderer>().material;
        }
        Looks.Glow(marker, new Vector3(0, 0.3f, 0), set ? 1.2f : 1.5f, UI.Alpha(c, set ? 0.16f : 0.3f));
        foreach (Transform m in marker) m.gameObject.layer = Make.PrivateLayer(viewer);
    }

    /// <summary>Two toothed half rings that hinge on the ground.</summary>
    public static void BearModel(Transform parent, out Transform jawA, out Transform jawB)
    {
        NightModels.Add(NightModels.Id.BearBase, parent, Vector3.zero, Color.white, 0.5f, 0.55f);
        jawA = NightModels.Add(NightModels.Id.BearJaw, parent, new Vector3(0, 0.05f, 0), Color.white, 0.6f, 0.6f).transform;
        jawB = NightModels.Add(NightModels.Id.BearJaw, parent, new Vector3(0, 0.05f, 0), Color.white, 0.6f, 0.6f).transform;
    }

    void PoseJaws()
    {
        jawA.localRotation = Quaternion.Euler(-82f * shut, 0, 0);
        jawB.localRotation = Quaternion.Euler(0, 180f, 0) * Quaternion.Euler(-82f * shut, 0, 0);
    }

    public static void BucketModel(Transform parent) => NightModels.Add(NightModels.Id.Bucket, parent, Vector3.zero, Color.white, 0.55f, 0.3f);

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
            puddle.localScale = new Vector3(TarRadius * grow, 1f, TarRadius * grow);
            bubble -= dt * (touched ? 4f : 1f);
            if (bubble <= 0f) { bubble = Random.Range(0.15f, 0.6f); Bubble(); }
            if (wet <= 0f) Destroy(gameObject);
        }
        if (marker == null) return;
        if (State == Stage.Set) { ring.color = UI.Alpha(Armed, 0.32f + 0.12f * Mathf.Sin(age * 2.2f)); return; }
        float beat = 0.5f + 0.5f * Mathf.Sin(age * 3f);
        ring.color = UI.Alpha(FindMe, 0.35f + 0.3f * beat);
        shaft.color = UI.Alpha(FindMe, 0.2f + 0.16f * beat);
        marker.localScale = new Vector3(0.94f + 0.12f * beat, 1f, 0.94f + 0.12f * beat);
        twinkle -= dt;
        if (twinkle > 0f) return;
        twinkle = Random.Range(0.35f, 0.8f); // dust caught in the light
        var at = Random.insideUnitCircle * 0.5f;
        Fx.Ember(owner.transform, transform.position + new Vector3(at.x, 0.1f, at.y), UI.Alpha(FindMe, 0.8f), 0.09f, 1.8f, new Vector3(0, 0.7f, 0), 0f, Make.PrivateLayer(viewer));
    }

    /// <summary>The tar heaves and pops.</summary>
    void Bubble()
    {
        var at = Random.insideUnitCircle * TarRadius * 0.7f;
        var b = FxParticle.Get(FxParticle.Look.GlowBall, owner.transform, transform.position + new Vector3(at.x, 0.01f, at.y), Vector3.one * Random.Range(0.1f, 0.24f), new Color(0.045f, 0.04f, 0.05f));
        b.Swell = true;
        b.Life = b.MaxLife = Random.Range(0.4f, 0.9f);
    }

    /// <summary>Something just stepped here. Returns true the first time.</summary>
    public bool Trigger()
    {
        bool first = !touched;
        touched = true;
        if (Type == Kind.Bear)
        {
            State = Stage.Sprung;
            if (marker != null) { Destroy(marker.gameObject); marker = null; }
            Sfx.Play(Sound.Snap);
            var at = transform.position + Vector3.up * 0.3f;
            Fx.Sparks(owner.transform, at, Color.white, 22, 7f, 0.16f, 0.5f, 12f);
            Fx.Flash(owner.transform, at, Color.white, 6f, 2.5f, 0.18f);
            for (int i = 0; i < 6; i++) Fx.Smoke(owner.transform, at, new Color(0.3f, 0.27f, 0.23f, 0.35f), 0.3f, 1.1f, 0.8f, Quaternion.Euler(0, i * 60f, 0) * new Vector3(2.2f, 0.4f, 0), 3f);
        }
        else if (first)
            for (int i = 0; i < 12; i++) Fx.Burst(owner.transform, transform.position + Vector3.up * 0.1f, Pitch, 1, 4f, 0.13f, 0.7f, 14f);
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
