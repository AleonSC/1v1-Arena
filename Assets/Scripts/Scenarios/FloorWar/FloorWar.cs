using System.Collections.Generic;
using Toys;
using Toys.Sim;
using UnityEngine;

/// <summary>
/// Two boxes of plastic soldiers fight for the floor at night. Each player sends three squads about; they take cover and shoot by
/// themselves. Holding two of the three spots brings points. Where it is changes from match to match (see Sim/Map.cs): the living room, a
/// child's bedroom or the sandbox. Mom and the dog are on nobody's side, and nor is what else each place has.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in ToyView and ToyHud. Between them goes a
/// ToyState, which is also what online play sends, so the joiner draws the war itself and sends back orders. A ToyHand turns a
/// player's cursor into those orders, on either machine. The models are made in Blender: see Art/FloorWar.
/// </summary>
public class FloorWar : Scenario
{
    public override string Title => "Floor War";
    public override Briefing Briefing => new Briefing
    {
        View = "From above",
        Goal = $"Hold two of the three spots to reach {Rules.ToWin:0} points, or wipe them out.",
        TimeUp = "Most points wins",
        Rules = new[]
        {
            ("Squads", "Send one: it fights by itself, and refills near your shoebox."),
            ("Who's who", "Rifles do everything, bazookas break blocks and thin walls, crawlers hide."),
            ("Spots", "Two of the three earn points, all three earn double."),
            ("Mom", "Hear her? Freeze, or your squads go in the toy box."),
            ("Dangers", "The dog, and what the place has: a vacuum and a hot lamp, a toy train, or a sprinkler."),
        },
        Controls = Keys(),
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 1f; // nothing here casts any: they are drawn on the floor

    War war;            // null for the joiner
    General general;    // the bot
    ToyStream stream;
    ToyView view;
    ToyHud hud;
    ToyAudio sound;
    readonly ToyState now = new ToyState(), before = new ToyState(), after = new ToyState(); // what's shown, and the last two steps
    readonly List<ToyHand> hands = new List<ToyHand>();
    float leftover;
    float[] sent;
    bool ended;
    static readonly float[] alone = new float[1];

    static Briefing.Binding[] Keys()
    {
        var list = new List<Briefing.Binding>
        {
            new Briefing.Binding("Aim", "[Mouse]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Pick or send a squad", "[Click]", "[Enter]", "[A]"),
            new Briefing.Binding("Last squad, next squad", "[Q] [E]", "[,] [.]", "[LB] [RB]"),
            new Briefing.Binding("Special attack", "[F]", "[/]", "[X]"),
            new Briefing.Binding("Freeze", "[Right click]", "[Right Shift]", "[B]"),
        };
        if (GameManager.LocalPlayer < 0) list.Add(new Briefing.Binding("Move the view", "To the edge", "To the edge", "[Right stick]"));
        else
        {
            list.Insert(3, new Briefing.Binding("Pick a squad", "[1] [2] [3]", "", ""));
            list.Add(new Briefing.Binding("Move the view", "[W] [A] [S] [D]", "", "[Right stick]"));
        }
        list.Add(new Briefing.Binding("Further, closer", "[Wheel]", "", "[LT] [RT]"));
        list.Add(new Briefing.Binding("Music", "[M]", "[M]", ""));
        return list.ToArray();
    }

    static int last = -1;

    /// <summary>Any of the places but the one from last time.</summary>
    static Map Anywhere()
    {
        int n = Random.Range(0, last < 0 ? Map.Count : Map.Count - 1);
        if (last >= 0 && n >= last) n++;
        return Map.Of(last = n);
    }

    public override void BuildWorld()
    {
        // Which place it is comes from the host: see Mirrored.
        if (NetSession.Mode == NetSession.Role.Client) { stream = new ToyStream(); return; }
        int seed = Random.Range(1, 1000000);
        war = new War(seed, Anywhere());
        Build(war.Map);
        if (Bot.Active) general = new General(war, 1, Bot.Skill, seed + 1);
        before.Take(war, 0f);
        after.Take(war, 0f);
        now.Take(war, 0f);
        view.Update(now, 0f, hands);
    }

    void Build(Map map)
    {
        view = new ToyView(transform, map);
        hud = new ToyHud();
        int me = GameManager.LocalPlayer;
        sound = new ToyAudio(gameObject, me);
        view.Happened = (s, m) => { hud.React(s, m); sound.React(s, view, m); };
        if (me < 0) for (int p = 0; p < 2; p++) AddHand(p, p);
        else AddHand(me, -1);
    }

    void AddHand(int side, int who) => hands.Add(new ToyHand(side, who, view.Cameras[side], order => Give(side, order)));

    // The network carries orders of Castle Siege's kind: a verb and a few numbers.
    static Siege.Sim.Order Wrap(Order o) => new Siege.Sim.Order { What = (Siege.Sim.Command)(byte)o.What, A = o.Squad, B = o.At.x, C = o.At.y, D = o.On ? 1f : 0f };
    static Order Unwrap(Siege.Sim.Order o) => new Order { What = (Verb)(byte)o.What, Squad = Mathf.RoundToInt(o.A), At = new Vector2(o.B, o.C), On = o.D > 0.5f };

    /// <summary>The joiner's go to the host, which looks at them once more.</summary>
    Answer Give(int side, Order order)
    {
        if (war != null) return war.Do(side, order);
        NetSession.Send(Wrap(order));
        return Answer.Done;
    }

    protected override void Update()
    {
        if (view == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f); // long hitches slow the game down
        if (war != null)
        {
            if (IsPlaying || HasResult) Run(dt);
            else { war.Idle(dt); before.Take(war, Time.timeScale); after.Take(war, Time.timeScale); }
            now.Blend(before, after, leftover / War.Dt);
        }
        else if (!stream.Sample(now, dt)) return;

        bool playing = !GameManager.Paused && !NetSession.Watching && now.Winner < 0 && (war != null ? IsPlaying : now.Clock < Rules.Seconds);
        foreach (var h in hands) h.Update(now, Mathf.Min(Time.unscaledDeltaTime, 0.1f), playing);
        view.Update(now, dt, hands);
        sound.Update(now, view, hands, dt);
        base.Update();
    }

    void Run(float dt)
    {
        if (IsPlaying) foreach (var order in NetSession.RemoteOrders) war.Do(1, Unwrap(order));
        for (leftover += dt; leftover >= War.Dt; leftover -= War.Dt)
        {
            if (IsPlaying) general?.Think(War.Dt);
            before.Take(war, Time.timeScale);
            war.Step();
            after.Take(war, Time.timeScale);
        }
    }

    protected override void Tick()
    {
        if (war == null) return;
        TimeLeft = Mathf.Max(0.01f, war.Clock); // the war ends itself when this runs out
        if (war.Winner < 0 || ended) return;
        ended = true;
        SlowMo.Play(0.25f, 1.1f);
        DeclareWinner(war.Winner == 2 ? -1 : war.Winner);
    }

    void OnDestroy()
    {
        view?.Close();
        Resources.UnloadUnusedAssets();
    }

    // ---------------------------------------------------------------- online

    /// <summary>Only somebody online needs to be told.</summary>
    public override float[] HudData() => war == null || NetSession.Mode != NetSession.Role.Host ? alone : sent = after.Write(sent);
    public override void Mirrored(float[] data)
    {
        if (stream == null) return;
        stream.Add(data);
        if (view != null || !stream.Sample(now, 0f)) return;
        Build(now.Map);
        view.Update(now, 0f, hands);
    }
    public override void DrawHud(float[] data) { if (view != null) hud.Draw(now, view, hands); }
}
