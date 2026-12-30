using Foresight;

namespace Crunch.Sim
{
    /// <summary>
    /// The galaxies on the joiner's machine, a little ahead of the host's: see Foresight. What the holes weigh and how many planets they
    /// have comes with every word; the planets themselves are this machine's own, and are kept to those numbers (Swarm.Match).
    /// </summary>
    public sealed class CrunchFollower : Follower<Heavens, Moment>
    {
        const int Mine = 1;

        public CrunchFollower(bool watching = false) : base(Rules.Dt, Stick.Taps, Heavens.Kept, true, watching) { }

        protected override Heavens New(int id, int about) => new Heavens { Led = true };

        protected override void Step(Heavens g, long mine)
        {
            var other = g.G[1 - Mine].Held;
            other.Cast = 0; // that was a moment
            g.Step(other, Watching ? g.G[Mine].Held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Moment a, in Moment b) => a.Kind == b.Kind && a.Who == b.Who && (a.Kind == Ev.Throw || a.N == b.N);

        // What the rival does may still turn out otherwise
        protected override bool Foreseen(in Moment m) => m.Who == Mine && m.Kind != Ev.Over;
    }
}
