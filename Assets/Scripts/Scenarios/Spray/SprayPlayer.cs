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
    const float SprayInterval = 0.09f, MaxPitch = 88f, EyeHeight = 1.55f, FallTime = 1.1f, WallTilt = 11f;
    static readonly Color Skin = new Color(0.87f, 0.7f, 0.56f), Denim = new Color(0.24f, 0.25f, 0.29f), Steel = new Color(0.82f, 0.83f, 0.84f);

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
    /// <summary>0..1: how far the view has whited out after falling into the clouds.</summary>
    public float Fallen => fall <= 0f ? 0f : Mathf.Clamp01((FallTime - fall) / 0.45f);
    /// <summary>Raised when put back after a fall.</summary>
    public System.Action Respawned;

    SprayRush scenario;
    SprayMap map;
    VoxelView view;
    Camera cam;
    Transform body, legL, legR, armL, armR, can, nozzle, frame;
    Color paint;
    Vector3 safe;
    float fall, safeTimer, cooldown, queued, squirt, dip, tilt, stride, landTimer;
    bool fireHeld;
    Aim framed;

    public void Init(SprayRush s, SprayMap m, VoxelView v, int index)
    {
        scenario = s; map = m; view = v; Index = index;
        paint = Make.PlayerColors[index];
        Runner = new SprayRunner(m.Grid, m.Spawns[index]);
        safe = m.Spawns[index];
        var middle = new Vector3(SprayMap.Size * 0.5f, 0, SprayMap.Size * 0.5f) - safe;
        Yaw = Mathf.Atan2(middle.x, middle.z) * Mathf.Rad2Deg;
        BuildView();
        BuildBody();
        BuildFrame();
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

    static Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 size, Color color, float gloss = 0.15f)
    {
        return Make.Look(Make.Prim(type, parent, pos, size, color, "Part", collider: false), gloss).transform;
    }

    static void SetLayer(Transform root, int layer)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    void BuildView()
    {
        cam = Make.Cam(transform, "Eyes", SprayRush.Haze);
        cam.gameObject.AddComponent<PlayerView>().Player = Index;
        cam.fieldOfView = 80f;
        cam.nearClipPlane = 0.08f;
        cam.farClipPlane = 1200f;
        cam.cullingMask = ~(1 << Make.PrivateLayer(1 - Index)); // our own body is only for the rival to see
        cam.GetComponent<PostFx>().Set(0.3f, 0.93f, 0.28f, 1.12f, 0.2f);

        can = Pivot(cam.transform, Vector3.zero, "Can");
        Part(PrimitiveType.Cylinder, can, Vector3.zero, new Vector3(0.085f, 0.085f, 0.085f), Steel, 0.6f);
        Part(PrimitiveType.Cylinder, can, new Vector3(0, -0.005f, 0), new Vector3(0.088f, 0.05f, 0.088f), paint, 0.5f);
        Part(PrimitiveType.Cylinder, can, new Vector3(0, 0.095f, 0), new Vector3(0.06f, 0.012f, 0.06f), Steel, 0.6f);
        Part(PrimitiveType.Cylinder, can, new Vector3(0, 0.118f, 0), new Vector3(0.03f, 0.016f, 0.03f), paint);
        Part(PrimitiveType.Cube, can, new Vector3(0.015f, -0.03f, -0.045f), new Vector3(0.11f, 0.11f, 0.05f), Skin);
        Part(PrimitiveType.Cube, can, new Vector3(-0.012f, 0.132f, -0.02f), new Vector3(0.028f, 0.02f, 0.075f), Skin); // finger on the button
        Part(PrimitiveType.Cube, can, new Vector3(0.045f, -0.12f, -0.16f), new Vector3(0.12f, 0.12f, 0.26f), Make.Shade(paint, 0.7f)).localRotation = Quaternion.Euler(-32f, -12f, 0);
        nozzle = Pivot(can, new Vector3(0, 0.12f, 0.03f), "Nozzle");
        foreach (var r in can.GetComponentsInChildren<Renderer>()) Make.NoShadow(r.gameObject);
        SetLayer(can, Make.PrivateLayer(Index));
    }

    void BuildBody()
    {
        body = Pivot(transform, Vector3.zero, "Body");
        legL = Pivot(body, new Vector3(-0.13f, 0.72f, 0), "Leg");
        legR = Pivot(body, new Vector3(0.13f, 0.72f, 0), "Leg");
        foreach (var leg in new[] { legL, legR })
        {
            Part(PrimitiveType.Cube, leg, new Vector3(0, -0.3f, 0), new Vector3(0.2f, 0.6f, 0.22f), Denim);
            Part(PrimitiveType.Cube, leg, new Vector3(0, -0.65f, 0.04f), new Vector3(0.21f, 0.14f, 0.32f), Color.Lerp(paint, Color.white, 0.6f));
        }
        Part(PrimitiveType.Cube, body, new Vector3(0, 1f, 0), new Vector3(0.5f, 0.58f, 0.28f), paint);
        Part(PrimitiveType.Cube, body, new Vector3(0, 1.02f, -0.2f), new Vector3(0.34f, 0.42f, 0.14f), Make.Shade(paint, 0.55f)); // backpack
        Part(PrimitiveType.Cube, body, new Vector3(0, 1.49f, 0), new Vector3(0.36f, 0.36f, 0.36f), Skin);
        Part(PrimitiveType.Cube, body, new Vector3(0, 1.41f, 0.01f), new Vector3(0.38f, 0.16f, 0.38f), Make.Shade(paint, 0.7f)); // bandana
        Part(PrimitiveType.Cube, body, new Vector3(0, 1.66f, 0), new Vector3(0.4f, 0.12f, 0.4f), paint); // cap
        Part(PrimitiveType.Cube, body, new Vector3(0, 1.62f, 0.27f), new Vector3(0.36f, 0.04f, 0.18f), paint);
        foreach (float x in new[] { -0.08f, 0.08f }) Part(PrimitiveType.Cube, body, new Vector3(x, 1.54f, 0.18f), new Vector3(0.05f, 0.06f, 0.02f), new Color(0.1f, 0.1f, 0.12f));

        armL = Pivot(body, new Vector3(-0.33f, 1.24f, 0), "Arm");
        armR = Pivot(body, new Vector3(0.33f, 1.24f, 0), "Arm");
        foreach (var arm in new[] { armL, armR })
        {
            Part(PrimitiveType.Cube, arm, new Vector3(0, -0.2f, 0), new Vector3(0.16f, 0.4f, 0.18f), Make.Shade(paint, 0.85f));
            Part(PrimitiveType.Cube, arm, new Vector3(0, -0.46f, 0), new Vector3(0.14f, 0.14f, 0.15f), Skin);
        }
        Part(PrimitiveType.Cylinder, armR, new Vector3(0, -0.52f, 0.1f), new Vector3(0.11f, 0.12f, 0.11f), Steel, 0.6f).localRotation = Quaternion.Euler(90, 0, 0);
        SetLayer(body, Make.PrivateLayer(1 - Index));
    }

    /// <summary>Outline around the side of the block we're pointing at. Only we can see it.</summary>
    void BuildFrame()
    {
        frame = Pivot(scenario.transform, Vector3.zero, "Frame");
        for (int i = 0; i < 4; i++)
        {
            float s = i % 2 == 0 ? -0.48f : 0.48f;
            Make.Glow(PrimitiveType.Cube, frame, i < 2 ? new Vector3(s, 0, 0) : new Vector3(0, s, 0), i < 2 ? new Vector3(0.045f, 1f, 0.02f) : new Vector3(1f, 0.045f, 0.02f), Color.white, "Edge");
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
        dip = Mathf.Lerp(dip, 0f, 1f - Mathf.Exp(-9f * dt));
        squirt = Mathf.Lerp(squirt, 0f, 1f - Mathf.Exp(-16f * dt));
        var input = scenario.IsPlaying ? Controls.Fps(Index) : default(FpsInput);

        Yaw = Mathf.Repeat(Yaw + input.Look.x, 360f);
        Pitch = Mathf.Clamp(Pitch + input.Look.y, -MaxPitch, MaxPitch);

        if (fall > 0f)
        {
            fall -= dt;
            input = default;
            if (fall <= 0f) { Runner.Place(safe); dip = 0.25f; Respawned?.Invoke(); }
        }
        else
        {
            React(Runner.Step(input, Yaw, dt));
            RememberSafe(dt);
            if (Runner.Feet.y < SprayMap.CloudTop) FallIn();
        }

        Pose(dt, input.Look);
        Spray(input, dt); // after the camera has moved, so paint lands exactly under the crosshair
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
            Fx.Burst(scenario.transform, feet + Vector3.up * 0.3f, new Color(0.9f, 0.88f, 0.84f), 6, 3f, 0.09f, 0.4f, 8f);
        }
        if ((did & SprayRunner.Did.Bounce) != 0)
        {
            Sfx.Play(Sound.Spring, 0.6f);
            Fx.Shockwave(scenario.transform, feet + Vector3.up * 0.05f, new Color(1f, 0.9f, 0.3f, 0.6f), 0.3f, 1.4f);
        }
        if ((did & SprayRunner.Did.Land) != 0 && landTimer <= 0f)
        {
            landTimer = 0.2f;
            dip = Mathf.Clamp(Runner.Impact * 0.013f, 0.04f, 0.3f);
            Sfx.Play(Sound.Land, Mathf.Clamp01(Runner.Impact / 25f));
            if (Runner.Impact > 12f) Fx.Burst(scenario.transform, feet, new Color(0.9f, 0.88f, 0.84f), 8, 3.5f, 0.1f, 0.4f, 8f);
        }
    }

    /// <summary>Note a place to come back to after a fall: the last block we properly stood on.</summary>
    void RememberSafe(float dt)
    {
        safeTimer = Runner.Grounded ? safeTimer + dt : 0f;
        if (safeTimer < 0.12f) return;
        int spot = map.Nav.SpotUnder(Runner.Feet);
        if (spot >= 0 && Mathf.Abs(map.Nav.Spots[spot].y - Runner.Feet.y) < 0.1f) safe = map.Nav.Spots[spot];
    }

    void FallIn()
    {
        fall = FallTime;
        Sfx.Play(Sound.Dash, 0.6f, 0.6f);
        Fx.Burst(scenario.transform, Runner.Feet + Vector3.up * 0.4f, Color.white, 14, 6f, 0.4f, 0.8f, 6f);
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
        armL.localRotation = Quaternion.Euler(air ? -120f : -swing, 0, air ? -20f : 0f);
        armR.localRotation = Quaternion.Euler(-90f - Pitch, 0, 0); // pointing the can
        body.localRotation = Quaternion.Euler(speed * 7f, 0, tilt * 1.5f);
    }

    // ---------------------------------------------------------------- spraying

    void Spray(FpsInput input, float dt)
    {
        var from = cam.transform.position;
        var dir = cam.transform.forward;
        bool hit = map.Grid.Raycast(from, dir, Range, out var at);
        Aiming = !hit || fall > 0f ? Aim.Nothing : AimAt(at.Index);
        ShowFrame(at);

        // A quick click between two sprays still counts.
        queued = !scenario.IsPlaying ? 0f : input.Fire && !fireHeld ? SprayInterval : queued - dt;
        fireHeld = input.Fire;
        cooldown -= dt;
        if (!input.Fire && queued <= 0f || cooldown > 0f || fall > 0f) return;
        cooldown = SprayInterval;
        queued = 0f;
        squirt = 1f;
        Sfx.Play(Sound.Spray, 0.3f);
        Fx.Tracer(scenario.transform, nozzle.position, hit ? at.Point : from + dir * Range, UI.Alpha(paint, 0.35f), 0.03f, 0.05f);
        if (!hit) return;
        Fx.Burst(scenario.transform, at.Point + at.Normal * 0.05f, paint, 4, 2.6f, 0.045f, 0.4f, 7f, glow: true, bias: at.Normal * 1.5f);

        bool rivals = Aiming == Aim.Rivals;
        if (!map.Grid.Paint(at.Index, Index)) return;
        view.Repaint(at.Index);
        Stole = rivals;
        HitMark = 0.14f;
        if (!rivals) return;
        Sfx.Play(Sound.Splat, 0.45f);
        Fx.Burst(scenario.transform, at.Point + at.Normal * 0.05f, Make.PlayerColors[1 - Index], 5, 3.5f, 0.06f, 0.5f, 9f, bias: at.Normal * 1.5f);
    }

    Aim AimAt(int index)
    {
        if (!map.Grid.Paintable(index)) return Aim.Fixed;
        int owner = map.Grid.Owner(index);
        return owner < 0 ? Aim.Bare : owner == Index ? Aim.Mine : Aim.Rivals;
    }

    void ShowFrame(VoxelHit at)
    {
        bool on = Aiming == Aim.Bare || Aiming == Aim.Rivals;
        if (frame.gameObject.activeSelf != on) frame.gameObject.SetActive(on);
        if (!on) return;
        frame.position = new Vector3(at.X + 0.5f, at.Y + 0.5f, at.Z + 0.5f) + at.Normal * 0.51f;
        frame.rotation = Quaternion.LookRotation(at.Normal, Mathf.Abs(at.Normal.y) > 0.5f ? Vector3.forward : Vector3.up);
        if (framed == Aiming) return;
        framed = Aiming;
        foreach (var r in frame.GetComponentsInChildren<Renderer>()) r.material.color = Aiming == Aim.Bare ? Color.white : UI.Accent;
    }
}
