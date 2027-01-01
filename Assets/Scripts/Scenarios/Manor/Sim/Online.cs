using Foresight;

namespace Manor.Sim
{
    /// <summary>
    /// The two visits on the joiner's machine, a little ahead of the host's: see Foresight. What they do themselves is the same on both, as the guest and as
    /// the house. What the other one does can't be known until the host says, and neither when a visit is over.
    /// </summary>
    public sealed class ManorFollower : Follower<Match, Event>
    {
        const int Mine = 1;

        public ManorFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Match.Kept, true, watching) { }

        protected override Match New(int id, int about) => new Match(id) { Led = true };

        protected override void Step(Match g, long mine)
        {
            // What the other one tapped is over: only what they hold goes on
            var other = Stick.Unpack(g.Held[0].Pack() & ~Stick.Taps);
            g.Step(other, Watching ? Stick.Unpack(g.Held[1].Pack() & ~Stick.Taps) : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.N == b.N && a.Room == b.Room;

        /// <summary>What they do themselves. What becomes of it, only the host knows.</summary>
        protected override bool Foreseen(in Event e)
        {
            bool guest = Sim.IsGuest == Mine;
            switch (e.Kind)
            {
                case Ev.Foot: case Ev.Tug: case Ev.Search: case Ev.Drink: case Ev.Shove: case Ev.Shot: case Ev.Rattle: case Ev.Shut: case Ev.Unlock: case Ev.Open: case Ev.Enter: case Ev.Take: case Ev.Click: return guest;
                case Ev.Hop: case Ev.Play: return !guest;
                default: return false;
            }
        }
    }
}
