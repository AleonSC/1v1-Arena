using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>The foosball on the table in the garage that flips over.</summary>
    public class FoosballTests
    {
        const float Frame60 = 1f / 60f;

        static List<TableFoosball.Heard> Go(TableFoosball g, float seconds, Action each = null)
        {
            var heard = new List<TableFoosball.Heard>();
            for (float t = 0f; t < seconds; t += Frame60) { each?.Invoke(); g.Run(Frame60, heard); }
            return heard;
        }

        static TableFoosball With(double x, double y, double vx = 0, double vy = 0) { var g = new TableFoosball(3); g.At = new TableFoosball.Disc { X = x, Y = y, Vx = vx, Vy = vy }; return g; }

        static (int won, float time, double idle) Matches(double left, double right, int many, int from)
        {
            int won = 0; float time = 0f; double idle = 0;
            for (int n = from; n < from + many; n++)
            {
                var g = new TableFoosball(n + 1);
                g.Start(n % 2);
                double still = 0; float t = 0f;
                for (; g.Winner < 0; t += Frame60)
                {
                    g.Think(0, Frame60, left); g.Think(1, Frame60, right);
                    g.Run(Frame60, null);
                    Assert.IsTrue(g.Gone || Math.Abs(g.At.X) < TableFoosball.Long + 0.05 && Math.Abs(g.At.Y) < TableFoosball.Wide, $"it lies outside: {g.At.X} {g.At.Y}");
                    still = g.Held < 0 && g.At.Vx * g.At.Vx + g.At.Vy * g.At.Vy < 0.0016 ? still + Frame60 : 0;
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
            Assert.Less(even.idle, 6.0, "the ball never just lies there");
            Assert.That(even.time, Is.InRange(35f, 240f));
        }

        [TestCase(0.5, 0.9), TestCase(0.1, 0.9)]
        public void ABetterOneWinsMore(double worse, double better)
        {
            var m = Matches(worse, better, 40, 0);
            TestContext.WriteLine($"{worse} against {better}: {m}");
            Assert.Greater(m.won, 23);
        }

        // ------------------------------------------------------------------ the ball and the men

        [Test]
        public void ItBouncesAndItGoesIn()
        {
            var g = With(-0.23, 0.40, 0, 1.5);
            Go(g, 0.1f);
            Assert.Less(g.At.Vy, -0.8, "it comes back off the side");

            // From behind the last man.
            g = With(0.86, 0, 2, 0);
            Assert.AreEqual(1, Go(g, 0.3f).Count(h => h.What == TableFoosball.Noise.Goal));
            Assert.AreEqual(1, g.Score[0]); Assert.AreEqual(0, g.Score[1]); Assert.AreEqual(0, g.By);
            Go(g, 1.3f);
            Assert.IsTrue(!g.Gone && g.At.X > 0, "and the one who let it in gets the ball");

            g = With(0.86, 0.2, 2, 0);
            Go(g, 0.1f);
            Assert.IsTrue(g.At.Vx < 0 && g.Score[0] == 0, "beside the goal it comes back");
            g = With(-0.86, 0, -2, 0);
            Go(g, 0.3f);
            Assert.AreEqual(1, g.Score[1], "either end counts");
        }

        [Test]
        public void TheLongerTheyDrawBackTheHarderTheyKick([Values(0, 1)] int side)
        {
            double was = 0;
            foreach (float held in new[] { 0.02f, 0.25f, 0.6f })
            {
                var g = new TableFoosball(2);
                g.Serve(side);
                g.Hold(side, true, false); Go(g, held); g.Hold(side, false, false);
                double most = 0;
                Go(g, 0.12f, () => most = Math.Max(most, g.At.Vx * -TableFoosball.Out(side)));
                TestContext.WriteLine($"held for {held}: {most:0.0} m/s");
                Assert.Greater(most, was + 0.5);
                was = most;
            }
            Assert.That(was, Is.InRange(3.8, TableFoosball.Fast));
        }

        [Test]
        public void OnEveryRodAManGoesWhereTheyPointIfHeCan()
        {
            var g = new TableFoosball(1);
            for (int side = 0; side < 2; side++)
                for (double y = -0.43; y < 0.44; y += 0.02)
                {
                    g.Aim(side, y); Go(g, 0.9f);
                    for (int r = 0; r < TableFoosball.Rods; r++)
                    {
                        double near = Enumerable.Range(0, TableFoosball.Men[r]).Min(m => Math.Abs(g.Man(side, r, m) - y));
                        if (r > 0) Assert.Less(near, 0.013, $"{side}, rod {r}, {y}"); else Assert.Less(near, Math.Max(0, Math.Abs(y) - TableFoosball.Slides[0]) + 0.013);
                        for (int m = 0; m < TableFoosball.Men[r]; m++) Assert.Less(Math.Abs(g.Man(side, r, m)), TableFoosball.Wide - 0.018, "nobody is in the wall");
                    }
                }
        }

        [Test]
        public void UnderAFootItGoesAlongAndThenItIsKicked()
        {
            var g = new TableFoosball(1);
            g.Hold(0, false, true);
            Go(g, 0.2f);
            Assert.AreEqual(0, g.Held);
            g.Aim(0, 0.09); Go(g, 0.6f);
            Assert.AreEqual(0.09, g.At.Y, 0.01);
            g.Hold(0, true, true); Go(g, 0.4f); Assert.AreEqual(0, g.Held, "while they draw back it stays");
            g.Hold(0, false, true); Go(g, 0.05f);
            Assert.AreEqual(-1, g.Held); Assert.Greater(g.At.Vx, 2.5);

            g = new TableFoosball(1);
            g.Hold(0, false, true); Go(g, (float)TableFoosball.Holds + 0.3f);
            Assert.AreEqual(-1, g.Held, "not for ever"); Assert.IsTrue(g.Teams[0].Spent);

            // Too fast for that.
            g = With(-0.05, 0, -4, 0); g.Hold(0, false, true);
            Go(g, 0.04f);
            Assert.AreEqual(-1, g.Held);
        }

        [Test]
        public void TheirOwnMenLetTheirShotsThrough()
        {
            // The one in the middle of the five is right behind the one in the middle of the three.
            var g = new TableFoosball(1);
            for (int r = 0; r < 4; r++) g.Teams[1].Rods[r].Goal = g.Teams[1].Rods[r].Slide = r == 0 ? 0.16 : r == 1 ? 0.10 : 0.085;
            g.Serve(0); g.Hold(0, true, false); Go(g, 0.6f); g.Hold(0, false, false);
            Go(g, 0.6f);
            Assert.AreEqual(1, g.Score[0]);
        }

        [Test]
        public void NobodyRattlesItBetweenTwoMen()
        {
            // Right between two men of a rod that goes to and fro as fast as it can.
            for (int side = 0; side < 2; side++) for (int r = 1; r < 4; r++) for (int m = 0; m + 1 < TableFoosball.Men[r]; m++)
            {
                var g = With(TableFoosball.RodX(side, r), (TableFoosball.ManY(r, m) + TableFoosball.ManY(r, m + 1)) / 2);
                double most = 0; float t = 0f;
                Go(g, 4f, () => { t += Frame60; g.Slide(side, Mathf.Sin(t * 14f)); if (Math.Abs(g.At.X - TableFoosball.RodX(side, r)) < 0.02) most = t; });
                Assert.Less(most, 2.5, $"{side}, rod {r}, man {m}");
            }
        }

        [Test]
        public void ItNeverLiesWhereNobodyGetsToIt()
        {
            for (double x = -0.9; x < 0.91; x += 0.03)
                for (double y = -0.43; y < 0.44; y += 0.043)
                {
                    var g = With(x, y);
                    foreach (var t in g.Teams) for (int r = 0; r < 4; r++) t.Rods[r].Slide = t.Rods[r].Goal = 0;
                    Go(g, 6f);
                    if (g.Gone || g.Score[0] + g.Score[1] > 0) continue;
                    bool can = false;
                    for (int side = 0; side < 2; side++) for (int r = 0; r < 4; r++) for (int m = 0; m < TableFoosball.Men[r]; m++)
                        can |= Math.Abs(g.At.X - TableFoosball.RodX(side, r)) < 0.105 && Math.Abs(g.At.Y - TableFoosball.ManY(r, m)) < TableFoosball.Slides[r] + 0.03;
                    Assert.IsTrue(can, $"from {x:0.00} {y:0.00} to {g.At.X:0.000} {g.At.Y:0.000}");
                }
        }

        // ------------------------------------------------------------------ at the table

        static Party AtIt(params int[] who) => AtIt(who, 3);

        static Party AtIt(int[] who, int seed)
        {
            var party = new Party(seed);
            foreach (int p in who) { var g = party.Guests[p]; g.At = Floor.PoolSide(p); g.Cue = p; g.Set(Doing.Pool); }
            party.Axle.Turns = 2;
            return party;
        }

        [Test]
        public void ThereIsRoomToStandForEverybody()
        {
            for (int side = 0; side < 2; side++)
                foreach (double x in new[] { -0.8, -0.5, -0.2, 0, 0.2, 0.5, 0.8 })
                {
                    var t = new FoosballTable(1); t.Game.Start(0); t.Game.At.X = x;
                    var at = t.Stand(new Guest { Cue = side }, out float face);
                    Assert.IsFalse(Floor.Blocked(at, Floor.Body - 0.01f), $"{side} {x}: {at}");
                    Assert.IsTrue(Floor.Reaches(at));
                    Assert.Less(Vector2.Dot(at - new Vector2(Floor.PoolX, Floor.PoolZ), new Vector2(Mathf.Sin(face * Mathf.Deg2Rad), Mathf.Cos(face * Mathf.Deg2Rad))), 0f, "they look at it");
                }
            for (int from = 0; from < Floor.PoolSides; from++)
            {
                var party = AtIt(0); party.Guests[0].At = Floor.PoolSide(from); party.Guests[0].Cue = from % 2;
                for (float t = 0f; t < 6f; t += Frame60) { party.Guests[0].Step(Frame60, Vector2.zero, party); party.Foosball.Step(party, Frame60, -1); }
                Assert.IsTrue(party.Guests[0].Steady, $"from {from}: at {party.Guests[0].At}");
            }
        }

        [Test]
        public void AloneItComesBack()
        {
            var party = AtIt(1);
            var g = party.Foosball.Game;
            void Run(float s) { for (float t = 0f; t < s; t += Frame60) party.Foosball.Step(party, Frame60, -1); }
            Run(1f);
            Assert.IsTrue(party.Foosball.Alone && !g.Gone && g.At.X > 0);
            g.At = new TableFoosball.Disc { X = -0.72, Y = 0.1 };
            Run(3f);
            Assert.Greater(g.At.X, 0);
            for (int i = 0; i < 9; i++) { g.At = new TableFoosball.Disc { X = -0.86, Vx = -3 }; Run(1.8f); }
            Assert.AreEqual(-1, g.Winner); Assert.Greater(g.Score[1], 7);
            Assert.IsTrue(!g.Gone && g.At.X > 0);
        }

        static readonly float[] Aspects = { 4f / 3f, 16f / 10f, 16f / 9f, 21f / 9f };

        static Vector2 Seen(Vector3 at, Vector3 look, float fov, float aspect, Vector3 p)
        {
            Vector3 d = Quaternion.Inverse(Quaternion.LookRotation(look - at)) * (p - at);
            float tall = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            return d.z < 0.05f ? new Vector2(9f, 9f) : new Vector2(d.x / d.z / tall / aspect, d.y / d.z / tall);
        }

        [Test]
        public void FromTheirSideTheySeeAllOfThePitch([Values(false, true)] bool above)
        {
            foreach (float aspect in Aspects)
                for (int side = 0; side < 2; side++)
                {
                    Lookout.Foosball(side, above, aspect, out var at, out var look, out float fov);
                    Assert.IsTrue(at.z > Floor.GarageNear + 0.05f && at.z < Floor.GarageFar - 0.05f && at.y < Floor.GarageTall - 0.1f);
                    int s = TableFoosball.Out(side);
                    foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 })
                    {
                        Vector2 p = Seen(at, look, fov, aspect, Pool.On(x * 1.0, y * TableFoosball.Wide, TableFoosball.High));
                        Assert.IsTrue(Mathf.Abs(p.x) < 0.98f && Mathf.Abs(p.y) < 0.90f, $"{side} {aspect}: corner {x} {y} at {p}");
                    }
                    // Their own goal is at the left, and further away is up. Of the ball, wherever it lies, the top can be seen over the rail.
                    Assert.Less(Seen(at, look, fov, aspect, Pool.On(s * TableFoosball.Long, 0)).x, -0.3f);
                    Assert.Greater(Seen(at, look, fov, aspect, Pool.On(0, -s * 0.3)).y, Seen(at, look, fov, aspect, Pool.On(0, s * 0.3)).y);
                    Vector3 ball = Pool.On(0, s * (TableFoosball.Wide - TableFoosball.Ball), TableFoosball.Low + (float)TableFoosball.Ball * 2f), rail = Pool.On(0, s * TableFoosball.Wide, 0.034f);
                    Vector3 to = ball - at;
                    if (!above) Assert.Greater((at + to * ((rail.z - at.z) / to.z)).y, rail.y - 0.005f, "the rail hides the ball");
                }
        }

        [Test]
        public void TheirHandsAreOnTheHandlesAndTheirFeetOnTheFloor()
        {
            float longest = 0f;
            for (int side = 0; side < 2; side++)
                foreach (double x in new[] { -0.8, -0.2, 0.0, 0.2, 0.8 })
                    foreach (double by in new[] { -1.0, 0.0, 1.0 })
                    {
                        var table = new FoosballTable(1);
                        table.Game.Start(0); table.Game.At.X = x; table.Game.Slide(side, by); Go(table.Game, 0.02f); table.Game.At.X = x;
                        for (int r = 0; r < 4; r++) table.Game.Teams[side].Rods[r].Slide = by * TableFoosball.Slides[r];
                        var g = new Guest { Cue = side };
                        g.Set(Doing.Pool);
                        g.At = table.Stand(g, out g.Turn);
                        int first = table.Grip(side);
                        Vector3 Own(Vector3 p) => Quaternion.Inverse(Quaternion.Euler(0f, g.Turn, 0f)) * (p - new Vector3(g.At.x, 0f, g.At.y));
                        var stance = new Stance { Rods = 1f, Cued = 0f, RodL = Own(table.Handle(side, first)), RodR = Own(table.Handle(side, first + 1)) };
                        string what = $"{side} {x} {by}: {stance.RodL} {stance.RodR}";
                        Assert.Less(stance.RodL.x, stance.RodR.x, what);
                        Assert.IsTrue(stance.RodL.x < 0.02f && stance.RodR.x > -0.02f, what);
                        stance.Take(g, 2f, 0f, Vector3.zero);
                        Assert.Less((stance.At[(int)Limb.HandL] - stance.RodL).magnitude, 0.13f, what); Assert.Less((stance.At[(int)Limb.HandR] - stance.RodR).magnitude, 0.13f, what);
                        Assert.That(stance.At[(int)Limb.FootL].y, Is.InRange(0f, 0.2f), what);
                        longest = Mathf.Max(longest, Mathf.Max(stance.LongL, stance.LongR));
                    }
            TestContext.WriteLine($"their arms get {longest:0.00} times as long");
            Assert.LessOrEqual(longest, 1.9f);
        }

        [Test]
        public void PushedInTheHandlesAreClearOfTheFloor()
        {
            var t = new FoosballTable(1);
            for (int side = 0; side < 2; side++) for (int r = 0; r < 4; r++)
                Assert.Less(Mathf.Abs(t.Handle(side, r, 1f).z - Floor.PoolZ) + 0.046f, Axle.Mid + Axle.Lift - 0.06f);
        }

        // ------------------------------------------------------------------ on the line

        static byte[] Told(Action<BinaryWriter> what) { var ms = new MemoryStream(); var w = new BinaryWriter(ms); what(w); w.Flush(); return ms.ToArray(); }

        [Test]
        public void BothMachinesSeeTheSameMatch([Values(0.02f, 0.08f, 0.15f, 0.25f)] float late, [Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            Party one = AtIt(new[] { 0, 1 }, seed), two = AtIt(new[] { 0, 1 }, seed + 50);
            var dice = new System.Random(seed);
            var both = new[] { one, two };
            var post = new[] { new Queue<(float, byte[])>(), new Queue<(float, byte[])>() };
            float next = 0f, since = 0f; int over = 0, was = -1, ends = 0, goals = 0, had = 0, frames = 0, jumps = 0; bool won = false; float apart = 0f, most = 0f;
            var last = new Vector2[2];
            for (float t = 0f; t < 400f; t += Frame60)
            {
                for (int m = 0; m < 2; m++)
                {
                    var party = both[m];
                    var table = party.Foosball;
                    while (post[m].Count > 0 && post[m].Peek().Item1 <= t) table.Read(post[m].Dequeue().Item2, 0, party, m == 0 ? 1 : -1, m);
                    if (FoosballTable.On(party)) table.Game.Think(m, Frame60, 0.4);
                    table.Step(party, Frame60, m);
                    var at = table.Ball;
                    if (!table.Game.Gone && last[m] != Vector2.zero) { float far = (at - last[m]).magnitude; most = Mathf.Max(most, far); frames++; if (far > 5.5f / 60f + 0.06f) jumps++; }
                    last[m] = table.Game.Gone ? Vector2.zero : at;
                }
                if (t >= next) { next += 1f / 30f; if (dice.NextDouble() > 0.05) post[1].Enqueue((t + late, Told(one.Foosball.Write))); if (two.Foosball.Told && dice.NextDouble() > 0.05) post[0].Enqueue((t + late, Told(two.Foosball.Write))); }
                var a = one.Foosball; var b = two.Foosball;
                if (a.Owner != was) { was = a.Owner; over++; since = t; }
                if (a.Game.Winner >= 0) since = t;
                Assert.Less(t - since, 12f, "one of them has it all the time, or nobody gets to it");
                int sum = a.Game.Score[0] + a.Game.Score[1];
                if (sum > had) goals++;
                had = sum;
                if (a.Game.Winner >= 0 && !won) ends++;
                won = a.Game.Winner >= 0;
                if (a.Since > 1f && b.Since > 1f) Assert.IsTrue(a.Game.Score.SequenceEqual(b.Game.Score), $"the same score at {t}: {string.Join(":", a.Game.Score)} and {string.Join(":", b.Game.Score)}");
                if (a.Count == b.Count && a.Hits == b.Hits && !a.Game.Gone && !b.Game.Gone && a.Game.Held >= 0 && a.Game.Stuck > late * 2f + 0.5f) apart = Mathf.Max(apart, (a.Ball - b.Ball).magnitude);
            }
            TestContext.WriteLine($"{goals} goals, {ends} matches, handed over {over} times, a held ball at most {apart:0.000} m apart, longest step {most:0.00} m, {jumps} jumps in {frames} frames");
            Assert.Greater(over, 40); Assert.Greater(goals, 4); 
            Assert.Less(jumps, frames / 200, "it hardly ever jumps");
        }

        [Test]
        public void NonsenseIsNotTakenIn()
        {
            var party = AtIt(0, 1);
            var good = Told(new FoosballTable(2).Write);
            Assert.AreEqual(FoosballTable.Size, good.Length);
            for (int cut = 0; cut < good.Length; cut++) Assert.IsFalse(party.Foosball.Read(good.Take(cut).ToArray(), 0, party, 1, 0));
            var dice = new System.Random(4);
            for (int i = 0; i < 4000; i++)
            {
                var bad = new byte[FoosballTable.Size]; dice.NextBytes(bad);
                party.Foosball.Read(bad, 0, party, i % 2 == 0 ? 1 : -1, 0);
                party.Foosball.Step(party, Frame60, i % 3 - 1);
                var g = party.Foosball.Game;
                Assert.IsFalse(double.IsNaN(g.At.X) || double.IsNaN(g.At.Y));
                Assert.IsTrue(Math.Abs(g.At.X) < 1.1 && Math.Abs(g.At.Y) < 0.6, $"{g.At.X} {g.At.Y}");
                Assert.That(g.Winner, Is.InRange(-1, 1)); Assert.That(party.Foosball.Owner, Is.InRange(0, 1));
                foreach (var t in g.Teams) for (int r = 0; r < 4; r++) Assert.LessOrEqual(Math.Abs(t.Rods[r].Slide), TableFoosball.Slides[r] + 1e-3);
            }
        }
    }
}
