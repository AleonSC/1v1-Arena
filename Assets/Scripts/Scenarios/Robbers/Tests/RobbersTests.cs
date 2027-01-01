using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Robbers.Sim;
using UnityEngine;

namespace Robbers.Tests
{
    /// <summary>The rules of Robbers and Robbers. How to run these: README, "Tests".</summary>
    public class RobbersTests
    {
        static void Run(Game g, float seconds, Func<Game, Stick> red = null, Func<Game, Stick> blue = null, Func<Game, bool> until = null)
        {
            for (int i = 0; i < seconds / Rules.Frame; i++)
            {
                g.Step(red != null ? red(g) : default, blue != null ? blue(g) : default);
                if (until != null && until(g)) return;
            }
        }
        static bool Has(Game g, Ev kind, int who = -1) => g.Events.Any(e => e.Kind == kind && (who < 0 || e.Who == who));
        /// <summary>Nobody but the two of them.</summary>
        static Game Empty(int seed = 1) { var g = new Game(seed); foreach (var x in g.G) { x.Mode = Mode.Sleep; x.Pos = new Vector2(500f + x.N, 500f); } return g; }
        static int First(Kind k) => Array.FindIndex(House.Pieces, p => p.Kind == k);

        [Test]
        public void EverythingCanBeReached()
        {
            for (int p = 0; p < 2; p++)
            {
                Assert.IsTrue(House.Free(House.Starts[p], Rules.Body, false));
                Assert.Less((House.Starts[p] - House.Cars[p]).magnitude, Rules.CarNear, "at their car");
                for (int i = 0; i < House.Pieces.Length; i++)
                {
                    var g = Empty();
                    typeof(Game).GetProperty("Open").SetValue(g, true);
                    var at = Paths.Stand(House.Pieces[i].At, true);
                    Assert.Less(Paths.Far(House.Starts[p], at, true), 60f, House.Pieces[i].Kind + " " + i);
                    // From somewhere next to it, it can be taken
                    bool taken = false;
                    for (int k = 0; k < 24 && !taken; k++)
                    {
                        float a = k * Mathf.PI / 12f;
                        for (float r = 0f; r < 1.5f && !taken; r += 0.2f)
                        {
                            var spot = House.Pieces[i].At + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                            if (!House.Free(spot, Rules.Body, true)) continue;
                            g.P[0].Pos = spot;
                            g.P[0].Yaw = Mathf.Atan2(House.Pieces[i].At.y - spot.y, House.Pieces[i].At.x - spot.x) * Mathf.Rad2Deg;
                            taken = g.Nearest(0) == i;
                        }
                    }
                    Assert.IsTrue(taken, $"nobody gets hold of {House.Pieces[i].Kind} {i}");
                }
            }
            foreach (var round in House.Rounds) foreach (var at in round) Assert.IsTrue(House.Free(at, 0.27f, false), "a guard's round goes through something at " + at);
        }

        [Test]
        public void OnlyWhatIsInTheCarCounts()
        {
            var g = Empty();
            int i = First(Kind.Trophy);
            g.P[0].Pos = House.Pieces[i].At + new Vector2(0.2f, -0.65f);
            g.P[0].Yaw = 90f;
            Run(g, 1f, _ => new Stick { Take = true });
            Assert.AreEqual(0, g.Loot[i].By);
            Assert.AreEqual(0, g.P[0].Banked);
            g.P[0].Pos = House.Starts[0];
            Run(g, 0.1f);
            Assert.IsTrue(g.Loot[i].Safe);
            Assert.AreEqual(g.Worth[i], g.P[0].Banked);
        }

        [Test]
        public void TheSackHasAnEnd()
        {
            var g = Empty();
            for (int i = 0; i < g.Loot.Length; i++) if (g.Load(0) < Rules.Sack && House.Pieces[i].Weight == 1) g.Loot[i].By = 0;
            Assert.AreEqual(Rules.Sack, g.Load(0));
            int next = Enumerable.Range(0, g.Loot.Length).First(i => g.Loot[i].There && !House.Pieces[i].Big);
            Assert.IsFalse(g.Fits(0, next));
            Assert.IsTrue(g.Fits(0, First(Kind.Clock)), "arms are free");
            g.Loot[First(Kind.Clock)].By = 0;
            Assert.IsFalse(g.Fits(0, First(Kind.Harp)), "both arms are full");
            Assert.Less(g.Pace(0) * Rules.Run, Rules.Chase, "with all that a guard is faster");
            Assert.Greater(Rules.Run, Rules.Chase, "with nothing he isn't");
        }

        [Test]
        public void ATorchFindsYouAndFurnitureHidesYou()
        {
            var g = Empty();
            var x = g.G[1];
            x.Pos = new Vector2(5.2f, -5.5f); x.Yaw = 0f; x.Mode = Mode.Look; x.Base = 0f;
            Assert.IsTrue(g.Lights(x, new Vector2(6.2f, -5.5f)));
            Assert.IsFalse(g.Lights(x, new Vector2(9.9f, -5.5f)), "behind the billiard table");
            Assert.IsFalse(g.Lights(x, new Vector2(4.8f, -3.2f)), "beside him");
            Assert.IsFalse(g.Lights(x, new Vector2(5.2f, -1.5f)), "in another room");
            g.Lit[(int)Room.Billiards] = 5f;
            Assert.IsTrue(g.Lights(x, new Vector2(7.2f, -3.2f)), "the light is on");
        }

        [Test]
        public void WhoIsCaughtLosesTheSackAndIsThrownOut()
        {
            var g = Empty();
            int i = First(Kind.Egg);
            g.Loot[i].By = 0;
            g.P[0].Banked = 500;
            g.P[0].Pos = new Vector2(-8f, -0.8f);
            var x = g.G[1];
            x.Pos = new Vector2(-10f, -0.8f); x.Yaw = 0f; x.Mode = Mode.Look; x.T = 0f;
            Run(g, 5f, until: q => q.P[0].Act == Act.Held);
            Assert.AreEqual(Act.Held, g.P[0].Act);
            Assert.IsTrue(Has(g, Ev.Spot, 0) && Has(g, Ev.Caught, 0));
            Assert.IsTrue(g.Loot[i].There && g.Loot[i].Moved);
            Run(g, Rules.HeldFor + Rules.FlyFor + Rules.DizzyFor + 0.2f);
            Assert.AreEqual(Act.Free, g.P[0].Act);
            Assert.IsFalse(House.Inside(g.P[0].Pos));
            Assert.AreEqual(500, g.P[0].Banked, "what is in the car stays there");
        }

        [Test]
        public void ACrashBringsAGuardToTheOther()
        {
            var g = Empty();
            var x = g.G[1];
            x.Pos = new Vector2(-9.5f, 1f); x.Mode = Mode.Look; x.T = -1000f;
            g.P[0].Pos = new Vector2(-0.8f, -5.4f);
            var spot = new Vector2(-7f, -4.6f);
            Run(g, 0.3f, _ => new Stick { Throw = true, Aim = spot });
            Run(g, 1.2f, _ => new Stick { Aim = spot });
            Assert.IsTrue(Has(g, Ev.Crash, 0));
            Assert.AreEqual(Rules.Throws - 1, g.P[0].Throws);
            Assert.That(x.Mode, Is.EqualTo(Mode.Wonder).Or.EqualTo(Mode.Go));
            Run(g, 5f, until: q => (x.Pos - spot).magnitude < 1f);
            Assert.Less((x.Pos - spot).magnitude, 1f);
        }

        [Test]
        public void NothingFliesThroughAWall()
        {
            var g = Empty();
            var from = new Vector2(-8f, -4.2f);
            Assert.AreEqual(House.RoomAt(from), House.RoomAt(g.Landing(from, new Vector2(-8f, 1f))));
            Assert.AreEqual(Room.Hall, House.RoomAt(g.Landing(new Vector2(-6f, -5.3f), new Vector2(-2f, -5.3f))), "through a door it does");
        }

        [Test]
        public void AShoveShakesOnePieceLooseAndIsLoud()
        {
            var g = Empty();
            int a = First(Kind.Egg), b = First(Kind.Cash);
            g.Loot[a].By = g.Loot[b].By = 1;
            g.P[0].Pos = new Vector2(-6f, -0.9f); g.P[0].Yaw = 0f;
            g.P[1].Pos = new Vector2(-5.2f, -0.9f);
            g.Step(new Stick { Shove = true }, default);
            Assert.AreEqual(Act.Stumble, g.P[1].Act);
            Assert.IsTrue(g.Loot[a].There, "the best of it");
            Assert.AreEqual(1, g.Loot[b].By);
            Run(g, 1f);
            Assert.IsTrue(Has(g, Ev.Clang, 1), "into the armour behind them");
            Assert.AreEqual(1, g.Events.Count(e => e.Kind == Ev.Clang));
            Run(g, 1.2f);
            Assert.AreEqual(Act.Free, g.P[1].Act);
            // Not again at once
            g.P[0].Pos = g.P[1].Pos - new Vector2(0.8f, 0f); g.P[0].Yaw = 0f; g.Events.Clear();
            g.Step(new Stick { Shove = true }, default);
            Assert.IsTrue(Has(g, Ev.Miss, 0));
        }

        [Test]
        public void FromBehindYouCanReachIntoTheirSack()
        {
            var g = Empty();
            int a = First(Kind.Egg);
            g.Loot[a].By = 1;
            g.P[0].Pos = new Vector2(-9f, -0.9f); g.P[0].Yaw = 0f;
            g.P[1].Pos = new Vector2(-8.2f, -0.9f); g.P[1].Yaw = 180f;
            Run(g, 1.2f, _ => new Stick { Take = true });
            Assert.AreEqual(1, g.Loot[a].By, "they were looking");
            g.P[1].Yaw = 0f;
            Run(g, 1.2f, _ => new Stick { Take = true });
            Assert.AreEqual(0, g.Loot[a].By);
        }

        [Test]
        public void TheVaultTakesTimeAndItsBeamsRingTheBell()
        {
            var g = Empty();
            g.P[0].Pos = House.Dial; g.P[0].Yaw = 90f;
            Run(g, Rules.CrackFor + 1f, _ => new Stick { Take = true }, until: q => q.Open);
            Assert.IsTrue(g.Open);
            Assert.AreEqual(Rules.CrackFor, g.Time, 0.2f);
            g.G[2].Pos = new Vector2(8.4f, -1.4f); g.G[2].Mode = Mode.Stroll;
            g.P[0].Pos = new Vector2(0f, House.Beams[0]);
            Run(g, Rules.BeamRound, until: q => q.Bell > 0f);
            Assert.IsTrue(Has(g, Ev.Alarm, 0));
            Assert.AreNotEqual(Mode.Stroll, g.G[2].Mode);
        }

        [Test]
        public void EveryTrickWorksOnlySoOften()
        {
            var g = Empty();
            var hall = new Vector2(-0.8f, -5.4f);
            g.P[1].Pos = hall;
            for (int i = 0; i < 4; i++) { g.Step(new Stick { Phone = true, Light = true }, default); Run(g, 12f); }
            Assert.AreEqual(Rules.Phones, g.Events.Count(e => e.Kind == Ev.Phone));
            Assert.AreEqual(Rules.Lights, g.Events.Count(e => e.Kind == Ev.Light));
            Assert.AreEqual(Rules.Lights, g.Events.Count(e => e.Kind == Ev.Dark));
            g.G[3].Pos = new Vector2(8.4f, -3.6f); g.G[3].Mode = Mode.Stroll;
            g.Step(new Stick { Tip = true }, default);
            Assert.IsTrue(Has(g, Ev.Tip, 0));
            Assert.Less((g.G[3].Goal - hall).magnitude, 0.5f);
            Run(g, 60f, _ => new Stick { Tip = _.Tick % 20 == 0 });
            Assert.AreEqual(1, g.Events.Count(e => e.Kind == Ev.Tip));
        }

        [Test]
        public void TricksGoOffInTheRoomTheOtherOneIsIn()
        {
            for (int who = 0; who < 2; who++)
                for (int r = 0; r < House.Rooms; r++)
                {
                    if (r == (int)Room.Vault) continue;
                    var g = Empty();
                    g.P[1 - who].Pos = House.Middle((Room)r);
                    // Wherever they point
                    var all = new Stick { Phone = true, Light = true, Tip = true, Aim = House.Middle((Room)((r + 1) % House.Rooms)) };
                    g.Step(who == 0 ? all : default, who == 1 ? all : default);
                    foreach (var kind in new[] { Ev.Phone, Ev.Light, Ev.Tip }) Assert.AreEqual(r, g.Events.Single(e => e.Kind == kind && e.Who == who).N, kind + " " + (Room)r);
                    Assert.Greater(g.Rings[r], 0f);
                    Assert.Greater(g.Lit[r], 0f);
                }
        }

        [Test]
        public void ATrickThatCantBeDoneSaysWhyAndIsKept()
        {
            var g = Empty();
            (int, Why)[] Refused(Stick s) { g.Events.Clear(); g.Step(default, default); g.Step(s, default); return g.Events.Where(e => e.Kind == Ev.No).Select(e => Game.Refused(e.N)).ToArray(); }
            var all = new Stick { Phone = true, Light = true, Tip = true, Aim = House.Middle(Room.Kitchen) };
            CollectionAssert.AreEqual(new[] { (1, Why.Outside), (2, Why.Outside), (3, Why.Outside) }, Refused(all));
            g.P[1].Pos = new Vector2(1.5f, -0.5f);
            Assert.AreEqual(Room.Vault, House.RoomAt(g.P[1].Pos));
            CollectionAssert.AreEqual(new[] { (1, Why.NoPhone) }, Refused(new Stick { Phone = true }));
            Assert.AreEqual((Rules.Phones, Rules.Lights, Rules.Tips), (g.P[0].Phones, g.P[0].Lights, g.P[0].Tips));
            g.P[1].Pos = new Vector2(-0.8f, -5.4f);
            var two = new Stick { Phone = true, Light = true };
            Assert.IsEmpty(Refused(two));
            CollectionAssert.AreEqual(new[] { (1, Why.Already), (2, Why.Already) }, Refused(two));
            g.P[1].Act = Act.Held; g.P[1].T = 0f;
            CollectionAssert.AreEqual(new[] { (3, Why.Caught) }, Refused(new Stick { Tip = true }));
            g.P[0].Phones = 0;
            CollectionAssert.AreEqual(new[] { (1, Why.UsedUp) }, Refused(new Stick { Phone = true }));
        }

        [Test]
        public void ItEndsWhenTheOwnerComesHome()
        {
            var g = Empty();
            g.P[1].Banked = 50;
            Run(g, Rules.Seconds + 1f);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(1, g.Winner);
        }

        [Test]
        public void GuardsKeepWalkingAndNobodyEndsUpInAWall([Values(1, 2, 3)] int seed)
        {
            var g = new Game(seed);
            Brain a = new Brain(0.5f, seed), b = new Brain(0.9f, seed + 50);
            var been = new HashSet<Room>[Rules.Guards];
            for (int i = 0; i < been.Length; i++) been[i] = new HashSet<Room>();
            while (!g.Over)
            {
                g.Step(a.Think(g, 0), b.Think(g, 1));
                foreach (var x in g.G) { been[x.N].Add(House.RoomAt(x.Pos)); Assert.IsTrue(House.Inside(x.Pos)); if (x.Awake && (x.Pos - House.Bed).magnitude > 0.7f) Assert.IsTrue(House.Free(x.Pos, 0.2f, g.Open), "guard " + x.N + " at " + x.Pos); }
                foreach (var p in g.P) if (p.Loose) Assert.IsTrue(House.Free(p.Pos, 0.2f, g.Open), "in a wall at " + p.Pos);
            }
            TestContext.WriteLine(string.Join(" / ", been.Select(r => string.Join(" ", r))));
            for (int i = 1; i < been.Length; i++) Assert.GreaterOrEqual(been[i].Count, 3);
        }

        static (int[] banked, Dictionary<string, int> what) Match(float a, float b, int seed)
        {
            var g = new Game(seed);
            Brain red = new Brain(a, seed * 2 + 1), blue = new Brain(b, seed * 2 + 2);
            var what = new Dictionary<string, int>();
            while (!g.Over)
            {
                g.Step(red.Think(g, 0), blue.Think(g, 1));
                foreach (var e in g.Events) { string k = e.Kind + "/" + (e.Kind == Ev.Hm || e.Kind == Ev.Ring || e.Kind == Ev.Dark ? 0 : e.Who); what[k] = what.TryGetValue(k, out int n) ? n + 1 : 1; }
                g.Events.Clear();
            }
            return (new[] { g.P[0].Banked, g.P[1].Banked }, what);
        }

        [Test]
        public void AGuardDoesntStayAtADoorSomebodyWaitsBehind()
        {
            // Somebody looks in at the west door again and again, and is off before he is sure
            var g = Empty();
            var x = g.G[1];
            x.Mode = Mode.Stroll; x.Pos = new Vector2(-9.4f, -0.9f); x.Yaw = 180f;
            Vector2 peek = new Vector2(-11.6f, 0f), away = new Vector2(-13.2f, 0.2f);
            float near = 0f;
            for (int n = 0; n < 60 * 60; n++)
            {
                g.P[0].Pos = n % 90 < 45 && x.Sure[0] < 0.6f ? peek : away;
                g.P[0].Act = Act.Free;
                g.Step(default, default);
                if ((x.Pos - peek).sqrMagnitude < 9f) near += Rules.Frame;
            }
            TestContext.WriteLine($"{near:F1} s of a minute near that door");
            Assert.Less(near, 25f);
        }

        [Test]
        public void BotsKeepAtIt([Values(0.2f, 0.7f, 1f)] float skill, [Values(301, 329)] int seed)
        {
            var g = new Game(seed);
            var brains = new[] { new Brain(skill, seed * 2 + 3), new Brain(skill, seed * 2 + 4) };
            var was = new Vector2[2]; var stuck = new int[2];
            while (!g.Over)
            {
                var sticks = brains.Select((b, p) => Stick.Unpack(b.Think(g, p).Pack())).ToArray();
                g.Step(sticks[0], sticks[1]);
                g.Events.Clear();
                for (int p = 0; p < 2; p++)
                {
                    stuck[p] = g.P[p].Act == Act.Free && sticks[p].Move.sqrMagnitude > 0.1f && (g.P[p].Pos - was[p]).sqrMagnitude < 4e-6f ? stuck[p] + 1 : 0;
                    Assert.Less(stuck[p], 60 * 4, $"{p} walks against something at {g.P[p].Pos} after {g.Time:F0} s");
                    was[p] = g.P[p].Pos;
                }
            }
            Assert.Greater(g.P[0].Banked + g.P[1].Banked, 9000);
        }

        /// <summary>Bots of the same skill win as often on either side; a better one beats a worse one; and a night is full of trouble.</summary>
        [TestCase(0.5f, 0.5f)]
        [TestCase(0.9f, 0.9f)]
        [TestCase(0.15f, 0.9f)]
        public void ItIsFairAndWorthPlaying(float a, float b)
        {
            const int n = 40;
            var all = Enumerable.Range(1, n).AsParallel().AsOrdered().Select(s => Match(a, b, s)).ToList();
            int red = all.Count(m => m.banked[0] > m.banked[1]), blue = all.Count(m => m.banked[1] > m.banked[0]);
            TestContext.WriteLine($"{red} : {blue}; ${all.Average(m => m.banked[0]):0} : ${all.Average(m => m.banked[1]):0}");
            TestContext.WriteLine("  " + string.Join(", ", all.SelectMany(m => m.what).GroupBy(p => p.Key).OrderBy(q => q.Key).Select(q => $"{q.Key} {q.Sum(p => p.Value) / (float)n:0.0}")));
            if (a == b) Assert.That(red, Is.InRange(n / 5, n * 4 / 5)); else Assert.Greater(blue, n * 3 / 4);
        }
    }
}
