using System;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Quiet.Sim;
using UnityEngine;

namespace Quiet.Tests
{
    /// <summary>The host's night and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineQuietTests : OnlineTests<Match, Quiet.Sim.Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Match New(int seed) => new Match(seed);
        protected override Follower<Match, Quiet.Sim.Event> Follower(bool watching) => new QuietFollower(watching);
        protected override Func<Match, long> Bot(int who, int seed) { var b = new Brain(0.6f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Match g, long a, long b) => g.Step(Stick.Unpack(a), Stick.Unpack(b));
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Match g, int who) => new Vector3(g.P[who].At.x, 0f, g.P[who].At.y);
        protected override Vector3 Looks(Match g, int who) => new Vector3(g.P[who].Yaw, 0f, 0f);
        protected override bool Over(Match g) => g.Over;
        protected override (string kind, int who) What(in Quiet.Sim.Event e) => (e.Kind == Ev.Noise ? e.What.ToString() : e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Took", "Shush", "Threw", "Stomp", "Tap", "Creak" };
        protected override string Ends => "Over";
        protected override float Longest => Rules.Seconds + 2f;
        protected override float RivalSpeed => Rules.Run;
    }
}
