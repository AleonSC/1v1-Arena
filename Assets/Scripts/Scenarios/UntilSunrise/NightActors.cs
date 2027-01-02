using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First-person body shared by the survivor and the monster of Until Sunrise: looking, walking, falling.
/// Input comes from Controls.Fps (mouse/keyboard, gamepad, bot, or the online joiner).
/// Each body is drawn for the rival only, and each pair of hands for its owner only.
/// There are doubles of them too, with nobody in them, for the film before the round: see UntilSunriseFilmView.
/// </summary>
public abstract class NightActor : MonoBehaviour
{
    protected const float Gravity = 22f, MaxPitch = 80f;

    public int Index { get; private set; }
    public Vector3 Feet => transform.position + Vector3.down;
    public Vector3 Eye => eyes.position;
    public Vector3 Forward => transform.forward;
    /// <summary>Metres per second along the ground.</summary>
    public Vector3 Planar { get; protected set; }

    protected UntilSunrise owner;
    protected Camera cam; // null for a double
    protected CharacterController cc;
    protected Transform eyes, rig, hands;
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
        eyes = cam.transform;
        cam.gameObject.AddComponent<PlayerView>().Player = index;
        eyes.localPosition = new Vector3(0, eye - 1f, 0);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.1f;
        cam.cullingMask = ~(1 << RivalLayer);
        cam.depthTextureMode = DepthTextureMode.Depth; // for the mist, smoke and light shafts
        // It's all seen as an old film, which leaves no room for the usual lens. Everything that glows is lit for that: white.
        var glass = cam.GetComponent<PostFx>();
        glass.enabled = false;
        Destroy(glass);
        cam.gameObject.AddComponent<NightFilm>().Player = index;
        Frame();
    }

    /// <summary>What the body and the hands hang on.</summary>
    void Frame()
    {
        rig = Pivot(transform, Vector3.down, "Rig");
        hands = Pivot(eyes, Vector3.zero, "Hands");
    }

    /// <summary>One with nobody in it: no camera, nothing to bump into, and it does nothing by itself. Its parts are left on the ordinary layer, for anyone to see.</summary>
    protected static T Stunt<T>(Transform parent, int index, float eye) where T : NightActor
    {
        var go = new GameObject("Double");
        go.transform.SetParent(parent, false);
        var one = go.AddComponent<T>();
        one.enabled = false;
        one.Index = index;
        one.eyes = Pivot(go.transform, new Vector3(0, eye - 1f, 0), "Eyes");
        one.Frame();
        return one;
    }

    /// <summary>For a double: where it is, in whatever it hangs on, and which way it faces.</summary>
    protected void Stand(Vector3 at, float yaw)
    {
        transform.localPosition = at;
        transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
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

    /// <summary>How the sky looks from here, `dawn` from 0 (night) to 1 (sunrise). Call every frame.</summary>
    public void SetSky(float dawn) => cam.backgroundColor = Graveyard.Horizon(dawn);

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
    /// <summary>How fast the legs go round at a run: see stride.</summary>
    public const float RunSpeed = 5.4f, StrideRate = 11f;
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
    GameObject torchGlow, beam, beamSeen;
    Transform upper, legL, legR, shinL, shinR, armL, armR, foreL, foreR, heldBear, heldTar;
    float duck, safe, deathT, trackDue, dip, breath = 1f;
    Quaternion lastLook;
    bool trackLeft, lightHeld, mustRelease;

    public void Init(UntilSunrise o, int index)
    {
        Setup(o, index, 1.9f, StandEye, 74f);
        torch = Make.Spot(cam.transform, new Vector3(0.25f, -0.18f, 0.35f), Color.white, 40f, 60f, 1.3f);
        torch.cullingMask &= ~(1 << OwnLayer); // not our own hands
        beam = Beam(15f, 0.075f, OwnLayer);
        beamSeen = Beam(5f, 0.1f, RivalLayer); // the monster only sees it close to the torch
        var coat = Coat(index);
        BuildBody(coat);
        BuildHands(coat);
        SortLayers();
        ShowHeld();
    }

    static Color Coat(int index) => Make.Shade(Color.Lerp(Make.PlayerColors[index], Color.white, 0.8f), 0.85f); // pale: old film sees red as black

    // ---------------------------------------------------------------- the double

    /// <summary>A double of player `index` in the same coat, under `parent`, for the film. See UntilSunriseFilm.</summary>
    public static Survivor Double(Transform parent, int index)
    {
        var one = Stunt<Survivor>(parent, index, StandEye);
        one.BuildBody(Coat(index));
        return one;
    }

    /// <summary>The glow of the flashlight in its hand.</summary>
    public Transform TorchGlow => torchGlow.transform;

    /// <summary>For a double: there, at `run` of full speed (0: standing), with its legs `strides` along.</summary>
    public void Act(Vector3 at, float yaw, float run, float strides)
    {
        Stand(at, yaw);
        Planar = transform.forward * (RunSpeed * run);
        stride = strides;
        Pose(default(FpsInput), 0f);
    }

    /// <summary>For a double, after Act: twisted round at the waist, to see what's behind.</summary>
    public void LookBack(float degrees) => upper.localRotation = Quaternion.Euler(0f, degrees, 0f) * upper.localRotation;

    /// <summary>The dusty air lit up by the flashlight.</summary>
    GameObject Beam(float length, float brightness, int layer)
    {
        float wide = 2f * length * Mathf.Tan(torch.spotAngle * 0.46f * Mathf.Deg2Rad);
        var go = Looks.Effect(Looks.Kind.Beam, torch.transform, new Vector3(0, 0, length / 2f), new Vector3(wide, wide, length), UI.Alpha(torch.color, brightness), "Beam");
        go.layer = layer;
        return go;
    }

    void BuildBody(Color c)
    {
        legL = Pivot(rig, new Vector3(-0.095f, 0.88f, 0));
        legR = Pivot(rig, new Vector3(0.095f, 0.88f, 0));
        Transform Shin(Transform leg)
        {
            NightModels.Add(NightModels.Id.Leg, leg, Vector3.zero, Color.white, 0.12f);
            var shin = Pivot(leg, new Vector3(0, -0.4f, 0.012f), "Shin");
            NightModels.Add(NightModels.Id.Boot, shin, Vector3.zero, Color.white, 0.3f);
            return shin;
        }
        shinL = Shin(legL);
        shinR = Shin(legR);
        upper = Pivot(rig, new Vector3(0, 0.88f, 0));
        NightModels.Add(NightModels.Id.Jacket, upper, Vector3.zero, c, 0.15f);
        NightModels.Add(NightModels.Id.Gear, upper, Vector3.zero, Color.white, 0.2f);
        armL = Pivot(upper, new Vector3(-0.225f, 0.465f, 0));
        armR = Pivot(upper, new Vector3(0.225f, 0.465f, 0));
        Transform Fore(Transform arm)
        {
            NightModels.Add(NightModels.Id.Sleeve, arm, Vector3.zero, c, 0.15f);
            var fore = Pivot(arm, new Vector3(0, -0.27f, 0), "Forearm");
            NightModels.Add(NightModels.Id.Cuff, fore, Vector3.zero, c, 0.15f);
            return fore;
        }
        foreL = Fore(armL);
        foreR = Fore(armR);
        NightModels.Add(NightModels.Id.Hand, foreL, Vector3.zero, Color.white);
        var light = NightModels.Add(NightModels.Id.HeldTorch, foreR, new Vector3(-0.044f, -0.365f, 0.055f), Color.white, 0.4f).transform;
        light.localRotation = Quaternion.Euler(90f, 0, 0);
        torchGlow = Looks.Glow(light, new Vector3(0, 0, 0.25f), 1.1f, Color.white, "TorchGlow");
    }

    void BuildHands(Color c)
    {
        var right = Pivot(hands, new Vector3(0.24f, -0.225f, 0.46f));
        right.localRotation = Quaternion.Euler(-3f, -5f, 0);
        NightModels.Add(NightModels.Id.HeldTorch, right, Vector3.zero, Color.white, 0.45f);
        NightModels.Add(NightModels.Id.HeldSleeve, right, Vector3.zero, c, 0.15f);

        // The trap to be set next, in the other hand: a bear trap by one of its springs, a bucket by its handle.
        Transform Left(Vector3 at, Vector3 turned)
        {
            var hand = Pivot(hands, at, "Left");
            hand.localRotation = Quaternion.Euler(turned);
            NightModels.Add(NightModels.Id.FistLeft, hand, Vector3.zero, Color.white);
            NightModels.Add(NightModels.Id.HeldSleeveLeft, hand, Vector3.zero, c, 0.15f);
            return hand;
        }
        heldBear = Left(new Vector3(-0.27f, -0.25f, 0.42f), new Vector3(-10f, 10f, 6f));
        var bear = Pivot(heldBear, new Vector3(0, -0.008f, 0.195f));
        NightTrap.BearModel(bear, out var jawA, out var jawB);
        jawA.localRotation = Quaternion.Euler(-70f, 0, 0);
        jawB.localRotation = Quaternion.Euler(0, 180f, 0) * Quaternion.Euler(-70f, 0, 0);
        bear.localScale = Vector3.one * 0.3f;
        bear.localRotation = Quaternion.Euler(0, 90f, 0);
        heldTar = Left(new Vector3(-0.31f, -0.2f, 0.56f), new Vector3(-4f, 8f, 4f));
        var bucket = Pivot(heldTar, new Vector3(-0.084f, -0.252f, 0));
        NightTrap.BucketModel(bucket);
        bucket.localScale = Vector3.one * 0.42f;
        bucket.localRotation = Quaternion.Euler(0, 90f, 0);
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
        if (input.Reload && !lightHeld)
        {
            torch.enabled = !torch.enabled;
            foreach (var g in new[] { torchGlow, beam, beamSeen }) g.SetActive(torch.enabled);
            Sfx.Play(Sound.Click, 0.5f);
        }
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
        Breathe(dt);
        Pose(input, dt);
    }

    /// <summary>It's a cold night. Only we see it: it shouldn't give us away.</summary>
    void Breathe(float dt) => Breathe(dt, owner.Closeness, owner.transform, OwnLayer);

    /// <summary>`near`: how close the monster is, 0 to 1. The clouds go into `into`, seen on `layer`.</summary>
    public void Breathe(float dt, float near, Transform into, int layer)
    {
        breath -= dt * (1f + Mathf.Clamp01(Planar.magnitude / RunSpeed) + near);
        if (breath > 0f) return;
        breath = 3f;
        for (int i = 0; i < 3; i++)
            Fx.Smoke(into, eyes.TransformPoint(new Vector3(Random.Range(-0.03f, 0.03f), -0.2f, 0.5f)), new Color(0.85f, 0.85f, 0.85f, 0.11f), 0.12f, 0.75f, 1.3f,
                     Planar * 0.9f + eyes.forward * Random.Range(0.4f, 0.8f) + Vector3.up * 0.12f, 1.6f, layer);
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
        stride += dt * StrideRate * speed01;
        dip = Mathf.Lerp(dip, Setting > 0f ? 0.45f : 0f, 1f - Mathf.Exp(-12f * dt)); // stoop to set a trap
        float bob = Mathf.Sin(stride) * 0.045f * speed01;
        eyes.localPosition = new Vector3(0, Mathf.Lerp(StandEye, SneakEye, duck) - 1f + bob - dip, 0);
        eyes.localRotation = Quaternion.Euler(-pitch + dip * 30f, 0, -input.Move.x * 0.8f);
        hands.localPosition = new Vector3(Mathf.Cos(stride * 0.5f) * 0.014f * speed01, bob * 0.35f - (Setting > 0f ? Mathf.Sin(Setting * Mathf.PI) * 0.06f : 0f), 0);

        // Each leg swings forward with its knee bent, and takes the weight with it straight.
        float swing = Mathf.Sin(stride) * 36f * speed01, lift = Mathf.Cos(stride) * speed01;
        legL.localRotation = Quaternion.Euler(-swing - 10f * speed01 - duck * 62f, 0, 0);
        legR.localRotation = Quaternion.Euler(swing - 10f * speed01 - duck * 62f, 0, 0);
        shinL.localRotation = Quaternion.Euler(4f + 12f * speed01 + 62f * Mathf.Max(0f, lift) + duck * 101f, 0, 0);
        shinR.localRotation = Quaternion.Euler(4f + 12f * speed01 + 62f * Mathf.Max(0f, -lift) + duck * 101f, 0, 0);
        armL.localRotation = Quaternion.Euler(swing * 0.9f + 4f, 0, -7f);
        foreL.localRotation = Quaternion.Euler(-14f - 62f * speed01 - 12f * Mathf.Sin(stride) * speed01, 0, 0);
        armR.localRotation = Quaternion.Euler(-28f, 0, 5f); // holds up the flashlight
        foreR.localRotation = Quaternion.Euler(-58f, -6f, 0);
        upper.localRotation = Quaternion.Euler(9f * speed01 + duck * 38f + dip * 60f, Mathf.Sin(stride) * 6f * speed01, 0);
        rig.localPosition = new Vector3(0, -1f - duck * 0.34f + Mathf.Abs(Mathf.Cos(stride)) * 0.03f * speed01, 0);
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
        var blood = new Color(0.02f, 0.02f, 0.02f); // chocolate sauce, as they did it
        Fx.Burst(owner.transform, transform.position + Vector3.up * 0.3f, blood, Alive ? 22 : 40, 6f, 0.07f, 0.7f, 14f, bias: away.normalized);
        for (int i = 0; i < (Alive ? 5 : 9); i++)
            Fx.Smoke(owner.transform, transform.position + Vector3.up * 0.4f, UI.Alpha(blood, 0.5f), 0.25f, 0.9f, 0.45f, (away.normalized + Random.insideUnitSphere * 0.7f) * 3.4f, 4f, RivalLayer);
        Fx.Stain(owner.transform, Feet + Vector3.up * 0.02f, blood, Alive ? 0.5f : 1.1f, 30f);
        for (int i = 0; i < 4; i++) Fx.Stain(owner.transform, Feet + Vector3.up * 0.021f + Vector3.Scale(away.normalized * Random.Range(0.4f, 1.6f) + Random.insideUnitSphere * 0.6f, new Vector3(1, 0, 1)), blood, Random.Range(0.08f, 0.22f), 30f);
        Sfx.Play(Sound.Hit, 0.9f);
        Sfx.Play(Alive ? Sound.Hurt : Sound.PlayerDie, 0.9f);
        return true;
    }

    /// <summary>Drop to the ground, staring up at what did it. The flashlight rolls away, still on.</summary>
    void Fall(float dt)
    {
        if (deathT <= 0f) lastLook = eyes.rotation;
        deathT = Mathf.Min(1f, deathT + dt * 2.2f);
        float e = 1f - (1f - deathT) * (1f - deathT);
        rig.localRotation = Quaternion.Euler(-88f * e, 0, 0);
        eyes.localPosition = Vector3.Lerp(new Vector3(0, StandEye - 1f, 0), new Vector3(0, -0.72f, 0), e);
        var up = owner.Looming - Eye;
        eyes.rotation = Quaternion.Slerp(lastLook, Quaternion.LookRotation(up) * Quaternion.Euler(0, 0, 16f), e);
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
    const float LimpFactor = 0.5f, TarFactor = 0.42f, HitFactor = 0.25f, MissFactor = 0.7f, EyeHeight = 2.05f, Fov = 82f;
    /// <summary>How fast the legs go round at a run: see stride.</summary>
    public const float StrideRate = 9.5f;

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
    /// <summary>The claws are out: 0 to 1 across the blow, negative for the left hand. 0 otherwise.</summary>
    public float Slash => clawT > 0f && clawT < 0.42f ? clawT / 0.42f * (clawLeft ? -1f : 1f) : 0f;
    /// <summary>Traps only catch it with its feet on the ground.</summary>
    public bool Snareable => grounded && !Pouncing && held <= 0f && immune <= 0f;
    public bool OnGround => grounded && !Pouncing;

    Transform torso, head, jaw, shroud, legL, legR, shinL, shinR, hoofL, hoofR, armL, armR, foreL, foreR, clawL, clawR, heart;
    readonly List<Material> hide = new List<Material>(); // everything the embers can show through
    readonly List<Transform> glints = new List<Transform>(); // of its eyes
    Light aura;
    NightTrap trap;
    float held, limp, tar, immune, pounceWait = 2f, clawWait, clawT = 9f, recover, recoverFactor = 1f, burn, growlWait = 4f, shudder, smoke, snarl;
    bool clawLeft, clawDue;
    float drag; // how far its shroud trails behind
    Vector3 pounceDir;

    public void Init(UntilSunrise o, int index)
    {
        Setup(o, index, 2.3f, EyeHeight, Fov);
        BuildBody();
        BuildHands();
        SortLayers();
        Glimmer();
    }

    /// <summary>It sees by its own faint glow, which also gives it away.</summary>
    void Glimmer()
    {
        aura = Make.Lamp(transform, new Vector3(0, 1.1f, 0.5f), Color.white, 13f, 0.7f);
        SetEmbers(0f);
    }

    // ---------------------------------------------------------------- the double

    /// <summary>A double of player `index`'s monster under `parent`, for the film. See UntilSunriseFilm.</summary>
    public static NightMonster Double(Transform parent, int index)
    {
        var one = Stunt<NightMonster>(parent, index, EyeHeight);
        one.BuildBody();
        one.BuildHands();
        foreach (var r in one.hands.GetComponentsInChildren<Renderer>(true)) Make.NoShadow(r.gameObject);
        one.Glimmer();
        return one;
    }

    /// <summary>Its eyes, and whether its claws are there to be seen from them, or its body from outside.</summary>
    public Transform Sight(bool fromInside)
    {
        hands.localScale = fromInside ? Vector3.one : Vector3.zero;
        rig.localScale = fromInside ? Vector3.zero : Vector3.one;
        return eyes;
    }

    /// <summary>
    /// For a double: there, at `run` of full speed, with its legs `strides` along. `caught`: straining against a trap. `jaws`: how wide
    /// it snarls, 0 to 1. `swipe`: seconds since its claws set off, the right hand's. `down`: degrees it looks down. `leaping`: in
    /// mid-pounce.
    /// </summary>
    public void Act(Vector3 at, float yaw, float run, float strides, bool caught, float jaws, float swipe, float down, bool leaping)
    {
        Pouncing = leaping;
        Stand(at, yaw);
        Planar = transform.forward * (BaseSpeed * run);
        stride = strides;
        held = caught ? HoldTime : 0f;
        snarl = jaws;
        clawT = swipe;
        clawLeft = false;
        pitch = -down;
        drag = leaping ? 46f : 15f * Mathf.Clamp01(run);
        Pose(default(FpsInput), 0f);
    }

    /// <summary>For a double: how much of its own faint glow is on it, 0 to 1.</summary>
    public void Glow(float much) => aura.intensity = 0.7f * much;

    /// <summary>For a double, after Act: head back, jaws wide, arms out. `up`: 0 to 1; `shake`: how it shudders with it, -1 to 1.</summary>
    public void Howl(float up, float shake)
    {
        torso.localRotation = Quaternion.Euler(Mathf.Lerp(24f, -6f, up), shake * 4f, shake * 2f);
        head.localRotation = Quaternion.Euler(Mathf.Lerp(-20f, -62f, up), shake * 7f, shake * 5f);
        jaw.localRotation = Quaternion.Euler(Mathf.Lerp(8f, 40f, up) + shake * 3f, 0f, 0f);
        armL.localRotation = Quaternion.Euler(Mathf.Lerp(-26f, 14f, up), 0f, -Mathf.Lerp(13f, 48f, up));
        armR.localRotation = Quaternion.Euler(Mathf.Lerp(-26f, 14f, up), 0f, Mathf.Lerp(13f, 48f, up));
        foreL.localRotation = foreR.localRotation = Quaternion.Euler(-30f + shake * 6f, 0f, 0f);
    }

    /// <summary>Everything it's made of can glow from inside.</summary>
    Transform Limb(NightModels.Id id, Transform parent, Vector3 pos, float gloss = 0.25f, float shade = 1f)
    {
        var go = NightModels.Add(id, parent, pos, Make.Shade(Color.white, shade), gloss);
        hide.Add(go.GetComponent<Renderer>().material);
        return go.transform;
    }

    void BuildBody()
    {
        legL = Pivot(rig, new Vector3(-0.17f, 1.15f, 0));
        legR = Pivot(rig, new Vector3(0.17f, 1.15f, 0));
        void Lower(Transform leg, out Transform shin, out Transform hoof)
        {
            Limb(NightModels.Id.MonsterLeg, leg, Vector3.zero);
            shin = Pivot(leg, new Vector3(0, -0.46f, 0.17f), "Shin");
            Limb(NightModels.Id.MonsterShin, shin, Vector3.zero);
            hoof = Pivot(shin, new Vector3(0, -0.3f, -0.26f), "Hoof");
            Limb(NightModels.Id.MonsterHoof, hoof, Vector3.zero, 0.35f);
        }
        Lower(legL, out shinL, out hoofL);
        Lower(legR, out shinR, out hoofR);
        shroud = Pivot(rig, new Vector3(0, 1.15f, 0), "Shroud");
        Limb(NightModels.Id.Shroud, shroud, Vector3.zero, 0.05f);

        torso = Pivot(rig, new Vector3(0, 1.15f, 0));
        Limb(NightModels.Id.MonsterTorso, torso, Vector3.zero);
        heart = Looks.Glow(torso, new Vector3(0, 0.55f, 0.2f), 0.9f, new Color(1f, 1f, 1f, 0.35f), "Heart").transform;

        head = Pivot(torso, new Vector3(0, 1.08f, 0.22f));
        Limb(NightModels.Id.MonsterSkull, head, Vector3.zero, 0.4f);
        jaw = Limb(NightModels.Id.MonsterJaw, head, new Vector3(0, -0.02f, -0.02f), 0.4f);
        Limb(NightModels.Id.AntlerLeft, head, new Vector3(-0.07f, 0.2f, -0.04f), 0.35f);
        Limb(NightModels.Id.AntlerRight, head, new Vector3(0.07f, 0.2f, -0.04f), 0.35f);
        for (int s = -1; s <= 1; s += 2)
        {
            Make.Glow(PrimitiveType.Sphere, head, new Vector3(s * 0.111f, 0.098f, 0.1f), Vector3.one * 0.034f, Color.white, "Eye");
            glints.Add(Looks.Glow(head, new Vector3(s * 0.12f, 0.098f, 0.118f), 0.5f, Color.white, "EyeGlow").transform);
        }

        armL = Pivot(torso, new Vector3(-0.36f, 0.86f, 0));
        armR = Pivot(torso, new Vector3(0.36f, 0.86f, 0));
        Transform Fore(Transform arm)
        {
            Limb(NightModels.Id.MonsterArm, arm, Vector3.zero);
            var fore = Pivot(arm, new Vector3(0, -0.68f, 0), "Forearm");
            Limb(NightModels.Id.MonsterForearm, fore, Vector3.zero, 0.35f);
            return fore;
        }
        foreL = Fore(armL);
        foreR = Fore(armR);
    }

    void BuildHands()
    {
        clawL = Pivot(hands, new Vector3(-0.42f, -0.42f, 0.35f));
        clawR = Pivot(hands, new Vector3(0.42f, -0.42f, 0.35f));
        Limb(NightModels.Id.ClawLeft, clawL, Vector3.zero, 0.3f, 0.5f); // so close to its own light
        Limb(NightModels.Id.ClawRight, clawR, Vector3.zero, 0.3f, 0.5f);
    }

    /// <summary>0: cold. 1: burning through every crack.</summary>
    void SetEmbers(float glow)
    {
        foreach (var m in hide) m.color = UI.Alpha(m.color, Mathf.Clamp01(glow));
    }

    // ---------------------------------------------------------------- traps

    public void Snare(NightTrap by)
    {
        trap = by;
        held = HoldTime;
        shudder = 1f;
        Planar = Vector3.zero;
        Shake(0.8f);
        snarl = 1f;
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
            snarl = 1.4f;
            Dust(6, 2.5f);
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
            Fx.Burst(owner.transform, Feet, new Color(0.17f, 0.17f, 0.17f), 16, 5f, 0.1f, 0.6f, 12f);
            Dust(12, 5f);
            owner.Thud(Feet);
        }

        // Claws: a short wind-up, then whatever is in reach.
        clawT += dt;
        if (input.Fire && CanClaw) { clawWait = ClawEvery; clawT = 0f; clawDue = true; clawLeft = !clawLeft; snarl = 0.7f; Sfx.Play(Sound.Dash, 0.5f, 1.4f); }
        if (clawDue && clawT >= ClawDelay)
        {
            clawDue = false;
            bool hit = owner.Claw();
            recover = hit ? 1.4f : 0.45f;
            recoverFactor = hit ? HitFactor : MissFactor;
            if (hit) { HitMark = 0.3f; Shake(0.45f); SlowMo.Play(0.08f, 0.07f); } // the blow lands
        }

        growlWait -= dt;
        if (growlWait <= 0f && owner.IsPlaying) { growlWait = Random.Range(5f, 10f); snarl = 0.8f; Sfx.Play(Sound.Growl, 0.25f, Random.Range(0.7f, 0.9f)); }
        Pose(input, dt);
        Haunt(dt);
    }

    /// <summary>What hangs about it: black smoke, embers, burning eyes. It all grows as the sun comes near.</summary>
    void Haunt(float dt) => Haunt(dt, owner.Dawn, owner.HeartBeat * owner.Closeness, owner.transform, RivalLayer);

    /// <summary>The smoke and embers go into `into`, seen on `layer`.</summary>
    public void Haunt(float dt, float dawn, float beat, Transform into, int layer)
    {
        SetEmbers(0.1f + 0.05f * Mathf.Sin(Time.time * 2.7f) + 0.55f * dawn + 0.3f * shudder);
        heart.localScale = Vector3.one * (0.75f + 0.12f * Mathf.Sin(Time.time * 3.1f) + 0.5f * beat);
        foreach (var e in glints) e.localScale = Vector3.one * (0.3f + 0.03f * Mathf.Sin(Time.time * 11f) + 0.2f * Mathf.Clamp01(snarl) + (Pouncing ? 0.25f : 0f));

        if (cam != null) cam.fieldOfView = Mathf.MoveTowards(cam.fieldOfView, Pouncing ? Fov + 13f : Fov, dt * 90f);

        smoke -= dt * (Pouncing ? 5f : 1f + dawn * 1.5f);
        if (smoke > 0f) return;
        smoke = 0.16f;
        // Behind it, so it never hides from itself or from the light in its eyes.
        var back = transform.position + Vector3.up * Random.Range(-0.5f, 0.75f) - transform.forward * 0.25f + Random.insideUnitSphere * 0.2f;
        Fx.Smoke(into, back, Color.Lerp(new Color(0.03f, 0.028f, 0.035f, 0.5f), new Color(0.13f, 0.13f, 0.13f, 0.5f), dawn), 0.45f, 1.25f, 1.1f, Planar * 0.25f + Vector3.up * 0.45f, 1f, layer);
        if (Random.value < 0.35f + dawn) Fx.Ember(into, back, new Color(1f, 1f, 1f, 0.8f), 0.08f, 1.2f, Random.insideUnitSphere * 0.6f + Vector3.up * 0.6f, -0.6f, layer);
        if (Pouncing) foreach (var e in glints) Fx.Ember(into, e.position, Color.white, 0.3f, 0.35f, Vector3.zero, 0f, layer); // its eyes leave streaks
    }

    /// <summary>A ring of dust thrown up around its feet.</summary>
    void Dust(int puffs, float speed)
    {
        for (int i = 0; i < puffs; i++)
            Fx.Smoke(owner.transform, Feet + Vector3.up * 0.15f, new Color(0.32f, 0.32f, 0.32f, 0.32f), 0.4f, 1.6f, 0.9f, Quaternion.Euler(0, (i + Random.value) * 360f / puffs, 0) * new Vector3(speed, 0.5f, 0), 3.2f);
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
        stride += dt * StrideRate * speed01;
        float bob = Mathf.Sin(stride) * 0.07f * speed01, limpDip = limp > 0f ? Mathf.Max(0f, Mathf.Sin(stride * 0.5f)) * 0.14f * speed01 : 0f;
        float jerk = held > 0f ? Mathf.Sin(Time.time * 38f) : 0f; // straining against the trap
        snarl = Mathf.Max(0f, snarl - dt * 1.4f);
        eyes.localPosition = new Vector3(0, EyeHeight - 1f + bob - limpDip, 0);
        eyes.localRotation = Quaternion.Euler(-pitch + shudder * 5f, 0, -input.Move.x * 1.2f + jerk * 0.8f);

        // Hands in view: prowling, or one of them raking across.
        float rake = clawT < 0.42f ? Mathf.Sin(Mathf.Clamp01(clawT / 0.42f) * Mathf.PI) : 0f;
        PoseClaw(clawL, -1f, clawLeft ? rake : 0f, Mathf.Sin(stride * 0.5f) * speed01, jerk);
        PoseClaw(clawR, 1f, clawLeft ? 0f : rake, -Mathf.Sin(stride * 0.5f) * speed01, -jerk);

        // The body the survivor sees.
        float swing = Mathf.Sin(stride) * 40f * speed01;
        bool air = Pouncing;
        float lift = Mathf.Cos(stride) * speed01;
        void Stride(Transform leg, Transform shin, Transform hoof, float to, float up, float back)
        {
            leg.localRotation = Quaternion.Euler(air ? back : to - 6f * speed01, 0, 0);
            shin.localRotation = Quaternion.Euler(air ? 12f : 40f * Mathf.Max(0f, up), 0, 0);
            hoof.localRotation = Quaternion.Euler(air ? 48f : 34f * Mathf.Max(0f, up) - 10f * speed01 * Mathf.Max(0f, -up), 0, 0);
        }
        Stride(legL, shinL, hoofL, -swing, lift, 50f);
        Stride(legR, shinR, hoofR, swing, -lift, 35f);
        drag = Mathf.Lerp(drag, air ? 46f : 15f * speed01, 1f - Mathf.Exp(-7f * dt));
        shroud.localRotation = Quaternion.Euler(drag + 2f * Mathf.Sin(Time.time * 1.3f), Mathf.Sin(stride) * 5f * speed01, Mathf.Sin(stride) * 4f * speed01 + 1.5f * Mathf.Sin(Time.time * 0.9f));
        torso.localRotation = Quaternion.Euler(air ? 55f : 24f + 8f * speed01, jerk * 9f, Mathf.Sin(stride) * 5f * speed01);
        head.localRotation = Quaternion.Euler((air ? -45f : -20f) - pitch * 0.4f, Mathf.Sin(Time.time * 0.9f) * 7f, Mathf.Sin(Time.time * 1.7f) * 6f + jerk * 8f);
        jaw.localRotation = Quaternion.Euler(5f + 3f * Mathf.Sin(Time.time * 2.3f) + 30f * Mathf.Clamp01(snarl), 0, 0);
        // Its arms hang forward, claws spread. One goes up and rakes down.
        void Reach(Transform arm, Transform fore, float side, float to, float blow)
        {
            float twitch = 3f * Mathf.Sin(Time.time * 2.1f + side) + 5f * Mathf.Clamp01(snarl);
            arm.localRotation = Quaternion.Euler(air ? -150f : -26f + to * 0.5f - twitch - blow * 100f, 0, side * (air ? 12f : 13f + twitch - blow * 32f));
            fore.localRotation = Quaternion.Euler(air ? -14f : -48f - twitch + blow * 26f, 0, side * (air ? 0f : -9f));
        }
        Reach(armL, foreL, -1f, swing, clawLeft ? rake : 0f);
        Reach(armR, foreR, 1f, -swing, clawLeft ? 0f : rake);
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
        Fx.Flash(owner.transform, at, Color.white, 18f, 3f, 1.6f);
        Fx.Ember(owner.transform, at, new Color(1f, 1f, 1f, 0.6f), 7f, 0.7f, Vector3.zero);
        Fx.Sparks(owner.transform, at, Color.white, 50, 9f, 0.25f, 1.1f, 5f);
        aura.enabled = false;
    }

    void Smoulder(float dt)
    {
        const float time = 2f;
        burn += dt;
        float t = Mathf.Clamp01(burn / time), left = 1f - t * t;
        SetEmbers(0.5f + t);
        // Arched back, screaming at the light, then crumbling from the feet up.
        torso.localRotation = Quaternion.Euler(Mathf.Lerp(24f, -32f, Mathf.Clamp01(burn * 5f)), Mathf.Sin(burn * 30f) * 9f, 0);
        head.localRotation = Quaternion.Euler(-35f, Mathf.Sin(burn * 23f) * 14f, 0);
        jaw.localRotation = Quaternion.Euler(42f, 0, 0);
        foreL.localRotation = foreR.localRotation = Quaternion.Euler(-24f, 0, 0);
        armL.localRotation = Quaternion.Euler(-150f + Mathf.Sin(burn * 27f) * 14f, 0, -28f);
        armR.localRotation = Quaternion.Euler(-150f - Mathf.Sin(burn * 25f) * 14f, 0, 28f);
        rig.localPosition = new Vector3(0, -1f - 1.5f * t * t, 0);
        shroud.localRotation = Quaternion.Euler(Mathf.Sin(burn * 9f) * 8f, 0, Mathf.Sin(burn * 7f) * 6f);
        rig.localScale = burn >= time ? Vector3.zero : new Vector3(Mathf.Lerp(0.5f, 1f, left), 1f, Mathf.Lerp(0.5f, 1f, left));
        eyes.localPosition = new Vector3(0, Mathf.Lerp(-0.7f, EyeHeight - 1f, left), 0);
        hands.localPosition = new Vector3(Mathf.Sin(burn * 31f) * 0.02f, 0.16f - t * 0.6f, 0.06f); // it sees its own claws burn
        if (burn >= time) return;

        float top = Mathf.Lerp(2.2f, 0.4f, t);
        Vector3 At() => Feet + Vector3.up * Random.Range(0.1f, top) + Vector3.Scale(Random.insideUnitSphere, new Vector3(0.4f, 0f, 0.4f));
        for (smoke -= dt; smoke <= 0f; smoke += 0.03f)
        {
            Fx.Ember(owner.transform, At(), new Color(1f, 1f, 1f, Random.Range(0.1f, 0.24f)), Random.Range(0.3f, 0.9f), 0.5f, Vector3.up * Random.Range(1f, 3f), -2f, RivalLayer); // flames
            Fx.Ember(owner.transform, At(), Color.white, 0.14f, 1.4f, Random.insideUnitSphere * 2f + Vector3.up * 2f, -1f); // sparks on the wind
            if (Random.value < 0.6f) Fx.Smoke(owner.transform, At() + Vector3.up * 0.4f, new Color(0.05f, 0.045f, 0.045f, 0.45f), 0.6f, 2.2f, 1.7f, Vector3.up * Random.Range(1f, 2f) + Random.insideUnitSphere * 0.5f, 0.6f, RivalLayer);
            if (Random.value < 0.4f) Fx.Burst(owner.transform, At(), new Color(0.05f, 0.045f, 0.045f), 1, 2f, 0.12f, 1.6f, 3f); // ash
        }
    }
}
