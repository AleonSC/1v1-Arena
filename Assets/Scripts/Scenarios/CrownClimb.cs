using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 2D side-view platformer: a narrow stone tower on a sunny hillside. Both players climb the same
/// zig-zag of one-way platforms, so they're always within reach of each other. Bubble your rival to
/// yank them back, stomp on them, kick off the walls, ride the springs. Hold the crown for a moment
/// to win; on time-out, whoever is higher wins.
/// </summary>
public class CrownClimb : Scenario
{
    public override string Title => "Crown Climb";
    public override string Instructions => "Climb the tower and hold the crown for a second. Bubble your rival to yank them back toward you, or stomp on their head! Hold jump to go higher, and kick off the walls. At time-out, highest wins.";
    public override string ControlsHint => "P1: A/D move, Space jump, Click bubble pull      P2: Left/Right move, Up jump, Enter bubble pull";
    public override float TimeLimit => 45f;

    // Draw order (higher = in front).
    public const int OrderSky = -100, OrderFar = -90, OrderCloud = -85, OrderHills = -80, OrderLevel = 0, OrderCrown = 7, OrderPlayer = 10, OrderFx = 20;

    static readonly Color Dirt = new Color(0.55f, 0.37f, 0.23f), DirtDark = new Color(0.4f, 0.26f, 0.16f);
    static readonly Color Grass = new Color(0.42f, 0.78f, 0.32f), GrassDark = new Color(0.3f, 0.6f, 0.24f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.18f);
    public static readonly Color DustColor = new Color(0.86f, 0.78f, 0.62f, 0.9f);

    public const float CrownY = 18.6f;
    public const float TowerHalf = 6.5f; // inner half-width of the tower: keeps both players close
    readonly PlatformerPlayer[] players = new PlatformerPlayer[2];
    const float TowerTop = 20.6f;
    const float HoldTime = 1.1f, GrabRange = 1.1f;
    readonly List<Ledge> platforms = new List<Ledge>();
    readonly float[] hold = new float[2]; // 0..1 progress toward claiming the crown
    readonly List<Transform> banners = new List<Transform>();
    PhysicsMaterial2D slippery;
    Transform crown, holdBack;
    SpriteRenderer holdFill;
    SpriteRenderer crownHalo;
    Camera cam;
    float sparkleTimer, holdTick;

    public override void BuildWorld()
    {
        Make.Atmosphere(Color.white, Color.white, Color.white, Color.white, 0f);
        cam = Make.Cam(transform, "Camera", new Color(0.42f, 0.66f, 0.97f));
        cam.orthographic = true;
        cam.orthographicSize = 12.2f; // room for the crown below the scoreboard
        cam.transform.localPosition = new Vector3(0, 11, -10);
        cam.GetComponent<PostFx>().Set(0.12f, 0.92f, 0.28f, 1.12f, 0.2f);
        cam.gameObject.AddComponent<CameraShake>().Magnitude = 0.3f;

        BuildBackground();

        // No friction, or players would stick to walls while pushing against them.
        slippery = new PhysicsMaterial2D("Slippery") { friction = 0f, bounciness = 0f };

        // Ground: dirt with a grassy top.
        Solid(new Vector2(0, -0.5f), new Vector2(50, 1));
        Make.Sprite2D(transform, new Vector2(0, -1.6f), new Vector2(50, 3.2f), Dirt, OrderLevel);
        Make.Sprite2D(transform, new Vector2(0, -0.12f), new Vector2(50, 0.3f), Grass, OrderLevel + 1);
        for (int i = 0; i < 40; i++)
        {
            float x = Random.Range(-24f, 24f), s = Random.Range(0.25f, 0.45f);
            if (Mathf.Abs(Mathf.Abs(x) - TowerHalf) < 0.8f) continue; // not inside the walls
            Make.Sprite2D(transform, new Vector2(x, s * 0.5f), new Vector2(s * 0.7f, s), GrassDark, OrderLevel + 2, Make.Triangle, "Tuft");
        }

        BuildTower();

        // Zig-zag: a wide main ledge alternating sides, plus a small side step on the other side.
        // Every route goes through the middle, so players keep running into each other. Two of the
        // main ledges slide, and the side steps crumble shortly after someone lands on them.
        float flip = Random.value < 0.5f ? 1f : -1f;
        for (int row = 1; row <= 5; row++)
        {
            float y = row * 3f, side = (row % 2 == 0 ? 1f : -1f) * flip;
            bool slides = row == 2 || row == 4;
            var main = Platform(new Vector2(side * (slides ? 2f : Random.Range(1.4f, 2.4f)), y), slides ? 4.4f : Random.Range(4.6f, 5.4f), Look.Grass);
            if (slides) main.Slide(1.6f, row == 2 ? 0.9f : 1.25f);
            if (row < 5) Platform(new Vector2(-side * 4.9f, y + Random.Range(-0.4f, 0.4f)), 2.4f, Look.Crumbling);
        }
        Platform(new Vector2(0, 17.5f), 5f, Look.Summit);

        for (int s = -1; s <= 1; s += 2) SpringPad(new Vector2(s * 5.4f, 0f));

        BuildCrown();

        for (int p = 0; p < 2; p++)
        {
            var go = new GameObject(Make.PlayerName(p));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector2(p == 0 ? -1.2f : 1.2f, 0.5f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.9f, 0.9f);
            box.sharedMaterial = slippery;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            players[p] = go.AddComponent<PlatformerPlayer>();
            players[p].Init(this, p, cam);
        }
        for (int p = 0; p < 2; p++) { players[p].Rival = players[1 - p]; players[p].Ledges = platforms; }
    }

    /// <summary>Stone shaft: both players climb the same route inside it.</summary>
    void BuildTower()
    {
        Color stone = new Color(0.5f, 0.5f, 0.57f), mortar = new Color(0.36f, 0.36f, 0.43f);
        const float top = TowerTop, bottom = -1f;
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * (TowerHalf + 0.6f), mid = (top + bottom) / 2f;
            Solid(new Vector2(x, 15f), new Vector2(1.2f, 34f)); // taller than it looks, so nobody hops out
            Make.Sprite2D(transform, new Vector2(x, mid), new Vector2(1.2f, top - bottom), stone, OrderLevel + 3, null, "Wall");
            int course = 0;
            for (float y = bottom; y < top - 0.3f; y += 0.9f, course++)
            {
                Make.Sprite2D(transform, new Vector2(x, y), new Vector2(1.2f, 0.07f), mortar, OrderLevel + 5, null, "Mortar");
                Make.Sprite2D(transform, new Vector2(x + (course % 2 == 0 ? -0.2f : 0.25f), y + 0.45f), new Vector2(0.07f, 0.9f), mortar, OrderLevel + 5, null, "Joint");
                if (Random.value < 0.3f)
                    Make.Sprite2D(transform, new Vector2(x + Random.Range(-0.3f, 0.3f), y + 0.45f), new Vector2(0.45f, 0.75f), Make.Vary(stone, 0.12f), OrderLevel + 4, null, "Brick");
            }
            Make.Sprite2D(transform, new Vector2(x - side * 0.54f, mid), new Vector2(0.12f, top - bottom), Color.Lerp(stone, Color.white, 0.3f), OrderLevel + 6, null, "Edge");
            for (int i = -1; i <= 1; i++) // battlements
                Make.Sprite2D(transform, new Vector2(x + i * 0.62f, top + 0.3f), new Vector2(0.4f, 0.7f), stone, OrderLevel + 3, null, "Merlon");
            Make.Sprite2D(transform, new Vector2(x, top), new Vector2(1.7f, 0.3f), Make.Shade(stone, 0.85f), OrderLevel + 4, null, "Parapet");
            for (float y = 1.5f; y < 18f; y += Random.Range(2.2f, 4f)) // ivy
                for (int leaf = 0; leaf < 5; leaf++)
                    Make.Sprite2D(transform, new Vector2(x - side * Random.Range(0.35f, 0.62f), y + leaf * 0.28f), Vector2.one * Random.Range(0.22f, 0.4f), Make.Vary(GrassDark, 0.2f), OrderLevel + 7, Make.Circle, "Ivy");
        }

        // Shaded back wall with arched windows, so the tower reads as one space.
        Make.Sprite2D(transform, new Vector2(0, (top + bottom) / 2f), new Vector2(TowerHalf * 2f, top - bottom), new Color(0.27f, 0.29f, 0.42f, 0.5f), OrderHills + 1, null, "BackWall");
        for (int i = 0; i < 40; i++)
            Make.Sprite2D(transform, new Vector2(Random.Range(-TowerHalf + 0.6f, TowerHalf - 0.6f), Random.Range(0.4f, 20f)), new Vector2(Random.Range(0.7f, 1.1f), 0.42f), new Color(0.2f, 0.22f, 0.34f, 0.22f), OrderHills + 2, null, "BackBrick");
        for (int i = 0; i < 4; i++)
        {
            var at = new Vector2((i % 2 == 0 ? -1f : 1f) * 3.4f, 4.6f + i * 3.6f);
            var glass = new Color(1f, 0.9f, 0.66f, 0.6f);
            Make.Sprite2D(transform, at, new Vector2(1.2f, 1.5f), glass, OrderHills + 3, null, "Window");
            Make.Sprite2D(transform, at + Vector2.up * 0.75f, new Vector2(1.2f, 1.2f), glass, OrderHills + 3, Make.Circle, "WindowArch");
            Make.Sprite2D(transform, at + Vector2.up * 0.3f, new Vector2(0.1f, 2f), new Color(0.24f, 0.25f, 0.36f), OrderHills + 4, null, "WindowBar");
        }

        // Player banners flutter from the battlements.
        for (int p = 0; p < 2; p++)
        {
            float x = (p == 0 ? -1f : 1f) * (TowerHalf + 0.6f);
            Make.Sprite2D(transform, new Vector2(x, top + 1.1f), new Vector2(0.1f, 1.8f), new Color(0.35f, 0.25f, 0.2f), OrderLevel + 2, null, "Pole");
            for (int i = 0; i < 5; i++)
                banners.Add(Make.Sprite2D(transform, new Vector2(x + 0.2f + i * 0.3f, top + 1.5f), new Vector2(0.32f, 0.85f - i * 0.1f), Make.Shade(Make.PlayerColors[p], 1f - i * 0.05f), OrderLevel + 2, null, "Banner").transform);
        }
    }

    void SpringPad(Vector2 pos)
    {
        var go = new GameObject("Spring").transform;
        go.SetParent(transform, false);
        go.localPosition = pos;
        Make.Sprite2D(go, new Vector2(0, 0.1f), new Vector2(1.3f, 0.2f), new Color(0.3f, 0.3f, 0.36f), OrderLevel + 2, null, "Base");
        var pad = go.gameObject.AddComponent<Spring>();
        pad.Coil = Make.Sprite2D(go, new Vector2(0, 0.28f), new Vector2(0.7f, 0.24f), new Color(0.75f, 0.76f, 0.82f), OrderLevel + 2, null, "Coil").transform;
        pad.Plate = Make.Sprite2D(go, new Vector2(0, 0.44f), new Vector2(1.2f, 0.16f), new Color(1f, 0.45f, 0.35f), OrderLevel + 3, null, "Plate").transform;
        pad.Players = players;
        pad.Scenario = this;
    }

    void BuildBackground()
    {
        // Sky gradient: warm horizon to deep blue.
        var horizon = new Color(1f, 0.88f, 0.68f);
        var top = new Color(0.36f, 0.6f, 0.96f);
        for (int i = 0; i < 64; i++)
            Make.Sprite2D(transform, new Vector2(0, -1.5f + i * 0.4f), new Vector2(60, 0.42f), Color.Lerp(horizon, top, i / 60f), OrderSky, null, "Sky");

        Make.Sprite2D(transform, new Vector2(10.5f, 15f), new Vector2(7f, 7f), new Color(1f, 0.95f, 0.7f, 0.25f), OrderSky + 1, Make.Circle, "SunHalo");
        Make.Sprite2D(transform, new Vector2(10.5f, 15f), new Vector2(5f, 5f), new Color(1f, 0.95f, 0.7f, 0.35f), OrderSky + 1, Make.Circle, "SunHalo");
        Make.Sprite2D(transform, new Vector2(10.5f, 15f), new Vector2(3.6f, 3.6f), new Color(1f, 0.96f, 0.75f), OrderSky + 2, Make.Circle, "Sun");

        for (int i = 0; i < 7; i++)
        {
            float x = -24f + i * 8f + Random.Range(-1.5f, 1.5f), hgt = Random.Range(7f, 11f);
            Make.Sprite2D(transform, new Vector2(x, hgt * 0.5f - 1f), new Vector2(hgt * 1.4f, hgt), Make.Vary(new Color(0.56f, 0.66f, 0.84f), 0.05f), OrderFar, Make.Triangle, "Mountain");
            Make.Sprite2D(transform, new Vector2(x, hgt - 1f - hgt * 0.14f), new Vector2(hgt * 0.4f, hgt * 0.28f), new Color(0.95f, 0.97f, 1f), OrderFar + 1, Make.Triangle, "Snow");
        }

        for (int i = 0; i < 7; i++)
        {
            var cloud = new GameObject("Cloud").transform;
            cloud.SetParent(transform, false);
            cloud.localPosition = new Vector2(Random.Range(-26f, 26f), Random.Range(9f, 21f));
            for (int j = 0; j < 4; j++)
            {
                float s = Random.Range(1.4f, 2.4f);
                Make.Sprite2D(cloud, new Vector2(j * 0.9f - 1.3f, (j % 2) * 0.4f), new Vector2(s, s * 0.8f), new Color(1, 1, 1, 0.92f), OrderCloud, Make.Circle, "Puff");
            }
            cloud.gameObject.AddComponent<Drifter>().Speed = Random.Range(0.3f, 0.8f);
        }

        for (int i = 0; i < 9; i++) // a paler, farther row first
        {
            float s = Random.Range(10f, 15f);
            Make.Sprite2D(transform, new Vector2(-25f + i * 6.5f, 0.2f - s * 0.1f), new Vector2(s, s * 0.6f), Make.Vary(new Color(0.6f, 0.78f, 0.62f), 0.05f), OrderHills - 1, Make.Circle, "FarHill");
        }
        for (int i = 0; i < 24; i++) // pine trees on the near hills
        {
            float x = Random.Range(8.5f, 23f) * (i % 2 == 0 ? 1f : -1f), h = Random.Range(1.4f, 2.8f), y = Random.Range(0f, 1.2f);
            var green = Make.Vary(new Color(0.25f, 0.5f, 0.36f), 0.15f);
            Make.Sprite2D(transform, new Vector2(x, y), new Vector2(0.16f, 0.6f), DirtDark, OrderHills + 1, null, "Trunk");
            Make.Sprite2D(transform, new Vector2(x, y + h * 0.45f), new Vector2(h * 0.6f, h * 0.7f), green, OrderHills + 2, Make.Triangle, "Pine");
            Make.Sprite2D(transform, new Vector2(x, y + h * 0.75f), new Vector2(h * 0.45f, h * 0.6f), Color.Lerp(green, Color.white, 0.08f), OrderHills + 3, Make.Triangle, "Pine");
        }
        for (int i = 0; i < 8; i++)
        {
            float s = Random.Range(9f, 14f);
            Make.Sprite2D(transform, new Vector2(-24f + i * 7f, -s * 0.22f), new Vector2(s, s * 0.7f), Make.Vary(new Color(0.48f, 0.72f, 0.46f), 0.06f), OrderHills, Make.Circle, "Hill");
        }
    }

    void Solid(Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Collider");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        go.AddComponent<BoxCollider2D>().size = size;
    }

    enum Look { Grass, Crumbling, Summit }

    Ledge Platform(Vector2 pos, float width, Look look)
    {
        // Collision: a thin one-way box whose top is at pos.y + 0.2.
        var go = new GameObject("Platform");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(width, 0.4f);
        col.usedByEffector = true;
        go.AddComponent<PlatformEffector2D>().useOneWay = true;
        var ledge = go.AddComponent<Ledge>();
        ledge.Init(this, width, look == Look.Crumbling);
        platforms.Add(ledge);

        // Looks: rounded slab with a grass (or gold) top. Crumbling steps are cracked, bare stone.
        bool summit = look == Look.Summit, weak = look == Look.Crumbling;
        var body = summit ? new Color(0.93f, 0.9f, 0.84f) : weak ? new Color(0.72f, 0.62f, 0.5f) : Dirt;
        var under = summit ? new Color(0.75f, 0.72f, 0.68f) : weak ? new Color(0.5f, 0.42f, 0.34f) : DirtDark;
        var topColor = summit ? Gold : weak ? new Color(0.88f, 0.8f, 0.66f) : Grass;
        var art = ledge.Art;
        Make.Sprite2D(art, new Vector2(0, -0.6f), new Vector2(width - 0.4f, 0.35f), new Color(0, 0, 0, 0.12f), OrderLevel - 1, null, "Shadow");
        Make.Sprite2D(art, new Vector2(0, -0.08f), new Vector2(width - 0.5f, 0.56f), body, OrderLevel);
        for (int s = -1; s <= 1; s += 2)
            Make.Sprite2D(art, new Vector2(s * (width / 2f - 0.28f), -0.08f), new Vector2(0.56f, 0.56f), body, OrderLevel, Make.Circle);
        Make.Sprite2D(art, new Vector2(0, -0.3f), new Vector2(width - 0.6f, 0.1f), under, OrderLevel + 1);
        Make.Sprite2D(art, new Vector2(0, 0.14f), new Vector2(width, 0.16f), topColor, OrderLevel + 2);
        for (int s = -1; s <= 1; s += 2)
            Make.Sprite2D(art, new Vector2(s * (width / 2f), 0.14f), new Vector2(0.16f, 0.16f), topColor, OrderLevel + 2, Make.Circle);

        if (weak)
        {
            for (int i = -1; i <= 1; i++)
                Make.Sprite2D(art, new Vector2(i * 0.65f, -0.05f), new Vector2(0.06f, 0.42f), under, OrderLevel + 1, null, "Crack").transform.localRotation = Quaternion.Euler(0, 0, 25f * (i == 0 ? -1f : 1f));
            return ledge;
        }
        if (summit) return ledge;
        for (float x = -width / 2f + 0.3f; x < width / 2f - 0.2f; x += Random.Range(0.35f, 0.7f)) // grass blades and hanging roots
        {
            float h = Random.Range(0.14f, 0.3f);
            Make.Sprite2D(art, new Vector2(x, 0.2f + h * 0.5f), new Vector2(h * 0.7f, h), GrassDark, OrderLevel + 1, Make.Triangle, "Blade");
        }
        if (Random.value < 0.7f) // a little flower
        {
            float fx = Random.Range(-width / 2f + 0.5f, width / 2f - 0.5f);
            Make.Sprite2D(art, new Vector2(fx, 0.38f), new Vector2(0.06f, 0.3f), GrassDark, OrderLevel + 1);
            Make.Sprite2D(art, new Vector2(fx, 0.55f), new Vector2(0.24f, 0.24f), Make.Vary(new Color(1f, 0.45f, 0.6f), 0.15f), OrderLevel + 2, Make.Circle);
            Make.Sprite2D(art, new Vector2(fx, 0.55f), new Vector2(0.1f, 0.1f), Gold, OrderLevel + 3, Make.Circle);
        }
        return ledge;
    }

    void BuildCrown()
    {
        crown = new GameObject("Crown").transform;
        crown.SetParent(transform, false);
        crown.localPosition = new Vector2(0, CrownY);
        crownHalo = Make.Sprite2D(crown, Vector2.zero, new Vector2(2.6f, 2.6f), new Color(1f, 0.9f, 0.4f, 0.3f), OrderCrown - 1, Make.Circle, "Halo");
        Make.Sprite2D(crown, new Vector2(0, -0.22f), new Vector2(1.1f, 0.36f), Gold, OrderCrown);
        for (int i = -1; i <= 1; i++)
        {
            Make.Sprite2D(crown, new Vector2(i * 0.38f, 0.12f), new Vector2(0.38f, i == 0 ? 0.62f : 0.5f), Gold, OrderCrown, Make.Triangle);
            Make.Sprite2D(crown, new Vector2(i * 0.38f, i == 0 ? 0.45f : 0.39f), new Vector2(0.14f, 0.14f), i == 0 ? new Color(1f, 0.25f, 0.3f) : new Color(0.3f, 0.6f, 1f), OrderCrown + 1, Make.Circle);
        }
        Make.Sprite2D(crown, new Vector2(0, -0.22f), new Vector2(0.18f, 0.18f), new Color(0.3f, 1f, 0.6f), OrderCrown + 1, Make.Circle, "Gem");

        // Claim bar over the crown, hidden until someone reaches it.
        holdBack = Make.Sprite2D(transform, new Vector2(0, CrownY + 1.25f), new Vector2(2.6f, 0.36f), new Color(0.05f, 0.05f, 0.08f, 0.85f), OrderFx + 1, null, "HoldBack").transform;
        holdFill = Make.Sprite2D(transform, new Vector2(0, CrownY + 1.25f), new Vector2(0f, 0.22f), Color.white, OrderFx + 2, null, "HoldFill");
        holdBack.gameObject.SetActive(false);
    }

    protected override void Update()
    {
        base.Update();
        if (crown == null) return; // HUD-only copy on an online client has no world
        // Crown idles (bob, tilt, pulsing halo) even during the intro.
        crown.localPosition = new Vector2(0, CrownY + Mathf.Sin(Time.time * 2.5f) * 0.15f);
        crown.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 1.7f) * 8f);
        crownHalo.transform.localScale = Vector3.one * (2.4f + 0.4f * Mathf.Sin(Time.time * 4f) + 1.6f * Mathf.Max(hold[0], hold[1]));
        for (int i = 0; i < banners.Count; i++)
        {
            var b = banners[i].localPosition;
            b.y = TowerTop + 1.5f + Mathf.Sin(Time.time * 5f - i % 5 * 0.9f) * 0.05f * (i % 5 + 1);
            banners[i].localPosition = b;
        }
        sparkleTimer -= Time.deltaTime;
        if (sparkleTimer <= 0f && crown.gameObject.activeSelf)
        {
            sparkleTimer = 0.25f;
            Fx.Burst2D(transform, (Vector2)crown.position + Random.insideUnitCircle * 0.8f, new Color(1f, 0.97f, 0.7f), 1, 0.6f, 0.15f, 0.6f, 0f, OrderFx);
        }
    }

    protected override void Tick()
    {
        // Hold on to the crown to claim it. Nobody gains while both are on it; getting stomped or bubbled drops it.
        bool on0 = Holding(0), on1 = Holding(1);
        for (int p = 0; p < 2; p++)
        {
            bool mine = p == 0 ? on0 : on1, theirs = p == 0 ? on1 : on0;
            if (mine && !theirs) hold[p] += Time.deltaTime / HoldTime;
            else if (!mine) hold[p] = players[p].Helpless ? 0f : Mathf.Max(0f, hold[p] - Time.deltaTime * 2f);
        }

        int lead = hold[0] >= hold[1] ? 0 : 1;
        float best = Mathf.Clamp01(hold[lead]);
        holdBack.gameObject.SetActive(best > 0f);
        holdFill.color = on0 && on1 ? Color.Lerp(Color.white, Gold, Mathf.PingPong(Time.time * 6f, 1f)) : Color.Lerp(Make.PlayerColors[lead], Color.white, 0.15f);
        holdFill.transform.localScale = new Vector3(2.4f * best, 0.22f, 1f);
        holdFill.transform.localPosition = new Vector2(-1.2f * (1f - best), CrownY + 1.25f);

        holdTick -= Time.deltaTime;
        if (best > 0f && on0 != on1 && holdTick <= 0f)
        {
            holdTick = 0.14f;
            Sfx.Play(Sound.Beep, 0.5f, 1f + best);
            Fx.Burst2D(transform, crown.position, Gold, 2, 4f, 0.2f, 0.4f, 0f, OrderFx);
        }

        for (int p = 0; p < 2; p++)
        {
            if (hold[p] < 1f) continue;
            Fx.Burst2D(transform, crown.position, Gold, 40, 11f, 0.4f, 1f, 8f, OrderFx);
            Fx.Burst2D(transform, crown.position, Make.PlayerColors[p], 24, 8f, 0.35f, 0.9f, 8f, OrderFx);
            Fx.Shake(cam, 0.4f);
            Sfx.Play(Sound.Pickup);
            crown.gameObject.SetActive(false);
            holdBack.gameObject.SetActive(false);
            holdFill.gameObject.SetActive(false);
            DeclareWinner(p);
            return;
        }
    }

    bool Holding(int p) => !players[p].Helpless && Vector2.Distance(players[p].transform.position, crown.position) < GrabRange;

    protected override int DecideOnTimeout()
    {
        float y0 = players[0].transform.position.y, y1 = players[1].transform.position.y;
        if (Mathf.Abs(y0 - y1) < 0.5f) return -1;
        return y0 > y1 ? 0 : 1;
    }

    // ---------------------------------------------------------------- HUD: height race

    public override float[] HudData() => new[]
    {
        Mathf.Clamp01(players[0].transform.position.y / CrownY),
        Mathf.Clamp01(players[1].transform.position.y / CrownY),
    };

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < 2) return;
        var track = new Rect(36, 220, 44, 640);
        UI.Panel(new Rect(track.x - 8, track.y - 60, track.width + 16, track.height + 80), UI.Alpha(UI.Dark, 0.75f));
        UI.Panel(new Rect(track.center.x - 4, track.y, 8, track.height), new Color(1, 1, 1, 0.25f));
        UI.Circle(new Vector2(track.center.x, track.y - 28), 16, Gold);
        for (int i = 0; i < 2; i++)
        {
            float y = track.yMax - d[i] * track.height;
            var r = new Rect(track.center.x - 16 + (i == 0 ? -6 : 6), y - 16, 32, 32);
            UI.Panel(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Color.black);
            UI.Panel(r, Make.PlayerColors[i]);
        }
    }

    // ---------------------------------------------------------------- Bot

    float botPause, botNextPauseCheck, botLandX;

    public override int BotThink(int p)
    {
        var me = players[p];
        var pos = (Vector2)me.transform.position;
        float feet = pos.y - 0.45f;

        if (!me.OnGround && me.Rising) return Bot.Bit(Controls.Up) | BotSteer(pos.x, botLandX); // keep the jump going, drift over the landing spot

        // Easy bots hesitate now and then.
        botNextPauseCheck -= Time.deltaTime;
        if (botNextPauseCheck <= 0f)
        {
            botNextPauseCheck = 1f;
            if (Random.value < Bot.BySkill(0.35f, 0f)) botPause = Random.Range(0.3f, 0.8f);
        }
        botPause -= Time.deltaTime;
        if (botPause > 0f) return 0;

        // Pick the reachable platform above that's closest sideways; one-way platforms let us jump up through it.
        float targetX = crown.position.x, slack = 0.3f;
        bool jump = false;
        if (crown.position.y - pos.y > 1.2f)
        {
            float bestScore = float.MaxValue;
            foreach (var plat in platforms)
            {
                if (!plat.Solid) continue;
                float rise = plat.Top - feet;
                if (rise < 0.3f || rise > 3.4f) continue;
                float score = Mathf.Abs(plat.X - pos.x) - plat.Width * 0.25f;
                if (score < bestScore) { bestScore = score; targetX = plat.X; slack = plat.Width / 2f - 0.4f; }
            }
            jump = bestScore < float.MaxValue && Mathf.Abs(targetX - pos.x) < slack;
        }
        botLandX = targetX;

        if (jump) return me.OnGround ? Bot.Tap(Controls.Up) : 0;
        return BotSteer(pos.x, targetX);
    }

    static int BotSteer(float x, float targetX) =>
        Mathf.Abs(targetX - x) > 0.25f ? Bot.Bit(targetX > x ? Controls.Right : Controls.Left) : 0;

    // The bubble reads Controls.Fps(...).Fire, so the bot "clicks" here. Only worth it on a rival who's ahead.
    public override FpsInput BotFps(int p)
    {
        var input = new FpsInput();
        var me = players[p];
        if (me == null) return input;
        input.JumpHeld = true; // bots always take the full jump
        Vector2 d = players[1 - p].transform.position - me.transform.position;
        input.Fire = d.y > 1f && d.magnitude < PlatformerPlayer.PullRange - 0.2f && me.AttackReady && Random.value < Bot.BySkill(0.03f, 0.25f);
        return input;
    }
}

/// <summary>A one-way platform. Can slide side to side (carrying whoever stands on it) or crumble when stood on.</summary>
public class Ledge : MonoBehaviour
{
    const float CrumbleDelay = 0.7f, RegrowTime = 3f;

    public float Width { get; private set; }
    public float X => transform.position.x;
    /// <summary>Height of the walkable surface.</summary>
    public float Top => transform.position.y + 0.2f;
    public bool Solid => box.enabled;
    /// <summary>Sideways speed right now, for carrying riders.</summary>
    public float SpeedX { get; private set; }
    /// <summary>All sprites go under here, so they can shake and drop without moving the collider.</summary>
    public Transform Art { get; private set; }

    Scenario scenario;
    BoxCollider2D box;
    Rigidbody2D rb;
    bool weak;
    float centre, reach, rate, phase, breaking = -1f, gone;

    public void Init(Scenario s, float width, bool crumbles)
    {
        scenario = s; Width = width; weak = crumbles;
        box = GetComponent<BoxCollider2D>();
        Art = new GameObject("Art").transform;
        Art.SetParent(transform, false);
    }

    public void Slide(float distance, float radiansPerSecond)
    {
        reach = distance; rate = radiansPerSecond;
        centre = transform.localPosition.x;
        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    /// <summary>Let someone drop straight through (or stop letting them).</summary>
    public void LetThrough(Collider2D who, bool pass) => Physics2D.IgnoreCollision(box, who, pass);

    /// <summary>Is a player-sized box centred here overlapping the slab?</summary>
    public bool Overlaps(Vector2 p) =>
        Mathf.Abs(p.x - X) < Width / 2f + 0.45f && p.y - 0.45f < Top - 0.05f && p.y + 0.45f > Top - 0.4f;

    /// <summary>Someone is standing here.</summary>
    public void Press()
    {
        if (!weak || breaking >= 0f || !Solid) return;
        breaking = CrumbleDelay;
        Sfx.Play(Sound.Crumble, 0.35f, 1.3f);
    }

    void FixedUpdate()
    {
        if (rb == null || !scenario.IsPlaying) { SpeedX = 0f; return; }
        phase += Time.fixedDeltaTime * rate;
        float x = centre + Mathf.Sin(phase) * reach;
        SpeedX = Mathf.Cos(phase) * reach * rate;
        rb.MovePosition(new Vector2(x, rb.position.y));
    }

    void Update()
    {
        if (!weak) return;
        float dt = Time.deltaTime;
        if (breaking >= 0f)
        {
            breaking -= dt;
            Art.localPosition = Random.insideUnitCircle * 0.05f;
            if (breaking >= 0f) return;
            box.enabled = false;
            gone = RegrowTime;
            Art.gameObject.SetActive(false);
            for (int i = -2; i <= 2; i++)
                Fx.Burst2D(scenario.transform, (Vector2)transform.position + Vector2.right * i * Width * 0.2f, new Color(0.72f, 0.62f, 0.5f), 3, 3f, 0.42f, 0.8f, 18f, CrownClimb.OrderFx);
            Sfx.Play(Sound.Crumble, 0.8f);
        }
        else if (gone > 0f)
        {
            gone -= dt;
            if (gone > 0f) return;
            box.enabled = true;
            Art.gameObject.SetActive(true);
            Art.localPosition = Vector3.zero;
            Art.localScale = Vector3.zero;
        }
        else Art.localScale = Vector3.MoveTowards(Art.localScale, Vector3.one, dt * 8f); // pop back in
    }
}

/// <summary>Launches a player who lands on it.</summary>
public class Spring : MonoBehaviour
{
    const float Launch = 21.5f;
    public PlatformerPlayer[] Players;
    public Scenario Scenario;
    public Transform Coil, Plate;
    float stretch, rest;

    void Update()
    {
        rest -= Time.deltaTime;
        stretch = Mathf.Lerp(stretch, 0f, 1f - Mathf.Exp(-9f * Time.deltaTime));
        Coil.localScale = new Vector3(0.7f, 0.24f + stretch, 1f);
        Coil.localPosition = new Vector2(0, 0.28f + stretch * 0.5f);
        Plate.localPosition = new Vector2(0, 0.44f + stretch);
        if (!Scenario.IsPlaying || rest > 0f) return;
        foreach (var p in Players)
        {
            if (p == null || p.Rising) continue;
            var d = p.transform.position - transform.position;
            if (Mathf.Abs(d.x) > 0.75f || d.y < 0f || d.y > 0.95f) continue;
            p.Launch(Launch);
            stretch = 0.8f;
            rest = 0.25f;
            Fx.Burst2D(Scenario.transform, transform.position + Vector3.up * 0.5f, new Color(1f, 0.8f, 0.5f), 10, 6f, 0.25f, 0.4f, 0f, CrownClimb.OrderFx, Vector2.up);
            Sfx.Play(Sound.Spring);
            return;
        }
    }
}

public class PlatformerPlayer : MonoBehaviour
{
    public int Index { get; private set; }
    public PlatformerPlayer Rival { get; set; }
    public List<Ledge> Ledges { get; set; }

    const float MoveSpeed = 8f, Accel = 75f, AirAccel = 50f, JumpSpeed = 15f, JumpCut = 0.45f, MaxFall = 20f;
    const float CoyoteTime = 0.1f, JumpBuffer = 0.12f;
    const float WallSlideSpeed = 3f, WallKickX = 9.5f, WallKickY = 14f, WallKickLock = 0.18f;
    const float StompBounce = 13f, StompStun = 0.5f;
    const float PullSpeed = 13f, PullTime = 0.25f, PullGap = 1.2f, AttackCooldown = 2f, HitImmunity = 0.6f;
    public const float PullRange = 4.5f;

    public bool AttackReady => attackCooldown <= 0f && !Helpless;
    /// <summary>Dazed by a stomp, or being dragged along in a bubble.</summary>
    public bool Helpless => stun > 0f || pull > 0f;
    public bool OnGround => coyote > 0f;
    public bool Rising => rb.Vel().y > 0.5f;

    Scenario scenario;
    Rigidbody2D rb;
    Collider2D col;
    Camera cam;
    Transform visual, stars, bubble;
    SpriteRenderer body;
    readonly Transform[] pupils = new Transform[2], scarf = new Transform[5];
    Color color;
    Vector2 squash = Vector2.one;
    static readonly Color BubbleColor = new Color(0.72f, 0.93f, 1f);
    readonly List<Ledge> passing = new List<Ledge>(); // ledges we're being pulled down through
    float stun, pull, noStomp, immune, attackCooldown, facing = 1f, dustTimer, airTime, blinkTimer = 2f, starSpin;
    float coyote, buffer, kickLock, lastFall, trail;
    int lastWall;
    bool wasGrounded = true, fireWasHeld, jumping;

    public void Init(Scenario s, int index, Camera camera)
    {
        scenario = s; Index = index; cam = camera;
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        color = Make.PlayerColors[index];
        facing = index == 0 ? 1f : -1f;
        BuildLook();
    }

    void BuildLook()
    {
        // Visual pivot sits at the feet so squash & stretch looks grounded.
        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);
        visual.localPosition = new Vector2(0, -0.45f);
        const int o = CrownClimb.OrderPlayer;
        Make.Sprite2D(visual, new Vector2(0, 0.45f), new Vector2(1.04f, 1.04f), new Color(0.1f, 0.08f, 0.14f), o - 1, null, "Outline");
        body = Make.Sprite2D(visual, new Vector2(0, 0.45f), new Vector2(0.9f, 0.9f), color, o, null, "Body");
        Make.Sprite2D(visual, new Vector2(0, 0.08f), new Vector2(0.9f, 0.16f), Make.Shade(color, 0.6f), o + 1, null, "Feet");
        Make.Sprite2D(visual, new Vector2(0, 0.83f), new Vector2(0.9f, 0.14f), Color.Lerp(color, Color.white, 0.35f), o + 1, null, "Shine");
        Make.Sprite2D(visual, new Vector2(0, 0.25f), new Vector2(0.96f, 0.15f), Color.Lerp(color, Color.white, 0.75f), o + 1, null, "Collar");
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -0.17f : 0.17f;
            Make.Sprite2D(visual, new Vector2(x, 0.56f), new Vector2(0.22f, 0.28f), Color.white, o + 2, null, "Eye");
            pupils[i] = Make.Sprite2D(visual, new Vector2(x, 0.54f), new Vector2(0.11f, 0.16f), new Color(0.08f, 0.08f, 0.12f), o + 3, null, "Pupil").transform;
        }
        // A scarf that trails behind (world-space, so it streams with motion).
        for (int i = 0; i < scarf.Length; i++)
        {
            float s = 0.26f - i * 0.03f;
            scarf[i] = Make.Sprite2D(scenario.transform, transform.position, new Vector2(s, s), Color.Lerp(color, Color.white, 0.75f - i * 0.08f), o - 2, Make.Circle, "Scarf").transform;
        }
        // Dizzy stars shown while stunned.
        stars = new GameObject("Stars").transform;
        stars.SetParent(transform, false);
        stars.localPosition = new Vector2(0, 0.75f);
        for (int i = 0; i < 3; i++)
        {
            float a = i * Mathf.PI * 2f / 3f;
            Make.Sprite2D(stars, new Vector2(Mathf.Cos(a) * 0.45f, Mathf.Sin(a) * 0.12f), new Vector2(0.22f, 0.22f), new Color(1f, 0.9f, 0.3f), o + 4, Make.Triangle, "Star");
        }
        stars.localScale = Vector3.zero;
        // Bubble wrapped around us while the rival pulls: a rim behind, a tinted film and glints in front.
        bubble = new GameObject("Bubble").transform;
        bubble.SetParent(transform, false);
        Make.Sprite2D(bubble, Vector2.zero, new Vector2(1.95f, 1.95f), UI.Alpha(Color.white, 0.75f), o - 3, Make.Circle, "Rim");
        Make.Sprite2D(bubble, Vector2.zero, new Vector2(1.8f, 1.8f), UI.Alpha(BubbleColor, 0.45f), o + 5, Make.Circle, "Film");
        Make.Sprite2D(bubble, new Vector2(-0.45f, 0.48f), new Vector2(0.34f, 0.26f), UI.Alpha(Color.white, 0.95f), o + 6, Make.Circle, "Glint").transform.localRotation = Quaternion.Euler(0, 0, 40f);
        Make.Sprite2D(bubble, new Vector2(0.5f, -0.45f), new Vector2(0.16f, 0.16f), UI.Alpha(Color.white, 0.8f), o + 6, Make.Circle, "Glint");
        bubble.localScale = Vector3.zero;
    }

    /// <summary>Standing on something? `ledge` is the platform underfoot, if it is one.</summary>
    bool Grounded(out Ledge ledge)
    {
        bool any = false;
        ledge = null;
        var feet = (Vector2)transform.position + Vector2.down * 0.48f;
        foreach (var hit in Physics2D.OverlapBoxAll(feet, new Vector2(0.8f, 0.1f), 0f))
        {
            if (hit == col) continue;
            var l = hit.GetComponent<Ledge>();
            if (l != null && transform.position.y - 0.45f < l.Top - 0.12f) continue; // still passing up through it
            any = true;
            if (l != null) ledge = l;
        }
        return any;
    }

    /// <summary>-1 / +1 when touching the tower's left / right wall, else 0.</summary>
    int TouchingWall()
    {
        float x = transform.position.x, edge = CrownClimb.TowerHalf - 0.45f - 0.06f;
        return x > edge ? 1 : x < -edge ? -1 : 0;
    }

    void Dust(Vector3 offset, int count, float speed, Vector2 bias) =>
        Fx.Burst2D(scenario.transform, transform.position + offset, CrownClimb.DustColor, count, speed, 0.32f, 0.38f, 0f, CrownClimb.OrderFx, bias);

    void Update()
    {
        float dt = Time.deltaTime;
        var v = rb.Vel();
        bool grounded = Grounded(out var ledge) && v.y <= 0.1f;
        coyote = grounded ? CoyoteTime : coyote - dt;
        if (grounded) { lastWall = 0; jumping = false; }
        float carry = ledge != null && grounded ? ledge.SpeedX : 0f;

        if (scenario.IsPlaying)
        {
            stun -= dt;
            noStomp -= dt;
            immune -= dt;
            attackCooldown -= dt;
            buffer -= dt;
            kickLock -= dt;
            if (ledge != null && grounded) ledge.Press();

            var fps = Controls.Fps(Index);
            bool attack = fps.Fire && !fireWasHeld; // click (or Enter / RT), once per press
            fireWasHeld = fps.Fire;
            if (Controls.UpPressed(Index) || fps.Jump) buffer = JumpBuffer; // pressed a touch early still counts
            bool jumpHeld = fps.JumpHeld || Controls.Held(Index, Controls.Up);

            if (pull > 0f)
            {
                v = DragAlong(dt);
                buffer = 0f;
            }
            else if (stun > 0f)
            {
                v.x = Mathf.MoveTowards(v.x, carry, 18f * dt); // dazed: skid to a stop
                buffer = 0f;
            }
            else
            {
                float h = Controls.Horizontal(Index);
                if (h != 0f && kickLock <= 0f) facing = Mathf.Sign(h);
                if (kickLock <= 0f) v.x = Mathf.MoveTowards(v.x, h * MoveSpeed + carry, (grounded ? Accel : AirAccel) * dt);

                int wall = grounded ? 0 : TouchingWall();
                bool pushing = wall != 0 && h * wall > 0f;
                if (pushing && v.y < -WallSlideSpeed)
                {
                    v.y = -WallSlideSpeed; // slide down the wall
                    if (Random.value < dt * 20f) Dust(new Vector3(wall * 0.45f, 0.2f), 1, 1.5f, Vector2.up);
                }

                if (buffer > 0f && coyote > 0f) Jump(ref v, new Vector2(v.x, JumpSpeed), Vector3.down * 0.45f);
                else if (buffer > 0f && wall != 0 && wall != lastWall) // kick off each wall once before landing
                {
                    lastWall = wall;
                    kickLock = WallKickLock;
                    facing = -wall;
                    Jump(ref v, new Vector2(-wall * WallKickX, WallKickY), new Vector3(wall * 0.45f, 0f));
                    trail = 0.25f;
                }
                if (jumping && !jumpHeld && v.y > JumpSpeed * JumpCut) { v.y = JumpSpeed * JumpCut; jumping = false; } // let go early = short hop

                if (attack && attackCooldown <= 0f) Attack();
            }

            v.y = Mathf.Max(v.y, -MaxFall);
            rb.SetVel(v);
            TryStomp(Mathf.Min(v.y, lastFall));
            if (pull <= 0f) LandOnLedgesAgain();
        }
        lastFall = v.y;

        // Landing: squash + dust.
        if (!grounded) airTime += dt;
        if (grounded && !wasGrounded && airTime > 0.15f)
        {
            float hard = Mathf.Clamp01(airTime);
            squash = new Vector2(1.2f + 0.2f * hard, 0.82f - 0.18f * hard);
            Dust(Vector3.down * 0.45f, 8, 4f, Vector2.up * 0.2f);
            Sfx.Play(Sound.Land, 0.6f);
        }
        if (grounded) airTime = 0f;
        wasGrounded = grounded;

        // Running dust, and after-images when flung through the air.
        dustTimer -= dt;
        if (grounded && Mathf.Abs(v.x - carry) > 5f && dustTimer <= 0f)
        {
            dustTimer = 0.12f;
            Dust(new Vector3(-Mathf.Sign(v.x) * 0.3f, -0.45f), 1, 1f, Vector2.up * 0.3f);
        }
        trail -= dt;
        if (trail > 0f && dustTimer <= 0f)
        {
            dustTimer = 0.03f;
            Fx.Burst2D(scenario.transform, transform.position, UI.Alpha(color, 0.45f), 1, 0.2f, 0.75f, 0.3f, 0f, CrownClimb.OrderPlayer - 3);
        }

        Animate(v, carry, dt);
    }

    void Jump(ref Vector2 v, Vector2 launch, Vector3 dustAt)
    {
        v = launch;
        buffer = coyote = 0f;
        jumping = true;
        squash = new Vector2(0.75f, 1.3f);
        Dust(dustAt, 6, 3f, Vector2.up * 0.3f);
        Sfx.Play(Sound.Jump);
    }

    /// <summary>Thrown upward by a spring.</summary>
    public void Launch(float speed)
    {
        rb.SetVel(new Vector2(rb.Vel().x, speed));
        coyote = 0f;
        jumping = false; // full height no matter what's held
        squash = new Vector2(0.6f, 1.45f);
        trail = 0.45f;
    }

    void Animate(Vector2 v, float carry, float dt)
    {
        // Squash & stretch, lean into motion, look where we're going, blink, flash when stunned.
        squash = Vector2.Lerp(squash, Vector2.one, 1f - Mathf.Exp(-12f * dt));
        visual.localScale = new Vector3(squash.x, squash.y, 1f);
        visual.localRotation = Quaternion.Euler(0, 0, -(v.x - carry) * 0.9f);
        blinkTimer -= dt;
        if (blinkTimer < -0.12f) blinkTimer = Random.Range(2f, 4f);
        for (int i = 0; i < 2; i++)
        {
            float x = (i == 0 ? -0.17f : 0.17f) + facing * 0.05f;
            pupils[i].localPosition = new Vector3(x, 0.54f + Mathf.Clamp(v.y * 0.01f, -0.06f, 0.06f), 0);
            pupils[i].localScale = new Vector3(0.11f, blinkTimer < 0f ? 0.03f : 0.16f, 1f);
        }
        body.color = stun > 0f && Mathf.Repeat(Time.time * 20f, 1f) > 0.5f ? Color.white : color;

        // Each scarf bead chases the one before it.
        var lead = transform.position + new Vector3(-facing * 0.42f, -0.18f);
        for (int i = 0; i < scarf.Length; i++)
        {
            var flutter = new Vector3(-facing * 0.16f, Mathf.Sin(Time.time * 9f - i) * 0.03f * i - 0.015f * i);
            var want = lead + (i == 0 ? Vector3.zero : flutter);
            var p = Vector3.Lerp(scarf[i].position, want, 1f - Mathf.Exp(-(34f - i * 2f) * dt));
            if (i > 0) p = lead + Vector3.ClampMagnitude(p - lead, 0.24f); // never tears
            else p = want;
            scarf[i].position = lead = p;
        }

        // The bubble swells around us, wobbling, and is gone the moment it pops.
        float wobble = Mathf.Sin(Time.time * 38f) * 0.07f;
        bubble.localScale = pull > 0f && scenario.IsPlaying ? Vector3.MoveTowards(bubble.localScale, new Vector3(1f + wobble, 1f - wobble, 1f), dt * 20f) : Vector3.zero;

        starSpin += dt * 540f;
        stars.localScale = Vector3.one * (stun > 0f ? 1f : 0f);
        stars.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(starSpin * Mathf.Deg2Rad) * 12f);
        for (int i = 0; i < stars.childCount; i++)
        {
            float a = starSpin * Mathf.Deg2Rad + i * Mathf.PI * 2f / 3f;
            stars.GetChild(i).localPosition = new Vector2(Mathf.Cos(a) * 0.45f, Mathf.Sin(a) * 0.12f);
        }
    }

    /// <summary>Falling onto the rival's head: bounce off and daze them.</summary>
    void TryStomp(float fall)
    {
        if (Rival == null || Helpless || noStomp > 0f || fall > -3f || !Rival.Vulnerable) return;
        var d = transform.position - Rival.transform.position;
        if (Mathf.Abs(d.x) > 0.8f || d.y < 0.55f || d.y > 1.1f) return;
        rb.SetVel(new Vector2(rb.Vel().x, StompBounce));
        jumping = false;
        squash = new Vector2(0.7f, 1.35f);
        Rival.Stun(new Vector2(-Mathf.Sign(d.x) * 2f, -6f), StompStun, new Vector2(1.5f, 0.5f));
        HitFx((Vector2)Rival.transform.position + Vector2.up * 0.5f);
        Sfx.Play(Sound.Stomp);
    }

    void HitFx(Vector2 at)
    {
        Fx.Burst2D(scenario.transform, at, new Color(1f, 0.92f, 0.4f), 12, 7f, 0.3f, 0.35f, 0f, CrownClimb.OrderFx);
        Fx.Burst2D(scenario.transform, at, Color.white, 6, 4f, 0.45f, 0.25f, 0f, CrownClimb.OrderFx);
        Fx.Shake(cam, 0.3f);
        SlowMo.Play(0.08f, 0.06f);
    }

    /// <summary>Blow a bubble at the rival. In range, it wraps them and yanks them toward us.</summary>
    void Attack()
    {
        var d = (Vector2)(Rival.transform.position - transform.position);
        bool hit = d.magnitude <= PullRange && Rival.Vulnerable;
        attackCooldown = hit ? AttackCooldown : AttackCooldown * 0.5f; // missing costs less
        if (d.x != 0f && d.magnitude < PullRange * 1.5f) facing = Mathf.Sign(d.x); // auto-face a nearby rival
        squash = new Vector2(1.25f, 0.85f);
        Sfx.Play(Sound.Shove, 0.6f);

        // A string of little bubbles, as long as the reach (or up to the rival).
        var reach = hit ? d : (d.magnitude < PullRange * 1.5f ? d.normalized : new Vector2(facing, 0f)) * PullRange;
        for (int i = 1; i <= 9; i++)
            Fx.Burst2D(scenario.transform, (Vector2)transform.position + reach * (i / 9f), UI.Alpha(BubbleColor, 0.85f), 1, 0.8f, 0.2f + i * 0.025f, 0.35f, 0f, CrownClimb.OrderFx);

        if (hit) Rival.Bubble();
    }

    public bool Vulnerable => !Helpless && immune <= 0f;

    /// <summary>Caught by the rival's bubble: dragged toward them for a moment, then free to move again.</summary>
    void Bubble()
    {
        pull = PullTime;
        immune = PullTime + HitImmunity;
        noStomp = PullTime + 0.4f; // being pulled onto their head isn't a stomp
        jumping = false;
        kickLock = 0f;
        trail = PullTime;
        squash = new Vector2(0.75f, 1.25f);
        bubble.localScale = Vector3.one * 0.4f;

        // Ledges between us and a rival below would block the pull, so drop through those.
        float feet = rb.position.y - 0.45f, rivalFeet = Rival.rb.position.y - 0.45f;
        foreach (var ledge in Ledges)
        {
            if (!ledge.Solid || ledge.Top > feet + 0.2f || ledge.Top < rivalFeet + 0.3f || passing.Contains(ledge)) continue;
            ledge.LetThrough(col, true);
            passing.Add(ledge);
        }
        Fx.Shake(cam, 0.2f);
        Sfx.Play(Sound.Spring, 0.7f, 1.3f);
    }

    /// <summary>Velocity while bubbled. Pops when time's up or we've reached the rival.</summary>
    Vector2 DragAlong(float dt)
    {
        pull -= dt;
        var to = Rival.rb.position - rb.position;
        if (pull > 0f && to.magnitude > PullGap) return to.normalized * PullSpeed;
        pull = 0f;
        Fx.Burst2D(scenario.transform, transform.position, UI.Alpha(BubbleColor, 0.9f), 14, 6f, 0.24f, 0.35f, 0f, CrownClimb.OrderFx);
        Sfx.Play(Sound.Jump, 0.7f, 1.7f);
        return to.normalized * PullSpeed * 0.25f;
    }

    /// <summary>Ledges we were pulled through hold us again once we're clear of them.</summary>
    void LandOnLedgesAgain()
    {
        for (int i = passing.Count - 1; i >= 0; i--)
        {
            if (!passing[i].Solid || passing[i].Overlaps(rb.position)) continue;
            passing[i].LetThrough(col, false);
            passing.RemoveAt(i);
        }
    }

    /// <summary>Brief knock, can't move for `seconds`, then short immunity so it can't chain.</summary>
    public void Stun(Vector2 knock, float seconds, Vector2 squish)
    {
        stun = seconds;
        immune = seconds + HitImmunity;
        jumping = false;
        kickLock = 0f;
        squash = squish;
        rb.SetVel(knock);
    }
}

/// <summary>Slides sideways forever, wrapping around (clouds).</summary>
public class Drifter : MonoBehaviour
{
    public float Speed = 0.5f, Min = -30f, Max = 30f;

    void Update()
    {
        var p = transform.localPosition;
        p.x += Speed * Time.deltaTime;
        if (p.x > Max) p.x = Min;
        transform.localPosition = p;
    }
}
