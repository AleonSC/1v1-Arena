using Foresight;

namespace Giants.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. While they are the ball nobody else has a say in it, so
    /// all of it can be foreseen, kicks too. While the host is, it is what the host's word says.
    /// </summary>
    public sealed class GiantsFollower : Follower<Game, Event>
    {
        const int Mine = 1;

        public GiantsFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Giants.Sim.Game.Kept, false, watching) { }

        protected override Game New(int id, int about) => new Game(id) { Led = Watching ? 2 : Mine };

        protected override void Step(Game g, long mine)
        {
            g.Step(g.Held[0], Watching ? g.Held[1] : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && a.N == b.N;
        protected override bool Foreseen(in Event e) => e.Who == Mine && e.Kind != Ev.End;
    }
}
