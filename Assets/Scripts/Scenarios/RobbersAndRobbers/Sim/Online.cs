using Foresight;

namespace Robbers.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. What they do is the same on both, and guards
    /// do the same as long as the other one does. Who is seen, caught or shoved, the host has to say, and so it does in which room
    /// the other one is: where a telephone rings or a light goes on.
    /// </summary>
    public sealed class RobbersFollower : Follower<Game, Event>
    {
        const int Mine = 1;

        public RobbersFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Robbers.Sim.Game.Kept, true, watching) { }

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
                case Ev.Take: case Ev.Bank: case Ev.Full: case Ev.Throw: case Ev.Crash: case Ev.Miss: case Ev.Click: case Ev.Chime: return e.Who == Mine;
                case Ev.No: return e.Who == Mine && Robbers.Sim.Game.Refused(e.N).Why == Why.UsedUp;
                case Ev.Ring: return e.Who != Mine;
                case Ev.Dark: case Ev.Hurry: return true;
                default: return false;
            }
        }
    }
}
