using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First-person horror. One player is a monster, the other must last two minutes, until the sun comes up and
/// burns it. The graveyard is littered with traps: the survivor gathers them and sets them to hold or slow
/// the monster, which is faster and only needs three hits. The players swap roles every time it's played.
/// The place is built by Graveyard, the two bodies are in NightActors and the traps in NightTrap.
/// It all looks like an old horror film, words included: see NightFilm and NightHud.
/// Before the round there's a cutscene, which can be skipped: see UntilSunriseFilm.
/// </summary>
public class UntilSunrise : Scenario
{
    public override string Title => "Until Sunrise";
    public override Briefing Briefing => new Briefing
    {
        View = "Horror",
        Goal = Roles(),
        RolesToCome = monster < 0,
        TimeUp = "The survivor wins",
        Rules = new[]
        {
            ("Three hits", "That kills the survivor. The monster is a little faster."),
            ("Traps", $"The survivor walks over them to pick them up, {Survivor.MaxTraps} at most."),
            ("Bear traps", "Hold the monster, then make it limp. It can smash any it spots."),
            ("Tar", "Slows the monster while it stands in it."),
            ("Footprints", "The monster sees fresh ones. Sneak to leave none."),
        },
        Controls = monster < 0 ? new[] { Briefing.Look, Briefing.Move } : new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Claw", "[Click]", "[RT]") { Only = monster },
            new Briefing.Binding("Pounce over traps", "[Space]", "[A]") { Only = monster },
            new Briefing.Binding("Set a trap", "Hold [Click]", "Hold [RT]") { Only = 1 - monster },
            new Briefing.Binding("Sneak", "Hold [C]", "Hold [B]") { Only = 1 - monster },
            new Briefing.Binding("Flashlight", "[R]", "[X]") { Only = 1 - monster },
            new Briefing.Binding("Jump", "[Space]", "[A]") { Only = 1 - monster },
        },
    };

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        const string hunt = "kill the survivor before sunrise", last = "stay alive until sunrise";
        if (monster < 0) return "One of you is the monster. The other must stay alive until sunrise.";
        int me = GameManager.LocalPlayer;
        return $"You are {UI.Colored(me == monster ? "the monster" : "the survivor", UI.Accent)}: {(me == monster ? hunt : last)}.";
    }
    public override bool UsesMouse => true;
    public override float TimeLimit => NightSeconds;

    public const float NightSeconds = 120f;
    const int TrapSpots = 13, MaxSet = 8;
    const float TrapReturns = 15f, PickupReach = 1.15f, ClawReach = 2.35f, ClawArc = 58f;
    /// <summary>Closer than this, both of them can hear the survivor's heart.</summary>
    const float HeartRange = 15f;

    static int lastMonster = -1; // so the roles swap every time
    int monster = -1;            // which player it is; the online joiner's copy learns it from the HUD data
    float turned;                // how the yard is turned, on the joiner's copy, which has none of its own
    UntilSunriseFilmView film;   // the cutscene, while it's on

    Graveyard yard;
    Survivor prey;
    NightMonster hunter;
    readonly List<NightTrap> traps = new List<NightTrap>();
    readonly List<float> refills = new List<float>();
    float heartWait, heartBeat, sprungNote, tookNote, howlIn = 0.4f;
    NightTrap.Kind took;    // what the survivor picked up last
    NightTrap offered;      // the loose trap they're being shown the way to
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
                took = t.Type;
                tookNote = 1f;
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

        offered = Offer();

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

    /// <summary>The loose trap to point out: the nearest that the survivor is more or less looking at, with nothing in between.</summary>
    NightTrap Offer()
    {
        NightTrap best = null;
        float least = float.MaxValue;
        foreach (var t in traps)
        {
            if (t.State != NightTrap.Stage.Loose) continue;
            float far = Flat(t.transform.position - prey.Feet).magnitude, off = Mathf.Abs(prey.AngleTo(t.transform.position));
            if (far > 13f || off > (far < 3f ? 75f : 38f)) continue;
            float cost = far + off * 0.08f - (t == offered ? 1.5f : 0f); // don't dither
            if (cost < least && Graveyard.Sight(prey.Eye, t.transform.position + Vector3.up * 0.6f)) { least = cost; best = t; }
        }
        return best;
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    // ---------------------------------------------------------------- tracks

    // Glowing footprints that only the monster sees. Sneaking leaves none.
    const int Prints = 36;
    const float PrintLife = 7f;
    static readonly Color PrintColor = new Color(1f, 1f, 1f);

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

    // ---------------------------------------------------------------- the film before the round

    public override float IntroSeconds => UntilSunriseFilm.Seconds;
    public override bool IntroEndsInBlack => true;
    public override void DrawOpening() => film?.Draw(IntroAt);
    public override float ShadowDistance => film != null ? 90f : base.ShadowDistance; // some of it is seen from high up

    /// <summary>After GameManager has said how far the film is. On both machines: each films for itself.</summary>
    void LateUpdate()
    {
        if (IntroAt < 0f) UntilSunriseFilmView.Prepare(); // the briefing is still up
        if (IntroAt >= 0f && IntroAt < IntroSeconds && monster >= 0)
        {
            if (film == null)
            {
                film = new UntilSunriseFilmView(1 - monster, GameManager.LocalPlayer, yard != null ? yard.Turned : turned);
                Aside(true);
            }
            film.Show(IntroAt, Time.deltaTime);
        }
        else if (film != null)
        {
            film.Close();
            film = null;
            Aside(false);
        }
    }

    /// <summary>The two and the traps, out of the film's way, and back. (The joiner's copy has none: it's sent what the host's shows.)</summary>
    void Aside(bool away)
    {
        if (prey == null) return;
        prey.gameObject.SetActive(!away);
        hunter.gameObject.SetActive(!away);
        foreach (var t in traps)
            if (t != null) t.gameObject.SetActive(!away);
    }

    void OnDestroy() => film?.Close();

    // ---------------------------------------------------------------- every frame

    protected override void Update()
    {
        base.Update();
        if (yard == null) return; // the online joiner's copy only draws the HUD
        float dt = Time.deltaTime;
        heartBeat = Mathf.Max(0f, heartBeat - dt * 2.2f);
        sprungNote -= dt;
        tookNote -= dt / 2.4f;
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

    /// <summary>The numbers NightHud draws from, in the order it says.</summary>
    public override float[] HudData()
    {
        var d = new float[NightHud.Size];
        if (prey == null) { d[NightHud.Monster] = -1f; return d; }
        d[NightHud.Monster] = monster; d[NightHud.Hearts] = prey.Hearts; d[NightHud.Hurt] = prey.HurtFlash; d[NightHud.HurtFrom] = prey.HurtAngle; d[NightHud.Setting] = prey.Setting; d[NightHud.Crowded] = prey.Crowded ? 1f : 0f;
        d[NightHud.Sneaking] = prey.Sneaking ? 1f : 0f; d[NightHud.LightOn] = prey.LightOn ? 1f : 0f; d[NightHud.Rush] = prey.Rush; d[NightHud.Beat] = heartBeat; d[NightHud.Near] = Closeness;
        d[NightHud.Held] = hunter.Held; d[NightHud.Slowed] = hunter.Slowed; d[NightHud.Pounce] = hunter.PounceCharge; d[NightHud.Hit] = Mathf.Max(0f, hunter.HitMark); d[NightHud.Sprung] = sprungNote; d[NightHud.Slash] = hunter.Slash;
        d[NightHud.Outcome] = !HasResult ? 0f : Result == prey.Index ? 1f : 2f;
        d[NightHud.Carried] = prey.Carried.Count;
        for (int i = 0; i < prey.Carried.Count; i++) d[NightHud.Kinds + i] = (float)prey.Carried[i];
        d[NightHud.Night] = Night;
        if (offered != null)
        {
            var at = offered.transform.position;
            d[NightHud.Loose] = 1f + (float)offered.Type; d[NightHud.LooseFar] = Flat(at - prey.Feet).magnitude; d[NightHud.LooseX] = at.x; d[NightHud.LooseZ] = at.z;
        }
        d[NightHud.Took] = 1f + (float)took; d[NightHud.TookLeft] = Mathf.Max(0f, tookNote);
        d[NightHud.Turn] = yard.Turned;
        return d;
    }

    static bool Whole(float[] d) => d != null && d.Length >= NightHud.Size && d[NightHud.Monster] >= 0f;

    /// <summary>The joiner's copy learns who the monster is in time for the briefing, and how the yard is turned for the film.</summary>
    public override void Mirrored(float[] d)
    {
        if (!Whole(d)) return;
        monster = (int)d[NightHud.Monster];
        turned = d[NightHud.Turn];
    }

    public override void DrawHud(float[] d)
    {
        if (!Whole(d)) return;
        monster = (int)d[NightHud.Monster];
        NightHud.Draw(d);
    }

    /// <summary>It's on the film, with the moon.</summary>
    public override bool ShowsClock => false;
    public override bool OwnCountdown => true;
    public override void DrawCountdown(float left) => NightHud.DrawLeader(left);
}
