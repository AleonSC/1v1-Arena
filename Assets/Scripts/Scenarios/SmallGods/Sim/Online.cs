using Foresight;

namespace Gods.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. What they do is the same on both, and so is
    /// their own planet with whatever is on its way there. The other god goes on with what they were at last, until the host knows
    /// better.
    /// </summary>
    public sealed class GodsFollower : Follower<Creation, Event>
    {
        const int Mine = 1;

        public GodsFollower(bool watching = false) : base(Rules.Frame, Gesture.Taps, Creation.Kept, true, watching) { }

        protected override Creation New(int id, int about) => new Creation(id) { Led = Watching ? 2 : Mine };

        protected override void Step(Creation c, long mine)
        {
            c.Step(c.G[0].Held, Watching ? c.G[1].Held : Gesture.Unpack(mine));
            c.Events.Clear(); // they are in Events here
        }

        /// <summary>Which lot they've hit over there depends on how the other one is just turning it: the host may see that differently.</summary>
        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && (a.N == b.N || a.Kind == Ev.Throw || a.Kind == Ev.Caught || a.Kind == Ev.Ice || a.Kind == Ev.Bad);

        /// <summary>What they do, and what happens on their own planet. The rest the host says, and that it's over.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Hit: case Ev.Splash: return e.Who != Mine;
                case Ev.Launch: case Ev.TimeUp: return false;
                default: return e.Who == Mine;
            }
        }
    }
}
