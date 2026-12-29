using System;

/// <summary>
/// What the window between rounds, the pause menu and the ! on the TV say about a game (see GameManager.Briefing.cs). People read it
/// with a round waiting, so be brief: one sentence for the goal, at most five rules of a line or two, and ten controls. Leave out
/// what the game itself shows or says in time. The details go in README.md.
/// </summary>
public sealed class Briefing
{
    /// <summary>What kind of game it is, in a word or two that would do for others too: "Fighting Game", "Shooter"...</summary>
    public string View = "";
    /// <summary>How to win.</summary>
    public string Goal = "";
    /// <summary>What happens when the time runs out. Not shown for endless games.</summary>
    public string TimeUp = "";
    /// <summary>For a game that is Endless but has a clock of its own: how long that gives, like "0:30/round".</summary>
    public string Clock = "";
    /// <summary>What a newcomer has to know, most important first.</summary>
    public (string Name, string Text)[] Rules = Array.Empty<(string, string)>();
    /// <summary>
    /// Little pictures under the first rule, side by side, each with its name: for signs a newcomer has to know on
    /// sight. Up to six, square, and next to each other in one picture: SignSheet, by its name in Resources.
    /// </summary>
    public string[] Signs = Array.Empty<string>();
    public string SignSheet = "";
    public Binding[] Controls = Array.Empty<Binding>();
    /// <summary>On the picture of the gamepad: both sticks have their labels on the left, and X has its with the other buttons on the right.</summary>
    public bool SticksLeft;
    /// <summary>
    /// What to press one after the other, for games where that isn't clear from Controls. Listed under the picture of the controls,
    /// for whichever of its tabs is open. Up to ten, with keys as in a Binding.
    /// </summary>
    public Binding[] Moves = Array.Empty<Binding>();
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
        public readonly string Action, Keys, Pad;
        /// <summary>The only player who can do this, or -1 for both.</summary>
        public int Only = -1;

        public Binding(string action, string keys, string pad)
        {
            Action = action; Keys = keys; Pad = pad;
        }
    }

    // The same in every first-person game.
    public static Binding Look => new Binding("Look", "[Mouse]", "[Right stick]");
    public static Binding Move => new Binding("Move", "[W] [A] [S] [D]", "[Left stick]");
    public static Binding Jump => new Binding("Jump", "[Space]", "[A]");
}
