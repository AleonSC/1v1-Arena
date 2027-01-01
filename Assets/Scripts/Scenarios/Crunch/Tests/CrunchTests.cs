using System.Linq;
using Crunch.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Crunch.Tests
{
    /// <summary>The rules of Big Crunch. How to run these: README, "Tests".</summary>
    public class CrunchTests
    {
        static Stick Still => new Stick();

        sealed class Game
        {
            public readonly Heavens H = new Heavens();
            public readonly Swarm S;
            public Game(int seed) { S = new Swarm(seed); }
            public void Step(Stick a, Stick b)
            {
                H.Step(a, b);
                foreach (var m in H.Events) S.Happen(H, m);
                H.Events.Clear();
                S.Step(H);
                S.Tell(H);
            }
            public int Many(System.Func<Planet, bool> which) => S.All.Count(which);
        }

        [Test]
        public void EveryPlanetIsSomewhere()
        {
            var g = new Game(1);
            Assert.AreEqual(Rules.Planets, Rules.Gods * Rules.Each + Rules.Strays * Rules.Stray);
            Assert.AreEqual(0, Rules.Planets % 32);
            Brain a = new Brain(0.7f, 1), b = new Brain(0.7f, 2);
            for (int i = 0; i < 900 && !g.H.Over; i++)
            {
                g.Step(a.Think(g.H, 0, g.S), b.Think(g.H, 1, g.S));
                if (i % 60 != 0) continue;
                foreach (var p in g.S.All) Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z + p.VX), "a planet is nowhere");
                for (int k = 0; k < Rules.Galaxies; k++) if (g.H.G[k].Alive) Assert.AreEqual(g.Many(p => p.Own == k && (p.Mode == Mode.Orbit || p.Mode == Mode.Held)), g.H.G[k].Count, 0, "galaxy " + k);
                Assert.IsTrue(g.S.All.Where(p => p.Mode != Mode.Gone).All(p => Mathf.Abs(p.X) < 90f && Mathf.Abs(p.Z) < 70f), "a planet is far outside");
            }
        }

        [Test]
        public void LeftAloneNothingMuchHappens()
        {
            var g = new Game(2);
            for (int i = 0; i < 600; i++) g.Step(Still, Still);
            Assert.IsFalse(g.H.Over);
            for (int p = 0; p < 2; p++)
            {
                Assert.Greater(g.H.G[p].Count, Rules.Each * 0.9f);
                Assert.That(g.H.G[p].Mass, Is.InRange(14f, 30f));
            }
        }

        [Test]
        public void TheSameSeedIsTheSameGame()
        {
            Game a = new Game(3), b = new Game(3);
            Brain x = new Brain(0.7f, 1), y = new Brain(0.7f, 1);
            for (int i = 0; i < 300; i++) { a.Step(x.Think(a.H, 0, a.S), Still); b.Step(y.Think(b.H, 0, b.S), Still); }
            for (int i = 0; i < Rules.Planets; i += 37) Assert.AreEqual(a.S.All[i].X, b.S.All[i].X);
            Assert.AreEqual(a.H.G[1].Mass, b.H.G[1].Mass);
        }

        /// <summary>Thrown planets feed the rival's hole, or stay with them as new ones.</summary>
        [Test]
        public void ThrownPlanetsGetThere()
        {
            Game thrown = new Game(4), not = new Game(4);
            const float aim = 2f; // not quite at the middle
            int most = 0, hits = 0, stay = 0; float struck = 0f;
            for (int i = 0; i < 260; i++)
            {
                thrown.Step(new Stick { Aim = aim, Hold = i < 70 }, Still); not.Step(Still, Still);
                most = Mathf.Max(most, thrown.Many(p => p.Mode == Mode.Fly && p.By == 0)); hits += thrown.S.Hits[1]; stay += thrown.S.Caught[1]; struck += thrown.S.Struck[1];
            }
            Assert.Greater(most, 900);
            Assert.Greater(hits, 40, "none goes into the hole");
            Assert.Greater(thrown.H.G[1].Mass, not.H.G[1].Mass + 0.7f);
            Assert.Greater(struck, 0.7f, "what the throw did isn't told");
            Assert.Greater(stay, 200, "none stays with them");
            Assert.Less(thrown.H.G[0].Count, not.H.G[0].Count - 600);
        }

        /// <summary>The line of dots: most of what is thrown is close to it.</summary>
        [Test]
        public void TheyFlyWhereTheDotsSay([Values(0f, 20f, -30f)] float aim)
        {
            var g = new Game(14);
            for (int i = 0; i < 72; i++) g.Step(new Stick { Aim = aim, Hold = true }, Still);
            var way = new Vector2[20];
            int n = Swarm.Foresee(g.H, 0, way, 0.05f, out int ends);
            Assert.AreEqual(aim == 0f ? 1 : -1, ends, "into whose hole");
            for (int i = 0; i < 36; i++) g.Step(new Stick { Aim = aim }, Still);
            Assert.Greater(n, 12);
            var flying = g.S.All.Where(p => p.Mode == Mode.Fly && p.By == 0).ToList();
            float Middle(System.Func<Planet, float> of) => flying.Select(of).OrderBy(v => v).ElementAt(flying.Count / 2);
            Assert.Less((new Vector2(Middle(p => p.X), Middle(p => p.Z)) - way[12]).magnitude, 2f);
        }

        /// <summary>Two gods can't sit in each other's galaxies, however hard they try.</summary>
        [Test]
        public void TheGodsGalaxiesStayApart()
        {
            var g = new Game(15);
            for (int i = 0; i < 480; i++)
            {
                g.Step(new Stick { Move = Vector2.right }, new Stick { Move = Vector2.left });
                Assert.Greater((g.H.G[0].At - g.H.G[1].At).magnitude, (g.H.G[0].Out + g.H.G[1].Out) * 0.75f);
            }
            for (int p = 0; p < 2; p++) Assert.Greater(g.H.G[p].Count, Rules.Each * 0.8f, "they lost their planets");
        }

        [Test]
        public void ASmallHoleOnlyGrowsSoFar()
        {
            var h = new Heavens();
            for (int i = 0; i < 9; i++) h.Feed(2, 5f, 0f, Rules.Stray);
            Assert.AreEqual(Rules.StrayFull, h.G[2].Mass);
        }

        [Test]
        public void TheHaloThrowsThemBack()
        {
            int Hits(bool halo)
            {
                var g = new Game(5);
                g.H.G[1].Wait[0] = 0f;
                int hits = 0;
                for (int i = 0; i < 260; i++) { g.Step(new Stick { Hold = i < 70 }, new Stick { Cast = halo && i == 75 ? 1 : 0 }); hits += g.S.Hits[1]; }
                return hits;
            }
            Assert.Less(Hits(true), Hits(false) / 4);
        }

        [Test]
        public void GrazingASmallGalaxyTakesItsPlanets()
        {
            var g = new Game(6);
            int before = g.H.G[0].Count;
            for (int i = 0; i < 420; i++)
            {
                var to = g.H.G[2].At - g.H.G[0].At;
                float far = to.magnitude - (g.H.G[2].Out + g.H.G[0].Out * 0.6f);
                g.Step(new Stick { Move = Vector2.ClampMagnitude(to.normalized * far * 0.3f, 1f) }, Still);
            }
            Assert.IsTrue(g.H.G[2].Alive, "that was more than grazing");
            Assert.Greater(g.H.G[0].Count, before + 500);
            Assert.Less(g.H.G[2].Count, Rules.Stray / 2);
        }

        [Test]
        public void RunningIntoASmallHoleSwallowsIt()
        {
            var g = new Game(7);
            for (int i = 0; i < 600 && g.H.G[2].Alive; i++) g.Step(new Stick { Move = (g.H.G[2].At - g.H.G[0].At).normalized }, Still);
            Assert.IsFalse(g.H.G[2].Alive);
            Assert.AreEqual(0, g.H.G[2].Into);
            Assert.Greater(g.H.G[0].Mass, 24f);
            for (int i = 0; i < 5; i++) g.Step(Still, Still);
            Assert.AreEqual(0, g.Many(p => p.Mode == Mode.Orbit && p.Own == 2));
        }

        [Test]
        public void EachPowerDoesWhatItSays()
        {
            Heavens Cast(Power p) { var h = new Heavens(); System.Array.Clear(h.G[0].Wait, 0, 6); h.G[0].Mass = 50f; h.Step(new Stick { Cast = 1 << (int)p }, Still); return h; }
            for (int k = 0; k < Rules.Powers; k++)
            {
                var h = Cast((Power)k);
                Assert.AreEqual(1, h.Events.Count(m => m.Kind == Ev.Cast && m.N == k && m.Who == 0));
                Assert.IsTrue(h.G[Rules.Good(k) ? 0 : 1].Has((Power)k));
                Assert.IsFalse(h.G[Rules.Good(k) ? 1 : 0].Has((Power)k));
                h.Events.Clear();
                h.Step(new Stick { Cast = 1 << k }, Still);
                Assert.IsEmpty(h.Events, "twice at once");
            }
            Assert.AreEqual(34f, Cast(Power.White).G[0].Mass, 0.2f);
            var slow = Cast(Power.Lead); var free = new Heavens();
            for (int i = 0; i < 60; i++) { slow.Step(Still, new Stick { Move = Vector2.left }); free.Step(Still, new Stick { Move = Vector2.left }); }
            Assert.Less(-slow.G[1].V.x, -free.G[1].V.x * 0.4f);

            Game shaken = new Game(8), fed = new Game(8);
            shaken.H.G[0].Wait[5] = 0f; fed.H.G[0].Wait[3] = 0f;
            shaken.Step(new Stick { Cast = 1 << 5 }, Still);
            Assert.That(shaken.Many(p => p.Mode == Mode.Fly && p.Own == 1), Is.InRange(1000, 2200));
            for (int i = 0; i < 330; i++) fed.Step(new Stick { Cast = i == 0 ? 1 << 3 : 0 }, Still);
            Assert.Greater(fed.H.G[1].Mass, fed.H.G[0].Mass + 5f);
        }

        [Test]
        public void AFullHoleSwallowsTheUniverse()
        {
            var g = new Game(9);
            g.H.G[1].Mass = 101f;
            for (int i = 0; i < 420; i++) g.Step(Still, Still);
            Assert.AreEqual(Fate.Crunch, g.H.Fate);
            Assert.AreEqual(1, g.H.Loser);
            Assert.IsTrue(g.H.G.Where(o => o.Id != 1).All(o => !o.Alive), "somebody is still there");
            Assert.Greater(g.Many(p => p.Mode == Mode.Gone), Rules.Planets * 0.95f);
        }

        [Test]
        public void WithoutPlanetsYouAreARogue()
        {
            var g = new Game(10);
            for (int i = 0; i < g.S.All.Length; i++) if (g.S.All[i].Own == 0) g.S.All[i].Mode = Mode.Gone;
            for (int i = 0; i < 3; i++) g.Step(Still, Still);
            Assert.AreEqual(Fate.Rogue, g.H.Fate);
            Assert.AreEqual(0, g.H.Loser);
        }

        /// <summary>Two bots of the same skill: it ends by itself, and not always the same way.</summary>
        [Test]
        public void ItEnds()
        {
            var ends = Enumerable.Range(0, 4).AsParallel().Select(seed =>
            {
                var g = new Game(20 + seed);
                Brain a = new Brain(0.7f, seed), b = new Brain(0.7f, seed + 50);
                while (!g.H.Over && g.H.Time < Rules.Seconds) g.Step(a.Think(g.H, 0, g.S), b.Think(g.H, 1, g.S));
                return (g.H.Time, g.H.Fate, g.H.Loser);
            }).ToList();
            foreach (var e in ends) TestContext.WriteLine($"{e.Time:F0} s, {e.Fate}, player {e.Loser + 1} lost");
            Assert.Greater(ends.Count(e => e.Fate != Fate.None), 1, "it hardly ever ends before the time is up");
            Assert.IsTrue(ends.All(e => e.Time > 20f), "too soon");
        }

        /// <summary>The joiner's planets go their own ways, but are as many as the host says.</summary>
        [Test]
        public void TheJoinersSwarmKeepsToTheHostsNumbers()
        {
            var host = new Game(11);
            var mine = new Swarm(12);
            Brain a = new Brain(0.7f, 1), b = new Brain(0.7f, 2);
            int worst = 0;
            for (int i = 0; i < 1800 && !host.H.Over; i++)
            {
                host.H.Step(a.Think(host.H, 0, host.S), b.Think(host.H, 1, host.S));
                foreach (var m in host.H.Events) { host.S.Happen(host.H, m); mine.Happen(host.H, m, 0.08f); }
                host.H.Events.Clear();
                host.S.Step(host.H); mine.Step(host.H); mine.Match(host.H);
                host.S.Tell(host.H);
                if (i > 120) for (int k = 0; k < 2; k++) worst = Mathf.Max(worst, Mathf.Abs(host.S.Count[k] - mine.Count[k]));
            }
            TestContext.WriteLine($"never more than {worst} off");
            Assert.Less(worst, 1500);
        }
    }
}
