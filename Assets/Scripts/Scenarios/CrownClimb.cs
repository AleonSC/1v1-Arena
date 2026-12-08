using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 2D side-view platformer. Race up randomly generated one-way platforms to grab the crown.
/// Shove your rival to knock them off. On time-out, whoever is higher wins.
/// </summary>
public class CrownClimb : Scenario
{
    public override string Title => "Crown Climb";
    public override string Instructions => "2D platformer. Race to the top and grab the crown. Shove your rival off the ledges! At time-out, whoever is higher wins.";
    public override string ControlsHint => "P1: A/D move, W jump, Space shove      P2: Left/Right move, Up jump, Enter shove";
    public override float TimeLimit => 45f;

    readonly PlatformerPlayer[] players = new PlatformerPlayer[2];
    Transform crown;
    readonly List<Rect> platforms = new List<Rect>(); // for the bot: x/y = top-left corner of the walkable top

    public override void BuildWorld()
    {
        var cam = Make.Cam(transform, "Camera", new Color(0.55f, 0.75f, 0.95f));
        cam.orthographic = true;
        cam.orthographicSize = 10f;
        cam.transform.localPosition = new Vector3(0, 9, -10);

        var solid = new Color(0.3f, 0.25f, 0.2f);
        var platColor = new Color(0.45f, 0.7f, 0.35f);
        Make.Box2D(transform, new Vector2(0, -0.5f), new Vector2(32, 1), solid, "Ground");
        Make.Box2D(transform, new Vector2(-15.5f, 10), new Vector2(1, 22), solid, "WallL");
        Make.Box2D(transform, new Vector2(15.5f, 10), new Vector2(1, 22), solid, "WallR");

        // Two columns of random platforms, one per row on each side, so there's always a path.
        for (int row = 1; row <= 5; row++)
        {
            float y = row * 3f;
            OneWay(new Vector2(Random.Range(-11f, -4f), y), Random.Range(4f, 6f), platColor);
            OneWay(new Vector2(Random.Range(4f, 11f), y), Random.Range(4f, 6f), platColor);
            if (Random.value < 0.4f) OneWay(new Vector2(Random.Range(-1.5f, 1.5f), y + 1.5f), 2.5f, platColor);
        }
        OneWay(new Vector2(0, 17.5f), 6f, new Color(0.85f, 0.7f, 0.3f));

        var c = Make.Box2D(transform, new Vector2(0, 18.6f), new Vector2(0.9f, 0.9f), new Color(1f, 0.85f, 0.1f), "Crown", collider: false);
        c.transform.localRotation = Quaternion.Euler(0, 0, 45);
        crown = c.transform;

        for (int p = 0; p < 2; p++)
        {
            var go = Make.Box2D(transform, new Vector2(p == 0 ? -3 : 3, 0.5f), new Vector2(0.9f, 0.9f), Make.PlayerColors[p], Make.PlayerName(p));
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            players[p] = go.AddComponent<PlatformerPlayer>();
            players[p].Init(this, p);
        }
        for (int p = 0; p < 2; p++) players[p].Rival = players[1 - p];
    }

    void OneWay(Vector2 pos, float width, Color color)
    {
        var go = Make.Box2D(transform, pos, new Vector2(width, 0.4f), color, "Platform");
        go.GetComponent<BoxCollider2D>().usedByEffector = true;
        platforms.Add(new Rect(pos.x - width / 2f, pos.y + 0.2f, width, 0f));
        go.AddComponent<PlatformEffector2D>().useOneWay = true;
    }

    protected override void Tick()
    {
        crown.Rotate(0, 0, 90f * Time.deltaTime);
        foreach (var p in players)
            if (Vector2.Distance(p.transform.position, crown.position) < 1f) { DeclareWinner(p.Index); return; }
    }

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

        var rival = players[1 - p];
        if (Vector2.Distance(pos, rival.transform.position) < 1.6f && Random.value < Bot.BySkill(0.01f, 0.1f))
            m |= Bot.Tap(Controls.Action);
        return m;
    }

    protected override int DecideOnTimeout()
    {
        float y0 = players[0].transform.position.y, y1 = players[1].transform.position.y;
        if (Mathf.Abs(y0 - y1) < 0.5f) return -1;
        return y0 > y1 ? 0 : 1;
    }
}

public class PlatformerPlayer : MonoBehaviour
{
    public int Index { get; private set; }
    public PlatformerPlayer Rival { get; set; }

    const float MoveSpeed = 8f, Accel = 60f, JumpSpeed = 15f;
    Scenario scenario;
    Rigidbody2D rb;
    Collider2D col;
    float stun, shoveCooldown;

    public void Init(Scenario s, int index)
    {
        scenario = s; Index = index;
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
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
        if (!scenario.IsPlaying) return;
        stun -= Time.deltaTime;
        shoveCooldown -= Time.deltaTime;
        if (stun > 0f) return;

        var v = rb.Vel();
        v.x = Mathf.MoveTowards(v.x, Controls.Horizontal(Index) * MoveSpeed, Accel * Time.deltaTime);
        if (Controls.UpPressed(Index) && v.y <= 0.1f && Grounded()) v.y = JumpSpeed;
        rb.SetVel(v);

        if (Controls.ActionPressed(Index) && shoveCooldown <= 0f)
        {
            shoveCooldown = 0.8f;
            var d = (Vector2)(Rival.transform.position - transform.position);
            if (d.magnitude < 1.8f) Rival.Knock(new Vector2(Mathf.Sign(d.x) * 14f, 7f));
        }
    }

    public void Knock(Vector2 velocity)
    {
        stun = 0.35f;
        rb.SetVel(velocity);
    }
}
