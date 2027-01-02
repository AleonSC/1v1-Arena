using Foresight;

namespace Watch.Sim
{
    /// <summary>
    /// The round on the joiner's machine, a little ahead of the host's: see Foresight. Their own head and hands, and the bulb, are the same on
    /// both. Whether the other one looks can't be known, and so neither where it stands, until the host says.
    /// </summary>
    public sealed class WatchFollower : Follower<Match, Event>
    {
        const int Mine = 1;

        public WatchFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Match.Kept, false, watching) { }

        protected override Match New(int id, int about) => new Match(id) { Led = true };

        protected override void Step(Match g, long mine)
        {
            g.Step(g.P[0].Held, Watching ? g.P[1].Held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && a.N == b.N;

        /// <summary>What they do themselves, and the bulb. What it does, and who has won, only the host knows.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Down: case Ev.Up: case Ev.Pin: case Ev.Slip: return e.Who == Mine;
                case Ev.Dark: case Ev.Light: return true;
                default: return false;
            }
        }
    }
}
