using System;
using System.Collections.Generic;
using System.Linq;
using Aces.Sim;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using UnityEngine;
using Event = Aces.Sim.Event;

namespace Aces.Tests
{
    /// <summary>The host's battle and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineAcesTests : OnlineTests<Battle, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Battle New(int seed) => new Battle(seed);
        protected override Follower<Battle, Event> Follower(bool watching) => new AcesFollower(watching);
        protected override Func<Battle, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Battle g, long a, long b) { g.Step(Stick.Unpack(a), Stick.Unpack(b)); g.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Battle g, int who) => g.P[who].Pos;
        protected override Vector3 Looks(Battle g, int who) => g.P[who].Fwd;
        protected override bool Over(Battle g) => g.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Shot", "Hit", "Rocket", "RocketHit", "Roll", "Flares", "Down", "Back", "Pop" };
        protected override string Ends => null;
        protected override float Longest => 600f; // the clock isn't the battle's, and two bots can take their time

        /// <summary>Counts what the joiner is shown, from now on.</summary>
        static Func<Ev, int, int> Shown(Two two)
        {
            var all = new List<Event>();
            int heard = two.Joiner.EventCount;
            two.Line.Seen += () => { for (; heard < two.Joiner.EventCount; heard++) all.Add(two.Joiner.Events[heard % two.Joiner.Events.Length]); };
            return (kind, who) => all.Count(e => e.Kind == kind && e.Who == who);
        }

        /// <summary>Guns, a rocket, a roll and flares, each pressed for a moment: it happens there and then, and only once.</summary>
        [Test]
        public void EverythingTheyPressHappensAtOnceAndOnlyOnce([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            two.Red = _ => 0;
            var press = new Stick();
            two.Blue = _ => press.Pack();
            two.Line.Run(2.2);
            var shown = Shown(two);
            foreach (var (stick, kind) in new[] { (new Stick { Guns = true }, Ev.Shot), (new Stick { Rocket = true }, Ev.Rocket), (new Stick { Roll = true }, Ev.Roll), (new Stick { Flares = true }, Ev.Flares) })
            {
                press = stick;
                two.Line.Run(1 / 60.0);
                press = default;
                two.Line.Run(2 / 60.0);
                Assert.AreEqual(1, shown(kind, 1), kind + " within three frames");
                two.Line.Run(1);
                Assert.AreEqual(1, shown(kind, 1), kind.ToString());
                Assert.AreEqual(1, Enumerable.Range(0, two.Host.Moments.Count).Count(n => two.Host.Moments[n].Kind == kind), kind + " on the host's");
            }
        }

        /// <summary>A roll goes round once, whatever the host says meanwhile, and off to one side.</summary>
        [Test]
        public void ARollNeverGoesBack([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            two.Red = _ => 0;
            var press = new Stick();
            two.Blue = _ => press.Pack();
            two.Line.Run(2.2);
            int begins = 0;
            float left = 0f, back = 0f;
            var at = two.Joiner.Sim.P[1].Pos;
            two.Line.Seen = () =>
            {
                var p = two.Joiner.Sim.P[1];
                if (p.RollLeft > left) begins++;
                left = p.RollLeft;
                if (p.Rolling) back = Mathf.Max(back, Vector3.Dot(at - p.Pos, p.Right * p.RollWay));
                at = p.Pos;
            };
            press = new Stick { Roll = true, Fly = new Vector2(1f, 0f) };
            two.Line.Run(1);
            Assert.AreEqual(1, begins);
            Assert.Less(back, 0.001f, "they went back");
        }

        /// <summary>Whatever becomes of the other plane, the host has said so first.</summary>
        [Test]
        public void OnlyTheHostSaysThatTheRivalIsHit()
        {
            var two = Pair(12, 0.08, 0.02);
            var shown = Shown(two);
            var said = new Dictionary<Ev, int> { [Ev.Hit] = 0, [Ev.RocketHit] = 0, [Ev.Down] = 0, [Ev.Deflect] = 0 };
            int told = 0;
            two.Line.Stepped = () => { for (; told < two.Host.Moments.Count; told++) { var e = two.Host.Moments[told]; if (e.Who == 0 && said.ContainsKey(e.Kind)) said[e.Kind]++; } };
            two.Line.Seen += () => { foreach (var kind in said) Assert.LessOrEqual(shown(kind.Key, 0), kind.Value, kind.Key.ToString()); };
            for (int i = 0; i < 90 && !two.Host.Over; i++) two.Line.Run(1);
            Assert.Greater(said[Ev.Hit], 10, "nobody was hit");
        }

        /// <summary>Both with the trigger held all the time, which is as much as there can be.</summary>
        [Test]
        public void AWordIsNeverTooLong()
        {
            var g = New(1);
            var tape = new Tape();
            int most = 0;
            var stick = new Stick { Guns = true, Rocket = true, Boost = true, Fly = new Vector2(0.3f, 0.3f) };
            for (int i = 0; i < 3000; i++)
            {
                for (int p = 0; p < 2; p++) { g.P[p].Heat = 0f; g.P[p].Hp = Rules.Health; g.P[p].Rockets = 2; }
                Step(g, stick.Pack(), stick.Pack());
                stick.Rocket = i % 60 < 30;
                g.Sync(tape.Start(true));
                most = Math.Max(most, tape.At);
            }
            TestContext.WriteLine("at most " + most);
            Assert.Less(most, 420);
        }
    }
}
