using UnityEngine;

/// <summary>
/// What some games show between the window that explains them and the 3-2-1 (see Scenario.IntroSeconds). The scenario draws and
/// sounds all of it by Scenario.IntroAt, with nothing else on the screen. It can be skipped with the ready button: online that takes
/// both players. The host keeps the clock (phaseTimer), and the others run along by themselves in between what they hear.
/// A film in place of the 3-2-1 (see Scenario.Intro) is skipped the same way.
/// </summary>
public partial class GameManager
{
    const float IntroDeaf = 0.5f; // the press that made everyone ready doesn't skip it as well

    float introAt;  // the clock, as it's shown here
    float introCut; // seconds left of the fade from black after it was skipped

    /// <summary>Everyone is ready.</summary>
    void OpenRound()
    {
        if (current.IntroSeconds <= 0f || Touring) { CountDown(); return; }
        ready[0] = false;
        ready[1] = Bot.Active; // it never minds
        phase = Phase.Intro;
        phaseTimer = current.IntroSeconds;
    }

    void TickIntro()
    {
        phaseTimer -= Mathf.Min(Time.deltaTime, 0.1f); // a hitch doesn't leave any of it out
        if (AskedToSkip(current.IntroSeconds - phaseTimer) || phaseTimer <= 0f) CountDown();
    }

    /// <summary>Takes the players' presses while something that can be skipped is on. True once everyone has asked.</summary>
    /// <param name="on">How long it has been on.</param>
    bool AskedToSkip(float on)
    {
        for (int p = 0; p < 2; p++)
        {
            if (ready[p] || on < IntroDeaf || !Controls.ActionPressed(p)) continue;
            ready[p] = true;
            if (!Online) ready[1 - p] = true;
            Sfx.Play(Sound.Click, 0.6f);
        }
        return ready[0] && ready[1];
    }

    /// <summary>Every frame, on every machine: tells the scenario how far it is.</summary>
    void StepIntro()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        introCut = Mathf.Max(0f, introCut - dt);
        if (hudScenario == null) return;
        if (phase != Phase.Intro)
        {
            if (hudScenario.IntroAt >= 0f && hudScenario.IntroAt < hudScenario.IntroSeconds - 0.5f) introCut = FadeSeconds;
            hudScenario.IntroAt = phase < Phase.Intro ? -1f : Scenario.IntroOver;
            return;
        }
        float now = hudScenario.IntroSeconds - phaseTimer;
        if (!IsClient || hudScenario.IntroAt < 0f) introAt = now;
        else
        {
            if (!Paused) introAt += dt;
            introAt = Mathf.Abs(now - introAt) > 0.3f ? now : Mathf.MoveTowards(introAt, now, dt * 0.25f);
        }
        hudScenario.IntroAt = Mathf.Max(0f, introAt);
    }

    void DrawIntro(float w, float h)
    {
        if (hudScenario != null) hudScenario.DrawOpening();
        if (introAt >= IntroDeaf) DrawSkip(w, h);
    }

    /// <summary>The line that says how to skip, and who already wants to.</summary>
    void DrawSkip(float w, float h)
    {
        if (NetSession.Watching || Paused || stranded) return;
        int me = IsClient ? 1 : 0;
        string says = Online && ready[me] ? $"Waiting for {Make.PlayerName(1 - me)} to skip too" : (Online && !Bot.Active && ready[1 - me] ? Make.PlayerName(1 - me) + " wants to skip  ·  " : "") + (Controls.OnPad ? "A: skip" : "Space: skip");
        Pixel.Say(new Rect(w - 660f, h - 50f, 640f, 38f), says, 28, Pixel.Mist, TextAnchor.MiddleRight);
    }
}
