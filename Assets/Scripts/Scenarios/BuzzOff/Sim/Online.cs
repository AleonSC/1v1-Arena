using Foresight;

namespace Buzz.Sim
{
    /// <summary>
    /// The race on the joiner's machine, a little ahead of the host's: see Foresight. Their own drone flies, crashes and charges there
    /// as it does on the host's. The rival flies on as they were steering last, and only the host says what becomes of them, who bumped
    /// into whom, and who got home first.
    /// </summary>
    public sealed class BuzzFollower : Follower<Race, Moment>
    {
        const int Mine = 1;
        readonly Map map;
        readonly Solid house;

        /// <summary>The map is the one that the host's word is about: Map.Of(Word.Of(data).About).</summary>
        public BuzzFollower(Map map, Solid house, bool watching = false) : base(Rules.Dt, Stick.Taps, Race.Kept, true, watching) { this.map = map; this.house = house; }

        protected override Race New(int id, int about) => new Race(map, house) { Led = Watching ? 2 : Mine };

        protected override void Step(Race r, long mine)
        {
            r.Step(r.D[0].Held, Watching ? r.D[1].Held : Stick.Unpack(mine));
            r.Events.Clear(); // they are in Events here
        }

        /// <summary>It has to be the same hoop, and the same lap.</summary>
        protected override bool Same(in Moment a, in Moment b) => a.Kind == b.Kind && a.Who == b.Who
            && (a.Kind != Happening.Hoop && a.Kind != Happening.Lap || a.What == b.What);

        /// <summary>What happens to them, and what the cat is up to. Being home first or second is for the host to say.</summary>
        protected override bool Foreseen(in Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Bump: case Happening.Finish: return false;
                case Happening.Reach: return true;
                default: return m.Who == Mine;
            }
        }
    }
}
