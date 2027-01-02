using Foresight;
using UnityEngine;

namespace Ends.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. Their hands, and whatever nobody holds, do the
    /// same on both. The other one goes on as they were at it last, until the host knows better: see Cleanup.Led for what waits for that.
    /// </summary>
    public sealed class EndsFollower : Follower<Cleanup, Event>
    {
        const int Mine = 1;

        public EndsFollower(bool watching = false) : base(Rules.Frame, Stick.Taps, Cleanup.Kept, true, watching) { }

        protected override Cleanup New(int id, int about) => new Cleanup(id) { Led = Watching ? 2 : Mine };

        protected override void Step(Cleanup g, long mine)
        {
            g.Step(g.C[0].Held, Watching ? g.C[1].Held : Stick.Unpack(mine));
            g.Events.Clear(); // they are in Events here
        }

        /// <summary>A thing may hit one wall right after another: so they go by when it was. Whether a shove has hit, only the host can tell.</summary>
        protected override bool Same(in Event a, in Event b)
        {
            if (a.Kind != b.Kind || a.Who != b.Who || a.N != b.N && a.Kind != Ev.Shove) return false;
            int apart = (a.When - b.When + Event.Round) % Event.Round;
            return Mathf.Min(apart, Event.Round - apart) <= 7;
        }

        /// <summary>
        /// What they do themselves, what floats about, and what goes by the clock. That goes for the verdict too: it comes seconds after
        /// time is up, and by then the host has long said how everything was.
        /// </summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Bounce: case Ev.Loose: case Ev.Warn: case Ev.Burn: case Ev.Quiet: case Ev.TimeUp: case Ev.Room: case Ev.Stamp: case Ev.Verdict: return true;
                case Ev.Alarm: return false;
                default: return e.Who == Mine;
            }
        }
    }
}
