using System;
using Belt.Sim;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using UnityEngine;
using Event = Belt.Sim.Event;
using Is = Belt.Sim.Is;

namespace Belt.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineBeltTests : OnlineTests<Sorting, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Sorting New(int seed) => new Sorting(seed);
        protected override Follower<Sorting, Event> Follower(bool watching) => new BeltFollower(null, watching);
        protected override Func<Sorting, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Sorting g, long a, long b) { g.Step(Stick.Unpack(a), Stick.Unpack(b)); g.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Sorting g, int who) => new Vector3(g.S[who].Hand.X, 0f, g.S[who].Hand.Z);
        protected override Vector3 Looks(Sorting g, int who) => new Vector3(g.S[who].Run, g.S[who].Good[0] + g.S[who].Good[1] - g.S[who].Bad[2], g.S[who].Holding);
        protected override bool Over(Sorting g) => g.Done;
        protected override bool ByClock => true;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Grab", "File", "Bin", "Throw", "Arrive", "Tool", "Missed", "Change", "Box" };
        protected override string Ends => "Total";
        // A hand is a lot quicker than a runner, and nobody knows where the other one's goes next: it stays where it was last
        protected override float RivalOff => 0.3f;

        /// <summary>From the belt into a slot, with everything in between: what they have in their hand is what they have on the host's machine.</summary>
        [Test]
        public void WhatTheyTakeGoesWhereTheyPutIt([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            var press = new Stick();
            two.Red = _ => 0;
            two.Blue = _ => press.Pack();
            two.Line.Run(3);
            var side = two.Joiner.Sim.S[1];
            int had = -1;
            for (int i = 0; i < Side.Most; i++) if (side.Items[i].State == Is.Belt && side.Items[i].X > -1.5f && side.Items[i].X < 1f) had = i;
            Assert.GreaterOrEqual(had, 0, "nothing there");
            int id = side.Items[had].Id;
            press = new Stick { X = side.Items[had].X, Z = side.Items[had].Z, Held = Stick.Take };
            two.Line.Run(0.05);
            Assert.AreEqual(had, two.Joiner.Sim.S[1].Holding, "within three frames");
            press.X = Place.OutX(2); press.Z = Place.OutZ(2);
            bool lost = false;
            two.Line.Seen = () => lost |= two.Joiner.Sim.S[1].Holding != had;
            two.Line.Run(0.6);
            Assert.IsFalse(lost, "it falls out of their hand");
            two.Line.Seen = null;
            press.Held = 0;
            two.Line.Run(0.05);
            Assert.AreEqual((id, Is.Drop, 2), (two.Joiner.Sim.S[1].Items[had].Id, two.Joiner.Sim.S[1].Items[had].State, two.Joiner.Sim.S[1].Items[had].To));
            two.Line.Run(1);
            foreach (var g in new[] { two.Host, two.Joiner.Sim }) Assert.AreEqual(1, g.S[1].Good[2] + g.S[1].Bad[2]);
            Assert.AreEqual(two.Host.S[1].Good[2], two.Joiner.Sim.S[1].Good[2]);
        }

        /// <summary>Six quick clicks on a tool they don't have: six times they hear that they don't.</summary>
        [Test]
        public void EveryClickCountsOnce([Values(0.002, 0.12)] double latency, [Values(60, 144)] double joinerFps)
        {
            var two = Pair(3, latency, 0.02, 60, joinerFps);
            int n = -1;
            two.Red = _ => 0;
            two.Blue = g => { var s = new Stick { Held = n >= 0 && n < 90 && n++ % 15 < 5 ? Stick.Use : 0 }; return s.Pack(); };
            two.Line.Run(3);
            n = 0;
            int before = two.Host.Moments.Count, shown = two.Joiner.EventCount;
            two.Line.Run(2.5);
            int Clicks(Func<int, Event> all, int from, int to) { int many = 0; for (int i = from; i < to; i++) { var e = all(i); if (e.Who == 1 && e.Kind == Ev.NotYet) many++; } return many; }
            int there = Clicks(i => two.Host.Moments[i], before, two.Host.Moments.Count), here = Clicks(i => two.Joiner.Events[i % two.Joiner.Events.Length], shown, two.Joiner.EventCount);
            Assert.AreEqual((6, 6), (there, here));
        }
    }
}
