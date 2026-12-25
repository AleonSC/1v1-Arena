using Cursed;
using Cursed.Sim;
using UnityEngine;

/// <summary>
/// First-person horror. One player is cursed: something walks towards them that only they can see, and it never stops.
/// A touch passes the curse on. Whoever it catches has lost, and so has whoever is still cursed at midnight.
///
/// The game itself is in Curse/Sim (no scene objects, 60 steps a second); everything on screen is in CurseView. Between
/// them goes a CurseState, which is also what online play sends, so the joiner draws the house itself.
/// </summary>
public class TheCurse : Scenario
{
    public override string Title => "The Curse";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = "Don't be the one it catches, or the one who is cursed at midnight",
        TimeUp = "Whoever is cursed loses",
        Rules = new[]
        {
            ("It", "Something walks towards whoever is cursed. It never stops, and only they can see it."),
            ("Pass it on", $"Cursed? Lunge at your rival to give it to them. They can't give it back for {Rules.SafeTime:0} seconds."),
            ("Find them", "The cursed run faster, and their candle leans towards the other player."),
            ("Watch the lamps", "They die down when it comes near. Lightning shows it to both of you."),
            ("Doors", "Slam one behind you: breaking through takes a moment. It just opens them."),
            ("It hurries", "The longer you keep the curse, the faster it walks."),
        },
        Controls = new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Pass the curse on", "[Click]", "[Enter]", "[RT]"),
            new Briefing.Binding("Slam a door", "[Space]", "[Right Shift]", "[A]"),
            new Briefing.Binding("Music on/off", "[M]", "[M]", ""),
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;
    /// <summary>How long the ending has the screen to itself before the result comes up.</summary>
    const float EndingSeconds = 1.3f;

    static TheCurse current; // owns the scene's atmosphere

    CurseSim sim; // null for the joiner
    Brain brain;
    CurseStream stream;
    CurseView view;
    readonly CurseState now = new CurseState();
    readonly Pad[] pads = new Pad[2], held = new Pad[2];
    float leftover, after;
    float[] sent;
    bool ended;

    public override void BuildWorld()
    {
        current = this;
        view = new CurseView(transform);
        if (NetSession.Mode == NetSession.Role.Client) { stream = new CurseStream(); return; }

        int seed = Random.Range(1, 1000000);
        sim = new CurseSim(seed);
        if (Bot.Active) brain = new Brain(sim, 1, Bot.Skill, seed + 1);
        now.Take(sim, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy()
    {
        if (current != this) return; // the next one has already been set up
        current = null;
        Resources.UnloadUnusedAssets();
    }

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than sending people through walls.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            if (IsPlaying) Run(dt);
            now.Take(sim, IsPlaying || HasResult ? Time.timeScale : 0f);
            if (sim.Outcome != 0) now.Time = sim.Time + (after += dt); // the rain goes on
        }
        else if (!stream.Sample(now, dt)) return;
        view.Update(now, dt, stream?.Newest);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            var f = Controls.Fps(i);
            held[i] = new Pad { Move = f.Move, Fire = f.Fire };
            var p = held[i];
            // Whatever was tapped or turned since the last step still counts.
            p.Look = pads[i].Look + f.Look;
            p.Jump = pads[i].Jump || f.Jump; p.Fire |= pads[i].Fire;
            pads[i] = p;
        }
        for (leftover += dt; leftover >= Dt && sim.Outcome == 0; leftover -= Dt)
        {
            if (brain != null) pads[1] = brain.Think(Dt);
            sim.Step(pads[0], pads[1], Dt);
            held.CopyTo(pads, 0);
        }
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // midnight is for CurseSim to call
        if (sim.Outcome == 0 || ended || after < EndingSeconds) return;
        ended = true;
        DeclareWinner(1 - sim.Holder);
    }

    public override float[] HudData() => sent = now.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
