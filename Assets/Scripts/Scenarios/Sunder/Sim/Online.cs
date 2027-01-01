using Foresight;

namespace Sunder.Sim
{
    /// <summary>
    /// The fight on the joiner's machine, a little ahead of the host's: see Foresight. What they press does the same on both, in the very
    /// same step. The other one goes on with what they held last, until the host knows better, and only the host knocks anybody out.
    /// </summary>
    public sealed class SunderFollower : Follower<Duel, Event>
    {
        const int Mine = 1;
        /// <summary>The same thing, foreseen and from the host, is no more steps apart than this.</summary>
        const int Near = 20;

        readonly System.Func<Hold> take;
        /// <summary>After every step that moves the picture on, but not after those that are played again.</summary>
        public System.Action<Duel> Stepped;
        bool on;

        /// <param name="take">What the hands here do in the next step. Null: what Run is told.</param>
        public SunderFollower(bool watching = false, System.Func<Hold> take = null) : base(Rules.Frame, Hold.Taps, Duel.Kept, true, watching) { this.take = take; }

        protected override Duel New(int id, int about) => new Duel(about) { Led = true };

        protected override long Press(long input) { on = true; return take != null ? take().Pack() : input; }

        protected override void Step(Duel d, long mine)
        {
            d.Step(d.P[0].Hands, Watching ? d.P[1].Hands : Hold.Unpack(mine));
            d.Events.Clear(); // they are in Events here
            if (on) Stepped?.Invoke(d);
            on = false;
        }

        protected override bool Same(in Event a, in Event b) => a.Kind == b.Kind && a.Who == b.Who && UnityEngine.Mathf.Abs(a.Step - b.Step) <= Near;

        /// <summary>What they do and what is done to them, and the blows they land. What the other one decides to do, only the host knows.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Ko: case Ev.Clash: case Ev.ClashWon: case Ev.Column: return false;
                case Ev.BigHit: return e.Who == Mine || Sim.P[Mine].St != St.Chase; // whoever is being chased may slip away until the very end
                case Ev.Hit: case Ev.BoltHit: case Ev.BeamHit: case Ev.Bounce: case Ev.Block: case Ev.Break: return true;
                default: return e.Who == Mine;
            }
        }
    }
}
