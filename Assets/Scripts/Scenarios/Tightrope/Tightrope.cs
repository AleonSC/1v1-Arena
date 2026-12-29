using UnityEngine;
using Wire;
using Wire.Sim;

/// <summary>
/// Two people walk out from either end of one tightrope, each with a long bamboo stick held in both hands. Hit the other on
/// their left or right to tip them over, block the side they swing at, and lean the other way to stay up yourself.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in WireView. Between them
/// goes a WireState, which is also what online play sends, so the joiner draws the gorge itself. The models are made in
/// Blender: see Art/Tightrope.
/// </summary>
public class Tightrope : Scenario
{
    public override string Title => "Tightrope";
    public override Briefing Briefing => new Briefing
    {
        View = "Third person",
        Goal = "Knock your rival off the rope, and stay on it yourself.",
        TimeUp = "Furthest along the rope wins",
        Rules = new[]
        {
            ("Balance", "Leaning left? Press right. Let go before you tip the other way."),
            ("Tip them", "Hit them the way they already lean."),
            ("Block", "Block the side they swing at, or swing there too. Held up, it tips you over."),
            ("Unsteady", "Every step and swing rocks you. Leaning far, you can't walk."),
            ("Wind", "Later on, it pushes both of you."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Walk", "[W] [S]", "[Up] [Down]", "[Left stick]"),
            new Briefing.Binding("Lean", "[A] [D]", "[Left] [Right]", "[Left stick]"),
            new Briefing.Binding("Hit the side on your left", "[Click]", "[Comma]", "[LT]"),
            new Briefing.Binding("Hit the side on your right", "[Right click]", "[Period]", "[RT]"),
            new Briefing.Binding("Block left, Block right", "Hold [Q] [E]", "Hold [K] [L]", "Hold [LB] [RB]"),
            new Briefing.Binding("Music", "[M]", "[M]", ""),
        },
    };
    public override bool UsesMouse => true;
    public override int WinsNeeded => 2;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;

    const float Dt = 1f / 60f;

    static Tightrope current; // the newest one

    WireSim sim; // null for the joiner
    Brain brain;
    WireStream stream;
    WireView view;
    readonly WireState now = new WireState();
    readonly WireState before = new WireState(), after = new WireState(); // the last two steps
    readonly Pad[] pads = new Pad[2];
    float leftover;
    float[] sent;
    bool ended;

    // What the joiner presses, as it's sent: how they move, how often they have swung each way (counted, so that none is lost), and which sides
    // they hold a block on: 1 for left, 2 for right, 3 for both.
    readonly float[] mine = new float[5];
    Vector2 theirMove;
    int theirLeft = -1, theirRight = -1, theirBlock;

    public override void BuildWorld()
    {
        current = this;
        view = new WireView(transform);
        if (NetSession.Mode == NetSession.Role.Client)
        {
            stream = new WireStream();
            now.Take(new WireSim(1), 0f); // something to look at until the host is heard
            view.Update(now, 0f);
            view.Forget();
            return;
        }

        int seed = Random.Range(1, 1000000);
        sim = new WireSim(seed);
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
        Resources.UnloadUnusedAssets();
    }

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than tipping people over.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            bool going = IsPlaying || HasResult; // whoever lost still has a way to go
            if (going) Run(dt);
            after.Take(sim, going ? Time.timeScale : 0f);
            now.Blend(before, after, leftover / Dt); // screens are often quicker than the rules
        }
        else
        {
            Press();
            if (!stream.Sample(now, dt)) return;
        }
        view.Update(now, dt);
        base.Update();
    }

    void Run(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            if (sim.Outcome != 0) { pads[i] = default; continue; }
            if (i == 1 && NetSession.Mode == NetSession.Role.Host)
            {
                pads[i].Move = theirMove;
                pads[i].BlockLeft = (theirBlock & 1) != 0; pads[i].BlockRight = (theirBlock & 2) != 0;
                continue;
            }
            if (i == 1 && brain != null) continue;
            var s = Controls.LocalStaff(Controls.SoloMachine ? -1 : i);
            // Whatever was pressed since the last step still counts.
            pads[i] = new Pad { Move = s.Move, Left = pads[i].Left || s.Left, Right = pads[i].Right || s.Right, BlockLeft = s.BlockLeft, BlockRight = s.BlockRight };
        }
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            if (brain != null && sim.Outcome == 0) pads[1] = brain.Think(Dt);
            before.Take(sim, 1f);
            int heard = sim.MomentCount;
            sim.Step(pads[0], pads[1], Dt);
            for (int i = 0; i < 2; i++) pads[i].Left = pads[i].Right = false;
            for (; heard < sim.MomentCount; heard++)
            {
                var kind = sim.Moments[heard % WireSim.Kept].Kind;
                if (kind == Happening.Hit || kind == Happening.Clash || kind == Happening.Block) SlowMo.Play(0.2f, 0.05f); // it lands
                else if (kind == Happening.Fall) SlowMo.Play(0.4f, 0.7f);
            }
        }
    }

    protected override void Tick()
    {
        if (sim == null) return;
        TimeLeft = Mathf.Max(0.01f, sim.Clock); // the rules decide what happens when it runs out: see WireSim
        if (sim.Outcome == 0 || ended) return;
        // Let them fall a little first.
        if (Mathf.Max(sim.Walkers[0].Fallen, sim.Walkers[1].Fallen) is var fallen && fallen >= 0f && fallen < Rules.FallTime) return;
        ended = true;
        DeclareWinner(sim.Outcome == 3 ? -1 : sim.Outcome - 1);
    }

    // ---------------------------------------------------------------- online

    /// <summary>Joiner: takes down what is pressed.</summary>
    void Press()
    {
        var s = Controls.LocalStaff(-1);
        mine[0] = s.Move.x; mine[1] = s.Move.y;
        if (s.Left) mine[2]++;
        if (s.Right) mine[3]++;
        mine[4] = (s.BlockLeft ? 1 : 0) + (s.BlockRight ? 2 : 0);
    }

    public override float[] JoinerData() => stream != null ? mine : null;

    public override void JoinerSent(float[] data)
    {
        if (data == null || data.Length != mine.Length) return;
        theirMove = new Vector2(Mathf.Clamp(data[0], -1f, 1f), Mathf.Clamp(data[1], -1f, 1f));
        theirBlock = Mathf.RoundToInt(data[4]);
        bool left = More(data[2], ref theirLeft), right = More(data[3], ref theirRight);
        if (!IsPlaying) return; // a click before the start isn't a swing
        pads[1].Left |= left;
        pads[1].Right |= right;
    }

    /// <summary>Whether a count went up. A jump, or a step back, is one from the round before: it only says where to go on from.</summary>
    static bool More(float count, ref int last)
    {
        int n = Mathf.RoundToInt(count), was = last;
        last = n;
        return was >= 0 && n > was && n - was < 5;
    }

    public override float[] HudData() => sent = after.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
