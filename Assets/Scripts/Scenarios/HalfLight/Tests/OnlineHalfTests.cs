using System;
using Foresight;
using Foresight.Tests;
using HalfPipe.Sim;
using NUnit.Framework;
using UnityEngine;

namespace HalfPipe.Tests
{
    /// <summary>The host's race and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineHalfTests : OnlineTests<Race, Moment>
    {
        protected override float Dt => Rules.Dt;
        protected override long Taps => Stick.Taps;
        protected override bool Wide => false;
        protected override Race New(int seed) => new Race();
        protected override Follower<Race, Moment> Follower(bool watching) => new HalfFollower(watching);
        protected override Func<Race, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Race g, long a, long b) { g.Step(Stick.Unpack(a), Stick.Unpack(b)); g.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        // Round the pipe in units too
        protected override Vector3 At(Race g, int who) => new Vector3(g.Riders[who].S, Track.R * Mathf.Cos(g.Riders[who].A * Mathf.Deg2Rad), Track.R * Mathf.Sin(g.Riders[who].A * Mathf.Deg2Rad));
        protected override Vector3 Looks(Race g, int who) => new Vector3(g.Riders[who].V / 1000f, g.Riders[who].Steer, 0f);
        protected override bool Over(Race g) => g.Over;
        protected override (string kind, int who) What(in Moment e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Pad", "Smash", "Boom", "Top", "Dash" };
        protected override string Ends => "Finish";
        protected override float Longest => Rules.Seconds;
        // Three hundred units a second, and all that slows somebody down comes at once
        protected override float RivalSpeed => 60f;
        protected override float RivalOff => 1f;
        // Whoever is behind another's light may find that it went somewhere else
        protected override float OwnOff => 0.6f;
        protected override float OwnSpeed => 12f;
        protected override float Jump => 0.6f;
    }
}
