using System;

/// <summary>
/// The tug of war in Sumo Ring, after a charge runs into a planted rival. Up to three beats of push, brace or yank:
/// push beats brace, brace beats yank, yank beats push. Two beats ahead wins; after three, whoever leads.
/// After every beat both see what the other did before the next one starts.
/// These are only the rules. SumoRing reads the buttons, moves the bodies and stops the clock meanwhile.
/// </summary>
public sealed class SumoGrapple
{
    public enum Move { Brace, Push, Yank }

    public const int Beats = 3;
    // Seconds to choose. The first beat is longer: you have to notice that you're in a grapple. In the first grapple of a
    // round it's longer still, because somebody may never have seen one.
    public const float Learn = 3f, FirstBeat = 2f, NextBeat = 1.5f;
    public const float Reveal = 0.8f; // after each beat, the last one too: what both did, and who won it
    public const float Settle = 0.35f; // taps this soon after it starts were meant for a dash
    // Head starts are smaller than a beat, so they settle an even fight and never turn a lost one around.
    const float Gain = 0.6f, PlantLead = 0.2f, GiantLead = 0.3f;

    /// <summary>Above 0 player 0 is ahead, below 0 player 1. ±1 wins.</summary>
    public float Lead { get; private set; }
    /// <summary>-1 until it's decided and both have seen how. There are no draws: an even fight goes to whoever planted (or is giant).</summary>
    public int Winner { get; private set; } = -1;
    /// <summary>How many beats have been played.</summary>
    public int Played { get; private set; }
    /// <summary>What both did on the last beat, and who won it (-1 = nobody).</summary>
    public readonly Move[] Last = new Move[2];
    public int LastWinner { get; private set; } = -1;
    /// <summary>Showing how the last beat went. Nobody can choose anything.</summary>
    public bool Revealing { get; private set; }
    /// <summary>1 at the start of a beat, 0 when it's judged and until the next one.</summary>
    public float BeatLeft => Revealing ? 0f : Math.Max(0f, left / length);

    readonly bool[] yanked = new bool[2];
    float left, length, since;

    /// <summary>first: the first one of this round.</summary>
    public SumoGrapple(int planter, bool giant0, bool giant1, bool first)
    {
        Lead = (planter == 0 ? PlantLead : -PlantLead) + (giant0 ? GiantLead : 0f) - (giant1 ? GiantLead : 0f);
        left = length = first ? Learn : FirstBeat;
    }

    /// <summary>One tap anywhere in the beat is a yank, whatever else is held.</summary>
    public void Yank(int player)
    {
        if (!Revealing && since >= Settle) yanked[player] = true;
    }

    /// <summary>What this player would do if the beat ended now. `push`: they're holding toward their rival.</summary>
    public Move Choice(int player, bool push) => yanked[player] ? Move.Yank : push ? Move.Push : Move.Brace;

    /// <summary>`push`: who is holding toward their rival right now. Only what's held at the end of the beat counts. True when a beat was judged.</summary>
    public bool Tick(float dt, bool push0, bool push1)
    {
        if (Winner >= 0) return false;
        since += dt;
        left -= dt;
        if (left > 0f) return false;
        if (Revealing)
        {
            Revealing = false;
            left = length = NextBeat;
            if (Played >= Beats || Played > 1 && Math.Abs(Lead) >= 0.99f) Winner = Leader; // never on the first, not even for a giant who planted
            return false;
        }

        Last[0] = Choice(0, push0);
        Last[1] = Choice(1, push1);
        yanked[0] = yanked[1] = false;
        LastWinner = Last[0] == Last[1] ? -1 : Beater(Last[1]) == Last[0] ? 0 : 1;
        if (LastWinner >= 0) Lead += LastWinner == 0 ? Gain : -Gain;
        Played++;
        Revealing = true;
        left = Reveal;
        return true;
    }

    public int Leader => Lead > 0f ? 0 : 1;

    /// <summary>The move that beats this one.</summary>
    public static Move Beater(Move m) => m == Move.Brace ? Move.Push : m == Move.Push ? Move.Yank : Move.Brace;
}
