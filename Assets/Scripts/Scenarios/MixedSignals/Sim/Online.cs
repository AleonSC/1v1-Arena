using System;
using Foresight;

namespace Belt.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. What their hand does is the same on both. The other
    /// one's hand stays where it was last, until the host knows better. Nobody is told what counts before the end, and that goes by the clock.
    /// </summary>
    public sealed class BeltFollower : Follower<Sorting, Event>
    {
        const int Mine = 1;
        readonly Func<Stick> take;

        /// <param name="take">What the hand here wants in the next step. It takes its presses one by one.</param>
        public BeltFollower(Func<Stick> take = null, bool watching = false) : base(Rules.Frame, take == null ? Stick.Taps : 0, Sorting.Kept, true, watching) { this.take = take; }

        protected override Sorting New(int id, int about) => new Sorting(id);
        protected override long Press(long input) => take != null ? take().Pack() : input;

        protected override void Step(Sorting g, long mine)
        {
            g.Step(g.S[0].Hand, Watching ? g.S[1].Hand : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && a.N == b.N;

        /// <summary>What they do, and what goes by the clock. What the other one does to them, the host says.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Missed: case Ev.Soon: case Ev.Change: case Ev.Stop: case Ev.Box: case Ev.Total: return true;
                default: return e.Who == Mine;
            }
        }
    }
}
