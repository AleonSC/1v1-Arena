using Foresight;

namespace Robed.Sim
{
    /// <summary>
    /// The fight on the joiner's machine, a little ahead of the host's: see Foresight. What they do is the same on both. The other one
    /// goes on as they were pushed last, until the host knows better.
    /// </summary>
    public sealed class DressFollower : Follower<Game, Event>
    {
        const int Mine = 1;

        public DressFollower(bool watching = false) : base(Rules.Frame, Keys.Taps, Robed.Sim.Game.Kept, false, watching) { }

        protected override Game New(int id, int about) => new Game(id) { Led = true };
        protected override void Step(Game g, long mine) => g.Step(g.P[0].Held, Watching ? g.P[1].Held : mine);
        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && (a.N == b.N || a.Kind == Ev.Missed);

        /// <summary>What they do themselves shows at once. Whether anybody is hit, and what comes of it, is the host's to say.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Swing: case Ev.Avoid: case Ev.Dash: case Ev.Focus: case Ev.Ready: return e.Who == Mine;
                case Ev.Fight: case Ev.Rise: case Ev.Wave: return true;
                default: return false;
            }
        }
    }
}
