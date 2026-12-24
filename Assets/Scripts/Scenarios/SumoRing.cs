using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Top-down 3D. Two sumo blobs on a shrinking ring above dark water, lit by lanterns.
/// Knock your rival off. On time-out, whoever is closer to the center wins.
/// </summary>
public class SumoRing : Scenario
{
    public override string Title => "Sumo Ring";
    public override Briefing Briefing => new Briefing
    {
        View = "Top-down",
        Goal = "Knock your rival off the ring.",
        TimeUp = "Closest to the center wins",
        Rules = new[]
        {
            ("The ring shrinks", "It never stops, and hits get harder as it does."),
            ("Dash", "Tap to charge at your rival. The next one takes about a second."),
            ("Dig in", "Keep holding after a dash and hits push you much less, but you barely move."),
            ("Rice ball", $"One turns up every few seconds. It makes you giant for {SumoBall.GiantTime:0} seconds: heavier, and harder to push."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Dash", "[Space]", "[Enter]", "[A]"),
            new Briefing.Binding("Dig in", "Hold [Space]", "Hold [Enter]", "Hold [A]"),
        },
    };
    public override float TimeLimit => 40f;

    const float StartRadius = 8f, EndRadius = 3f;
    const int RimSegments = 44;
    static readonly Color Clay = new Color(0.86f, 0.71f, 0.52f);
    static readonly Color Straw = new Color(0.95f, 0.88f, 0.64f), StrawDark = new Color(0.74f, 0.62f, 0.4f);
    static readonly Color Danger = new Color(1f, 0.22f, 0.18f);
    static readonly Color Warm = new Color(1f, 0.72f, 0.38f);

    readonly SumoBall[] players = new SumoBall[2];
    readonly List<Renderer> rim = new List<Renderer>();
    readonly List<Transform> floaters = new List<Transform>();
    Transform ring, inner, pedestal, orb;
    Camera cam;
    Vector3 focus;
    float orbTimer = 7f, crumbTimer;

    public float CurrentRadius => Mathf.Lerp(StartRadius, EndRadius, Progress);

    public override void BuildWorld()
    {
        var fog = new Color(0.06f, 0.05f, 0.12f);
        Make.Atmosphere(new Color(0.34f, 0.32f, 0.52f), new Color(0.2f, 0.16f, 0.26f), new Color(0.06f, 0.05f, 0.08f), fog, 0.012f);
        Make.Sun(transform, new Color(0.75f, 0.82f, 1f), 0.8f, new Vector3(62, -35, 0));

        cam = Make.Cam(transform, "Camera", fog);
        cam.fieldOfView = 50;
        cam.GetComponent<PostFx>().Set(0.8f, 0.86f, 0.4f, 1.12f, 0.3f);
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

        BuildScenery();

        pedestal = Make.Prim(PrimitiveType.Cylinder, transform, Vector3.zero, Vector3.one, new Color(0.34f, 0.28f, 0.26f), "Pedestal", collider: false).transform;

        // The ring: cylinder primitives come with a capsule collider; swap for an accurate mesh collider.
        var ringGo = Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, Vector3.zero, Vector3.one, Clay, "Ring"), 0.12f);
        Make.StripCollider(ringGo);
        ringGo.AddComponent<MeshCollider>();
        ring = ringGo.transform;
        inner = Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, Vector3.zero, Vector3.one, Color.Lerp(Clay, Color.white, 0.18f), "InnerRing", collider: false), 0.12f).transform;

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

    void BuildScenery()
    {
        // The camera looks down, so the sky lives in the water: a moon reflection, stars and floating lanterns.
        var moon = new Color(0.8f, 0.88f, 1f);
        Make.Glow(PrimitiveType.Cylinder, transform, new Vector3(-13f, -5.88f, 15f), new Vector3(6f, 0.002f, 4.6f), UI.Alpha(moon, 0.34f), "MoonReflection");
        Make.Glow(PrimitiveType.Cylinder, transform, new Vector3(-13f, -5.89f, 15f), new Vector3(10f, 0.002f, 8f), UI.Alpha(moon, 0.05f), "MoonGlow");
        for (int i = 0; i < 6; i++)
            Make.Glow(PrimitiveType.Cube, transform, new Vector3(-13f + Random.Range(-1.2f, 1.2f), -5.88f, 11.5f - i * 1.1f), new Vector3(Random.Range(1f, 3f), 0.002f, 0.16f), UI.Alpha(moon, 0.35f - i * 0.05f), "Glint");
        for (int i = 0; i < 40; i++)
        {
            var at = Random.insideUnitCircle * 30f;
            Make.Glow(PrimitiveType.Cube, transform, new Vector3(at.x, -5.88f, at.y + 6f), new Vector3(0.09f, 0.002f, 0.09f), new Color(0.7f, 0.8f, 1f, Random.Range(0.3f, 0.9f)), "StarReflection");
        }

        // Paper lanterns drifting on the water.
        for (int i = 0; i < 12; i++)
        {
            float a = i * 30f * Mathf.Deg2Rad + Random.Range(-0.2f, 0.2f), d = Random.Range(10.5f, 19f);
            var boat = new GameObject("PaperLantern").transform;
            boat.SetParent(transform, false);
            boat.localPosition = new Vector3(Mathf.Cos(a) * d, -5.8f, Mathf.Sin(a) * d);
            Make.Prim(PrimitiveType.Cube, boat, Vector3.zero, new Vector3(0.9f, 0.08f, 0.9f), new Color(0.3f, 0.18f, 0.1f), "Raft", collider: false);
            Make.Glow(PrimitiveType.Cube, boat, new Vector3(0, 0.35f, 0), new Vector3(0.5f, 0.6f, 0.5f), Color.Lerp(Warm, new Color(1f, 0.4f, 0.3f), Random.value * 0.6f), "Paper");
            Make.Glow(PrimitiveType.Cylinder, boat, new Vector3(0, -0.06f, 0), new Vector3(2.6f, 0.002f, 2.6f), UI.Alpha(Warm, 0.13f), "Reflection");
            floaters.Add(boat);
        }

        // Torii gate at the far side.
        var red = new Color(0.72f, 0.16f, 0.12f);
        for (int s = -1; s <= 1; s += 2)
            Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(s * 3.4f, -4.5f, 14f), new Vector3(0.8f, 5f, 0.8f), red, "ToriiPost", collider: false);
        Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, -1.2f, 14f), new Vector3(8.6f, 0.5f, 0.6f), red, "ToriiBeam", collider: false);
        Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, 0.4f, 14f), new Vector3(11f, 0.6f, 1f), Make.Shade(red, 0.55f), "ToriiTop", collider: false);

        // Blossom petals on the wind.
        var petals = new GameObject("Petals").AddComponent<MoteEmitter>();
        petals.transform.SetParent(transform, false);
        petals.transform.localPosition = new Vector3(-3f, 5f, 2f);
        petals.Area = new Vector3(28f, 5f, 22f);
        petals.Size = new Vector3(0.16f, 0.02f, 0.11f);
        petals.Color = new Color(1f, 0.68f, 0.78f);
        petals.Wind = new Vector3(1.1f, -1f, -0.3f);
        petals.PerSecond = 7f; petals.Life = 7f; petals.Wander = 0.5f;
    }

    protected override void Update()
    {
        base.Update();
        for (int i = 0; i < floaters.Count; i++)
        {
            var t = floaters[i];
            t.RotateAround(transform.position, Vector3.up, 1.1f * Time.deltaTime);
            var at = t.localPosition;
            t.localPosition = new Vector3(at.x, -5.8f + Mathf.Sin(Time.time * 1.2f + i * 1.7f) * 0.07f, at.z);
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
            Make.Look(Make.Prim(PrimitiveType.Sphere, root, new Vector3(s * 0.21f, 0.3f, 0.43f), Vector3.one * 0.32f, Color.white, "Eye", collider: false), 0.8f);
            Make.Prim(PrimitiveType.Sphere, root, new Vector3(s * 0.21f, 0.35f, 0.55f), Vector3.one * 0.16f, new Color(0.05f, 0.05f, 0.08f), "Pupil", collider: false);
            var brow = Make.Prim(PrimitiveType.Cube, root, new Vector3(s * 0.22f, 0.5f, 0.42f), new Vector3(0.28f, 0.06f, 0.08f), dark, "Brow", collider: false);
            brow.transform.localRotation = Quaternion.Euler(0, 0, s * 18f); // angry
            Make.Look(Make.Prim(PrimitiveType.Sphere, root, new Vector3(s * 0.6f, -0.08f, 0.3f), Vector3.one * 0.32f, Color.Lerp(c, Color.white, 0.15f), "Hand", collider: false), 0.5f);
            Make.Glow(PrimitiveType.Sphere, root, new Vector3(s * 0.38f, 0.12f, 0.46f), new Vector3(0.16f, 0.1f, 0.05f), new Color(1f, 0.6f, 0.6f, 0.55f), "Cheek");
        }
        var hair = new Color(0.08f, 0.07f, 0.1f);
        Make.Look(Make.Prim(PrimitiveType.Sphere, root, new Vector3(0, 0.36f, -0.2f), new Vector3(0.84f, 0.5f, 0.7f), hair, "Hair", collider: false), 0.7f);
        Make.Prim(PrimitiveType.Sphere, root, new Vector3(0, 0.64f, -0.22f), new Vector3(0.24f, 0.2f, 0.34f), hair, "TopKnot", collider: false);
        return root;
    }

    void SetRadius(float r)
    {
        ring.localScale = new Vector3(r * 2, 0.25f, r * 2);
        ring.localPosition = new Vector3(0, -0.25f, 0);
        inner.localScale = new Vector3(r * 1.2f, 0.25f, r * 1.2f);
        inner.localPosition = new Vector3(0, -0.243f, 0);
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
        // Drift gently toward the action.
        var mid = players[0] != null && players[1] != null ? Flat(players[0].transform.position + players[1].transform.position) * 0.5f : Vector3.zero;
        focus = Vector3.Lerp(focus, Vector3.ClampMagnitude(mid, 5f) * 0.25f, 1f - Mathf.Exp(-3f * Time.deltaTime));
        cam.transform.localPosition = focus + Vector3.Lerp(new Vector3(0, 16, -12.5f), new Vector3(0, 10.5f, -8f), Progress);
        cam.transform.localRotation = Quaternion.LookRotation(focus + new Vector3(0, -0.5f, 0.6f) - cam.transform.localPosition);
    }

    protected override void Tick()
    {
        SetRadius(CurrentRadius);
        PlaceCamera();

        // The rope glows red as the ring gets dangerously small.
        float danger = Mathf.InverseLerp(0.55f, 1f, Progress) * (0.5f + 0.5f * Mathf.Sin(Time.time * 8f));
        for (int i = 0; i < rim.Count; i++)
            rim[i].material.color = Color.Lerp(i % 2 == 0 ? Straw : StrawDark, Danger, danger);

        // Bits of clay break off the shrinking edge.
        crumbTimer -= Time.deltaTime;
        if (crumbTimer <= 0f)
        {
            crumbTimer = Mathf.Lerp(0.22f, 0.07f, Progress);
            float a = Random.value * Mathf.PI * 2f;
            Fx.Burst(transform, new Vector3(Mathf.Cos(a), -0.02f, Mathf.Sin(a)) * CurrentRadius, Make.Shade(Clay, 0.8f), 2, 1.4f, 0.16f, 1.1f, 12f, bias: new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
        }

        TickOrb();

        bool out0 = players[0].transform.position.y < -2f, out1 = players[1].transform.position.y < -2f;
        if (out0 && out1) DeclareWinner(-1);
        else if (out0) DeclareWinner(1);
        else if (out1) DeclareWinner(0);
    }

    // ---------------------------------------------------------------- power-up: the giant rice ball

    void TickOrb()
    {
        if (orb == null)
        {
            orbTimer -= Time.deltaTime;
            if (orbTimer <= 0f && TimeLeft > 5f) SpawnOrb();
            return;
        }

        // Hover, and slide inward so the shrinking ring never strands it.
        var flat = Vector3.ClampMagnitude(Flat(orb.position), Mathf.Max(0f, CurrentRadius - 1.4f));
        orb.position = flat + Vector3.up * (0.75f + Mathf.Sin(Time.time * 4f) * 0.12f);
        orb.Rotate(0, 120f * Time.deltaTime, 0);

        SumoBall taker = null;
        foreach (var p in players)
        {
            float d = Flat(p.transform.position - orb.position).magnitude;
            if (p.transform.position.y > -0.5f && d < 1.15f && (taker == null || d < Flat(taker.transform.position - orb.position).magnitude)) taker = p;
        }
        if (taker == null) return;
        taker.Grow();
        Fx.Burst(transform, orb.position, new Color(1f, 0.9f, 0.5f), 22, 8f, 0.14f, 0.6f, 6f, glow: true);
        Fx.Shockwave(transform, Flat(orb.position) + Vector3.up * 0.05f, new Color(1f, 0.85f, 0.4f, 0.6f), 0.4f, 3f, 0.45f);
        Fx.Flash(transform, orb.position, new Color(1f, 0.85f, 0.5f), 9f, 4f, 0.4f);
        Destroy(orb.gameObject);
        orb = null;
        orbTimer = 9f;
    }

    void SpawnOrb()
    {
        // Equally far from both fighters, so it's always a fair race.
        Vector3 a = Flat(players[0].transform.position), b = Flat(players[1].transform.position), across = Flat(b - a);
        across = across.sqrMagnitude > 0.01f ? across.normalized : Vector3.right;
        var side = Vector3.Cross(Vector3.up, across) * (Random.value < 0.5f ? 1f : -1f);
        var mid = (a + b) * 0.5f;
        if (Vector3.Dot(mid, side) > 0f) side = -side; // toward the roomier half
        var at = Vector3.ClampMagnitude(mid + side * CurrentRadius * Random.Range(0.35f, 0.7f), CurrentRadius - 1.4f);

        orb = new GameObject("RiceBall").transform;
        orb.SetParent(transform, false);
        orb.position = at + Vector3.up * 0.75f;
        Make.Look(Make.Prim(PrimitiveType.Sphere, orb, Vector3.zero, new Vector3(0.75f, 0.68f, 0.5f), new Color(0.98f, 0.97f, 0.93f), "Rice", collider: false), 0.3f);
        Make.Prim(PrimitiveType.Cube, orb, new Vector3(0, -0.2f, 0), new Vector3(0.34f, 0.3f, 0.54f), new Color(0.07f, 0.13f, 0.1f), "Nori", collider: false);
        Make.Glow(PrimitiveType.Sphere, orb, Vector3.zero, Vector3.one * 1.25f, new Color(1f, 0.85f, 0.4f, 0.22f), "Halo");
        Make.Glow(PrimitiveType.Cylinder, orb, new Vector3(0, -0.7f, 0), new Vector3(1.8f, 0.004f, 1.8f), new Color(1f, 0.8f, 0.35f, 0.3f), "Marker");
        Make.Lamp(orb, Vector3.up * 0.4f, new Color(1f, 0.85f, 0.5f), 6f, 1.6f);
        Fx.Shockwave(transform, at + Vector3.up * 0.05f, new Color(1f, 0.85f, 0.4f, 0.6f), 0.3f, 2.4f, 0.5f);
        Sfx.Play(Sound.Pickup, 0.7f, 0.8f);
    }

    protected override int DecideOnTimeout()
    {
        float d0 = Flat(players[0].transform.position).magnitude, d1 = Flat(players[1].transform.position).magnitude;
        if (Mathf.Abs(d0 - d1) < 0.25f) return -1;
        return d0 < d1 ? 0 : 1;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

    // ---------------------------------------------------------------- HUD

    // Per player: dash ready 0..1, digging in (0/1), giant time left 0..1.
    public override float[] HudData() => new[]
    {
        players[0].DashReady, players[0].Bracing ? 1f : 0f, players[0].Giant,
        players[1].DashReady, players[1].Bracing ? 1f : 0f, players[1].Giant,
    };

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < 6) return;
        for (int i = 0; i < 2; i++)
        {
            var c = Make.PlayerColors[i];
            float dash = d[i * 3], giant = d[i * 3 + 2];
            bool ready = dash >= 1f, brace = d[i * 3 + 1] > 0.5f;
            var r = new Rect(i == 0 ? 40 : UI.W - 360, UI.H - 110, 320, 70);
            UI.Panel(r, UI.Dark);
            UI.Text(new Rect(r.x + 18, r.y, 100, r.height), brace ? "DUG IN" : "DASH", brace ? 20 : 24, brace ? UI.Accent : ready ? c : UI.Muted, TextAnchor.MiddleLeft);
            UI.Bar(new Rect(r.x + 110, r.y + 22, 190, 26), dash, brace ? UI.Accent : ready ? c : Make.Shade(c, 0.5f));
            if (giant <= 0f) continue;
            var g = new Rect(r.x, r.y - 66, r.width, 56);
            UI.Panel(g, UI.Dark);
            UI.Text(new Rect(g.x + 18, g.y, 100, g.height), "GIANT", 22, Color.Lerp(UI.Accent, Color.white, UI.Pulse(8)), TextAnchor.MiddleLeft);
            UI.Bar(new Rect(g.x + 110, g.y + 17, 190, 22), giant, UI.Accent);
        }
    }

    // ---------------------------------------------------------------- Bot

    float botWobble, botWobbleTimer;
    bool botWantsOrb, botBraced;

    public override int BotThink(int p)
    {
        var me = Flat(players[p].transform.position);
        var foe = Flat(players[1 - p].transform.position);
        var toFoe = foe - me;

        // Easy bots steer sloppily.
        botWobbleTimer -= Time.deltaTime;
        if (botWobbleTimer <= 0f) { botWobbleTimer = 0.5f; botWobble = Random.Range(-1f, 1f) * Bot.BySkill(50f, 5f); botWantsOrb = Random.value < Bot.BySkill(0.4f, 1f); }

        int m = 0;
        Vector3 move;
        // Dig in when the rival is charging and our dash is spent, or a dash is about to carry us off the edge.
        var ball = players[p];
        bool threatened = players[1 - p].Speed > 9f && toFoe.magnitude < 4f, slipping = me.magnitude > CurrentRadius - 1.6f && ball.Speed > 8f;
        if (ball.DashReady < 1f && (threatened || slipping) && (botBraced || Random.value < Bot.BySkill(0.01f, 0.3f))) { botBraced = true; m |= Bot.Bit(Controls.Action); }
        else botBraced = false;
        if (me.magnitude > CurrentRadius - Bot.BySkill(0.8f, 1.8f))
        {
            move = -me; // too close to the edge: get back to the middle
        }
        else if (orb != null && botWantsOrb && (Flat(orb.position) - me).magnitude < (Flat(orb.position) - foe).magnitude + 1.5f)
        {
            move = Flat(orb.position) - me;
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
    const float MaxSpeed = 7.5f, Accel = 32f, TurnAccel = 55f, Brake = 22f, KnockedAccel = 11f;
    const float DashSpeed = 14f, DashCooldown = 0.9f;
    // Punch on top of the plain collision, growing as the round goes on: early hits shove, late hits launch.
    const float BumpBoost = 0.2f, LateBump = 2.2f;
    const float BraceDelay = 0.2f, BraceTime = 1.2f, BraceBrake = 60f, BraceSpeed = 2.5f, BraceResist = 0.4f;
    public const float GiantTime = 6f;
    const float GiantScale = 1.4f, GiantMass = 2f;
    const float Size = 1.2f;

    public int Index { get; private set; }
    public float DashReady => 1f - Mathf.Clamp01(dashTimer / DashCooldown);
    /// <summary>Holding the button after a dash: feet planted, brakes hard, takes far less knockback.</summary>
    public bool Bracing { get; private set; }
    /// <summary>Giant power-up time left, 0..1.</summary>
    public float Giant => Mathf.Clamp01(giant / GiantTime);
    public float Speed => new Vector2(lastVel.x, lastVel.z).magnitude;

    SumoRing scenario;
    Rigidbody rb;
    Camera cam;
    Transform visual, aura, braceRing;
    float dashTimer, trailTime, trailTick, yaw, squash, held, braceLeft, giant, grow = 1f, lean;
    Vector3 lastVel; // before the physics step, so collisions know who was charging
    bool splashed;

    public void Init(SumoRing s, int index, Camera camera, Transform fighter)
    {
        scenario = s; Index = index; cam = camera; visual = fighter;
        rb = GetComponent<Rigidbody>();
        yaw = index == 0 ? 90f : -90f; // face each other
        aura = Make.Glow(PrimitiveType.Sphere, visual, Vector3.zero, Vector3.zero, new Color(1f, 0.85f, 0.4f, 0.16f), "Aura").transform;
        braceRing = Make.Glow(PrimitiveType.Cylinder, s.transform, Vector3.zero, Vector3.zero, UI.Alpha(Make.PlayerColors[index], 0.4f), "BraceRing").transform;
    }

    public void Grow()
    {
        giant = GiantTime;
        squash = -0.3f;
        Sfx.Play(Sound.Power);
    }

    Vector3 InputDir() => new Vector3(Controls.Horizontal(Index), 0, Controls.Vertical(Index)).normalized;

    void Update()
    {
        float dt = Time.deltaTime;
        if (scenario.IsPlaying)
        {
            if (!Bracing) dashTimer -= dt; // digging in delays the next dash
            if (Controls.ActionPressed(Index) && dashTimer <= 0f)
            {
                var dir = InputDir();
                if (dir == Vector3.zero) { dir = rb.Vel(); dir.y = 0; dir = dir.normalized; }
                if (dir == Vector3.zero) dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                // Snap straight into the dash direction (no fighting existing momentum).
                rb.SetVel(dir * DashSpeed + Vector3.up * rb.Vel().y);
                dashTimer = DashCooldown;
                trailTime = 0.3f;
                braceLeft = BraceTime;
                held = 0f;
                Sfx.Play(Sound.Dash);
                Fx.Shockwave(scenario.transform, transform.position + Vector3.down * 0.55f, UI.Alpha(Make.PlayerColors[Index], 0.5f), 0.3f, 1.4f, 0.3f);
                Fx.Burst(scenario.transform, transform.position + Vector3.down * 0.5f, new Color(0.8f, 0.68f, 0.5f), 6, 4f, 0.16f, 0.4f, 6f, bias: -dir * 1.5f);
                Fx.Shake(cam, 0.12f);
            }

            held = Controls.ActionHeld(Index) ? held + dt : 0f;
            bool brace = held > BraceDelay && braceLeft > 0f && dashTimer > 0f;
            if (brace && !Bracing) { squash = 0.25f; Sfx.Play(Sound.Brace, 0.8f); }
            Bracing = brace;
            if (Bracing)
            {
                braceLeft -= dt;
                if (Speed > 3f && Random.value < dt * 40f) // skid marks
                    Fx.Burst(scenario.transform, transform.position + Vector3.down * 0.5f, new Color(0.8f, 0.68f, 0.5f), 1, 3f, 0.18f, 0.4f, 8f);
            }

            if (giant > 0f)
            {
                giant -= dt;
                if (giant <= 0f) { squash = 0.3f; Sfx.Play(Sound.Power, 0.6f, 0.6f); }
            }
        }
        else Bracing = false;

        // Grow / shrink smoothly, keeping the feet on the clay.
        float wanted = giant > 0f ? GiantScale : 1f;
        if (!Mathf.Approximately(grow, wanted))
        {
            float before = grow;
            grow = Mathf.MoveTowards(grow, wanted, dt * 2.5f);
            transform.localScale = Vector3.one * Size * grow;
            if (transform.position.y > -0.2f) rb.position += Vector3.up * (grow - before) * Size * 0.5f;
            rb.mass = Mathf.Lerp(1f, GiantMass, (grow - 1f) / (GiantScale - 1f));
        }

        // Dash trail.
        trailTime -= dt;
        trailTick -= dt;
        if (trailTime > 0f && trailTick <= 0f)
        {
            trailTick = 0.02f;
            Fx.Fireball(scenario.transform, transform.position, UI.Alpha(Make.PlayerColors[Index], 0.3f), 0.5f * grow, 0.15f, 0.3f);
        }

        // The visible fighter follows the physics ball, faces where it's going, wobbles, leans and squashes.
        var v = rb.Vel();
        var flat = new Vector3(v.x, 0, v.z);
        if (flat.sqrMagnitude > 0.3f && !Bracing) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-10f * dt));
        squash = Mathf.Lerp(squash, Bracing ? 0.14f : 0f, 1f - Mathf.Exp(-8f * dt));
        lean = Mathf.Lerp(lean, Bracing ? -14f : trailTime > 0f ? 24f : Mathf.Clamp01(flat.magnitude / MaxSpeed) * 8f, 1f - Mathf.Exp(-14f * dt));
        float run = Bracing ? 0f : Mathf.Clamp01(flat.magnitude / 5f);
        float bob = Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.08f * run;
        visual.position = transform.position + Vector3.up * (bob - Mathf.Max(0f, squash) * 0.5f * grow);
        visual.rotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(lean, 0, Mathf.Sin(Time.time * 14f) * 6f * run);
        visual.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash) * grow;
        aura.localScale = giant > 0f ? Vector3.one * (1.55f + 0.1f * Mathf.Sin(Time.time * 12f)) : Vector3.zero;
        braceRing.position = new Vector3(transform.position.x, 0.03f, transform.position.z);
        braceRing.localScale = Bracing ? new Vector3(2.3f, 0.004f, 2.3f) * grow : Vector3.zero;

        if (!splashed && transform.position.y < -5.6f)
        {
            splashed = true;
            var at = new Vector3(transform.position.x, -5.8f, transform.position.z);
            Fx.Burst(scenario.transform, at, new Color(0.65f, 0.85f, 1f), 40, 12f, 0.28f, 1.1f, 20f, bias: Vector3.up * 2f);
            Fx.Shockwave(scenario.transform, at + Vector3.up * 0.15f, new Color(0.7f, 0.9f, 1f, 0.6f), 0.5f, 4f, 0.7f);
            Fx.Shockwave(scenario.transform, at + Vector3.up * 0.17f, new Color(0.7f, 0.9f, 1f, 0.35f), 0.5f, 7f, 1.2f);
            Sfx.Play(Sound.Splash);
            Fx.Shake(cam, 0.45f);
        }
    }

    void FixedUpdate()
    {
        var vel = rb.Vel();
        lastVel = vel;
        if (!scenario.IsPlaying) return;
        // Responsive steering: accelerate toward the wished velocity, turn/brake hard, but let
        // knockback (speed above max) carry so bumps still send you flying.
        var flat = new Vector3(vel.x, 0, vel.z);
        var input = InputDir();
        var wish = input * (Bracing ? BraceSpeed : MaxSpeed);
        float accel;
        if (Bracing) accel = BraceBrake;
        else if (flat.magnitude > MaxSpeed + 0.5f) accel = KnockedAccel;
        else if (input == Vector3.zero) accel = Brake;
        else accel = Vector3.Dot(flat, wish) < 0f ? TurnAccel : Accel;
        if (transform.position.y < -0.3f * grow) accel *= 0.15f; // off the edge: no swimming back
        var change = Vector3.ClampMagnitude(wish - flat, accel * Time.fixedDeltaTime);
        rb.AddForce(change, ForceMode.VelocityChange);
    }

    void OnCollisionEnter(Collision c)
    {
        var other = c.collider.GetComponent<SumoBall>();
        if (other == null) return;
        float speed = c.relativeVelocity.magnitude;
        var dir = other.transform.position - transform.position; dir.y = 0; dir = dir.normalized;

        // Extra punch, mostly for whoever was doing the charging.
        float mine = Mathf.Max(0f, Vector3.Dot(lastVel, dir)), theirs = Mathf.Max(0f, Vector3.Dot(other.lastVel, -dir));
        float share = mine + theirs > 0.1f ? mine / (mine + theirs) : 0.5f;
        float punch = speed * BumpBoost * Mathf.Lerp(1f, LateBump, scenario.Progress) * Mathf.Lerp(0.55f, 1.45f, share) * (giant > 0f ? 1.35f : 1f);
        if (other.Bracing) punch *= BraceResist;
        other.rb.AddForce(dir * punch, ForceMode.Impulse);
        squash = Mathf.Clamp(speed * 0.035f, 0.05f, 0.35f);

        if (Index != 0 || speed < 1.5f) return; // effects once per hit
        var point = c.GetContact(0).point;
        bool clash = mine > 9f && theirs > 9f, heavy = speed > 11f;
        Fx.Burst(scenario.transform, point, new Color(1f, 0.92f, 0.6f), (int)Mathf.Clamp(speed * (clash ? 3f : 2f), 4, 44), speed * 1.3f, 0.12f, 0.45f, 10f, glow: true);
        Fx.Shockwave(scenario.transform, new Vector3(point.x, 0.04f, point.z), new Color(1, 1, 1, 0.5f), 0.3f, 1.2f + speed * 0.15f, 0.3f);
        Fx.Shake(cam, Mathf.Clamp01(speed / 12f) * 0.6f);
        Sfx.Play(clash ? Sound.Clash : Sound.Bump, 0.35f + Mathf.Clamp01(speed / 10f));
        if (!heavy) return;
        SlowMo.Play(0.08f, clash ? 0.12f : 0.06f); // hit-stop sells the impact
        Fx.Flash(scenario.transform, point + Vector3.up, new Color(1f, 0.9f, 0.7f), 10f, clash ? 6f : 3.5f, 0.2f);
    }
}
