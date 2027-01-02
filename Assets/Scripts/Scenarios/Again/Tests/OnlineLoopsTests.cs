using System;
using System.Collections.Generic;
using Foresight;
using Foresight.Tests;
using Loops.Sim;
using NUnit.Framework;
using UnityEngine;
using Event = Loops.Sim.Event;

namespace Loops.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineLoopsTests : OnlineTests<Voyage, Event>
    {
        // What everybody did is too long for a word. The follower gets it bit by bit, and has to manage with that. But a plain copy that
        // is made in the middle of a game is given the same book to write in
        readonly Dictionary<int, Note[][][]> books = new Dictionary<int, Note[][][]>();

        [SetUp]
        public void Clear() => books.Clear();

        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Voyage New(int seed)
        {
            var v = new Voyage(seed);
            if (!books.TryGetValue(seed, out var book)) { books[seed] = v.Log; return v; }
            for (int p = 0; p < 2; p++)
            {
                Array.Copy(book[p], v.Log[p], Rules.Loops);
                for (int i = 0; i < Rules.Selves; i++) v.Past[p][i].Notes = book[p][i];
            }
            return v;
        }
        protected override Follower<Voyage, Event> Follower(bool watching) => new LoopsFollower(watching);
        protected override Func<Voyage, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return v => b.Think(v, who).Pack(); }
        protected override void Step(Voyage v, long a, long b) { v.Step(Stick.Unpack(a), Stick.Unpack(b)); v.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Voyage v, int who) => new Vector3(v.Live[who].At.x, 0f, v.Live[who].At.y);
        protected override Vector3 Looks(Voyage v, int who) => new Vector3(Mathf.Repeat(v.Live[who].Yaw, 360f), (float)v.Live[who].Act, v.Loop);
        protected override bool Over(Voyage v) => v.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Grab", "Shove", "Hit", "Open", "Shut", "Burn" };
        protected override string Ends => "Escape";
        protected override float Longest => Rules.Seconds + 5f;
        // The bot's memory, and what is only used within a step
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "opened" || f.Name == "by" || f.Name == "from";

        // Whoever is pushed by the other one learns of it when the host's word gets there: a push throws them more than a metre. The test
        // below shows that nothing else puts them off
        protected override float OwnOff => 0.3f;

        /// <summary>Red pushes whoever isn't there yet, on the way to blue's door.</summary>
        static Stick Traps(Voyage v)
        {
            Vector2 way = new Vector2(1.8f, 10.5f) - v.Live[0].At;
            return way.magnitude > 0.3f ? Stick.From(new Vector2(0f, 1f), Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, 0) : Stick.From(Vector2.zero, v.T % 160 < 80 ? 0f : 180f, v.T % 2);
        }

        /// <summary>Doors open in front of them, and echoes push them over, in the same step as on the host's machine. Red only sets traps in the first loop: from then on nothing happens that hasn't been written down.</summary>
        [Test]
        public void WhatEchoesDoIsForeseen([Values(0.002, 0.05, 0.12)] double latency)
        {
            int ambushes = 0, steps = 0;
            float worst = 0f;
            for (int seed = 11; seed < 19; seed++)
            {
                var two = Pair(seed, latency, 0.01);
                two.Red = v => v.Loop == 1 ? Traps(v).Pack() : 0;
                var blue = new Brain(0.1f, seed); // doesn't look out much
                two.Blue = v => blue.Think(v, 1).Pack();
                var seen = new Dictionary<int, (Vector2 at, Act act)>();
                int told = 0;
                two.Line.Seen = () => { var v = two.Joiner.Sim; if (two.Joiner.Ready) seen[v.Tick] = (v.Live[1].At, v.Live[1].Act); };
                two.Line.Stepped = () =>
                {
                    var v = two.Host;
                    for (; told < v.Moments.Count; told++) if (v.Loop > 1 && v.Moments[told].Kind == Ev.Hit) { ambushes++; Assert.AreEqual(1, v.Moments[told].N); }
                    if (v.Over || v.Loop == 1 || !seen.TryGetValue(v.Tick, out var s)) return;
                    steps++;
                    worst = Mathf.Max(worst, (s.at - v.Live[1].At).magnitude);
                    Assert.AreEqual(v.Live[1].Act, s.act, "at step " + v.Tick);
                };
                for (int i = 0; i < 110 && !two.Host.Over; i++) two.Line.Run(1);
            }
            TestContext.WriteLine($"off by at most {worst:0.0000} in {steps} steps, {ambushes} ambushes");
            Assert.Greater(ambushes, 2, "or it proves nothing");
            Assert.Less(worst, 0.005f);
        }

        /// <summary>One press is one push, and it comes at once.</summary>
        [Test]
        public void APushComesAtOnceAndOnlyOnce([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            two.Red = _ => 0;
            var press = new Stick();
            two.Blue = _ => press.Pack();
            two.Line.Run(3);
            int begins = 0, told = 0; float was = -1f, z = two.Joiner.Sim.Live[1].At.y, back = 0f;
            two.Line.Seen = () =>
            {
                var s = two.Joiner.Sim.Live[1];
                float t = s.Act == Act.Shove ? s.Since : -1f;
                if (t >= 0f && (was < 0f || t < was)) begins++;
                was = t;
                back = Mathf.Max(back, z - s.At.y);
                z = s.At.y;
                for (; told < two.Joiner.EventCount; told++) if (two.Joiner.Events[told % two.Joiner.Events.Length].Kind == Ev.Shove) begins += 100;
            };
            press = new Stick { Move = new Vector2(0f, 1f), Shove = true };
            two.Line.Run(0.05);
            Assert.AreEqual(101, begins, "within three frames");
            press = default;
            two.Line.Run(1);
            Assert.AreEqual(101, begins);
            Assert.Less(back, 0.001f, "they went back");
            Assert.AreEqual(two.Host.Live[1].At.y, two.Joiner.Sim.Live[1].At.y, 0.001f);
        }

        /// <summary>It goes by the clock, so the joiner is back in their bunk at once, and only once.</summary>
        [Test]
        public void EveryLoopBeginsOnlyOnce()
        {
            var two = Pair(5, 0.12, 0.03);
            int loop = 1, back = 0, turns = 0, heard = 0, starts = 0;
            two.Line.Seen = () =>
            {
                if (!two.Joiner.Ready) return;
                int now = two.Joiner.Sim.Loop;
                if (now > loop) turns++;
                if (now < loop) back++;
                loop = now;
                for (; heard < two.Joiner.EventCount; heard++) if (two.Joiner.Events[heard % two.Joiner.Events.Length].Kind == Ev.Start) starts++;
            };
            while (two.Host.Loop < 3 && !two.Host.Over) two.Line.Run(1);
            Assert.AreEqual(0, back);
            Assert.AreEqual(2, turns);
            Assert.AreEqual(2, starts);
        }
    }
}
