using System.Collections.Generic;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>The mail-order catalogue: money, orders and parcels.</summary>
    public class ShopTests
    {
        const float Frame60 = 1f / 60f;
        const string Pants = "Wide-Leg Jeans";

        static void Run(Party p, float seconds, System.Func<Guest, Vector2> stick = null, System.Action<Party> after = null)
        {
            for (float t = 0f; t < seconds; t += Frame60)
            {
                p.Share();
                foreach (var g in p.Guests) if (g.Here) g.Step(Frame60, stick != null ? stick(g) : Vector2.zero, p);
                p.StepDoor(Frame60);
                after?.Invoke(p);
            }
        }

        static Party At(Vector2 where)
        {
            var p = new Party();
            p.Guests[0].At = Floor.Clear(where); p.Guests[0].Set(Doing.Free);
            return p;
        }

        [Test]
        public void TheCatalogueHasEverythingThatsForSaleJustOnce()
        {
            var shown = Enumerable.Range(0, Catalogue.Count).Select(Catalogue.Name).Where(n => n != null).ToList();
            CollectionAssert.AllItemsAreUnique(shown);
            var sold = new List<string>();
            for (Wear w = 0; (int)w < Outfit.Parts; w++)
                foreach (var i in Locker.All(w))
                {
                    if (i.Need != Need.Buy) { Assert.AreEqual(0, i.Price, i.Name); continue; }
                    sold.Add(i.Name);
                    Assert.Greater(i.Price, 0, i.Name); Assert.IsNotEmpty(i.Blurb, i.Name);
                    Assert.AreEqual(1, i.Weeks, i.Name + ": clothes come after one match");
                    Assert.AreEqual(-1, i.Name.IndexOfAny(new[] { '|', ';', '=' }), i.Name + " can't be saved");
                }
            for (int i = 0; i < Furniture.Sold; i++)
            {
                var item = Furniture.All[i].Item;
                sold.Add(item.Name);
                Assert.AreSame(item, Catalogue.Of(item.Name)); Assert.IsFalse(Catalogue.Find(item.Name, out _, out _), item.Name + " isn't something to wear");
                Assert.That(item.Price, Is.InRange(1, Savings.Most), item.Name); Assert.IsNotEmpty(item.Blurb, item.Name);
                Assert.That(item.Weeks, Is.InRange(2, 3), item.Name);
                Assert.AreEqual(-1, item.Name.IndexOfAny(new[] { '|', ';', '=' }), item.Name + " can't be saved");
                Assert.AreEqual(item.Name, Catalogue.Name(Catalogue.Homely + i), "or the photos are wrong");
            }
            foreach (var d in Kitchen.Menu)
            {
                sold.Add(d.Name);
                Assert.IsFalse(Catalogue.Find(d.Name, out _, out _), d.Name + " isn't something to wear");
                Assert.AreEqual(d.Price, Catalogue.Of(d.Name).Price); Assert.AreEqual(d.Weeks, Catalogue.Of(d.Name).Weeks); Assert.AreEqual(1, d.Weeks, d.Name + " comes after one match"); Assert.IsNotEmpty(Catalogue.Of(d.Name).Blurb);
                Assert.AreEqual(-1, d.Name.IndexOfAny(new[] { '|', ';', '=' }), d.Name + " can't be saved");
            }
            CollectionAssert.AreEquivalent(sold, shown);
            for (int i = 0; i < Kitchen.Menu.Length; i++) Assert.AreEqual(Kitchen.Menu[i].Name, Catalogue.Name(Catalogue.Count - Kitchen.Menu.Length + i), "the food comes last, or the photos are wrong");
            Assert.AreEqual(2000, Catalogue.Of(Pants).Price, "a pair of pants for 20 bucks");
            Assert.LessOrEqual(Catalogue.Of(Pants).Price, Savings.Start, "which they can buy right away");
        }

        [Test]
        public void MoneyComesInAsFewBillsAndCoinsAsItTakes()
        {
            CollectionAssert.AreEqual(new[] { 1, 0, 0, 1, 1, 1, 0, 0 }, Catalogue.Cash(2135));
            foreach (int cents in new[] { 0, 1, 99, 12345, Savings.Most }) Assert.AreEqual(cents, Catalogue.Cash(cents).Select((n, i) => n * Catalogue.Kinds[i]).Sum());
            Assert.AreEqual("$20.00", Catalogue.Money(2000)); Assert.AreEqual("$0.05", Catalogue.Money(5));
        }

        [Test]
        public void AnOrderGoesFromTheFormToTheDoorstep()
        {
            var s = new Savings(); var has = new Record();
            Assert.IsFalse(s.Seal(), "there's nothing to send off");
            Assert.IsTrue(s.Tick(Pants, has));
            Assert.AreEqual(135, s.Left);
            Assert.IsFalse(s.Tick("Cowboy Hat", has), "that's more than they have left");
            Assert.IsTrue(s.Tick(Pants, has)); Assert.AreEqual(0, s.Total, "off the form again");
            s.Tick(Pants, has);
            Assert.IsFalse(s.Mail(), "it isn't in the envelope yet");
            Assert.IsTrue(s.Seal()); Assert.AreEqual(135, s.Cents);
            Assert.IsFalse(s.Tick(Pants, has), "the envelope is shut");
            s.Unseal(); Assert.AreEqual(Savings.Start, s.Cents, "all of it comes back out");
            s.Seal();
            Assert.IsTrue(s.Mail()); Assert.AreEqual(1, s.Coming(Pants)); Assert.AreEqual(135, s.Cents);
            s.Earn(9999);
            Assert.IsFalse(s.Tick(Pants, has), "it's in the mail");
            Assert.IsNull(s.Open(has), "it isn't here yet");
            Assert.AreEqual(1, s.Week()); Assert.AreEqual(1, s.Waiting);
            Assert.AreEqual(0, s.Week(), "it only comes once"); Assert.AreEqual(1, s.Waiting, "and waits until it's fetched");
            Assert.IsFalse(has.Has(Catalogue.Of(Pants)), "it's still in its box");
            Assert.AreEqual(Pants, s.Open(has));
            Assert.IsTrue(has.Has(Catalogue.Of(Pants))); Assert.AreEqual(0, s.Waiting);
            Assert.IsFalse(s.Tick(Pants, has), "they have it");
        }

        [Test]
        public void FoodGoesInTheFridgeAndCanBeOrderedAgain()
        {
            var s = new Savings(); var has = new Record(); var fridge = new Fridge();
            for (int time = 1; time <= 2; time++)
            {
                foreach (string name in new[] { "Pizza Slice", "X-Ray Specs", "Fortune Cookie" }) Assert.AreEqual(time == 1 || name != "X-Ray Specs", s.Tick(name, has), name);
                s.Seal(); s.Mail();
                s = Savings.Load(s.Save());
                Assert.IsFalse(s.Tick("Pizza Slice", has), "it's in the mail");
                for (int week = 0; week < 6; week++) s.Week();
                if (time == 1)
                {
                    Assert.AreEqual(3, s.Waiting); Assert.AreEqual("Pizza Slice", s.Next);
                    Assert.IsNull(s.Open(has), "nobody wears a pizza");
                }
                var bag = s.Groceries();
                CollectionAssert.AreEquivalent(new[] { Food.Pizza, Food.Cookie }, bag, "all of it at once");
                foreach (var food in bag) Assert.IsTrue(fridge.Put(food));
                Assert.AreEqual(time == 1 ? "X-Ray Specs" : null, s.Open(has), "the rest waits for its turn");
                Assert.AreEqual(0, s.Waiting); Assert.IsEmpty(s.Groceries());
            }
            Assert.AreEqual(2, fridge.Of(Food.Pizza)); Assert.AreEqual(2, fridge.Of(Food.Cookie));
            CollectionAssert.AreEquivalent(new[] { "X-Ray Specs" }, has.Bought, "food isn't something they own");
        }

        [Test]
        public void ThePrizeGrowsWithTheGamesThatAreOnAndTheLengthOfTheMatch()
        {
            foreach (int toWin in new[] { 10, 15, 20, 25 })
                for (int on = 1, before = 0; on <= 55; on++)
                {
                    int prize = Savings.Prize(on, 55, toWin);
                    Assert.GreaterOrEqual(prize, before, $"{on} games, first to {toWin}"); Assert.AreEqual(0, prize % 25, "whole quarters");
                    before = prize;
                }
            Assert.AreEqual(50, Savings.Prize(1, 55, 10)); Assert.AreEqual(200, Savings.Prize(55, 55, 10)); Assert.AreEqual(500, Savings.Prize(55, 55, 25));
            Assert.AreEqual(200, Savings.Allowance(10)); Assert.AreEqual(500, Savings.Allowance(25));
            var s = new Savings();
            s.Week(); Assert.AreEqual(Savings.Start, s.Cents, "the mail costs and pays nothing");
            s.Earn(Savings.Most); Assert.AreEqual(Savings.Most, s.Cents);
        }

        [Test]
        public void ALittleMoneyIsALot()
        {
            int won = 10 * Savings.Round + Savings.Allowance(10) + Savings.Prize(55, 55, 10), lost = 7 * Savings.Round + Savings.Allowance(10);
            Assert.AreEqual(500, won); Assert.AreEqual(270, lost);
            Assert.GreaterOrEqual(Catalogue.Of(Pants).Price, 4 * won, "pants take saving up for");
            foreach (var d in Kitchen.Menu) Assert.LessOrEqual(d.Price, won, d.Name + ": a match's winnings buy any snack");
            Assert.LessOrEqual(Kitchen.Menu.Min(d => d.Price), lost, "and whoever loses can still treat themselves");
        }

        [Test]
        public void WhatWasInTheMailFromBeforeDoesNotTakeLongerThanItWouldNow()
        {
            var s = Savings.Load("1|500|0||Cabin Bed=6;" + Pants + "=5;X-Ray Specs=0");
            Assert.AreEqual(Catalogue.Of("Cabin Bed").Weeks, s.Coming("Cabin Bed")); Assert.AreEqual(1, s.Coming(Pants)); Assert.AreEqual(0, s.Coming("X-Ray Specs"));
        }

        [Test]
        public void SavingsAndWhatWasBoughtSurviveSaving()
        {
            var s = new Savings(); var has = new Record(); has.Round("Heist", true); has.Trusts = 2;
            s.Tick("X-Ray Specs", has); s.Tick("Grape Hair Goo", has); s.Seal(); s.Mail(); s.Week(); s.Week();
            Assert.AreEqual("X-Ray Specs", s.Open(has));
            s.Tick("Arrow Through the Head", has); s.Seal();
            var l = Savings.Load(s.Save()); var r = Record.Load(has.Save());
            Assert.AreEqual(s.Save(), l.Save()); Assert.IsTrue(l.Sealed); Assert.AreEqual(1, l.Waiting); Assert.AreEqual(s.Cents, l.Cents);
            Assert.IsTrue(r.Has(Catalogue.Of("X-Ray Specs"))); Assert.IsFalse(r.Has(Catalogue.Of("Grape Hair Goo")));
            Assert.AreEqual(1, r.Of(Need.Games), "what they've bought isn't a game they've won"); Assert.AreEqual(2, r.Trusts);
            foreach (string bad in new[] { null, "", "1|x|0||", "1|-5|0||", "2|500|0||", "nonsense" }) Assert.AreEqual(Savings.Start, Savings.Load(bad).Cents, bad);
            Assert.AreEqual(0, Savings.Load("1|500|0|No Such Thing;" + Pants + "|Gone=3").Total, "more than they have");
        }

        [Test]
        public void NothingInTheCatalogueIsEverWonOrWornByTheBot()
        {
            var all = new Record { Rounds = 999, Matches = 999, Played = 999, BestStreak = 999, Hard = 999, Online = 999, Trusts = 999 };
            for (int i = 0; i < 60; i++) all.Wins["Game" + i] = 99;
            foreach (int place in Enumerable.Range(0, Catalogue.Count).Where(i => Catalogue.Name(i) != null)) Assert.IsFalse(all.Has(Catalogue.Of(Catalogue.Name(place))));
            for (int skill = 0; skill < 3; skill++)
                for (int seed = 0; seed < 200; seed++)
                    for (Wear w = 0; (int)w < Outfit.Parts; w++) Assert.AreNotEqual(Need.Buy, Locker.Of(Locker.Bot(skill, seed), w).Need);
        }

        [Test]
        public void OnlyOneReadsAtATime()
        {
            var spot = Floor.Spots.First(s => s.What == Use.Catalogue);
            var p = At(spot.From);
            Guest one = p.Guests[0], two = p.Guests[1];
            Assert.AreEqual(Use.Catalogue, one.Near(p, out _));
            one.Go(Use.Catalogue); Run(p, 2f);
            Assert.AreEqual(Doing.Reading, one.Now); Assert.Less((one.At - Floor.Reads).magnitude, 0.01f); Assert.AreEqual(0f, Mathf.DeltaAngle(one.Turn, Floor.ReadTurn), 0.5f);
            two.At = spot.From + new Vector2(0f, 0.5f); two.Set(Doing.Free);
            Assert.AreNotEqual(Use.Catalogue, two.Near(p, out _));
            one.StandUp(); Run(p, 1f);
            Assert.AreEqual(Doing.Free, one.Now); Assert.IsFalse(Floor.Blocked(one.At, Floor.Body - 0.05f));
        }

        [Test]
        public void TheOthersSeeThemPointAndTurnThePages()
        {
            var g = new Guest { At = Floor.Reads, Turn = Floor.ReadTurn };
            var s = new Stance();
            var book = Floor.Thing("Catalogue");
            Vector3 Hand()
            {
                s.Take(g, 1f, 0f, new Vector3(book.At.x, Floor.KitchenTop, book.At.y));
                return s.At[(int)Limb.HandR];
            }
            void Wait(float time) { for (float t = 0f; t < time; t += Frame60) { g.Clock += Frame60; g.Leaf(Frame60); } }

            g.Point(2, 0);
            Assert.Greater(g.Turned, Guest.FlipTime, "it isn't in front of them yet");
            g.Set(Doing.Reading); Wait(1f);
            var at = new Vector3[Catalogue.PerSpread + 1];
            for (int i = 0; i < at.Length; i++)
            {
                g.Point(2, i); Wait(0.5f);
                at[i] = Hand();
                Vector3 off = at[i] - (g.Tip + new Vector3(0.027f, Floor.KitchenTop + 0.038f, -0.077f));
                Assert.Less(off.magnitude, 0.03f, $"their arm is too short for {i}: {off}");
                for (int k = 0; k < i; k++) Assert.Greater((at[i] - at[k]).magnitude, 0.05f, $"{i} looks like {k}");
            }
            Assert.Greater(g.Turned, Guest.FlipTime, "the same pages all along");
            Assert.Less(at[0].x, at[3].x); Assert.Greater(at[0].z, at[2].z); Assert.Greater(at[6].x, at[5].x);

            foreach (int way in new[] { 1, -1 })
            {
                g.Point(2, 4); Wait(1f);
                g.Point(2 + way, 4);
                Assert.AreEqual(way, g.Way); Assert.AreEqual(0f, g.Turned);
                float high = 0f, early = 0f, late = 0f;
                while (g.Turned < Guest.FlipTime)
                {
                    g.Leaf(Frame60);
                    Vector3 hand = Hand();
                    high = Mathf.Max(high, hand.y);
                    if (g.Turned < Guest.Grips + 0.06f) early = g.Tip.x;
                    late = g.Tip.x;
                }
                Assert.Greater(high, Floor.KitchenTop + 0.14f, "the hand goes over with the page");
                Assert.Greater(early * way, 0.03f, "it takes the page on the one side"); Assert.Less(late * way, -0.03f, "and lays it down on the other");
                Wait(0.5f);
                Assert.Less((Hand() - at[4]).magnitude, 0.01f, "and then it's back on what they look at");
            }
        }

        [Test]
        public void TheEnvelopeOnlyGoesThroughAShutDoor()
        {
            var p = At(Floor.Mat); var g = p.Guests[0];
            p.Guests[1].Arrive(); // at the very same moment
            g.Go(Use.Mail);
            bool mailed = false;
            Run(p, 9f, null, q =>
            {
                if (g.Now == Doing.Mailing && g.Clock > 0f && g.Clock <= Guest.MailedAt) { Assert.AreEqual(0f, q.Door); Assert.Less((g.At - Floor.MailStand).magnitude, 0.06f); }
                mailed |= g.Now == Doing.Mailing && g.Clock > Guest.MailedAt;
            });
            Assert.IsTrue(mailed); Assert.AreEqual(Doing.Free, g.Now);
        }

        [Test]
        public void AParcelIsFetchedFromOutsideAndOpenedIndoors()
        {
            foreach (var from in new[] { Floor.Mat, new Vector2(-2.6f, 1.75f), new Vector2(-1.75f, 2.1f) })
            {
                var p = At(from); var g = p.Guests[0];
                g.Go(Use.Parcel);
                bool boxed = false;
                Run(p, 5.4f, null, q =>
                {
                    if (g.Boxed && !boxed) { boxed = true; Assert.Greater(q.Door, 0.9f); Assert.Less((g.At - Floor.LiftStand).magnitude, 0.06f); }
                    Assert.Greater(Floor.FromDoor(g.At, q.Door), 0.15f, "the door goes through them");
                });
                Assert.IsTrue(boxed); Assert.AreEqual(Doing.Unboxing, g.Now, $"from {from}: at {g.At}");
                Assert.Less((g.At - Floor.UnboxStand).magnitude, 0.06f);
                Run(p, 5f);
                Assert.AreEqual(Doing.Free, g.Now); Assert.IsFalse(g.Boxed); Assert.AreEqual(0f, p.Door);
            }
        }

        [Test]
        public void TheyCanThinkBetterOfIt()
        {
            foreach (var what in new[] { Use.Mail, Use.Parcel })
            {
                var p = At(Floor.Mat); var g = p.Guests[0];
                g.Go(what);
                Run(p, 0.5f, _ => new Vector2(0f, -1f));
                Assert.AreEqual(Doing.Free, g.Now, what.ToString());
            }
        }

        [Test]
        public void TheWormholeCostsMoreAndIsThereRightAway()
        {
            var s = new Savings(); var has = new Record();
            Assert.AreEqual(Savings.Allowance(10), Savings.Fare, "one match's allowance");
            Assert.IsTrue(s.Ship(true)); Assert.AreEqual(0, s.Total, "an empty envelope goes nowhere");
            Assert.AreEqual(2000 + Savings.Fare - Savings.Start, s.Short(Pants)); Assert.IsFalse(s.Tick(Pants, has), "the jeans, but not the wormhole as well");
            Assert.IsTrue(s.Tick("X-Ray Specs", has)); Assert.IsTrue(s.Tick("Pizza Slice", has));
            int goods = Catalogue.Of("X-Ray Specs").Price + Catalogue.Of("Pizza Slice").Price;
            Assert.AreEqual(goods + Savings.Fare, s.Total, "one fare for all of it");
            Assert.IsTrue(s.Ship(false)); Assert.AreEqual(goods, s.Total); Assert.IsTrue(s.Ship(true));
            Assert.IsTrue(s.Seal()); Assert.AreEqual(Savings.Start - goods - Savings.Fare, s.Cents); Assert.IsFalse(s.Ship(false), "the envelope is shut");
            s.Unseal(); Assert.AreEqual(Savings.Start, s.Cents, "all of it comes back out"); Assert.IsTrue(s.Worm);
            s.Seal(); Assert.IsTrue(s.Mail());
            Assert.IsFalse(s.Worm, "the next one goes by regular mail");
            Assert.AreEqual(0, s.Waiting, "it's in their arms, not at the door"); Assert.IsNull(s.Next); Assert.IsNull(s.Open(has)); Assert.IsEmpty(s.Groceries());
            Assert.IsFalse(s.Tick("Pizza Slice", has), "it isn't in the fridge yet");
            CollectionAssert.AreEquivalent(new[] { "X-Ray Specs", "Pizza Slice" }, s.Unpack(has), "all of it at once");
            CollectionAssert.AreEquivalent(new[] { "X-Ray Specs" }, has.Bought, "food isn't something they own");
            Assert.IsEmpty(s.Post); Assert.IsEmpty(s.Unpack(has)); Assert.AreEqual(Savings.Start - goods - Savings.Fare, s.Cents);
        }

        [Test]
        public void WhoeverCantPayForTheWormholeHasToWait()
        {
            var s = new Savings(); var has = new Record();
            s.Tick(Pants, has);
            Assert.IsFalse(s.Ship(true), "there's $1.35 left"); Assert.IsFalse(s.Worm); Assert.AreEqual(2000, s.Total);
            s.Earn(65); Assert.IsTrue(s.Ship(true)); Assert.AreEqual(0, s.Left); Assert.IsTrue(s.Seal()); Assert.AreEqual(0, s.Cents);
        }

        [Test]
        public void AWormholeOrderIsNeverLost()
        {
            var s = new Savings(); var has = new Record();
            s.Tick("X-Ray Specs", has); s.Ship(true);
            Assert.IsTrue(Savings.Load(s.Save()).Worm); Assert.IsFalse(Savings.Load(s.Save()).Sealed); Assert.AreEqual(s.Save(), Savings.Load(s.Save()).Save());
            s.Seal();
            var l = Savings.Load(s.Save()); Assert.IsTrue(l.Worm); Assert.IsTrue(l.Sealed); Assert.AreEqual(s.Total, l.Total); Assert.AreEqual(s.Cents, l.Cents);
            // The game is over before the parcel is open, or they're called into a match.
            l.Mail(); var again = Savings.Load(l.Save());
            Assert.AreEqual(1, again.Waiting); Assert.AreEqual("X-Ray Specs", again.Open(has));
            Assert.AreEqual(0, l.Waiting); l.Drop(); Assert.AreEqual(1, l.Waiting, "then it's at the front door");
            // From before there was a wormhole, and with less money than the fare.
            Assert.IsFalse(Savings.Load("1|500|1|X-Ray Specs|").Worm); Assert.IsTrue(Savings.Load("1|500|1|X-Ray Specs|").Sealed);
            int price = Catalogue.Of("X-Ray Specs").Price; var poor = Savings.Load("1|" + (price + 10) + "|2|X-Ray Specs|");
            Assert.IsFalse(poor.Worm); Assert.AreEqual(price, poor.Total);
        }

        [Test]
        public void TheWormholeTakesTheEnvelopeAndGivesTheParcel()
        {
            var p = At(Floor.Mat); var g = p.Guests[0]; g.Letter = g.Worm = true;
            g.Go(Use.Mail);
            Assert.AreEqual(Doing.Wormhole, g.Now);
            bool come = false; float caught = -1f, time = 0f, began = -1f; Vector2 was = g.At;
            Run(p, 12f, null, q =>
            {
                time += Frame60;
                if (g.Tears)
                {
                    if (began < 0f) began = time;
                    Assert.AreEqual(0f, q.Door, "there's no door to open");
                    if (!come && g.Clock > 1f) { come = true; q.Guests[1].Arrive(); } // of all moments
                    Assert.AreEqual(Floor.MailStand.x, g.At.x, 0.06f); Assert.That(g.At.y, Is.InRange(Floor.MailStand.y - 0.80f, Floor.MailStand.y + 0.06f));
                }
                if (g.Boxed && caught < 0f) { caught = time; Assert.AreEqual(Doing.Wormhole, g.Now); Assert.IsFalse(g.WantsDoor); }
                if (g.Now == Doing.Unboxing && g.Clock == 0f) { Assert.Less((g.At - Floor.UnboxStand).magnitude, 0.06f); Assert.Less(time - began, 7f); }
                Assert.Less((g.At - was).magnitude, 0.06f, "they jump"); was = g.At;
            });
            Assert.IsTrue(come); Assert.That(caught - began, Is.InRange(4f, 5f), "about five seconds");
            Assert.AreEqual(Doing.Free, g.Now); Assert.IsFalse(g.Boxed);
            Run(p, 6f); Assert.IsFalse(p.Guests[1].Now == Doing.Entering, "and then the other one does get in"); Assert.AreEqual(0f, p.Door);
        }

        [Test]
        public void OneWormholeAtATime()
        {
            var p = At(Floor.Mat); Guest one = p.Guests[0], two = p.Guests[1];
            two.At = Floor.Mat + new Vector2(0.8f, 0f); two.Set(Doing.Free);
            foreach (var g in new[] { one, two }) { g.Letter = g.Worm = true; g.Go(Use.Mail); }
            int done = 0; Doing a = one.Now, b = two.Now;
            Run(p, 24f, null, q =>
            {
                Assert.IsFalse(one.Tears && two.Tears);
                if (a == Doing.Wormhole && one.Now == Doing.Unboxing) done++;
                if (b == Doing.Wormhole && two.Now == Doing.Unboxing) done++;
                a = one.Now; b = two.Now;
            });
            Assert.AreEqual(2, done);
        }

        [Test]
        public void TheWormholeOpensAndShuts()
        {
            Assert.AreEqual(0f, Wormhole.Size(0f)); Assert.AreEqual(0f, Wormhole.Size(Wormhole.Opens)); Assert.AreEqual(0f, Wormhole.Size(Wormhole.Shut), 1e-4f); Assert.AreEqual(0f, Wormhole.Power(Wormhole.Shut + 0.5f), 1e-3f);
            for (float t = 0f; t < 7f; t += Frame60)
            {
                Assert.That(Wormhole.Size(t), Is.InRange(0f, 1.25f), t.ToString()); Assert.That(Wormhole.Power(t), Is.InRange(0f, 2f), t.ToString());
                Assert.Less(Mathf.Abs(Wormhole.Size(t + Frame60) - Wormhole.Size(t)), 0.16f, t.ToString()); Assert.Less(Mathf.Abs(Wormhole.Turned(t + Frame60) - Wormhole.Turned(t)), 0.1f);
                Assert.AreEqual(Wormhole.Flown(t) + (t < 3f ? 1f : -1f) * Frame60, Wormhole.Flown(t + Frame60), t > 2.5f && t < 3.5f ? 0.04f : 1e-3f);
            }
            Assert.Greater(Wormhole.Size(2.5f), 0.9f); Assert.Less(Wormhole.Middle.y + Wormhole.Wide * 1.3f, Floor.DoorTall); Assert.Greater(Wormhole.Middle.y - Wormhole.Wide * 1.3f, 0f);
            Assert.Less(Wormhole.Wide * 1.1f, Floor.DoorWide / 2f, "it stays on the door");
        }

        [Test]
        public void TheMailFliesWithoutAJump()
        {
            Vector3 hand = new Vector3(-2.25f, 0.95f, 2.40f), arms = new Vector3(-2.3f, 0.6f, 1.6f), down = Wormhole.Down(new Vector3(0f, 1.3f, 0f));
            Assert.Greater(down.z, 0.5f, "behind the door");
            Vector3 was = hand;
            for (float t = Wormhole.LetGo; t <= Wormhole.Swallowed; t += Frame60)
            {
                Vector3 at = hand; Quaternion turn = Quaternion.identity;
                Wormhole.Taken(t, down, ref at, ref turn, out float size, out float deep);
                Assert.Less((at - was).magnitude, 0.45f, t.ToString()); Assert.That(size, Is.InRange(0.5f, 1f)); was = at;
            }
            Assert.Greater(was.z, Floor.Deep + 2f, "far down");
            bool first = true;
            for (float t = Wormhole.Comes; t <= Wormhole.Caught; t += Frame60)
            {
                Vector3 at = arms; Quaternion turn = Quaternion.Euler(-4f, 0f, 0f);
                Wormhole.Given(t, down, ref at, ref turn, out float size, out float deep);
                if (!first) Assert.Less((at - was).magnitude, 0.45f, t.ToString());
                first = false; was = at;
            }
            Assert.Less((was - arms).magnitude, 0.12f, "and into their arms");
        }

        [Test]
        public void HandsAreOnTheWormholesParcelToo()
        {
            var g = new Guest { At = Floor.MailStand, Turn = 0f, Now = Doing.Wormhole };
            var s = new Stance();
            Vector3[] was = null;
            for (float t = 0.02f; t < Wormhole.Walks + 0.5f; t += Frame60)
            {
                g.Clock = t; g.At = Floor.MailStand - new Vector2(0f, Wormhole.Back(t));
                s.Take(g, 1f + t, 0f, new Vector3(0f, 1f, 9f));
                Assert.AreEqual(t >= Wormhole.Caught, s.BoxShown, t.ToString());
                if (t > Wormhole.Caught + 0.05f) foreach (var hand in new[] { Limb.HandL, Limb.HandR })
                {
                    Vector3 off = Quaternion.Inverse(s.BoxTurn) * (s.At[(int)hand] - s.Box);
                    Assert.AreEqual(Stance.Parcel.x * 0.5f, Mathf.Abs(off.x), 0.05f, $"{t} {hand}: {off}"); Assert.That(off.y, Is.InRange(0f, Stance.Parcel.y), $"{t} {hand}");
                }
                if (was != null) for (int i = 0; i < s.At.Length; i++) if (i != (int)Limb.Pad) Assert.Less((s.At[i] - was[i]).magnitude, 0.16f, $"{(Limb)i} jumps at {t}");
                was = (Vector3[])s.At.Clone();
            }
        }

        [Test]
        public void HandsAreOnTheParcelAllTheWay()
        {
            var g = new Guest { At = Floor.LiftStand, Turn = 0f };
            var s = new Stance();
            void Check(Doing now, float clock)
            {
                g.Now = now; g.Clock = clock;
                s.Take(g, 1f, 0f, new Vector3(0f, 1f, 9f));
                Assert.IsTrue(s.BoxShown);
                foreach (var hand in new[] { Limb.HandL, Limb.HandR })
                {
                    Vector3 off = Quaternion.Inverse(s.BoxTurn) * (s.At[(int)hand] - s.Box);
                    Assert.AreEqual(Stance.Parcel.x * 0.5f, Mathf.Abs(off.x), 0.05f, $"{now} {clock} {hand}: {off}"); Assert.That(off.y, Is.InRange(0f, Stance.Parcel.y), $"{now} {clock} {hand}");
                }
            }
            for (float t = Guest.LiftedAt + 0.02f; t < Guest.LiftTime; t += 0.05f) Check(Doing.Fetching, t);
            g.At = Floor.Mat; g.Turn = 200f; g.Pace = 1.5f;
            for (float t = Guest.LiftTime; t < 2.5f; t += 0.1f) { g.Steps += 0.15f; Check(Doing.Fetching, t); }
            g.Pace = 0f;
            for (float t = 0f; t < 0.45f; t += 0.05f) Check(Doing.Unboxing, t);
        }
    }
}
