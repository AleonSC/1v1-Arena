using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    public class PoolTests
    {
        const float Frame60 = 1f / 60f, R = Pool.Ball;

        /// <summary>A table with only those on it besides the cue ball, in the middle of a game.</summary>
        static Pool Only(params int[] keep)
        {
            var p = new Pool(1);
            for (int n = 1; n < Pool.Balls; n++) if (!keep.Contains(n)) p.At[n].Gone = true;
            p.Opening = p.Hand = false;
            return p;
        }

        static void Put(Pool p, int n, double x, double y) => p.At[n] = new Pool.Body { X = x, Y = y };

        static float Go(Pool p)
        {
            float t = 0f;
            for (; p.Moving; t += 0.05f) { p.Run(0.05); Assert.Less(t, 40f, "it never stops"); }
            return t;
        }

        [Test]
        public void ABallSlidesUntilItRolls()
        {
            var p = Only();
            Put(p, 0, -0.6, 0);
            p.Strike(0f, 0.3f);
            double was = p.At[0].Vx;
            for (int i = 0; i < 50; i++) p.Run(0.01);
            Assert.AreEqual(p.At[0].Vx, p.At[0].Wy * R, 1e-6, "it rolls by now");
            Assert.AreEqual(5.0 / 7, p.At[0].Vx / was, 0.06, "sliding turns into rolling at 5/7 of the speed");
        }

        [Test]
        public void WhereTheTipMeetsTheBallMatters()
        {
            double End(float up)
            {
                var p = Only(1);
                Put(p, 0, -0.3, 0); Put(p, 1, 0, 0);
                p.Strike(0f, 0.35f, 0f, up);
                Go(p);
                return p.At[0].Gone ? 9 : p.At[0].X;
            }
            Assert.Less(End(-1f), -0.36, "low, and it comes back"); Assert.Greater(End(1f), 0.04, "high, and it follows");
            double Off(float right)
            {
                var p = Only();
                Put(p, 0, 0, 0);
                p.Strike(-Mathf.PI / 2f + 0.35f, 0.4f, right);
                while (p.At[0].Vy <= 0) p.Run(0.005);
                return p.At[0].Vx;
            }
            Assert.Greater(Math.Abs(Off(1f) - Off(-1f)), 0.3, "on the side, and it leaves the cushion another way");
        }

        [Test]
        public void TheRules()
        {
            // Into the corner: that's what they have now, and they go on.
            var p = Only(1, 9);
            Put(p, 0, 0.5, 0.1); Put(p, 1, 0.8, 0.32); Put(p, 9, -0.9, 0);
            var q = Pool.Holes[2];
            double d = Math.Sqrt((q.X - 0.8) * (q.X - 0.8) + (q.Y - 0.32) * (q.Y - 0.32)), gx = 0.8 - (q.X - 0.8) / d * 2 * R, gy = 0.32 - (q.Y - 0.32) / d * 2 * R;
            float way = (float)Math.Atan2(gy - 0.1, gx - 0.5);
            Assert.AreEqual(1, p.Ahead(way).Hit);
            p.Strike(way, 0.3f);
            Go(p);
            Assert.IsTrue(p.At[1].Gone); Assert.AreEqual(0, p.Group[0]); Assert.AreEqual(1, p.Group[1]); Assert.AreEqual(0, p.Turn); Assert.AreEqual(Pool.Word.Solids, p.Said); Assert.IsTrue(p.Again);

            p = Only(1, 9); p.Group[1] = 1; p.Group[0] = 0;
            Put(p, 0, 0, 0); Put(p, 9, 0.3, 0); Put(p, 1, -0.5, 0.3);
            Assert.IsFalse(p.Legal(9)); Assert.IsTrue(p.Legal(1));
            p.Strike(0f, 0.3f);
            Go(p);
            Assert.IsTrue(p.Foul && p.Hand && p.Turn == 1 && p.Said == Pool.Word.WrongBall);

            // The eight: last, or it's lost.
            foreach (bool early in new[] { false, true })
            {
                p = early ? Only(1, 8, 9) : Only(8, 9); p.Group[1] = 1; p.Group[0] = 0;
                Put(p, 8, 0, 0.3); Put(p, 0, 0, 0.16); Put(p, 9, -0.9, 0);
                if (early) Put(p, 1, 0.5, 0);
                p.Strike(Mathf.PI / 2f, 0.3f, 0f, -0.45f);
                Go(p);
                Assert.AreEqual(early ? 1 : 0, p.Winner); Assert.AreEqual(early ? Pool.Word.EightEarly : Pool.Word.EightDown, p.Said);
            }

            // Nothing hit, and the cue ball gone.
            p = Only(1, 9);
            Put(p, 0, 0, 0); Put(p, 1, 0.5, 0.3); Put(p, 9, -0.5, 0.3);
            p.Strike(-Mathf.PI / 2f, 0.4f, 0f, -0.3f);
            Go(p);
            Assert.AreEqual(Pool.Word.CueIn, p.Said); Assert.IsTrue(p.Hand); Assert.IsFalse(p.At[0].Gone, "it's back on the table");
            Assert.IsFalse(p.Place(0.5f, 0.3f), "there's one already"); Assert.IsTrue(p.Place(0.4f, -0.2f));
        }

        [Test]
        public void TheRackIsPutUpProperly([NUnit.Framework.Range(1, 12)] int seed)
        {
            var p = new Pool(seed);
            Assert.AreEqual(Pool.Foot + 2 * R * 1.742, p.At[Pool.Eight].X, 1e-6, "the eight in the middle");
            for (int a = 0; a < Pool.Balls; a++) for (int b = 0; b < a; b++) Assert.Greater(Math.Sqrt(Math.Pow(p.At[a].X - p.At[b].X, 2) + Math.Pow(p.At[a].Y - p.At[b].Y, 2)), 2 * R - 1e-4, $"{a} is in {b}");
            var back = Enumerable.Range(1, 15).OrderByDescending(n => p.At[n].X).Take(5).OrderBy(n => p.At[n].Y).ToArray();
            Assert.AreNotEqual(Pool.Kind(back[0]), Pool.Kind(back[4]), "one of each in the corners");
            Assert.IsFalse(p.Place(0.3f, 0f) && p.At[0].X > Pool.Head + 1e-3, "it's broken from behind the line");
        }

        [Test]
        public void ABotPlaysWholeGames([Values(0, 1, 2, 3)] int part)
        {
            int shots = 0, fouls = 0, scored = 0;
            for (int seed = part * 5; seed < part * 5 + 5; seed++)
            {
                var p = new Pool(seed + 1) { Turn = seed % 2 };
                int n = 0;
                while (p.Winner < 0)
                {
                    var mind = new Pool.Thinker(p, 0.5f);
                    int frames = 0;
                    while (!mind.Step()) Assert.Less(++frames, 80);
                    if (p.Hand) Assert.IsTrue(p.Place(mind.Best.X, mind.Best.Y));
                    int was = p.At.Count(b => b.Gone);
                    p.Strike(mind.Best.Way, mind.Best.Power, 0f, mind.Best.Up);
                    Go(p);
                    foreach (var b in p.At) Assert.IsTrue(b.Gone || Math.Abs(b.X) < Pool.HalfLong + 0.04 && Math.Abs(b.Y) < Pool.HalfWide + 0.04, $"one lies outside, at {b.X} {b.Y}");
                    shots++; n++; if (p.Foul) fouls++; if (p.At.Count(b => b.Gone) > was) scored++;
                    Assert.Less(n, 200, "it never ends");
                }
            }
            Assert.Less(fouls, shots * 0.35f); Assert.Greater(scored, shots * 0.25f);
        }

        // ------------------------------------------------------------------ in the garage

        /// <summary>A room with a player and a bot in it, who plays pool.</summary>
        sealed class Hall
        {
            public readonly Party Party = new Party(3);
            public readonly PoolBot Bot = new PoolBot();
            public void Run(float seconds, bool bot = true, Action each = null)
            {
                for (float t = 0f; t < seconds; t += Frame60)
                {
                    foreach (var g in Party.Guests) if (g.Here) g.Step(Frame60, Vector2.zero, Party);
                    if (bot && Party.Guests[1].Here) Party.Lead(Party.Guests[1]);
                    if (bot && Party.Pool.May(Party, 1)) Bot.Step(Party.Pool, Party.Guests[1].Steady, 0.6f, Frame60);
                    Party.Pool.Step(Party, Frame60, true);
                    each?.Invoke();
                }
            }
        }

        static void Free(Guest g, Vector2 at) { g.At = Floor.Clear(at); g.Set(Doing.Free); }

        [Test]
        public void TheGarageIsWalkedIntoThroughItsDoor()
        {
            var inside = new[] { new Vector2(-5.8f, -2.1f), new Vector2(-6.2f, 1.0f), new Vector2(-7.85f, 2.3f), new Vector2(-9.32f, 0.3f), new Vector2(-8.6f, -2.1f), Floor.PoolSide(0), Floor.PoolSide(1), Floor.PoolSide(2), Floor.PoolSide(3) };
            foreach (var at in inside) Assert.IsTrue(Floor.InGarage(at) && !Floor.InKitchen(at) && !Floor.Blocked(at) && Floor.Reaches(at), at.ToString());
            foreach (var from in KitchenTests.Everywhere)
                foreach (var to in inside) { Assert.IsTrue(DenTests.Walks(from, to), $"in from {from} to {to}"); Assert.IsTrue(DenTests.Walks(to, from), $"out from {to} to {from}"); }
            foreach (var from in inside)
                for (int seat = 0; seat < Floor.Seats.Length; seat++)
                {
                    var p = new Party();
                    var g = p.Guests[0];
                    Free(g, from); g.Go(Use.Seat, seat);
                    for (float t = 0f; t < 16f && g.Now == Doing.Walking; t += Frame60) g.Step(Frame60, Vector2.zero, p);
                    Assert.AreEqual(Doing.Sitting, g.Now, $"from {from} to seat {seat} they got to {g.At}");
                }
            // Nobody walks through the wall, or into anything.
            for (int i = 0; i < 24; i++)
                foreach (var from in inside)
                {
                    float a = i * Mathf.PI / 12f;
                    var at = from;
                    for (int k = 0; k < 400; k++)
                    {
                        var was = at;
                        at = Floor.Clear(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.03f);
                        Assert.Less((at - was).magnitude, 0.2f, $"a jump from {was} to {at}");
                        if (at.x > Floor.GarageRight - 0.05f && at.x < Floor.KitchenLeft + 0.05f) Assert.Less(Mathf.Abs(at.y - Floor.GarageWay), 0.3f, $"through the wall at {at}");
                    }
                }
        }

        [Test]
        public void OnTheStickAloneYouGetThroughTheDoor()
        {
            foreach (bool inside in new[] { false, true })
                for (float z = Floor.GarageWayNear + 0.1f; z < Floor.GarageWayFar - 0.05f; z += 0.1f)
                {
                    var p = new Party();
                    var g = p.Guests[0];
                    Free(g, new Vector2(inside ? -5.9f : -4.6f, z));
                    for (float t = 0f; t < 1.6f; t += Frame60) g.Step(Frame60, new Vector2(inside ? 1f : -1f, 0f), p);
                    Assert.AreEqual(!inside, Floor.InGarage(g.At), $"at {z} they got to {g.At}");
                }
        }

        [Test]
        public void WhatIsSeenThroughTheDoor()
        {
            Vector3 table = Pool.On(0, 0, 0.1f);
            Assert.IsTrue(Floor.Sees(new Vector3(-4.5f, 1.2f, -2.05f), new Vector3(-6.6f, 1f, -1.5f)));
            Assert.IsFalse(Floor.Sees(new Vector3(-4.5f, 1.2f, 0.5f), table), "through the wall"); Assert.IsFalse(Floor.Sees(table, new Vector3(-4.5f, 1.2f, 0.5f)));
            Assert.IsTrue(Floor.Sees(table, new Vector3(-9.9f, 0.5f, -1.05f)));
            Assert.IsFalse(Floor.Sees(table, new Vector3(-6f, 1f, -4f)), "nor into the bedroom");
        }

        [Test]
        public void YouWalkUpToItAndCallABotOver()
        {
            var h = new Hall();
            Guest a = h.Party.Guests[0], b = h.Party.Guests[1];
            Free(a, new Vector2(-4.2f, -1.9f));
            a.Go(Use.Pool);
            h.Run(6f);
            Assert.AreEqual(Doing.Pool, a.Now); Assert.IsTrue(a.Steady, $"behind the cue ball, not at {a.At}");
            Assert.IsTrue(h.Party.Pool.Alone && !h.Party.Pool.Idle && h.Party.Pool.Placing && h.Party.Pool.May(h.Party, 0));
            Free(b, Floor.Mat);
            h.Run(14f);
            Assert.AreEqual(Doing.Pool, b.Now); Assert.AreEqual(1 - a.Cue, b.Cue); Assert.IsFalse(h.Party.Pool.Alone);
            Assert.AreEqual(0, PoolTable.At(h.Party, a.Cue));
            // Nobody else gets one, but they can watch.
            var c = h.Party.Guests[2];
            Free(c, new Vector2(Floor.PoolX, Floor.PoolZ - 1f));
            Assert.AreNotEqual(Use.Pool, c.Near(h.Party, out _));
            c.Go(Use.Pool);
            h.Run(3f);
            Assert.AreEqual(Doing.Free, c.Now);
            // The bot leaves with them.
            Free(a, new Vector2(-6f, 1f));
            h.Run(3f);
            Assert.AreNotEqual(Doing.Pool, b.Now); Assert.IsTrue(h.Party.Pool.Idle);
        }

        [Test]
        public void TheBotPlaysAWholeGameOnFoot()
        {
            // Both sides of it, since there's nobody else: whoever sits in the garage can watch.
            var h = new Hall();
            Guest a = h.Party.Guests[0], b = h.Party.Guests[1];
            a.Resume(Array.FindIndex(Floor.Seats, s => Floor.InGarage(s.At)));
            Free(b, new Vector2(-6f, 1f));
            int most = 0;
            bool won = false;
            h.Run(500f, true, () =>
            {
                if (won) return;
                most = Mathf.Max(most, h.Party.Pool.Count); won |= h.Party.Pool.Game.Winner >= 0;
                if (b.Now == Doing.Pool) Assert.IsFalse(Floor.Blocked(b.At, 0.12f), $"in something at {b.At}");
            });
            Assert.AreEqual(Doing.Pool, b.Now); Assert.IsTrue(won, $"nobody has won after {most} shots and turns");
            Assert.Greater(h.Party.Pool.Count, most, "and then there's another game");
        }

        [Test]
        public void WhereverTheCueBallLiesThereIsAPlaceToStand()
        {
            var party = new Party(1);
            var g = party.Guests[0];
            Free(g, Floor.PoolSide(0)); g.Set(Doing.Pool);
            var t = party.Pool;
            t.Step(party, Frame60, true);
            for (float x = -0.95f; x <= 0.96f; x += 0.19f)
                for (float y = -0.46f; y <= 0.47f; y += 0.115f)
                    for (int k = 0; k < 24; k++)
                    {
                        t.Game.At[0].X = x; t.Game.At[0].Y = y; t.Way = k * Mathf.PI / 12f;
                        Vector2 at = t.Stand(party, g, out float face);
                        Assert.IsFalse(Floor.Blocked(at, 0.12f), $"ball {x} {y} way {k}: in something at {at}");
                        Assert.IsTrue(Floor.InGarage(at));
                        t.Cue(out Vector3 tip, out Vector3 way);
                        Assert.Less((tip - t.Ball(0)).magnitude, 0.06f); Assert.Greater(tip.y, Pool.High);
                        Vector3 butt = tip - way * PoolTable.CueLong;
                        // Over the rail, all the way back.
                        for (float s = 0f; s < PoolTable.CueLong; s += 0.02f)
                        {
                            Vector3 p = tip - way * s;
                            Vector2 off = Pool.Off(p);
                            if (Mathf.Abs(off.x) > Pool.HalfLong && Mathf.Abs(off.x) < Floor.PoolHalf || Mathf.Abs(off.y) > Pool.HalfWide && Mathf.Abs(off.y) < Floor.PoolDeep) if (Mathf.Abs(off.x) < Floor.PoolHalf && Mathf.Abs(off.y) < Floor.PoolDeep) Assert.Greater(p.y, Pool.High + 0.035f, $"ball {x} {y} way {k}: the cue goes through the rail");
                        }
                    }
        }

        // ------------------------------------------------------------------ on the line

        static byte[] Told(PoolTable t) { var s = new MemoryStream(); t.Write(new BinaryWriter(s)); return s.ToArray(); }

        [Test]
        public void BothMachinesSeeTheSameGame()
        {
            // One and two on two machines, eighty milliseconds apart. Each works out their own turns.
            Party one = new Party(1), two = new Party(2);
            foreach (var party in new[] { one, two }) for (int i = 0; i < 2; i++) { Free(party.Guests[i], Floor.PoolSide(i)); party.Guests[i].Cue = i; party.Guests[i].Set(Doing.Pool); }
            var minds = new[] { new PoolBot(), new PoolBot() };
            var post = new[] { new Queue<(float, byte[])>(), new Queue<(float, byte[])>() };
            int turns = 0, longest = 0;
            float next = 0f, apart = 0f;
            var ran = new HashSet<int>();
            for (float t = 0f; t < 240f && one.Pool.Game.Winner < 0; t += Frame60)
            {
                for (int m = 0; m < 2; m++)
                {
                    var party = m == 0 ? one : two;
                    while (post[m].Count > 0 && post[m].Peek().Item1 <= t) { var b = post[m].Dequeue().Item2; party.Pool.Read(b, 0, b.Length, party, m == 0 ? 1 : -1, m); }
                    bool runs = party.Pool.Runner(party) == m;
                    if (runs) ran.Add(m);
                    if (runs && party.Pool.May(party, m)) minds[m].Step(party.Pool, true, 0.7f, Frame60);
                    party.Pool.Step(party, Frame60, runs);
                    turns = Mathf.Max(turns, party.Pool.Count);
                }
                if (t >= next)
                {
                    next += 1f / 30f;
                    byte[] a = Told(one.Pool), b = Told(two.Pool);
                    longest = Mathf.Max(longest, Mathf.Max(a.Length, b.Length));
                    post[1].Enqueue((t + 0.08f, a)); if (two.Pool.Told) post[0].Enqueue((t + 0.08f, b));
                }
                if (!one.Pool.Game.Moving && !two.Pool.Game.Moving && one.Pool.Rest > 0.6f && two.Pool.Rest > 0.6f && one.Pool.Count == two.Pool.Count)
                    for (int n = 0; n < Pool.Balls; n++)
                    {
                        Assert.AreEqual(one.Pool.Game.At[n].Gone, two.Pool.Game.At[n].Gone);
                        if (!one.Pool.Game.At[n].Gone && (n > 0 || !one.Pool.Game.Hand)) apart = Mathf.Max(apart, (one.Pool.Ball(n) - two.Pool.Ball(n)).magnitude);
                    }
            }
            Assert.Greater(turns, 20); Assert.AreEqual(2, ran.Count, "both had their turns");
            Assert.Less(apart, 0.002f, "the balls lie in the same places");
            Assert.LessOrEqual(longest, PoolTable.Most);
            Assert.AreEqual(one.Pool.Game.Turn, two.Pool.Game.Turn);
        }

        [Test]
        public void NonsenseIsNotTakenIn()
        {
            var party = new Party(1);
            Free(party.Guests[1], Floor.PoolSide(0)); party.Guests[1].Set(Doing.Pool);
            var other = new PoolTable(2);
            other.Game.Strike(0f, 1f);
            other.Count = 5;
            var good = Told(other);
            Assert.AreEqual(PoolTable.Most, new PoolTable(1).Game.At.Length * 14 + 18);
            for (int cut = 0; cut < good.Length; cut++) Assert.IsFalse(party.Pool.Read(good.Take(cut).ToArray(), 0, cut, party, 1, 0));
            var dice = new System.Random(4);
            for (int i = 0; i < 2000; i++)
            {
                var bad = (byte[])good.Clone();
                for (int k = 0; k < 6; k++) bad[dice.Next(bad.Length)] = (byte)dice.Next(256);
                party.Pool.Read(bad, 0, bad.Length, party, 1, 0);
                party.Pool.Step(party, Frame60, true);
                foreach (var b in party.Pool.Game.At) Assert.IsFalse(double.IsNaN(b.X) || double.IsNaN(b.Y));
            }
            // What's older than what we have is no news.
            var fresh = new Party(1); fresh.Guests[1].Now = Doing.Pool;
            Assert.IsTrue(fresh.Pool.Read(good, 0, good.Length, fresh, 1, 0));
            other.Count = 4;
            var old = Told(other);
            Assert.IsFalse(fresh.Pool.Read(old, 0, old.Length, fresh, 1, 0));
        }

        // ------------------------------------------------------------------ what's seen of it

        /// <summary>Somebody about to shoot from there.</summary>
        static (Party, PoolTable, Guest) Aiming(float x, float y, float way)
        {
            var p = new Party();
            var g = p.Guests[0];
            g.Arrive(); g.Set(Doing.Pool); g.Cue = 0; g.At = new Vector2(Floor.PoolX, Floor.PoolZ - 1.2f);
            p.Pool.Step(p, 0.01f, true);
            for (int n = 1; n < Pool.Balls; n++) p.Pool.Game.At[n].Gone = true;
            p.Pool.Game.At[0].X = x; p.Pool.Game.At[0].Y = y;
            p.Pool.Placing = false; p.Pool.Way = way;
            g.At = p.Pool.Stand(p, g, out g.Turn);
            return (p, p.Pool, g);
        }

        [Test]
        public void TheCameraBehindTheCueStaysInTheGarage()
        {
            foreach (float aspect in new[] { 4f / 3f, 16f / 9f, 21f / 9f })
                foreach (float x in new[] { -0.95f, 0f, 0.95f })
                    foreach (float y in new[] { -0.46f, 0f, 0.46f })
                        for (int d = 0; d < 360; d += 15)
                            foreach (float tilt in new[] { Lookout.Flattest, 0.32f, Lookout.Highest })
                            {
                                var (_, table, _) = Aiming(x, y, d * Mathf.Deg2Rad);
                                Lookout.Cue(table, tilt, aspect, out var at, out var look, out float fov);
                                string what = $"ball at {x}, {y}, {d} degrees, {tilt} up";
                                Assert.IsTrue(at.x > Floor.GarageLeft + 0.05f && at.x < Floor.GarageRight - 0.05f && at.z > Floor.GarageNear + 0.05f && at.z < Floor.GarageFar - 0.05f && at.y < Floor.GarageTall - 0.1f, $"{what}: {at}");
                                Assert.Greater(at.y, Pool.High + 0.12f, what);
                                // The ball is in the picture, and the way it goes is up on it.
                                Vector3 to = table.Ball(0) - at;
                                Assert.Less(Vector3.Angle(to, look - at), fov * 0.5f, what);
                            }
        }

        [Test]
        public void FromAboveTheWholeTableIsInThePicture()
        {
            var table = new PoolTable(1);
            foreach (float aspect in new[] { 4f / 3f, 16f / 9f, 21f / 9f })
            {
                Lookout.Above(table, aspect, out var at, out var look, out float fov);
                Assert.Less(at.y, Floor.GarageTall - 0.08f);
                Quaternion turn = Quaternion.Inverse(Quaternion.LookRotation(look - at));
                float tall = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
                foreach (var hole in Pool.Holes)
                {
                    Vector3 p = turn * (Pool.On(hole.X, hole.Y) - at);
                    Assert.Less(Mathf.Abs(p.y / p.z), tall, $"{aspect}: {hole.X}, {hole.Y}");
                    Assert.Less(Mathf.Abs(p.x / p.z), tall * aspect, $"{aspect}: {hole.X}, {hole.Y}");
                }
            }
        }

        [Test]
        public void TheyHoldTheCueThatTheyShootWith()
        {
            int all = 0, longer = 0; string worst = "", bad = "";
            foreach (float x in new[] { -0.9f, -0.3f, 0.5f })
                foreach (float y in new[] { -0.4f, 0f, 0.1f })
                    for (int d = 0; d < 360; d += 20)
                    {
                        var (_, table, g) = Aiming(x, y, d * Mathf.Deg2Rad);
                        table.Cue(out var tip, out var way);
                        var back = Quaternion.Inverse(Quaternion.Euler(0f, g.Turn, 0f));
                        var s = new Stance { Aims = 1f, CueTip = back * (tip - new Vector3(g.At.x, 0f, g.At.y)), CueWay = back * way };
                        s.Take(g, 2f, 0.6f, table.Ball(0));
                        string what = $"ball at {x}, {y}, {d} degrees";
                        Near(s.CueTip, s.HeldTip, what); Near(s.CueWay, s.HeldWay, what);
                        foreach (var hand in new[] { Limb.HandL, Limb.HandR })
                        {
                            Vector3 off = s.At[(int)hand] - s.HeldTip;
                            float along = Vector3.Dot(off, -s.HeldWay);
                            Assert.IsTrue(along > 0f && along < PoolTable.CueLong, $"{what}: {hand} is {along} down the cue");
                            if ((off + s.HeldWay * along).magnitude > 0.13f) bad += $"{what} {hand} {(off + s.HeldWay * along).magnitude}; ";
                        }
                        all++; if (Mathf.Max(s.LongL, s.LongR) > 1.5f) { longer++; worst += what + "; "; }
                    }
            Assert.AreEqual("", bad);
            Assert.Less(longer, all / 8, $"their arms get long: {worst}");

            void Near(Vector3 a, Vector3 b, string what) => Assert.Less((a - b).magnitude, 0.002f, what);
        }
    }
}
