using System.Collections.Generic;
using System.IO;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>Furnishing the bedroom: what fits where, and that nobody ever gets stuck in it.</summary>
    [Parallelizable(ParallelScope.None)] // there's just one bedroom
    public class FurnitureTests
    {
        const float Frame60 = 1f / 60f;

        [TearDown]
        public void Empty() => Floor.Furnish(new Placed[0]);

        static int Of(string name) { int i = Furniture.Find(name); Assert.GreaterOrEqual(i, 0, name); return i; }

        static Put Set(Nest n, string name, float x, float z, int turn = 0)
        {
            var put = n.Settle(Of(name), new Vector2(x, z), turn);
            Assert.IsNull(n.WhyNot(put), name);
            Assert.IsTrue(n.Place(put), name);
            return put;
        }

        /// <summary>A room full of whatever somebody without taste has put there.</summary>
        static Nest Mess(System.Random r, int tries)
        {
            var n = new Nest();
            if (r.Next(2) == 0) n.Build(Furniture.Wider);
            if (r.Next(2) == 0) n.Build(Furniture.Deeper);
            for (int i = 0; i < tries; i++)
            {
                int piece = r.Next(Furniture.All.Length);
                if (n.Where(piece) >= 0 && piece != Furniture.Closet) continue;
                n.Place(n.Settle(piece, new Vector2(Mathf.Lerp(n.Room.Left, Floor.BedRight, (float)r.NextDouble()), Mathf.Lerp(n.Room.Near, Floor.BedFar, (float)r.NextDouble())), r.Next(8)));
            }
            return n;
        }

        [Test]
        public void ThereIsNothingInItAtFirst()
        {
            Assert.IsEmpty(Floor.Furnished);
            Assert.AreEqual(0, new Nest().Count);
            Assert.AreEqual(0, Nest.Load("", _ => true).Count); Assert.AreEqual(0, Nest.Load(null, _ => true).Count);
            var fresh = new Record();
            foreach (var p in Furniture.All.Take(Furniture.Sold)) Assert.IsFalse(fresh.Has(p.Item), p.Name + " has to be bought");
        }

        [Test]
        public void EveryPieceFitsIntoAnEmptyRoom()
        {
            CollectionAssert.AllItemsAreUnique(Furniture.All.Where(p => p.Model != null).Select(p => p.Model)); CollectionAssert.AllItemsAreUnique(Furniture.All.Select(p => p.Name));
            for (int i = 0; i < Furniture.All.Length; i++)
            {
                var n = new Nest();
                if (Furniture.All[i].Goes == Goes.Work) { Assert.IsFalse(n.Fit(i, out _)); continue; }
                Assert.IsTrue(n.Fit(i, out var put), Furniture.All[i].Name);
                Assert.IsTrue(n.Place(put));
                Assert.Less(put.Top, Floor.BedTall, Furniture.All[i].Name + " goes through the ceiling");
            }
        }

        [Test]
        public void ALotOfItFitsAtOnce()
        {
            var n = new Nest();
            var left = new List<string>();
            foreach (var name in new[] { "Cabin Bed", "Homework Desk", "Nightstand", "Chest of Drawers", "Swivel Chair", "Bookcase", "Shag Rug", "Home Computer", "Desk Lamp", "Mega Lava Lamp", "Neon Sign", "Monster Poster", "Wall Shelf", "Mini Hoop", "String Lights" })
                if (n.Fit(Of(name), out var put)) n.Place(put); else left.Add(name);
            Assert.IsEmpty(left);
            Assert.Greater(n.All[n.Where(Of("Home Computer"))].Up, 0.5f, "on something");
        }

        [Test]
        public void NothingStandsInTheDoorwayOrInFrontOfTheCloset()
        {
            var n = new Nest();
            foreach (var name in new[] { "Swivel Chair", "Drum Kit", "Desk Lamp", "Cabin Bed" })
            {
                Assert.IsNotNull(n.WhyNot(n.Settle(Of(name), Floor.Doormat, 0)), name);
                Assert.IsNotNull(n.WhyNot(n.Settle(Of(name), Floor.ClosetStand, 0)), name);
            }
            Assert.IsNotNull(n.WhyNot(n.Settle(Of("Monster Poster"), new Vector2(Floor.BedLeft, Plan.Middle), 0)), "over the closet's door");
            Assert.IsNotNull(n.WhyNot(n.Settle(Of("Monster Poster"), new Vector2(Floor.BedRight, Floor.BedWayNear - 0.45f), 0)), "behind the open door");
            Assert.IsNull(n.WhyNot(n.Settle(Of("Checkerboard Rug"), Floor.Doormat, 0)), "you can walk on that");
        }

        [Test]
        public void ThingsDontStandInEachOther()
        {
            var n = new Nest();
            var bed = Set(n, "Cabin Bed", Floor.BedLeft, Floor.BedNear);
            Assert.IsNotNull(n.WhyNot(n.Settle(Of("Drum Kit"), bed.At, 0)));
            Assert.IsNotNull(n.WhyNot(n.Settle(Of("Desk Lamp"), bed.At, 0)), "not on the bed");
            Assert.IsNull(n.WhyNot(n.Settle(Of("Shag Rug"), bed.At, 0)), "under it's fine");
            Assert.IsNull(n.WhyNot(n.Settle(Of("Cabin Bed"), bed.At + new Vector2(0.1f, 0f), 0)), "it isn't in its own way");
            var next = n.Settle(Of("Nightstand"), new Vector2(bed.At.x + bed.Of.Half.x + 0.24f, Floor.BedNear), 0);
            Assert.IsNull(n.WhyNot(next), "right next to it");
            Set(n, "Bookcase", -3.6f, Floor.BedFar, 4);
            Assert.IsNotNull(n.WhyNot(n.Settle(Of("Wall Shelf"), new Vector2(-3.6f, Floor.BedFar), 0)), "the bookcase is there");
            Assert.IsNull(n.WhyNot(n.Settle(Of("String Lights"), new Vector2(-3.6f, Floor.BedFar), 0)), "but not that high up");
        }

        [Test]
        public void SmallThingsGoOnTopAndAlongWithWhatTheyStandOn()
        {
            var n = new Nest();
            var desk = Set(n, "Homework Desk", Floor.BedLeft + 0.7f, Floor.BedNear);
            var lamp = Set(n, "Desk Lamp", desk.At.x - 0.4f, desk.At.y);
            Set(n, "Home Computer", desk.At.x + 0.2f, desk.At.y);
            Assert.AreEqual(desk.Of.High, lamp.Up, 1e-4f);
            Assert.IsNotNull(n.WhyNot(n.Settle(Of("Mega Lava Lamp"), lamp.At, 0)), "the lamp is there");
            Assert.AreEqual(0f, n.Settle(Of("Mega Lava Lamp"), new Vector2(-3.5f, -6.07f), 0).Up);

            var with = n.Lift(desk.Piece);
            Assert.AreEqual(3, with.Count); Assert.AreEqual(0, n.Count);
            Assert.IsFalse(n.Drop(with, Floor.Doormat, 0)); Assert.AreEqual(0, n.Count);
            Assert.IsTrue(n.Drop(with, new Vector2(Floor.BedLeft, -6.27f), 2));
            Assert.AreEqual(3, n.Count, "all of it came along");
            var moved = n.All[n.Where(lamp.Piece)]; var to = n.All[n.Where(desk.Piece)];
            Assert.AreEqual(desk.Of.High, moved.Up, 1e-4f);
            Assert.AreEqual((lamp.At - desk.At).magnitude, (moved.At - to.At).magnitude, 0.02f);
            Assert.AreEqual(2, moved.Turn);
            Assert.IsNull(n.WhyNot(moved));
        }

        [Test]
        public void ItsTheSameAfterSavingAndOnEveryMachine()
        {
            var r = new System.Random(4);
            for (int i = 0; i < 60; i++)
            {
                var n = Mess(r, 60);
                string text = n.Save();
                Assert.AreEqual(text, Nest.Load(text, name => name == Furniture.Wider ? n.Room.Side : name != Furniture.Deeper || n.Room.Back).Save());
                var ms = new MemoryStream();
                var w = new BinaryWriter(ms);
                n.Write(w); w.Flush();
                Assert.AreEqual(Nest.Size, ms.Length);
                ms.Position = 0;
                Assert.AreEqual(text, Nest.Read(new BinaryReader(ms)).Save());
            }
        }

        [Test]
        public void NonsenseIsLeftOut()
        {
            Assert.AreEqual(0, Nest.Load("1|Cabin Bed;288;245;0", _ => false).Count, "it isn't theirs");
            foreach (var bad in new[] { "x", "2|Cabin Bed;288;245;0", "1|Throne;288;245;0", "1|Cabin Bed", "1|Cabin Bed;a;b;c", "1|Cabin Bed;-5;1;0", "1||||", "1|Cabin Bed;288;245;0;9" }) Assert.AreEqual(0, Nest.Load(bad, _ => true).Count, bad);
            Assert.AreEqual(1, Nest.Load("1|Cabin Bed;288;245;0|Cabin Bed;258;245;0", _ => true).Count);
            var both = Nest.Load("1|Cabin Bed;288;245;0|Drum Kit;288;245;0", _ => true);
            Assert.AreEqual(2, both.Count, "there's a bed there, so it's next to it");
            foreach (var p in both.All) Assert.IsNull(both.WhyNot(p));
            var r = new System.Random(1);
            for (int i = 0; i < 200; i++) { var b = new byte[Nest.Size]; r.NextBytes(b); foreach (var p in Nest.Read(new BinaryReader(new MemoryStream(b))).All) Assert.IsTrue(p.At.x > Floor.BedLeft - Plan.More && p.At.x < Floor.BedRight && p.At.y > Floor.BedNear - Plan.More && p.At.y < Floor.BedFar); }
        }

        [Test]
        public void HoweverItsFurnishedYouGetToTheClosetAndBack()
        {
            var r = new System.Random(8);
            for (int i = 0; i < 40; i++)
            {
                var n = Mess(r, 80);
                n.Open();
                foreach (var from in new[] { new Vector2(0f, 0.9f), new Vector2(-4.2f, -1f), new Vector2(-1.4f, -6f), new Vector2(-3f, -5.7f), new Vector2(-6.4f, -7f), new Vector2(-5f, -5f), new Vector2(-2.4f, -5.8f) })
                {
                    var p = new Party();
                    var g = p.Guests[0];
                    g.At = Floor.Clear(from); g.Set(Doing.Free);
                    g.Go(Use.Wardrobe);
                    for (float t = 0f; t < 14f && g.Now != Doing.Dressing; t += Frame60) { p.Share(); g.Step(Frame60, Vector2.zero, p); Assert.IsFalse(Floor.Blocked(g.At, 0.13f), $"{i}: inside something at {g.At}"); }
                    Assert.AreEqual(Doing.Dressing, g.Now, $"{i}: from {from} they got to {g.At} in {n.Save()}");
                }
                // And out again.
                var at = Floor.ClosetStand;
                for (int k = 0; k < 900 && Floor.InBedroom(at); k++) at = Floor.Clear(at + (Floor.Way(at, new Vector2(-1.4f, -2.12f)) - at).normalized * 0.02f, Floor.Body - 0.04f); // as close as a guest passes by
                Assert.IsFalse(Floor.InBedroom(at), $"{i}: still at {at} in {n.Save()}");
            }
        }

        [Test]
        public void NobodyWalksThroughTheFurnitureOrGetsStuckInIt()
        {
            var r = new System.Random(3);
            for (int i = 0; i < 25; i++)
            {
                var n = Mess(r, 80);
                n.Open();
                var p = new Party();
                var g = p.Guests[0];
                g.At = Floor.Doormat; g.Set(Doing.Free);
                Vector2 way = Vector2.left;
                for (int k = 0; k < 4000; k++)
                {
                    if (k % 40 == 0) { float a = (float)r.NextDouble() * 6.28f; way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
                    Vector2 was = g.At;
                    g.Step(Frame60, way, p);
                    if (!Floor.InBedroom(g.At)) { g.At = Floor.Doormat; continue; }
                    Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.05f), $"{i}: inside something at {g.At}, from {was}, walking {way}, in {n.Save()}");
                    Assert.Less((g.At - was).magnitude, 0.16f, $"{i}: thrown from {was} to {g.At} in {n.Save()}");
                }
            }
        }

        [Test]
        public void ItsWallsCanBeMoved()
        {
            var n = new Nest();
            var poster = Set(n, "Monster Poster", -5.4f, -6.27f);
            var bed = Set(n, "Cabin Bed", Floor.BedLeft, Floor.BedNear);
            Assert.AreEqual(2, poster.Turn);
            n.Build(Furniture.Wider); n.Build(Furniture.Deeper);
            n.Open();
            Assert.AreEqual(Plan.Start.Left - Plan.More, Floor.BedLeft, 1e-4f); Assert.AreEqual(Plan.Start.Near - Plan.More, Floor.BedNear, 1e-4f);
            Assert.AreEqual(poster.At.x - Plan.More, n.All[n.Where(poster.Piece)].At.x, 1e-3f, "it hangs on the wall that moved");
            Assert.AreEqual(bed.At, n.All[n.Where(bed.Piece)].At, "and that stands where it did");
            foreach (var p in n.All) Assert.IsNull(n.WhyNot(p), p.Of.Name);
            var far = new Vector2(Floor.BedLeft + 0.3f, Floor.BedNear + 0.3f);
            Assert.AreEqual(far, Floor.Clear(far), "you get into the corner");
            Assert.AreEqual(Floor.ClosetStand, Floor.Spots[0].From);
            // Whoever comes to visit gets the same room.
            var ms = new MemoryStream(); var w = new BinaryWriter(ms); n.Write(w); w.Flush(); ms.Position = 0;
            var theirs = Nest.Read(new BinaryReader(ms));
            Assert.IsTrue(theirs.Room.Side && theirs.Room.Back);
            Floor.Furnish(new Placed[0]);
            Assert.AreEqual(Plan.Start.Left, Floor.BedLeft);
        }

        [Test]
        public void NooksAndTheClosetShareTheLeftWall()
        {
            var n = new Nest();
            Assert.IsFalse(n.Moves(Furniture.Closet)); n.Build(Furniture.Wheels); Assert.IsTrue(n.Moves(Furniture.Closet));
            n.Build(Furniture.Deeper);
            var closet = n.Settle(Furniture.Closet, new Vector2(0f, -10f), 5);
            Assert.AreEqual(2, closet.Turn);
            Assert.IsTrue(n.Place(closet)); Assert.AreEqual(1, n.All.Count);
            Assert.AreEqual(n.Room.Near + 0.6f, n.Room.Closet, 0.011f);
            foreach (string name in new[] { "Window Nook", "Reading Nook", "Round Window" }) { Assert.IsTrue(n.Fit(Of(name), out var put), name); Assert.IsTrue(n.Place(put)); }
            var window = n.All[n.Where(Of("Window Nook"))];
            Assert.IsNotNull(n.WhyNot(n.Settle(Of("Reading Nook"), window.At, 0)), "there's a window");
            Assert.IsNotNull(n.WhyNot(n.Settle(Of("Monster Poster"), window.At, 0)), "nothing hangs in front of it");
            Assert.IsNull(n.WhyNot(n.Settle(Of("Bean Bag Chair"), window.At, 0)), "but you can stand something there");
            var drums = n.Settle(Of("Drum Kit"), new Vector2(-4.4f, n.Room.Closet), 0);
            Assert.IsNotNull(n.WhyNot(drums), "not in front of the closet, wherever that is");
            // Wherever it goes, its door opens, and you get to it.
            for (float z = -9f; z < -3f; z += 0.1f)
            {
                var m = new Nest(); m.Build(Furniture.Deeper);
                Assert.IsTrue(m.Place(m.Settle(Furniture.Closet, new Vector2(0f, z), 0)));
                m.Open();
                float a = Floor.ClosetTurn * Mathf.Deg2Rad;
                Assert.Less(Floor.ClosetHinge.y - Mathf.Cos(a) * (Floor.ClosetWide - 0.016f), Floor.BedFar);
                Assert.IsFalse(Floor.Blocked(Floor.ClosetStand));
                var p = new Party(); var g = p.Guests[0];
                g.At = new Vector2(-1.4f, -3f); g.Set(Doing.Free); g.Go(Use.Wardrobe);
                for (float t = 0f; t < 11f && g.Now != Doing.Dressing; t += Frame60) g.Step(Frame60, Vector2.zero, p);
                Assert.Less((g.At - Floor.ClosetStand).magnitude, 0.13f, $"to a closet at {z}");
            }
        }

        [Test]
        public void YouStepOverTracks()
        {
            var n = new Nest();
            Assert.IsTrue(n.Fit(Of("Crazy Eight"), out var put)); n.Place(put);
            Assert.IsEmpty(n.Solid());
            Assert.IsNotNull(n.WhyNot(n.Settle(Of("Drum Kit"), put.At, 0)), "but nothing stands on it");
            Assert.IsNull(n.WhyNot(n.Settle(Of("Shag Rug"), put.At, 0)));
        }

        [Test]
        public void WhoeverStandsThereIsPushedOut()
        {
            var n = new Nest();
            Vector2 at = new Vector2(-3.6f, -6.07f);
            Set(n, "Drum Kit", at.x, at.y);
            n.Open();
            Assert.IsFalse(Floor.Blocked(Floor.Clear(at), Floor.Body - 0.01f));
        }
    }
}
