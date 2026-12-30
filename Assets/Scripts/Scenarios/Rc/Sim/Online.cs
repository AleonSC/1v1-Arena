using Foresight;

namespace Rc.Sim
{
    /// <summary>
    /// The race on the joiner's machine, a little ahead of the host's: see Foresight. Their own car does the same on both. What the rival
    /// does can't be foreseen, and so neither can what comes of it when they touch. Who has won, only the host says.
    /// </summary>
    public sealed class RcFollower : Follower<Game, Event>
    {
        const int Mine = 1;

        public RcFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Rc.Sim.Game.Kept, false, watching) { }

        protected override Game New(int id, int about) => new Game(id, about) { Led = Watching ? 2 : Mine };

        protected override void Step(Game g, long mine)
        {
            g.Step(g.Cars[0].Held, Watching ? g.Cars[1].Held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && a.N == b.N;

        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Light: return true;
                case Ev.Bump: case Ev.Finish: case Ev.Kick: return false;
                default: return e.Who == Mine;
            }
        }
    }
}
