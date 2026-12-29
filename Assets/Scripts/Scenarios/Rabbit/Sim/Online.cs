using Foresight;

namespace Rabbit.Sim
{
    /// <summary>
    /// The fall on the joiner's machine, a little ahead of the host's: see Foresight. They steer, and hit things, there as they do on the
    /// host's. The rival flies on the way they were steering last; what becomes of them, and who has won, only the host says.
    /// </summary>
    public sealed class RabbitFollower : Follower<Tumble, Moment>
    {
        const int Mine = 1;
        /// <summary>That much of what the rival presses is left after another step nobody has heard about.</summary>
        const float Ease = 0.96f;

        public RabbitFollower(bool watching = false) : base(Rules.Dt, Stick.Taps, Tumble.Kept, true, watching) { }

        protected override Tumble New(int id, int about) => new Tumble(id) { Led = Watching ? 2 : Mine };

        protected override void Step(Tumble f, long mine)
        {
            var rival = f.P[1 - Mine].Held;
            rival.Move *= Ease; // nobody holds a stick the same way for long: closer to where they really go
            f.Step(rival, Watching ? f.P[Mine].Held : Stick.Unpack(mine));
            f.Events.Clear(); // they are in Events here
        }

        protected override bool Same(in Moment a, in Moment b) => a.Kind == b.Kind && (a.Kind == Happening.Bump || a.Who == b.Who) && (a.Kind != Happening.Hit || a.What == b.What);

        protected override bool Foreseen(in Moment m) => m.Kind == Happening.Bump || m.Kind == Happening.Hit && m.Who == Mine;
    }
}
