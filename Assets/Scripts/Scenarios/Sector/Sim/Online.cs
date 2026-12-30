using Foresight;

namespace Sector.Sim
{
    /// <summary>
    /// The race on the joiner's machine, a little ahead of the host's: see Foresight. What the rival presses can't be foreseen, so here they run on
    /// as they are, and hits and misses of theirs only come from the host.
    /// </summary>
    public sealed class MatchFollower : Follower<Match, Moment>
    {
        const int Joined = 1;

        public MatchFollower(bool watching = false) : base(Rules.Dt, Stick.Taps, Match.Kept, false, watching) { }

        /// <summary>Whoever watches knows nobody's hands: 2 is neither of them.</summary>
        protected override Match New(int id, int about) => new Match(id) { Mine = Watching ? 2 : Joined };

        protected override void Step(Match g, long mine)
        {
            g.Step(default, Watching ? default : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Moment a, in Moment b) => a.Kind == b.Kind && a.Who == b.Who && a.Leg == b.Leg && a.Note == b.Note;
        protected override bool Foreseen(in Moment m) => m.Who == Joined && m.Kind != Ev.Win;
    }
}
