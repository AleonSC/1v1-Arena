using Foresight;

namespace Aces.Sim
{
    /// <summary>
    /// The battle on the joiner's machine, a little ahead of the host's: see Foresight. Their own plane flies, rolls and shoots there
    /// as it does on the host's. The rival flies on as they were steering last, and only the host says what the shots do to them.
    /// </summary>
    public sealed class AcesFollower : Follower<Battle, Event>
    {
        const int Mine = 1;

        public AcesFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Battle.Kept, true, watching) { }

        protected override Battle New(int id, int about) => new Battle(id) { Led = Watching ? 2 : Mine };

        protected override void Step(Battle b, long mine)
        {
            b.Step(b.P[0].Held, Watching ? b.P[1].Held : Stick.Unpack(mine));
            b.Events.Clear(); // they are in Events here
        }

        /// <summary>Guns go off every few metres, and two balloons are never as near to each other as this.</summary>
        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who
            && (a.Kind != Ev.Shot && a.Kind != Ev.Rocket || (a.At - b.At).sqrMagnitude < 3f) && (a.Kind != Ev.Pop || (a.At - b.At).sqrMagnitude < 400f);

        /// <summary>What they do and what is done to them, and what goes by itself. They can only see themselves go down when they fly into something: see Battle.Hurt.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Bump: return false;
                case Ev.Chip: case Ev.Spray: case Ev.RocketMiss: case Ev.Boom: case Ev.Back: return true;
                default: return e.Who == Mine;
            }
        }
    }
}
