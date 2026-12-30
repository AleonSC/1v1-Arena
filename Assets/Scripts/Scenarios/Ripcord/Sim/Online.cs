using Foresight;

namespace Rip.Sim
{
    /// <summary>
    /// The joiner's game, a little ahead of the host's: see Foresight. What they press counts in the very step they pressed it in on
    /// their own screen, the pull of the cord above all. What the other one shouts can't be foreseen, and who comes out of it on top
    /// is only shown once the host has said so.
    /// </summary>
    public sealed class RipFollower : Follower<Arena, Moment>
    {
        const int Mine = 1;

        public RipFollower(bool watching = false) : base(Rules.Dt, Pad.Taps, Arena.Kept, false, watching) { }

        protected override Arena New(int id, int about) => new Arena(id);

        /// <summary>The rival keeps holding what they held last, which does nothing: only pressing does.</summary>
        protected override void Step(Arena a, long mine) =>
            a.Step(new Pad(a.Seats[0].Held, a.Seats[0].Point), Watching ? new Pad(a.Seats[1].Held, a.Seats[1].Point) : Pad.Unpack(mine));

        protected override bool Same(in Moment a, in Moment b) => a.Kind == b.Kind && a.Who == b.Who
            && (a.Kind != Happening.Hit && a.Kind != Happening.Wall && a.Kind != Happening.Landed || (a.At - b.At).sqrMagnitude < 2f)
            && (a.Kind != Happening.Moved && a.Kind != Happening.Locked && a.Kind != Happening.Swing && a.Kind != Happening.Shouted && a.Kind != Happening.Read || a.What == b.What);

        protected override bool Foreseen(in Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Moved: case Happening.Locked: case Happening.Pulled: case Happening.Shouted: case Happening.Called: return m.Who == Mine;
                case Happening.Swing: case Happening.Landed: case Happening.Hit: case Happening.Wall: case Happening.Power: return true;
                default: return false;
            }
        }
    }
}
