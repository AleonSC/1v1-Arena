using System;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Showroom.Sim;
using UnityEngine;

namespace Showroom.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public abstract class OnlineShowTests : OnlineTests<Match, Showroom.Sim.Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Match New(int seed) => new Match(seed, About);
        protected override Follower<Match, Showroom.Sim.Event> Follower(bool watching) => new ShowFollower(watching);
        protected override Func<Match, long> Bot(int who, int seed) { var b = new Brain(0.5f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Match g, long a, long b) => g.Step(Stick.Unpack(a), Stick.Unpack(b));
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Match g, int who) => who == g.Hides ? new Vector3(g.At.x, 0f, g.At.y) : new Vector3(g.Guard.x, 0f, g.Guard.y);
        protected override Vector3 Looks(Match g, int who) => who == g.Hides ? new Vector3(g.Yaw, g.Up, g.Cushions) : new Vector3(g.Look, g.Pitch, g.Battery);
        protected override bool Over(Match g) => g.Over;
        protected override (string kind, int who) What(in Showroom.Sim.Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Throw", "Creak", "Wrong", "On", "Off" };
        protected override string Ends => "Over";
        protected override float Longest => Rules.Opening + Rules.Night + 2f;
        protected override float RivalOff => 0.45f;
    }

    public class OnlineShowJoinerHides : OnlineShowTests { protected override int About => 0; }
    public class OnlineShowJoinerGuards : OnlineShowTests { protected override int About => 1; }
}
