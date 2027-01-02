using Foresight;

namespace Hang.Sim
{
    /// <summary>
    /// The chase on the joiner's machine, a little ahead of the host's: see Foresight. The rival goes on with what they pressed last. Who was
    /// hit shows at once if the joiner did it; who has fallen, only the host says.
    /// </summary>
    public sealed class HangFollower : Follower<Chase, Moment>
    {
        const int Mine = 1;

        public HangFollower(bool watching = false) : base(Rules.Dt, Stick.Taps, Chase.Kept, false, watching) { }

        protected override Chase New(int id, int about) => new Chase(id) { Led = true };

        protected override void Step(Chase g, long mine)
        {
            g.Step(g.P[1 - Mine].Held, Watching ? g.P[Mine].Held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Moment a, in Moment b) => a.Kind == b.Kind && a.Who == b.Who;

        protected override bool Foreseen(in Moment m)
        {
            switch (m.Kind)
            {
                case Ev.Throw: case Ev.Let: case Ev.Snap: case Ev.Wind: case Ev.Shoot: case Ev.Dodge: case Ev.Wall: case Ev.Whiff: return m.Who == Mine;
                default: return false;
            }
        }
    }
}
