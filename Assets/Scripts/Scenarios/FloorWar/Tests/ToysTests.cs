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
        static War Quiet(params (int side, int squad)[] stay) => Quiet(Map.Home, stay);
        static War Quiet(Map map, params (int side, int squad)[] stay)
        {
            var war = new War(5, map);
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
        public void EveryMapIsTheSameForBoth([Values(0, 1, 2)] int which)
        {
            var map = Map.Of(which);
            foreach (var c in map.Things)
                Assert.IsTrue(map.Things.Any(o => o.What == c.What && (o.At - map.Other(c.At)).magnitude < 0.001f && Mathf.Abs(Mathf.DeltaAngle(o.Turn, map.Turned ? c.Turn : -c.Turn)) < 0.01f && o.Half == c.Half), $"{c.What} at {c.At}");
            Assert.Less((map.Other(map.Gate(0)) - map.Gate(1)).magnitude, 0.0001f);
            Assert.Less((map.Other(map.Box(0)) - map.Box(1)).magnitude, 0.0001f);
            foreach (var s in map.Spots) Assert.IsTrue(map.Spots.Any(o => (o - map.Other(s)).magnitude < 0.001f), $"{s}");
        }

        [Test]
        public void AMatchIsInTheBedroomOrTheSandbox()
        {
            var times = new int[Map.Count];
            for (int i = 0; i <= 1000; i++) times[Map.Drawn(i / 1000f).Index]++; // Random.value can be 1, too
            Assert.AreEqual(0, times[0], "the living room");
            Assert.AreEqual(500, times[1], 1, "the bedroom"); Assert.AreEqual(500, times[2], 1, "the sandbox");
        }

        [Test]
        public void EveryMapIsInOrder([Values(0, 1, 2)] int which)
        {
            var map = Map.Of(which);
            Assert.AreEqual(which, map.Index);
            Assert.AreEqual(3, map.Spots.Length); Assert.AreEqual(3, map.Names.Length);
            // What's broken goes over the line in a float, which holds 24 bits.
            for (int i = 0; i < map.Things.Length; i++) Assert.IsTrue(i < 24 || !map.Things[i].Breaks, $"{map.Things[i].What} is number {i}");
            foreach (var s in map.Spots) Assert.IsTrue(map.Free(s, 0), $"{s}");
            for (int side = 0; side < 2; side++) for (int k = -1; k <= 1; k++) Assert.IsTrue(map.Free(map.Gate(side) + new Vector2(0f, k * 0.34f), 0));
            if (map.Train) foreach (var c in map.Things) if (c.What != Prop.Tunnel) Assert.Greater(Rails.Off(c.At, out _), Rails.Wide + Mathf.Min(c.Half.x, c.Half.y), $"{c.What} on the rails");
        }

        [Test]
        public void TheVacuumCleanerDrivesIntoNothing([Values(false, true)] bool rightFirst)
        {
            for (float far = 0f; far < War.RouteLength(rightFirst); far += 0.02f)
            {
                var at = War.VacuumAt(rightFirst, far, out float yaw);
                foreach (var c in Map.Home.Things)
                    foreach (float x in new[] { -1f, 0f, 1f })
                        foreach (float y in new[] { -1f, 0f, 1f })
                            Assert.Greater(Field.Off(c, at + Field.Turned(new Vector2(x * Rules.VacuumWide, y * Rules.VacuumDeep), yaw), out _), 0f, $"{c.What} at {c.At}, {far:F2} m on");
            }
        }

        [Test]
        public void EveryWayLeadsRoundEverything([Values(0, 1, 2)] int which, [Values(1, 2, 3)] int seed)
        {
            var map = Map.Of(which);
            var dice = new System.Random(seed);
            var paths = new Paths(map);
            var way = new List<Vector2>();
            Vector2 Any() => map.Settle(new Vector2(Mathf.Lerp(Field.Left, Field.Right, (float)dice.NextDouble()), Mathf.Lerp(Field.Near, Field.Far, (float)dice.NextDouble())), 0);
            for (int go = 0; go < 200; go++)
            {
                Vector2 a = Any(), b = Any(), at = a;
                paths.Find(a, b, way, go % 2);
                Assert.AreEqual(b, way[way.Count - 1]);
                foreach (var next in way)
                {
                    for (float t = 0f; t <= 1f; t += 0.05f)
                        foreach (var c in map.Things) Assert.Greater(Field.Off(c, Vector2.Lerp(at, next, t), out _), -0.02f, $"{a} to {b} through {c.What}");
                    at = next;
                }
            }
        }

        // ---------------------------------------------------------------- orders

        [Test]
        public void ASquadGoesWhereItsSent([Values(0, 1, 2)] int which, [Values(0, 1)] int side, [Values(0, 1, 2)] int squad, [Values(0, 1, 2)] int spot)
        {
            var map = Map.Of(which);
            var war = Quiet(map, (side, squad));
            Assert.AreEqual(Answer.Done, war.Do(side, Order.Go(squad, map.Spots[spot])));
            // Not with a train coming.
            for (int n = 0; n < 20 * 60; n++) { war.TrainWait = 9f; war.Step(); }
            foreach (var m in Of(war, side, squad))
            {
                Assert.Less((m.At - map.Spots[spot]).magnitude, 0.42f, $"{m.N} of {m.Kind}");
                foreach (var o in Of(war, side, squad)) if (o != m) Assert.Greater((o.At - m.At).magnitude, 0.045f, "they stand in each other");
                foreach (var c in map.Things) Assert.Greater(Field.Off(c, m.At, out _), 0f);
            }
        }

        [Test]
        public void TheyTakeCoverFromWhoeverIsThere()
        {
            var war = Quiet((0, 0), (1, 0));
            Put(war, 1, 0, Map.Home.Spots[2] + new Vector2(0.9f, 0f));
            var blocks = Map.Home.Things.First(c => c.What == Prop.Blocks && c.At.x < Field.Mid && c.At.y < -1.5f);
            Put(war, 0, 0, blocks.At + new Vector2(-0.1f, 0f));
            Run(war, 1.5f);
            Assert.GreaterOrEqual(Of(war, 0, 0).Count(m => m.Here && war.Covered(m.At, Map.Home.Spots[2] + new Vector2(0.9f, 0f)) >= 0), 3);
        }

        [Test]
        public void FrozenMenDontMoveOrShoot()
        {
            var war = Quiet((0, 0), (1, 0));
            war.Do(0, Order.Go(0, Map.Home.Spots[1]));
            Run(war, 1f);
            war.Do(0, Order.Freeze(true));
            var before = Of(war, 0, 0).Select(m => m.At).ToArray();
            Run(war, 2f);
            CollectionAssert.AreEqual(before, Of(war, 0, 0).Select(m => m.At).ToArray());
            Assert.AreEqual(Answer.NotNow, war.Do(0, Order.Special(0, war.Middle(0, 0))));
            // Orders still count, for when it's over.
            Assert.AreEqual(Answer.Done, war.Do(0, Order.Go(0, Map.Home.Spots[2])));
            war.Do(0, Order.Freeze(false));
            Run(war, 1f);
            Assert.Greater((war.Men[0].At - before[0]).magnitude, 0.1f);
        }

        // ---------------------------------------------------------------- shooting

        [Test]
        public void CoverHelps()
        {
            var blocks = Map.Home.Things.First(c => c.What == Prop.Blocks && c.At.x < Field.Mid && c.At.y < -1.5f);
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
            var video = Map.Home.Things.First(c => c.What == Prop.Video);
            Vector2 off = Field.Turned(new Vector2(0f, 0.2f), video.Turn);
            Assert.IsFalse(Map.Home.Sight(video.At + off, video.At - off));
            Assert.IsTrue(Map.Home.Sight(new Vector2(-1f, -0.6f), new Vector2(0.8f, -0.6f)));
        }

        [Test]
        public void RocketsBreakBlocks()
        {
            var war = Quiet((0, 1));
            int thing = System.Array.FindIndex(Map.Home.Things, c => c.What == Prop.Blocks && c.At.x > Field.Mid);
            Put(war, 0, 1, Map.Home.Things[thing].At + new Vector2(-0.6f, 0f));
            Run(war, 1f);
            for (int go = 0; go < 2; go++)
            {
                war.Sides[0].Squads[1].Wait = 0f;
                Assert.AreEqual(Answer.Done, war.Do(0, Order.Special(1, Map.Home.Things[thing].At)));
                Run(war, 1.5f);
            }
            Assert.AreNotEqual(0, war.Broken >> thing & 1);
            Assert.IsTrue(Told(war, Happening.Smashed));
            Assert.IsTrue(Map.Home.Free(Map.Home.Things[thing].At, war.Broken));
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
            war.Do(0, Order.Go(0, Map.Home.Spots[0]));
            Run(war, 14f);
            Assert.AreEqual(0, war.Owner[0]);
            Assert.AreEqual(0f, war.Sides[0].Points, "one isn't enough");
            war.Do(0, Order.Go(1, Map.Home.Spots[2]));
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
            Put(war, 0, 0, Map.Home.Spots[1]); Put(war, 1, 0, Map.Home.Spots[1]);
            war.Do(0, Order.Freeze(true)); war.Do(1, Order.Freeze(true));
            foreach (var m in war.Men) if (m.Here) m.At = Map.Home.Spots[1] + new Vector2(0.05f * m.N, m.Side * 0.05f);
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
            war.Do(0, Order.Go(0, Map.Home.Gate(0)));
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
            Put(war, 0, 0, Map.Home.Spots[0]); Put(war, 1, 0, new Vector2(1.4f, 0.6f)); Put(war, 0, 1, new Vector2(-1.5f, 0.6f)); Put(war, 1, 1, new Vector2(1.4f, 0.3f));
            war.Do(1, Order.Freeze(true));
            war.CallMom();
            Run(war, Rules.MomWarn + 0.1f);
            Assert.AreEqual(Mom.Looking, war.Mom);
            for (int n = 0; n < Rules.MomLooks * 60f && !Told(war, Happening.Caught); n++)
            {
                if (n % 60 == 0) war.Do(0, Order.Go(0, n % 120 == 0 ? Map.Home.Spots[1] : Map.Home.Spots[0]));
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
            foreach (var m in war.Men) { m.At = Map.Home.Spots[m.Squad] + new Vector2((m.Side == 0 ? -1f : 1f) * (0.1f + 0.05f * m.N), 0.05f); }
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
            Put(war, 0, 0, Map.Home.Spots[Map.Home.Lit]); Put(war, 1, 0, new Vector2(1.4f, 0.6f));
            war.Clock = Rules.Seconds - Rules.LampFirst;
            Run(war, 3f);
            Assert.IsTrue(Of(war, 0, 0).All(m => m.Here && m.Heat > 0.3f));
            if (!stays) { war.Do(0, Order.Go(0, new Vector2(-0.8f, -0.6f))); foreach (var m in Of(war, 0, 0)) { m.At = m.Slot = new Vector2(-0.8f, -0.6f + m.N * 0.06f); m.Way.Clear(); } }
            Run(war, 3f);
            Assert.AreEqual(!stays, war.Alive(0, 0) == Rules.Men);
            Assert.AreEqual(stays, Told(war, Happening.Melted));
        }

        // ---------------------------------------------------------------- the bedroom's train

        static Map Bedroom => Map.Of(1);

        [Test]
        public void TheRailsAreALoop()
        {
            for (float far = 0f; far < Rails.Length; far += 0.01f)
            {
                var at = Rails.At(far, out float yaw);
                Assert.Less(Rails.Off(at, out _), 0.0005f, $"{far:F2} m on");
                var next = Rails.At(far + 0.01f, out _);
                Assert.AreEqual(0.01f, (next - at).magnitude, 0.0005f);
                Assert.Less((next - at - Field.Way(yaw) * 0.01f).magnitude, 0.0005f);
                Assert.Less((Rails.At(far + Rails.Length * 0.5f, out _) - Bedroom.Other(at)).magnitude, 0.0005f, "the same for both");
            }
            for (int seat = 0; seat < Rails.Seats; seat++)
                for (int other = 0; other < seat; other++) Assert.Greater((Rails.Seat(Rails.Stop(0), seat, out _) - Rails.Seat(Rails.Stop(0), other, out _)).magnitude, Rules.Body * 2f);
        }

        /// <summary>Until it has come to its next stop.</summary>
        static void Trip(War war)
        {
            war.CallTrain();
            Run(war, Rules.TrainWarn + 0.1f);
            Assert.IsTrue(war.TrainRuns);
            for (int n = 0; n < 20 * 60 && war.TrainRuns; n++) war.Step();
            Assert.IsFalse(war.TrainRuns);
        }

        [Test]
        public void TheTrainRunsOverWhoeverIsOnTheRails()
        {
            var war = Quiet(Bedroom, (0, 0));
            var ahead = Rails.At(war.TrainAt + 1.1f, out _);
            foreach (var m in Of(war, 0, 0)) { m.Way.Clear(); m.At = m.N < 3 ? ahead + Field.Way(m.N * 120f) * 0.035f : ahead + (ahead - new Vector2(Field.Mid, Rails.Centre)).normalized * (0.16f + 0.06f * m.N); }
            war.Do(0, Order.Freeze(true));
            Trip(war);
            Assert.AreEqual(2, war.Alive(0, 0), "and only them");
            Assert.IsTrue(Told(war, Happening.RunOver) && Told(war, Happening.TrainStops));
        }

        [Test]
        public void ASquadRidesTheTrain([Values(0, 1)] int side, [Values(0, 1, 2)] int squad)
        {
            var war = Quiet(Bedroom, (side, squad));
            Vector2 from = Rails.Seat(war.TrainAt, 1, out _), to = Bedroom.Other(from);
            Put(war, side, squad, Bedroom.Rest(from + new Vector2(0f, -0.3f), 0));
            Assert.AreEqual(Answer.Done, war.Do(side, Order.Go(squad, from)));
            war.TrainWait = 12f;
            Run(war, 8f);
            Assert.IsTrue(Of(war, side, squad).All(m => m.Aboard), "they're on it");
            war.TrainWait = Rules.TrainWarn + 0.02f;
            for (int n = 0; n < 20 * 60 && !Told(war, Happening.TrainStops); n++)
            {
                war.Step();
                foreach (var m in Of(war, side, squad)) Assert.Less(Rails.Off(m.At, out _), Rails.Wide);
            }
            Assert.AreEqual(Rules.Men, war.Alive(side, squad), "nobody was lost");
            Assert.Less((war.Middle(side, squad) - to).magnitude, 0.2f);
            // And off again.
            Assert.AreEqual(Answer.Done, war.Do(side, Order.Go(squad, Bedroom.Spots[1])));
            Run(war, 6f);
            Assert.IsTrue(Of(war, side, squad).All(m => !m.Aboard && Rails.Off(m.At, out _) > Rails.Wide));
            Assert.AreEqual(1, Enumerable.Range(0, 3).Count(k => war.Hold[k] != 0f), "at the station");
        }

        [Test]
        public void WhoeverIsLateWalks()
        {
            var war = Quiet(Bedroom, (0, 2));
            Vector2 from = Rails.Seat(war.TrainAt, 1, out _);
            Put(war, 0, 2, Bedroom.Rest(from + new Vector2(Mathf.Sign(from.x - Field.Mid) * 0.7f, 0f), 0));
            war.Do(0, Order.Go(2, from));
            Trip(war);
            Assert.IsFalse(war.Sides[0].Squads[2].Rides);
            Run(war, 6f);
            Assert.AreEqual(Rules.Men, war.Alive(0, 2));
            Assert.IsTrue(Of(war, 0, 2).All(m => !m.Aboard && Rails.Off(m.At, out _) > Rails.Wide + Rules.Body));
        }

        [Test]
        public void TheyJumpOffOnTheWay()
        {
            var war = Quiet(Bedroom, (0, 0));
            Vector2 from = Rails.Seat(war.TrainAt, 1, out _);
            Put(war, 0, 0, Bedroom.Rest(from + new Vector2(0f, -0.3f), 0));
            war.Do(0, Order.Go(0, from));
            war.TrainWait = 10f;
            Run(war, 11f);
            Assert.IsTrue(war.TrainRuns && Of(war, 0, 0).All(m => m.Aboard));
            war.Do(0, Order.Go(0, Bedroom.Gate(0)));
            Assert.IsTrue(Of(war, 0, 0).All(m => !m.Aboard && Rails.Off(m.At, out _) > Rails.Wide + Rules.Body * 0.5f));
            Run(war, 3f);
            Assert.AreEqual(Rules.Men, war.Alive(0, 0));
        }

        [Test]
        public void NobodyStaysOnTheRails()
        {
            for (float far = 0f; far < Rails.Length; far += 0.4f)
            {
                var war = Quiet(Bedroom, (0, 0));
                war.TrainWait = 60f;
                var at = Rails.At(far, out _);
                Assert.AreEqual(Answer.Done, war.Do(0, Order.Go(0, at)));
                if (war.Sides[0].Squads[0].Rides) continue;
                Run(war, 14f);
                foreach (var m in Of(war, 0, 0)) Assert.Greater(Rails.Off(m.At, out _), Rails.Wide + Rules.Body * 0.9f, $"sent to {at}");
            }
        }

        // ---------------------------------------------------------------- the sandbox's sprinkler, and its walls

        static Map Sandbox => Map.Of(2);

        [Test]
        public void TheSprinklerWashesAwayWhoeverStays()
        {
            var war = Quiet(Sandbox, (0, 0), (1, 0));
            var wall = Sandbox.Things.First(c => c.What == Prop.Wall && c.Turn == 0f && c.At.y > 0f);
            foreach (var m in Of(war, 0, 0)) { m.Way.Clear(); m.At = Sandbox.Spots[1] + new Vector2(0.09f * (m.N - 2), 0f); }
            foreach (var m in Of(war, 1, 0)) { m.Way.Clear(); m.At = m.N < 3 ? wall.At + new Vector2(0.06f * (m.N - 1), -wall.Half.y - 0.04f) : new Vector2(Field.Mid + Rules.WaterWide + 0.06f, -0.6f + 0.06f * m.N); }
            war.Do(0, Order.Freeze(true)); war.Do(1, Order.Freeze(true));
            war.CallWater();
            Run(war, Rules.WaterWarn + War.WaterLasts + 0.5f);
            Assert.AreEqual(0, war.Alive(0, 0), "out in the open");
            Assert.AreEqual(Rules.Men, war.Alive(1, 0), "behind a wall, and where it doesn't reach");
            Assert.IsTrue(Told(war, Happening.Washed) && Told(war, Happening.WaterOff));
            Assert.Less(war.Water, 0f);
        }

        [Test]
        public void RunningThroughTheWaterIsSafe([Values(0, 1, 2)] int squad, [Values(false, true)] bool back)
        {
            var war = Quiet(Sandbox, (0, squad));
            foreach (var m in Of(war, 0, squad)) { m.Way.Clear(); m.At = new Vector2(Field.Mid + 0.07f * (m.N - 2), -0.55f); }
            war.CallWater();
            for (int n = 0; n < 40 * 60; n++)
            {
                war.Step();
                if (war.Water < 0f || War.WaterAt(war.Water, out int way) * way > (-0.55f - 0.2f * way) * way && way == 1 == back) if (war.Water >= 0f) break;
                // Until it's the one we want, it doesn't touch them.
                if (!back) continue;
                foreach (var m in Of(war, 0, squad)) m.Appear(new Vector2(Field.Mid + 0.07f * (m.N - 2), -0.55f), 0f);
            }
            War.WaterAt(war.Water, out int now);
            foreach (var m in Of(war, 0, squad)) { m.Way.Clear(); m.Way.Add(m.At - new Vector2(0f, now * 0.6f)); }
            Run(war, 3f);
            Assert.AreEqual(Rules.Men, war.Alive(0, squad));
        }

        [Test]
        public void RocketsBreakWeakWallsOnly()
        {
            foreach (var what in new[] { Prop.Weak, Prop.Wall })
            {
                var war = Quiet(Sandbox, (0, 1));
                int thing = System.Array.FindIndex(Sandbox.Things, c => c.What == what && c.Turn != 0f && c.At.x < Field.Mid);
                Put(war, 0, 1, Sandbox.Settle(Sandbox.Things[thing].At + new Vector2(-0.6f, 0f), 0));
                Run(war, 1f);
                for (int go = 0; go < 3; go++)
                {
                    war.Sides[0].Squads[1].Wait = 0f;
                    Assert.AreEqual(Answer.Done, war.Do(0, Order.Special(1, Sandbox.Things[thing].At)));
                    Run(war, 1.5f);
                }
                Assert.AreEqual(what == Prop.Weak, (war.Broken >> thing & 1) != 0);
            }
        }

        // ---------------------------------------------------------------- whole battles

        static War Play(int seed, float red, float blue, Map map)
        {
            var war = new War(seed, map);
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
        public void ItsFairAndTheBetterOneWins([Values(0, 1, 2)] int which)
        {
            var map = Map.Of(which);
            int[] even = new int[3], uneven = new int[3];
            float length = 0f;
            int wiped = 0;
            const int games = 40;
            System.Threading.Tasks.Parallel.For(1, games + 1, seed =>
            {
                War war = Play(seed, 0.7f, 0.7f, map), other = seed % 2 == 0 ? Play(seed, 0.95f, 0.1f, map) : Play(seed, 0.1f, 0.95f, map);
                lock (even)
                {
                    even[war.Winner]++;
                    uneven[other.Winner == 2 ? 2 : other.Winner == seed % 2 ? 0 : 1]++;
                    length += Rules.Seconds - war.Clock;
                    if (war.WipedOut) wiped++;
                }
            });
            Debug.Log($"{map.Name}, even: red {even[0]}, blue {even[1]}, draw {even[2]}, {length / games:F0} s each, {wiped} wiped out. The better one: {uneven[0]} of {games}");
            Assert.Greater(even[0], games / 4); Assert.Greater(even[1], games / 4);
            Assert.Greater(uneven[0], games * 13 / 20);
            Assert.Less(length / games, Rules.Seconds - 10f);
        }
    }
}
