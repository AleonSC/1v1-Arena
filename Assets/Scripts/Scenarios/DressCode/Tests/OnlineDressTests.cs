using System;
using Robed.Sim;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using UnityEngine;
using Event = Robed.Sim.Event;

namespace Robed.Tests
{
    /// <summary>The host's fight and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineDressTests : OnlineTests<Game, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Keys.Taps;
        protected override bool Wide => false;
        protected override Game New(int seed) => new Game(seed);
        protected override Follower<Game, Event> Follower(bool watching) => new DressFollower(watching);
        protected override Func<Game, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who); }
        protected override void Step(Game g, long a, long b) => g.Step(a, b);
        protected override long Again(long pressed) => Keys.Unpack(pressed).Pack();
        protected override Vector3 At(Game g, int who) => g.P[who].At;
        // They turn to the other one by themselves, so this is only as fresh as where the other one is
        protected override Vector3 Looks(Game g, int who) => Vector3.zero;
        protected override bool Over(Game g) => g.Phase == Phase.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), Mathf.Max(0, e.Who));
        protected override string[] Counted => new[] { "Hit", "Block", "Parry", "Missed", "Break", "Take", "Fall" };
        protected override string Ends => "Won";
        // Every blow throws whoever it hits, and their own machine only hears of it when it has happened
        protected override float OwnOff => 0.05f;
        protected override float OwnSpeed => 9f;
        protected override float RivalSpeed => 7f;
        protected override float Longest => 150f;
    }
}
