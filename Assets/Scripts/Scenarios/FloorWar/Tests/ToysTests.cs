using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Toys.Sim;
using UnityEngine;

namespace Toys.Tests
{
    /// <summary>The rules of Floor War, without a scene. See README "Tests".</summary>
    public class ToysTests
    {
        static void Run(War war, float seconds) { for (int n = Mathf.RoundToInt(seconds * 60f); n > 0; n--) war.Step(); }
        static bool Told(War war, Happening what) => war.Moments.Take(Mathf.Min(war.MomentCount, War.Kept)).Any(m => m.Kind == what);
        static IEnumerable<Man> Of(War war, int side, int squad) => Enumerable.Range(0, Rules.Men).Select(n => war.Men[War.Index(side, squad, n)]);

        /// <summary>Nobody but these squads, and nobody comes to visit.</summary>
        static War Quiet(params (int side, int squad)[] stay)
        {
            var war = new War(5);
            war.Hush();
            foreach (var m in war.Men) if (!stay.Contains((m.Side, m.Squad))) m.Act = Act.Gone;
            return war;
        }

        static void Put(War war, int side, int squad, Vector2 at)
        {
            foreach (var m in Of(war, side, squad)) m.At = at + Field.Way(m.N * 72f) * 0.06f;
            war.Do(side, Order.Go(squad, at));
        }

        // ---------------------------------------------------------------- the battlefield

        [Test]
        public void TheFieldIsTheSameForBoth()
        {
            foreach (var c in Field.Things)
                Assert.IsTrue(Field.Things.Any(o => o.What == c.What && (o.At - Field.Mirror(c.At)).magnitude < 0.001f && Mathf.Abs(Mathf.DeltaAngle(o.Turn, -c.Turn)) < 0.01f && o.Half == c.Half), $"{c.What} at {c.At}");
            Assert.AreEqual(Field.Mirror(Field.Gate(0)), Field.Gate(1));
            foreach (var s in Field.Spots) Assert.AreEqual(Field.Mid, s.x, 0.0001f);
        }

        [Test]
        public void SpotsAndGatesAreClear()
        {
            foreach (var s in Field.Spots) Assert.IsTrue(Paths.Free(s, 0), $"{s}");
            for (int side = 0; side < 2; side++) for (int k = -1; k <= 1; k++) Assert.IsTrue(Paths.Free(Field.Gate(side) + new Vector2(0f, k * 0.34f), 0));
        }

        [Test]
        public void TheVacuumCleanerDrivesIntoNothing([Values(false, true)] bool rightFirst)
        {
            for (float far = 0f; far < War.RouteLength(rightFirst); far += 0.02f)
            {
                var at = War.VacuumAt(rightFirst, far, out float yaw);
                foreach (var c in Field.Things)
                    foreach (float x in new[] { -1f, 0f, 1f })
                        foreach (float y in new[] { -1f, 0f, 1f })
                            Assert.Greater(Field.Off(c, at + Field.Turned(new Vector2(x * Rules.VacuumWide, y * Rules.VacuumDeep), yaw), out _), 0f, $"{c.What} at {c.At}, {far:F2} m on");
            }
        }

        [Test]
        public void EveryWayLeadsRoundEverything([Values(1, 2, 3)] int seed)
        {
            var dice = new System.Random(seed);
            var paths = new Paths();
            var way = new List<Vector2>();
            Vector2 Any() => Paths.Settle(new Vector2(Mathf.Lerp(Field.Left, Field.Right, (float)dice.NextDouble()), Mathf.Lerp(Field.Near, Field.Far, (float)dice.NextDouble())), 0);
            for (int go = 0; go < 200; go++)
            {
                Vector2 a = Any(), b = Any(), at = a;
                paths.Find(a, b, way);
                Assert.AreEqual(b, way[way.Count - 1]);
                foreach (var next in way)
                {
                    for (float t = 0f; t <= 1f; t += 0.05f)
                        foreach (var c in Field.Things) Assert.Greater(Field.Off(c, Vector2.Lerp(at, next, t), out _), -0.02f, $"{a} to {b} through {c.What}");
                    at = next;
                }
            }
        }

        // ---------------------------------------------------------------- orders

        [Test]
        public void ASquadGoesWhereItsSent([Values(0, 1)] int side, [Values(0, 1, 2)] int squad, [Values(0, 1, 2)] int spot)
        {
            var war = Quiet((side, squad));
            Assert.AreEqual(Answer.Done, war.Do(side, Order.Go(squad, Field.Spots[spot])));
            Run(war, 16f);
            foreach (var m in Of(war, side, squad))
            {
                Assert.Less((m.At - Field.Spots[spot]).magnitude, 0.42f, $"{m.N} of {m.Kind}");
                foreach (var o in Of(war, side, squad)) if (o != m) Assert.Greater((o.At - m.At).magnitude, 0.045f, "they stand in each other");
                foreach (var c in Field.Things) Assert.Greater(Field.Off(c, m.At, out _), 0f);
            }
        }

        [Test]
        public void TheyTakeCoverFromWhoeverIsThere()
        {
            var war = Quiet((0, 0), (1, 0));
            Put(war, 1, 0, Field.Spots[2] + new Vector2(0.9f, 0f));
            var blocks = Field.Things.First(c => c.What == Prop.Blocks && c.At.x < Field.Mid && c.At.y < -1.5f);
            Put(war, 0, 0, blocks.At + new Vector2(-0.1f, 0f));
            Run(war, 1.5f);
            Assert.GreaterOrEqual(Of(war, 0, 0).Count(m => m.Here && war.Covered(m.At, Field.Spots[2] + new Vector2(0.9f, 0f)) >= 0), 3);
        }

        [Test]
        public void FrozenMenDontMoveOrShoot()
        {
            var war = Quiet((0, 0), (1, 0));
            war.Do(0, Order.Go(0, Field.Spots[1]));
            Run(war, 1f);
            war.Do(0, Order.Freeze(true));
            var before = Of(war, 0, 0).Select(m => m.At).ToArray();
            Run(war, 2f);
            CollectionAssert.AreEqual(before, Of(war, 0, 0).Select(m => m.At).ToArray());
            Assert.AreEqual(Answer.NotNow, war.Do(0, Order.Special(0, war.Middle(0, 0))));
            // Orders still count, for when it's over.
            Assert.AreEqual(Answer.Done, war.Do(0, Order.Go(0, Field.Spots[2])));
            war.Do(0, Order.Freeze(false));
            Run(war, 1f);
            Assert.Greater((war.Men[0].At - before[0]).magnitude, 0.1f);
        }

        // ---------------------------------------------------------------- shooting

        [Test]
        public void CoverHelps()
        {
            var blocks = Field.Things.First(c => c.What == Prop.Blocks && c.At.x < Field.Mid && c.At.y < -1.5f);
            float Lost(bool safe)
            {
                float sum = 0f;
                for (int seed = 1; seed <= 12; seed++)
                {
                    var war = new War(seed);
                    war.Hush();
                    foreach (var m in war.Men) if (m.Squad != 0) m.Act = Act.Gone;
                    foreach (var m in Of(war, 0, 0)) { m.At = m.Slot = safe ? blocks.At + new Vector2(-0.06f, (m.N - 2) * 0.055f) : new Vector2(-0.95f, 0f + m.N * 0.06f); m.Way.Clear(); }
                    foreach (var m in Of(war, 1, 0)) { m.At = m.Slot = safe ? blocks.At + new Vector2(0.55f, (m.N - 2) * 0.055f) : new Vector2(-0.34f, 0f + m.N * 0.06f); m.Way.Clear(); }
                    Run(war, 4f);
                    sum += Of(war, 0, 0).Sum(m => m.Here ? Rules.Health - m.Health : Rules.Health);
                }
                return sum;
            }
            Assert.Less(Lost(true), Lost(false) * 0.65f);
        }

        [Test]
        public void NobodyShootsThroughSomethingTall()
        {
            var video = Field.Things.First(c => c.What == Prop.Video);
            Vector2 off = Field.Turned(new Vector2(0f, 0.2f), video.Turn);
            Assert.IsFalse(War.Sight(video.At + off, video.At - off));
            Assert.IsTrue(War.Sight(new Vector2(-1f, -0.6f), new Vector2(0.8f, -0.6f)));
        }

        [Test]
        public void RocketsBreakBlocks()
        {
            var war = Quiet((0, 1));
            int thing = System.Array.FindIndex(Field.Things, c => c.What == Prop.Blocks && c.At.x > Field.Mid);
            Put(war, 0, 1, Field.Things[thing].At + new Vector2(-0.6f, 0f));
            Run(war, 1f);
            for (int go = 0; go < 2; go++)
            {
                war.Sides[0].Squads[1].Wait = 0f;
                Assert.AreEqual(Answer.Done, war.Do(0, Order.Special(1, Field.Things[thing].At)));
                Run(war, 1.5f);
            }
            Assert.AreNotEqual(0, war.Broken >> thing & 1);
            Assert.IsTrue(Told(war, Happening.Smashed));
            Assert.IsTrue(Paths.Free(Field.Things[thing].At, war.Broken));
        }

        [Test]
        public void CrawlersAreHardToSee()
        {
            var war = Quiet((0, 2), (1, 0));
            Put(war, 0, 2, new Vector2(-1.0f, 0.2f));
            Put(war, 1, 0, new Vector2(0.75f, 0.2f));
            Run(war, 1f);
            Assert.IsTrue(Of(war, 0, 2).All(m => !m.Seen), "too far to see");
            foreach (var m in Of(war, 1, 0)) { m.At = new Vector2(-0.7f, 0.2f + m.N * 0.06f); m.Way.Clear(); }
            war.Do(0, Order.Freeze(true)); war.Do(1, Order.Freeze(true));
            Run(war, 0.1f);
            Assert.IsTrue(Of(war, 0, 2).Any(m => m.Seen), "right in front of them");
        }

        [Test]
        public void AShotGivesCrawlersAway()
        {
            var war = Quiet((0, 2), (1, 0));
            Put(war, 0, 2, new Vector2(-0.95f, 0.1f));
            Put(war, 1, 0, new Vector2(-0.1f, 0.1f));
            for (int n = 0; n < 240 && !Of(war, 0, 2).Any(m => m.Seen); n++) war.Step();
            Assert.IsTrue(Of(war, 0, 2).Any(m => m.Seen));
            Assert.IsTrue(Of(war, 1, 0).Any(m => Rules.Health - m.Health >= Rules.Ambush), "the first shot from hiding counts");
        }

        // ---------------------------------------------------------------- specials

        [Test]
        public void GrenadesHaveALimitAndNeedTime()
        {
            var war = Quiet((0, 0), (1, 1));
            Put(war, 1, 1, new Vector2(-0.6f, -0.6f));
            Put(war, 0, 0, new Vector2(-1.2f, -0.6f));
            war.Do(1, Order.Freeze(true));
            Assert.AreEqual(Answer.TooFar, war.Do(0, Order.Special(0, new Vector2(1f, -0.6f))));
            Assert.AreEqual(Answer.Done, war.Do(0, Order.Special(0, new Vector2(-0.6f, -0.6f))));
            Assert.AreEqual(Answer.NotReady, war.Do(0, Order.Special(0, new Vector2(-0.6f, -0.6f))));
            Run(war, 1.5f);
            Assert.LessOrEqual(war.Alive(1, 1), 3);
            Run(war, Rules.Recharge[0]);
            Assert.AreEqual(0f, war.Sides[0].Squads[0].Wait);
        }

        [Test]
        public void MinesGoOffAndTheMinesweeperFindsThem([Values(false, true)] bool sweeper)
        {
            var war = Quiet((0, 2), (1, 0));
            var at = new Vector2(0.35f, 0.15f);
            Put(war, 0, 2, at);
            Assert.AreEqual(Answer.Done, war.Do(0, Order.Special(2, at)));
            foreach (var m in Of(war, 0, 2)) m.Act = Act.Gone;
            foreach (var m in Of(war, 1, 0)) if (m.Sweeps != sweeper) m.Act = Act.Gone;
            foreach (var m in Of(war, 1, 0)) m.At = new Vector2(1.0f, 0.15f);
            Run(war, Rules.MineArm + 0.1f);
            war.Do(1, Order.Go(0, new Vector2(-0.4f, 0.15f)));
            foreach (var m in Of(war, 1, 0)) if (m.Here) { m.Way.Clear(); m.Way.Add(new Vector2(-0.4f, 0.15f)); }
            Run(war, 5f);
            Assert.AreEqual(sweeper, Told(war, Happening.MineFound));
            Assert.AreEqual(!sweeper, Told(war, Happening.Boom));
            Assert.IsTrue(war.Laid.All(m => !m.Here));
            Assert.AreEqual(sweeper, war.Alive(1, 0) == 1);
        }

        [Test]
        public void ASideHasOnlySoManyMines()
        {
            var war = Quiet((0, 2));
            for (int n = 0; n < Rules.MostMines; n++) { war.Sides[0].Squads[2].Wait = 0f; Assert.AreEqual(Answer.Done, war.Do(0, Order.Special(2, Vector2.zero))); }
            war.Sides[0].Squads[2].Wait = 0f;
            Assert.AreEqual(Answer.TooMany, war.Do(0, Order.Special(2, Vector2.zero)));
        }

        // ---------------------------------------------------------------- the spots

        [Test]
        public void HoldingTwoSpotsWins()
        {
            var war = Quiet((0, 0), (0, 1));
            foreach (var m in war.Men) if (m.Side == 1 && m.Squad == 0) m.Appear(new Vector2(1.6f, 0.7f), 0f);
            war.Do(1, Order.Freeze(true));
            war.Do(0, Order.Go(0, Field.Spots[0]));
            Run(war, 14f);
            Assert.AreEqual(0, war.Owner[0]);
            Assert.AreEqual(0f, war.Sides[0].Points, "one isn't enough");
            war.Do(0, Order.Go(1, Field.Spots[2]));
            Run(war, 14f);
            Assert.AreEqual(0, war.Owner[2]);
            Assert.Greater(war.Sides[0].Points, 0f);
            Run(war, Rules.ToWin + 3f);
            Assert.AreEqual(0, war.Winner);
            Assert.IsFalse(war.WipedOut);
        }

        [Test]
        public void NobodyTakesASpotWhileBothAreThere()
        {
            var war = Quiet((0, 0), (1, 0));
            Put(war, 0, 0, Field.Spots[1]); Put(war, 1, 0, Field.Spots[1]);
            war.Do(0, Order.Freeze(true)); war.Do(1, Order.Freeze(true));
            foreach (var m in war.Men) if (m.Here) m.At = Field.Spots[1] + new Vector2(0.05f * m.N, m.Side * 0.05f);
            Run(war, 5f);
            Assert.AreEqual(0f, war.Hold[1]);
        }

        [Test]
        public void NobodyLeftLoses()
        {
            var war = Quiet((0, 0));
            war.Sides[1].Reserve = 0;
            war.Step();
            Assert.AreEqual(0, war.Winner);
            Assert.IsTrue(war.WipedOut);
        }

        // ---------------------------------------------------------------- the box

        [Test]
        public void ASquadFillsUpAtHome()
        {
            var war = Quiet((0, 0), (1, 0));
            war.Men[0].Act = war.Men[1].Act = Act.Gone;
            war.Do(0, Order.Go(0, Field.Gate(0)));
            Run(war, 8f);
            Assert.AreEqual(Rules.Men, war.Alive(0, 0));
            Assert.AreEqual(Rules.Reserve - 2, war.Sides[0].Reserve);
        }

        [Test]
        public void AWipedOutSquadComesBackWhileThereAreAnyLeft([Values(0, 3, 12)] int left)
        {
            var war = Quiet((0, 0), (0, 1), (1, 0));
            war.Sides[0].Reserve = left;
            Put(war, 0, 1, new Vector2(-1.2f, 0.6f)); // not at home, or it takes the men
            foreach (var m in Of(war, 0, 0)) war.Kill(m);
            Assert.IsTrue(Told(war, Happening.Wiped));
            Run(war, Rules.Regroup + 3f);
            int back = Mathf.Min(left, Rules.Men);
            Assert.AreEqual(back + Rules.Men + war.Sides[0].Reserve, war.Left(0));
            Assert.GreaterOrEqual(war.Alive(0, 0), back);
            Assert.AreEqual(left + Rules.Men, war.Left(0));
        }

        // ---------------------------------------------------------------- who else lives here

        [Test]
        public void MomPutsMovingSquadsInTheBox()
        {
            var war = Quiet((0, 0), (0, 1), (1, 0), (1, 1));
            Put(war, 0, 0, Field.Spots[0]); Put(war, 1, 0, new Vector2(1.4f, 0.6f)); Put(war, 0, 1, new Vector2(-1.5f, 0.6f)); Put(war, 1, 1, new Vector2(1.4f, 0.3f));
            war.Do(1, Order.Freeze(true));
            war.CallMom();
            Run(war, Rules.MomWarn + 0.1f);
            Assert.AreEqual(Mom.Looking, war.Mom);
            for (int n = 0; n < Rules.MomLooks * 60f && !Told(war, Happening.Caught); n++)
            {
                if (n % 60 == 0) war.Do(0, Order.Go(0, n % 120 == 0 ? Field.Spots[1] : Field.Spots[0]));
                war.Step();
            }
            Assert.IsTrue(Told(war, Happening.Caught));
            int left = war.Left(0);
            Assert.IsTrue(Of(war, 0, 0).Where(m => m.Here).All(m => m.Act == Act.Held));
            Run(war, Rules.HandTime + 0.1f);
            Assert.AreEqual(0, war.Alive(0, 0));
            Assert.AreEqual(left, war.Left(0), "nobody is lost");
            Assert.AreEqual(Rules.Men, war.Alive(1, 0), "whoever holds still is a toy");
            Run(war, Rules.InBox + Rules.MomLooks);
            Assert.AreEqual(Rules.Men, war.Alive(0, 0));
            Assert.IsFalse(war.Sides[1].Frozen, "free to go once she has left");
        }

        [Test]
        public void MomFindsNobodyWhoHoldsStill([Values(1, 2, 3, 4, 5)] int seed)
        {
            var war = new War(seed);
            war.Hush();
            foreach (var m in war.Men) { m.At = Field.Spots[m.Squad] + new Vector2((m.Side == 0 ? -1f : 1f) * (0.1f + 0.05f * m.N), 0.05f); }
            war.Do(0, Order.Freeze(true)); war.Do(1, Order.Freeze(true));
            war.CallMom();
            Run(war, Rules.MomWarn + Rules.MomLooks - 0.1f);
            Assert.IsFalse(Told(war, Happening.Caught));
        }

        [Test]
        public void TheDogTakesOneOfEach()
        {
            var war = Quiet((0, 0), (1, 0));
            war.Sides[0].Reserve = war.Sides[1].Reserve = 0;
            war.CallDog();
            Run(war, 20f);
            Assert.AreEqual(Dog.Sleeps, war.Dog);
            Assert.AreEqual(4, war.Alive(0, 0)); Assert.AreEqual(4, war.Alive(1, 0));
        }

        [Test]
        public void TheDogLeavesToysAlone()
        {
            var war = Quiet((0, 0), (1, 0));
            war.Do(0, Order.Freeze(true)); war.Do(1, Order.Freeze(true));
            war.CallDog();
            Run(war, 20f);
            Assert.AreEqual(Dog.Sleeps, war.Dog);
            Assert.AreEqual(10, war.Alive(0, 0) + war.Alive(1, 0));
        }

        [Test]
        public void TheVacuumCleanerTakesWhoeverStandsInItsLane()
        {
            var war = Quiet((0, 0), (1, 0));
            Put(war, 0, 0, new Vector2(Field.Mid + Rules.Lane, -1.2f)); Put(war, 1, 0, new Vector2(1.4f, 0.6f));
            war.Do(0, Order.Freeze(true)); war.Do(1, Order.Freeze(true));
            war.CallVacuum();
            Run(war, 25f);
            Assert.Less(war.Vacuum, 0f, "back in its corner");
            Assert.AreEqual(0, Of(war, 0, 0).Count(m => m.Here && Mathf.Abs(m.At.x - Field.Mid - Rules.Lane) < 0.1f && m.At.y < 0.3f));
            Assert.AreEqual(Rules.Men, war.Alive(1, 0));
        }

        [Test]
        public void TheLampMeltsWhoeverStays([Values(false, true)] bool stays)
        {
            var war = Quiet((0, 0), (1, 0));
            Put(war, 0, 0, Field.Spots[Field.Lit]); Put(war, 1, 0, new Vector2(1.4f, 0.6f));
            war.Clock = Rules.Seconds - Rules.LampFirst;
            Run(war, 3f);
            Assert.IsTrue(Of(war, 0, 0).All(m => m.Here && m.Heat > 0.3f));
            if (!stays) { war.Do(0, Order.Go(0, new Vector2(-0.8f, -0.6f))); foreach (var m in Of(war, 0, 0)) { m.At = m.Slot = new Vector2(-0.8f, -0.6f + m.N * 0.06f); m.Way.Clear(); } }
            Run(war, 3f);
            Assert.AreEqual(!stays, war.Alive(0, 0) == Rules.Men);
            Assert.AreEqual(stays, Told(war, Happening.Melted));
        }

        // ---------------------------------------------------------------- whole battles

        static War Play(int seed, float red, float blue)
        {
            var war = new War(seed);
            General a = new General(war, 0, red, seed * 7 + 1), b = new General(war, 1, blue, seed * 7 + 2);
            for (int n = 0; n < (Rules.Seconds + 1f) * 60f && war.Winner < 0; n++)
            {
                a.Think(War.Dt); b.Think(War.Dt);
                war.Step();
                foreach (var m in war.Men)
                {
                    if (!m.Here) continue;
                    if (float.IsNaN(m.At.x + m.At.y + m.Yaw) || m.At.x < Field.Left - 0.1f || m.At.x > Field.Right + 0.1f || m.At.y < Field.Near - 0.1f || m.At.y > Field.Far + 0.1f) Assert.Fail($"{m.Id} at {m.At}");
                }
            }
            Assert.GreaterOrEqual(war.Winner, 0);
            return war;
        }

        [Test]
        public void ItsFairAndTheBetterOneWins()
        {
            int[] even = new int[3], uneven = new int[3];
            float length = 0f;
            int wiped = 0;
            const int games = 40;
            System.Threading.Tasks.Parallel.For(1, games + 1, seed =>
            {
                War war = Play(seed, 0.7f, 0.7f), other = seed % 2 == 0 ? Play(seed, 0.95f, 0.1f) : Play(seed, 0.1f, 0.95f);
                lock (even)
                {
                    even[war.Winner]++;
                    uneven[other.Winner == 2 ? 2 : other.Winner == seed % 2 ? 0 : 1]++;
                    length += Rules.Seconds - war.Clock;
                    if (war.WipedOut) wiped++;
                }
            });
            Debug.Log($"even: red {even[0]}, blue {even[1]}, draw {even[2]}, {length / games:F0} s each, {wiped} wiped out. The better one: {uneven[0]} of {games}");
            Assert.Greater(even[0], games / 4); Assert.Greater(even[1], games / 4);
            Assert.Greater(uneven[0], games * 13 / 20);
            Assert.Less(length / games, Rules.Seconds - 10f);
        }
    }
}
