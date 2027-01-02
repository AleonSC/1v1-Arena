using System;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Splash.Sim;
using UnityEngine;
using Event = Splash.Sim.Event;

namespace Splash.Tests
{
    /// <summary>The host's fight and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineSplashTests : OnlineTests<Game, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Keys.Taps;
        protected override bool Wide => false;
        protected override Game New(int seed) => new Game();
        protected override Follower<Game, Event> Follower(bool watching) => new SplashFollower(watching);
        protected override Func<Game, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who); }
        protected override void Step(Game g, long a, long b) => g.Step((int)a, (int)b);
        protected override long Again(long pressed) => pressed & 1023;
        // A fighter is 430 tall: about the same as metres, then
        protected override Vector3 At(Game g, int who) => new Vector3(g.P[who].X, g.P[who].Y) / 240f;
        protected override Vector3 Looks(Game g, int who) => new Vector3(g.P[who].Face, 0f, 0f);
        protected override bool Over(Game g) => g.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), Mathf.Max(0, e.Who));
        protected override string[] Counted => new[] { "Hit", "Block", "Break", "Beam", "Fall" };
        protected override string Ends => "Won";
        // Every blow throws whoever it hits, and their own machine only hears of it when it has happened
        protected override float OwnOff => 0.05f;
        protected override float OwnSpeed => 9f;
        protected override float RivalSpeed => 7f;
        protected override float Longest => 120f;
    }
}
