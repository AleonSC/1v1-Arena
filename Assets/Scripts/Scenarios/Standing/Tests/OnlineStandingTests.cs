using System;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Standing.Sim;
using UnityEngine;

namespace Standing.Tests
{
    /// <summary>The host's round and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineStandingTests : OnlineTests<Duel, Standing.Sim.Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Duel New(int seed) => new Duel(seed) { Trust = true };
        protected override Follower<Duel, Standing.Sim.Event> Follower(bool watching) => new StandingFollower(watching);
        protected override Func<Duel, long> Bot(int who, int seed) { var b = new Brain(0.5f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Duel g, long a, long b) => g.Step(Stick.Unpack(a), Stick.Unpack(b));
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Duel g, int who) => g.P[who].At;
        protected override Vector3 Looks(Duel g, int who) => new Vector3(g.P[who].Yaw, g.P[who].Pitch, 0f);
        protected override bool Over(Duel g) => g.Phase == Phase.Over;
        protected override (string kind, int who) What(in Standing.Sim.Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Hurt", "Load", "Healed", "Go", "Frag" };
        protected override string Ends => "End";
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "Trust" || f.Name == "parts" || f.Name == "two";
        protected override float Longest => 260f;
        protected override float RivalSpeed => 7f;
        /// <summary>A hit makes them slower at once, and some throw them back.</summary>
        protected override float OwnOff => 0.02f;
        protected override float OwnSpeed => 3f;
    }
}
