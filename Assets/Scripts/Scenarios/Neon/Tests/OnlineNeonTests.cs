using System;
using Foresight;
using Foresight.Tests;
using Neon.Sim;
using NUnit.Framework;
using UnityEngine;
using Event = Neon.Sim.Event;

namespace Neon.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineNeonTests : OnlineTests<Game, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Game New(int seed) => new Game(seed);
        protected override Follower<Game, Event> Follower(bool watching) => new NeonFollower(watching);
        protected override Func<Game, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Game g, long a, long b)
        {
            g.Step(g.Over ? Stick.Idle(g.R[0]) : Stick.Unpack(a), g.Over ? Stick.Idle(g.R[1]) : Stick.Unpack(b));
            g.Events.Clear();
        }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Game g, int who) => g.R[who].Root;
        protected override Vector3 Looks(Game g, int who) => new Vector3(g.R[who].Yaw, g.R[who].Pitch, (float)g.R[who].Act);
        protected override bool Over(Game g) => g.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Throw", "Hit", "Catch", "Dodge", "Plant", "Pick" };
        protected override string Ends => "Won";
        // How they stand follows from the rest
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "Poses" || f.Name == "outNow";

        /// <summary>One dive is one dive: it doesn't begin again whenever the host says something.</summary>
        [Test]
        public void ADodgeBeginsAtOnceAndOnlyOnce([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            two.Red = _ => 0;
            var press = new Stick();
            two.Blue = _ => press.Pack();
            two.Line.Run(2.2);
            int begins = 0; float was = -1f, x = two.Joiner.Sim.R[1].Pos.x, back = 0f;
            two.Line.Seen = () =>
            {
                var r = two.Joiner.Sim.R[1];
                float t = r.Act == Act.Dive ? r.T : -1f;
                if (t >= 0f && (was < 0f || t < was)) begins++;
                was = t;
                back = Mathf.Max(back, r.Pos.x - x); // their right is the court's left
                x = r.Pos.x;
            };
            press = new Stick { Move = new Vector2(1f, 0f), Dodge = true };
            two.Line.Run(0.05);
            Assert.AreEqual(1, begins, "within three frames");
            press = default;
            two.Line.Run(1);
            Assert.AreEqual(1, begins);
            Assert.Less(back, 0.001f, "they went back");
            Assert.AreEqual(two.Host.R[1].Pos.x, two.Joiner.Sim.R[1].Pos.x, 0.01f);
        }
    }
}
