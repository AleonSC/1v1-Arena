using System.Collections.Generic;
using System.Linq;
using Robed.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Robed.Tests
{
    /// <summary>The rules. How to run these: README, "Tests".</summary>
    public class DressTests
    {
        static int K(int buttons = 0, float x = 0f, float y = 0f) => new Keys { Buttons = buttons, Way = new Vector2(x, y) }.Pack();

        /// <summary>In the middle of a fight, that far apart.</summary>
        static Game Fight(float apart = 1.2f, int seed = 1)
        {
            var g = new Game(seed);
            g.Again(new Game(seed));
            while (g.Phase != Phase.Fight) g.Step(K(), K());
            g.P[0].X = -apart / 2f; g.P[1].X = apart / 2f;
            return g;
        }

        static List<Robed.Sim.Event> Run(Game g, int steps, System.Func<int, int> a, System.Func<int, int> b = null)
        {
            var all = new List<Robed.Sim.Event>();
            for (int i = 0; i < steps; i++)
            {
                int n = g.Moments.Count;
                g.Step(a(i), b == null ? K() : b(i));
                for (; n < g.Moments.Count; n++) all.Add(g.Moments[n]);
            }
            return all;
        }

        /// <summary>The second one strikes, as if they had pressed all it takes.</summary>
        static void Strike(Game g, Move m)
        {
            var b = g.P[1];
            typeof(Game).GetMethod("Strike", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(g, new object[] { b, m });
        }

        static IEnumerable<Move> Blows => ((Move[])System.Enum.GetValues(typeof(Move))).Where(m => m != Move.None);

        [Test]
        public void TheRightWayOutOfEveryBlow([ValueSource(nameof(Blows))] Move m, [Values] Way way)
        {
            var g = Fight();
            Strike(g, m);
            var b = Rules.Of(m);
            int start = Mathf.Max(0, Mathf.RoundToInt((b.At - 0.2f) / Rules.Frame));
            float x = way == Way.Right ? 1f : way == Way.Left ? -1f : 0f, y = way == Way.Hop ? 1f : way == Way.Duck ? -1f : 0f;
            var told = Run(g, 40, i => i < start ? K() : i == start ? K(Keys.Guard) : K(Keys.Guard, x, y));
            bool clears = b.Height != Height.Focus && b.Height == Height.Low == (way == Way.Hop);
            Assert.AreEqual(clears, told.Any(e => e.Kind == Ev.Missed && e.Who == 0));
            Assert.AreEqual(clears, g.P[0].Hp == Rules.Health);
        }

        [Test]
        public void TheLastMomentPaysMore()
        {
            float Focus(int late)
            {
                var g = Fight();
                Strike(g, Move.Heel);
                Run(g, 34, i => i < late ? K() : i == late ? K(Keys.Guard) : K(Keys.Guard, 0f, -1f));
                return g.P[0].Focus;
            }
            Assert.Greater(Focus(16), Focus(5) + 0.1f);
        }

        [Test]
        public void AGuardRaisedJustInTimeTurnsItAside()
        {
            var g = Fight();
            Strike(g, Move.Jab);
            var told = Run(g, 20, i => i < 6 ? K() : K(Keys.Guard));
            Assert.IsTrue(told.Any(e => e.Kind == Ev.Parry && e.Who == 0));
            Assert.AreEqual(Act.Parried, g.P[1].Act);
            Assert.Greater(g.P[1].Strain, 10f);
            Assert.AreEqual(Rules.Health, g.P[0].Hp);
        }

        [Test]
        public void AGuardCostsStructure()
        {
            var g = Fight();
            Run(g, 20, i => K(Keys.Guard));
            Strike(g, Move.Jab);
            var told = Run(g, 20, i => K(Keys.Guard));
            Assert.IsTrue(told.Any(e => e.Kind == Ev.Block));
            Assert.AreEqual(Rules.Health, g.P[0].Hp);
            Assert.Greater(g.P[0].Strain, 5f);
        }

        [TestCase("LLLL", Move.Jab, Move.Cross, Move.Elbow, Move.Front)]
        [TestCase("LLH", Move.Jab, Move.Cross, Move.Twin)]
        [TestCase("LH", Move.Jab, Move.Low)]
        [TestCase("HH", Move.Round, Move.Heel)]
        public void Strings(string presses, params Move[] moves)
        {
            var g = Fight(3f); // out of reach, so nothing stops them
            int at = 0, wait = 0;
            var got = Run(g, 220, i =>
            {
                if (at >= presses.Length || wait-- > 0) return K();
                var p = g.P[0];
                if (at > 0 && (p.Act != Act.Attack || p.T < p.Blow.Next)) return K();
                wait = 3;
                return K(presses[at++] == 'L' ? Keys.Light : Keys.Heavy);
            }).Where(e => e.Kind == Ev.Swing).Select(e => (Move)e.N);
            CollectionAssert.AreEqual(moves, got);
        }

        [Test]
        public void SpecialMoves()
        {
            Move First(Game g, System.Func<int, int> a, int steps = 90) => (Move)Run(g, steps, a).First(e => e.Kind == Ev.Swing).N;
            Assert.AreEqual(Move.Palm, First(Fight(), i => i < 5 ? K(0, 0f, -1f) : i < 9 ? K(0, 0f, 1f) : K(Keys.Light, 0f, 1f)));
            Assert.AreEqual(Move.Sweep, First(Fight(), i => i < 5 ? K(0, 0f, -1f) : i < 9 ? K(0, 0f, 1f) : K(Keys.Heavy, 0f, 1f)));
            Assert.AreEqual(Move.Back, First(Fight(), i => i < 45 ? K(Keys.Heavy) : K()));
            Assert.AreEqual(Move.Fly, First(Fight(5f), i => i < 50 ? K(Keys.Dodge, 0f, 1f) : K(Keys.Dodge | Keys.Light, 0f, 1f)));
        }

        [Test]
        public void FocusSlowsTimeAndStuns()
        {
            var g = Fight();
            g.P[0].Focus = 1.2f;
            Run(g, 5, i => K(Keys.Focus));
            Assert.AreEqual(0, g.FocusBy);
            Assert.Less(g.Pace, 0.2f);
            var told = Run(g, 30, i => K(Keys.Focus | (i < 2 ? Keys.Light : 0)));
            Assert.IsTrue(told.Any(e => e.Kind == Ev.Hit && (Move)e.N == Move.Eyes));
            Assert.Less(g.P[0].Focus, 0.5f);
        }

        [Test]
        public void BrokenThenTakenDownTwice()
        {
            var g = Fight();
            for (int n = 1; n <= 2; n++)
            {
                g.P[1].Strain = 99f; g.P[1].Tired = 5f;
                g.P[0].X = -0.6f; g.P[1].X = 0.6f; g.P[0].Z = g.P[1].Z = 0f;
                Run(g, 30, i => K(i < 2 ? Keys.Light : 0));
                Assert.AreEqual(Act.Broken, g.P[1].Act);
                g.P[1].X = g.P[0].X + 1f; g.P[1].Z = g.P[0].Z;
                Run(g, 200, i => K(i < 2 ? Keys.Take : 0));
                Assert.AreEqual(n, g.P[1].Falls);
                if (n == 1) { Run(g, 250, i => K()); Assert.AreEqual(Rules.SecondHealth, g.P[1].Hp); Assert.AreEqual(Act.Idle, g.P[1].Act); }
            }
            Assert.AreEqual(Phase.Over, g.Phase);
            Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void TimeUp()
        {
            var g = Fight(4f);
            g.P[1].Hp = 60f; g.Left = 0.1f;
            Run(g, 20, i => K());
            Assert.AreEqual(0, g.Winner);
            g = Fight(4f);
            g.Left = 0.1f;
            Run(g, 20, i => K());
            Assert.AreEqual(-1, g.Winner);
            Assert.AreEqual(Phase.Over, g.Phase);
        }

        [Test]
        public void TheyDressFirst()
        {
            var g = new Game(1);
            int Robe(int r, bool ready) => new Keys { Robe = r, Ready = ready }.Pack();
            Run(g, 30, i => Robe(2, false), i => Robe(3, true));
            Assert.AreEqual(Phase.Dress, g.Phase);
            Run(g, 2, i => Robe(2, true), i => Robe(3, true));
            Assert.AreEqual(Phase.Intro, g.Phase);
            Assert.AreEqual((2, 3), (g.P[0].Robe, g.P[1].Robe));
            var next = new Game(2);
            next.Again(g);
            Assert.AreEqual((2, 3), (next.P[0].Robe, next.P[1].Robe));
            Assert.AreEqual(Phase.Intro, next.Phase);
            var slow = new Game(3); // nobody can wait for ever
            Run(slow, (int)(Rules.DressFor * 60f) + 5, i => Robe(0, false), i => Robe(1, false));
            Assert.AreNotEqual(Phase.Dress, slow.Phase);
        }

        static (int won, int lost, int even, float seconds, float longest, Dictionary<string, int> told) Match(float a, float b, int games)
        {
            int won = 0, lost = 0, even = 0;
            float sum = 0f, longest = 0f;
            var told = new Dictionary<string, int>();
            for (int s = 0; s < games; s++)
            {
                var g = new Game(s);
                g.Again(g);
                var one = new Brain(a, s * 2 + 1); var two = new Brain(b, s * 2 + 2);
                while (g.Phase != Phase.Over)
                {
                    int n = g.Moments.Count;
                    g.Step(one.Think(g, 0), two.Think(g, 1));
                    for (; n < g.Moments.Count; n++) { var e = g.Moments[n]; string k = e.Kind + (e.Kind == Ev.Swing ? " " + (Move)e.N : ""); told[k] = (told.TryGetValue(k, out int c) ? c : 0) + 1; }
                    foreach (var p in g.P) Assert.IsFalse(float.IsNaN(p.X + p.Z + p.Face));
                }
                float took = Rules.Seconds - g.Left;
                sum += took; longest = Mathf.Max(longest, took);
                if (g.Winner == 0) won++; else if (g.Winner == 1) lost++; else even++;
            }
            return (won, lost, even, sum / games, longest, told);
        }

        [Test]
        public void EvenFightsAreEvenAndSkillShows()
        {
            var even = Match(0.6f, 0.6f, 200);
            TestContext.WriteLine($"even: {even.won}-{even.lost}-{even.even}, {even.seconds:0} s, longest {even.longest:0} s");
            TestContext.WriteLine(string.Join(", ", even.told.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value / 200f:0.0}")));
            Assert.That(even.won, Is.InRange(75, 125));
            Assert.That(even.seconds, Is.InRange(25f, 80f));
            var hard = Match(0.95f, 0.1f, 100);
            TestContext.WriteLine($"hard against easy: {hard.won}-{hard.lost}-{hard.even}, {hard.seconds:0} s");
            Assert.Greater(hard.won, 75);
            foreach (var m in Blows) Assert.Greater(even.told.TryGetValue("Swing " + m, out int c) ? c : 0, m == Move.Fly ? -1 : 0, m.ToString());
        }
    }
}
