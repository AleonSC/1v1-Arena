using Flesh;
using Flesh.Sim;
using UnityEngine;

/// <summary>
/// A sword fight seen from the side, with no attack button and no hit points. You move the point of a heavy sword; what it does
/// depends on where the steel really lands, at what angle and how fast. Whatever it touches inside the body stops working.
///
/// The game itself is in Sim/ (no scene objects, 600 steps a second); everything on screen is in FleshView. Between them goes a
/// FleshState, which is also what online play sends, so the joiner draws the fight itself. A playable mockup of the same rules, for
/// a browser, is in Mockups/SwordDuel.
/// </summary>
public class FleshWound : Scenario
{
    public override string Title => "Flesh Wound";
    public override Briefing Briefing => new Briefing
    {
        View = "From the side",
        Goal = "Put your rival down with a sword, twice.",
        TimeUp = "Whoever has lost less blood wins the bout",
        Rules = new[]
        {
            ("Blade", "There's no attack button. Swing through them to cut, push the point at them to stab. Speed makes it go deep."),
            ("Wounds", "What the steel reaches stops working: tendons weaken the arm, muscles the legs, arteries bleed."),
            ("Block", "Blades and shields stop only what really hits them. The half near your hilt holds best."),
            ("Stuck", "A blade that goes deep or bites into bone sticks. Flick the mouse hard, over and over, to wrench it free."),
            ("Joints", "A knee or elbow forced the wrong way hard enough breaks."),
            ("Breath", "Swinging, lunging, blocking and holding the shield up all cost breath."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Point the sword", "[Mouse]", "[I] [J] [K] [L]", "[Right stick]"),
            new Briefing.Binding("Step", "[A] [D]", "[Left] [Right]", "[Left stick]"),
            new Briefing.Binding("Hand up, hand down", "[W] [S]", "[Up] [Down]", "[Left stick]"),
            new Briefing.Binding("Shield up", "Hold [Right click]", "Hold [O]", "Hold [LT]"),
            new Briefing.Binding("Lunge, spring back", "[Click]", "[Enter]", "[RT]"),
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => (float)Rules.Seconds;
    public override bool BuiltByJoiner => true;

    /// <summary>Where someone points, from where they stand: metres along the floor, and height.</summary>
    sealed class Aim
    {
        const float PerDegree = 0.034f; // metres
        const float Back = -0.9f, Ahead = 2.2f, Top = 2.6f;
        readonly float face;
        bool stick;
        public Vector2 At;

        public Aim(float face) { this.face = face; At = Rest; }
        Vector2 Rest => new Vector2(1.3f * face, 1.3f);

        public void Move(SwordInput i, float dt)
        {
            if (i.Stick.sqrMagnitude > 0.02f) stick = true; else if (i.Point != Vector2.zero) stick = false;
            // The stick points the sword from the chest, and lets it come back to guard.
            if (stick) At = Vector2.Lerp(At, Vector2.Lerp(Rest, new Vector2(0.2f * face, 1.3f) + i.Stick * 1.45f, Mathf.Clamp01(i.Stick.magnitude * 2f)), 1f - Mathf.Exp(-dt * 30f));
            else At += i.Point * PerDegree;
            At = new Vector2(Mathf.Clamp(At.x * face, Back, Ahead) * face, Mathf.Clamp(At.y, 0f, Top));
        }
    }

    Match match; // null for the joiner
    FleshStream stream;
    FleshView view;
    readonly FleshState now = new FleshState();
    readonly Aim[] aims = { new Aim(1f), new Aim(-1f) };
    readonly Vector2?[] shown = new Vector2?[2];
    float[] sent;
    bool heard; // joiner: from the host

    public override void BuildWorld()
    {
        view = new FleshView(transform);
        bool joined = NetSession.Mode == NetSession.Role.Client;
        // The joiner's is only something to look at until the host is heard.
        var one = new Match(Random.Range(1, 1000000), -1, Bot.Active ? Mathf.RoundToInt(Bot.Skill * 2f) : -1);
        now.Take(one, 0f);
        if (joined) stream = new FleshStream(); else match = one;
        Show(0f);
    }

    void OnDestroy() => view?.Drop();

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than sending swords through walls.
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (match != null)
        {
            bool going = IsPlaying || HasResult; // whoever lost still has to fall over
            if (going)
            {
                Steer(dt);
                match.Run(dt);
            }
            now.Take(match, going && dt > 0f ? (float)(Rules.Pace * match.Slow) * Time.timeScale : 0f);
        }
        else
        {
            Press(dt);
            if (stream.Sample(now, dt) && !heard) { heard = true; view.Arrive(); }
        }
        Show(dt);
        base.Update();
    }

    void Show(float dt)
    {
        for (int i = 0; i < 2; i++) shown[i] = view.Mine(i) ? new Vector2(now.Figures[i].X, 0f) + aims[i].At : (Vector2?)null;
        view.Update(now, dt, shown);
    }

    /// <summary>Hands what the players do to their fighters.</summary>
    void Steer(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            if (match.IsBot(i)) continue;
            var pad = match.Duel.Fighters[i].Pad;
            if (i == 1 && NetSession.Mode == NetSession.Role.Host) // it came through JoinerSent
            {
                pad.Dx = theirs.x; pad.Y = theirs.y; pad.Move = theirMove.x; pad.High = theirMove.y; pad.Shield = theirShield;
                pad.Lunge |= theirLunge; theirLunge = false;
                continue;
            }
            var input = IsPlaying ? Controls.LocalSword(Controls.SoloMachine ? -1 : i) : default;
            aims[i].Move(input, dt);
            pad.Dx = aims[i].At.x; pad.Y = aims[i].At.y; pad.Move = input.Move.x; pad.High = input.Move.y; pad.Shield = input.Shield;
            pad.Lunge |= input.Lunge;
        }
    }

    protected override void Tick()
    {
        if (match == null) return;
        TimeLeft = Mathf.Max(0.01f, (float)match.Clock); // the rules decide what happens when it runs out: see Match
        if (match.Over) DeclareWinner(match.Winner);
    }

    // ---------------------------------------------------------------- online

    // What the joiner does, as it's sent. Lunges are counted, so that none is lost.
    readonly float[] mine = new float[6];
    Vector2 theirs = new Vector2(-1.3f, 1.3f), theirMove;
    bool theirShield, theirLunge;
    int lunges = -1;

    /// <summary>Joiner: takes down what is pressed.</summary>
    void Press(float dt)
    {
        var i = Controls.LocalSword(-1);
        aims[1].Move(i, dt);
        mine[0] = aims[1].At.x; mine[1] = aims[1].At.y; mine[2] = i.Move.x; mine[3] = i.Move.y; mine[4] = i.Shield ? 1f : 0f;
        if (i.Lunge) mine[5]++;
    }

    public override float[] JoinerData() => stream != null ? mine : null;

    public override void JoinerSent(float[] data)
    {
        if (match == null || data == null || data.Length != mine.Length) return;
        foreach (float v in data) if (float.IsNaN(v) || float.IsInfinity(v)) return;
        theirs = new Vector2(Mathf.Clamp(data[0], -3f, 3f), Mathf.Clamp(data[1], -1f, 4f));
        theirMove = new Vector2(Mathf.Clamp(data[2], -1f, 1f), Mathf.Clamp(data[3], -1f, 1f));
        theirShield = data[4] > 0.5f;
        // A jump, or a step back, is a count from the round before: it only says where to go on from.
        int count = Mathf.RoundToInt(data[5]), more = count - lunges;
        if (lunges >= 0 && more > 0 && more < 5 && IsPlaying) theirLunge = true;
        lunges = count;
    }

    public override float[] HudData() => sent = now.Write(sent);
    public override void Mirrored(float[] data) => stream?.Add(data);

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
