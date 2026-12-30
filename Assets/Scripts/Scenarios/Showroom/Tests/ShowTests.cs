using System.Collections.Generic;
using NUnit.Framework;
using Showroom.Sim;
using UnityEngine;

namespace Showroom.Tests
{
    public class ShowTests
    {
        static readonly int[] seeds = { 1, 2, 3, 5, 8, 13, 21, 34 };

        static Match Night(int seed = 1, int guards = 0)
        {
            var g = new Match(seed, guards);
            while (g.Lights) g.Step(g.Held[0], g.Held[1]);
            g.Events.Clear();
            return g;
        }
        static Stick Still(float yaw) => new Stick { Yaw = yaw };
        /// <summary>One step in which these do this, on either side.</summary>
        static void Step(Match g, Stick guard, Stick hide) { if (g.Guards == 0) g.Step(guard, hide); else g.Step(hide, guard); }
        static float Yaw(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        static int Count(Match g, Ev kind) { int n = 0; foreach (var e in g.Events) if (e.Kind == kind) n++; return n; }

        /// <summary>The guard two metres from it, on a side from which nothing is in between, looking at it.</summary>
        static Stick Face(Match g, Vector2 at, float high)
        {
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f * Mathf.Deg2Rad;
                g.Guard = at + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 2f;
                if (!g.Store.Free(g.Guard, Rules.Wide)) continue;
                var s = new Stick { Yaw = Yaw(at - g.Guard), Pitch = Mathf.Atan2(high * 0.5f - Rules.Eye, 2f) * Mathf.Rad2Deg };
                int who = g.Store.First(g.Eye, new Vector3(at.x, high * 0.5f, at.y), out float part);
                if (part * 2f > 1.8f || who >= 0 && who < g.Store.Pieces.Count && (g.Store.Pieces[who].At - at).sqrMagnitude < 0.0001f) return s;
            }
            Assert.Fail("no way to look at it");
            return default;
        }

        [Test]
        public void StoresHaveRoomToWalk([ValueSource(nameof(seeds))] int seed)
        {
            var s = new Store(seed);
            Assert.AreEqual(9 * 7, s.Pieces.Count, 12);
            Assert.Less((int)s.Is, 5);
            int others = 0;
            foreach (var p in s.Pieces) if (p.Kind == s.Is) others++;
            Assert.GreaterOrEqual(others, 5, "there are others like them");
            Assert.IsTrue(s.Free(s.Start, 0.1f), "nothing stands in them");
            foreach (var p in s.Pieces) Assert.IsTrue(Mathf.Abs(p.At.x) < Rules.HalfWide - 0.1f && Mathf.Abs(p.At.y) < Rules.HalfDeep - 0.1f);
            foreach (float wide in new[] { Rules.Wide, Store.Wide(s.Is) })
            {
                var maze = new Maze(s, wide);
                foreach (var d in s.Doors)
                {
                    maze.Lead(d.At + d.In * 0.5f);
                    Assert.IsTrue(maze.Reaches(Store.Post), "from the guard's post to every door");
                    Assert.IsTrue(maze.Reaches(s.Start), "and from where they stood");
                    Assert.IsTrue(maze.Reaches(s.Doors[0].At) && maze.Reaches(s.Doors[1].At));
                    foreach (var c in Store.Chargers) Assert.IsTrue(maze.Reaches(c - c.normalized * 0.7f), "to the chargers");
                }
            }
        }

        [Test] public void AllFiveKindsComeUp()
        {
            var seen = new HashSet<Kind>();
            for (int i = 0; i < 60; i++) seen.Add(new Store(i).Is);
            Assert.AreEqual(5, seen.Count);
        }

        [Test] public void NobodyWalksWhileTheLightsAreOn()
        {
            var g = new Match(3, 0);
            var at = g.At; var guard = g.Guard;
            for (int i = 0; i < 120; i++) Step(g, new Stick { Yaw = 0f, Move = Vector2.up }, new Stick { Move = Vector2.up });
            Assert.AreEqual(0f, (g.At - at).magnitude);
            Assert.Greater((g.Guard - guard).magnitude, 0.3f, "but the guard does");
        }

        [Test] public void TheyGetUpAndWalkAndSitDown()
        {
            var g = Night();
            var at = g.At;
            for (int i = 0; i < 60; i++) Step(g, Still(g.Look), new Stick { Yaw = Yaw(-g.At), Move = Vector2.up });
            Assert.AreEqual(1f, g.Up, 0.001f);
            Assert.Greater((g.At - at).magnitude, 0.2f);
            float yaw = g.Yaw;
            for (int i = 0; i < 20; i++) Step(g, Still(g.Look), Still(90f));
            Assert.AreEqual(0f, g.Up, 0.001f);
            Assert.AreEqual(yaw, g.Yaw, "looking round doesn't turn them");
        }

        [Test] public void NobodyWalksThroughFurniture([ValueSource(nameof(seeds))] int seed)
        {
            var g = Night(seed);
            var dice = new System.Random(seed);
            float a = 0f, b = 0f;
            for (int i = 0; i < 1500 && !g.Over; i++)
            {
                if (i % 40 == 0) { a = dice.Next(360) - 180; b = dice.Next(360) - 180; }
                Step(g, new Stick { Yaw = a, Move = Vector2.up, Run = true }, new Stick { Yaw = b, Move = Vector2.up, Run = true });
                if (i < 30) continue; // out of the place they stood in first
                foreach (var box in g.Store.Boxes) { Assert.Greater(box.Off(g.Guard), Rules.Wide - 0.06f); Assert.Greater(box.Off(g.At), g.Wide - 0.06f); }
            }
        }

        [Test] public void PushingADoorOpensItForGood()
        {
            var g = Night(2);
            var d = g.Store.Doors[1];
            g.Guard = new Vector2(-3.8f, 8f);
            g.At = d.At + d.In * (g.Wide + 0.1f);
            for (int i = 0; i < 120; i++) Step(g, Still(0f), new Stick { Yaw = Yaw(-d.In), Move = Vector2.up });
            Assert.AreEqual(1, Count(g, Ev.Creak));
            float half = g.Open[1];
            Assert.Greater(half, 1.2f);
            for (int i = 0; i < 120; i++) Step(g, Still(0f), Still(0f));
            Assert.AreEqual(half, g.Open[1]);
            for (int i = 0; i < 900 && !g.Over; i++) Step(g, Still(0f), new Stick { Yaw = Yaw(-d.In), Move = Vector2.up });
            Assert.AreEqual(End.Out, g.End);
            Assert.AreEqual(g.Hides, g.Winner);
        }

        [Test] public void CheckingTheRightOneCatchesThem([ValueSource(nameof(seeds))] int seed)
        {
            var g = Night(seed);
            var s = Face(g, g.At, Store.Size(g.Store.Is).y);
            Step(g, s, Still(g.Yaw));
            Assert.AreEqual(-1, g.Before());
            Assert.IsTrue(g.Lit);
            s.Do = true;
            Step(g, s, Still(g.Yaw));
            Assert.AreEqual(End.Caught, g.End);
            Assert.AreEqual(g.Guards, g.Winner);
        }

        [Test] public void ThreeWrongOnesAndTheyAreFired()
        {
            var g = Night(5);
            int wrong = 0;
            for (int i = 0; i < g.Store.Pieces.Count && !g.Over; i++)
            {
                if (g.Store.Pieces[i].Kind != Kind.Clock && g.Store.Pieces[i].Kind != Kind.Armchair) continue;
                var s = Face(g, g.Store.Pieces[i].At, g.Store.Pieces[i].Box.High);
                Step(g, s, Still(0f));
                if (g.Before() != i) continue;
                s.Do = true;
                Step(g, s, Still(0f));
                Assert.AreEqual(++wrong, g.Wrong);
                Assert.IsFalse(g.Shines, "they drop the flashlight");
                for (int k = 0; k < Rules.Dropped / Rules.Frame + 5; k++) Step(g, Still(0f), Still(0f));
            }
            Assert.AreEqual(End.Fired, g.End);
            Assert.AreEqual(g.Hides, g.Winner);
        }

        [Test] public void BatteriesRunOutAndCanBeFilled()
        {
            var g = Night(4);
            for (int i = 0; i < (Rules.Battery + 1f) / Rules.Frame; i++) Step(g, Still(0f), Still(0f));
            Assert.AreEqual(1, Count(g, Ev.Empty));
            Assert.IsFalse(g.Shines);
            g.Guard = g.Store.Out(Store.Chargers[0] + new Vector2(0.7f, 0f), Rules.Wide);
            for (int i = 0; i < (Rules.Charge + 0.2f) / Rules.Frame; i++) Step(g, Still(0f), Still(0f));
            Assert.AreEqual(1, Count(g, Ev.Plug)); Assert.AreEqual(1, Count(g, Ev.Full));
            Assert.Greater(g.Battery, 0.95f);
            Assert.IsTrue(g.Shines);
        }

        [Test] public void CushionsFlyAndLieThere()
        {
            var g = Night(6);
            for (int i = 0; i < 600; i++) Step(g, Still(0f), new Stick { Yaw = 30f, Do = i % 10 == 0 });
            Assert.AreEqual(Rules.Cushions, Count(g, Ev.Throw)); Assert.AreEqual(Rules.Cushions, Count(g, Ev.Thump));
            Assert.AreEqual(0, g.Cushions);
        }

        [Test] public void InTheMorningTheGuardHasWon()
        {
            var g = Night(7);
            while (!g.Over) Step(g, Still(0f), Still(0f));
            Assert.AreEqual(End.Morning, g.End);
            Assert.AreEqual(g.Guards, g.Winner);
        }

        [Test] public void SticksSurvivePacking()
        {
            var s = new Stick { Do = true, Run = true, Move = new Vector2(0.5f, -0.5f), Yaw = -123f, Pitch = 20f };
            var t = Stick.Unpack(s.Pack());
            Assert.IsTrue(t.Do && t.Run && !t.Torch);
            Assert.AreEqual(-123f, t.Yaw, 0.05f); Assert.AreEqual(20f, t.Pitch, 0.05f);
            Assert.Less(s.Pack(), 1L << 48);
            Assert.AreEqual(t.Pack(), Stick.Unpack(t.Pack()).Pack());
        }

        [Test] public void BotsPlayToTheEndOnBothSides()
        {
            int hides = 0, all = 0;
            for (int i = 0; i < 16; i++)
            {
                var g = new Match(i * 31 + 5, i & 1);
                var a = new Brain(0.5f, i); var b = new Brain(0.5f, i + 100);
                while (!g.Over) { var x = a.Think(g, 0); var y = b.Think(g, 1); g.Events.Clear(); g.Step(x, y); }
                all++;
                if (g.Winner == g.Hides) hides++;
            }
            Assert.IsTrue(hides >= 3 && hides <= all - 3, $"{hides} of {all} got out");
        }
    }
}
