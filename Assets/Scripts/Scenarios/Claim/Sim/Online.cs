using Foresight;
using UnityEngine;

namespace Claim.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. Their miner, their ore and their charges do the
    /// same on both. The other one flies on as they were pushed last, until the host knows better: see Dig.Led for what waits for that.
    /// </summary>
    public sealed class ClaimFollower : Follower<Dig, Event>
    {
        const int Mine = 1;

        public ClaimFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Dig.Kept, true, watching) { }

        protected override Dig New(int id, int about) => new Dig(id) { Led = Watching ? 2 : Mine };

        protected override void Step(Dig d, long mine)
        {
            Stick a = d.M[0].Held, b = Watching ? d.M[1].Held : Stick.Unpack(mine);
            bool live = !d.Over && d.Time < Rules.Seconds; // the arena's clock and this one go together
            d.Step(live ? a : Stick.Idle(d.M[0]), live ? b : Stick.Idle(d.M[1]));
            d.Events.Clear(); // they are in Events here
        }

        /// <summary>Ore comes in, and knocks about, several times a second: so they go by when it was.</summary>
        protected override bool Same(in Event a, in Event b)
        {
            if (a.Kind != b.Kind || a.Who != b.Who || a.N != b.N && (a.Kind == Ev.Hooked || a.Kind == Ev.Bank || a.Kind == Ev.Litter)) return false;
            int apart = (a.When - b.When + Event.Round) % Event.Round;
            return Mathf.Min(apart, Event.Round - apart) <= 7;
        }

        /// <summary>What they do themselves, what goes by the clock, and what goes off. Not what the other one does, nor what is done to them.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Stick: case Ev.Blast: case Ev.Crystal: case Ev.Booby: case Ev.Jam: case Ev.Unjam: case Ev.Rush: case Ev.Litter: return true;
                case Ev.Alarm: case Ev.Burn: case Ev.Won: return false;
                default: return e.Who == Mine;
            }
        }
    }
}
