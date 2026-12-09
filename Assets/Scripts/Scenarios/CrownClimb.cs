using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 2D side-view platformer: a narrow stone tower on a sunny hillside. Both players climb the same
/// zig-zag of one-way platforms, so they're always within reach of each other. Click near your
/// rival to stun them. Grab the crown to win; on time-out, whoever is higher wins.
/// </summary>
public class CrownClimb : Scenario
{
    public override string Title => "Crown Climb";
    public override string Instructions => "Climb the tower and grab the crown. Jump up through platforms. Get close and stun your rival to knock them back down! At time-out, whoever is higher wins.";
    public override string ControlsHint => "P1: A/D move, Space jump, Click stun (when close)      P2: Left/Right move, Up jump, Enter stun";
    public override float TimeLimit => 45f;

    // Draw order (higher = in front).
    public const int OrderSky = -100, OrderFar = -90, OrderCloud = -85, OrderHills = -80, OrderLevel = 0, OrderCrown = 5, OrderPlayer = 10, OrderFx = 20;

    static readonly Color Dirt = new Color(0.55f, 0.37f, 0.23f), DirtDark = new Color(0.4f, 0.26f, 0.16f);
    static readonly Color Grass = new Color(0.42f, 0.78f, 0.32f), GrassDark = new Color(0.3f, 0.6f, 0.24f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.18f);
    public static readonly Color DustColor = new Color(0.86f, 0.78f, 0.62f, 0.9f);

    public const float CrownY = 18.6f;
    public const float TowerHalf = 6.5f; // inner half-width of the tower: keeps both players close
    readonly PlatformerPlayer[] players = new PlatformerPlayer[2];
    readonly List<Rect> platforms = new List<Rect>(); // for the bot: x/y = left edge / walkable top
    Transform crown;
    SpriteRenderer crownHalo;
    Camera cam;
    float sparkleTimer;

    public override void BuildWorld()
    {
        Make.Atmosphere(Color.white, Color.white, Color.white, Color.white, 0f);
        cam = Make.Cam(transform, "Camera", new Color(0.42f, 0.66f, 0.97f));
        cam.orthographic = true;
        cam.orthographicSize = 10f;
        cam.transform.localPosition = new Vector3(0, 9, -10);
        cam.gameObject.AddComponent<CameraShake>().Magnitude = 0.3f;

        BuildBackground();

        // Ground: dirt with a grassy top.
        Solid(new Vector2(0, -0.5f), new Vector2(34, 1));
        Make.Sprite2D(transform, new Vector2(0, -1.6f), new Vector2(34, 3.2f), Dirt, OrderLevel);
        Make.Sprite2D(transform, new Vector2(0, -0.12f), new Vector2(34, 0.3f), Grass, OrderLevel + 1);
        for (int i = 0; i < 26; i++)
        {
            float x = Random.Range(-16f, 16f), s = Random.Range(0.25f, 0.45f);
            if (Mathf.Abs(Mathf.Abs(x) - TowerHalf) < 0.8f) continue; // not inside the walls
            Make.Sprite2D(transform, new Vector2(x, s * 0.5f), new Vector2(s * 0.7f, s), GrassDark, OrderLevel + 2, Make.Triangle, "Tuft");
        }

        // Stone tower walls: a narrow shaft so both players climb the same route.
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * (TowerHalf + 0.6f);
            Solid(new Vector2(x, 10), new Vector2(1.2f, 24));
            Make.Sprite2D(transform, new Vector2(x, 10), new Vector2(1.2f, 24), new Color(0.46f, 0.46f, 0.52f), OrderLevel + 3);
            for (float y = -1f; y < 22f; y += 1.2f)
                Make.Sprite2D(transform, new Vector2(x, y), new Vector2(1.2f, 0.08f), new Color(0.34f, 0.34f, 0.4f), OrderLevel + 4, null, "Brick");
        }
        // Faint back wall so the tower reads as one space.
        Make.Sprite2D(transform, new Vector2(0, 10), new Vector2(TowerHalf * 2f, 24), new Color(0.3f, 0.32f, 0.42f, 0.22f), OrderHills + 1, null, "BackWall");

        // Zig-zag: a wide main ledge alternating sides, plus a small side step on the other side.
        // Every route goes through the middle, so players keep running into each other.
        float flip = Random.value < 0.5f ? 1f : -1f;
        for (int row = 1; row <= 5; row++)
        {
            float y = row * 3f, side = (row % 2 == 0 ? 1f : -1f) * flip;
            Platform(new Vector2(side * Random.Range(1.4f, 2.4f), y), Random.Range(4.6f, 5.6f), false);
            if (row < 5) Platform(new Vector2(-side * 4.6f, y + Random.Range(-0.4f, 0.4f)), 2.4f, false);
        }
        Platform(new Vector2(0, 17.5f), 5f, true);

        BuildCrown();

        for (int p = 0; p < 2; p++)
        {
            var go = new GameObject(Make.PlayerName(p));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector2(p == 0 ? -1.2f : 1.2f, 0.5f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(0.9f, 0.9f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            players[p] = go.AddComponent<PlatformerPlayer>();
            players[p].Init(this, p, cam);
        }
        for (int p = 0; p < 2; p++) players[p].Rival = players[1 - p];
    }

    void BuildBackground()
    {
        // Sky gradient: warm horizon to deep blue.
        var horizon = new Color(1f, 0.88f, 0.68f);
        var top = new Color(0.36f, 0.6f, 0.96f);
        for (int i = 0; i < 8; i++)
            Make.Sprite2D(transform, new Vector2(0, -2f + i * 3f), new Vector2(44, 3.05f), Color.Lerp(horizon, top, i / 7f), OrderSky, null, "Sky");

        Make.Sprite2D(transform, new Vector2(10.5f, 15f), new Vector2(7f, 7f), new Color(1f, 0.95f, 0.7f, 0.25f), OrderSky + 1, Make.Circle, "SunHalo");
        Make.Sprite2D(transform, new Vector2(10.5f, 15f), new Vector2(3.6f, 3.6f), new Color(1f, 0.96f, 0.75f), OrderSky + 2, Make.Circle, "Sun");

        for (int i = 0; i < 6; i++)
        {
            float x = -20f + i * 8f + Random.Range(-1.5f, 1.5f), hgt = Random.Range(7f, 11f);
            Make.Sprite2D(transform, new Vector2(x, hgt * 0.5f - 1f), new Vector2(hgt * 1.4f, hgt), Make.Vary(new Color(0.56f, 0.66f, 0.84f), 0.05f), OrderFar, Make.Triangle, "Mountain");
            Make.Sprite2D(transform, new Vector2(x, hgt - 1f - hgt * 0.14f), new Vector2(hgt * 0.4f, hgt * 0.28f), new Color(0.95f, 0.97f, 1f), OrderFar + 1, Make.Triangle, "Snow");
        }

        for (int i = 0; i < 5; i++)
        {
            var cloud = new GameObject("Cloud").transform;
            cloud.SetParent(transform, false);
            cloud.localPosition = new Vector2(Random.Range(-22f, 22f), Random.Range(8f, 18f));
            for (int j = 0; j < 4; j++)
            {
                float s = Random.Range(1.4f, 2.4f);
                Make.Sprite2D(cloud, new Vector2(j * 0.9f - 1.3f, (j % 2) * 0.4f), new Vector2(s, s * 0.8f), new Color(1, 1, 1, 0.92f), OrderCloud, Make.Circle, "Puff");
            }
            cloud.gameObject.AddComponent<Drifter>().Speed = Random.Range(0.3f, 0.8f);
        }

        for (int i = 0; i < 7; i++)
        {
            float s = Random.Range(9f, 14f);
            Make.Sprite2D(transform, new Vector2(-21f + i * 7f, -s * 0.22f), new Vector2(s, s * 0.7f), Make.Vary(new Color(0.48f, 0.72f, 0.46f), 0.06f), OrderHills, Make.Circle, "Hill");
        }
    }

    void Solid(Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Collider");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        go.AddComponent<BoxCollider2D>().size = size;
    }

    void Platform(Vector2 pos, float width, bool summit)
    {
        // Collision: a thin one-way box whose top is at pos.y + 0.2.
        var go = new GameObject("Platform");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(width, 0.4f);
        col.usedByEffector = true;
        go.AddComponent<PlatformEffector2D>().useOneWay = true;
        platforms.Add(new Rect(pos.x - width / 2f, pos.y + 0.2f, width, 0f));

        // Looks: rounded dirt slab with a grass (or gold) top.
        var body = summit ? new Color(0.93f, 0.9f, 0.84f) : Dirt;
        var topColor = summit ? Gold : Grass;
        Make.Sprite2D(transform, pos + new Vector2(0, -0.08f), new Vector2(width - 0.5f, 0.56f), body, OrderLevel);
        for (int s = -1; s <= 1; s += 2)
            Make.Sprite2D(transform, pos + new Vector2(s * (width / 2f - 0.28f), -0.08f), new Vector2(0.56f, 0.56f), body, OrderLevel, Make.Circle);
        Make.Sprite2D(transform, pos + new Vector2(0, -0.3f), new Vector2(width - 0.6f, 0.1f), summit ? new Color(0.75f, 0.72f, 0.68f) : DirtDark, OrderLevel + 1);
        Make.Sprite2D(transform, pos + new Vector2(0, 0.14f), new Vector2(width, 0.16f), topColor, OrderLevel + 2);
        for (int s = -1; s <= 1; s += 2)
            Make.Sprite2D(transform, pos + new Vector2(s * (width / 2f), 0.14f), new Vector2(0.16f, 0.16f), topColor, OrderLevel + 2, Make.Circle);
        if (!summit && Random.value < 0.6f) // a little flower
        {
            float fx = pos.x + Random.Range(-width / 2f + 0.5f, width / 2f - 0.5f);
            Make.Sprite2D(transform, new Vector2(fx, pos.y + 0.38f), new Vector2(0.06f, 0.3f), GrassDark, OrderLevel + 1);
            Make.Sprite2D(transform, new Vector2(fx, pos.y + 0.55f), new Vector2(0.24f, 0.24f), Make.Vary(new Color(1f, 0.45f, 0.6f), 0.15f), OrderLevel + 2, Make.Circle);
        }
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
    }

    protected override void Update()
    {
        base.Update();
        if (crown == null) return; // HUD-only copy on an online client has no world
        // Crown idles (bob, tilt, pulsing halo) even during the intro.
        crown.localPosition = new Vector2(0, CrownY + Mathf.Sin(Time.time * 2.5f) * 0.15f);
        crown.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 1.7f) * 8f);
        crownHalo.transform.localScale = Vector3.one * (2.4f + 0.4f * Mathf.Sin(Time.time * 4f));
        sparkleTimer -= Time.deltaTime;
        if (sparkleTimer <= 0f && crown.gameObject.activeSelf)
        {
            sparkleTimer = 0.25f;
            Fx.Burst2D(transform, (Vector2)crown.position + Random.insideUnitCircle * 0.8f, new Color(1f, 0.97f, 0.7f), 1, 0.6f, 0.15f, 0.6f, 0f, OrderFx);
        }
    }

    protected override void Tick()
    {
        foreach (var p in players)
            if (Vector2.Distance(p.transform.position, crown.position) < 1f)
            {
                Fx.Burst2D(transform, crown.position, Gold, 30, 9f, 0.35f, 0.9f, 8f, OrderFx);
                Fx.Shake(cam, 0.4f);
                Sfx.Play(Sound.Pickup);
                crown.gameObject.SetActive(false);
                DeclareWinner(p.Index);
                return;
            }
    }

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

    float botPause, botNextPauseCheck;

    public override int BotThink(int p)
    {
        var me = players[p];
        var pos = (Vector2)me.transform.position;
        float feet = pos.y - 0.45f;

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
                float rise = plat.y - feet;
                if (rise < 0.3f || rise > 3.6f) continue;
                float score = Mathf.Abs(plat.center.x - pos.x);
                if (score < bestScore) { bestScore = score; targetX = plat.center.x; slack = plat.width / 2f - 0.5f; }
            }
            jump = bestScore < float.MaxValue && Mathf.Abs(targetX - pos.x) < slack;
        }

        int m = 0;
        float dx = targetX - pos.x;
        if (!jump && Mathf.Abs(dx) > 0.2f) m |= Bot.Bit(dx > 0 ? Controls.Right : Controls.Left);
        if (jump) m |= Bot.Tap(Controls.Up);

        return m;
    }

    // The stun attack reads Controls.Fps(...).Fire, so the bot "clicks" here.
    public override FpsInput BotFps(int p)
    {
        var input = new FpsInput();
        var me = players[p];
        if (me == null) return input;
        float d = Vector2.Distance(me.transform.position, players[1 - p].transform.position);
        input.Fire = d < PlatformerPlayer.StunRange - 0.2f && me.AttackReady && Random.value < Bot.BySkill(0.03f, 0.25f);
        return input;
    }
}

public class PlatformerPlayer : MonoBehaviour
{
    public int Index { get; private set; }
    public PlatformerPlayer Rival { get; set; }

    const float MoveSpeed = 8f, Accel = 60f, JumpSpeed = 15f;
    public const float StunRange = 2f, StunTime = 0.75f, AttackCooldown = 1f, StunImmunity = 0.6f;
    public bool AttackReady => attackCooldown <= 0f && stun <= 0f;
    Scenario scenario;
    Rigidbody2D rb;
    Collider2D col;
    Camera cam;
    Transform visual;
    SpriteRenderer body;
    readonly Transform[] pupils = new Transform[2];
    Color color;
    Vector2 squash = Vector2.one;
    float stun, immune, attackCooldown, facing = 1f, dustTimer, airTime, blinkTimer = 2f, starSpin;
    bool wasGrounded = true, fireWasHeld;
    Transform stars;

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
        body = Make.Sprite2D(visual, new Vector2(0, 0.45f), new Vector2(0.9f, 0.9f), color, o, null, "Body");
        Make.Sprite2D(visual, new Vector2(0, 0.08f), new Vector2(0.9f, 0.16f), Make.Shade(color, 0.6f), o + 1, null, "Feet");
        Make.Sprite2D(visual, new Vector2(0, 0.83f), new Vector2(0.9f, 0.14f), Color.Lerp(color, Color.white, 0.35f), o + 1, null, "Shine");
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -0.17f : 0.17f;
            Make.Sprite2D(visual, new Vector2(x, 0.52f), new Vector2(0.22f, 0.28f), Color.white, o + 2, null, "Eye");
            pupils[i] = Make.Sprite2D(visual, new Vector2(x, 0.5f), new Vector2(0.11f, 0.16f), new Color(0.08f, 0.08f, 0.12f), o + 3, null, "Pupil").transform;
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
    }

    bool Grounded()
    {
        var feet = (Vector2)transform.position + Vector2.down * 0.48f;
        foreach (var hit in Physics2D.OverlapBoxAll(feet, new Vector2(0.8f, 0.1f), 0f))
            if (hit != col) return true;
        return false;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bool grounded = Grounded();
        var v = rb.Vel();

        if (scenario.IsPlaying)
        {
            stun -= dt;
            immune -= dt;
            attackCooldown -= dt;
            var fps = Controls.Fps(Index);
            bool attack = fps.Fire && !fireWasHeld; // click (or Enter / RT), once per press
            fireWasHeld = fps.Fire;
            if (stun > 0f)
            {
                v.x = Mathf.MoveTowards(v.x, 0f, 18f * dt); // dazed: skid to a stop
                rb.SetVel(v);
            }
            else
            {
                float h = Controls.Horizontal(Index);
                if (h != 0f) facing = Mathf.Sign(h);
                v.x = Mathf.MoveTowards(v.x, h * MoveSpeed, Accel * dt);
                if ((Controls.UpPressed(Index) || fps.Jump) && v.y <= 0.1f && grounded)
                {
                    v.y = JumpSpeed;
                    squash = new Vector2(0.75f, 1.3f);
                    Fx.Burst2D(scenario.transform, transform.position + Vector3.down * 0.45f, CrownClimb.DustColor, 6, 3f, 0.35f, 0.4f, 0f, CrownClimb.OrderFx, Vector2.up * 0.3f);
                    Sfx.Play(Sound.Jump);
                }
                rb.SetVel(v);

                if (attack && attackCooldown <= 0f) Attack();
            }
        }

        // Landing: squash + dust.
        if (!grounded) airTime += dt;
        if (grounded && !wasGrounded && airTime > 0.15f)
        {
            squash = new Vector2(1.3f, 0.72f);
            Fx.Burst2D(scenario.transform, transform.position + Vector3.down * 0.45f, CrownClimb.DustColor, 8, 4f, 0.3f, 0.35f, 0f, CrownClimb.OrderFx, Vector2.up * 0.2f);
            Sfx.Play(Sound.Land, 0.6f);
        }
        if (grounded) airTime = 0f;
        wasGrounded = grounded;

        // Running dust.
        dustTimer -= dt;
        if (grounded && Mathf.Abs(v.x) > 5f && dustTimer <= 0f)
        {
            dustTimer = 0.12f;
            Fx.Burst2D(scenario.transform, transform.position + new Vector3(-Mathf.Sign(v.x) * 0.3f, -0.45f), CrownClimb.DustColor, 1, 1f, 0.25f, 0.3f, 0f, CrownClimb.OrderFx);
        }

        // Squash & stretch, lean into motion, look where we're going, blink, flash when stunned.
        squash = Vector2.Lerp(squash, Vector2.one, 1f - Mathf.Exp(-12f * dt));
        visual.localScale = new Vector3(squash.x, squash.y, 1f);
        visual.localRotation = Quaternion.Euler(0, 0, -v.x * 0.9f);
        blinkTimer -= dt;
        if (blinkTimer < -0.12f) blinkTimer = Random.Range(2f, 4f);
        for (int i = 0; i < 2; i++)
        {
            float x = (i == 0 ? -0.17f : 0.17f) + facing * 0.05f;
            pupils[i].localPosition = new Vector3(x, 0.5f + Mathf.Clamp(v.y * 0.01f, -0.06f, 0.06f), 0);
            pupils[i].localScale = new Vector3(0.11f, blinkTimer < 0f ? 0.03f : 0.16f, 1f);
        }
        body.color = stun > 0f && Mathf.Repeat(Time.time * 20f, 1f) > 0.5f ? Color.white : color;
        starSpin += dt * 540f;
        stars.localScale = Vector3.one * (stun > 0f ? 1f : 0f);
        stars.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(starSpin * Mathf.Deg2Rad) * 12f);
        for (int i = 0; i < stars.childCount; i++)
        {
            float a = starSpin * Mathf.Deg2Rad + i * Mathf.PI * 2f / 3f;
            stars.GetChild(i).localPosition = new Vector2(Mathf.Cos(a) * 0.45f, Mathf.Sin(a) * 0.12f);
        }
    }

    void Attack()
    {
        attackCooldown = AttackCooldown;
        var d = (Vector2)(Rival.transform.position - transform.position);
        if (d.x != 0f) facing = Mathf.Sign(d.x); // auto-face the rival
        squash = new Vector2(1.25f, 0.85f);
        Sfx.Play(Sound.Shove, 0.6f);
        if (d.magnitude > StunRange || !Rival.CanBeStunned)
        {
            // Whiff: a little puff in front.
            Fx.Burst2D(scenario.transform, (Vector2)transform.position + Vector2.right * facing * 0.6f, new Color(1, 1, 1, 0.8f), 4, 3f, 0.2f, 0.2f, 0f, CrownClimb.OrderFx, Vector2.right * facing);
            attackCooldown = AttackCooldown * 0.5f; // missing costs less
            return;
        }
        Rival.Stun(new Vector2(Mathf.Sign(d.x == 0f ? facing : d.x) * 5f, 4f));
        var hitAt = (Vector2)transform.position + d * 0.5f;
        Fx.Burst2D(scenario.transform, hitAt, new Color(1f, 0.92f, 0.4f), 12, 7f, 0.3f, 0.35f, 0f, CrownClimb.OrderFx);
        Fx.Burst2D(scenario.transform, hitAt, Color.white, 6, 4f, 0.45f, 0.25f, 0f, CrownClimb.OrderFx);
        Fx.Shake(cam, 0.25f);
        Sfx.Play(Sound.Bump, 0.8f);
    }

    public bool CanBeStunned => stun <= 0f && immune <= 0f;

    /// <summary>Small stun: brief knock, can't move for StunTime, then short immunity so it can't chain.</summary>
    public void Stun(Vector2 knock)
    {
        stun = StunTime;
        immune = StunTime + StunImmunity;
        squash = new Vector2(0.7f, 1.3f);
        rb.SetVel(knock);
    }
}

/// <summary>Slides sideways forever, wrapping around (clouds).</summary>
public class Drifter : MonoBehaviour
{
    public float Speed = 0.5f, Min = -26f, Max = 26f;

    void Update()
    {
        var p = transform.localPosition;
        p.x += Speed * Time.deltaTime;
        if (p.x > Max) p.x = Min;
        transform.localPosition = p;
    }
}
