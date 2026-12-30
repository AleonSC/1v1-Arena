using System.Collections.Generic;
using System.IO;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    public class KitchenTests
    {
        const float Frame60 = 1f / 60f;

        static int[] Round(Perks p, int result, int red, int blue, int toWin = 5)
        {
            var gains = new int[2];
            p.Round(result, red, blue, toWin, gains);
            return gains;
        }

        static Perks Ate(Food red, Food blue = Food.None)
        {
            var p = new Perks();
            p.Begin(red, blue);
            return p;
        }

        [Test]
        public void TheMenuIsInOrderAndPayable()
        {
            for (int i = 0; i < Kitchen.Menu.Length; i++)
            {
                var d = Kitchen.Menu[i];
                Assert.AreEqual((Food)(i + 1), d.Food);
                Assert.AreSame(d, Kitchen.Of(d.Food));
                Assert.That(d.Price, Is.InRange(100, 400), d.Name);
                Assert.That(d.Weeks, Is.InRange(1, 3), d.Name);
                Assert.IsNotEmpty(d.Does); Assert.IsNotEmpty(d.Short);
            }
            Assert.IsNull(Kitchen.Of(Food.None));
            Assert.IsNull(Kitchen.Of((Food)200));
        }

        [Test]
        public void WithNothingEatenARoundIsWorthOne()
        {
            var p = Ate(Food.None);
            CollectionAssert.AreEqual(new[] { 1, 0 }, Round(p, 0, 2, 3));
            CollectionAssert.AreEqual(new[] { 0, 1 }, Round(p, 1, 2, 3));
            CollectionAssert.AreEqual(new[] { 0, 0 }, Round(p, -1, 2, 3));
            Assert.AreEqual(Food.None, p.Did);
        }

        [Test]
        public void PizzaForgivesTheFirstLoss()
        {
            var p = Ate(Food.Pizza);
            CollectionAssert.AreEqual(new[] { 1, 0 }, Round(p, 0, 0, 0));
            Assert.IsTrue(p.On(0), "a win doesn't use it up");
            CollectionAssert.AreEqual(new[] { 0, 0 }, Round(p, 1, 1, 0));
            Assert.AreEqual(Food.Pizza, p.Did); Assert.AreEqual(0, p.By);
            CollectionAssert.AreEqual(new[] { 0, 1 }, Round(p, 1, 1, 0), "only once");
            Assert.AreEqual(Food.None, p.Did);
        }

        [Test]
        public void WingsCutBothWays()
        {
            var p = Ate(Food.Wings);
            CollectionAssert.AreEqual(new[] { 0, 0 }, Round(p, -1, 0, 0), "a draw isn't a win");
            CollectionAssert.AreEqual(new[] { 0, 2 }, Round(p, 1, 0, 0));
            CollectionAssert.AreEqual(new[] { 1, 0 }, Round(p, 0, 0, 2));
            p = Ate(Food.Wings, Food.Wings);
            CollectionAssert.AreEqual(new[] { 2, 0 }, Round(p, 0, 0, 0), "not 3");
            Assert.AreEqual(0, p.By);
            CollectionAssert.AreEqual(new[] { 0, 1 }, Round(p, 1, 2, 0), "both are used up");
            p = Ate(Food.Wings, Food.Pizza);
            CollectionAssert.AreEqual(new[] { 0, 0 }, Round(p, 0, 0, 0), "forgiven");
            Assert.IsTrue(p.On(0), "and the wings wait for a win that counts");
            CollectionAssert.AreEqual(new[] { 2, 0 }, Round(p, 0, 0, 0));
        }

        [Test]
        public void SodaTakesTheDraws()
        {
            var p = Ate(Food.None, Food.Soda);
            for (int i = 0; i < 3; i++) CollectionAssert.AreEqual(new[] { 0, 1 }, Round(p, -1, 0, i));
            Assert.AreEqual(1, p.By);
            CollectionAssert.AreEqual(new[] { 0, 0 }, Round(Ate(Food.Soda, Food.Soda), -1, 0, 0));
        }

        [Test]
        public void MacAndCheeseIsForComebacks()
        {
            var p = Ate(Food.Mac);
            CollectionAssert.AreEqual(new[] { 1, 0 }, Round(p, 0, 1, 3), "not their match point yet");
            CollectionAssert.AreEqual(new[] { 2, 0 }, Round(p, 0, 2, 4));
            CollectionAssert.AreEqual(new[] { 1, 0 }, Round(p, 0, 2, 4), "once");
            CollectionAssert.AreEqual(new[] { 1, 0 }, Round(Ate(Food.Mac), 0, 4, 4), "level isn't behind");
            CollectionAssert.AreEqual(new[] { 0, 1 }, Round(Ate(Food.Mac), 1, 2, 4), "theirs is worth what it always is");
        }

        [Test]
        public void GarlicBreadStopsTheOther()
        {
            foreach (var d in Kitchen.Menu)
            {
                var p = Ate(Food.Garlic, d.Food);
                Assert.IsTrue(p.Off(1)); Assert.IsFalse(p.On(1)); Assert.IsFalse(p.MaySwap(1));
                CollectionAssert.AreEqual(new[] { 1, 0 }, Round(p, 0, 0, 0), d.Name);
                CollectionAssert.AreEqual(new[] { 0, 0 }, Round(p, -1, 0, 0), d.Name);
                CollectionAssert.AreEqual(new[] { 0, 1 }, Round(p, 1, 4, 2), d.Name);
            }
        }

        [Test]
        public void ACookieSwapsOneGame()
        {
            var p = Ate(Food.None, Food.Cookie);
            Assert.IsFalse(p.Swap(0));
            Assert.IsTrue(p.MaySwap(1));
            Assert.IsTrue(p.Swap(1));
            Assert.IsFalse(p.Swap(1));
        }

        [Test]
        public void EveryMatchEndsWithExactlyWhatItTakes()
        {
            var r = new System.Random(8);
            for (int n = 0; n < 4000; n++)
            {
                var p = Ate((Food)r.Next(7), (Food)r.Next(7));
                int toWin = 1 + r.Next(7), red = 0, blue = 0, rounds = 0;
                while (red < toWin && blue < toWin && rounds++ < 500)
                {
                    var g = Round(p, r.Next(3) - 1, red, blue, toWin);
                    Assert.IsTrue(g[0] == 0 || g[1] == 0, "never both");
                    red += g[0]; blue += g[1];
                }
                Assert.AreEqual(toWin, Mathf.Max(red, blue));
            }
        }

        [Test]
        public void TheOtherMachineSeesTheSamePerks()
        {
            for (int red = 0; red <= Kitchen.Menu.Length; red++)
                for (int blue = 0; blue <= Kitchen.Menu.Length; blue++)
                    for (int result = -1; result < 2; result++)
                    {
                        Perks here = Ate((Food)red, (Food)blue), there = Ate(Food.Soda, Food.Soda);
                        Round(here, result, 2, 4);
                        var sent = new MemoryStream();
                        var w = new BinaryWriter(sent);
                        here.Write(w);
                        sent.Position = 0;
                        there.Read(new BinaryReader(sent));
                        Assert.AreEqual(sent.Length, sent.Position);
                        for (int side = 0; side < 2; side++)
                        {
                            Assert.AreEqual(here.Ate[side], there.Ate[side]); Assert.AreEqual(here.Used[side], there.Used[side]);
                            Assert.AreEqual(here.On(side), there.On(side)); Assert.AreEqual(here.Off(side), there.Off(side)); Assert.AreEqual(here.MaySwap(side), there.MaySwap(side));
                        }
                        Assert.AreEqual(here.Did, there.Did); Assert.AreEqual(here.By, there.By); Assert.AreEqual(here.Say("P1"), there.Say("P1"));
                    }
            var odd = new Perks();
            odd.Read(new BinaryReader(new MemoryStream(new byte[] { 255, 99, 255, 200 }))); // whatever comes over the line
            Assert.AreEqual(Food.None, odd.Ate[0]); Assert.AreEqual(Food.None, odd.Did); Assert.That(odd.By, Is.InRange(0, 1));
        }

        [Test]
        public void TheFridgeRemembers()
        {
            var f = Fridge.Load("");
            Assert.AreEqual(3, f.Count, "leftovers");
            Assert.IsFalse(f.Eat(Food.Wings), "there are none");
            Assert.IsTrue(f.Eat(Food.Soda));
            Assert.IsFalse(f.Eat(Food.Pizza), "one a match");
            for (int i = 0; i < 20; i++) f.Put(Food.Mac);
            Assert.AreEqual(Fridge.Most, f.Of(Food.Mac));
            var again = Fridge.Load(f.Save());
            Assert.AreEqual(Food.Soda, again.Eaten);
            foreach (var d in Kitchen.Menu) Assert.AreEqual(f.Of(d.Food), again.Of(d.Food), d.Name);
            again.Eaten = Food.None;
            Assert.IsTrue(again.Eat(Food.Pizza)); again.Eaten = Food.None;
            Assert.IsTrue(again.Eat(Food.Cookie)); again.Eaten = Food.None;
            while (again.Eat(Food.Mac)) again.Eaten = Food.None;
            Assert.AreEqual(0, Fridge.Load(again.Save()).Count, "an empty one stays empty");
            Fridge.Load("1|Caviar|Caviar=3;Soda=x;Pizza=99"); Fridge.Load("|||"); Fridge.Load("nonsense");
            Assert.AreEqual(Fridge.Most, Fridge.Load("1|None|Pizza=99").Of(Food.Pizza));
        }

        [Test]
        public void AMealGoesInOrder()
        {
            foreach (var d in Kitchen.Menu)
            {
                bool held = false, cooked = false;
                int bites = 0;
                for (float t = 0f; t < Kitchen.MealTime(d.Food); t += Frame60)
                {
                    float fridge = Kitchen.Fridge(t), micro = Kitchen.Micro(d.Food, t);
                    Assert.That(fridge, Is.InRange(0f, 1f)); Assert.That(micro, Is.InRange(0f, 1f));
                    if (!d.Hot) Assert.AreEqual(0f, micro);
                    if (Kitchen.Holds(d.Food, t) && !held) { held = true; Assert.Greater(fridge, 0.9f, "nothing comes through a shut door"); }
                    if (Kitchen.Cooks(d.Food, t) && !cooked) { cooked = true; Assert.Greater(micro, 0.9f); }
                    if (Kitchen.Hums(d.Food, t)) Assert.AreEqual(0f, micro, 1e-4f, "it's shut while it hums");
                    int now = Kitchen.Bitten(d.Food, t);
                    Assert.GreaterOrEqual(now, bites);
                    if (now > bites) Assert.IsTrue(Kitchen.Holds(d.Food, t), "it's in their hand when they bite");
                    bites = now;
                }
                Assert.IsTrue(held); Assert.AreEqual(d.Hot, cooked); Assert.AreEqual(Kitchen.Bites, bites);
                Assert.Less(Kitchen.MealTime(d.Food), 9f, "nobody waits for ever");
            }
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

        public static readonly Vector2[] Everywhere =
        {
            Floor.Mat, new Vector2(0f, -2.1f), new Vector2(2.1f, 1.5f), new Vector2(-1.5f, -1.9f), new Vector2(1.9f, -0.9f), new Vector2(-1.8f, 1.9f), new Vector2(0.1f, 1.9f),
            new Vector2(Floor.NookX, Floor.NookZ - 0.55f), new Vector2(Floor.NookLeft + 0.25f, Floor.NookZ), new Vector2(Floor.NookRight - 0.25f, -2.7f), new Vector2(-4.0f, -2.2f), new Vector2(-4.8f, -2.2f), new Vector2(-3.5f, 0.45f),
            new Vector2(-1.4f, -6.5f), new Vector2(-4.6f, -5f), new Vector2(-2.3f, -2.9f),
        };

        [Test]
        public void TheFridgeCanBeReachedFromEverywhere()
        {
            foreach (var from in Everywhere)
            {
                var p = new Party();
                var g = p.Guests[0];
                g.At = Floor.Clear(from); g.Set(Doing.Free);
                g.Go(Use.Fridge);
                Run(p, 8f);
                Assert.AreEqual(Doing.Free, g.Now);
                Assert.AreEqual(Use.Fridge, g.Near(p, out _), $"from {from} they got to {g.At}");
            }
        }

        [Test]
        public void TheCatalogueCanBeReachedFromEverywhere()
        {
            foreach (var from in Everywhere)
            {
                var p = new Party();
                var g = p.Guests[0];
                g.At = Floor.Clear(from); g.Set(Doing.Free);
                g.Go(Use.Catalogue);
                Run(p, 8f);
                Assert.AreEqual(Doing.Reading, g.Now, $"from {from} they got to {g.At}");
                Assert.IsTrue(Floor.InKitchen(g.At));
            }
        }

        [Test]
        public void ThereIsRoomToWorkOnBothSidesOfTheStove()
        {
            // By the counter's own numbers: the stove is from -1.50 to -1.02, see STOVE in kitchen.py.
            float fridge = Floor.FridgeX + Floor.FridgeWide / 2f;
            Assert.Greater(-1.50f - fridge, 0.75f, "between the fridge and the stove"); Assert.Greater(Floor.CounterEnd + 1.02f, 0.75f, "round the sink");
            Assert.Greater(-1.50f - (Floor.MicroX + Floor.MicroWide / 2f), 0.3f, "next to the microwave");
            Assert.GreaterOrEqual(Floor.MicroX - Floor.MicroWide / 2f, fridge, "which isn't in the fridge");
        }

        [Test]
        public void EverySeatCanBeReachedFromTheKitchen()
        {
            foreach (var from in new[] { Floor.FridgeStand, Floor.EatStand, Floor.MicroStand, new Vector2(-4.2f, -1.9f) })
                for (int seat = 0; seat < Floor.Seats.Length; seat++)
                {
                    var p = new Party();
                    var g = p.Guests[0];
                    g.At = Floor.Clear(from); g.Set(Doing.Free);
                    g.Go(Use.Seat, seat);
                    Run(p, 11f);
                    Assert.AreEqual(Floor.Seats[seat].Plays ? Doing.Linked : Doing.Seated, g.Now, $"seat {seat} from {from}: at {g.At}");
                }
        }

        [Test]
        public void TheKitchenHasWallsRoundIt()
        {
            var fridge = Floor.OnShelf(Food.Pizza);
            Assert.IsTrue(Floor.InKitchen(Floor.FridgeStand)); Assert.IsFalse(Floor.InNook(Floor.FridgeStand)); Assert.IsFalse(Floor.InKitchen(new Vector2(Floor.NookX, Floor.NookZ)));
            Assert.IsTrue(Floor.Sees(new Vector3(-2.2f, 1.1f, 1f), fridge), "through the doorway");
            Assert.IsTrue(Floor.Sees(fridge, new Vector3(-2.2f, 1.1f, 1f)));
            Assert.IsTrue(Floor.Sees(new Vector3(-2f, 1.4f, -1.2f), new Vector3(-4.6f, 1.3f, -1.4f)), "over the bar");
            Assert.IsFalse(Floor.Sees(new Vector3(-2f, 0.5f, -1.2f), new Vector3(-4.6f, 0.5f, -1.4f)), "not under it");
            Assert.IsFalse(Floor.Sees(new Vector3(-2f, 1.4f, 2.2f), new Vector3(-4.6f, 1.3f, 2f)), "nor through the wall next to it");
            Assert.IsFalse(Floor.Sees(new Vector3(Floor.NookX, 1.1f, Floor.NookZ), new Vector3(-4.6f, 1.1f, -2f)), "through two walls");
            // Somebody pushes at the walls of the kitchen from all sides and never gets through.
            var p = new Party();
            var g = p.Guests[0];
            g.At = Floor.FridgeStand; g.Set(Doing.Free);
            var r = new System.Random(6);
            Vector2 way = Vector2.left;
            bool out_ = false, in_ = false;
            for (int i = 0; i < 20000; i++)
            {
                if (i % 40 == 0) { float a = (float)r.NextDouble() * 6.28f; way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
                Vector2 was = g.At;
                g.Step(Frame60, way, p);
                Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.05f), $"inside something at {g.At}");
                Assert.Less((g.At - was).magnitude, 0.12f, $"thrown from {was} to {g.At}");
                if (Floor.InKitchen(g.At)) { in_ = true; Assert.IsTrue(g.At.x < Floor.KitchenRight - Floor.Body + 0.01f || g.At.y > Floor.WayNear && g.At.y < Floor.WayFar, $"in the wall at {g.At}"); } else out_ = true;
            }
            Assert.IsTrue(out_ && in_);
        }

        [Test]
        public void SomebodyEatsAndItShows()
        {
            foreach (var d in Kitchen.Menu)
            {
                var p = new Party();
                var g = p.Guests[0];
                g.At = Floor.FridgeStand; g.Set(Doing.Free);
                g.Eat(d.Food);
                Assert.AreEqual(Doing.Snacking, g.Now);
                Run(p, Kitchen.EatenAt(d.Food) - 0.1f, new Vector2(1f, 0f));
                Assert.AreEqual(Doing.Snacking, g.Now, "nobody walks off with their mouth full");
                Assert.AreEqual(Food.None, g.Fed);
                Run(p, 0.3f);
                Assert.AreEqual(d.Food, g.Fed);
                Run(p, 1f);
                Assert.AreEqual(Doing.Free, g.Now);
                Assert.AreEqual(Food.None, g.Snack);
                Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.05f));
                g.Vanish();
                Assert.AreEqual(Food.None, g.Fed, "whoever comes in next hasn't had any");
            }
        }

        [Test]
        public void OnlyOneAtTheFridge()
        {
            var p = new Party();
            Guest a = p.Guests[0], b = p.Guests[1];
            a.At = Floor.FridgeStand; a.Set(Doing.Free); a.Eat(Food.Soda);
            b.At = Floor.Clear(Floor.FridgeStand + new Vector2(0.3f, -0.1f)); b.Set(Doing.Free);
            Assert.AreNotEqual(Use.Fridge, b.Near(p, out _));
            Run(p, 9f);
            Assert.AreEqual(Use.Fridge, b.Near(p, out _));
        }

        [Test]
        public void HandsAreWhereTheFoodIs()
        {
            var s = new Stance();
            foreach (var d in Kitchen.Menu)
            {
                var g = new Guest { At = Floor.FridgeStand };
                g.Set(Doing.Free); g.Eat(d.Food);
                var p = new Party();
                p.Guests[0].Vanish();
                Vector3 last = Vector3.zero;
                for (float t = 0f; t < Kitchen.MealTime(d.Food) - Frame60; t += Frame60)
                {
                    g.Step(Frame60, Vector2.zero, p);
                    if (g.Now != Doing.Snacking) break;
                    s.Take(g, 3f + t, 0.5f, new Vector3(g.At.x, 1f, g.At.y + 3f));
                    Vector3 hand = new Vector3(g.At.x, 0f, g.At.y) + Q.Axis(g.Turn, 0f, 1f, 0f) * s.At[(int)Limb.HandR];
                    if (t > 0f) Assert.Less((hand - last).magnitude, 0.10f, $"{d.Name}: the hand jumps at {g.Clock:0.00}");
                    last = hand;
                    if (Mathf.Abs(g.Clock - Kitchen.GrabAt) < Frame60) Assert.Less((hand - Floor.InFridge(d.Food)).magnitude, 0.17f, $"{d.Name}: {hand} takes it from {Floor.InFridge(d.Food)}");
                    if (d.Hot && Mathf.Abs(g.Clock - Kitchen.InAt) < Frame60) Assert.Less((hand - Floor.InMicro).magnitude, 0.17f, $"{d.Name}: {hand} puts it into {Floor.InMicro}");
                    for (int bite = 0; bite < Kitchen.Bites; bite++)
                        if (Mathf.Abs(g.Clock - Kitchen.BiteAt(d.Food, bite)) < Frame60)
                        {
                            Vector3 mouth = new Vector3(g.At.x, 0f, g.At.y) + Q.Axis(g.Turn, 0f, 1f, 0f) * (s.At[(int)Limb.Head] + s.Turn[(int)Limb.Head] * new Vector3(0f, 0.09f, 0.13f));
                            Vector3 food = new Vector3(g.At.x, 0f, g.At.y) + Q.Axis(g.Turn, 0f, 1f, 0f) * (s.Spoon ? s.SpoonAt : s.TreatAt);
                            Assert.Less((food - mouth).magnitude, 0.16f, $"{d.Name}: bites into thin air");
                            Assert.Less((food - hand).magnitude, 0.08f, $"{d.Name}: it isn't in their hand");
                        }
                }
            }
        }
    }
}
