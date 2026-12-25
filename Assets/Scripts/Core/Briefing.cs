using System;

/// <summary>
/// What the window between rounds, and the pause menu, say about a game (see GameManager.Briefing.cs). Keep every text to a
/// sentence or two: people read it with a round waiting. Six rules and eight controls fit.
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
    /// <summary>What hard mode does to this game, in one line. Leave it out if the game has none. With it comes a skull that both players have to light.</summary>
    public string HardMode = "";
    /// <summary>The rules it adds. They take the place of the others as soon as someone lights their half of the skull.</summary>
    public (string Name, string Text)[] HardRules = Array.Empty<(string, string)>();

    /// <summary>
    /// One row of the controls. Keys go in brackets, which draws them as keys and lights them up on the picture of the
    /// keyboard or the gamepad: "Hold [Space]". For that they need a name it knows (see GameManager.Controls.cs).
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
