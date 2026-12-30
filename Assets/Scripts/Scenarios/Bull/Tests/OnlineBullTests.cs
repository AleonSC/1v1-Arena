using System;
using Bull.Sim;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using UnityEngine;
using Event = Bull.Sim.Event;

namespace Bull.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineBullTests : OnlineTests<Match, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override bool Wide => false;
        protected override Match New(int seed) => new Match(seed);
        protected override Follower<Match, Event> Follower(bool watching) => new BullFollower(watching);
        protected override Func<Match, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Match g, long a, long b) { g.Step(Stick.Unpack(a), Stick.Unpack(b)); g.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        /// <summary>How their ride goes.</summary>
        protected override Vector3 At(Match g, int who) => g.Rider == who ? new Vector3(g.Ride * 0.1f, g.Grip, g.Call.Done) : Vector3.zero;
        protected override Vector3 Looks(Match g, int who) => g.Rider == who ? new Vector3(g.Call.T, g.Call.Needle, g.Call.Step) : Vector3.zero;
        protected override bool Over(Match g) => g.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Mount", "Go", "Call", "Good", "Perfect", "Miss", "Slip", "Pace", "Thrown" };
        protected override string Ends => "Home";
        protected override float Longest => 420f;
        protected override float RivalOff => 0.12f;
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "seed"; // both know it from the start
    }
}
