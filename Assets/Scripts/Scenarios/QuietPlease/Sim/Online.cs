using Foresight;

namespace Quiet.Sim
{
    /// <summary>
    /// The night on the joiner's machine, a little ahead of the host's: see Foresight. What they do themselves is the same on both. What the
    /// other one does can't be known, and so neither where she goes for it, until the host says.
    /// </summary>
    public sealed class QuietFollower : Follower<Match, Event>
    {
        const int Mine = 1;

        public QuietFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Match.Kept, true, watching) { }

        protected override Match New(int id, int about) => new Match(id) { Led = true };

        protected override void Step(Match g, long mine)
        {
            g.Step(g.P[0].Held, Watching ? g.P[1].Held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && a.What == b.What && a.N == b.N;

        /// <summary>What they do themselves, and the clock. What she does, and who has won, only the host knows.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Noise: return e.Who == Mine || e.What == Snd.Tick || e.What == Snd.Tock;
                case Ev.Took: case Ev.Found: case Ev.Threw: return e.Who == Mine;
                default: return false;
            }
        }
    }
}
