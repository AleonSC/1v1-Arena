using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Top-down 3D. Two sumo blobs on a shrinking ring above dark water, lit by lanterns.
/// Knock your rival off. On time-out, whoever is closer to the center wins.
/// Charging into a planted rival locks the two in a grapple (rules in SumoGrapple).
/// </summary>
public class SumoRing : Scenario
{
    public override string Title => "Sumo Ring";
    public override Briefing Briefing => new Briefing
    {
        View = "Top-down",
        Goal = "Knock your rival off the shrinking ring.",
        TimeUp = "Closest to the center wins",
        Rules = new[]
        {
            ("Dash", "Tap while moving to charge."),
            ("Plant", "Hold to stand firm. Charges from the front become a grapple."),
            ("Grapple", "Push beats brace, brace beats yank, yank beats push. Best of three, and the clock stops."),
            ("Rice ball", $"Grab it to turn giant for {SumoBall.GiantTime:0} seconds."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Dash", "Move + [Space]", "Move + [Enter]", "Move + [A]"),
            new Briefing.Binding("Plant", "Hold [Space]", "Hold [Enter]", "Hold [A]"),
            new Briefing.Binding("Grapple: push", "[W] [A] [S] [D] toward them", "[Arrows] toward them", "[Left stick] toward them"),
            new Briefing.Binding("Grapple: brace", "Let go", "Let go", "Let go"),
            new Briefing.Binding("Grapple: yank", "Tap [Space]", "Tap [Enter]", "Tap [A]"),
        },
    };
    public override int WinsNeeded => 2;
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
    float orbTimer = 7f, crumbTimer, zoom;

    public float CurrentRadius => Mathf.Lerp(StartRadius, EndRadius, Progress);
    public SumoBall Rival(SumoBall ball) => players[1 - ball.Index];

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
        zoom = Mathf.Lerp(zoom, Grappling ? 1f : 0f, 1f - Mathf.Exp(-5f * Time.deltaTime)); // lean in for a grapple
        focus = Vector3.Lerp(focus, Vector3.Lerp(Vector3.ClampMagnitude(mid, 5f) * 0.25f, mid, zoom), 1f - Mathf.Exp(-3f * Time.deltaTime)); // right on it, clear of the choices at the top
        cam.transform.localPosition = focus + Vector3.Lerp(new Vector3(0, 16, -12.5f), new Vector3(0, 10.5f, -8f), Progress) * (1f - 0.18f * zoom);
        cam.transform.localRotation = Quaternion.LookRotation(focus + new Vector3(0, -0.5f, 0.6f + 0.9f * zoom) - cam.transform.localPosition);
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
        TickGrapple();

        bool out0 = players[0].transform.position.y < -2f, out1 = players[1].transform.position.y < -2f;
        if (out0 && out1) DeclareWinner(-1);
        else if (out0) DeclareWinner(1);
        else if (out1) DeclareWinner(0);
    }

    // ---------------------------------------------------------------- the grapple

    const float BeatGround = 0.9f, SlideFade = 5f; // how far a won beat drives them back, and how quickly that slide dies
    const float EarlyShove = 11f, LateShove = 16f; // like hits: early ones win ground, late ones win rounds
    const float NarrowShove = 0.65f; // how much of that is left when it was as good as even
    const float Footing = 0.2f; // nobody is driven closer to the edge than this before it's decided

    SumoGrapple grapple;
    int grapples; // this round
    Vector3 grappleMid, grappleAxis; // the axis points from player 0 to player 1
    float slide; // speed along the axis

    public bool Grappling => grapple != null;
    /// <summary>How far ahead this player is in the grapple, -1..1.</summary>
    public float GrappleLead(int p) => grapple == null ? 0f : Mathf.Clamp(p == 0 ? grapple.Lead : -grapple.Lead, -1f, 1f);

    /// <summary>Someone was run into. If they were planted and facing the charge, the two lock together.</summary>
    public bool TryGrapple(SumoBall planter, SumoBall charger)
    {
        if (Grappling || !IsPlaying || !planter.Planted || !planter.Faces(charger) || !charger.ChargingAt(planter)) return false;
        if (Mathf.Min(players[0].transform.position.y, players[1].transform.position.y) < 0.2f) return false; // already going over the edge
        var a = Flat(players[0].transform.position);
        var b = Flat(players[1].transform.position);
        grappleAxis = (b - a).normalized;
        grappleMid = (a + b) * 0.5f;
        slide = 0f;
        grapple = new SumoGrapple(planter.Index, players[0].Giant > 0f, players[1].Giant > 0f, grapples++ == 0);
        foreach (var p in players) p.Lock();

        var at = grappleMid + Vector3.up * 0.6f;
        Fx.Burst(transform, at, new Color(1f, 0.92f, 0.6f), 24, 9f, 0.12f, 0.45f, 10f, glow: true);
        Fx.Shockwave(transform, grappleMid + Vector3.up * 0.04f, new Color(1f, 1f, 1f, 0.5f), 0.3f, 2.8f, 0.35f);
        Fx.Shake(cam, 0.4f);
        SlowMo.Play(0.08f, 0.1f);
        Sfx.Play(Sound.Clash);
        return true;
    }

    /// <summary>Is this player holding toward their rival?</summary>
    bool Pushing(int p) => Vector3.Dot(players[p].InputDir(), p == 0 ? grappleAxis : -grappleAxis) > 0.3f;

    void TickGrapple()
    {
        if (!Grappling) return;
        TimeLeft += Time.deltaTime; // the clock waits, and so does the ring
        for (int p = 0; p < 2; p++) if (Controls.ActionPressed(p)) grapple.Yank(p);
        if (grapple.Tick(Time.deltaTime, Pushing(0), Pushing(1))) ShowBeat();
        if (grapple.Winner >= 0) Shove(grapple.Winner);
    }

    void ShowBeat()
    {
        int won = grapple.LastWinner;
        var ground = grappleMid + Vector3.up * 0.04f;
        if (won < 0)
        {
            Fx.Burst(transform, ground, Make.Shade(Clay, 0.9f), 8, 4f, 0.16f, 0.4f, 8f);
            Sfx.Play(Sound.Brace, 0.7f);
            return;
        }
        slide += (won == 0 ? 1f : -1f) * BeatGround * SlideFade;
        players[1 - won].Stagger();
        Fx.Burst(transform, ground, Make.Shade(Clay, 0.9f), 16, 6f, 0.18f, 0.5f, 8f, bias: (won == 0 ? grappleAxis : -grappleAxis) * 1.2f);
        Fx.Shockwave(transform, ground, UI.Alpha(Make.PlayerColors[won], 0.55f), 0.4f, 2.4f, 0.35f);
        Fx.Shake(cam, 0.25f);
        Sfx.Play(Sound.Bump, 0.8f);
    }

    void Shove(int winner)
    {
        SumoBall by = players[winner], loser = players[1 - winner];
        var dir = winner == 0 ? grappleAxis : -grappleAxis;
        float power = Mathf.Lerp(EarlyShove, LateShove, Progress) * Mathf.Lerp(NarrowShove, 1f, Mathf.Abs(grapple.Lead));
        grapple = null;
        if (by.Giant > 0f) power *= 1.15f;
        if (loser.Giant > 0f) power *= 0.8f;
        by.Unlock(Vector3.zero);
        loser.Unlock(dir * power);

        var at = loser.transform.position;
        Fx.Burst(transform, at, new Color(1f, 0.92f, 0.6f), 36, 15f, 0.13f, 0.5f, 10f, glow: true, bias: dir);
        Fx.Shockwave(transform, Flat(at) + Vector3.up * 0.04f, UI.Alpha(Make.PlayerColors[winner], 0.7f), 0.4f, 3.6f, 0.4f);
        Fx.Flash(transform, at + Vector3.up, new Color(1f, 0.9f, 0.7f), 10f, 5f, 0.2f);
        Fx.Shake(cam, 0.6f);
        SlowMo.Play(0.08f, 0.1f);
        Sfx.Play(Sound.Shove);
        Sfx.Play(Sound.Clash, 0.7f, 0.8f);
    }

    void FixedUpdate()
    {
        if (!Grappling) return;
        if (!IsPlaying) { grapple = null; return; }
        grappleMid += grappleAxis * (slide * Time.fixedDeltaTime);
        slide *= Mathf.Exp(-SlideFade * Time.fixedDeltaTime);
        // Both keep their feet on the clay until it's decided: only the shove at the end throws anybody out.
        for (int p = 0; p < 2; p++)
        {
            var at = GrappleSpot(p);
            grappleMid += Vector3.ClampMagnitude(at, CurrentRadius - Footing) - at;
        }
        for (int p = 0; p < 2; p++) players[p].Haul(GrappleSpot(p));
    }

    /// <summary>Where a player stands in the grapple.</summary>
    Vector3 GrappleSpot(int p) => grappleMid + grappleAxis * (p == 0 ? -players[1].Radius : players[0].Radius);

    // ---------------------------------------------------------------- power-up: the giant rice ball

    void TickOrb()
    {
        if (orb == null)
        {
            if (Grappling) return;
            orbTimer -= Time.deltaTime;
            if (orbTimer <= 0f && TimeLeft > 5f) SpawnOrb();
            return;
        }

        // Hover, and slide inward so the shrinking ring never strands it.
        var flat = Vector3.ClampMagnitude(Flat(orb.position), Mathf.Max(0f, CurrentRadius - 1.4f));
        orb.position = flat + Vector3.up * (0.75f + Mathf.Sin(Time.time * 4f) * 0.12f);
        orb.Rotate(0, 120f * Time.deltaTime, 0);
        if (Grappling) return; // their hands are full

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

    const int PerPlayer = 4;

    // Per player: dash ready 0..1, planted (0/1), plant ready (or how much of it is left) 0..1, giant time left 0..1.
    // Then the grapple, if there is one: lead, beat left 0..1, beats played, both last moves, who won that beat, whether that's
    // being shown right now (0/1), what both are about to do, and the way from player 0 to player 1 (x, z).
    const int GrappleData = 11;

    public override float[] HudData()
    {
        var d = new float[PerPlayer * 2 + (Grappling ? GrappleData : 0)];
        for (int i = 0; i < 2; i++)
        {
            d[i * PerPlayer] = players[i].DashReady;
            d[i * PerPlayer + 1] = players[i].Planted ? 1f : 0f;
            d[i * PerPlayer + 2] = players[i].PlantReady;
            d[i * PerPlayer + 3] = players[i].Giant;
        }
        if (!Grappling) return d;
        int g = PerPlayer * 2;
        d[g] = grapple.Lead;
        d[g + 1] = grapple.BeatLeft;
        d[g + 2] = grapple.Played;
        d[g + 3] = (int)grapple.Last[0];
        d[g + 4] = (int)grapple.Last[1];
        d[g + 5] = grapple.LastWinner;
        d[g + 6] = grapple.Revealing ? 1f : 0f;
        d[g + 7] = (int)grapple.Choice(0, Pushing(0));
        d[g + 8] = (int)grapple.Choice(1, Pushing(1));
        d[g + 9] = grappleAxis.x;
        d[g + 10] = grappleAxis.z;
        return d;
    }

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < PerPlayer * 2) return;
        for (int i = 0; i < 2; i++)
        {
            var c = Make.PlayerColors[i];
            float dash = d[i * PerPlayer], plant = d[i * PerPlayer + 2], giant = d[i * PerPlayer + 3];
            bool planted = d[i * PerPlayer + 1] > 0.5f;
            var r = new Rect(i == 0 ? 40 : UI.W - 360, UI.H - 142, 320, 102);
            UI.Panel(r, UI.Dark);
            Meter(new Rect(r.x, r.y + 8, r.width, 43), "DASH", dash, c, dash >= 1f);
            Meter(new Rect(r.x, r.y + 51, r.width, 43), "PLANT", plant, planted ? UI.Accent : c, planted || plant >= 1f);
            if (giant <= 0f) continue;
            var g = new Rect(r.x, r.y - 66, r.width, 56);
            UI.Panel(g, UI.Dark);
            UI.Text(new Rect(g.x + 18, g.y, 100, g.height), "GIANT", 22, Color.Lerp(UI.Accent, Color.white, UI.Pulse(8)), TextAnchor.MiddleLeft);
            UI.Bar(new Rect(g.x + 110, g.y + 17, 190, 22), giant, UI.Accent);
        }
        if (d.Length >= PerPlayer * 2 + GrappleData) DrawGrapple(d, PerPlayer * 2);
    }

    static void Meter(Rect r, string name, float t, Color c, bool lit)
    {
        UI.Text(new Rect(r.x + 18, r.y, 100, r.height), name, 22, lit ? c : UI.Muted, TextAnchor.MiddleLeft);
        UI.Bar(new Rect(r.x + 110, r.center.y - 12, 190, 24), t, lit ? c : Make.Shade(c, 0.5f));
    }

    static readonly string[] MoveNames = { "BRACE", "PUSH", "YANK" }; // in the order of SumoGrapple.Move

    static SumoGrapple.Move MoveIn(float data) => (SumoGrapple.Move)Mathf.Clamp(Mathf.RoundToInt(data), 0, 2);

    /// <summary>First what to press, then what both did. Whoever is ahead fills more of the bar.</summary>
    static void DrawGrapple(float[] d, int g)
    {
        float lead = Mathf.Clamp(d[g], -1f, 1f), beat = Mathf.Clamp01(d[g + 1]);
        int played = Mathf.RoundToInt(d[g + 2]), won = Mathf.RoundToInt(d[g + 5]);
        bool reveal = d[g + 6] > 0.5f;
        SumoGrapple.Move did0 = MoveIn(d[g + 3]), did1 = MoveIn(d[g + 4]);
        var r = new Rect(UI.W / 2f - 430f, 148f, 860f, 300f); // below the round's clock
        UI.Panel(r, UI.Dark);

        // The names, or what they just did.
        for (int p = 0; p < 2; p++)
        {
            string text = reveal ? MoveNames[(int)(p == 0 ? did0 : did1)] : Make.PlayerName(p).ToUpper();
            var c = !reveal || won == p ? Make.PlayerColors[p] : won < 0 ? Color.white : UI.Muted;
            UI.Text(new Rect(r.x + 28f, r.y + 14f, r.width - 56f, 46f), text, reveal ? 36 : 24, c, p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
        }
        string title = "PICK A MOVE";
        if (reveal) title = won < 0 ? "EVEN" : MoveNames[(int)(won == 0 ? did0 : did1)] + " BEATS " + MoveNames[(int)(won == 0 ? did1 : did0)];
        UI.Text(new Rect(r.x, r.y + 12f, r.width, 34f), title, 30, reveal && won >= 0 ? Make.PlayerColors[won] : UI.Accent);
        UI.Text(new Rect(r.x, r.y + 44f, r.width, 22f), "Grapple  ·  " + Mathf.Min(reveal ? played : played + 1, SumoGrapple.Beats) + " of " + SumoGrapple.Beats, 17, UI.Muted, TextAnchor.MiddleCenter, false, 0);

        // Whoever is ahead fills the bar with their colour.
        var bar = new Rect(r.x + 28f, r.y + 76f, r.width - 56f, 28f);
        float split = bar.x + bar.width * (0.5f + 0.5f * lead);
        UI.Fill(new Rect(bar.x, bar.y, split - bar.x, bar.height), Make.PlayerColors[0]);
        UI.Fill(new Rect(split, bar.y, bar.xMax - split, bar.height), Make.PlayerColors[1]);
        UI.Fill(new Rect(bar.center.x - 1.5f, bar.y, 3f, bar.height), UI.Alpha(Color.black, 0.45f));
        UI.Fill(new Rect(split - 4f, bar.y - 6f, 8f, bar.height + 12f), Color.white);

        // Time left to choose, and the choices.
        UI.Fill(new Rect(bar.x, bar.yMax + 12f, bar.width, 10f), UI.Alpha(Color.black, 0.45f));
        UI.Fill(new Rect(bar.x, bar.yMax + 12f, bar.width * beat, 10f), beat < 0.35f ? UI.Danger : UI.Accent);
        int me = GameManager.LocalPlayer;
        var axis = new Vector2(d[g + 9], d[g + 10]);
        const float wide = 258f, gap = 15f;
        var order = new[] { SumoGrapple.Move.Push, SumoGrapple.Move.Brace, SumoGrapple.Move.Yank };
        for (int i = 0; i < order.Length; i++)
        {
            var move = order[i];
            // Your own choice lights up, but only on a screen that's yours alone. Afterwards, the one that won the beat.
            Color? lit = null;
            if (reveal) { if (won >= 0 && move == (won == 0 ? did0 : did1)) lit = Make.PlayerColors[won]; }
            else if (me >= 0 && move == MoveIn(d[g + 7 + me])) lit = Make.PlayerColors[me];
            Choice(new Rect(bar.x + i * (wide + gap), r.y + 142f, wide, 136f), move, axis, me, lit, reveal);
        }
    }

    static void Choice(Rect r, SumoGrapple.Move move, Vector2 axis, int me, Color? lit, bool reveal)
    {
        if (lit is Color rim) UI.Panel(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, r.height + 10f), rim);
        UI.Panel(r, UI.Mid);
        float a = reveal && lit == null ? 0.4f : 1f;
        UI.Text(new Rect(r.x, r.y + 8f, r.width, 34f), MoveNames[(int)move], 28, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 0);
        if (move == SumoGrapple.Move.Brace) UI.Text(new Rect(r.x, r.y + 48f, r.width, 36f), "press nothing", 24, UI.Alpha(Color.white, a));
        else if (me >= 0) UI.Text(new Rect(r.x, r.y + 48f, r.width, 36f), How(me, move, axis), 24, UI.Alpha(Color.white, a));
        else // both on one screen: a line for each
            for (int p = 0; p < 2; p++) UI.Text(new Rect(r.x, r.y + 41f + 26f * p, r.width, 26f), How(p, move, axis), 21, UI.Alpha(Color.Lerp(Make.PlayerColors[p], Color.white, 0.25f), a));
        UI.Text(new Rect(r.x, r.y + 98f, r.width, 28f), "beats " + MoveNames[(int)Loser(move)].ToLower(), 20, UI.Alpha(UI.Accent, a), TextAnchor.MiddleCenter, true, 0);
    }

    /// <summary>The move that this one beats.</summary>
    static SumoGrapple.Move Loser(SumoGrapple.Move m) => SumoGrapple.Beater(SumoGrapple.Beater(m));

    /// <summary>"hold D": the very key that points at their rival.</summary>
    static string How(int p, SumoGrapple.Move move, Vector2 axis)
    {
        bool pad = Controls.OnPad(p), first = Controls.SoloMachine || p == 0;
        if (move == SumoGrapple.Move.Yank) return "tap " + (pad ? "A" : Controls.Say(first ? "SPACE" : "ENTER"));
        var way = p == 0 ? axis : -axis;
        int i = Mathf.Abs(way.x) >= Mathf.Abs(way.y) ? way.x < 0f ? 0 : 1 : way.y > 0f ? 2 : 3;
        string key = (pad || !first ? new[] { "LEFT", "RIGHT", "UP", "DOWN" } : new[] { "A", "D", "W", "S" })[i];
        return "hold " + (pad ? key : Controls.Say(key));
    }

    // ---------------------------------------------------------------- Bot

    float botWobble, botWobbleTimer, botSide;
    bool botWantsOrb, botCareful;
    SumoGrapple botGrapple;
    int botBeat;
    SumoGrapple.Move botMove;

    public override int BotThink(int p)
    {
        var me = Flat(players[p].transform.position);
        var foe = Flat(players[1 - p].transform.position);
        var toFoe = foe - me;
        SumoBall ball = players[p], rival = players[1 - p];
        if (Grappling) return BotGrapple(p, toFoe);

        // Easy bots steer sloppily.
        botWobbleTimer -= Time.deltaTime;
        if (botWobbleTimer <= 0f) { botWobbleTimer = 0.5f; botWobble = Random.Range(-1f, 1f) * Bot.BySkill(50f, 5f); botWantsOrb = Random.value < Bot.BySkill(0.4f, 1f); botCareful = Random.value < Bot.BySkill(0.2f, 0.85f); }

        int m = 0;
        Vector3 move;
        // Plant when the rival is lining up a charge we're facing, or when our own dash is about to carry us off the edge.
        bool slipping = me.magnitude > CurrentRadius - 1.6f && ball.Speed > 8f;
        if (ball.Planted)
        {
            bool stay = slipping || ball.Speed > 2f || (rival.ChargingAt(ball) || rival.DashReady > 0.7f) && toFoe.magnitude < 6f && Vector3.Angle(ball.Forward, toFoe) < 80f;
            return stay ? Bot.Bit(Controls.Action) | Bot.Dir(new Vector2(toFoe.x, toFoe.z)) : 0;
        }
        bool threatened = rival.DashReady > 0.9f && !rival.Planted && toFoe.magnitude > 2f && toFoe.magnitude < 4.5f && ball.Faces(rival);
        bool plant = ball.PlantReady >= 1f
            && (threatened && Random.value < Bot.BySkill(0.4f, 2.2f) * Time.deltaTime || slipping && Random.value < Bot.BySkill(0.6f, 18f) * Time.deltaTime);
        if (plant) return Bot.Tap(Controls.Action); // without a direction, or it would be a dash
        if (me.magnitude > CurrentRadius - Bot.BySkill(0.8f, 1.8f))
        {
            move = -me; // too close to the edge: get back to the middle
        }
        else if (orb != null && botWantsOrb && (Flat(orb.position) - me).magnitude < (Flat(orb.position) - foe).magnitude + 1.5f)
        {
            move = Flat(orb.position) - me;
        }
        else if (rival.Planted && botCareful && toFoe.magnitude < 5f)
        {
            // Don't run into their arms: circle around, on the side with more room, and charge once they can't face it.
            if (!rival.Faces(ball)) { move = toFoe; m |= Bot.Tap(Controls.Action); }
            else
            {
                var around = Vector3.Cross(Vector3.up, toFoe.normalized);
                if (botSide == 0f) botSide = Vector3.Dot(around, me) < 0f ? 1f : -1f;
                move = around * botSide + toFoe.normalized * (toFoe.magnitude - 2.4f);
            }
        }
        else
        {
            // Get between the rival and the center, then charge outward through them.
            var outward = foe.sqrMagnitude > 0.01f ? foe.normalized : toFoe.normalized;
            bool lined = Vector3.Dot(toFoe.normalized, outward) > 0.6f;
            move = lined ? toFoe : (foe - outward * 1.8f) - me;
            if (lined && toFoe.magnitude < 4f && Bot.Chance(Bot.BySkill(0.02f, 0.15f))) m |= Bot.Tap(Controls.Action);
        }
        if (!rival.Planted) botSide = 0f;
        move = Quaternion.Euler(0, botWobble, 0) * move;
        return m | Bot.Dir(new Vector2(move.x, move.z));
    }

    /// <summary>One choice per beat. Easy bots mostly push; hard ones mix it up and play against your last move.</summary>
    int BotGrapple(int p, Vector3 toFoe)
    {
        if (botGrapple != grapple || botBeat != grapple.Played)
        {
            botGrapple = grapple;
            botBeat = grapple.Played;
            if (botBeat > 0 && Random.value < Bot.BySkill(0f, 0.4f)) botMove = SumoGrapple.Beater(grapple.Last[1 - p]);
            else botMove = Random.value < Bot.BySkill(0.5f, 0f) ? SumoGrapple.Move.Push : (SumoGrapple.Move)Random.Range(0, 3);
        }
        return botMove == SumoGrapple.Move.Push ? Bot.Dir(new Vector2(toFoe.x, toFoe.z)) : botMove == SumoGrapple.Move.Yank ? Bot.Tap(Controls.Action) : 0;
    }
}

public class SumoBall : MonoBehaviour
{
    const float MaxSpeed = 7.5f, Accel = 32f, TurnAccel = 55f, Brake = 22f, KnockedAccel = 11f;
    const float DashSpeed = 14f, DashCooldown = 0.9f;
    // Punch on top of the plain collision, growing as the round goes on: early hits shove, late hits launch.
    const float BumpBoost = 0.2f, LateBump = 2.2f;
    public const float PlantCooldown = 3f; // after letting go, running out, a hit from behind or a grapple
    // Holding for PlantDelay plants you even while moving, so a dash can end in a plant. Standing still, it's instant.
    const float PlantDelay = 0.25f, PlantTime = 2.5f, PlantBrake = 60f, PlantTurn = 100f, PlantResist = 0.4f;
    const float GuardAngle = 55f; // each side of where a planted player looks
    const float ChargeTime = 0.5f; // how long after a dash running into someone counts as a charge
    public const float GiantTime = 6f;
    const float GiantScale = 1.4f, GiantMass = 2f;
    const float Size = 1.2f;

    public int Index { get; private set; }
    public float DashReady => 1f - Mathf.Clamp01(dashTimer / DashCooldown);
    /// <summary>Holding the button: can't move, turns slowly, and grapples whoever charges in from the front.</summary>
    public bool Planted { get; private set; }
    /// <summary>0..1. While planted: how much longer it lasts.</summary>
    public float PlantReady => Planted ? Mathf.Clamp01(plantLeft / PlantTime) : 1f - Mathf.Clamp01(plantTimer / PlantCooldown);
    public Vector3 Forward => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
    public float Radius => Size * grow * 0.5f;
    /// <summary>Giant power-up time left, 0..1.</summary>
    public float Giant => Mathf.Clamp01(giant / GiantTime);
    public float Speed => new Vector2(lastVel.x, lastVel.z).magnitude;

    SumoRing scenario;
    Rigidbody rb;
    Camera cam;
    Transform visual, aura, plantRing, guard;
    float dashTimer, charge, trailTime, trailTick, yaw, squash, held, plantDelay, plantLeft, plantTimer, giant, grow = 1f, lean;
    bool armed; // the button went down and hasn't been used up by a plant yet
    Vector3 lastVel; // before the physics step, so collisions know who was charging
    bool splashed;

    public void Init(SumoRing s, int index, Camera camera, Transform fighter)
    {
        scenario = s; Index = index; cam = camera; visual = fighter;
        rb = GetComponent<Rigidbody>();
        yaw = index == 0 ? 90f : -90f; // face each other
        aura = Make.Glow(PrimitiveType.Sphere, visual, Vector3.zero, Vector3.zero, new Color(1f, 0.85f, 0.4f, 0.16f), "Aura").transform;
        plantRing = Make.Glow(PrimitiveType.Cylinder, s.transform, Vector3.zero, Vector3.zero, UI.Alpha(Make.PlayerColors[index], 0.4f), "PlantRing").transform;

        // A bright arc on the clay shows which side is guarded.
        guard = new GameObject("Guard").transform;
        guard.SetParent(s.transform, false);
        guard.localScale = Vector3.zero;
        const int pieces = 9;
        for (int i = 0; i < pieces; i++)
        {
            var turn = Quaternion.Euler(0, Mathf.Lerp(-GuardAngle, GuardAngle, i / (pieces - 1f)), 0);
            var piece = Make.Glow(PrimitiveType.Cube, guard, turn * Vector3.forward * 1.3f, new Vector3(0.3f, 0.02f, 0.12f), Color.Lerp(Make.PlayerColors[index], Color.white, 0.55f), "GuardPiece");
            piece.transform.localRotation = turn;
        }
    }

    public void Grow()
    {
        giant = GiantTime;
        squash = -0.3f;
        Sfx.Play(Sound.Power);
    }

    public Vector3 InputDir() => new Vector3(Controls.Horizontal(Index), 0, Controls.Vertical(Index)).normalized;

    void Update()
    {
        float dt = Time.deltaTime;
        if (scenario.IsPlaying)
        {
            charge -= dt;
            if (!Planted) { dashTimer -= dt; plantTimer -= dt; } // planting delays the next dash
            if (!scenario.Grappling) Act(dt);

            if (giant > 0f && !scenario.Grappling)
            {
                giant -= dt;
                if (giant <= 0f) { squash = 0.3f; Sfx.Play(Sound.Power, 0.6f, 0.6f); }
            }
        }
        else Planted = false;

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
        bool grappling = scenario.Grappling;
        if (flat.sqrMagnitude > 0.3f && !Planted && !grappling) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-10f * dt));
        squash = Mathf.Lerp(squash, Planted ? 0.14f : 0f, 1f - Mathf.Exp(-8f * dt));
        // In a grapple they strain into each other, and whoever is losing gets bent back.
        lean = Mathf.Lerp(lean, grappling ? 16f + 16f * scenario.GrappleLead(Index) + Mathf.Sin(Time.time * 37f + Index) * 4f : Planted ? -14f : trailTime > 0f ? 24f : Mathf.Clamp01(flat.magnitude / MaxSpeed) * 8f, 1f - Mathf.Exp(-14f * dt));
        float run = Planted || grappling ? 0f : Mathf.Clamp01(flat.magnitude / 5f);
        float bob = Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.08f * run;
        visual.position = transform.position + Vector3.up * (bob - Mathf.Max(0f, squash) * 0.5f * grow);
        visual.rotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(lean, 0, Mathf.Sin(Time.time * 14f) * 6f * run);
        visual.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash) * grow;
        aura.localScale = giant > 0f ? Vector3.one * (1.55f + 0.1f * Mathf.Sin(Time.time * 12f)) : Vector3.zero;
        plantRing.localScale = Planted ? new Vector3(2.3f, 0.004f, 2.3f) * grow : Vector3.zero;
        guard.localScale = Planted ? Vector3.one * grow : Vector3.zero;
        if (Planted) // hidden ones stay put, so they aren't streamed to the joiner
        {
            plantRing.position = new Vector3(transform.position.x, 0.03f, transform.position.z);
            guard.position = new Vector3(transform.position.x, 0.05f, transform.position.z);
            guard.rotation = Quaternion.Euler(0, yaw, 0);
        }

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

    /// <summary>The button: tap with a direction to dash, hold to plant.</summary>
    void Act(float dt)
    {
        var dir = InputDir();
        if (Controls.ActionPressed(Index))
        {
            armed = true;
            held = 0f;
            plantDelay = dir == Vector3.zero ? 0f : PlantDelay;
            if (dir != Vector3.zero && dashTimer <= 0f) Dash(dir);
            else if (dir == Vector3.zero && plantTimer > 0f) Sfx.Play(Sound.Empty, 0.5f);
        }
        if (!Controls.ActionHeld(Index))
        {
            armed = false;
            if (Planted) Unplant();
            return;
        }

        held += dt;
        if (!Planted && armed && held >= plantDelay && plantTimer <= 0f)
        {
            Planted = true;
            plantLeft = PlantTime;
            charge = 0f;
            squash = 0.25f;
            Sfx.Play(Sound.Brace, 0.8f);
        }
        if (!Planted) return;

        if (dir != Vector3.zero) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, PlantTurn * dt);
        if (Speed > 3f && Random.value < dt * 40f) // skid marks
            Fx.Burst(scenario.transform, transform.position + Vector3.down * 0.5f, new Color(0.8f, 0.68f, 0.5f), 1, 3f, 0.18f, 0.4f, 8f);
        plantLeft -= dt;
        if (plantLeft <= 0f) Unplant();
    }

    void Dash(Vector3 dir)
    {
        // Snap straight into the dash direction (no fighting existing momentum).
        rb.SetVel(dir * DashSpeed + Vector3.up * rb.Vel().y);
        dashTimer = DashCooldown;
        charge = ChargeTime;
        trailTime = 0.3f;
        Sfx.Play(Sound.Dash);
        Fx.Shockwave(scenario.transform, transform.position + Vector3.down * 0.55f, UI.Alpha(Make.PlayerColors[Index], 0.5f), 0.3f, 1.4f, 0.3f);
        Fx.Burst(scenario.transform, transform.position + Vector3.down * 0.5f, new Color(0.8f, 0.68f, 0.5f), 6, 4f, 0.16f, 0.4f, 6f, bias: -dir * 1.5f);
        Fx.Shake(cam, 0.12f);
    }

    void Unplant()
    {
        Planted = false;
        armed = false;
        plantTimer = PlantCooldown;
    }

    // ---------------------------------------------------------------- grappling (see SumoRing)

    Vector3 Toward(SumoBall other)
    {
        var d = other.transform.position - transform.position;
        d.y = 0f;
        return d.normalized;
    }

    /// <summary>Would this player, planted, catch a charge from there?</summary>
    public bool Faces(SumoBall other) => Vector3.Angle(Forward, Toward(other)) < GuardAngle;
    public bool ChargingAt(SumoBall other) => charge > 0f && Vector3.Dot(lastVel, Toward(other)) > 5f;

    public void Lock()
    {
        Unplant();
        charge = trailTime = 0f;
        squash = 0.3f;
    }

    public void Stagger() => squash = 0.3f;

    /// <summary>Held in the grapple: go where it goes.</summary>
    public void Haul(Vector3 to)
    {
        var d = to - transform.position;
        d.y = 0f;
        rb.SetVel(Vector3.ClampMagnitude(d / Time.fixedDeltaTime, 10f) + Vector3.up * Mathf.Min(0f, rb.Vel().y));
        var facing = Toward(scenario.Rival(this));
        yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-14f * Time.fixedDeltaTime));
    }

    /// <summary>The grapple is over. A thrown player can't dash straight back out of it.</summary>
    public void Unlock(Vector3 thrown)
    {
        Unplant();
        rb.SetVel(thrown + Vector3.up * Mathf.Min(0f, rb.Vel().y));
        if (thrown == Vector3.zero) return;
        dashTimer = DashCooldown;
        squash = 0.35f;
    }

    // ---------------------------------------------------------------- physics

    void FixedUpdate()
    {
        var vel = rb.Vel();
        lastVel = vel;
        if (!scenario.IsPlaying || scenario.Grappling) return;
        // Responsive steering: accelerate toward the wished velocity, turn/brake hard, but let
        // knockback (speed above max) carry so bumps still send you flying.
        var flat = new Vector3(vel.x, 0, vel.z);
        var input = InputDir();
        var wish = Planted ? Vector3.zero : input * MaxSpeed;
        float accel;
        if (Planted) accel = PlantBrake;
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
        if (other != null) Hit(other, c.relativeVelocity.magnitude, c.GetContact(0).point, Index == 0);
    }

    // Charging someone you're already leaning on isn't a new collision, but it has to beat a plant all the same.
    void OnCollisionStay(Collision c)
    {
        var other = c.collider.GetComponent<SumoBall>();
        if (other != null && other.Planted && ChargingAt(other)) Hit(other, (lastVel - other.lastVel).magnitude, c.GetContact(0).point, true);
    }

    void Hit(SumoBall other, float speed, Vector3 point, bool show)
    {
        // Both are told about the same collision. Whoever hears first starts the grapple.
        if (scenario.Grappling || scenario.TryGrapple(other, this) || scenario.TryGrapple(this, other)) return;
        var dir = Toward(other);

        // Extra punch, mostly for whoever was doing the charging.
        float mine = Mathf.Max(0f, Vector3.Dot(lastVel, dir)), theirs = Mathf.Max(0f, Vector3.Dot(other.lastVel, -dir));
        float share = mine + theirs > 0.1f ? mine / (mine + theirs) : 0.5f;
        float punch = speed * BumpBoost * Mathf.Lerp(1f, LateBump, scenario.Progress) * Mathf.Lerp(0.55f, 1.45f, share) * (giant > 0f ? 1.35f : 1f);
        if (other.Planted)
        {
            if (other.Faces(this)) punch *= PlantResist;
            else if (speed > 4f) other.Unplant(); // or their brakes would soak it up
        }
        other.rb.AddForce(dir * punch, ForceMode.Impulse);
        squash = Mathf.Clamp(speed * 0.035f, 0.05f, 0.35f);

        if (!show || speed < 1.5f) return; // effects once per hit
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
