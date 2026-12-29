using System;
using Claim.Sim;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using UnityEngine;
using Event = Claim.Sim.Event;

namespace Claim.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineClaimTests : OnlineTests<Dig, Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Dig New(int seed) => new Dig(seed);
        protected override Follower<Dig, Event> Follower(bool watching) => new ClaimFollower(watching);
        protected override Func<Dig, long> Bot(int who, int seed) { var b = new Brain(0.8f, seed); return d => b.Think(d, who).Pack(); }
        protected override void Step(Dig d, long a, long b)
        {
            d.Step(Over(d) ? Stick.Idle(d.M[0]) : Stick.Unpack(a), Over(d) ? Stick.Idle(d.M[1]) : Stick.Unpack(b));
            d.Events.Clear();
        }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Dig d, int who) => d.M[who].Pos;
        protected override Vector3 Looks(Dig d, int who) => d.M[who].Fwd;
        // The arena ends it when the time is up, not the game
        protected override bool Over(Dig d) => d.Over || d.Time >= Rules.Seconds;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Mined", "Hooked", "Bank", "Throw", "Stick", "Blast", "Dazed", "Cut" };
        protected override string Ends => null;
        protected override bool ByClock => true;
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "there"; // only used while it is sent
        // The other one's cutter pushes them about and cuts the load off their line, and now and then the two of them bump into each other.
        // Nobody but the host knows that in time
        protected override float OwnOff => 0.1f;
        protected override float Jump => 0.1f;

        /// <summary>The host's game goes the same way whether somebody listens or not.</summary>
        [Test]
        public void SendingItChangesNothing()
        {
            Dig sent = New(6), quiet = New(6);
            Func<Dig, long> red = Bot(0, 1), blue = Bot(1, 2);
            var tape = new Tape();
            for (int i = 0; i < 3600; i++)
            {
                long a = Again(red(quiet)), b = Again(blue(quiet));
                Step(quiet, a, b); Step(sent, a, b);
                sent.Sync(tape.Start(true));
            }
            Assert.Greater(quiet.Moments.Count, 20);
            Assert.IsEmpty(Copies.Compare(quiet, sent, Skip));
        }

        /// <summary>Both hang above everything, looking at each other, and don't do anything.</summary>
        Two Facing(double latency, float gap)
        {
            var two = Pair(3, latency, 0.01);
            two.Red = _ => new Stick { Yaw = 0f }.Pack();
            two.Blue = _ => new Stick { Yaw = 180f }.Pack();
            two.Line.Run(2);
            for (int i = 0; i < 2; i++) { two.Host.M[i].Pos = new Vector3(0f, 100f, i * gap); two.Host.M[i].Vel = Vector3.zero; }
            two.Line.Run(1);
            return two;
        }

        /// <summary>What they throw and let go of leaves their hands at once, once, and doesn't come back.</summary>
        [Test]
        public void WhatTheyThrowLeavesAtOnceAndOnlyOnce([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Facing(latency, 300f);
            var mine = two.Host.M[1];
            two.Host.Pieces[7] = new Piece { There = true, Kind = Ore.Gold, On = 1, By = 1, Into = -1, Pos = mine.Pos + Vector3.forward * 2f };
            mine.Line[0] = 7; mine.Count = 1;
            two.Line.Run(1);
            Assert.AreEqual(1, two.Joiner.Sim.M[1].Count);
            int told = two.Joiner.EventCount, tosses = 0, drops = 0;
            float far = 0f, back = 0f;
            two.Line.Seen = () =>
            {
                for (; told < two.Joiner.EventCount; told++)
                {
                    var e = two.Joiner.Events[told % two.Joiner.Events.Length];
                    if (e.Kind == Ev.Throw) tosses++; else if (e.Kind == Ev.Dropped) drops++;
                }
                foreach (var c in two.Joiner.Sim.Charges)
                    if (c.State == Stuck.Flying) { float now = two.Joiner.Sim.M[1].Pos.z - c.Pos.z; back = Mathf.Max(back, far - now); far = now; }
            };
            two.Blue = _ => new Stick { Yaw = 180f, Throw = true, Drop = true }.Pack();
            two.Line.Run(0.05);
            Assert.AreEqual(1, tosses, "within three frames"); Assert.AreEqual(1, drops);
            Assert.AreEqual(0, two.Joiner.Sim.M[1].Count);
            two.Blue = _ => new Stick { Yaw = 180f }.Pack();
            two.Line.Run(1);
            Assert.AreEqual(1, tosses); Assert.AreEqual(1, drops);
            Assert.Greater(far, 20f);
            Assert.Less(back, 0.001f, "it came back");
            Assert.AreEqual(Rules.Charges - 1, two.Host.M[1].Charges);
            Assert.AreEqual(0, two.Host.M[1].Count);
        }

        /// <summary>A charge that gets to the other one waits there: whether it sticks is for the host to say.</summary>
        [Test]
        public void OnlyTheHostSaysWhoIsHit([Values(0.05, 0.12)] double latency)
        {
            var two = Facing(latency, 14f);
            bool early = false, waited = false;
            Func<Dig, bool> hit = d => Array.Exists(d.Charges, c => c.State == Stuck.Miner) || !d.M[0].Awake;
            bool there = false;
            two.Line.Stepped = () => there |= hit(two.Host);
            two.Line.Seen = () => { early |= !there && hit(two.Joiner.Sim); waited |= Array.Exists(two.Joiner.Sim.Charges, c => c.Waits); };
            var at = two.Joiner.Sim.M[0].Pos - two.Joiner.Sim.Eye(two.Joiner.Sim.M[1]);
            var aim = new Stick { Yaw = Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg, Pitch = Mathf.Atan2(at.y, -at.z) * Mathf.Rad2Deg };
            two.Blue = _ => aim.Pack();
            two.Line.Run(0.5);
            aim.Throw = true;
            two.Line.Run(1.5);
            Assert.IsTrue(there, "it went past");
            Assert.IsTrue(hit(two.Joiner.Sim));
            Assert.IsTrue(waited);
            two.Line.Run(2.5);
            Assert.IsFalse(two.Host.M[0].Awake);
            Assert.IsFalse(two.Joiner.Sim.M[0].Awake);
            Assert.IsFalse(early, "the joiner knew first");
        }
    }
}
