using System;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Scrap.Sim;
using UnityEngine;

namespace Scrap.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineScrapTests : OnlineTests<Box, Moment>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Pad.Taps;
        protected override Box New(int seed) => new Box(seed);
        protected override Follower<Box, Moment> Follower(bool watching) => new ScrapFollower(watching);
        protected override Func<Box, long> Bot(int who, int seed) { var b = new Brain(seed, 0.7f); return g => b.Think(g, who).Pack(); }
        protected override void Step(Box g, long a, long b) => g.Step(Pad.Unpack(a), Pad.Unpack(b));
        protected override long Again(long pressed) => Pad.Unpack(pressed).Pack();
        protected override Vector3 At(Box g, int who) => g.Robots[who].At;
        protected override Vector3 Looks(Box g, int who) => new Vector3(g.Robots[who].Row, g.Robots[who].Done ? 1f : 0f, 0f);
        protected override bool Over(Box g) => g.Phase == Phase.Over;
        protected override (string kind, int who) What(in Moment e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Ready", "Flip", "Plate", "Wheel", "Part", "Out", "Toll" };
        protected override string Ends => "Won";
        protected override float Longest => 260f;
        // Two robots that lie on each other go where both are driven.
        protected override float OwnOff => 0.9f;
        protected override float RivalSpeed => 6f;
        protected override float Jump => 0.35f;
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "contacts" || f.Name == "count" || f.Name == "pads" || f.Name == "spec" || f.Name == "Standing";
    }
}
