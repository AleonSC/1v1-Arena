using Foresight;

namespace Tapes.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. When they run themselves, it's the same on both.
    /// The other one goes on as they were pushed last, until the host knows better, and so does the tape.
    /// </summary>
    public sealed class TapesFollower : Follower<Match, Event>
    {
        const int Mine = 1;

        public TapesFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Match.Kept, true, watching) { }

        protected override Match New(int id, int about) => new Match(about) { Led = true };

        protected override void Step(Match g, long mine)
        {
            g.Step(g.Held[0], Watching ? g.Held[1] : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && (a.N == b.N || a.Kind == Ev.Graded && (a.N & 31) == (b.N & 31));

        /// <summary>What they do themselves, and the clock. Everything else only the host knows.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Beep: return true;
                case Ev.Take: case Ev.Made: case Ev.Graded: case Ev.Skip: case Ev.Cut: case Ev.Bail: return e.Who == Mine;
                default: return false;
            }
        }
    }
}
