using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>The table in the garage that flips over, and the air hockey on its other side.</summary>
    public class FlipTableTests
    {
        const float Frame60 = 1f / 60f;

        // ------------------------------------------------------------------ air hockey

        /// <summary>A puck, and nobody near it.</summary>
        static TableHockey Alone(double x, double y, double vx, double vy)
        {
            var g = new TableHockey(3);
            for (int i = 0; i < 2; i++) { g.Hands[i].X = g.Hands[i].Tx = i == 0 ? -5 : 5; }
            g.At = new TableHockey.Disc { X = x, Y = y, Vx = vx, Vy = vy };
            return g;
        }

        static List<TableHockey.Heard> Go(TableHockey g, float seconds)
        {
            var heard = new List<TableHockey.Heard>();
            for (float t = 0f; t < seconds; t += 0.02f) g.Run(0.02, heard);
            return heard;
        }

        [Test]
        public void ItBouncesAndItGoesIn()
        {
            var g = Alone(0, 0.4, 0, 2);
            Go(g, 0.12f);
            Assert.Less(g.At.Vy, -1.5, "it comes back off the side");

            g = Alone(0.5, 0, 3, 0);
            Assert.IsTrue(Go(g, 0.5f).Any(h => h.What == TableHockey.Noise.Goal));
            Assert.AreEqual(1, g.Score[0]); Assert.AreEqual(0, g.Score[1]);
            Go(g, 1.5f);
            Assert.IsTrue(!g.Gone && g.At.X > 0, "and the one who let it in gets the puck");

            g = Alone(0.5, 0.3, 3, 0);
            Go(g, 0.4f);
            Assert.IsTrue(g.At.Vx < 0 && g.Score[0] == 0, "beside the goal it comes back");
        }

        [Test]
        public void AHandHitsItAndStaysOnItsOwnSide()
        {
            var g = new TableHockey(1);
            g.At.X = -0.4;
            g.Aim(0, -0.1, 0);
            Go(g, 0.6f);
            Assert.IsTrue(g.At.Vx > 1 || g.Score[0] > 0, "a push sends it over");
            g.Aim(0, 0.7, 0);
            Go(g, 1.2f);
            Assert.LessOrEqual(g.Hands[0].X, -TableHockey.Mallet + 1e-6, "nobody reaches over the middle");
        }

        [Test]
        public void ItCanAlwaysBeGotOutOfACorner()
        {
            foreach (var (x, y) in new[] { (-1.0, -0.5), (-1.0, 0.5), (-0.5, 0.5), (-1.0, 0.25) })
            {
                var g = new TableHockey(2);
                g.At.X = x; g.At.Y = y;
                bool gone = false;
                for (int i = 0; i < 600 && !gone; i++)
                {
                    g.Aim(0, g.At.X + 0.05 * Math.Cos(i), g.At.Y + 0.05 * Math.Sin(i));
                    g.Run(1.0 / 60, null);
                    Assert.IsTrue(Math.Abs(g.At.X) < TableHockey.Long + 0.05 && Math.Abs(g.At.Y) < TableHockey.Wide, "pushed out of the table");
                    gone = Math.Sqrt((g.At.X - x) * (g.At.X - x) + (g.At.Y - y) * (g.At.Y - y)) > 0.3;
                }
                Assert.IsTrue(gone, $"stuck at {x} {y}");
            }
        }

        static (int won, float time, double idle) Matches(double left, double right, int many, int from)
        {
            int won = 0; float time = 0f; double idle = 0;
            for (int n = from; n < from + many; n++)
            {
                var g = new TableHockey(n + 1);
                double still = 0;
                float t = 0f;
                for (; g.Winner < 0; t += Frame60)
                {
                    g.Think(0, Frame60, left); g.Think(1, Frame60, right);
                    g.Run(Frame60, null);
                    Assert.IsTrue(g.Gone || Math.Abs(g.At.X) < TableHockey.Long + 0.05 && Math.Abs(g.At.Y) < TableHockey.Wide - TableHockey.Puck + 1e-3, $"it lies outside: {g.At.X} {g.At.Y}");
                    still = g.At.Vx * g.At.Vx + g.At.Vy * g.At.Vy < 0.0036 ? still + Frame60 : 0;
                    idle = Math.Max(idle, still);
                    Assert.Less(t, 1500f, "it never ends");
                }
                if (g.Winner == 1) won++;
                time += t;
            }
            return (won, time / many, idle);
        }

        [Test]
        public void TheBotsPlayWholeMatches([Values(0, 1, 2, 3)] int part)
        {
            var even = Matches(0.5, 0.5, 20, part * 20);
            TestContext.WriteLine($"even: {even}");
            Assert.Less(even.idle, 9.0, "the puck never just lies there");
            Assert.That(even.time, Is.InRange(35f, 200f));
        }

        [TestCase(0.5, 0.9), TestCase(0.1, 0.9)]
        public void ABetterOneWinsMore(double worse, double better)
        {
            var m = Matches(worse, better, 40, 0);
            TestContext.WriteLine($"{worse} against {better}: {m}");
            Assert.Greater(m.won, 23);
        }

        // ------------------------------------------------------------------ the table

        sealed class Hall
        {
            public readonly Party Party = new Party(3);
            public readonly PoolBot Bot = new PoolBot();
            public bool Bots;
            public void Run(float seconds, Action each = null)
            {
                for (float t = 0f; t < seconds; t += Frame60)
                {
                    foreach (var g in Party.Guests) if (g.Here) g.Step(Frame60, Vector2.zero, Party);
                    if (Bots) Party.Lead(Party.Guests[1]);
                    Party.Axle.Step(Party, Frame60, true, Bots ? 1 : -1);
                    if (Bots && Party.Pool.May(Party, 1)) Bot.Step(Party.Pool, Party.Guests[1].Steady, 0.6f, Frame60);
                    if (Bots && PoolTable.At(Party, Party.Guests[1].Cue) == 1 && HockeyTable.On(Party)) Party.Hockey.Game.Think(Party.Guests[1].Cue, Frame60, 0.5);
                    Party.Pool.Step(Party, Frame60, true);
                    Party.Hockey.Step(Party, Frame60, true);
                    if (Bots && PoolTable.At(Party, Party.Guests[1].Cue) == 1 && FoosballTable.On(Party)) Party.Foosball.Game.Think(Party.Guests[1].Cue, Frame60, 0.5);
                    Party.Foosball.Step(Party, Frame60, -1);
                    each?.Invoke();
                    Party.Axle.Noises.Clear();
                }
            }
            public void Come(int p, int side, int from = 0) { var g = Party.Guests[p]; g.At = Floor.PoolSide(from); g.Cue = side; g.Set(Doing.Pool); }
        }

        static void Tap(Guest g) => g.Flips++;

        [Test]
        public void ATapFlipsItOnceAndHoldingGoesOn()
        {
            var h = new Hall();
            h.Come(0, 0);
            h.Run(0.5f);
            Assert.AreEqual(Tabletop.Pool, h.Party.Axle.Top);
            var me = h.Party.Guests[0];
            var heard = new List<Axle.Noise>();
            Tap(me);
            h.Run(2f, () => heard.AddRange(h.Party.Axle.Noises.Select(n => n.What)));
            Assert.IsTrue(h.Party.Axle.Rests); Assert.AreEqual(1, h.Party.Axle.Turns); Assert.AreEqual(Tabletop.Hockey, h.Party.Axle.Top);
            foreach (var n in new[] { Axle.Noise.Lift, Axle.Noise.Stop, Axle.Noise.Clunk }) Assert.AreEqual(1, heard.Count(x => x == n), n.ToString());
            Assert.Greater(heard.Count(x => x == Axle.Noise.Tick), 8);

            Tap(me); me.Holds = true;
            h.Run(3.2f);
            Assert.IsFalse(h.Party.Axle.Rests);
            Assert.Greater(h.Party.Axle.Turns, 3);
            me.Holds = false;
            h.Run(1.5f);
            Assert.IsTrue(h.Party.Axle.Rests);
            int turns = h.Party.Axle.Turns;
            h.Run(2f);
            Assert.AreEqual(turns, h.Party.Axle.Turns, "and there it stays");
        }

        [Test]
        public void ItNeverJumpsNorHitsAnything()
        {
            var h = new Hall();
            h.Come(0, 0);
            h.Run(0.2f);
            Tap(h.Party.Guests[0]); h.Party.Guests[0].Holds = true;
            float angle = 0f, high = 0f; int turns = 0;
            h.Run(3f, () =>
            {
                var a = h.Party.Axle;
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(angle + turns * 180f, a.Angle + a.Turns * 180f)), 16f, $"{a.Now} {a.T}");
                Assert.Less(Mathf.Abs(high - a.High), 0.28f, $"{a.Now} {a.T}");
                angle = a.Angle; high = a.High; turns = a.Turns;
                // Its corners, over the floor and under the lamp.
                float up = Axle.Mid + a.High * Axle.Lift, r = a.Angle * Mathf.Deg2Rad;
                foreach (float y in new[] { -0.645f, 0.645f }) foreach (float z in new[] { -0.195f, 0.195f })
                {
                    float at = up + y * Mathf.Sin(r) + z * Mathf.Cos(r);
                    Assert.That(at, Is.InRange(0.10f, 1.58f), $"{a.Now} {a.T}");
                }
            });
        }

        [Test]
        public void TheGameIsStillThereWhenItComesBack()
        {
            var h = new Hall();
            h.Come(0, 0);
            h.Run(2f);
            var pool = h.Party.Pool;
            pool.PutDown(); pool.Shoot(0.7f);
            Tap(h.Party.Guests[0]); h.Run(0.5f);
            Assert.IsTrue(h.Party.Axle.Rests && pool.Game.Moving, "not while the balls roll");
            h.Run(25f);
            Assert.IsFalse(pool.Game.Moving);
            int count = pool.Count; var at = pool.Game.At.Select(b => (b.X, b.Y, b.Gone)).ToArray();
            Tap(h.Party.Guests[0]); h.Run(8f);
            Assert.AreEqual(Tabletop.Hockey, h.Party.Axle.Top); Assert.IsFalse(h.Party.Hockey.Idle); Assert.IsFalse(pool.May(h.Party, 0));
            h.Party.Hockey.Game.Score[0] = 4;
            Tap(h.Party.Guests[0]); h.Run(8f);
            Assert.AreEqual(Tabletop.Foosball, h.Party.Axle.Top); Assert.IsFalse(h.Party.Foosball.Idle);
            h.Party.Foosball.Game.Score[0] = 3;
            Tap(h.Party.Guests[0]); h.Run(3f);
            Assert.AreEqual(Tabletop.Pool, h.Party.Axle.Top); Assert.AreEqual(count, pool.Count); Assert.IsTrue(pool.May(h.Party, 0));
            Assert.IsTrue(at.SequenceEqual(pool.Game.At.Select(b => (b.X, b.Y, b.Gone))));
            Tap(h.Party.Guests[0]); h.Run(3f);
            Assert.AreEqual(4, h.Party.Hockey.Game.Score[0]);
            Tap(h.Party.Guests[0]); h.Run(3f);
            Assert.AreEqual(3, h.Party.Foosball.Game.Score[0]);
        }

        [Test]
        public void TwoAtItBothHaveToWantIt()
        {
            var h = new Hall();
            h.Come(0, 0); h.Come(1, 1, 2);
            h.Run(1f);
            Tap(h.Party.Guests[0]); h.Run(1f);
            Assert.IsTrue(h.Party.Axle.Rests && h.Party.Axle.Wants(0) && !h.Party.Axle.Wants(1));
            h.Run(Axle.Stands); // they've thought better of it
            Assert.IsFalse(h.Party.Axle.Wants(0));
            Tap(h.Party.Guests[1]); h.Run(0.5f); Assert.IsTrue(h.Party.Axle.Rests);
            Tap(h.Party.Guests[0]); h.Run(2f);
            Assert.AreEqual(Tabletop.Hockey, h.Party.Axle.Top);
            // Somebody who isn't at it has no say.
            h.Party.Guests[1].Set(Doing.Free);
            Tap(h.Party.Guests[1]); h.Run(1f);
            Assert.AreEqual(1, h.Party.Axle.Turns);
        }

        [Test]
        public void TheBotComesAlongAndPlaysEither()
        {
            var h = new Hall { Bots = true };
            h.Come(0, 0); h.Come(1, 1, 2);
            h.Run(1f);
            Tap(h.Party.Guests[0]); h.Run(2f);
            Assert.AreEqual(Tabletop.Hockey, h.Party.Axle.Top, "it doesn't mind");
            h.Run(12f);
            var hockey = h.Party.Hockey;
            Assert.IsFalse(hockey.Alone);
            for (int p = 0; p < 2; p++)
            {
                var g = h.Party.Guests[p];
                Assert.IsTrue(g.Steady, $"{p} at {g.At}");
                Assert.AreEqual(Floor.PoolX - TableHockey.Out(g.Cue) * HockeyTable.Ends, g.At.x, 0.05f);
            }
            for (int i = 0; i < 80 && hockey.Game.Winner < 0; i++) h.Run(4f, () => hockey.Game.Think(0, Frame60, 0.2));
            Assert.GreaterOrEqual(hockey.Game.Winner, 0);
            h.Run(HockeyTable.Again + 1f);
            Assert.AreEqual(-1, hockey.Game.Winner); Assert.Less(hockey.Game.Score[1], 3);
        }

        [Test]
        public void AloneThePuckComesBack()
        {
            var h = new Hall();
            h.Come(0, 1);
            Tap(h.Party.Guests[0]); h.Run(9f);
            var g = h.Party.Hockey.Game;
            Assert.IsTrue(h.Party.Hockey.Alone && !g.Gone && g.At.X > 0);
            g.At = new TableHockey.Disc { X = -0.5, Y = 0.1 };
            h.Run(2f);
            Assert.Greater(g.At.X, 0);
            for (int i = 0; i < 9; i++) { g.At = new TableHockey.Disc { X = -0.8, Vx = -3 }; h.Run(1.6f); }
            Assert.AreEqual(-1, g.Winner); Assert.Greater(g.Score[1], 7);
            h.Run(2f);
            Assert.Greater(g.At.X, 0);
        }

        [Test]
        public void ThereIsRoomToStandForEverybody()
        {
            foreach (int side in new[] { 0, 1 })
                foreach (float y in new[] { -0.49f, -0.2f, 0f, 0.2f, 0.49f })
                {
                    var h = new HockeyTable(1);
                    h.Game.Hands[side].Y = y;
                    var at = h.Stand(new Guest { Cue = side }, out float face);
                    Assert.IsFalse(Floor.Blocked(at, Floor.Body - 0.01f), $"{side} {y}: {at}");
                    Assert.IsTrue(Floor.Reaches(at));
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(face, side == 0 ? 270f : 90f)), 15f);
                }
            // From wherever they stand at the pool table they get out of its way, and then to either end.
            for (int i = 0; i < 16; i++)
            {
                var h = new Hall();
                h.Come(0, i % 2);
                h.Run(2f);
                h.Party.Pool.PutDown(); h.Party.Pool.Way = i * Mathf.PI / 8f;
                h.Run(5f);
                Tap(h.Party.Guests[0]);
                h.Run(1.2f, () => { if (h.Party.Axle.Now == Axle.Phase.Turn && h.Party.Axle.T > 0.2f) { var off = h.Party.Guests[0].At - new Vector2(Floor.PoolX, Floor.PoolZ); Assert.IsTrue(Mathf.Abs(off.x) > Floor.PoolHalf + 0.1f || Mathf.Abs(off.y) > 0.86f, $"in its way at {off}"); } });
                h.Run(7f);
                Assert.IsTrue(h.Party.Guests[0].Steady, $"from {i}: at {h.Party.Guests[0].At}");
            }
        }

        // ------------------------------------------------------------------ what you see of it

        static readonly float[] Aspects = { 4f / 3f, 16f / 10f, 16f / 9f, 21f / 9f };

        static Vector2 Seen(Vector3 at, Vector3 look, float fov, float aspect, Vector3 p)
        {
            Vector3 d = Quaternion.Inverse(Quaternion.LookRotation(look - at)) * (p - at);
            float tall = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            return d.z < 0.05f ? new Vector2(9f, 9f) : new Vector2(d.x / d.z / tall / aspect, d.y / d.z / tall);
        }

        static void InTheGarage(Vector3 at, string what) =>
            Assert.IsTrue(at.x > Floor.GarageLeft + 0.05f && at.x < Floor.GarageRight - 0.05f && at.z > Floor.GarageNear + 0.05f && at.z < Floor.GarageFar - 0.05f && at.y < Floor.GarageTall - 0.1f, $"{what}: {at}");

        [Test]
        public void FromTheirEndTheySeeAllOfTheIce()
        {
            foreach (float aspect in Aspects)
                for (int side = 0; side < 2; side++)
                {
                    Lookout.Hockey(side, aspect, out var at, out var look, out float fov);
                    InTheGarage(at, $"{side} {aspect}");
                    foreach (int x in new[] { -1, 1 })
                        foreach (int y in new[] { -1, 1 })
                        {
                            Vector2 p = Seen(at, look, fov, aspect, Pool.On(x * (float)TableHockey.Long, y * (float)TableHockey.Wide));
                            Assert.IsTrue(Mathf.Abs(p.x) < 0.98f && Mathf.Abs(p.y) < 0.98f, $"{side} {aspect}: corner {x} {y} at {p}");
                        }
                    // Their own goal is at the bottom, and pushing the stick to the right moves the mallet to the right.
                    int s = TableHockey.Out(side);
                    Assert.Less(Seen(at, look, fov, aspect, Pool.On(s, 0f)).y, Seen(at, look, fov, aspect, Pool.On(-s, 0f)).y);
                    Assert.Greater(Seen(at, look, fov, aspect, Pool.On(s * 0.5f, s * 0.2f)).x, 0.02f);
                }
        }

        [Test]
        public void WhileItTurnsAllOfItIsInThePicture()
        {
            foreach (float aspect in Aspects)
                for (int from = 0; from < 24; from++)
                {
                    float a = from * Mathf.PI / 12f;
                    var stands = new Vector2(Floor.PoolX + Mathf.Clamp(Mathf.Cos(a) * 3f, -1.5f, 1.5f), Floor.PoolZ + Mathf.Clamp(Mathf.Sin(a) * 3f, -0.95f, 0.95f));
                    Lookout.Flip(stands, aspect, out var at, out var look, out float fov);
                    InTheGarage(at, $"{stands} {aspect}");
                    foreach (int x in new[] { -1, 1 })
                        foreach (float y in new[] { 0.35f, 1.35f })
                        {
                            Vector2 p = Seen(at, look, fov, aspect, new Vector3(Floor.PoolX + x * 1.14f, y, Floor.PoolZ));
                            Assert.IsTrue(Mathf.Abs(p.x) < 1f && Mathf.Abs(p.y) < 1f, $"from {stands} {aspect}: {x} {y} at {p}");
                        }
                }
        }

        [Test]
        public void TheirHandIsOnTheMalletAndTheirFeetAreOnTheFloor()
        {
            float longest = 0f;
            for (int side = 0; side < 2; side++)
                foreach (float x in new[] { 1.0f, 0.75f, 0.5f, 0.25f, 0.06f })
                    foreach (float y in new[] { -0.48f, -0.2f, 0f, 0.2f, 0.48f })
                    {
                        var table = new HockeyTable(1);
                        int s = TableHockey.Out(side);
                        table.Game.Hands[side].X = s * x; table.Game.Hands[side].Y = y;
                        var g = new Guest { Cue = side };
                        g.Set(Doing.Pool);
                        g.At = table.Stand(g, out g.Turn);
                        Vector3 mallet = Pool.On(s * x, y);
                        var stance = new Stance { Plays = 1f, Cued = 0f, Mallet = Quaternion.Inverse(Quaternion.Euler(0f, g.Turn, 0f)) * (mallet - new Vector3(g.At.x, 0f, g.At.y)) };
                        stance.Take(g, 2f, 0f, Vector3.zero);
                        string what = $"{side} {x} {y}";
                        Vector3 off = stance.At[(int)Limb.HandR] - stance.Mallet;
                        Assert.IsTrue(off.y > 0.04f && off.magnitude < 0.20f, $"{what}: their hand is {off} from it");
                        Assert.Less(stance.At[(int)Limb.FootL].z, stance.Mallet.z, what);
                        Assert.That(stance.At[(int)Limb.FootL].y, Is.InRange(0f, 0.2f), what);
                        longest = Mathf.Max(longest, stance.LongR);
                    }
            TestContext.WriteLine($"their arm gets {longest:0.00} times as long");
            Assert.LessOrEqual(longest, 2.4f);
        }

        // ------------------------------------------------------------------ on the line

        static byte[] Told(Action<BinaryWriter> what) { var ms = new MemoryStream(); var w = new BinaryWriter(ms); what(w); w.Flush(); return ms.ToArray(); }

        [Test]
        public void BothMachinesSeeTheSameMatch([Values(0.03f, 0.08f, 0.15f)] float late)
        {
            // One on each of two machines, so far apart. Each moves their own mallet, and works out the puck while it's on their half.
            Party one = new Party(1), two = new Party(2);
            var both = new[] { one, two };
            foreach (var party in both) for (int i = 0; i < 2; i++) { var g = party.Guests[i]; g.At = Floor.PoolSide(i); g.Cue = i; g.Set(Doing.Pool); }
            var post = new[] { new Queue<(float, byte[], byte[])>(), new Queue<(float, byte[], byte[])>() };
            one.Guests[0].Flips = 1; one.Guests[1].Flips = 1; // both want it
            float next = 0f, off = 0f; int over = 0, was = -1, matches = 0, wins = 0; double jump = 0;
            var last = new Vector2[2];
            for (float t = 0f; t < 260f; t += Frame60)
            {
                for (int m = 0; m < 2; m++)
                {
                    var party = both[m];
                    while (post[m].Count > 0 && post[m].Peek().Item1 <= t)
                    {
                        var (_, puck, axle) = post[m].Dequeue();
                        if (axle != null) party.Axle.Read(new BinaryReader(new MemoryStream(axle)));
                        party.Hockey.Read(puck, 0, party, m == 0 ? 1 : -1, m);
                    }
                    party.Axle.Step(party, Frame60, m == 0);
                    var game = party.Hockey.Game;
                    if (HockeyTable.On(party)) game.Think(m, Frame60, 0.6);
                    party.Hockey.Step(party, Frame60, party.Hockey.Runner(party) == m, true);
                    party.Pool.Step(party, Frame60, party.Pool.Runner(party) == m);
                    // Nobody's own half ever has a puck in it that jumps.
                    var at = party.Hockey.Puck;
                    if (!game.Gone && party.Hockey.Since > 2f && last[m] != Vector2.zero && at.x * TableHockey.Out(m) > 0.1f) jump = Math.Max(jump, (at - last[m]).magnitude);
                    last[m] = game.Gone ? Vector2.zero : at;
                }
                if (t >= next)
                {
                    next += 1f / 30f;
                    post[1].Enqueue((t + late, Told(one.Hockey.Write), Told(one.Axle.Write)));
                    if (two.Hockey.Told) post[0].Enqueue((t + late, Told(two.Hockey.Write), null));
                }
                if (one.Hockey.Side != was) { was = one.Hockey.Side; over++; }
                if (one.Hockey.Game.Winner >= 0 && two.Hockey.Game.Winner >= 0) { Assert.AreEqual(one.Hockey.Game.Winner, two.Hockey.Game.Winner); wins++; if (wins == 1) matches++; } else if (one.Hockey.Game.Winner < 0) wins = 0;
                if (one.Hockey.Since > 0.5f && two.Hockey.Since > 0.5f && one.Hockey.Count == two.Hockey.Count) Assert.IsTrue(one.Hockey.Game.Score.SequenceEqual(two.Hockey.Game.Score), "the same score");
                if (one.Hockey.Count == two.Hockey.Count && !one.Hockey.Game.Gone && !two.Hockey.Game.Gone) off = Mathf.Max(off, (one.Hockey.Puck - two.Hockey.Puck).magnitude);
            }
            TestContext.WriteLine($"{matches} matches, handed over {over} times, at most {off:0.00} m apart, longest step on the own half {jump:0.000} m");
            Assert.AreEqual(Tabletop.Hockey, two.Axle.Top); Assert.AreEqual(one.Axle.Turns, two.Axle.Turns);
            Assert.Greater(over, 40); Assert.Greater(matches, 0);
            Assert.Less(jump, 4.4 / 60 + 0.11, "it doesn't jump about on their own half");
        }

        [Test]
        public void NonsenseIsNotTakenIn()
        {
            var party = new Party(1);
            for (int i = 0; i < 2; i++) { party.Guests[i].At = Floor.PoolSide(i); party.Guests[i].Cue = i; party.Guests[i].Set(Doing.Pool); }
            var good = Told(new HockeyTable(2).Write);
            Assert.AreEqual(HockeyTable.Size, good.Length); Assert.AreEqual(Axle.Size, Told(new Axle().Write).Length);
            for (int cut = 0; cut < good.Length; cut++) Assert.IsFalse(party.Hockey.Read(good.Take(cut).ToArray(), 0, party, 1, 0));
            var dice = new System.Random(4);
            party.Axle.Turns = 1;
            for (int i = 0; i < 4000; i++)
            {
                var bad = new byte[HockeyTable.Size]; dice.NextBytes(bad);
                party.Hockey.Read(bad, 0, party, 1, 0);
                if (i % 3 == 0) { var turn = new byte[Axle.Size]; dice.NextBytes(turn); party.Axle.Read(new BinaryReader(new MemoryStream(turn))); }
                party.Axle.Step(party, Frame60, i % 2 == 0); party.Axle.Noises.Clear();
                party.Hockey.Step(party, Frame60, true, true);
                var g = party.Hockey.Game;
                Assert.IsFalse(double.IsNaN(g.At.X) || double.IsNaN(g.At.Y));
                Assert.IsTrue(Math.Abs(g.At.X) < 1.3 && Math.Abs(g.At.Y) < 0.8, $"{g.At.X} {g.At.Y}");
                Assert.That(g.Winner, Is.InRange(-1, 1)); Assert.That(party.Hockey.Side, Is.InRange(0, 1));
            }
        }
    }
}
