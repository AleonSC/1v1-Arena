using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First person. Two archers, each in their own castle, shoot across a tournament field. Arrows take time to
/// arrive and drop on the way, and one that lands inside a castle can be picked up and shot back.
/// Whoever dies or runs out of arrows loses. On time-out: most health, then most arrows.
/// The castles are built by ArcheryFort, everything around them by ArcheryArena.
/// </summary>
public class ArcheryDuel : Scenario
{
    public override string Title => "Archery Duel";
    public override string Instructions => $"Hold to draw, let go to loose. Arrows drop: put the gold dot on your rival. You have {Archer.Quiver}: die or run out and you lose. Pick up any that land in your castle. Head shots kill. Steel helmets are decoys.";
    public override string ControlsHint => "P1: Mouse look, W A S D move, Hold Click draw, Right-click lower the bow, Space jump, C crouch      P2: Gamepad (RT draw, LT lower, B crouch) — or Arrows move, I J K L look, Enter draw, O lower, R-Shift jump, H crouch";
    public override bool UsesMouse => true;
    public override float TimeLimit => 150f;

    /// <summary>For the last stretch a marker floats over both players, so nobody can sit it out.</summary>
    const float RevealTime = 40f;
    const float Gap = 36f; // between the two castle walls

    readonly ArcheryFort[] forts = new ArcheryFort[2];
    readonly Archer[] players = new Archer[2];
    readonly List<ArcheryArrow> spent = new List<ArcheryArrow>(); // stuck somewhere in a castle
    ArcheryArena arena;
    bool Revealed => IsPlaying && TimeLeft <= RevealTime;

    public override void BuildWorld()
    {
        Make.Atmosphere(new Color(0.6f, 0.66f, 0.76f), new Color(0.6f, 0.58f, 0.54f), new Color(0.6f, 0.6f, 0.62f), ArcheryArena.Haze, 0.0032f);
        Make.Sun(transform, new Color(1f, 0.89f, 0.7f), 0.85f, new Vector3(42f, 10f, 0f)); // across the field, so it blinds neither side
        arena = new GameObject("Arena").AddComponent<ArcheryArena>();
        arena.transform.SetParent(transform, false);
        arena.Build(Gap / 2f);

        for (int p = 0; p < 2; p++)
        {
            float side = p == 0 ? -1f : 1f;
            forts[p] = new GameObject("Castle").AddComponent<ArcheryFort>();
            forts[p].transform.SetParent(transform, false);
            forts[p].transform.localPosition = new Vector3(side * (Gap / 2f + ArcheryFort.FrontZ), 0, 0);
            forts[p].transform.localRotation = Quaternion.LookRotation(new Vector3(-side, 0, 0));
            forts[p].Build(p);
            BuildArcher(p);
        }
        for (int p = 0; p < 2; p++) players[p].Rival = players[1 - p];
    }

    // ---------------------------------------------------------------- players

    void BuildArcher(int p)
    {
        var c = Make.PlayerColors[p];
        var fort = forts[p];
        var go = new GameObject(Make.PlayerName(p));
        go.transform.SetParent(transform, false);
        go.transform.position = fort.transform.TransformPoint(new Vector3(-4.2f, 1.05f, -3f)); // in the courtyard, behind the stairs
        go.transform.rotation = fort.transform.rotation;
        var cc = go.AddComponent<CharacterController>();
        cc.height = 2f; cc.radius = 0.4f;

        // Body, pivoting at the feet so it can fall over. Everything above the legs drops when crouching.
        var leather = new Color(0.36f, 0.24f, 0.15f);
        var body = Pivot(go.transform, new Vector3(0, -1, 0), "Body");
        var legs = Pivot(body, Vector3.zero, "Legs");
        Make.Prim(PrimitiveType.Capsule, legs, new Vector3(0, 0.55f, 0), new Vector3(0.5f, 0.55f, 0.5f), Make.Shade(leather, 0.8f), "Leg", false);
        var upper = Pivot(body, Vector3.zero, "Upper");
        Make.Look(Make.Prim(PrimitiveType.Capsule, upper, new Vector3(0, 1.2f, 0), new Vector3(0.78f, 0.5f, 0.6f), c, "Tunic", false), 0.1f);
        Make.Prim(PrimitiveType.Cylinder, upper, new Vector3(0, 0.98f, 0), new Vector3(0.74f, 0.05f, 0.6f), leather, "Belt", false);
        Make.Prim(PrimitiveType.Sphere, upper, new Vector3(0, 1.72f, 0f), Vector3.one * 0.42f, new Color(0.85f, 0.68f, 0.55f), "Head", false);
        Make.Look(Make.Prim(PrimitiveType.Sphere, upper, new Vector3(0, 1.77f, -0.08f), new Vector3(0.52f, 0.5f, 0.48f), Make.Shade(c, 0.6f), "Hood", false), 0.05f);
        var quiver = Pivot(upper, new Vector3(0.12f, 1.35f, -0.36f), "Quiver");
        quiver.localRotation = Quaternion.Euler(0, 0, -22f);
        Make.Prim(PrimitiveType.Cylinder, quiver, Vector3.zero, new Vector3(0.2f, 0.32f, 0.2f), leather, "Case", false);
        for (int i = 0; i < 3; i++) Make.Prim(PrimitiveType.Cube, quiver, new Vector3((i - 1) * 0.06f, 0.4f, 0), new Vector3(0.03f, 0.18f, 0.05f), Color.Lerp(c, Color.white, 0.6f), "Fletching", false);

        var cam = Make.Cam(go.transform, "Eyes", ArcheryArena.Haze);
        cam.transform.localPosition = new Vector3(0, 0.72f, 0);
        var view = cam.gameObject.AddComponent<PlayerView>();
        view.Player = p;
        cam.GetComponent<PostFx>().Set(0.35f, 0.95f, 0.3f, 1.12f, 0.2f);
        cam.nearClipPlane = 0.24f; // hides our own head, but not the wall we lean on

        // Shown for the last stretch of the round.
        var marker = Pivot(go.transform, new Vector3(0, 1.75f, 0), "Marker");
        Make.Glow(PrimitiveType.Cube, marker, Vector3.zero, Vector3.one * 0.3f, Color.Lerp(c, Color.white, 0.3f), "Diamond").transform.localRotation = Quaternion.Euler(45, 0, 35.26f);
        Make.Glow(PrimitiveType.Sphere, marker, Vector3.zero, Vector3.one * 0.9f, UI.Alpha(c, 0.25f), "Halo");

        var bow = new GameObject("Bow").AddComponent<ArcheryBow>();
        bow.transform.SetParent(cam.transform, false);
        bow.Build(c);
        players[p] = go.AddComponent<Archer>();
        players[p].Init(this, fort, p, view, new Archer.Rig { Body = body, Legs = legs, Upper = upper, Bow = bow, Marker = marker.gameObject });
    }

    public static Transform Pivot(Transform parent, Vector3 pos, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    // ---------------------------------------------------------------- round logic

    protected override void Tick()
    {
        foreach (var p in players)
        {
            p.ShowMarker(Revealed);
            for (int i = spent.Count - 1; i >= 0; i--)
                if (spent[i].Near(p.Chest) && p.Take()) { Destroy(spent[i].gameObject); spent.RemoveAt(i); }
        }

        // The last arrow may still win it, so nobody is out until it has landed.
        bool a0 = players[0].Alive, a1 = players[1].Alive;
        if (a0 && a1) { a0 = !players[0].OutOfArrows; a1 = !players[1].OutOfArrows; }
        if (!a0 && !a1) DeclareWinner(DecideOnTimeout());
        else if (!a0) DeclareWinner(1);
        else if (!a1) DeclareWinner(0);
    }

    protected override int DecideOnTimeout()
    {
        if (Mathf.Abs(players[0].Health - players[1].Health) > 0.5f) return players[0].Health > players[1].Health ? 0 : 1;
        if (players[0].Arrows != players[1].Arrows) return players[0].Arrows > players[1].Arrows ? 0 : 1;
        return -1;
    }

    /// <summary>An arrow has stuck in something. Inside a castle, its owner can pull it out again.</summary>
    public void Landed(ArcheryArrow arrow)
    {
        foreach (var fort in forts)
            if (ArcheryFort.Holds(fort.Local(arrow.transform.position))) { arrow.Glint(); spent.Add(arrow); }
    }

    /// <summary>The crowd loves a hit.</summary>
    public void Applaud(bool kill) => arena.Cheer(kill ? 4f : 1.6f, kill ? 0.8f : 0.45f);

    /// <summary>
    /// The direction to shoot an arrow at `speed` so that it comes down on `to`.
    /// </summary>
    public static Vector3 Lob(Vector3 from, Vector3 to, float speed)
    {
        var flat = to - from;
        float up = flat.y; flat.y = 0f;
        float x = Mathf.Max(0.01f, flat.magnitude), v2 = speed * speed, g = Archer.ArrowGravity;
        float root = v2 * v2 - g * (g * x * x + 2f * up * v2);
        float slope = root > 0f ? (v2 - Mathf.Sqrt(root)) / (g * x) : 1f; // too far: 45 degrees is the best we can do
        return (flat / x + Vector3.up * slope).normalized;
    }

    /// <summary>Keyboards and sticks aim in steps, so bend a shot that would just miss by a hair.</summary>
    public Vector3 AimAssist(Archer shooter, Vector3 origin, Vector3 forward, float speed)
    {
        var rival = shooter.Rival;
        var best = forward;
        float bestAngle = 0.45f; // about a foot at this range
        foreach (var target in new[] { rival.Head, rival.Chest })
        {
            var ideal = Lob(origin, target, speed);
            float a = Vector3.Angle(forward, ideal);
            if (a < bestAngle) { bestAngle = a; best = ideal; }
        }
        return best;
    }

    // ---------------------------------------------------------------- Bot

    readonly List<WalkGraph.Node> botPath = new List<WalkGraph.Node>();
    float botLook, botLost = 99f, botSeen, botSettle, botStay, botStuck, botIncoming, botHealth = 100f;
    int botArrows = Archer.Quiver;
    bool botSees, botDucks, botDodges;
    ArcherySquire botFooledBy;
    Vector3 botAimPoint, botMiss, botGlance, botLastPos;
    const float BotTruce = 4f; // it lets you get out of the courtyard before it starts shooting

    public override FpsInput BotFps(int p)
    {
        var me = players[p];
        var input = new FpsInput();
        if (!me.Alive) return input;
        float dt = Time.deltaTime;

        // Look for the rival a few times a second; now and then an easy bot falls for a squire instead.
        botLook -= dt;
        if (botLook <= 0f)
        {
            botLook = 0.12f;
            botSees = CanSee(me, me.Rival.Chest) || CanSee(me, me.Rival.Head);
            if (botSees && (botLost > 0.8f || botFooledBy != null)) BotSpot(me.Rival.Chest, null);
            else if (botFooledBy != null && (botFooledBy.Down || !CanSee(me, botFooledBy.Chest))) botFooledBy = null;
            else if (!botSees && botFooledBy == null && Random.value < Bot.BySkill(0.012f, 0f))
                foreach (var s in forts[1 - p].Squires)
                    if (!s.Down && CanSee(me, s.Chest)) { BotSpot(s.Chest, s); break; }
        }
        // Someone who ducks behind a merlon usually comes back out, so stay ready for a moment.
        botLost = botSees || botFooledBy != null ? 0f : botLost + dt;
        bool engage = TimeLeft < TimeLimit - BotTruce && botLost < 0.8f && (botSeen += dt) > Bot.BySkill(1.9f, 0.55f) && !me.OnStairs;

        // Change position after shooting, being hit, or staying too long.
        botStay -= dt;
        if (me.Arrows != botArrows || me.Health < botHealth || botStay <= 0f)
        {
            bool shot = me.Arrows < botArrows, hurt = me.Health < botHealth;
            botArrows = me.Arrows; botHealth = me.Health;
            botStay = Random.Range(5f, 9f);
            if (hurt || !shot || Random.value < Bot.BySkill(0.35f, 0.6f)) BotRelocate(me);
            NewMiss();
        }

        // An arrow is on its way: a sharp bot sees it coming and ducks.
        if (me.Rival.InFlight == 0) { botIncoming = 0f; botDodges = Random.value < Bot.BySkill(0.1f, 0.6f); }
        else botIncoming += dt;
        bool dodge = botDodges && botIncoming > 0.3f && botSees;

        Vector3 aim;
        if (engage)
        {
            // Follow the target a beat late, and lead it by as much as this bot has learned to.
            var target = botFooledBy != null ? botFooledBy.Chest : CanSee(me, me.Rival.Chest) ? me.Rival.Chest : me.Rival.Head;
            if (botFooledBy == null) target += me.Rival.Velocity * (Vector3.Distance(me.Eye, target) / Archer.ArrowSpeed) * Bot.BySkill(0.1f, 0.9f);
            botAimPoint = Vector3.Lerp(botAimPoint, target, 1f - Mathf.Exp(-dt / Bot.BySkill(0.4f, 0.12f)));
            aim = Lob(me.Eye, botAimPoint + botMiss, Archer.ArrowSpeed);
        }
        else
        {
            if (Random.value < dt * 0.8f || botGlance == Vector3.zero) // scan the other castle
                botGlance = forts[1 - p].transform.TransformPoint(new Vector3(Random.Range(-13f, 13f), Random.Range(1f, 8f), 0));
            aim = (botGlance - me.Eye).normalized;
        }
        var now = me.AimDirection;
        float yawErr = Mathf.DeltaAngle(Mathf.Atan2(now.x, now.z) * Mathf.Rad2Deg, Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg);
        float pitchErr = (Mathf.Asin(aim.y) - Mathf.Asin(now.y)) * Mathf.Rad2Deg;
        float turn = (engage ? Bot.BySkill(80f, 220f) : 60f) * dt, ease = 1f - Mathf.Exp(-(engage ? Bot.BySkill(5f, 11f) : 3f) * dt);
        input.Look = new Vector2(Mathf.Clamp(yawErr * ease, -turn, turn), Mathf.Clamp(pitchErr * ease, -turn, turn)) / me.LookScale;

        if (engage)
        {
            // Draw, settle on the spot, let go. Until the next arrow is on the string, keep low.
            float off = Mathf.Sqrt(yawErr * yawErr + pitchErr * pitchErr);
            botSettle = me.Draw >= 1f && off < 0.7f ? botSettle + dt : 0f;
            input.Fire = me.Ready && !(botSettle > Bot.BySkill(0.9f, 0.3f) && off < 0.4f && botLost <= 0f);
            input.Crouch = dodge || botDucks && !me.Ready;
            if (me.Ready || botPath.Count == 0) return input; // stand still while lining up the shot
        }
        else if (me.Draw > 0f) input.Fire = input.Aim = true; // lost them: lower the bow rather than waste the arrow

        BotWalk(me, ref input);
        return input;
    }

    void BotSpot(Vector3 at, ArcherySquire squire)
    {
        botFooledBy = squire;
        botAimPoint = at;
        botSeen = 0f;
        NewMiss();
    }

    void NewMiss()
    {
        var off = Random.insideUnitCircle * Bot.BySkill(2.1f, 0.85f);
        botMiss = new Vector3(0, off.y * 0.8f, off.x); // the castles face each other along X
        botSettle = 0f;
        botDucks = Random.value < 0.6f;
    }

    /// <summary>Nothing solid in the way, other than whoever we're looking at.</summary>
    static bool CanSee(Archer me, Vector3 target)
    {
        var d = target - me.Eye;
        if (!Physics.Raycast(me.Eye, d, out var hit, d.magnitude, ArcheryArrow.Mask)) return true;
        return hit.collider.GetComponent<Archer>() == me.Rival || hit.collider.GetComponent<ArcherySquire>() != null && (hit.point - target).magnitude < 0.8f;
    }

    void BotRelocate(Archer me)
    {
        var fort = forts[me.Index];
        var from = fort.Graph.Nearest(me.LocalFeet);
        var to = fort.Spots[Random.Range(0, fort.Spots.Count)];
        if (to.Floor == 0) to = fort.Spots[Random.Range(0, fort.Spots.Count)]; // rather up on the walls than down in the yard
        // Running low: go and fetch an arrow, if one is lying about.
        ArcheryArrow fetch = null;
        if (me.Arrows < 6 || Random.value < 0.25f)
            foreach (var a in spent)
            {
                var at = fort.Local(a.transform.position);
                if (!ArcheryFort.Holds(at)) continue;
                var node = fort.Graph.Nearest(at);
                if (!a.Near(fort.transform.TransformPoint(node.Pos + Vector3.up * 1.2f), 2.4f)) continue; // out of reach
                fetch = a; to = node;
                break;
            }
        botPath.Clear();
        botPath.AddRange(WalkGraph.FindPath(from, to));
        if (fetch == null) return;
        var last = fort.Local(fetch.transform.position);
        botPath.Add(new WalkGraph.Node { Pos = new Vector3(last.x, to.Pos.y, last.z), Floor = to.Floor });
    }

    void BotWalk(Archer me, ref FpsInput input)
    {
        if (botPath.Count == 0) return;
        var here = me.LocalFeet;
        var d = botPath[0].Pos - here;
        float height = d.y; d.y = 0f;
        if (d.magnitude < 0.3f && Mathf.Abs(height) < 1f) { botPath.RemoveAt(0); botStuck = 0f; return; }

        var dir = me.transform.InverseTransformDirection(forts[me.Index].transform.TransformDirection(d.normalized));
        input.Move = new Vector2(dir.x, dir.z) * Mathf.Clamp01(d.magnitude * 3f);

        // Give up on a route that isn't getting anywhere.
        botStuck = (here - botLastPos).magnitude < 0.6f * Time.deltaTime ? botStuck + Time.deltaTime : 0f;
        botLastPos = here;
        if (botStuck > 1f) { botStuck = 0f; BotRelocate(me); }
    }

    // ---------------------------------------------------------------- HUD
    // Per player: health, arrows, hurt flash, hit marker, its kind, hurt direction, its strength, draw 0..1,
    // tired 0..1, field of view, nocked 0..1 (1 = ready), where (0 courtyard, 1 wall, 2 tower), just picked
    // up an arrow, arrows in the air. Then: revealed.
    const int HudStride = 14;
    static readonly string[] Places = { "Courtyard", "Wall", "Tower" };

    public override float[] HudData()
    {
        var d = new float[HudStride * 2 + 1];
        for (int i = 0; i < 2; i++)
        {
            var p = players[i];
            int o = i * HudStride;
            d[o] = p.Health; d[o + 1] = p.Arrows; d[o + 2] = p.HurtFlash; d[o + 3] = p.HitMark; d[o + 4] = p.HitKind;
            d[o + 5] = p.HurtAngle; d[o + 6] = p.HurtMark; d[o + 7] = p.Draw; d[o + 8] = p.Tired; d[o + 9] = p.Fov;
            d[o + 10] = p.NockProgress; d[o + 11] = p.Place; d[o + 12] = p.TakeFlash; d[o + 13] = p.InFlight;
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
            float health = d[o], hurt = d[o + 2], draw = d[o + 7], tired = d[o + 8];
            int arrows = (int)d[o + 1], rivalArrows = (int)d[(1 - i) * HudStride + 1];
            bool flying = d[o + 13] > 0f;
            var c = Make.PlayerColors[i];
            var half = new Rect(view.Value.x * UI.W, 0, view.Value.width * UI.W, h);
            var ctr = new Vector2(half.center.x, h / 2);
            bool right = view.Value.x > 0f; // outer top corner, clear of the scoreboard in split screen
            var corner = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;

            UI.Text(new Rect(right ? half.xMax - 430 : half.x + 30, 22, 400, 44), Make.PlayerName(i).ToUpper(), 28, c, corner, true, 2);
            UI.Text(new Rect(right ? half.xMax - 430 : half.x + 30, 62, 400, 34), Places[(int)d[o + 11]], 22, UI.Muted, corner, false, 1);

            if (health <= 0f || arrows <= 0 && !flying)
            {
                UI.Fill(half, new Color(0.15f, 0f, 0f, 0.6f));
                UI.Text(new Rect(half.x, h / 2 - 210, half.width, 90), health <= 0f ? "ELIMINATED" : "OUT OF ARROWS", 64, UI.Danger, TextAnchor.MiddleCenter, true, 3);
                continue;
            }
            if (hurt > 0f) UI.Vignette(half, new Color(0.85f, 0f, 0f, Mathf.Clamp01(hurt) * 0.9f));
            if (health < 50f) UI.Vignette(half, new Color(0.6f, 0f, 0f, 0.25f + 0.2f * UI.Pulse(5)));

            DrawSight(ctr, h, draw, tired, d[o + 9]);
            UI.HitMarker(ctr, d[o + 3], d[o + 4]);
            UI.HurtArc(ctr, d[o + 5], d[o + 6]);
            if (d[o + 10] < 1f && arrows > 0) UI.Bar(new Rect(ctr.x - 60, ctr.y + 60, 120, 12), d[o + 10], Color.white);

            if (d[HudStride * 2] > 0f) UI.Text(new Rect(half.x, 170, half.width, 40), "POSITIONS REVEALED", 28, Color.Lerp(UI.Danger, Color.white, UI.Pulse(6) * 0.6f), TextAnchor.MiddleCenter, true, 2);
            if (d[o + 12] > 0f) UI.Text(new Rect(half.x, h - 320, half.width, 44), "+1 ARROW", 30, UI.Alpha(UI.Accent, Mathf.Clamp01(d[o + 12] * 2f)), TextAnchor.MiddleCenter, true, 2);
            string warning = arrows == 1 ? "LAST ARROW  ·  miss and you lose" : arrows == 0 ? "That was your last arrow..." : null;
            if (warning != null) UI.Text(new Rect(half.x, h - 270, half.width, 44), warning, 28, Color.Lerp(UI.Danger, Color.white, UI.Pulse(8) * 0.6f), TextAnchor.MiddleCenter, true, 2);

            var hp = new Rect(half.x + 30, h - 130, 340, 90);
            UI.Panel(hp, UI.Dark);
            UI.Text(new Rect(hp.x + 22, hp.y + 8, 200, 30), "HEALTH", 18, UI.Muted, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(hp.xMax - 130, hp.y + 4, 110, 40), Mathf.CeilToInt(health).ToString(), 30, health < 50f ? UI.Danger : Color.white, TextAnchor.MiddleRight, true, 0);
            UI.Bar(new Rect(hp.x + 20, hp.y + 46, hp.width - 40, 28), health / 100f, health < 50f ? UI.Danger : c);

            var ap = new Rect(half.xMax - 390, h - 130, 360, 90);
            UI.Panel(ap, UI.Dark);
            UI.Text(new Rect(ap.x + 22, ap.y + 8, 120, 30), "ARROWS", 18, UI.Muted, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(ap.xMax - 220, ap.y + 8, 198, 30), $"rival has {rivalArrows}", 18, Make.PlayerColors[1 - i], TextAnchor.MiddleRight, true, 0);
            for (int k = 0; k < Archer.MaxArrows; k++)
            {
                var ink = k < arrows ? arrows <= 3 ? UI.Danger : UI.Accent : new Color(1, 1, 1, 0.12f);
                float x = ap.x + 22 + k * 21.5f;
                UI.Fill(new Rect(x + 4, ap.y + 46, 3, 32), ink); // shaft
                UI.Fill(new Rect(x + 1, ap.y + 42, 9, 8), ink);  // head
                UI.Fill(new Rect(x + 1, ap.y + 68, 9, 10), ink); // feathers
            }
        }
        if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3, 0, 6, h), new Color(0.02f, 0.02f, 0.03f, 1f));
    }

    /// <summary>
    /// Crosshair: a dot where the bow points, a ring that fills as it is drawn, and at full draw a gold dot
    /// where the arrow comes down at the rival's wall, with ticks for a little nearer and farther.
    /// </summary>
    static void DrawSight(Vector2 ctr, float h, float draw, float tired, float fov)
    {
        UI.Circle(ctr, 3f, new Color(1, 1, 1, 0.8f));
        if (draw <= 0f) return;
        const int dots = 32;
        for (int k = 0; k < dots; k++)
        {
            float a = k * 2f * Mathf.PI / dots;
            bool on = k < draw * dots;
            UI.Circle(ctr + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 34f, on ? 2.6f : 1.6f, on ? Color.Lerp(draw >= 1f ? UI.Accent : Color.white, UI.Danger, tired) : new Color(1, 1, 1, 0.25f));
        }
        if (draw < 1f) return;
        float scale = h / 2f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
        float DropAt(float range) => 0.5f * Archer.ArrowGravity * range / (Archer.ArrowSpeed * Archer.ArrowSpeed) * scale;
        const float usual = Gap + 3f; // wall walk to wall walk
        foreach (float range in new[] { usual - 12f, usual + 12f }) UI.Fill(new Rect(ctr.x - 9f, ctr.y + DropAt(range) - 1f, 18f, 2f), new Color(1, 1, 1, 0.6f));
        var pin = ctr + Vector2.up * DropAt(usual);
        UI.Circle(pin, 5f, new Color(0, 0, 0, 0.6f));
        UI.Circle(pin, 3.6f, UI.Accent);
    }
}

/// <summary>
/// First-person archer: walks, crouches, draws a longbow and looses one arrow at a time.
/// Input comes from Controls.Fps (mouse/keyboard, gamepad, bot, or the online joiner).
/// </summary>
public class Archer : MonoBehaviour
{
    public const int Quiver = 12, MaxArrows = 15;
    /// <summary>At full draw.</summary>
    public const float ArrowSpeed = 60f;
    public const float ArrowGravity = 14f;
    const float WalkSpeed = 5.4f, CrouchSpeed = 2.4f, DrawnSpeed = 2f, Accel = 60f, AirAccel = 14f, Gravity = 22f, JumpSpeed = 6.8f, MaxPitch = 80f;
    const float DrawTime = 0.85f, NockTime = 0.8f, WeakestDraw = 0.3f, SteadyTime = 2.5f, TireTime = 2.5f;
    const float HipFov = 70f, DrawnFov = 38f, StandHeight = 2f, CrouchHeight = 1.2f, EyeBelowTop = 0.28f;

    /// <summary>The moving parts of the model.</summary>
    public class Rig
    {
        public Transform Body, Legs, Upper;
        public ArcheryBow Bow;
        public GameObject Marker;
    }

    public int Index { get; private set; }
    public Archer Rival { get; set; }
    public float Health { get; private set; } = 100f;
    public bool Alive => Health > 0f;
    public int Arrows { get; private set; } = Quiver;
    /// <summary>Arrows this archer has shot that haven't landed yet.</summary>
    public int InFlight { get; set; }
    public bool OutOfArrows => Arrows <= 0 && InFlight <= 0;
    public float HurtFlash { get; private set; }
    public float HurtAngle { get; private set; }
    public float HurtMark { get; private set; }
    public float HitMark { get; private set; }
    /// <summary>What the hit marker shows: 0 body, 1 head, 2 kill.</summary>
    public int HitKind { get; private set; }
    /// <summary>Counts down after picking up an arrow.</summary>
    public float TakeFlash { get; private set; }
    /// <summary>0 = string at rest, 1 = fully drawn.</summary>
    public float Draw { get; private set; }
    /// <summary>Rises from 0 to 1 when the bow is held drawn for too long; the aim gets shaky.</summary>
    public float Tired => Mathf.Clamp01((held - SteadyTime) / TireTime);
    /// <summary>An arrow is on the string.</summary>
    public bool Ready => nock <= 0f && Arrows > 0;
    public float NockProgress => 1f - Mathf.Clamp01(nock / NockTime);
    public float Fov => cam.fieldOfView;
    public float LookScale => view.LookScale;
    public Vector3 Velocity => planar;

    public Vector3 Feet => transform.position + Vector3.down * (StandHeight / 2f);
    public Vector3 LocalFeet => fort.Local(Feet);
    public Vector3 Eye => cam.transform.position;
    public Vector3 Head => Feet + Vector3.up * (cc.height - EyeBelowTop);
    public Vector3 Chest => Feet + Vector3.up * cc.height * 0.6f;
    public Vector3 AimDirection => cam.transform.forward;
    /// <summary>0 = courtyard, 1 = wall, 2 = tower.</summary>
    public int Place { get { float y = LocalFeet.y; return y > ArcheryFort.TowerTop - 0.7f ? 2 : y > ArcheryFort.WallTop - 0.7f ? 1 : 0; } }
    public bool OnStairs { get { float y = LocalFeet.y; return Mathf.Min(Mathf.Abs(y), Mathf.Abs(y - ArcheryFort.WallTop), Mathf.Abs(y - ArcheryFort.TowerTop)) > 0.3f; } }
    public Transform Body => rig.Body;

    ArcheryDuel scenario;
    ArcheryFort fort;
    PlayerView view;
    Camera cam;
    CharacterController cc;
    Rig rig;
    Vector3 planar;
    float pitch, vy, coyote, nock, held, crouch, kick, bob, landDip, unsteady, deathT, swaySeed;
    bool wasGrounded = true, lowered;

    public void Init(ArcheryDuel s, ArcheryFort f, int index, PlayerView v, Rig r)
    {
        scenario = s; fort = f; Index = index; view = v; rig = r;
        cam = v.GetComponent<Camera>();
        cam.fieldOfView = HipFov;
        cc = GetComponent<CharacterController>();
        swaySeed = index * 50f + 3f;
        rig.Marker.SetActive(false);
        rig.Bow.Pose(0f, 1f, true, Vector2.zero, 0f, 0f);
    }

    public void ShowMarker(bool on)
    {
        on &= Alive;
        if (rig.Marker.activeSelf != on) rig.Marker.SetActive(on);
        if (on) rig.Marker.transform.localRotation = Quaternion.Euler(0, Time.time * 120f, 0);
    }

    /// <summary>Put a found arrow in the quiver, if there's room.</summary>
    public bool Take()
    {
        if (!Alive || Arrows >= MaxArrows) return false;
        Arrows++;
        TakeFlash = 1.2f;
        Sfx.Play(Sound.Pickup, 0.35f);
        return true;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        HurtFlash = Mathf.Max(0f, HurtFlash - dt * 1.2f);
        HurtMark = Mathf.Max(0f, HurtMark - dt * 0.8f);
        HitMark -= dt;
        TakeFlash = Mathf.Max(0f, TakeFlash - dt);
        kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-8f * dt));
        landDip = Mathf.Lerp(landDip, 0f, 1f - Mathf.Exp(-9f * dt));

        if (!Alive) { Fall(dt); return; }
        var input = scenario.IsPlaying ? Controls.Fps(Index) : default(FpsInput);

        // Look. Drawing the bow narrows the view and slows the turn to match.
        float zoom = Mathf.SmoothStep(0f, 1f, Draw);
        view.LookScale = Mathf.Lerp(1f, 1.1f * DrawnFov / HipFov, zoom);
        transform.Rotate(0f, input.Look.x * view.LookScale, 0f);
        pitch = Mathf.Clamp(pitch + input.Look.y * view.LookScale, -MaxPitch, MaxPitch);

        Crouch(input.Crouch, dt);
        Move(input, dt);

        // Hold to draw, let go to loose. Lowering the bow (or the end of the round) keeps the arrow.
        nock -= dt;
        if (input.Aim || !scenario.IsPlaying) lowered = true;
        else if (!input.Fire) lowered = false;
        bool loose = false;
        if (input.Fire && !lowered && Ready)
        {
            if (Draw <= 0f) Sfx.Play(Sound.BowDraw, 0.3f);
            Draw = Mathf.Min(1f, Draw + dt / DrawTime);
            held = Draw >= 1f ? held + dt : 0f;
        }
        else if (Draw > 0f)
        {
            loose = !lowered && Draw >= WeakestDraw;
            if (!loose) Draw = Mathf.Max(0f, Draw - dt / 0.25f);
            held = 0f;
        }

        // Aim: steadier when still, steadiest when crouched, shaky when the arms get tired.
        unsteady = Mathf.Lerp(unsteady, planar.magnitude > 0.3f || !wasGrounded ? 1.6f : Mathf.Lerp(0.45f, 0.15f, crouch) + Tired * 2.2f, 1f - Mathf.Exp(-4f * dt));
        float t = Time.time * (0.55f + Tired * 0.8f);
        var sway = new Vector2(Mathf.PerlinNoise(swaySeed, t) - 0.5f, Mathf.PerlinNoise(swaySeed + 9f, t) - 0.5f) * 2f * unsteady * Draw;

        // Camera first, so an arrow leaves exactly where the crosshair is this frame.
        float speed01 = wasGrounded ? Mathf.Clamp01(planar.magnitude / WalkSpeed) : 0f;
        bob += dt * 10f * speed01;
        cam.fieldOfView = Mathf.Lerp(HipFov, DrawnFov, zoom);
        cam.transform.localPosition = new Vector3(0, EyeHeight + Mathf.Sin(bob) * 0.04f * speed01 * (1f - Draw) - landDip, 0);
        cam.transform.localRotation = Quaternion.Euler(-(pitch + kick + sway.y), sway.x, 0);
        if (loose) Loose();
        rig.Bow.Pose(Draw, NockProgress, Arrows > 0, input.Look, bob, speed01);
    }

    /// <summary>Above the middle of the standing capsule, which is where this object's origin is.</summary>
    float EyeHeight => cc.height - EyeBelowTop - StandHeight / 2f;

    void Crouch(bool want, float dt)
    {
        // Don't stand up into something.
        if (!want && crouch > 0f && Physics.Raycast(Feet + Vector3.up * (cc.height - 0.1f), Vector3.up, StandHeight - cc.height + 0.15f, ArcheryArrow.Mask)) want = true;
        crouch = Mathf.MoveTowards(crouch, want ? 1f : 0f, dt / 0.16f);
        cc.height = Mathf.Lerp(StandHeight, CrouchHeight, crouch);
        cc.center = new Vector3(0, (cc.height - StandHeight) / 2f, 0); // feet stay put
        rig.Upper.localPosition = Vector3.down * (StandHeight - CrouchHeight) * crouch;
        rig.Legs.localScale = new Vector3(1f + crouch * 0.3f, 1f - crouch * 0.6f, 1f + crouch * 0.3f);
    }

    void Move(FpsInput input, float dt)
    {
        bool grounded = cc.isGrounded;
        var wish = transform.right * input.Move.x + transform.forward * input.Move.y;
        float speed = Mathf.Lerp(Mathf.Lerp(WalkSpeed, CrouchSpeed, crouch), DrawnSpeed, Draw);
        planar = Vector3.MoveTowards(planar, Vector3.ClampMagnitude(wish, 1f) * speed, (grounded ? Accel : AirAccel) * dt);
        coyote = grounded ? 0.12f : coyote - dt;
        if (input.Jump && coyote > 0f && crouch < 0.5f)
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

    void Loose()
    {
        float power = Draw, speed = ArrowSpeed * Mathf.Lerp(0.4f, 1f, power);
        var dir = AimDirection;
        if (power >= 1f) dir = scenario.AimAssist(this, Eye, dir, speed);
        else // a half-drawn arrow wobbles off
        {
            var off = Random.insideUnitCircle * (1f - power) * 2.5f;
            dir = cam.transform.rotation * Quaternion.Euler(off.x, off.y, 0) * Vector3.forward;
        }
        ArcheryArrow.Loose(scenario, this, Eye, rig.Bow.ArrowTip, dir * speed, Mathf.Lerp(0.5f, 1f, power));
        Arrows--;
        Draw = 0f;
        nock = NockTime;
        kick = 0.8f;
        rig.Bow.Twang();
        Sfx.Play(Sound.BowShot, 0.4f + 0.4f * power);
        Fx.Shake(cam, 0.15f);
    }

    /// <summary>One of our arrows reached the rival.</summary>
    public void Scored(bool head)
    {
        HitMark = Rival.Alive ? 0.35f : 0.6f;
        HitKind = !Rival.Alive ? 2 : head ? 1 : 0;
    }

    /// <summary>Hit by the rival's arrow; force is 1 at full draw. Returns whether it was a head shot.</summary>
    public bool Shot(Vector3 at, Vector3 dir, Vector3 from, float force)
    {
        float height = at.y - Feet.y;
        bool head = height > cc.height - 0.5f, legs = !head && crouch < 0.5f && height < 0.8f;
        Health = Mathf.Max(0f, Health - (head ? 200f : legs ? 25f : 40f) * force);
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
            Draw = 0f;
            cam.fieldOfView = HipFov;
            view.LookScale = 1f;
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
        rig.Bow.transform.localScale = Vector3.zero;
    }
}

/// <summary>The longbow held in view (and what the rival sees us carrying): limbs that bend, a string and an arrow.</summary>
public class ArcheryBow : MonoBehaviour
{
    const float LimbPart = 0.34f, RestString = -0.17f, DrawLength = 0.4f;

    readonly Transform[] limbs = new Transform[2], ends = new Transform[2], tips = new Transform[2], strings = new Transform[2];
    Transform arrow, pullHand;
    float twang;

    /// <summary>Where the arrowhead is, in the world.</summary>
    public Vector3 ArrowTip => arrow.TransformPoint(Vector3.forward * ArcheryArrow.Length);

    public void Build(Color c)
    {
        var wood = new Color(0.5f, 0.3f, 0.14f);
        var glove = new Color(0.3f, 0.2f, 0.13f);
        GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 size, Color color, float gloss = 0.25f) =>
            Make.NoShadow(Make.Look(Make.Prim(type, parent, pos, size, color, "Part", false), gloss));

        Part(PrimitiveType.Cube, transform, Vector3.zero, new Vector3(0.04f, 0.2f, 0.05f), Make.Shade(c, 0.6f), 0.1f);
        for (int i = 0; i < 2; i++)
        {
            float up = i == 0 ? 1f : -1f;
            limbs[i] = ArcheryDuel.Pivot(transform, new Vector3(0, up * 0.09f, 0), "Limb");
            Part(PrimitiveType.Cube, limbs[i], new Vector3(0, up * LimbPart / 2f, 0), new Vector3(0.036f, LimbPart, 0.034f), wood);
            ends[i] = ArcheryDuel.Pivot(limbs[i], new Vector3(0, up * LimbPart, 0), "LimbEnd");
            Part(PrimitiveType.Cube, ends[i], new Vector3(0, up * LimbPart / 2f, 0), new Vector3(0.026f, LimbPart, 0.024f), Make.Shade(wood, 1.15f));
            Part(PrimitiveType.Cube, ends[i], new Vector3(0, up * LimbPart, 0), new Vector3(0.034f, 0.05f, 0.034f), c);
            tips[i] = ArcheryDuel.Pivot(ends[i], new Vector3(0, up * LimbPart, 0), "Tip");
            strings[i] = Part(PrimitiveType.Cube, transform, Vector3.zero, Vector3.one, new Color(0.92f, 0.88f, 0.78f), 0f).transform;
        }
        // The hand on the grip, its sleeve, and the hand on the string.
        Part(PrimitiveType.Sphere, transform, new Vector3(0, -0.03f, -0.01f), new Vector3(0.1f, 0.13f, 0.12f), glove, 0.1f);
        Part(PrimitiveType.Cube, transform, new Vector3(-0.07f, -0.15f, -0.13f), new Vector3(0.075f, 0.075f, 0.3f), Make.Shade(c, 0.55f), 0.05f).transform.localRotation = Quaternion.Euler(-48f, 24f, 0);
        pullHand = ArcheryDuel.Pivot(transform, Vector3.zero, "PullHand");
        Part(PrimitiveType.Sphere, pullHand, new Vector3(0.02f, -0.01f, -0.02f), new Vector3(0.08f, 0.1f, 0.09f), glove, 0.1f);
        arrow = ArcheryDuel.Pivot(transform, Vector3.zero, "Arrow");
        ArcheryArrow.Dress(arrow, c);
        foreach (var r in GetComponentsInChildren<Renderer>()) r.gameObject.layer = Make.HeldLayer;
    }

    /// <summary>The string snaps back and shivers.</summary>
    public void Twang() => twang = 1f;

    /// <summary>nocked: 0..1 while the next arrow is brought to the string.</summary>
    public void Pose(float draw, float nocked, bool hasArrow, Vector2 look, float bob, float speed01)
    {
        twang = Mathf.Lerp(twang, 0f, 1f - Mathf.Exp(-7f * Time.deltaTime));
        float shiver = Mathf.Sin(Time.time * 110f) * twang, e = Mathf.SmoothStep(0f, 1f, draw);

        // Low and tilted when idle; drawn, it comes up to the left of the crosshair so the target stays in view.
        // It shrinks as the view zooms in, or it would fill the screen.
        var idle = new Vector3(0.02f, -0.31f, 0.7f) + new Vector3(Mathf.Cos(bob * 0.5f) * 0.012f * speed01 - look.x * 0.001f, Mathf.Sin(bob) * 0.012f * speed01 - look.y * 0.001f, 0);
        transform.localPosition = Vector3.Lerp(idle, new Vector3(-0.1f, -0.085f, 0.78f), e) + Vector3.forward * twang * 0.03f;
        transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 0.5f, e);
        transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-58f, -14f, e));

        for (int i = 0; i < 2; i++)
        {
            float bend = (9f + draw * 13f + shiver * 1.5f) * (i == 0 ? -1f : 1f);
            limbs[i].localRotation = ends[i].localRotation = Quaternion.Euler(bend, 0, 0);
        }

        // An arrow on the string moves with it; a new one slides in from below.
        float reach = 1f - Mathf.Clamp01(nocked);
        var nock = new Vector3(0, 0.03f, RestString - DrawLength * draw + shiver * 0.02f);
        for (int i = 0; i < 2; i++)
        {
            var tip = transform.InverseTransformPoint(tips[i].position);
            strings[i].localPosition = (tip + nock) / 2f;
            strings[i].localRotation = Quaternion.LookRotation(nock - tip);
            strings[i].localScale = new Vector3(0.007f, 0.007f, (nock - tip).magnitude);
        }
        bool show = hasArrow && nocked > 0.35f;
        if (arrow.gameObject.activeSelf != show) arrow.gameObject.SetActive(show);
        arrow.localPosition = nock + new Vector3(0.03f, 0, 0) + new Vector3(0.1f, -0.3f, -0.1f) * reach;
        pullHand.localPosition = nock + new Vector3(0.05f, -0.02f, -0.02f) + new Vector3(0.14f, -0.34f, -0.1f) * Mathf.Max(reach, 1f - Mathf.Clamp01(draw * 6f));
    }
}

/// <summary>An arrow: flies in an arc, then sticks in whatever it hits.</summary>
public class ArcheryArrow : MonoBehaviour
{
    public const float Length = 0.78f;
    /// <summary>What stops an arrow or a glance: everything but the invisible walls.</summary>
    public const int Mask = Physics.DefaultRaycastLayers;
    const float TakeDelay = 0.5f;

    ArcheryDuel scenario;
    Archer owner;
    Transform model;
    Vector3 velocity, start, offset;
    float force, flown, stuck = -1f;

    /// <summary>The origin is at the nock; the head is Length further along +Z.</summary>
    public static void Dress(Transform arrow, Color c)
    {
        void Part(Vector3 pos, Vector3 size, Color color, float roll = 0f, float gloss = 0.1f, float shine = 0f) =>
            Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Cube, arrow, pos, size, color, "Part", false), gloss, shine)).transform.localRotation = Quaternion.Euler(0, 0, roll);
        Part(new Vector3(0, 0, Length * 0.48f), new Vector3(0.014f, 0.014f, Length * 0.96f), new Color(0.8f, 0.66f, 0.44f));
        Part(new Vector3(0, 0, Length - 0.03f), new Vector3(0.034f, 0.012f, 0.07f), new Color(0.6f, 0.62f, 0.66f), 0f, 0.6f, 0.7f);
        for (int i = 0; i < 2; i++) Part(new Vector3(0, 0, 0.09f), new Vector3(0.07f, 0.006f, 0.13f), Color.Lerp(c, Color.white, 0.25f), 45f + i * 90f);
    }

    /// <summary>`from` is where it really starts (the eye, so it goes where the crosshair points); `tip` where it's seen to leave the bow.</summary>
    public static void Loose(ArcheryDuel scenario, Archer owner, Vector3 from, Vector3 tip, Vector3 velocity, float force)
    {
        var arrow = new GameObject("Arrow").AddComponent<ArcheryArrow>();
        arrow.transform.SetParent(scenario.transform, false);
        arrow.scenario = scenario;
        arrow.owner = owner;
        arrow.velocity = velocity;
        arrow.force = force;
        arrow.start = from;
        arrow.transform.SetPositionAndRotation(from, Quaternion.LookRotation(velocity));
        arrow.offset = arrow.transform.InverseTransformPoint(tip);
        arrow.model = ArcheryDuel.Pivot(arrow.transform, arrow.offset, "Model");
        Dress(ArcheryDuel.Pivot(arrow.model, Vector3.back * Length, "Shaft"), Make.PlayerColors[owner.Index]);
        arrow.model.localScale = Vector3.one * 1.3f; // a little big, to be seen across the field
        owner.InFlight++;
    }

    /// <summary>Within reach of someone whose chest is at `chest`.</summary>
    public bool Near(Vector3 chest, float reach = 1.5f) => Time.time - stuck > TakeDelay && (transform.position - chest).sqrMagnitude < reach * reach;

    /// <summary>Catches the eye of whoever can pick it up.</summary>
    public void Glint()
    {
        Make.Glow(PrimitiveType.Sphere, transform, Vector3.back * 0.4f, Vector3.one * 0.4f, new Color(1f, 0.85f, 0.35f, 0.22f), "Glint");
        Make.Glow(PrimitiveType.Sphere, transform, Vector3.back * 0.4f, Vector3.one * 0.12f, new Color(1f, 0.9f, 0.5f, 0.9f), "Glint");
    }

    void Update()
    {
        if (stuck >= 0f) return;
        float dt = Time.deltaTime;
        flown += dt;
        var step = velocity * dt + Vector3.down * (0.5f * Archer.ArrowGravity * dt * dt);
        var from = transform.position;
        velocity += Vector3.down * Archer.ArrowGravity * dt;
        if (Physics.Raycast(from, step, out var hit, step.magnitude, Mask)) { Strike(hit); return; }
        if (flown > 6f) { owner.InFlight--; Destroy(gameObject); return; } // over the hills
        transform.SetPositionAndRotation(from + step, Quaternion.LookRotation(velocity));
        model.localPosition = offset * Mathf.Clamp01(1f - flown / 0.2f);
        Fx.Tracer(scenario.transform, from, from + step, new Color(1f, 1f, 0.95f, 0.35f), 0.035f, 0.35f);
    }

    void Strike(RaycastHit hit)
    {
        stuck = Time.time;
        owner.InFlight--;
        var grille = hit.collider.GetComponentInParent<ArcheryPortcullis>();
        if (grille != null) { grille.Clang(hit.point, hit.normal); Destroy(gameObject); return; } // iron: nothing to stick in
        var dir = velocity.normalized;
        transform.SetPositionAndRotation(hit.point + dir * 0.12f, Quaternion.LookRotation(dir));
        model.localPosition = Vector3.zero;

        // Ride along with whatever it hit. Never under a stretched object: that would skew the arrow.
        var victim = hit.collider.GetComponent<Archer>();
        var squire = hit.collider.GetComponent<ArcherySquire>();
        var carrier = victim != null ? victim.Body : squire != null ? squire.Rig : hit.collider.transform;
        while (carrier.localScale != Vector3.one && carrier.parent != null) carrier = carrier.parent;
        transform.SetParent(carrier, true);

        if (victim != null)
        {
            if (!scenario.IsPlaying) return; // too late to matter
            owner.Scored(victim.Shot(hit.point, dir, start, force));
            scenario.Applaud(!victim.Alive);
            return;
        }
        if (squire != null) { squire.Shot(hit.point, dir); return; }
        Fx.Burst(scenario.transform, hit.point, new Color(0.62f, 0.57f, 0.5f), 8, 3f, 0.09f, 0.6f, 10f, bias: hit.normal);
        Sfx.Play(Sound.ArrowHit, 0.55f);
        scenario.Landed(this);
    }
}
