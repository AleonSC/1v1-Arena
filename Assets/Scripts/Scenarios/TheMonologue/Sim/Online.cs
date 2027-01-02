using Foresight;
using UnityEngine;

namespace Lair.Sim
{
    /// <summary>
    /// The lair on the joiner's machine, a little ahead of the host's: see Foresight. Whoever they play answers at once. The other
    /// one goes on as they were pressing last, until the host knows better: see LairSim.Led for what waits for that.
    /// </summary>
    public sealed class LairFollower : Follower<LairSim, Moment>
    {
        public const float Dt = 1f / 60f;

        /// <summary>Which player is the hero. The joiner is always the second.</summary>
        public int HeroIs { get; private set; }

        public LairFollower(bool watching = false) : base(Dt, Pad.Taps, LairSim.Kept, false, watching) { }

        protected override LairSim New(int id, int about)
        {
            HeroIs = about;
            return new LairSim(id) { Led = Watching ? 2 : about == 1 ? 1 : 2 };
        }

        protected override void Step(LairSim s, long mine)
        {
            Pad hero = s.HeroHeld, villain = s.VillainHeld;
            if (!Watching) { if (HeroIs == 1) hero = Pad.Unpack(mine); else villain = Pad.Unpack(mine); }
            s.Step(hero, villain, Dt);
        }

        protected override bool Same(in Moment a, in Moment b) => a.Kind == b.Kind && a.What == b.What && a.Floor == b.Floor && Mathf.Abs(a.When - b.When) <= 12;

        /// <summary>What they do themselves, what is done to them, and what goes by the clock.</summary>
        protected override bool Foreseen(in Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Stopped: case Happening.Fired: return false;
                case Happening.Pick: case Happening.Spring: case Happening.Said: return HeroIs != 1;
                case Happening.Strike: return true;
                default: return HeroIs == 1;
            }
        }
    }
}
