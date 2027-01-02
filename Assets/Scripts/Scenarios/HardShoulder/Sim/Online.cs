using Foresight;

namespace Shoulder.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. The road isn't sent: both throw it from the same
    /// number. What they do is the same on both, and what they hit on their own screen counts. The other one goes on as they were pushed
    /// last, until the host knows better.
    /// </summary>
    public sealed class ShoulderFollower : Follower<Match, Event>
    {
        const int Mine = 1;

        public ShoulderFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Match.Kept, true, watching) { }

        /// <param name="id">What the road is thrown from.</param>
        /// <param name="about">Which player drives.</param>
        protected override Match New(int id, int about) => new Match(id, about) { Led = true };

        protected override long Press(long input)
        {
            var s = Stick.Unpack(input);
            s.Sure = Sim.Finds(Mine, s);
            return s.Pack();
        }

        protected override void Step(Match g, long mine)
        {
            var theirs = g.P[0].Held;
            if (Lead > 3) { theirs.Load = theirs.Gas = theirs.Charge = theirs.Punch = false; theirs.Slot = 0; } // what they only tapped is over by now
            g.Step(theirs, Watching ? g.P[1].Held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && (a.Kind == Ev.Shot ? (a.N & 7) == (b.N & 7) : a.Kind == Ev.Crash || a.Kind == Ev.Glass || a.Kind == Ev.Swing || a.Kind == Ev.Slow ? a.N == b.N : true);

        /// <summary>What they do themselves. What is done to them, and who has won, only the host knows.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.End: case Ev.Hurt: case Ev.Healed: case Ev.Block: case Ev.Counter: case Ev.Broke: case Ev.Land: case Ev.Swept: return false;
                case Ev.Flat: case Ev.Stands: case Ev.Boom: case Ev.Sign: return true;
                case Ev.Stopped: return e.Who == Mine && e.N == 0;
                default: return e.Who == Mine;
            }
        }
    }
}
