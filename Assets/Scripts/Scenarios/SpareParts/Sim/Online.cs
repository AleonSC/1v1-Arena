using Foresight;

namespace Scrap.Sim
{
    /// <summary>
    /// The fight on the joiner's machine, a little ahead of the host's: see Foresight. Their own robot does what they tell it at once.
    /// The other one goes on as it was driven last, until the host knows better, so what breaks is for the host to say.
    /// </summary>
    public sealed class ScrapFollower : Follower<Box, Moment>
    {
        const int Mine = 1;

        public ScrapFollower(bool watching = false) : base(Rules.Frame, Pad.Taps, Box.Kept, true, watching) { }

        /// <summary>Presses that count once, in the next step there is, however many steps a frame takes.</summary>
        public void Tap(in Pad taps) => waiting = waiting.With(taps);
        Pad waiting;
        protected override long Press(long input) { long all = Pad.Unpack(input).With(waiting).Pack(); waiting = default; return all; }

        protected override Box New(int id, int about) => new Box(id) { Led = true };

        protected override void Step(Box sim, long mine) => sim.Step(sim.Drove(1 - Mine), Watching ? sim.Drove(Mine) : Pad.Unpack(mine));

        protected override bool Same(in Moment a, in Moment b)
        {
            if (a.Kind != b.Kind || a.Who != b.Who) return false;
            switch (a.Kind)
            {
                case Happening.Strike: case Happening.Bump: case Happening.Cut: case Happening.FloorSaw: case Happening.Righted: return true;
                default: return a.What == b.What;
            }
        }

        /// <summary>What they do themselves, and what goes by the clock.</summary>
        protected override bool Foreseen(in Moment e)
        {
            switch (e.Kind)
            {
                case Happening.Row: case Happening.Choice: case Happening.Heavy: case Happening.Flip: case Happening.Swing: case Happening.Righted: return e.Who == Mine;
                case Happening.SawsSoon: case Happening.Pit: case Happening.Begin: return true;
                default: return false;
            }
        }
    }
}
