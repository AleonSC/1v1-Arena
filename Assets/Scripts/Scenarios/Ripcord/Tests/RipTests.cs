using System.Linq;
using NUnit.Framework;
using Rip.Sim;
using UnityEngine;

namespace Rip.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class RipTests
    {
        static readonly Pad Press = new Pad { Act = true };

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
            arena.Step(new Pad { Pulled = powerA }, new Pad { Pulled = powerB });
            Until(arena, Phase.Fight);
            return arena;
        }

        static int Win(int seed, Build a, Build b, float powerA = 0.8f, float powerB = 0.8f)
        {
            var arena = Fighting(seed, a, b, powerA, powerB);
            Until(arena, Phase.Over);
            return arena.Winner;
        }

        static Build Any(System.Random r) => new Build { Beast = (Beast)r.Next(Rules.Beasts), Ring = (Ring)r.Next(Rules.Rings), Tip = (Tip)r.Next(Rules.Tips), Cord = (Cord)r.Next(Rules.Cords) };

        /// <summary>Two blades at rest, this far apart, player 1's with its beast up and about to use its power.</summary>
        static Arena Awake(Beast beast, float apart = 2f, Beast other = Beast.Stag)
        {
            var arena = Fighting(5, new Build { Beast = beast, Ring = Ring.Rubber }, new Build { Beast = other, Ring = Ring.Rubber });
            for (int p = 0; p < 2; p++)
            {
                ref var t = ref arena.Tops[p];
                t.At = new Vector2((p == 0 ? -0.5f : 0.5f) * apart, 0f); t.Vel = default; t.Up = t.UpVel = 0f; t.Lean = Vector2.right * 0.03f;
                t.Spin = 80f;
            }
            arena.Tops[0].Spin = 49f;
            arena.Step(default, default);
            Assert.IsTrue(arena.Tops[0].Awake);
            Assert.IsFalse(arena.Tops[1].Awake);
            arena.Moments.Clear();
            return arena;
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
            arena.Step(new Pad { Move = -1 }, new Pad { Point = 5 });
            Assert.AreEqual(Rules.Beasts - 1, arena.Seats[0].Card);
            Assert.AreEqual(Beast.Octopus, arena.Seats[0].Build.Beast);
            Assert.AreEqual(Beast.Mammoth, arena.Seats[1].Build.Beast);
            arena.Step(Press, default);
            Assert.AreEqual(1, arena.Seats[0].Row);
            Assert.AreEqual(Beast.Octopus, arena.Seats[0].Build.Beast);
            arena.Step(new Pad { Move = 1 }, default);
            Assert.AreEqual((Ring)arena.Offer(1, 1), arena.Seats[0].Build.Ring);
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
            var r = new System.Random(5);
            int won = Enumerable.Range(1, 300).Count(i => Win(i, Any(r), Any(r), 1f, 0.7f) == 0);
            Assert.Greater(won, 190);
            Assert.Less(won, 270, "there has to be some luck in it");
        }

        // ---------------------------------------------------------------- fighting

        [Test]
        public void EveryFightEndsAndNeitherSideIsTheBetterOne()
        {
            var r = new System.Random(11);
            int first = 0, rings = 0;
            const int n = 500;
            for (int i = 0; i < n; i++)
            {
                var arena = Fighting(1000 + i, Any(r), Any(r));
                Until(arena, Phase.Over, Rules.FightSeconds + 5f);
                Assert.GreaterOrEqual(arena.Winner, 0);
                if (arena.Winner == 0) first++;
                if (arena.End == Ending.RingOut) rings++;
                var t = arena.Tops[arena.Winner];
                Assert.IsFalse(t.Out);
                Assert.Greater(t.Spin, 0f);
                Assert.Less(t.At.magnitude, Dish.Wall);
            }
            Assert.AreEqual(n / 2, first, n * 0.08f);
            Assert.Greater(rings, n / 50);
            Assert.Less(rings, n / 3);
        }

        [Test]
        public void TheyGoStraightForEachOtherAndNobodyIsOutBeforeItHasBegun()
        {
            var r = new System.Random(31);
            const int n = 300;
            int hits = 0, early = 0;
            for (int i = 0; i < n; i++)
            {
                var arena = Fighting(9000 + i, Any(r), Any(r));
                arena.Moments.Clear();
                Run(arena, 1.5f);
                Assert.IsTrue(arena.Moments.Any(m => m.Kind == Happening.Hit), "nothing happened in fight " + i);
                Run(arena, 3.5f);
                hits += arena.Moments.Count(m => m.Kind == Happening.Hit);
                if (arena.Phase == Phase.Over) early++;
            }
            Assert.Greater(hits, n * 5);
            Assert.Less(early, n / 25);
        }

        [Test]
        public void TheCameraKeepsBothBladesInThePicture()
        {
            var r = new System.Random(41);
            const float dt = 1f / 60f;
            int frames = 0, lost = 0, hidden = 0;
            var seen = new System.Collections.Generic.HashSet<Shots.Shot>();
            for (int i = 0; i < 40; i++)
            {
                var arena = Fighting(7000 + i, Any(r), Any(r));
                var shots = new Shots();
                shots.From(new Vector3(0f, 3.3f, -6.4f), new Vector3(0f, 0.7f, 0f), 56f);
                arena.Moments.Clear();
                for (int f = 0; arena.Phase == Phase.Fight; f++)
                {
                    for (int s = 0; s < 4 && arena.Phase == Phase.Fight; s++) arena.Step(default, default);
                    foreach (var m in arena.Moments) if (m.Kind == Happening.Hit) shots.Hit(Mathf.Clamp01(m.What / 11f), arena.Eager > 0f);
                    arena.Moments.Clear();
                    if (arena.Phase != Phase.Fight) break;
                    var at = arena.Tops.Select(t => new Vector3(t.At.x, Dish.Height(t.At.magnitude) + t.Up, t.At.y)).ToArray();
                    shots.Update(at[0], at[1], arena.Tops.Any(t => t.Awake) ? 1f : 0f, arena.Eager > 0f, 1f, dt);
                    seen.Add(shots.Now);
                    Assert.Less(shots.Eye.z, shots.Look.z, "it stays on its side");
                    if (f < 20) continue;
                    var view = Quaternion.Inverse(Quaternion.LookRotation(shots.Look - shots.Eye, Vector3.up) * Quaternion.Euler(0f, 0f, shots.Roll));
                    float half = Mathf.Tan(shots.Lens * 0.5f * Mathf.Deg2Rad);
                    foreach (var blade in at)
                    {
                        var v = view * (blade + Vector3.up * 0.2f - shots.Eye);
                        frames++;
                        if (v.z < 1f || Mathf.Abs(v.y) > v.z * half || Mathf.Abs(v.x) > v.z * half * 1.6f) lost++;
                        if (!Shots.Sees(shots.Eye, blade)) hidden++;
                    }
                }
            }
            Assert.AreEqual(4, seen.Count);
            Assert.Less(lost, frames / 200, "out of the picture");
            Assert.Less(hidden, frames / 25, "behind the wall");
        }

        [Test]
        public void NoCardWinsTooOften()
        {
            var r = new System.Random(23);
            const int n = 1200;
            var games = new int[20]; var wins = new int[20];
            for (int i = 0; i < n; i++)
            {
                Build a = Any(r), b = Any(r);
                int winner = Win(5000 + i, a, b);
                for (int p = 0; p < 2; p++)
                {
                    var x = p == 0 ? a : b;
                    foreach (int card in new[] { (int)x.Beast, 6 + (int)x.Ring, 10 + (int)x.Tip, 14 + (int)x.Cord }) { games[card]++; if (winner == p) wins[card]++; }
                }
            }
            for (int c = 0; c < games.Length; c++) Assert.AreEqual(0.5f, wins[c] / (float)games[c], 0.11f, "card " + c);
        }

        [Test]
        public void TheNetSavesABladeOnce()
        {
            var arena = Fighting(2, new Build { Cord = Cord.Net }, default);
            arena.Age = Rules.Opening; // before that nobody flies out so easily
            for (int time = 0; time < 2; time++)
            {
                ref var t = ref arena.Tops[0];
                t.At = new Vector2(0f, 3.9f); t.Vel = new Vector2(0f, 9f); t.Up = 0f;
                arena.Moments.Clear();
                Run(arena, 0.2f);
                Assert.IsTrue(arena.Moments.Any(m => m.Kind == (time == 0 ? Happening.Saved : Happening.Out)));
            }
            Assert.AreEqual(Phase.Over, arena.Phase);
            Assert.AreEqual(Ending.RingOut, arena.End);
            Assert.AreEqual(1, arena.Winner);
        }

        [Test]
        public void ABeastWakesOnceAtHalfTheSpinAndEverythingWaitsForIt()
        {
            var arena = Fighting(6, default, new Build { Cord = Cord.Bell });
            arena.Tops[0].Spin = arena.Tops[1].Spin = 59f;
            arena.Step(default, default);
            Assert.IsFalse(arena.Tops[0].Awake);
            Assert.IsTrue(arena.Tops[1].Awake, "the bell wakes it earlier");
            var at = arena.Tops[0].At;
            Run(arena, Rules.WakeHold * 0.9f);
            Assert.AreEqual(at, arena.Tops[0].At);
            arena.Tops[1].Spin = 90f;
            arena.Moments.Clear();
            Run(arena, 1f);
            Assert.IsTrue(arena.Tops[1].Awake, "and it stays");
            Assert.IsFalse(arena.Moments.Any(m => m.Kind == Happening.Woke && m.Who == 1));
        }

        [Test]
        public void ThePhoenixBlowsThemAway()
        {
            var arena = Awake(Beast.Phoenix);
            float Away() => Vector2.Dot(arena.Tops[1].Vel, (arena.Tops[1].At - arena.Tops[0].At).normalized);
            Run(arena, Rules.WakeHold + Rules.FirstPower);
            float before = Away();
            Run(arena, Rules.GustTime * 0.5f);
            Assert.Greater(Away(), before + 3f);
        }

        [Test]
        public void TheWyvernThrowsItsBladeAtThem()
        {
            var arena = Awake(Beast.Wyvern, 4f);
            Run(arena, Rules.WakeHold + Rules.FirstPower + 0.05f);
            Assert.IsTrue(arena.Diving(0));
            Assert.Greater(arena.Tops[0].Vel.x, 6f);
        }

        [Test]
        public void TheTortoiseHardlyFeelsAHitInsideItsShell()
        {
            var arena = Awake(Beast.Tortoise, 3f);
            Run(arena, Rules.WakeHold + Rules.FirstPower + 0.05f);
            Assert.IsTrue(arena.Shelled(0));
            float mine = arena.Tops[0].Spin, theirs = arena.Tops[1].Spin;
            arena.Tops[0].Vel = default;
            arena.Tops[1].At = arena.Tops[0].At + Vector2.right * 1.3f; arena.Tops[1].Vel = Vector2.left * 6f;
            Run(arena, 0.15f);
            Assert.Greater(theirs - arena.Tops[1].Spin, 2f);
            Assert.Less(mine - arena.Tops[0].Spin, 1.6f);
        }

        [Test]
        public void TheStagGivesSpinBack()
        {
            var arena = Awake(Beast.Stag, 5f);
            Run(arena, Rules.WakeHold + Rules.FirstPower - 0.05f);
            float before = arena.Tops[0].Spin;
            Run(arena, 0.1f);
            Assert.Greater(arena.Tops[0].Spin, before + Rules.SecondWind * 0.8f);
        }

        [Test]
        public void TheMammothsRingRunsOutAndThrowsThemUp()
        {
            var arena = Awake(Beast.Mammoth, 3f);
            Run(arena, Rules.WakeHold + Rules.FirstPower + 0.1f);
            Assert.IsFalse(arena.Moments.Any(m => m.Kind == Happening.Reached), "it takes a while to get there");
            Run(arena, 0.35f);
            Assert.AreEqual(1, arena.Moments.Count(m => m.Kind == Happening.Reached && m.Who == 1));
        }

        [Test]
        public void TheOctopusDrinksTheirSpin()
        {
            var arena = Awake(Beast.Octopus, 3f);
            Run(arena, Rules.WakeHold + Rules.FirstPower);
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
        public void AJoinersClickTakesTheCardOnceAndOnlyInItsOwnRow()
        {
            var host = new Arena(9);
            var follower = new Follower();
            var tape = new Tape();
            var seen = Vector2.zero;
            void Exchange()
            {
                follower.Receive(Follower.Write(host, tape, true, true));
                follower.Run(0f);
                host.Step(default, Follower.Hand(follower.Send(), host, ref seen));
            }
            Exchange();
            follower.Point(3, false); Exchange();
            Assert.AreEqual(2, host.Seats[1].Card);
            Assert.AreEqual(0, host.Seats[1].Row);
            follower.Point(5, true); Exchange(); Exchange(); Exchange();
            Assert.AreEqual(1, host.Seats[1].Row, "one click, one card");
            Assert.AreEqual(Beast.Mammoth, host.Seats[1].Build.Beast);
            Assert.AreEqual(0, host.Seats[1].Card, "the mouse is still where the last row's card was");
        }

        [Test]
        public void AJoinerWithASlowLineSeesTheSameFightAndPullsOnTheirOwnScreen()
        {
            const int late = 24; // steps, each way
            var host = Chosen(31, new Build { Beast = Beast.Phoenix }, new Build { Beast = Beast.Octopus });
            host.Remote = true;
            var follower = new Follower();
            var tape = new Tape();
            var down = new System.Collections.Generic.Queue<float[]>();
            var up = new System.Collections.Generic.Queue<float[]>();
            int woke = 0, won = 0, pulls = 0;
            bool pressed = false;
            float worth = 0f;
            var seen = Vector2.zero;
            for (int i = 0; i < 240 * 110 && won == 0; i++)
            {
                var hand = up.Count >= late / 8 ? Follower.Hand(up.Dequeue(), host, ref seen) : default;
                host.Step(host.Age > Rules.PullLead + 0.4f ? Press : default, hand);
                if (i % 8 == 0) down.Enqueue((float[])Follower.Write(host, tape, true, true).Clone());
                if (down.Count > late / 8) follower.Receive(down.Dequeue());
                follower.Run(Rules.Dt);
                if (i % 8 == 0 && follower.Ready) up.Enqueue(follower.Send());
                var own = follower.Arena;
                if (!pressed && own.Phase == Phase.Pull && own.Age > Rules.PullLead + Rules.Swings[0] + Rules.Swings[1] * 0.5f)
                {
                    pressed = true;
                    follower.Pull();
                    worth = own.Seats[1].Power;
                    Assert.IsTrue(own.Seats[1].Clean);
                }
                foreach (var m in follower.Happened)
                {
                    if (m.Kind == Happening.Woke) woke++;
                    if (m.Kind == Happening.Won) won++;
                    if (m.Kind == Happening.Pulled && m.Who == 1) pulls++;
                }
                follower.Happened.Clear();
            }
            Assert.AreEqual(Rules.Tight[1], worth, 1e-3f);
            Assert.AreEqual(worth, host.Seats[1].Power, 1e-3f);
            Assert.AreEqual(1, pulls, "one pull, one sound");
            Assert.AreEqual(1, won);
            Assert.AreEqual(host.Winner, follower.Arena.Winner);
            Assert.AreEqual(host.Tops.Count(t => t.Awake), woke);
        }
    }
}
