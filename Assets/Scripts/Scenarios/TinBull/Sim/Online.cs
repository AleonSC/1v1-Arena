using Foresight;

namespace Bull.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. Their own ride is played here at once, so that a key
    /// counts when it is pressed. Of the host's ride it only runs the clocks on: whether a call was missed, the host has to say.
    /// </summary>
    public sealed class BullFollower : Follower<Match, Event>
    {
        const int Mine = 1;

        public BullFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Match.Kept, false, watching) { }

        protected override Match New(int id, int about) => new Match(id) { Led = Watching ? 2 : Mine };

        protected override void Step(Match g, long mine)
        {
            var held = g.Held;
            g.Step(held, Watching || g.Rider != Mine ? held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && a.N == b.N;

        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Mount: case Ev.Go: case Ev.Pace: case Ev.Call: return true;
                case Ev.Good: case Ev.Perfect: case Ev.Miss: case Ev.Slip: return e.Who == Mine;
                default: return false; // who is off, and who has won, is worth waiting for
            }
        }
    }
}
