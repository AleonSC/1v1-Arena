using System.IO;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>The lobby's props, moved about in the dev mode.</summary>
    [Parallelizable(ParallelScope.None)] // there's only one floor
    public class DecorTests
    {
        static string Resource(string name) => Path.Combine(Application.dataPath, "Resources", "Den", name);

        [SetUp]
        public void Open() { Props.Read(File.ReadAllText(Resource("Props.txt"))); Floor.Arrange(null); Floor.Furnish(new Placed[0]); }

        [TearDown]
        public void PutBack() { Floor.Arrange(null); Floor.Furnish(new Placed[0]); }

        static Placement Get(Decor d, string name) => d.All.First(p => p.Own && p.Of.Name == name);
        static void Move(Placement p, float x, float z, float turn = 0f) => p.Now = new Posed(new Vector3(x, p.Now.At.y, z), p.Now.Turn + turn, p.Now.Lean, p.Now.Size);
        static void Near(Vector2 a, Vector2 b, float by = 0.002f) => Assert.Less((a - b).magnitude, by, $"{a} is not {b}");

        /// <summary>Somebody walks there. False if they never arrive.</summary>
        static bool Walks(Vector2 from, Vector2 to)
        {
            for (int i = 0; i < 1200; i++)
            {
                if ((to - from).magnitude < 0.08f) return true;
                Vector2 way = Floor.Way(from, to) - from;
                from = Floor.Clear(from + way.normalized * Mathf.Min(way.magnitude, 0.035f), Floor.Body - 0.04f);
            }
            return false;
        }

        [Test]
        public void TheRoomsOwnPropsStandWhereTheFloorPlanSaysSo()
        {
            var own = Props.All.Where(p => p.Own).ToList();
            Assert.Greater(own.Count, 35);
            Assert.AreEqual(Props.All.Count, Props.All.Select(p => p.Name).Distinct().Count(), "every name just once");
            foreach (var p in own)
                if (Floor.IsThing(p.Name, out var t)) { Near(t.At, p.Home.Spot); Assert.AreEqual(0f, Mathf.DeltaAngle(t.Turn, p.Home.Turn), 0.1f, p.Name); }
            foreach (string used in new[] { "Couch", "Beanbag", "Loveseat", "SofaTable", "Shelf", "FloorLamp" }) Assert.IsTrue(Props.Find(used).Used, used);
            foreach (var l in Floor.Litter) Assert.IsTrue(own.Any(p => (p.Home.Spot - l.At).magnitude < 0.002f && p.Name.StartsWith(l.Name)), l.Name + ": build the room again (Art/Den/README.md)");
            Assert.IsTrue(Props.Find("PosterZombies").Hangs && Props.Find("Clock").Hangs && !Props.Find("Couch").Hangs && !Props.Find("Shelf").Hangs);
        }

        [Test]
        public void NothingHangsAcrossADoorInTheHallway()
        {
            const float trim = 0.076f; // how far the wood round a doorway reaches past it (frame_round in hall.py)
            foreach (var p in Props.All.Where(p => p.Own && p.Hangs))
            {
                Vector3 at = p.Home.At;
                bool left = Mathf.Abs(at.x - Floor.HallLeft) < 0.1f, right = Mathf.Abs(at.x - Floor.HallRight) < 0.1f;
                if (!(left || right) || at.z > -Floor.Deep) continue;
                float from = left ? Floor.BedWayNear : Floor.BathWayNear, to = left ? Floor.BedWayFar : Floor.BathWayFar;
                Assert.IsTrue(at.z + p.Half.x < from - trim || at.z - p.Half.x > to + trim, p.Name);
            }
        }

        [Test]
        public void NothingChangesUntilSomebodyMovesSomething()
        {
            var way = Floor.Way(new Vector2(-2.3f, 1.38f), new Vector2(0.6f, -2.1f));
            var d = new Decor();
            Assert.IsFalse(d.Changed);
            Assert.IsFalse(d.Write().Split('\n').Any(l => l.Length > 0 && !l.StartsWith("#")));
            Floor.Arrange(d);
            Near(way, Floor.Way(new Vector2(-2.3f, 1.38f), new Vector2(0.6f, -2.1f)), 1e-5f);
            Assert.AreEqual(File.ReadAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "Den", "layout.json")).Replace("\r", ""), Floor.Json().Replace("\r", ""));
            Assert.IsEmpty(Decor.Troubles(), string.Join(", ", Decor.Troubles()));
        }

        [Test]
        public void WhatsBeenSavedComesBackTheSame()
        {
            var d = new Decor();
            Move(Get(d, "Couch"), 0.4f, -1.3f, 15f);
            d.Remove(Get(d, "Tapes"));
            Get(d, "PosterZombies").Now.Lean = -8f;
            Get(d, "Plant").Solid = false;
            d.Add(Props.Find("Teddy"), new Posed(new Vector3(1.25f, 0.57f, -1.1f), 200f, 0f, 1.5f));
            d.Add(new Decoration { Name = Props.Added + "My Chair", Label = "My Chair", Mid = new Vector3(0f, 0.4f, 0f), Half = new Vector3(0.3f, 0.4f, 0.25f) }, new Posed(new Vector3(2f, 0f, -0.4f), 90f)).Solid = true;
            string text = d.Write();
            var back = Decor.Read(text.Replace("\n", "\r\n"));
            Assert.AreEqual(text, back.Write());
            Assert.IsTrue(back.Changed && Get(back, "Tapes").Gone && !Get(back, "Plant").Solid);
            var chair = back.All.Last();
            Assert.IsTrue(chair.Of.Missing && chair.Solid, "nobody has the model, but it isn't forgotten");
            Assert.AreEqual(0.3f, chair.Of.Half.x, 1e-3f);
            foreach (var p in back.All.Where(p => p.Own)) Decor.Home(p);
            back.All.RemoveAll(p => !p.Own);
            Assert.IsFalse(back.Changed);
        }

        [Test]
        public void PaintIsSavedToo()
        {
            var d = new Decor();
            d.Paint[(int)Surface.Wallpaper] = 0x00508a;
            d.Paint[(int)Surface.Trim] = 0x000000;
            Assert.IsTrue(d.Changed);
            var back = Decor.Read(d.Write().Replace("\n", "\r\n"));
            Assert.AreEqual(d.Paint, back.Paint, "black is a colour, and what hasn't been painted stays that way");
            Assert.AreEqual(d.Write(), back.Write());
            Assert.IsFalse(Decor.Read("paint | trim\npaint | trim | red\npaint | trim | #12345\npaint | trim | 1234567\npaint | sofa | 123456\npaint").Changed);
        }

        /// <summary>The shader finds what's trim and what's a board by the colours in the models.</summary>
        [Test]
        public void TheShaderKnowsTheTrimByItsColour()
        {
            string shader = File.ReadAllText(Resource("Den.cginc")), art = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "Den");
            string Numbers(uint c) => $"float3({c >> 16}, {c >> 8 & 255}, {c & 255}) / 255";
            StringAssert.Contains(Numbers(Decor.Built[(int)Surface.Trim]), shader); StringAssert.Contains(Numbers(Decor.Built[(int)Surface.Boards]), shader); StringAssert.Contains(Numbers(0x6b4326), shader);
            StringAssert.Contains("TIMBER = '#" + Decor.Built[(int)Surface.Trim].ToString("x6") + "'", File.ReadAllText(Path.Combine(art, "base.py")));
            StringAssert.Contains("planks=('Panel', '#" + Decor.Built[(int)Surface.Boards].ToString("x6") + "'), rail='#6b4326'", File.ReadAllText(Path.Combine(art, "room.py")));
        }

        [Test]
        public void NonsenseIsLeftOut()
        {
            var d = Decor.Read("move | Nothing | 0 0 0 0 0 1 | solid\nmove | Couch | 0 0 zero 0 0 1\nadd\n\nhide | Couch\nadd | Teddy | 1 2\nadd | Sofa | 0 0 0 0 0 1\nmove | Couch | 0 9 0 0 40 3 | solid\nadd | Teddy | 0 0 0 0 0 NaN\nadd | Teddy | 0 0 0 0 0 99");
            var couch = Get(d, "Couch");
            Assert.IsFalse(couch.Gone, "somebody sits on it");
            Assert.AreEqual(0f, couch.Now.At.y); Assert.AreEqual(1f, couch.Now.Size); Assert.AreEqual(0f, couch.Now.Lean);
            Assert.AreEqual(1, d.All.Count(p => !p.Own));
            Assert.AreEqual(Decor.Most, d.All.Last().Now.Size);
            Assert.IsFalse(Decor.Read(null).Changed);
        }

        [Test]
        public void SeatsAndSpotsGoAlongWithWhatTheyBelongTo()
        {
            var seats = Floor.Seats.ToArray();
            var phone = Floor.Spots.First(s => s.What == Use.Phone);
            var d = new Decor();
            var couch = Get(d, "Couch");
            Move(couch, 0.3f, -0.9f, 90f);
            Move(Get(d, "SofaTable"), 1.0f, -1.9f);
            Floor.Arrange(d);
            foreach (int i in new[] { 4, 5, 6 })
            {
                // Turned a quarter to the right, what was in front of it is now to its right.
                Vector2 off = seats[i].At - new Vector2(0.54f, 0.02f), now = Floor.Seats[i].At - new Vector2(0.3f, -0.9f);
                Near(new Vector2(off.y, -off.x), now);
                Assert.AreEqual(90f, Mathf.DeltaAngle(seats[i].Turn, Floor.Seats[i].Turn), 0.01f);
            }
            Near(seats[0].At, Floor.Seats[0].At);
            Near(phone.From + new Vector2(1.12f, -1.92f), Floor.Spots.First(s => s.What == Use.Phone).From);
            Near(new Vector2(1.0f, -1.9f), Floor.Thing("SofaTable").At);
            Floor.Arrange(new Decor());
            for (int i = 0; i < seats.Length; i++) { Near(seats[i].At, Floor.Seats[i].At, 1e-5f); Near(seats[i].From, Floor.Seats[i].From, 1e-5f); }
        }

        [Test]
        public void PeopleWalkRoundWhateverStandsThereNow()
        {
            var d = new Decor();
            // A bookcase right in the way, and the couch at the wall on the right.
            Move(Get(d, "Couch"), 2.5f, -1.1f, 270f);
            d.Add(Props.Find("Bookcase"), new Posed(new Vector3(-1.6f, 0f, -0.5f), 0f));
            Floor.Arrange(d);
            Assert.IsTrue(Floor.Blocked(new Vector2(-1.6f, -0.5f)));
            Assert.IsFalse(Floor.Blocked(new Vector2(0.8f, -1.0f)), "that's where the couch was");
            Assert.IsFalse(Floor.Blocked(Floor.Clear(new Vector2(-1.6f, -0.5f)), Floor.Body - 0.02f));
            var from = Floor.Mat;
            Assert.IsEmpty(Decor.Troubles(), string.Join(", ", Decor.Troubles()));
            foreach (var s in Floor.Seats) Assert.IsTrue(Walks(from, s.From), $"{s.Kind} at {s.At}");
            foreach (var s in Floor.Spots) if (s.What != Use.Arcade && !Floor.InAttic(s.From)) Assert.IsTrue(Walks(from, s.From), s.What.ToString()); // nobody has bought one, and there are stairs to the attic: see AtticTests
            Assert.IsTrue(Walks(new Vector2(-4.2f, -1f), Floor.Doormat), "from the kitchen to the bedroom");
            Assert.IsTrue(Walks(new Vector2(-4.2f, -1f), new Vector2(9f, -2f)) && Walks(new Vector2(9f, 4f), from), "out to the yard and back");
            Assert.IsEmpty(Decor.Troubles(), string.Join(", ", Decor.Troubles()));
        }

        [Test]
        public void PutBackItsWalkedTheWayItWasBuilt()
        {
            // Somebody goes down to the basement and back while a couch and a bookcase stand in the way: what's measured then is no use afterwards.
            var cellar = new Vector2(-8.22f, -1.50f - Floor.Under);
            var d = new Decor();
            Move(Get(d, "Couch"), 2.5f, -1.1f, 270f);
            d.Add(Props.Find("Bookcase"), new Posed(new Vector3(-4.23f, 0f, -0.35f), 0f)); // between the bar and the stove
            Floor.Arrange(d);
            Floor.Way(Floor.CellarIn, cellar); Floor.Way(cellar, Floor.Mat);
            Floor.Arrange(null);
            foreach (var from in new[] { Floor.FridgeStand, new Vector2(-4.2f, -1.9f) })
                foreach (var s in Floor.Seats) Assert.IsTrue(Walks(from, s.From), $"{s.Kind} at {s.At} from {from}");
        }

        [Test]
        public void WhatNobodyGetsToIsSaid()
        {
            var d = new Decor();
            d.Add(Props.Find("Bookcase"), new Posed(new Vector3(-3.16f, 0f, 0.99f), 0f)); // in the doorway to the kitchen
            Floor.Arrange(d);
            var all = Decor.Troubles();
            Assert.Contains("the fridge", all); Assert.Contains("the catalogue", all);
            Assert.IsFalse(all.Contains("the couch"));
            d.All.Last().Solid = false;
            Floor.Arrange(d);
            Assert.IsEmpty(Decor.Troubles());
        }

        [Test]
        public void TheRugTakesItsHeightAlong()
        {
            var d = new Decor();
            var rug = Get(d, "Rug");
            Move(rug, 0.9f, -0.2f, 90f); // it's 1.50 by 1.25, half
            Floor.Arrange(d);
            Assert.AreEqual(Floor.RugTop, Floor.Ground(0.9f, 1.15f), 1e-5f, "now it's the long way");
            Assert.AreEqual(0f, Floor.Ground(2.25f, -0.2f), 1e-5f);
            d.Remove(rug);
            Floor.Arrange(d);
            Assert.AreEqual(0f, Floor.Ground(0.9f, -0.2f), 1e-5f);
            Floor.Arrange(null);
            Assert.AreEqual(Floor.RugTop, Floor.Ground(2.12f, 0.35f), 1e-5f);
        }

        [Test]
        public void DraggedThingsStandOnWhatsThere()
        {
            var d = new Decor();
            Vector3 eye = new Vector3(0.45f, 2.35f, -5.75f);
            Posed To(Placement p, Vector3 at, bool walls = false) { Assert.IsTrue(d.Drag(p, eye, (at - eye).normalized, Vector3.zero, 0f, true, walls, out var to)); return to; }
            var teddy = d.Add(Props.Find("Teddy"), new Posed(Vector3.zero, 0f));
            Near(new Vector2(-1.5f, 0.9f), To(teddy, new Vector3(-1.5f, 0f, 0.9f)).Spot, 0.04f);
            Assert.AreEqual(Floor.RugTop, To(teddy, new Vector3(2.9f, 0f, 0.7f)).At.y, 1e-4f);
            Assert.AreEqual(0.405f, To(teddy, new Vector3(1.87f, 0.405f, -0.06f)).At.y, 0.006f, "on the coffee table");
            Assert.AreEqual(Floor.BarTop, To(teddy, new Vector3(-3.0f, Floor.BarTop, -0.8f)).At.y, 1e-4f, "on the bar");
            Assert.AreEqual(0f, To(Get(d, "Beanbag"), new Vector3(1.87f, 0.405f, -0.06f)).At.y, "a bean bag stays on the floor");
            // Never into a wall.
            var case_ = d.Add(Props.Find("Bookcase"), new Posed(Vector3.zero, 0f));
            var put = To(case_, new Vector3(4.5f, 0f, 2.4f));
            Assert.LessOrEqual(put.At.x + 0.42f, Floor.RightWall + 1e-3f); Assert.LessOrEqual(put.At.z + 0.16f, Floor.Deep + 1e-3f);
            // A poster goes along the walls, and faces into the room.
            var poster = Get(d, "PosterZombies"); float frame = poster.Of.Half.z - poster.Of.Mid.z; // its back is what touches the wall
            var hung = To(poster, new Vector3(-0.4f, 1.8f, Floor.Deep));
            Assert.AreEqual(180f, hung.Turn, 0.01f); Assert.AreEqual(Floor.Deep, hung.At.z + frame, 0.02f); Assert.AreEqual(1.8f, hung.At.y, 0.03f);
            hung = To(poster, new Vector3(Floor.RightWall, 1.6f, -0.9f));
            Assert.AreEqual(270f, hung.Turn, 0.01f); Assert.AreEqual(Floor.RightWall, hung.At.x + frame, 0.02f);
            // From in there you see the wall that's missing from outside.
            eye = new Vector3(0.5f, 1.5f, 1f);
            hung = To(poster, new Vector3(-2.4f, 1.5f, -Floor.Deep), true);
            Assert.AreEqual(0f, hung.Turn, 0.01f); Assert.AreEqual(-Floor.Deep, hung.At.z - frame, 0.02f);
            // In the hallway it hangs on the boards, not in them.
            eye = new Vector3((Floor.HallLeft + Floor.HallRight) / 2f, 1.5f, -Floor.Deep - 0.6f);
            hung = To(poster, new Vector3(Floor.HallLeft, 1.4f, eye.z - 0.5f), true);
            Assert.AreEqual(90f, hung.Turn, 0.01f); Assert.Greater(hung.At.x - frame, Floor.HallLeft + 0.02f); Assert.Less(hung.At.x - frame, Floor.HallLeft + 0.04f);
        }

        [Test]
        public void TheBedroomIsLeftToWhoeverSleepsThere()
        {
            var into = new Vector3((Floor.BedLeft + Floor.BedRight) / 2f, 0f, (Floor.BedNear + Floor.BedFar) / 2f);
            Assert.IsTrue(Floor.InBedroom(new Vector2(into.x, into.z)));
            Assert.IsFalse(Floor.InBedroom(Decor.Fit(Props.Find("Teddy"), new Posed(into, 0f)).Spot));
        }

        [Test]
        public void OutAndInAreEachOthersOpposite()
        {
            var p = new Posed(new Vector3(1f, 2f, 3f), 250f, 33f, 1.7f);
            var own = new Vector3(0.3f, -0.4f, 0.9f);
            Assert.Less((p.In(p.Out(own)) - own).magnitude, 1e-4f);
            Assert.Less((new Posed(Vector3.zero, 90f).Out(Vector3.forward) - Vector3.right).magnitude, 1e-5f);
            Assert.Less((new Posed(Vector3.zero, 0f, 90f).Out(Vector3.right) - Vector3.up).magnitude, 1e-5f);
        }

        [Test]
        public void TheLobbyThatShipsWorks()
        {
            string path = Resource("Lobby.txt");
            if (!File.Exists(path)) return; // it's still the way it was built
            var d = Decor.Read(File.ReadAllText(path));
            Floor.Arrange(d);
            Assert.IsEmpty(Decor.Troubles(), "Nobody gets there any more: " + string.Join(", ", Decor.Troubles()));
        }
    }
}
