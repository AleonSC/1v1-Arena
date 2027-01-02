using System;
using System.Linq;
using NUnit.Framework;
using Quiet.Sim;
using UnityEngine;

namespace Quiet.Tests
{
    /// <summary>The library, and what she hears in it. How to run these: README, "Tests".</summary>
    public class QuietTests
    {
        static readonly Stick still = new Stick { Yaw = 180f };

        /// <summary>A night with her sent off to the far end, listening, so that only what a test does matters.</summary>
        static Match Night(int seed = 5)
        {
            var g = new Match(seed);
            g.Her.At = new Vector2(0f, -7.2f); g.Her.To = g.Her.At;
            return g;
        }

        static void Run(Match g, float seconds, Stick a, Stick b = default) { for (int i = 0; i < Mathf.RoundToInt(seconds / Rules.Frame); i++) g.Step(a, b); }
        static Quiet.Sim.Event[] All(Match g, Ev kind) => g.Events.Where(e => e.Kind == kind).ToArray();
        static int Heard(Match g, Snd what, int who = 0) => g.Events.Count(e => e.Kind == Ev.Noise && e.What == what && e.Who == who);

        // ---------------------------------------------------------------- the building

        [Test]
        public void EveryShelfCanBeReachedFromBothDoors()
        {
            Assert.AreEqual(64, Hall.Places.Length);
            foreach (var p in Hall.Places)
                foreach (var door in Hall.Doors)
                {
                    Assert.Less(Hall.Far(p.Stand, door), 60f);
                    Assert.Less(Hall.Far(p.Stand, Hall.Desk), 60f);
                    Assert.Less((Hall.Keep(p.Stand, Rules.Wide) - p.Stand).magnitude, 0.01f, "nobody can stand there");
                }
            foreach (var s in Hall.Spots) Assert.Less(Hall.Far(s, Hall.Desk), 60f);
        }

        /// <summary>Across the carpet everything is the same again, so neither door is the better one.</summary>
        [Test]
        public void TheBooksAreAsFarForBoth([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            var g = new Match(seed);
            for (int k = 0; k < Rules.Books; k++)
            {
                Vector2 a = Hall.Places[g.Books[k].Place].Stand, b = Hall.Places[g.Books[k + Rules.Books].Place].Stand;
                Assert.AreEqual(-a.x, b.x, 0.01f); Assert.AreEqual(a.y, b.y, 0.01f);
            }
            Assert.AreEqual(8, g.Books.Select(b => b.Place).Distinct().Count());
            Assert.AreEqual(8, g.Books.Select(b => b.Title).Distinct().Count());
        }

        [Test]
        public void NothingLandsUnderAShelf()
        {
            for (float x = -13f; x < 13f; x += 0.37f) for (float y = -11f; y < 11f; y += 0.41f) Assert.IsTrue(Hall.Free(Hall.Floor(new Vector2(x, y))), x + " " + y);
        }

        // ---------------------------------------------------------------- feet and breath

        [Test]
        public void RunningIsHeardAndSneakingIsNot()
        {
            float Far(Stick s, out int taps, out int stomps) { var g = Night(); var from = g.P[0].At; Run(g, 1.5f, s); taps = Heard(g, Snd.Tap); stomps = Heard(g, Snd.Stomp); return (g.P[0].At - from).magnitude; }
            var ahead = new Stick { Yaw = 180f, Move = Vector2.up };
            var run = ahead; run.Run = true;
            var sneak = ahead; sneak.Sneak = true;
            float walked = Far(ahead, out int taps, out int stomps);
            Assert.AreEqual(Rules.Walk * 1.5f, walked, 0.1f); Assert.Greater(taps, 1); Assert.AreEqual(0, stomps);
            Assert.AreEqual(Rules.Sneak * 1.5f, Far(sneak, out taps, out stomps), 0.1f); Assert.AreEqual(0, taps + stomps);
            Assert.Greater(Far(run, out taps, out stomps), walked * 1.3f); Assert.Greater(stomps, 1);
        }

        [Test]
        public void TheRightHandIsToTheRight()
        {
            var g = Night();
            g.P[0].At = new Vector2(0f, 2.5f);
            Run(g, 0.3f, new Stick { Yaw = 0f, Move = Vector2.right });
            Assert.Greater(g.P[0].At.x, 0.5f);
            Assert.AreEqual(2.5f, g.P[0].At.y, 0.01f);
        }

        [Test]
        public void BreathRunsOutWithAGasp()
        {
            var g = Night();
            Run(g, Rules.Lungs - 0.1f, new Stick { Yaw = 180f, Hold = true });
            Assert.IsTrue(g.P[0].Holding);
            Assert.AreEqual(0, Heard(g, Snd.Breath) + Heard(g, Snd.Gasp));
            Run(g, 0.3f, new Stick { Yaw = 180f, Hold = true });
            Assert.IsFalse(g.P[0].Holding);
            Assert.AreEqual(1, Heard(g, Snd.Gasp));
        }

        /// <summary>She comes up to where somebody stands. Breathing they are caught, holding their breath they aren't.</summary>
        [Test]
        public void SheWalksPastWhoeverHoldsTheirBreath([Values] bool hold)
        {
            var g = Night();
            g.P[0].At = new Vector2(-3f, 6.6f); g.Her.At = new Vector2(-3f, 2.2f); g.Her.To = new Vector2(-3f, 7.4f); g.Her.Mood = Mood.Seek;
            Run(g, 5f, new Stick { Yaw = 180f, Hold = hold });
            Assert.AreEqual(hold ? 0 : 1, g.P[0].Shushes);
        }

        // ---------------------------------------------------------------- books

        static void Stand(Match g, int book) { g.P[Match.Owner(book)].At = Hall.Places[g.Books[book].Place].Stand; }

        [Test]
        public void ABookIsTakenByItsOwnerOnly()
        {
            var g = Night();
            g.P[1].At = Hall.Places[g.Books[0].Place].Stand;
            Run(g, 1.2f, still, new Stick { Take = true });
            Assert.AreEqual(0, All(g, Ev.Took).Length);
            g = Night();
            Stand(g, 2);
            Run(g, 0.9f, new Stick { Take = true });
            Assert.AreEqual(Doing.Taking, g.P[0].Doing);
            Assert.AreEqual(0, g.Got(0));
            Run(g, 0.2f, new Stick { Take = true });
            Assert.AreEqual(1, g.Got(0));
            Assert.AreEqual(2, All(g, Ev.Took).Single().N);
            Assert.AreEqual(1, Heard(g, Snd.Slip));
        }

        [Test]
        public void FourStampsAtTheDeskWin()
        {
            var g = Night();
            g.P[0].At = Hall.Desk;
            Run(g, 1f, new Stick { Yaw = 180f, Take = true });
            Assert.AreEqual(0, g.P[0].Stamps, "there is nothing to stamp yet");
            for (int i = 0; i < 4; i++) { g.Books[i].There = false; g.Books[i].Nth = i; }
            Run(g, Rules.Check * 4f + 0.1f, new Stick { Yaw = 180f, Take = true });
            Assert.IsTrue(g.Over); Assert.AreEqual(0, g.Winner); Assert.IsFalse(g.Midnight);
        }

        [Test]
        public void TheMostBooksWinAtMidnight()
        {
            var g = Night();
            g.Books[5].There = false;
            for (int i = 0; i < 2; i++) g.P[i].At = Hall.Doors[i];
            while (!g.Over) g.Step(new Stick { Hold = true }, new Stick { Hold = true });
            Assert.IsTrue(g.Midnight);
            Assert.AreEqual(Rules.Seconds, g.Time, 0.02f);
            Assert.AreEqual(g.Ahead, g.Winner);
            if (g.Got(1) == 1) Assert.AreEqual(1, g.Winner);
        }

        // ---------------------------------------------------------------- her

        [Test]
        public void SheGoesForWhatIsThrown()
        {
            var g = Night();
            g.P[0].At = new Vector2(-2f, 2.9f);
            for (int i = 0; i < 30; i++) g.Step(new Stick { Yaw = 90f, Throw = true, Hold = true }, new Stick { Hold = true });
            var to = g.P[0].Mark;
            g.Step(new Stick { Yaw = 90f, Hold = true }, new Stick { Hold = true });
            Assert.AreEqual(Thing.None, g.P[0].Bag[0]);
            Assert.AreEqual(Thing.Alarm, g.P[0].Ready, "the next one is in the hand");
            Assert.Less((All(g, Ev.Threw).Single().At - to).magnitude, 0.2f);
            g.Her.At = new Vector2(0f, -2f);
            for (int i = 0; i < 240; i++) g.Step(new Stick { Yaw = 90f, Hold = true }, new Stick { Hold = true });
            Assert.AreEqual(5, Heard(g, Snd.Ding));
            Assert.IsTrue(All(g, Ev.Heard).Any(e => (e.N & 2) != 0));
            Assert.Less((g.Her.At - to).magnitude, 2f);
        }

        [Test]
        public void AFartherThrowTakesLonger()
        {
            var g = Night();
            g.P[0].At = new Vector2(0f, 2.5f);
            g.Step(new Stick { Throw = true }, still);
            float near = (g.P[0].Mark - g.P[0].At).magnitude;
            Run(g, Rules.Charge, new Stick { Throw = true, Yaw = 180f }, still);
            Assert.AreEqual(1f, g.P[0].Charge, 1e-4f);
            Assert.Less(near, 2.6f);
            Assert.Greater((g.P[0].Mark - g.P[0].At).magnitude, 9f);
        }

        [Test]
        public void AShushCostsTheLastBook()
        {
            var g = Night();
            g.Books[0].There = false; g.Books[0].Nth = 1; g.Books[3].There = false; g.Books[3].Nth = 0;
            g.P[0].At = new Vector2(0f, 2.6f); g.Her.At = new Vector2(0f, 3.3f); g.Her.To = g.P[0].At;
            g.P[0].Heard = 0f;
            g.Step(still, still);
            var e = All(g, Ev.Shush).Single();
            Assert.AreEqual(0, e.Who); Assert.AreEqual(1, e.N, "the one taken last");
            Assert.AreEqual(1, g.Got(0)); Assert.IsTrue(g.Books[0].There);
            Assert.Greater((Hall.Places[g.Books[0].Place].Stand - new Vector2(0f, 2.6f)).magnitude, Rules.Away - 0.01f);
            Run(g, Rules.Out + 0.05f, still, still);
            Assert.AreEqual(1, All(g, Ev.Back).Length);
            Assert.Less((g.P[0].At - Hall.Doors[0]).magnitude, 0.5f);
        }

        // ---------------------------------------------------------------- whole nights

        /// <summary>Bots play it through: it ends, nobody gets stuck or walks through a shelf, and she does catch people.</summary>
        [Test]
        public void BotsGetThroughTheNight([Values(0f, 0.5f, 1f)] float skill)
        {
            const int nights = 16;
            int[] wins = new int[3];
            int out_ = 0, shushes = 0, heard = 0, thrown = 0, books = 0, worst = 0, steps = 0;
            for (int seed = 1; seed <= nights; seed++)
            {
                var g = new Match(seed);
                var b = new[] { new Brain(skill, seed * 2), new Brain(skill, seed * 2 + 1) };
                var at = new Vector2[2]; var since = new int[2];
                while (!g.Over)
                {
                    g.Step(b[0].Think(g, 0), b[1].Think(g, 1));
                    Assert.Less(g.Tick, 181 * 60);
                    foreach (var p in g.P)
                    {
                        if ((p.At - at[p.Who]).magnitude > 0.5f || p.Out > 0f) { at[p.Who] = p.At; since[p.Who] = g.Tick; }
                        worst = Math.Max(worst, g.Tick - since[p.Who]);
                        foreach (var r in Hall.Blocks) Assert.IsFalse(p.At.x > r.X0 + 0.02f && p.At.x < r.X1 - 0.02f && p.At.y > r.Y0 + 0.02f && p.At.y < r.Y1 - 0.02f, "in a shelf");
                    }
                }
                steps += g.Tick;
                wins[g.Winner + 1]++; if (!g.Midnight) out_++;
                shushes += g.P[0].Shushes + g.P[1].Shushes; books += g.Got(0) + g.Got(1);
                heard += All(g, Ev.Heard).Length; thrown += All(g, Ev.Threw).Length;
            }
            TestContext.WriteLine($"draws {wins[0]}, player 1 {wins[1]}, player 2 {wins[2]}; {out_} of {nights} got out, {steps / 60f / nights:0} s a night; a night has {shushes / (float)nights:0.0} shushes, {books / (float)nights:0.0} books, {heard / (float)nights:0} times heard, {thrown / (float)nights:0.0} throws; nobody stood still for longer than {worst / 60f:0.0} s");
            Assert.Less(worst, 20 * 60, "stuck");
            Assert.Greater(shushes, 0); Assert.Greater(thrown, nights);
        }

        [Test]
        public void TheSameNightTwice()
        {
            Match a = new Match(9), b = new Match(9);
            Brain x = new Brain(0.5f, 1), y = new Brain(0.5f, 1);
            for (int i = 0; i < 3000; i++) { a.Step(x.Think(a, 0), still); b.Step(y.Think(b, 0), still); }
            Assert.AreEqual(a.Her.At.x, b.Her.At.x); Assert.AreEqual(a.P[0].At.y, b.P[0].At.y);
            Assert.AreEqual(a.Moments.Count, b.Moments.Count);
        }
    }
}
