using Foresight;

namespace Standing.Sim
{
    /// <summary>
    /// The round on the joiner's machine, a little ahead of the host's: see Foresight. What they do is the same on both, and what they hit
    /// on their own screen counts (see Duel.Finds). The other one goes on as they were pushed last, until the host knows better.
    /// </summary>
    public sealed class StandingFollower : Follower<Duel, Event>
    {
        const int Mine = 1;

        public StandingFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Duel.Kept, true, watching) { }

        protected override Duel New(int id, int about) => new Duel(1) { Led = true };

        protected override long Press(long input)
        {
            var s = Stick.Unpack(input);
            if (s.Choosing) return input;
            s.Sure = Sim.Finds(Mine, s);
            return s.Pack();
        }

        protected override void Step(Duel g, long mine)
        {
            // What the other one only tapped is over by now
            var theirs = Lead > 3 ? Later(g.P[0].Held) : g.P[0].Held;
            g.Step(g.Phase == Phase.Kit ? default : theirs, Watching ? g.Phase == Phase.Kit ? default : g.P[1].Held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        static Stick Later(Stick s) { s.Dive = s.Reload = s.Melee = false; s.Slot = 0; return s; }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && (a.Kind == Ev.Shot ? a.N >> 5 == b.N >> 5 && (a.N & 15) == (b.N & 15) : a.Kind == Ev.Ready || a.Kind == Ev.Swing || a.Kind == Ev.Shield ? a.N == b.N : true);

        /// <summary>What they do themselves. What is done to them, and who has won, only the host knows.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Last: case Ev.End: case Ev.Down: case Ev.Count: case Ev.Crack: case Ev.Pop: case Ev.Healed: case Ev.Dazed: case Ev.Broke: case Ev.Block: return false;
                case Ev.Go: case Ev.Flare: case Ev.Frag: case Ev.Flash: case Ev.Smoke: case Ev.Clink: return true;
                case Ev.Hurt: return e.Who != Mine;
                case Ev.Stopped: return e.Who == Mine && e.N == 0;
                default: return e.Who == Mine;
            }
        }
    }
}
