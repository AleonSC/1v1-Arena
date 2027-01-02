using Foresight;

namespace Lunar.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. What they do themselves is the same on both. Who was
    /// knocked over, who was first, and who has won, the host has to say.
    /// </summary>
    public sealed class LunarFollower : Follower<Game, Event>
    {
        const int Mine = 1;

        public LunarFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Lunar.Sim.Game.Kept, false, watching) { }

        protected override Game New(int id, int about) => new Game(id) { Led = Watching ? 2 : Mine };

        protected override void Step(Game g, long mine)
        {
            g.Step(g.P[0].Held, Watching ? g.P[1].Held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && a.N == b.N;

        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Down: case Ev.Crash: case Ev.Foot: case Ev.Hop: case Ev.Thud: case Ev.Dug: case Ev.Dropped: case Ev.Stowed: case Ev.Fuel: case Ev.No: case Ev.Full: case Ev.Lift: case Ev.Dry: case Ev.Fell: return e.Who == Mine;
                default: return false;
            }
        }
    }
}
