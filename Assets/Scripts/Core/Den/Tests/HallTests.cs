using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>The hallway, and what's off it: the bedroom with the closet, the bathroom you only look into, and the door at the end that stays shut.</summary>
    public class HallTests
    {
        const float Frame60 = 1f / 60f;

        static Guest At(Party p, Vector2 at)
        {
            var g = p.Guests[0];
            g.At = Floor.Clear(at); g.Set(Doing.Free);
            return g;
        }

        static void Run(Party p, float seconds, Vector2 stick = default)
        {
            for (float t = 0f; t < seconds; t += Frame60)
            {
                p.Share();
                foreach (var g in p.Guests) if (g.Here) g.Step(Frame60, stick, p);
                p.StepDoor(Frame60);
            }
        }

        [Test]
        public void TheClosetCanBeReachedFromEverywhere()
        {
            foreach (var from in KitchenTests.Everywhere)
            {
                var p = new Party();
                var g = At(p, from);
                g.Go(Use.Wardrobe);
                Run(p, 8f);
                Assert.AreEqual(Doing.Dressing, g.Now, $"from {from} they got to {g.At}");
                Assert.IsTrue(Floor.InBedroom(g.At));
                Assert.Less((g.At - Floor.ClosetStand).magnitude, 0.13f);
                Assert.AreEqual(Floor.Mirrored, Mathf.Repeat(g.Turn, 360f), 1f);
            }
        }

        [Test]
        public void YouWalkFromTheSofaIntoTheBedroomAndUseTheCloset()
        {
            var p = new Party();
            var g = At(p, new Vector2(-1.4f, -2f));
            Run(p, 0.75f, Vector2.down);
            Assert.IsTrue(Floor.InHall(g.At), $"{g.At}");
            for (int i = 0; i < 300 && g.At.y > Floor.Doormat.y; i++) Run(p, Frame60, Vector2.down);
            Run(p, 1.6f, Vector2.left);
            Assert.IsTrue(Floor.InBedroom(g.At), $"{g.At}"); Assert.IsFalse(Floor.InHall(g.At)); Assert.IsFalse(Floor.InKitchen(g.At)); Assert.IsFalse(Floor.InNook(g.At));
            Run(p, 0.45f, Vector2.up);
            Assert.AreEqual(Use.Wardrobe, g.Near(p, out _), $"{g.At}");
        }

        [Test]
        public void TheClosetsDoorMissesWhoeverOpensIt()
        {
            float leaf = Floor.ClosetFar - Floor.ClosetNear - 0.016f;
            for (float turn = 0f; turn <= Floor.ClosetTurn; turn += 2f)
            {
                float a = turn * Mathf.Deg2Rad;
                Vector2 way = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)), off = Floor.ClosetStand - Floor.ClosetHinge;
                Assert.Greater((off - way * Mathf.Clamp(Vector2.Dot(off, way), 0f, leaf)).magnitude, 0.17f, $"at {turn} degrees");
                Assert.Less((Floor.ClosetHinge + way * leaf).y, Floor.BedFar, "nor does it get into the wall");
            }
        }

        [Test]
        public void NobodyGetsIntoTheBathroomOrPastTheLastDoor()
        {
            var p = new Party();
            var g = At(p, new Vector2(-1.4f, -4f));
            var r = new System.Random(9);
            Vector2 way = Vector2.down;
            bool bed = false, end = false;
            for (int i = 0; i < 30000; i++)
            {
                if (i % 40 == 0) { float a = (float)r.NextDouble() * 6.28f; way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
                Vector2 was = g.At;
                g.Step(Frame60, way, p);
                Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.05f), $"inside something at {g.At}");
                Assert.Less((g.At - was).magnitude, 0.12f, $"thrown from {was} to {g.At}");
                if (g.At.y > -Floor.Deep - 0.1f) { g.At = new Vector2(-1.4f, -4f); continue; } // back to where this is about
                Assert.Less(g.At.x, Floor.HallRight - Floor.Body + 0.01f, $"through the bathroom's door at {g.At}");
                Assert.Greater(g.At.y, Floor.HallEnd + Floor.Body - 0.01f, $"through the parents' door at {g.At}");
                bed |= Floor.InBedroom(g.At); end |= g.At.y < Floor.HallEnd + 0.5f;
            }
            Assert.IsTrue(bed && end);
            // Straight at the bathroom's door, all along it.
            for (float z = Floor.BathWayNear; z <= Floor.BathWayFar; z += 0.05f)
            {
                var at = Floor.Clear(new Vector2(-1.4f, z));
                for (int i = 0; i < 100; i++) at = Floor.Clear(at + Vector2.right * 0.02f);
                Assert.Less(at.x, Floor.HallRight, $"at {z}");
            }
        }

        [Test]
        public void ThereIsAViewIntoTheBathroom()
        {
            // The door turns on its near side: past its other end you see in, from more than one place in the hallway, but there isn't room to slip through.
            float a = Floor.BathTurn * Mathf.Deg2Rad, leaf = Floor.BathWayFar - Floor.BathWayNear;
            Vector2 hinge = new Vector2(Floor.BathLeft, Floor.BathWayFar), tip = hinge + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * leaf, jamb = new Vector2(Floor.BathLeft, Floor.BathWayNear);
            Assert.Less(Mathf.Abs(tip.y - jamb.y), Floor.Body, "less than half of anybody fits");
            int seen = 0;
            for (float z = -6.4f; z < -3.2f; z += 0.2f)
            {
                Vector2 eye = new Vector2(-1.5f, z);
                float Up(Vector2 to, float x) => eye.y + (to.y - eye.y) / (to.x - eye.x) * (x - eye.x);
                float from = Up(jamb, 0.2f), upTo = Up(tip, 0.2f); // between these two they see something, that far into the room
                if (upTo - from > 0.25f && Up(jamb, Floor.HallRight) < Floor.BathWayFar) seen++;
            }
            Assert.Greater(seen, 3);
        }

        [Test]
        public void TheBedroomIsOnlySeenThroughItsDoorway()
        {
            Vector3 closet = Floor.ClosetKnob, hall = new Vector3(-1.4f, 1.1f, -6f), sofa = new Vector3(-1.4f, 1.1f, -1f), stove = new Vector3(-4.2f, 1.1f, -1f), nook = new Vector3(Floor.NookX, 1.1f, Floor.NookZ);
            Assert.IsTrue(Floor.Sees(hall, closet)); Assert.IsTrue(Floor.Sees(closet, hall));
            Assert.IsTrue(Floor.Sees(sofa, hall)); Assert.IsTrue(Floor.Sees(hall, sofa), "down the hallway");
            Assert.IsTrue(Floor.Sees(new Vector3(-4f, 1.1f, -4.1f), closet), "from one end of it to the other, though it's behind the kitchen");
            foreach (var from in new[] { sofa, stove, nook, new Vector3(-2.6f, 1.1f, -1.8f), new Vector3(-1.4f, 1.1f, -3.5f) }) { Assert.IsFalse(Floor.Sees(from, closet), $"from {from}"); Assert.IsFalse(Floor.Sees(closet, from), $"to {from}"); }
            Assert.IsFalse(Floor.Sees(nook, hall)); Assert.IsFalse(Floor.Sees(stove, hall));
            Assert.IsTrue(Floor.Sees(new Vector3(-1.4f, 1.1f, -3.5f), sofa));
        }

        [Test]
        public void TheTvsAreOnlySeenFromTheRoomsTheyAreIn()
        {
            foreach (var tv in Floor.Tvs)
            {
                Vector3 glass = tv.Screen + tv.Out * 0.1f;
                foreach (var from in new[] { new Vector3(-1.4f, 1.1f, -1f), new Vector3(0.75f, 1.1f, 0.4f), new Vector3(1.8f, 1.1f, -1.6f) }) Assert.IsTrue(Floor.Sees(from, glass), $"from {from}");
                foreach (var from in new[] { new Vector3(-3.5f, 1.1f, -4f), new Vector3(-3.46f, 2.05f, -7.9f) }) Assert.IsFalse(Floor.Sees(from, glass), $"from {from}, in or outside the bedroom");
            }
        }

        [Test]
        public void EveryRoomIsOneRoom()
        {
            var places = new[] { (new Vector2(-1.4f, 0f), 0), (new Vector2(-0.24f, -3.2f), 1), (Floor.FridgeStand, 2), (new Vector2(-4.2f, -2.2f), 2), (new Vector2(-6f, 0.9f), 0), (new Vector2(-1.4f, -4f), 3), (new Vector2(-1.4f, -6.5f), 3), (Floor.ClosetStand, 4), (new Vector2(-2.2f, -5f), 4) };
            foreach (var (at, room) in places)
            {
                Assert.IsFalse(Floor.Blocked(at, 0.1f), $"{at}");
                Assert.AreEqual(room == 1, Floor.InNook(at), $"{at}"); Assert.AreEqual(room == 2, Floor.InKitchen(at), $"{at}"); Assert.AreEqual(room == 3, Floor.InHall(at), $"{at}"); Assert.AreEqual(room == 4, Floor.InBedroom(at), $"{at}");
            }
        }
    }
}
