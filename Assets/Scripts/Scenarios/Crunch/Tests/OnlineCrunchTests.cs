using System;
using Crunch.Sim;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using UnityEngine;

namespace Crunch.Tests
{
    /// <summary>The host's galaxies and the joiner's, with a line in between. The planets aren't sent, so here a hole just eats when something is thrown. How to run these: README, "Tests".</summary>
    public class OnlineCrunchTests : OnlineTests<Heavens, Moment>
    {
        protected override float Dt => Rules.Dt;
        protected override long Taps => Stick.Taps;
        protected override Heavens New(int seed) => new Heavens();
        protected override Follower<Heavens, Moment> Follower(bool watching) => new CrunchFollower(watching);
        protected override Func<Heavens, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Heavens g, long a, long b)
        {
            g.Step(Stick.Unpack(a), Stick.Unpack(b));
            foreach (var m in g.Events) if (m.Kind == Ev.Throw) { g.Feed(1 - m.Who, 5.5f, 0.4f, g.G[1 - m.Who].Count + 100); g.Feed(m.Who, 0f, 0f, g.G[m.Who].Count - 300); }
            g.Events.Clear();
        }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Heavens g, int who) => g.G[who].At;
        protected override Vector3 Looks(Heavens g, int who) => new Vector3(g.G[who].Aim.x, g.G[who].Aim.y, g.G[who].Wind);
        protected override bool Over(Heavens g) => g.Over;
        protected override (string kind, int who) What(in Moment e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Throw", "Cast" };
        protected override string Ends => "Over";
        protected override float Longest => Rules.Seconds * 2f;
        // 14 units a second, and they turn on the spot
        protected override float RivalSpeed => 14f;
        // A heavier hole is a slower one, and the rival's can slow them down
        protected override float OwnOff => 0.05f;
        protected override float OwnSpeed => 4f;
        protected override float Jump => 0.1f;

        [Test]
        public void AStickComesOutAsItWentIn()
        {
            var s = Stick.Unpack(new Stick { Move = new Vector2(-1f, 0.5f), Aim = 90f, Hold = true, Cast = 37 }.Pack());
            Assert.AreEqual(-1f, s.Move.x); Assert.AreEqual(0.5f, s.Move.y, 0.01f); Assert.AreEqual(90f, s.Aim, 0.2f);
            Assert.IsTrue(s.Hold); Assert.AreEqual(37, s.Cast);
            Assert.AreEqual(63, Stick.Unpack(Stick.Taps).Cast);
            Assert.IsFalse(Stick.Unpack(Stick.Taps).Hold);
        }
    }
}
