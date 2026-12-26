using System;

/// <summary>
/// What the window between rounds, the pause menu and the ! on the TV say about a game (see GameManager.Briefing.cs). People read it
/// with a round waiting, so be brief: one sentence for the goal, at most five rules of a line or two, and ten controls. Leave out
/// what the game itself shows or says in time. The details go in README.md.
/// </summary>
public sealed class Briefing
{
    /// <summary>"First person", "Top-down"...</summary>
    public string View = "";
    /// <summary>How to win.</summary>
    public string Goal = "";
    /// <summary>What happens when the time runs out. Not shown for endless games.</summary>
    public string TimeUp = "";
    /// <summary>What a newcomer has to know, most important first.</summary>
    public (string Name, string Text)[] Rules = Array.Empty<(string, string)>();
    public Binding[] Controls = Array.Empty<Binding>();
    /// <summary>Each player gets a role with controls of its own, but not yet who gets which: Controls has only what both can do.</summary>
    public bool RolesToCome;
    /// <summary>What hard mode does to this game, in one line. Leave it out if the game has none. With it comes a skull that both players have to light.</summary>
    public string HardMode = "";
    /// <summary>The rules it adds. They take the place of the others as soon as someone lights their half of the skull.</summary>
    public (string Name, string Text)[] HardRules = Array.Empty<(string, string)>();

    /// <summary>
    /// Something a player can do. Keys go in brackets, and need a name the picture of the keyboard or the gamepad knows (see
    /// GameManager.Controls.cs). There the action becomes a label with a line to its key:
    /// "Hold [Space]": one label, that also says "hold".
    /// "[Q] [E]": one for both keys. But with an action like "Barrier, Freeze", one each. So does "[Q] or [E]".
    /// "[Q] + [H]": goes on H's label, as "Q + ...".
    /// "Let go", without a key: goes on the label of the action before it.
    /// </summary>
    public sealed class Binding
    {
        public readonly string Action, P1, P2, Pad;
        /// <summary>The only player who can do this, or -1 for both.</summary>
        public int Only = -1;

        public Binding(string action, string p1, string p2, string pad)
        {
            Action = action; P1 = p1; P2 = p2; Pad = pad;
        }
    }

    // The same in every first-person game.
    public static Binding Look => new Binding("Look", "[Mouse]", "[I] [J] [K] [L]", "[Right stick]");
    public static Binding Move => new Binding("Move", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]");
    public static Binding Jump => new Binding("Jump", "[Space]", "[Right Shift]", "[A]");
}
