using System;
using Foresight;
using Foresight.Tests;
using Laser.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Laser.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineLaserTests : OnlineTests<Match, Laser.Sim.Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Match New(int seed) => new Match();
        protected override Follower<Match, Laser.Sim.Event> Follower(bool watching) => new LaserFollower(watching);
        protected override Func<Match, long> Bot(int who, int seed) { var b = new Brain(0.5f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Match g, long a, long b) => g.Step(Stick.Unpack(a), Stick.Unpack(b));
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Match g, int who) => g.P[who].At;
        protected override Vector3 Looks(Match g, int who) => new Vector3(g.P[who].Yaw, g.P[who].Pitch, 0f);
        protected override bool Over(Match g) => g.Over;
        protected override (string kind, int who) What(in Laser.Sim.Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Shot", "Tag", "Tower" };
        protected override string Ends => "Over";
        protected override float Longest => 185f;
        protected override float RivalSpeed => Rules.Run;
    }
}
