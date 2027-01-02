using System;
using System.Collections.Generic;
using System.Linq;
using Foresight;
using Foresight.Tests;
using Gods.Sim;
using NUnit.Framework;
using UnityEngine;
using Event = Gods.Sim.Event;

namespace Gods.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineGodsTests : OnlineTests<Creation, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Gesture.Taps;
        protected override Creation New(int seed) => new Creation(seed);
        protected override Follower<Creation, Event> Follower(bool watching) => new GodsFollower(watching);
        protected override Func<Creation, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return c => b.Think(c, who).Pack(); }
        protected override void Step(Creation c, long a, long b) { c.Step(Gesture.Unpack(a), Gesture.Unpack(b)); c.Events.Clear(); }
        protected override long Again(long pressed) => Gesture.Unpack(pressed).Pack();
        /// <summary>Nobody walks about here. It's their planet that turns: where its north pole points.</summary>
        protected override Vector3 At(Creation c, int who) => c.G[who].Turn * Vector3.up;
        protected override Vector3 Looks(Creation c, int who) => new Vector3(c.G[who].Yaw + c.G[who].Pitch * 3f, c.G[who].Work, c.G[who].Faith);
        protected override bool Over(Creation c) => c.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind == Ev.Launch || e.Kind == Ev.TimeUp ? "End" : e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Throw", "Caught", "Hit", "Splash", "Ice", "Bad", "Good", "Settle", "Gone", "Age", "Pad", "Ready", "Abort", "Topple" };
        protected override string Ends => "End";
        protected override float Longest => Rules.Seconds + Rules.Finale;
        // What they look at follows from the rest
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "On";

        static Gesture Eyes(int who, Vector3 at, bool use = false)
        {
            Table.Look(who, at, out float yaw, out float pitch);
            return Gesture.From(Vector2.zero, yaw, pitch, use ? 1 : 0);
        }

        /// <summary>One click is one meteor, and it leaves at once.</summary>
        [Test]
        public void AMeteorLeavesAtOnceAndOnlyOnce([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            two.Host.G[1].Faith = 60f;
            two.Red = _ => Eyes(0, Table.Planet(0)).Pack();
            var press = Eyes(1, Table.Planet(0));
            two.Blue = _ => press.Pack();
            two.Line.Run(3);
            int thrown = 0, landed = 0, told = 0, leaves = 0; bool there = false, soon = false; float age = 0f, back = 0f;
            two.Line.Seen = () =>
            {
                var r = two.Joiner.Sim.R[0];
                if (!r.Free && !there) leaves++;
                if (!r.Free && there) back = Mathf.Max(back, age - r.Age);
                there = !r.Free; age = r.Age;
                for (; told < two.Joiner.EventCount; told++)
                {
                    var e = two.Joiner.Events[told % two.Joiner.Events.Length];
                    if (e.Kind == Ev.Throw) thrown++;
                    if (e.Kind != Ev.Hit && e.Kind != Ev.Splash) continue;
                    landed++;
                    if (!two.Host.R[0].Free) soon = true;
                }
            };
            press.Use = true;
            two.Line.Run(0.05);
            Assert.AreEqual(1, thrown, "within three frames");
            press.Use = false;
            two.Line.Run(5);
            Assert.AreEqual(1, thrown);
            Assert.AreEqual(1, leaves);
            Assert.AreEqual(1, landed);
            Assert.IsFalse(soon, "only the host knows whether it was caught");
            Assert.Less(back, 1e-3f, "it flew backwards");
        }

        /// <summary>In the last moment before it comes down on their own screen, and that counts.</summary>
        [Test]
        public void TheJoinerCatchesWhatTheySee([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            two.Host.G[0].Faith = 60f;
            var press = Eyes(0, Table.Planet(1));
            two.Red = _ => press.Pack();
            two.Blue = c => { var r = c.R[0]; return r.Free ? Eyes(1, Table.Planet(1)).Pack() : Eyes(1, r.At, r.Age > r.Flight - 0.05f).Pack(); };
            two.Line.Run(3);
            var shown = new List<Ev>(); int told = two.Joiner.EventCount;
            two.Line.Seen = () => { for (; told < two.Joiner.EventCount; told++) shown.Add(two.Joiner.Events[told % two.Joiner.Events.Length].Kind); };
            press.Use = true;
            two.Line.Run(0.05);
            press.Use = false;
            two.Line.Run(5);
            Assert.AreEqual(1, shown.Count(e => e == Ev.Caught));
            Assert.AreEqual(0, shown.Count(e => e == Ev.Hit || e == Ev.Splash));
            Assert.AreEqual(1, two.Host.G[1].Ember);
            Assert.AreEqual(1, two.Joiner.Sim.G[1].Ember);
        }

        /// <summary>And so may the other one: until the host has heard whether they did, nobody sees it come down.</summary>
        [Test]
        public void TheOtherOneMayStillCatchIt([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            two.Host.G[1].Faith = 60f;
            var press = Eyes(1, Table.Planet(0));
            two.Blue = _ => press.Pack();
            two.Red = c => { var r = c.R[0]; return r.Free ? Eyes(0, Table.Planet(0)).Pack() : Eyes(0, r.At, r.Age > r.Flight - 0.05f).Pack(); };
            two.Line.Run(3);
            var shown = new List<Ev>(); int told = two.Joiner.EventCount;
            two.Line.Seen = () => { for (; told < two.Joiner.EventCount; told++) shown.Add(two.Joiner.Events[told % two.Joiner.Events.Length].Kind); };
            press.Use = true;
            two.Line.Run(0.05);
            press.Use = false;
            two.Line.Run(5);
            Assert.AreEqual(1, shown.Count(e => e == Ev.Caught));
            Assert.AreEqual(0, shown.Count(e => e == Ev.Hit || e == Ev.Splash));
            Assert.AreEqual(1, two.Joiner.Sim.G[0].Ember);
        }

        /// <summary>A whole game with rockets and all: whatever happens is shown once, and nothing else is.</summary>
        [Test]
        public void EverythingIsShownOnce([Values(2, 4, 7)] int seed)
        {
            var two = Pair(seed, 0.08, 0.02);
            List<Event> real = new List<Event>(), shown = new List<Event>();
            int told = 0, heard = 0;
            two.Line.Stepped = () => { for (; told < two.Host.Moments.Count; told++) real.Add(two.Host.Moments[told]); };
            two.Line.Seen = () => { for (; heard < two.Joiner.EventCount; heard++) shown.Add(two.Joiner.Events[heard % two.Joiner.Events.Length]); };
            for (int i = 0; i < 245 && !two.Host.Over; i++) two.Line.Run(1);
            two.Line.Run(1);
            Assert.IsTrue(two.Joiner.Sim.Over);
            Assert.AreEqual(two.Host.Winner, two.Joiner.Sim.Winner);
            int off = 0;
            foreach (var kind in real.Concat(shown).Select(e => (e.Kind, e.Who)).Distinct())
            {
                int a = real.Count(e => (e.Kind, e.Who) == kind), b = shown.Count(e => (e.Kind, e.Who) == kind);
                off += Mathf.Abs(a - b);
                if (a != b) TestContext.WriteLine($"{kind.Kind} {kind.Who}: {a}, shown {b}");
            }
            TestContext.WriteLine($"{real.Count} events in {two.Host.Time:0} s, {off} off by; {real.Count(e => e.Kind == Ev.Ready)} countdowns, {real.Count(e => e.Kind == Ev.Abort)} stopped");
            Assert.AreEqual(0, off);
        }
    }
}
