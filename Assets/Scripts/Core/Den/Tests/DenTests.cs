using System.Collections.Generic;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    public class DenTests
    {
        const float Frame60 = 1f / 60f;

        static void Run(Party p, float seconds, System.Func<Guest, Vector2> stick = null)
        {
            for (float t = 0f; t < seconds; t += Frame60)
            {
                p.Share();
                foreach (var g in p.Guests) if (g.Here) g.Step(Frame60, stick != null ? stick(g) : Vector2.zero, p);
                p.StepDoor(Frame60);
            }
        }

        [Test]
        public void AGuestOpensTheDoorComesInAndSaysHello()
        {
            var p = new Party();
            p.Guests[0].Arrive();
            Run(p, 0.6f);
            Assert.AreEqual(Doing.Entering, p.Guests[0].Now);
            Assert.Greater(p.Door, 0.9f);
            Assert.Greater(p.Guests[0].At.y, Floor.Deep, "waits outside until the door is open");
            Run(p, 2.2f);
            Assert.AreEqual(Doing.Greeting, p.Guests[0].Now);
            Run(p, 2.5f);
            Assert.AreEqual(Doing.Free, p.Guests[0].Now);
            Assert.Less(p.Door, 0.01f);
        }

        [Test]
        public void EverySeatCanBeReachedAndLinksUp()
        {
            foreach (var from in KitchenTests.Everywhere)
                for (int seat = 0; seat < Floor.Seats.Length; seat++)
                {
                    var p = new Party();
                    var g = p.Guests[0];
                    g.At = Floor.Clear(from); g.Set(Doing.Free);
                    g.Go(Use.Seat, seat);
                    Run(p, 11f);
                    Assert.AreEqual(Floor.Seats[seat].Plays ? Doing.Linked : Doing.Seated, g.Now, $"seat {seat} from {from}: at {g.At}");
                    Assert.Less((g.At - Floor.Seats[seat].At).magnitude, 0.01f);
                    g.StandUp();
                    Run(p, 2f);
                    Assert.AreEqual(Doing.Free, g.Now);
                    Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.05f), $"stands up inside something at seat {seat}");
                }
        }

        [Test]
        public void EverySpotCanBeReachedOnFoot()
        {
            foreach (var s in Floor.Spots)
            {
                if (s.What == Use.Arcade) continue; // there's none until it's bought: see ArcadeTests
                Assert.IsFalse(Floor.Blocked(s.From, Floor.Body - 0.02f), s.What + " can't be stood at");
                var p = new Party();
                var g = p.Guests[0];
                if (s.What == Use.Climb || s.What == Use.Attic && s.Nth == 1) p.Ladder.Push(0, true); // the hatch is open for those
                g.At = s.From; g.Set(Doing.Free);
                Assert.AreEqual(s.What, g.Near(p, out _), "nothing else should be nearer");
            }
        }

        [Test]
        public void TheYardIsWalkedOutToThroughTheSlidingDoor()
        {
            Vector2[] yard = Floor.YardThings.Select(t => Floor.Clear(t.At + (new Vector2(8f, 0.3f) - t.At).normalized * 1.0f)).Append(Floor.YardOut).ToArray();
            foreach (var at in yard) Assert.IsTrue(Floor.InYard(at) && !Floor.Blocked(at) && Floor.Reaches(at), at.ToString());
            // On foot from everywhere to everywhere, and nobody's in the way of anything out there.
            foreach (var from in KitchenTests.Everywhere)
                foreach (var to in yard)
                {
                    Assert.IsTrue(Walks(from, to), $"out from {from} to {to}");
                    Assert.IsTrue(Walks(to, from), $"in from {to} to {from}");
                }
            // Whatever they want from out there, they go in for it.
            foreach (var from in yard)
                foreach (int seat in new[] { 1, 5, 8, 12, 13 })
                {
                    var p = new Party();
                    var g = p.Guests[0];
                    g.At = from; g.Set(Doing.Free); g.Go(Use.Seat, seat);
                    for (float t = 0f; t < 14f && g.Now == Doing.Walking; t += Frame60) { g.Step(Frame60, Vector2.zero, p); p.StepDoor(Frame60); }
                    Assert.IsTrue(p.Yard.Open, "they open the door on their way, and leave it open");
                    Assert.AreEqual(Doing.Sitting, g.Now, $"from {from} to seat {seat} they got to {g.At}");
                }
            // Nobody walks through the wall, the shut half of the door or the fence.
            foreach (float a in Enumerable.Range(0, 24).Select(i => i * Mathf.PI / 12f))
                foreach (var from in new[] { Floor.YardIn, Floor.YardOut, new Vector2(4.2f, 0.75f), new Vector2(5.4f, 0.75f), new Vector2(4.2f, -2.2f), new Vector2(5.4f, 2.0f) })
                {
                    var at = Floor.Clear(from);
                    for (int i = 0; i < 900; i++)
                    {
                        var was = at;
                        at = Floor.Clear(Floor.Crossed(at, at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.03f)); // maybe up the treehouse's stairs
                        Assert.Less((Floor.From(was, at) - was).magnitude, 0.2f, $"a jump from {was} to {at}");
                        if (at.x > Floor.RightWall - 0.05f && at.x < Floor.YardLeft + 0.05f) Assert.Less(Mathf.Abs(at.y - Floor.YardWay), Floor.YardWide / 4f, $"through the wall at {at}");
                        Assert.IsTrue(at.x < Floor.YardRight && (!Floor.InYard(at) || Floor.World(at).z > Floor.YardNear && Floor.World(at).z < Floor.YardFar));
                    }
                }
        }

        internal static bool Walks(Vector2 from, Vector2 to)
        {
            from = Floor.Clear(from); to = Floor.Clear(to);
            for (int i = 0; i < 1500; i++)
            {
                if ((from - to).magnitude < 0.06f) return true;
                Vector2 way = Floor.Way(from, to) - from;
                from = Floor.Clear(from + way / Mathf.Max(way.magnitude, 1e-4f) * Mathf.Min(0.03f, way.magnitude), Floor.Body - 0.04f);
            }
            return false;
        }

        [Test]
        public void TheSlidingDoorOpensAndShutsForWhoeverClicksIt()
        {
            // Straight at any part of the glass, from either side, on the stick alone: only through it if it's open.
            foreach (bool outside in new[] { false, true })
                for (float z = -0.40f; z <= 1.01f; z += 0.1f)
                {
                    var p = new Party();
                    var g = p.Guests[0];
                    var way = new Vector2(outside ? -1f : 1f, 0f);
                    g.At = Floor.Clear(new Vector2(outside ? 5.5f : 4.1f, z)); g.Set(Doing.Free);
                    Run(p, 2.5f, _ => way);
                    Assert.AreEqual(outside, Floor.InYard(g.At), $"at {z} they went through the glass");
                    Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.01f), $"at {z} they're in it");
                    Assert.AreEqual(0f, p.Yard.Slid, "it doesn't open by itself");
                    Assert.AreEqual(Use.Yard, g.Near(p, out _), $"from {g.At} they can't get at it");
                    p.Yard.Push(0, true);
                    Run(p, 2.5f, _ => way);
                    Assert.AreEqual(!outside, Floor.InYard(g.At), $"at {z} they got to {g.At}");
                    Run(p, 3f);
                    Assert.AreEqual(1f, p.Yard.Slid, "it stays open");
                }
            // Along the wall and past it, nothing pulls at them.
            var q = new Party();
            q.Yard.Push(0, true);
            q.Guests[0].At = new Vector2(4.35f, 1.0f); q.Guests[0].Set(Doing.Free);
            Run(q, 1.2f, _ => new Vector2(0f, -1f));
            Assert.IsFalse(Floor.InYard(q.Guests[0].At));
        }

        [Test]
        public void TheSlidingDoorWaitsForWhoeverIsInIt()
        {
            var p = new Party();
            var g = p.Guests[0];
            p.Yard.Push(0, true);
            Run(p, 0.5f);
            g.At = new Vector2(Floor.YardWall, Floor.YardWay); g.Set(Doing.Free);
            Assert.AreEqual(Use.Yard, g.Near(p, out _));
            p.Yard.Push(0, false);
            Run(p, 1f);
            Assert.AreEqual(1f, p.Yard.Slid);
            Run(p, 1.5f, _ => new Vector2(1f, 0f));
            Assert.IsTrue(Floor.InYard(g.At));
            Assert.AreEqual(0f, p.Yard.Slid, "and shuts behind them");
        }

        [Test]
        public void TheSlidingDoorIsTheSameOnEveryMachine()
        {
            Slider host = new Slider(), guest = new Slider();
            void Tell(Slider from, Slider to, int p) { from.Tell(p, out float touch, out float open); to.Hear(p, touch, open); }
            host.Push(0, true); Tell(host, guest, 0);
            Assert.IsTrue(guest.Open);
            guest.Push(1, false); Tell(guest, host, 1);
            Assert.IsFalse(host.Open);
            // Both at the same moment: it ends up one way for both of them.
            host.Push(0, true); guest.Push(1, true);
            Tell(host, guest, 0); Tell(guest, host, 1);
            Assert.AreEqual(host.Open, guest.Open);
            // Whoever left it open has gone: it stays open.
            host.Push(0, false); Tell(host, guest, 0);
            guest.Push(1, true); Tell(guest, host, 1);
            host.Leave(1);
            Assert.IsTrue(host.Open);
            host.Forget();
            Assert.IsFalse(host.Open);
        }

        [Test]
        public void YouSeeTheYardThroughTheGlassAndNoWall()
        {
            Vector3 room = new Vector3(3.2f, 1.2f, 0.3f), yard = new Vector3(8f, 1f, 0.3f);
            Assert.IsTrue(Floor.Sees(room, yard)); Assert.IsTrue(Floor.Sees(yard, room));
            Assert.IsFalse(Floor.Sees(room, new Vector3(5.4f, 1f, 3f))); Assert.IsFalse(Floor.Sees(new Vector3(5.4f, 1f, -2f), new Vector3(4f, 1f, -2f)));
            Assert.IsTrue(Floor.Sees(new Vector3(3.6f, 1.2f, 0.8f), new Vector3(9f, 1f, -3f)), "the near end of it, which is further than the living room goes");
            Assert.IsFalse(Floor.Sees(new Vector3(Floor.NookX, 1.2f, Floor.NookZ), new Vector3(5.6f, 1f, 3f)));
        }

        [Test]
        public void NobodySitsOnSomeoneElse()
        {
            var p = new Party();
            p.Guests[0].Resume(1);
            var g = p.Guests[1];
            g.At = new Vector2(0.4f, -0.05f); g.Set(Doing.Free);
            Assert.AreEqual(Use.Seat, g.Near(p, out int seat));
            Assert.AreNotEqual(1, seat);
            g.Go(Use.Seat, 1);
            Run(p, 2f);
            Assert.AreNotEqual(1, g.Seat);
        }

        [Test]
        public void ManyCanAskTheWayAtOnce()
        {
            // The tests of the other rooms run at the same time, and they all share what Floor remembers
            var asks = Enumerable.Range(0, 400).Select(i => (From: new Vector2(-4.2f + 0.02f * (i % 7), -1f), To: new Vector2(1.72f + 0.01f * (i % 90), Floor.NookZ + 0.47f))).ToArray();
            var one = asks.Select(a => Floor.Way(a.From, a.To)).ToArray();
            System.Threading.Tasks.Parallel.For(0, 8 * asks.Length, i => Assert.AreEqual(one[i % asks.Length], Floor.Way(asks[i % asks.Length].From, asks[i % asks.Length].To)));
        }

        [Test]
        public void ABotFindsItsOwnWayToTheTv()
        {
            for (int taken = 0; taken < Floor.Seats.Length; taken++)
            {
                var p = new Party();
                p.Guests[0].Resume(taken);
                p.Guests[1].Arrive();
                Lead(p, 14f);
                if (p.Guests[0].Lounges) { Lead(p, 6f); Assert.AreEqual(Doing.Pool, p.Guests[1].Now, "at the pool table, to be watched"); continue; }
                if (Floor.Seats[taken].Tv < 0) { Assert.GreaterOrEqual(p.Guests[1].Side, 0, "across the table"); continue; }
                Assert.IsTrue(p.Guests[1].Linked, $"with seat {taken} taken it got to {p.Guests[1].At} and is {p.Guests[1].Now}");
                Assert.AreEqual(p.Guests[0].Tv, p.Guests[1].Tv, "it plays where you do");
            }
            var moved = new Party();
            moved.Guests[0].Resume(0); moved.Guests[1].Resume(1);
            Run(moved, 0.1f);
            moved.Guests[0].Resume(7);
            Lead(moved, 10f);
            Assert.IsTrue(moved.Guests[1].Linked && moved.Guests[1].Tv == 1, "and comes along to the other TV");
        }

        static void Lead(Party p, float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame60) { p.Lead(p.Guests[1]); Run(p, Frame60 * 0.5f); }
        }

        /// <summary>Puts them all in seats, one after the other, and gives them time to plug in.</summary>
        static Party Seated(params int[] seats)
        {
            var p = new Party();
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] < 0) continue;
                p.Guests[i].Resume(seats[i]);
                p.Guests[i].Set(Doing.Seated);
                Run(p, 0.1f);
            }
            Run(p, 4f);
            return p;
        }

        [Test]
        public void FourCanPlayAtOnceAndTheRestWatch()
        {
            var p = Seated(0, 7, 1, 8);
            CollectionAssert.AreEqual(new[] { 0, 2, 1, 3 }, p.Ports);
            foreach (var g in p.Guests) Assert.AreEqual(Doing.Linked, g.Now);

            p = Seated(4, 5, 0, 1);
            CollectionAssert.AreEqual(new[] { 0, 1, -1, -1 }, p.Ports, "two controllers per TV");
            Assert.AreEqual(Doing.Seated, p.Guests[2].Now);
            Assert.AreEqual(Doing.Seated, p.Guests[3].Now);
            p.Guests[0].StandUp();
            Run(p, 4f);
            CollectionAssert.AreEqual(new[] { 1, 2, -1, -1 }, p.Ports, "whoever has waited longest is next, and the lower number is red");
            Assert.AreEqual(Doing.Linked, p.Guests[2].Now);
            Assert.AreEqual(Doing.Seated, p.Guests[3].Now);
        }

        [Test]
        public void TwoOfTheStoolsAtTheBarAreOnlyForLookingOn()
        {
            int[] bar = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(System.Linq.Enumerable.Range(0, Floor.Seats.Length), i => Floor.Seats[i].Kind == Rest.Bar));
            Assert.AreEqual(4, bar.Length);
            foreach (int i in bar) Assert.AreEqual(1, Floor.Seats[i].Tv, "they all look at the small one");
            // Whoever sits there faces -x, so the first ones along z are on the far left.
            foreach (int i in bar) Assert.AreEqual(270f, Floor.Seats[i].Turn);
            System.Array.Sort(bar, (a, b) => Floor.Seats[a].At.y.CompareTo(Floor.Seats[b].At.y));
            CollectionAssert.AreEqual(new[] { true, true, false, false }, System.Array.ConvertAll(bar, i => Floor.Seats[i].Plays));
            foreach (int i in bar) Assert.Less((new Vector2(Floor.Tvs[1].Screen.x, Floor.Tvs[1].Screen.z) - Floor.Seats[i].At).magnitude, i == bar[0] || i == bar[1] ? 0.8f : 1.9f);

            var p = Seated(bar[2], bar[3]);
            CollectionAssert.AreEqual(new[] { -1, -1, -1, -1 }, p.Ports, "no controller for them, even if nobody plays");
            p = Seated(bar[2], bar[0], bar[1], 0);
            CollectionAssert.AreEqual(new[] { 3, -1, 1, 2 }, p.Ports);
            p.Guests[1].Match = 4; p.Guests[1].Against = 2;
            Assert.AreEqual(1, p.Calls(0, -1, 0, out bool plays)); Assert.IsFalse(plays, "but they see it");
            p.Guests[1].Match = 0; p.Guests[1].StandUp();
            Run(p, 3f);
            CollectionAssert.AreEqual(new[] { 3, -1, 2, -1 }, p.Ports);
            Assert.AreEqual(bar[0], p.Pick(p.Guests[1], 1), "and whoever comes next gets the one to play on");
        }

        [Test]
        public void ThereIsAlwaysAWayWithoutWaitingItOut()
        {
            // From any place to any other: nobody gets stuck until the clock puts them there.
            var dice = new System.Random(8);
            var p = new Party();
            var g = p.Guests[0];
            for (int i = 0; i < 400; i++)
            {
                Vector2 from;
                do from = Floor.Clear(new Vector2(-5.1f + 8.1f * (float)dice.NextDouble(), -6.7f + 9.1f * (float)dice.NextDouble())); while (Floor.Blocked(from) || !Floor.InKitchen(from) && !Floor.InBedroom(from) && from.x < -2.59f && from.y < 0.2f); // nobody stands in the middle of the plant, or gets in between the stools and the bar
                int seat = dice.Next(Floor.Seats.Length);
                g.At = from; g.Seat = -1; g.Set(Doing.Free); g.Go(Use.Seat, seat);
                float took = 0f;
                for (; took < (Floor.InGarage(Floor.Seats[seat].At) ? 13f : 8.5f) && g.Now == Doing.Walking; took += Frame60) g.Step(Frame60, Vector2.zero, p);
                Assert.AreEqual(Doing.Sitting, g.Now, $"from {from} to seat {seat} they're stuck at {g.At}");
                Assert.Less((g.At - Floor.Seats[seat].From).magnitude, 0.13f);
            }
        }

        [Test]
        public void APlaceInAMatchIsKept()
        {
            var p = Seated(0, 1, 2);
            p.Guests[0].Match = 7; p.Guests[0].Against = 1;
            p.Guests[1].Vanish(); // their line has gone
            Run(p, 3f);
            CollectionAssert.AreEqual(new[] { 0, -1, -1, -1 }, p.Ports, "nobody takes it while the match waits");
            p.Guests[1].Resume(3);
            Run(p, 3f);
            Assert.AreEqual(1, p.Ports[1]);
            Assert.AreEqual(Doing.Linked, p.Guests[1].Now);
            p.Guests[0].Match = 0;
            p.Guests[1].StandUp();
            Run(p, 3f);
            CollectionAssert.AreEqual(new[] { 0, 2, -1, -1 }, p.Ports, "after it, it's whoever's turn it is");
        }

        [Test]
        public void EverybodyIsCalledToTheRightMatch()
        {
            var p = Seated(0, 7, 1, 2);
            int Called(int who, out bool plays, int left = -1, int number = 0) => p.Calls(who, left, number, out plays);
            Assert.AreEqual(-1, Called(1, out _), "nobody plays");
            p.Guests[0].Match = 3; p.Guests[0].Against = 2;
            Assert.AreEqual(0, Called(2, out bool plays)); Assert.IsTrue(plays);
            Assert.AreEqual(0, Called(3, out plays)); Assert.IsFalse(plays, "looks on");
            Assert.AreEqual(-1, Called(1, out _), "sits at the other TV");
            Assert.AreEqual(-1, Called(0, out _), "runs it");
            Assert.AreEqual(-1, Called(3, out _, 0, 3), "has walked out of that one");
            Assert.AreEqual(0, Called(3, out _, 0, 2));
            Assert.AreEqual(0, p.Playing(0)); Assert.AreEqual(-1, p.Playing(1));
            p.Guests[3].StandUp();
            Run(p, 2f);
            Assert.AreEqual(-1, Called(3, out _), "stands about");
        }

        [Test]
        public void GuestsKeepOutOfEachOthersWay()
        {
            var p = new Party();
            for (int i = 0; i < 4; i++) { p.Guests[i].At = new Vector2(-1.2f + 0.5f * i, -1.6f); p.Guests[i].Set(Doing.Free); }
            var r = new System.Random(3);
            var way = new Vector2[4];
            for (int i = 0; i < 6000; i++)
            {
                if (i % 50 == 0) for (int k = 0; k < 4; k++) { float a = (float)r.NextDouble() * 6.28f; way[k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
                Run(p, Frame60 * 0.5f, g => way[p.Number(g)]);
                for (int a = 0; a < 4; a++)
                    for (int b = 0; b < a; b++) Assert.Greater((p.Guests[a].At - p.Guests[b].At).magnitude, Floor.Body, $"{a + 1} and {b + 1} stand in each other");
            }
        }

        [Test]
        public void TheDoorNeverGoesThroughAnyone()
        {
            // One stands right behind the door and never touches a key; the others come and go, some at the same moment.
            var p = new Party();
            var idle = p.Guests[0];
            idle.At = new Vector2(-2.15f, 2.1f);
            idle.Set(Doing.Free);
            p.Guests[1].Arrive();
            const float dt = 1f / 60f;
            int left = 0;
            bool opened = false;
            for (int i = 0; i < 60 * 40; i++)
            {
                if (i == 40) p.Guests[2].Arrive();
                for (int g = 1; g < 3; g++)
                {
                    var o = p.Guests[g];
                    if (o.Now == Doing.Free && o.Clock > 0.5f * g) o.Go(Use.Door);
                    bool here = o.Here;
                    o.Step(dt, Vector2.zero, p);
                    if (here && !o.Here) left++;
                }
                idle.Step(dt, i > 600 && i < 700 ? new Vector2(-0.3f, 1f) : Vector2.zero, p); // and once it walks right into it
                p.StepDoor(dt);
                opened |= p.Door >= 1f;
                foreach (var g in p.Guests) if (g.Here) Assert.That(Floor.FromDoor(g.At, p.Door), Is.GreaterThan(0.19f), $"{g.Now} at {g.At}, door {p.Door:0.00}, frame {i}");
            }
            Assert.That(opened, "it opened");
            Assert.That(left, Is.EqualTo(2), "both got out again");
            Assert.That(p.Door, Is.EqualTo(0f), "and it's shut");
            Assert.That(idle.Now, Is.EqualTo(Doing.Free));
        }

        /// <summary>Where the eyes of somebody are who sees through them, as DenRoom does it.</summary>
        static Vector3 Eye(Guest g, Gaze gaze, Stance body, float t)
        {
            body.Take(g, t, 0f, new Vector3(g.At.x, 1.1f, g.At.y) + gaze.Way * 3f);
            return gaze.Eye(new Vector3(g.At.x, 0f, g.At.y) + Q.Axis(g.Turn, 0f, 1f, 0f) * body.At[(int)Limb.Head]);
        }

        static Vector2 Ahead(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

        [Test]
        public void ThroughYourOwnEyesYouEndUpLookingAtTheTv()
        {
            for (int seat = 0; seat < Floor.Seats.Length; seat++)
            {
                var p = new Party();
                var g = p.Guests[0];
                var gaze = new Gaze();
                var body = new Stance();
                g.At = Floor.Clear(new Vector2(-1.5f, -1.9f)); g.Set(Doing.Free);
                g.Go(Use.Seat, seat);
                gaze.Face(180f);
                Vector3 eye = Vector3.zero;
                bool pad = false;
                for (float t = 0f; t < 12f && g.Now != Doing.Linked && !(g.Now == Doing.Seated && g.Clock > 1f); t += Frame60)
                {
                    p.Share();
                    g.Step(Frame60, Vector2.zero, p, gaze.Yaw);
                    eye = Eye(g, gaze, body, t);
                    gaze.Step(g, Vector2.zero, eye, Frame60);
                    pad |= g.Now == Doing.Unpacking && gaze.Pitch > 35f;
                }
                int tv = Floor.Seats[seat].Tv;
                Vector3 to = tv >= 0 ? Floor.Tvs[tv].Screen : Floor.InGarage(Floor.Seats[seat].At) ? Pool.On(0, 0) : new Vector3(Floor.NookX, Floor.TableTop + 0.1f, Floor.NookZ);
                Assert.Greater(Vector3.Dot(gaze.Way, (to - eye).normalized), 0.985f, $"seat {seat}: from {eye} {gaze.Yaw} {gaze.Pitch}");
                Assert.AreEqual(Floor.Seats[seat].Plays, pad, "a look at the controller, if there is one");
            }
        }

        [Test]
        public void SittingDownTurnsYouToTheGameWhateverYourPlayerDoes()
        {
            for (int seat = 0; seat < Floor.Seats.Length; seat++)
            {
                var p = new Party();
                var g = p.Guests[0];
                var s = Floor.Seats[seat];
                g.At = s.From; g.Turn = s.Turn + 180f; g.Seat = seat; g.Goal = Use.Seat; g.Set(Doing.Sitting);
                var gaze = new Gaze();
                gaze.Face(s.Turn + 180f);
                var body = new Stance();
                Vector3 eye = Vector3.zero;
                for (float t = 0f; g.Now == Doing.Sitting; t += Frame60)
                {
                    eye = Eye(g, gaze, body, t);
                    gaze.Step(g, new Vector2(4f, -2f), eye, Frame60);
                    g.Step(Frame60, Vector2.zero, p, gaze.Yaw);
                }
                Vector3 to = s.Tv >= 0 ? Floor.Tvs[s.Tv].Screen : Floor.InGarage(Floor.Seats[seat].At) ? Pool.On(0, 0) : new Vector3(Floor.NookX, Floor.TableTop + 0.1f, Floor.NookZ);
                Assert.Greater(Vector3.Dot(gaze.Way, (to - eye).normalized), 0.985f, $"seat {seat}: from {eye} {gaze.Yaw} {gaze.Pitch}");
            }
        }

        [Test]
        public void FromTheBenchYouOnlyWatch()
        {
            int bench = System.Array.FindIndex(Floor.Seats, s => s.Kind == Rest.Couch && s.Tv < 0), red = System.Array.FindIndex(Floor.Seats, s => s.Kind == Rest.Stool);
            Assert.AreEqual(3, Floor.Seats.Count(s => s.Kind == Rest.Couch && s.Tv < 0 && !Floor.InGarage(s.At)));
            for (int seat = bench; seat < bench + 3; seat++)
            {
                var p = Seated(red, seat, red + 1);
                var g = p.Guests[1];
                Assert.AreEqual(Doing.Seated, g.Now); Assert.IsTrue(g.Benched); Assert.AreEqual(-1, g.Side); Assert.AreEqual(-1, g.Tv); Assert.AreEqual(-1, p.Port(g));
                Assert.IsFalse(p.Guests[0].Benched); Assert.AreEqual(0, GameTable.Sitting(p, 0)); Assert.AreEqual(2, GameTable.Sitting(p, 1), "the other two play");
                Assert.IsFalse(Floor.Blocked(Floor.Seats[seat].From)); Assert.IsTrue(Floor.InNook(g.At));
                g.StandUp(); Run(p, 3f);
                Assert.AreEqual(Doing.Free, g.Now); Assert.Less((g.At - Floor.Seats[seat].From).magnitude, 0.01f);
            }
        }

        [Test]
        public void TheNookIsAStepUpAndItsRailIsInTheWay()
        {
            Assert.AreEqual(Floor.NookUp, Floor.Ground(Floor.NookX, Floor.NookZ)); Assert.AreEqual(Floor.NookUp, Floor.Ground(0.7f, -Floor.Deep - 0.01f));
            foreach (float x in new[] { Floor.NookLeft - 0.2f, 0.7f, 3f }) Assert.AreEqual(0f, Floor.Ground(x, -Floor.Deep + 0.05f), $"in front of it at {x}");
            Assert.AreEqual(0f, Floor.Ground(-1.4f, -3f), "the hallway isn't");
            // Whoever walks in goes up without a jump, and whoever stands at the rail stays down.
            float was = 0f;
            for (float z = -2f; z > -2.8f; z -= 0.02f) { float now = Floor.Ground(0.7f, z, 0.12f); Assert.That(now - was, Is.InRange(0f, 0.013f), $"at {z}"); was = now; }
            Assert.AreEqual(Floor.NookUp, was);
            Assert.AreEqual(0f, Floor.Ground(3f, Floor.Clear(new Vector2(3f, -2.4f)).y, 0.12f));
            Assert.IsFalse(Floor.Open(new Vector2(3f, -1.95f), new Vector2(3f, -3.1f), Floor.Body)); Assert.IsTrue(Floor.Open(new Vector2(0.7f, -1.95f), new Vector2(0.7f, -2.9f), Floor.Body));
        }

        [Test]
        public void WhoeverSitsCanLookRoundButNotRightBehind()
        {
            var p = new Party();
            var g = p.Guests[0];
            g.Resume(5); g.Set(Doing.Seated); g.Clock = 5f;
            var gaze = new Gaze();
            gaze.Face(g.Turn);
            for (int i = 0; i < 300; i++) gaze.Step(g, new Vector2(2f, -1f), new Vector3(g.At.x, 1.2f, g.At.y), Frame60);
            Assert.AreEqual(Gaze.Round, Mathf.DeltaAngle(g.Turn, gaze.Yaw), 3f);
            Assert.AreEqual(-Gaze.Steepest, gaze.Pitch, 0.01f);
            for (int i = 0; i < 120; i++) gaze.Step(g, Vector2.zero, new Vector3(g.At.x, 1.2f, g.At.y), Frame60);
            Assert.AreEqual(Gaze.Round, Mathf.DeltaAngle(g.Turn, gaze.Yaw), 3f, "and stays that way");
        }

        [Test]
        public void WhoeverWalksBackwardsStillFacesWhereTheyLook()
        {
            var p = new Party();
            var g = p.Guests[0];
            g.At = new Vector2(-1f, 0f); g.Turn = 0f; g.Set(Doing.Free);
            for (int i = 0; i < 30; i++) g.Step(Frame60, Ahead(90f), p, 90f);
            float x = g.At.x, steps = g.Steps;
            Assert.Greater(x, -0.6f);
            Assert.AreEqual(90f, g.Turn, 0.1f);
            for (int i = 0; i < 30; i++) g.Step(Frame60, -Ahead(90f), p, 90f);
            Assert.Less(g.At.x, x);
            Assert.AreEqual(90f, g.Turn, 0.1f);
            Assert.Less(g.Steps, steps, "their legs go the other way round");
        }

        [Test]
        public void NobodysEyesEndUpInAWall()
        {
            var p = new Party();
            var g = p.Guests[0];
            var gaze = new Gaze();
            var body = new Stance();
            for (float yaw = 0f; yaw < 360f; yaw += 30f)
                foreach (float down in new[] { 6f, Gaze.Steepest })
                foreach (var from in new[] { new Vector2(-1f, -0.4f), new Vector2(1.7f, 1f), new Vector2(-1.9f, 1.4f), new Vector2(-1.5f, -2f), new Vector2(1.2f, -2f), new Vector2(-0.24f, -3.1f), new Vector2(0.7f, -4.15f), new Vector2(3.1f, -3.4f), new Vector2(3.1f, -2.1f), new Vector2(-1.4f, -3.5f), new Vector2(-1.4f, -6f), new Vector2(-3.4f, -5.07f), new Vector2(-4.6f, -4.07f), new Vector2(-2.6f, 1f), new Vector2(-3.6f, 1f), new Vector2(-4.2f, -1f) })
                {
                    g.At = Floor.Clear(from); g.Turn = yaw; g.Set(Doing.Free);
                    gaze.Face(yaw);
                    gaze.Pitch = down;
                    for (int i = 0; i < 150; i++)
                    {
                        g.Step(Frame60, Ahead(yaw), p, yaw);
                        Vector3 eye = Eye(g, gaze, body, i * Frame60);
                        Assert.IsFalse(Floor.Blocked(new Vector2(eye.x, eye.z), 0.04f), $"{eye} from {from} going {yaw}, looking {down} down");
                    }
                }
        }

        [Test]
        public void LookingDownYouDontLookIntoYourOwnCollar()
        {
            for (float pitch = 0f; pitch <= Gaze.Steepest; pitch += 5f)
                foreach (float low in new[] { 0f, 1f })
                {
                    var g = new Guest { At = Vector2.zero, Turn = 0f, Now = Doing.Free, Low = low };
                    var gaze = new Gaze { Pitch = pitch };
                    var body = new Stance();
                    Vector3 eye = Eye(g, gaze, body, 2f);
                    // The front of the opening, in the widest top. The picture is 70 degrees high.
                    Vector3 to = body.At[(int)Limb.Chest] + body.Turn[(int)Limb.Chest] * new Vector3(0f, Frame.Neck - 0.03f, 0.06f) - eye;
                    float down = Mathf.Atan2(-to.y, to.z) * Mathf.Rad2Deg;
                    Assert.Greater(down, pitch + 35f, $"{pitch} degrees down, {low} low");
                }
        }

        [Test]
        public void TheNookIsOnlySeenThroughItsOpening()
        {
            Vector3 table = new Vector3(Floor.NookX, 0.6f, Floor.NookZ);
            Assert.IsTrue(Floor.Sees(new Vector3(Floor.NookX, 1.1f, 0f), table));
            Assert.IsTrue(Floor.Sees(table, new Vector3(Floor.NookX, 1.1f, 0f)));
            Assert.IsFalse(Floor.Sees(new Vector3(-2.8f, 1.1f, -2.2f), table));
            Assert.IsTrue(Floor.Sees(new Vector3(-2.8f, 1.1f, -2.2f), Floor.Tvs[0].Screen));
        }

        /// <summary>Where DenRoom sees the room from, turned that far and that much higher, with one of ours there.</summary>
        static void Turned(float yaw, float rise, Vector2 who, float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(34.3f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg, 30f, 62f);
            at = new Vector3(0.45f + who.x * 0.14f, 2.35f, -5.75f + who.y * 0.06f); look = new Vector3(0.25f + who.x * 0.20f, 0.65f, 0.6f + who.y * 0.06f);
            if (yaw != 0f || rise != 0f) Lookout.Orbit(ref at, ref look, ref fov, who, -5.95f, yaw, rise, Floor.Tall - Lookout.Under);
            float aside = Lookout.Aside(at, look, fov, aspect, Lookout.Front(-Floor.Wide), new[] { who }, 1);
            at.x += aside; look.x += aside;
            Lookout.Keep(ref at, ref look, fov, aspect, Lookout.Front(-Floor.Wide));
        }

        /// <summary>The way through a spot of the picture, -1 to 1 from the left and from the bottom.</summary>
        static Vector3 Through(Vector3 at, Vector3 look, float fov, float aspect, float x, float y)
        {
            Vector3 ahead = (look - at).normalized, right = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, right);
            float half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            return ahead + right * (x * half * aspect) + up * (y * half);
        }

        static readonly Vector2[] Around = { new Vector2(-2.7f, -2.1f), new Vector2(2.0f, -2.1f), new Vector2(-2.6f, -1.25f), new Vector2(0f, -0.4f), new Vector2(-2.3f, 1.4f), new Vector2(2.4f, 1.5f) };

        [Test]
        public void HoweverTheRoomIsTurnedYouNeverSeePastItsWalls()
        {
            foreach (float aspect in new[] { 4f / 3f, 1.6f, 16f / 9f, 21f / 9f })
                foreach (var who in Around)
                    for (float rise = -1.1f; rise < 0.8f; rise += 0.37f)
                        for (float yaw = -180f; yaw < 180f; yaw += 2f)
                        {
                            Turned(yaw, rise, who, aspect, out var at, out var look, out float fov);
                            string where = $"turned {yaw}, {rise} higher, {aspect:0.00} wide, for {who}: from {at} to {look}";
                            Assert.That(at.x, Is.InRange(-Floor.Wide, Floor.RightWall), where);
                            Assert.That(at.y, Is.LessThan(Floor.Tall), where);
                            Assert.That(at.z, Is.LessThan(Floor.Deep), where);
                            if (at.z > Lookout.Shut) continue; // it's inside, and all the walls are there
                            for (int i = 0; i < 16; i++) // round the edge of the picture
                            {
                                float along = i % 4 * 0.5f - 1f;
                                Vector3 way = i < 4 ? Through(at, look, fov, aspect, along, -1f) : i < 8 ? Through(at, look, fov, aspect, 1f, along) : i < 12 ? Through(at, look, fov, aspect, -along, 1f) : Through(at, look, fov, aspect, -1f, -along);
                                Assert.That(way.z, Is.GreaterThan(0f), where);
                                if (at.z > -Floor.Deep) continue; // in the gap itself
                                Vector3 gap = at + way * ((-Floor.Deep - at.z) / way.z);
                                Assert.That(gap.x, Is.InRange(-Floor.Wide - 0.01f, Floor.RightWall + 0.01f), where);
                                Assert.That(gap.y, Is.InRange(-0.01f, Floor.Tall + 0.01f), where);
                            }
                        }
        }

        [Test]
        public void WhoeverStandsByTheMissingWallStaysInThePicture()
        {
            foreach (var who in new[] { Around[0], Around[1], Around[2] })
                for (float yaw = 5f; yaw <= 60f; yaw += 1f)
                {
                    float turn = who.x < 0f ? -yaw : yaw; // towards their side
                    Turned(turn, 0f, who, 16f / 9f, out var at, out var look, out float fov);
                    Vector3 to = new Vector3(who.x, 0.7f, who.y) - at, ahead = (look - at).normalized, right = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, right);
                    float far = Vector3.Dot(to, ahead), half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
                    string where = $"turned {turn}, {who}: from {at} to {look}";
                    Assert.That(far, Is.GreaterThan(0f), where);
                    Assert.That(Mathf.Abs(Vector3.Dot(to, right) / far), Is.LessThan(half * 16f / 9f * 0.96f), where);
                    Assert.That(Mathf.Abs(Vector3.Dot(to, up) / far), Is.LessThan(half), where);
                }
        }

        [Test]
        public void TheBedroomsPictureEndsAtItsWalls()
        {
            foreach (float aspect in new[] { 1f, 4f / 3f, 1.6f, 16f / 9f, 21f / 9f, 32f / 9f })
            {
                Lookout.Bed(aspect, out var at, out var look, out float fov);
                Assert.That(at.z, Is.LessThan(Floor.BedNear), "from outside, where its near wall is missing");
                for (int i = 0; i < 4; i++)
                {
                    Vector3 way = Through(at, look, fov, aspect, i % 2 * 2f - 1f, i / 2 * 2f - 1f), gap = at + way * ((Floor.BedNear - at.z) / way.z);
                    Assert.That(gap.x, Is.InRange(Floor.BedLeft - 0.01f, Floor.BedRight + 0.01f), $"{aspect:0.00} wide");
                    Assert.That(gap.y, Is.InRange(-0.01f, Floor.BedTall + 0.01f), $"{aspect:0.00} wide");
                }
                if (aspect > 2f) continue;
                float half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
                for (float x = Floor.BedLeft + 0.3f; x < Floor.BedRight - 0.2f; x += 0.2f)
                    for (float z = Floor.BedNear + 0.3f; z < Floor.BedFar - 0.2f; z += 0.2f)
                    {
                        // Whoever is in there, wherever they stand.
                        Vector3 to = new Vector3(x, 0.7f, z) - at, ahead = (look - at).normalized, right = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, right);
                        float far = Vector3.Dot(to, ahead);
                        Assert.That(Mathf.Abs(Vector3.Dot(to, right) / far), Is.LessThan(half * aspect), $"{aspect:0.00} wide, at {x}, {z}");
                        Assert.That(Mathf.Abs(Vector3.Dot(to, up) / far), Is.LessThan(half), $"{aspect:0.00} wide, at {x}, {z}");
                    }
            }
        }

        /// <summary>Where DenRoom sees the kitchen, the hallway, the bedroom or the nook from, turned that far, with one of ours there.</summary>
        static void Next(string room, float yaw, float rise, Vector2 who, float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            bool turned = yaw != 0f || rise != 0f;
            var ours = new[] { who };
            if (room == "kitchen")
            {
                Lookout.Cook(aspect, out at, out look, out fov);
                if (turned) Lookout.Turn(ref at, ref look, ref fov, aspect, 0f, ours, 1, yaw, rise, Lookout.InKitchen);
                Lookout.Keep(ref at, ref look, fov, aspect, Lookout.Front(Floor.KitchenLeft));
            }
            else if (room == "bedroom")
            {
                Lookout.Bed(aspect, out at, out look, out fov);
                if (turned) Lookout.Turn(ref at, ref look, ref fov, aspect, 0f, ours, 1, yaw, rise, Lookout.InBedroom);
                Lookout.Keep(ref at, ref look, fov, aspect, Lookout.Bedroom);
            }
            else if (room == "nook")
            {
                Lookout.Nook(aspect, out at, out look, out fov);
                Lookout.Turn(ref at, ref look, ref fov, aspect, 180f, ours, 1, yaw, rise, Lookout.InNook);
            }
            else
            {
                at = look = new Vector3((Floor.HallLeft + Floor.HallRight) / 2f, 1.7f, (Floor.HallEnd - Floor.Deep) / 2f); fov = 40f;
                Lookout.Turn(ref at, ref look, ref fov, aspect, null, ours, 1, yaw, rise, Lookout.InHall);
            }
        }

        static readonly (string room, Vector2 who)[] NextDoor =
        {
            ("kitchen", new Vector2(-3.5f, 1.0f)), ("kitchen", new Vector2(-3.9f, -0.6f)), ("kitchen", new Vector2(-4.0f, -1.2f)),
            ("hall", new Vector2(-1.4f, -2.8f)), ("hall", new Vector2(-1.65f, -3.5f)), ("hall", new Vector2(-1.4f, -6.5f)),
            ("nook", new Vector2(0.67f, -2.65f)), ("nook", new Vector2(-0.24f, -3.1f)), ("nook", new Vector2(0.72f, -4.18f)), ("nook", new Vector2(2.2f, -3.63f)), ("nook", new Vector2(3.7f, -3.0f)),
            ("bedroom", new Vector2(-2.3f, -4.57f)), ("bedroom", new Vector2(-3.8f, -5.47f)), ("bedroom", new Vector2(-5.2f, -6.87f)),
        };

        [Test]
        public void UpOnTheScreenIsTheSameWayInEveryRoom()
        {
            foreach (var (room, who) in NextDoor)
                foreach (float aspect in new[] { 4f / 3f, 16f / 9f, 21f / 9f })
                    for (float yaw = -180f; yaw <= 180f; yaw += 5f)
                    {
                        Next(room, yaw, 0f, who, aspect, out var at, out var look, out _);
                        float ahead = Mathf.Atan2(look.x - at.x, look.z - at.z) * Mathf.Rad2Deg;
                        Assert.That(Mathf.Abs(Mathf.DeltaAngle(ahead, yaw)), Is.LessThan(3f), $"the {room} turned {yaw}: from {at} to {look}");
                    }
        }

        [Test]
        public void TheOtherRoomsAreTurnedInsideTheirWalls()
        {
            foreach (var (room, who) in NextDoor)
                foreach (float rise in new[] { -1.1f, 0f, 0.75f })
                    for (float yaw = -180f; yaw <= 180f; yaw += 4f)
                    {
                        Next(room, yaw, rise, who, 16f / 9f, out var at, out var look, out float fov);
                        string where = $"the {room} turned {yaw}, {rise} higher, for {who}: from {at} to {look}";
                        var walls = room == "kitchen" ? Lookout.InKitchen : room == "bedroom" ? Lookout.InBedroom : room == "nook" ? Lookout.InNook : Lookout.InHall;
                        Assert.That(at.x, Is.InRange(walls.Left - 0.01f, walls.Right + 0.01f), where);
                        Assert.That(at.y, Is.InRange(0.89f, (room == "nook" && Mathf.Abs(yaw) > 160f ? 2.25f : walls.Roof) + 0.01f), where); // that one is out in the living room
                        Assert.That(at.z, Is.LessThan(walls.Far + 0.01f), where);
                        if (room == "hall" || room == "nook" || Mathf.Abs(yaw) >= 20f) Assert.That(at.z, Is.GreaterThan(walls.Near - 0.01f), where); // before that it's outside, where the near wall is missing
                        Vector3 to = new Vector3(who.x, 0.85f, who.y) - at, ahead = (look - at).normalized, right = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, right);
                        float far = Vector3.Dot(to, ahead), half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
                        Assert.That(far, Is.GreaterThan(0f), where);
                        Assert.That(Mathf.Abs(Vector3.Dot(to, right) / far), Is.LessThan(half * 16f / 9f), where);
                        Assert.That(Mathf.Abs(Vector3.Dot(to, up) / far), Is.LessThan(half), where);
                    }
        }

        [Test]
        public void ArrangingTheBedroomShowsAllOfItsFloor()
        {
            foreach (float aspect in new[] { 4f / 3f, 1.6f, 16f / 9f, 21f / 9f })
            {
                Lookout.Above(aspect, out var at, out var look, out float fov);
                Vector3 ahead = (look - at).normalized, right = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, right);
                float half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
                foreach (float x in new[] { Floor.BedLeft, Floor.BedRight })
                    foreach (float z in new[] { Floor.BedNear, Floor.BedFar })
                    {
                        Vector3 to = new Vector3(x, 0f, z) - at;
                        float far = Vector3.Dot(to, ahead);
                        Assert.That(Mathf.Abs(Vector3.Dot(to, right) / far), Is.LessThan(half * aspect), $"{aspect:0.00} wide, at {x}, {z}");
                        Assert.That(Vector3.Dot(to, up) / far, Is.InRange(-half * 0.8f, half), $"{aspect:0.00} wide, at {x}, {z}");
                    }
            }
        }

        [Test]
        public void TheRoomsOwnPictureStaysAsItWas()
        {
            Vector3 at = new Vector3(0.45f, 2.35f, -5.75f), look = new Vector3(0.25f, 0.65f, 0.6f), was = at, saw = look;
            Lookout.Keep(ref at, ref look, 42f, 16f / 9f, Lookout.Front(-Floor.Wide));
            Assert.That((at - was).magnitude, Is.LessThan(0.4f), "nearly");
            Assert.That(Vector3.Dot((look - at).normalized, (saw - was).normalized), Is.GreaterThan(0.999f));
            was = at = new Vector3(2.6f, 2.35f, -1.3f); saw = look = new Vector3(-0.3f, 0.75f, 0.2f);
            Lookout.Keep(ref at, ref look, 51f, 16f / 9f, Lookout.Front(-Floor.Wide));
            Assert.That(at == was && look == saw, "from the inside it's left alone");
        }

        [Test]
        public void TheBarIsOnTheLivingRoomsSideAndLooksIntoTheKitchen()
        {
            foreach (var s in Floor.Seats)
            {
                if (s.Kind != Rest.Bar) continue;
                Vector3 eye = new Vector3(s.At.x, Floor.BarHeight + 0.62f, s.At.y);
                Assert.IsFalse(Floor.InKitchen(s.At)); Assert.IsFalse(Floor.InKitchen(s.From));
                Assert.IsTrue(Floor.Sees(eye, Floor.MicroPlate + Vector3.up * 0.2f), $"the microwave from {eye}");
                Assert.IsTrue(Floor.Sees(eye, Floor.Tvs[0].Screen), "and the big TV, over their shoulder");
                Assert.IsTrue(Floor.Sees(eye, Floor.Tvs[1].Screen));
            }
        }

        [Test]
        public void WallsAndFurnitureHold()
        {
            var p = new Party();
            var g = p.Guests[0];
            g.At = new Vector2(-1f, 0.9f); g.Set(Doing.Free);
            var r = new System.Random(5);
            Vector2 way = Vector2.right;
            for (int i = 0; i < 20000; i++)
            {
                if (i % 40 == 0) { float a = (float)r.NextDouble() * 6.28f; way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
                g.Step(Frame60, way, p);
                Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.05f), $"inside something at {g.At}");
            }
        }

        [Test]
        public void ArmsAndLegsStayInTheirJoints()
        {
            var pose = new Stance();
            var p = new Party();
            var g = p.Guests[0];
            void Check(string when)
            {
                for (float t = 0f; t < 8f; t += 0.21f)
                {
                    pose.Take(g, t, 0.7f, Floor.Tvs[Mathf.Max(0, Floor.Seats[g.Seat].Tv)].Screen);
                    Joint(Limb.ArmL, Limb.ForeL, Frame.Arm); Joint(Limb.ArmR, Limb.ForeR, Frame.Arm); Joint(Limb.ForeL, Limb.HandL, Frame.Fore); Joint(Limb.ForeR, Limb.HandR, Frame.Fore);
                    Joint(Limb.ThighL, Limb.ShinL, Frame.Thigh); Joint(Limb.ThighR, Limb.ShinR, Frame.Thigh); Joint(Limb.ShinL, Limb.FootL, Frame.Shin); Joint(Limb.ShinR, Limb.FootR, Frame.Shin);
                    for (int i = 0; i < Frame.Limbs; i++)
                    {
                        Assert.IsFalse(float.IsNaN(pose.At[i].x + pose.At[i].y + pose.Turn[i].w), $"{(Limb)i} is nowhere: {when}");
                        Assert.Greater(pose.At[i].y, 0.03f, $"{(Limb)i} is in the floor: {when}");
                    }
                }
                void Joint(Limb a, Limb b, float length)
                {
                    Vector3 end = pose.At[(int)a] + pose.Turn[(int)a] * new Vector3(0f, -length, 0f);
                    Assert.Less((end - pose.At[(int)b]).magnitude, 0.004f, $"{b} came off {a}: {when}");
                }
            }
            foreach (Doing d in System.Enum.GetValues(typeof(Doing)))
                for (int seat = 0; seat < Floor.Seats.Length; seat++)
                    for (float c = 0f; c < 2.1f; c += 0.15f)
                    {
                        g.Seat = seat; g.Now = d; g.Clock = c; g.Pace = 1.5f; g.Steps = c * 2f; g.Mood = 0f; g.At = Floor.Seats[seat].At; g.Turn = Floor.Seats[seat].Turn;
                        Check($"{d} in seat {seat} at {c:0.00}s");
                    }
            g.Now = Doing.Linked; g.Mood = 1f; Check("cheering");
            g.Mood = -1f; Check("sulking");
        }

        [Test]
        public void NobodyFallsApartWhileFacingOff()
        {
            var pose = new Stance();
            foreach (Taunt taunt in System.Enum.GetValues(typeof(Taunt)))
                for (int side = 0; side < 2; side++)
                    for (float t = 0f; t < FaceOff.Total; t += 1f / 45f)
                    {
                        pose.Take(side, t, taunt, new Vector3(0.4f, -0.5f, 1.7f));
                        for (Limb a = Limb.ArmL; a <= Limb.ShinR; a++)
                        {
                            if (a >= Limb.HandL && a < Limb.ThighL) continue;
                            float length = a < Limb.ForeL ? Frame.Arm : a < Limb.HandL ? Frame.Fore : a < Limb.ShinL ? Frame.Thigh : Frame.Shin;
                            Vector3 end = pose.At[(int)a] + pose.Turn[(int)a] * new Vector3(0f, -length, 0f);
                            Assert.Less((end - pose.At[(int)a + 2]).magnitude, 0.004f, $"{a + 2} came off: {taunt}, side {side}, {t:0.00}s");
                        }
                        for (int i = 0; i < Frame.Limbs; i++) Assert.Greater(pose.At[i].y, 0.03f, $"{(Limb)i} is in the floor: {taunt}, side {side}, {t:0.00}s");
                    }
        }

        static string Name(int i) => i < Frame.Limbs ? ((Limb)i).ToString() : ((Rig.Bone)i).ToString();

        [Test]
        public void ArmsGetThinnerOrGoAwayInOnePiece()
        {
            var pose = new Stance();
            var at = new Vector3[Rig.Count]; var size = new Vector3[Rig.Count]; var turn = new Quaternion[Rig.Count];
            pose.Loom(1.3f, 0.2f, 0f, new Vector3(0f, -0.4f, 1f), true, false);
            pose.Slim = 0.7f;
            Rig.Solve(pose, at, turn, size);
            for (int i = 0; i < Rig.Count; i++)
            {
                bool arm = i == (int)Limb.ArmR || i == (int)Limb.ForeR || i == (int)Limb.HandR || i >= (int)Rig.Bone.ShoulderL && i <= (int)Rig.Bone.WristR && (i - (int)Rig.Bone.ShoulderL) % 2 == 1;
                Assert.AreEqual(arm, size[i].x < 0.99f, $"{Name(i)} is {size[i].x} wide");
                Assert.GreaterOrEqual(size[i].x, 0.7f - 1e-5f, Name(i));
            }

            Rig.Unarm(at, turn, size);
            for (int side = 0; side < 2; side++)
            {
                Vector3 seam = at[(int)Limb.ArmL + side];
                Assert.Less((seam - pose.At[(int)Limb.ArmL + side]).magnitude, 0.09f, "that's not where the sleeve is sewn on");
                foreach (int i in new[] { (int)Limb.ArmL, (int)Limb.ForeL, (int)Limb.HandL, (int)Rig.Bone.UpperL, (int)Rig.Bone.TwistL, (int)Rig.Bone.ElbowL, (int)Rig.Bone.WristL })
                {
                    Assert.AreEqual(0f, size[i + side].magnitude, 1e-6f, $"{Name(i + side)} is left over");
                    Assert.AreEqual(0f, (at[i + side] - seam).magnitude, 1e-6f, $"{Name(i + side)} is somewhere else");
                }
                Assert.Greater(size[(int)Rig.Bone.ShoulderL + side].magnitude, 1f, "the shirt's own side of the seam has to stay");
            }
        }

        [Test]
        public void TheSkinBendsHalfwayBetweenTheLimbs()
        {
            var pose = new Stance();
            var at = new Vector3[Rig.Count]; var size = new Vector3[Rig.Count]; var turn = new Quaternion[Rig.Count];

            // Standing as the meshes were made, no bone has gone anywhere.
            for (int i = 0; i < Frame.Limbs; i++) { pose.At[i] = Rig.RestAt[i]; pose.Turn[i] = Rig.RestTurn[i]; }
            Rig.Solve(pose, at, turn, size);
            for (int i = 0; i < Rig.Count; i++)
            {
                Assert.Less((at[i] - Rig.RestAt[i]).magnitude, 1e-5f, $"{Name(i)} isn't where the mesh has it");
                Assert.Less(Quaternion.Angle(turn[i], Rig.RestTurn[i]), 0.1f, $"{Name(i)} is turned");
                if (i < Frame.Limbs) Assert.AreEqual(1f, size[i].y, $"{(Limb)i}");
            }

            foreach (Taunt taunt in System.Enum.GetValues(typeof(Taunt)))
                for (int side = 0; side < 2; side++)
                    for (float t = 0f; t < FaceOff.Total; t += 1f / 15f)
                    {
                        pose.Take(side, t, taunt, new Vector3(0.4f, -0.5f, 1.7f));
                        Rig.Solve(pose, at, turn, size);
                        string when = $"{taunt}, side {side}, {t:0.00}s";
                        for (int i = 0; i < Rig.Count; i++)
                        {
                            Assert.IsFalse(float.IsNaN(at[i].x + at[i].y + at[i].z + turn[i].x + turn[i].y + turn[i].z + turn[i].w), $"{Name(i)} is nowhere: {when}");
                            Assert.AreEqual(1f, turn[i].x * turn[i].x + turn[i].y * turn[i].y + turn[i].z * turn[i].z + turn[i].w * turn[i].w, 1e-3f, $"{Name(i)}: {when}");
                        }
                        Halfway(Limb.Hips, Rig.Bone.Waist, Limb.Chest); Halfway(Limb.Chest, Rig.Bone.Neck, Limb.Head);
                        Halfway(Limb.ArmL, Rig.Bone.ElbowL, Limb.ForeL); Halfway(Limb.ArmR, Rig.Bone.ElbowR, Limb.ForeR); Halfway(Limb.ForeL, Rig.Bone.WristL, Limb.HandL); Halfway(Limb.ForeR, Rig.Bone.WristR, Limb.HandR);
                        Halfway(Limb.ThighL, Rig.Bone.KneeL, Limb.ShinL); Halfway(Limb.ThighR, Rig.Bone.KneeR, Limb.ShinR); Halfway(Limb.ShinL, Rig.Bone.AnkleL, Limb.FootL); Halfway(Limb.ShinR, Rig.Bone.AnkleR, Limb.FootR);

                        void Halfway(Limb a, Rig.Bone bone, Limb b)
                        {
                            Quaternion one = Off((int)a), half = Off((int)bone), two = Off((int)b);
                            Assert.AreEqual(Quaternion.Angle(one, half), Quaternion.Angle(half, two), 0.5f, $"{bone} leans to one side: {when}");
                            Assert.AreEqual(at[(int)b], at[(int)bone], $"{bone} isn't in the joint: {when}");
                        }
                    }

            // How far a bone has turned since the mesh was made.
            Quaternion Off(int i) { var r = Rig.RestTurn[i]; return turn[i] * new Quaternion(-r.x, -r.y, -r.z, r.w); }
        }

        [Test]
        public void TheyEndUpNoseToNoseWhateverTheyWear()
        {
            var pose = new Stance();
            foreach (float head in new[] { 0.158f, 0.167f, 0.255f, 0.297f }) // bare, a nose, a wizard's hat, and a shark's snout
                for (int side = 0; side < 2; side++)
                {
                    float last = float.MaxValue;
                    for (float t = FaceOff.March; t < FaceOff.Total; t += 1f / 60f)
                    {
                        FaceOff.Place(side, t, FaceOff.Front(head), out Vector3 at, out float turn);
                        pose.Take(side, t, Taunt.Folded, Vector3.forward);
                        Vector3 neck = at + Q.Axis(turn, 0f, 1f, 0f) * pose.At[(int)Limb.Head];
                        float gap = Mathf.Abs(neck.x) - head; // from their front to the spot where they meet
                        Assert.IsTrue(side == 0 ? neck.x < 0f : neck.x > 0f, "went right through the other one");
                        Assert.Greater(gap, -0.012f, $"their heads are inside each other at {t:0.00}s");
                        if (t < FaceOff.Clash) { Assert.Less(gap, last + 0.02f, "walks backwards"); last = gap; }
                        if (t > FaceOff.Clash + 0.6f) Assert.Less(gap, 0.02f, $"they never touch, at {t:0.00}s");
                    }
                }
        }

        [Test]
        public void TheFaceOffIsOverInTimeAndBeginsAndEndsInTheDark()
        {
            Assert.Greater(FaceOff.Blue, FaceOff.Red); Assert.Greater(FaceOff.March, FaceOff.Blue); Assert.Greater(FaceOff.Clash, FaceOff.March); Assert.Greater(FaceOff.Out, FaceOff.Clash + 2f, "no time to enjoy it");
            Assert.Less(FaceOff.Total, 8f, "that's long, before every match");
            Assert.AreEqual(1f, FaceOff.Dark(0f)); Assert.AreEqual(1f, FaceOff.Dark(FaceOff.Total), "the next game is set up behind it");
            for (float t = FaceOff.Red; t < FaceOff.Out; t += 0.05f) Assert.AreEqual(0f, FaceOff.Dark(t), $"at {t:0.00}s");
            foreach (float aspect in new[] { 1.25f, 1.78f, 2.4f, 3.6f })
                for (float t = 0f; t < FaceOff.Total; t += 0.02f)
                {
                    FaceOff.Camera(t, aspect, 0f, out Vector3 at, out Vector3 look, out float fov, out _);
                    // A head, or both of them, in the picture from chin to crown.
                    float half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), far = -at.z;
                    float Up(float y) => ((y - at.y) / far - (look.y - at.y) / far) / half;
                    Assert.Less(at.z, -1f, "in their faces");
                    if (FaceOff.Flash(t) > 0.3f) continue; // it jumps back from close by, and there's nothing to be seen yet
                    Assert.Less(Up(1.33f), 1.08f, $"their head is cut off at {t:0.00}s, {aspect} wide");
                    Assert.Greater(Up(0.98f), -0.6f, $"nothing but hair at {t:0.00}s, {aspect} wide");
                }
        }

        [Test]
        public void TheyNeverShowOffInTheSameWay()
        {
            var seen = new HashSet<(Taunt, Taunt)>();
            for (int seed = 0; seed < 500; seed++)
            {
                Taunt red = FaceOff.Shows(0, seed), blue = FaceOff.Shows(1, seed);
                Assert.AreNotEqual(red, blue);
                Assert.IsTrue(System.Enum.IsDefined(typeof(Taunt), red) && System.Enum.IsDefined(typeof(Taunt), blue));
                seen.Add((red, blue));
            }
            Assert.AreEqual(12, seen.Count, "every pair comes up some time");
        }

        static readonly Entrance[] own = System.Array.FindAll((Entrance[])System.Enum.GetValues(typeof(Entrance)), e => e != Entrance.Classic);

        /// <summary>One frame of somebody's own entrance: where the camera, the body and everything on it are.</summary>
        static Act On(Entrance e, int side, float t, Stance pose, float aspect = 1.7778f, float tall = 0f)
        {
            Act a = Entrances.Show(e, side, t, aspect, tall);
            pose.Take(e, side, t, Quaternion.Inverse(a.Turn) * (a.Eye - a.At - a.Turn * new Vector3(0f, 1.1f, 0f)));
            return a;
        }

        [Test]
        public void NobodyFallsApartWhileComingOnInTheirOwnWay()
        {
            var pose = new Stance();
            var at = new Vector3[Rig.Count]; var size = new Vector3[Rig.Count]; var turn = new Quaternion[Rig.Count];
            foreach (Entrance e in own)
                for (int side = 0; side < 2; side++)
                    for (float t = 0f; t <= Entrances.Long(e); t += 1f / 45f)
                    {
                        Act a = On(e, side, t, pose);
                        string when = $"{e}, side {side}, {t:0.00}s";
                        for (Limb l = Limb.ArmL; l <= Limb.ShinR; l++)
                        {
                            if (l >= Limb.HandL && l < Limb.ThighL) continue;
                            float length = l < Limb.ForeL ? Frame.Arm : l < Limb.HandL ? Frame.Fore : l < Limb.ShinL ? Frame.Thigh : Frame.Shin;
                            Vector3 end = pose.At[(int)l] + pose.Turn[(int)l] * new Vector3(0f, -length, 0f);
                            Assert.Less((end - pose.At[(int)l + 2]).magnitude, 0.004f, $"{l + 2} came off: {when}");
                        }
                        if (a.Here) for (int i = 0; i < Frame.Limbs; i++) Assert.Greater((a.At + a.Turn * pose.At[i]).y, 0.03f, $"{(Limb)i} is in the floor: {when}");
                        Rig.Solve(pose, at, turn, size);
                        for (int i = 0; i < Rig.Count; i++) Assert.AreEqual(1f, turn[i].x * turn[i].x + turn[i].y * turn[i].y + turn[i].z * turn[i].z + turn[i].w * turn[i].w, 1e-3f, $"{Name(i)}: {when}");
                    }
        }

        [Test]
        public void TheirOwnEntrancesAreSmooth()
        {
            const float dt = 1f / 240f;
            foreach (Entrance e in own)
            {
                Stance pose = new Stance();
                var was = new Vector3[Frame.Limbs]; Vector3 eye = default; bool there = false;
                for (float t = 0f; t <= Entrances.Long(e); t += dt)
                {
                    Act a = On(e, 0, t, pose);
                    Assert.Less((a.Eye - eye).magnitude / dt, t == 0f ? float.MaxValue : 12f, $"the camera jumps: {e}, {t:0.000}s");
                    eye = a.Eye;
                    for (int i = 0; i < Frame.Limbs; i++)
                    {
                        Vector3 now = a.At + a.Turn * pose.At[i];
                        if (there && a.Here) Assert.Less((now - was[i]).magnitude / dt, 22f, $"{(Limb)i} jumps: {e}, {t:0.000}s");
                        was[i] = now;
                    }
                    there = a.Here;
                }
            }
        }

        [Test]
        public void TheirOwnEntrancesStayInThePicture()
        {
            var pose = new Stance();
            foreach (Entrance e in own)
                foreach (float aspect in new[] { 1.25f, 1.78f, 2.4f, 3.6f })
                    for (float t = 0f, gone = 0f; t <= Entrances.Long(e); t += 0.02f)
                    {
                        Act a = On(e, 0, t, pose, aspect), other = Entrances.Show(e, 1, t, aspect, 0f);
                        string when = $"{e}, {t:0.00}s, {aspect} wide";
                        Assert.Less((new Vector3(-a.Eye.x, a.Eye.y, a.Eye.z) - other.Eye).magnitude, 1e-4f, "the other side has it the other way round: " + when);
                        Assert.Less((new Vector3(-a.At.x, a.At.y, a.At.z) - other.At).magnitude, 1e-4f, when);
                        Assert.AreEqual(a.Here, other.Here, when);
                        if (!a.Here) continue;
                        Vector3 ahead = (a.Look - a.Eye).normalized, across = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, across);
                        Vector3 head = a.At + a.Turn * (pose.At[(int)Limb.Head] + pose.Turn[(int)Limb.Head] * new Vector3(0f, 0.16f, 0f)) - a.Eye;
                        float half = Mathf.Tan(a.Fov * 0.5f * Mathf.Deg2Rad) * Vector3.Dot(head, ahead);
                        float high = (Mathf.Abs(Vector3.Dot(head, up)) + 0.16f) / half, wide = (Mathf.Abs(Vector3.Dot(head, across)) + 0.16f) / half / aspect;
                        if (high > 0.93f || wide > 1f) gone += 0.02f; // turning over in the air, say
                        Assert.Less(gone, 0.15f, "their head isn't in the picture: " + when);
                    }
        }

        [Test]
        public void EverybodyGetsTheTimeTheirEntranceTakes()
        {
            Assert.AreEqual(FaceOff.Total, FaceOff.Whole(Entrance.Classic, Entrance.Classic));
            for (float t = 0f; t < FaceOff.Total; t += 0.01f) Assert.AreEqual(t, FaceOff.When(t, Entrance.Classic, Entrance.Classic).T, 1e-5f, "it's as it always was");
            foreach (Entrance red in System.Enum.GetValues(typeof(Entrance)))
                foreach (Entrance blue in System.Enum.GetValues(typeof(Entrance)))
                {
                    float whole = FaceOff.Whole(red, blue), last = -1f; var seen = new float[2]; bool met = false;
                    Assert.Less(whole, 11f, "that's long, before every match");
                    const float dt = 0.005f;
                    for (float t = 0f; t < whole; t += dt)
                    {
                        var now = FaceOff.When(t, red, blue);
                        Assert.GreaterOrEqual(now.T, last - 1e-5f, "goes back in time"); last = now.T;
                        int alone = FaceOff.Alone(now.T);
                        if (alone < 0) { met = true; Assert.AreEqual(Entrance.Classic, now.Does); continue; }
                        Assert.IsFalse(met, "one after the other, and then both");
                        Assert.AreEqual(alone == 0 ? red : blue, now.Does);
                        if (now.Clock >= 0f) { Assert.AreEqual(seen[alone], now.Clock, 0.011f); seen[alone] += dt; }
                        Assert.LessOrEqual(now.Clock, Entrances.Long(now.Does) + 1e-3f);
                    }
                    Assert.AreEqual(Entrances.Long(red), seen[0], 0.02f); Assert.AreEqual(Entrances.Long(blue), seen[1], 0.02f);
                    Assert.AreEqual(FaceOff.Total, last, 0.01f);
                }
            Assert.AreEqual(Locker.All(Wear.Entrance).Length, System.Enum.GetValues(typeof(Entrance)).Length, "one in the wardrobe for each");
            foreach (Entrance e in System.Enum.GetValues(typeof(Entrance))) { Assert.IsNotEmpty(Entrances.About(e)); Assert.Less(Entrances.Named(e), Entrances.Long(e) - 0.8f, "no time to read their name"); }
        }

        [Test]
        public void ATrackGoesThroughItsKeysAndNoFurther()
        {
            var track = new Track(1, 0f, 0f, 0.2f, 1f, 0.3f, 1f, 0.9f, -0.5f, 1f, 0f);
            foreach (var (t, v) in new[] { (-1f, 0f), (0f, 0f), (0.2f, 1f), (0.25f, 1f), (0.3f, 1f), (0.9f, -0.5f), (1f, 0f), (5f, 0f) }) Assert.AreEqual(v, track.At(t), 1e-5f, $"at {t}");
            for (float t = 0f; t < 1f; t += 0.001f) { Assert.LessOrEqual(track.At(t), 1f + 1e-5f); Assert.GreaterOrEqual(track.At(t), -0.5f - 1e-5f); }
        }

        [Test]
        public void AMatchNeedsTheSameGamesFromBoth()
        {
            var b = new Ballot { Games = 27, Red = 0, Blue = 1 };
            Assert.IsFalse(b.Agreed, "nothing picked");
            b.Flip(0, 3); b.Flip(0, 26);
            Assert.IsFalse(b.Agreed);
            b.Flip(1, 3);
            Assert.IsFalse(b.Agreed, "one game is only wanted by player 1");
            Assert.AreEqual(1, b.Apart.Count);
            b.Flip(1, 26);
            Assert.IsTrue(b.Agreed);
            Assert.AreEqual(b.Picks[0], b.Both);
            b.Flip(1, 0);
            Assert.IsFalse(b.Agreed);
            b.Copy(1);
            Assert.IsTrue(b.Agreed);
            b.Set(3, b.Picks[0] ^ GameSet.Only(1) ^ GameSet.Only(2)); b.Blue = 3;
            Assert.IsFalse(b.Agreed, "it's between those two now");
            Assert.AreEqual(2, b.Apart.Count);
            b.Copy(3);
            Assert.IsTrue(b.Agreed);
            b.Flip(1, 5); b.Blue = -1;
            Assert.IsTrue(b.Agreed, "a bot has no say");
        }

        [TestCase(1), TestCase(63), TestCase(64), TestCase(65), TestCase(82), TestCase(GameSet.Most)]
        public void EveryGameIsPickedByItself(int games)
        {
            var b = new Ballot { Games = games, Red = 0, Blue = 1 };
            Assert.AreEqual(games, b.All.Count);
            for (int i = 0; i < games; i++)
            {
                b.Set(0, default); b.Flip(0, i);
                for (int k = 0; k < games; k++) Assert.AreEqual(k == i, b.Has(0, k), $"only {i} is on: {k}");
                Assert.AreEqual(1, b.Picks[0].Count);
                b.Flip(0, i);
                Assert.IsTrue(b.Picks[0].Empty);

                b.Set(0, b.All); b.Copy(1); b.Flip(1, i);
                for (int k = 0; k < games; k++) Assert.AreEqual(k != i, b.Has(1, k), $"only {i} is off: {k}");
                Assert.IsFalse(b.Agreed);
                Assert.AreEqual(GameSet.Only(i), b.Apart);
                Assert.AreEqual(games - 1, b.Both.Count, "the match, and the prize for it");
                Assert.AreEqual(b.All.Without(GameSet.Only(i)), b.Both);
            }
        }

        [Test]
        public void ASetOfGamesHasNoRoomForWhatIsntOne()
        {
            var b = new Ballot { Games = 82, Red = 0 };
            b.Set(0, GameSet.First(GameSet.Most));
            Assert.AreEqual(b.All, b.Picks[0], "there are no more than 82");
            foreach (int game in new[] { -1, GameSet.Most, GameSet.Most + 1 }) Assert.Throws<System.ArgumentOutOfRangeException>(() => GameSet.Only(game), "never another one's bit");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => GameSet.First(GameSet.Most + 1));
            Assert.IsTrue(GameSet.First(0).Empty);
        }

        [Test]
        public void PicksArriveTheWayTheyWereSent()
        {
            var sets = new List<GameSet> { default, GameSet.First(27), GameSet.First(64), GameSet.First(82), GameSet.First(GameSet.Most) };
            for (int i = 0; i < GameSet.Most; i++) { sets.Add(GameSet.Only(i)); sets.Add(GameSet.First(GameSet.Most).Without(GameSet.Only(i))); }
            var line = new List<float>();
            foreach (var set in sets) set.Write(line);
            Assert.AreEqual(sets.Count * GameSet.Floats, line.Count);
            int at = 0;
            foreach (var set in sets) Assert.AreEqual(set, GameSet.Read(line.ToArray(), ref at));
            Assert.AreEqual(line.Count, at);
            at = 0;
            Assert.AreEqual(GameSet.Only(16), GameSet.Read(new[] { -1f, 1f, 65536f, 1e30f, -1e30f, 0f, 0f, 0f }, ref at), "nonsense is nothing");
        }

        /// <summary>The list itself needs Unity, so it's counted in the source.</summary>
        [Test]
        public void ThereIsRoomForEveryGameOnTheTv()
        {
            string code = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "Scripts", "Core", "GameManager.cs"));
            int from = code.IndexOf("Type[] ScenarioTypes"), to = code.IndexOf("};", System.Math.Max(from, 0));
            Assert.That(from, Is.GreaterThan(0)); Assert.That(to, Is.GreaterThan(from));
            int games = System.Text.RegularExpressions.Regex.Matches(code.Substring(from, to - from), @"\btypeof\(").Count;
            Assert.That(games, Is.InRange(82, GameSet.Most));
        }

        [TestCase(61), TestCase(82)]
        public void WhoeverIsReadyIsReadyForThisMatchOnly(int games)
        {
            var b = new Ballot { Games = games, Red = 0, Blue = 1 };
            b.Set(0, b.All); b.Set(1, b.All);
            int now = b.Terms(10, true);
            Assert.AreEqual(now, b.Terms(10, true));
            Assert.AreEqual(now, (int)(float)now, "it's sent as a float");
            var seen = new HashSet<int> { now };
            Assert.IsTrue(seen.Add(b.Terms(15, true)), "to how many");
            Assert.IsTrue(seen.Add(b.Terms(10, false)), "the Handoff");
            for (int i = 0; i < b.Games; i++)
            {
                b.Flip(0, i); b.Flip(1, i);
                Assert.IsTrue(seen.Add(b.Terms(10, true)), "without game " + i);
                b.Flip(0, i); b.Flip(1, i);
            }
            b.Blue = 2; b.Set(2, b.All);
            Assert.IsTrue(seen.Add(b.Terms(10, true)), "somebody else");
            foreach (int terms in seen) Assert.That(terms, Is.InRange(1, Ballot.MostTerms));
        }

        [Test]
        public void EveryLampIsSwitchedByItselfFromItsOwnRoom()
        {
            var seen = new HashSet<Lamp>();
            foreach (var s in Floor.Spots)
            {
                if (s.What != Use.Lights) continue;
                Assert.IsTrue(seen.Add(s.Lamp), s.Lamp + " has two switches");
                var p = new Party();
                var g = p.Guests[0];
                g.At = s.From; g.Set(Doing.Free);
                Assert.AreEqual(Use.Lights, g.Near(p, out int lamp));
                Assert.AreEqual((int)s.Lamp, lamp);
                Assert.IsTrue(Floor.Sees(new Vector3(s.From.x, 1.1f, s.From.y), Floor.Switches[lamp]), s.Lamp + " is switched through a wall");
                // Nobody in another room gets at it.
                for (float x = s.At.x - 1f; x <= s.At.x + 1f; x += 0.04f)
                    for (float z = s.At.y - 1f; z <= s.At.y + 1f; z += 0.04f)
                    {
                        g.At = new Vector2(x, z);
                        if (Floor.Blocked(g.At, Floor.Body - 0.02f) || g.Near(p, out lamp) != Use.Lights || lamp != (int)s.Lamp) continue;
                        Assert.IsTrue(Floor.Sees(new Vector3(x, 1.1f, z), Floor.Switches[lamp]), $"{s.Lamp} is switched through a wall from {x:0.00}, {z:0.00}");
                    }
            }
            Assert.AreEqual(Floor.Switches.Length, seen.Count);
        }

        [Test]
        public void AClickSwitchesALampAtOnceAndTheBarSaysHowBright()
        {
            var d = new Dimmer();
            d.Load(0.8f);
            d.Flip(0);
            Assert.AreEqual(0f, d.Light, "off");
            d.Flip(1);
            Assert.AreEqual(0.8f, d.Light, 1e-4f, "on again, as bright as it was set, whoever does it");
            Assert.IsTrue(d.Set(0, 3));
            Assert.AreEqual(0.3f, d.Light, 1e-4f);
            Assert.IsFalse(d.Set(1, 3), "it's like that already");
            d.Flip(0); d.Flip(0);
            Assert.AreEqual(0.3f, d.Light, 1e-4f, "it keeps what it was set to");
            d.Flip(0);
            Assert.IsTrue(d.Set(0, 3));
            Assert.IsTrue(d.On, "the bar turns it on, to see what it's like");
            d.Set(0, -5);
            Assert.AreEqual(Dimmer.Least, d.Light, 1e-4f, "dimmed is never quite off");
            d.Set(0, 99);
            Assert.AreEqual(1f, d.Light, 1e-4f);
            for (int step = 1; step <= Dimmer.Steps; step++) Assert.AreEqual(step, Dimmer.Step(Dimmer.Bright(step)));
        }

        [Test]
        public void LampsStopAtSixtyPercentAndRoomLightsDont()
        {
            foreach (Lamp lamp in System.Enum.GetValues(typeof(Lamp)))
            {
                float most = lamp == Lamp.Floor || lamp == Lamp.Table ? 0.6f : 1f;
                var d = new Dimmer(Dimmer.TopOf(lamp));
                d.Set(0, 99);
                Assert.AreEqual(most, d.Light, 1e-4f, lamp + " on the bar");
                Assert.IsFalse(d.Set(0, 99), "it's like that already");
                d.Load(0.9f);
                Assert.AreEqual(Mathf.Min(most, 0.9f), d.Light, 1e-4f, lamp + " as it was saved before");
                d.Hear(1, 5f, 1f);
                Assert.AreEqual(most, d.Light, 1e-4f, lamp + " from the other machine");
                d.Hear(1, 6f, -1f); d.Flip(0);
                Assert.AreEqual(most, d.Light, 1e-4f, lamp + " switched on again");
            }
            var l = new BedLamps();
            foreach (string name in new[] { "Desk Lamp", "Mega Lava Lamp", "Neon Sign", "String Lights" })
            {
                int piece = Furniture.Find(name);
                float most = name.EndsWith("Lamp") ? 0.6f : 1f;
                Assert.AreEqual(most, l.Light(piece), 1e-4f, name);
                l.Set(piece, 99);
                Assert.AreEqual(most, l.Light(piece), 1e-4f, name);
            }
        }

        [Test]
        public void EveryLampInTheBedroomKeepsItsOwnBrightness()
        {
            int desk = Furniture.Find("Desk Lamp"), neon = Furniture.Find("Neon Sign"), lava = Furniture.Find("Mega Lava Lamp");
            var l = new BedLamps();
            Assert.AreEqual(0.6f, l.Light(desk), 1e-4f, "as bright as they come out of the parcel");
            Assert.IsTrue(l.Set(desk, 4));
            Assert.IsFalse(l.Set(desk, 4));
            l.Set(neon, 7); l.Flip(neon); l.Flip(lava);
            void Same(BedLamps now)
            {
                Assert.AreEqual(0.4f, now.Light(desk), 1e-4f);
                Assert.AreEqual(0f, now.Light(neon));
                Assert.AreEqual(7, now.Step(neon), "off, but it knows how bright it was");
                Assert.IsFalse(now.On(lava));
                Assert.AreEqual(Dimmer.LampTop, now.Step(lava));
            }
            Same(l);
            Same(BedLamps.Load(l.SaveOff(), l.SaveSteps()));
            var s = new System.IO.MemoryStream();
            l.Write(new System.IO.BinaryWriter(s));
            Assert.AreEqual(BedLamps.Size, s.Length);
            s.Position = 0;
            Same(BedLamps.Read(new System.IO.BinaryReader(s)));
            // What was saved before they could be dimmed, and what makes no sense.
            var old = BedLamps.Load("Desk Lamp", "");
            Assert.IsFalse(old.On(desk)); Assert.AreEqual(Dimmer.LampTop, old.Step(desk));
            Assert.AreEqual(0.6f, BedLamps.Load(";Nothing", "=;Desk Lamp=;Desk Lamp=99;Nothing=3;x").Light(desk), 1e-4f);
        }

        [Test]
        public void WhoeverTouchedTheLightsLastHasItTheirWayOnEveryMachine()
        {
            Dimmer host = new Dimmer(), guest = new Dimmer();
            host.Load(0.3f); guest.Load(1f);
            void Talk()
            {
                host.Tell(0, out float a, out float b); guest.Hear(0, a, b);
                guest.Tell(1, out a, out b); host.Hear(1, a, b);
            }
            guest.Hear(1, 0f, Dimmer.Cosy);
            Talk();
            Assert.AreEqual(0.3f, guest.Light, 1e-4f, "it's the host's room");
            guest.Set(1, 7); Talk();
            Assert.AreEqual(guest.Light, host.Light, 1e-4f);
            Assert.AreNotEqual(0.3f, host.Light);
            host.Flip(0); Talk();
            Assert.AreEqual(0f, guest.Light);
            guest.Flip(1); Talk();
            float left = host.Light;
            Assert.Greater(left, 0f);
            host.Leave(1);
            Assert.AreEqual(left, host.Light, 1e-4f, "it stays that way when the guest goes home");
            host.Hear(1, float.MaxValue, -50f);
            Assert.AreEqual(0f, host.Light);
            host.Flip(0);
            Assert.AreEqual(1f, host.Level, 1e-4f, "nonsense from the other end does no harm");
        }

        [Test]
        public void OutfitsSurviveSavingAndSending()
        {
            var o = new Outfit();
            for (int w = 0; w < Outfit.Parts; w++) o[(Wear)w] = Locker.All((Wear)w).Length - 1;
            Assert.IsTrue(Outfit.Parse(o.ToString(), default).Same(o));
            var sent = new List<float>();
            o.Write(sent);
            int at = 0;
            Assert.IsTrue(Outfit.Read(sent.ToArray(), ref at).Same(o));
            Assert.AreEqual(Outfit.Floats, at);
            Assert.IsTrue(Outfit.Parse("rubbish", Locker.First(0)).Same(Locker.First(0)));
            Assert.AreEqual(0, Outfit.Parse("250,0,0,0,0,0,0,0,0,0", default)[Wear.Hat], "an unknown hat comes off");
            // Saved before there were entrances to pick from.
            var old = Outfit.Parse("3,2,4,1,5,2,1,2,1,4", default);
            Assert.AreEqual(3, old[Wear.Hat]); Assert.AreEqual(4, old[Wear.Skin]); Assert.AreEqual(Entrance.Classic, old.Comes);
            // And before there was anything for their neck and wrists.
            old = Outfit.Parse("3,2,4,1,5,2,1,2,1,4,2", default);
            Assert.AreEqual(3, old[Wear.Hat]); Assert.AreEqual(4, old[Wear.Skin]); Assert.AreEqual(Entrance.Moonwalk, old.Comes); Assert.AreEqual(0, old[Wear.Neck]); Assert.AreEqual(0, old[Wear.Wrist]);
        }

        [Test]
        public void EverySlotKeepsToItself()
        {
            for (int w = 0; w < Outfit.Parts; w++)
            {
                var o = new Outfit { [(Wear)w] = 255 };
                for (int other = 0; other < Outfit.Parts; other++) Assert.AreEqual(other == w ? 255 : 0, o[(Wear)other], $"{(Wear)other}, with only {(Wear)w} on");
                o[(Wear)w] = 0;
                Assert.IsTrue(o.Same(default));
            }
        }

        [Test]
        public void TheWardrobeShowsEverySlotOnce()
        {
            Assert.AreEqual(Outfit.Parts, System.Enum.GetValues(typeof(Wear)).Length);
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(Wear)), Locker.Shown);
            Assert.AreEqual(Outfit.Parts, Locker.Titles.Length);
        }

        [Test]
        public void WinningUnlocksThings()
        {
            var had = new Record();
            var has = Record.Load(had.Save());
            Assert.IsEmpty(Locker.New(had, has));
            has.Round("Broadside", true);
            var fresh = Locker.New(had, has);
            Assert.IsTrue(fresh.Exists(f => Locker.All(f.Item1)[f.Item2].Name == "Pirate Hat"));
            Assert.IsTrue(fresh.Exists(f => Locker.All(f.Item1)[f.Item2].Name == "Smiley Tee"));
            for (int i = 0; i < 4; i++) has.Round("Heist", true);
            Assert.AreEqual(5, has.BestStreak);
            has.Round("Heist", false);
            Assert.AreEqual(0, has.Streak); Assert.AreEqual(5, has.BestStreak);
            has.Match(true, true, false);
            var again = Record.Load(has.Save());
            Assert.AreEqual(has.Save(), again.Save());
            Assert.AreEqual(2, again.Wins.Count); Assert.AreEqual(1, again.Hard); Assert.AreEqual(0, again.Online);
        }

        [Test]
        public void TrustUnlocksWhatNothingElseDoes()
        {
            var had = new Record();
            // Somebody who has done everything but trust.
            foreach (string game in new[] { "Heist", "Broadside", Record.Chess }) had.Wins[game] = 99;
            had.Rounds = had.Matches = had.Played = had.Streak = had.BestStreak = had.Hard = had.Online = 999;
            var won = new List<string>();
            var has = Record.Load(had.Save());
            Assert.AreEqual(0, has.Trusts);
            for (int i = 1; i <= 7; i++)
            {
                var before = Record.Load(has.Save());
                has.Trusts++;
                var fresh = Locker.New(before, has);
                Assert.AreEqual(1, fresh.Count, "one new thing each time");
                won.Add(Locker.All(fresh[0].Item1)[fresh[0].Item2].Name);
            }
            CollectionAssert.AreEqual(new[] { "Fedora", "Best Friends Tee", "Spy Shades", "Briefcase", "Detective Jacket", "Pinky Promise", "Half a Heart" }, won);
            var again = Record.Load(has.Save());
            Assert.AreEqual(7, again.Trusts); Assert.AreEqual(has.Wins.Count, again.Wins.Count, "it isn't one of the games");
        }

        [Test]
        public void TheWardrobeCanPassOverWhatIsntTheirs()
        {
            var r = new Record();
            r.Bought.Add("Cowboy Hat");
            for (int w = 0; w < Outfit.Parts; w++)
                foreach (int way in new[] { 1, -1 })
                {
                    var all = Locker.All((Wear)w);
                    int at = 0, theirs = 0, seen = 0;
                    foreach (var i in all) if (r.Has(i)) theirs++;
                    do { at = Locker.Step((Wear)w, at, way, r, true); seen++; Assert.IsTrue(r.Has(all[at]), all[at].Name); } while (at != 0 && seen <= all.Length);
                    Assert.AreEqual(theirs, seen, $"all that's theirs, once round: {(Wear)w}");
                    seen = 0;
                    do { at = Locker.Step((Wear)w, at, way, r, false); seen++; } while (at != 0 && seen <= all.Length);
                    Assert.AreEqual(all.Length, seen, $"and without it everything: {(Wear)w}");
                }
        }

        [Test]
        public void EverybodyStartsWithThingsTheyOwn()
        {
            var none = new Record();
            for (int player = 0; player < 4; player++)
            {
                var o = Locker.First(player);
                for (int w = 0; w < Outfit.Parts; w++) Assert.IsTrue(none.Has(Locker.Of(o, (Wear)w)), $"player {player + 1}'s {(Wear)w}");
                for (int other = 0; other < player; other++) Assert.IsFalse(o.Same(Locker.First(other)), "twins");
            }
            for (int w = 0; w < Outfit.Parts; w++) Assert.AreEqual(Need.Free, Locker.All((Wear)w)[0].Need);
            for (int skill = 0; skill < 3; skill++)
                for (int seed = 0; seed < 200; seed++) { var o = Locker.Bot(skill, seed); Assert.IsTrue(o.Proper().Same(o)); }
        }
    }
}
