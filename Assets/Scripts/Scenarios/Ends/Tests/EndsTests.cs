using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ends.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Ends.Tests
{
    public class EndsTests
    {
        const float Dt = Rules.Frame;

        static Stick Still(Cleanup g, int i) => new Stick { Yaw = g.C[i].Yaw, Pitch = g.C[i].Pitch };

        static Stick Eye(Cleanup g, int i, Vector3 at, int buttons = 0)
        {
            Vector3 to = at - g.C[i].Pos;
            return Stick.From(Vector2.zero, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Atan2(to.y, Mathf.Sqrt(to.x * to.x + to.z * to.z)) * Mathf.Rad2Deg, buttons);
        }

        static void Run(Cleanup g, float seconds, Func<Stick> a = null, Func<Stick> b = null)
        {
            for (int n = 0; n < Mathf.RoundToInt(seconds * 60f); n++) g.Step(a != null ? a() : Still(g, 0), b != null ? b() : Still(g, 1));
        }

        /// <summary>A station with everything out of the way: all things drift at the cupola's end, but don't get to do anything.</summary>
        static Cleanup Empty(int seed = 3)
        {
            var g = new Cleanup(seed);
            for (int k = 0; k < g.T.Length; k++) if (g.T[k].Kind != Kind.Plug) { g.T[k].Pos = new Vector3(-3f + 0.05f * (k % 5), 0.9f, 0.9f); g.T[k].Vel = Vector3.zero; }
            g.C[1].Pos = new Vector3(0f, 0f, 0f);
            return g;
        }

        /// <summary>Before a slot, looking at it.</summary>
        static void Stand(Cleanup g, int i, int slot, float far = 1f)
        {
            g.C[i].Pos = Station.All[slot].Pos + Station.All[slot].Out * far; g.C[i].Vel = Vector3.zero;
            Vector3 to = -Station.All[slot].Out;
            g.C[i].Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; g.C[i].Pitch = Mathf.Clamp(Mathf.Asin(to.y) * Mathf.Rad2Deg, -85f, 85f);
        }

        static void Give(Cleanup g, int i, int thing) { g.C[i].Hand = thing; g.T[thing].By = i; g.T[thing].Pos = g.C[i].Pos; }

        static int Home(Cleanup g, int thing) => Array.IndexOf(g.Signs, g.T[thing].Label);

        /// <summary>Puts it in as if this player had done it.</summary>
        static void Done(Cleanup g, int who, int thing, int slot, bool strapped)
        {
            g.In[slot] = thing; g.T[thing].On = slot; g.T[thing].By = -1; g.T[thing].Owner = who; g.T[thing].Strapped = strapped; g.T[thing].Straps = strapped ? 1 : 0; g.T[thing].Pos = Station.All[slot].Pos;
        }

        static Func<Stick> At(Cleanup g, int i, int slot, int buttons) => () => Eye(g, i, Station.All[slot].Pos + Station.All[slot].Out * 0.06f, buttons);

        // ---------------------------------------------------------------- the station

        [Test]
        public void EverySlotIsOnAWallAndHasRoomInFrontOfIt()
        {
            foreach (var s in Station.All)
            {
                Assert.AreEqual(s.Room, Station.In(s.Pos), s.Pos.ToString());
                Assert.IsTrue(Station.Free(s.Pos + s.Out * 0.9f, Rules.Size), s.Pos.ToString());
                Assert.AreEqual(0f, Vector3.Dot(s.Out, s.Up), 0.001f);
            }
            for (int a = 0; a < Station.Slots; a++)
                for (int b = 0; b < a; b++) Assert.Greater((Station.All[a].Pos - Station.All[b].Pos).magnitude, 0.45f, $"slots {a} and {b}");
        }

        [Test]
        public void EveryCableReachesItsPortsButNotTheOtherPanel()
        {
            for (int k = 0; k < Station.Plugs; k++)
                for (int s = Station.FirstPort; s < Station.FirstBay; s++)
                {
                    float far = (Station.All[s].Pos - Station.Roots[k]).magnitude;
                    if ((s - Station.FirstPort) / 4 == k / 3) Assert.Less(far, Rules.Cord - 0.3f); else Assert.Greater(far, Rules.Cord + 1f);
                }
        }

        [Test]
        public void ThereIsAWayFromEverywhereToEverywhere()
        {
            var dice = new Dice(7);
            for (int n = 0; n < 300; n++)
            {
                Vector3 Any() { while (true) { var v = new Vector3(dice.Any(-3f, 8f), dice.Any(-1.4f, 1.4f), dice.Any(-8f, 8f)); if (Station.Free(v, Rules.Size)) return v; } }
                Vector3 p = Any(), to = Any();
                for (int k = 0; k < 2000 && (p - to).magnitude > 0.05f; k++)
                {
                    p = Vector3.MoveTowards(p, Station.Next(p, to), 0.05f);
                    Vector3 none = Vector3.zero;
                    Station.Keep(ref p, ref none, Rules.Size, 0f);
                }
                Assert.Less((p - to).magnitude, 0.06f, $"got stuck at {p} on the way to {to}");
            }
        }

        [Test]
        public void EveryLabelHasItsPlaceAndItsTwin()
        {
            Assert.AreEqual(40, Labels.Word.Length);
            Assert.AreEqual(40, Labels.Word.Distinct().Count());
            for (int seed = 1; seed < 200; seed++)
            {
                var g = new Cleanup(seed);
                Assert.AreEqual(Station.Things, g.T.Select(t => t.Label).Distinct().Count());
                Assert.AreEqual(Station.Slots, g.Signs.Distinct().Count());
                for (int k = 0; k < g.T.Length; k++)
                {
                    int home = Home(g, k);
                    Assert.GreaterOrEqual(home, 0);
                    Assert.AreEqual(g.T[k].Kind, Station.All[home].Kind);
                    if (g.T[k].Kind == Kind.Plug) { Assert.AreEqual((k - Station.FirstPlug) / 3, (home - Station.FirstPort) / 4, "a cable must reach its port"); continue; }
                    Assert.Contains(Labels.Twin(g.T[k].Label), g.T.Select(t => t.Label).ToArray(), "the one it's mixed up with is there too");
                    Assert.AreEqual(Station.All[home].Room, Station.All[Array.IndexOf(g.Signs, Labels.Twin(g.T[k].Label))].Room, "and next to it");
                }
                foreach (var t in g.T) Assert.IsTrue(Station.Free(t.Pos, Rules.Bulk[(int)t.Kind] * 0.99f), "starts inside");
            }
        }

        // ---------------------------------------------------------------- floating

        [Test]
        public void ATapPushesOffAndHoldingStops()
        {
            var g = Empty();
            var c = g.C[0];
            c.Pos = new Vector3(0f, -0.9f, -7f); c.Yaw = 0f;
            g.C[1].Pos = new Vector3(6f, 0f, 0f);
            Run(g, 0.05f, () => new Stick { Hold = true });
            Run(g, 1f);
            Assert.Greater(c.Pos.z, -7f + 1.8f); Assert.Greater(c.Vel.z, 1.5f, "nothing stops them out there");
            Run(g, 0.6f, () => new Stick { Hold = true });
            Assert.Less(c.Vel.magnitude, 0.1f);
            Vector3 was = c.Pos;
            Run(g, 0.5f);
            Assert.Less((c.Pos - was).magnitude, 0.1f, "letting go after holding on isn't a push");
        }

        [Test]
        public void PullingAlongGetsGoingAndTurnsRound()
        {
            var g = Empty();
            var c = g.C[0];
            c.Pos = new Vector3(0f, -1f, -4f); c.Yaw = 180f;
            Run(g, 1f, () => new Stick { Yaw = 180f, Move = new Vector2(0f, 1f) });
            Assert.AreEqual(-Rules.Fast, c.Vel.z, 0.15f);
            Run(g, 1f, () => new Stick { Yaw = 0f, Move = new Vector2(0f, 1f) });
            Assert.AreEqual(Rules.Fast, c.Vel.z, 0.15f);
        }

        [Test]
        public void ThrowingPushesTheThrowerBack()
        {
            var g = Empty();
            var c = g.C[0];
            c.Pos = new Vector3(5f, 0f, 0f); c.Yaw = 90f;
            int bag = Station.FirstBag;
            Give(g, 0, bag);
            Run(g, Dt, () => new Stick { Yaw = 90f });
            Run(g, Dt, () => new Stick { Yaw = 90f, Throw = true });
            Assert.AreEqual(-1, c.Hand);
            Assert.Greater(g.T[bag].Vel.x, 2.5f); Assert.Less(c.Vel.x, -1.5f);
        }

        // ---------------------------------------------------------------- jobs

        [Test]
        public void ThingsGoWhereTheyArePutWhetherThatIsRightOrNot()
        {
            var g = Empty();
            int home = Home(g, 0), wrong = Array.IndexOf(g.Signs, Labels.Twin(g.T[0].Label));
            foreach (int slot in new[] { wrong, home })
            {
                Stand(g, 0, slot);
                if (g.C[0].Hand < 0) Give(g, 0, 0);
                Run(g, 0.1f, At(g, 0, slot, 0));
                Assert.AreEqual(slot, g.C[0].Look.Slot);
                Run(g, 0.1f, At(g, 0, slot, 1));
                Run(g, 0.1f, At(g, 0, slot, 0));
                Assert.AreEqual(0, g.In[slot]); Assert.AreEqual(0, g.T[0].Owner); Assert.IsFalse(g.T[0].Strapped);
                Assert.AreEqual(slot == home, g.Right(slot));
                Assert.AreEqual(1, g.Jobs(0));
                if (slot == home) break;
                Run(g, 0.1f, At(g, 0, slot, 1)); // and a click takes it out again
                Run(g, 0.1f, At(g, 0, slot, 0));
                Assert.AreEqual(0, g.C[0].Hand); Assert.AreEqual(-1, g.In[slot]); Assert.AreEqual(0, g.Jobs(0));
            }
        }

        [Test]
        public void HoldingOnAfterPuttingStrapsItDown()
        {
            foreach (int k in new[] { 0, Station.FirstPlug, Station.FirstBag })
            {
                var g = Empty();
                int home = Home(g, k), kind = (int)g.T[k].Kind;
                Stand(g, 0, home);
                Give(g, 0, k);
                Run(g, 0.05f, At(g, 0, home, 0));
                Run(g, Rules.Strap[kind] - 0.1f, At(g, 0, home, 1));
                Assert.IsFalse(g.T[k].Strapped);
                Run(g, 0.2f, At(g, 0, home, 1));
                Assert.IsTrue(g.T[k].Strapped, k.ToString());
                Assert.IsFalse(g.C[0].Busy);
            }
        }

        [Test]
        public void AClickSwapsWithWhatIsThere()
        {
            var g = Empty();
            int home = Home(g, 0), other = Enumerable.Range(1, 5).First(k => g.T[k].Label == Labels.Twin(g.T[0].Label));
            Done(g, 1, other, home, false);
            Stand(g, 0, home);
            Give(g, 0, 0);
            Run(g, 0.05f, At(g, 0, home, 0));
            Run(g, 0.05f, At(g, 0, home, 1));
            Assert.AreEqual(0, g.In[home]); Assert.AreEqual(other, g.C[0].Hand); Assert.AreEqual(0, g.T[0].Owner); Assert.AreEqual(-1, g.T[other].On);
            // But not with something strapped
            g = Empty();
            Done(g, 1, other, home, true);
            Stand(g, 0, home);
            Give(g, 0, 0);
            Run(g, 0.05f, At(g, 0, home, 0));
            Run(g, 0.05f, At(g, 0, home, 1));
            Assert.AreEqual(other, g.In[home]); Assert.AreEqual(0, g.C[0].Hand);
        }

        [Test]
        public void RedoingTheRivalsWorkMakesItYours()
        {
            var g = Empty();
            int home = Home(g, 0);
            Done(g, 1, 0, home, true);
            Stand(g, 0, home);
            int alarms = 0;
            Func<Stick> hold = At(g, 0, home, 1);
            Run(g, 0.05f, At(g, 0, home, 0));
            Run(g, Rules.Undo[0] - 0.1f, () => { alarms += g.Events.Count(e => e.Kind == Ev.Alarm && e.Who == 1); g.Events.Clear(); return hold(); });
            Assert.AreEqual(1, alarms, "they hear of it");
            Assert.IsTrue(g.T[0].Strapped); Assert.AreEqual(1, g.T[0].Owner);
            Run(g, 0.2f, hold);
            Assert.IsFalse(g.T[0].Strapped); Assert.AreEqual(1, g.T[0].Owner, "not yet");
            Run(g, Rules.Strap[0], hold);
            Assert.IsTrue(g.T[0].Strapped); Assert.AreEqual(0, g.T[0].Owner);
            Assert.AreEqual(2, g.T[0].Straps, "and it gets harder every time");
        }

        [Test]
        public void YourOwnStrapComesOffQuickly()
        {
            var g = Empty();
            int home = Home(g, 0);
            Done(g, 0, 0, home, true);
            Stand(g, 0, home);
            Run(g, 0.05f, At(g, 0, home, 0));
            Run(g, Rules.UndoOwn + 0.1f, At(g, 0, home, 1));
            Assert.IsFalse(g.T[0].Strapped); Assert.IsFalse(g.C[0].Busy);
            Run(g, 0.05f, At(g, 0, home, 0));
            Run(g, 0.05f, At(g, 0, home, 1));
            Run(g, 0.05f, At(g, 0, home, 0));
            Assert.AreEqual(0, g.C[0].Hand);
        }

        [Test]
        public void AShoveEndsTheirWork()
        {
            var g = Empty();
            int home = Home(g, 0);
            Done(g, 0, 0, home, true);
            Stand(g, 1, home);
            g.C[0].Pos = g.C[1].Pos + Vector3.forward * 0.9f; g.C[0].Yaw = 180f;
            Run(g, 1f, null, At(g, 1, home, 1));
            Assert.IsTrue(g.C[1].Busy);
            Run(g, Dt, () => Eye(g, 0, g.C[1].Pos + Vector3.down * 0.1f, 4), At(g, 1, home, 1));
            Assert.IsFalse(g.C[1].Busy); Assert.IsFalse(g.C[1].Awake); Assert.IsTrue(g.T[0].Strapped);
        }

        [Test]
        public void AThrownBagKnocksThemOff()
        {
            var g = Empty();
            var c = g.C[1];
            c.Pos = new Vector3(6f, 0.1f, 0f);
            Give(g, 1, 0);
            int bag = Station.FirstBag;
            g.T[bag].Pos = new Vector3(4.5f, 0f, 0f); g.T[bag].Vel = new Vector3(4f, 0f, 0f);
            Run(g, 0.5f);
            Assert.AreEqual(-1, c.Hand); Assert.Greater(c.Dazed, 0f); Assert.Greater(c.Vel.x, 0.5f);
        }

        [Test]
        public void ACableIsOnlySoLong()
        {
            var g = Empty();
            int k = Station.FirstPlug;
            g.C[0].Pos = Station.Roots[0] + new Vector3(0.4f, -1.4f, 0f);
            Give(g, 0, k);
            Run(g, 4f, () => { Assert.LessOrEqual((g.T[k].Pos - Station.Roots[0]).magnitude, Rules.Cord + 0.01f); return new Stick { Yaw = 0f, Move = new Vector2(0f, 1f) }; });
            Assert.AreEqual(-1, g.C[0].Hand, "it slips out of the hand");
            Assert.Greater(g.C[0].Pos.z, 4f);
        }

        // ---------------------------------------------------------------- the engines

        [Test]
        public void TheEnginesTakeWhateverIsNotStrapped()
        {
            var g = Empty();
            int a = Home(g, 0), b = Home(g, 1);
            Done(g, 0, 0, a, true); Done(g, 0, 1, b, false);
            g.C[0].Pos = new Vector3(1f, 0f, 1f); g.C[1].Pos = new Vector3(5f, -1f, 0f);
            Run(g, Rules.Burns[0] - Rules.Warn - 0.1f);
            Assert.AreEqual(0f, g.Warning);
            Run(g, 0.2f);
            Assert.Greater(g.Warning, 5f);
            Run(g, Rules.Warn + 0.1f, null, () => new Stick { Hold = true });
            Assert.IsTrue(g.Burning);
            Assert.AreEqual(a, g.T[0].On); Assert.AreEqual(-1, g.T[1].On); Assert.AreEqual(-1, g.T[1].Owner);
            Vector3 was = g.C[0].Pos, held = g.C[1].Pos;
            Run(g, 1.5f, null, () => new Stick { Hold = true });
            Assert.Less((g.C[1].Pos - held).magnitude, 0.05f, "whoever holds on stays");
            Assert.Greater((g.C[0].Pos - was).magnitude, 0.5f, "whoever doesn't, doesn't");
        }

        [Test]
        public void WhatYouHoldInPlaceStays()
        {
            var g = Empty();
            int home = Home(g, 0);
            Done(g, 0, 0, home, false);
            while (g.Time < Rules.Burns[0] - 1f) g.Step(Still(g, 0), Still(g, 1));
            Stand(g, 0, home);
            Run(g, 0.05f, At(g, 0, home, 0));
            Run(g, Rules.Strap[0] + 0.1f, At(g, 0, home, 1));
            Assert.IsTrue(g.Burning); Assert.IsTrue(g.T[0].Strapped); Assert.AreEqual(home, g.T[0].On);
        }

        // ---------------------------------------------------------------- the end

        [Test]
        public void RightIsOneMoreAndWrongIsOneLess()
        {
            var g = Empty();
            int twin = Enumerable.Range(1, 5).First(k => g.T[k].Label == Labels.Twin(g.T[0].Label));
            int plug = Station.FirstPlug, bag = Station.FirstBag;
            Done(g, 0, 0, Home(g, twin), true); Done(g, 1, twin, Home(g, 0), false); // each in the other's place
            Done(g, 0, plug, Home(g, plug), true); Done(g, 0, bag, Home(g, bag), true); Done(g, 0, bag + 1, Home(g, bag + 1), true);
            typeof(Cleanup).GetProperty(nameof(Cleanup.Tick)).SetValue(g, Mathf.RoundToInt(Rules.Seconds * 60f) - 2);
            Run(g, 0.1f);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(2, g.Report.Score(0)); Assert.AreEqual(-1, g.Report.Score(1)); Assert.AreEqual(0, g.Report.Winner);
            Assert.AreEqual(5, g.Report.All.Count);
            Assert.AreEqual(plug, g.Report.All.Last().Thing, "cables come last");
            Assert.AreEqual(0, g.Report.Score(0, 0f)); Assert.AreEqual(2, g.Report.Score(0, g.Report.Verdict));
            g.Events.Clear();
            while (!g.Done) g.Step(Still(g, 0), Still(g, 1));
            Assert.AreEqual(5, g.Events.Count(e => e.Kind == Ev.Stamp)); Assert.AreEqual(1, g.Events.Count(e => e.Kind == Ev.Verdict)); Assert.AreEqual(3, g.Events.Count(e => e.Kind == Ev.Room));
        }

        [Test]
        public void TiesGoToWhoeverMadeFewerMistakesThenToStraps()
        {
            var g = Empty();
            Done(g, 0, 0, Home(g, 0), false); Done(g, 1, 1, Home(g, 1), false);
            Assert.AreEqual(-1, new Report(g).Winner);
            g.T[1].Strapped = true;
            Assert.AreEqual(1, new Report(g).Winner);
            Done(g, 1, Station.FirstBag, Home(g, Station.FirstBag), true);
            Done(g, 1, Station.FirstBag + 1, Enumerable.Range(Station.FirstBay, 6).First(s => g.In[s] < 0 && g.Signs[s] != g.T[Station.FirstBag + 1].Label), true);
            Assert.AreEqual(new Report(g).Score(0), new Report(g).Score(1));
            Assert.AreEqual(0, new Report(g).Winner);
        }

        // ---------------------------------------------------------------- whole games

        static Cleanup Whole(int seed, float a, float b, Action<Cleanup> each = null)
        {
            var g = new Cleanup(seed);
            var one = new Brain(a, seed * 7 + 1); var two = new Brain(b, seed * 13 + 2);
            while (!g.Over) { g.Step(one.Think(g, 0), two.Think(g, 1)); each?.Invoke(g); }
            return g;
        }

        [Test]
        public void NothingEverGetsOutOfTheStation()
        {
            for (int seed = 1; seed <= 4; seed++)
                Whole(seed, 1f, 0.3f, g =>
                {
                    foreach (var c in g.C) if (!Station.Free(c.Pos, Rules.Size - 0.002f)) Assert.Fail($"somebody is outside at {c.Pos}, {g.Time:F1} s");
                    foreach (var t in g.T) if (t.On < 0 && !Station.Free(t.Pos, Rules.Bulk[(int)t.Kind] * 0.65f)) Assert.Fail($"{Labels.Word[t.Label]} is outside at {t.Pos}, {g.Time:F1} s");
                    for (int s = 0; s < g.In.Length; s++) if (g.In[s] >= 0 && g.T[g.In[s]].On != s) Assert.Fail("a slot and a thing disagree");
                    for (int i = 0; i < 2; i++) if (g.C[i].Hand >= 0 && g.T[g.C[i].Hand].By != i) Assert.Fail("a hand and a thing disagree");
                    foreach (var t in g.T) if (t.On >= 0 && t.Owner < 0 || t.On < 0 && (t.Owner >= 0 || t.Strapped)) Assert.Fail("a job without anybody, or nobody's job done");
                });
        }

        [Test]
        public void SavedAndLoadedItGoesOnTheSame()
        {
            var g = new Cleanup(11);
            var one = new Brain(0.8f, 1); var two = new Brain(0.8f, 2);
            var d = new float[Cleanup.Size + 3];
            for (int n = 0; n < 50 * 60; n++)
            {
                Stick a = one.Think(g, 0), b = two.Think(g, 1);
                g.Step(a, b);
                if (n % 211 != 0) continue;
                g.Save(d, 3);
                var h = new Cleanup(Cleanup.SeedOf(d, 3));
                Assert.IsTrue(h.Load(d, 3));
                for (int k = 0; k < 5; k++) { g.Events.Clear(); h.Events.Clear(); g.Step(a, b); h.Step(a, b); }
                for (int i = 0; i < 2; i++)
                {
                    Assert.Less((g.C[i].Pos - h.C[i].Pos).magnitude, 0.0005f);
                    Assert.AreEqual(g.C[i].Hand, h.C[i].Hand); Assert.AreEqual(g.C[i].Work, h.C[i].Work); Assert.AreEqual(g.C[i].Look.Slot, h.C[i].Look.Slot); Assert.AreEqual(g.C[i].Look.Thing, h.C[i].Look.Thing);
                }
                for (int k = 0; k < g.T.Length; k++)
                {
                    Assert.Less((g.T[k].Pos - h.T[k].Pos).magnitude, 0.001f, k.ToString()); Assert.Less(Quaternion.Angle(g.T[k].Rot, h.T[k].Rot), 0.5f);
                    Assert.AreEqual(g.T[k].On, h.T[k].On); Assert.AreEqual(g.T[k].Owner, h.T[k].Owner); Assert.AreEqual(g.T[k].Strapped, h.T[k].Strapped);
                }
                Assert.AreEqual(g.Tick, h.Tick);
            }
            Assert.IsFalse(new Cleanup(12).Load(d, 3), "that's another round");
            d[40] = float.NaN;
            Assert.IsFalse(g.Load(d, 3));
        }

        [Test]
        public void TheBetterComputerWinsMoreOften()
        {
            int hard = 0, games = 16;
            for (int seed = 1; seed <= games; seed++)
            {
                bool first = seed % 2 == 0;
                int w = Whole(seed, first ? 1f : 0f, first ? 0f : 1f).Report.Winner;
                if (w >= 0 && w == 0 == first) hard++;
            }
            Assert.GreaterOrEqual(hard, games * 3 / 4);
        }

        [Test]
        public void ComputersGetTheStationMostlyCleanedUp()
        {
            var lines = new List<string>(); bool few = false;
            foreach (float skill in new[] { 0f, 0.5f, 1f })
            {
                float jobs = 0, right = 0, tight = 0, steals = 0, dazes = 0, inspection = 0, loose = 0; int n = 8, wins = 0;
                for (int seed = 1; seed <= n; seed++)
                {
                    float s = 0, d = 0, l = 0;
                    var owner = new int[Station.Things];
                    var g = Whole(seed, skill, skill, x =>
                    {
                        foreach (var e in x.Events) { if (e.Kind == Ev.Tight && owner[e.N] == 2 - e.Who) s++; if (e.Kind == Ev.Dazed) d++; if (e.Kind == Ev.Loose) l++; }
                        for (int k = 0; k < owner.Length; k++) owner[k] = x.T[k].Owner + 1;
                        x.Events.Clear();
                    });
                    jobs += g.Report.All.Count; right += g.Report.Rights[0] + g.Report.Rights[1]; tight += g.Report.Straps[0] + g.Report.Straps[1]; steals += s; dazes += d; loose += l; inspection += g.Report.End;
                    if (g.Report.Winner == 0) wins++;
                    lines.Add($"  skill {skill}, round {seed}: {g.Report.Score(0)} to {g.Report.Score(1)}, wrong {g.Report.Wrongs[0]} and {g.Report.Wrongs[1]}, inspection {g.Report.End:F0} s");
                }
                lines.Add($"skill {skill}: {jobs / n:F1} jobs, {right / n:F1} right, {tight / n:F1} strapped, {steals / n:F1} stolen, {dazes / n:F1} knocks, {loose / n:F1} shaken loose, red won {wins} of {n}, inspection {inspection / n:F0} s");
                if (jobs / n < 8f + 8f * skill) few = true;
            }
            Debug.Log(string.Join("\n", lines));
            Assert.IsFalse(few, "too few jobs done");
        }

        // ---------------------------------------------------------------- the art

        [Test]
        public void TheArtHasTheSamePlan()
        {
            string plan = Path.Combine(Application.dataPath, "..", "Art", "Ends", "plan.py");
            if (!File.Exists(plan)) Assert.Ignore("no art here");
            string text = File.ReadAllText(plan);
            string F(float v) => v.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
            foreach (var (name, v) in new[] { ("HALF", Station.Half), ("NEAR", Station.Near), ("FAR", Station.Far), ("END", Station.End), ("HATCH", Station.Hatch), ("BAY", Station.Bay), ("BAY_END", Station.BayEnd), ("CORD", Rules.Cord) })
                StringAssert.Contains($"{name} = {F(v)}\n", text.Replace("\r", ""));
            // slots.txt is written by plan.py
            string slots = File.ReadAllText(Path.Combine(Application.dataPath, "..", "Art", "Ends", "slots.txt")).Replace("\r", "").Trim();
            string V(Vector3 v) => $"{F(v.x + 0f)} {F(v.y + 0f)} {F(v.z + 0f)}".Replace("-0 ", "0 ");
            var mine = Station.All.Select(s => $"{s.Kind} {s.Room} {V(s.Pos)} {V(s.Out)} {V(s.Up)}").Concat(Station.Roots.Select(r => $"Root {V(r)}"));
            Assert.AreEqual(string.Join("\n", mine), slots);
            string labels = File.ReadAllText(Path.Combine(Application.dataPath, "..", "Art", "Ends", "labels.py"));
            foreach (string w in Labels.Word) StringAssert.Contains($"'{w}'", labels);
        }
    }
}
