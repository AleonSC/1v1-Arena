using Foresight;

namespace Showroom.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. The store isn't sent: both throw it from the same
    /// number. Whoever plays here moves at once; the other one goes on as they were pushed last, until the host knows better.
    /// </summary>
    public sealed class ShowFollower : Follower<Match, Event>
    {
        public ShowFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Match.Kept, true, watching) { }

        /// <param name="id">What the store is thrown from.</param>
        /// <param name="about">Which player is the guard.</param>
        protected override Match New(int id, int about) => new Match(id, about) { Led = true };

        protected override void Step(Match g, long mine)
        {
            g.Step(g.Held[0], Watching ? g.Held[1] : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && a.N == b.N;

        /// <summary>What they do themselves. What the other one does, and how it ends, only the host knows.</summary>
        protected override bool Foreseen(in Event e) => e.Kind == Ev.Hurry || e.Kind == Ev.Dark || e.Kind != Ev.Over && e.Who == 1;
    }
}
