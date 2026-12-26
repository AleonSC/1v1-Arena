using Tiny;
using Tiny.Sim;
using UnityEngine;

/// <summary>
/// A model town on a table in somebody's room. One player has shrunk to the size of an ant and is after ten of the gems that lie
/// about in it: in the houses, in the streets, on the train. The other is as big as ever, stands over it all and wants to squash
/// them. The players swap roles every time it's played.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in TownView. Between them goes
/// a TownState, which is also what online play sends, so the joiner draws the town itself. The models are made in Blender:
/// see Art/SmallTown.
/// </summary>
public class SmallTown : Scenario
{
    public override string Title => "Small Town";
    public override Briefing Briefing => new Briefing
    {
        View = "First person, from very far down and very high up",
        Goal = Roles(),
        TimeUp = "The giant wins",
        Rules = new[]
        {
            ("Gems", $"{Rules.Gems} are scattered about, half of them indoors and one on the train. Stand by one for a second to work it loose. {Rules.Needed} win. Every one you take shows the giant roughly where you were."),
            ("Out of sight", "Cracks in the table are too narrow for a hand. Cars, trees, benches and tables hide you, and take one slap for you."),
            ("Noticed", "The longer you're in the open, and the faster you go, the sooner you're spotted. Next to a figure, hold still: nobody can tell."),
            ("Roofs", "The giant can lift one roof at a time to look inside, but is stuck on the spot for as long as they hold it."),
            ("The hand", "A flat hand where there's room, a finger between the houses. A fist shakes the whole table: whoever isn't crouching is given away."),
            ("Taking turns", "You swap roles every time you play this."),
        },
        Controls = Keys(),
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 110f; // the giant looks down on all of it

    const float Dt = 1f / 60f;

    static int lastGiant = -1; // so the roles swap every time

    int giant = -1; // which player is the giant; the online joiner's copy learns it from the state
    TownSim sim;    // null for the joiner
    Brain brain;
    TownStream stream;
    TownView view;
    readonly TownState now = new TownState();
    readonly Pad[] pads = new Pad[2], held = new Pad[2]; // the tiny one's, the giant's
    float leftover, after;
    float[] sent;
    bool ended;

    /// <summary>Who is who, and what they're after.</summary>
    string Roles()
    {
        string find = $"find {Rules.Needed} gems before the clock runs out, and don't get squashed", squash = "find the little thief in your model town and squash them";
        if (giant < 0) return $"One of you is the size of an ant: {find}. The other is a giant: {squash}.";
        int me = GameManager.LocalPlayer;
        if (me >= 0) return $"You are {UI.Colored(me == giant ? "the giant" : "the tiny one", UI.Accent)}: {(me == giant ? squash : find)}.";
        return $"{UI.Colored(Make.PlayerName(1 - giant), Make.PlayerColors[1 - giant])} is tiny: {find}. "
            + $"{UI.Colored(Make.PlayerName(giant), Make.PlayerColors[giant])} is the giant: {squash}.";
    }

    Briefing.Binding[] Keys()
    {
        var music = new Briefing.Binding("Music on/off", "[M]", "[M]", "");
        if (giant < 0) return new[] { Briefing.Look, Briefing.Move, music };
        int tiny = 1 - giant;
        return new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Slap or poke", "[Click]", "[Enter]", "[RT]") { Only = giant },
            new Briefing.Binding("Lift the roof you look at", "Hold [Right click]", "Hold [O]", "Hold [LT]") { Only = giant },
            new Briefing.Binding("Thump the table", "[Space]", "[Right Shift]", "[A]") { Only = giant },
            new Briefing.Binding("Dive; hop out of a crack", "[Space]", "[Right Shift]", "[A]") { Only = tiny },
            new Briefing.Binding("Sneak, crawl under cars", "Hold [C]", "Hold [H]", "Hold [B]") { Only = tiny },
            new Briefing.Binding("Board the train; decoy", "[Click]", "[Enter]", "[RT]") { Only = tiny },
            music,
        };
    }

    public override void BuildWorld()
    {
        if (NetSession.Mode == NetSession.Role.Client) { stream = new TownStream(); return; } // built once it's known who is who

        giant = lastGiant < 0 ? Random.Range(0, 2) : 1 - lastGiant;
        lastGiant = giant;
        int seed = Random.Range(1, 1000000);
        sim = new TownSim(seed);
        if (Bot.Active) brain = giant == 1 ? new GiantBrain(sim, Bot.Skill, seed + 1) : (Brain)new TinyBrain(sim, Bot.Skill, seed + 1);
        view = new TownView(transform, giant);
        now.Take(sim, giant, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy() => Resources.UnloadUnusedAssets();

    protected override void Update()
    {
        // Long hitches slow the game down rather than sending people through walls.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying) Run(dt);
            now.Take(sim, giant, IsPlaying || HasResult ? Time.timeScale : 0f);
            if (HasResult) now.Time = sim.Time + (after += dt); // the afternoon goes on
        }
        else
        {
            if (stream == null || !stream.Sample(now, dt)) return;
            giant = now.Big;
            if (view == null) view = new TownView(transform, giant);
        }
        view.Update(now, dt, stream?.Newest);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            var f = Controls.Fps(i == 0 ? 1 - giant : giant);
            held[i] = new Pad { Move = f.Move, Fire = f.Fire, Jump = f.JumpHeld, Aim = f.Aim, Crouch = f.Crouch };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Fire |= pads[i].Fire; p.Aim |= pads[i].Aim; p.Jump |= pads[i].Jump | f.Jump;
            pads[i] = p;
        }
        int bot = brain == null ? -1 : giant == 1 ? 1 : 0;
        for (leftover += dt; leftover >= Dt && sim.Outcome == 0; leftover -= Dt)
        {
            if (bot >= 0) pads[bot] = brain.Think(Dt);
            sim.Step(pads[0], pads[1], Dt);
            held.CopyTo(pads, 0);
        }
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // what happens when this runs out: see TownSim
        if (sim.Outcome == 0 || ended) return;
        ended = true;
        SlowMo.Play(0.25f, 0.9f);
        DeclareWinner(sim.Outcome == 2 ? 1 - giant : giant);
    }

    public override float[] HudData() => sent = now.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
