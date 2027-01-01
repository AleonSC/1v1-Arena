using System;
using System.IO;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    public class AtticTests
    {
        const float Frame60 = 1f / 60f;

        static void Step(Party p, Func<Guest, Vector2> stick = null)
        {
            p.Share();
            foreach (var g in p.Guests) if (g.Here) g.Step(Frame60, stick != null ? stick(g) : Vector2.zero, p);
            p.StepDoor(Frame60);
        }

        static float Until(Party p, float most, Func<bool> done, Func<Guest, Vector2> stick = null)
        {
            float t = 0f;
            for (; t < most && !done(); t += Frame60) Step(p, stick);
            Assert.IsTrue(done(), $"after {most} s they're at {string.Join(", ", p.Guests.Where(g => g.Here).Select(g => g.Now + " " + g.At))}");
            return t;
        }

        static Party In(out Guest g, Vector2 at)
        {
            var p = new Party();
            g = p.Guests[0];
            g.At = at; g.Set(Doing.Free);
            return p;
        }

        // ------------------------------------------------------------------ the hatch

        [Test]
        public void APullOnTheCordBringsTheStairsDown()
        {
            var p = In(out var g, new Vector2(-7.3f, -1.5f));
            Assert.AreEqual(Use.Attic, g.Near(p, out _));
            Assert.IsFalse(p.Ladder.Blocks);
            p.Ladder.Push(0, true);
            float took = Until(p, 3f, () => p.Ladder.Ready);
            Assert.AreEqual(Ladder.Opening, took, 0.1f);
            Assert.AreEqual(Ladder.Lean, p.Ladder.Swing, 1e-3f); Assert.AreEqual(0f, p.Ladder.Knee, 1e-3f); Assert.AreEqual(0f, p.Ladder.Foot, 1e-3f);
            Assert.AreEqual(Use.Climb, g.Near(p, out _), "now it can be climbed");
            Assert.Greater(g.At.x, Ladder.Right + Floor.Body - 0.02f, "they've been pushed out from under it");
            p.Ladder.Push(0, false);
            Until(p, 3f, () => p.Ladder.Down <= 0f);
        }

        [Test]
        public void TheStairsAreFoldedUpFromEitherEndAndFromTheirSide()
        {
            foreach (var end in new[] { Floor.LoftFoot, Floor.LoftTop })
            {
                var p = In(out var g, end);
                Assert.IsFalse(g.Folds(p), "they're up already");
                p.Ladder.Push(0, true);
                Until(p, 3f, () => p.Ladder.Ready);
                Assert.IsTrue(g.Folds(p), $"from {end}");
                p.Ladder.Push(0, false);
                Until(p, 3f, () => p.Ladder.Down <= 0f);
                Assert.IsFalse(g.Folds(p));
            }
            // All along the gap between them and the pool table, which doesn't get in between.
            int stood = 0;
            for (float x = Ladder.Left; x <= Ladder.Right; x += 0.05f)
                for (float z = Ladder.Far; z < Floor.PoolZ - Floor.PoolDeep; z += 0.02f)
                {
                    var at = new Vector2(x, z);
                    if (z < Ladder.Far + Floor.Body - 0.02f || Floor.Blocked(at)) continue;
                    var p = In(out var g, at);
                    Assert.AreEqual(Use.Pool, g.Near(p, out _), "while they're up it's the table's");
                    p.Ladder.Push(0, true);
                    Assert.AreEqual(Use.Attic, g.Near(p, out _), $"at {at}");
                    stood++;
                }
            Assert.Greater(stood, 50);
        }

        [Test]
        public void FoldedUpItFitsOnTheHatchAndUnfoldedItStandsOnTheFloor()
        {
            float a = Ladder.Lean * Mathf.Deg2Rad, all = Ladder.Long + 2f * Ladder.Fold;
            Assert.AreEqual(Floor.GarageTall, all * Mathf.Sin(a), 0.02f);
            Assert.Less(Ladder.Long, Floor.LoftRight - Floor.LoftLeft, "longer than the hatch");
            Assert.Less(Ladder.Fold, Ladder.Long);
            Assert.Greater(Ladder.Rung(0).y, 0.10f); Assert.Less(Ladder.Rung(Ladder.Rungs - 1).y, Floor.GarageTall);
        }

        [Test]
        public void NobodyIsUnderItAndNobodyWalksThroughIt()
        {
            for (float x = -8.7f; x < -7.2f; x += 0.1f)
                for (float z = -2.28f; z < -0.9f; z += 0.1f)
                {
                    var from = new Vector2(x, z);
                    if (Floor.Blocked(from)) continue;
                    var p = In(out var g, from);
                    p.Ladder.Push(0, true);
                    Until(p, Ladder.Opening + 0.2f, () => p.Ladder.Ready);
                    bool Inside() => g.At.x > Ladder.Left && g.At.x < Ladder.Right && g.At.y > Ladder.Near && g.At.y < Ladder.Far;
                    Assert.IsFalse(Inside(), $"from {from} they're in it at {g.At}");
                    Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.05f));
                    // Whichever way they push, they get round it and not into it.
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 way = Floor.Turned(new Vector2(0f, 1f), i * 45f);
                        for (int n = 0; n < 40; n++) { Step(p, _ => way); Assert.IsFalse(Inside(), $"from {from}, pushing {way}, they're in it at {g.At}"); }
                    }
                }
        }

        [Test]
        public void EverythingInTheGarageIsReachedRoundTheStairs()
        {
            Vector2[] all = Floor.Seats.Where(s => Floor.InGarage(s.At)).Select(s => s.From).Concat(new[] { Floor.LoftFoot, Floor.PoolSide(0), Floor.PoolSide(1), Floor.PoolSide(2), Floor.PoolSide(3), new Vector2(-5.62f, Floor.GarageWay), new Vector2(-8.9f, -2.2f) }).ToArray();
            foreach (var from in all)
                for (int seat = 0; seat < Floor.Seats.Length; seat += seat < 18 ? 6 : 1)
                {
                    var p = In(out var g, from);
                    p.Ladder.Push(0, true);
                    Until(p, 4f, () => p.Ladder.Ready);
                    g.Go(Use.Seat, seat);
                    Assert.Less(Until(p, 16f, () => g.Now == Doing.Seated || g.Now == Doing.Unpacking), 14f, $"seat {seat} from {from}");
                }
        }

        [Test]
        public void ItWaitsForWhoeverIsOnTheStairs()
        {
            var p = In(out var g, Floor.LoftFoot);
            p.Ladder.Push(0, true);
            Until(p, 3f, () => p.Ladder.Ready);
            g.Go(Use.Climb);
            Until(p, 2f, () => g.Climbs && g.Clock > 0.5f);
            p.Ladder.Push(1, false);
            Until(p, 5f, () => g.Now == Doing.Free, _ => { if (g.Climbs) Assert.IsTrue(p.Ladder.Ready); return Vector2.zero; });
            Assert.IsTrue(Floor.InAttic(g.At));
            Until(p, 3f, () => p.Ladder.Down <= 0f); // then it shuts, and they open it again to get down
            g.Go(Use.Climb);
            Until(p, 8f, () => g.Now == Doing.Free);
            Assert.IsTrue(Floor.InGarage(g.At) && p.Ladder.Open);
        }

        [Test]
        public void EachPlayersWordReachesTheOthers()
        {
            Ladder host = new Ladder(), guest = new Ladder();
            void Tell(Ladder from, Ladder to, int p) { from.Tell(p, out float touch, out float open); to.Hear(p, touch, open); }
            guest.Push(1, true); Tell(guest, host, 1);
            Assert.IsTrue(host.Open);
            host.Push(0, false); Tell(host, guest, 0);
            Assert.IsFalse(guest.Open);
            Tell(guest, host, 1);
            Assert.IsFalse(host.Open, "an old word doesn't count again");
            guest.Push(1, true); Tell(guest, host, 1); host.Leave(1);
            Assert.IsTrue(host.Open, "it stays open when they go");
            host.Forget();
            Assert.IsFalse(host.Open);
        }

        // ------------------------------------------------------------------ up and down

        [Test]
        public void TheWayUpIsOneSteadyClimb()
        {
            Vector3 was = Ladder.OnStairs(0f);
            Assert.Less((new Vector2(was.x, was.z) - Floor.LoftFoot).magnitude, 1e-4f); Assert.AreEqual(0f, was.y, 1e-4f);
            for (float t = Frame60; t <= Ladder.ClimbTime; t += Frame60)
            {
                var now = Ladder.OnStairs(t);
                Assert.GreaterOrEqual(now.y, was.y - 1e-5f); Assert.LessOrEqual(now.x, was.x + 1e-5f);
                Assert.Less((now - was).magnitude, 0.06f, $"a jump at {t}");
                if (now.y > 0.2f && now.y < Floor.AtticUp - 0.01f && now.y + 1.1f > Floor.GarageTall) Assert.IsTrue(now.x > Floor.LoftLeft && now.x < Floor.LoftRight, "through the ceiling next to the hole");
                was = now;
            }
            was = Ladder.OnStairs(Ladder.ClimbTime);
            Assert.Less((was - Floor.Real(Floor.LoftTop)).magnitude, 1e-3f);
        }

        [Test]
        public void SomebodyOnTheStairsHasTheirFeetOnTheStepsAndTheirHandsOnTheRails()
        {
            var g = new Guest { Turn = 270f };
            var s = new Stance();
            float worst = 9f;
            foreach (var way in new[] { Doing.Climbing, Doing.Descending })
                for (float t = Frame60; t < Ladder.ClimbTime; t += Frame60)
                {
                    g.Now = way; g.Clock = t;
                    var feet = g.Feet;
                    g.At = new Vector2(feet.x, feet.z);
                    s.Take(g, t, 0f, feet + new Vector3(-2f, 1f, 0f));
                    foreach (var at in s.At) Assert.IsFalse(float.IsNaN(at.x + at.y + at.z));
                    if (feet.y < 0.3f || feet.y > 1.7f) continue;
                    // Of the two feet, one stands on a step.
                    float least = 9f;
                    for (int side = 0; side < 2; side++)
                    {
                        var foot = s.At[(int)Limb.FootL + side];
                        var p = new Vector3(feet.x - foot.z, feet.y + foot.y - Frame.Ankle, feet.z + foot.x);
                        for (int n = 0; n < Ladder.Rungs; n++) if (Mathf.Abs(p.x - Ladder.Rung(n).x) < 0.12f) least = Mathf.Min(least, Mathf.Abs(p.y - Ladder.Rung(n).y));
                        Assert.Greater(p.y, -0.02f);
                    }
                    Assert.Less(least, 0.03f, $"{way} at {t}: both feet are in the air");
                    worst = Mathf.Min(worst, least);
                }
            Assert.Less(worst, 0.01f);
        }

        [Test]
        public void UpstairsEveryPlaceForATrophyIsReachedAndTheWayBackToo()
        {
            for (int n = 0; n < Floor.Stands; n++)
            {
                var p = In(out var g, new Vector2(-2f, 0f));
                g.Go(Use.Trophy); // whichever comes first: from the living room, through the garage and up
                Until(p, 40f, () => g.Now == Doing.Free);
                Assert.AreEqual(Use.Trophy, g.Near(p, out _), $"they got to {g.At}");
                Vector2 from = Floor.Spots.First(s => s.What == Use.Trophy && s.Nth == n).From;
                Assert.IsFalse(Floor.Blocked(from, Floor.Body - 0.02f), $"place {n}");
                for (float t = 0f; t < 7f && (g.At - from).magnitude > 0.1f; t += Frame60) { Vector2 next = Floor.Way(g.At, from); Step(p, _ => (next - g.At).normalized); }
                Assert.AreEqual(Use.Trophy, g.Near(p, out int place)); Assert.AreEqual(n, place, $"they're at {g.At}");
                g.Go(Use.Seat, 4);
                Until(p, 40f, () => g.Now == Doing.Linked);
                Assert.IsFalse(Floor.InAttic(g.At));
            }
        }

        [Test]
        public void TwoDontGetInEachOthersWayOnTheStairs()
        {
            var p = In(out var a, Floor.LoftFoot);
            var b = p.Guests[1];
            b.At = Floor.LoftTop; b.Set(Doing.Free);
            a.Go(Use.Climb); b.Go(Use.Climb);
            Until(p, 14f, () => a.Now == Doing.Free && b.Now == Doing.Free, _ => { Assert.IsFalse(a.Climbs && b.Climbs && a.Clock > 0.05f && b.Clock > 0.05f); return Vector2.zero; });
            Assert.IsTrue(Floor.InAttic(a.At) && Floor.InGarage(b.At));
        }

        [Test]
        public void NobodyLeavesTheAtticButByTheStairs()
        {
            var rnd = new System.Random(4);
            var p = In(out var g, Floor.LoftTop);
            p.Ladder.Push(0, true);
            Vector2 way = default;
            for (int i = 0; i < 9000; i++)
            {
                if (i % 25 == 0) way = Floor.Turned(new Vector2(0f, 1f), rnd.Next(360));
                Step(p, _ => way);
                Assert.IsTrue(Floor.InAttic(g.At) && !Floor.InGarage(g.At) && !Floor.InKitchen(g.At) && !Floor.InBedroom(g.At));
                Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.03f), g.At.ToString());
                Vector3 at = Floor.Real(g.At);
                Assert.Greater(Floor.RoofAt(at.x), 1.15f, "their head is in the roof");
                Assert.IsFalse(at.x > Floor.LoftLeft && at.x < Floor.LoftRight && at.z > Floor.LoftNear && at.z < Floor.LoftFar, "they float over the hole");
            }
        }

        [Test]
        public void TheAtticIsSeenThroughTheHoleOnly()
        {
            Vector3 up = Floor.Real(Floor.LoftTop, 1f), down = new Vector3(-6.2f, 1f, 1.5f);
            Assert.IsTrue(Floor.Sees(up, Floor.Real(Floor.OnPlan(-7f, 2f), 1f)));
            Assert.IsFalse(Floor.Sees(down, up)); Assert.IsFalse(Floor.Sees(up, down));
            Assert.IsTrue(Floor.Sees(new Vector3(-8.0f, 1f, -1.5f), new Vector3(-9.0f, Floor.AtticUp + 0.6f, -1.5f)), "from right under it");
            Assert.IsFalse(Floor.Sees(new Vector3(0f, 1f, 0f), up));
        }

        // ------------------------------------------------------------------ the trophies

        [Test]
        public void OnlyMatchesWonOnlineCount()
        {
            var r = new Record();
            r.Match(true, false, false); r.Match(true, true, false); r.Match(false, false, true);
            var t = Trophies.Load(null, r.Online);
            Assert.AreEqual(-1, t.Waiting); Assert.AreEqual(0, t.Next); Assert.AreEqual(1, t.Left(0));
            r.Match(true, false, true);
            t.Won = r.Online;
            Assert.AreEqual(0, t.Waiting, "the first one"); Assert.AreEqual(1, t.Next); Assert.AreEqual(4, t.Left(1));
        }

        [Test]
        public void ANewOneStaysUnderItsSheetUntilItIsUnveiled()
        {
            var t = new Trophies { Won = 11 };
            Assert.IsTrue(t.Has(2) && !t.Shows(2) && !t.Has(3));
            for (int n = 0; n < 3; n++) { Assert.AreEqual(n, t.Waiting); t.Unveil(n); Assert.IsTrue(t.Shows(n)); }
            Assert.AreEqual(-1, t.Waiting);
            t.Unveil(3);
            Assert.IsFalse(t.Shows(3), "it isn't won yet");
            t.Won = 25;
            Assert.AreEqual(3, t.Waiting);
        }

        [Test]
        public void TwoPlacesSwapWhatStandsThere()
        {
            var t = new Trophies { Won = 5 };
            Assert.IsFalse(t.Move(0, 8), "it's under a sheet");
            t.Unveil(0); t.Unveil(1);
            Assert.IsTrue(t.Move(0, 8));
            Assert.AreEqual(8, t.At(0)); Assert.AreEqual(0, t.At(Trophies.Statue));
            Assert.IsFalse(t.Move(0, 8), "the statue isn't won"); Assert.IsFalse(t.Move(8, 8)); Assert.IsFalse(t.Move(8, 9)); Assert.IsFalse(t.Move(-1, 2));
            for (int i = 0; i < Trophies.Count; i++) Assert.AreEqual(1, t.Place.Count(p => p == i));
            Assert.AreEqual(1f, Trophies.Scale(Trophies.Statue, Trophies.Statue)); Assert.Less(Trophies.Scale(Trophies.Statue, 0), 0.5f); Assert.Greater(Trophies.Scale(0, 8), Trophies.Scale(0, 0));
        }

        [Test]
        public void TheyAreRememberedAndSeenByVisitors()
        {
            var t = new Trophies { Won = 80 };
            for (int i = 0; i < 6; i++) if (i != 4) t.Unveil(i);
            t.Move(3, 8); t.Move(0, 6);
            var again = Trophies.Load(t.Save(), 80);
            var stream = new MemoryStream();
            t.Write(new BinaryWriter(stream));
            Assert.AreEqual(Trophies.Size, stream.Length);
            stream.Position = 0;
            var there = Trophies.Read(new BinaryReader(stream));
            foreach (var o in new[] { again, there })
            {
                CollectionAssert.AreEqual(t.Place, o.Place);
                for (int i = 0; i < Trophies.Count; i++) Assert.AreEqual(t.Shows(i), o.Shows(i));
                Assert.AreEqual(4, o.Waiting); Assert.AreEqual(80, o.Won);
            }
            foreach (var bad in new[] { "", "x", "1|3", "1|3|0|1|2|3|4|5|6|7|7", "1|3|0|1|2|3|4|5|6|7|9", "2|3|0|1|2|3|4|5|6|7|8", "1|a|0|1|2|3|4|5|6|7|8" })
                CollectionAssert.AreEqual(new Trophies().Place, Trophies.Load(bad, 3).Place, bad);
            Assert.AreEqual(-1, Trophies.Load("1|511|0|1|2|3|4|5|6|7|8", 0).Waiting);
            Assert.IsFalse(Trophies.Load("1|511|0|1|2|3|4|5|6|7|8", 0).Shows(0), "none of them without the wins");
        }

        [Test]
        public void AllOfItFitsInThePicture()
        {
            foreach (float aspect in new[] { 4f / 3f, 16f / 10f, 16f / 9f, 21f / 9f })
            foreach (float x in new[] { Floor.LoftLeft, Floor.AtticMid, Floor.GarageWall - 0.9f })
            {
                Lookout.Attic(aspect, new Vector2(x, 0f), out var at, out var look, out float fov);
                Assert.Less(at.z, Floor.GarageNear, "it looks in from outside");
                Vector3 way = (look - at).normalized, right = Vector3.Cross(Vector3.up, way).normalized, up = Vector3.Cross(way, right);
                float tall = Mathf.Tan(fov / 2f * Mathf.Deg2Rad);
                bool Shown(Vector3 p) { var d = p - at; float z = Vector3.Dot(d, way); return z > 0f && Mathf.Abs(Vector3.Dot(d, up)) < tall * z && Mathf.Abs(Vector3.Dot(d, right)) < tall * aspect * z; }
                for (int n = 0; n < Floor.Stands; n++) Assert.IsTrue(Shown(Floor.StandAt(n)) && Shown(Floor.StandAt(n) + Vector3.up * 0.4f), $"place {n} at {aspect}, from {x}");
                Assert.IsTrue(Shown(new Vector3(Floor.LoftLeft, Floor.AtticUp, Floor.LoftZ)), $"the hatch at {aspect}, from {x}");
            }
        }

        [Test]
        public void EachHasAPlaceWithRoomUnderTheRoof()
        {
            Assert.AreEqual(Trophies.Count, Trophies.Wins.Length); Assert.AreEqual(Trophies.Count, Trophies.Names.Length);
            for (int i = 1; i < Trophies.Count; i++) Assert.Greater(Trophies.Wins[i], Trophies.Wins[i - 1]);
            for (int n = 0; n < Floor.Stands; n++)
            {
                var at = Floor.StandAt(n);
                Assert.Greater(Floor.RoofAt(at.x) - (at.y - Floor.AtticUp), n == Floor.Stands - 1 ? 1.6f : 0.45f, $"place {n}");
                Assert.IsTrue(Floor.Upstairs(at));
            }
        }
    }
}
