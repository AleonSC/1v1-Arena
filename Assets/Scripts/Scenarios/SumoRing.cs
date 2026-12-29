using Sumo;
using Sumo.Sim;
using UnityEngine;

/// <summary>
/// Top-down 3D. Two sumo wrestlers on a shrinking ring in a lake at night, printed like a woodblock.
/// Knock your rival off. On time-out, whoever is closer to the center wins.
/// Charging into a planted rival locks the two in a grapple (rules in SumoGrapple).
/// Here are the rules, and two balls that Unity's physics push about. What there is to see is put into a SumoState every frame, and
/// SumoView draws it from that: on this machine, and on those of the joiner and of everybody who watches.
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

    readonly SumoBall[] players = new SumoBall[2];
    Transform ring;
    float radius, orbTimer = 7f;
    bool orb; // the rice ball is there
    Vector3 orbAt;

    SumoView view;
    SumoStream stream; // joiner only
    readonly SumoState state = new SumoState();
    float[] sent;
    bool met; // there is something to draw

    public override bool BuiltByJoiner => true;
    public float CurrentRadius => Mathf.Lerp(StartRadius, EndRadius, Progress);
    public SumoBall Rival(SumoBall ball) => players[1 - ball.Index];

    public override void BuildWorld()
    {
        view = new SumoView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new SumoStream(); return; }

        // Only to stand on: cylinder primitives come with a capsule collider; swap for an accurate mesh collider.
        var ringGo = Make.Prim(PrimitiveType.Cylinder, transform, Vector3.zero, Vector3.one, Color.white, "Ring");
        Make.StripCollider(ringGo);
        ringGo.AddComponent<MeshCollider>();
        ringGo.GetComponent<Renderer>().enabled = false;
        ring = ringGo.transform;
        SetRadius(StartRadius);

        for (int p = 0; p < 2; p++)
        {
            var go = Make.Prim(PrimitiveType.Sphere, transform, new Vector3(p == 0 ? -2.6f : 2.6f, 0.6f, 0), Vector3.one * 1.2f, Color.white, Make.PlayerName(p));
            go.GetComponent<Renderer>().enabled = false;
            var rb = go.AddComponent<Rigidbody>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.sleepThreshold = 0f; // never sleep, or a resting ball would float when the ring shrinks
            players[p] = go.AddComponent<SumoBall>();
            players[p].Init(this, p);
        }
        Look(0f);
        view.Update(state, 0f);
    }

    void SetRadius(float r)
    {
        radius = r;
        ring.localScale = new Vector3(r * 2, 0.25f, r * 2);
        ring.localPosition = new Vector3(0, -0.25f, 0);
    }

    // ---------------------------------------------------------------- what there is to see

    /// <summary>Something for everybody's eyes. hard: for a hit how fast it was, otherwise 0 to 1.</summary>
    public void Happen(Happening what, int who, float hard, Vector3 at, Vector3 way) => state.Happen(what, who, hard, at, way);

    void LateUpdate() // once everybody has moved
    {
        if (view == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (stream == null) Look(dt);
        else if (!stream.Sample(state, dt)) return;
        else dt *= state.Pace; // the host's slow motion
        met = true;
        view.Update(state, dt);
    }

    /// <summary>Takes down how things are.</summary>
    void Look(float dt)
    {
        state.Time += dt;
        state.Pace = Time.timeScale;
        var stage = HasResult ? Stage.Over : IsPlaying ? Stage.Playing : CountingDown ? Stage.Counting : Stage.Waiting;
        state.Since = stage == state.Stage ? state.Since + dt : 0f;
        state.Stage = stage;
        state.Winner = HasResult ? Result : -1;
        state.Radius = radius;
        state.Progress = stage == Stage.Playing || stage == Stage.Over ? Progress : 0f;
        for (int i = 0; i < 2; i++) players[i].Look(state.Balls[i]);
        state.Rice = orb;
        if (orb) state.RiceAt = orbAt;

        var h = state.Hold;
        h.On = Grappling;
        if (!Grappling) return;
        h.Lead = grapple.Lead; h.Left = grapple.BeatLeft; h.Played = grapple.Played; h.Won = grapple.LastWinner; h.Showing = grapple.Revealing;
        for (int i = 0; i < 2; i++) { h.Did[i] = (int)grapple.Last[i]; h.Will[i] = (int)grapple.Choice(i, Pushing(i)); }
        h.Axis = new Vector2(grappleAxis.x, grappleAxis.z);
    }

    public override float[] HudData() => sent = state.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);
    public override void DrawHud(float[] data) { if (met) SumoHud.Draw(state); }

    // ---------------------------------------------------------------- the round

    protected override void Tick()
    {
        SetRadius(CurrentRadius);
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

        Happen(Happening.Lock, charger.Index, 1f, grappleMid + Vector3.up * 0.6f, planter.Index == 0 ? -grappleAxis : grappleAxis);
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
            Happen(Happening.Even, 0, 1f, ground, Vector3.up);
            Sfx.Play(Sound.Brace, 0.7f);
            return;
        }
        slide += (won == 0 ? 1f : -1f) * BeatGround * SlideFade;
        players[1 - won].Stagger();
        Happen(Happening.Beat, won, 1f, ground, won == 0 ? grappleAxis : -grappleAxis);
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

        Happen(Happening.Shove, winner, 1f, loser.transform.position, dir);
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
        if (!orb)
        {
            if (Grappling) return;
            orbTimer -= Time.deltaTime;
            if (orbTimer <= 0f && TimeLeft > 5f) SpawnOrb();
            return;
        }

        // Hover, and slide inward so the shrinking ring never strands it.
        var flat = Vector3.ClampMagnitude(Flat(orbAt), Mathf.Max(0f, CurrentRadius - 1.4f));
        orbAt = flat + Vector3.up * (0.75f + Mathf.Sin(Time.time * 4f) * 0.12f);
        if (Grappling) return; // their hands are full

        SumoBall taker = null;
        foreach (var p in players)
        {
            float d = Flat(p.transform.position - orbAt).magnitude;
            if (p.transform.position.y > -0.5f && d < 1.15f && (taker == null || d < Flat(taker.transform.position - orbAt).magnitude)) taker = p;
        }
        if (taker == null) return;
        taker.Grow();
        Happen(Happening.Grow, taker.Index, 1f, orbAt, Vector3.up);
        orb = false;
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

        orb = true;
        orbAt = at + Vector3.up * 0.75f;
        Happen(Happening.Rice, 0, 1f, orbAt, Vector3.up);
        Sfx.Play(Sound.Pickup, 0.7f, 0.8f);
    }

    protected override int DecideOnTimeout()
    {
        float d0 = Flat(players[0].transform.position).magnitude, d1 = Flat(players[1].transform.position).magnitude;
        if (Mathf.Abs(d0 - d1) < 0.25f) return -1;
        return d0 < d1 ? 0 : 1;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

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
        else if (orb && botWantsOrb && (Flat(orbAt) - me).magnitude < (Flat(orbAt) - foe).magnitude + 1.5f)
        {
            move = Flat(orbAt) - me;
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
    float dashTimer, charge, push, yaw, squash, held, plantDelay, plantLeft, plantTimer, giant, grow = 1f;
    bool armed; // the button went down and hasn't been used up by a plant yet
    Vector3 lastVel; // before the physics step, so collisions know who was charging
    bool splashed;

    public void Init(SumoRing s, int index)
    {
        scenario = s; Index = index;
        rb = GetComponent<Rigidbody>();
        yaw = index == 0 ? 90f : -90f; // face each other
    }

    /// <summary>Takes down how this one is, for whoever looks on (see SumoView).</summary>
    public void Look(Ball b)
    {
        b.At = transform.position; b.Speed = rb.Vel();
        b.Yaw = yaw; b.Squash = squash; b.Grow = grow;
        b.Dash = Mathf.Max(0f, push);
        b.Planted = Planted; b.DashReady = DashReady; b.PlantReady = PlantReady; b.Giant = Giant;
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
                if (giant <= 0f) { squash = 0.3f; Sfx.Play(Sound.Power, 0.6f, 0.6f); scenario.Happen(Happening.Shrink, Index, 1f, transform.position, Vector3.up); }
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

        push -= dt;

        // They face where they're going, and give a little when something hits them.
        var v = rb.Vel();
        var flat = new Vector3(v.x, 0, v.z);
        if (flat.sqrMagnitude > 0.3f && !Planted && !scenario.Grappling) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-10f * dt));
        squash = Mathf.Lerp(squash, Planted ? 0.14f : 0f, 1f - Mathf.Exp(-8f * dt));

        if (!splashed && transform.position.y < -5.6f)
        {
            splashed = true;
            scenario.Happen(Happening.Splash, Index, 1f, new Vector3(transform.position.x, -5.8f, transform.position.z), Vector3.up);
            Sfx.Play(Sound.Splash);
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
            scenario.Happen(Happening.Plant, Index, 1f, transform.position + Vector3.down * (Radius - 0.05f), Vector3.up);
        }
        if (!Planted) return;

        if (dir != Vector3.zero) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, PlantTurn * dt);
        plantLeft -= dt;
        if (plantLeft <= 0f) Unplant();
    }

    void Dash(Vector3 dir)
    {
        // Snap straight into the dash direction (no fighting existing momentum).
        rb.SetVel(dir * DashSpeed + Vector3.up * rb.Vel().y);
        dashTimer = DashCooldown;
        charge = ChargeTime;
        push = 0.3f;
        Sfx.Play(Sound.Dash);
        scenario.Happen(Happening.Dash, Index, 1f, transform.position + Vector3.down * 0.55f, dir);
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
        charge = push = 0f;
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
        bool ours = mine >= theirs;
        scenario.Happen(Happening.Hit, ours ? Index : other.Index, speed, point, ours ? dir : -dir);
        Sfx.Play(clash ? Sound.Clash : Sound.Bump, 0.35f + Mathf.Clamp01(speed / 10f));
        if (heavy) SlowMo.Play(0.08f, clash ? 0.12f : 0.06f); // hit-stop sells the impact
    }
}
