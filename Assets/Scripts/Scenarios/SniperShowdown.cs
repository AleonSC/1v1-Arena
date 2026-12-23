using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First person. Each player is alone in their own skyscraper, with nothing around but clouds and the
/// rival's windows. Both carry the same few bullets: whoever dies or fires their last one loses.
/// The towers are built by SniperTower. On time-out: most health, then most bullets left.
/// </summary>
public class SniperShowdown : Scenario
{
    public override string Title => "Sniper Showdown";
    public override string Instructions => $"Your rival is in the tower across the gap. You each get {Sniper.Rounds} bullets: run out or die and you lose. Head shots kill. Robots are decoys, and your scope glints when it points at them. In the elevator, jump rides up and crouch rides down.";
    public override string ControlsHint => "P1: Mouse look, W A S D move, Right-click scope, Click shoot, Space jump, C crouch      P2: Gamepad (LT scope, B crouch) — or Arrows move, I J K L look, O scope, Enter shoot, R-Shift jump, H crouch";
    public override bool UsesMouse => true;
    public override float TimeLimit => 150f;

    /// <summary>For the last stretch a marker floats over both players, so nobody can sit it out.</summary>
    const float RevealTime = 40f;
    const float Gap = 34f; // between the two facades
    static readonly Color Haze = new Color(0.68f, 0.8f, 0.92f);

    readonly SniperTower[] towers = new SniperTower[2];
    readonly Sniper[] players = new Sniper[2];
    readonly List<Transform> clouds = new List<Transform>();
    bool Revealed => IsPlaying && TimeLeft <= RevealTime;

    public override void BuildWorld()
    {
        Make.Atmosphere(new Color(0.66f, 0.72f, 0.82f), new Color(0.64f, 0.67f, 0.72f), new Color(0.62f, 0.66f, 0.72f), Haze, 0.003f);
        Make.Sun(transform, new Color(1f, 0.93f, 0.8f), 0.5f, new Vector3(36f, 8f, 0f)); // along the gap, so it blinds neither side
        BuildSky();

        var themes = SniperTower.ShuffledThemes();
        for (int p = 0; p < 2; p++)
        {
            float side = p == 0 ? -1f : 1f;
            towers[p] = new GameObject("Tower").AddComponent<SniperTower>();
            towers[p].transform.SetParent(transform, false);
            towers[p].transform.localPosition = new Vector3(side * (Gap / 2f + SniperTower.FrontZ), 0, 0);
            towers[p].transform.localRotation = Quaternion.LookRotation(new Vector3(-side, 0, 0));
            towers[p].Build(p, themes);
        }

        // Start two floors apart: from the back of the room that's too steep to see each other.
        int low = Random.Range(0, 2), first = Random.Range(0, 2);
        for (int p = 0; p < 2; p++) BuildSniper(p, p == first ? low : low + 2);
        for (int p = 0; p < 2; p++) { players[p].Rival = players[1 - p]; towers[p].Lift.Player = players[p]; }
    }

    // ---------------------------------------------------------------- sky

    /// <summary>
    /// Nothing out here but soft clouds. A high blue ceiling and a white sea of cloud both fade into the
    /// haze with distance, which gives a smooth sky with no seams.
    /// </summary>
    void BuildSky()
    {
        var ceiling = Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, 190f, 0), new Vector3(1900f, 1f, 1900f), new Color(0.3f, 0.62f, 1f), "Sky", false), 0f);
        Make.NoShadow(ceiling);
        var white = new Color(0.86f, 0.87f, 0.88f);
        Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, -38f, 0), new Vector3(1900f, 1f, 1900f), white, "CloudSea", false), 0f));

        for (int i = 0; i < 60; i++) // wide billows that overlap into a rolling sea
        {
            float a = i * 2.399963f, d = 230f * Mathf.Sqrt((i + 0.5f) / 60f), s = Random.Range(60f, 105f);
            Puff(transform, new Vector3(Mathf.Cos(a) * d, -41f, Mathf.Sin(a) * d), new Vector3(s, Random.Range(10f, 24f), s * Random.Range(0.7f, 1f)), white);
        }

        for (int i = 0; i < 10; i++) // clouds in the sky
        {
            float a = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI / 5f, d = Random.Range(190f, 320f), size = Random.Range(24f, 42f);
            var cloud = new GameObject("Cloud").transform;
            cloud.SetParent(transform, false);
            cloud.localPosition = new Vector3(Mathf.Cos(a) * d, Random.Range(12f, 90f), Mathf.Sin(a) * d);
            cloud.localRotation = Quaternion.LookRotation(-cloud.localPosition);
            // Heaps side by side, tallest near the middle, all sitting on the same flat line.
            for (int k = 0; k < 8; k++)
            {
                float x = (k - 3.5f) / 3.5f + Random.Range(-0.08f, 0.08f), s = size * (1f - 0.5f * x * x) * Random.Range(0.65f, 1f);
                Puff(cloud, new Vector3(x * size * 1.1f, s * 0.3f, Random.Range(-0.3f, 0.3f) * size), new Vector3(s * 1.3f, s * 0.6f, s), white);
            }
            clouds.Add(cloud);
        }
    }

    static void Puff(Transform parent, Vector3 pos, Vector3 size, Color c) =>
        Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Sphere, parent, pos, size, c, "Puff", false), 0f));

    // ---------------------------------------------------------------- players

    void BuildSniper(int p, int floor)
    {
        var c = Make.PlayerColors[p];
        var tower = towers[p];
        var go = new GameObject(Make.PlayerName(p));
        go.transform.SetParent(transform, false);
        go.transform.position = tower.transform.TransformPoint(new Vector3(-3f, floor * SniperTower.FloorHeight + 1.05f, SniperTower.Hall));
        go.transform.rotation = tower.transform.rotation;
        var cc = go.AddComponent<CharacterController>();
        cc.height = 2f; cc.radius = 0.4f;

        // Body, pivoting at the feet so it can fall over. Everything above the legs drops when crouching.
        var body = Pivot(go.transform, new Vector3(0, -1, 0), "Body");
        var legs = Pivot(body, Vector3.zero, "Legs");
        Make.Prim(PrimitiveType.Capsule, legs, new Vector3(0, 0.55f, 0), new Vector3(0.5f, 0.55f, 0.5f), new Color(0.18f, 0.2f, 0.24f), "Leg", false);
        var upper = Pivot(body, Vector3.zero, "Upper");
        Make.Look(Make.Prim(PrimitiveType.Capsule, upper, new Vector3(0, 1.2f, 0), new Vector3(0.78f, 0.5f, 0.6f), c, "Torso", false), 0.3f);
        Make.Prim(PrimitiveType.Cube, upper, new Vector3(0, 1.25f, 0.26f), new Vector3(0.5f, 0.3f, 0.1f), Make.Shade(c, 0.55f), "Vest", false);
        Make.Prim(PrimitiveType.Sphere, upper, new Vector3(0, 1.72f, -0.05f), Vector3.one * 0.44f, new Color(0.85f, 0.68f, 0.55f), "Head", false);
        Make.Look(Make.Prim(PrimitiveType.Sphere, upper, new Vector3(0, 1.8f, -0.06f), new Vector3(0.5f, 0.36f, 0.5f), Make.Shade(c, 0.55f), "Cap", false), 0.5f);

        var cam = Make.Cam(go.transform, "Eyes", Haze);
        cam.transform.localPosition = new Vector3(0, 0.72f, 0);
        var view = cam.gameObject.AddComponent<PlayerView>();
        view.Player = p;
        cam.GetComponent<PostFx>().Set(0.3f, 0.95f, 0.28f, 1.1f, 0.2f);
        cam.nearClipPlane = 0.24f; // hides our own head, but not the wall we lean on

        // Rifle held in view (and what the rival sees us carrying).
        var gun = Pivot(cam.transform, Vector3.zero, "Rifle");
        var metal = new Color(0.17f, 0.18f, 0.21f);
        var stock = new Color(0.36f, 0.27f, 0.18f);
        var glove = new Color(0.2f, 0.19f, 0.18f);
        void Part(PrimitiveType type, Vector3 pos, Vector3 size, Color color, float gloss, float shine, Vector3 euler = default)
        {
            var part = Make.NoShadow(Make.Look(Make.Prim(type, gun, pos, size, color, "Part", false), gloss, shine));
            part.transform.localRotation = Quaternion.Euler(euler);
        }
        Part(PrimitiveType.Cube, new Vector3(0, -0.02f, -0.02f), new Vector3(0.07f, 0.1f, 0.5f), stock, 0.3f, 0f);
        Part(PrimitiveType.Cube, new Vector3(0, 0.04f, 0.05f), new Vector3(0.06f, 0.06f, 0.44f), metal, 0.6f, 0.6f);
        Part(PrimitiveType.Cylinder, new Vector3(0, 0.045f, 0.62f), new Vector3(0.035f, 0.4f, 0.035f), metal, 0.7f, 0.8f, new Vector3(90, 0, 0));
        Part(PrimitiveType.Cylinder, new Vector3(0, 0.045f, 1.03f), new Vector3(0.06f, 0.06f, 0.06f), metal, 0.7f, 0.8f, new Vector3(90, 0, 0));
        Part(PrimitiveType.Cylinder, new Vector3(0, 0.13f, 0.08f), new Vector3(0.055f, 0.14f, 0.055f), metal, 0.7f, 0.5f, new Vector3(90, 0, 0));
        Part(PrimitiveType.Cylinder, new Vector3(0, 0.13f, 0.24f), new Vector3(0.08f, 0.04f, 0.08f), metal, 0.7f, 0.5f, new Vector3(90, 0, 0));
        Part(PrimitiveType.Cube, new Vector3(0, 0.09f, 0.08f), new Vector3(0.03f, 0.06f, 0.05f), metal, 0.6f, 0.6f);
        Part(PrimitiveType.Sphere, new Vector3(0.01f, -0.1f, -0.1f), new Vector3(0.13f, 0.13f, 0.15f), glove, 0.1f, 0f);
        Part(PrimitiveType.Sphere, new Vector3(-0.01f, -0.08f, 0.27f), new Vector3(0.13f, 0.11f, 0.16f), glove, 0.1f, 0f);
        Part(PrimitiveType.Cube, new Vector3(-0.12f, -0.18f, 0.13f), new Vector3(0.09f, 0.09f, 0.3f), Make.Shade(c, 0.6f), 0.1f, 0f, new Vector3(-25, 27, 0));
        Make.Glow(PrimitiveType.Cube, gun, new Vector3(-0.036f, -0.01f, 0), new Vector3(0.006f, 0.02f, 0.36f), c, "Stripe");
        var bolt = Pivot(gun, new Vector3(0.045f, 0.05f, -0.06f), "Bolt");
        Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Cube, bolt, Vector3.zero, new Vector3(0.07f, 0.018f, 0.018f), metal, "Handle", false), 0.7f, 0.8f));
        Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Sphere, bolt, new Vector3(0.045f, -0.01f, 0), Vector3.one * 0.035f, metal, "Knob", false), 0.7f, 0.8f));
        var muzzle = Make.Glow(PrimitiveType.Sphere, gun, new Vector3(0, 0.045f, 1.12f), Vector3.zero, new Color(1f, 0.85f, 0.45f), "MuzzleFlash").transform;
        foreach (var r in gun.GetComponentsInChildren<Renderer>()) r.gameObject.layer = Make.HeldLayer;

        // Sun on the scope lens: flat, just clear of the face but closer than our own near plane, so only the rival can see it.
        var glint = Pivot(cam.transform, new Vector3(0, 0, 0.215f), "Glint");
        Make.Glow(PrimitiveType.Cylinder, glint, Vector3.zero, new Vector3(0.3f, 0.002f, 0.3f), new Color(1f, 1f, 0.9f, 0.45f), "Halo").transform.localRotation = Quaternion.Euler(90, 0, 0);
        for (int i = 0; i < 2; i++)
            Make.Glow(PrimitiveType.Cube, glint, Vector3.zero, new Vector3(i == 0 ? 1.5f : 0.06f, i == 0 ? 0.06f : 1.5f, 0.004f), Color.white, "Ray");

        // Shown for the last stretch of the round.
        var marker = Pivot(go.transform, new Vector3(0, 1.75f, 0), "Marker");
        Make.Glow(PrimitiveType.Cube, marker, Vector3.zero, Vector3.one * 0.3f, Color.Lerp(c, Color.white, 0.3f), "Diamond").transform.localRotation = Quaternion.Euler(45, 0, 35.26f);
        Make.Glow(PrimitiveType.Sphere, marker, Vector3.zero, Vector3.one * 0.9f, UI.Alpha(c, 0.25f), "Halo");

        players[p] = go.AddComponent<Sniper>();
        players[p].Init(this, tower, p, view, new Sniper.Rig { Body = body, Legs = legs, Upper = upper, Gun = gun, Bolt = bolt, Muzzle = muzzle, Glint = glint.gameObject, Marker = marker.gameObject });
    }

    static Transform Pivot(Transform parent, Vector3 pos, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    // ---------------------------------------------------------------- round logic

    protected override void Update()
    {
        base.Update();
        foreach (var c in clouds) c.localPosition += new Vector3(0, 0, 0.5f * Time.deltaTime); // barely drifting
    }

    protected override void Tick()
    {
        foreach (var p in players) p.ShowMarker(Revealed);

        // A last bullet that kills still wins, so check deaths first.
        bool a0 = players[0].Alive, a1 = players[1].Alive;
        if (a0 && a1) { a0 = players[0].Ammo > 0; a1 = players[1].Ammo > 0; }
        if (!a0 && !a1) DeclareWinner(-1);
        else if (!a0) DeclareWinner(1);
        else if (!a1) DeclareWinner(0);
    }

    protected override int DecideOnTimeout()
    {
        if (Mathf.Abs(players[0].Health - players[1].Health) > 0.5f) return players[0].Health > players[1].Health ? 0 : 1;
        if (players[0].Ammo != players[1].Ammo) return players[0].Ammo > players[1].Ammo ? 0 : 1;
        return -1;
    }

    /// <summary>
    /// Keyboards and sticks aim in steps, so bend a shot that would just miss by a hair.
    /// </summary>
    public Vector3 AimAssist(Sniper shooter, Vector3 origin, Vector3 forward)
    {
        var rival = shooter.Rival;
        var best = forward;
        float bestAngle = 0.3f; // about a hand's width at this range
        foreach (var target in new[] { rival.Head, rival.Chest })
        {
            float a = Vector3.Angle(forward, target - origin);
            if (a < bestAngle) { bestAngle = a; best = (target - origin).normalized; }
        }
        return best;
    }

    // ---------------------------------------------------------------- Bot

    readonly List<WalkGraph.Node> botPath = new List<WalkGraph.Node>();
    float botLook, botSeen, botSettle, botStay, botStuck, botTapWait, botHealth = 100f;
    int botAmmo = Sniper.Rounds;
    bool botSees, botDucks;
    SniperDecoy botFooledBy;
    Vector3 botAimPoint, botMiss, botGlance, botLastPos;

    public override FpsInput BotFps(int p)
    {
        var me = players[p];
        var input = new FpsInput();
        if (!me.Alive) return input;
        float dt = Time.deltaTime;

        // Look for the rival a few times a second; now and then an easy bot falls for a robot instead.
        botLook -= dt;
        if (botLook <= 0f)
        {
            botLook = 0.12f;
            bool saw = botSees;
            botSees = CanSee(me, me.Rival.Chest) || CanSee(me, me.Rival.Head);
            if (botSees && !saw) { botSeen = 0f; botSettle = 0f; botAimPoint = me.Rival.Chest; botFooledBy = null; NewMiss(); }
            if (botSees) botFooledBy = null;
            else if (botFooledBy != null && (botFooledBy.Down || !CanSee(me, botFooledBy.Chest))) botFooledBy = null;
            else if (botFooledBy == null && Random.value < Bot.BySkill(0.012f, 0f))
                foreach (var d in towers[1 - p].Decoys)
                    if (!d.Down && CanSee(me, d.Chest)) { botFooledBy = d; botSeen = botSettle = 0f; botAimPoint = d.Chest; NewMiss(); break; }
        }

        // Change position after shooting, being hit, or staying too long.
        botStay -= dt;
        if (me.Ammo != botAmmo || me.Health < botHealth || botStay <= 0f)
        {
            bool shot = me.Ammo != botAmmo;
            botAmmo = me.Ammo; botHealth = me.Health;
            botStay = Random.Range(5f, 10f);
            if (!shot || Random.value < Bot.BySkill(0.4f, 0.75f)) BotRelocate(me);
            NewMiss();
        }

        bool hasTarget = botSees || botFooledBy != null;
        botSeen = hasTarget ? botSeen + dt : 0f;
        bool engage = hasTarget && botSeen > Bot.BySkill(2.4f, 0.6f) && !me.OnStairs && !me.Riding;

        // Aim: follow the target a beat late, so moving targets are harder to hit.
        Vector3 aimAt;
        if (engage)
        {
            var actual = botFooledBy != null ? botFooledBy.Chest : CanSee(me, me.Rival.Chest) ? me.Rival.Chest : me.Rival.Head;
            botAimPoint = Vector3.Lerp(botAimPoint, actual, 1f - Mathf.Exp(-dt / Bot.BySkill(0.4f, 0.12f)));
            aimAt = botAimPoint + botMiss;
        }
        else
        {
            if (Random.value < dt * 0.8f || botGlance == Vector3.zero) // scan the other tower
                botGlance = towers[1 - p].transform.TransformPoint(new Vector3(Random.Range(-9f, 9f), Random.Range(1f, 15f), 0));
            aimAt = botGlance;
        }
        var to = aimAt - me.Eye;
        var aim = me.AimDirection;
        float yawErr = Mathf.DeltaAngle(Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
        float pitchErr = (Mathf.Asin(to.normalized.y) - Mathf.Asin(aim.y)) * Mathf.Rad2Deg;
        float turn = (engage ? Bot.BySkill(70f, 200f) : 60f) * dt, ease = 1f - Mathf.Exp(-(engage ? Bot.BySkill(5f, 11f) : 3f) * dt);
        input.Look = new Vector2(Mathf.Clamp(yawErr * ease, -turn, turn), Mathf.Clamp(pitchErr * ease, -turn, turn)) / me.LookScale;

        if (engage)
        {
            input.Aim = Mathf.Abs(yawErr) < 12f;
            float off = Mathf.Sqrt(yawErr * yawErr + pitchErr * pitchErr);
            botSettle = me.Scoped && off < 0.6f ? botSettle + dt : 0f;
            input.Fire = me.CanFire && off < 0.3f && botSettle > Bot.BySkill(1.3f, 0.4f);
            input.Crouch = botDucks && CanSeeFrom(me.CrouchedEye, me, aimAt);
            return input; // stand still while lining up the shot
        }

        BotWalk(me, ref input);
        return input;
    }

    void NewMiss()
    {
        var off = Random.insideUnitCircle * Bot.BySkill(1.7f, 0.6f);
        botMiss = new Vector3(0, off.y * 0.8f, off.x); // the towers face each other along X
        botSettle = 0f;
        botDucks = Random.value < 0.6f;
    }

    bool CanSee(Sniper me, Vector3 target) => CanSeeFrom(me.Eye, me, target);

    /// <summary>Nothing solid in the way, other than whoever we're looking at.</summary>
    bool CanSeeFrom(Vector3 eye, Sniper me, Vector3 target)
    {
        var d = target - eye;
        if (!Physics.Raycast(eye, d, out var hit, d.magnitude, SniperTower.SolidMask)) return true;
        return hit.collider.GetComponent<Sniper>() == me.Rival || hit.collider.GetComponent<SniperDecoy>() != null && (hit.point - target).magnitude < 0.8f;
    }

    void BotRelocate(Sniper me)
    {
        var tower = towers[me.Index];
        var from = tower.Graph.Nearest(me.LocalFeet);
        if (from.Lift && me.Riding) return; // finish the ride first
        int floor = Random.value < 0.45f ? from.Floor : Random.Range(0, SniperTower.Floors);
        var spots = new[] { new Vector2(-10f, SniperTower.FrontAisle), new Vector2(-4.4f, SniperTower.FrontAisle), new Vector2(0f, SniperTower.FrontAisle),
                            new Vector2(4.4f, SniperTower.FrontAisle), new Vector2(10f, SniperTower.FrontAisle), new Vector2(0f, SniperTower.BackAisle), new Vector2(-3f, SniperTower.BackAisle) };
        var spot = spots[Random.Range(0, spots.Length)];
        botPath.Clear();
        botPath.AddRange(WalkGraph.FindPath(from, tower.Spot(floor, spot.x, spot.y), Random.value < 0.6f));
    }

    void BotWalk(Sniper me, ref FpsInput input)
    {
        if (botPath.Count == 0) return;
        var tower = towers[me.Index];
        var lift = tower.Lift;
        var next = botPath[0];
        var here = me.LocalFeet;
        var d = next.Pos - here;
        float height = d.y; d.y = 0f;

        if (next.Lift && lift.Holds(me))
        {
            if (lift.Ready && lift.Floor == next.Floor) { botPath.RemoveAt(0); return; }
            // Ride: tap the button until the car is on its way to the right floor.
            botTapWait -= Time.deltaTime;
            if (lift.Ready && botTapWait <= 0f)
            {
                botTapWait = 0.3f;
                if (next.Floor > lift.Floor) input.Jump = true; else input.Crouch = true;
            }
            return;
        }
        if (next.Lift && !(lift.Ready && lift.Floor == next.Floor)) return; // wait at the door; it's coming
        if (d.magnitude < 0.3f && Mathf.Abs(height) < 1f) { botPath.RemoveAt(0); botStuck = 0f; return; }

        var dir = me.transform.InverseTransformDirection(tower.transform.TransformDirection(d.normalized));
        input.Move = new Vector2(dir.x, dir.z) * Mathf.Clamp01(d.magnitude * 3f);

        // Give up on a route that isn't getting anywhere.
        botStuck = (here - botLastPos).magnitude < 0.6f * Time.deltaTime ? botStuck + Time.deltaTime : 0f;
        botLastPos = here;
        if (botStuck > 1.5f) { botStuck = 0f; BotRelocate(me); }
    }

    // ---------------------------------------------------------------- HUD
    // Per player: health, bullets, hurt flash, muzzle flash, hit marker, its kind, hurt direction, its strength,
    // scope 0..1, bolt 0..1 (1 = ready), elevator hint (0 none, 1 riding, 2 on its way), floor. Then: revealed.
    const int HudStride = 12;

    public override float[] HudData()
    {
        var d = new float[HudStride * 2 + 1];
        for (int i = 0; i < 2; i++)
        {
            var p = players[i];
            int o = i * HudStride;
            d[o] = p.Health; d[o + 1] = p.Ammo; d[o + 2] = p.HurtFlash; d[o + 3] = p.MuzzleFlash; d[o + 4] = p.HitMark; d[o + 5] = p.HitKind;
            d[o + 6] = p.HurtAngle; d[o + 7] = p.HurtMark; d[o + 8] = p.Scope; d[o + 9] = p.BoltProgress;
            d[o + 10] = towers[i].Lift.Holds(p) ? 1f : towers[i].Lift.Called ? 2f : 0f;
            d[o + 11] = p.Floor;
        }
        d[HudStride * 2] = Revealed ? 1f : 0f;
        return d;
    }

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < HudStride * 2 + 1) return;
        float h = UI.H;
        int shown = 0;
        for (int i = 0; i < 2; i++)
        {
            var view = GameManager.ViewportFor(i);
            if (!view.HasValue) continue;
            shown++;
            int o = i * HudStride;
            float health = d[o], hurt = d[o + 2], scope = d[o + 8];
            int ammo = (int)d[o + 1], rivalAmmo = (int)d[(1 - i) * HudStride + 1];
            var c = Make.PlayerColors[i];
            var half = new Rect(view.Value.x * UI.W, 0, view.Value.width * UI.W, h);
            var ctr = new Vector2(half.center.x, h / 2);
            bool right = view.Value.x > 0f; // outer top corner, clear of the scoreboard in split screen

            if (health > 0f && scope > Sniper.ScopeOverlayAt) UI.Scope(half);
            UI.Text(new Rect(right ? half.xMax - 430 : half.x + 30, 22, 400, 44), Make.PlayerName(i).ToUpper(), 28, c, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 2);
            UI.Text(new Rect(right ? half.xMax - 430 : half.x + 30, 62, 400, 34), $"Floor {(int)d[o + 11] + 1} of {SniperTower.Floors}", 22, UI.Muted, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, false, 1);

            if (health <= 0f || ammo <= 0)
            {
                UI.Fill(half, new Color(0.15f, 0f, 0f, 0.6f));
                UI.Text(new Rect(half.x, h / 2 - 210, half.width, 90), health <= 0f ? "ELIMINATED" : "OUT OF BULLETS", 64, UI.Danger, TextAnchor.MiddleCenter, true, 3);
                continue;
            }
            if (hurt > 0f) UI.Vignette(half, new Color(0.85f, 0f, 0f, Mathf.Clamp01(hurt) * 0.9f));
            if (health < 50f) UI.Vignette(half, new Color(0.6f, 0f, 0f, 0.25f + 0.2f * UI.Pulse(5)));

            if (scope <= Sniper.ScopeOverlayAt)
            {
                // Wide open crosshair: firing from the hip is a gamble.
                float gap = 26f + (d[o + 3] > 0f ? 14f : 0f), len = 12f;
                var xc = new Color(1, 1, 1, 0.75f);
                UI.Fill(new Rect(ctr.x - gap - len, ctr.y - 1.5f, len, 3), xc);
                UI.Fill(new Rect(ctr.x + gap, ctr.y - 1.5f, len, 3), xc);
                UI.Fill(new Rect(ctr.x - 1.5f, ctr.y - gap - len, 3, len), xc);
                UI.Fill(new Rect(ctr.x - 1.5f, ctr.y + gap, 3, len), xc);
                UI.Circle(ctr, 2.5f, xc);
            }
            UI.HitMarker(ctr, d[o + 4], d[o + 5]);
            UI.HurtArc(ctr, d[o + 6], d[o + 7]);
            if (d[o + 9] < 1f) UI.Bar(new Rect(ctr.x - 60, ctr.y + 60, 120, 12), d[o + 9], Color.white);

            string hint = d[o + 10] == 1f ? "ELEVATOR  ·  jump = up, crouch = down" : d[o + 10] == 2f ? "Elevator on its way..." : null;
            if (hint != null)
            {
                var hr = new Rect(ctr.x - 230, h - 210, 460, 50);
                UI.Panel(hr, UI.Dark);
                UI.Text(hr, hint, 24, Color.white, TextAnchor.MiddleCenter, true, 0);
            }
            if (d[HudStride * 2] > 0f) UI.Text(new Rect(half.x, 170, half.width, 40), "POSITIONS REVEALED", 28, Color.Lerp(UI.Danger, Color.white, UI.Pulse(6) * 0.6f), TextAnchor.MiddleCenter, true, 2);
            if (ammo == 1) UI.Text(new Rect(half.x, h - 270, half.width, 44), "LAST BULLET  ·  miss and you lose", 28, Color.Lerp(UI.Danger, Color.white, UI.Pulse(8) * 0.6f), TextAnchor.MiddleCenter, true, 2);

            var hp = new Rect(half.x + 30, h - 130, 340, 90);
            UI.Panel(hp, UI.Dark);
            UI.Text(new Rect(hp.x + 22, hp.y + 8, 200, 30), "HEALTH", 18, UI.Muted, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(hp.xMax - 130, hp.y + 4, 110, 40), Mathf.CeilToInt(health).ToString(), 30, health < 50f ? UI.Danger : Color.white, TextAnchor.MiddleRight, true, 0);
            UI.Bar(new Rect(hp.x + 20, hp.y + 46, hp.width - 40, 28), health / 100f, health < 50f ? UI.Danger : c);

            var ap = new Rect(half.xMax - 390, h - 130, 360, 90);
            UI.Panel(ap, UI.Dark);
            UI.Text(new Rect(ap.x + 22, ap.y + 8, 120, 30), "BULLETS", 18, UI.Muted, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(ap.xMax - 220, ap.y + 8, 198, 30), $"rival has {rivalAmmo}", 18, Make.PlayerColors[1 - i], TextAnchor.MiddleRight, true, 0);
            for (int k = 0; k < Sniper.Rounds; k++)
            {
                var br = new Rect(ap.x + 22 + k * 32f, ap.y + 42, 16, 36);
                UI.Panel(br, k < ammo ? ammo <= 3 ? UI.Danger : UI.Accent : new Color(1, 1, 1, 0.12f));
            }
        }
        if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3, 0, 6, h), new Color(0.02f, 0.02f, 0.03f, 1f));
    }
}

/// <summary>
/// First-person sniper: walks, crouches, scopes in and fires a bolt-action rifle one bullet at a time.
/// Input comes from Controls.Fps (mouse/keyboard, gamepad, bot, or the online joiner).
/// </summary>
public class Sniper : MonoBehaviour
{
    public const int Rounds = 10;
    public const float ScopeOverlayAt = 0.8f;
    const float WalkSpeed = 5.2f, CrouchSpeed = 2.4f, ScopedSpeed = 1.7f, Accel = 60f, AirAccel = 14f, Gravity = 22f, JumpSpeed = 6.8f, MaxPitch = 80f;
    const float BoltTime = 1.4f, HipFov = 70f, ScopeFov = 13f, StandHeight = 2f, CrouchHeight = 1.2f, EyeBelowTop = 0.28f;

    /// <summary>The moving parts of the model.</summary>
    public class Rig
    {
        public Transform Body, Legs, Upper, Gun, Bolt, Muzzle;
        public GameObject Glint, Marker;
    }

    public int Index { get; private set; }
    public Sniper Rival { get; set; }
    public float Health { get; private set; } = 100f;
    public bool Alive => Health > 0f;
    public int Ammo { get; private set; } = Rounds;
    public float HurtFlash { get; private set; }
    public float HurtAngle { get; private set; }
    public float HurtMark { get; private set; }
    public float MuzzleFlash { get; private set; }
    public float HitMark { get; private set; }
    /// <summary>What the hit marker shows: 0 body, 1 head, 2 kill.</summary>
    public int HitKind { get; private set; }
    /// <summary>0 = from the hip, 1 = looking through the scope.</summary>
    public float Scope { get; private set; }
    public bool Scoped => Scope >= 1f;
    public float BoltProgress => 1f - Mathf.Clamp01(bolt / BoltTime);
    public bool CanFire => bolt <= 0f && Ammo > 0;
    public float LookScale => view.LookScale;

    public Vector3 Feet => transform.position + Vector3.down * (StandHeight / 2f);
    public Vector3 LocalFeet => tower.Local(Feet);
    public Vector3 Eye => cam.transform.position;
    public Vector3 CrouchedEye => Feet + Vector3.up * (CrouchHeight - EyeBelowTop);
    public Vector3 Head => Feet + Vector3.up * (cc.height - EyeBelowTop);
    public Vector3 Chest => Feet + Vector3.up * cc.height * 0.6f;
    public Vector3 AimDirection => cam.transform.forward;
    public int Floor => Mathf.Clamp(Mathf.FloorToInt((LocalFeet.y + 0.5f) / SniperTower.FloorHeight), 0, SniperTower.Floors - 1);
    public bool OnStairs => Mathf.Abs(LocalFeet.y - Mathf.Round(LocalFeet.y / SniperTower.FloorHeight) * SniperTower.FloorHeight) > 0.3f;
    public bool Riding => tower.Lift.Holds(this);

    SniperShowdown scenario;
    SniperTower tower;
    PlayerView view;
    Camera cam;
    CharacterController cc;
    Rig rig;
    Vector3 planar;
    float pitch, vy, coyote, bolt, crouch, kick, recoil, bob, landDip, unsteady, deathT, swaySeed;
    bool wasGrounded = true, fireHeld, crouchHeld, boltSound;

    public void Init(SniperShowdown s, SniperTower t, int index, PlayerView v, Rig r)
    {
        scenario = s; tower = t; Index = index; view = v; rig = r;
        cam = v.GetComponent<Camera>();
        cam.fieldOfView = HipFov;
        cc = GetComponent<CharacterController>();
        swaySeed = index * 50f + 3f;
        rig.Glint.SetActive(false);
        rig.Marker.SetActive(false);
        PoseGun(Vector2.zero, 0f);
    }

    public void ShowMarker(bool on)
    {
        on &= Alive;
        if (rig.Marker.activeSelf != on) rig.Marker.SetActive(on);
        if (on) rig.Marker.transform.localRotation = Quaternion.Euler(0, Time.time * 120f, 0);
    }

    /// <summary>Moved by the elevator.</summary>
    public void Carry(Vector3 step) => cc.Move(step);

    void Update()
    {
        float dt = Time.deltaTime;
        HurtFlash = Mathf.Max(0f, HurtFlash - dt * 1.2f);
        HurtMark = Mathf.Max(0f, HurtMark - dt * 0.8f);
        MuzzleFlash -= dt;
        HitMark -= dt;
        kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-6f * dt));
        recoil = Mathf.Lerp(recoil, 0f, 1f - Mathf.Exp(-9f * dt));
        landDip = Mathf.Lerp(landDip, 0f, 1f - Mathf.Exp(-9f * dt));
        rig.Muzzle.localScale = Vector3.one * (MuzzleFlash > 0f ? Random.Range(0.3f, 0.45f) : 0f);

        if (!Alive) { Fall(dt); return; }
        var input = scenario.IsPlaying ? Controls.Fps(Index) : default(FpsInput);

        // Look. Zooming in slows the turn to match.
        view.LookScale = Mathf.Lerp(1f, 1.15f * ScopeFov / HipFov, Scope);
        transform.Rotate(0f, input.Look.x * view.LookScale, 0f);
        pitch = Mathf.Clamp(pitch + input.Look.y * view.LookScale, -MaxPitch, MaxPitch);

        // In the elevator, jump and crouch pick the floor.
        bool riding = Riding, crouchPressed = input.Crouch && !crouchHeld;
        crouchHeld = input.Crouch;
        if (riding && input.Jump) tower.Lift.Ride(1);
        if (riding && crouchPressed) tower.Lift.Ride(-1);

        Crouch(input.Crouch && !riding, dt);
        Move(input, riding, dt);

        // Scope: steadier when still, steadiest when crouched.
        Scope = Mathf.MoveTowards(Scope, input.Aim ? 1f : 0f, dt / 0.2f);
        cam.fieldOfView = Scope > ScopeOverlayAt ? ScopeFov : Mathf.Lerp(HipFov, HipFov * 0.6f, Scope);
        unsteady = Mathf.Lerp(unsteady, planar.magnitude > 0.3f || !wasGrounded ? 1.1f : Mathf.Lerp(0.3f, 0.1f, crouch), 1f - Mathf.Exp(-4f * dt));
        float t = Time.time * 0.55f;
        var sway = new Vector2(Mathf.PerlinNoise(swaySeed, t) - 0.5f, Mathf.PerlinNoise(swaySeed + 9f, t) - 0.5f) * 2f * unsteady * Scope;

        // Trigger: one shot per press.
        bolt -= dt;
        if (!boltSound && bolt < BoltTime - 0.55f) { boltSound = true; Sfx.Play(Sound.Bolt, 0.5f); }
        bool pull = input.Fire && !fireHeld;
        fireHeld = input.Fire;

        // Camera first, so a shot goes exactly where the crosshair is this frame.
        float speed01 = wasGrounded ? Mathf.Clamp01(planar.magnitude / WalkSpeed) : 0f;
        bob += dt * 10f * speed01;
        cam.transform.localPosition = new Vector3(0, EyeHeight + Mathf.Sin(bob) * 0.04f * speed01 * (1f - Scope) - landDip, 0);
        cam.transform.localRotation = Quaternion.Euler(-(pitch + kick + sway.y), sway.x, 0);
        if (pull && CanFire) Shoot();

        PoseGun(input.Look, speed01);
        bool glint = Scope > ScopeOverlayAt && Vector3.Angle(AimDirection, Rival.Eye - Eye) < 12f;
        if (rig.Glint.activeSelf != glint) rig.Glint.SetActive(glint);
        if (glint) rig.Glint.transform.localRotation = Quaternion.Euler(0, 0, Time.time * 40f);
    }

    /// <summary>Above the middle of the standing capsule, which is where this object's origin is.</summary>
    float EyeHeight => cc.height - EyeBelowTop - StandHeight / 2f;

    void Crouch(bool want, float dt)
    {
        // Don't stand up into something.
        if (!want && crouch > 0f && Physics.Raycast(Feet + Vector3.up * (cc.height - 0.1f), Vector3.up, StandHeight - cc.height + 0.15f, SniperTower.SolidMask)) want = true;
        crouch = Mathf.MoveTowards(crouch, want ? 1f : 0f, dt / 0.16f);
        cc.height = Mathf.Lerp(StandHeight, CrouchHeight, crouch);
        cc.center = new Vector3(0, (cc.height - StandHeight) / 2f, 0); // feet stay put
        rig.Upper.localPosition = Vector3.down * (StandHeight - CrouchHeight) * crouch;
        rig.Legs.localScale = new Vector3(1f + crouch * 0.3f, 1f - crouch * 0.6f, 1f + crouch * 0.3f);
    }

    void Move(FpsInput input, bool riding, float dt)
    {
        bool grounded = cc.isGrounded || riding;
        var wish = transform.right * input.Move.x + transform.forward * input.Move.y;
        float speed = Mathf.Lerp(Mathf.Lerp(WalkSpeed, CrouchSpeed, crouch), ScopedSpeed, Scope);
        planar = Vector3.MoveTowards(planar, Vector3.ClampMagnitude(wish, 1f) * speed, (grounded ? Accel : AirAccel) * dt);
        coyote = grounded ? 0.12f : coyote - dt;
        if (input.Jump && !riding && coyote > 0f && crouch < 0.5f)
        {
            vy = JumpSpeed;
            coyote = 0f;
            Sfx.Play(Sound.Jump, 0.25f, 0.7f);
        }
        else if (grounded && vy < 0f) vy = -6f; // enough to follow the stairs down
        else vy -= Gravity * dt;
        cc.Move((planar + Vector3.up * vy) * dt);
        bool now = cc.isGrounded;
        if (now && !wasGrounded && vy < -7f) { Sfx.Play(Sound.Land, 0.3f); landDip = 0.1f; }
        wasGrounded = now;
        if ((cc.collisionFlags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;
    }

    void PoseGun(Vector2 look, float speed01)
    {
        // Hip: low right. Scoping in pulls it up to the eye, then the scope view takes over and it drops out of sight.
        float reload = bolt > 0f && boltSound ? Mathf.Sin(Mathf.Clamp01((BoltTime - 0.55f - bolt) / 0.6f) * Mathf.PI) : 0f;
        var hip = new Vector3(0.22f, -0.22f, 0.5f) + new Vector3(Mathf.Cos(bob * 0.5f) * 0.012f * speed01 - look.x * 0.001f, Mathf.Sin(bob) * 0.012f * speed01 - look.y * 0.001f - landDip * 0.3f, 0);
        rig.Gun.localPosition = Vector3.Lerp(hip, Scope > ScopeOverlayAt ? new Vector3(0, -0.34f, 0.4f) : new Vector3(0, -0.13f, 0.4f), Scope) + new Vector3(0, -reload * 0.03f, -recoil * 0.12f);
        rig.Gun.localRotation = Quaternion.Euler(-recoil * 9f + reload * 5f, 0, -reload * 10f);
        rig.Bolt.localPosition = new Vector3(0.045f, 0.05f, -0.06f - reload * 0.12f);
        rig.Bolt.localRotation = Quaternion.Euler(0, 0, reload * 50f);
    }

    void Shoot()
    {
        Ammo--;
        bolt = BoltTime;
        boltSound = false;
        MuzzleFlash = 0.07f;
        Sfx.Play(Sound.Sniper, 0.8f);

        // Through the scope it goes where you point; from the hip it could go anywhere near there.
        var origin = Eye;
        float spread = Mathf.Lerp(3.5f, 0f, Scope) + (wasGrounded ? 0f : 2f);
        var dir = cam.transform.rotation * Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0) * Vector3.forward;
        if (Scoped) dir = scenario.AimAssist(this, origin, dir);

        const float range = 150f;
        bool hitSomething = Physics.Raycast(origin, dir, out var hit, range, SniperTower.SolidMask);
        float reach = hitSomething ? hit.distance : range;
        foreach (var g in Physics.RaycastAll(origin, dir, reach, SniperTower.GlassMask))
            g.collider.GetComponent<SniperGlass>().Shatter(g.point, dir);

        var end = origin + dir * reach;
        if (hitSomething)
        {
            var victim = hit.collider.GetComponent<Sniper>();
            var decoy = hit.collider.GetComponent<SniperDecoy>();
            if (victim != null)
            {
                bool head = victim.Shot(hit.point, dir, origin);
                HitMark = victim.Alive ? 0.35f : 0.6f;
                HitKind = !victim.Alive ? 2 : head ? 1 : 0;
            }
            else if (decoy != null) decoy.Shot(hit.point, dir);
            else
            {
                Fx.Burst(scenario.transform, hit.point, new Color(1f, 0.85f, 0.5f), 6, 5f, 0.07f, 0.35f, 8f, glow: true, bias: hit.normal);
                Fx.Burst(scenario.transform, hit.point, new Color(0.6f, 0.58f, 0.55f), 8, 3f, 0.12f, 0.7f, 10f, bias: hit.normal);
            }
        }
        // The trail hangs in the air for a moment, so a miss gives the shooter away.
        Fx.Tracer(scenario.transform, rig.Muzzle.position, end, new Color(1f, 0.96f, 0.8f, 0.9f), 0.07f, 0.7f);
        kick = 2.4f;
        recoil = 1f;
        Fx.Shake(cam, 0.35f);
    }

    /// <summary>Hit by the rival's bullet. Returns whether it was a head shot.</summary>
    public bool Shot(Vector3 at, Vector3 dir, Vector3 from)
    {
        float height = at.y - Feet.y;
        bool head = height > cc.height - 0.5f, legs = !head && crouch < 0.5f && height < 0.8f;
        Health = Mathf.Max(0f, Health - (head ? 100f : legs ? 35f : 55f));
        HurtFlash = 1f;
        HurtMark = 1f;
        var to = from - transform.position; to.y = 0f;
        HurtAngle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
        Fx.Shake(cam, 0.6f);
        Fx.Burst(scenario.transform, at, Make.PlayerColors[Index], head ? 22 : 14, 5f, 0.1f, 0.7f, 12f, bias: dir);
        Sfx.Play(head ? Sound.Headshot : Sound.Hit, 0.9f);
        if (Alive) Sfx.Play(Sound.Hurt, 0.7f);
        else
        {
            Sfx.Play(Sound.PlayerDie);
            Scope = 0f;
            cam.fieldOfView = HipFov;
            view.LookScale = 1f;
            rig.Glint.SetActive(false);
            rig.Marker.SetActive(false);
        }
        return head;
    }

    /// <summary>Topple backwards; the camera drops to the floor and rolls.</summary>
    void Fall(float dt)
    {
        deathT = Mathf.Min(1f, deathT + dt * 2.5f);
        float e = 1f - (1f - deathT) * (1f - deathT);
        rig.Body.localRotation = Quaternion.Euler(-88f * e, 0, 0);
        cam.transform.localPosition = Vector3.Lerp(new Vector3(0, EyeHeight, 0), new Vector3(0, -0.7f, 0), e);
        cam.transform.localRotation = Quaternion.Euler(Mathf.Lerp(-pitch, -10f, e), 0, 25f * e);
        rig.Gun.localScale = Vector3.zero;
    }
}
