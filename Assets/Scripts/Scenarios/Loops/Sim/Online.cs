using Foresight;

namespace Loops.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. What they do is the same on both, and so are
    /// the ship and all their echoes, because what those will do has been written down on both. The other one goes on as they were
    /// pushed last, until the host knows better.
    /// </summary>
    public sealed class LoopsFollower : Follower<Voyage, Event>
    {
        const int Mine = 1;

        public LoopsFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Voyage.Kept, true, watching) { }

        protected override Voyage New(int id, int about) => new Voyage(id) { Led = Watching ? 2 : Mine };

        protected override void Step(Voyage v, long mine)
        {
            v.Step(v.Live[0].Stick, Watching ? v.Live[1].Stick : Stick.Unpack(mine));
            v.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && a.N == b.N;

        /// <summary>What they do, what happens to them, and what happens to the ship. Who gets away, the host says.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Grab: case Ev.Shove: case Ev.Hit: case Ev.Fall: case Ev.Burn: case Ev.Bump: return e.Who == Mine;
                case Ev.Escape: case Ev.TimeUp: return false;
                default: return true;
            }
        }
    }
}
