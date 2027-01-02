using UnityEngine;

/// <summary>
/// One player in Spray Rush: first-person view and spray can on top of a SprayRunner. Input comes from
/// Controls.Fps (mouse/keyboard, gamepad, bot, or the online joiner).
/// </summary>
public class SprayPlayer : MonoBehaviour
{
    /// <summary>What the crosshair is on.</summary>
    public enum Aim { Nothing, Fixed, Bare, Mine, Rivals }

    /// <summary>How far paint reaches.</summary>
    public const float Range = 6.5f;
    const float SprayInterval = 0.09f, MaxPitch = 88f, EyeHeight = 1.55f, WallTilt = 11f, TossTime = 0.3f;
    static readonly Color Hoodie = Make.Hex("#3a3560"), Trousers = Make.Hex("#262244"), Glove = Make.Hex("#4a4470"), Steel = Make.Hex("#4a4a66");

    public int Index { get; private set; }
    public SprayRunner Runner { get; private set; }
    public float Yaw { get; private set; }
    /// <summary>Degrees, positive = looking up.</summary>
    public float Pitch { get; private set; }
    public Vector3 Eye => transform.position + Vector3.up * EyeHeight;
    public Aim Aiming { get; private set; }
    public float HitMark { get; private set; }
    /// <summary>The last block painted was taken from the rival.</summary>
    public bool Stole { get; private set; }

    SprayRush scenario;
    SprayMap map;
    VoxelView view;
    Camera cam;
    Transform body, legL, legR, armL, armR, can, nozzle, frame;
    Light glow;
    Color paint, line;
    float cooldown, queued, squirt, dip, tilt, stride, landTimer, toss;
    bool fireHeld, throwHeld;
    Aim framed;

    public void Init(SprayRush s, SprayMap m, VoxelView v, int index)
    {
        scenario = s; map = m; view = v; Index = index;
        paint = SprayNight.Paint[index];
        line = Color.Lerp(paint, Color.white, 0.62f);
        Runner = new SprayRunner(m, m.Spawns[index]);
        var middle = new Vector3(SprayMap.Size * 0.5f, 0, SprayMap.Size * 0.5f) - m.Spawns[index];
        Yaw = Mathf.Atan2(middle.x, middle.z) * Mathf.Rad2Deg;
        BuildView();
        BuildBody();
        BuildFrame();
        glow = Make.Lamp(transform, Vector3.up, paint, 3.4f, 0f); // the light that the paint around us throws on us
        Pose(0f, Vector2.zero);
    }

    // ---------------------------------------------------------------- model

    static Transform Pivot(Transform parent, Vector3 pos, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    static Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 size, Color color, float gloss = 0.25f)
    {
        return Make.Look(Make.Prim(type, parent, pos, size, color, "Part", collider: false), gloss).transform;
    }

    /// <summary>Something that shines by itself.</summary>
    static Transform Shine(PrimitiveType type, Transform parent, Vector3 pos, Vector3 size, Color color) => Make.Glow(type, parent, pos, size, color, "Shine").transform;

    /// <summary>A rounded rod between two points.</summary>
    static Transform Limb(Transform parent, Vector3 from, Vector3 to, float thick, Color color, PrimitiveType type = PrimitiveType.Capsule)
    {
        var t = Part(type, parent, (from + to) * 0.5f, new Vector3(thick, ((to - from).magnitude + (type == PrimitiveType.Capsule ? thick : 0f)) * 0.5f, thick), color);
        t.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
        return t;
    }

    static void SetLayer(Transform root, int layer)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    void BuildView()
    {
        cam = Make.Cam(transform, "Eyes", SprayNight.Of(map.Site).Air);
        cam.gameObject.AddComponent<PlayerView>().Player = Index;
        cam.fieldOfView = 80f;
        cam.nearClipPlane = 0.08f;
        cam.farClipPlane = 1200f;
        cam.cullingMask = ~(1 << Make.PrivateLayer(1 - Index)); // our own body is only for the rival to see
        bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        cam.GetComponent<PostFx>().Set(linear ? 0.4f : 0.25f, linear ? 0.35f : 0.62f, 0.22f, 1f, 0f);

        can = Pivot(cam.transform, Vector3.zero, "Can");
        Part(PrimitiveType.Cylinder, can, Vector3.zero, new Vector3(0.085f, 0.085f, 0.085f), Steel, 0.7f);
        Shine(PrimitiveType.Cylinder, can, new Vector3(0, 0.002f, 0), new Vector3(0.0868f, 0.056f, 0.0868f), Color.Lerp(paint, Color.white, 0.12f));
        Part(PrimitiveType.Sphere, can, new Vector3(0, 0.084f, 0), new Vector3(0.084f, 0.046f, 0.084f), Steel, 0.7f);
        Part(PrimitiveType.Cylinder, can, new Vector3(0, 0.108f, 0), new Vector3(0.042f, 0.008f, 0.042f), Steel, 0.7f);
        Shine(PrimitiveType.Cylinder, can, new Vector3(0, 0.124f, 0), new Vector3(0.032f, 0.012f, 0.032f), SprayNight.Hot[Index]);
        // The hand: round it from the right, thumb across the front, one finger on the button.
        Part(PrimitiveType.Sphere, can, new Vector3(0.05f, 0.0f, -0.012f), new Vector3(0.06f, 0.125f, 0.092f), Glove);
        Limb(can, new Vector3(0.05f, 0.012f, -0.045f), new Vector3(-0.02f, 0.03f, -0.052f), 0.028f, Glove);
        Limb(can, new Vector3(0.056f, 0.04f, 0.0f), new Vector3(0.05f, 0.112f, -0.004f), 0.027f, Glove);
        Limb(can, new Vector3(0.05f, 0.112f, -0.004f), new Vector3(0.002f, 0.142f, 0.0f), 0.024f, Glove);
        for (int i = 0; i < 3; i++) Limb(can, new Vector3(0.03f, 0.012f - i * 0.028f, 0.046f), new Vector3(-0.046f, 0.008f - i * 0.028f, 0.016f), 0.026f, Glove);
        // And the arm it's on.
        Vector3 wrist = new Vector3(0.062f, -0.055f, -0.045f), elbow = new Vector3(0.15f, -0.27f, -0.36f), along = (elbow - wrist).normalized;
        Limb(can, new Vector3(0.052f, -0.02f, -0.02f), wrist + along * 0.04f, 0.06f, Glove);
        Limb(can, wrist + along * 0.06f, elbow, 0.098f, Hoodie, PrimitiveType.Cylinder);
        var cuff = Shine(PrimitiveType.Cylinder, can, wrist + along * 0.062f, new Vector3(0.104f, 0.016f, 0.104f), line);
        cuff.localRotation = Quaternion.FromToRotation(Vector3.up, along);
        nozzle = Pivot(can, new Vector3(0, 0.12f, 0.03f), "Nozzle");
        foreach (var r in can.GetComponentsInChildren<Renderer>()) Make.NoShadow(r.gameObject);
        SetLayer(can, Make.PrivateLayer(Index));
    }

    /// <summary>What the rival sees: somebody dark, in glowing lines and a mask with crossed-out eyes.</summary>
    void BuildBody()
    {
        body = Pivot(transform, Vector3.zero, "Body");
        legL = Pivot(body, new Vector3(-0.13f, 0.72f, 0), "Leg");
        legR = Pivot(body, new Vector3(0.13f, 0.72f, 0), "Leg");
        foreach (var leg in new[] { legL, legR })
        {
            Part(PrimitiveType.Cube, leg, new Vector3(0, -0.3f, 0), new Vector3(0.2f, 0.6f, 0.22f), Trousers);
            Part(PrimitiveType.Cube, leg, new Vector3(0, -0.63f, 0.04f), new Vector3(0.21f, 0.13f, 0.32f), Hoodie);
            Shine(PrimitiveType.Cube, leg, new Vector3(0, -0.70f, 0.04f), new Vector3(0.22f, 0.035f, 0.33f), line); // sole
            Shine(PrimitiveType.Cube, leg, new Vector3(0, -0.36f, 0), new Vector3(0.208f, 0.024f, 0.228f), line);
        }
        Part(PrimitiveType.Cube, body, new Vector3(0, 1f, 0), new Vector3(0.5f, 0.58f, 0.28f), Hoodie);
        Part(PrimitiveType.Cube, body, new Vector3(0, 1.02f, -0.2f), new Vector3(0.34f, 0.42f, 0.14f), Trousers); // backpack
        Shine(PrimitiveType.Cube, body, new Vector3(0, 0.73f, 0), new Vector3(0.508f, 0.026f, 0.288f), line); // hem
        foreach (float side in new[] { -1f, 1f })
        {
            Shine(PrimitiveType.Cube, body, new Vector3(0.075f * side, 1f, 0.14f), new Vector3(0.02f, 0.5f, 0.012f), line);
            Shine(PrimitiveType.Cube, body, new Vector3(0.17f * side, 1.2f, 0.14f), new Vector3(0.19f, 0.02f, 0.012f), line);
            Shine(PrimitiveType.Cube, body, new Vector3(0.13f * side, 1.02f, -0.27f), new Vector3(0.02f, 0.38f, 0.012f), line);
        }
        Shine(PrimitiveType.Cube, body, new Vector3(0, 1.21f, -0.27f), new Vector3(0.28f, 0.02f, 0.012f), line);

        Part(PrimitiveType.Sphere, body, new Vector3(0, 1.52f, -0.01f), new Vector3(0.44f, 0.48f, 0.44f), Hoodie); // hood
        Part(PrimitiveType.Sphere, body, new Vector3(0, 1.51f, 0.05f), new Vector3(0.36f, 0.4f, 0.38f), Make.Hex("#101018"));
        for (int i = 0; i < 11; i++) // round the edge of the hood
        {
            float a = (-150f + i * 30f) * Mathf.Deg2Rad;
            Shine(PrimitiveType.Cube, body, new Vector3(Mathf.Sin(a) * 0.185f, 1.515f + Mathf.Cos(a) * 0.205f, 0.115f), new Vector3(0.105f, 0.018f, 0.018f), line).localRotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg);
        }
        foreach (float x in new[] { -0.07f, 0.07f })
            foreach (float turn in new[] { -45f, 45f })
                Shine(PrimitiveType.Cube, body, new Vector3(x, 1.55f, 0.236f), new Vector3(0.085f, 0.02f, 0.016f), SprayNight.Hot[Index]).localRotation = Quaternion.Euler(0, 0, turn);
        Shine(PrimitiveType.Cube, body, new Vector3(0, 1.45f, 0.236f), new Vector3(0.11f, 0.018f, 0.016f), SprayNight.Hot[Index]);

        armL = Pivot(body, new Vector3(-0.33f, 1.24f, 0), "Arm");
        armR = Pivot(body, new Vector3(0.33f, 1.24f, 0), "Arm");
        foreach (var arm in new[] { armL, armR })
        {
            Part(PrimitiveType.Cube, arm, new Vector3(0, -0.2f, 0), new Vector3(0.16f, 0.4f, 0.18f), Hoodie);
            Part(PrimitiveType.Cube, arm, new Vector3(0, -0.46f, 0), new Vector3(0.14f, 0.14f, 0.15f), Glove);
            Shine(PrimitiveType.Cube, arm, new Vector3(0, -0.385f, 0), new Vector3(0.168f, 0.026f, 0.188f), line);
            Shine(PrimitiveType.Cube, arm, new Vector3(0, -0.14f, 0), new Vector3(0.168f, 0.02f, 0.188f), line);
        }
        var held = Pivot(armR, new Vector3(0, -0.52f, 0.1f), "Can");
        held.localRotation = Quaternion.Euler(90, 0, 0);
        Part(PrimitiveType.Cylinder, held, Vector3.zero, new Vector3(0.11f, 0.12f, 0.11f), Steel, 0.6f);
        Shine(PrimitiveType.Cylinder, held, Vector3.zero, new Vector3(0.113f, 0.08f, 0.113f), SprayNight.Hot[Index]);
        SetLayer(body, Make.PrivateLayer(1 - Index));
    }

    /// <summary>Outline around the side of the block we're pointing at. Only we can see it.</summary>
    void BuildFrame()
    {
        frame = Pivot(scenario.transform, Vector3.zero, "Frame");
        for (int i = 0; i < 4; i++)
        {
            float s = i % 2 == 0 ? -0.48f : 0.48f;
            Make.Glow(PrimitiveType.Cube, frame, i < 2 ? new Vector3(s, 0, 0) : new Vector3(0, s, 0), i < 2 ? new Vector3(0.026f, 0.986f, 0.02f) : new Vector3(0.986f, 0.026f, 0.02f), Color.white, "Edge");
        }
        SetLayer(frame, Make.PrivateLayer(Index));
        frame.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- every frame

    void Update()
    {
        float dt = Time.deltaTime;
        HitMark -= dt;
        landTimer -= dt;
        toss -= dt;
        dip = Mathf.Lerp(dip, 0f, 1f - Mathf.Exp(-9f * dt));
        squirt = Mathf.Lerp(squirt, 0f, 1f - Mathf.Exp(-16f * dt));
        scenario.Move(); // what we may be standing on goes first
        var input = scenario.IsPlaying ? Controls.Fps(Index) : default(FpsInput);

        Yaw = Mathf.Repeat(Yaw + input.Look.x, 360f);
        Pitch = Mathf.Clamp(Pitch + input.Look.y, -MaxPitch, MaxPitch);

        React(Runner.Step(input, Yaw, dt));
        Pose(dt, input.Look);
        Spray(input, dt); // after the camera has moved, so paint lands exactly under the crosshair
        Throw(input);
    }

    /// <summary>Sounds and effects for what the runner just did.</summary>
    void React(SprayRunner.Did did)
    {
        if (did == SprayRunner.Did.Nothing) return;
        var feet = Runner.Feet;
        if ((did & SprayRunner.Did.Jump) != 0) Sfx.Play(Sound.Jump, 0.25f, 0.75f);
        if ((did & SprayRunner.Did.Vault) != 0) { Sfx.Play(Sound.Brace, 0.4f, 1.2f); dip = 0.1f; }
        if ((did & SprayRunner.Did.WallKick) != 0)
        {
            Sfx.Play(Sound.Stomp, 0.35f, 1.3f);
            Fx.Burst(scenario.transform, feet + Vector3.up * 0.3f, SprayNight.Mist, 6, 3f, 0.09f, 0.4f, 8f);
        }
        if ((did & SprayRunner.Did.Bounce) != 0)
        {
            Sfx.Play(Sound.Spring, 0.6f);
            Fx.Shockwave(scenario.transform, feet + Vector3.up * 0.05f, UI.Alpha(SprayNight.Pad, 0.6f), 0.3f, 1.4f);
        }
        if ((did & SprayRunner.Did.Puff) != 0)
        {
            Sfx.Play(Sound.ForcePush, 0.6f, 1.2f);
            Fx.Shockwave(scenario.transform, feet + Vector3.up * 0.05f, UI.Alpha(SprayNight.Pad, 0.5f), 0.4f, 2f);
        }
        if ((did & SprayRunner.Did.Knock) != 0)
        {
            Sfx.Play(Sound.Bump, 0.9f, 0.8f);
            Fx.Burst(scenario.transform, feet + Vector3.up, SprayNight.Mist, 14, 6f, 0.12f, 0.6f, 8f);
            dip = 0.3f;
        }
        if ((did & SprayRunner.Did.Net) != 0)
        {
            Sfx.Play(Sound.Spring, 0.8f, 0.7f);
            view.Net.Dent(Index, feet);
            Fx.Shockwave(scenario.transform, new Vector3(feet.x, SprayNet.Height(feet.x, feet.z) + 0.1f, feet.z), UI.Alpha(SprayNight.Pad, 0.2f), 0.4f, 2.6f, 0.4f);
            Fx.Burst(scenario.transform, feet, SprayNight.Mist, 10, 5f, 0.12f, 0.6f, 8f);
        }
        if ((did & SprayRunner.Did.Land) != 0 && landTimer <= 0f)
        {
            landTimer = 0.2f;
            dip = Mathf.Clamp(Runner.Impact * 0.013f, 0.04f, 0.3f);
            Sfx.Play(Sound.Land, Mathf.Clamp01(Runner.Impact / 25f));
            if (Runner.Impact > 12f) Fx.Burst(scenario.transform, feet, SprayNight.Mist, 8, 3.5f, 0.1f, 0.4f, 8f);
        }
    }

    void Pose(float dt, Vector2 look)
    {
        transform.SetPositionAndRotation(Runner.Feet, Quaternion.Euler(0, Yaw, 0));

        float speed = Mathf.Clamp01(Runner.PlanarSpeed / SprayRunner.RunSpeed), step = Runner.Grounded || Runner.WallRunning ? speed : 0f;
        stride += dt * 13f * step;
        float side = Runner.WallRunning ? Mathf.Sign(Vector3.Dot(Runner.WallNormal, transform.right)) : 0f; // lean away from the wall
        tilt = Mathf.Lerp(tilt, -side * WallTilt, 1f - Mathf.Exp(-10f * dt));
        cam.transform.localPosition = new Vector3(0, EyeHeight + Mathf.Sin(stride) * 0.04f * step - dip, 0);
        cam.transform.localRotation = Quaternion.Euler(-Pitch, 0, tilt);

        float shake = squirt * 0.006f;
        can.localPosition = new Vector3(0.2f + Mathf.Cos(stride * 0.5f) * 0.012f * step - look.x * 0.0008f + Random.Range(-shake, shake), -0.21f + Mathf.Sin(stride) * 0.01f * step - look.y * 0.0008f - dip * 0.2f, 0.42f - squirt * 0.015f);
        can.localRotation = Quaternion.Euler(8f - squirt * 5f, -8f, 6f);

        // The model the rival sees.
        float swing = Mathf.Sin(stride) * 50f * step;
        bool air = !Runner.Grounded && !Runner.WallRunning;
        legL.localRotation = Quaternion.Euler(air ? -50f : swing, 0, 0);
        legR.localRotation = Quaternion.Euler(air ? 25f : -swing, 0, 0);
        armL.localRotation = toss > 0f ? Quaternion.Euler(Mathf.Lerp(-40f, -170f, toss / TossTime), 0, 0) : Quaternion.Euler(air ? -120f : -swing, 0, air ? -20f : 0f);
        armR.localRotation = Quaternion.Euler(-90f - Pitch, 0, 0); // pointing the can
        body.localRotation = Quaternion.Euler(speed * 7f, 0, tilt * 1.5f);
        CatchLight(dt);
    }

    /// <summary>The paint around us lights us up, from the side where most of it is.</summary>
    void CatchLight(float dt)
    {
        var chest = transform.position + Vector3.up * 1.2f;
        var c = view.Glow.At(chest, SprayNight.Paint[0], SprayNight.Paint[1], out var from);
        float much = c.maxColorComponent, k = dt <= 0f ? 1f : 1f - Mathf.Exp(-8f * dt);
        if (much > 0.01f) glow.color = Color.Lerp(glow.color, c / much, k);
        glow.intensity = Mathf.Lerp(glow.intensity, Mathf.Min(much * 0.55f, 1.6f), k);
        glow.transform.position = Vector3.Lerp(glow.transform.position, chest + from * 1.3f, k);
    }

    // ---------------------------------------------------------------- spraying

    void Spray(FpsInput input, float dt)
    {
        var from = cam.transform.position;
        var dir = cam.transform.forward;
        bool hit = map.Raycast(from, dir, Range, out var at, out var on);
        var grid = on != null ? on.Grid : map.Grid;
        Aiming = !hit ? Aim.Nothing : AimAt(grid, at.Index);
        ShowFrame(at, on != null ? on.At : Vector3.zero);

        // A quick click between two sprays still counts.
        queued = !scenario.IsPlaying ? 0f : input.Fire && !fireHeld ? SprayInterval : queued - dt;
        fireHeld = input.Fire;
        cooldown -= dt;
        if (!input.Fire && queued <= 0f || cooldown > 0f) return;
        cooldown = SprayInterval;
        queued = 0f;
        squirt = 1f;
        Sfx.Play(Sound.Spray, 0.3f);
        Jet(hit ? at.Point : from + dir * Range);
        if (!hit) return;
        Fx.Burst(scenario.transform, at.Point + at.Normal * 0.05f, paint, 5, 2.6f, 0.02f, 0.4f, 7f, glow: true, bias: at.Normal * 1.5f);

        bool rivals = Aiming == Aim.Rivals;
        if (!grid.Paint(at.Index, Index)) return;
        (on != null ? scenario.ViewOf(on) : view).Repaint(at.Index);
        Stole = rivals;
        HitMark = 0.14f;
        if (!rivals) return;
        Sfx.Play(Sound.Splat, 0.45f);
        Fx.Burst(scenario.transform, at.Point + at.Normal * 0.05f, SprayNight.Paint[1 - Index], 7, 3.5f, 0.035f, 0.5f, 9f, glow: true, bias: at.Normal * 1.5f);
    }

    /// <summary>A paint bomb, once for each press.</summary>
    void Throw(FpsInput input)
    {
        bool pressed = input.Aim && !throwHeld;
        throwHeld = input.Aim;
        if (!pressed || !scenario.IsPlaying) return;
        if (scenario.Bombs.Throw(Index, cam.transform.position, cam.transform.forward) == null) { Sfx.Play(Sound.Empty, 0.25f); return; }
        toss = TossTime;
        dip = Mathf.Max(dip, 0.05f);
        Sfx.Play(Sound.Dash, 0.5f, 0.8f);
    }

    /// <summary>Mist from the can, and drops that fly along with it.</summary>
    void Jet(Vector3 to)
    {
        var start = nozzle.position;
        Fx.Tracer(scenario.transform, start, to, UI.Alpha(paint, 0.3f), 0.022f, 0.05f);
        for (int i = 0; i < 5; i++)
        {
            var way = to - start;
            float t = Random.Range(0.1f, 0.8f), life = 0.16f;
            var spread = Random.insideUnitSphere * (way.magnitude * 0.05f);
            Fx.Ember(scenario.transform, start + way * t + spread * t, Color.Lerp(paint, SprayNight.Neon[Index], Random.value), Random.Range(0.03f, 0.08f), life, (way + spread) * ((1f - t) / life));
        }
    }

    Aim AimAt(VoxelGrid grid, int index)
    {
        if (!grid.Paintable(index)) return Aim.Fixed;
        int owner = grid.Owner(index);
        return owner < 0 ? Aim.Bare : owner == Index ? Aim.Mine : Aim.Rivals;
    }

    /// <summary>corner: where the blocks it's one of begin.</summary>
    void ShowFrame(VoxelHit at, Vector3 corner)
    {
        bool on = Aiming == Aim.Bare || Aiming == Aim.Rivals;
        if (frame.gameObject.activeSelf != on) frame.gameObject.SetActive(on);
        if (!on) return;
        frame.position = corner + new Vector3(at.X + 0.5f, at.Y + 0.5f, at.Z + 0.5f) + at.Normal * 0.51f;
        frame.rotation = Quaternion.LookRotation(at.Normal, Mathf.Abs(at.Normal.y) > 0.5f ? Vector3.forward : Vector3.up);
        if (framed == Aiming) return;
        framed = Aiming;
        foreach (var r in frame.GetComponentsInChildren<Renderer>()) r.material.color = Aiming == Aim.Bare ? Color.white : SprayNight.Gold;
    }
}
