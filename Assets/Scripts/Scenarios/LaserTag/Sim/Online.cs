using Foresight;

namespace Laser.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. What they do is the same on both, and what they hit
    /// on their own screen counts (see Match.Finds). The other one goes on as they were pushed last, until the host knows better.
    /// </summary>
    public sealed class LaserFollower : Follower<Match, Event>
    {
        const int Mine = 1;

        public LaserFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Match.Kept, true, watching) { }

        protected override Match New(int id, int about) => new Match { Led = true };

        protected override long Press(long input)
        {
            var s = Stick.Unpack(input);
            var p = Sim.P[Mine];
            s.Sure = (s.Fire || p.Wish > 0f) && Sim.Finds(Mine, s.Yaw, s.Pitch, Rules.Beam * 1.25f);
            return s.Pack();
        }

        protected override void Step(Match g, long mine)
        {
            g.Step(g.P[0].Held, Watching ? g.P[1].Held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && (a.Kind == Ev.Shot || a.N == b.N);

        /// <summary>What they do themselves. What is done to them, and who has won, only the host knows.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Last: case Ev.Over: return false;
                case Ev.Hurry: case Ev.Up: return true;
                default: return e.Who == Mine;
            }
        }
    }
}
