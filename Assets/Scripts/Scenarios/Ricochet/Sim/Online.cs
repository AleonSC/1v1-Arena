using Foresight;

namespace Neon.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. What they do is the same on both, and so is
    /// whether they are hit, or catch something. The other one goes on as they were pushed last, until the host knows better.
    /// </summary>
    public sealed class NeonFollower : Follower<Game, Event>
    {
        const int Mine = 1;

        public NeonFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Neon.Sim.Game.Kept, true, watching) { }

        protected override Game New(int id, int about) => new Game(id) { Led = Watching ? 2 : Mine };

        protected override void Step(Game g, long mine)
        {
            Stick a = g.R[0].Held, b = Watching ? g.R[1].Held : Stick.Unpack(mine);
            g.Step(g.Over ? Stick.Idle(g.R[0]) : a, g.Over ? Stick.Idle(g.R[1]) : b);
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && a.N == b.N && (a.Kind != Ev.Bounce || (a.At - b.At).sqrMagnitude < 1f);

        /// <summary>What they do and what is done to them, and what balls do by themselves. Time slows down when the host says so.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Pick: case Ev.Back: case Ev.Catch: case Ev.Bat: case Ev.Hit: case Ev.Dodge: case Ev.Plant: case Ev.Close: case Ev.Empty: return e.Who == Mine;
                case Ev.Coming: case Ev.Out: case Ev.Sudden: case Ev.Won: return false;
                default: return true;
            }
        }
    }
}
