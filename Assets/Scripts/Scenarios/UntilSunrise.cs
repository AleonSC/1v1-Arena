using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First-person horror. One player is a monster, the other must last two minutes, until the sun comes up and
/// burns it. The graveyard is littered with traps: the survivor gathers them and sets them to hold or slow
/// the monster, which is faster and only needs three hits. The players swap roles every time it's played.
/// The place is built by Graveyard, the two bodies are in NightActors and the traps in NightTrap.
/// </summary>
public class UntilSunrise : Scenario
{
    public override string Title => "Until Sunrise";
    public override string Instructions => (monster < 0 ? "One of you is a MONSTER, the other must SURVIVE" : $"{Who(monster)} the MONSTER. {Who(1 - monster)} the SURVIVOR and must last")
        + " until sunrise, two minutes away. Three hits kill. Traps lie all over the graveyard: the survivor picks them up and sets them to snare and slow the monster. Roles swap next time.";
    public override string ControlsHint => monster < 0 ? "" : $"P1: Mouse look, W A S D move, {(monster == 0 ? "Click claw, Space pounce over traps" : "hold Click to set a trap, C sneak, R flashlight, Space jump")}"
        + $"      P2: Gamepad — or Arrows move, I J K L look, {(monster == 1 ? "Enter claw, R-Shift pounce over traps" : "hold Enter to set a trap, H sneak, U flashlight, R-Shift jump")}";
    public override bool UsesMouse => true;
    public override float TimeLimit => 120f;

    const int TrapSpots = 13, MaxSet = 8;
    const float TrapReturns = 15f, PickupReach = 1.15f, ClawReach = 2.35f, ClawArc = 58f;
    /// <summary>Closer than this, both of them can hear the survivor's heart.</summary>
    const float HeartRange = 15f;

    static int lastMonster = -1; // so the roles swap every time
    int monster = -1;            // which player it is; the online joiner's copy learns it from the HUD data

    Graveyard yard;
    Survivor prey;
    NightMonster hunter;
    readonly List<NightTrap> traps = new List<NightTrap>();
    readonly List<float> refills = new List<float>();
    float heartWait, heartBeat, sprungNote, howlIn = 0.4f;
    bool ended;

    static string Who(int p) => Bot.Active ? (p == 0 ? "You are" : "The bot is") : $"Player {p + 1} is";

    /// <summary>0 at the start of the round, 1 when time is up.</summary>
    public float Night => IsPlaying || HasResult ? Progress : 0f;
    float Dawn => Mathf.InverseLerp(0.6f, 1f, Night);

    public override void BuildWorld()
    {
        monster = lastMonster < 0 ? Random.Range(0, 2) : 1 - lastMonster;
        lastMonster = monster;

        yard = new GameObject("Graveyard").AddComponent<Graveyard>();
        yard.transform.SetParent(transform, false);
        yard.Build();

        // Opposite corners.
        float corner = Random.Range(0, 4) * 90f + 45f;
        prey = Spawn<Survivor>(1 - monster, corner);
        prey.Init(this, 1 - monster);
        hunter = Spawn<NightMonster>(monster, corner + 180f);
        hunter.Init(this, monster);

        for (int i = 0; i < Prints; i++) prints.Add(NewPrint());
        foreach (var at in yard.Scatter(TrapSpots)) DropLoose(at);
    }

    T Spawn<T>(int player, float angle) where T : NightActor
    {
        var go = new GameObject(Make.PlayerName(player));
        go.transform.SetParent(transform, false);
        var dir = Quaternion.Euler(0, angle, 0) * Vector3.forward;
        go.transform.localPosition = dir * 16.6f * 1.4142f + Vector3.up * 1.02f;
        go.transform.localRotation = Quaternion.LookRotation(-dir);
        return go.AddComponent<T>();
    }

    // ---------------------------------------------------------------- traps

    void DropLoose(Vector3 at) =>
        traps.Add(NightTrap.Create(this, at, Random.value < 0.6f ? NightTrap.Kind.Bear : NightTrap.Kind.Tar, NightTrap.Stage.Loose, prey.Index));

    /// <summary>Traps can't be stacked on top of each other.</summary>
    public bool RoomForTrap(Vector3 at, NightTrap.Kind kind)
    {
        float reach = kind == NightTrap.Kind.Bear ? NightTrap.BearReach : NightTrap.TarRadius;
        foreach (var t in traps)
            if (t != null && t.State == NightTrap.Stage.Set && Flat(t.transform.position - at).magnitude < (t.Type == kind ? t.Reach + reach : 1.2f)) return false;
        return true;
    }

    public void PlaceTrap(NightTrap.Kind kind, Vector3 at)
    {
        int set = 0;
        NightTrap oldest = null;
        foreach (var t in traps)
            if (t != null && t.State == NightTrap.Stage.Set) { set++; if (oldest == null) oldest = t; }
        if (set >= MaxSet) { traps.Remove(oldest); oldest.Break(); }

        var trap = NightTrap.Create(this, at, kind, NightTrap.Stage.Set, prey.Index);
        trap.Noticed = Random.value < Bot.BySkill(0.05f, 0.45f);
        traps.Add(trap);
        Sfx.Play(kind == NightTrap.Kind.Bear ? Sound.Reload : Sound.Splash, 0.5f, kind == NightTrap.Kind.Bear ? 0.8f : 0.6f);
    }

    void TickTraps()
    {
        traps.RemoveAll(t => t == null);
        for (int i = traps.Count - 1; i >= 0; i--)
        {
            var t = traps[i];
            if (t.State == NightTrap.Stage.Loose)
            {
                if (Flat(prey.Feet - t.transform.position).magnitude > PickupReach || !prey.Take(t.Type)) continue;
                Sfx.Play(Sound.Pickup, 0.45f, 0.8f);
                traps.RemoveAt(i);
                Destroy(t.gameObject);
                refills.Add(TrapReturns);
            }
            else if (t.State == NightTrap.Stage.Set && Flat(hunter.Feet - t.transform.position).magnitude < t.Reach)
            {
                if (t.Type == NightTrap.Kind.Bear)
                {
                    if (!hunter.Snareable) continue;
                    t.Trigger();
                    hunter.Snare(t);
                    sprungNote = 2f;
                }
                else if (hunter.OnGround)
                {
                    if (t.Trigger()) sprungNote = 2f;
                    hunter.Tar();
                }
            }
        }

        // The graveyard never runs out: another trap turns up somewhere out of the way.
        for (int i = refills.Count - 1; i >= 0; i--)
        {
            refills[i] -= Time.deltaTime;
            if (refills[i] > 0f) continue;
            refills.RemoveAt(i);
            var best = yard.RandomSpot();
            float bestGap = -1f;
            for (int k = 0; k < 12; k++)
            {
                var p = yard.RandomSpot();
                float gap = Flat(prey.Feet - p).magnitude;
                foreach (var t in traps) gap = Mathf.Min(gap, Flat(t.transform.position - p).magnitude);
                if (gap > bestGap) { bestGap = gap; best = p; }
            }
            DropLoose(best);
        }
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    // ---------------------------------------------------------------- tracks

    // Glowing footprints that only the monster sees. Sneaking leaves none.
    const int Prints = 36;
    const float PrintLife = 7f;
    static readonly Color PrintColor = new Color(1f, 0.32f, 0.16f);

    class Print
    {
        public GameObject Go;
        public Material Mat;
        public Vector3 At;
        public float Left;
    }

    readonly List<Print> prints = new List<Print>();
    int nextPrint;

    Print NewPrint()
    {
        var go = Make.Glow(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(0.17f, 0.004f, 0.36f), PrintColor, "Footprint");
        go.layer = Make.PrivateLayer(monster);
        go.SetActive(false);
        return new Print { Go = go, Mat = go.GetComponent<Renderer>().material };
    }

    public void Track(Vector3 at, Vector3 heading)
    {
        var p = prints[nextPrint];
        nextPrint = (nextPrint + 1) % Prints;
        p.At = new Vector3(at.x, 0.03f, at.z);
        p.Left = PrintLife;
        p.Go.transform.SetPositionAndRotation(p.At, Quaternion.LookRotation(Flat(heading)));
        Mirror.Renew(p.Go); // online: a new footprint, not the old one sliding across the yard
        p.Go.SetActive(true);
    }

    void FadePrints(float dt)
    {
        foreach (var p in prints)
        {
            if (p.Left <= 0f) continue;
            p.Left -= dt;
            if (p.Left <= 0f) p.Go.SetActive(false);
            else p.Mat.color = UI.Alpha(PrintColor, 0.75f * Mathf.Clamp01(p.Left / PrintLife));
        }
    }

    // ---------------------------------------------------------------- round logic

    /// <summary>The monster's claws come down: on the survivor if they're in reach, else on a trap in front of it.</summary>
    public bool Claw()
    {
        var to = Flat(prey.Feet - hunter.Feet);
        if (IsPlaying && to.magnitude < ClawReach && Mathf.Abs(hunter.AngleTo(prey.Feet)) < ClawArc && Graveyard.Sight(hunter.Feet + Vector3.up * 1.3f, prey.Feet + Vector3.up * 1.3f)
            && prey.Hurt(hunter.transform.position)) return true;

        foreach (var t in traps)
        {
            if (t == null || t.State != NightTrap.Stage.Set || t.Type != NightTrap.Kind.Bear) continue;
            if (Flat(t.transform.position - hunter.Feet).magnitude > 2.6f || Mathf.Abs(hunter.AngleTo(t.transform.position)) > 50f) continue;
            traps.Remove(t);
            t.Break();
            break;
        }
        return false;
    }

    protected override void Update()
    {
        base.Update();
        if (yard == null) return; // the online joiner's copy only draws the HUD
        float dt = Time.deltaTime;
        heartBeat = Mathf.Max(0f, heartBeat - dt * 2.2f);
        sprungNote -= dt;
        FadePrints(dt);
        if (Dawn > 0f)
        {
            yard.SetDawn(Dawn);
            prey.SetBackground(Graveyard.Horizon(Dawn));
            hunter.SetBackground(Graveyard.Horizon(Dawn));
        }
        if (HasResult && !ended)
        {
            ended = true;
            if (Result == prey.Index) hunter.Burn();
            else Sfx.Play(Sound.Howl, 0.8f, 0.85f);
        }
    }

    protected override void Tick()
    {
        float dt = Time.deltaTime;
        if (howlIn > 0f && (howlIn -= dt) <= 0f) Sfx.Play(Sound.Howl, 0.7f);
        TickTraps();

        // The nearer the monster, the harder the survivor's heart pounds. The monster hears it too.
        float near = Closeness;
        heartWait -= dt;
        if (near > 0f && heartWait <= 0f)
        {
            heartWait = Mathf.Lerp(1.15f, 0.42f, near);
            heartBeat = 1f;
            Sfx.Play(Sound.Heart, Mathf.Lerp(0.35f, 1f, near));
        }
        if (!prey.Alive) DeclareWinner(monster);
    }

    /// <summary>0 = out of earshot, 1 = on top of the survivor.</summary>
    float Closeness => 1f - Mathf.Clamp01((Flat(prey.Feet - hunter.Feet).magnitude - 2f) / (HeartRange - 2f));

    /// <summary>The sun is up.</summary>
    protected override int DecideOnTimeout() => prey.Index;

    // ---------------------------------------------------------------- Bot

    readonly float[] fromThreat = new float[Graveyard.Cells], fromMe = new float[Graveyard.Cells], toGoal = new float[Graveyard.Cells], avoid = new float[Graveyard.Cells];
    Vector3 botGoal, botThreat, botWaypoint, botLastPos;
    float botThink, botPath, botLook, botStuck, botSidestep, botSide, botLay, botLayPause, botReact, botUnseen = 99f;
    int botHeld;
    bool botReady, botHide, botSeesPrey;

    public override FpsInput BotFps(int p)
    {
        if (!botReady) { botReady = true; botGoal = botThreat = p == monster ? yard.RandomSpot() : hunter.Feet; }
        botThink -= Time.deltaTime; botPath -= Time.deltaTime; botLook -= Time.deltaTime;
        return p == monster ? BotHunt() : BotSurvive();
    }

    /// <summary>Turn toward a point and walk toward another, like a player with a mouse.</summary>
    FpsInput BotSteer(NightActor me, Vector3 lookAt, Vector3 walkTo, float turnSpeed, float pace)
    {
        float dt = Time.deltaTime;
        var input = new FpsInput();
        float turn = turnSpeed * dt, yaw = me.AngleTo(lookAt);
        input.Look = new Vector2(Mathf.Clamp(yaw * (1f - Mathf.Exp(-12f * dt)), -turn, turn), 0f);

        var way = Flat(walkTo - me.Feet);
        if (way.magnitude > 0.25f)
        {
            // Snagged on something: slip sideways for a moment.
            botStuck = Flat(me.Feet - botLastPos).magnitude < 0.8f * dt ? botStuck + dt : 0f;
            if (botStuck > 0.6f) { botStuck = 0f; botSidestep = 0.35f; botSide = Random.value < 0.5f ? -1f : 1f; }
            var dir = way.normalized;
            if ((botSidestep -= dt) > 0f) dir = (dir * 0.3f + Vector3.Cross(Vector3.up, dir) * botSide).normalized;
            var local = me.transform.InverseTransformDirection(dir);
            input.Move = new Vector2(local.x, local.z) * pace;
        }
        botLastPos = me.Feet;
        return input;
    }

    // ---- as the monster

    FpsInput BotHunt()
    {
        float dt = Time.deltaTime;
        var here = hunter.Feet;
        var to = Flat(prey.Feet - here);
        float dist = to.magnitude;

        // Eyes ahead, ears all round.
        if (botLook <= 0f)
        {
            botLook = Bot.BySkill(0.4f, 0.12f);
            bool sees = dist < (prey.Sneaking ? 11f : 26f) && (dist < 5f || Mathf.Abs(hunter.AngleTo(prey.Feet)) < 65f) && Graveyard.Sight(hunter.Eye, prey.Eye);
            bool hears = prey.Running && dist < Bot.BySkill(5f, 9f);
            if (sees || hears) { botGoal = prey.Feet; botUnseen = 0f; }
            else if (FreshTrack(here, out var track)) { botGoal = track; botUnseen = Mathf.Max(botUnseen, 0.5f); }
            if (sees != botSeesPrey) { botSeesPrey = sees; botReact = 0f; }
        }
        botUnseen += dt;
        if (Flat(botGoal - here).magnitude < 1.4f && !botSeesPrey) // nobody here: search, vaguely in the right direction
        {
            botGoal = yard.RandomSpot();
            for (int i = 0; i < Mathf.RoundToInt(Bot.BySkill(0f, 4f)); i++)
            {
                var other = yard.RandomSpot();
                if (Flat(other - prey.Feet).magnitude < Flat(botGoal - prey.Feet).magnitude) botGoal = other;
            }
        }

        if (botPath <= 0f)
        {
            botPath = 0.2f;
            System.Array.Clear(avoid, 0, avoid.Length);
            foreach (var t in traps)
                if (t != null && t.State == NightTrap.Stage.Set && t.Noticed) yard.AddCost(avoid, t.transform.position, t.Reach + 0.4f, 6f);
            yard.Measure(botGoal, toGoal, avoid);
            botWaypoint = yard.Downhill(toGoal, here, null, avoid);
        }
        bool close = dist < 3.5f && botSeesPrey;
        var aim = close ? prey.Feet : botWaypoint;
        var input = BotSteer(hunter, aim, aim, Bot.BySkill(170f, 420f), Bot.BySkill(0.86f, 1f));

        botReact = botSeesPrey ? botReact + dt : 0f;
        float off = Mathf.Abs(hunter.AngleTo(prey.Feet));
        input.Fire = botSeesPrey && dist < ClawReach - 0.25f && off < 35f && botReact > Bot.BySkill(0.5f, 0.1f);
        input.Jump = botSeesPrey && hunter.CanPounce && dist > 4f && dist < 8.5f && off < 9f && yard.Clear(here, prey.Feet) && Random.value < dt * Bot.BySkill(0.5f, 5f);
        return input;
    }

    /// <summary>The newest footprint close by.</summary>
    bool FreshTrack(Vector3 here, out Vector3 at)
    {
        at = here;
        float best = PrintLife * Bot.BySkill(0.6f, 0.2f), range = Bot.BySkill(5f, 10f);
        foreach (var p in prints)
            if (p.Left > best && Flat(p.At - here).magnitude < range) { best = p.Left; at = p.At; }
        return at != here;
    }

    // ---- as the survivor

    FpsInput BotSurvive()
    {
        float dt = Time.deltaTime;
        var here = prey.Feet;
        bool aware = Flat(hunter.Feet - here).magnitude < HeartRange || Graveyard.Sight(prey.Eye, hunter.Eye);
        if (aware) { botThreat = hunter.Feet; botUnseen = 0f; } else botUnseen += dt;

        if (botThink <= 0f)
        {
            botThink = Bot.BySkill(0.6f, 0.25f);
            yard.Measure(botThreat, fromThreat);
            yard.Measure(here, fromMe);
            botGoal = BotRefuge();
        }
        float gap = yard.At(fromThreat, here);
        if (botPath <= 0f)
        {
            botPath = 0.15f;
            yard.Measure(botGoal, toGoal);
            botWaypoint = yard.Downhill(toGoal, here);
        }

        // Nothing to do and nobody around: keep low and wait.
        botHide = gap > 17f && prey.Carried.Count >= Survivor.MaxTraps;
        var ahead = Flat(botWaypoint - here).magnitude > 0.4f ? botWaypoint : botThreat;
        var input = BotSteer(prey, botHide ? botThreat : ahead, botHide ? here : botWaypoint, Bot.BySkill(240f, 480f), Bot.BySkill(0.9f, 1f));
        input.Crouch = botHide;

        // Drop a trap in the monster's way when it's on our heels, or in a gap while there's time.
        botLayPause -= dt;
        if (prey.Carried.Count < botHeld) { botLay = 0f; botLayPause = Bot.BySkill(5f, 1.6f); }
        botHeld = prey.Carried.Count;
        if (botLay <= 0f && botLayPause <= 0f && botHeld > 0)
        {
            bool chased = botUnseen < 1f && gap > 3f && gap < 11f && !hunter.Hobbled;
            bool gate = gap > 11f && botHeld > 1 && yard.Narrow(here);
            if (gate || chased) { if (Random.value < Bot.BySkill(0.45f, 0.95f)) botLay = 0.9f; else botLayPause = 1f; }
        }
        botLay -= dt;
        input.Fire = botLay > 0f;
        return input;
    }

    /// <summary>Somewhere to run to: far from the monster, not past it, and ideally with a trap to pick up.</summary>
    Vector3 BotRefuge()
    {
        float danger = yard.At(fromThreat, prey.Feet), bestScore = float.MinValue;
        var best = prey.Feet;
        void Consider(Vector3 p, float bonus)
        {
            float mine = yard.At(fromMe, p), theirs = yard.At(fromThreat, p), lead = 1f;
            // On the first stretch of the way, how much sooner than the monster do we pass each spot? Below zero is into its arms.
            yard.Downhill(fromMe, p, c => { if (fromMe[c] > 1f && fromMe[c] < 9f) lead = Mathf.Min(lead, fromThreat[c] / 6.4f - fromMe[c] / Survivor.RunSpeed); });
            float score = Mathf.Min(theirs, 26f) - mine * (danger > 16f ? 0.9f : 0.3f) + lead * 25f + bonus;
            if (danger < 12f && mine < 6f) score -= 20f; // keep moving
            if (score > bestScore) { bestScore = score; best = p; }
        }
        Consider(botGoal, 4f); // don't dither
        for (int i = 0; i < Mathf.RoundToInt(Bot.BySkill(10f, 34f)); i++) Consider(yard.RandomSpot(), 0f);
        if (prey.Carried.Count < Survivor.MaxTraps)
            foreach (var t in traps)
                if (t != null && t.State == NightTrap.Stage.Loose) Consider(t.transform.position, danger > 16f ? 30f : 7f);
        return best;
    }

    // ---------------------------------------------------------------- HUD
    // monster's player, hearts, hurt flash, hurt direction, setting 0..1, crowded, sneaking, flashlight, rush,
    // heartbeat, closeness, held 0..1, slowed 0..1, pounce charge, hit mark, trap note, outcome (0 none, 1 sunrise, 2 caught),
    // number of traps carried, then their kinds.
    const int HudSize = 18 + Survivor.MaxTraps;

    public override float[] HudData()
    {
        var d = new float[HudSize];
        if (prey == null) { d[0] = -1f; return d; }
        d[0] = monster; d[1] = prey.Hearts; d[2] = prey.HurtFlash; d[3] = prey.HurtAngle; d[4] = prey.Setting; d[5] = prey.Crowded ? 1f : 0f;
        d[6] = prey.Sneaking ? 1f : 0f; d[7] = prey.LightOn ? 1f : 0f; d[8] = prey.Rush; d[9] = heartBeat; d[10] = Closeness;
        d[11] = hunter.Held; d[12] = hunter.Slowed; d[13] = hunter.PounceCharge; d[14] = hunter.HitMark; d[15] = sprungNote;
        d[16] = !HasResult ? 0f : Result == prey.Index ? 1f : 2f;
        d[17] = prey.Carried.Count;
        for (int i = 0; i < prey.Carried.Count; i++) d[18 + i] = (float)prey.Carried[i];
        return d;
    }

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < HudSize || d[0] < 0f) return;
        monster = (int)d[0];
        int shown = 0;
        for (int i = 0; i < 2; i++)
        {
            var view = GameManager.ViewportFor(i);
            if (!view.HasValue) continue;
            shown++;
            var half = new Rect(view.Value.x * UI.W, 0, view.Value.width * UI.W, UI.H);
            if (i == monster) DrawMonsterHud(d, half); else DrawSurvivorHud(d, half);
            bool right = view.Value.x > 0f; // outer top corner, clear of the scoreboard in split screen
            var side = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            float x = right ? half.xMax - 430 : half.x + 30;
            UI.Text(new Rect(x, 22, 400, 44), i == monster ? "THE MONSTER" : "THE SURVIVOR", 28, Make.PlayerColors[i], side, true, 2);
            UI.Text(new Rect(x, 62, 400, 34), i == monster ? "Kill before sunrise" : "Stay alive until sunrise", 22, UI.Muted, side, false, 1);
        }
        if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3, 0, 6, UI.H), new Color(0.02f, 0.02f, 0.03f, 1f));
        if (IsPlaying || yard == null) UI.Text(new Rect(UI.W / 2f - 150, 142, 300, 28), "UNTIL SUNRISE", 17, UI.Accent, TextAnchor.MiddleCenter, true, 1);
    }

    static void DrawSurvivorHud(float[] d, Rect half)
    {
        int hearts = (int)d[1], carried = (int)d[17];
        var ctr = new Vector2(half.center.x, UI.H / 2f);
        if (d[16] == 2f)
        {
            UI.Fill(half, new Color(0.16f, 0f, 0f, 0.65f));
            UI.Text(new Rect(half.x, ctr.y - 230, half.width, 90), "IT GOT YOU", 66, UI.Danger, TextAnchor.MiddleCenter, true, 3);
            return;
        }
        if (d[16] == 1f) UI.Text(new Rect(half.x, ctr.y - 230, half.width, 90), "YOU MADE IT", 66, UI.Accent, TextAnchor.MiddleCenter, true, 3);

        // The edges close in with every heartbeat.
        UI.Vignette(half, new Color(0.35f, 0f, 0.02f, d[10] * (0.25f + 0.55f * d[9])));
        if (d[2] > 0f) UI.Vignette(half, new Color(0.9f, 0f, 0f, Mathf.Clamp01(d[2]) * 0.9f));
        UI.HurtArc(ctr, d[3], d[2]);
        UI.Circle(ctr, 3f, new Color(1f, 1f, 1f, 0.6f));

        if (d[4] > 0f)
        {
            UI.Bar(new Rect(ctr.x - 90, ctr.y + 60, 180, 16), d[4], UI.Accent);
            UI.Text(new Rect(ctr.x - 200, ctr.y + 78, 400, 30), "SETTING TRAP", 18, UI.Muted, TextAnchor.MiddleCenter, true, 1);
        }
        else if (d[5] > 0f) UI.Text(new Rect(ctr.x - 300, ctr.y + 60, 600, 34), "Too close to another trap", 22, UI.Muted, TextAnchor.MiddleCenter, true, 1);
        if (d[15] > 0f) UI.Text(new Rect(half.x, ctr.y - 200, half.width, 50), "IT'S CAUGHT  ·  RUN!", 38, UI.Alpha(new Color(0.5f, 1f, 0.6f), Mathf.Clamp01(d[15])), TextAnchor.MiddleCenter, true, 2);
        else if (d[8] > 0.05f) UI.Text(new Rect(half.x, ctr.y - 200, half.width, 50), "RUN!", 38, UI.Alpha(UI.Danger, Mathf.Clamp01(d[8] * 3f)), TextAnchor.MiddleCenter, true, 2);

        string state = d[6] > 0f ? "SNEAKING  ·  no tracks" : d[7] > 0f ? "" : "FLASHLIGHT OFF";
        if (state != "") UI.Text(new Rect(half.x, UI.H - 210, half.width, 36), state, 22, UI.Muted, TextAnchor.MiddleCenter, true, 1);

        Lives(new Rect(half.x + 30, UI.H - 130, 230, 96), "HEALTH", hearts);

        var tr = new Rect(half.xMax - 330, UI.H - 130, 300, 96);
        UI.Panel(tr, UI.Dark);
        UI.Text(new Rect(tr.x + 20, tr.y + 6, 120, 28), "TRAPS", 18, UI.Muted, TextAnchor.MiddleLeft, true, 0);
        string next = carried == 0 ? "find one" : d[18] == 0f ? "bear trap" : "tar";
        UI.Text(new Rect(tr.xMax - 180, tr.y + 6, 160, 28), next, 18, carried == 0 ? UI.Danger : UI.Accent, TextAnchor.MiddleRight, true, 0);
        for (int k = 0; k < Survivor.MaxTraps; k++)
        {
            var c = new Vector2(tr.x + 58 + k * 92, tr.y + 62);
            if (k == 0 && carried > 0) UI.Panel(new Rect(c.x - 40, c.y - 27, 80, 54), UI.Alpha(UI.Accent, 0.28f)); // the one you'd set now
            if (k < carried) TrapIcon(c, d[18 + k] == 0f);
            else UI.Circle(c, 7f, new Color(1f, 1f, 1f, 0.12f));
        }
    }

    static void DrawMonsterHud(float[] d, Rect half)
    {
        var ctr = new Vector2(half.center.x, UI.H / 2f);
        if (d[16] == 1f)
        {
            UI.Fill(half, new Color(1f, 0.62f, 0.25f, 0.3f));
            UI.Text(new Rect(half.x, ctr.y - 230, half.width, 90), "THE SUN IS UP", 66, UI.Accent, TextAnchor.MiddleCenter, true, 3);
            return;
        }
        if (d[16] == 2f) UI.Text(new Rect(half.x, ctr.y - 230, half.width, 90), "THE HUNT IS OVER", 60, UI.Danger, TextAnchor.MiddleCenter, true, 3);

        UI.Vignette(half, new Color(0.4f, 0f, 0f, 0.2f + 0.3f * d[9] * d[10]));
        for (int k = -1; k <= 1; k++) UI.Fill(new Rect(ctr.x + k * 9f - 1.5f, ctr.y - 9f + Mathf.Abs(k) * 3f, 3f, 18f), new Color(1f, 0.85f, 0.8f, 0.7f)); // claw marks
        UI.HitMarker(ctr, d[14], 2f);

        if (d[11] > 0f)
        {
            UI.Text(new Rect(half.x, ctr.y + 50, half.width, 50), "SNARED", 40, UI.Danger, TextAnchor.MiddleCenter, true, 2);
            UI.Bar(new Rect(ctr.x - 110, ctr.y + 104, 220, 16), d[11], UI.Danger);
        }
        else if (d[12] > 0f)
        {
            UI.Text(new Rect(half.x, ctr.y + 50, half.width, 50), "SLOWED", 32, UI.Accent, TextAnchor.MiddleCenter, true, 2);
            UI.Bar(new Rect(ctr.x - 110, ctr.y + 98, 220, 14), d[12], UI.Accent);
        }

        string sense = d[10] > 0f ? "You hear a heartbeat" : "Follow the glowing footprints";
        UI.Text(new Rect(half.x, UI.H - 210, half.width, 36), sense, 22, d[10] > 0f ? Color.Lerp(UI.Muted, UI.Danger, d[9]) : UI.Muted, TextAnchor.MiddleCenter, true, 1);
        Lives(new Rect(half.x + 30, UI.H - 130, 230, 96), "PREY", (int)d[1]);

        var pr = new Rect(half.xMax - 330, UI.H - 130, 300, 96);
        bool blocked = d[11] > 0f || d[12] > 0f, ready = d[13] >= 1f && !blocked;
        UI.Panel(pr, UI.Dark);
        UI.Text(new Rect(pr.x + 20, pr.y + 8, 140, 30), "POUNCE", 18, UI.Muted, TextAnchor.MiddleLeft, true, 0);
        UI.Text(new Rect(pr.xMax - 160, pr.y + 8, 140, 30), blocked ? "hurt" : ready ? "ready" : "", 18, blocked ? UI.Danger : UI.Accent, TextAnchor.MiddleRight, true, 0);
        UI.Bar(new Rect(pr.x + 20, pr.y + 50, pr.width - 40, 26), d[13], ready ? UI.Accent : UI.Muted);
    }

    static void Lives(Rect r, string label, int left)
    {
        UI.Panel(r, UI.Dark);
        UI.Text(new Rect(r.x + 20, r.y + 6, 150, 28), label, 18, UI.Muted, TextAnchor.MiddleLeft, true, 0);
        for (int k = 0; k < Survivor.MaxHearts; k++)
        {
            var c = new Vector2(r.x + 46 + k * 68, r.y + 62);
            bool on = k < left;
            float size = on && left == 1 ? 17f + 3f * UI.Pulse(9) : 17f;
            UI.Circle(c, size + 4f, new Color(0, 0, 0, 0.5f));
            UI.Circle(c, size, on ? UI.Danger : new Color(1f, 1f, 1f, 0.1f));
        }
    }

    /// <summary>Bear trap: a toothed ring. Tar: a black blob.</summary>
    static void TrapIcon(Vector2 c, bool bear)
    {
        if (!bear)
        {
            UI.Circle(c, 19f, new Color(0.45f, 0.42f, 0.5f));
            UI.Circle(c, 16f, new Color(0.03f, 0.03f, 0.04f));
            UI.Circle(c + new Vector2(-5f, -6f), 4f, new Color(1f, 1f, 1f, 0.35f));
            return;
        }
        var steel = new Color(0.78f, 0.8f, 0.86f);
        for (int k = 0; k < 10; k++)
        {
            float a = k * 36f * Mathf.Deg2Rad;
            UI.Circle(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 18f, 4.5f, steel);
        }
        UI.Circle(c, 6f, steel);
    }
}
