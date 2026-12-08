using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Top-down 3D. Two sumo blobs on a shrinking ring above dark water, lit by lanterns.
/// Knock your rival off. On time-out, whoever is closer to the center wins.
/// </summary>
public class SumoRing : Scenario
{
    public override string Title => "Sumo Ring";
    public override string Instructions => "Ram your rival off the ring before it shrinks away. Dash for a big hit — but don't fly off the edge yourself. At time-out, closest to the center wins.";
    public override string ControlsHint => "P1: W A S D move, Space dash      P2: Arrows move, Enter dash";
    public override float TimeLimit => 40f;

    const float StartRadius = 8f, EndRadius = 3f;
    const int RimSegments = 44;
    static readonly Color Clay = new Color(0.86f, 0.71f, 0.52f);
    static readonly Color Straw = new Color(0.95f, 0.88f, 0.64f), StrawDark = new Color(0.74f, 0.62f, 0.4f);
    static readonly Color Danger = new Color(1f, 0.22f, 0.18f);
    static readonly Color Warm = new Color(1f, 0.72f, 0.38f);

    readonly SumoBall[] players = new SumoBall[2];
    readonly List<Renderer> rim = new List<Renderer>();
    Transform ring, pedestal;
    Camera cam;

    public float CurrentRadius => Mathf.Lerp(StartRadius, EndRadius, Progress);

    public override void BuildWorld()
    {
        var fog = new Color(0.06f, 0.05f, 0.12f);
        Make.Atmosphere(new Color(0.34f, 0.32f, 0.52f), new Color(0.2f, 0.16f, 0.26f), new Color(0.06f, 0.05f, 0.08f), fog, 0.012f);
        Make.Sun(transform, new Color(0.75f, 0.82f, 1f), 0.8f, new Vector3(62, -35, 0));

        cam = Make.Cam(transform, "Camera", fog);
        cam.fieldOfView = 50;
        PlaceCamera();

        // Dark glossy water far below.
        Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, -6, 0), new Vector3(140, 0.2f, 140), new Color(0.04f, 0.1f, 0.2f), "Water", collider: false), 0.95f);

        // Lantern pillars standing in the water.
        for (int i = 0; i < 8; i++)
        {
            float a = (i * 45f + 22.5f) * Mathf.Deg2Rad;
            var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 12.5f;
            Make.Prim(PrimitiveType.Cylinder, transform, p + Vector3.up * -2f, new Vector3(0.7f, 4f, 0.7f), new Color(0.26f, 0.15f, 0.1f), "Pillar", collider: false);
            Make.Prim(PrimitiveType.Cube, transform, p + Vector3.up * 2.05f, new Vector3(1.2f, 0.18f, 1.2f), new Color(0.62f, 0.12f, 0.1f), "Cap", collider: false);
            Make.Glow(PrimitiveType.Sphere, transform, p + Vector3.up * 2.6f, Vector3.one * 0.75f, Warm, "Lantern");
            Make.Glow(PrimitiveType.Sphere, transform, p + Vector3.up * 2.6f, Vector3.one * 1.4f, UI.Alpha(Warm, 0.18f), "Halo");
            if (i % 2 == 0) Make.Lamp(transform, p + Vector3.up * 2.6f, Warm, 14f, 1.8f);
        }

        pedestal = Make.Prim(PrimitiveType.Cylinder, transform, Vector3.zero, Vector3.one, new Color(0.34f, 0.28f, 0.26f), "Pedestal", collider: false).transform;

        // The ring: cylinder primitives come with a capsule collider; swap for an accurate mesh collider.
        var ringGo = Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, Vector3.zero, Vector3.one, Clay, "Ring"), 0.12f);
        Make.StripCollider(ringGo);
        ringGo.AddComponent<MeshCollider>();
        ring = ringGo.transform;

        for (int s = -1; s <= 1; s += 2)
            Make.NoShadow(Make.Prim(PrimitiveType.Cube, transform, new Vector3(s * 1.6f, 0.01f, 0), new Vector3(0.14f, 0.02f, 1.4f), new Color(0.97f, 0.95f, 0.9f), "StartLine", collider: false));

        for (int i = 0; i < RimSegments; i++)
            rim.Add(Make.Prim(PrimitiveType.Cube, transform, Vector3.zero, Vector3.one, i % 2 == 0 ? Straw : StrawDark, "Rim", collider: false).GetComponent<Renderer>());

        SetRadius(StartRadius);

        for (int p = 0; p < 2; p++)
        {
            var go = Make.Prim(PrimitiveType.Sphere, transform, new Vector3(p == 0 ? -2.6f : 2.6f, 0.6f, 0), Vector3.one * 1.2f, Make.PlayerColors[p], Make.PlayerName(p));
            go.GetComponent<Renderer>().enabled = false; // physics only; the visible fighter follows it
            var rb = go.AddComponent<Rigidbody>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.sleepThreshold = 0f; // never sleep, or a resting ball would float when the ring shrinks
            players[p] = go.AddComponent<SumoBall>();
            players[p].Init(this, p, cam, BuildFighter(p));
        }
    }

    Transform BuildFighter(int p)
    {
        var root = new GameObject(Make.PlayerName(p) + " Visual").transform;
        root.SetParent(transform, false);
        var c = Make.PlayerColors[p];
        var dark = Make.Shade(c, 0.4f);

        Make.Look(Make.Prim(PrimitiveType.Sphere, root, Vector3.zero, Vector3.one * 1.2f, c, "Body", collider: false), 0.65f);
        Make.Prim(PrimitiveType.Cylinder, root, new Vector3(0, -0.14f, 0), new Vector3(1.22f, 0.07f, 1.22f), dark, "Belt", collider: false);
        Make.Prim(PrimitiveType.Cube, root, new Vector3(0, -0.14f, -0.6f), Vector3.one * 0.24f, dark, "Knot", collider: false);
        for (int s = -1; s <= 1; s += 2)
        {
            Make.Look(Make.Prim(PrimitiveType.Sphere, root, new Vector3(s * 0.21f, 0.18f, 0.48f), Vector3.one * 0.3f, Color.white, "Eye", collider: false), 0.8f);
            Make.Prim(PrimitiveType.Sphere, root, new Vector3(s * 0.21f, 0.18f, 0.61f), Vector3.one * 0.15f, new Color(0.05f, 0.05f, 0.08f), "Pupil", collider: false);
            var brow = Make.Prim(PrimitiveType.Cube, root, new Vector3(s * 0.22f, 0.37f, 0.5f), new Vector3(0.28f, 0.06f, 0.08f), dark, "Brow", collider: false);
            brow.transform.localRotation = Quaternion.Euler(0, 0, s * 18f); // angry
        }
        return root;
    }

    void SetRadius(float r)
    {
        ring.localScale = new Vector3(r * 2, 0.25f, r * 2);
        ring.localPosition = new Vector3(0, -0.25f, 0);
        pedestal.localScale = new Vector3(r * 1.75f, 2.9f, r * 1.75f);
        pedestal.localPosition = new Vector3(0, -3.4f, 0);

        float rr = r - 0.16f, length = 2f * Mathf.PI * rr / RimSegments * 0.9f;
        for (int i = 0; i < RimSegments; i++)
        {
            float a = i * Mathf.PI * 2f / RimSegments;
            var t = rim[i].transform;
            t.localPosition = new Vector3(Mathf.Cos(a) * rr, 0.07f, Mathf.Sin(a) * rr);
            t.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)));
            t.localScale = new Vector3(0.28f, 0.16f, length);
        }
    }

    void PlaceCamera()
    {
        cam.transform.localPosition = Vector3.Lerp(new Vector3(0, 16, -12.5f), new Vector3(0, 10.5f, -8f), Progress);
        cam.transform.LookAt(transform.position + new Vector3(0, -0.5f, 0.6f));
    }

    protected override void Tick()
    {
        SetRadius(CurrentRadius);
        PlaceCamera();

        // The rope glows red as the ring gets dangerously small.
        float danger = Mathf.InverseLerp(0.55f, 1f, Progress) * (0.5f + 0.5f * Mathf.Sin(Time.time * 8f));
        for (int i = 0; i < rim.Count; i++)
            rim[i].material.color = Color.Lerp(i % 2 == 0 ? Straw : StrawDark, Danger, danger);

        bool out0 = players[0].transform.position.y < -2f, out1 = players[1].transform.position.y < -2f;
        if (out0 && out1) DeclareWinner(-1);
        else if (out0) DeclareWinner(1);
        else if (out1) DeclareWinner(0);
    }

    protected override int DecideOnTimeout()
    {
        float d0 = Flat(players[0].transform.position).magnitude, d1 = Flat(players[1].transform.position).magnitude;
        if (Mathf.Abs(d0 - d1) < 0.25f) return -1;
        return d0 < d1 ? 0 : 1;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

    // ---------------------------------------------------------------- HUD

    public override float[] HudData() => new[] { players[0].DashReady, players[1].DashReady };

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < 2) return;
        for (int i = 0; i < 2; i++)
        {
            var c = Make.PlayerColors[i];
            bool ready = d[i] >= 1f;
            var r = new Rect(i == 0 ? 40 : UI.W - 360, UI.H - 110, 320, 70);
            UI.Panel(r, UI.Dark);
            UI.Text(new Rect(r.x + 18, r.y, 100, r.height), "DASH", 24, ready ? c : UI.Muted, TextAnchor.MiddleLeft);
            UI.Bar(new Rect(r.x + 110, r.y + 22, 190, 26), d[i], ready ? c : Make.Shade(c, 0.5f));
        }
    }

    // ---------------------------------------------------------------- Bot

    float botWobble, botWobbleTimer;

    public override int BotThink(int p)
    {
        var me = Flat(players[p].transform.position);
        var foe = Flat(players[1 - p].transform.position);
        var toFoe = foe - me;

        // Easy bots steer sloppily.
        botWobbleTimer -= Time.deltaTime;
        if (botWobbleTimer <= 0f) { botWobbleTimer = 0.5f; botWobble = Random.Range(-1f, 1f) * Bot.BySkill(50f, 5f); }

        int m = 0;
        Vector3 move;
        if (me.magnitude > CurrentRadius - Bot.BySkill(0.8f, 1.8f))
        {
            move = -me; // too close to the edge: get back to the middle
        }
        else
        {
            // Get between the rival and the center, then charge outward through them.
            var outward = foe.sqrMagnitude > 0.01f ? foe.normalized : toFoe.normalized;
            bool lined = Vector3.Dot(toFoe.normalized, outward) > 0.6f;
            move = lined ? toFoe : (foe - outward * 1.8f) - me;
            if (lined && toFoe.magnitude < 4f && Random.value < Bot.BySkill(0.02f, 0.15f)) m |= Bot.Tap(Controls.Action);
        }
        move = Quaternion.Euler(0, botWobble, 0) * move;
        return m | Bot.Dir(new Vector2(move.x, move.z));
    }
}

public class SumoBall : MonoBehaviour
{
    const float MaxSpeed = 7.5f, Accel = 32f, TurnAccel = 55f, Brake = 22f, KnockedAccel = 9f;
    const float DashSpeed = 14f, DashCooldown = 0.9f, BumpBoost = 0.9f;
    public int Index { get; private set; }
    public float DashReady => 1f - Mathf.Clamp01(dashTimer / DashCooldown);

    SumoRing scenario;
    Rigidbody rb;
    Camera cam;
    Transform visual;
    float dashTimer, trailTime, trailTick, yaw, squash;
    bool splashed;

    public void Init(SumoRing s, int index, Camera camera, Transform fighter)
    {
        scenario = s; Index = index; cam = camera; visual = fighter;
        rb = GetComponent<Rigidbody>();
        yaw = index == 0 ? 90f : -90f; // face each other
    }

    Vector3 InputDir() => new Vector3(Controls.Horizontal(Index), 0, Controls.Vertical(Index)).normalized;

    void Update()
    {
        float dt = Time.deltaTime;
        if (scenario.IsPlaying)
        {
            dashTimer -= dt;
            if (Controls.ActionPressed(Index) && dashTimer <= 0f)
            {
                var dir = InputDir();
                if (dir == Vector3.zero) { dir = rb.Vel(); dir.y = 0; dir = dir.normalized; }
                if (dir == Vector3.zero) dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                // Snap straight into the dash direction (no fighting existing momentum).
                rb.SetVel(dir * DashSpeed + Vector3.up * rb.Vel().y);
                dashTimer = DashCooldown;
                trailTime = 0.3f;
                Sfx.Play(Sound.Dash);
                Fx.Shockwave(scenario.transform, transform.position + Vector3.down * 0.55f, UI.Alpha(Make.PlayerColors[Index], 0.5f), 0.3f, 1.4f, 0.3f);
                Fx.Shake(cam, 0.12f);
            }
        }

        // Dash trail.
        trailTime -= dt;
        trailTick -= dt;
        if (trailTime > 0f && trailTick <= 0f)
        {
            trailTick = 0.025f;
            Fx.Burst(scenario.transform, transform.position, Make.PlayerColors[Index], 1, 1f, 0.3f, 0.35f, 0f, glow: true);
        }

        // The visible fighter follows the physics ball, faces where it's going, wobbles and squashes.
        var v = rb.Vel();
        var flat = new Vector3(v.x, 0, v.z);
        if (flat.sqrMagnitude > 0.3f) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-10f * dt));
        squash = Mathf.Lerp(squash, 0f, 1f - Mathf.Exp(-8f * dt));
        float bob = Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.08f * Mathf.Clamp01(flat.magnitude / 5f);
        visual.position = transform.position + Vector3.up * bob;
        visual.rotation = Quaternion.Euler(0, yaw, Mathf.Sin(Time.time * 14f) * 6f * Mathf.Clamp01(flat.magnitude / 5f));
        visual.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);

        if (!splashed && transform.position.y < -5.6f)
        {
            splashed = true;
            var at = new Vector3(transform.position.x, -5.8f, transform.position.z);
            Fx.Burst(scenario.transform, at, new Color(0.65f, 0.85f, 1f), 26, 10f, 0.25f, 1f, 20f, bias: Vector3.up * 2f);
            Fx.Shockwave(scenario.transform, at + Vector3.up * 0.15f, new Color(0.7f, 0.9f, 1f, 0.6f), 0.5f, 4f, 0.7f);
            Sfx.Play(Sound.Splash);
            Fx.Shake(cam, 0.45f);
        }
    }

    void FixedUpdate()
    {
        if (!scenario.IsPlaying) return;
        // Responsive steering: accelerate toward the wished velocity, turn/brake hard, but let
        // knockback (speed above max) carry so bumps still send you flying.
        var vel = rb.Vel(); var flat = new Vector3(vel.x, 0, vel.z);
        var input = InputDir();
        var wish = input * MaxSpeed;
        float accel;
        if (flat.magnitude > MaxSpeed + 0.5f) accel = KnockedAccel;
        else if (input == Vector3.zero) accel = Brake;
        else accel = Vector3.Dot(flat, wish) < 0f ? TurnAccel : Accel;
        var change = Vector3.ClampMagnitude(wish - flat, accel * Time.fixedDeltaTime);
        rb.AddForce(change, ForceMode.VelocityChange);
    }

    void OnCollisionEnter(Collision c)
    {
        var other = c.collider.GetComponent<SumoBall>();
        if (other == null) return;
        float speed = c.relativeVelocity.magnitude;
        var dir = other.transform.position - transform.position; dir.y = 0;
        other.rb.AddForce(dir.normalized * speed * BumpBoost, ForceMode.Impulse); // extra punch
        squash = Mathf.Clamp(speed * 0.035f, 0.05f, 0.35f);

        if (Index != 0 || speed < 1.5f) return; // effects once per hit
        var point = c.GetContact(0).point;
        Fx.Burst(scenario.transform, point, new Color(1f, 0.92f, 0.6f), (int)Mathf.Clamp(speed * 2f, 4, 20), speed * 1.3f, 0.12f, 0.45f, 10f, glow: true);
        Fx.Shockwave(scenario.transform, new Vector3(point.x, 0.04f, point.z), new Color(1, 1, 1, 0.5f), 0.3f, 1.2f + speed * 0.15f, 0.3f);
        Fx.Shake(cam, Mathf.Clamp01(speed / 12f) * 0.6f);
        Sfx.Play(Sound.Bump, 0.35f + Mathf.Clamp01(speed / 10f));
    }
}
