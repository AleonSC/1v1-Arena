using System;
using System.Collections.Generic;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Tapes.Sim;
using UnityEngine;
using Event = Tapes.Sim.Event;

namespace Tapes.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineTapesTests : OnlineTests<Match, Event>
    {
        // The tape is too long for a word. The follower writes its own and gets it bit by bit; a plain copy made in the middle of a game is given it whole
        readonly Dictionary<int, Match> first = new Dictionary<int, Match>();
        static readonly System.Reflection.FieldInfo film = typeof(Reel).GetField("film", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        [SetUp]
        public void Clear() => first.Clear();

        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Match New(int seed)
        {
            var g = new Match(seed & 1);
            if (first.TryGetValue(seed, out var other)) film.SetValue(g.Reel, film.GetValue(other.Reel)); else first[seed] = g;
            return g;
        }
        protected override Follower<Match, Event> Follower(bool watching) => new TapesFollower(watching);

        /// <summary>Records one line after the other, and copies what was recorded. Every third time they are asleep.</summary>
        protected override Func<Match, long> Bot(int who, int seed)
        {
            Driver driver = null; int at = -1, off = 0;
            var camera = new Brain(0.6f, seed);
            return g =>
            {
                var s = new Stick(); var eye = camera.Think(g, -1);
                s.Yaw = eye.Yaw; s.Pitch = eye.Pitch;
                int now = g.Turn * 8 + (int)g.Phase;
                if (now != at) { at = now; driver = new Driver(Line.All[g.Turn * 3 % Line.All.Length]); off = g.Tick; }
                if (g.Runs != who || g.Phase > Phase.Copy) s.Jump = g.Phase > Phase.Copy && (g.Tick - off) % 40 > 34;
                else if (g.Running && (g.Phase == Phase.Record || (g.Turn + seed) % 3 != 0 && g.T > Rules.Lead * 0.5f)) { float yaw = s.Yaw, pitch = s.Pitch; s = driver.Think(g.Runner); s.Yaw = yaw; s.Pitch = pitch; }
                return s.Pack();
            };
        }
        protected override void Step(Match g, long a, long b) { g.Step(Stick.Unpack(a), Stick.Unpack(b)); g.Events.Clear(); }
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Match g, int who) => g.Runs == who ? g.Runner.At : new Vector3(0f, 0f, -14.5f);
        protected override Vector3 Looks(Match g, int who) => g.Runs == who ? new Vector3(g.Runner.Yaw, (float)g.Runner.Mode * 0.01f, 0f) : new Vector3(Mathf.Sin(g.Held[who].Yaw * Mathf.Deg2Rad), g.Held[who].Pitch * 0.01f, 0f);
        protected override bool Over(Match g) => g.Over;
        protected override (string kind, int who) What(in Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Take", "Made", "Graded", "Cut", "Score", "Letter" };
        protected override string Ends => "Over";
        protected override float Longest => 420f;
        protected override float RivalSpeed => 8f;
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "Puppet" || f.Name == "Computer" || f.Name == "News" || f.Name == "film";

        /// <summary>The tape that the joiner is to copy is the one that the host has recorded, even if words get lost.</summary>
        [Test]
        public void TheJoinerHasTheSameTape([Values(0.03, 0.1)] double latency)
        {
            var two = Pair(12, latency, 0.02);
            float worst = 0f; int frames = 0; bool told = false;
            two.Line.Stepped = () =>
            {
                if (two.Host.Phase != Phase.Copy || two.Host.T < 0f || told) return;
                told = true;
                Reel a = two.Host.Reel, b = two.Joiner.Sim.Reel;
                Assert.AreEqual(a.Length, b.Length); Assert.AreEqual(a.Count, b.Count);
                for (int i = 0; i < a.Length; i++) { frames++; worst = Mathf.Max(worst, (a.At(i).At - b.At(i).At).magnitude); }
                for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a.Moves[i].Kind, b.Moves[i].Kind); Assert.AreEqual(a.Moves[i].Filmed, b.Moves[i].Filmed); }
            };
            for (int i = 0; i < 40 && !told; i++) two.Line.Run(1);
            TestContext.WriteLine($"{frames} frames, off by at most {worst:0.000}");
            Assert.IsTrue(told); Assert.Less(worst, 0.05f);
        }
    }
}
