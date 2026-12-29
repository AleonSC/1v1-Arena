using UnityEngine;

/// <summary>
/// Games that are best of three (see Scenario.WinsNeeded). After a round that doesn't decide it, a stripe says who has won it, and
/// behind a fade to black the whole world is put up again: same game, same rules, nothing left over from the round before.
/// Then comes the 3-2-1, without the window that explains the game. The match only hears of whoever wins in the end.
/// Bouts.cs keeps count.
/// </summary>
public partial class GameManager
{
    const float IntervalSeconds = 2.4f, FadeSeconds = 0.4f;

    readonly Bouts bouts = new Bouts();

    /// <summary>One round of the game is over, and the next hasn't begun.</summary>
    bool BetweenBouts => phase == Phase.Interval || phase == Phase.Countdown && bouts.Round > 1;

    void OpenInterval()
    {
        Sfx.Play(lastResult >= 0 ? Sound.Win : Sound.Bump, 0.7f);
        phase = Phase.Interval;
        phaseTimer = IntervalSeconds;
    }

    void NextBout()
    {
        var last = current;
        DestroyCurrent(); // it's there until the end of this frame
        bouts.Next();
        Build(last.GetType());
        current.Follow(last);
        current.Hard = last.Hard; // they aren't asked again
        CountDown();
    }

    // ------------------------------------------------------------------ on screen

    void DrawInterval(float w, float h)
    {
        var c = lastResult >= 0 ? Pixel.Team[lastResult] : Pixel.Plum;
        if (!ResultBand(w, h, IntervalSeconds - phaseTimer, c, out var band)) return;
        string who = lastResult < 0 ? $"ROUND {bouts.Round} IS A DRAW" : $"{Make.PlayerName(lastResult).ToUpper()} WINS ROUND {bouts.Round}";
        Pixel.Title(new Rect(0, band.y + 30, w, 100), who, Pixel.Fitting(who, w - 120f, 80));
        string stands = $"{UI.Colored(bouts.Won[0].ToString(), Pixel.TeamInk[0])} : {UI.Colored(bouts.Won[1].ToString(), Pixel.TeamInk[1])}";
        string next = bouts.Decider ? "The next one decides it" : lastResult < 0 ? "Nobody gets it" : $"First to {bouts.Needed}";
        UI.Pixels(new Rect(0, band.y + 146, w, 50), stands + "  ·  " + next, 47, Color.white);
    }

    const float ClockWide = 140f, ClockHigh = 50f, ClockGap = 8f, PipStep = 38f;
    /// <summary>How much room the rounds won take up on either side of the clock.</summary>
    float PipsWide => bouts.Needed > 1 ? PipStep * bouts.Needed + 22f : 0f;

    /// <summary>Who has won how many rounds of this game: a row of dots for each, on either side of the clock. clock: it's there, or else there's room for a word.</summary>
    void DrawBouts(Rect at, bool clock)
    {
        if (!clock)
        {
            Pixel.Box(at);
            UI.Pixels(at, "BEST OF " + Bouts.BestOf(bouts.Needed), 28, Pixel.Mist);
        }
        for (int p = 0; p < 2; p++)
        {
            float way = p == 0 ? -1f : 1f, from = at.width / 2f + ClockGap;
            Pixel.Box(new Rect(at.center.x + way * (from + PipsWide / 2f) - PipsWide / 2f, at.y, PipsWide, at.height));
            for (int i = 0; i < bouts.Needed; i++) // the first is next to the clock
            {
                var dot = new Vector2(at.center.x + way * (from + 11f + PipStep * (i + 0.5f)), at.center.y);
                bool news = phase == Phase.Interval && lastResult == p && i == bouts.Won[p] - 1; // it blinks
                bool lit = i < bouts.Won[p] && !(news && Pixel.Tick(0.4f));
                Pixel.Disc(dot, 14f, Pixel.Ink);
                Pixel.Disc(dot, 10f, lit ? Pixel.TeamInk[p] : Color.Lerp(Pixel.Team[p], Pixel.Ink, 0.75f));
            }
        }
    }
}
