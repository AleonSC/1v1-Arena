using Foresight;

namespace Splash.Sim
{
    /// <summary>
    /// The fight on the joiner's machine, a little ahead of the host's: see Foresight. What they do is the same on both. The other one
    /// goes on as they were pushed last, until the host knows better.
    /// </summary>
    public sealed class SplashFollower : Follower<Game, Event>
    {
        const int Mine = 1;

        public SplashFollower(bool watching = false) : base(Rules.Frame, Keys.Taps, Splash.Sim.Game.Kept, false, watching) { }

        protected override Game New(int id, int about) => new Game { Led = true };
        protected override void Step(Game g, long mine) => g.Step(g.P[0].Held, Watching ? g.P[1].Held : (int)mine);
        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && a.N == b.N && (a.More == b.More || a.Kind == Ev.Hit);

        /// <summary>What they do themselves shows at once. Whether anybody is hit, and what comes of it, is the host's to say.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Swing: case Ev.Dash: case Ev.Jump: case Ev.Gone: case Ev.Back: case Ev.Short: case Ev.Recover: return e.Who == Mine;
                case Ev.Land: return true;
                case Ev.Hit: return e.Who != Mine && Sim.P[0].Combo > 1; // from the second on: the other one might still have got their guard up before the first
                default: return false;
            }
        }
    }
}
