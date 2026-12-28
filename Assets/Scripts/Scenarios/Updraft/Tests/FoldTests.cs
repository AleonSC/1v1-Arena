using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Fold.Sim;
using UnityEngine;
using Plane = Fold.Sim.Plane;

namespace Fold.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class FoldTests
    {
        static Design Of(int paper, int wings, int nose, int flaps, int tilt, int fins) => new Design { Paper = paper, Wings = wings, Nose = nose, Flaps = flaps, Tilt = tilt, Fins = fins };
        static readonly Design Glider = Of(1, 7, 5, 2, 4, 2), Dart = Of(1, 0, 5, 3, 3, 2);

        static Trial Test(Design d) { var t = new Trial(new Craft(d)); t.Run(100000); return t; }
        static Verdict Says(Design d) => Test(d).Verdict;

        /// <summary>A plane out over the town, until it lies still.</summary>
        static Plane Fly(Game g, Design d, float yaw = 0f, float pitch = 4f, float power = 0.4f, int player = 0)
        {
            var craft = new Craft(d);
            var p = Flier.Throw(Game.Hand(player), yaw, pitch, power);
            for (int i = 0; p.State != State.Down && i < Rules.FlySeconds / Rules.Dt; i++) Flier.Step(ref p, craft, g.City, g.Wind, i * Rules.Dt * Rules.Pace, Rules.Dt, true, 0, null);
            return p;
        }

        static void Run(Game g, float seconds, Pad one = default, Pad two = default)
        {
            for (float t = 0f; t < seconds; t += Rules.Dt) { g.Step(one, two); Follower.Hold(ref one); Follower.Hold(ref two); }
        }

        static Game Ready(int round, Design a, Design b)
        {
            var g = new Game(round);
            g.Seats[0].Design = a; g.Seats[1].Design = b;
            g.Step(new Pad { Act = true }, new Pad { Act = true });
            Run(g, Rules.FoldPause + 0.1f);
            Assert.AreEqual(Phase.Air, g.Phase);
            Run(g, Rules.ThrowDeaf + 0.1f);
            return g;
        }

        static void Throw(Game g, float held)
        {
            Run(g, held, new Pad { Hold = true }, new Pad { Hold = true });
            Run(g, 0.05f);
            Assert.IsTrue(g.Thrown(0) && g.Thrown(1));
        }

        // ---------------------------------------------------------------- the planes

        /// <summary>What somebody does who believes the advice (see FoldHud.Says).</summary>
        static Design Follow(Design d, Verdict said, bool other)
        {
            var (knob, way) = said switch
            {
                Verdict.Stalls => other ? (Knob.Flaps, -1) : (Knob.Nose, 1),
                Verdict.Dives => other ? (Knob.Flaps, 1) : (Knob.Nose, -1),
                Verdict.Tumbles => other ? (Knob.Wings, -1) : (Knob.Nose, 1),
                Verdict.Tips => other ? (Knob.Fins, 1) : (Knob.Tilt, 1),
                Verdict.Circles => other ? (Knob.Tilt, 1) : (Knob.Fins, 1),
                _ => other ? (Knob.Nose, -1) : (Knob.Wings, 1),
            };
            d[(int)knob] += way; // no further than it goes
            return d;
        }

        [Test]
        public void TheAdviceHelps()
        {
            var dice = new System.Random(3);
            int good = 0;
            const int Tries = 24;
            for (int k = 0; k < Tries; k++)
            {
                var d = Design.First;
                if (k > 0) for (int i = 0; i < Design.Knobs; i++) d[i] = dice.Next(Design.Steps(i));
                for (int turn = 0; turn < 14; turn++)
                {
                    var said = Says(d);
                    if (said == Verdict.Good) { good++; break; }
                    Assert.False(k == 0 && turn == 6, "the plane everybody starts with has to be easy to put right");
                    // Mostly the first thing it says, now and then the second; and that as well when the first is at its end.
                    var was = d;
                    d = Follow(d, said, turn % 3 == 2);
                    if (d.Same(was)) d = Follow(d, said, true);
                    if (d.Same(was)) break;
                }
            }
            Assert.GreaterOrEqual(good, Tries * 3 / 4);
        }

        [Test]
        public void EveryFaultOfAPlaneShowsInItsTestFlight()
        {
            Assert.AreEqual(Verdict.Good, Says(Glider));
            Assert.AreEqual(Verdict.Fair, Says(Dart));
            Assert.AreEqual(Verdict.Stalls, Says(Design.First));
            Assert.AreEqual(Verdict.Stalls, Says(Of(1, 4, 2, 7, 4, 2)), "no weight in the nose and the flaps up");
            Assert.That(Says(Of(1, 4, 8, 1, 4, 2)), Is.EqualTo(Verdict.Dives).Or.EqualTo(Verdict.Tips), "all the weight in the nose and flat flaps");
            Assert.That(Says(Of(1, 8, 6, 3, 0, 2)), Is.EqualTo(Verdict.Circles).Or.EqualTo(Verdict.Tips), "wings that point down");
        }

        [Test]
        public void BigWingsGlideFartherAndHeavyPaperFliesFaster()
        {
            Assert.Greater(Test(Glider).Glide, Test(Dart).Glide + 1f);
            var speeds = Enumerable.Range(0, 3).Select(p => { var d = Glider; d.Paper = p; return Test(d); }).ToArray();
            Assert.Greater(speeds[1].Speed, speeds[0].Speed * 1.15f);
            Assert.Greater(speeds[2].Speed, speeds[1].Speed * 1.15f);
            Assert.Greater(speeds[0].Plane.Time, speeds[2].Plane.Time * 1.4f, "tissue stays up longest");
            Assert.Greater(speeds[2].Steady, speeds[0].Steady);
        }

        [Test]
        public void StillAirNeverGivesAPlaneAnything()
        {
            var r = new System.Random(5);
            for (int n = 0; n < 40; n++)
            {
                var c = new Craft(Of(r.Next(3), r.Next(9), r.Next(9), r.Next(9), r.Next(9), r.Next(5)));
                var b = new Body { At = Vector3.up * 100f, Turn = Quaternion.Euler(r.Next(360), r.Next(360), r.Next(360)), Spin = new Vector3(r.Next(-20, 20), r.Next(-20, 20), r.Next(-20, 20)) };
                b.Vel = b.Ahead * (float)(4 + r.NextDouble() * 18);
                float low = float.MaxValue;
                for (int i = 0; i < 240 * 20 && b.At.y > 0f; i++)
                {
                    Flight.Step(ref b, c, default, Rules.Dt * Rules.Pace);
                    Vector3 v = b.Vel / Rules.Big, w = b.Spin;
                    // In metres of height.
                    float has = (0.5f * v.sqrMagnitude + 0.5f * Vector3.Dot(Vector3.Scale(c.Inertia, w), w) / c.Mass) / Rules.Gravity + b.At.y / Rules.Big;
                    Assert.Less(has, low + 0.05f, $"design {n} at {i}");
                    low = Mathf.Min(low, has);
                }
            }
        }

        [Test]
        public void ThePlaneIsTheSameOnBothSides()
        {
            foreach (var d in new[] { Glider, Dart, Of(0, 8, 6, 3, 5, 4) })
            {
                var b = new Body { At = Vector3.up * 100f, Turn = Quaternion.identity, Vel = Vector3.forward * 10f };
                var c = new Craft(d);
                for (int i = 0; i < 240 * 10; i++) Flight.Step(ref b, c, default, Rules.Dt * Rules.Pace);
                Assert.Less(Mathf.Abs(b.At.x), 0.5f, "in still air it goes straight on");
            }
        }

        [Test]
        public void HardThrowsMakeAGliderLoop()
        {
            int Loops(Design d, float power) => Enumerable.Range(1, 5).Count(s => Fly(new Game(s), d, 0f, 0f, power).Loops > 0);
            var big = Of(1, 8, 5, 2, 4, 2);
            Assert.Greater(Loops(big, 1f), 2);
            Assert.AreEqual(0, Loops(big, 0.2f));
            Assert.AreEqual(0, Loops(Dart, 0.5f));
        }

        // ---------------------------------------------------------------- the town and its wind

        [Test]
        public void EveryTownHasThreeMarkedRoofsWithinReach()
        {
            for (int s = 1; s <= 60; s++)
            {
                var c = new City(s * 7919);
                Assert.AreEqual(3, c.Marks.Distinct().Count());
                float last = 0f;
                for (int m = 0; m < 3; m++)
                {
                    var b = c.Blocks[c.Marks[m]];
                    Assert.AreEqual(m + 1, b.Mark);
                    Assert.Greater(b.Middle.y, last, "from the nearest to the farthest");
                    Assert.IsFalse(c.Stepped(c.Marks[m]));
                    Assert.Less(b.Top, Rules.Floor - b.Middle.y / 6.5f + 6f, $"town {s}, roof {m + 1}: a good plane gets there");
                    Assert.Less(Mathf.Abs(b.Middle.x) / b.Middle.y, Mathf.Tan(Rules.AimWide * Mathf.Deg2Rad));
                    last = b.Middle.y;
                }
                foreach (var b in c.Blocks) Assert.IsTrue(b.Size.x > 5f && b.Size.y > 5f && b.Max.y > b.Min.y + 2f, $"{b.Min} {b.Max}");
            }
        }

        [Test]
        public void NoAirIsLostAndNoneGoesThroughWalls()
        {
            for (int s = 1; s <= 3; s++)
            {
                var c = new City(s);
                var w = new Wind(c, s);
                Assert.Less(w.Leak(), 0.01f);
                float open = w.Feel(new Vector3(0f, 130f, 250f), 0f, false).Move.magnitude;
                Assert.AreEqual(w.Speed * Rules.Big, open, w.Speed * Rules.Big * 0.4f);
                foreach (var b in c.Blocks.Skip(1).Where(b => !b.OnTop && Mathf.Min(b.Size.x, b.Size.y) > 26f && b.Top > 20f).Take(12))
                    Assert.Less(w.Feel(new Vector3(b.Middle.x, b.Top * 0.4f, b.Middle.y), 0f, false).Move.magnitude, open * 0.3f, "inside");
            }
        }

        [Test]
        public void WindClimbsTheFrontOfATowerAndIsRoughBehindIt()
        {
            int up = 0, all = 0;
            for (int s = 1; s <= 6; s++)
            {
                var c = new City(s);
                var w = new Wind(c, s);
                foreach (var b in c.Blocks.Where(b => b.Top > 50f && Mathf.Abs(b.Middle.x) < 200f && b.Middle.y > -60f))
                {
                    float half = 0.5f * (Mathf.Abs(w.Way.x) * b.Size.x + Mathf.Abs(w.Way.z) * b.Size.y) + 7f;
                    Vector3 front = new Vector3(b.Middle.x, b.Top - 6f, b.Middle.y) - w.Way * half;
                    // Not in the lee of another one.
                    if (c.Blocks.Any(o => o.Top > b.Top * 0.6f && Enumerable.Range(0, 12).Any(k => o.Over(front.x - w.Way.x * k * 8f, front.z - w.Way.z * k * 8f, 4f)))) continue;
                    all++;
                    if (w.Feel(front, 0f, false).Move.y > 0.05f) up++;
                }
            }
            Assert.Greater(all, 10);
            Assert.Greater(up, all * 0.7f);
        }

        [Test]
        public void WarmRoofsLift()
        {
            var g = new Game(4);
            var hot = g.City.Blocks.First(b => b.Hot);
            // It leans over with the wind, so the best of it isn't quite above the roof.
            float best = Enumerable.Range(-6, 13).SelectMany(x => Enumerable.Range(-6, 13).Select(z => g.Wind.Feel(new Vector3(hot.Middle.x + x * 4f, hot.Top + 30f, hot.Middle.y + z * 4f), 0f, false).Move.y)).Max();
            Assert.Greater(best, 2.5f);
        }

        // ---------------------------------------------------------------- the round

        [Test]
        public void KeysGoThroughTheRowsAndTheMouseGoesStraightThere()
        {
            var g = new Game(1);
            Run(g, 0.1f, new Pad { Row = 1 });
            Assert.AreEqual(1, g.Seats[0].Row);
            Run(g, 0.1f, new Pad { Change = 1 });
            Assert.AreEqual(Design.First.Wings + 1, g.Seats[0].Design.Wings);
            Run(g, 0.1f, new Pad { Point = 4, Set = 9 });
            Assert.AreEqual(8, g.Seats[0].Design.Flaps);
            Run(g, 0.1f, new Pad { Change = 1 });
            Assert.AreEqual(8, g.Seats[0].Design.Flaps, "no farther than the last step");
            Assert.IsTrue(g.Seats[1].Design.Same(Design.First), "the other plane is left alone");
            Run(g, 0.1f, new Pad { Act = true });
            Run(g, 0.1f, new Pad { Change = -1 });
            Assert.AreEqual(8, g.Seats[0].Design.Flaps, "done is done");
            Run(g, 0.1f, new Pad { Act = true });
            Assert.IsFalse(g.Seats[0].Done, "until they say it isn't");
        }

        [Test]
        public void WhoeverHoldsOnThrowsHarderButForTooLongTheirHandShakes()
        {
            var weak = Ready(2, Glider, Glider); Throw(weak, 0.2f);
            var strong = Ready(2, Glider, Glider); Throw(strong, 1.2f);
            Assert.Less(weak.Seats[0].Toss.Power, 0.5f);
            Assert.AreEqual(1f, strong.Seats[0].Toss.Power, 0.01f);
            Assert.Greater(strong.Planes[0].Body.Vel.magnitude, weak.Planes[0].Body.Vel.magnitude * 1.5f);
            Assert.AreEqual(0f, strong.Seats[0].Toss.Yaw, 0.01f);
            float worst = 0f;
            for (float t = 0f; t < 1f; t += 0.13f) { var late = Ready(2, Glider, Glider); Throw(late, 3f + t); worst = Mathf.Max(worst, Mathf.Abs(late.Seats[0].Toss.Yaw)); }
            Assert.Greater(worst, 3f);
        }

        [Test]
        public void AKeyStillDownFromFoldingThrowsNothing()
        {
            var g = new Game(2);
            g.Step(new Pad { Act = true, Hold = true }, new Pad { Act = true });
            Run(g, 3f, new Pad { Hold = true });
            Assert.IsFalse(g.Seats[0].Winding);
            Run(g, 0.1f);
            Run(g, 0.1f, new Pad { Hold = true });
            Assert.IsTrue(g.Seats[0].Winding);
        }

        [Test]
        public void ARoundEndsByItselfEvenIfNobodyDoesAnything()
        {
            var g = new Game(9);
            float t = 0f;
            for (; g.Phase != Phase.Tally && t < 200f; t += Rules.Dt) g.Step(default, default);
            Assert.AreEqual(Phase.Tally, g.Phase);
            Assert.IsTrue(g.Winner == 0 || g.Winner == 1);
            Assert.AreEqual(Rules.LatePower, g.Seats[0].Toss.Power, 0.001f);
            g.Moments.Clear();
            Run(g, Rules.TallySeconds);
            Assert.AreEqual(Score.Rows, g.Moments.Count(m => m.Kind == Happening.Counted));
            Assert.AreEqual(1, g.Moments.Count(m => m.Kind == Happening.Won));
        }

        [Test]
        public void TheHigherScoreWins()
        {
            for (int s = 1; s <= 4; s++)
            {
                var g = Ready(s, Glider, Design.First);
                Throw(g, 0.35f);
                for (float t = 0f; g.Phase != Phase.Tally && t < 100f; t += Rules.Dt) g.Step(default, default);
                Assert.AreEqual(g.Score(0).Total > g.Score(1).Total ? 0 : 1, g.Winner);
                Assert.AreEqual(g.Score(0).Distance + g.Score(0).Air + g.Score(0).Landing + g.Score(0).Tricks, g.Score(0).Total);
            }
        }

        [Test]
        public void AMarkedRoofIsWorthMoreAndItsRingTwiceThat()
        {
            var g = new Game(6);
            int at = g.City.Marks[1];
            var b = g.City.Blocks[at];
            var p = new Plane { State = State.Down, Ground = Ground.Roof, On = at + 1, Body = new Body { At = new Vector3(b.Middle.x, b.Top, b.Middle.y) } };
            Assert.AreEqual(Rules.Marked[1] * Rules.Bullseye, Score.Of(p, g.City).Landing);
            p.Body.At.x += Rules.Ring + 1f;
            Assert.AreEqual(Rules.Marked[1], Score.Of(p, g.City).Landing);
            p.On = 1 + Enumerable.Range(1, 50).First(i => g.City.Blocks[i].Mark == 0);
            Assert.AreEqual(Rules.RoofPoints, Score.Of(p, g.City).Landing);
            p.Ground = Ground.Water; p.On = 0;
            Assert.AreEqual(0, Score.Of(p, g.City).Landing);
        }

        [Test]
        public void PlanesEndUpOnThingsAndNeverInsideThem()
        {
            var r = new System.Random(3);
            for (int s = 1; s <= 4; s++)
            {
                var g = new Game(s * 31);
                for (int n = 0; n < 8; n++)
                {
                    var p = Fly(g, Of(r.Next(3), r.Next(9), r.Next(3, 8), r.Next(1, 6), r.Next(2, 6), r.Next(4)), r.Next(-45, 45), r.Next(-20, 30), (float)r.NextDouble());
                    Vector3 at = p.Body.At;
                    Assert.IsFalse(float.IsNaN(at.x + at.y + at.z));
                    foreach (var b in g.City.Blocks) Assert.IsFalse(b.Over(at.x, at.z) && at.y < b.Top - 0.01f && at.y > b.Min.y, $"round {s} plane {n} at {at}");
                    if (p.State == State.Down) Assert.AreNotEqual(Ground.None, p.Ground);
                    if (p.Ground == Ground.Roof) Assert.AreEqual(g.City.Blocks[p.On - 1].Top, at.y, 0.1f);
                }
            }
        }

        [Test]
        public void AGoodPlaneBeatsABadOneMostOfTheTime()
        {
            int good = 0, all = 0;
            for (int s = 1; s <= 10; s++)
            {
                var g = new Game(s);
                for (int yaw = -10; yaw <= 10; yaw += 20) { all++; if (Score.Of(Fly(g, Glider, yaw), g.City).Total > Score.Of(Fly(g, Design.First, yaw), g.City).Total) good++; }
            }
            Assert.Greater(good, all * 0.75f);
        }

        // ---------------------------------------------------------------- gusts

        /// <summary>A plane in calm weather, with or without this gust after two seconds, and so many seconds later.</summary>
        static Plane Nudged(Design d, Vector2 push, float after)
        {
            var craft = new Craft(d);
            var p = Flier.Throw(new Vector3(0f, 100f, 0f), 0f, 4f, 0.4f);
            for (int i = 0; i < 480; i++) Flier.Step(ref p, craft, null, null, 0f, Rules.Dt, true, 0, null);
            var way = Puff.Seen(push, p.Body);
            for (int i = 1; i * Rules.Dt <= after; i++) Flier.Step(ref p, craft, null, null, 0f, Rules.Dt, true, 0, null, Puff.Blows(way, i * Rules.Dt));
            return p;
        }

        [Test]
        public void AGustNudgesAnyGoodPlaneWhereItBlowsAndNoFarther()
        {
            foreach (var d in new[] { Glider, Dart, Of(0, 7, 5, 2, 4, 2), Of(2, 7, 5, 2, 4, 2), Of(1, 4, 5, 3, 4, 2) })
            {
                Vector3 At(Vector2 push) => Nudged(d, push, 2f).Body.At;
                float Turned(Vector2 push) { var v = Nudged(d, push, 2f).Body.Vel; return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; }
                var none = At(Vector2.zero);
                Assert.Greater(At(Vector2.right).x, none.x + 3f);
                Assert.Less(At(Vector2.left).x, none.x - 3f);
                Assert.Greater(At(Vector2.up).y, none.y + 0.7f);
                Assert.Less(At(Vector2.down).y, none.y - 3f);
                Assert.That(Turned(Vector2.right), Is.InRange(8f, 75f), "a nudge, not a steering wheel");
                Assert.AreEqual(Turned(Vector2.right), -Turned(Vector2.left), 1f, "the same to both sides");
                Assert.Less((At(Vector2.right * 50f) - At(Vector2.right)).magnitude, 0.01f, "nobody can blow harder than that");
            }
        }

        [Test]
        public void BlowingUpNeverKeepsAPlaneUpThere()
        {
            var g = Ready(5, Glider, Glider);
            Throw(g, 0.35f);
            for (int i = 0; i < 240 * 20; i++) { g.Step(new Pad { Blow = Vector2.up }, default); }
            Assert.Greater(g.Seats[0].Breath.Blown, 6);
            Assert.Less(g.Planes[0].Body.At.y, Rules.Floor - 10f);
            Assert.AreEqual(0f, Nudged(Glider, Vector2.up, 2f).Climbed, "and what it gains that way is no trick");
        }

        [Test]
        public void ThereAreOnlySoManyGustsAndTheyComeBack()
        {
            var g = Ready(3, Glider, Glider);
            Run(g, 0.1f, new Pad { Blow = Vector2.right });
            Assert.AreEqual(0, g.Seats[0].Breath.Blown, "it is still in the hand");
            Throw(g, 0.3f);
            Run(g, Rules.GustDeaf + 0.1f);
            g.Moments.Clear();
            for (int i = 0; i < Rules.Gusts + 2; i++) Run(g, Rules.GustGap + 0.02f, new Pad { Blow = Vector2.right });
            Assert.AreEqual(Rules.Gusts, g.Seats[0].Breath.Blown);
            Assert.AreEqual(Rules.Gusts, g.Moments.Count(m => m.Kind == Happening.Blown && m.Who == 0));
            Assert.AreEqual(2, g.Moments.Count(m => m.Kind == Happening.Breathless));
            Assert.AreEqual(0, g.Seats[1].Breath.Blown, "each has their own");
            Run(g, Rules.GustRefill);
            Run(g, 0.1f, new Pad { Blow = Vector2.left });
            Assert.AreEqual(Rules.Gusts + 1, g.Seats[0].Breath.Blown);
        }

        [Test]
        public void ABotThatBlowsFliesBetter()
        {
            float with = 0f, without = 0f;
            for (int s = 1; s <= 3; s++)
                foreach (bool blows in new[] { true, false })
                {
                    var g = Ready(s * 37, Glider, Glider);
                    var bot = new Brain(g, 1, 1f, s);
                    Throw(g, 0.35f);
                    while (g.Phase == Phase.Air) { var pad = bot.Think(); g.Step(default, blows ? pad : default); }
                    if (blows) { with += g.Score(1).Total; Assert.Greater(g.Seats[1].Breath.Blown, 2); } else without += g.Score(1).Total;
                }
            Assert.Greater(with, without + 100f);
        }

        [Test]
        public void AJoinersGustsCountFromWhenTheyBlewThem()
        {
            const int late = 24; // steps each way
            var host = Ready(77, Glider, Glider);
            Throw(host, 0.3f);
            host.Remote = true;
            var joiner = new Follower();
            var tape = new Tape();
            var down = new Queue<float[]>();
            var up = new Queue<float[]>();
            var heard = new List<Moment>();
            var there = new Dictionary<int, Vector3>();
            int seen = 0, told = 0;
            float jump = 0f, apart = 0f;
            for (int i = 0; host.Phase == Phase.Air && i < 240 * 90; i++)
            {
                if (i % 8 == 0) down.Enqueue((float[])Follower.Write(host, tape, true, true).Clone());
                if (i % 8 == 0 && down.Count > late / 8) joiner.Receive(down.Dequeue());
                if (up.Count >= late / 4) Follower.Hear(up.Dequeue(), host);
                host.Step(new Pad { Blow = i % 1500 == 900 ? Vector2.right : Vector2.zero }, default);
                told += host.Moments.Count(m => m.Kind == Happening.Blown && m.Who == 1);
                host.Moments.Clear();
                there[host.Tick] = host.Planes[1].Body.At;
                if (i % 4 != 0) continue;
                var was = joiner.Game.Planes[1];
                int tick = joiner.Game.Tick;
                var pad = new Pad { Blow = i % 700 == 300 ? Vector2.left : i % 700 == 500 ? Vector2.down : Vector2.zero };
                joiner.Run(4 * Rules.Dt, ref pad);
                if (joiner.Ready && joiner.Game.Phase == Phase.Air) up.Enqueue(joiner.Send());
                if (i < 200) { joiner.Happened.Clear(); continue; }
                heard.AddRange(joiner.Happened); joiner.Happened.Clear();
                var now = joiner.Game.Planes[1];
                if (was.State == State.Fly && now.State == State.Fly) jump = Mathf.Max(jump, (now.Body.At - was.Body.At - now.Body.Vel * ((joiner.Game.Tick - tick) * Rules.Dt * Rules.Pace)).magnitude);
                // Long enough after the last gust for the host to know of it.
                tick = joiner.Game.Tick;
                if (now.State != State.Fly || joiner.Game.Seats[1].Breath.Blown != host.Seats[1].Breath.Blown || tick - host.Seats[1].Breath.Last.Tick < 80 || !there.TryGetValue(tick, out var at)) continue;
                apart = Mathf.Max(apart, (now.Body.At - at).magnitude); seen++;
            }
            Assert.Greater(host.Seats[1].Breath.Blown, 4);
            Assert.AreEqual(host.Seats[1].Breath.Blown, joiner.Game.Seats[1].Breath.Blown);
            Assert.AreEqual(host.Seats[1].Breath.Blown, told, "the host hears each of them once");
            Assert.AreEqual(host.Seats[1].Breath.Blown, heard.Count(m => m.Kind == Happening.Blown && m.Who == 1));
            Assert.AreEqual(host.Seats[0].Breath.Blown, heard.Count(m => m.Kind == Happening.Blown && m.Who == 0));
            Assert.Greater(seen, 50);
            Assert.Less(apart, 0.01f, "both fly the same way");
            Assert.Less(jump, 0.35f, "their own plane never jumps on their screen");
        }

        [Test]
        public void AJoinerCantBlowMoreThanTheyHave()
        {
            var host = Ready(8, Glider, Glider);
            Throw(host, 0.3f);
            host.Remote = true;
            Run(host, 2f);
            float[] Words(int tick, Vector3 way) { var d = new float[24]; d[0] = 8; d[1] = (int)Phase.Air; d[20] = tick; d[21] = way.x; d[22] = way.y; d[23] = way.z; return d; }
            Follower.Hear(Words(host.Tick - 300, Vector3.up), host);
            Follower.Hear(Words(host.Tick + 5000, Vector3.up), host);
            Assert.AreEqual(0, host.Seats[1].Breath.Blown, "not that long ago, and not in the future");
            Follower.Hear(Words(host.Tick - 20, Vector3.up * 1000f), host);
            Assert.AreEqual(1, host.Seats[1].Breath.Blown);
            Assert.LessOrEqual(host.Seats[1].Breath.Last.Way.magnitude, 1.001f);
            for (int i = 0; i < 240; i++) { Follower.Hear(Words(host.Tick, Vector3.up), host); host.Step(default, default); }
            Assert.LessOrEqual(host.Seats[1].Breath.Blown, Rules.Gusts);
        }

        // ---------------------------------------------------------------- the bot, and online

        [Test]
        public void ABetterBotFliesBetter()
        {
            float Play(float skill, int s)
            {
                var g = new Game(s);
                var bot = new Brain(g, 1, skill, s);
                for (float t = 0f; !g.Thrown(1) && t < 90f; t += Rules.Dt) g.Step(new Pad { Act = t == 0f }, bot.Think());
                Assert.IsTrue(g.Thrown(1) && g.Seats[1].Toss.Tick * Rules.Dt < 75f);
                var toss = g.Seats[1].Toss;
                return Score.Of(Fly(g, g.Seats[1].Design, toss.Yaw, toss.Pitch, toss.Power, 1), g.City).Total;
            }
            float easy = 0f, hard = 0f;
            for (int s = 1; s <= 6; s++) { easy += Play(0f, s) / 6f; hard += Play(1f, s) / 6f; }
            Assert.Greater(hard, easy + 80f);
        }

        [Test]
        public void TheSameStartIsTheSameFlight()
        {
            Assert.AreEqual(Fly(new Game(11), Glider, 5f).Body.At, Fly(new Game(11), Glider, 5f).Body.At);
            Assert.AreNotEqual(Fly(new Game(11), Glider, 5f).Body.At, Fly(new Game(12), Glider, 5f).Body.At);
        }

        [Test]
        public void AJoinerWithASlowLineFoldsAndThrowsOnTheirOwnScreenAndSeesTheSameFlights()
        {
            const int late = 24; // steps each way: a tenth of a second
            var host = new Game(77) { Remote = true };
            var joiner = new Follower();
            var tape = new Tape();
            var down = new Queue<float[]>();
            var up = new Queue<float[]>();
            var pad = new Pad();
            var heard = new List<Moment>();
            Plane mine = default;
            float apart = 0f;
            for (int i = 0; i < 240 * 100 && host.Phase != Phase.Tally; i++)
            {
                var one = new Pad();
                if (i == 700) one.Act = true;
                if (i > 1500 && i < 1600) one.Hold = true;
                if (i % 8 == 0) down.Enqueue((float[])Follower.Write(host, tape, true, true).Clone());
                if (i % 8 == 0 && down.Count > late / 8) joiner.Receive(down.Dequeue());
                if (up.Count >= late / 4) { var words = up.Dequeue(); Follower.Hear(words, host); }
                // The joiner makes a glider in a few presses, says it is done, and throws.
                if (joiner.Running && i % 30 == 0 && i < 690)
                {
                    var s = joiner.Game.Seats[1];
                    for (int k = 0; k < Design.Knobs; k++)
                        if (s.Design[k] != Glider[k]) { if (s.Row != k) pad.Row = k > s.Row ? 1 : -1; else pad.Change = Glider[k] > s.Design[k] ? 1 : -1; break; }
                }
                if (i == 800) pad.Act = true;
                pad.Hold = i > 1700 && i < 1800;
                joiner.Run(Rules.Dt, ref pad);
                host.Step(one, default);
                heard.AddRange(joiner.Happened); joiner.Happened.Clear();
                if (i % 4 == 0) up.Enqueue(joiner.Send());
                if (i == 1790) Assert.IsTrue(joiner.Game.Seats[1].Winding);
                if (i == 1802) { Assert.IsTrue(joiner.Game.Thrown(1), "at once, on their own screen"); Assert.IsFalse(host.Thrown(1)); }
                if (i > 2100 && joiner.Game.Tick >= host.Tick && host.Planes[1].State == State.Fly && joiner.Game.Tick == host.Tick)
                {
                    mine = joiner.Game.Planes[1];
                    apart = Mathf.Max(apart, (mine.Body.At - host.Planes[1].Body.At).magnitude);
                }
            }
            Assert.IsTrue(host.Seats[1].Design.Same(Glider));
            Assert.AreEqual(joiner.Game.Seats[1].Toss.Tick, host.Seats[1].Toss.Tick);
            Assert.Less(apart, 0.01f);
            Assert.AreEqual(1, heard.Count(m => m.Kind == Happening.Thrown && m.Who == 1));
            Assert.AreEqual(1, heard.Count(m => m.Kind == Happening.Thrown && m.Who == 0));
            Assert.AreEqual(1, heard.Count(m => m.Kind == Happening.Landed && m.Who == 0));
            Assert.AreEqual(1, heard.Count(m => m.Kind == Happening.Landed && m.Who == 1));
            Assert.IsTrue(heard.Any(m => m.Kind == Happening.Opened));
        }

        [Test]
        public void NonsenseFromAJoinerIsNotBelieved()
        {
            var host = new Game(5) { Remote = true };
            var words = new float[24];
            words[0] = 5; words[2] = 99; words[3] = -4; words[8] = 70;
            Follower.Hear(words, host);
            host.Step(default, default);
            Assert.AreEqual(2, host.Seats[1].Design.Paper);
            Assert.AreEqual(0, host.Seats[1].Design.Wings);
            Assert.Less(host.Seats[1].Row, Design.Knobs);
            words[2] = float.NaN;
            Follower.Hear(words, host);
            Follower.Hear(new float[3], host);
            Follower.Hear(null, host);
            Assert.AreEqual(2, host.Seats[1].Design.Paper);
        }
    }
}
