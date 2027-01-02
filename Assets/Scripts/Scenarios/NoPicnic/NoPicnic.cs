using Picnic;
using Picnic.Sim;
using UnityEngine;

/// <summary>
/// Two picnics, and an anthill between them. Each of them builds a maze of things from the basket that keeps bugs off the blanket, and sends
/// more bugs to the other; what those bring home lies on the other blanket from then on. The rules are in NoPicnic/Sim (numbers in Rules.cs, no
/// scene objects, 30 steps a second), how it looks in PicnicView. PicnicHand turns a cursor into orders, on either machine.
///
/// Online the host sends the whole game (Sim/Online.cs). The joiner draws that and sends orders back, which the host looks at once more.
/// The models come from the mockup in Mockups/NoPicnic: see Art/NoPicnic.
/// </summary>
public class NoPicnic : Scenario
{
    public override string Title => "No Picnic";
    public override Briefing Briefing => new Briefing
    {
        View = "Tower Defense",
        Goal = "Have more lunch left than your rival when the time is up.",
        TimeUp = "Most lunch left wins",
        Rules = new[]
        {
            ("The maze", "Bugs walk from the anthill to your blanket. Build in their way, but leave them one."),
            ("Stolen food", "Whatever a bug brings home lands on your rival's blanket."),
            ("Your hand", "Slap bugs, and put back the food they drop."),
            ("Send bugs", "They go for your rival's lunch, and you get more sugar every 8 seconds."),
            ("In the air", "Wasps and grasshoppers go over the maze. Ketchup and swatters stop them."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Aim", "[Mouse]", "[Left stick]"),
            new Briefing.Binding("Build, slap, put back", "[Click]", "[A]"),
            new Briefing.Binding("Let go", "[Right click]", "[B]"),
            new Briefing.Binding("Pick what to build", "[1] [2] [3] [4] [5] [6]", "[LB] [RB]"),
            new Briefing.Binding("Send bugs", "[Q] [W] [E] [R] [T] [Y]", "[D-pad]"),
            new Briefing.Binding("Make stronger", "[F]", "[X]"),
            new Briefing.Binding("Take away", "[X]", "[Y]"),
        },
    };
    public override float TimeLimit => Picnic.Sim.Rules.Seconds;
    public override bool ShowsClock => false; // it has its own
    public override bool ShowsScore => false; // lunch is counted up there
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 90f; // it's all seen from far off

    /// <summary>How long the end is looked at.</summary>
    const float Ending = 1.7f;

    Game game;
    Stream stream; // the joiner's, and of whoever watches
    Brain brain;
    PicnicView view;
    PicnicHand hand;
    PicnicHud hud;
    PicnicAudio sound;
    float leftover, ending;
    static readonly float[] alone = new float[1];

    public override void BuildWorld()
    {
        int seed = Random.Range(1, 1000000), me = NetSession.Watching ? -1 : GameManager.LocalPlayer;
        game = new Game(seed);
        view = new PicnicView(transform, me);
        hud = new PicnicHud(me);
        sound = new PicnicAudio(gameObject, me);
        if (me >= 0) hand = new PicnicHand(me, order => Give(me, order));
        if (NetSession.Mode == NetSession.Role.Client) stream = new Stream { Before = () => view.Before(game) };
        else if (Bot.Active) brain = new Brain(game, 1, Bot.Skill, seed + 500);
        view.Before(game);
        view.Draw(game, 1f, 0f, default);
    }

    // The network carries orders of Castle Siege's kind: a verb and a few numbers.
    static Siege.Sim.Order Wrap(Order o) => new Siege.Sim.Order { What = (Siege.Sim.Command)(byte)o.What, A = o.Id, B = o.At.x, C = o.At.y };
    static Order Unwrap(Siege.Sim.Order o) => new Order { What = (Verb)(byte)o.What, Id = Mathf.RoundToInt(o.A), At = new Vector2(o.B, o.C) };

    Answer Give(int side, Order order)
    {
        if (stream == null) return game.Do(side, order);
        NetSession.Send(Wrap(order));
        return Answer.Done;
    }

    protected override void Update()
    {
        if (view == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f), blend = 1f; // long hitches slow the game down
        if (stream != null) { stream.Run(game, dt); blend = stream.Blend; }
        else if (IsPlaying) { Run(dt); blend = leftover / Picnic.Sim.Rules.Step; }
        bool going = stream != null ? game.Time > 0f && !game.Over : IsPlaying && !game.Over;
        hand?.Update(game, view, hud, Mathf.Min(Time.unscaledDeltaTime, 0.1f), going && !GameManager.Paused);
        foreach (var e in game.Events)
        {
            if (stream == null && NetSession.Mode == NetSession.Role.Host) game.Log(e);
            view.Happen(game, e); hud.Happen(e); sound.Happen(e);
            if (e.Kind == Ev.Over) SlowMo.Play(0.25f, 1.1f);
        }
        game.Events.Clear();
        if (hand != null && hand.Refused) sound.Play(Snd.No);
        hud.Update(game, dt);
        view.Draw(game, blend, dt, hand != null ? hand.Ghost : default);
        sound.Update();
        base.Update();
    }

    void Run(float dt)
    {
        if (game.Over) { leftover = Picnic.Sim.Rules.Step; return; }
        foreach (var order in NetSession.RemoteOrders) game.Do(1, Unwrap(order));
        for (leftover += dt; leftover >= Picnic.Sim.Rules.Step && !game.Over; leftover -= Picnic.Sim.Rules.Step)
        {
            view.Before(game);
            brain?.Think(Picnic.Sim.Rules.Step);
            game.Step();
        }
    }

    protected override void Tick()
    {
        if (stream != null) return;
        TimeLeft = Mathf.Max(0.05f, Picnic.Sim.Rules.Seconds - game.Time); // the game ends itself when this runs out
        if (game.Over && Time.timeScale > 0f && (ending += Time.unscaledDeltaTime) >= Ending) DeclareWinner(game.Winner);
    }

    void OnDestroy()
    {
        view?.Close();
        Resources.UnloadUnusedAssets();
    }

    /// <summary>Only somebody online needs to be told.</summary>
    public override float[] HudData() => stream != null || game == null || NetSession.Mode != NetSession.Role.Host ? alone : game.Write();
    public override void Mirrored(float[] data) => stream?.Add(data);
    /// <summary>Drawn from the whole game on both machines, so not from data.</summary>
    public override void DrawHud(float[] data)
    {
        if (view != null) hud.Draw(game, view, hand, stream != null ? game.Time > 0f : IsPlaying || HasResult);
    }
}
