using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First-person body shared by the survivor and the monster of Until Sunrise: looking, walking, falling.
/// Input comes from Controls.Fps (mouse/keyboard, gamepad, bot, or the online joiner).
/// Each body is drawn for the rival only, and each pair of hands for its owner only.
/// </summary>
public abstract class NightActor : MonoBehaviour
{
    protected const float Gravity = 22f, MaxPitch = 80f;

    public int Index { get; private set; }
    public Vector3 Feet => transform.position + Vector3.down;
    public Vector3 Eye => cam.transform.position;
    public Vector3 Forward => transform.forward;
    /// <summary>Metres per second along the ground.</summary>
    public Vector3 Planar { get; protected set; }

    protected UntilSunrise owner;
    protected Camera cam;
    protected CharacterController cc;
    protected Transform rig, hands;
    protected float pitch, vy, stride;
    protected bool grounded = true;

    protected int OwnLayer => Make.PrivateLayer(Index);
    protected int RivalLayer => Make.PrivateLayer(1 - Index);

    protected void Setup(UntilSunrise o, int index, float height, float eye, float fov)
    {
        owner = o; Index = index;
        cc = gameObject.AddComponent<CharacterController>();
        cc.radius = 0.42f;
        cc.height = height;
        cc.center = new Vector3(0, height / 2f - 1f, 0); // feet are one metre below the origin
        cam = Make.Cam(transform, "Eyes", Graveyard.NightSky);
        cam.gameObject.AddComponent<PlayerView>().Player = index;
        cam.transform.localPosition = new Vector3(0, eye - 1f, 0);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.1f;
        cam.cullingMask = ~(1 << RivalLayer);
        rig = Pivot(transform, Vector3.down, "Rig");
        hands = Pivot(cam.transform, Vector3.zero, "Hands");
    }

    /// <summary>Call once the models are built.</summary>
    protected void SortLayers()
    {
        foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = RivalLayer;
        foreach (var r in hands.GetComponentsInChildren<Renderer>(true)) { r.gameObject.layer = OwnLayer; Make.NoShadow(r.gameObject); }
    }

    public static Transform Pivot(Transform parent, Vector3 pos, string name = "Pivot")
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    protected static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 size, Color c, Vector3 euler = default, float gloss = 0.15f)
    {
        var go = Make.Look(Make.Prim(type, parent, pos, size, c, "Part", false), gloss);
        go.transform.localRotation = Quaternion.Euler(euler);
        return go;
    }

    public void SetBackground(Color c) => cam.backgroundColor = c;
    public void Shake(float amount) => Fx.Shake(cam, amount);

    /// <summary>Degrees clockwise from straight ahead to a point.</summary>
    public float AngleTo(Vector3 point)
    {
        var to = point - transform.position; to.y = 0f;
        return to.sqrMagnitude > 0.001f ? Vector3.SignedAngle(transform.forward, to, Vector3.up) : 0f;
    }

    protected void Look(FpsInput input)
    {
        transform.Rotate(0f, input.Look.x, 0f);
        pitch = Mathf.Clamp(pitch + input.Look.y, -MaxPitch, MaxPitch);
    }

    protected Vector3 Wish(FpsInput input) => Vector3.ClampMagnitude(transform.right * input.Move.x + transform.forward * input.Move.y, 1f);

    protected void Step(Vector3 planar, float dt)
    {
        Planar = planar;
        if (grounded && vy < 0f) vy = -2f; // stick to the ground
        else vy -= Gravity * dt;
        cc.Move((planar + Vector3.up * vy) * dt);
        bool now = cc.isGrounded;
        if (now && !grounded && vy < -4f) Sfx.Play(Sound.Land, 0.35f);
        grounded = now;
    }
}

/// <summary>Runs, sneaks, and sets the traps found lying about. Three hits and it's over.</summary>
public class Survivor : NightActor
{
    public const int MaxHearts = 3, MaxTraps = 3;
    public const float RunSpeed = 5.4f;
    const float SneakSpeed = 2.4f, SetSpeed = 2.2f, JumpSpeed = 6.2f, SetTime = 0.45f, RushTime = 1.8f, RushBoost = 1.4f, SafeTime = 1.4f;
    const float StandEye = 1.7f, SneakEye = 0.95f, StepLength = 1.15f;

    public int Hearts { get; private set; } = MaxHearts;
    public bool Alive => Hearts > 0;
    public readonly List<NightTrap.Kind> Carried = new List<NightTrap.Kind>();
    public bool Sneaking { get; private set; }
    public bool LightOn => torch.enabled;
    /// <summary>Making noise and leaving tracks.</summary>
    public bool Running => !Sneaking && Planar.magnitude > 2.6f;
    /// <summary>0..1 while setting a trap, otherwise 0.</summary>
    public float Setting { get; private set; }
    /// <summary>Wants to set a trap, but another one is too close.</summary>
    public bool Crowded { get; private set; }
    public float HurtFlash { get; private set; }
    public float HurtAngle { get; private set; }
    /// <summary>The burst of speed after being hit.</summary>
    public float Rush { get; private set; }

    Light torch;
    Transform upper, legL, legR, armL, armR, heldBear, heldTar;
    float duck, safe, deathT, trackDue, dip;
    bool trackLeft, lightHeld, mustRelease;

    public void Init(UntilSunrise o, int index)
    {
        Setup(o, index, 1.9f, StandEye, 74f);
        cam.GetComponent<PostFx>().Set(0.9f, 0.8f, 0.55f, 0.95f, 0.3f);
        torch = Make.Spot(cam.transform, new Vector3(0.25f, -0.18f, 0.35f), new Color(1f, 0.95f, 0.82f), 40f, 60f, 1.25f);
        torch.cullingMask &= ~(1 << OwnLayer); // not our own hands
        BuildBody(Make.PlayerColors[index]);
        BuildHands(Make.PlayerColors[index]);
        SortLayers();
        ShowHeld();
    }

    void BuildBody(Color c)
    {
        var denim = new Color(0.17f, 0.2f, 0.3f);
        var skin = new Color(0.85f, 0.68f, 0.55f);
        legL = Pivot(rig, new Vector3(-0.13f, 0.88f, 0));
        legR = Pivot(rig, new Vector3(0.13f, 0.88f, 0));
        foreach (var leg in new[] { legL, legR })
        {
            Part(PrimitiveType.Capsule, leg, new Vector3(0, -0.42f, 0), new Vector3(0.2f, 0.44f, 0.22f), denim);
            Part(PrimitiveType.Cube, leg, new Vector3(0, -0.83f, 0.05f), new Vector3(0.17f, 0.1f, 0.32f), new Color(0.12f, 0.1f, 0.09f));
        }
        upper = Pivot(rig, new Vector3(0, 0.88f, 0));
        Part(PrimitiveType.Capsule, upper, new Vector3(0, 0.3f, 0), new Vector3(0.52f, 0.36f, 0.34f), c);
        Part(PrimitiveType.Cube, upper, new Vector3(0, 0.36f, -0.2f), new Vector3(0.36f, 0.42f, 0.18f), Make.Shade(c, 0.5f)); // backpack
        Part(PrimitiveType.Sphere, upper, new Vector3(0, 0.8f, 0), new Vector3(0.28f, 0.32f, 0.3f), skin);
        Part(PrimitiveType.Sphere, upper, new Vector3(0, 0.86f, -0.03f), new Vector3(0.31f, 0.27f, 0.32f), new Color(0.2f, 0.13f, 0.09f));
        armL = Pivot(upper, new Vector3(-0.3f, 0.52f, 0));
        armR = Pivot(upper, new Vector3(0.3f, 0.52f, 0));
        Part(PrimitiveType.Capsule, armL, new Vector3(0, -0.26f, 0), new Vector3(0.14f, 0.3f, 0.14f), Make.Shade(c, 0.85f));
        Part(PrimitiveType.Capsule, armR, new Vector3(0, -0.26f, 0), new Vector3(0.14f, 0.3f, 0.14f), Make.Shade(c, 0.85f));
        armR.localRotation = Quaternion.Euler(-75f, 0, 0); // holds up the flashlight
        Part(PrimitiveType.Cylinder, armR, new Vector3(0, -0.62f, 0.02f), new Vector3(0.08f, 0.13f, 0.08f), new Color(0.15f, 0.15f, 0.17f), gloss: 0.6f);
        torchGlow = Make.Glow(PrimitiveType.Sphere, armR, new Vector3(0, -0.76f, 0.02f), Vector3.one * 0.13f, new Color(1f, 0.96f, 0.85f), "TorchGlow");
    }

    GameObject torchGlow;

    void BuildHands(Color c)
    {
        var right = Pivot(hands, new Vector3(0.27f, -0.27f, 0.5f));
        Part(PrimitiveType.Cylinder, right, new Vector3(0, 0.02f, 0.06f), new Vector3(0.06f, 0.13f, 0.06f), new Color(0.16f, 0.16f, 0.19f), new Vector3(86f, -5f, 0), 0.6f);
        Part(PrimitiveType.Cylinder, right, new Vector3(-0.01f, 0.03f, 0.2f), new Vector3(0.09f, 0.03f, 0.09f), new Color(0.2f, 0.2f, 0.23f), new Vector3(86f, -5f, 0), 0.6f);
        Part(PrimitiveType.Sphere, right, new Vector3(0, 0, 0), new Vector3(0.11f, 0.1f, 0.14f), new Color(0.85f, 0.68f, 0.55f));
        Part(PrimitiveType.Capsule, right, new Vector3(0.05f, -0.07f, -0.19f), new Vector3(0.12f, 0.18f, 0.12f), Make.Shade(c, 0.8f), new Vector3(70f, -14f, 0));

        heldBear = Pivot(hands, new Vector3(-0.3f, -0.3f, 0.62f));
        NightTrap.BearModel(heldBear, out var jawA, out var jawB);
        jawA.localRotation = Quaternion.Euler(-70f, 0, 0);
        jawB.localRotation = Quaternion.Euler(0, 180f, 0) * Quaternion.Euler(-70f, 0, 0);
        heldBear.localScale = Vector3.one * 0.3f;
        heldBear.localRotation = Quaternion.Euler(-20f, 25f, 8f);
        heldTar = Pivot(hands, new Vector3(-0.3f, -0.42f, 0.62f));
        NightTrap.BucketModel(heldTar);
        heldTar.localScale = Vector3.one * 0.42f;
    }

    void ShowHeld()
    {
        heldBear.gameObject.SetActive(Carried.Count > 0 && Carried[0] == NightTrap.Kind.Bear);
        heldTar.gameObject.SetActive(Carried.Count > 0 && Carried[0] == NightTrap.Kind.Tar);
    }

    /// <summary>Pick up a trap. False if both hands (and the backpack) are full.</summary>
    public bool Take(NightTrap.Kind kind)
    {
        if (!Alive || Carried.Count >= MaxTraps) return false;
        Carried.Add(kind);
        ShowHeld();
        return true;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        HurtFlash = Mathf.Max(0f, HurtFlash - dt * 1.1f);
        Rush = Mathf.Max(0f, Rush - dt / RushTime);
        safe -= dt;
        if (!Alive) { Fall(dt); return; }

        var input = owner.IsPlaying ? Controls.Fps(Index) : default(FpsInput);
        Look(input);
        if (input.Reload && !lightHeld) { torch.enabled = !torch.enabled; torchGlow.SetActive(torch.enabled); Sfx.Play(Sound.Click, 0.5f); }
        lightHeld = input.Reload;

        Sneaking = input.Crouch && grounded;
        duck = Mathf.MoveTowards(duck, input.Crouch ? 1f : 0f, dt / 0.18f);
        SetTrap(input.Fire, dt);

        float speed = Setting > 0f ? SetSpeed : Sneaking ? SneakSpeed : RunSpeed * Mathf.Lerp(1f, RushBoost, Mathf.Clamp01(Rush * 3f));
        var planar = Vector3.MoveTowards(Planar, Wish(input) * speed, (grounded ? 60f : 16f) * dt);
        if (input.Jump && grounded && duck < 0.5f)
        {
            vy = JumpSpeed;
            grounded = false;
            Sfx.Play(Sound.Jump, 0.25f, 0.7f);
        }
        Step(planar, dt);
        LeaveTracks(dt);
        Pose(input, dt);
    }

    void SetTrap(bool held, float dt)
    {
        if (!held) mustRelease = false;
        bool ready = held && !mustRelease && Carried.Count > 0 && grounded && Feet.y < 0.2f;
        Crowded = ready && !owner.RoomForTrap(Feet, Carried[0]);
        if (!ready || Crowded) { Setting = 0f; return; }
        Setting += dt / SetTime;
        if (Setting < 1f) return;
        owner.PlaceTrap(Carried[0], Feet);
        Carried.RemoveAt(0);
        ShowHeld();
        Setting = 0f;
        mustRelease = true;
    }

    void LeaveTracks(float dt)
    {
        if (!Running || !grounded) return;
        trackDue -= Planar.magnitude * dt;
        if (trackDue > 0f) return;
        trackDue = StepLength;
        trackLeft = !trackLeft;
        owner.Track(Feet + Vector3.Cross(Vector3.up, Planar.normalized) * (trackLeft ? -0.16f : 0.16f), Planar);
    }

    void Pose(FpsInput input, float dt)
    {
        float speed01 = grounded ? Mathf.Clamp01(Planar.magnitude / RunSpeed) : 0f;
        stride += dt * 11f * speed01;
        dip = Mathf.Lerp(dip, Setting > 0f ? 0.45f : 0f, 1f - Mathf.Exp(-12f * dt)); // stoop to set a trap
        float bob = Mathf.Sin(stride) * 0.045f * speed01;
        cam.transform.localPosition = new Vector3(0, Mathf.Lerp(StandEye, SneakEye, duck) - 1f + bob - dip, 0);
        cam.transform.localRotation = Quaternion.Euler(-pitch + dip * 30f, 0, -input.Move.x * 0.8f);
        hands.localPosition = new Vector3(Mathf.Cos(stride * 0.5f) * 0.014f * speed01, bob * 0.35f - (Setting > 0f ? Mathf.Sin(Setting * Mathf.PI) * 0.06f : 0f), 0);

        float swing = Mathf.Sin(stride) * 38f * speed01;
        legL.localRotation = Quaternion.Euler(swing - duck * 55f, 0, 0);
        legR.localRotation = Quaternion.Euler(-swing - duck * 55f, 0, 0);
        armL.localRotation = Quaternion.Euler(-swing - 10f, 0, 0);
        upper.localRotation = Quaternion.Euler(8f * speed01 + duck * 38f + dip * 60f, 0, 0);
        rig.localPosition = new Vector3(0, -1f - duck * 0.36f, 0);
    }

    /// <summary>Clawed from `from`. Returns whether it landed: there's a moment of grace after each hit.</summary>
    public bool Hurt(Vector3 from)
    {
        if (!Alive || safe > 0f) return false;
        Hearts--;
        safe = SafeTime;
        Rush = 1f;
        HurtFlash = 1f;
        HurtAngle = AngleTo(from);
        Shake(0.7f);
        var away = transform.position - from; away.y = 0f;
        Fx.Burst(owner.transform, transform.position + Vector3.up * 0.3f, new Color(0.5f, 0.03f, 0.03f), Alive ? 14 : 26, 5f, 0.1f, 0.7f, 14f, bias: away.normalized);
        Fx.Stain(owner.transform, Feet + Vector3.up * 0.02f, new Color(0.25f, 0.02f, 0.02f), Alive ? 0.5f : 1.1f, 30f);
        Sfx.Play(Sound.Hit, 0.9f);
        Sfx.Play(Alive ? Sound.Hurt : Sound.PlayerDie, 0.9f);
        return true;
    }

    /// <summary>Drop to the ground; the flashlight rolls away, still on.</summary>
    void Fall(float dt)
    {
        deathT = Mathf.Min(1f, deathT + dt * 2.2f);
        float e = 1f - (1f - deathT) * (1f - deathT);
        rig.localRotation = Quaternion.Euler(-88f * e, 0, 0);
        cam.transform.localPosition = Vector3.Lerp(new Vector3(0, StandEye - 1f, 0), new Vector3(0, -0.72f, 0), e);
        cam.transform.localRotation = Quaternion.Euler(Mathf.Lerp(-pitch, -12f, e), 0, 28f * e);
        hands.localScale = Vector3.zero;
        Setting = 0f;
    }
}

/// <summary>
/// A horned thing in a deer's skull. Faster than the survivor in a straight line, follows glowing tracks,
/// and pounces clean over traps, but every trap it steps in slows it down.
/// </summary>
public class NightMonster : NightActor
{
    const float BaseSpeed = 5.9f, LateSpeed = 6.4f, PounceSpeed = 13.5f, PounceLift = 5f, PounceEvery = 7f;
    const float ClawEvery = 1.05f, ClawDelay = 0.16f, HoldTime = 2f, LimpTime = 4f, ImmuneTime = 1.8f, TarLinger = 0.9f;
    const float LimpFactor = 0.5f, TarFactor = 0.42f, HitFactor = 0.25f, MissFactor = 0.7f, EyeHeight = 2.05f;

    public bool Burnt { get; private set; }
    /// <summary>1..0 while a bear trap holds it still.</summary>
    public float Held => Mathf.Clamp01(held / HoldTime);
    public bool Hobbled => held > 0f || limp > 0f || tar > 0f;
    /// <summary>1..0 while it's slowed by a trap (not counting being held).</summary>
    public float Slowed => Mathf.Max(Mathf.Clamp01(limp / LimpTime), Mathf.Clamp01(tar / TarLinger));
    public bool Pouncing { get; private set; }
    public float PounceCharge => 1f - Mathf.Clamp01(pounceWait / PounceEvery);
    public bool CanPounce => pounceWait <= 0f && !Hobbled && grounded;
    public bool CanClaw => clawWait <= 0f && !Pouncing;
    public float HitMark { get; private set; }
    /// <summary>Traps only catch it with its feet on the ground.</summary>
    public bool Snareable => grounded && !Pouncing && held <= 0f && immune <= 0f;
    public bool OnGround => grounded && !Pouncing;

    Transform torso, head, legL, legR, armL, armR, clawL, clawR;
    Light aura;
    NightTrap trap;
    float held, limp, tar, immune, pounceWait = 2f, clawWait, clawT = 9f, recover, recoverFactor = 1f, burn, growlWait = 4f, shudder;
    bool clawLeft, clawDue;
    Vector3 pounceDir;

    public void Init(UntilSunrise o, int index)
    {
        Setup(o, index, 2.3f, EyeHeight, 82f);
        cam.GetComponent<PostFx>().Set(1.1f, 0.7f, 0.6f, 1.15f, 0.35f);
        var eyes = Color.Lerp(Make.PlayerColors[index], Color.white, 0.25f);
        BuildBody(eyes);
        BuildHands();
        SortLayers();
        // It sees by its own faint glow, which also gives it away.
        aura = Make.Lamp(transform, new Vector3(0, 1.1f, 0.5f), Color.Lerp(new Color(1f, 0.18f, 0.1f), eyes, 0.35f), 13f, 1.25f);
    }

    static readonly Color Hide = new Color(0.1f, 0.085f, 0.08f), Bone = new Color(0.78f, 0.73f, 0.62f), Flesh = new Color(0.27f, 0.12f, 0.1f), Horn = new Color(0.3f, 0.26f, 0.22f);

    void BuildBody(Color eyes)
    {
        legL = Pivot(rig, new Vector3(-0.2f, 1.15f, 0));
        legR = Pivot(rig, new Vector3(0.2f, 1.15f, 0));
        foreach (var leg in new[] { legL, legR }) // bent backwards like a deer's
        {
            Part(PrimitiveType.Capsule, leg, new Vector3(0, -0.28f, 0.08f), new Vector3(0.22f, 0.36f, 0.26f), Hide, new Vector3(-22f, 0, 0));
            Part(PrimitiveType.Capsule, leg, new Vector3(0, -0.72f, 0.04f), new Vector3(0.12f, 0.3f, 0.13f), Hide, new Vector3(28f, 0, 0));
            Part(PrimitiveType.Cube, leg, new Vector3(0, -1.08f, 0f), new Vector3(0.17f, 0.14f, 0.26f), Bone);
        }

        torso = Pivot(rig, new Vector3(0, 1.15f, 0));
        Part(PrimitiveType.Capsule, torso, new Vector3(0, 0.12f, 0), new Vector3(0.36f, 0.3f, 0.28f), Hide);
        Part(PrimitiveType.Sphere, torso, new Vector3(0, 0.55f, 0.02f), new Vector3(0.68f, 0.74f, 0.52f), Hide);
        for (int i = 0; i < 4; i++) // ribs showing through
            Part(PrimitiveType.Cube, torso, new Vector3(0, 0.32f + i * 0.13f, 0.25f - Mathf.Abs(i - 1.5f) * 0.02f), new Vector3(0.4f - i * 0.02f, 0.035f, 0.06f), Bone);
        for (int i = 0; i < 5; i++) // spines down the back
            Part(PrimitiveType.Cube, torso, new Vector3(0, 0.05f + i * 0.2f, -0.24f), new Vector3(0.05f, 0.09f, 0.26f), Bone, new Vector3(35f, 0, 0));
        for (int s = -1; s <= 1; s += 2) // shaggy shoulders
            Part(PrimitiveType.Sphere, torso, new Vector3(s * 0.34f, 0.84f, -0.02f), new Vector3(0.36f, 0.3f, 0.38f), Hide);

        head = Pivot(torso, new Vector3(0, 1.02f, 0.2f));
        Part(PrimitiveType.Sphere, head, new Vector3(0, 0.08f, 0), new Vector3(0.28f, 0.3f, 0.34f), Bone);
        Part(PrimitiveType.Cube, head, new Vector3(0, -0.02f, 0.26f), new Vector3(0.15f, 0.14f, 0.34f), Bone, new Vector3(12f, 0, 0)); // snout
        Part(PrimitiveType.Cube, head, new Vector3(0, -0.13f, 0.2f), new Vector3(0.12f, 0.05f, 0.32f), Make.Shade(Bone, 0.7f), new Vector3(24f, 0, 0)); // jaw
        for (int s = -1; s <= 1; s += 2)
        {
            Part(PrimitiveType.Sphere, head, new Vector3(s * 0.09f, 0.08f, 0.14f), Vector3.one * 0.11f, new Color(0.03f, 0.02f, 0.02f)); // sockets
            Make.Glow(PrimitiveType.Sphere, head, new Vector3(s * 0.095f, 0.08f, 0.185f), Vector3.one * 0.06f, eyes, "Eye");
            Make.Glow(PrimitiveType.Sphere, head, new Vector3(s * 0.095f, 0.08f, 0.19f), Vector3.one * 0.2f, UI.Alpha(eyes, 0.16f), "EyeHalo");
            var antler = Pivot(head, new Vector3(s * 0.1f, 0.2f, -0.02f), "Antler");
            antler.localRotation = Quaternion.Euler(-14f, 0, s * -38f);
            Part(PrimitiveType.Cube, antler, new Vector3(0, 0.22f, 0), new Vector3(0.045f, 0.46f, 0.045f), Bone);
            Part(PrimitiveType.Cube, antler, new Vector3(s * -0.09f, 0.55f, 0.02f), new Vector3(0.04f, 0.36f, 0.04f), Bone, new Vector3(0, 0, s * 30f));
            Part(PrimitiveType.Cube, antler, new Vector3(0, 0.28f, 0.11f), new Vector3(0.035f, 0.05f, 0.24f), Bone, new Vector3(-35f, 0, 0));
            Part(PrimitiveType.Cube, antler, new Vector3(s * 0.08f, 0.44f, 0), new Vector3(0.2f, 0.035f, 0.035f), Bone, new Vector3(0, 0, s * 40f));
        }

        armL = Pivot(torso, new Vector3(-0.42f, 0.84f, 0.04f));
        armR = Pivot(torso, new Vector3(0.42f, 0.84f, 0.04f));
        foreach (var arm in new[] { armL, armR })
        {
            Part(PrimitiveType.Capsule, arm, new Vector3(0, -0.34f, 0), new Vector3(0.15f, 0.38f, 0.16f), Hide);
            var fore = Pivot(arm, new Vector3(0, -0.68f, 0));
            fore.localRotation = Quaternion.Euler(-38f, 0, 0);
            Part(PrimitiveType.Capsule, fore, new Vector3(0, -0.32f, 0), new Vector3(0.12f, 0.36f, 0.13f), Flesh);
            for (int i = -1; i <= 1; i++)
                Part(PrimitiveType.Cube, fore, new Vector3(i * 0.055f, -0.82f, 0.05f), new Vector3(0.025f, 0.34f, 0.035f), Bone, new Vector3(-16f, 0, i * 8f), 0.5f);
        }
    }

    void BuildHands()
    {
        clawL = Pivot(hands, new Vector3(-0.42f, -0.42f, 0.35f));
        clawR = Pivot(hands, new Vector3(0.42f, -0.42f, 0.35f));
        for (int s = -1; s <= 1; s += 2)
        {
            var arm = s < 0 ? clawL : clawR;
            Part(PrimitiveType.Capsule, arm, new Vector3(0, 0, 0), new Vector3(0.09f, 0.24f, 0.1f), Hide, new Vector3(80f, s * -14f, 0));
            Part(PrimitiveType.Sphere, arm, new Vector3(s * -0.055f, 0.02f, 0.25f), new Vector3(0.14f, 0.07f, 0.15f), Hide);
            for (int i = 0; i < 4; i++) // bony fingers, each hooking down into a claw
            {
                var finger = Pivot(arm, new Vector3(s * -0.055f + (i - 1.5f) * 0.036f, 0.035f, 0.31f), "Finger");
                finger.localRotation = Quaternion.Euler(-8f, (i - 1.5f) * 9f, 0);
                Part(PrimitiveType.Cube, finger, new Vector3(0, 0, 0.045f), new Vector3(0.02f, 0.024f, 0.11f), Hide);
                Part(PrimitiveType.Cube, finger, new Vector3(0, -0.008f, 0.135f), new Vector3(0.013f, 0.017f, 0.1f), Horn, new Vector3(16f, 0, 0), 0.6f);
                Part(PrimitiveType.Cube, finger, new Vector3(0, -0.042f, 0.21f), new Vector3(0.007f, 0.01f, 0.08f), Horn, new Vector3(38f, 0, 0), 0.6f);
            }
        }
    }

    // ---------------------------------------------------------------- traps

    public void Snare(NightTrap by)
    {
        trap = by;
        held = HoldTime;
        shudder = 1f;
        Planar = Vector3.zero;
        Shake(0.8f);
        Sfx.Play(Sound.Growl, 0.9f, 1.3f);
    }

    /// <summary>Called every frame it stands in tar.</summary>
    public void Tar()
    {
        if (tar <= 0f) Sfx.Play(Sound.Splash, 0.6f, 0.45f);
        tar = TarLinger;
    }

    // ---------------------------------------------------------------- hunting

    void Update()
    {
        float dt = Time.deltaTime;
        HitMark -= dt;
        shudder = Mathf.Max(0f, shudder - dt * 1.5f);
        if (Burnt) { Smoulder(dt); return; }

        var input = owner.IsPlaying ? Controls.Fps(Index) : default(FpsInput);
        Look(input);
        limp = Mathf.Max(0f, limp - dt);
        tar = Mathf.Max(0f, tar - dt);
        immune -= dt;
        pounceWait -= dt;
        clawWait -= dt;
        recover -= dt;
        if (held > 0f)
        {
            held -= dt;
            if (held <= 0f) BreakFree();
        }

        // Leap: flat out in one direction until it lands.
        if (input.Jump && CanPounce)
        {
            pounceDir = Wish(input);
            pounceDir = pounceDir.sqrMagnitude > 0.1f ? pounceDir.normalized : transform.forward;
            Pouncing = true;
            grounded = false;
            vy = PounceLift;
            pounceWait = PounceEvery;
            Sfx.Play(Sound.Growl, 0.8f);
        }

        Vector3 planar;
        if (Pouncing) planar = pounceDir * PounceSpeed;
        else
        {
            float speed = Mathf.Lerp(BaseSpeed, LateSpeed, owner.Night) * Mathf.Min(limp > 0f ? LimpFactor : 1f, tar > 0f ? TarFactor : 1f, recover > 0f ? recoverFactor : 1f);
            planar = held > 0f ? Vector3.zero : Vector3.MoveTowards(Planar, Wish(input) * speed, 45f * dt);
        }
        Step(planar, dt);
        if (Pouncing && grounded)
        {
            Pouncing = false;
            Planar = Vector3.ClampMagnitude(Planar, BaseSpeed);
            Shake(0.25f);
            Fx.Burst(owner.transform, Feet, new Color(0.2f, 0.17f, 0.13f), 10, 4f, 0.12f, 0.5f, 12f);
        }

        // Claws: a short wind-up, then whatever is in reach.
        clawT += dt;
        if (input.Fire && CanClaw) { clawWait = ClawEvery; clawT = 0f; clawDue = true; clawLeft = !clawLeft; Sfx.Play(Sound.Dash, 0.5f, 1.4f); }
        if (clawDue && clawT >= ClawDelay)
        {
            clawDue = false;
            bool hit = owner.Claw();
            recover = hit ? 1.4f : 0.45f;
            recoverFactor = hit ? HitFactor : MissFactor;
            if (hit) { HitMark = 0.3f; Shake(0.3f); }
        }

        growlWait -= dt;
        if (growlWait <= 0f && owner.IsPlaying) { growlWait = Random.Range(5f, 10f); Sfx.Play(Sound.Growl, 0.25f, Random.Range(0.7f, 0.9f)); }
        Pose(input, dt);
    }

    void BreakFree()
    {
        limp = LimpTime;
        immune = ImmuneTime;
        if (trap != null) trap.Break();
        trap = null;
    }

    void Pose(FpsInput input, float dt)
    {
        float speed01 = OnGround ? Mathf.Clamp01(Planar.magnitude / BaseSpeed) : 0f;
        stride += dt * 9.5f * speed01;
        float bob = Mathf.Sin(stride) * 0.07f * speed01, limpDip = limp > 0f ? Mathf.Max(0f, Mathf.Sin(stride * 0.5f)) * 0.14f * speed01 : 0f;
        float jerk = held > 0f ? Mathf.Sin(Time.time * 38f) : 0f; // straining against the trap
        cam.transform.localPosition = new Vector3(0, EyeHeight - 1f + bob - limpDip, 0);
        cam.transform.localRotation = Quaternion.Euler(-pitch + shudder * 5f, 0, -input.Move.x * 1.2f + jerk * 0.8f);

        // Hands in view: prowling, or one of them raking across.
        float rake = clawT < 0.42f ? Mathf.Sin(Mathf.Clamp01(clawT / 0.42f) * Mathf.PI) : 0f;
        PoseClaw(clawL, -1f, clawLeft ? rake : 0f, Mathf.Sin(stride * 0.5f) * speed01, jerk);
        PoseClaw(clawR, 1f, clawLeft ? 0f : rake, -Mathf.Sin(stride * 0.5f) * speed01, -jerk);

        // The body the survivor sees.
        float swing = Mathf.Sin(stride) * 40f * speed01;
        bool air = Pouncing;
        legL.localRotation = Quaternion.Euler(air ? 50f : swing, 0, 0);
        legR.localRotation = Quaternion.Euler(air ? 35f : -swing, 0, 0);
        torso.localRotation = Quaternion.Euler(air ? 55f : 24f + 8f * speed01, jerk * 9f, Mathf.Sin(stride) * 5f * speed01);
        head.localRotation = Quaternion.Euler((air ? -45f : -20f) - pitch * 0.4f, Mathf.Sin(Time.time * 0.9f) * 7f, Mathf.Sin(Time.time * 1.7f) * 6f + jerk * 8f);
        armL.localRotation = Quaternion.Euler(air ? -150f : -30f - swing * 0.5f - (clawLeft ? rake * 95f : 0f), 0, air ? -12f : -8f + (clawLeft ? rake * 28f : 0f));
        armR.localRotation = Quaternion.Euler(air ? -150f : -30f + swing * 0.5f - (clawLeft ? 0f : rake * 95f), 0, air ? 12f : 8f - (clawLeft ? 0f : rake * 28f));
        rig.localPosition = new Vector3(0, -1f + Mathf.Abs(Mathf.Sin(stride)) * 0.08f * speed01 - limpDip, 0);
    }

    void PoseClaw(Transform claw, float side, float rake, float sway, float jerk)
    {
        float reach = Pouncing ? 1f : 0f;
        claw.localPosition = new Vector3(side * (0.42f - rake * 0.5f - reach * 0.1f), -0.42f + sway * 0.03f + rake * 0.36f + reach * 0.2f, 0.35f + rake * 0.22f + reach * 0.16f + jerk * 0.02f);
        claw.localRotation = Quaternion.Euler(-12f + rake * 18f - reach * 16f, side * (-8f - rake * 40f), side * rake * 55f + jerk * 6f);
    }

    // ---------------------------------------------------------------- sunrise

    /// <summary>The first rays catch it.</summary>
    public void Burn()
    {
        Burnt = true;
        if (trap != null) trap.Break();
        trap = null;
        Shake(1f);
        Sfx.Play(Sound.Sizzle);
        Sfx.Play(Sound.Growl, 1f, 1.6f);
        var at = transform.position + Vector3.up * 0.4f;
        Fx.Flash(owner.transform, at, new Color(1f, 0.6f, 0.25f), 16f, 5f, 1.2f);
        Fx.Fireball(owner.transform, at, new Color(1f, 0.75f, 0.35f, 0.6f), 0.5f, 2.2f, 0.5f);
        aura.enabled = false;
    }

    void Smoulder(float dt)
    {
        burn += dt;
        float left = Mathf.Clamp01(1f - burn / 1.6f);
        torso.localRotation = Quaternion.Euler(Mathf.Lerp(-30f, 24f, left), Mathf.Sin(burn * 30f) * 12f, 0);
        armL.localRotation = Quaternion.Euler(-160f, 0, -20f);
        armR.localRotation = Quaternion.Euler(-160f, 0, 20f);
        rig.localScale = new Vector3(left, Mathf.Lerp(0.3f, 1f, left), left);
        cam.transform.localPosition = new Vector3(0, Mathf.Lerp(-0.7f, EyeHeight - 1f, left), 0);
        hands.localScale = Vector3.one * left;
        if (left <= 0f) return;
        Fx.Burst(owner.transform, Feet + Vector3.up * Random.Range(0.3f, 2f), new Color(1f, Random.Range(0.35f, 0.8f), 0.2f), 2, 3f, 0.12f, 0.8f, -5f, glow: true);
        if (Random.value < 0.5f) Fx.Burst(owner.transform, Feet + Vector3.up * Random.Range(0.3f, 2f), new Color(0.06f, 0.05f, 0.05f), 1, 2f, 0.16f, 1.4f, -2f);
    }
}
