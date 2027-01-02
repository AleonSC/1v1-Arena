using System;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using UnityEngine;
using Watch.Sim;

namespace Watch.Tests
{
    /// <summary>The host's round and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineWatchTests : OnlineTests<Match, Watch.Sim.Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override bool Wide => false;
        protected override Match New(int seed) => new Match(seed);
        protected override Follower<Match, Watch.Sim.Event> Follower(bool watching) => new WatchFollower(watching);
        protected override Func<Match, long> Bot(int who, int seed) { var b = new Brain(0.6f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Match g, long a, long b) => g.Step(Stick.Unpack(a), Stick.Unpack(b));
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Match g, int who) => new Vector3(g.P[who].Pins + g.P[who].Pin, 0f, 0f);
        protected override Vector3 Looks(Match g, int who) => new Vector3(g.P[who].Head, 0f, 0f);
        protected override bool Over(Match g) => g.Over;
        protected override (string kind, int who) What(in Watch.Sim.Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Down", "Up", "Pin", "Step", "Turn" };
        protected override string Ends => "Over";
        protected override float Longest => Rules.Bulb + 1f;
    }
}
