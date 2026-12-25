using Bridge;
using Bridge.Sim;
using UnityEngine;

/// <summary>
/// The wildcard: it turns up between two normal rounds, now and then (see GameManager.NextRound). Two players meet on a bridge and swap
/// briefcases. Twenty seconds to talk, promise and lie; then both hand over a full case or an empty one.
///
/// The game itself is in Sim/ (no scene objects): the rules, the bot, and who stands where. Everything on screen is in BridgeView
/// and BridgeHud, and only reads the Deal, which online play sends. The models were made in Blender: see Art/Handoff.
/// </summary>
public class Handoff : Scenario
{
    public override string Title => "The Handoff";
    public override bool Wildcard => true;
    public override Briefing Briefing => new Briefing
    {
        View = "Wildcard",
        Goal = "Swap briefcases on the bridge. Hand over a full one, or sell them out.",
        TimeUp = "The cases change hands. Your last pick counts",
        Rules = new[]
        {
            ("Both full", "One point each, and trust: it unlocks clothes you can't get any other way."),
            ("One empty", "Whoever sold out gets a point. The other one loses one."),
            ("Both empty", "Nobody gets anything."),
            ("Talk", "You have 20 seconds. Promise what you like: nobody has to keep it."),
            ("In secret", "They only see that you've picked. Change it as often as you want."),
            ("Pick nothing", "Then your case is full."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Full case", "[A]", "[Left]", "[Left stick]"),
            new Briefing.Binding("Empty case", "[D]", "[Right]", "[Left stick]"),
            new Briefing.Binding("Make a promise", "[W]", "[Up]", "[Left stick]"),
            new Briefing.Binding("Doubt them", "[S]", "[Down]", "[Left stick]"),
            new Briefing.Binding("Ready", "[Space]", "[Enter]", "[A]"),
            new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
        },
    };
    public override float TimeLimit => Rules.TalkTime;
    public override bool BuiltByJoiner => true;

    static readonly (int Button, Press Press)[] buttons = { (Controls.Left, Press.Full), (Controls.Right, Press.Empty), (Controls.Up, Press.Promise), (Controls.Down, Press.Doubt), (Controls.Action, Press.Ready) };
    static Memory memory = new Memory();

    Deal own;                 // the host's, or the only one
    Online.Follower follower; // of the joiner, and of whoever watches
    Brain brain;
    BridgeView view;
    BridgeHud hud;
    BridgeAudio sound;
    float[] sent;

    /// <summary>What both of them have done. Once it has a result, it's the same on every machine.</summary>
    public Deal Deal => follower != null ? follower.Deal : own;

    /// <summary>There's a new bot, which hasn't met anybody yet.</summary>
    public static void Forget() => memory = new Memory();

    public override void BuildWorld()
    {
        if (NetSession.Mode == NetSession.Role.Client) follower = new Online.Follower();
        else
        {
            int seed = Random.Range(1, 1000000);
            own = new Deal(seed);
            if (Bot.Active) brain = new Brain(own, 1, Bot.Skill, memory, seed + 1);
        }
        int viewer = NetSession.Watching ? -2 : GameManager.LocalPlayer;
        view = new BridgeView(transform);
        hud = new BridgeHud(viewer, view.Camera);
        if (sound == null) sound = new BridgeAudio(gameObject, viewer);
        view.Update(Deal, 0f);
    }

    void OnDestroy()
    {
        if (view == null) return;
        view.Destroy();
        Resources.UnloadUnusedAssets();
    }

    protected override void Update()
    {
        if (view == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (follower != null) follower.Run(dt);
        else if (IsPlaying || HasResult)
        {
            for (int p = 0; p < 2 && IsPlaying; p++)
            {
                if (p == 1 && brain != null) { own.Do(p, brain.Think(dt)); continue; }
                foreach (var (button, press) in buttons) if (Controls.Pressed(p, button)) own.Do(p, press);
            }
            own.Step(dt);
        }
        var deal = Deal;
        view.Update(deal, dt);
        hud.Update(deal, dt);
        sound.Update(deal, dt);
        base.Update();
    }

    protected override void Tick()
    {
        TimeLeft = Mathf.Max(0.01f, own.Left);
        if (!own.Over) return;
        if (brain != null) memory.Learn(own, 1);
        DeclareWinner(own.Seller);
    }

    public override int Points(int player) => Deal.Gain(player);
    public override string Verdict
    {
        get
        {
            var deal = Deal;
            return deal.Trusted ? "YOU TRUSTED EACH OTHER" : deal.Seller < 0 ? "BOTH SOLD OUT" : $"{Make.PlayerName(deal.Seller).ToUpper()} SOLD OUT";
        }
    }

    // What the host has picked stays on the host's machine until the lids go up.
    public override float[] HudData() => own == null ? null : sent = Online.Write(own, IsPlaying || HasResult ? Time.timeScale : 0f, sent);
    public override void Mirrored(float[] data) => follower?.Receive(data);

    public override void DrawHud(float[] data) { if (view != null) hud.Draw(Deal); }
}
