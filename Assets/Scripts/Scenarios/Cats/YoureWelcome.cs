using Cats;
using Cats.Sim;
using UnityEngine;

/// <summary>
/// A garden on a summer's evening, two cats, and the one who feeds them. She has never asked for a dead mouse, but she's about to get
/// a lot of them: whoever has brought her the most gifts when the time is up is the better cat.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in CatsView. Between them goes
/// a CatsState, which is also what online play sends, so the joiner draws the garden itself. The models are made in Blender:
/// see Art/Cats.
/// </summary>
public class YoureWelcome : Scenario
{
    public override string Title => "You're Welcome";
    public override Briefing Briefing => new Briefing
    {
        View = "Third person, you're the cat",
        Goal = "Catch things and lay them at your owner's feet. The cat that has given her the most when the time is up wins.",
        TimeUp = "Most gifts wins. If you're even, the next one does",
        Rules = new[]
        {
            ("Worth", $"Mouse {Rules.Worth[(int)Kind.Mouse]}, butterfly {Rules.Worth[(int)Kind.Butterfly]}, sparrow {Rules.Worth[(int)Kind.Sparrow]}, goldfish {Rules.Worth[(int)Kind.Fish]}, rat {Rules.Worth[(int)Kind.Rat]}."),
            ("Sneak up", "They hear you run and see you come. Go slowly, from behind, or through the long grass."),
            ("Pounce", "Hold to wind up, let go to leap. The ring shows where you'd land."),
            ("Thieves", "Swat or pounce on the other cat and they drop what they carry. It's anyone's then."),
            ("Rats bite", "Unless you get them from behind."),
            ("Water", "Cats hate it. Swat fish out of the pond from its edge."),
            ("Meow", "Your owner comes to see what you've got."),
        },
        Controls = new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Pounce: hold, let go", "[Click]", "[Enter]", "[RT]"),
            new Briefing.Binding("Swat", "[Right click]", "[O]", "[LT]"),
            new Briefing.Binding("Jump: hold for higher", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Sneak", "Hold [C]", "Hold [H]", "Hold [B]"),
            new Briefing.Binding("Meow", "[R]", "[U]", "[X]"),
            new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;

    static YoureWelcome current; // owns the render settings below
    static float oldShadowDistance;

    GiftSim sim; // null for the online joiner
    Brain brain;
    CatsStream stream;
    CatsView view;
    readonly CatsState now = new CatsState(), before = new CatsState(), after = new CatsState(); // what is shown, and the last two steps it's between
    readonly Pad[] pads = new Pad[2], held = new Pad[2];
    float leftover;
    float[] sent;
    bool ended;

    public override void BuildWorld()
    {
        if (current == null) oldShadowDistance = QualitySettings.shadowDistance;
        current = this;
        QualitySettings.shadowDistance = 26f; // small animals need fine shadows
        view = new CatsView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new CatsStream(); return; }

        int seed = Random.Range(1, 1000000);
        sim = new GiftSim(seed);
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, seed + 1);
        before.Take(sim, 0f);
        after.Take(sim, 0f);
        now.Take(sim, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy()
    {
        if (current != this) return; // the next one has already been set up
        current = null;
        QualitySettings.shadowDistance = oldShadowDistance;
        Resources.UnloadUnusedAssets();
    }

    protected override void Update()
    {
        // Long hitches slow the game down rather than sending cats through walls.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying || HasResult) Run(dt); // once it's over the evening just goes on
            after.Pace = IsPlaying || HasResult ? Time.timeScale : 0f;
            Between();
        }
        else if (stream == null || !stream.Sample(now, dt)) return;
        view.Update(now, dt, stream?.Newest);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            var f = Controls.Fps(i);
            held[i] = new Pad { Move = f.Move, Fire = f.Fire, Swat = f.Aim, Sneak = f.Crouch, JumpHeld = f.JumpHeld, Meow = f.Reload };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Jump = pads[i].Jump | f.Jump;
            p.Fire |= pads[i].Fire; p.Swat |= pads[i].Swat; p.Meow |= pads[i].Meow;
            pads[i] = p;
        }
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            if (brain != null) pads[1] = brain.Think(Dt);
            before.Take(sim, Time.timeScale);
            sim.Step(Dt, pads[0], pads[1]);
            after.Take(sim, Time.timeScale);
            held.CopyTo(pads, 0);
        }
    }

    /// <summary>Screens are often quicker than the rules: shows the moment in between the last two steps.</summary>
    void Between()
    {
        now.Blend(before, after, leftover / Dt);
        if (sim.Over) return;
        // Looking about doesn't wait for that.
        for (int i = 0; i < 2; i++)
            if (i == 0 || brain == null) CatsView.Turn(now.Cats[i], after.Cats[i], pads[i].Look);
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // GiftSim decides what happens when this runs out
        if (!sim.Over || ended) return;
        ended = true;
        SlowMo.Play(0.25f, 0.9f);
        DeclareWinner(sim.Winner);
    }

    public override float[] HudData() => sent = (sim != null ? after : now).Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
