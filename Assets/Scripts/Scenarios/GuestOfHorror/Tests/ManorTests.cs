using System;
using System.IO;
using System.Linq;
using Manor.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Manor.Tests
{
    /// <summary>The house, what it can do to a guest, and who wins. How to run these: README, "Tests".</summary>
    public class ManorTests
    {
        static readonly Stick still = new Stick();

        /// <summary>Player 1 is the guest, player 2 the house.</summary>
        static Match Game(int seed = 5) => new Match(seed, 0);
        static void Run(Match g, float seconds, Stick a, Stick b) { for (int i = 0; i < Mathf.RoundToInt(seconds / Rules.Frame); i++) g.Step(a, b); }
        static Manor.Sim.Event[] All(Match g, Ev kind) => g.Events.Where(e => e.Kind == kind).ToArray();
        static void Put(Match g, Room r, float x, float z, float a = 0f) { g.Guest.Room = r; g.Guest.At = new Vector2(x, z); g.Guest.A = a; g.Guest.Cam = House.ShotFor(r, g.Guest.At); }
        /// <summary>The house plays this, if it can. What it holds then.</summary>
        static Stick Play(Match g, Card c, Vector2 at, Stick held = default)
        {
            g.Host.Dread = Rules.Most;
            held.Room = (int)g.Host.Room; held.Cam = g.Host.Cam; held.Order = g.Held[1].Order;
            held.Play(c, g.Host.Room, at);
            g.Step(still, held);
            return held;
        }
        [Test]
        public void ThePointerIsOnTheFloorThatIsSeenThere()
        {
            // Straight ahead of a camera is what it looks at, and wherever one points it's in that room
            for (int r = 0; r < House.Rooms; r++)
                foreach (var s in House.Shots[r])
                {
                    var q = House.Of((Room)r);
                    var to = s.At + (s.To - s.At) * (s.At.y / (s.At.y - s.To.y));
                    if (to.x > q.At.x && to.x < q.At.x + q.Size.x && to.z > q.At.y && to.z < q.At.y + q.Size.y) Assert.Less((s.Point((Room)r, Vector2.zero) - new Vector2(to.x, to.z)).magnitude, 0.02f);
                    for (float y = -1f; y <= 1f; y += 0.25f)
                        for (float x = -1f; x <= 1f; x += 0.25f)
                        {
                            var p = s.Point((Room)r, new Vector2(x, y));
                            Assert.IsTrue(p.x > q.At.x - 0.02f && p.x < q.At.x + q.Size.x + 0.02f && p.y > q.At.y - 0.02f && p.y < q.At.y + q.Size.y + 0.02f, $"{(Room)r} {x} {y}: {p}");
                        }
                    Assert.Less(s.Side(s.Point((Room)r, new Vector2(-0.5f, -0.3f))), s.Side(s.Point((Room)r, new Vector2(0.5f, -0.3f))));
                }
        }

        static Stick Look(Match g, Room r, int cam = 0) { var s = new Stick { Room = (int)r, Cam = cam, Order = g.Held[1].Order }; Run(g, Rules.Hop + 0.1f, still, s); return s; }

        // ---------------------------------------------------------------- the building

        /// <summary>The pictures of the rooms were taken of the mockup's house: it has to be the same one.</summary>
        [Test]
        public void ItIsTheHouseInThePictures()
        {
            string root = TestContext.CurrentContext.TestDirectory;
            while (root != null && !Directory.Exists(Path.Combine(root, "Art"))) root = Path.GetDirectoryName(root);
            if (root == null) Assert.Ignore("no Art folder here");
            string js = File.ReadAllText(Path.Combine(root, "Art/GuestOfHorror/source/house.js")).Replace(" ", "");
            string N(float f) { string s = f.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); return s.StartsWith("0.") ? s.Substring(1) : s.StartsWith("-0.") ? "-" + s.Substring(2) : s; }
            foreach (var s in House.Shots.SelectMany(c => c))
            {
                string line = "C(" + string.Join(",", new[] { s.At.x, s.At.y, s.At.z, s.To.x, s.To.y, s.To.z, s.Fov }.Select(N)) + (s.Zoned ? ",[" + string.Join(",", new[] { s.Low.x, s.Low.y, s.High.x, s.High.y }.Select(N)) + "])" : ")");
                StringAssert.Contains(line, js);
            }
            foreach (var b in House.Blocks.SelectMany(c => c)) { var at = (b.Low + b.High) * 0.5f; var size = b.High - b.Low; StringAssert.Contains("'," + string.Join(",", new[] { at.x, at.y, size.x, size.y, b.Tall }.Select(N)), js); }
            foreach (var d in House.Doors) StringAssert.Contains($"x:{N(d.At.x)},z:{N(d.At.y)}", js);
        }

        [Test]
        public void EverythingCanBeReached()
        {
            for (int i = 0; i < House.Rooms; i++)
            {
                var r = (Room)i;
                var from = House.At(House.DoorsOf[i][0], r);
                foreach (var d in House.DoorsOf[i]) { var at = House.At(d, r); Assert.IsTrue(House.Free(r, at, 0.2f), $"{r}: something stands at the door to {d.Other(r)}"); Assert.IsTrue(Nav.Reaches(r, from, at), $"{r} to {d.Other(r)}"); }
                foreach (var s in House.Spots.Where(s => s.Room == r)) { Assert.IsTrue(House.Free(r, s.At, 0.1f), $"{r} {s.At}"); Assert.IsTrue(Nav.Reaches(r, from, s.At), $"{r} {s.At}"); }
                for (int k = 0; k < House.Rooms; k++) if (k != i) Assert.IsNotNull(new Nav().Route(r, (Room)k, 0, null, out _));
            }
        }

        /// <summary>Wherever a guest stands, the camera that is for that place shows them from head to foot, or nearly.</summary>
        [Test]
        public void TheCamerasSeeTheWholeFloor()
        {
            for (int i = 0; i < House.Rooms; i++)
            {
                var r = (Room)i;
                var q = House.Of(r);
                for (float x = q.At.x + 0.3f; x < q.At.x + q.Size.x; x += 0.2f)
                    for (float z = q.At.y + 0.3f; z < q.At.y + q.Size.y; z += 0.2f)
                    {
                        var p = new Vector2(x, z);
                        if (!House.Free(r, p)) continue;
                        int c = House.ShotFor(r, p);
                        Assert.IsTrue(House.Shots[i][c].Shows(p, 0.9f), $"{r}, camera {c} doesn't see {p}");
                    }
            }
        }

        [Test]
        public void EveryVisitHidesTheSame([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            var g = Game(seed);
            for (int k = 0; k < 3; k++) Assert.AreEqual(1, g.Loot.Count(l => l == Loot.Key0 + k));
            Assert.AreEqual(Rules.Boxes, g.Loot.Count(l => l == Loot.Ammo));
            Assert.AreEqual(Rules.Tonics, g.Loot.Count(l => l == Loot.Tonic));
            var rooms = Enumerable.Range(0, g.Loot.Length).Where(i => g.Loot[i] >= Loot.Key0).Select(i => House.Spots[i].Room).ToArray();
            Assert.AreEqual(3, rooms.Distinct().Count());
            Assert.IsTrue(rooms.All(r => House.KeyRooms.Contains(r)));
        }

        // ---------------------------------------------------------------- the guest

        [Test]
        public void TheClockAlwaysKnowsOfOneMoreKey([Values(1, 2, 3, 4)] int seed)
        {
            var g = Game(seed);
            Run(g, Rules.Chime - 0.1f, still, still);
            Assert.AreEqual(-1, g.Lead);
            for (int left = Rules.Keys; left > 0; left--)
            {
                g.Events.Clear();
                Run(g, left == Rules.Keys ? 0.2f : Rules.Chime + 0.1f, still, still);
                Assert.IsTrue(g.HasKey(g.Lead));
                Assert.AreEqual(g.Lead, (int)All(g, Ev.Chime).Single().Room);
                int lead = g.Lead;
                Run(g, 3f, still, still); // it says so once, and keeps to it
                Assert.AreEqual(lead, g.Lead);
                Assert.AreEqual(1, All(g, Ev.Chime).Length);
                int i = Enumerable.Range(0, g.Loot.Length).First(k => g.Loot[k] >= Loot.Key0 && (int)House.Spots[k].Room == lead);
                g.Guest.Keys |= 1 << g.Loot[i] - Loot.Key0; g.Loot[i] = Loot.Gone;
                g.Step(still, still);
                Assert.AreEqual(-1, g.Lead);
            }
            g.Events.Clear();
            Run(g, Rules.Chime * 2f, still, still);
            Assert.AreEqual(0, All(g, Ev.Chime).Length);
        }

        [Test]
        public void TheySearchGoThroughDoorsAndGetOut()
        {
            var g = Game();
            int key = Array.IndexOf(g.Loot, Loot.Key1);
            var spot = House.Spots[key];
            Put(g, spot.Room, spot.At.x, spot.At.y);
            g.Step(new Stick { Use = true }, still);
            Assert.AreEqual(Act.Search, g.Guest.Act);
            Run(g, Rules.Search + 0.1f, still, still);
            Assert.AreEqual(2, g.Guest.Keys);
            Assert.AreEqual(Loot.Gone, g.Loot[key]);

            var at = House.At(House.Doors[0], Room.West);
            Put(g, Room.West, at.x, at.y);
            g.Step(new Stick { Use = true }, still);
            Assert.IsTrue(g.Guest.Away);
            Run(g, Rules.Door + 0.1f, still, still);
            Assert.AreEqual(Room.Hall, g.Guest.Room);

            Put(g, Room.Hall, 14f, 19.4f);
            g.Step(new Stick { Use = true }, still);
            Assert.AreEqual(2, All(g, Ev.Shut).Single().N);
            g.Guest.Keys = 7;
            Run(g, 0.6f, still, still);
            g.Step(new Stick { Use = true }, still);
            Run(g, Rules.Exit + 0.1f, still, still);
            Assert.AreEqual(Phase.Between, g.Phase);
            Assert.AreEqual(How.Out, g.Scores[0].How);
        }

        [Test]
        public void AShotStopsAButler()
        {
            var g = Game();
            Put(g, Room.Hall, 14f, 19f, Mathf.PI);
            g.Foes[0] = new Foe { Kind = Card.Butler, Id = 1, Room = Room.Hall, At = new Vector2(14f, 15f), Mood = Mood.Walk, Hp = 3f };
            for (int i = 0; i < 3; i++) { Run(g, 0.7f, new Stick { Aim = true }, still); g.Step(new Stick { Aim = true, Fire = true }, still); }
            Assert.AreEqual(Rules.Ammo - 3, g.Guest.Ammo);
            Assert.AreEqual(1, All(g, Ev.Fall).Length);
            Run(g, 2.5f, still, still);
            Assert.IsFalse(g.Foes[0].Here);
            Assert.AreEqual(Rules.Hp, g.Guest.Hp);
        }

        [Test]
        public void TheMonstersGetWhoeverStandsStill([Values(Card.Butler, Card.Hound, Card.Cook)] Card kind)
        {
            var g = Game();
            Put(g, Room.Hall, 14f, 19f, Mathf.PI);
            g.Foes[0] = new Foe { Kind = kind, Id = 1, Room = Room.Hall, At = new Vector2(12f, 15f), Mood = Mood.Walk, Hp = 3f };
            Run(g, 40f, still, still);
            Assert.AreEqual(How.Dead, g.Scores[0].How);
        }

        [Test]
        public void OnlyTheCookFollows()
        {
            var g = Game();
            Put(g, Room.West, 11f, 9f);
            g.Foes[0] = new Foe { Kind = Card.Cook, Id = 1, Room = Room.Hall, At = new Vector2(12f, 15f), Mood = Mood.Walk, Hp = 10f };
            g.Foes[1] = new Foe { Kind = Card.Butler, Id = 2, Room = Room.Hall, At = new Vector2(14f, 15f), Mood = Mood.Walk, Hp = 3f };
            Run(g, 8f, still, still);
            Assert.AreEqual(Room.West, g.Foes[0].Room);
            Assert.AreEqual(Room.Hall, g.Foes[1].Room);
        }

        // ---------------------------------------------------------------- the house

        [Test]
        public void ItCantPlayWhereTheyLook()
        {
            var g = Game();
            Look(g, Room.Hall);
            g.Host.Dread = Rules.Most;
            Assert.AreEqual("They'd see it", g.Why(Card.Butler, new Vector2(14f, 17f)));
            var behind = new Vector2(9.5f, 13.3f);
            Assert.IsNull(g.Why(Card.Butler, behind));
            Play(g, Card.Butler, behind);
            Assert.AreEqual(Card.Butler, g.Foes[0].Kind);
            Assert.Less((g.Foes[0].At - behind).magnitude, 0.05f);
            Assert.AreEqual(Rules.Most - 2f, g.Host.Dread, 0.02f);
            Assert.AreEqual("Not back yet", g.Why(Card.Butler, behind));
        }

        /// <summary>An order that is held counts once.</summary>
        [Test]
        public void AnOrderCountsOnce()
        {
            var g = Game();
            Look(g, Room.Kitchen);
            var s = Play(g, Card.Snare, new Vector2(6f, 18f));
            Run(g, 12f, still, s);
            Assert.AreEqual(1, g.Traps.Count(t => t.Id != 0));
            Assert.AreEqual(1, All(g, Ev.Play).Length);
        }

        [Test]
        public void ABoltASnareAndTheDark()
        {
            var g = Game();
            Look(g, Room.Hall, 1);
            Play(g, Card.Lock, House.Doors[0].At);
            Put(g, Room.Hall, 11f, 10.5f);
            g.Step(new Stick { Use = true }, g.Held[1]);
            Assert.AreEqual(1, All(g, Ev.Rattle).Length);
            Assert.IsFalse(g.Guest.Away);
            Play(g, Card.Dark, default);
            Assert.IsFalse(g.Lit(Room.Hall));
            Run(g, Rules.Dark + 0.2f, still, g.Held[1]);
            Assert.IsTrue(g.Lit(Room.Hall));
            Assert.AreEqual(0f, g.Locks[0]);

            g.Traps[0] = new Trap { Id = 9, Room = Room.Hall, At = new Vector2(12f, 18f) };
            Put(g, Room.Hall, 12f, 18f);
            g.Step(still, g.Held[1]);
            Assert.Greater(g.Guest.Held, 2f);
            Assert.AreEqual(Rules.Hp - Rules.SnareHurts, g.Guest.Hp);
        }

        [Test]
        public void NothingGetsIntoTheSewingRoomWhileTheCandleBurns()
        {
            var g = Game();
            Look(g, Room.Sewing);
            g.Host.Dread = Rules.Most;
            Assert.AreEqual("The candle still burns", g.Why(Card.Butler, new Vector2(10f, 4f)));
            Put(g, Room.Sewing, 10f, 4f);
            Run(g, Rules.Candle + 0.2f, still, g.Held[1]);
            Assert.AreEqual(1, All(g, Ev.Candle).Length);
            g.Host.Dread = Rules.Most;
            Assert.AreNotEqual("The candle still burns", g.Why(Card.Butler, new Vector2(10f, 4f)));
        }

        [Test]
        public void AStickComesBackAsItWas()
        {
            var s = new Stick { Move = new Vector2(1f, -1f), Steer = true, Aim = true, Fire = true, Room = 8, Cam = 2, Order = 3, Card = 7 };
            s.Play(Card.Gift, Room.Nursery, new Vector2(23.37f, 4.21f));
            s.Room = (int)Room.Nursery;
            var t = Stick.Unpack(s.Pack());
            Assert.AreEqual(s.Move, t.Move); Assert.AreEqual(0, t.Order); Assert.AreEqual((int)Card.Gift, t.Card); Assert.IsTrue(t.Fire && t.Aim && t.Steer); Assert.IsFalse(t.Use || t.Run);
            Assert.Less((t.Place - new Vector2(23.37f, 4.21f)).magnitude, 0.02f);
        }

        // ---------------------------------------------------------------- who wins

        static Score Of(How how, int keys, float time) => new Score { How = how, Keys = keys, Time = time };

        [Test]
        public void OutBeatsKeysAndKeysBeatTime()
        {
            Assert.Greater(Of(How.Out, 3, 200f).Against(Of(How.Midnight, 3, 270f)), 0);
            Assert.Greater(Of(How.Out, 3, 180f).Against(Of(How.Out, 3, 200f)), 0);
            Assert.Greater(Of(How.Dead, 2, 60f).Against(Of(How.Midnight, 1, 270f)), 0);
            Assert.Greater(Of(How.Dead, 1, 90f).Against(Of(How.Dead, 1, 60f)), 0);
            Assert.AreEqual(0, Of(How.Midnight, 1, 270f).Against(Of(How.Midnight, 1, 270f)));
        }

        [Test]
        public void TheySwapAndTheBetterGuestWins()
        {
            var g = Game();
            Run(g, 30f, still, still);
            g.Guest.Hp = 1f;
            g.Foes[0] = new Foe { Kind = Card.Cook, Id = 1, Room = Room.Hall, At = new Vector2(14f, 17f), Mood = Mood.Walk, Hp = 10f };
            Run(g, 10f, still, still);
            Assert.AreEqual(How.Dead, g.Scores[0].How);
            Run(g, Rules.Between, still, still);
            Assert.AreEqual(1, g.Visit);
            Assert.AreEqual(1, g.IsGuest);
            Assert.IsFalse(g.Foes.Any(f => f.Here));
            // The same number of keys, none: they only have to last longer
            Run(g, 45f, still, still);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(How.Settled, g.Scores[1].How);
            Assert.AreEqual(1, g.Winner);
        }

        /// <summary>Bots against each other: it always ends, nobody gets stuck in a wall, and neither side is the better one by much.</summary>
        [Test]
        public void BothSidesCanWin()
        {
            int outs = 0, dead = 0, late = 0, wins = 0, draws = 0, plays = 0;
            const int games = 60;
            var all = new int[Rules.Deck.Length];
            for (int seed = 1; seed <= games; seed++)
            {
                var g = Game(seed);
                var a = new Brain(0.7f, seed); var b = new Brain(0.7f, seed + 500);
                while (!g.Over)
                {
                    Assert.Less(g.Tick * Rules.Frame, Rules.Seconds * 2f + Rules.Between + 1f);
                    g.Step(a.Think(g, 0), b.Think(g, 1));
                    var at = g.Guest.At;
                    House.Push(g.Guest.Room, ref at);
                    Assert.Less((at - g.Guest.At).magnitude, 0.05f, $"{seed}: {g.Guest.Room} {at}");
                }
                foreach (var e in g.Events) if (e.Kind == Ev.Play) { all[e.N]++; plays++; }
                foreach (var s in g.Scores.Take(1)) { if (s.How == How.Out) outs++; if (s.How == How.Dead) dead++; if (s.How == How.Midnight) late++; }
                if (g.Winner == 0) wins++; if (g.Winner < 0) draws++;
            }
            TestContext.WriteLine($"of {games} first guests {outs} got out, {dead} died, {late} were late; the first guest won {wins}, draws {draws}; {plays / games} cards a game: " + string.Join(", ", all.Select((n, i) => $"{(Card)i} {n}")));
            Assert.That(outs, Is.InRange(games / 4, games * 3 / 4));
            Assert.That(wins, Is.InRange(games / 4, games * 3 / 4));
            Assert.IsTrue(all.All(n => n > 0));
        }
    }
}
