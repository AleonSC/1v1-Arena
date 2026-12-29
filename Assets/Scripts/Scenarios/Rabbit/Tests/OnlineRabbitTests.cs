using System;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Rabbit.Sim;
using UnityEngine;

namespace Rabbit.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineRabbitTests : OnlineTests<Tumble, Moment>
    {
        protected override float Dt => Rules.Dt;
        protected override long Taps => Stick.Taps;
        protected override Tumble New(int seed) => new Tumble(seed);
        protected override Follower<Tumble, Moment> Follower(bool watching) => new RabbitFollower(watching);
        protected override Func<Tumble, long> Bot(int who, int seed) { var b = new Brain(0.5f, seed); return f => b.Think(f, who).Pack(); }
        protected override void Step(Tumble f, long a, long b) => f.Step(Stick.Unpack(a), Stick.Unpack(b));
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Tumble f, int who) => f.P[who].At;
        protected override Vector3 Looks(Tumble f, int who) => new Vector3(f.P[who].Hearts, 0f, 0f);
        protected override bool Over(Tumble f) => f.Over;
        protected override (string kind, int who) What(in Moment e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Hit" };
        protected override string Ends => "Out";
        protected override float Longest => 400f;
        protected override float OwnOff => 0.9f; // they knock each other about, and where from can't be foreseen
        protected override float RivalSpeed => 6f;
        protected override float Jump => 0.35f;
    }
}
