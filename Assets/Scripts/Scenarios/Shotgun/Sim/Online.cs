using Foresight;

namespace Dibs.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. What they do is the same on both, and cars, carts and gusts
    /// go by the clock. What the other one does to them, and who sits in the car first, the host has to say.
    /// </summary>
    public sealed class DibsFollower : Follower<Game, Event>
    {
        const int Mine = 1;

        public DibsFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Dibs.Sim.Game.Kept, false, watching) { }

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
                case Ev.Take: case Ev.Put: case Ev.No: case Ev.Jump: case Ev.Land: case Ev.Miss: case Ev.Use: case Ev.Rattle: return e.Who == Mine;
                case Ev.Hurry: case Ev.Paid: return true;
                default: return false;
            }
        }
    }
}
