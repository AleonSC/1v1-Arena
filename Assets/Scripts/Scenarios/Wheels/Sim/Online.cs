using Foresight;

namespace Wheels.Sim
{
    /// <summary>
    /// The race on the joiner's machine, a little ahead of the host's: see Foresight. The rival goes on with what they pressed last. Whatever
    /// the joiner does shows at once; who shoves whom, who is home and who has won, only the host says.
    /// </summary>
    public sealed class WheelsFollower : Follower<Game, Moment>
    {
        const int Mine = 1;

        public WheelsFollower(bool watching = false) : base(Rules.Dt, Stick.Taps, Wheels.Sim.Game.Kept, false, watching) { }

        protected override Game New(int id, int about) => new Game { Led = true };

        protected override void Step(Game g, long mine)
        {
            g.Step(g.R[1 - Mine].Held, Watching ? g.R[Mine].Held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Moment a, in Moment b) => a.What == b.What && a.Who == b.Who && a.Kind == b.Kind && a.Spot == b.Spot;

        protected override bool Foreseen(in Moment m)
        {
            switch (m.What)
            {
                case What.Finish: case What.Bounce: case What.Knock: case What.Time: return false;
                default: return m.Who == Mine;
            }
        }
    }
}
