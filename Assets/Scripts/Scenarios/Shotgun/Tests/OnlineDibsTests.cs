using System;
using Foresight;
using Foresight.Tests;
using Dibs.Sim;
using NUnit.Framework;
using UnityEngine;
using Event = Dibs.Sim.Event;

namespace Dibs.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineDibsTests : OnlineTests<Game, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override bool Wide => false;
        protected override Game New(int seed) => new Game(seed);
        protected override Follower<Game, Event> Follower(bool watching) => new DibsFollower(watching);
        protected override Func<Game, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Game g, long a, long b) { g.Step(Stick.Unpack(a), Stick.Unpack(b)); g.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Game g, int who) => new Vector3(g.P[who].Pos.x, g.P[who].High, g.P[who].Pos.y);
        /// <summary>Which way they want to go. Which way they look as well would be off for a moment whenever they are knocked over: At has that.</summary>
        protected override Vector3 Looks(Game g, int who) => g.P[who].Held.Move;
        protected override bool Over(Game g) => g.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Take", "Use", "Splat", "Hurt" };
        protected override string Ends => "Home";
        protected override float Longest => Rules.Seconds + 5f;
        protected override float RivalSpeed => 6f;
        protected override float RivalOff => 0.15f;
        // They shove and throw things at each other, and when that is about to happen can't be foreseen: otherwise they are off by nothing
        protected override float OwnOff => 0.9f;
        protected override float OwnSpeed => 6f;
        protected override float Jump => 0.3f;
        /// <summary>The same on both machines, from the same number; what lies on the shelves follows from it.</summary>
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "Seed";
    }
}
