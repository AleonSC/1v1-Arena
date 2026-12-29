/// <summary>
/// The rounds inside one game, for those that take more than one win (see Scenario.WinsNeeded): who has won how many, and
/// whether that decides it. A draw is nobody's, so it's fought again, but not forever.
/// No UnityEngine code, so it can be tested on its own.
/// </summary>
public sealed class Bouts
{
    /// <summary>How many rounds there can be on top, to make up for draws. After those, whoever has won more has it.</summary>
    public const int Extra = 2;

    /// <summary>Rounds it takes to win. 1: there is only one, and a draw is a draw.</summary>
    public int Needed { get; private set; } = 1;
    /// <summary>Which one is on, from 1.</summary>
    public int Round { get; private set; } = 1;
    /// <summary>Who has the game, once End() says so: 0, 1, or -1 for a draw.</summary>
    public int Winner { get; private set; } = -1;
    public readonly int[] Won = new int[2];

    /// <summary>The "three" in best of three.</summary>
    public static int BestOf(int needed) => needed * 2 - 1;
    int Most => Needed > 1 ? BestOf(Needed) + Extra : 1;
    /// <summary>Whoever wins this one has the game.</summary>
    public bool Decider => Needed > 1 && Won[0] == Needed - 1 && Won[1] == Needed - 1;

    public void Begin(int needed) => Set(needed, 1, 0, 0);

    /// <summary>As the host has it.</summary>
    public void Set(int needed, int round, int won0, int won1)
    {
        Needed = needed; Round = round; Won[0] = won0; Won[1] = won1;
        Winner = -1;
    }

    /// <summary>A round is over. winner: 0, 1, or -1 for a draw. Returns whether the game is, too.</summary>
    public bool End(int winner)
    {
        if (winner >= 0) Won[winner]++;
        if (Won[0] < Needed && Won[1] < Needed && Round < Most) return false;
        Winner = Won[0] == Won[1] ? -1 : Won[0] > Won[1] ? 0 : 1;
        return true;
    }

    public void Next() => Round++;
}
