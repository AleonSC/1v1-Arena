using UnityEngine;

/// <summary>
/// Top-down 3D. Two balls on a shrinking ring — knock your rival off.
/// On time-out, whoever is closer to the center wins.
/// </summary>
public class SumoRing : Scenario
{
    public override string Title => "Sumo Ring";
    public override string Instructions => "Top-down. Ram your rival off the ring before it shrinks away. Dash for a big hit. At time-out, closest to the center wins.";
    public override string ControlsHint => "P1: W A S D roll, Space dash      P2: Arrows roll, Enter dash";
    public override float TimeLimit => 40f;

    const float StartRadius = 8f, EndRadius = 3f;
    readonly SumoBall[] players = new SumoBall[2];
    Transform ring;

    public override void BuildWorld()
    {
        Make.Sun(transform);
        var cam = Make.Cam(transform, "Camera", new Color(0.1f, 0.1f, 0.15f));
        cam.transform.localPosition = new Vector3(0, 17, -12);
        cam.transform.LookAt(transform.position);

        // Cylinder primitives come with a capsule collider; swap for an accurate mesh collider.
        var ringGo = Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(0, -0.25f, 0), RingScale(StartRadius), new Color(0.85f, 0.8f, 0.7f), "Ring");
        Make.StripCollider(ringGo);
        ringGo.AddComponent<MeshCollider>();
        ring = ringGo.transform;

        for (int p = 0; p < 2; p++)
        {
            var go = Make.Prim(PrimitiveType.Sphere, transform, new Vector3(p == 0 ? -3 : 3, 0.6f, 0), Vector3.one * 1.2f, Make.PlayerColors[p], Make.PlayerName(p));
            var rb = go.AddComponent<Rigidbody>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.sleepThreshold = 0f; // never sleep, or a resting ball would float when the ring shrinks
            players[p] = go.AddComponent<SumoBall>();
            players[p].Init(this, p);
        }
    }

    float CurrentRadius => Mathf.Lerp(StartRadius, EndRadius, Progress);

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

    static Vector3 RingScale(float radius) => new Vector3(radius * 2, 0.25f, radius * 2);

    protected override void Tick()
    {
        ring.localScale = RingScale(CurrentRadius);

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
}

public class SumoBall : MonoBehaviour
{
    const float Force = 22f, DashImpulse = 11f, DashCooldown = 1.2f, BumpBoost = 0.9f;
    public int Index { get; private set; }
    Scenario scenario;
    Rigidbody rb;
    float dashTimer;

    public void Init(Scenario s, int index)
    {
        scenario = s; Index = index;
        rb = GetComponent<Rigidbody>();
    }

    Vector3 InputDir() => new Vector3(Controls.Horizontal(Index), 0, Controls.Vertical(Index)).normalized;

    void Update()
    {
        if (!scenario.IsPlaying) return;
        dashTimer -= Time.deltaTime;
        if (Controls.ActionPressed(Index) && dashTimer <= 0f)
        {
            var dir = InputDir();
            if (dir == Vector3.zero) { dir = rb.Vel(); dir.y = 0; dir = dir.normalized; }
            if (dir != Vector3.zero) { rb.AddForce(dir * DashImpulse, ForceMode.Impulse); dashTimer = DashCooldown; }
        }
    }

    void FixedUpdate()
    {
        if (!scenario.IsPlaying) return;
        rb.AddForce(InputDir() * Force);
        var flat = rb.Vel(); flat.y = 0;
        rb.AddForce(-flat * 0.6f); // light friction so it stays controllable
    }

    // Extra knockback on impact so collisions feel punchy.
    void OnCollisionEnter(Collision c)
    {
        var other = c.collider.GetComponent<SumoBall>();
        if (other == null) return;
        var dir = other.transform.position - transform.position; dir.y = 0;
        other.rb.AddForce(dir.normalized * c.relativeVelocity.magnitude * BumpBoost, ForceMode.Impulse);
    }
}
