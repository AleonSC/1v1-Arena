using System;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Rc.Sim;
using UnityEngine;
using Event = Rc.Sim.Event;

namespace Rc.Tests
{
    /// <summary>The host's race and the joiner's, with a line in between, in each of the places. How to run these: README, "Tests".</summary>
    [TestFixture(Place.Rug)]
    [TestFixture(Place.Dirt)]
    [TestFixture(Place.Chalk)]
    public class OnlineRcTests : OnlineTests<Game, Event>
    {
        readonly int place;
        public OnlineRcTests(Place place) { this.place = (int)place; }

        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override bool Wide => false;
        protected override int About => place;
        protected override Game New(int seed) => new Game(seed, place);
        protected override Follower<Game, Event> Follower(bool watching) => new RcFollower(watching);
        protected override Func<Game, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Game g, long a, long b) { g.Step(Stick.Unpack(a), Stick.Unpack(b)); g.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Game g, int who) => new Vector3(g.Cars[who].Pos.x, g.Cars[who].Pos.y, g.Cars[who].High);
        protected override Vector3 Looks(Game g, int who) => new Vector3(Mathf.Cos(g.Cars[who].Yaw * Mathf.Deg2Rad), Mathf.Sin(g.Cars[who].Yaw * Mathf.Deg2Rad), (float)g.Cars[who].Act);
        protected override bool Over(Game g) => g.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Ready", "Light", "Battery", "Lap", "Jump" };
        protected override string Ends => "Finish";
        protected override float Longest => Rules.PickFor + Rules.CountFor + Rules.RaceFor + 5f;
        protected override float RivalSpeed => 7f;
        protected override float RivalOff => 0.2f;
        // They run into each other: nobody can foresee that
        protected override float OwnOff => 0.35f;
        protected override float Jump => 0.3f;
        /// <summary>The same on both machines from the start.</summary>
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "Track" || f.Name == "Cat";

        /// <summary>One press is one car further, however slow the line.</summary>
        [Test]
        public void OnePressIsOneCarFurther([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            two.Red = _ => 0;
            var press = new Stick();
            two.Blue = _ => press.Pack();
            two.Line.Run(1);
            Assert.AreEqual(Model.Rally, two.Joiner.Sim.Cars[1].Model);
            press = new Stick { Right = true };
            two.Line.Run(0.5);
            Assert.AreEqual(Model.Buggy, two.Joiner.Sim.Cars[1].Model);
            Assert.AreEqual(Model.Buggy, two.Host.Cars[1].Model);
            press = new Stick { Ok = true };
            two.Line.Run(0.5);
            Assert.IsTrue(two.Host.Cars[1].Ready);
            Assert.IsFalse(two.Host.Cars[0].Ready);
            Assert.AreEqual(Phase.Pick, two.Joiner.Sim.Phase);
        }
    }
}
