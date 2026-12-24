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
    protected PostFx fx;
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
        cam.depthTextureMode = DepthTextureMode.Depth; // for the mist, smoke and light shafts
        fx = cam.GetComponent<PostFx>();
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

    /// <summary>How the sky looks from here, `dawn` from 0 (night) to 1 (sunrise). Call every frame.</summary>
    public void SetSky(float dawn)
    {
        cam.backgroundColor = Graveyard.Horizon(dawn);
        bool night = dawn < 0.5f;
        fx.ShaftsFrom = night ? Graveyard.MoonAt(dawn) : Graveyard.SunAt(dawn);
        fx.Shafts = night ? 0.55f * (1f - dawn * 2f) : 2.4f * (dawn - 0.5f);
    }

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
    GameObject torchGlow, beam, beamSeen;
    Transform upper, legL, legR, armL, armR, heldBear, heldTar;
    float duck, safe, deathT, trackDue, dip, breath = 1f;
    Quaternion lastLook;
    bool trackLeft, lightHeld, mustRelease;

    public void Init(UntilSunrise o, int index)
    {
        Setup(o, index, 1.9f, StandEye, 74f);
        fx.Set(0.9f, 0.8f, 0.55f, 0.95f, 0.3f);
        fx.Dark = new Color(0.8f, 1.02f, 1.24f); // cold
        fx.Light = new Color(1.06f, 1.02f, 0.92f);
        torch = Make.Spot(cam.transform, new Vector3(0.25f, -0.18f, 0.35f), new Color(1f, 0.95f, 0.82f), 40f, 60f, 1.25f);
        torch.cullingMask &= ~(1 << OwnLayer); // not our own hands
        beam = Beam(15f, 0.075f, OwnLayer);
        beamSeen = Beam(5f, 0.1f, RivalLayer); // the monster only sees it close to the torch
        BuildBody(Make.PlayerColors[index]);
        BuildHands(Make.PlayerColors[index]);
        SortLayers();
        ShowHeld();
    }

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
        legL = Pivot(rig, new Vector3(-0.11f, 0.88f, 0));
        legR = Pivot(rig, new Vector3(0.11f, 0.88f, 0));
        foreach (var leg in new[] { legL, legR }) NightModels.Add(NightModels.Id.Leg, leg, Vector3.zero, Color.white);
        upper = Pivot(rig, new Vector3(0, 0.88f, 0));
        NightModels.Add(NightModels.Id.Jacket, upper, Vector3.zero, c);
        NightModels.Add(NightModels.Id.Gear, upper, Vector3.zero, Color.white);
        armL = Pivot(upper, new Vector3(-0.27f, 0.5f, 0));
        armR = Pivot(upper, new Vector3(0.27f, 0.5f, 0));
        foreach (var arm in new[] { armL, armR }) NightModels.Add(NightModels.Id.Sleeve, arm, Vector3.zero, c);
        NightModels.Add(NightModels.Id.Hand, armL, Vector3.zero, Color.white);
        armR.localRotation = Quaternion.Euler(-75f, 0, 0); // holds up the flashlight
        NightModels.Add(NightModels.Id.HeldTorch, armR, new Vector3(0, -0.56f, 0), Color.white, 0.4f).transform.localRotation = Quaternion.Euler(90f, 0, 0);
        torchGlow = Looks.Glow(armR, new Vector3(0, -0.82f, 0), 1.1f, new Color(1f, 0.96f, 0.85f, 1f), "TorchGlow");
    }

    void BuildHands(Color c)
    {
        var right = Pivot(hands, new Vector3(0.24f, -0.24f, 0.46f));
        right.localRotation = Quaternion.Euler(-3f, -5f, 0);
        NightModels.Add(NightModels.Id.HeldTorch, right, Vector3.zero, Color.white, 0.45f);
        NightModels.Add(NightModels.Id.HeldSleeve, right, Vector3.zero, c);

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
        Dread();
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

    /// <summary>The nearer the monster, the more the colour drains away and the picture frays, in time with the heart.</summary>
    void Dread()
    {
        float fear = Alive ? owner.Closeness : 1f, beat = owner.HeartBeat * fear;
        fx.Saturation = Mathf.Lerp(0.98f, 0.62f, fear) + HurtFlash * 0.5f;
        fx.Vignette = 0.5f + 0.2f * fear + 0.25f * beat;
        fx.Grain = 0.25f + 0.5f * fear;
        fx.Fringe = 0.12f + 0.45f * beat + 1.2f * HurtFlash;
        fx.Rush = Mathf.Max(HurtFlash * 0.5f, Rush * 0.22f);
        fx.Light = Color.Lerp(new Color(1.06f, 1.02f, 0.92f), new Color(1.35f, 0.7f, 0.62f), HurtFlash);
    }

    /// <summary>It's a cold night. Only we see it: it shouldn't give us away.</summary>
    void Breathe(float dt)
    {
        breath -= dt * (1f + Mathf.Clamp01(Planar.magnitude / RunSpeed) + owner.Closeness);
        if (breath > 0f) return;
        breath = 3f;
        for (int i = 0; i < 3; i++)
            Fx.Smoke(owner.transform, cam.transform.TransformPoint(new Vector3(Random.Range(-0.03f, 0.03f), -0.2f, 0.5f)), new Color(0.75f, 0.82f, 0.95f, 0.11f), 0.12f, 0.75f, 1.3f,
                     Planar * 0.9f + cam.transform.forward * Random.Range(0.4f, 0.8f) + Vector3.up * 0.12f, 1.6f, OwnLayer);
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
        var blood = new Color(0.42f, 0.02f, 0.02f);
        Fx.Burst(owner.transform, transform.position + Vector3.up * 0.3f, blood, Alive ? 22 : 40, 6f, 0.07f, 0.7f, 14f, bias: away.normalized);
        for (int i = 0; i < (Alive ? 5 : 9); i++)
            Fx.Smoke(owner.transform, transform.position + Vector3.up * 0.4f, UI.Alpha(blood, 0.5f), 0.25f, 0.9f, 0.45f, (away.normalized + Random.insideUnitSphere * 0.7f) * 3.4f, 4f, RivalLayer);
        Fx.Stain(owner.transform, Feet + Vector3.up * 0.02f, new Color(0.25f, 0.02f, 0.02f), Alive ? 0.5f : 1.1f, 30f);
        for (int i = 0; i < 4; i++) Fx.Stain(owner.transform, Feet + Vector3.up * 0.021f + Vector3.Scale(away.normalized * Random.Range(0.4f, 1.6f) + Random.insideUnitSphere * 0.6f, new Vector3(1, 0, 1)), new Color(0.25f, 0.02f, 0.02f), Random.Range(0.08f, 0.22f), 30f);
        Sfx.Play(Sound.Hit, 0.9f);
        Sfx.Play(Alive ? Sound.Hurt : Sound.PlayerDie, 0.9f);
        return true;
    }

    /// <summary>Drop to the ground, staring up at what did it. The flashlight rolls away, still on.</summary>
    void Fall(float dt)
    {
        if (deathT <= 0f) lastLook = cam.transform.rotation;
        deathT = Mathf.Min(1f, deathT + dt * 2.2f);
        float e = 1f - (1f - deathT) * (1f - deathT);
        rig.localRotation = Quaternion.Euler(-88f * e, 0, 0);
        cam.transform.localPosition = Vector3.Lerp(new Vector3(0, StandEye - 1f, 0), new Vector3(0, -0.72f, 0), e);
        var up = owner.Looming - Eye;
        cam.transform.rotation = Quaternion.Slerp(lastLook, Quaternion.LookRotation(up) * Quaternion.Euler(0, 0, 16f), e);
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

    Transform torso, head, jaw, legL, legR, armL, armR, clawL, clawR, heart;
    readonly List<Material> hide = new List<Material>(); // everything the embers can show through
    readonly List<Transform> eyes = new List<Transform>();
    Color eyeColor;
    Light aura;
    NightTrap trap;
    float held, limp, tar, immune, pounceWait = 2f, clawWait, clawT = 9f, recover, recoverFactor = 1f, burn, growlWait = 4f, shudder, smoke, snarl;
    bool clawLeft, clawDue;
    Vector3 pounceDir;

    public void Init(UntilSunrise o, int index)
    {
        Setup(o, index, 2.3f, EyeHeight, Fov);
        fx.Set(1.1f, 0.7f, 0.6f, 1.15f, 0.35f);
        fx.Dark = new Color(1.3f, 0.82f, 0.86f); // everything it sees is tinged with blood
        fx.Light = new Color(1.12f, 0.98f, 0.84f);
        fx.Grain = 0.3f;
        eyeColor = Color.Lerp(Make.PlayerColors[index], Color.white, 0.25f);
        BuildBody();
        BuildHands();
        SortLayers();
        // It sees by its own faint glow, which also gives it away.
        aura = Make.Lamp(transform, new Vector3(0, 1.1f, 0.5f), Color.Lerp(new Color(1f, 0.18f, 0.1f), eyeColor, 0.35f), 13f, 1.25f);
        SetEmbers(0f);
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
        foreach (var leg in new[] { legL, legR }) Limb(NightModels.Id.MonsterLeg, leg, Vector3.zero);

        torso = Pivot(rig, new Vector3(0, 1.15f, 0));
        Limb(NightModels.Id.MonsterTorso, torso, Vector3.zero);
        heart = Looks.Glow(torso, new Vector3(0, 0.55f, 0.2f), 0.9f, new Color(1f, 0.3f, 0.08f, 0.6f), "Heart").transform;

        head = Pivot(torso, new Vector3(0, 1.08f, 0.22f));
        Limb(NightModels.Id.MonsterSkull, head, Vector3.zero, 0.4f);
        jaw = Limb(NightModels.Id.MonsterJaw, head, new Vector3(0, -0.02f, -0.02f), 0.4f);
        Limb(NightModels.Id.AntlerLeft, head, new Vector3(-0.07f, 0.2f, -0.04f), 0.35f);
        Limb(NightModels.Id.AntlerRight, head, new Vector3(0.07f, 0.2f, -0.04f), 0.35f);
        for (int s = -1; s <= 1; s += 2)
        {
            Make.Glow(PrimitiveType.Sphere, head, new Vector3(s * 0.108f, 0.097f, 0.105f), Vector3.one * 0.038f, Color.Lerp(eyeColor, Color.white, 0.6f), "Eye");
            eyes.Add(Looks.Glow(head, new Vector3(s * 0.112f, 0.097f, 0.11f), 0.5f, UI.Alpha(eyeColor, 1f), "EyeGlow").transform);
        }

        armL = Pivot(torso, new Vector3(-0.36f, 0.86f, 0));
        armR = Pivot(torso, new Vector3(0.36f, 0.86f, 0));
        foreach (var arm in new[] { armL, armR })
        {
            Limb(NightModels.Id.MonsterArm, arm, Vector3.zero);
            var fore = Pivot(arm, new Vector3(0, -0.68f, 0));
            fore.localRotation = Quaternion.Euler(-38f, 0, 0);
            Limb(NightModels.Id.MonsterForearm, fore, Vector3.zero, 0.35f);
        }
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
            Fx.Burst(owner.transform, Feet, new Color(0.2f, 0.17f, 0.13f), 16, 5f, 0.1f, 0.6f, 12f);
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
    void Haunt(float dt)
    {
        float dawn = owner.Dawn, beat = owner.HeartBeat * owner.Closeness;
        SetEmbers(0.1f + 0.05f * Mathf.Sin(Time.time * 2.7f) + 0.55f * dawn + 0.3f * shudder);
        heart.localScale = Vector3.one * (0.75f + 0.12f * Mathf.Sin(Time.time * 3.1f) + 0.5f * beat);
        foreach (var e in eyes) e.localScale = Vector3.one * (0.3f + 0.03f * Mathf.Sin(Time.time * 11f) + 0.2f * Mathf.Clamp01(snarl) + (Pouncing ? 0.25f : 0f));

        fx.Rush = Mathf.MoveTowards(fx.Rush, Pouncing ? 0.75f : 0f, dt * (Pouncing ? 6f : 2.5f));
        cam.fieldOfView = Mathf.MoveTowards(cam.fieldOfView, Pouncing ? Fov + 13f : Fov, dt * 90f);
        fx.Fringe = 0.18f + 0.35f * beat + 0.8f * shudder;
        fx.Vignette = 0.6f + 0.15f * beat;

        smoke -= dt * (Pouncing ? 5f : 1f + dawn * 1.5f);
        if (smoke > 0f) return;
        smoke = 0.16f;
        // Behind it, so it never hides from itself or from the light in its eyes.
        var back = transform.position + Vector3.up * Random.Range(-0.5f, 0.75f) - transform.forward * 0.25f + Random.insideUnitSphere * 0.2f;
        Fx.Smoke(owner.transform, back, Color.Lerp(new Color(0.03f, 0.028f, 0.035f, 0.5f), new Color(0.16f, 0.12f, 0.1f, 0.5f), dawn), 0.45f, 1.25f, 1.1f, Planar * 0.25f + Vector3.up * 0.45f, 1f, RivalLayer);
        if (Random.value < 0.35f + dawn) Fx.Ember(owner.transform, back, new Color(1f, 0.45f, 0.12f, 0.9f), 0.1f, 1.2f, Random.insideUnitSphere * 0.6f + Vector3.up * 0.6f, -0.6f, RivalLayer);
        if (Pouncing) foreach (var e in eyes) Fx.Ember(owner.transform, e.position, eyeColor, 0.3f, 0.35f, Vector3.zero, 0f, RivalLayer); // its eyes leave streaks
    }

    /// <summary>A ring of dust thrown up around its feet.</summary>
    void Dust(int puffs, float speed)
    {
        for (int i = 0; i < puffs; i++)
            Fx.Smoke(owner.transform, Feet + Vector3.up * 0.15f, new Color(0.34f, 0.31f, 0.28f, 0.32f), 0.4f, 1.6f, 0.9f, Quaternion.Euler(0, (i + Random.value) * 360f / puffs, 0) * new Vector3(speed, 0.5f, 0), 3.2f);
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
        snarl = Mathf.Max(0f, snarl - dt * 1.4f);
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
        jaw.localRotation = Quaternion.Euler(5f + 3f * Mathf.Sin(Time.time * 2.3f) + 30f * Mathf.Clamp01(snarl), 0, 0);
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
        Fx.Flash(owner.transform, at, new Color(1f, 0.6f, 0.25f), 18f, 6f, 1.6f);
        Fx.Ember(owner.transform, at, new Color(1f, 0.7f, 0.35f, 1f), 7f, 0.7f, Vector3.zero);
        Fx.Sparks(owner.transform, at, new Color(1f, 0.6f, 0.2f, 1f), 50, 9f, 0.25f, 1.1f, 5f);
        aura.enabled = false;
        fx.Dark = new Color(1.5f, 0.95f, 0.7f);
        fx.Light = new Color(1.4f, 1.1f, 0.8f);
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
        armL.localRotation = Quaternion.Euler(-150f + Mathf.Sin(burn * 27f) * 14f, 0, -28f);
        armR.localRotation = Quaternion.Euler(-150f - Mathf.Sin(burn * 25f) * 14f, 0, 28f);
        rig.localPosition = new Vector3(0, -1f - 1.5f * t * t, 0);
        rig.localScale = burn >= time ? Vector3.zero : new Vector3(Mathf.Lerp(0.5f, 1f, left), 1f, Mathf.Lerp(0.5f, 1f, left));
        cam.transform.localPosition = new Vector3(0, Mathf.Lerp(-0.7f, EyeHeight - 1f, left), 0);
        hands.localPosition = new Vector3(Mathf.Sin(burn * 31f) * 0.02f, 0.16f - t * 0.6f, 0.06f); // it sees its own claws burn
        fx.Fringe = 1.2f * left;
        fx.Rush = 0.5f * left;
        if (burn >= time) return;

        float top = Mathf.Lerp(2.2f, 0.4f, t);
        Vector3 At() => Feet + Vector3.up * Random.Range(0.1f, top) + Vector3.Scale(Random.insideUnitSphere, new Vector3(0.4f, 0f, 0.4f));
        for (smoke -= dt; smoke <= 0f; smoke += 0.03f)
        {
            Fx.Ember(owner.transform, At(), new Color(1f, Random.Range(0.35f, 0.7f), 0.15f, 0.8f), Random.Range(0.3f, 0.9f), 0.5f, Vector3.up * Random.Range(1f, 3f), -2f, RivalLayer); // flames
            Fx.Ember(owner.transform, At(), new Color(1f, 0.55f, 0.2f, 1f), 0.14f, 1.4f, Random.insideUnitSphere * 2f + Vector3.up * 2f, -1f); // sparks on the wind
            if (Random.value < 0.6f) Fx.Smoke(owner.transform, At() + Vector3.up * 0.4f, new Color(0.05f, 0.045f, 0.045f, 0.45f), 0.6f, 2.2f, 1.7f, Vector3.up * Random.Range(1f, 2f) + Random.insideUnitSphere * 0.5f, 0.6f, RivalLayer);
            if (Random.value < 0.4f) Fx.Burst(owner.transform, At(), new Color(0.05f, 0.045f, 0.045f), 1, 2f, 0.12f, 1.6f, 3f); // ash
        }
    }
}
