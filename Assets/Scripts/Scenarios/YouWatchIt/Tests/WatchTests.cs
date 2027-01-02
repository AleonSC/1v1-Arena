using System.Linq;
using NUnit.Framework;
using Watch.Sim;

namespace Watch.Tests
{
    /// <summary>The rules of You Watch It. How to run these: README, "Tests".</summary>
    public class WatchTests
    {
        static readonly Stick Down = new Stick { Down = true }, Up = default;
        static void Run(Match g, float seconds, Stick a, Stick b) { for (int i = 0; i < seconds / Rules.Frame && !g.Over; i++) g.Step(a, b); }
        static int Count(Match g, Ev kind) => g.Events.Count(e => e.Kind == kind);

        [Test]
        public void ItStandsStillWhileAnybodyLooks()
        {
            var g = new Match(1);
            Run(g, 5f, Up, Up);
            Assert.AreEqual(-1, g.After); Assert.AreEqual(Rules.Start, g.At);
            Run(g, 6f, Down, Up);
            Assert.AreEqual(0, g.After, "it goes for whoever looks down first"); Assert.AreEqual(Rules.Start, g.At, "player 2 is looking at it");
        }

        [Test]
        public void ItComesWhenNobodyDoes()
        {
            var g = new Match(1);
            Run(g, 0.3f, Down, Up);
            Run(g, 2f, Down, Down);
            Assert.AreEqual(0, g.After); Assert.That(g.At, Is.InRange(Rules.Start - 7, Rules.Start - 4));
            int at = g.At;
            Run(g, 1f, Up, Down);
            Assert.That(g.At, Is.InRange(at - 1, at), "stopped by a look");
            Assert.AreEqual(0, g.After, "but not for good");
        }

        [Test]
        public void ALongLookSendsItToTheOther()
        {
            var g = new Match(1);
            Run(g, 1f, Down, Down);
            int to = g.After; Stick a = to == 0 ? Up : Down, b = to == 0 ? Down : Up;
            Run(g, Rules.Stare(g.Away(to)) * 0.8f, a, b); Assert.AreEqual(to, g.After);
            Run(g, 0.4f, Down, Down);
            Run(g, Rules.Stare(g.Away(to)) * 0.8f, a, b); Assert.AreEqual(to, g.After, "two short looks aren't a long one");
            Run(g, 1f, a, b); Assert.AreEqual(1 - to, g.After);
            Run(g, 5f, Down, Up); Run(g, 5f, Up, Down);
            Assert.LessOrEqual(Count(g, Ev.Turn), 4);
        }

        [Test]
        public void TheNearerItIsTheQuickerItTurns()
        {
            Assert.Less(Rules.Stare(2), 1f); Assert.Greater(Rules.Stare(Rules.Far - 2), 2.5f);
            for (int i = 1; i < Rules.Far; i++) Assert.GreaterOrEqual(Rules.Stare(i + 1), Rules.Stare(i));
        }

        [Test]
        public void ItGetsWhoeverNeverLooks()
        {
            var g = new Match(1);
            Run(g, 0.1f, Down, Up);
            Run(g, 20f, Down, Down);
            Assert.IsTrue(g.Over); Assert.AreEqual(End.Grab, g.How); Assert.AreEqual(1, g.Winner); Assert.AreEqual(0, g.At);
            Assert.AreEqual(Rules.Start, Count(g, Ev.Step));
        }

        [Test]
        public void FivePinsAndOut()
        {
            var g = new Match(1);
            Run(g, 30f, Down, Up);
            Assert.AreEqual(End.Out, g.How); Assert.AreEqual(0, g.Winner); Assert.AreEqual(Rules.Pins, g.P[0].Pins);
            Assert.That(g.Tick * Rules.Frame, Is.EqualTo(Rules.Pins * Rules.Pin + Rules.Head).Within(0.2f));
        }

        [Test]
        public void APinLeftHalfDoneDropsBack()
        {
            var g = new Match(1);
            Run(g, 5f, Down, Up);
            Assert.AreEqual(1, g.P[0].Pins); Assert.Greater(g.P[0].Pin, 0.1f);
            Run(g, 0.5f, Up, Up);
            Assert.AreEqual(1, g.P[0].Pins); Assert.AreEqual(0f, g.P[0].Pin); Assert.AreEqual(1, Count(g, Ev.Slip));
        }

        [Test]
        public void WhoeverItIsAfterLosesWhenTheBulbDies()
        {
            var g = new Match(1);
            Run(g, 60f, Up, Up);
            Assert.AreEqual(End.Bulb, g.How); Assert.AreEqual(-1, g.Winner, "nobody ever looked away");
            Assert.That(g.Tick * Rules.Frame, Is.EqualTo(Rules.Bulb).Within(0.1f));
            g = new Match(1);
            Run(g, 0.5f, Up, Down);
            Run(g, 60f, Up, Up);
            Assert.AreEqual(End.Bulb, g.How); Assert.AreEqual(1 - g.After, g.Winner);
        }

        [Test]
        public void ItCanMoveInTheDark()
        {
            var g = new Match(1);
            Run(g, 0.3f, Down, Up);
            Run(g, Rules.Bulb - 2f, Up, Up);
            int dark = Count(g, Ev.Dark), steps = Count(g, Ev.Step);
            Assert.That(dark, Is.InRange(4, 14)); Assert.That(steps, Is.InRange(dark, dark * 4));
        }

        [Test]
        public void BothAtOnceIsAToss()
        {
            int first = 0, won = 0; const int Times = 200;
            for (int seed = 0; seed < Times; seed++)
            {
                var g = new Match(seed);
                g.Step(Down, Down); Run(g, 0.3f, Down, Down); first += g.After;
                g = new Match(seed) { At = Rules.Start };
                foreach (var p in g.P) { p.Pins = Rules.Pins - 1; p.Pin = 0.9f; }
                Run(g, 2f, Down, Down); Assert.AreEqual(End.Out, g.How); won += g.Winner;
            }
            Assert.That(first, Is.InRange(Times * 0.35f, Times * 0.65f)); Assert.That(won, Is.InRange(Times * 0.35f, Times * 0.65f));
        }

        static (int won, int grabs, int bulbs, float length) Bots(float a, float b, int games)
        {
            int won = 0, grabs = 0, bulbs = 0; float length = 0f;
            for (int i = 0; i < games; i++)
            {
                var g = new Match(i); int side = i & 1; // so that neither sits on the better side
                var p = new[] { new Brain(side == 0 ? a : b, i * 2 + 7), new Brain(side == 0 ? b : a, i * 2 + 8) };
                while (!g.Over) g.Step(p[0].Think(g, 0), p[1].Think(g, 1));
                if (g.Winner == side) won++;
                if (g.How == End.Grab) grabs++; if (g.How == End.Bulb) bulbs++;
                length += g.Tick * Rules.Frame / games;
            }
            TestContext.WriteLine($"{a} against {b}: wins {won} of {games}, {grabs} caught, {bulbs} bulbs, {length:F1} s");
            return (won, grabs, bulbs, length);
        }

        [Test]
        public void BotsPlayItTheWayItIsMeant()
        {
            var even = Bots(0.6f, 0.6f, 1000);
            Assert.That(even.won, Is.InRange(440, 560)); Assert.That(even.length, Is.InRange(18f, 34f)); Assert.Greater(even.grabs, 100); Assert.Less(even.bulbs, 300);
            var odd = Bots(1f, 0f, 1000);
            Assert.Greater(odd.won, 580, "skill should count");
        }

        /// <summary>Somebody with a habit: they always know when it's after them, and look up once it's so near, unless they can still finish a pin.</summary>
        sealed class Habit
        {
            readonly int near; readonly bool finish; readonly System.Random dice; bool down, want = true; float when = 0.3f;
            public Habit(int near, bool finish, int seed) { this.near = near; this.finish = finish; dice = new System.Random(seed); when += (float)dice.NextDouble() * 0.4f; }
            public Stick Think(Match g, int i)
            {
                var p = g.P[i]; int d = g.Away(i); float now = g.Tick * Rules.Frame;
                bool w = g.After != i || p.Head >= 0.5f && (d > near || finish && p.Head == 1f && (1f - p.Pin) * Rules.Pin < (d - 2) * Rules.Step);
                if (w != want) { want = w; when = now + 0.2f + 0.25f * (float)dice.NextDouble(); }
                if (now >= when) down = want;
                return new Stick { Down = down };
            }
        }

        /// <summary>When to look up has to be a real question: nothing that's always right, and something against everything.</summary>
        [Test]
        public void NoHabitBeatsThemAll()
        {
            var habits = (from near in new[] { 20, 10, 6, 4 } from finish in new[] { false, true } select (near, finish)).ToArray();
            const int Games = 120;
            foreach (var (near, finish) in habits)
            {
                float all = 0f, worst = 1f;
                foreach (var other in habits)
                {
                    float won = 0f;
                    for (int i = 0; i < Games; i++)
                    {
                        var g = new Match(i); int me = i & 1; Habit x = new Habit(near, finish, i * 2), y = new Habit(other.near, other.finish, i * 2 + 1);
                        while (!g.Over) g.Step((me == 0 ? x : y).Think(g, 0), (me == 0 ? y : x).Think(g, 1));
                        won += g.Winner == me ? 1f : g.Winner < 0 ? 0.5f : 0f;
                    }
                    all += won / Games / habits.Length; worst = System.Math.Min(worst, won / Games);
                }
                TestContext.WriteLine($"looks up at {near}{(finish ? ", or finishes the pin" : "")}: wins {all:P0} of all, {worst:P0} against the one it's worst against");
                Assert.Less(all, 0.72f); Assert.Less(worst, 0.56f);
            }
        }

        [Test]
        public void TheSameDiceTheSameRound()
        {
            Match a = new Match(8), b = new Match(8); Brain x = new Brain(0.5f, 1), y = new Brain(0.5f, 1);
            for (int i = 0; i < 2000; i++) { a.Step(x.Think(a, 0), Up); b.Step(y.Think(b, 0), Up); }
            Assert.AreEqual(a.At, b.At); Assert.AreEqual(a.Moments.Count, b.Moments.Count); Assert.AreEqual(a.Bulb, b.Bulb);
        }
    }
}
