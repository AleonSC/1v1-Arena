using System;
using System.Linq;
using System.Reflection;
using Chute.Sim;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using UnityEngine;

namespace Chute.Tests
{
    /// <summary>The host's fall and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineChuteTests : OnlineTests<ChuteSim, Moment>
    {
        protected override float Dt => ChuteFollower.Dt;
        protected override long Taps => Pad.Taps;
        protected override bool Wide => false;
        protected override ChuteSim New(int seed) => new ChuteSim(seed);
        protected override Follower<ChuteSim, Moment> Follower(bool watching) => new ChuteFollower(watching);
        protected override Func<ChuteSim, long> Bot(int who, int seed) { Brain b = null; return g => (b = b ?? new Brain(g, who, 0.5f, seed)).Think(g, Dt).Pack(); }
        protected override void Step(ChuteSim g, long a, long b) => g.Step(Pad.Unpack(a), Pad.Unpack(b), Dt);
        protected override long Again(long pressed) => Pad.Unpack(pressed).Pack();
        protected override Vector3 At(ChuteSim g, int who) => g.Divers[who].At;
        /// <summary>What they press, at least, is always the same on both.</summary>
        protected override Vector3 Looks(ChuteSim g, int who) => new Vector3(g.Divers[who].Pushed.Move.x, g.Divers[who].Pushed.Move.y, g.Divers[who].Pushed.Dive ? 1f : 0f);
        protected override bool Over(ChuteSim g) => g.Phase >= Phase.Open;
        protected override (string kind, int who) What(in Moment m) => (m.Kind.ToString(), m.Who);
        protected override string[] Counted => new[] { "Lunged", "Rolled", "Tugged", "Buckled", "Ripped" };
        protected override string Ends => "Opened";
        protected override bool Skip(FieldInfo f) => base.Skip(f) || f.Name == "spots";
        protected override float RivalSpeed => Rules.Glide;
        protected override float OwnOff => 4f; // when they are grabbed or kicked: that can't be foreseen. Otherwise it is nothing, see below
        protected override float Jump => 0.6f;

        /// <summary>Who has joined falls as well as the host does: with equal thumbs and eyes they win about as often.</summary>
        [Test]
        public void TheJoinerHasAsGoodAChance()
        {
            int won = 0, games = 60;
            for (int seed = 0; seed < games; seed++)
            {
                var host = new ChuteSim(seed + 900);
                var hands = new Hands(seed + 1, Pad.Taps);
                var joiner = new ChuteFollower();
                Brain a = new Brain(host, 0, 0.8f, seed * 7919 + 3), b = new Brain(host, 1, 0.8f, seed * 104729 + 11);
                var line = new Line<Moment>(host, hands, joiner, Dt, 0.03, 0.008, 60, 60)
                {
                    Step = x => host.Step(a.Think(Dt), Pad.Unpack(x), Dt),
                    Press = () => joiner.Ready ? b.Think(joiner.Sim, Dt).Pack() : 0,
                };
                for (int i = 0; i < 140 && !Over(host); i++) line.Run(0.5);
                if (host.Winner == 1) won++;
            }
            TestContext.WriteLine($"{won} of {games}");
            Assert.That(won, Is.InRange(games * 0.34f, games * 0.66f));
        }

        /// <summary>The host lunges, and the joiner rolls as soon as they see it: just in time on their own screen, a bit late on the host's.</summary>
        [Test]
        public void ARollInTimeOnTheJoinersScreenGetsThemOutOfIt()
        {
            var host = new ChuteSim(4) { Quiet = true };
            var hands = new Hands(4, Pad.Taps);
            var joiner = new ChuteFollower();
            int seen = 0; bool lunge = false;
            var line = new Line<Moment>(host, hands, joiner, Dt, 0.05, 0.005, 60, 60);
            line.Step = x => { host.Step(new Pad { Grab = lunge }, Pad.Unpack(x), Dt); lunge = false; };
            // They need a sixth of a second to see it and press.
            line.Press = () => new Pad { Grab = joiner.Ready && joiner.Sim.Divers[0].Now == Doing.Lunge && ++seen == 10 }.Pack();
            line.Run(3);
            for (int p = 0; p < 2; p++) { var d = host.Divers[p]; d.At = new Vector3(p * 9f, 2500f, 0f); d.Going = new Vector3(0f, -46f, 0f); d.LungeWait = d.RollWait = 0f; }
            host.Holder = 1; host.Buckles = 2;
            line.Run(1);
            lunge = true;
            line.Run(1);
            Assert.AreEqual((-1, 1, 2), (host.Grabber, host.Holder, host.Buckles));
            Assert.IsTrue(Enumerable.Range(0, Mathf.Min(host.Moments.Count, ChuteSim.Kept)).Any(n => host.Moments[n].Kind == Happening.Whiffed && host.Moments[n].Who == 0));
        }

        /// <summary>What is on the joiner's screen glides: not one jump when the host's word comes in, however much it changes.</summary>
        [Test]
        public void ThePictureDoesNotJump()
        {
            var host = new ChuteSim(12);
            var hands = new Hands(12, Pad.Taps);
            var screen = new ChuteScreen();
            var joiner = new ChuteFollower { Picture = screen };
            Brain a = new Brain(host, 0, 0.6f, 5), b = new Brain(host, 1, 0.6f, 77);
            var line = new Line<Moment>(host, hands, joiner, Dt, 0.04, 0.01, 60, 60)
            {
                Step = x => host.Step(a.Think(Dt), Pad.Unpack(x), Dt),
                Press = () => joiner.Ready ? b.Think(joiner.Sim, Dt).Pack() : 0,
            };
            Vector3[] was = new Vector3[2];
            float worst = 0f; int frames = 0;
            line.Seen = () =>
            {
                if (!joiner.Ready || Over(host)) return;
                var now = screen.Show(joiner);
                for (int p = 0; p < 2; p++)
                {
                    if (frames > 120) worst = Mathf.Max(worst, (now.Divers[p].At - was[p]).magnitude);
                    was[p] = now.Divers[p].At;
                }
                frames++;
            };
            line.Run(30);
            TestContext.WriteLine($"at most {worst:0.00} m in a frame");
            // A lunge head first is 100 m a second: 1.7 m.
            Assert.That(worst, Is.InRange(0.5f, 2.6f));
            Assert.AreEqual(host.Holder, screen.Now.Holder);
        }
    }
}
