using UnityEngine;

/// <summary>
/// Pausing. Esc (or Start on a gamepad) opens a menu over the round and time stands still until it is closed.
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

    /// <summary>The round is standing still because of a pause menu, or about to go on.</summary>
    public static bool Paused => Instance != null && (Instance.menuOpen || Instance.pausedBy != 0 || Instance.resumeIn > 0f);

    /// <summary>The pause menu is open on this machine.</summary>
    public static bool MenuOpen => Instance != null && Instance.menuOpen;

    /// <summary>Every menu is closed and the round is about to go on.</summary>
    bool Resuming => !menuOpen && pausedBy == 0 && resumeIn > 0f;

    /// <summary>There is a round on screen, which is what can be paused.</summary>
    bool InRound => phase == Phase.Briefing || phase == Phase.Countdown || phase == Phase.Playing || phase == Phase.Result;

    /// <summary>Called from Update during a round.</summary>
    void PauseKeys()
    {
        if (Controls.PausePressed())
        {
            if (menuOpen && menuSettings) ShowPauseSettings(false);
            else SetPauseMenu(!menuOpen);
        }
        else if (menuOpen) FocusKeys();
    }

    void SetPauseMenu(bool open)
    {
        menuOpen = open;
        if (open) ShowPauseSettings(false);
    }

    void ShowPauseSettings(bool show)
    {
        menuSettings = show;
        UI.FocusFirst();
    }

    void EndPause()
    {
        menuOpen = false;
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
        Controls.Freeze(Paused);
    }

    static int ResumeCount(float left) => Mathf.CeilToInt(left / ResumeSeconds * ResumeCounts);

    // ------------------------------------------------------------------ drawing

    void DrawPauseMenu(float w, float h)
    {
        UI.Fill(new Rect(0, 0, w, h), new Color(0.02f, 0.02f, 0.05f, 0.72f));
        var card = new Rect(w / 2 - 320, h / 2 - 350, 640, 700);
        UI.Panel(card, UI.Dark);
        UI.Panel(new Rect(card.x, card.y, card.width, 8), UI.Accent);
        UI.Text(new Rect(card.x, card.y + 34, card.width, 90), menuSettings ? "SETTINGS" : "PAUSED", 72, Color.white, TextAnchor.MiddleCenter, true, 3);

        var r = new Rect(card.x + 50, card.y + 150, card.width - 100, card.height - 190);
        if (menuSettings)
        {
            DrawSettings(r);
            if (UI.Button(new Rect(r.x, r.yMax - 60, r.width, 60), "BACK", UI.Accent, false, 24, true)) ShowPauseSettings(false);
            return;
        }

        string score = $"{UI.Colored(Scores[0].ToString(), Make.PlayerColors[0])} : {UI.Colored(Scores[1].ToString(), Make.PlayerColors[1])}";
        UI.Text(new Rect(r.x, r.y - 26, r.width, 40), $"{(hudScenario != null ? hudScenario.Title : "")}  ·  round {round}  ·  {score}", 26, Color.white, TextAnchor.MiddleCenter, true, 1);
        float y = r.y + 60;
        const float step = 110f, inset = step * UI.Lean; // each a bit further left than the last, along the same slant
        if (UI.Button(new Rect(r.x + inset, y, r.width, 90), "RESUME", UI.Accent, false, 36, true)) SetPauseMenu(false);
        if (UI.Button(new Rect(r.x, y + step, r.width, 90), "SETTINGS", UI.Accent, false, 36, true)) ShowPauseSettings(true);
        if (UI.Button(new Rect(r.x - inset, y + step * 2f, r.width, 90), "QUIT TO MENU", UI.Danger, false, 36, true)) { ReturnToMenu(""); return; }
        string note = IsHost && !NetSession.Instance.PeerConnected ? "Player 2 is disconnected"
                    : OtherPaused ? "Your rival has paused too"
                    : IsHost || IsClient ? "Your rival is waiting" : "Esc to resume";
        UI.Text(new Rect(r.x, r.yMax - 40, r.width, 36), note, 22, UI.Muted, TextAnchor.MiddleCenter, false, 1);
    }

    /// <summary>Someone else's pause menu is open.</summary>
    bool OtherPaused => (pausedBy & ~(IsClient ? 2 : 1)) != 0;

    /// <summary>Standing still, with no menu on this machine: the other player's pause, or the countdown after one.</summary>
    void DrawPaused(float w, float h)
    {
        UI.Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, OtherPaused ? 0.6f : 0.35f));
        if (OtherPaused)
        {
            var r = new Rect(w / 2 - 520, h / 2 - 90, 1040, 180);
            UI.Panel(r, UI.Dark);
            UI.Text(new Rect(r.x, r.y + 20, r.width, 80), $"{Make.PlayerName(IsClient ? 0 : 1).ToUpper()} PAUSED THE GAME", 44, UI.Accent);
            UI.Text(new Rect(r.x, r.y + 95, r.width, 50), "It goes on when they come back  ·  Esc for the menu", 26, UI.Muted, TextAnchor.MiddleCenter, false, 1);
        }
        else if (Resuming)
        {
            float t = resumeIn / ResumeSeconds * ResumeCounts, beat = t - Mathf.Floor(t);
            UI.Text(new Rect(0, h / 2 - 200, w, 400), ResumeCount(resumeIn).ToString(), Mathf.RoundToInt(180 + 60 * beat * beat), UI.Accent, TextAnchor.MiddleCenter, true, 5);
        }
    }
}
