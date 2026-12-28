using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Belt.Sim;
using NUnit.Framework;
using Event = Belt.Sim.Event;
using Is = Belt.Sim.Is;
using Range = NUnit.Framework.Is;

namespace Belt.Tests
{
    public class BeltTests
    {
        static readonly Stick Still = new Stick { X = 0f, Z = -0.3f };

        static void Run(Sorting g, float seconds) { for (int i = 0; i < seconds * 60f; i++) g.Step(Still, Still); }

        /// <summary>Just the one thing on red's belt, in the middle of it.</summary>
        static void Only(Sorting g, string model, int p = 0)
        {
            var s = g.S[p];
            for (int i = 0; i < Side.Most; i++) s.Items[i] = default;
            s.Holding = -1; s.Next = 1e6f;
            s.Items[0] = new Item { State = Is.Belt, Kind = Kind(model), X = 0f, Y = Place.Top, Turned = 9f };
        }

        static int Kind(string model) => System.Array.FindIndex(Things.All, t => t.Model == model);

        static void Carry(Sorting g, int to)
        {
            g.Step(new Stick { X = 0f, Z = 0f, Held = Stick.Take }, Still);
            var there = new Stick { X = Place.OutX(to), Z = Place.OutZ(to), Held = Stick.Take };
            for (int i = 0; i < 20; i++) g.Step(there, Still);
            there.Held = 0;
            for (int i = 0; i < 30; i++) g.Step(there, Still);
        }

        static void Hang(Side s, params int[] words) { for (int k = 0; k < words.Length; k++) s.Words[k] = words[k]; }

        static Sorting Match(float a, float b, int seed, List<Event> all = null)
        {
            var g = new Sorting(seed);
            Brain one = new Brain(a, seed + 1), two = new Brain(b, seed + 2);
            while (!g.Done) { g.Step(one.Think(g, 0), two.Think(g, 1)); all?.AddRange(g.Events); g.Events.Clear(); }
            return g;
        }

        [Test]
        public void EveryWordHasEnoughThings()
        {
            for (int w = 0; w < Things.Words; w++) Assert.GreaterOrEqual(Things.All.Count(t => (t.Fits & Things.Of(w)) != 0), 3, Things.Word(w));
            Assert.AreEqual(Things.All.Length, Things.All.Select(t => t.Model).Distinct().Count());
            foreach (var t in Things.All) if (t.LooksLike >= 0) { Assert.IsTrue(t.Trash); Assert.AreEqual(Things.All[t.LooksLike].Model + "_bad", t.Model); }
        }

        [Test]
        public void PlacesAreWhereTheyAre()
        {
            for (int k = 0; k < Place.Outs; k++) Assert.AreEqual(k, Place.At(Place.OutX(k), Place.OutZ(k)));
            Assert.AreEqual(-1, Place.At(0f, 0f));
            Assert.AreEqual(-1, Place.At(Place.Left, Place.SlotZ));
        }

        [Test]
        public void RightWrongAndTrash()
        {
            void Try(string what, int to, bool right)
            {
                var g = new Sorting(3); Only(g, what); Hang(g.S[0], 1, 2, 3, 5, 6); // toys, clothes, tools, food, music
                Carry(g, to);
                Assert.AreEqual(right ? 1 : 0, g.S[0].Good[to], what + " in " + to);
                Assert.AreEqual(right ? 0 : 1, g.S[0].Bad[to], what + " in " + to);
                Assert.AreEqual(right ? 1 : -1, g.S[0].Score);
            }
            Try("duck", 0, true); Try("duck", 1, false); Try("duck", Place.Trash, false);
            Try("sock", 1, true); Try("sock_bad", 1, false); Try("sock_bad", Place.Trash, true);
            Try("peel", Place.Trash, true); Try("peel", 2, false); Try("hammer", 2, true); Try("drum", 0, true); Try("drum", 4, true); Try("banana", 4, false);
        }

        [Test]
        public void WhatRidesByCostsNothing()
        {
            var g = new Sorting(5); Only(g, "sock");
            Run(g, 14f);
            Assert.AreEqual(1, g.S[0].Missed);
            Assert.AreEqual(0, g.S[0].Score);
            Assert.IsTrue(g.S[0].Items.All(i => i.State == Is.None));
        }

        [Test]
        public void LettingGoOverTheBeltPutsItBack()
        {
            var g = new Sorting(5); Only(g, "sock");
            g.Step(new Stick { Z = 0f, Held = Stick.Take }, Still);
            Assert.AreEqual(0, g.S[0].Holding);
            g.Step(new Stick { Z = 0.2f }, Still);
            Assert.AreEqual(Is.Belt, g.S[0].Items[0].State);
            Assert.AreEqual(0, g.S[0].Right + g.S[0].Off);
        }

        [Test]
        public void TheirTrashYourPoint()
        {
            var g = new Sorting(8); Only(g, "sock_bad"); Only(g, "sock", 1); g.S[1].Items[0] = default;
            Hang(g.S[1], 1, 2, 3, 5, 6);
            g.Step(new Stick { Z = 0f, Held = Stick.Throw }, Still);
            for (int i = 0; i < 60; i++) g.Step(Still, Still);
            Assert.IsTrue(g.S[0].Items.All(i => i.State == Is.None));
            int at = System.Array.FindIndex(g.S[1].Items, i => i.State == Is.Belt);
            Assert.GreaterOrEqual(at, 0); Assert.IsTrue(g.S[1].Items[at].Sent);
            // Blue takes it for a good sock
            float x = g.S[1].Items[at].X;
            g.Step(Still, new Stick { X = x, Held = Stick.Take });
            for (int i = 0; i < 20; i++) g.Step(Still, new Stick { X = Place.OutX(1), Z = Place.OutZ(1), Held = Stick.Take });
            g.Step(Still, new Stick { X = Place.OutX(1), Z = Place.OutZ(1) });
            Assert.AreEqual(-1, g.S[1].Score);
            Assert.AreEqual(1, g.S[0].Score);
        }

        [Test]
        public void ThrowingTakesABreath()
        {
            var g = new Sorting(8); Only(g, "sock");
            g.S[0].Items[1] = g.S[0].Items[0];
            g.Step(new Stick { Z = 0f, Held = Stick.Throw }, Still);
            g.Step(new Stick { Z = 0f }, Still);
            g.Events.Clear();
            g.Step(new Stick { Z = 0f, Held = Stick.Throw }, Still);
            Assert.IsTrue(g.Events.Any(e => e.Kind == Ev.NotYet));
            Assert.AreEqual(1, g.S[0].Items.Count(i => i.State == Is.Over));
        }

        [Test]
        public void FiveInARowIsATool()
        {
            var g = new Sorting(9);
            for (int i = 0; i < Rules.Row; i++) { Assert.AreEqual(0, g.S[0].Tools[0]); Only(g, "peel"); Carry(g, Place.Trash); }
            Assert.AreNotEqual(0, g.S[0].Tools[0]);
            for (int i = 0; i < Rules.Row - 1; i++) { Only(g, "peel"); Carry(g, Place.Trash); }
            Only(g, "sock"); Carry(g, Place.Trash); // that one wasn't
            Only(g, "peel"); Carry(g, Place.Trash);
            Assert.AreEqual(0, g.S[0].Tools[1]);
        }

        [Test]
        public void ToolsDoWhatTheySay()
        {
            var use = new Stick { Z = -0.3f, Held = Stick.Use };
            var g = new Sorting(11); g.S[0].Tools[0] = (int)Tool.Swap;
            var before = g.S[1].Words.ToArray();
            g.Step(use, Still);
            Assert.AreEqual(2, Enumerable.Range(0, Place.Signs).Count(k => before[k] != g.S[1].Words[k]));
            CollectionAssert.AreEquivalent(before, g.S[1].Words);
            Assert.AreEqual(0, g.S[0].Tools[0]);

            g = new Sorting(11); g.S[0].Tools[0] = (int)Tool.Wrap;
            g.Step(use, Still); 
            int came = g.S[1].Came;
            Run(g, 18f);
            Assert.AreEqual(0, g.S[1].Wraps); Assert.Greater(g.S[1].Came, came + 4);

            g = new Sorting(11); g.S[0].Tools[0] = (int)Tool.Reverse;
            Run(g, 1f); g.Step(use, Still); Run(g, 1f);
            Assert.Less(g.S[1].Speed, 0f); Assert.Greater(g.S[0].Speed, 0f);
            Run(g, 5f);
            Assert.Greater(g.S[1].Speed, 0f);
        }

        [Test]
        public void LabelsTradePlacesAndEverythingHasASlot()
        {
            for (int seed = 1; seed < 60; seed++)
            {
                var g = new Sorting(seed);
                int changes = 0, soon = -1;
                var before = g.S[0].Words.ToArray();
                while (!g.Over)
                {
                    g.Step(Still, Still);
                    foreach (var e in g.Events)
                    {
                        if (e.Kind == Ev.Soon) soon = e.N;
                        if (e.Kind != Ev.Change) continue;
                        changes++;
                        Assert.AreEqual(soon, e.N); // as announced
                        Assert.AreEqual(2, Enumerable.Range(0, Place.Signs).Count(k => before[k] != g.S[0].Words[k]));
                        CollectionAssert.AreEquivalent(before, g.S[0].Words);
                        before = g.S[0].Words.ToArray();
                    }
                    g.Events.Clear();
                    CollectionAssert.AreEqual(g.S[0].Words, g.S[1].Words);
                    Assert.AreEqual(Place.Signs, g.S[0].Words.Distinct().Count());
                    foreach (var it in g.S[0].Items)
                        if (it.State != Is.None && !Things.All[it.Kind].Trash) Assert.IsTrue(g.S[0].Words.Any(w => Things.Right(it.Kind, 0, w)), Things.All[it.Kind].Name);
                }
                Assert.AreEqual(3, changes);
            }
        }

        [Test]
        public void BothGetTheSame()
        {
            var g = new Sorting(77);
            Run(g, 60f);
            CollectionAssert.AreEqual(g.S[0].Items.Select(i => i.Kind), g.S[1].Items.Select(i => i.Kind));
        }

        [Test]
        public void TheEndOpensEveryBoxAndThenSaysWho()
        {
            var all = new List<Event>();
            var g = Match(0.6f, 0.6f, 4, all);
            Assert.AreEqual(1, all.Count(e => e.Kind == Ev.Stop));
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5 }, all.Where(e => e.Kind == Ev.Box).Select(e => e.N));
            Assert.AreEqual(1, all.Count(e => e.Kind == Ev.Total));
            Assert.AreEqual(g.S[0].Score == g.S[1].Score ? g.Winner : g.S[0].Score > g.S[1].Score ? 0 : 1, g.Winner);
            foreach (var s in g.S) Assert.AreEqual(-1, s.Holding);
        }

        [Test]
        public void TheBetterBotWinsAndRedAndBlueAreAlike()
        {
            int better = 0, red = 0; float easy = 0f, hard = 0f;
            const int many = 40;
            for (int i = 0; i < many; i++)
            {
                var g = i % 2 == 0 ? Match(0.15f, 0.95f, 100 + i) : Match(0.95f, 0.15f, 100 + i);
                Side e = g.S[i % 2], h = g.S[1 - i % 2];
                if (g.Winner == 1 - i % 2) better++;
                easy += e.Score; hard += h.Score;
                if (Match(0.6f, 0.6f, 300 + i).Winner == 0) red++;
            }
            TestContext.Progress.WriteLine($"easy {easy / many:0.0}, hard {hard / many:0.0}, better won {better}, red {red} of {many}");
            Assert.Greater(better, many * 0.85f);
            Assert.That(red, Range.InRange(many / 4, many * 3 / 4));
            Assert.Greater(easy, 0f);
        }

        [Test]
        public void OverTheLineItsTheSameGame()
        {
            var g = new Sorting(21); var h = new Sorting(21);
            Brain a = new Brain(0.7f, 1), b = new Brain(0.7f, 2);
            var d = new float[Sorting.Size + 3];
            for (int i = 0; i < 6000; i++) g.Step(a.Think(g, 0), b.Think(g, 1));
            g.Save(d, 3);
            Assert.AreEqual(21, Sorting.SeedOf(d, 3));
            Assert.IsTrue(h.Load(d, 3));
            for (int i = 0; i < 900; i++) { Stick x = a.Think(g, 0), y = b.Think(g, 1); g.Step(x, y); h.Step(x, y); }
            var e = new float[Sorting.Size + 3]; var f = new float[Sorting.Size + 3];
            g.Save(e, 3); h.Save(f, 3);
            CollectionAssert.AreEqual(e, f);
            Assert.IsFalse(new Sorting(22).Load(d, 3));
            d[40] = float.NaN;
            Assert.IsFalse(h.Load(d, 3));
        }

        [Test]
        public void WhatIsLeftOnTheBeltCountsForNothing()
        {
            var g = new Sorting(11);
            while (!g.Over) g.Step(default, default);
            int missed = g.S[0].Missed, score = g.S[0].Score;
            while (g.Box < 0) g.Step(default, default);
            Assert.AreEqual(missed, g.S[0].Missed);
            Assert.AreEqual(score, g.S[0].Score);
            foreach (var it in g.S[0].Items) Assert.AreEqual(Is.None, it.State);
        }

        [Test]
        public void EverythingStandsSomewhereAndTheCountEndsAtTheScore()
        {
            var g = new Sorting(5);
            Brain a = new Brain(0.9f, 1), b = new Brain(0.1f, 2);
            var stage = new Stage();
            while (!g.Done)
            {
                stage.Set(g, new[] { g.S[0].Hand, g.S[1].Hand }, Rules.Frame * 0.5f, Rules.Frame);
                foreach (var p in stage.All)
                {
                    Assert.IsFalse(float.IsNaN(p.At.x + p.At.y + p.At.z + p.Turn.x + p.Turn.w + p.Size.x), p.Model);
                    Assert.Less(Mathf.Abs(p.At.x), 5f, p.Model);
                }
                g.Step(a.Think(g, 0), b.Think(g, 1));
                g.Events.Clear();
            }
            for (int p = 0; p < 2; p++) Assert.AreEqual(g.S[p].Score, Report.Score(g, p));
        }

        static Person[] Everybody()
        {
            var at = new System.IO.DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (at != null && !System.IO.Directory.Exists(System.IO.Path.Combine(at.FullName, "Assets", "Resources"))) at = at.Parent;
            return Person.Read(System.IO.File.ReadAllBytes(System.IO.Path.Combine(at.FullName, "Assets", "Resources", "Belt", "People.bytes")));
        }

        [Test]
        public void TwoDifferentPeopleMeet()
        {
            var all = Everybody();
            for (int seed = 1; seed < 500; seed++)
            {
                int a = Person.Pick(seed, 0, all.Length), b = Person.Pick(seed, 1, all.Length);
                Assert.AreNotEqual(a, b); Assert.That(a, Range.InRange(0, all.Length - 1)); Assert.That(b, Range.InRange(0, all.Length - 1));
            }
            foreach (var p in all)
            {
                Assert.AreEqual(Worker.Bones, p.Rest.Length);
                Assert.Less(p.Body.Max(), p.At.Length); Assert.Less(p.Head.Max(), p.At.Length);
                foreach (var m in p.Much) Assert.AreEqual(1f, m.x + m.y + m.z + m.w, 0.001f);
                Assert.That(p.At.Max(v => v.y), Range.InRange(1.5f, 2.1f));
            }
        }

        [Test]
        public void HandsGetWhereTheyShouldAndNobodyComesApart()
        {
            var all = Everybody();
            for (int seed = 1; seed < 5; seed++)
            {
                var g = new Sorting(seed);
                Brain a = new Brain(0.9f, 1), b = new Brain(0.4f, 2);
                Person[] who = { all[Person.Pick(seed, 0, all.Length)], all[Person.Pick(seed, 1, all.Length)] };
                var stage = new Stage(); stage.People(who[0].Rest, who[1].Rest);
                int late = 0, looked = 0;
                while (!g.Done)
                {
                    stage.Set(g, new[] { g.S[0].Hand, g.S[1].Hand }, 0f, Rules.Frame);
                    for (int p = 0; p < 2; p++)
                    {
                        var w = stage.Workers[p]; var rest = who[p].Rest;
                        for (int k = 1; k < Worker.Bones; k++)
                        {
                            int up = Worker.Parent[k];
                            Assert.AreEqual((rest[k] - rest[up]).magnitude, (w.At[k] - w.At[up]).magnitude, 0.004f, "bone " + k);
                            Assert.Greater(w.At[k].y, -0.02f, "bone " + k);
                        }
                        if (g.Over) continue;
                        var hand = g.S[p].Hand;
                        looked++;
                        if (Mathf.Abs(w.Palm.x - hand.X) > 0.16f || Mathf.Abs(w.Palm.z - hand.Z) > 0.10f) late++;
                    }
                    g.Step(a.Think(g, 0), b.Think(g, 1));
                    g.Events.Clear();
                }
                TestContext.Progress.WriteLine($"seed {seed}: the hand was behind {100f * late / looked:0.0}% of the time");
                Assert.Less(late, looked * 0.08f);
            }
        }
    }
}
