using Foresight;

namespace HalfPipe.Sim
{
    /// <summary>
    /// The race on the joiner's machine, a little ahead of the host's: see Foresight. The rival goes on with their hands where they last were.
    /// Who has won, only the host says.
    /// </summary>
    public sealed class HalfFollower : Follower<Race, Moment>
    {
        const int Mine = 1;

        public HalfFollower(bool watching = false) : base(Rules.Dt, Stick.Taps, Race.Kept, false, watching) { }

        protected override Race New(int id, int about) => new Race { Led = true };

        protected override void Step(Race g, long mine)
        {
            g.Step(g.Riders[1 - Mine].Held, Watching ? g.Riders[Mine].Held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Moment a, in Moment b) => a.Kind == b.Kind && a.Who == b.Who && a.N == b.N;

        // What the rival does, who is ahead and who is knocked aside may still turn out otherwise
        protected override bool Foreseen(in Moment m) => m.Who == Mine && m.Kind != Ev.Finish && m.Kind != Ev.Pass && m.Kind != Ev.Knock;
    }
}
