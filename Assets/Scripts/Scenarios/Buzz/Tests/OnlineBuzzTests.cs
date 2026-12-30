using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Buzz.Sim;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using UnityEngine;

namespace Buzz.Tests
{
    /// <summary>The host's race and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    [TestFixture(0), TestFixture(1), TestFixture(2), TestFixture(3)]
    public class OnlineBuzzTests : OnlineTests<Race, Moment>
    {
        readonly int map;
        public OnlineBuzzTests(int map) { this.map = map; }

        protected override float Dt => Rules.Dt;
        protected override long Taps => Stick.Taps;
        protected override Race New(int seed) => new Race(Map.All[map], BuzzTests.Walls(map));
        protected override Follower<Race, Moment> Follower(bool watching) => new BuzzFollower(Map.All[map], BuzzTests.Walls(map), watching);
        protected override Func<Race, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return r => b.Think(r, who).Pack(); }
        protected override void Step(Race r, long a, long b) { r.Step(Stick.Unpack(a), Stick.Unpack(b)); r.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Race r, int who) => r.D[who].Pos;
        protected override Vector3 Looks(Race r, int who) => r.D[who].Nose;
        protected override bool Over(Race r) => r.Winner >= 0;
        protected override (string kind, int who) What(in Moment m) => (m.Kind.ToString(), m.Who);
        protected override string[] Counted => new[] { "Crash", "Back", "Hoop", "Lap", "Finish", "Drip", "Reach", "Swat", "Lost" };
        protected override string Ends => null;
        protected override bool Skip(FieldInfo f) => f.Name == "near" || base.Skip(f); // only used within a step

        /// <summary>
        /// Bots stay close together all the way round and push each other aside, which can only be guessed. A drone is 0.38 across.
        /// Without that there must be nothing at all: see NothingButTheRivalPutsThemElsewhere.
        /// In the arcade the two of them are at it all the time: ten times in two races, in the house seven, in the garden two.
        /// </summary>
        protected override float OwnOff => Map.All[map] is Arcade ? 0.3f : 0.15f;
        /// <summary>
        /// The step that was the latest a frame ago is hardly ever still there to look at, with two steps a frame: that leaves the odd
        /// frame, and one from the very start. The same test takes a step a frame and looks at all of them.
        /// </summary>
        protected override float Jump => 0.12f;

        /// <summary>Counts what the joiner is shown, from now on.</summary>
        static Func<Happening, int, int> Shown(Two two)
        {
            var all = new List<Moment>();
            int heard = two.Joiner.EventCount;
            two.Line.Seen += () => { for (; heard < two.Joiner.EventCount; heard++) all.Add(two.Joiner.Events[heard % two.Joiner.Events.Length]); };
            return (kind, who) => all.Count(m => m.Kind == kind && m.Who == who);
        }

        [Test]
        public void TheJoinerIsToldWhichMapItIs()
        {
            float[] sent = new Hands(7, Stick.Taps, map).Write(New(7), 0, 0, 2);
            Assert.AreSame(Map.All[map], Map.Of(Word.Of(sent).About));
            Assert.Greater(sent.Length, 40, "BuzzOff.Mirrored takes anything shorter for nothing");
        }

        [Test]
        public void NothingButTheRivalPutsThemElsewhere([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(11, latency, 0.01, 60, 120);
            var seen = new Dictionary<int, Vector3>();
            int last = -1, met = 0, looked = 0, jumps = 0, compared = 0, off = 0;
            bool towed = false, tows = false;
            // A second has to pass after the rival had anything to do with it: that is how long the longest way there and back takes, and then some
            bool Alone() => two.Host.Tick > Math.Max(met, 1) + Rules.StepsPerSecond;
            two.Line.Stepped = () =>
            {
                var g = two.Host;
                tows = g.D[1].Towing;
                if (tows != towed || (g.D[0].Pos - g.D[1].Pos).magnitude < Rules.Body * 3f) met = g.Tick;
                towed = tows;
                if (!Alone() || !seen.TryGetValue(g.Tick, out var at)) return;
                compared++;
                if ((at - g.D[1].Pos).magnitude > 0.005f) off++;
            };
            two.Line.Seen = () =>
            {
                var g = two.Joiner.Sim;
                if (!two.Joiner.Ready || g.Tick == 0) return;
                if (Alone() && two.Joiner.Before.Tick == last) { looked++; if ((two.Joiner.Before.D[1].Pos - seen[last]).magnitude > 0.005f) jumps++; }
                last = g.Tick;
                seen[last] = g.D[1].Pos;
            };
            for (int i = 0; i < 130 && !Over(two.Host); i++) two.Line.Run(1);
            TestContext.WriteLine($"off by more than nothing: {off} of {compared}, put elsewhere {jumps} of {looked}");
            Assert.Greater(compared, 3000);
            Assert.Greater(looked, 3000);
            Assert.LessOrEqual(off, compared / 200);
            Assert.LessOrEqual(jumps, looked / 200);
            Assert.LessOrEqual(two.Line.Longest, 148, "it was that long before");
        }

        /// <summary>It begins in the very next picture, goes on for as long as it is held, and nobody is ever put back.</summary>
        [Test]
        public void ABoostStartsAtOnceAndNeverSlipsBack([Values(0.002, 0.05, 0.12)] double latency)
        {
            var two = Pair(3, latency, 0.01);
            var press = new Stick();
            two.Red = _ => new Stick { Brake = true }.Pack();
            two.Blue = _ => press.Pack();
            two.Line.Run(2.2);
            int begins = 0;
            bool on = false;
            float s = 0f, back = 0f;
            two.Line.Seen = () =>
            {
                var d = two.Joiner.Sim.D[1];
                if (d.Boosting && !on) begins++;
                on = d.Boosting;
                if (s > 0f) back = Mathf.Max(back, s - d.S);
                s = d.S;
            };
            press = new Stick { Boost = true };
            two.Line.Run(2 / 60.0);
            Assert.AreEqual(1, begins, "within two frames");
            two.Line.Run(0.6);
            Assert.IsTrue(on);
            press = default;
            two.Line.Run(2 / 60.0);
            Assert.IsFalse(on);
            two.Line.Run(1);
            Assert.AreEqual(1, begins);
            Assert.Less(back, 0.001f, "they went back");
        }

        /// <summary>Whatever becomes of the other drone, and whoever gets home, the host has said so first.</summary>
        [Test]
        public void OnlyTheHostSaysWhatBecomesOfTheRival()
        {
            var two = Pair(12, 0.08, 0.02);
            var bot = two.Red;
            two.Red = r => r.Tick % 1200 < 150 ? new Stick { Fly = new Vector2(1f, 0.4f), Boost = true }.Pack() : bot(r); // into a wall now and then
            var shown = Shown(two);
            var said = new Dictionary<(Happening, int), int>();
            foreach (var kind in new[] { Happening.Crash, Happening.Back, Happening.Hoop, Happening.Lap, Happening.Lost, Happening.Bump, Happening.Finish }) said[(kind, 0)] = 0;
            said[(Happening.Finish, 1)] = 0;
            int told = 0;
            two.Line.Stepped = () => { for (; told < two.Host.Moments.Count; told++) { var m = two.Host.Moments[told]; if (said.ContainsKey((m.Kind, m.Who))) said[(m.Kind, m.Who)]++; } };
            two.Line.Seen += () => { foreach (var one in said) Assert.LessOrEqual(shown(one.Key.Item1, one.Key.Item2), one.Value, one.Key.ToString()); };
            for (int i = 0; i < 190 && !Over(two.Host); i++) two.Line.Run(1);
            two.Line.Run(1);
            Assert.Greater(said[(Happening.Crash, 0)], 0, "they never crashed");
            Assert.AreEqual(1, shown(Happening.Finish, two.Host.Winner));
        }
    }
}
