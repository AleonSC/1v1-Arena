using System;
using System.Collections.Generic;
using System.Linq;
using Loops.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Loops.Tests
{
    public class LoopsTests
    {
        static readonly Stick Nothing = default;

        /// <summary>Straight there, and stop. Holds on to whatever is there if asked to.</summary>
        static Stick To(Voyage v, int who, float x, float z, bool use = false)
        {
            Vector2 way = new Vector2(x, z) - v.Live[who].At;
            bool there = way.magnitude < 0.12f;
            return Stick.From(there ? Vector2.zero : new Vector2(0f, Mathf.Min(1f, way.magnitude * 6f)), there ? v.Live[who].Yaw : Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, use && way.magnitude < 1.5f ? 2 : 0);
        }

        static Stick Hold(Voyage v, int who, Kind kind, int side) { var at = Deck.At(Deck.Station(kind, side), 0); return To(v, who, at.x, at.y, kind != Kind.Plate); }

        static void Run(Voyage v, float until, Func<Stick> red = null, Func<Stick> blue = null, Action each = null)
        {
            while (v.Phase == Phase.Run && v.Time < until) { v.Step(red?.Invoke() ?? Nothing, blue?.Invoke() ?? Nothing); each?.Invoke(); }
        }

        /// <summary>On to the next loop.</summary>
        static void Next(Voyage v)
        {
            int loop = v.Loop;
            while (v.Loop == loop && !v.Over) v.Step(Nothing, Nothing);
        }

        /// <summary>A match without fires or a tank to run into would be easier to test, so this finds one where they're out of the way for a run at full speed.</summary>
        static Voyage Calm()
        {
            for (int seed = 1; seed < 4000; seed++)
            {
                var t = new Trouble(seed);
                bool fine = true;
                for (float s = 3.4f; s < 4.9f; s += 0.1f) fine &= !t.Burns(0, s);
                for (float s = 6.5f; s < 8f; s += 0.1f) fine &= Mathf.Abs(t.Tank(s) + Deck.LaneX) > 1.3f;
                if (fine) return new Voyage(seed);
            }
            throw new Exception("No calm match");
        }

        /// <summary>At the very start of a loop: red begins it somewhere else, and so do the selves who did.</summary>
        static void Begin(Voyage v, Vector2 at)
        {
            Assert.AreEqual(0, v.T);
            v.Live[0].At = at;
            for (int i = 0; i < v.Loop - 1; i++) v.Past[0][i].At = v.Past[0][i].Notes[0].At;
        }

        static int Count(Voyage v, Ev kind) => v.Events.Count(e => e.Kind == kind);

        // ---------------------------------------------------------------- the ship

        [Test]
        public void BothSidesOfTheShipAreTheSame()
        {
            for (int i = 0; i < Deck.Stations; i += 2)
                for (int slot = 0; slot < Deck.Slots; slot++)
                {
                    Vector2 red = Deck.At(i, slot), blue = Deck.At(i + 1, slot);
                    Assert.AreEqual(-red.x, blue.x, 1e-5f); Assert.AreEqual(red.y, blue.y, 1e-5f);
                    Assert.Less(Mathf.Abs(red.x), Deck.HalfWide);
                }
            Assert.AreEqual(-Deck.Bunk(0).x, Deck.Bunk(1).x);
        }

        [Test]
        public void NobodyGetsThroughAShutDoor([Values(0, 1)] int who)
        {
            var v = new Voyage(3);
            float s = Deck.Sign(who);
            Func<Stick> go = () => To(v, who, s * Deck.LaneX, 40f);
            Run(v, 8f, who == 0 ? go : null, who == 1 ? go : null, () => Assert.Less(v.Live[who].At.y, Deck.DoorZ - Deck.WallHalf - Rules.Radius + 0.01f));
        }

        [Test]
        public void AloneNobodyGetsThroughADoorTheyOpened()
        {
            var v = new Voyage(3);
            Run(v, 4f, () => Hold(v, 0, Kind.Lever, 0));
            Assert.AreEqual(1f, v.Open[0]);
            Run(v, 9f, () => To(v, 0, -Deck.LaneX, 20f));
            Assert.Less(v.Live[0].At.y, Deck.DoorZ);
        }

        [Test]
        public void TheOtherOneCanGoThroughAnOpenDoor()
        {
            var v = new Voyage(3);
            Run(v, 5f, () => Hold(v, 0, Kind.Lever, 0), () => To(v, 1, -Deck.LaneX, v.Live[1].At.x < 0f ? 19f : 15f));
            Assert.Greater(v.Live[1].At.y, Deck.DoorZ + 0.5f);
        }

        [Test]
        public void WithoutABridgeTheyFallAndClimbBackOut()
        {
            var v = Later(0);
            v.Live[0].At = new Vector2(-Deck.LaneX, 28f);
            Run(v, v.Time + 1f, () => To(v, 0, -Deck.LaneX, 40f));
            Assert.AreEqual(Act.Fall, v.Live[0].Act);
            Assert.AreEqual(1, Count(v, Ev.Fall));
            Run(v, v.Time + Rules.Falls + 0.1f);
            Assert.AreEqual(Act.Run, v.Live[0].Act);
            Assert.Less(v.Live[0].At.y, Deck.GapFrom);
        }

        static Voyage Later(int seed) { var v = seed == 0 ? Calm() : new Voyage(seed); Run(v, 1f); v.Events.Clear(); return v; }

        [Test]
        public void ThePlateAndTheShutterDontHelpWhoeverHoldsThem()
        {
            var v = Later(0);
            v.Live[0].At = Deck.At(Deck.Station(Kind.Plate, 0), 0);
            Run(v, v.Time + 2f);
            Assert.AreEqual(1f, v.Open[Deck.Station(Kind.Plate, 0)]);
            Run(v, v.Time + 1.5f, () => To(v, 0, -Deck.LaneX, 40f));
            Assert.AreEqual(1, Count(v, Ev.Fall));

            v = Later(0);
            v.Live[0].At = new Vector2(-Deck.HoldX, 44.4f);
            Run(v, v.Time + 1.5f, () => Hold(v, 0, Kind.Shutter, 0));
            Assert.AreEqual(1f, v.Open[Deck.Station(Kind.Shutter, 0)]);
            bool pushed = false;
            Run(v, v.Time + 3f, () => { var s = To(v, 0, -Deck.LaneX, 50f); s.Shove = pushed = !pushed; return s; }); // a lunge doesn't do it either
            Assert.Less(v.Live[0].At.y, Deck.ShutterZ);
        }

        [Test]
        public void WithoutGravityTheHoleDoesntMatter()
        {
            var v = new Voyage(11);
            Run(v, v.Trouble.Off - 0.3f);
            v.Live[0].At = new Vector2(-Deck.LaneX, 28f);
            Run(v, v.Trouble.Off + Rules.Weightless, () => To(v, 0, -Deck.LaneX, 40f));
            Assert.Greater(v.Live[0].At.y, Deck.GapTo);
            Assert.AreEqual(0, Count(v, Ev.Fall));
        }

        [Test]
        public void TroubleComesAtTheSameMomentInEveryLoop()
        {
            var v = new Voyage(21);
            List<(Ev, int)> Loop() { var a = new List<(Ev, int)>(); int loop = v.Loop; v.Events.Clear(); while (v.Loop == loop && v.Phase == Phase.Run) { v.Step(Nothing, Nothing); foreach (var e in v.Events) if (e.Kind == Ev.Fire || e.Kind == Ev.Off || e.Kind == Ev.On) a.Add((e.Kind, v.T)); v.Events.Clear(); } return a; }
            var one = Loop();
            Next(v);
            var two = Loop();
            Assert.Greater(one.Count, 8);
            Assert.AreEqual(one, two);
        }

        [Test]
        public void FireAndTheTankKnockThemDown()
        {
            var v = new Voyage(5);
            float at = 0f;
            while (!v.Trouble.Burns(0, at)) at += 0.05f;
            Run(v, at + 0.1f);
            v.Live[0].At = new Vector2(-1f, Deck.FireZ0); v.Live[0].Safe = 0f;
            v.Step(Nothing, Nothing); v.Step(Nothing, Nothing);
            Assert.AreEqual(Act.Down, v.Live[0].Act);

            v = new Voyage(5);
            at = 2f;
            while (Mathf.Abs(v.Trouble.TankSpeed(at)) < 2.5f) at += 0.02f;
            Run(v, at);
            v.Live[1].At = new Vector2(v.Trouble.Tank(at) + Mathf.Sign(v.Trouble.TankSpeed(at)) * 0.95f, Deck.TankZ);
            for (int i = 0; i < 12; i++) v.Step(Nothing, Nothing);
            Assert.AreEqual(Act.Down, v.Live[1].Act);
        }

        // ---------------------------------------------------------------- the loop

        [Test]
        public void APastSelfDoesItAllAgain()
        {
            var v = new Voyage(8);
            var brain = new Brain(1f, 4);
            var path = new List<Note>();
            Run(v, Rules.Loop, () => brain.Think(v, 0), null, () => path.Add(v.Live[0].Written));
            Next(v);
            Assert.AreEqual(2, v.Loop);
            for (int t = 0; t < Rules.Ticks && v.Past[0][0].On; t++)
            {
                v.Step(Nothing, Nothing);
                Assert.AreEqual(path[t].At, v.Past[0][0].At, "step " + t);
                Assert.AreEqual(path[t].Act, v.Past[0][0].Act, "step " + t);
            }
            Assert.IsTrue(v.Past[0][0].On);
            Assert.AreEqual(Rules.Ticks, v.T);
        }

        [Test]
        public void AnEarlierSelfHoldsTheDoorForALaterOne()
        {
            var v = Calm();
            Run(v, 6f, () => Hold(v, 0, Kind.Lever, 0));
            Next(v);
            Run(v, 5f, () => To(v, 0, -Deck.LaneX, 19f));
            Assert.Greater(v.Live[0].At.y, Deck.DoorZ + 1f);
        }

        /// <summary>Red holds the lever for so long in the first loop.</summary>
        static Voyage Second(float held = 6f)
        {
            var v = Calm();
            Run(v, held, () => Hold(v, 0, Kind.Lever, 0));
            Next(v);
            v.Events.Clear();
            return v;
        }

        /// <summary>Blue runs up to the one at red's lever and pushes them.</summary>
        static Func<Stick> Shoves(Voyage v) => () =>
        {
            Vector2 at = Deck.At(0, 0), to = at - v.Live[1].At;
            return to.magnitude > 1.0f ? To(v, 1, at.x, at.y) : Stick.From(Vector2.zero, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, v.T % 2);
        };

        [Test]
        public void NothingStopsAPastSelf()
        {
            var v = Second(18f);
            Run(v, 10f, null, Shoves(v));
            Assert.Greater(Count(v, Ev.Shove), 2);
            Assert.AreEqual(Act.Hold, v.Past[0][0].Act);
            Assert.AreEqual(1f, v.Open[0]);
            // Whatever the two of them do: at any moment everything is at least as far open as it was in the loop before. So whoever got
            // through once always will
            for (int seed = 1; seed < 14; seed++)
            {
                v = new Voyage(seed);
                Brain a = new Brain(1f, seed), b = new Brain(0.4f, seed + 50);
                var was = new float[Rules.Ticks + 1][];
                while (!v.Over)
                {
                    int t = v.T;
                    v.Step(a.Think(v, 0), b.Think(v, 1)); v.Events.Clear();
                    if (v.T != t + 1) continue; // the film runs back, or time flies
                    if (was[v.T] != null) for (int i = 0; i < Deck.Stations; i++) Assert.GreaterOrEqual(v.Open[i], was[v.T][i] - 1e-4f, "station " + i + " in loop " + v.Loop + " at " + v.Time);
                    was[v.T] = (float[])v.Open.Clone();
                }
            }
        }

        /// <summary>Red pushes somebody who isn't there, so many times, 7 seconds into the first loop.</summary>
        static Voyage Trapped(int pushes)
        {
            var v = Calm();
            Run(v, 7f, () => To(v, 0, 0f, 8f));
            int done = 0;
            Run(v, Rules.Loop, () => { bool push = done < pushes && v.Live[0].Act == Act.Run && v.Live[0].Wait <= 0f && v.T % 2 == 0; if (push) done++; return push ? Stick.From(Vector2.zero, 90f * (done % 2 * 2 - 1), 1) : Nothing; });
            Next(v);
            v.Events.Clear();
            return v;
        }

        [Test]
        public void APushStaysBehindAsAnAmbush()
        {
            var v = Trapped(1);
            for (int loop = 2; loop < 4; loop++)
            {
                float seen = -1f, hit = -1f;
                Run(v, 9f, null, () => To(v, 1, 1.2f, 8f), () => { if (seen < 0f && v.Past[0][0].Aims) { seen = v.Time; Assert.IsTrue(v.Past[0][0].Covers(v.Live[1].At)); } if (hit < 0f && v.Live[1].Act == Act.Down) hit = v.Time; });
                Assert.AreEqual(7f, hit, 0.4f, "loop " + loop);
                Assert.Greater(hit - seen, 0.9f, "the floor shows it in time");
                Assert.IsTrue(v.Events.Any(e => e.Kind == Ev.Hit && e.Who == 1 && e.N == 1));
                Next(v); v.Events.Clear();
            }
        }

        [Test]
        public void EveryPushStaysBehind()
        {
            var v = Trapped(8);
            int aims = 0, all = 0; bool was = false, on = false;
            Run(v, Rules.Loop, null, null, () => { var s = v.Past[0][0]; bool a = s.Shoves && s.Aims, b = s.Shoves; if (a && !was) aims++; if (b && !on) all++; was = a; on = b; });
            Assert.Greater(all, 4);
            Assert.AreEqual(all, aims);
        }

        [Test]
        public void TheOtherOnesEchoesOpenDoorsToo()
        {
            var v = Second(6f); // red held it
            Run(v, 6f, null, () => To(v, 1, -Deck.LaneX, v.Live[1].At.x < -0.9f ? 20f : 15f));
            Assert.Greater(v.Live[1].At.y, Deck.DoorZ + 1f);
        }

        [Test]
        public void BeingKnockedDownIsPartOfTheStory()
        {
            // Blue knocks red down while red is really there. Afterwards that's simply what happens
            var v = Calm();
            Run(v, 8f, () => Hold(v, 0, Kind.Lever, 0), Shoves(v));
            Assert.GreaterOrEqual(Count(v, Ev.Hit), 1);
            Next(v);
            v.Events.Clear();
            int down = 0;
            Run(v, 8f, null, null, () => { if (v.Past[0][0].Act == Act.Down) down++; });
            Assert.IsTrue(v.Past[0][0].On);
            Assert.Greater(down, 60);
        }

        [Test]
        public void NobodyPushesTheirOwn()
        {
            var v = Second(18f);
            Run(v, 6f, () => { Vector2 to = Deck.At(0, 0) - v.Live[0].At; return to.magnitude > 1f ? To(v, 0, -2.6f, 12f) : Stick.From(Vector2.zero, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, v.T % 2); });
            Assert.Greater(Count(v, Ev.Shove), 1);
            Assert.IsTrue(v.Past[0][0].On);
        }

        [Test]
        public void OnceDownTheyAreSafeForAMoment()
        {
            var v = new Voyage(9);
            v.Live[1].At = v.Live[0].At + new Vector2(0f, 1f);
            Run(v, 5f, () => { Vector2 to = v.Live[1].At - v.Live[0].At; return Stick.From(new Vector2(0f, to.magnitude > 0.9f ? 1f : 0f), Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, v.T % 2); });
            Assert.LessOrEqual(Count(v, Ev.Hit), 2);
            Assert.GreaterOrEqual(Count(v, Ev.Hit), 1);
        }

        [Test]
        public void MoreOfThemTurnTheWheelFaster()
        {
            float one = Timed(1), three = Timed(3);
            Assert.AreEqual(Rules.Crank, one, 0.5f);
            Assert.Less(three, one * 0.6f);
        }

        /// <summary>How long it takes that many of red's to open the hatch.</summary>
        static float Timed(int selves)
        {
            var v = new Voyage(6);
            for (int i = 1; ; i++)
            {
                Begin(v, new Vector2(-Deck.WheelX, 60.6f));
                v.Events.Clear();
                while (i == selves) { v.Step(Hold(v, 0, Kind.Wheel, 0), Nothing); if (Count(v, Ev.Free) > 0) return v.Time; }
                Run(v, 2.5f, () => Hold(v, 0, Kind.Wheel, 0)); // not for long enough
                Next(v);
            }
        }

        // ---------------------------------------------------------------- what to do next

        /// <summary>Does what it's told and nothing else: no looking out for fires, no plans.</summary>
        static Stick Obey(Voyage v, Guide guide, int who)
        {
            var a = guide.For(v, who);
            var me = v.Live[who];
            if (a.Task == Task.Stay || a.Task == Task.Done || a.Task == Task.Far) return Stick.From(Vector2.zero, me.Yaw, me.Act == Act.Hold ? 2 : 0);
            if (a.Task == Task.Hold) return To(v, who, a.At.x, a.At.y, a.Gate != 1);
            bool front = Mathf.Abs(me.At.x - a.At.x) < 0.3f;
            return To(v, who, a.At.x, a.Task == Task.Go && front ? a.At.y + 7f : a.At.y - 0.8f);
        }

        [Test]
        public void WhoeverDoesWhatTheGuideSaysGetsAway([Values(0, 1)] int who)
        {
            int out_ = 0, loops = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var v = new Voyage(seed * 17);
                var guide = new Guide();
                while (!v.Over)
                {
                    var s = Obey(v, guide, who);
                    v.Step(who == 0 ? s : Nothing, who == 1 ? s : Nothing); v.Events.Clear();
                    guide.Watch(v);
                }
                if (v.Escaped && v.Winner == who) { out_++; loops += v.Loop; }
            }
            Assert.GreaterOrEqual(out_, 38);
            Assert.Less(loops / (float)out_, 6f);
        }

        /// <summary>Somebody who knows what to do, but takes their time: late out of the bunk, and never faster than a jog.</summary>
        [Test]
        public void ThereIsTimeEnoughForSomebodySlow([Values(0, 1)] int who)
        {
            const int all = 40;
            int out_ = 0;
            for (int seed = 1; seed <= all; seed++)
            {
                var v = new Voyage(seed * 17);
                var guide = new Guide();
                while (!v.Over)
                {
                    var s = v.Time < 2f ? Nothing : Obey(v, guide, who);
                    s.Move *= 0.7f;
                    v.Step(who == 0 ? s : Nothing, who == 1 ? s : Nothing); v.Events.Clear();
                    guide.Watch(v);
                }
                if (v.Escaped && v.Winner == who) out_++;
            }
            Assert.GreaterOrEqual(out_, all - 1);
        }

        [Test]
        public void TheGuideGoesFromTheLeverToTheDoor()
        {
            var v = Calm();
            var guide = new Guide();
            Action look = () => guide.Watch(v);
            Assert.AreEqual(Task.Hold, guide.For(v, 0).Task);
            Run(v, 4f, () => Hold(v, 0, Kind.Lever, 0), null, look);
            Assert.AreEqual(Task.Stay, guide.For(v, 0).Task);
            Assert.AreEqual(Task.Go, guide.For(v, 1).Task, "the other one can use it at once");
            Run(v, 8f, () => Hold(v, 0, Kind.Lever, 0), null, look);
            Assert.AreEqual(Task.Done, guide.For(v, 0).Task);
            Next(v); look();
            Assert.AreEqual(Task.Go, guide.For(v, 0).Task);
            Assert.AreEqual(0, guide.For(v, 0).Gate);
        }

        /// <summary>One who only pushes, in front of the first door, can't keep the other one from getting away.</summary>
        [Test]
        public void AmbushesDontStopEverything()
        {
            int out_ = 0, loops = 0, hits = 0, ambushes = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                var v = new Voyage(seed * 13);
                var guide = new Guide();
                while (!v.Over)
                {
                    var me = v.Live[0];
                    var at = new Vector2(Deck.LaneX, Deck.DoorZ - 2.4f);
                    var s = (at - me.At).magnitude > 0.6f && me.At.y < 13f ? To(v, 0, at.x, at.y) : Stick.From(Vector2.zero, me.Wait <= 0f && me.At.y > 15f ? 180f : 0f, v.T % 2);
                    v.Step(s, Obey(v, guide, 1));
                    foreach (var e in v.Events) if (e.Kind == Ev.Hit && e.Who == 1) { hits++; if (e.N < v.Loop) ambushes++; }
                    v.Events.Clear();
                    guide.Watch(v);
                }
                if (v.Escaped && v.Winner == 1) { out_++; loops += v.Loop; }
            }
            TestContext.Out.WriteLine(out_ + " of 30 out, in " + loops / (float)Mathf.Max(1, out_) + " loops, hit " + hits + " times, " + ambushes + " by echoes");
            Assert.Greater(out_, 20);
            Assert.Greater(ambushes, 30, "or it proves nothing");
        }

        // ---------------------------------------------------------------- the end

        [Test]
        public void WhoeverIsInThePodFirstWins([Values(0, 1)] int who)
        {
            var v = new Voyage(6);
            Run(v, 5f);
            v.Live[who].At = new Vector2(Deck.Sign(who) * Deck.WheelX, 60.6f);
            bool free = false;
            Func<Stick> go = () => { free |= v.Crank[who] >= 1f; return free ? To(v, who, Deck.DoorX(2, who), Mathf.Abs(v.Live[who].At.x - Deck.DoorX(2, who)) < 0.4f ? 64f : 61f) : Hold(v, who, Kind.Wheel, who); };
            Run(v, 19f, who == 0 ? go : null, who == 1 ? go : null);
            Assert.IsTrue(v.Over); Assert.IsTrue(v.Escaped);
            Assert.AreEqual(who, v.Winner);
            Assert.AreEqual(1, v.Loop);
            for (int i = 0; i < 60 * 12 && !v.Done; i++) v.Step(Nothing, Nothing);
            Assert.IsTrue(v.Done);
            Assert.AreEqual(who, v.Winner);
        }

        [Test]
        public void AfterTheLastLoopItGoesByHowFarTheyGot()
        {
            var v = new Voyage(12);
            while (!v.Over) v.Step(Nothing, v.Loop == 4 ? To(v, 1, 2f, 9f) : Nothing);
            Assert.AreEqual(Rules.Loops, v.Loop);
            Assert.IsFalse(v.Escaped);
            Assert.AreEqual(1, v.Winner);
            Assert.AreEqual(Rules.Seconds, v.Tick * Rules.Frame, 1f);
            v = new Voyage(12);
            while (!v.Over) v.Step(Nothing, Nothing);
            Assert.AreEqual(-1, v.Winner);
        }

        [Test]
        public void IfBothWaitTimeFlies()
        {
            var v = new Voyage(12);
            var wait = Stick.From(Vector2.zero, 0f, 2);
            int steps = 0;
            while (v.Phase == Phase.Run) { v.Step(wait, wait); steps++; }
            Assert.Less(steps, Rules.Ticks / 3);
            Next(v);
            steps = 0;
            while (v.Phase == Phase.Run) { v.Step(wait, Nothing); steps++; }
            Assert.AreEqual(Rules.Ticks, steps);
        }

        [Test]
        public void TheClockOnlyRunsDown()
        {
            var v = new Voyage(2);
            float last = v.Left + 0.01f;
            Assert.AreEqual(Rules.Seconds, v.Left, 0.1f);
            while (!v.Over) { v.Step(Nothing, Nothing); Assert.LessOrEqual(v.Left, last + 0.02f); last = v.Left; }
            Assert.AreEqual(0f, v.Left);
        }

        // ---------------------------------------------------------------- online

        /// <summary>Numbers that make no sense don't make it fall over. Most of what can be wrong with a word, Foresight sees to.</summary>
        [Test]
        public void NonsenseDoesNoHarm()
        {
            var v = new Voyage(31);
            var tape = new Foresight.Tape();
            v.Sync(tape.Start(true));
            foreach (float bad in new[] { 1e9f, -1e9f, 16777215f, 1234567f })
            {
                for (int i = 0; i < tape.Data.Length; i++) tape.Data[i] = bad;
                var o = new Voyage(31) { Led = 1 };
                o.Sync(tape.Start(false));
                for (int i = 0; i < 5; i++) o.Step(Nothing, Nothing);
            }
            Assert.AreEqual(0, Stick.From(new Vector2(float.NaN, 0f), 0f, 3).Buttons);
        }

        /// <summary>What a past self will do is known on both machines, as long as the words keep coming: it has been written down on both.</summary>
        [Test]
        public void TheJoinerKnowsWhatEchoesWillDo()
        {
            var v = new Voyage(41);
            Brain a = new Brain(1f, 1), b = new Brain(1f, 2);
            var tape = new Foresight.Tape();
            var o = new Voyage(41) { Led = 1 };
            int n = 0;
            while (v.Loop < 3 && !v.Over)
            {
                v.Step(a.Think(v, 0), b.Think(v, 1)); v.Events.Clear();
                if (v.Tick % 2 != 0) continue;
                v.Sync(tape.Start(true)); o.Sync(tape.Start(false));
            }
            v.Sync(tape.Start(true)); o.Sync(tape.Start(false));
            for (int i = 0; i < 60 * 20 && !v.Over; i++)
            {
                v.Step(Nothing, Nothing); o.Step(Nothing, Nothing);
                for (int p = 0; p < 2; p++) for (int s = 0; s < v.Loop - 1; s++, n++) { Assert.AreEqual(v.Past[p][s].At, o.Past[p][s].At); Assert.AreEqual(v.Past[p][s].Act, o.Past[p][s].Act); }
                for (int k = 0; k < Deck.Stations; k++) Assert.AreEqual(v.Open[k], o.Open[k], 1e-4f, "station " + k);
            }
            Assert.Greater(n, 3000);
        }

        /// <summary>The other one runs into a hole, a fire or a push: maybe they did, maybe they stopped just before it.</summary>
        [Test]
        public void WhatBecomesOfTheOtherOneOnlyTheHostSays()
        {
            for (int who = 0; who < 2; who++)
            {
                var v = Later(0);
                v.Led = 1;
                v.Live[who].At = new Vector2(-Deck.LaneX, 28f);
                Run(v, v.Time + 1f, () => To(v, 0, -Deck.LaneX, who == 0 ? 40f : 5f), () => To(v, 1, -Deck.LaneX, who == 1 ? 40f : 5f));
                Assert.AreEqual(who, Count(v, Ev.Fall));
                Assert.Less(v.Live[who].At.y, Deck.GapFrom + 0.3f, "they wait at the edge");
                v.Events.Clear();
                Self a = v.Live[1 - who], b = v.Live[who];
                a.At = new Vector2(0f, 8f); b.At = new Vector2(0f, 9f); a.Safe = b.Safe = 0f; b.Do(Act.Run);
                var push = Stick.From(Vector2.zero, 0f, 1);
                Run(v, v.Time + 0.4f, () => who == 1 ? push : Nothing, () => who == 0 ? push : Nothing);
                Assert.AreEqual(1, Count(v, Ev.Shove));
                Assert.AreEqual(who, Count(v, Ev.Hit));
            }
        }

        // ---------------------------------------------------------------- the bot

        static (int red, int blue, int escaped, float loops) Play(float red, float blue, int matches)
        {
            int r = 0, b = 0, out_ = 0, loops = 0;
            object key = new object();
            System.Threading.Tasks.Parallel.For(0, matches, i =>
            {
                var v = new Voyage(i * 131 + 7);
                Brain x = new Brain(red, i * 977 + 5), y = new Brain(blue, i * 1013 + 77);
                while (!v.Over) { v.Step(x.Think(v, 0), y.Think(v, 1)); v.Events.Clear(); }
                lock (key) { if (v.Winner == 0) r++; if (v.Winner == 1) b++; if (v.Escaped) out_++; loops += v.Loop; }
            });
            TestContext.Out.WriteLine($"{red} against {blue}: {r} to {b}, {out_} of {matches} out, {loops / (float)matches} loops");
            return (r, b, out_, loops / (float)matches);
        }

        [Test]
        public void BotsGetOutOfTheLoop()
        {
            var good = Play(1f, 1f, 60);
            Assert.Greater(good.escaped, 54);
            Assert.That(good.loops, Is.InRange(2.5f, 5f));
            var bad = Play(0f, 0f, 60);
            Assert.Greater(bad.escaped, 30);
            Assert.Greater(bad.loops, good.loops);
        }

        [Test]
        public void ABetterBotWins()
        {
            var a = Play(1f, 0f, 60);
            Assert.Greater(a.red, a.blue * 3);
            var b = Play(0f, 1f, 60);
            Assert.Greater(b.blue, b.red * 3);
        }

        [Test]
        public void NothingEverLeavesTheShip()
        {
            for (int seed = 1; seed < 12; seed++)
            {
                var v = new Voyage(seed);
                Brain a = new Brain(0.5f, seed), b = new Brain(0.2f, seed + 50);
                while (!v.Over)
                {
                    v.Step(a.Think(v, 0), b.Think(v, 1)); v.Events.Clear();
                    foreach (var s in v.All)
                    {
                        Assert.IsFalse(float.IsNaN(s.At.x + s.At.y + s.Yaw));
                        Assert.LessOrEqual(Mathf.Abs(s.At.x), Deck.HalfWide);
                        Assert.That(s.At.y, Is.InRange(0f, Deck.PodZ + 1f));
                    }
                }
            }
        }
    }
}
