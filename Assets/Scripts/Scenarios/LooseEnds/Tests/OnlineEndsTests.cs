using System;
using Ends.Sim;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using UnityEngine;
using Event = Ends.Sim.Event;

namespace Ends.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineEndsTests : OnlineTests<Cleanup, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Cleanup New(int seed) => new Cleanup(seed);
        protected override Follower<Cleanup, Event> Follower(bool watching) => new EndsFollower(watching);
        protected override Func<Cleanup, long> Bot(int who, int seed) { var b = new Brain(0.8f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Cleanup g, long a, long b) { g.Step(Stick.Unpack(a), Stick.Unpack(b)); g.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Cleanup g, int who) => g.C[who].Pos;
        protected override Vector3 Looks(Cleanup g, int who) => g.C[who].Fwd;
        protected override bool Over(Cleanup g) => g.Done;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Take", "Place", "Tight", "Undone", "Throw", "Kick", "Dazed", "Loose", "Alarm" };
        protected override string Ends => "Verdict";
        protected override bool ByClock => true;
        protected override float Longest => 230f; // with the inspection
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "report"; // made anew from the rest

        // They float shoulder to shoulder half of the time and push each other about, and now and then one shoves the other away.
        // Nobody but the host knows that in time
        protected override float OwnOff => 0.15f;
        protected override float Jump => 0.05f;

        /// <summary>Both in the cargo bay with nothing else about, the joiner looking down its length.</summary>
        Two Alone(double latency, Vector3 red, Vector3 blue)
        {
            var two = Pair(3, latency, 0.01);
            two.Red = _ => new Stick { Yaw = 90f }.Pack();
            two.Blue = _ => new Stick { Yaw = 90f }.Pack();
            two.Line.Run(2);
            var g = two.Host;
            for (int k = 0; k < g.T.Length; k++) if (g.T[k].Kind != Kind.Plug) { g.T[k].Pos = new Vector3(-3f + 0.05f * (k % 5), 0.9f, 0.9f); g.T[k].Vel = Vector3.zero; }
            g.C[0].Pos = red; g.C[1].Pos = blue;
            foreach (var c in g.C) { c.Vel = Vector3.zero; c.Dazed = 0f; }
            two.Line.Run(1);
            return two;
        }

        static int Told(Two two, ref int from, Ev kind)
        {
            int n = 0;
            for (; from < two.Joiner.EventCount; from++) if (two.Joiner.Events[from % two.Joiner.Events.Length].Kind == kind) n++;
            return n;
        }

        /// <summary>What they throw leaves their hand at once, once, and doesn't come back.</summary>
        [Test]
        public void WhatTheyThrowLeavesAtOnceAndOnlyOnce([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Alone(latency, Vector3.zero, new Vector3(3.2f, 0f, 0f));
            int bag = Station.FirstBag;
            two.Host.C[1].Hand = bag; two.Host.T[bag].By = 1; two.Host.T[bag].Pos = two.Host.C[1].Pos;
            two.Line.Run(1);
            Assert.AreEqual(bag, two.Joiner.Sim.C[1].Hand);
            int told = two.Joiner.EventCount, throws = 0;
            float far = 0f, back = 0f;
            two.Line.Seen = () =>
            {
                throws += Told(two, ref told, Ev.Throw);
                if (throws == 0 || far > 3f) return;
                float now = two.Joiner.Sim.T[bag].Pos.x;
                back = Mathf.Max(back, far - now); far = now;
            };
            two.Blue = _ => new Stick { Yaw = 90f, Throw = true }.Pack();
            two.Line.Run(0.05);
            Assert.AreEqual(1, throws, "within three frames");
            Assert.AreEqual(-1, two.Joiner.Sim.C[1].Hand);
            two.Blue = _ => new Stick { Yaw = 90f }.Pack();
            two.Line.Run(1);
            Assert.AreEqual(1, throws);
            Assert.AreEqual(-1, two.Host.C[1].Hand);
            Assert.Greater(two.Host.T[bag].Pos.x, 5f);
            Assert.Less(back, 0.001f, "it came back");
        }

        /// <summary>A tap on the wall sends them off once, and they never slide back.</summary>
        [Test]
        public void ATapPushesOffOnlyOnce([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Alone(latency, Vector3.zero, new Vector3(3.2f, -0.9f, 0f));
            int told = two.Joiner.EventCount, kicks = 0;
            float far = two.Joiner.Sim.C[1].Pos.x, back = 0f;
            two.Line.Seen = () =>
            {
                kicks += Told(two, ref told, Ev.Kick);
                float now = two.Joiner.Sim.C[1].Pos.x;
                back = Mathf.Max(back, far - now); far = now;
            };
            two.Blue = _ => new Stick { Yaw = 90f, Hold = true }.Pack();
            two.Line.Run(0.1);
            two.Blue = _ => new Stick { Yaw = 90f }.Pack();
            two.Line.Run(0.05);
            Assert.AreEqual(1, kicks, "within three frames");
            two.Line.Run(1);
            Assert.AreEqual(1, kicks);
            Assert.Greater(far, 5f);
            Assert.Less(back, 0.001f, "they slid back");
        }

        /// <summary>A shove pushes them off themselves at once. Whether it has got the other one is for the host to say.</summary>
        [Test]
        public void OnlyTheHostSaysWhoIsShoved([Values(0.05, 0.12)] double latency)
        {
            var two = Alone(latency, new Vector3(4.2f, 0f, 0f), new Vector3(3.2f, 0f, 0f));
            int told = two.Joiner.EventCount, shoves = 0;
            bool hit = false, early = false;
            two.Line.Stepped = () => hit |= !two.Host.C[0].Awake;
            two.Line.Seen = () =>
            {
                shoves += Told(two, ref told, Ev.Shove);
                early |= !hit && (!two.Joiner.Sim.C[0].Awake || two.Joiner.Sim.C[0].Vel.magnitude > 1f);
            };
            two.Blue = _ => new Stick { Yaw = 90f, Throw = true }.Pack();
            two.Line.Run(0.05);
            Assert.AreEqual(1, shoves, "within three frames");
            Assert.Less(two.Joiner.Sim.C[1].Vel.x, -1f, "and back they go");
            two.Line.Run(latency * 2 + 0.1);
            Assert.IsTrue(hit);
            Assert.IsFalse(two.Joiner.Sim.C[0].Awake);
            Assert.IsFalse(early, "the joiner knew first");
            two.Line.Run(1);
            Assert.AreEqual(1, shoves);
        }
    }
}
