using Sector.Sim;

namespace Sector
{
    /// <summary>What whoever plays here has just pressed. Only the moment a key goes down counts, and none of them is lost between two steps of the game.</summary>
    public sealed class SectorHands
    {
        SectorInput was;
        Stick kept;

        public void Reset() { kept = default; was = new SectorInput { Fire = true, Left = true, Right = true, Up = true, Down = true }; }

        /// <summary>Once a frame.</summary>
        public void Read(in SectorInput i)
        {
            kept.Fire |= i.Fire && !was.Fire; kept.Left |= i.Left && !was.Left; kept.Right |= i.Right && !was.Right; kept.Up |= i.Up && !was.Up; kept.Down |= i.Down && !was.Down;
            was = i;
        }

        /// <summary>Once a step.</summary>
        public Stick Take() { var s = kept; kept = default; return s; }
    }
}
