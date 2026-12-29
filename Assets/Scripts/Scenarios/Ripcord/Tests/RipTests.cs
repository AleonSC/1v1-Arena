using System.Linq;
using NUnit.Framework;
using Rip.Sim;
using UnityEngine;

namespace Rip.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class RipTests
    {
        static readonly Pad Press = new Pad(Pad.Act);

        /// <summary>What has happened since number `from`.</summary>
        static Moment[] Since(Arena arena, int from) => Enumerable.Range(from, arena.Moments.Count - from).Skip(System.Math.Max(0, arena.Moments.Count - from - Arena.Kept)).Select(i => arena.Moments[i]).ToArray();

        static Arena Chosen(int seed, Build a, Build b)
        {
            var arena = new Arena(seed);
            for (int p = 0; p < 2; p++)
            {
                arena.Seats[p].Build = p == 0 ? a : b;
                arena.Seats[p].Row = Rules.Rows;
                arena.Specs[p] = Spec.Of(arena.Seats[p].Build);
            }
            return arena;
        }

        static void Until(Arena arena, Phase phase, float most = 200f)
        {
            for (float t = 0f; t < most && arena.Phase != phase; t += Rules.Dt) arena.Step(default, default);
            Assert.AreEqual(phase, arena.Phase);
        }

        static void Run(Arena arena, float seconds) { for (float t = 0f; t < seconds; t += Rules.Dt) arena.Step(default, default); }

        static Arena Fighting(int seed, Build a, Build b, float powerA = 0.8f, float powerB = 0.8f)
        {
            var arena = Chosen(seed, a, b);
            Until(arena, Phase.Pull);
            Run(arena, Rules.PullLead + 0.1f);
            arena.Pull(0, powerA); arena.Pull(1, powerB);
            Until(arena, Phase.Fight);
            return arena;
        }

        /// <summary>Both sides shout as well as this.</summary>
        static Arena Fought(int seed, Build a, Build b, float powerA = 0.8f, float powerB = 0.8f, float skillA = 0.5f, float skillB = 0.5f)
        {
            var arena = Fighting(seed, a, b, powerA, powerB);
            Brain one = new Brain(arena, 0, skillA, seed * 7 + 1), two = new Brain(arena, 1, skillB, seed * 13 + 5);
            for (float t = 0f; t < 200f && arena.Phase == Phase.Fight; t += Rules.Dt) arena.Step(one.Think(), two.Think());
            Assert.AreEqual(Phase.Over, arena.Phase);
            return arena;
        }

        /// <summary>So many fights between any two builds, side by side: they know nothing of each other.</summary>
        static Arena[] Many(int n, int seed, int builds, float powerA = 0.8f, float powerB = 0.8f, float skillA = 0.5f, float skillB = 0.5f)
        {
            var all = new Arena[n];
            System.Threading.Tasks.Parallel.For(0, n, i =>
            {
                var r = new System.Random(builds * 1009 + i);
                all[i] = Fought(seed + i, Any(r), Any(r), powerA, powerB, skillA, skillB);
            });
            return all;
        }

        static Build Any(System.Random r) => new Build { Beast = (Beast)r.Next(Rules.Beasts), Ring = (Ring)r.Next(Rules.Rings), Tip = (Tip)r.Next(Rules.Tips), Cord = (Cord)r.Next(Rules.Cords) };

        /// <summary>Two blades at rest in the middle, this far apart.</summary>
        static Arena Facing(float apart, Beast one = Beast.Stag, Beast two = Beast.Stag)
        {
            var arena = Fighting(5, new Build { Beast = one, Ring = Ring.Rubber }, new Build { Beast = two, Ring = Ring.Rubber });
            arena.Place = Place.Canyon;
            arena.Age = Rules.Opening;
            for (int p = 0; p < 2; p++)
            {
                ref var t = ref arena.Tops[p];
                t.At = new Vector2((p == 0 ? -0.5f : 0.5f) * apart, 0f); t.Vel = default; t.Up = t.UpVel = 0f; t.Lean = Vector2.right * 0.03f;
                t.Spin = 80f;
            }
            return arena;
        }

        /// <summary>The same, with player 1's beast up. It has just been called.</summary>
        static Arena Calling(Beast beast, float apart = 2f, Pad then = default)
        {
            var arena = Facing(apart, beast);
            arena.Tops[0].Spin = 49f;
            arena.Step(default, default);
            Assert.IsTrue(arena.Tops[0].Awake);
            Assert.IsFalse(arena.Tops[1].Awake);
            Run(arena, Rules.WakeHold);
            Assert.IsTrue(arena.CanCall(0));
            arena.Step(Press, then);
            Assert.IsTrue(arena.Called(0));
            while (arena.Called(0)) arena.Step(default, default);
            return arena;
        }

        /// <summary>One shouts, and the other so much later. How much more spin the first has lost than the second, and what was decided.</summary>
        static (float worse, Moment[] reads) Exchange(Shout first, Shout second, float later, float apart = 4f, float seconds = 3f)
        {
            var arena = Facing(apart);
            int from = arena.Moments.Count;
            var reads = new System.Collections.Generic.List<Moment>();
            void Step(Pad a, Pad b)
            {
                int n = arena.Moments.Count;
                arena.Step(a, b);
                reads.AddRange(Since(arena, n).Where(m => m.Kind == Happening.Read));
            }
            Step(new Pad(Pad.Of(first)), default);
            for (float t = 0f; t < seconds; t += Rules.Dt) Step(default, t >= later && t < later + Rules.Dt ? new Pad(Pad.Of(second)) : default);
            return (arena.Tops[1].Spin - arena.Tops[0].Spin, reads.ToArray());
        }

        // ---------------------------------------------------------------- choosing

        [Test]
        public void ThreeDifferentCardsInEveryRowAndNotAlwaysTheSame()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int seed = 0; seed < 200; seed++)
            {
                var arena = new Arena(seed);
                for (int row = 1; row < Rules.Rows; row++)
                {
                    var cards = Enumerable.Range(0, Rules.Offers).Select(i => arena.Offer(row, i)).ToArray();
                    Assert.AreEqual(Rules.Offers, cards.Distinct().Count());
                    foreach (int c in cards) seen.Add(row * 10 + c);
                }
            }
            Assert.AreEqual(Rules.Rings + Rules.Tips + Rules.Cords, seen.Count);
        }

        [Test]
        public void CardsGoRoundAndTheMouseGoesStraightToOne()
        {
            var arena = new Arena(3);
            arena.Step(new Pad(Pad.Left), new Pad(0, 5));
            Assert.AreEqual(Rules.Beasts - 1, arena.Seats[0].Card);
            Assert.AreEqual(Beast.Octopus, arena.Seats[0].Build.Beast);
            Assert.AreEqual(Beast.Mammoth, arena.Seats[1].Build.Beast);
            arena.Step(Press, default);
            Assert.AreEqual(1, arena.Seats[0].Row);
            Assert.AreEqual(Beast.Octopus, arena.Seats[0].Build.Beast);
            arena.Step(new Pad(Pad.Right), default);
            Assert.AreEqual((Ring)arena.Offer(1, 1), arena.Seats[0].Build.Ring);
            arena.Step(new Pad(Pad.Right), default);
            Assert.AreEqual((Ring)arena.Offer(1, 1), arena.Seats[0].Build.Ring, "a key that stays down is one press");
        }

        [Test]
        public void AClickTakesTheCardUnderItOnce()
        {
            var arena = new Arena(9);
            arena.Step(default, new Pad(0, 3));
            Assert.AreEqual(2, arena.Seats[1].Card);
            arena.Step(default, new Pad(Pad.Left, 3));
            Assert.AreEqual(1, arena.Seats[1].Card, "a mouse at rest doesn't stop the keys");
            for (int i = 0; i < 5; i++) arena.Step(default, new Pad(Pad.Click, 5));
            Assert.AreEqual(1, arena.Seats[1].Row, "one click, one card");
            Assert.AreEqual(Beast.Mammoth, arena.Seats[1].Build.Beast);
            arena.Step(default, new Pad(0, 0));
            arena.Step(default, new Pad(Pad.Click, 0));
            Assert.AreEqual(1, arena.Seats[1].Row, "a click beside the cards takes nothing");
        }

        [Test]
        public void BothPlacesComeUp()
        {
            int canyons = Enumerable.Range(1, 400).Count(i => new Arena(i).Place == Place.Canyon);
            Assert.AreEqual(200, canyons, 45);
        }

        [Test]
        public void WhoeverDoesNotChooseGetsWhatTheyAreOn()
        {
            var arena = new Arena(4);
            Until(arena, Phase.Pull, Rules.PickSeconds + 2f);
            Assert.IsTrue(arena.Done(0) && arena.Done(1));
        }

        // ---------------------------------------------------------------- pulling

        [Test]
        public void TheGoldIsInTheMiddleOfEverySwingAndWorthMoreEachTime()
        {
            float t = Rules.PullLead, before = 0f;
            for (int i = 0; i < 4; i++)
            {
                float middle = Arena.Worth(t + Rules.Swings[i] * 0.5f, Rules.Gold, out bool clean);
                Assert.IsTrue(clean);
                Assert.Greater(middle, before);
                before = middle;
                float early = Arena.Worth(t + Rules.Swings[i] * 0.1f, Rules.Gold, out clean);
                Assert.IsFalse(clean);
                Assert.Less(early, middle * 0.75f);
                t += Rules.Swings[i];
            }
            Assert.AreEqual(1f, before, 1e-4f);
        }

        [Test]
        public void ACordIsPulledOnceAndNotBeforeTheNeedleSwings()
        {
            var arena = Chosen(1, default, default);
            Until(arena, Phase.Pull);
            arena.Step(Press, default);
            Assert.IsFalse(arena.Seats[0].Pulled);
            Run(arena, Rules.PullLead + Rules.Swings[0] * 0.5f);
            arena.Step(default, default);
            arena.Step(Press, default);
            Assert.IsTrue(arena.Seats[0].Pulled && arena.Seats[0].Clean);
            float power = arena.Seats[0].Power;
            Run(arena, 0.3f);
            arena.Step(Press, default);
            Assert.AreEqual(power, arena.Seats[0].Power);
            Until(arena, Phase.Fly);
            Assert.AreEqual(Rules.Missed, arena.Seats[1].Power);
        }

        [Test]
        public void ABetterPullIsMoreSpinAndMostlyWins()
        {
            var arena = Fighting(1, default, default, 1f, 0.4f);
            Assert.Greater(arena.Tops[0].Spin, arena.Tops[1].Spin + 20f);
            int won = Many(200, 1, 5, 1f, 0.7f).Count(a => a.Winner == 0);
            Assert.Greater(won, 112);
            Assert.Less(won, 185, "there has to be more to it");
        }

        // ---------------------------------------------------------------- fighting

        [Test]
        public void EveryFightEndsAndNeitherSideIsTheBetterOne()
        {
            var first = new int[2]; var rings = new int[2]; var all = new int[2];
            var seconds = new System.Collections.Generic.List<float>();
            const int n = 700;
            foreach (var arena in Many(n, 1000, 11))
            {
                int place = (int)arena.Place;
                all[place]++;
                Assert.GreaterOrEqual(arena.Winner, 0);
                if (arena.Winner == 0) first[place]++;
                if (arena.End == Ending.RingOut) rings[place]++;
                seconds.Add(Rules.FightSeconds - arena.Clock);
                var t = arena.Tops[arena.Winner];
                Assert.IsFalse(t.Out);
                Assert.Greater(t.Spin, 0f);
                Assert.Less(t.At.magnitude, Ground.Edge);
            }
            Assert.AreEqual(n / 2, first.Sum(), n * 0.065f);
            for (int k = 0; k < 2; k++)
            {
                Assert.AreEqual(all[k] / 2, first[k], all[k] * 0.09f, "the sides of place " + k);
                Assert.Greater(rings[k], all[k] / 20);
                Assert.Less(rings[k], all[k] * 0.4f);
            }
            seconds.Sort();
            Assert.Greater(seconds[n / 10], 20f, "over before it has begun");
            Assert.AreEqual(52f, seconds[n / 2], 9f, "a minute, with the pauses");
        }

        [Test]
        public void TheyGoStraightForEachOtherAndNobodyIsOutBeforeItHasBegun()
        {
            var r = new System.Random(31);
            const int n = 300;
            int early = 0, late = 0;
            for (int i = 0; i < n; i++)
            {
                var arena = Fighting(9000 + i, Any(r), Any(r));
                int from = arena.Moments.Count;
                Run(arena, 2f);
                if (!Since(arena, from).Any(m => m.Kind == Happening.Hit)) late++;
                Run(arena, 5f);
                if (arena.Phase == Phase.Over) early++;
            }
            Assert.Less(late, n / 12);
            Assert.Less(early, n / 25);
        }

        /// <summary>No step, no corner, nothing to be caught on: from one side to the other the floor bends, and only gently.</summary>
        [Test]
        public void TheFloorIsSmooth()
        {
            const float step = 0.01f;
            foreach (var ground in new[] { Ground.Of(Place.Canyon), Ground.Of(Place.Volcano) })
            {
                Assert.AreEqual(0f, ground.Slope(0f), 1e-4f);
                for (float r = step; r < Ground.Edge; r += step)
                {
                    Assert.AreEqual((ground.Height(r + step) - ground.Height(r - step)) / (2f * step), ground.Slope(r), 0.01f, "at " + r);
                    Assert.AreEqual(ground.Slope(r - step), ground.Slope(r), 0.004f, "a corner at " + r);
                }
                Assert.Greater(ground.Slope(Ground.Edge), 0.6f, "a bank to ride on");
            }
        }

        [Test]
        public void ABladeRidesTheBankAndComesDownAsFastAsItWas()
        {
            foreach (Place place in new[] { Place.Canyon, Place.Volcano })
            {
                var arena = Facing(6f);
                arena.Place = place;
                arena.Tops[1].At = new Vector2(-2f, 0f);
                ref var t = ref arena.Tops[0];
                t.At = new Vector2(3f, 0f); t.Vel = new Vector2(8f, 2f); // straight at where the edge is open, or nearly
                float high = 0f, turned = 0f;
                for (int i = 0; i < 120 && arena.Phase == Phase.Fight; i++)
                {
                    var before = t.At;
                    arena.Apart = 0f; // nobody is drawn to anybody
                    arena.Step(default, default);
                    high = Mathf.Max(high, Ground.Up(t.At.magnitude)); turned += Mathf.Abs(Vector2.SignedAngle(before, t.At));
                }
                Assert.AreEqual(Phase.Fight, arena.Phase);
                Assert.Greater(high, 0.35f, "up onto it");
                Assert.Greater(turned, 40f, "round on it");
                Assert.Greater(t.Vel.magnitude, 4.5f);
            }
        }

        [Test]
        public void AnAttackFromHighUpTheBankIsFaster()
        {
            float Fastest(float from)
            {
                var arena = Facing(2f);
                arena.Tops[0].At = new Vector2(-from, 0f); arena.Tops[1].At = new Vector2(4f, 0f);
                float most = 0f;
                arena.Step(new Pad(Pad.Of(Shout.Attack)), default);
                for (int i = 0; i < 120 * 2; i++) { arena.Tops[1].At = new Vector2(4f, 0f); arena.Tops[1].Vel = default; arena.Step(default, default); if (arena.Apart == 0f) break; most = Mathf.Max(most, arena.Tops[0].Vel.magnitude); }
                return most;
            }
            Assert.Greater(Fastest(7f), Fastest(2f) + 0.8f);
        }

        [Test]
        public void TheCameraKeepsBothBladesInThePicture()
        {
            var r = new System.Random(41);
            const float dt = 1f / 60f, wide = 16f / 9f;
            int frames = 0, lost = 0, hidden = 0, covered = 0;
            var seen = new System.Collections.Generic.HashSet<Shots.Shot>();
            for (int i = 0; i < 30; i++)
            {
                var arena = Fighting(7000 + i, Any(r), Any(r));
                Brain one = new Brain(arena, 0, 0.5f, i), two = new Brain(arena, 1, 0.5f, i + 99);
                var shots = new Shots();
                shots.From(new Vector3(0f, 6f, -15f), new Vector3(0f, 1.7f, 1f), 34f);
                int heard = arena.Moments.Count;
                for (int f = 0; arena.Phase == Phase.Fight; f++)
                {
                    for (int s = 0; s < 2 && arena.Phase == Phase.Fight; s++) arena.Step(one.Think(), two.Think());
                    for (; heard < arena.Moments.Count; heard++)
                    {
                        var m = arena.Moments[heard];
                        if (m.Kind == Happening.Hit) shots.Hit(Mathf.Clamp01(m.What / 14f));
                        if (m.Kind == Happening.Read && m.Who >= 0) shots.Strike();
                    }
                    if (arena.Phase != Phase.Fight) break;
                    var at = arena.Tops.Select(t => new Vector3(t.At.x, arena.Ground.Height(t.At.magnitude) + t.Up, t.At.y)).ToArray();
                    shots.Keys = new Vector2(i % 2 == 0 ? -0.30f : 0.30f, arena.Tops[i % 2].Awake ? 0.34f : 0.27f);
                    shots.Update(arena.Ground, at[0], at[1], arena.Tops.Any(t => t.Awake) ? 1f : 0f, wide, dt, arena.Hold > 0f ? 0f : 1f);
                    seen.Add(shots.Now);
                    Assert.Less(shots.Eye.z, shots.Look.z, "it stays on its side");
                    if (f < 20) continue;
                    var view = Quaternion.Inverse(Quaternion.LookRotation(shots.Look - shots.Eye, Vector3.up) * Quaternion.Euler(0f, 0f, shots.Roll));
                    float half = Mathf.Tan(shots.Lens * 0.5f * Mathf.Deg2Rad);
                    foreach (var blade in at)
                    {
                        var v = view * (blade + Vector3.up * 0.2f - shots.Eye);
                        frames++;
                        if (v.z < 1f || Mathf.Abs(v.y) > v.z * half || Mathf.Abs(v.x) > v.z * half * wide) lost++;
                        if (!Shots.Sees(arena.Ground, shots.Eye, blade)) hidden++;
                        if (v.x / (v.z * half * wide) * Mathf.Sign(shots.Keys.x) > 1f - 2f * Mathf.Abs(shots.Keys.x) && v.y / (v.z * half) < 2f * shots.Keys.y - 1f) covered++;
                    }
                }
            }
            Assert.AreEqual(3, seen.Count);
            Assert.Less(lost, frames / 100, "out of the picture");
            Assert.Less(hidden, frames / 25, "behind the rim");
            Assert.Less(covered, frames / 200, "behind the keys");
        }

        [Test]
        public void NoCardWinsTooOften()
        {
            const int n = 1200;
            var games = new int[20]; var wins = new int[20];
            foreach (var arena in Many(n, 5000, 23))
            {
                for (int p = 0; p < 2; p++)
                {
                    var x = arena.Seats[p].Build;
                    foreach (int card in new[] { (int)x.Beast, 6 + (int)x.Ring, 10 + (int)x.Tip, 14 + (int)x.Cord }) { games[card]++; if (arena.Winner == p) wins[card]++; }
                }
            }
            for (int c = 0; c < games.Length; c++) Assert.AreEqual(0.5f, wins[c] / (float)games[c], 0.11f, "card " + c);
        }

        // ---------------------------------------------------------------- shouting

        [Test]
        public void EachShoutBeatsOneOther()
        {
            void Beats(Shout right, Shout wrong, Outcome how, float later, float apart = 4f)
            {
                var (worse, reads) = Exchange(wrong, right, later, apart);
                Assert.AreEqual(1, reads.Length, right + " against " + wrong);
                Assert.AreEqual((float)how, reads[0].What);
                Assert.AreEqual(1, reads[0].Who);
                Assert.Greater(worse, 4f, right + " against " + wrong);
            }
            Beats(Shout.Counter, Shout.Attack, Outcome.Countered, 0.4f);
            Beats(Shout.Defend, Shout.Counter, Outcome.Blocked, 0.8f);
            Beats(Shout.Flee, Shout.Defend, Outcome.Slipped, 0.3f);
            Beats(Shout.Attack, Shout.Flee, Outcome.Caught, 0.1f, 2.4f);
        }

        [Test]
        public void ThereIsTimeToAnswerAnAttack()
        {
            // From close by, half a second after the shout.
            var (worse, reads) = Exchange(Shout.Attack, Shout.Counter, 0.5f, 1.6f);
            Assert.IsTrue(reads.Any(m => m.What == (float)Outcome.Countered && m.Who == 1));
            Assert.Greater(worse, 4f);
        }

        [Test]
        public void AnAttackHurtsWhoeverSaysNothing()
        {
            Assert.Less(Exchange(Shout.Attack, Shout.None, 9f).worse, -1.5f);
        }

        [Test]
        public void OneShoutAndThenABreath()
        {
            var arena = Facing(6f);
            Assert.IsTrue(arena.CanShout(0));
            arena.Step(new Pad(Pad.Of(Shout.Defend)), default);
            Assert.IsFalse(arena.CanShout(0));
            Assert.AreEqual(Shout.None, arena.Doing(0), "it takes a moment to get there");
            Run(arena, Rules.Wind + 0.05f);
            Assert.AreEqual(Shout.Defend, arena.Doing(0));
            arena.Step(new Pad(Pad.Of(Shout.Attack)), default);
            Assert.AreEqual(Shout.Defend, arena.Doing(0));
            for (int i = 0; i < 120 * 7 && !arena.CanShout(0); i++) { arena.Tops[0].Spin = arena.Tops[1].Spin = 80f; arena.Step(default, default); }
            Assert.IsTrue(arena.CanShout(0));
            Assert.AreEqual(Shout.None, arena.Doing(0));
        }

        [Test]
        public void ABetterBotReadsItsRival()
        {
            const int n = 120;
            int won = Many(n, 600, 3, 0.8f, 0.8f, 0.9f, 0.1f).Count(a => a.Winner == 0);
            Assert.Greater(won, n * 0.72f);
            Assert.Less(won, n);
        }

        [Test]
        public void TheNetSavesABladeOnce()
        {
            var arena = Fighting(2, new Build { Cord = Cord.Net }, default);
            arena.Place = Place.Canyon;
            for (int time = 0; time < 2; time++)
            {
                ref var t = ref arena.Tops[0];
                t.At = new Vector2(0f, -7.6f); t.Vel = new Vector2(0f, -14f); t.Up = 0f; t.Spin = 20f; t.Awake = true;
                int from = arena.Moments.Count;
                Run(arena, 0.25f);
                Assert.IsTrue(Since(arena, from).Any(m => m.Kind == (time == 0 ? Happening.Saved : Happening.Out)));
            }
            Assert.AreEqual(Phase.Over, arena.Phase);
            Assert.AreEqual(Ending.RingOut, arena.End);
            Assert.AreEqual(1, arena.Winner);
        }

        [Test]
        public void WhoeverIsPushedOverAnOpenEdgeIsOutAndTheWallHoldsTheOthers()
        {
            foreach (bool open in new[] { true, false })
            {
                var arena = Facing(6f);
                arena.Place = Place.Volcano;
                float turn = open ? arena.Ground.Open[0].x * Mathf.Deg2Rad : 0f;
                var way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                arena.Tops[1].At = -way * 3f;
                arena.Tops[0].At = way * 7f; arena.Tops[0].Vel = way * 13f; arena.Tops[0].Spin = 20f; arena.Tops[0].Awake = true;
                int from = arena.Moments.Count;
                Run(arena, 0.4f);
                Assert.AreEqual(open ? Phase.Over : Phase.Fight, arena.Phase);
                Assert.IsTrue(Since(arena, from).Any(m => m.Kind == (open ? Happening.Out : Happening.Wall)));
                if (!open) continue;
                Assert.AreEqual(Ending.RingOut, arena.End);
                Assert.AreEqual(1, arena.Winner);
            }
        }

        [Test]
        public void ABeastWakesOnceAtHalfTheSpinAndEverythingWaitsForIt()
        {
            var arena = Fighting(6, default, new Build { Cord = Cord.Bell });
            arena.Tops[0].Spin = arena.Tops[1].Spin = Rules.WakeEarly - 0.5f;
            arena.Step(default, default);
            Assert.IsFalse(arena.Tops[0].Awake);
            Assert.IsTrue(arena.Tops[1].Awake, "the bell wakes it earlier");
            var at = arena.Tops[0].At;
            Run(arena, Rules.WakeHold * 0.9f);
            Assert.AreEqual(at, arena.Tops[0].At);
            arena.Tops[1].Spin = 90f;
            int from = arena.Moments.Count;
            Run(arena, 1f);
            Assert.IsTrue(arena.Tops[1].Awake, "and it stays");
            Assert.IsFalse(Since(arena, from).Any(m => m.Kind == Happening.Woke && m.Who == 1));
        }

        [Test]
        public void ABeastComesWhenItIsCalledAndThenHasToRest()
        {
            var arena = Calling(Beast.Phoenix, 5f);
            Assert.IsFalse(arena.CanCall(0));
            Run(arena, Rules.Every[0] * 0.5f);
            Assert.IsFalse(arena.CanCall(0));
            Assert.AreEqual(0.5f, arena.Charge(0), 0.15f);
        }

        [Test]
        public void ThereIsTimeToDigInBeforeABeastAndThatHelps()
        {
            foreach (var beast in new[] { Beast.Phoenix, Beast.Mammoth, Beast.Octopus })
            {
                float Lost(Pad then)
                {
                    var arena = Calling(beast, 3.2f, then);
                    float before = arena.Tops[1].Spin;
                    Run(arena, 1f);
                    return before - arena.Tops[1].Spin;
                }
                float open = Lost(default), braced = Lost(new Pad(Pad.Of(Shout.Defend)));
                Assert.Less(braced, open * 0.6f, beast.ToString());
            }
        }

        [Test]
        public void ThePhoenixBlowsThemAway()
        {
            var arena = Calling(Beast.Phoenix);
            float Away() => Vector2.Dot(arena.Tops[1].Vel, (arena.Tops[1].At - arena.Tops[0].At).normalized);
            float before = Away();
            Run(arena, Rules.GustTime * 0.5f);
            Assert.Greater(Away(), before + 3f);
        }

        [Test]
        public void TheWyvernThrowsItsBladeAtThem()
        {
            var arena = Calling(Beast.Wyvern, 5f);
            Run(arena, 0.08f);
            Assert.IsTrue(arena.Diving(0));
            Assert.Greater(arena.Tops[0].Vel.x, 8f);
        }

        [Test]
        public void TheTortoiseHardlyFeelsAHitInsideItsShell()
        {
            var arena = Calling(Beast.Tortoise, 3f);
            Assert.IsTrue(arena.Shelled(0));
            float mine = arena.Tops[0].Spin, theirs = arena.Tops[1].Spin;
            arena.Tops[0].Vel = default;
            arena.Tops[1].At = arena.Tops[0].At + Vector2.right * 1.4f; arena.Tops[1].Vel = Vector2.left * 6f;
            Run(arena, 0.15f);
            Assert.Greater(theirs - arena.Tops[1].Spin, 2f);
            Assert.Less(mine - arena.Tops[0].Spin, 1.6f);
        }

        [Test]
        public void TheStagGivesSpinBack()
        {
            var arena = Calling(Beast.Stag, 5f);
            Assert.Greater(arena.Tops[0].Spin, 49f + Rules.SecondWind * 0.8f);
        }

        [Test]
        public void TheMammothsRingRunsOutAndThrowsThemUp()
        {
            var arena = Calling(Beast.Mammoth, 5f);
            int from = arena.Moments.Count;
            Run(arena, 0.1f);
            Assert.IsFalse(Since(arena, from).Any(m => m.Kind == Happening.Reached), "it takes a while to get there");
            Run(arena, 0.5f);
            Assert.AreEqual(1, Since(arena, from).Count(m => m.Kind == Happening.Reached && m.Who == 1));
        }

        [Test]
        public void TheOctopusDrinksTheirSpin()
        {
            var arena = Calling(Beast.Octopus, 3f);
            float mine = arena.Tops[0].Spin, theirs = arena.Tops[1].Spin;
            Run(arena, 0.25f);
            Assert.Greater(arena.Tops[0].Spin, mine);
            Assert.Less(arena.Tops[1].Spin, theirs);
            Assert.Less(arena.Tops[1].Vel.x, 0f);
        }

        // ---------------------------------------------------------------- the bot and online play

        [Test]
        public void TheBotChoosesAndPullsAndABetterOnePullsBetter()
        {
            float Average(float skill)
            {
                float sum = 0f;
                for (int seed = 1; seed <= 60; seed++)
                {
                    var arena = new Arena(seed);
                    var bot = new Brain(arena, 1, skill, seed);
                    for (float t = 0f; t < 80f && arena.Phase < Phase.Fly; t += Rules.Dt) arena.Step(default, bot.Think());
                    Assert.AreEqual(Phase.Fly, arena.Phase);
                    sum += arena.Seats[1].Power;
                }
                return sum / 60f;
            }
            float easy = Average(0f), hard = Average(1f);
            Assert.Greater(easy, 0.45f);
            Assert.Greater(hard, easy + 0.15f);
        }

        [Test]
        public void TheSameStartIsTheSameFight()
        {
            var r = new System.Random(2);
            Build a = Any(r), b = Any(r);
            Arena one = Fighting(77, a, b), two = Fighting(77, a, b);
            Run(one, 12f); Run(two, 12f);
            Assert.AreEqual(one.Tops[0].At, two.Tops[0].At);
            Assert.AreEqual(one.Tops[1].Spin, two.Tops[1].Spin);
        }

        [Test]
        public void EverythingGoesOverTheLine()
        {
            var r = new System.Random(8);
            var tape = new Foresight.Tape();
            for (int i = 0; i < 12; i++)
            {
                var arena = Fighting(50 + i, Any(r), Any(r));
                Brain one = new Brain(arena, 0, 0.5f, i), two = new Brain(arena, 1, 0.5f, i + 9);
                for (int k = 0; k < 120 * (3 + 4 * i) && arena.Phase == Phase.Fight; k++) arena.Step(one.Think(), two.Think());
                var copy = new Arena(arena.Seed);
                arena.Sync(tape.Start(true));
                copy.Sync(tape.Start(false));
                Run(arena, 3f); Run(copy, 3f);
                Assert.AreEqual(arena.Tops[0].At, copy.Tops[0].At);
                Assert.AreEqual(arena.Tops[1].Spin, copy.Tops[1].Spin);
                Assert.AreEqual(arena.Tops[1].Said, copy.Tops[1].Said);
                Assert.AreEqual(arena.Phase, copy.Phase);
                Assert.AreEqual(arena.Moments.Count, copy.Moments.Count);
            }
        }

        /// <summary>A whole game over a slow line: each way takes so long. The joiner pulls, shouts and calls by what they see.</summary>
        [Test]
        public void AJoinerWithASlowLinePullsAndShoutsOnTheirOwnScreen()
        {
            const float frame = 1f / 60f, late = 0.09f;
            var host = Chosen(31, new Build { Beast = Beast.Phoenix }, new Build { Beast = Beast.Octopus });
            var line = new Foresight.Hands(host.Seed, Pad.Taps);
            var follower = new RipFollower();
            var down = new System.Collections.Generic.Queue<(float at, float[] what)>();
            var up = new System.Collections.Generic.Queue<(float at, float[] what)>();
            var rival = new Brain(host, 0, 0.5f, 4);
            int shown = 0, pulls = 0, won = 0, shouts = 0, given = 0, calls = 0, called = 0;
            bool pressed = false;
            int early = 0;
            float worth = 0f, over = 0f, off = 0f;
            for (int i = 0; i < 60 * 140 && over < 1f; i++)
            {
                float now = i * frame;
                while (up.Count > 0 && up.Peek().at <= now) line.Hear(up.Dequeue().what, host.Tick);
                for (int s = 0; s < 2; s++) host.Step(rival.Think(), Pad.Unpack(line.For(host.Tick + 1, new Pad(host.Seats[1].Held, host.Seats[1].Point).Pack())));
                if (host.Phase == Phase.Over) over += frame;
                if (now < 2f) early = line.Late; // until they have heard of each other
                if (i % 2 == 0) down.Enqueue((now + late, (float[])line.Write(host, 1f, 0f, 2).Clone()));

                while (down.Count > 0 && down.Peek().at <= now) follower.Receive(down.Dequeue().what);
                var pad = new Pad();
                var own = follower.Sim;
                if (own != null && !pressed && own.Phase == Phase.Pull && own.Age > Rules.PullLead + Rules.Swings[0] + Rules.Swings[1] * 0.5f)
                {
                    pressed = true;
                    pad.Buttons = Pad.Act;
                    worth = Arena.Worth(own.Age + Rules.Dt, own.Specs[1].Gold, out _);
                }
                if (own != null && own.Phase == Phase.Fight && i % 8 == 0)
                {
                    if (own.CanShout(1)) { pad.Buttons = Pad.Of((Shout)(1 + given % 4)); given++; }
                    else if (own.CanCall(1) && !own.Called(0)) { pad.Buttons = Pad.Act; called++; }
                }
                follower.Run(frame, pad.Pack());
                if (follower.Ready) up.Enqueue((now + late, follower.Send()));
                for (; shown < follower.EventCount; shown++)
                {
                    var m = follower.Events[shown % follower.Events.Length];
                    if (m.Kind == Happening.Won) won++;
                    if (m.Kind == Happening.Pulled && m.Who == 1) pulls++;
                    if (m.Kind == Happening.Shouted && m.Who == 1) shouts++;
                    if (m.Kind == Happening.Called && m.Who == 1) calls++;
                }
                if (follower.Ready && follower.Sim.Phase == Phase.Fight) off = Mathf.Max(off, follower.Lead * Rules.Dt);
            }
            Assert.AreEqual(worth, host.Seats[1].Power, 0.02f, "judged by the needle they saw");
            Assert.AreEqual(1, pulls, "one pull, one sound");
            Assert.AreEqual(1, won);
            Assert.AreEqual(host.Winner, follower.Sim.Winner);
            Assert.Greater(given, 3);
            Assert.AreEqual(given, shouts, 1f, "every shout is heard once");
            Assert.AreEqual(called, calls, 1f);
            Assert.Less(line.Late - early, 12, "what they press gets there in time");
            Assert.Less(off, 0.45f);
        }
    }
}
