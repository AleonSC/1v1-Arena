using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Siege.Sim;
using UnityEngine;

namespace Siege.Tests
{
    /// <summary>Compiled only once the Test Framework package is installed (Window → Package Manager).</summary>
    public class SiegeTests
    {
        static void Run(Battle b, float seconds) { for (float t = 0f; t < seconds; t += Battle.Step) b.Tick(); }

        static Battle AtWar(int map = 0, int seed = 1)
        {
            var b = new Battle(map, seed);
            Run(b, Rules.Truce + 0.1f);
            b.Castles[0].Gold = b.Castles[1].Gold = 5000f;
            return b;
        }

        static bool Stands(Castle c, int c0, int r0, int c1, int r1) => c.Survey().At(c0, r0, c1, r1).There;

        /// <summary>What the player is told before building it.</summary>
        static float Verdict(Castle c, int c0, int r0, int c1, int r1, Stuff stuff)
        {
            var plot = c.Survey();
            var pieces = new List<Piece>();
            plot.Plan(c0, r0, c1, r1, stuff, pieces, out _);
            var engineer = new Engineer();
            engineer.Begin(plot, pieces, stuff);
            while (!engineer.Done) engineer.Work(50);
            return engineer.Worst;
        }

        [Test]
        public void TheFirstKeepStandsOnEveryField()
        {
            for (int map = 0; map < Field.Kinds; map++)
            {
                var b = new Battle(map, 1);
                int walls = b.Castles[0].Truss.Beams.Count;
                Run(b, 60f);
                foreach (var c in b.Castles)
                {
                    Assert.AreEqual(walls, c.Truss.Beams.Count, Field.Name(map));
                    Assert.AreEqual(Rules.KingHealth, c.King.Health, Field.Name(map));
                }
            }
        }

        [Test]
        public void AFloorNeedsSomethingUnderIt()
        {
            var b = new Battle(0, 1);
            var c = b.Castles[0];
            Assert.Greater(Verdict(c, 2, 2, 0, 2, Stuff.Stone), 1f, "the warning");
            Assert.AreEqual(Trouble.None, c.Build(2, 2, 0, 2, Stuff.Stone, true));
            Run(b, 6f);
            Assert.IsFalse(Stands(c, 1, 2, 2, 2) && Stands(c, 0, 2, 1, 2), "two cells of stone over nothing");
            Assert.AreEqual(Rules.KingHealth, c.King.Health, "the rest of the keep is fine");

            b = new Battle(0, 1);
            c = b.Castles[0];
            c.Build(0, 0, 0, 2, Stuff.Stone, true);
            c.Build(1, 0, 1, 2, Stuff.Stone, true);
            Assert.Less(Verdict(c, 2, 2, 0, 2, Stuff.Stone), 1f, "no warning");
            c.Build(2, 2, 0, 2, Stuff.Stone, true);
            Run(b, 20f);
            Assert.IsTrue(Stands(c, 1, 2, 2, 2) && Stands(c, 0, 2, 1, 2), "the same floor, held up");
        }

        [Test]
        public void NothingIsBuiltInMidAir()
        {
            var c = new Battle(0, 1).Castles[0];
            Assert.AreEqual(Trouble.NoFooting, c.Build(6, 4, 7, 4, Stuff.Timber));
            Assert.AreEqual(Trouble.NoFloor, c.Place(Kind.Mint, 6, 1));
            Assert.AreEqual(Trouble.Taken, c.Place(Kind.Mint, 3, 1), "that's where the king sits");
        }

        [Test]
        public void WithoutFoundationsTheKingComesDown()
        {
            var b = AtWar();
            var c = b.Castles[1];
            for (int column = 2; column <= 5; column++) b.Blast(Field.Spot(1, column, 0) + new Vector2(0f, 1.5f), 0, 2000f, 2f);
            Run(b, 5f);
            Assert.Less(c.King.Health, Rules.KingHealth - 50f);
            Assert.AreEqual(Rules.KingHealth, b.Castles[0].King.Health);
        }

        [Test]
        public void NobodyShootsOrMarchesBeforeTheHorn()
        {
            var b = new Battle(0, 1);
            int catapult = b.Castles[0].Machines.First(m => m.Kind == Kind.Catapult).Id;
            Assert.AreEqual(Trouble.Truce, b.Do(0, Order.Shoot(catapult, 45f)));
            Assert.AreEqual(Trouble.Truce, b.Do(0, Order.Recruit(Troop.Swords)));
            Run(b, Rules.Truce + 0.1f);
            Assert.AreEqual(Trouble.None, b.Do(0, Order.Shoot(catapult, 45f)));
            Assert.AreEqual(Trouble.None, b.Do(0, Order.Recruit(Troop.Swords)));
        }

        [Test]
        public void WeaponsHaveToReload()
        {
            var b = AtWar();
            int catapult = b.Castles[0].Machines.First(m => m.Kind == Kind.Catapult).Id;
            Assert.AreEqual(Trouble.None, b.Do(0, Order.Shoot(catapult, 80f)));
            Assert.AreEqual(Trouble.NotReady, b.Do(0, Order.Shoot(catapult, 80f)));
            Run(b, Rules.Of(Kind.Catapult).Reload - 0.5f);
            Assert.AreEqual(Trouble.NotReady, b.Do(0, Order.Shoot(catapult, 80f)));
            Run(b, 0.7f);
            Assert.AreEqual(Trouble.None, b.Do(0, Order.Shoot(catapult, 80f)));
        }

        [Test]
        public void TroopsGoForTheNearestWall()
        {
            var b = AtWar();
            var c = b.Castles[1];
            c.Machines.RemoveAll(m => m.Kind == Kind.Archers);
            c.Build(8, 0, 8, 1, Stuff.Stone, true); // stands in front of everything else
            b.Do(0, Order.Recruit(Troop.Swords));
            for (int i = 0; i < 60 * 60 && c.Truss.Beams.All(w => w.Health >= w.Full); i++) b.Tick();
            Assert.AreEqual(8, c.Truss.Beams.Single(w => w.Health < w.Full).A.Column);
        }

        [Test]
        public void ArchersHoldOffAFewSwords()
        {
            var b = AtWar();
            b.Do(0, Order.Recruit(Troop.Swords));
            Run(b, 45f);
            Assert.AreEqual(0, b.Soldiers.Count(s => s.Side == 0));
        }

        [Test]
        public void TearingDownPaysBackHalf()
        {
            var b = new Battle(0, 1);
            var c = b.Castles[0];
            float gold = c.Gold;
            Assert.AreEqual(Trouble.None, c.Place(Kind.Mint, 2, 0));
            Assert.AreEqual(gold - Rules.Of(Kind.Mint).Price, c.Gold, 0.01f);
            Run(b, 5f);
            gold = c.Gold;
            Assert.AreEqual(Trouble.None, c.Raze(c.Machines.First(m => m.Kind == Kind.Mint).Middle));
            Assert.AreEqual(gold + Rules.Of(Kind.Mint).Price * Rules.Refund, c.Gold, 1f);
        }

        [Test]
        public void RepairsBringAWallBack()
        {
            var b = new Battle(0, 1);
            var c = b.Castles[0];
            var wall = c.Truss.Beams.First(w => w.Upright && w.A.Row == 0);
            c.Hurt(wall, 150f);
            Assert.AreEqual(Trouble.None, c.Mend(wall.Middle));
            Run(b, Rules.MendTime + 0.5f);
            Assert.AreEqual(wall.Full, wall.Health, 1f);
            Assert.AreEqual(Trouble.Nothing, c.Mend(wall.Middle), "nothing left to repair");
        }

        [Test]
        public void NonsenseFromTheNetworkDoesNothing()
        {
            var b = AtWar();
            int walls = b.Castles[1].Truss.Beams.Count, machines = b.Castles[1].Machines.Count;
            var odd = new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 1e30f, -1f, 1e9f, -1e9f, 250f };
            foreach (Command what in System.Enum.GetValues(typeof(Command)))
                foreach (float x in odd)
                    foreach (float y in odd)
                        Assert.AreNotEqual(Trouble.None, b.Do(1, new Order { What = what, A = x, B = y, C = x, D = y, E = x }), $"{what} {x} {y}");
            Assert.AreEqual(Trouble.Nothing, b.Do(1, new Order { What = (Command)99 }));
            Assert.AreEqual(Trouble.Nothing, b.Do(1, Order.Place(Kind.King, 4, 0)), "one king is enough");
            Assert.AreEqual(walls, b.Castles[1].Truss.Beams.Count);
            Assert.AreEqual(machines, b.Castles[1].Machines.Count);
        }

        [Test]
        public void BotsFightToTheEnd()
        {
            for (int map = 0; map < Field.Kinds; map++)
            {
                var b = new Battle(map, 11 + map);
                var bots = new[] { new Commander(b, 0, 0.7f, 1), new Commander(b, 1, 0.7f, 2) };
                while (b.Winner < 0)
                {
                    Assert.LessOrEqual(b.Time, Rules.Length + 1f);
                    foreach (var bot in bots) bot.Think(Battle.Step);
                    b.Tick();
                }
                Run(b, 5f); // the rubble
                foreach (var n in b.Castles.SelectMany(c => c.Truss.Nodes)) Assert.IsTrue(Mathf.Abs(n.At.x) < 200f && Mathf.Abs(n.At.y) < 200f, "a wall flew off");
            }
        }
    }
}
