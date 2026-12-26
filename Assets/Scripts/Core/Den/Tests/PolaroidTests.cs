using System.Collections.Generic;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    public class PolaroidTests
    {
        const float Frame60 = 1f / 60f;

        static Album With(int pictures)
        {
            var a = new Album();
            for (int i = 0; i < pictures; i++) Assert.IsTrue(a.Add(new Photo { File = "picture-" + i, Day = "Dec 26, 2026", Caption = "Number " + i }));
            return a;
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

        static (Party, Guest, Guest) Two()
        {
            var p = new Party();
            Guest a = p.Guests[0], b = p.Guests[1];
            a.At = Floor.Clear(new Vector2(Floor.LedgeCam.x, 1.7f)); a.Set(Doing.Free);
            b.At = Floor.Clear(new Vector2(0.6f, 0.2f)); b.Set(Doing.Free);
            return (p, a, b);
        }

        // ------------------------------------------------------------------ the album

        [Test]
        public void AnAlbumComesBackTheWayItWasPutAway()
        {
            var a = With(5);
            a.Photos[1].Caption = "Us, \"winning\": 100 %";
            a.Pin(a.Photos[3], new Vector2(0.2f, 1.1f)); a.Pin(a.Photos[1], new Vector2(0.31f, 0.7123f));
            a.Photos[3].Tilt = -4.25f; a.Photos[1].Magnet = 5;
            var b = Album.Load(a.Save());
            Assert.AreEqual(b.Save(), Album.Load(b.Save()).Save());
            Assert.AreEqual(5, b.Photos.Count);
            Assert.AreEqual(a.Photos[1].Caption, b.Photos[1].Caption);
            Assert.AreEqual("picture-3", b.Door[0].File);
            Assert.AreEqual("picture-1", b.Door[1].File, "the last one put up is on top");
            Assert.AreEqual(0.7123f, b.Door[1].At.y, 1e-4f);
            Assert.AreEqual(-4.25f, b.Door[0].Tilt, 1e-4f);
        }

        [Test]
        public void ABrokenAlbumKeepsWhatItCan()
        {
            foreach (string text in new[] { null, "", "\n\n", "what is this", "a\tb\tc", "\t\t\t\t\t\t\t" }) Assert.AreEqual(0, Album.Load(text).Photos.Count);
            var a = Album.Load("good\tToday\t1\tNaN\t99\tx\t77\tHi\r\n../../etc\tToday\t1\t0.2\t1\t0\t0\tNo\nC:\\x\tToday\t0\t0\t0\t0\t0\tNo\ngood\tToday\t2\t0.2\t1\t0\t0\tTwice\ngood-2\tToday\t0\t0\t0\t0\t0\tYes");
            Assert.AreEqual(2, a.Photos.Count);
            Assert.AreEqual("Hi", a.Photos[0].Caption);
            Assert.AreEqual(1, a.Door.Count);
            Assert.AreEqual(Album.Within(a.Door[0].At), a.Door[0].At);
            Assert.Less(a.Door[0].Magnet, Album.Magnets);
        }

        [Test]
        public void WhatIsWrittenFitsAndCannotBreakTheFile()
        {
            Assert.AreEqual("ab", Album.Written("a\t\n\rb"));
            Assert.AreEqual(Album.Words, Album.Written(new string('w', 99)).Length);
            Assert.AreEqual("", Album.Written(null));
        }

        [Test]
        public void AFullAlbumTakesNoMore()
        {
            var a = With(Album.Most);
            Assert.IsTrue(a.Full);
            Assert.IsFalse(a.Add(new Photo { File = "one-more" }));
            Assert.IsFalse(With(1).Add(new Photo { File = "picture-0" }), "the same file twice");
        }

        [Test]
        public void OnlyAFewFavouritesFitOnTheFridge()
        {
            var a = With(8);
            for (int i = 0; i < Album.OnDoor; i++) Assert.IsTrue(a.Pin(a.Photos[i], a.Room()));
            Assert.IsFalse(a.Pin(a.Photos[6], a.Room()));
            Assert.IsTrue(a.Pin(a.Photos[2], new Vector2(9f, 9f)), "moving one that's up is fine");
            Assert.AreEqual(Album.High, a.Photos[2].At);
            Assert.AreSame(a.Photos[2], a.Door[Album.OnDoor - 1]);
            a.Unpin(a.Photos[2]);
            Assert.IsTrue(a.Pin(a.Photos[6], a.Room()));
            a.Throw(a.Photos[6]);
            Assert.AreEqual(Album.OnDoor - 1, a.Door.Count, "out of the album is off the fridge as well");
            Assert.AreEqual(7, a.Photos.Count);
        }

        [Test]
        public void WithoutBeingToldTheyHangNextToEachOther()
        {
            var a = With(Album.OnDoor);
            foreach (var p in a.Photos)
            {
                Vector2 at = a.Room();
                Assert.AreEqual(Album.Within(at), at, "clear of the handle and the grille");
                Assert.IsNull(a.Under(at), "nothing's there yet");
                a.Pin(p, at);
            }
            for (int i = 0; i < a.Door.Count; i++)
                for (int j = 0; j < i; j++)
                    Assert.IsTrue(Mathf.Abs(a.Door[i].At.x - a.Door[j].At.x) > Album.Wide || Mathf.Abs(a.Door[i].At.y - a.Door[j].At.y) > Album.Tall, $"{i} covers {j}");
        }

        [Test]
        public void TheOneOnTopIsTheOneYouPointAt()
        {
            var a = With(2);
            a.Pin(a.Photos[0], new Vector2(0.2f, 0.9f)); a.Pin(a.Photos[1], new Vector2(0.24f, 0.9f));
            Assert.AreSame(a.Photos[1], a.Under(new Vector2(0.22f, 0.9f)));
            Assert.AreSame(a.Photos[0], a.Under(new Vector2(0.14f, 0.9f)));
            Assert.IsNull(a.Under(new Vector2(0.4f, 0.9f)));
            // Its corner turns away under the pointer.
            Vector2 corner = new Vector2(0.24f + Album.Wide * 0.49f, 0.9f + Album.Tall * 0.49f);
            Assert.AreSame(a.Photos[1], a.Under(corner));
            a.Photos[1].Tilt = 15f;
            Assert.AreNotSame(a.Photos[1], a.Under(corner));
        }

        [Test]
        public void EveryPictureOnTheFridgeCanBeReachedWithKeys()
        {
            var a = With(Album.OnDoor);
            foreach (var p in a.Photos) a.Pin(p, a.Room());
            var ways = new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
            foreach (var start in a.Photos)
            {
                var found = new List<Photo> { start };
                for (int i = 0; i < found.Count; i++) foreach (var way in ways) { var next = a.Beside(found[i], way); if (!found.Contains(next)) found.Add(next); }
                Assert.AreEqual(Album.OnDoor, found.Count);
            }
            Assert.IsNull(new Album().Beside(null, Vector2.up));
            Assert.IsNotNull(a.Beside(null, Vector2.zero));
        }

        [Test]
        public void EveryPictureInTheAlbumCanBeReachedWithKeys()
        {
            foreach (int many in new[] { 1, 2, 7, 8, 9, 21, Album.Most })
            {
                var a = With(many);
                var found = new List<int> { many - 1 };
                for (int i = 0; i < found.Count; i++)
                    foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int next = a.Next(found[i], x, y);
                        Assert.GreaterOrEqual(next, 0); Assert.Less(next, many);
                        if (!found.Contains(next)) found.Add(next);
                    }
                Assert.AreEqual(many, found.Count);
            }
            Assert.AreEqual(0, new Album().Next(0, 1, 0));
        }

        // ------------------------------------------------------------------ the camera

        [Test]
        public void TheCameraAndTheAlbumCanBeReachedFromEverywhere()
        {
            foreach (var use in new[] { Use.Camera, Use.Album })
                foreach (var from in new[] { Floor.Mat, new Vector2(0f, -2.1f), new Vector2(2.1f, 1.5f), new Vector2(-1.8f, 1.9f), new Vector2(Floor.NookLeft + 0.25f, Floor.NookZ), Floor.FridgeStand })
                {
                    var p = new Party();
                    var g = p.Guests[0];
                    g.At = Floor.Clear(from); g.Set(Doing.Free);
                    g.Go(use);
                    Run(p, 9f);
                    Assert.AreEqual(use, g.Near(p, out _), $"from {from} they got to {g.At}");
                }
        }

        [Test]
        public void ThereIsOnlyOneCamera()
        {
            var (p, a, b) = Two();
            Assert.AreEqual(Use.Camera, a.Near(p, out _));
            b.Lens = Lens.Eye;
            Assert.IsTrue(p.Snapping(a)); Assert.IsFalse(p.Snapping(b));
            Assert.AreNotEqual(Use.Camera, a.Near(p, out _));
            Assert.AreEqual(1, p.Holder);
            b.Vanish();
            Assert.AreEqual(-1, p.Holder, "whoever goes home leaves it here");
            Assert.AreEqual(Use.Camera, a.Near(p, out _));
        }

        [Test]
        public void WhoeverSitsDownHasPutItBack()
        {
            foreach (Doing next in System.Enum.GetValues(typeof(Doing)))
            {
                var (p, a, _) = Two();
                a.Lens = Lens.Selfie;
                if (next == Doing.Free) continue;
                a.Set(next);
                Assert.AreEqual(Lens.None, a.Lens, next.ToString());
                Assert.AreEqual(-1, p.Holder);
            }
        }

        [Test]
        public void TheFrameFitsEveryScreen()
        {
            foreach (var lens in new[] { Lens.Eye, Lens.Selfie })
                foreach (float aspect in new[] { 16f / 9f, 8f / 9f, 4f / 3f, 21f / 9f, 0.5f })
                {
                    float side = Snap.Side(aspect), wide = Snap.Wide(lens, aspect);
                    Assert.LessOrEqual(side, 0.95f); Assert.LessOrEqual(side, aspect);
                    Assert.Greater(wide, Snap.Open(lens)); Assert.Less(wide, 115f);
                    Assert.AreEqual(Mathf.Tan(Snap.Open(lens) * 0.5f * Mathf.Deg2Rad), Mathf.Tan(wide * 0.5f * Mathf.Deg2Rad) * side, 1e-4f, "what's in the frame is what's in the picture");
                }
        }

        [Test]
        public void HandsAreOnTheCamera()
        {
            var s = new Stance();
            foreach (var lens in new[] { Lens.Eye, Lens.Selfie })
                for (float pitch = -Snap.Steepest; pitch <= Snap.Steepest; pitch += 9f)
                    foreach (float yaw in new[] { -25f, 0f, 25f })
                    {
                        var g = new Guest { At = Vector2.zero, Turn = 0f, Now = Doing.Free, Lens = lens, Yaw = yaw, Pitch = pitch };
                        s.Take(g, 2f, 0.6f, new Vector3(0f, 1f, 3f));
                        Assert.IsTrue(s.CamShown);
                        Assert.Less((s.At[(int)Limb.HandR] - s.Cam).magnitude, 0.14f, $"{lens} {yaw} {pitch}: right hand");
                        if (lens == Lens.Eye) Assert.Less((s.At[(int)Limb.HandL] - s.Cam).magnitude, 0.14f, $"{yaw} {pitch}: left hand");
                    }
            var free = new Guest { At = Vector2.zero, Now = Doing.Free };
            s.Take(free, 2f, 0.6f, new Vector3(0f, 1f, 3f));
            Assert.IsFalse(s.CamShown);
        }

        [Test]
        public void ASelfieShowsTheirFace()
        {
            var s = new Stance();
            Vector3 middle = new Vector3(0f, 0f, -0.4f);
            for (float turn = 0f; turn < 360f; turn += 30f)
                for (float pitch = -Snap.Steepest; pitch <= Snap.Steepest; pitch += 15f)
                {
                    Vector3 neck = middle + new Vector3(0f, 0.97f, 0f), from = Snap.From(Lens.Selfie, neck, turn, pitch), way = Snap.Way(Lens.Selfie, turn, pitch);
                    Assert.IsTrue(Snap.Shows(from, way, Snap.Open(Lens.Selfie), neck + new Vector3(0f, 0.14f, 0f)), $"{turn} {pitch}");
                    Assert.IsFalse(Snap.Shows(from, -way, Snap.Open(Lens.Selfie), neck + new Vector3(0f, 0.14f, 0f)));
                }
        }

        [Test]
        public void WallsHideWhoIsBehindThem()
        {
            Vector3 cook = new Vector3(Floor.FridgeStand.x, 1.1f, Floor.FridgeStand.y), deep = new Vector3(-4.2f, 1.1f, -1.9f), player = new Vector3(Floor.NookX, 1.1f, Floor.NookZ);
            Assert.IsFalse(Snap.Shows(deep, (player - deep).normalized, Snap.EyeOpen, player), "from the near end of the kitchen into the nook");
            Assert.IsTrue(Snap.Shows(cook, (player - cook).normalized, Snap.EyeOpen, player), "but from the fridge you see it over the bar");
            Assert.IsTrue(Snap.Shows(new Vector3(0f, 1.1f, 1f), Vector3.back, Snap.EyeOpen, new Vector3(0.2f, 1.1f, -1f)));
        }

        [Test]
        public void CaptionsSayWhoAndWhere()
        {
            Vector2 room = new Vector2(0f, 0f), kitchen = Floor.FridgeStand, nook = new Vector2(Floor.NookX, Floor.NookZ);
            Assert.AreEqual("P1, by P1", Snap.Caption(1, Lens.Selfie, room));
            Assert.AreEqual("P1 & P2", Snap.Caption(3, Lens.Eye, room));
            Assert.AreEqual("P2, kitchen", Snap.Caption(2, Lens.Eye, kitchen));
            Assert.AreEqual("The game nook", Snap.Caption(0, Lens.Eye, nook));
            Assert.AreEqual("The whole gang", Snap.Caption((1 << Party.Most) - 1, Lens.Selfie, room));
            for (int who = 0; who < 1 << Party.Most; who++)
                foreach (var at in new[] { room, kitchen, nook })
                    foreach (var lens in new[] { Lens.Eye, Lens.Selfie })
                    {
                        string c = Snap.Caption(who, lens, at);
                        Assert.IsNotEmpty(c);
                        Assert.AreEqual(Album.Written(c), c, "it fits under the picture");
                    }
        }

        [Test]
        public void APrintComesOutAndGetsItsColours()
        {
            float slid = 0f, there = 0f;
            for (float t = 0f; t < Snap.ReadyAt; t += Frame60) { Assert.GreaterOrEqual(Snap.Print(t), slid); slid = Snap.Print(t); }
            Assert.AreEqual(1f, slid, 1e-3f);
            Assert.AreEqual(0f, Snap.Print(Snap.ReadyAt));
            for (float t = 0f; t < 6f; t += Frame60) { Assert.GreaterOrEqual(Snap.Developed(t), there); there = Snap.Developed(t); }
            Assert.AreEqual(1f, there, 1e-3f);
            Assert.AreEqual(1f, Snap.Flash(0f), 1e-3f);
            Assert.AreEqual(0f, Snap.Flash(Snap.FlashTime));
            Assert.AreEqual(0f, Snap.Flash(99f));
        }

        [Test]
        public void FilmKeepsLightLightAndNothingQuiteBlack()
        {
            const int Side = 64;
            byte last = 0;
            for (int light = 0; light < 256; light += 15)
            {
                var pixels = new byte[Side * Side * 4];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = (byte)light;
                Film.Develop(pixels, Side);
                long sum = 0;
                int mid = (Side / 2 * Side + Side / 2) * 4;
                for (int i = 0; i < 16; i++) sum += pixels[mid + i * 4];
                byte grey = (byte)(sum / 16);
                Assert.Greater(grey, last, "brighter stays brighter: " + light);
                Assert.Greater(grey, 5);
                last = grey;
                if (light > 60) Assert.Less(pixels[0], pixels[mid], "the corners are darker");
                Assert.AreEqual(255, pixels[mid + 3]);
            }
            Assert.Greater(last, 225);
        }
    }
}
