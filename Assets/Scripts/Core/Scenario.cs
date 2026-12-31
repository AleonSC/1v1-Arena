using UnityEngine;

/// <summary>
/// Base class for every 1v1 scenario (one round of the match).
///
/// To add a new scenario:
///   1. Create a class that inherits Scenario.
///   2. Build its world (cameras, lights, players...) in BuildWorld(), parented under `transform`
///      so everything is cleaned up automatically when the round ends.
///   3. Only let players act while IsPlaying is true.
///   4. Call DeclareWinner(0 or 1) when someone wins, or DeclareWinner(-1) for a draw.
///   5. Add the type to GameManager.ScenarioTypes.
///   6. Explain it in Briefing: how to win, the rules and the controls.
///   7. Say its genre and how complex it is in GameFacts, for the menu.
///   8. (Optional) HUD: put the numbers in HudData() and draw them in DrawHud().
///   9. (Optional) Bot: override BotThink() so solo players have an opponent.
/// Online play needs nothing extra: the host mirrors everything under `transform` to the client
/// (or see BuiltByJoiner for scenarios with their own models).
/// </summary>
public abstract class Scenario : MonoBehaviour
{
    public abstract string Title { get; }
    /// <summary>How to win, the rules and the controls, for the window between rounds and the pause menu.</summary>
    public abstract Briefing Briefing { get; }
    /// <summary>
    /// How many rounds of it win the game. 2 is best of three. Everything in here is about a single round: GameManager keeps count,
    /// and makes a new one of these for the next, with nothing left over from the last (see GameManager.Bouts.cs).
    /// </summary>
    public virtual int WinsNeeded => 1;
    /// <summary>In seconds, for one round.</summary>
    public virtual float TimeLimit => 60f;
    /// <summary>No time limit: the round runs until someone wins. The HUD timer counts up instead.</summary>
    public virtual bool Endless => false;
    /// <summary>False while there is nothing for the HUD timer to say, such as once time is up but the points are still being counted.</summary>
    public virtual bool ShowsClock => true;
    /// <summary>Both players agreed to hard mode, in a game that has one (see Briefing.HardMode). Set by GameManager on both machines, by the time the countdown starts: not known yet in BuildWorld().</summary>
    public bool Hard { get; set; }

    public bool IsPlaying { get; private set; }
    /// <summary>Everyone is ready and the 3-2-1 is running. Until then the briefing covers the world. Set by GameManager.</summary>
    public bool CountingDown { get; set; }
    /// <summary>In seconds: something to see between everyone being ready and the 3-2-1, or 0. Everyone can skip it (see GameManager.Intro.cs). A film in place of the 3-2-1 is Intro.</summary>
    public virtual float IntroSeconds => 0f;
    public const float IntroOver = 1e9f;
    /// <summary>How far into it we are, on both machines: below 0 before it, IntroOver after it. Set by GameManager.</summary>
    public float IntroAt { get; set; } = -1f;
    /// <summary>Drawn over the intro, under the line that says how to skip it (from OnGUI, in UI's coordinates).</summary>
    public virtual void DrawOpening() { }
    /// <summary>The intro fades to black at its end, so the 3-2-1 comes up out of black.</summary>
    public virtual bool IntroEndsInBlack => false;
    /// <summary>Counts down by itself, and on below 0 if the round is Endless. Set it in Tick() if the scenario keeps its own clock.</summary>
    public float TimeLeft { get; protected set; }
    public float Elapsed => TimeLimit - TimeLeft;
    /// <summary>0..1 progress through the round's time limit.</summary>
    public float Progress => Mathf.Clamp01(Elapsed / TimeLimit);

    public bool HasResult { get; private set; }
    /// <summary>0 = Player 1, 1 = Player 2, -1 = draw.</summary>
    public int Result { get; private set; } = -1;

    /// <summary>What the round was worth to a player, once it has a result. It may be less than nothing, but nobody's score goes below 0.</summary>
    public virtual int Points(int player) => Result == player ? 1 : 0;

    /// <summary>
    /// Not one of the mini-games: it isn't on the TV, turns up between them now and then (see GameManager.NextRound) and doesn't
    /// count as a round won or lost.
    /// </summary>
    public virtual bool Wildcard => false;
    /// <summary>What the result says instead of who has won. Null: that. For both machines, so only from what HudData() brings.</summary>
    public virtual string Verdict => null;

    /// <summary>Create the scenario's world. Called once, before the briefing: play may start much later.</summary>
    public abstract void BuildWorld();

    /// <summary>
    /// This is another round of a game that takes several: take over what the players have chosen in the one before. Not called
    /// on the joiner's machine. Comes right after BuildWorld(), and the 3-2-1 right after this.
    /// </summary>
    public virtual void Follow(Scenario last) { }

    /// <summary>Called every frame while the round is live.</summary>
    protected virtual void Tick() { }

    /// <summary>
    /// Numbers your HUD needs (health, kills...). Sent to the online client every snapshot.
    /// Keep DrawHud driven ONLY by this data so it looks the same on both machines.
    /// </summary>
    public virtual float[] HudData() => null;

    /// <summary>
    /// For worlds the Mirror can't stream (custom models, very fast action): the joiner runs BuildWorld() too and
    /// poses the result from HudData(), which it gets through Mirrored(). The Mirror sends nothing.
    /// </summary>
    public virtual bool BuiltByJoiner => false;

    /// <summary>False while it wants the whole screen for itself, as for an intro: then the arena's score isn't drawn over it. Asked on both machines.</summary>
    public virtual bool ShowsScore => true;

    /// <summary>How far away things still get shadows. The shorter, the sharper.</summary>
    public virtual float ShadowDistance => 60f;

    /// <summary>Draw the scenario's HUD with IMGUI from HudData(). Called by GameManager.OnGUI.</summary>
    public virtual void DrawHud(float[] data) { }

    /// <summary>The scenario draws the 3, 2, 1 itself, in DrawCountdown(), and there's no "GO!".</summary>
    public virtual bool OwnCountdown => false;
    /// <summary>`left`: seconds until the round starts. On both machines, right after DrawHud.</summary>
    public virtual void DrawCountdown(float left) { }

    /// <summary>The arena doesn't count down at all: the round begins as soon as everyone is ready, and the scenario has something to do first. It counts down by itself after that. See LastTwoStanding.cs.</summary>
    public virtual bool StartsAtOnce => false;

    /// <summary>In seconds: a film of its own before every round, in place of the 3, 2, 1 and the "GO!". 0: it has none. See PostHaste.cs.</summary>
    public virtual float Intro => 0f;
    /// <summary>What is left of the countdown once the film (Intro) has been skipped.</summary>
    public virtual float IntroSkipsTo => 0f;
    /// <summary>Seconds until the round starts, while the 3, 2, 1 or the film is on; 0 before and after. Set by GameManager on both machines, on the joiner's with every snapshot.</summary>
    public float StartsIn { get; set; }
    /// <summary>What is written over the film, right after DrawHud. `round`: which one it is, in capitals.</summary>
    public virtual void DrawIntro(string round) { }

    /// <summary>
    /// Joiner only: a snapshot arrived with this HudData(). For scenarios that draw their own world on both
    /// machines instead of leaving it to the Mirror. Copy what you need: the array is reused.
    /// </summary>
    public virtual void Mirrored(float[] data) { }

    /// <summary>
    /// Joiner only: numbers to send to the host every frame along with the usual buttons, for a scenario that runs ahead of the
    /// host's word (see AirHockey). Null: nothing. Hand over an array and leave it alone until the next call.
    /// </summary>
    public virtual float[] JoinerData() => null;
    /// <summary>Host only: the joiner's JoinerData() has arrived. It may still be from the round before.</summary>
    public virtual void JoinerSent(float[] data) { }

    /// <summary>
    /// Host only: how far Player 2 has turned (Controls.Fps(1).Look, added up) without a step having used it yet. For a scenario
    /// that says in HudData() which way they look and steps at a pace of its own: the joiner sees themselves turn at once, and has
    /// to know how much of that is in what they were sent (see NetSession.LookOffset).
    /// </summary>
    public virtual Vector2 Unturned => Vector2.zero;

    /// <summary>
    /// AI for "vs Bot" mode: return the buttons the bot holds this frame (use Bot.Bit / Bot.Dir / Bot.Tap,
    /// and Bot.Skill for difficulty). Default: the bot stands still.
    /// </summary>
    public virtual int BotThink(int player) => 0;

    /// <summary>AI for first-person scenarios (read via Controls.Fps). Default: no input.</summary>
    public virtual FpsInput BotFps(int player) => default(FpsInput);

    /// <summary>True for mouse-look scenarios: the cursor is locked while the round runs.</summary>
    public virtual bool UsesMouse => false;

    /// <summary>Who wins when the timer runs out. Default: draw.</summary>
    protected virtual int DecideOnTimeout() => -1;

    public virtual void StartRound()
    {
        TimeLeft = TimeLimit;
        CountingDown = false;
        IsPlaying = true;
    }

    protected void DeclareWinner(int player)
    {
        if (!IsPlaying) return;
        IsPlaying = false;
        Result = player;
        HasResult = true;
    }

    protected virtual void Update()
    {
        if (!IsPlaying) return;
        TimeLeft = Endless ? TimeLeft - Time.deltaTime : Mathf.Max(0f, TimeLeft - Time.deltaTime);
        Tick();
        if (IsPlaying && TimeLeft <= 0f && !Endless) DeclareWinner(DecideOnTimeout());
    }
}
