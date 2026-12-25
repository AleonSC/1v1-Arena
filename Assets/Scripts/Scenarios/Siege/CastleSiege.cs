using System.Collections.Generic;
using Siege;
using Siege.Sim;
using UnityEngine;

/// <summary>
/// Two castles face each other across a field, seen from the side. Drag with the mouse to build walls, floors and braces;
/// what isn't held up comes down. Then aim catapults and cannons, send troops at the foundations, and bring down the king.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in SiegeView and SiegeHud.
/// Between them goes a SiegeState, which is also what online play sends, so the joiner draws the battle itself and sends
/// back orders: "build this", "fire that". A SiegeHand turns a player's cursor into those orders, on either machine.
/// </summary>
public class CastleSiege : Scenario
{
    public override string Title => "Castle Siege";
    public override Briefing Briefing => new Briefing
    {
        View = "From the side",
        Goal = "Build a castle that stands, and bring down the other king",
        TimeUp = "The healthier king wins",
        Rules = new[]
        {
            ("Walls", "Drag from the ground or from a wall. Floors need something under them, or they sag, glow red and break."),
            ("Truce", $"{Rules.Truce:0} seconds to build before the horn. Then anything goes."),
            ("Weapons", "Put them on a floor. Hold one and drag to aim, let go to fire. Mind the wind."),
            ("Troops", "They march on the nearest wall. Archers and oil stop them."),
            ("The king", "Hit him, or drop his castle from under him: falling hurts."),
            ("Gold", $"Comes in by itself, faster with mints. Double for the last {Rules.Rush:0} seconds."),
        },
        Controls = Keys(),
    };
    public override float TimeLimit => Rules.Length;
    public override bool BuiltByJoiner => true;

    static int lastMap = -1; // so the field changes every time

    Battle battle;           // null for the joiner
    Commander commander;     // the bot
    SiegeStream stream;
    SiegeView view;
    SiegeGhosts ghosts;
    readonly SiegeState now = new SiegeState();
    readonly List<SiegeHand> hands = new List<SiegeHand>();
    float leftover;
    float[] sent;
    bool ended, atWar;

    Briefing.Binding[] Keys()
    {
        bool shared = GameManager.LocalPlayer < 0;
        var list = new List<Briefing.Binding>
        {
            new Briefing.Binding("Aim", "[Mouse]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Build and fire", "[Click]", "[Enter]", "[A]"),
            new Briefing.Binding("Put down, cancel", "[Right click]", "[Right Shift]", "[B]"),
            new Briefing.Binding("Last tool, next tool", "[Q] [E]", "[,] [.]", "[LB] [RB]"),
            new Briefing.Binding("Next weapon", "[F]", "[/]", "[X]"),
        };
        if (shared) return list.ToArray();
        list.Insert(4, new Briefing.Binding("Pick a tool", "[1] to [0]", "", ""));
        list.Add(new Briefing.Binding("Move the view", "[W] [A] [S] [D]", "", "[Right stick]"));
        list.Add(new Briefing.Binding("Further, closer", "[Wheel]", "", "[LT] [RT]"));
        list.Add(new Briefing.Binding("Castle or field", "[Space]", "", "[Y]"));
        return list.ToArray();
    }

    public override void BuildWorld()
    {
        view = new SiegeView(transform);
        ghosts = new SiegeGhosts(transform);
        int me = GameManager.LocalPlayer;
        if (me < 0) for (int p = 0; p < 2; p++) AddHand(p, p);
        else AddHand(me, -1);

        if (NetSession.Mode == NetSession.Role.Client) { stream = new SiegeStream(); return; }
        int map = lastMap < 0 ? Random.Range(0, Field.Kinds) : (lastMap + Random.Range(1, Field.Kinds)) % Field.Kinds;
        lastMap = map;
        int seed = Random.Range(1, 1000000);
        battle = new Battle(map, seed);
        if (Bot.Active) commander = new Commander(battle, 1, Bot.Skill, seed + 1);
        now.Take(battle, 0f);
        view.Update(now, 0f);
    }

    void AddHand(int side, int who)
    {
        hands.Add(new SiegeHand(side, who, order => Give(side, order)));
        if (who < 0) { view.Camera.Home(side); view.Camera.Jump(); }
    }

    /// <summary>The joiner's go to the host, which looks at them once more: a wall may have come down in the meantime.</summary>
    Trouble Give(int side, Order order)
    {
        if (battle != null) return battle.Do(side, order);
        NetSession.Send(order);
        if (order.What == Command.Build) foreach (var p in hands[0].Plan) ghosts.Expect(hands[0].Spot(p.C0, p.R0), hands[0].Spot(p.C1, p.R1));
        return Trouble.None;
    }

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than sending boulders through walls.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (battle != null)
        {
            if (IsPlaying || HasResult) Run(dt);
            now.Take(battle, IsPlaying || HasResult ? Time.timeScale : 0f);
        }
        else if (!stream.Sample(now, dt)) return;

        bool playing = !GameManager.Paused && !NetSession.Watching && now.Winner < 0 && (battle != null ? IsPlaying : now.Pace > 0f);
        view.StopPointing();
        foreach (var h in hands) h.Update(now, view, Mathf.Min(Time.unscaledDeltaTime, 0.1f), playing);
        if (hands.Count == 1 && now.AtWar != atWar) { atWar = now.AtWar; if (atWar) view.Camera.All(); }
        ghosts.Update(hands);
        view.Update(now, dt);
        base.Update();
    }

    void Run(float dt)
    {
        if (IsPlaying) foreach (var order in NetSession.RemoteOrders) battle.Do(1, order);
        for (leftover += dt; leftover >= Battle.Step; leftover -= Battle.Step)
        {
            if (IsPlaying) commander?.Think(Battle.Step);
            battle.Tick();
        }
    }

    protected override void Tick()
    {
        if (battle == null) return;
        TimeLeft = Mathf.Max(0.01f, battle.TimeLeft); // the battle ends itself when this runs out
        if (battle.Winner < 0 || ended) return;
        ended = true;
        SlowMo.Play(0.25f, 1.1f);
        DeclareWinner(battle.Winner == 2 ? -1 : battle.Winner);
    }

    void OnDestroy() => Resources.UnloadUnusedAssets(); // the meshes of this field

    public override float[] HudData() => sent = now.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) { if (view != null) SiegeHud.Draw(now, view.Camera, hands); }
}
