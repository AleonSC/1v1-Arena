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
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = Roles(),
        TimeUp = "The survivor wins",
        Rules = new[]
        {
            ("Three hits", "That's what it takes to kill the survivor. The monster is a little faster."),
            ("Traps", $"The survivor picks them up by walking over them, {Survivor.MaxTraps} at most, and sets them for the monster."),
            ("Bear traps", "They hold the monster, then leave it limping. It can smash any it spots."),
            ("Tar", "Slows the monster for as long as it stands in it."),
            ("Footprints", "The monster sees fresh ones, but a sneaking survivor leaves none."),
            ("Taking turns", "You swap roles every time you play this."),
        },
        Controls = monster < 0 ? new[] { Briefing.Look, Briefing.Move } : new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Claw", "[Click]", "[Enter]", "[RT]") { Only = monster },
            new Briefing.Binding("Pounce over traps", "[Space]", "[Right Shift]", "[A]") { Only = monster },
            new Briefing.Binding("Set a trap", "Hold [Click]", "Hold [Enter]", "Hold [RT]") { Only = 1 - monster },
            new Briefing.Binding("Sneak", "Hold [C]", "Hold [H]", "Hold [B]") { Only = 1 - monster },
            new Briefing.Binding("Flashlight", "[R]", "[U]", "[X]") { Only = 1 - monster },
            new Briefing.Binding("Jump", "[Space]", "[Right Shift]", "[A]") { Only = 1 - monster },
        },
    };

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        const string hunt = "kill the survivor before the sun comes up", last = "stay alive until the sun comes up";
        if (monster < 0) return "One of you is the monster. The other must stay alive until the sun comes up.";
        int me = GameManager.LocalPlayer;
        if (me >= 0) return $"You are {UI.Colored(me == monster ? "the monster" : "the survivor", UI.Accent)}: {(me == monster ? hunt : last)}.";
        return $"{UI.Colored(Make.PlayerName(monster), Make.PlayerColors[monster])} is the monster: {hunt}. "
            + $"{UI.Colored(Make.PlayerName(1 - monster), Make.PlayerColors[1 - monster])} is the survivor: {last}.";
    }
    public override bool UsesMouse => true;
    public override float TimeLimit => NightSeconds;

    const float NightSeconds = 120f;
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
    /// <summary>0 until the last 48 seconds, then up to 1 as the sun rises.</summary>
    public float Dawn => Mathf.InverseLerp(0.6f, 1f, Night);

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
        var go = NightModels.Add(NightModels.Id.Footprint, transform, Vector3.zero, PrintColor, look: Looks.Kind.Unlit);
        go.transform.localScale = Vector3.one * 0.46f;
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
        if (Dawn > 0f) yard.SetDawn(Dawn);
        prey.SetSky(Dawn);
        hunter.SetSky(Dawn);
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
    public float Closeness => 1f - Mathf.Clamp01((Flat(prey.Feet - hunter.Feet).magnitude - 2f) / (HeartRange - 2f));

    /// <summary>1 on each beat, fading to 0.</summary>
    public float HeartBeat => heartBeat;

    /// <summary>The face of the monster, for whoever is lying at its feet.</summary>
    public Vector3 Looming => hunter.Eye;

    /// <summary>Something heavy landed: the survivor feels it through the ground.</summary>
    public void Thud(Vector3 at) => prey.Shake(0.45f * (1f - Mathf.Clamp01(Flat(prey.Feet - at).magnitude / 14f)));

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
    // number of traps carried, then their kinds, and last how much of the night is over and the claw's blow.
    const int HudNight = 18 + Survivor.MaxTraps, HudSlash = HudNight + 1, HudSize = HudSlash + 1;
    static readonly Color Blood = new Color(0.42f, 0.01f, 0.02f), Pale = new Color(0.8f, 0.88f, 1f), Sun = new Color(1f, 0.66f, 0.26f);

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
        d[HudNight] = Night; d[HudSlash] = hunter.Slash;
        return d;
    }

    /// <summary>The joiner's copy learns who the monster is in time for the briefing.</summary>
    public override void Mirrored(float[] d)
    {
        if (d != null && d.Length >= HudSize && d[0] >= 0f) monster = (int)d[0];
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
        if (d[HudNight] > 0f) DrawNight(d[HudNight]);
    }

    /// <summary>The moon crosses to where the sun comes up.</summary>
    static void DrawNight(float night)
    {
        const float half = 150f;
        float dawn = Mathf.InverseLerp(0.6f, 1f, night), y = 168f;
        Vector2 At(float t) => new Vector2(UI.W / 2f + (t * 2f - 1f) * half, y - Mathf.Sin(t * Mathf.PI) * 14f);
        for (int i = 0; i <= 30; i++)
        {
            float t = i / 30f;
            UI.Circle(At(t), 2.6f, new Color(0, 0, 0, 0.45f));
            UI.Circle(At(t), 1.8f, t <= night ? Color.Lerp(Pale, Sun, t) : new Color(1f, 1f, 1f, 0.22f));
        }
        var end = At(1f);
        UI.Glow(end, 34f, UI.Alpha(Sun, 0.35f + 0.4f * dawn));
        for (int k = 0; k < 5; k++) // the sun, half risen
        {
            float a = k * Mathf.PI / 4f;
            UI.Circle(end - new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 16f, 2f, UI.Alpha(Sun, 0.5f + 0.5f * dawn));
        }
        UI.Circle(end, 8f, UI.Alpha(Sun, 0.6f + 0.4f * dawn));
        var at = At(night);
        var c = Color.Lerp(Pale, Sun, dawn);
        UI.Glow(at, 30f + 5f * UI.Pulse(3), UI.Alpha(c, 0.55f));
        UI.Circle(at, 12f, new Color(0, 0, 0, 0.5f));
        UI.Circle(at, 10f, c);
        if (dawn < 0.5f) // still the moon
        {
            UI.Circle(at + new Vector2(-3f, -2f), 2.6f, new Color(0f, 0f, 0f, 0.16f));
            UI.Circle(at + new Vector2(3f, 3f), 2f, new Color(0f, 0f, 0f, 0.13f));
        }
        UI.Text(new Rect(UI.W / 2f - 150, y + 14, 300, 28), "UNTIL SUNRISE", 17, dawn > 0f ? Color.Lerp(UI.Accent, Color.white, 0.4f * UI.Pulse(4)) : UI.Muted, TextAnchor.MiddleCenter, true, 1);
    }

    /// <summary>What you are this round, for its first seconds.</summary>
    static void DrawRole(float night, Rect half, string role, string goal, Color c)
    {
        float t = night * NightSeconds - 0.7f; // after "GO!"
        if (t < 0f || t > 2.8f) return;
        float a = Mathf.Min(Mathf.Clamp01(t * 5f), Mathf.Clamp01((2.8f - t) * 2f)), y = UI.H / 2f - 250f;
        UI.Glow(new Vector2(half.center.x, y + 70f), 420f, new Color(0, 0, 0, 0.55f * a));
        Rake(new Vector2(half.center.x, y + 60f), 330f, UI.Alpha(Blood, 0.75f * a), Mathf.Clamp01(t * 4f));
        UI.Text(new Rect(half.x, y, half.width, 90), role, 72, UI.Alpha(c, a), TextAnchor.MiddleCenter, true, 3);
        UI.Text(new Rect(half.x, y + 84, half.width, 40), goal, 28, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 2);
    }

    /// <summary>Four cuts side by side, torn downwards as `down` goes from 0 to 1.</summary>
    static void Rake(Vector2 centre, float tall, Color c, float down)
    {
        for (int k = 0; k < 4; k++)
        {
            float h = tall * (k == 1 || k == 2 ? 1f : 0.78f), x = centre.x + (k - 1.5f) * tall * 0.3f, top = centre.y - h / 2f + (k - 1.5f) * tall * 0.05f;
            UI.Gash(new Rect(x - h * 0.13f, top, h * 0.26f, h * Mathf.Clamp01(down * 1.3f - k * 0.1f)), c);
        }
    }

    /// <summary>Blood on the edges of the view for every wound. The middle stays clear.</summary>
    static void Wounds(Rect half, int lost, float fresh)
    {
        for (int i = 0; i < Mathf.Min(lost, 2) * 4; i++)
        {
            float size = 230f + 210f * (i * 0.618f % 1f), y = UI.H * (0.12f + 0.8f * ((i * 0.377f + 0.18f) % 1f)), inset = 0.32f * size * (i * 0.755f % 1f) - size * 0.42f;
            float x = i % 2 == 0 ? half.x + inset : half.xMax - inset - size;
            UI.Splat(new Rect(x, y - size / 2f, size, size), half, UI.Alpha(Color.Lerp(Blood, UI.Danger, fresh * 0.5f), 0.62f));
        }
    }

    static void DrawSurvivorHud(float[] d, Rect half)
    {
        int hearts = (int)d[1], carried = (int)d[17];
        var ctr = new Vector2(half.center.x, UI.H / 2f);
        Wounds(half, Survivor.MaxHearts - hearts, Mathf.Clamp01(d[2]));
        if (d[16] == 2f)
        {
            UI.Fill(half, new Color(0.13f, 0f, 0f, 0.35f));
            UI.Vignette(half, new Color(0.1f, 0f, 0f, 1f));
            Rake(new Vector2(half.center.x, ctr.y + 290), 420f, UI.Alpha(Blood, 0.95f), 1f); // below its face
            UI.Text(new Rect(half.x, ctr.y + 240, half.width, 100), "IT GOT YOU", 76, Color.Lerp(UI.Danger, Color.white, 0.15f), TextAnchor.MiddleCenter, true, 4);
            return;
        }
        if (d[16] == 1f)
        {
            UI.Glow(new Vector2(half.center.x, ctr.y - 185), 460f, UI.Alpha(Sun, 0.4f));
            UI.Text(new Rect(half.x, ctr.y - 240, half.width, 100), "YOU MADE IT", 76, UI.Accent, TextAnchor.MiddleCenter, true, 4);
            return;
        }

        // The edges close in with every heartbeat.
        float last = hearts == 1 ? 0.16f + 0.12f * UI.Pulse(6) : 0f;
        UI.Vignette(half, new Color(0.35f, 0f, 0.02f, Mathf.Max(last, d[10] * (0.25f + 0.55f * d[9]))));
        if (d[2] > 0f)
        {
            float fresh = Mathf.Clamp01(d[2]);
            UI.Vignette(half, new Color(0.75f, 0f, 0f, fresh * 0.55f));
            Rake(ctr, UI.H * 0.72f, UI.Alpha(Blood, fresh * 0.8f), 1f);
            Rake(ctr, UI.H * 0.69f, UI.Alpha(UI.Danger, fresh * fresh * 0.55f), 1f);
        }
        UI.HurtArc(ctr, d[3], d[2]);
        UI.Circle(ctr, 4f, new Color(0f, 0f, 0f, 0.35f));
        UI.Circle(ctr, 2.6f, new Color(1f, 1f, 1f, 0.7f));
        DrawRole(d[HudNight], half, "SURVIVE", "Set traps  ·  keep moving  ·  last until sunrise", Pale);

        if (d[4] > 0f)
        {
            UI.Bar(new Rect(ctr.x - 90, ctr.y + 60, 180, 16), d[4], UI.Accent);
            UI.Text(new Rect(ctr.x - 200, ctr.y + 78, 400, 30), "SETTING TRAP", 18, UI.Muted, TextAnchor.MiddleCenter, true, 1);
        }
        else if (d[5] > 0f) UI.Text(new Rect(ctr.x - 300, ctr.y + 60, 600, 34), "Too close to another trap", 22, UI.Muted, TextAnchor.MiddleCenter, true, 1);
        if (d[15] > 0f)
        {
            UI.Glow(new Vector2(ctr.x, ctr.y - 175), 260f, new Color(0.3f, 1f, 0.45f, 0.2f * Mathf.Clamp01(d[15])));
            UI.Text(new Rect(half.x, ctr.y - 205, half.width, 60), "IT'S CAUGHT  ·  RUN!", 42, UI.Alpha(new Color(0.5f, 1f, 0.6f), Mathf.Clamp01(d[15])), TextAnchor.MiddleCenter, true, 2);
        }
        else if (d[8] > 0.05f) UI.Text(new Rect(half.x, ctr.y - 205, half.width, 60), "RUN!", 46 + Mathf.RoundToInt(6f * UI.Pulse(12)), UI.Alpha(UI.Danger, Mathf.Clamp01(d[8] * 3f)), TextAnchor.MiddleCenter, true, 3);

        string state = d[6] > 0f ? "SNEAKING  ·  no tracks" : d[7] > 0f ? "" : "FLASHLIGHT OFF";
        if (state != "") UI.Text(new Rect(half.x, UI.H - 210, half.width, 36), state, 22, UI.Muted, TextAnchor.MiddleCenter, true, 1);

        Lives(new Vector2(half.x + 72, UI.H - 80), hearts, d[9] * d[10]);

        for (int k = 0; k < Survivor.MaxTraps; k++)
        {
            var c = new Vector2(half.xMax - 72 - (Survivor.MaxTraps - 1 - k) * 92, UI.H - 80);
            bool next = k == 0 && carried > 0; // the one you'd set now
            if (next) UI.Glow(c, 62f, UI.Alpha(UI.Accent, 0.3f));
            UI.Circle(c, next ? 41f : 35f, next ? UI.Accent : new Color(1f, 1f, 1f, 0.16f));
            UI.Circle(c, next ? 38f : 33f, new Color(0.05f, 0.055f, 0.075f, 0.94f));
            if (k < carried) TrapIcon(c, d[18 + k] == 0f, next ? 1.15f : 0.95f);
        }
        string what = carried == 0 ? "NO TRAPS  ·  find one" : d[18] == 0f ? "BEAR TRAP" : "TAR";
        UI.Text(new Rect(half.xMax - 330, UI.H - 156, 300, 28), what, 18, carried == 0 ? UI.Danger : UI.Accent, TextAnchor.MiddleRight, true, 1);
    }

    static void DrawMonsterHud(float[] d, Rect half)
    {
        var ctr = new Vector2(half.center.x, UI.H / 2f);
        if (d[16] == 1f)
        {
            UI.Fill(half, new Color(1f, 0.62f, 0.25f, 0.26f));
            UI.Glow(new Vector2(half.center.x, ctr.y - 185), 520f, UI.Alpha(Sun, 0.55f));
            UI.Text(new Rect(half.x, ctr.y - 240, half.width, 100), "THE SUN IS UP", 76, Color.Lerp(UI.Accent, Color.white, 0.4f), TextAnchor.MiddleCenter, true, 4);
            return;
        }
        if (d[16] == 2f)
        {
            Rake(new Vector2(half.center.x, ctr.y - 190), 420f, UI.Alpha(Blood, 0.9f), 1f);
            UI.Text(new Rect(half.x, ctr.y - 240, half.width, 100), "THE HUNT IS OVER", 66, UI.Danger, TextAnchor.MiddleCenter, true, 4);
            return;
        }

        UI.Vignette(half, new Color(0.4f, 0f, 0f, 0.2f + 0.3f * d[9] * d[10]));
        if (d[HudSlash] != 0f) // the claws tear across the view
        {
            float t = Mathf.Abs(d[HudSlash]), side = Mathf.Sign(d[HudSlash]), tall = UI.H * 0.5f;
            Rake(ctr + new Vector2(side * (0.5f - t) * 260f, 20f), tall, new Color(1f, 0.6f, 0.48f, 0.34f * Mathf.Sin(t * Mathf.PI)), t * 2.2f);
        }
        DrawRole(d[HudNight], half, "HUNT", "Follow the glowing footprints  ·  kill before sunrise", UI.Danger);
        for (int k = -1; k <= 1; k++) UI.Gash(new Rect(ctr.x + k * 9f - 5f, ctr.y - 13f + Mathf.Abs(k) * 3f, 10f, 26f), new Color(1f, 0.8f, 0.72f, 0.85f)); // claw marks
        UI.HitMarker(ctr, d[14], 2f);

        if (d[11] > 0f)
        {
            Jaws(half, d[11]);
            UI.Text(new Rect(half.x, ctr.y + 50, half.width, 50), "SNARED", 44, UI.Danger, TextAnchor.MiddleCenter, true, 3);
            UI.Bar(new Rect(ctr.x - 110, ctr.y + 104, 220, 16), d[11], UI.Danger);
        }
        else if (d[12] > 0f)
        {
            UI.Vignette(half, new Color(0f, 0f, 0f, 0.7f * Mathf.Clamp01(d[12] * 3f)));
            UI.Text(new Rect(half.x, ctr.y + 50, half.width, 50), "SLOWED", 34, UI.Accent, TextAnchor.MiddleCenter, true, 2);
            UI.Bar(new Rect(ctr.x - 110, ctr.y + 98, 220, 14), d[12], UI.Accent);
        }

        bool heard = d[10] > 0f;
        if (heard) UI.Heart(new Vector2(half.center.x, UI.H - 232), 30f + 14f * d[9], UI.Alpha(UI.Danger, 0.5f + 0.5f * d[10]));
        UI.Text(new Rect(half.x, UI.H - 210, half.width, 36), heard ? "You hear a heartbeat" : "Follow the glowing footprints", 22, heard ? Color.Lerp(UI.Muted, UI.Danger, d[9]) : UI.Muted, TextAnchor.MiddleCenter, true, 1);
        Lives(new Vector2(half.x + 72, UI.H - 80), (int)d[1], d[9] * d[10]);
        UI.Text(new Rect(half.x + 40, UI.H - 156, 200, 28), "PREY", 18, UI.Muted, TextAnchor.MiddleLeft, true, 1);

        // Three claws that heat up as the pounce comes back.
        bool blocked = d[11] > 0f || d[12] > 0f, ready = d[13] >= 1f && !blocked;
        var hot = Color.Lerp(new Color(1f, 0.36f, 0.12f), UI.Accent, ready ? UI.Pulse(5) : 0f);
        for (int k = 0; k < 3; k++)
        {
            var r = new Rect(half.xMax - 196 + k * 48, UI.H - 128 + (k == 1 ? 0f : 6f), 34, 94);
            float fill = Mathf.Clamp01(d[13] * 3f - k);
            if (ready) UI.Glow(r.center, 58f, UI.Alpha(hot, 0.3f));
            UI.Gash(new Rect(r.x - 3, r.y - 4, r.width + 6, r.height + 8), new Color(0f, 0f, 0f, 0.7f));
            UI.Gash(r, new Color(0.35f, 0.33f, 0.36f));
            if (fill > 0f) UI.Gash(r, UI.Alpha(blocked ? UI.Muted : ready ? hot : new Color(0.85f, 0.3f, 0.16f), fill));
        }
        UI.Text(new Rect(half.xMax - 330, UI.H - 162, 290, 28), blocked ? "CAN'T POUNCE" : ready ? "POUNCE READY" : "POUNCE", 18, blocked ? UI.Danger : ready ? UI.Accent : UI.Muted, TextAnchor.MiddleRight, true, 1);
    }

    /// <summary>The trap's teeth close on the view, and let go as `held` runs out.</summary>
    static void Jaws(Rect half, float held)
    {
        float deep = 118f * Mathf.Clamp01(held * 2.5f), wide = half.width / Mathf.Round(half.width / 120f);
        var steel = new Color(0.07f, 0.07f, 0.08f, 0.96f);
        for (float x = half.x; x < half.xMax - 1f; x += wide)
        {
            UI.Fang(new Rect(x, 0, wide, deep), steel);
            UI.Triangle(new Rect(x, UI.H - deep, wide, deep), steel);
        }
    }

    /// <summary>The survivor's hearts, starting from this one's centre. `beat` from 0 to 1.</summary>
    static void Lives(Vector2 at, int left, float beat)
    {
        for (int k = 0; k < Survivor.MaxHearts; k++)
        {
            var c = at + new Vector2(k * 74f, 0);
            bool on = k < left;
            float size = 58f * (1f + (on ? 0.16f * beat + (left == 1 ? 0.12f * UI.Pulse(9) : 0f) : -0.08f));
            if (on) UI.Glow(c, size, UI.Alpha(UI.Danger, 0.16f + 0.3f * beat));
            UI.Heart(c, size, on ? new Color(0.88f, 0.1f, 0.12f) : new Color(0.2f, 0.17f, 0.19f, 0.85f));
            if (!on) UI.Gash(new Rect(c.x - 9f, c.y - 33f, 18f, 66f), new Color(0.02f, 0f, 0f, 0.95f)); // torn
        }
    }

    /// <summary>Bear trap: two rows of teeth and a plate. Tar: a drop.</summary>
    static void TrapIcon(Vector2 c, bool bear, float size)
    {
        if (!bear)
        {
            var tar = new Color(0.46f, 0.4f, 0.56f);
            UI.Triangle(new Rect(c.x - 13f * size, c.y - 24f * size, 26f * size, 26f * size), tar);
            UI.Circle(c + new Vector2(0, 6f) * size, 15.5f * size, tar);
            UI.Circle(c + new Vector2(-5f, 4f) * size, 4f * size, new Color(1f, 1f, 1f, 0.6f));
            return;
        }
        var steel = new Color(0.8f, 0.82f, 0.88f);
        for (int k = -15; k <= 15; k++) // the ring
        {
            float a = k * 12f * Mathf.Deg2Rad;
            UI.Circle(c + new Vector2(Mathf.Sin(a) * 22f, Mathf.Cos(a) * 17f) * size, 2.4f * size, steel);
        }
        for (int k = -1; k <= 1; k++)
        {
            float edge = k == 0 ? 16f : 13f;
            UI.Fang(new Rect(c.x + (k * 11f - 5f) * size, c.y - edge * size, 10f * size, 11f * size), steel);
            UI.Triangle(new Rect(c.x + (k * 11f - 5f) * size, c.y + (edge - 11f) * size, 10f * size, 11f * size), steel);
        }
        UI.Fill(new Rect(c.x - 29f * size, c.y - 1.5f * size, 58f * size, 3f * size), steel);
        UI.Circle(c, 4.5f * size, UI.Danger);
    }
}
