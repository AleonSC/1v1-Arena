using System.Collections.Generic;
using System.Linq;
using Den.Sim;
using Foam.Sim;
using Foresight;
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
        static Game Ready(int seed = 3, bool toys = false)
        {
            var g = new Game(seed, toys);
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
            var g = new Game(5, false);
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
            var g = new Game(6, false);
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
            var g = new Game(6, false);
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
            g.Blaster(out var was, out var turned);
            for (int n = 0; n < 60 * 4; n++)
            {
                Once(g, Still, Still);
                g.Blaster(out var now, out var turn);
                Assert.Less((now - was).magnitude, 0.2f, "it jumps at " + g.Phase + " " + g.T);
                Assert.Less(Quaternion.Angle(turn, turned), 25f, "it flips at " + g.Phase + " " + g.T);
                Assert.Greater(now.y, 0.2f);
                was = now; turned = turn;
            }
        }

        [Test]
        public void InTheEndItFallsOutOfTheirHands()
        {
            var g = new Game(3);
            Vector3 was = default; var turned = Quaternion.identity;
            int after = 0;
            for (int n = 0; n < 60 * 400 && after < 90; n++)
            {
                if (!g.Over) g.Blaster(out was, out turned);
                Once(g, new Stick { Yaw = g.Shooter == 0 ? 0f : 20f, Fire = n % 8 < 4 }, Still);
                if (!g.Over) continue;
                after++;
                g.Blaster(out var now, out var turn);
                Assert.Less((now - was).magnitude, 0.12f, "it jumps " + g.T); Assert.Less(Quaternion.Angle(turn, turned), 25f, "it flips " + g.T);
                Assert.Greater(now.y, 0.04f);
                was = now; turned = turn;
            }
            Assert.AreEqual(90, after);
            Assert.Less(was.y, 0.07f);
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

        [Test]
        public void BothHandsStayOnTheBlasterAndNoElbowLocks()
        {
            Vector3 On(Stance s, Limb hand) => Quaternion.Inverse(s.GunTurn) * (s.At[(int)hand] - s.Gun);
            var carried = new Stance();
            carried.Take(new Dodger { Holds = 1f });
            void Check(Dodger d, string when)
            {
                var s = new Stance();
                s.Take(d);
                for (int k = 0; k < 2; k++)
                {
                    Assert.Less((On(s, Limb.HandL + k) - On(carried, Limb.HandL + k)).magnitude, 0.025f, when + " " + (Limb.HandL + k));
                    Assert.Greater(Vector3.Angle(s.Turn[(int)Limb.ArmL + k] * Vector3.down, s.Turn[(int)Limb.ForeL + k] * Vector3.down), 12f, when + " " + (Limb.ForeL + k));
                }
            }
            for (int yaw = -26; yaw <= 26; yaw += 13)
                for (int pitch = -15; pitch <= 14; pitch += 7)
                    for (int kick = 0; kick < 2; kick++) Check(new Dodger { Holds = 1f, Aiming = 1f, Yaw = yaw, Pitch = pitch, Kick = kick, Rock = kick }, "aiming " + yaw + " " + pitch + " " + kick);
            for (float u = 0f; u <= 1f; u += 0.05f)
            {
                Check(new Dodger { Holds = 1f, Aiming = u }, "raising " + u);
                Check(new Dodger { Holds = 1f, Caught = 1f - u }, "caught " + u);
                Check(new Dodger { Holds = 1f, Toss = u }, "throwing " + u);
            }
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
        public void AHitLeavesTheArmsWhereTheyAre([Values(0.25f, 0.8f, 1.15f)] float high)
        {
            // Two of the same, and a dart for only one of them
            Game g = Ready(), still = Ready();
            int who = 1 - g.Shooter;
            Incoming(g, new Vector3(high < 0.5f ? 0.1f : 0f, high, 0f), 0.05f);
            int hits = 0; float knocked = 0f;
            for (int n = 0; n < 40; n++)
            {
                var all = new List<Event>();
                Once(g, Still, Still, all); Once(still, Still, Still);
                hits += Count(all, Ev.Hit);
                float Off(Limb l) => (g.Poses[who].At[(int)l] - still.Poses[who].At[(int)l]).magnitude;
                Assert.Less(Mathf.Max(Off(Limb.HandL), Off(Limb.HandR)), 0.01f, "step " + n);
                knocked = Mathf.Max(knocked, Off(Limb.Head));
            }
            Assert.AreEqual(1, hits);
            Assert.Greater(knocked, 0.03f);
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
        public void DownOnTheMoveToOneSideIsASlide([Values(-1f, 1f)] float side, [Values(false, true)] bool holds)
        {
            var g = Ready();
            int who = 1 - g.Shooter;
            var r = g.R[who];
            float Head() => g.Poses[who].At[(int)Limb.Head].y;
            float X() => r.Mine(r.Pos).x * side;
            Run(g, 0.15f, null, n => Go(side, 0f));
            float stood = Head(), from = X(), least = 9f;
            var all = Run(g, 0.05f, null, n => Go(side, 0f, false, true));
            Assert.AreEqual(Dodge.Skid, r.Now);
            Assert.AreEqual(1, all.Count(e => e.Kind == Ev.Dodge && e.N == (int)Dodge.Skid));
            for (int n = 0; n < 60 && r.Dodging; n++) { Once(g, Still, Go(side, 0f, false, holds)); least = Mathf.Min(least, Head()); }
            Assert.AreEqual(Rules.SkidFar, X() - from, 0.12f);
            Assert.Less(least, stood * 0.4f, "all but flat on the grass");
            // Whoever holds it comes out of that crouching, and the others get up
            Assert.AreEqual(holds ? 1f : 0f, r.Low, 0.15f);
            Run(g, 0.6f, null, n => Go(0f, 0f, false, holds));
            Assert.AreEqual(holds ? 1f : 0f, r.Low, 1e-3f);
            if (holds) Assert.Less(Head(), stood - 0.2f); else Assert.AreEqual(stood, Head(), 0.05f);
        }

        [Test]
        public void AnyOtherWayItIsOnlyADuck()
        {
            Dodge After(float x, float y, int down, bool lean = false, float at = 0f) { var g = Ready(); var r = g.R[1 - g.Shooter]; r.Pos = r.Home + r.Mine(new Vector2(at, 0f)); Run(g, 0.25f, null, n => Go(n > 3 ? x : 0f, n > 3 ? y : 0f, lean, n > down)); Assert.Greater(r.Low, r.Now == Dodge.Skid ? -1f : 0.5f); return r.Now; }
            Assert.AreEqual(Dodge.Skid, After(1f, 0f, 6));
            Assert.AreEqual(Dodge.None, After(0f, 0f, 6), "on the spot");
            Assert.AreEqual(Dodge.None, After(0f, 1f, 6), "forwards");
            Assert.AreEqual(Dodge.None, After(0f, -1f, 6), "backwards");
            Assert.AreEqual(Dodge.None, After(1f, 0f, 0), "down first, and then they waddle");
            Assert.AreEqual(Dodge.Plant, After(1f, 0f, 6, true), "leaning");
            Assert.AreEqual(Dodge.None, After(1f, 0f, 6, false, Rules.HalfWide - 0.2f), "at the edge");
            Assert.AreEqual(Dodge.Skid, After(-1f, 0f, 6, false, Rules.HalfWide - 0.2f), "away from it");
        }

        [Test]
        public void NobodySlidesOnAndOnWithoutLettingGo()
        {
            var g = Ready();
            Assert.AreEqual(1, Run(g, 3f, null, n => Go(n % 60 < 30 ? 1f : -1f, 0f, false, n > 6)).Count(e => e.Kind == Ev.Dodge));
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
        public void NobodyDivesWithoutRoomForIt([Values(-1f, 1f)] float side)
        {
            var g = Ready();
            var r = g.R[1 - g.Shooter];
            void Put(float x) { r.Pos = r.Home + r.Mine(new Vector2(x * side, 0f)); }
            Dodge Tap(float way) { Run(g, 0.1f, null, n => Go(way * side, 0f, false, false, n < 3)); return r.Now; }
            Put(Rules.HalfWide - Rules.DiveRoom + 0.1f);
            Assert.AreEqual(Dodge.None, Tap(1f), "too close");
            Run(g, 0.5f, null, n => Go(-side, 0f));
            Assert.AreEqual(Dodge.None, r.Now, "and it isn't kept for later");
            Put(Rules.HalfWide - 0.05f);
            Assert.AreEqual(Dodge.Dive, Tap(-1f), "the other way there is room");
            Run(g, 1f);
            Put(0f);
            Assert.AreEqual(Dodge.Dive, Tap(1f), "from the middle");
        }

        [Test]
        public void TheyStayOnTheirMats()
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
                Assert.LessOrEqual(Mathf.Abs(mat.x), Rules.HalfWide + 1e-3f); Assert.LessOrEqual(Mathf.Abs(mat.y), Rules.HalfDeep + 1e-3f);
            }
        }

        [Test]
        public void AFootOnTheGroundStaysThere([Values(-1f, 0f, 1f)] float side, [Values(0.5f, 1f)] float fast)
        {
            // From one edge of the mat to the other, without the first steps and the last
            var way = new Vector2(side, side == 0f ? 1f : 0f);
            var g = Ready();
            int who = 1 - g.Shooter;
            Run(g, 2.4f, null, n => Go(-way.x, -way.y));
            Run(g, 0.3f, null, n => Go(way.x * fast, way.y * fast));
            var was = new Vector3[2];
            float slid = 0f; int steps = 0;
            for (int n = 0; n < 200; n++)
            {
                var mat = g.R[who].Mine(g.R[who].Pos - g.R[who].Home);
                if (Vector2.Dot(mat, way) > (side == 0f ? Rules.HalfDeep : Rules.HalfWide) - 0.1f) break;
                Once(g, Still, Go(way.x * fast, way.y * fast));
                for (int k = 0; k < 2; k++)
                {
                    var at = g.Out(who, g.Poses[who].At[(int)(k == 0 ? Limb.FootL : Limb.FootR)]);
                    if (n > 0 && at.y < Frame.Ankle + 0.012f && was[k].y < Frame.Ankle + 0.012f) { var by = at - was[k]; by.y = 0f; slid += by.magnitude / Dt; steps++; }
                    was[k] = at;
                }
            }
            Assert.Greater(steps, 15);
            Assert.Less(slid / steps, 0.25f * g.R[who].Vel.magnitude);
        }

        [Test]
        public void WhoeverLandsGivesAtTheKnees([Values(Dodge.Dive, Dodge.Slide, Dodge.Flip, Dodge.Hop)] Dodge how)
        {
            var g = Ready();
            int who = 1 - g.Shooter;
            float High() => g.Poses[who].At[(int)Limb.Hips].y;
            float stands = High();
            Run(g, 0.2f, null, n => Go(how == Dodge.Dive ? 1f : 0f, how == Dodge.Slide ? 1f : how == Dodge.Flip ? -1f : 0f, false, false, n > 6));
            Assert.AreEqual(how, g.R[who].Now);
            for (int n = 0; n < 60 && g.R[who].Dodging; n++) Once(g, Still, Still);
            Assert.Less(High(), stands - 0.04f);
            float was = High();
            for (int n = 0; n < 30; n++) { Once(g, Still, Still); Assert.Less(Mathf.Abs(High() - was), 0.03f, "step " + n); was = High(); }
            Assert.AreEqual(stands, was, 0.02f);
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

        // ---------------------------------------------------------------- toys

        /// <summary>A turn in which that toy comes up first. Whoever is shot at stands still.</summary>
        static Game With(Prize what, out Vector3 at)
        {
            for (int seed = 1; seed < 200; seed++)
            {
                var g = Ready(seed, true);
                Run(g, Rules.ToyAfter + 0.1f);
                if (g.Toy != what) continue;
                at = g.ToyAt;
                return g;
            }
            Assert.Fail("never a " + what);
            at = default;
            return null;
        }

        /// <summary>Aims at a spot, shoots once and waits for the dart.</summary>
        static List<Event> Snipe(Game g, Vector3 at, float wait = 0.6f)
        {
            Run(g, 0.5f, n => At(g, at, false));
            return Run(g, wait, n => At(g, at, n == 0));
        }

        [Test]
        public void EveryToyCanBeShotFromEitherSide()
        {
            var seen = new HashSet<int>();
            for (int seed = 1; seed < 80; seed++)
            {
                var g = Ready(seed, true);
                Run(g, Rules.ToyAfter + 0.1f);
                Assert.AreNotEqual(Prize.None, g.Toy);
                var what = g.Toy;
                int spot = g.ToySpot * 2 + g.Shooter;
                var all = Snipe(g, g.ToyAt);
                Assert.AreEqual(1, all.Count(e => e.Kind == Ev.Prize && e.N == (int)what && e.Who == g.Shooter), "spot " + spot);
                Assert.AreEqual(0, Count(all, Ev.Hit));
                seen.Add(spot);
            }
            Assert.AreEqual(2 * Rules.ToySpots.Length, seen.Count);
        }

        [Test]
        public void AToyStaysForTheWholeTurn()
        {
            var g = Ready(3, true);
            var all = Run(g, Rules.ToyAfter + 0.1f);
            var what = g.Toy; int spot = g.ToySpot;
            Assert.AreEqual(1, Count(all, Ev.Rise));
            while (g.Phase == Phase.Fire) { Assert.AreEqual(what, g.Toy); Assert.AreEqual(spot, g.ToySpot); Once(g, Still, Still, all); }
            Assert.AreEqual(1, Count(all, Ev.Rise));
            Run(g, Rules.Settle + 0.2f);
            Assert.AreEqual(Phase.Hand, g.Phase);
            Assert.AreEqual(Prize.None, g.Toy);
        }

        [Test]
        public void OnceItIsShotTheNextOneComesUpSomewhereElse()
        {
            var g = Ready(3, true);
            Run(g, Rules.ToyAfter + 0.1f);
            var what = g.Toy; int spot = g.ToySpot;
            Snipe(g, g.ToyAt);
            Assert.AreEqual(Prize.None, g.Toy);
            Run(g, Rules.ToyAgain);
            Assert.AreNotEqual(Prize.None, g.Toy); Assert.AreNotEqual(what, g.Toy); Assert.AreNotEqual(spot, g.ToySpot);
        }

        [Test]
        public void BothGetTheSameToysInARound()
        {
            var g = new Game(4);
            var rises = new List<(int round, int who, int what, int spot)>();
            for (int n = 0; n < 60 * 480 && !g.Over; n++)
            {
                Once(g, Still, Still);
                if (g.Toy != Prize.None && g.ToyT == 0f) rises.Add((g.Round, g.Shooter, (int)g.Toy, g.ToySpot));
            }
            Assert.AreEqual(2 * Rules.Turns, rises.Count, "one a turn, and none in a tiebreak");
            foreach (var r in rises) Assert.AreEqual(1, rises.Count(o => o.round == r.round && o.who != r.who && o.what == r.what && o.spot == r.spot));
            Assert.IsFalse(rises.Any(r => r.round == Rules.Turns - 1 && r.what == (int)Prize.Lid));
        }

        [Test]
        public void TripleShotIsThreeDartsForOne()
        {
            var g = With(Prize.Triple, out var at);
            Snipe(g, at);
            Assert.AreEqual(Rules.FanShots, g.Fans);
            for (int k = Rules.FanShots; k > 0; k--)
            {
                int had = g.Drum;
                Run(g, Rules.Squeeze + 0.05f, n => new Stick { Pitch = 12f, Fire = n == 0 });
                Assert.AreEqual(had - 1, g.Drum); Assert.AreEqual(k - 1, g.Fans);
                Assert.AreEqual(3, g.Darts.Count(d => d.On));
                Run(g, 0.8f);
            }
            Run(g, Rules.Squeeze + 0.05f, n => new Stick { Pitch = 12f, Fire = n == 0 });
            Assert.AreEqual(1, g.Darts.Count(d => d.On));
        }

        [Test]
        public void ExtraAmmoIsMoreDartsAndTimeEvenWithTheLastOne()
        {
            var g = With(Prize.Ammo, out var at);
            float left = g.Left;
            Snipe(g, at);
            Assert.AreEqual(Rules.Darts - 1 + Rules.MoreDarts, g.Drum);
            Assert.AreEqual(Rules.Darts + Rules.MoreDarts, g.Full);
            Assert.AreEqual(left - 1.1f + Rules.MoreTime, g.Left, 0.1f);

            g = With(Prize.Ammo, out at);
            var away = new Vector3(0f, 2.3f, at.z);
            for (int k = 0; k < Rules.Darts - 1; k++) Snipe(g, away, 0.3f);
            Assert.AreEqual(1, g.Drum);
            int who = g.Shooter;
            Snipe(g, at);
            Assert.AreEqual(Phase.Fire, g.Phase); Assert.AreEqual(who, g.Shooter); Assert.AreEqual(Rules.MoreDarts, g.Drum);
        }

        [Test]
        public void DoublePointsAreForTheNextHitOnly()
        {
            var g = With(Prize.Double, out var at);
            Snipe(g, at);
            Assert.IsTrue(g.Twice);
            var all = Snipe(g, Part(g, Limb.Hips));
            Assert.AreEqual(1, Count(all, Ev.Hit)); Assert.AreEqual(1, Count(all, Ev.Double, g.Shooter));
            Assert.AreEqual(2, g.Hits[g.Shooter]);
            Snipe(g, Part(g, Limb.Hips));
            Assert.AreEqual(3, g.Hits[g.Shooter]); Assert.AreEqual(3, g.Got[g.Shooter, 0]);
        }

        [Test]
        public void OnAWetMatNobodyStopsAtOnce()
        {
            float Slid(bool wet)
            {
                var g = Ready();
                var r = g.R[1 - g.Shooter];
                if (wet) r.Wet = Rules.WetFor;
                r.Pos = r.Home - r.Mine(new Vector2(0.9f, 0f));
                for (int n = 0; n < 300 && r.Vel.magnitude < 1.1f; n++) Once(g, Still, Go(1f, 0f));
                var from = r.Pos;
                Run(g, 1f);
                return (r.Pos - from).magnitude;
            }
            Assert.Less(Slid(false), 0.15f);
            Assert.Greater(Slid(true), 0.25f);
            var h = With(Prize.Sprinkler, out var at);
            Snipe(h, at);
            Assert.Greater(h.R[1 - h.Shooter].Wet, 1f);
            Assert.AreEqual(0f, h.R[h.Shooter].Wet);
            Run(h, Rules.WetFor);
            Assert.AreEqual(0f, h.R[1 - h.Shooter].Wet);
        }

        [Test]
        public void ALidWaitsForTheOthersTurnAndTakesOneHit()
        {
            var g = With(Prize.Lid, out var at);
            int mine = g.Shooter;
            Snipe(g, at);
            Assert.AreEqual(1, g.R[mine].Lids);
            for (int n = 0; n < 60 * 40 && !(g.Shooter != mine && g.Phase == Phase.Fire); n++) Once(g, Still, Still);
            Assert.AreEqual(1, g.R[mine].Lids);
            var all = Snipe(g, Part(g, Limb.Hips));
            Assert.AreEqual(1, Count(all, Ev.Block, mine)); Assert.AreEqual(0, Count(all, Ev.Hit)); Assert.AreEqual(0, g.Hits[1 - mine]);
            all = Snipe(g, Part(g, Limb.Hips));
            Assert.AreEqual(1, Count(all, Ev.Hit, mine)); Assert.AreEqual(1, g.Hits[1 - mine]);
        }

        [Test]
        public void WhatWasNotUsedIsGoneWithTheTurn()
        {
            var g = With(Prize.Triple, out var at);
            int mine = g.Shooter;
            Snipe(g, at);
            while (g.Shooter == mine) Once(g, Still, Still);
            Assert.AreEqual(0, g.Fans); Assert.AreEqual(Rules.Darts, g.Full); Assert.AreEqual(Prize.None, g.Toy);
        }

        [Test]
        public void TheBotGoesForToysNowAndThen()
        {
            int up = 0, got = 0;
            for (int k = 0; k < 8; k++)
            {
                var g = new Game(k + 50);
                Brain a = new Brain(0.5f, k), b = new Brain(0.5f, k + 100);
                while (!g.Over && g.Time < 400f) { g.Step(a.Think(g, 0), b.Think(g, 1)); up += Count(g.Events, Ev.Rise); got += Count(g.Events, Ev.Prize); g.Events.Clear(); }
                Assert.IsTrue(g.Over);
            }
            TestContext.Progress.WriteLine($"foam: bots got {got} of {up} toys");
            Assert.Greater(got, up / 5);
            Assert.Less(got, up);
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
        public void WhoeverOnlyWatchesCountsNothing()
        {
            var g = Ready();
            Incoming(g, new Vector3(0f, 0.75f, 0f), 0.05f);
            var tape = new Tape();
            g.Sync(tape.Start(true));
            var h = new Game(3) { Judge = false };
            h.Sync(tape.Start(false));
            var all = Run(h, 0.5f, n => new Stick { Fire = n % 10 < 5 });
            Assert.AreEqual(0, Count(all, Ev.Hit) + Count(all, Ev.Shot) + Count(all, Ev.Go));
            Assert.AreEqual(0, h.Hits[0] + h.Hits[1]);
            Assert.AreEqual(Phase.Fire, h.Phase);
        }
    }
}
