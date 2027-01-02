using System;
using System.Linq;
using Giants.Sim;
using NUnit.Framework;
using UnityEngine;
using Does = Giants.Sim.Does;

namespace Giants.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class GiantsTests
    {
        static readonly Stick still = default;
        static void Run(Game g, float seconds, Func<Stick> with = null) { for (int i = 0; i < Mathf.RoundToInt(seconds / Rules.Frame); i++) { var s = with?.Invoke() ?? still; g.Step(s, s); } }
        /// <summary>Past the start, with everybody far away and nobody in a mood to kick.</summary>
        static Game Quiet(int seed = 1)
        {
            var g = new Game(seed);
            Run(g, Rules.Ready + 0.05f);
            Assert.AreEqual(Phase.Live, g.Phase);
            foreach (var m in g.Men) { m.Pos = new Vector2(m.Team == 0 ? -40f : 40f, -20f + 10f * (m.Id % 5)); m.Cool = 99f; }
            g.Events.Clear();
            return g;
        }
        static int Many(Game g, Ev kind) => g.Events.Count(e => e.Kind == kind);
        /// <summary>One man right next to the ball, who is about to swing back.</summary>
        static Man Threat(Game g, float off = 6f) { var m = g.Men[0]; m.Pos = g.Pos - new Vector2(off, 0f); m.Vel = default; m.Face = 0f; m.Cool = 0f; return m; }

        /// <summary>Kicks a turn, when somebody plays like that.</summary>
        static float Rate(Func<int, Func<Game, Stick>> who)
        {
            int games = 14;
            float all = 0f;
            for (int seed = 0; seed < games; seed++)
            {
                var g = new Game(seed + 1);
                var play = who(seed);
                while (!g.Over) { var s = play(g); g.Step(s, s); }
                all += g.Kicks[0] + g.Kicks[1];
            }
            return all / games / Rules.Turns;
        }

        [Test]
        public void DodgingPays()
        {
            float stands = Rate(_ => g => still), circles = Rate(_ => g => new Stick { Move = new Vector2(Mathf.Cos(g.Tick * 0.02f), Mathf.Sin(g.Tick * 0.02f)) });
            float Bot(float skill) => Rate(seed => { var a = new Brain(skill, seed); var b = new Brain(skill, seed + 50); return g => g.Who == 0 ? a.Think(g, 0) : b.Think(g, 1); });
            float easy = Bot(0f), middle = Bot(0.5f), hard = Bot(1f);
            TestContext.WriteLine($"kicks a turn: standing still {stands:0.0}, in circles {circles:0.0}, bots {easy:0.0}, {middle:0.0}, {hard:0.0}");
            Assert.Greater(stands, circles);
            Assert.Greater(circles, easy);
            Assert.Greater(easy, middle);
            Assert.Greater(middle, hard);
            Assert.That(hard, Is.InRange(0.3f, 2.2f));
        }

        [Test]
        public void EverybodyIsTheBallThreeTimes()
        {
            var g = new Game(4);
            var turns = new int[2];
            while (!g.Over) { g.Step(still, still); foreach (var e in g.Events) if (e.Kind == Ev.Go) turns[e.Who]++; g.Events.Clear(); }
            Assert.AreEqual(Rules.Turns / 2, turns[0]);
            Assert.AreEqual(Rules.Turns / 2, turns[1]);
            Assert.AreEqual(Rules.Whole, g.Tick * Rules.Frame, 0.5f);
        }

        [Test]
        public void EitherMayBegin() => Assert.That(Enumerable.Range(0, 40).Count(s => new Game(s).First == 0), Is.InRange(10, 30));

        [Test]
        public void WhoeverStandsThereIsKicked()
        {
            var g = Quiet();
            Threat(g);
            Run(g, Rules.Wind + Rules.LungeFor + 0.05f);
            Assert.AreEqual(1, Many(g, Ev.Kick));
            Assert.AreEqual(1, g.Kicks[g.Who]);
            Assert.AreEqual(0, g.Kicks[1 - g.Who]);
            Assert.Greater(g.Vel.x, 20f);
        }

        [Test]
        public void OffTheLineIsSafe()
        {
            var g = Quiet();
            var m = Threat(g);
            Run(g, 0.05f);
            Assert.AreEqual(Does.Wind, m.Does);
            Run(g, m.Wind * Rules.Locked);
            Assert.IsTrue(m.Sure);
            var up = new Stick { Move = Vector2.up, Dash = true };
            Run(g, 0.7f, () => up);
            Assert.AreEqual(0, Many(g, Ev.Kick));
            Assert.AreEqual(1, Many(g, Ev.Miss));
            Assert.AreEqual(Does.Down, m.Does);
        }

        [Test]
        public void AKickLeavesYouAloneForAWhile()
        {
            var g = Quiet();
            for (int i = 0; i < 3; i++) { g.Men[i].Pos = g.Pos + new Vector2(Mathf.Cos(i * 2.1f), Mathf.Sin(i * 2.1f)) * 5f; g.Men[i].Cool = 0f; }
            Run(g, 1.1f);
            Assert.AreEqual(1, g.Kicks[g.Who]);
        }

        [Test]
        public void HoldingTheButtonDashesOnce()
        {
            var g = Quiet();
            Run(g, 2.5f, () => new Stick { Move = Vector2.left, Dash = true });
            Assert.AreEqual(1, Many(g, Ev.Dash));
        }

        [Test]
        public void NotMoreThanThreeAtOnceAndNobodyLeavesThePitch([Values(1, 2, 3)] int seed)
        {
            var g = new Game(seed);
            var bot = new Brain(0.3f, seed);
            while (!g.Over)
            {
                var s = bot.Think(g, g.Who); g.Step(s, s);
                Assert.LessOrEqual(g.Men.Count(m => m.Busy), Rules.AtOnce);
                Assert.LessOrEqual(Mathf.Abs(g.Pos.x), Rules.Wide - Rules.Ball + 0.001f);
                Assert.LessOrEqual(Mathf.Abs(g.Pos.y), Rules.Deep - Rules.Ball + 0.001f);
                foreach (var m in g.Men) { Assert.LessOrEqual(Mathf.Abs(m.Pos.x), Rules.Wide); Assert.LessOrEqual(Mathf.Abs(m.Pos.y), Rules.Deep); }
            }
        }

        [Test]
        public void FewerKicksWin()
        {
            var g = new Game(2);
            g.Kicks[0] = 3; g.Kicks[1] = 5; g.Best[1] = 20f;
            Assert.AreEqual(0, g.Ahead);
            g.Kicks[0] = 5; g.Best[0] = 11f;
            Assert.AreEqual(1, g.Ahead, "level: whoever went longer without one");
            g.Best[0] = 20f;
            Assert.AreEqual(-1, g.Ahead);
        }
    }
}
