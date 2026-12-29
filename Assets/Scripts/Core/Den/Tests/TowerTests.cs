using System;
using System.Collections.Generic;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>The Wobbly Tower: what may be pulled, what it can take, and how it comes down. What it has in common with the other games is in TableTests.cs.</summary>
    public class TowerTests
    {
        const float Frame60 = 1f / 60f;

        static Tower New(int seed = 5, int first = 0) { var t = new Tower(); t.Clear(first, seed); return t; }

        static int Lay(int slot, float off = 0f) => Tower.Lay + slot * Tower.Fine + Tower.Fined(off);

        static byte[] Saved(Tower t) { var b = new byte[TableGame.Size]; t.Save(b); return b; }

        /// <summary>Somebody at it, on their own machine. hold: whether they hold on, knowing how near it is to falling. Returns the move, or -1 if they haven't come to one.</summary>
        static int Pull(Tower t, int cell, Func<Tower, bool> hold, float seconds, List<int> said = null)
        {
            int side = t.Turn, hover = Tower.Point(cell, 0f);
            bool was = false;
            t.Handle(side, ref hover, false, false); // it's their turn: it points at something for them
            hover = Tower.Point(cell, 0f);
            for (float s = 0f; s < seconds; s += Frame60)
            {
                bool down = hold(t);
                int move = t.Handle(side, ref hover, down, down && !was);
                was = down;
                said?.Add(hover);
                if (move >= 0) return move;
                t.Tick(Frame60, true);
            }
            return -1;
        }

        // ------------------------------------------------------------------ the rules

        [Test]
        public void ItIsFifteenLevelsOfThreeAndTheTopOnesStay()
        {
            var t = New();
            Assert.AreEqual(Tower.Start0, t.Levels); Assert.AreEqual(Tower.Start0, t.Top);
            for (int c = 0; c < Tower.Cells; c++) Assert.AreEqual(c < Tower.Blocks, t.Has(c));
            for (int c = 0; c < Tower.Cells; c++) Assert.AreEqual(c < (Tower.Start0 - 1) * 3, t.Loose(c), $"cell {c}");
            Assert.IsFalse(t.Fits(Lay(0)), "there's nothing in their hand");
            Assert.IsTrue(t.Play(3)); Assert.IsTrue(t.Held); Assert.AreEqual(0, t.Turn, "not done yet");
            Assert.IsFalse(t.Fits(6), "one at a time");
            Assert.IsTrue(t.Play(Lay(1))); Assert.IsFalse(t.Held); Assert.AreEqual(1, t.Turn); Assert.AreEqual(1, t.Placed);
            Assert.IsTrue(t.Has(Tower.Start0 * 3 + 1)); Assert.IsFalse(t.Has(3));
            Assert.IsFalse(t.Loose(Tower.Start0 * 3 + 1), "what has just been put on top"); Assert.IsFalse(t.Loose((Tower.Start0 - 1) * 3), "nor what's under that");
            Assert.IsTrue(t.Play(6)); Assert.IsFalse(t.Fits(Lay(1)), "there's one already");
            Assert.IsTrue(t.Play(Lay(0))); Assert.IsTrue(t.Play(9)); Assert.IsTrue(t.Play(Lay(2)));
            Assert.AreEqual(Tower.Start0 + 1, t.Top, "that level is full");
            Assert.IsTrue(t.Loose((Tower.Start0 - 1) * 3), "and this one is no longer the highest");
        }

        [Test]
        public void ALevelStandsOnItsMiddleOrOnBothSidesAndOnNothingLess()
        {
            // Both outer ones may go...
            var t = New();
            t.Play(12); t.Play(Lay(1));
            Assert.IsFalse(t.Carries(14)); Assert.IsTrue(t.Carries(13), "it would be left with one at the edge");
            Assert.IsTrue(t.Play(14)); Assert.Less(t.Fell, 0);
            t.Play(Lay(0));
            Assert.IsTrue(t.Carries(13));
            Assert.AreEqual(1f, t.Grip(13), "it has everything on it");
            // ...and then the middle one brings it all down: whoever pulls it loses.
            int side = t.Turn;
            Assert.IsTrue(t.Play(13));
            Assert.IsTrue(t.Over); Assert.GreaterOrEqual(t.Fell, 0); Assert.AreEqual(1 - side, t.Winner);

            // ...or the middle one, and then none of the others.
            t = New();
            t.Play(13); Assert.Less(t.Fell, 0); t.Play(Lay(1));
            Assert.IsTrue(t.Carries(12) && t.Carries(14)); Assert.IsFalse(t.Carries(16));
        }

        [Test]
        public void SomeSitTighterThanOthersAndNoTwoTowersAreTheSame()
        {
            int differ = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                Tower t = New(seed), other = New(seed + 1);
                float least = 1f, most = 0f;
                for (int c = 0; c < (Tower.Start0 - 1) * 3; c++)
                {
                    float g = t.Grip(c);
                    Assert.That(g, Is.InRange(0.05f, 1f));
                    least = Mathf.Min(least, g); most = Mathf.Max(most, g);
                    if (Mathf.Abs(g - other.Grip(c)) > 0.05f) differ++;
                }
                Assert.Less(least, 0.2f, "there's always one to begin with"); Assert.Greater(most, 0.6f);
            }
            Assert.Greater(differ, 60 * 20);
        }

        [Test]
        public void WhoeverBringsItDownLosesAndTheOtherOneOnlyWatches()
        {
            for (int first = 0; first < 2; first++)
            {
                var t = New(5, first);
                Assert.IsTrue(t.Play(Tower.Topple + 2));
                Assert.IsTrue(t.Over); Assert.AreEqual(2, t.Fell); Assert.AreEqual(1 - first, t.Winner);
                t = New(5, first);
                t.Play(3);
                Assert.IsTrue(t.Play(Tower.Spill + 4 + 1));
                Assert.IsTrue(t.Over); Assert.AreEqual(1, t.Fell); Assert.AreEqual(1 - first, t.Winner, "putting it down counts too");
            }
        }

        [Test]
        public void AsHighAsItGetsNobodyLoses()
        {
            // The two outer ones or the middle one of every level, from the bottom up, and all of them put down where they belong.
            var t = New();
            var go = new List<int>();
            for (int l = 0; l < Tower.Most; l++) { go.Add(l * 3); go.Add(l * 3 + 2); }
            int n = 0;
            foreach (int c in go)
            {
                if (t.Over || !t.Loose(c)) continue;
                Assert.IsTrue(t.Play(c)); Assert.Less(t.Fell, 0, $"without {c} it still stands");
                for (int s = 0; s < 3; s++) if (t.Free(s)) { Assert.IsTrue(t.Play(Lay(s))); break; }
                n++;
            }
            Assert.IsTrue(t.Over, $"after {n}"); Assert.AreEqual(-1, t.Winner); Assert.Less(t.Fell, 0);
            Assert.AreEqual(Tower.Cells - Tower.Blocks, t.Placed); Assert.AreEqual(Tower.Most, t.Levels);
        }

        [Test]
        public void WhateverTheNetworkBringsItIsATower()
        {
            var dice = new System.Random(4);
            for (int i = 0; i < 4000; i++)
            {
                var t = New();
                for (int k = dice.Next(12); k > 0 && !t.Over; k--) { int m; do m = dice.Next(t.Range); while (!t.Fits(m) || m >= Tower.Spill && dice.Next(8) > 0); t.Play(m); }
                var bytes = Saved(t);
                for (int k = 1 + dice.Next(4); k > 0; k--) bytes[dice.Next(bytes.Length)] = (byte)dice.Next(256);
                t.Load(bytes);
                int n = 0;
                for (int c = 0; c < Tower.Cells; c++) if (t.Has(c)) n++;
                Assert.AreEqual(Tower.Blocks - (t.Held ? 1 : 0), n, "none is lost");
                Assert.LessOrEqual(t.Levels, Tower.Most);
                for (int f = 0; f < 3; f++) t.Tick(Frame60, false);
                t.Where(Tower.Blocks - 1, out var at, out _);
                Assert.IsFalse(float.IsNaN(at.x + at.y + at.z));
                CollectionAssert.AreEqual(Saved(t), Resaved(t));
            }
            byte[] Resaved(Tower t) { var copy = New(9); copy.Load(Saved(t)); return Saved(copy); }
        }

        // ------------------------------------------------------------------ a hand on it

        [Test]
        public void HoldingOnBringsItOutAndLettingGoPutsItBack()
        {
            var t = New();
            int loose = 0;
            for (int c = 0; c < 36; c++) if (t.Grip(c) < t.Grip(loose)) loose = c;
            Assert.AreEqual(-1, Pull(t, loose, _ => t.Pulled < 0.15f, 0.2f));
            Assert.Greater(t.Pulled, 0.01f); Assert.Less(t.Pulled, Tower.Commit);
            Assert.AreEqual(-1, Pull(t, loose, _ => false, 1.5f));
            Assert.AreEqual(0f, t.Pulled, 1e-4f, "it slid back in");
            Assert.AreEqual(loose, Pull(t, loose, x => x.Danger() < 0.5f, 20f), "and now it's out");
            Assert.IsTrue(t.Play(loose)); Assert.IsTrue(t.Held);
        }

        [Test]
        public void ItOnlyComesForAPressOfItsOwn()
        {
            // Whoever still holds the key from their last turn pulls nothing.
            var t = New();
            int hover = Tower.Point(9, 0f);
            for (int f = 0; f < 60; f++) { Assert.AreEqual(-1, t.Handle(0, ref hover, true, false)); t.Tick(Frame60, true); }
            Assert.AreEqual(0f, t.Pulled);
            // And the one in the hand isn't let go of before it's over the top.
            t.Play(9);
            for (float s = 0f; s < Tower.Lifting - 0.05f; s += Frame60) { Assert.AreEqual(-1, t.Handle(0, ref hover, true, true)); t.Tick(Frame60, true); }
            int move = -1;
            for (int f = 0; f < 10 && move < 0; f++) { move = t.Handle(0, ref hover, true, true); t.Tick(Frame60, true); }
            Assert.That(move, Is.InRange(Tower.Lay, Tower.Topple - 1));
        }

        [Test]
        public void ThoseWhoWaitForItToSettleGetFurther()
        {
            // The same blocks of the same towers, once a dozen are on top: one pulls in one go, one lets go whenever it swings.
            Tower Tall(int seed)
            {
                var dice = new System.Random(seed);
                var t = New(seed);
                while (t.Placed < 12 && !t.Over) t.Play(t.Think(2, dice));
                for (int f = 0; f < 300; f++) t.Tick(Frame60, true);
                return t;
            }
            int rough = 0, gentle = 0, n = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var t = Tall(seed);
                int snug = -1;
                for (int c = 0; c < Tower.Cells && snug < 0; c++) if (t.Loose(c) && !t.Carries(c) && t.Grip(c) > 0.3f && t.Grip(c) < 0.6f) snug = c;
                if (t.Over || snug < 0) continue;
                n++;
                if (Pull(t, snug, _ => true, 20f) == snug) rough++;
                if (Pull(Tall(seed), snug, x => x.Danger() < 0.6f, 40f) == snug) gentle++;
            }
            Assert.Greater(n, 25);
            Assert.Greater(gentle, n * 6 / 10, $"with patience most of them come: {gentle} of {n}");
            Assert.Less(rough, gentle * 7 / 10, $"and by force it comes down: {rough} of {n}");
        }

        [Test]
        public void OneThatSticksOutShakesItMoreThanOneInItsPlace()
        {
            float Shaken(float off)
            {
                var t = New();
                t.Play(4);
                for (int f = 0; f < 240; f++) t.Tick(Frame60, true);
                t.Play(Lay(1, off));
                t.Tick(Frame60, true);
                float most = 0f;
                for (int f = 0; f < 120; f++) { t.Tick(Frame60, true); most = Mathf.Max(most, t.Lean.magnitude); }
                return most;
            }
            float good = Shaken(0f), poor = Shaken(1f);
            Assert.Greater(poor, good * 1.5f + 0.002f, $"{good} and {poor}");
        }

        [Test]
        public void ItComesToRestAndNeverFallsByItself()
        {
            var dice = new System.Random(3);
            for (int game = 0; game < 30; game++)
            {
                var t = New(game);
                for (int k = 0; k < 14 && !t.Over; k++) t.Play(t.Think(2, dice));
                if (t.Over) continue;
                for (int f = 0; f < 60 * 14; f++) t.Tick(Frame60, true);
                Assert.Less(t.Danger(), 0.9f); Assert.Less(t.Rate.magnitude, 0.01f, "still");
                Assert.IsFalse(t.Over);
            }
        }

        [Test]
        public void TheOthersSeeTheSameBlockComeAndNothingFallsBeforeItIsSaid()
        {
            Tower mine = New(11), theirs = New(11);
            var said = new List<int>();
            int cell = 21, move = Pull(mine, cell, x => x.Danger() < 0.6f, 30f, said);
            Assert.AreEqual(cell, move);
            int shook = 0;
            for (int i = 0; i < said.Count; i++)
            {
                theirs.Heed(0, said[Mathf.Max(0, i - i % 3 - 6)]); // twenty times a second, and late
                theirs.Tick(Frame60, false);
                if (theirs.Lean.magnitude > 0.0015f) shook++;
                Assert.Less(theirs.Danger(), 1f);
            }
            Assert.AreEqual(cell, theirs.Grabbed); Assert.Greater(theirs.Pulled, 0.8f); Assert.Greater(shook, 5, "and it shakes for them too");
            // It has come out, says the other machine.
            mine.Play(cell); theirs.Load(Saved(mine)); theirs.Tick(Frame60, false);
            Assert.IsTrue(theirs.Held); Assert.AreEqual(-1, theirs.Grabbed);
            // Even the worst that may be said doesn't bring it down here.
            for (int f = 0; f < 600; f++) { theirs.Heed(0, f * 7919 % (theirs.Far + 1)); theirs.Tick(Frame60, false); Assert.Less(theirs.Danger(), 1f); }
        }

        // ------------------------------------------------------------------ what it looks like

        [Test]
        public void TheKeysGetToEveryBlockAndNeverStray()
        {
            var dice = new System.Random(12);
            for (int game = 0; game < 25; game++)
            {
                var t = New(game);
                for (int k = 0; k < game * 2 && !t.Over; k++) t.Play(t.Think(2, dice));
                if (t.Over) continue;
                if (t.Held) for (int s = 2; s >= 0; s--) if (t.Free(s)) { t.Play(Lay(s)); break; }
                if (t.Over) continue;
                for (int side = 0; side < 2; side++)
                {
                    int start = -1, all = 0;
                    for (int c = 0; c < Tower.Cells; c++) if (t.Loose(c)) { all++; start = c; }
                    var seen = new HashSet<int> { start };
                    var next = new Queue<int>(seen);
                    while (next.Count > 0)
                    {
                        int c = next.Dequeue();
                        foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            int to = t.Beside(side, c, x, y);
                            Assert.IsTrue(t.Loose(to));
                            if (seen.Add(to)) next.Enqueue(to);
                        }
                    }
                    Assert.AreEqual(all, seen.Count, $"game {game}, side {side}");
                }
            }
        }

        [Test]
        public void TheMouseFindsTheEndThatStandsOut()
        {
            for (int side = 0; side < 2; side++)
            {
                var t = New();
                Vector3 eye = Tower.Foot - Floor.Ahead(side) * 0.62f + Vector3.up * 0.35f;
                for (int c = 0; c < (Tower.Start0 - 1) * 3; c++)
                {
                    Vector3 end = t.Reach(side, Tower.Point(c, 0f));
                    Assert.AreEqual(c, t.Under(eye, (end - eye).normalized), $"side {side}, cell {c}");
                }
                Assert.AreEqual(-1, t.Under(eye, Vector3.up));
                t.Play(3);
                for (int s = 0; s < 3; s++) { t.Atop(s, 0f, out var at, out _); Assert.AreEqual(s, t.Above(eye, (at - eye).normalized)); }
            }
        }

        [Test]
        public void WhatIsInTheHandGoesFromItsHoleToItsPlaceInOneSweep()
        {
            for (int side = 0; side < 2; side++)
                foreach (int cell in new[] { 0, 5, 22, 38 })
                {
                    var t = New(5, side);
                    Assert.AreEqual(cell, Pull(t, cell, x => x.Danger() < 0.4f, 40f));
                    t.Slid(cell, side, 1f, out var was, out var turned);
                    t.Play(cell);
                    int hover = 0;
                    for (int f = 0; f < 60; f++)
                    {
                        t.Handle(side, ref hover, false, false); t.Tick(Frame60, true);
                        t.Carried(out var at, out var turn);
                        Assert.Less((at - was).magnitude, 0.035f, $"cell {cell}, frame {f}");
                        Assert.Less(Quaternion.Angle(turn, turned), 12f, $"cell {cell}, frame {f}");
                        Assert.Greater(at.y, Floor.TableTop);
                        was = at; turned = turn;
                    }
                    t.Atop(t.Slot, t.Swing, out var over, out _);
                    Assert.Less((was - over - Vector3.up * Tower.Carry).magnitude, 1e-4f, "it's where it will fall, to a hair");
                }
        }

        [Test]
        public void ItStandsOnTheTableAndUnderTheLamp()
        {
            var t = New();
            for (int c = 0; c < Tower.Blocks; c++)
            {
                t.Where(c, out var at, out var turn); Tower.Home(c, out var home, out var how);
                Assert.Less((at - home).magnitude, 1e-4f); Assert.Less(Quaternion.Angle(turn, how), 0.1f);
                Assert.AreEqual(Floor.TableTop + (c / 3 + 0.5f) * Tower.High, at.y, 1e-3f);
            }
            Assert.Less(Floor.TableTop + (Tower.Most + 1) * Tower.High + Tower.Carry + 0.02f, 1.35f, "even as high as it gets");
        }

        [Test]
        public void ItAllComesDownAndLiesStill([Values(0, 1, 2, 3)] int way)
        {
            var dice = new System.Random(way);
            for (int game = 0; game < 5; game++)
            {
                var t = New(game * 4 + way);
                for (int k = 0; k < 6 + game * 8 && !t.Over; k++) t.Play(t.Think(2, dice));
                if (!t.Over) t.Play(Tower.Topple + way);
                var heap = new Tumble();
                heap.Begin(t, t.Fell, -1, 0, 0f);
                int blocks = 0, knocks = 0;
                for (int c = 0; c < Tower.Cells; c++) if (t.Has(c)) blocks++;
                float was = 0f;
                for (int i = 0; i < blocks; i++) was += heap.At(i).y;
                var before = new Vector3[blocks];
                for (float clock = -1f; heap.Clock > clock; knocks += heap.Knocks)
                {
                    clock = heap.Clock;
                    for (int i = 0; i < blocks; i++) before[i] = heap.At(i);
                    heap.Step(Frame60);
                }
                Assert.That(heap.Clock, Is.InRange(Tumble.Whole - 0.01f, Tumble.Last + 0.02f));
                float now = 0f;
                int low = 0;
                for (int i = 0; i < blocks; i++)
                {
                    Vector3 p = heap.At(i);
                    now += p.y;
                    if (p.y < Floor.TableTop) low++;
                    Assert.IsFalse(float.IsNaN(p.x + p.y + p.z));
                    Assert.Greater(p.y, Floor.NookUp + 0.004f, "through the floor");
                    Assert.IsTrue(p.y > Floor.TableTop + 0.004f || p.y < Floor.TableTop - 0.03f, $"inside the table: {p}");
                    Assert.Less((new Vector2(p.x, p.z) - new Vector2(Floor.NookX, Floor.NookZ)).magnitude, 1.6f, "out of the nook");
                    Assert.Less((p - before[i]).magnitude, 0.0015f, "still on the move");
                }
                Assert.Less(now / blocks, was / blocks - 0.05f, "it's down"); Assert.Greater(knocks, 10); Assert.Less(low, blocks / 2, "most of them stay on the table");
            }
        }

        [Test]
        public void ItsBoxFitsOnTheShelfNextToTheOthers()
        {
            Vector3 at = Floor.Box(ToyBox.Blocks), size = Floor.BoxSize(ToyBox.Blocks), last = Floor.Box(ToyBox.Deck);
            Assert.Less(at.x + size.x / 2f, last.x - Floor.BoxSize(ToyBox.Deck).x / 2f - 0.01f, "next to the cards");
            Assert.Less(Mathf.Abs(at.x - Floor.ShelfX) + size.x / 2f, 1.119f, "between the shelf's sides");
            Assert.AreEqual(last.y, at.y); Assert.Less(size.y, 0.40f, "under the next board");
            Assert.AreEqual(1, ToyBox.Games(ToyBox.Blocks)); Assert.AreEqual(Toy.Tower, ToyBox.First(ToyBox.Blocks)); Assert.AreEqual(ToyBox.Blocks, ToyBox.Of(Toy.Tower));
        }
    }
}
