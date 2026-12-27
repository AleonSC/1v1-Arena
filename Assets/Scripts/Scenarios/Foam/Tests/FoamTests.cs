using System.Collections.Generic;
using System.Linq;
using Den.Sim;
using Foam.Sim;
using NUnit.Framework;
using UnityEngine;
using Event = Foam.Sim.Event;

namespace Foam.Tests
{
    public class FoamTests
    {
        const float Dt = Rules.Frame;
        static readonly Stick Still = default;
        static Stick Go(float x, float y, bool lean = false, bool duck = false, bool dodge = false) => new Stick { Move = new Vector2(x, y), Lean = lean, Duck = duck, Dodge = dodge };

        static List<Event> Run(Game g, float seconds, System.Func<int, Stick> shooter = null, System.Func<int, Stick> other = null)
        {
            var all = new List<Event>();
            for (int n = 0; n < Mathf.RoundToInt(seconds / Dt); n++) Once(g, shooter != null ? shooter(n) : Still, other != null ? other(n) : Still, all);
            return all;
        }

        /// <summary>One step, by what they do and not by who they are.</summary>
        static void Once(Game g, Stick shooter, Stick other, List<Event> all = null)
        {
            if (g.Shooter == 0) g.Step(shooter, other); else g.Step(other, shooter);
            all?.AddRange(g.Events);
            g.Events.Clear();
        }

        static int Count(List<Event> all, Ev kind, int who = -1) => all.Count(e => e.Kind == kind && (who < 0 || e.Who == who));

        /// <summary>Loaded, and the blaster up.</summary>
        static Game Ready(int seed = 3)
        {
            var g = new Game(seed);
            for (int n = 0; n < 1000 && g.Phase != Phase.Fire; n++) Once(g, Still, Still);
            Assert.AreEqual(Phase.Fire, g.Phase);
            return g;
        }

        /// <summary>Hands that keep it on a part of the other one, and click whenever `click` says so.</summary>
        static Stick At(Game g, Vector3 spot, bool click)
        {
            var way = g.Toward(g.Shooter, spot);
            return new Stick { Yaw = way.x, Pitch = way.y, Fire = click };
        }
        static Vector3 Part(Game g, Limb l, float up = 0.08f) => g.Out(1 - g.Shooter, g.Poses[1 - g.Shooter].At[(int)l] + Vector3.up * up);

        /// <summary>A dart that gets to a spot of theirs, their own way round, in so many seconds, whatever they do.</summary>
        static void Incoming(Game g, Vector3 to, float after)
        {
            int who = 1 - g.Shooter;
            g.Darts[0] = new Dart { On = true, Near = 9f, Pos = g.Out(who, to + Vector3.forward * Rules.Speed * after), Vel = g.R[who].Turn * Vector3.back * Rules.Speed };
        }

        // ---------------------------------------------------------------- turns

        [Test]
        public void TenDartsAndThenItIsTheOthersTurn()
        {
            var g = Ready();
            int first = g.Shooter;
            Assert.AreEqual(10, g.Drum);
            var all = Run(g, 3f, n => new Stick { Yaw = 20f, Fire = n % 8 < 4 });
            Assert.AreEqual(10, Count(all, Ev.Shot));
            all = new List<Event>();
            for (int n = 0; n < 400 && g.Phase != Phase.Fire; n++) Once(g, Still, Still, all);
            Assert.AreEqual(1 - first, g.Shooter);
            Assert.AreEqual(10, g.Drum);
            Assert.AreEqual(1, Count(all, Ev.Toss) + 0);
            Assert.AreEqual(1, Count(all, Ev.Catch));
            Assert.AreEqual(10, Count(all, Ev.Load));
        }

        [Test]
        public void EveryClickIsADartAndHoldingItIsOnlyOne()
        {
            var g = Ready();
            Assert.AreEqual(1, Count(Run(g, 1f, n => new Stick { Yaw = 20f, Fire = true }), Ev.Shot));
            Assert.AreEqual(9, g.Drum);
            // Six clicks in one second, six darts
            Run(g, 0.2f);
            Assert.AreEqual(6, Count(Run(g, 1.2f, n => new Stick { Yaw = 20f, Fire = n < 60 && n % 10 < 5 }), Ev.Shot));
        }

        [Test]
        public void NobodyClicksFasterThanItShoots()
        {
            var g = Ready();
            var all = new List<Event>();
            var when = new List<float>();
            for (int n = 0; n < 200; n++) { Once(g, new Stick { Yaw = 20f, Fire = n % 2 == 0 }, Still, all); if (all.Any(e => e.Kind == Ev.Shot)) when.Add(g.Time); all.Clear(); }
            Assert.AreEqual(10, when.Count);
            for (int k = 1; k < when.Count; k++) Assert.GreaterOrEqual(when[k] - when[k - 1], Rules.Gap - Rules.Quick);
            Assert.Less(when[9] - when[0], 1.6f);
        }

        [Test]
        public void AFastBurstKeepsAllItsClicks()
        {
            var g = Ready();
            // Seven clicks a second is what people do
            Assert.AreEqual(7, Count(Run(g, 1.6f, n => new Stick { Yaw = 20f, Fire = n < 63 && n % 9 < 4 }), Ev.Shot));
        }

        [Test]
        public void ATurnDoesNotLastForever()
        {
            var g = Ready();
            int first = g.Shooter;
            var all = Run(g, Rules.TurnFor + Rules.Settle + 0.2f);
            Assert.AreEqual(1, Count(all, Ev.Slow));
            Assert.AreEqual(0, Count(all, Ev.Shot));
            Assert.AreEqual(1 - first, g.Shooter);
        }

        [Test]
        public void FiveTurnsEachAndTheMostHitsWins()
        {
            var g = new Game(5);
            int good = 1;
            var all = new List<Event>();
            for (int n = 0; n < 60 * 200 && !g.Over; n++) Once(g, g.Shooter == good ? At(g, Part(g, Limb.Hips), n % 12 < 6) : new Stick { Yaw = 24f, Pitch = 10f, Fire = n % 12 < 6 }, Still, all);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(good, g.Winner);
            Assert.AreEqual(10, Count(all, Ev.Go));
            Assert.AreEqual(100, Count(all, Ev.Shot));
            Assert.AreEqual(0, g.Hits[1 - good]);
            Assert.Greater(g.Hits[good], 44);
            Assert.AreEqual(g.Hits[good], Enumerable.Range(0, Game.All).Sum(k => g.Got[good, k]));
            Assert.AreEqual(1, Count(all, Ev.Won));
        }

        [Test]
        public void LevelMeansThreeMoreEachAndInTheEndADraw()
        {
            var g = new Game(6);
            var all = new List<Event>();
            for (int n = 0; n < 60 * 300 && !g.Over; n++) Once(g, new Stick { Yaw = 24f, Pitch = 10f, Fire = n % 12 < 6 }, Still, all);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(-1, g.Winner);
            Assert.AreEqual(Rules.TieTurns, Count(all, Ev.Tie));
            Assert.AreEqual(100 + 2 * Rules.TieTurns * Rules.TieDarts, Count(all, Ev.Shot));
        }

        [Test]
        public void OneMoreHitInTheTieBreakSettlesIt()
        {
            var g = new Game(6);
            for (int n = 0; n < 60 * 300 && !g.Over; n++) Once(g, g.Tied && g.Shooter == 0 ? At(g, Part(g, Limb.Hips), n % 30 < 6) : new Stick { Yaw = 24f, Pitch = 10f, Fire = n % 12 < 6 }, Still);
            Assert.AreEqual(0, g.Winner);
            Assert.AreEqual(3, g.Hits[0]);
            Assert.AreEqual(Rules.Turns, g.Round);
        }

        [Test]
        public void TheBlasterIsInSomebodysHandsOrOnItsWay()
        {
            var g = Ready();
            Run(g, 2.5f, n => new Stick { Yaw = 20f, Fire = n % 8 < 4 });
            g.Blaster(out var was, out _);
            for (int n = 0; n < 60 * 4; n++)
            {
                Once(g, Still, Still);
                g.Blaster(out var now, out _);
                Assert.Less((now - was).magnitude, 0.35f, "it jumps at " + g.Phase + " " + g.T);
                Assert.Greater(now.y, 0.2f);
                was = now;
            }
        }

        // ---------------------------------------------------------------- shooting

        [Test]
        public void ItGoesWhereItPoints([Values(Limb.Head, Limb.Chest, Limb.Hips, Limb.ShinL, Limb.ShinR)] Limb part)
        {
            foreach (int seed in new[] { 1, 2, 3, 4 })
            {
                var g = Ready(seed);
                Vector3 spot = Part(g, part, part == Limb.Head ? 0.18f : part == Limb.ShinL || part == Limb.ShinR ? -0.10f : 0.05f);
                Run(g, 0.6f, n => At(g, spot, false));
                var all = Run(g, 1f, n => At(g, spot, n == 0));
                Assert.AreEqual(1, Count(all, Ev.Hit, 1 - g.Shooter), "seed " + seed);
                Assert.Less((all.First(e => e.Kind == Ev.Hit).At - spot).magnitude, 0.25f);
            }
        }

        [Test]
        public void AClickShowsBeforeTheDartIsOut()
        {
            var g = Ready();
            var all = new List<Event>();
            int n = 0;
            for (; n < 60 && Count(all, Ev.Shot) == 0; n++) { Once(g, new Stick { Fire = n == 0 }, Still, all); if (Count(all, Ev.Shot) == 0 && n > 1) Assert.Greater(g.Look(g.Shooter).Squeeze, 0f); }
            Assert.AreEqual(Rules.Squeeze, n * Dt, 0.03f);
        }

        [Test]
        public void ABurstGoesWiderThanSingleDarts()
        {
            float Spread(int every)
            {
                float worst = 0f;
                foreach (int seed in new[] { 1, 2, 3 })
                {
                    var g = Ready(seed);
                    foreach (var e in Run(g, 9f, n => new Stick { Fire = n % every < 3 }).Where(e => e.Kind == Ev.Shot)) worst = Mathf.Max(worst, Vector3.Angle(e.Way, g.R[e.Who].Turn * Vector3.forward));
                }
                return worst;
            }
            Assert.Less(Spread(50), 0.3f);
            Assert.Greater(Spread(7), 1.2f);
        }

        [Test]
        public void ItTellsWhereItPoints()
        {
            // High or low, left or right: the barrel and the head go along
            var g = Ready();
            Vector3 Barrel() => g.Poses[g.Shooter].GunTurn * Vector3.forward;
            Run(g, 0.5f, n => new Stick { Yaw = 12f, Pitch = 6f });
            Assert.Greater(Barrel().x, 0.15f); Assert.Greater(Barrel().y, 0.08f);
            float tall = g.Poses[g.Shooter].At[(int)Limb.Head].y;
            Run(g, 0.5f, n => new Stick { Yaw = -12f, Pitch = -8f });
            Assert.Less(Barrel().x, -0.15f); Assert.Less(Barrel().y, -0.1f);
            Assert.Less(g.Poses[g.Shooter].At[(int)Limb.Head].y, tall - 0.04f);
        }

        // ---------------------------------------------------------------- getting out of the way

        [Test]
        public void ItHitsWhoeverStandsThere()
        {
            var g = Ready();
            Incoming(g, new Vector3(0f, 0.75f, 0f), 0.4f);
            var all = Run(g, 1f);
            Assert.AreEqual(1, Count(all, Ev.Hit));
            Assert.AreEqual(1, g.Hits[g.Shooter]);
        }

        [Test]
        public void EveryDartOfABurstCounts()
        {
            var g = Ready();
            for (int k = 0; k < 5; k++) { Incoming(g, new Vector3(0f, 0.58f, 0f), 0.15f); g.Darts[k + 1] = g.Darts[0]; g.Darts[k + 1].Pos -= g.Darts[0].Vel * 0.09f * k; }
            g.Darts[0].On = false;
            Assert.AreEqual(5, Count(Run(g, 1.2f), Ev.Hit));
        }

        [Test]
        public void DuckingGetsUnderWhatIsMeantForTheHead()
        {
            foreach (float y in new[] { 0.98f, 1.1f, 1.25f })
            {
                var g = Ready();
                Incoming(g, new Vector3(0f, y, 0f), 0.35f);
                Assert.AreEqual(1, Count(Run(g, 1f), Ev.Hit), "standing at " + y);
                g = Ready();
                Incoming(g, new Vector3(0f, y, 0f), 0.35f);
                Assert.AreEqual(0, Count(Run(g, 1f, null, n => Go(0f, 0f, false, true)), Ev.Hit), "ducking at " + y);
            }
        }

        [Test]
        public void DuckingIsNoHelpAgainstALowOne()
        {
            var g = Ready();
            Incoming(g, new Vector3(0f, 0.3f, 0f), 0.35f);
            Assert.AreEqual(1, Count(Run(g, 1f, null, n => Go(0f, 0f, false, true)), Ev.Hit));
        }

        [Test]
        public void LeaningGetsTheChestOutOfTheWay([Values(-1f, 1f)] float side)
        {
            var g = Ready();
            Incoming(g, new Vector3(0f, 0.85f, 0f), 0.4f);
            Assert.AreEqual(0, Count(Run(g, 0.8f, null, n => Go(n > 2 ? side : 0f, 0f, true)), Ev.Hit));
        }

        [Test]
        public void BendingBackwardsGoesUnderTheHead()
        {
            var g = Ready();
            Incoming(g, new Vector3(0f, 1.05f, 0f), 0.4f);
            Assert.AreEqual(0, Count(Run(g, 0.8f, null, n => Go(0f, n > 2 ? -1f : 0f, true)), Ev.Hit));
        }

        [Test]
        public void DuckAndLeanGoTogether()
        {
            var g = Ready();
            int who = 1 - g.Shooter;
            Run(g, 0.4f, null, n => Go(n > 2 ? 1f : 0f, 0f, true));
            float upright = g.Poses[who].At[(int)Limb.Hips].y;
            g = Ready();
            Run(g, 0.4f, null, n => Go(n > 2 ? 1f : 0f, 0f, true, true));
            var body = g.Poses[1 - g.Shooter];
            Assert.Less(body.At[(int)Limb.Hips].y, upright - 0.08f);
            Assert.Greater(body.At[(int)Limb.Head].x, 0.25f);
        }

        [Test]
        public void HoppingClearsTheKnees()
        {
            var g = Ready();
            Incoming(g, new Vector3(0f, 0.25f, 0f), 0.42f);
            Assert.AreEqual(0, Count(Run(g, 0.9f, null, n => Go(0f, n > 4 ? 1f : 0f, true)), Ev.Hit));
        }

        [Test]
        public void OnTheMoveItIsADiveASlideOrAFlip()
        {
            Dodge After(float x, float y) { var g = Ready(); Run(g, 0.2f, null, n => Go(x, y, false, false, n > 6)); return g.R[1 - g.Shooter].Now; }
            Assert.AreEqual(Dodge.Dive, After(1f, 0f));
            Assert.AreEqual(Dodge.Dive, After(-1f, 0f));
            Assert.AreEqual(Dodge.Slide, After(0f, 1f));
            Assert.AreEqual(Dodge.Flip, After(0f, -1f));
            Assert.AreEqual(Dodge.Hop, After(0f, 0f));
        }

        [Test]
        public void LeaningHasAButtonOfItsOwn()
        {
            // On the run, too: the feet stop, and nobody dives
            var g = Ready();
            var r = g.R[1 - g.Shooter];
            Run(g, 0.5f, null, n => Go(-1f, 0f, n > 6));
            Assert.AreEqual(Dodge.Plant, r.Now);
            Assert.Less(r.Vel.magnitude, 0.01f);
            Assert.Less(r.Lean.x, -0.8f);
            // And out of the lean into a dive
            Run(g, 0.1f, null, n => Go(1f, 0f, true, false, true));
            Assert.AreEqual(Dodge.Dive, r.Now);
            Assert.Greater(r.Way.x, 0.9f);
        }

        [Test]
        public void ATapJustBeforeADodgeIsOverCountsForTheNext([Values(-8, -4, -1, 0, 3, 6)] int early)
        {
            var g = Ready();
            int over = Mathf.RoundToInt(Rules.DiveFor / Dt);
            var all = Run(g, 1.1f, null, n => Go(n < over - 10 ? 1f : -1f, 0f, false, false, n < 3 || n >= over + early && n < over + early + 3));
            Assert.AreEqual(2, all.Count(e => e.Kind == Ev.Dodge && e.N == (int)Dodge.Dive));
        }

        [Test]
        public void ATapLongBeforeThatDoesNot()
        {
            var g = Ready();
            Assert.AreEqual(1, Count(Run(g, 1.2f, null, n => Go(1f, 0f, false, false, n < 3 || n >= 10 && n < 13)), Ev.Dodge));
        }

        [Test]
        public void NobodyIsUprightAgainAtOnce([Values(false, true)] bool back, [Values(false, true)] bool duck, [Values(0, 1, 2)] int then)
        {
            var g = Ready();
            int who = 1 - g.Shooter;
            Vector3 Head() => g.Out(who, g.Poses[who].At[(int)Limb.Head]);
            Run(g, 0.5f, null, n => Go(back ? 0f : 1f, back ? -1f : 0f, true, duck));
            var was = Head();
            for (int n = 0; n < 40; n++)
            {
                Once(g, Still, then == 0 ? Go(0f, 0f, false, duck) : then == 1 ? Go(-1f, 0f, false, duck) : Go(-1f, 0f, false, duck, true));
                Assert.Less((Head() - was).magnitude, then == 2 ? 0.36f : 0.15f, "step " + n); // a dive throws the head across
                was = Head();
            }
            Assert.Less(g.R[who].Lean.magnitude, 0.05f);
        }

        [Test]
        public void TheyLeanAndDuckForAsLongAsTheyLike()
        {
            var g = Ready();
            var r = g.R[1 - g.Shooter];
            Run(g, 8f, null, n => Go(1f, 0f, true, true));
            Assert.Greater(r.Lean.x, 0.95f);
            Assert.AreEqual(1f, r.Low, 1e-3f);
        }

        [Test]
        public void ADiveFromTheEdgeGoesOutOntoTheGrassAndBack([Values(-1f, 1f)] float side)
        {
            var g = Ready();
            var r = g.R[1 - g.Shooter];
            float At() => r.Mine(r.Pos - r.Home).x * side;
            Run(g, 1.5f, null, n => Go(side, 0f));
            Assert.AreEqual(Rules.HalfWide, At(), 0.01f, "running stops at the edge");
            Run(g, Rules.DiveFor, null, n => Go(side, 0f, false, false, n < 3));
            Assert.Greater(At(), Rules.HalfWide + 1f);
            // Still pushing outwards
            Run(g, 1.5f, null, n => Go(side, 0f));
            Assert.AreEqual(Rules.HalfWide, At(), 0.03f);
        }

        [Test]
        public void OutOnTheGrassTheyCanStillBeAimedAt([Values(-1f, 1f)] float x, [Values(-1f, 1f)] float y)
        {
            var g = Ready();
            var r = g.R[1 - g.Shooter];
            r.Pos = r.Home + r.Mine(new Vector2(x * Rules.OutWide, y * Rules.OutDeep));
            Run(g, Dt);
            var way = g.Toward(g.Shooter, Part(g, Limb.Hips));
            Assert.Less(Mathf.Abs(way.x), Rules.WidestYaw - 1f);
        }

        [Test]
        public void TheyStayNearTheirMats()
        {
            var g = Ready();
            var r = g.R[1 - g.Shooter];
            var dice = new System.Random(3);
            Stick s = default;
            for (int n = 0; n < 60 * 11; n++)
            {
                if (n % 20 == 0) s = Go((float)dice.NextDouble() * 2f - 1f, (float)dice.NextDouble() * 2f - 1f, dice.Next(2) == 0, dice.Next(3) == 0, dice.Next(3) == 0);
                Once(g, Still, s);
                var mat = r.Mine(r.Pos - r.Home);
                Assert.LessOrEqual(Mathf.Abs(mat.x), Rules.OutWide + 1e-3f); Assert.LessOrEqual(Mathf.Abs(mat.y), Rules.OutDeep + 1e-3f);
            }
        }

        [Test]
        public void EveryPoseIsWholeAndAboveTheLawn()
        {
            var dice = new System.Random(8);
            for (int seed = 0; seed < 6; seed++)
            {
                var g = new Game(seed);
                Stick a = default, b = default;
                for (int n = 0; n < 60 * 40; n++)
                {
                    if (n % 12 == 0) { a = Any(); b = Any(); }
                    g.Step(a, b);
                    g.Events.Clear();
                    foreach (var p in g.Poses)
                    {
                        for (int k = 0; k < Frame.Limbs; k++)
                        {
                            Vector3 at = p.At[k]; var q = p.Turn[k];
                            Assert.IsFalse(float.IsNaN(at.x + at.y + at.z + q.x + q.y + q.z + q.w), "seed " + seed + " step " + n + " " + (Limb)k);
                            if (k != (int)Limb.Pad) Assert.Greater(at.y, -0.03f, "seed " + seed + " step " + n + " " + (Limb)k);
                            Assert.AreEqual(1f, q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w, 0.01f);
                        }
                        Assert.AreEqual(Frame.Thigh, (p.At[(int)Limb.ShinL] - p.At[(int)Limb.ThighL]).magnitude, 0.01f);
                        Assert.AreEqual(Frame.Fore, (p.At[(int)Limb.HandR] - p.At[(int)Limb.ForeR]).magnitude, 0.01f);
                    }
                }
            }
            Stick Any() => new Stick { Move = Vector2.ClampMagnitude(new Vector2((float)dice.NextDouble() * 2f - 1f, (float)dice.NextDouble() * 2f - 1f), 1f), Yaw = (float)dice.NextDouble() * 60f - 30f, Pitch = (float)dice.NextDouble() * 40f - 20f, Fire = dice.Next(2) == 0, Dodge = dice.Next(2) == 0, Duck = dice.Next(3) == 0, Lean = dice.Next(2) == 0 };
        }

        // ---------------------------------------------------------------- the bot, and the wire

        static (float hits, float seconds) Play(float a, float b, int games)
        {
            float hits = 0f, time = 0f; int turns = 0;
            for (int k = 0; k < games; k++)
            {
                var g = new Game(k + 1);
                Brain one = new Brain(a, k * 7 + 1), two = new Brain(b, k * 11 + 5);
                while (!g.Over && g.Time < 300f) { g.Step(one.Think(g, 0), two.Think(g, 1)); g.Events.Clear(); }
                Assert.IsTrue(g.Over);
                for (int n = 0; n < Rules.Turns; n++) { hits += g.Got[0, n]; turns++; }
                time += g.Time;
            }
            return (hits / turns, time / games);
        }

        [Test]
        public void ABetterBotHitsMoreAndIsHitLess()
        {
            var even = Play(0.5f, 0.5f, 14);
            float weak = Play(0f, 1f, 10).hits, strong = Play(1f, 0f, 10).hits;
            TestContext.Progress.WriteLine($"foam: hits of ten, weak on strong {weak:0.0}, even {even.hits:0.0}, strong on weak {strong:0.0}; a game takes {even.seconds:0} s");
            Assert.Less(weak, even.hits); Assert.Less(even.hits, strong);
            Assert.That(even.hits, Is.InRange(1.8f, 5f));
            Assert.That(even.seconds, Is.InRange(60f, 170f));
        }

        [Test]
        public void WhatGoesOverTheWireComesOutTheSame()
        {
            var g = new Game(9);
            Brain a = new Brain(0.6f, 3), b = new Brain(0.6f, 4);
            var d = new float[Game.Size + 5];
            for (int n = 0; n < 60 * 30; n++)
            {
                g.Step(a.Think(g, 0), b.Think(g, 1));
                g.Events.Clear();
                if (n % 97 != 0) continue;
                g.Save(d, 5);
                var h = new Game(1) { Judge = false };
                Assert.IsTrue(h.Load(d, 5));
                var e = new float[Game.Size + 5];
                h.Save(e, 5);
                CollectionAssert.AreEqual(d, e);
                for (int p = 0; p < 2; p++) for (int k = 0; k < Frame.Limbs; k++) Assert.Less((g.Poses[p].At[k] - h.Poses[p].At[k]).magnitude, 1e-3f);
            }
        }

        [Test]
        public void WhoeverOnlyPlaysAlongCountsNothing()
        {
            var g = Ready();
            var d = new float[Game.Size];
            Incoming(g, new Vector3(0f, 0.75f, 0f), 0.05f);
            g.Save(d, 0);
            var h = new Game(1) { Judge = false };
            h.Load(d, 0);
            var all = Run(h, 0.5f, n => new Stick { Fire = n % 10 < 5 });
            Assert.AreEqual(0, Count(all, Ev.Hit) + Count(all, Ev.Shot) + Count(all, Ev.Go));
            Assert.AreEqual(0, h.Hits[0] + h.Hits[1]);
            Assert.AreEqual(Phase.Fire, h.Phase);
        }

        [Test]
        public void NonsenseFromTheWireIsRefused()
        {
            var g = Ready();
            var d = new float[Game.Size];
            g.Save(d, 0);
            d[20] = float.NaN;
            Assert.IsFalse(new Game(1).Load(d, 0));
            Assert.IsFalse(new Game(1).Load(new float[4], 0));
        }
    }
}
