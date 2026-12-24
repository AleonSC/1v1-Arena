/// <summary>
/// The tug of war in Sumo Ring, after a charge runs into a planted rival. Up to three quick beats of push, brace or yank:
/// push beats brace, brace beats yank, yank beats push. Two beats ahead wins; after three, whoever leads.
/// These are only the rules. SumoRing reads the buttons and moves the bodies.
/// </summary>
public sealed class SumoGrapple
{
    public enum Move { Brace, Push, Yank }

    const int Beats = 3;
    // The first beat is longer: you have to notice that you're in a grapple.
    const float FirstBeat = 0.9f, NextBeat = 0.6f;
    // Head starts are smaller than a beat, so they settle an even fight and never turn a lost one around.
    const float Gain = 0.6f, PlantLead = 0.2f, GiantLead = 0.3f;

    /// <summary>Above 0 player 0 is ahead, below 0 player 1. ±1 wins.</summary>
    public float Lead { get; private set; }
    /// <summary>-1 until it's decided. There are no draws: an even fight goes to whoever planted (or is giant).</summary>
    public int Winner { get; private set; } = -1;
    /// <summary>How many beats have been played.</summary>
    public int Played { get; private set; }
    /// <summary>What both did on the last beat, and who won it (-1 = nobody).</summary>
    public readonly Move[] Last = new Move[2];
    public int LastWinner { get; private set; } = -1;
    /// <summary>1 at the start of a beat, 0 when it's judged.</summary>
    public float BeatLeft => left / length;

    readonly bool[] yanked = new bool[2];
    float left = FirstBeat, length = FirstBeat;

    public SumoGrapple(int planter, bool giant0, bool giant1)
    {
        Lead = (planter == 0 ? PlantLead : -PlantLead) + (giant0 ? GiantLead : 0f) - (giant1 ? GiantLead : 0f);
    }

    /// <summary>One tap anywhere in the beat is a yank, whatever else is held.</summary>
    public void Yank(int player) => yanked[player] = true;

    /// <summary>`push`: who is holding toward their rival right now. Only what's held at the end of the beat counts. True when a beat was judged.</summary>
    public bool Tick(float dt, bool push0, bool push1)
    {
        if (Winner >= 0) return false;
        left -= dt;
        if (left > 0f) return false;

        Last[0] = yanked[0] ? Move.Yank : push0 ? Move.Push : Move.Brace;
        Last[1] = yanked[1] ? Move.Yank : push1 ? Move.Push : Move.Brace;
        yanked[0] = yanked[1] = false;
        LastWinner = Last[0] == Last[1] ? -1 : Beater(Last[1]) == Last[0] ? 0 : 1;
        if (LastWinner >= 0) Lead += LastWinner == 0 ? Gain : -Gain;
        left = length = NextBeat;
        if (++Played >= Beats || Lead >= 0.99f || Lead <= -0.99f) Finish(Leader);
        return true;
    }

    public int Leader => Lead > 0f ? 0 : 1;

    /// <summary>End it early: someone ran out of ring.</summary>
    public void Finish(int winner) => Winner = winner;

    /// <summary>The move that beats this one.</summary>
    public static Move Beater(Move m) => m == Move.Brace ? Move.Push : m == Move.Push ? Move.Yank : Move.Brace;
}
