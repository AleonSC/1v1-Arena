using System;
using System.Linq;
using Cubes.Sim;
using NUnit.Framework;
using UnityEngine;
using RangeAttribute = NUnit.Framework.RangeAttribute;
using Touch = Cubes.Sim.Touch;

namespace Cubes.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class CubeTests
    {
        const float Dt = 1f / 60f;

        static void Run(Table t, float seconds, Action each = null)
        {
            for (float at = 0f; at < seconds; at += Dt) { t.Step(Dt); each?.Invoke(); }
        }

        /// <summary>Both cubes are in pieces and everything has landed.</summary>
        static Table Smashed(int seed = 1)
        {
            var t = new Table(seed);
            Run(t, 2.2f);
            t.Moments.Clear();
            return t;
        }

        static bool Place(Table t, int who, int piece, int slot, int twist) =>
            t.Do(who, new Order { Verb = Verb.Take, What = piece }) && t.Do(who, new Order { Verb = Verb.Fit, What = slot, Twist = twist });

        static bool Same(Vector3 a, Vector3 b) => (a - b).magnitude < 0.001f;

        // ---------------------------------------------------------------- the cube

        [Test]
        public void EverySlotAndPieceIsThereOnce()
        {
            Assert.AreEqual(20, Puzzle.Cells.Select(c => (Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y), Mathf.RoundToInt(c.z))).Distinct().Count());
            for (int n = 0; n < Puzzle.Pieces; n++)
            {
                Assert.AreEqual(Puzzle.Kinds(n), Puzzle.On[n].Length);
                Assert.AreEqual(Puzzle.Kinds(n), Mathf.RoundToInt(Puzzle.Cells[n].sqrMagnitude));
            }
        }

        [Test]
        public void APieceTurnsAsAWholeIntoAnySlot()
        {
            // What is drawn (a turned model) and what counts (stickers on faces) have to say the same.
            var model = new[] { Vector3.right, Vector3.up, Vector3.forward };
            for (int piece = 0; piece < Puzzle.Pieces; piece++)
                for (int slot = 0; slot < Puzzle.Pieces; slot++)
                {
                    if (!Puzzle.Alike(piece, slot)) continue;
                    for (int twist = 0; twist < Puzzle.Kinds(piece); twist++)
                    {
                        var turn = Puzzle.Turn(slot, twist);
                        Assert.IsTrue(Same(turn * Vector3.Cross(Vector3.right, Vector3.up), Vector3.Cross(turn * Vector3.right, turn * Vector3.up)));
                        for (int k = 0; k < Puzzle.Kinds(piece); k++)
                        {
                            int face = Puzzle.On[slot][(k + twist) % Puzzle.Kinds(slot)];
                            Assert.IsTrue(Same(turn * model[k], Puzzle.Way(face)), $"piece {piece} in {slot}, twist {twist}, sticker {k}");
                            Assert.AreEqual(Puzzle.On[piece][k], Puzzle.Shows(piece, twist, slot, face));
                        }
                    }
                }
        }

        [Test]
        public void OnlyTheRightSpotTheRightWayRoundLooksRight()
        {
            for (int piece = 0; piece < Puzzle.Pieces; piece++)
                for (int slot = 0; slot < Puzzle.Pieces; slot++)
                    for (int twist = 0; Puzzle.Alike(piece, slot) && twist < Puzzle.Kinds(piece); twist++)
                        Assert.AreEqual(piece == slot && twist == 0, Puzzle.On[slot].All(face => Puzzle.Shows(piece, twist, slot, face) == face));
        }

        [Test]
        public void EveryStickerShowsOnTheTable()
        {
            var eye = new Vector3(0f, 0.8f, -0.6f).normalized;
            var model = new[] { Vector3.right, Vector3.up, Vector3.forward };
            for (int piece = 0; piece < Puzzle.Pieces; piece++)
                for (int twist = 0; twist < Puzzle.Kinds(piece); twist++)
                    foreach (float yaw in new[] { -32f, 0f, 32f })
                        for (int k = 0; k < Puzzle.Kinds(piece); k++)
                            Assert.Greater(Vector3.Dot(Puzzle.Rest(piece, twist, yaw) * model[k], eye), 0.1f, $"piece {piece}, twist {twist}, yaw {yaw}, sticker {k}");
        }

        [Test]
        public void TheCubeCanFaceEveryWay()
        {
            Assert.AreEqual(Puzzle.Views, Puzzle.Facing.Length);
            for (int v = 0; v < Puzzle.Views; v++)
            {
                Assert.AreEqual(v, Puzzle.Pushed(Puzzle.Pushed(v, Puzzle.Push.Left), Puzzle.Push.Right));
                Assert.AreEqual(v, Puzzle.Pushed(Puzzle.Pushed(v, Puzzle.Push.Up), Puzzle.Push.Down));
            }
            for (int slot = 0; slot < Puzzle.Pieces; slot++) Assert.IsTrue(Enumerable.Range(0, Puzzle.Views).Any(v => Brain.Shows(slot, v)));
        }

        // ---------------------------------------------------------------- the smash

        [Test]
        public void TheSmashLeavesEveryPieceWithinReach([Range(1, 12)] int seed)
        {
            var t = Smashed(seed);
            Assert.AreEqual(Phase.Build, t.Phase);
            foreach (var s in t.Sides)
                for (int n = 0; n < Puzzle.Pieces; n++)
                {
                    Assert.AreEqual(Where.Loose, s.Pieces[n].Where);
                    Assert.IsTrue(s.Pieces[n].Landed(t.Clock));
                    Assert.IsTrue(Table.Room(new Vector2(s.Pieces[n].At.x, Mathf.Clamp(s.Pieces[n].At.y, Rules.Near, Rules.Far))) || Table.Spots.Any(spot => (spot - s.Pieces[n].At).magnitude < 0.01f));
                    for (int m = 0; m < n; m++) Assert.Greater((s.Pieces[n].At - s.Pieces[m].At).magnitude, 0.044f, $"{n} lies on {m}");
                }
        }

        [Test]
        public void PiecesFlyInOneGoAndStayAboveTheTable()
        {
            var t = new Table(3);
            Run(t, Rules.Impact + Dt);
            var was = new Vector3[Puzzle.Pieces];
            for (int n = 0; n < Puzzle.Pieces; n++) was[n] = Table.Path(t.Sides[0].Pieces[n], t.Clock, out _);
            Run(t, 1.4f, () =>
            {
                for (int n = 0; n < Puzzle.Pieces; n++)
                {
                    var at = Table.Path(t.Sides[0].Pieces[n], t.Clock, out _);
                    Assert.GreaterOrEqual(at.y, Rules.Unit * 0.5f - 0.0001f);
                    Assert.Less((at - was[n]).magnitude, 0.12f, "it jumped");
                    was[n] = at;
                }
            });
        }

        [Test]
        public void NobodyActsBeforeThePiecesAreThere()
        {
            var t = new Table(1);
            Run(t, Rules.Free - 0.1f);
            Assert.IsFalse(t.Do(0, new Order { Verb = Verb.Take, What = 3 }));
        }

        // ---------------------------------------------------------------- building

        [Test]
        public void FittingAllTwentyWins()
        {
            var t = Smashed();
            for (int n = 0; n < Puzzle.Pieces; n++) { Assert.AreEqual(Phase.Build, t.Phase); Assert.IsTrue(Place(t, 1, n, n, 0)); }
            Assert.AreEqual(Phase.Over, t.Phase);
            Assert.AreEqual(1, t.Winner);
            Run(t, Rules.OverSeconds + 0.1f);
            Assert.IsTrue(t.Finished);
        }

        [Test]
        public void AWrongPieceGoesInButDoesNotCountAndComesOut()
        {
            var t = Smashed();
            Assert.IsTrue(Place(t, 0, 2, 2, 1));
            Assert.AreEqual(0, t.Sides[0].Right);
            Assert.IsTrue(t.Do(0, new Order { Verb = Verb.Pull, What = 2 }));
            Assert.AreEqual(2, t.Sides[0].Held);
            Assert.AreEqual(1, t.Sides[0].Hand.Twist);
            Assert.IsTrue(t.Do(0, new Order { Verb = Verb.Fit, What = 2, Twist = 0 }));
            Assert.AreEqual(1, t.Sides[0].Right);
            Assert.IsFalse(t.Do(0, new Order { Verb = Verb.Pull, What = 2 }), "what's right stays");
        }

        [Test]
        public void EdgesDoNotFitCornersAndWrongOnesSwap()
        {
            var t = Smashed();
            t.Do(0, new Order { Verb = Verb.Take, What = 0 });
            Assert.IsFalse(t.Do(0, new Order { Verb = Verb.Fit, What = 9 }));
            Assert.IsTrue(t.Do(0, new Order { Verb = Verb.Fit, What = 4, Twist = 0 }));
            Assert.IsTrue(t.Do(0, new Order { Verb = Verb.Take, What = 4 }));
            Assert.IsTrue(t.Do(0, new Order { Verb = Verb.Fit, What = 4, Twist = 0 }));
            Assert.AreEqual(0, t.Sides[0].Held, "the wrong one comes out into the hand");
            Assert.AreEqual(1, t.Sides[0].Right);
        }

        [Test]
        public void PuttingAPieceDownNeverHidesIt()
        {
            var t = Smashed(4);
            var r = new System.Random(5);
            for (int i = 0; i < 200; i++)
            {
                int n = r.Next(Puzzle.Pieces);
                Assert.IsTrue(t.Do(0, new Order { Verb = Verb.Take, What = n }));
                Assert.IsTrue(t.Do(0, new Order { Verb = Verb.Put, At = new Vector2((float)r.NextDouble() - 0.5f, (float)r.NextDouble() * 0.7f) }));
                Assert.IsTrue(Table.Room(t.Sides[0].Pieces[n].At));
                Run(t, 0.3f);
            }
        }

        // ---------------------------------------------------------------- the thump

        static Table Charged()
        {
            var t = Smashed();
            Run(t, Rules.FirstCharge + 0.1f);
            for (int n = 0; n < 5; n++) Assert.IsTrue(Place(t, 1, n, n, 0));
            Assert.IsTrue(Place(t, 1, 8, 9, 0));
            Assert.IsTrue(t.Do(1, new Order { Verb = Verb.Take, What = 12 }));
            t.Moments.Clear();
            return t;
        }

        [Test]
        public void AThumpShakesOutTheLastPieceTheWrongOnesAndTheOneInTheHand()
        {
            var t = Charged();
            Assert.IsTrue(t.Do(0, new Order { Verb = Verb.Act }));
            Run(t, Rules.WindUp + 0.05f);
            var s = t.Sides[1];
            Assert.AreEqual(4, s.Right);
            Assert.AreEqual(Where.Loose, s.Pieces[4].Where);
            Assert.AreEqual(Where.Loose, s.Pieces[8].Where);
            Assert.AreEqual(Where.Loose, s.Pieces[12].Where);
            Assert.AreEqual(-1, s.Held);
            Assert.AreEqual(0f, t.Sides[0].Charge, 0.01f);
            Assert.IsFalse(t.Do(0, new Order { Verb = Verb.Act }), "not twice in a row");
        }

        [Test]
        public void HoldingOnKeepsEverything()
        {
            var t = Charged();
            t.Do(0, new Order { Verb = Verb.Act });
            Run(t, 0.3f);
            Assert.IsTrue(t.Threatened(1));
            Assert.IsTrue(t.Do(1, new Order { Verb = Verb.Act }));
            Run(t, Rules.WindUp);
            Assert.AreEqual(5, t.Sides[1].Right);
            Assert.AreEqual(12, t.Sides[1].Held);
            Assert.IsFalse(t.Sides[1].Braced);
            Assert.IsTrue(t.Able(1));
            Assert.IsTrue(t.Moments.Any(m => m.Kind == Happening.Held));
        }

        [Test]
        public void PressingTooEarlyCostsTheChanceToHoldOn()
        {
            var act = new Order { Verb = Verb.Act };
            var t = Charged();
            t.Sides[1].Charge = 0f;
            Assert.IsTrue(t.Do(1, act));
            Assert.IsTrue(t.Moments.Any(m => m.Kind == Happening.Early && m.Who == 1));
            Assert.IsTrue(t.Able(1), "they can still build");
            t.Do(0, act);
            Run(t, 0.4f);
            t.Do(1, act);
            Assert.IsFalse(t.Sides[1].Braced);
            Run(t, Rules.WindUp);
            Assert.AreEqual(4, t.Sides[1].Right);

            t = Charged();
            t.Sides[1].Charge = 0f;
            t.Do(1, act);
            Run(t, Rules.TooEarly);
            t.Do(0, act);
            Run(t, 0.3f);
            t.Do(1, act);
            Assert.IsTrue(t.Sides[1].Braced, "it passes");
            t.Do(1, act);
            Run(t, Rules.WindUp);
            Assert.AreEqual(5, t.Sides[1].Right);
            Assert.Less(t.Sides[1].Numb, t.Clock, "pressing again while they hold on costs nothing");
        }

        [Test]
        public void WhoeverJustKeepsPressingNeverHoldsOn([Values(4, 12, 25, 45)] int every)
        {
            var t = Charged();
            for (int i = 0; i < 200; i++)
            {
                t.Sides[1].Charge = 0f;
                if (i == 100) t.Do(0, new Order { Verb = Verb.Act });
                if (i % every == 0) t.Do(1, new Order { Verb = Verb.Act });
                Assert.IsFalse(t.Sides[1].Braced);
                t.Step(Dt);
            }
            Assert.AreEqual(4, t.Sides[1].Right);
        }

        [Test]
        public void ThumpingNeverLosesAPiece()
        {
            var t = Smashed(9);
            var r = new System.Random(2);
            for (int i = 0; i < 40; i++)
            {
                foreach (var s in t.Sides) s.Charge = 1f;
                t.Do(r.Next(2), new Order { Verb = Verb.Act });
                t.Do(1, new Order { Verb = Verb.Take, What = r.Next(Puzzle.Pieces) });
                Run(t, 2f);
                foreach (var s in t.Sides)
                    for (int n = 0; n < Puzzle.Pieces; n++)
                        Assert.IsTrue(s.Pieces[n].Where == Where.Held ? s.Held == n : s.Pieces[n].Where == Where.Loose && s.Pieces[n].Landed(t.Clock));
                t.Do(1, new Order { Verb = Verb.Put, At = new Vector2(0.2f, 0.3f) });
                t.Clock = 5f; // no end to it
                foreach (var s in t.Sides) { s.Busy = 0f; for (int n = 0; n < Puzzle.Pieces; n++) s.Pieces[n].Left = 0f; }
            }
        }

        // ---------------------------------------------------------------- the end

        [Test]
        public void WhenTheTimeIsUpTheMostPiecesWin()
        {
            var t = Smashed();
            Place(t, 0, 0, 0, 0);
            Place(t, 1, 0, 0, 0); Place(t, 1, 1, 1, 0);
            t.Clock = Rules.Seconds - 0.1f;
            Run(t, 0.2f);
            Assert.AreEqual(Phase.Over, t.Phase);
            Assert.AreEqual(1, t.Winner);

            t = Smashed();
            Place(t, 0, 0, 0, 0); Run(t, 1f); Place(t, 1, 0, 0, 0);
            t.Clock = Rules.Seconds - 0.1f;
            Run(t, 0.2f);
            Assert.AreEqual(0, t.Winner, "as many, but sooner");
        }

        // ---------------------------------------------------------------- the bot

        static float Alone(float skill, int seed)
        {
            var t = new Table(seed);
            var brain = new Brain(t, 1, skill, seed + 1);
            while (t.Phase != Phase.Over) { t.Step(Dt); brain.Step(Dt); }
            return t.Winner == 1 && t.Sides[1].Right == Puzzle.Pieces ? t.Clock : Rules.Seconds * 1.2f;
        }

        [Test]
        public void TheBotFinishesAndABetterOneSooner()
        {
            float Mean(float skill) => Enumerable.Range(1, 12).Select(s => Alone(skill, s)).Average();
            float easy = Mean(0f), medium = Mean(0.5f), hard = Mean(1f);
            TestContext.WriteLine($"easy {easy:F0} s, medium {medium:F0} s, hard {hard:F0} s");
            Assert.Less(hard, medium); Assert.Less(medium, easy);
            Assert.That(hard, Is.InRange(60f, 105f));
            Assert.That(medium, Is.InRange(95f, 160f));
            Assert.That(easy, Is.InRange(150f, 240f));
        }

        [Test]
        public void TwoBotsAlwaysComeToAnEnd([Range(1, 6)] int seed)
        {
            var t = new Table(seed);
            var brains = new[] { new Brain(t, 0, 0.5f, seed + 1), new Brain(t, 1, 0.5f, seed + 2) };
            int thumps = 0;
            for (int i = 0; i < 60 * 240 && t.Phase != Phase.Over; i++)
            {
                t.Step(Dt);
                foreach (var b in brains) b.Step(Dt);
                thumps += t.Moments.Count(m => m.Kind == Happening.Thump);
                t.Moments.Clear();
                foreach (var s in t.Sides) Assert.AreEqual(Enumerable.Range(0, Puzzle.Pieces).Count(s.IsRight), s.Right);
            }
            Assert.AreEqual(Phase.Over, t.Phase);
            Assert.Greater(thumps, 1);
        }

        // ---------------------------------------------------------------- online

        [Test]
        public void TheJoinerSeesWhatTheHostHas()
        {
            var t = Smashed(7);
            Place(t, 0, 3, 3, 0); Place(t, 1, 5, 2, 1);
            t.Do(0, new Order { Verb = Verb.Take, What = 9 });
            t.Steer(0, new Hand { At = new Vector2(0.12f, 0.31f), High = 0.1f, Twist = 1, View = 7 });
            var log = new Online.Log();
            foreach (var m in t.Moments) log.Add(m);
            var f = new Online.Follower(false);
            f.Receive(Online.Write(t, log, false, true, null));
            for (int p = 0; p < 2; p++)
            {
                Side a = t.Sides[p], b = f.Table.Sides[p];
                Assert.AreEqual(a.Held, b.Held); Assert.AreEqual(a.Right, b.Right);
                for (int n = 0; n < Puzzle.Pieces; n++)
                {
                    Piece x = a.Pieces[n], y = b.Pieces[n];
                    Assert.AreEqual((x.Where, x.Slot, x.Twist), (y.Where, y.Slot, y.Twist));
                    Assert.Less((Table.Path(x, 1.5f, out _) - Table.Path(y, 1.5f, out _)).magnitude, 0.002f);
                    Assert.AreEqual(x.Yaw, y.Yaw, 0.2f);
                }
            }
            Assert.AreEqual(7, f.Table.Sides[0].Hand.View);
            Assert.AreEqual(1, f.Happened.Count, "only the latest of what it missed, and nothing it did itself");
        }

        /// <summary>A joiner a tenth of a second away builds the whole cube.</summary>
        [Test]
        public void AJoinerFarAwayLosesNoOrder()
        {
            const int late = 6; // frames, each way
            var t = new Table(21);
            var log = new Online.Log();
            var f = new Online.Follower(false);
            var down = new System.Collections.Generic.Queue<float[]>();
            var up = new System.Collections.Generic.Queue<float[]>();
            int next = 0, fits = 0, back = 0, most = 0;
            for (int i = 0; i < 60 * 60 && t.Phase != Phase.Over; i++)
            {
                t.Step(Dt);
                foreach (var m in t.Moments) log.Add(m);
                t.Moments.Clear();
                if (i % 2 == 0) down.Enqueue((float[])Online.Write(t, log, false, true, null).Clone());
                if (down.Count > late / 2) f.Receive(down.Dequeue());
                f.Run(Dt);
                if (f.Table.Able(1) && i % 9 == 0 && next < Puzzle.Pieces)
                {
                    if (f.Table.Sides[1].Held < 0) f.Do(new Order { Verb = Verb.Take, What = next });
                    else if (f.Do(new Order { Verb = Verb.Fit, What = next, Twist = 0 })) next++;
                }
                fits += f.Happened.Count(m => m.Kind == Happening.Fitted && m.Who == 1);
                f.Happened.Clear();
                if (f.Table.Sides[1].Right < most) back++;
                most = Mathf.Max(most, f.Table.Sides[1].Right);
                up.Enqueue(f.Send());
                if (up.Count > late) Online.Hear(t, up.Dequeue());
                foreach (var m in t.Moments) log.Add(m);
                t.Moments.Clear();
            }
            Assert.AreEqual(1, t.Winner);
            Assert.AreEqual(Puzzle.Pieces, fits, "each heard once");
            Assert.AreEqual(0, back, "nothing jumped back out");
        }

        /// <summary>Whether a joiner so many frames away, who holds on so long after they see the fist go up, still loses pieces. Below 0: never does.</summary>
        static bool Shakes(int late, float after, bool early = false)
        {
            var t = Charged();
            t.Sides[1].Charge = 0f;
            var log = new Online.Log();
            var f = new Online.Follower(false);
            var down = new System.Collections.Generic.Queue<float[]>();
            var up = new System.Collections.Generic.Queue<float[]>();
            float seen = -1f;
            for (int i = 0; i < 60 * 4; i++)
            {
                if (i == 60) Assert.IsTrue(t.Do(0, new Order { Verb = Verb.Act }));
                t.Step(Dt);
                foreach (var m in t.Moments) log.Add(m);
                if (t.Moments.Any(m => m.Kind == Happening.Shaken)) return true;
                if (t.Moments.Any(m => m.Kind == Happening.Held)) return false;
                t.Moments.Clear();
                down.Enqueue((float[])Online.Write(t, log, false, true, null).Clone());
                if (down.Count > late) f.Receive(down.Dequeue());
                f.Run(Dt);
                if (early && i % 12 == 0 && f.On) f.Do(new Order { Verb = Verb.Act });
                if (f.Table.Threatened(1))
                {
                    if (seen < 0f) seen = f.Table.Clock;
                    if (after >= 0f && f.Table.Clock >= seen + after) { f.Do(new Order { Verb = Verb.Act }); after = -1f; }
                }
                up.Enqueue(f.Send());
                if (up.Count > late) Online.Hear(t, up.Dequeue());
            }
            Assert.Fail("the fist never came down");
            return false;
        }

        [Test]
        public void AJoinerHasAsLongToHoldOnAsTheHost([Values(1, 3, 7)] int late)
        {
            Assert.IsFalse(Shakes(late, Rules.WindUp - 0.08f), "just in time, where they are");
            Assert.IsTrue(Shakes(late, Rules.WindUp + 0.03f), "too late");
            Assert.IsTrue(Shakes(late, -1f), "not at all");
            Assert.IsTrue(Shakes(late, -1f, true), "all the time");
        }

        [Test]
        public void AFistDoesntWaitForAJoinerWhoIsGone()
        {
            var t = Charged();
            Online.Hear(t, new Online.Follower(false).Send()); // from another game
            t.Sides[1].Sees = t.Clock;
            t.Do(0, new Order { Verb = Verb.Act });
            Run(t, Rules.WindUp + 0.05f);
            Assert.AreEqual(5, t.Sides[1].Right);
            Run(t, Rules.Grace);
            Assert.AreEqual(4, t.Sides[1].Right);
        }

        [Test]
        public void WhatIsLeftFromTheLastRoundIsIgnored()
        {
            var old = Smashed(1);
            var f = new Online.Follower(false);
            f.Receive(Online.Write(old, new Online.Log(), false, true, null));
            Assert.IsTrue(f.Do(new Order { Verb = Verb.Take, What = 4 }));
            var t = Smashed(2);
            Online.Hear(t, f.Send());
            Assert.AreEqual(-1, t.Sides[1].Held);
            Online.Hear(t, new[] { 2f, float.NaN });
            Online.Hear(t, Enumerable.Repeat(float.NaN, Online.SentSize).ToArray());
        }

        // ---------------------------------------------------------------- what they see, and the cursor

        static Sight See(Table t, int who, float aspect, float time = 0f)
        {
            var cube = Body.Cube(t, who, time, Puzzle.Held(t.Sides[who].Hand.View), 9f, out Quaternion turn);
            return new Sight { Gaze = Body.Eye(t, who, aspect), Aspect = aspect, Cube = cube, Turn = turn };
        }

        /// <summary>Somebody with a mouse who only knows the rules: they look at the picture, move there and click.</summary>
        sealed class Clicker
        {
            readonly Table t; readonly int who; readonly float aspect; readonly bool drags;
            public readonly Pointer Hand;
            float time;
            public Clicker(Table t, int who, float aspect, bool drags) { this.t = t; this.who = who; this.aspect = aspect; this.drags = drags; Hand = new Pointer(who); }

            public void Frame(Touch touch)
            {
                time += Dt;
                Hand.Update(t, See(t, who, aspect, time), touch, o => t.Do(who, o), Dt);
                t.Step(Dt);
            }

            void To(Vector2 at, Touch touch) { touch.HasMouse = true; touch.Mouse = at; Frame(touch); }

            public bool Take(int n)
            {
                var at = See(t, who, aspect, time).Seen(Pointer.Lies(t, t.Sides[who], n), out _);
                To(at, new Touch());
                To(at + new Vector2(0.0005f, 0f), new Touch { Press = true, Hold = true });
                for (int i = 0; i < 12; i++) To(at, new Touch { Hold = drags });
                if (!drags) To(at, new Touch { Release = true });
                return t.Sides[who].Held == n;
            }

            /// <summary>Turns the cube until a slot faces them, spins the piece until it matches, and puts it in.</summary>
            public bool Fit(int slot)
            {
                for (int turns = 0; turns < 12; turns++)
                {
                    var sight = See(t, who, aspect, time);
                    foreach (int face in Puzzle.On[slot])
                    {
                        var at = sight.Seen(sight.Sticker(slot, face, out _), out _);
                        To(at, new Touch { Hold = drags });
                        if (Hand.OnSlot != slot) continue;
                        while (t.Sides[who].Hand.Twist != 0) To(at, new Touch { Spin = 1, Hold = drags });
                        To(at, drags ? new Touch { Release = true } : new Touch { Press = true, Hold = true });
                        if (!drags) To(at, new Touch { Release = true });
                        return t.Sides[who].IsRight(slot);
                    }
                    Frame(turns % 4 == 3 ? new Touch { TurnY = 1, Hold = drags } : new Touch { TurnX = 1, Hold = drags });
                }
                return false;
            }
        }

        [Test]
        public void TheCubeCanBeFinishedWithTheMouseAlone([Values(16f / 9f, 8f / 9f, 21f / 9f)] float aspect, [Values] bool drags, [Values(0, 1)] int who)
        {
            var t = Smashed(3);
            var me = new Clicker(t, who, aspect, drags);
            for (int n = 0; n < Puzzle.Pieces; n++)
            {
                Assert.IsTrue(me.Take(n), $"took {n}, not {t.Sides[who].Held}");
                Assert.IsTrue(me.Fit(n), $"fitted {n}");
            }
            Assert.AreEqual(Phase.Over, t.Phase);
            Assert.AreEqual(who, t.Winner);
        }

        [Test]
        public void EveryPieceOnTheTableIsInThePicture([Values(16f / 9f, 8f / 9f, 4f / 3f)] float aspect, [Range(1, 5)] int seed)
        {
            var t = Smashed(seed);
            foreach (int who in new[] { 0, 1 })
            {
                var sight = See(t, who, aspect);
                for (int n = 0; n < Puzzle.Pieces; n++)
                {
                    var at = sight.Seen(Pointer.Lies(t, t.Sides[who], n), out _);
                    Assert.Less(Mathf.Abs(at.x), aspect * 0.5f - 0.04f, $"piece {n} is {at.x} to the side");
                    Assert.Less(Mathf.Abs(at.y), 0.48f, $"piece {n} is {at.y} up");
                }
            }
        }

        [Test]
        public void TheCursorIsWhereItPointsAt()
        {
            var t = Smashed();
            foreach (int who in new[] { 0, 1 })
            {
                var sight = See(t, who, 1.6f);
                foreach (var spot in Table.Spots)
                {
                    var at = new Vector3(spot.x, Rules.High + 0.02f, spot.y);
                    Assert.Less((sight.Level(sight.Seen(at, out _), 0.02f) - at).magnitude, 0.002f);
                }
            }
        }

        [Test]
        public void KeysAloneReachEveryPiece([Values(16f / 9f, 8f / 9f)] float aspect)
        {
            var t = Smashed(4);
            var hand = new Pointer(1);
            var side = t.Sides[1];
            for (int n = 0; n < Puzzle.Pieces; n++)
            {
                float time = 0f;
                for (; hand.OnPiece != n && time < 4f; time += Dt)
                {
                    var sight = See(t, 1, aspect);
                    var way = sight.Seen(Pointer.Lies(t, side, n), out _) - hand.Cursor;
                    // Arrow keys: eight ways and no more.
                    var nudge = new Vector2(Mathf.Abs(way.x) > 0.008f ? Mathf.Sign(way.x) : 0f, Mathf.Abs(way.y) > 0.008f ? Mathf.Sign(way.y) : 0f);
                    hand.Update(t, sight, new Touch { Nudge = nudge.normalized }, o => t.Do(1, o), Dt);
                }
                Assert.Less(time, 2f, $"piece {n}");
                for (int i = 0; i < 20; i++) hand.Update(t, See(t, 1, aspect), new Touch(), o => t.Do(1, o), Dt);
                Assert.AreEqual(n, hand.OnPiece, "it stays there without a key");
            }
        }

        [Test]
        public void ClickingBesideTheSlotsKeepsThePiece()
        {
            var t = Smashed();
            var me = new Clicker(t, 0, 1.6f, false);
            int corner = 0;
            Assert.IsTrue(me.Take(corner));
            // On the middle cap: nothing goes there.
            var sight = See(t, 0, 1.6f);
            for (int f = 0; f < Puzzle.Faces; f++)
            {
                var way = sight.Turn * Puzzle.Way(f);
                if (Vector3.Dot(way, (sight.Gaze.At - sight.Cube).normalized) < 0.5f) continue;
                var at = sight.Seen(sight.Cube + way * (1.5f * Rules.Unit), out _);
                me.Frame(new Touch { HasMouse = true, Mouse = at, Press = true, Hold = true });
                me.Frame(new Touch { HasMouse = true, Mouse = at, Release = true });
                Assert.IsTrue(t.Sides[0].Held == corner || t.Sides[0].Pieces[corner].Where == Where.Fitted, "it isn't dropped on the table");
            }
        }

        [Test]
        public void NobodysBodyFallsApart([Values(16f / 9f, 8f / 9f)] float aspect)
        {
            var t = new Table(8);
            var bots = new[] { new Brain(t, 0, 0.9f, 1), new Brain(t, 1, 0.5f, 2) };
            var pose = new Den.Sim.Stance();
            var was = new Vector3[2];
            bool Fine(Vector3 v) => v.magnitude < 4f; // false for what isn't a number, too
            for (float at = 0f; at < 130f; at += Dt)
            {
                foreach (var b in bots) b.Step(Dt);
                t.Step(Dt);
                t.Moments.Clear();
                for (int who = 0; who < 2; who++)
                {
                    var side = t.Sides[who];
                    var cube = Body.Cube(t, who, at, Puzzle.Held(side.Hand.View), 9f, out Quaternion turn);
                    Assert.IsTrue(Fine(cube) && Fine(turn * Vector3.one), $"the cube at {at}");
                    // The only time it moves fast is when it is slammed.
                    if (at > 0.1f && t.Phase != Phase.Smash) Assert.Less((cube - was[who]).magnitude, 0.09f, $"the cube jumps at {at}");
                    was[who] = cube;
                    var c = Body.Do(t, who, at, cube, new Vector3(side.Hand.At.x, Rules.High + side.Hand.High, side.Hand.At.y), new Vector3(0f, 1.2f, 1.1f), 9f, at % 2f < 1f ? 0f : 1f);
                    pose.Take(c);
                    for (int i = 0; i < pose.At.Length; i++) Assert.IsTrue(Fine(pose.At[i]) && Fine(pose.Turn[i] * Vector3.one), $"limb {i} at {at}");
                    Assert.IsTrue(pose.LongL > 0.7f && pose.LongL < 1.6f && pose.LongR > 0.7f && pose.LongR < 1.6f, $"arms of {pose.LongL} and {pose.LongR} at {at}");
                    var g = Body.Eye(t, who, aspect);
                    Assert.IsTrue(Fine(g.At) && g.Wide > 40f && g.Wide < 95f, $"eyes at {at}: {g.Wide}");
                }
            }
        }
    }
}
