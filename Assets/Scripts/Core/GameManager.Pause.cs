using UnityEngine;

/// <summary>
/// Pausing. Esc (or Start on a gamepad) opens a menu over the round and time stands still until it is closed.
/// It explains the game again: how to win, the rules and the controls, as before the round (see DrawGameCard). Its keys can be
/// moved from here too, for that game only: see GameManager.Keys.cs.
///
/// Online, either player can pause, and the round waits until both menus are closed. The host decides: the joiner only
/// tells it whether their menu is open (see NetSession.SendPaused), and hears back who is pausing.
/// </summary>
public partial class GameManager
{
    const float ResumeSeconds = 1.5f; // time to get your hands back on the keys: 3, 2, 1
    const int ResumeCounts = 3;

    bool menuOpen, menuSettings; // the pause menu on this machine, and whether it shows its settings
    byte pausedBy;               // one bit per player whose menu is open
    float resumeIn;              // the countdown after a pause. Full until the last menu closes

    /// <summary>What opens and closes the pause menu, on whatever was used last.</summary>
    static string PauseKey => Controls.OnPad ? "Start" : "Esc";

    /// <summary>The round is standing still because of a pause menu, or about to go on.</summary>
    public static bool Paused => Instance != null && (Instance.menuOpen || Instance.pausedBy != 0 || Instance.resumeIn > 0f);

    /// <summary>The pause menu is open on this machine.</summary>
    public static bool MenuOpen => Instance != null && Instance.menuOpen;

    /// <summary>Every menu is closed and the round is about to go on.</summary>
    bool Resuming => !menuOpen && pausedBy == 0 && resumeIn > 0f;

    /// <summary>There is a round on screen, or what comes before the first: that's what can be paused.</summary>
    bool InRound => phase == Phase.FaceOff || phase == Phase.Briefing || phase == Phase.Intro || phase == Phase.Countdown || phase == Phase.Playing || phase == Phase.Interval || phase == Phase.Result;

    /// <summary>Called from Update during a round.</summary>
    void PauseKeys()
    {
        if (NetSession.Watching) { WatchKeys(); return; }
        if (menuOpen && menuKeys && asking != null) { ListenForKey(); return; }
        if (Controls.PausePressed())
        {
            if (menuOpen && menuKeys) ShowPauseKeys(false);
            else if (menuOpen && menuSettings) ShowPauseSettings(false);
            else SetPauseMenu(!menuOpen);
        }
        else if (menuOpen) FocusKeys();
    }

    void SetPauseMenu(bool open)
    {
        menuOpen = open;
        ShowPauseKeys(false);
        if (open) ShowPauseSettings(false);
    }

    void ShowPauseSettings(bool show)
    {
        menuSettings = show;
        UI.FocusFirst();
    }

    void EndPause()
    {
        menuOpen = menuKeys = false;
        asking = null;
        pausedBy = 0;
        resumeIn = 0f;
        Controls.Freeze(false);
    }

    /// <summary>waiting: the round can't go on for another reason, and counts down after it just the same.</summary>
    void UpdatePause(bool waiting)
    {
        if (!InRound) { EndPause(); return; }
        if (!IsClient)
        {
            pausedBy = (byte)((menuOpen ? 1 : 0) | (IsHost && NetSession.RemotePaused ? 2 : 0));
            if (pausedBy != 0 || waiting) resumeIn = phase == Phase.Playing ? ResumeSeconds : 0f; // before a round there is another countdown
            else if (resumeIn > 0f)
            {
                if (resumeIn == ResumeSeconds || ResumeCount(resumeIn) != ResumeCount(resumeIn - Time.unscaledDeltaTime) && resumeIn > Time.unscaledDeltaTime) Sfx.Play(Sound.Beep, 0.7f);
                resumeIn = Mathf.Max(0f, resumeIn - Time.unscaledDeltaTime);
            }
        }
        if (NetSession.Watching) Controls.Idle();
        else Controls.Freeze(Paused);
    }

    static int ResumeCount(float left) => Mathf.CeilToInt(left / ResumeSeconds * ResumeCounts);

    // ------------------------------------------------------------------ drawing

    void DrawPauseMenu(float w, float h)
    {
        Pixel.Dim(w, h, 0.75f);
        DrawScoreboard(w); // again, on top of the shade
        if (menuSettings)
        {
            var r = Card(w, h, 640f, 754f, "SETTINGS");
            DrawSettings(r);
            if (Pixel.Button(new Rect(r.x, r.yMax - 60, r.width, 60), "BACK")) ShowPauseSettings(false);
            return;
        }
        if (menuKeys && hudScenario != null) { DrawPauseKeys(); return; }

        var bar = DrawGameCard(stranded ? Make.PlayerName(1) + " is disconnected"
                             : OtherPaused ? "Your rival has paused too"
                             : IsHost || IsClient ? "Your rival is waiting" : PauseKey + " to resume");
        int count = hudScenario != null ? 4 : 3; // before the first round there's no game yet
        bool resume = Pixel.Button(Split(bar, 0, count), "RESUME", 56);
        bool keys = count == 4 && Pixel.Button(Split(bar, 1, count), "KEYS", 56);
        bool settings = Pixel.Button(Split(bar, count - 2, count), "SETTINGS", 56);
        bool quit = Pixel.Button(Split(bar, count - 1, count), "LEAVE MATCH", 56, danger: true);
        UI.Fit(1f); // back to full size
        if (resume) SetPauseMenu(false);
        else if (keys) ShowPauseKeys(true);
        else if (settings) ShowPauseSettings(true);
        else if (quit) LeaveMatch();
    }

    /// <summary>Someone else's pause menu is open.</summary>
    bool OtherPaused => (pausedBy & ~(NetSession.Watching ? 0 : IsClient ? 2 : 1)) != 0;

    /// <summary>Standing still, with no menu on this machine: the other player's pause, or the countdown after one.</summary>
    void DrawPaused(float w, float h)
    {
        Pixel.Dim(w, h, OtherPaused ? 0.65f : 0.4f);
        if (OtherPaused)
        {
            DrawScoreboard(w);
            var bar = DrawGameCard(PauseKey + (NetSession.Watching ? " to get up" : " for the menu"));
            string who = Make.PlayerName(NetSession.Watching ? (pausedBy & 1) != 0 ? 0 : 1 : IsClient ? 0 : 1).ToUpper();
            Pixel.Title(new Rect(bar.x, bar.y, bar.width, 46), $"{who} PAUSED THE GAME", 32);
            UI.Pixels(new Rect(bar.x, bar.y + 52, bar.width, 40), "It goes on when they come back", 37, Pixel.Mist);
            UI.Fit(1f); // back to full size
        }
        else if (Resuming)
        {
            float t = resumeIn / ResumeSeconds * ResumeCounts;
            Pixel.Title(new Rect(0, h / 2 - 200, w, 400), ResumeCount(resumeIn).ToString(), Popping(t, 180));
        }
    }

    /// <summary>How large the number of a countdown is: it starts out larger every second, and shrinks a step at a time.</summary>
    static int Popping(float left, int size)
    {
        float beat = left - Mathf.Floor(left);
        return size + 24 * Mathf.RoundToInt(3f * beat * beat);
    }
}
