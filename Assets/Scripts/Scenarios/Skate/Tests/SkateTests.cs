using System;
using System.Collections.Generic;
using System.Linq;
using Hockey.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Skate.Tests
{
    using Skate.Sim; // in here, so that it wins over Hockey.Sim where both have a Pad

    public class SkateTests
    {
        /// <summary>Somebody alone on the ice who presses when told to: given the skater, how long to wait for the next push.</summary>
        static Race Alone(Func<Race, float> wait, int seconds = 200, Func<Race, float> steer = null, int seed = 5)
        {
            var race = new Race(seed);
            race.S[1].Finished = 0f; race.S[1].S = -20f;
            int foot = 0;
            while (!race.S[0].Done && race.Time < seconds)
            {
                bool now = race.S[0].Since + Rules.Dt >= wait(race) && race.S[0].Wobble <= 0f;
                race.Step(new Pad { Left = now && foot == 0, Right = now && foot == 1, Steer = steer?.Invoke(race) ?? 0f }, default);
                if (now) foot = 1 - foot;
            }
            return race;
        }

        static Race NoIce(int seed = 5) { var r = new Race(seed); r.Ice = new Course.Patch[0]; return r; }

        /// <summary>Speed after so many seconds on a straight without thin ice.</summary>
        static float SpeedAfter(float seconds, Func<Skater, float> wait)
        {
            var race = NoIce();
            race.S[1].S = -20f;
            int foot = 0;
            while (race.Time < seconds)
            {
                bool now = race.S[0].Since + Rules.Dt >= wait(race.S[0]) && race.S[0].Wobble <= 0f;
                race.Step(new Pad { Left = now && foot == 0, Right = now && foot == 1 }, default);
                if (now) foot = 1 - foot;
            }
            return race.S[0].V;
        }

        [Test]
        public void OnTheBeatIsFastest()
        {
            float perfect = SpeedAfter(8f, s => s.Beat);
            Assert.Greater(perfect, 13f);
            Assert.Greater(perfect, SpeedAfter(8f, s => s.Beat + 0.09f));
            Assert.Greater(perfect, 1.25f * SpeedAfter(8f, s => s.Beat + 0.2f));
            Assert.Greater(perfect, 1.25f * SpeedAfter(8f, s => s.Beat - 0.16f));
        }

        [Test]
        public void MashingGetsYouNowhere()
        {
            Assert.Less(SpeedAfter(10f, s => 0.1f), 4f);
            Assert.Less(SpeedAfter(10f, s => 0.2f), 6f);
        }

        [Test]
        public void TheBeatQuickensWithSpeedAndInBends()
        {
            Assert.Less(Race.BeatFor(15f, 0f), Race.BeatFor(5f, 0f));
            Assert.Less(Race.BeatFor(15f, 300f), Race.BeatFor(15f, 200f));
        }

        [Test]
        public void TheSameFootTwiceStumbles()
        {
            var race = NoIce();
            race.Step(new Pad { Left = true }, default);
            for (int i = 0; i < 70; i++) race.Step(default, default);
            float v = race.S[0].V;
            race.Step(new Pad { Left = true }, default);
            Assert.AreEqual(Grade.Wrong, race.S[0].Last);
            Assert.Less(race.S[0].V, v * 0.9f);
            Assert.Greater(race.S[0].Wobble, 0f);
            Assert.AreEqual(Happening.Wrong, race.Events.Single().Kind);
        }

        [Test]
        public void ThinIceBreaksUnderYouOnce()
        {
            var race = new Race(5);
            race.S[0].S = race.Ice[0].S - 6f; race.S[0].X = race.Ice[0].X; race.S[0].V = 12f;
            int cracks = 0;
            for (int i = 0; i < 120; i++) { race.Step(default, default); cracks += race.Events.Count(e => e.Kind == Happening.Crack); }
            Assert.AreEqual(1, cracks);
            Assert.AreEqual(1, race.Broken);
            Assert.Less(race.S[0].V, 8f);
        }

        [Test]
        public void ThereIsAlwaysAWayPastThinIce()
        {
            for (int seed = 0; seed < 300; seed++)
                foreach (var p in Course.Lay(seed))
                {
                    float left = p.X - p.Wide + Rules.Half, right = Rules.Half - p.X - p.Wide;
                    Assert.Greater(Mathf.Max(left, right), 2f * Rules.Body + 0.6f, $"race {seed}, at {p.S}");
                }
        }

        [Test]
        public void BehindTheRivalIsLessWind()
        {
            var race = NoIce();
            for (int i = 0; i < 2; i++) { race.S[i].V = 14f; race.S[i].X = 0f; race.S[i].Hold = 0f; }
            race.S[1].S = 4f;
            for (int i = 0; i < 240; i++) race.Step(default, default);
            Assert.Greater(race.S[0].V, race.S[1].V + 0.3f);
        }

        [Test]
        public void AShoulderSendsTheOtherAside()
        {
            var race = NoIce();
            for (int i = 0; i < 2; i++) race.S[i].V = 10f;
            bool bumped = false;
            for (int i = 0; i < 120 && !bumped; i++) { race.Step(new Pad { Steer = 1f }, default); bumped = race.Events.Any(e => e.Kind == Happening.Bump && e.Who == 0); }
            Assert.IsTrue(bumped);
            float x = race.S[1].X;
            for (int i = 0; i < 40; i++) race.Step(default, default);
            Assert.Greater(race.S[1].X, x + 0.4f);
        }

        [Test]
        public void ARaceTakesAboutAMinute()
        {
            for (int seed = 0; seed < 6; seed++)
            {
                var race = new Race(seed);
                var one = new Brain(0, 0.5f, seed); var two = new Brain(1, 0.5f, seed + 50);
                while (race.Winner < 0 && race.Time < Rules.TimeLimit) race.Step(one.Think(race), two.Think(race));
                Assert.GreaterOrEqual(race.Winner, 0);
                Assert.That(race.Time, Is.InRange(55f, 85f));
            }
        }

        [Test]
        public void EvenTheClumsiestGetsThereInTime() => Assert.Less(Alone(r => r.S[0].Beat + 0.3f).Time, Rules.TimeLimit);

        [Test]
        public void SkillDecides()
        {
            int Wins(float a, float b)
            {
                int wins = 0;
                for (int seed = 0; seed < 20; seed++)
                {
                    var race = new Race(seed);
                    var one = new Brain(0, a, seed); var two = new Brain(1, b, seed + 50);
                    while (race.Winner < 0 && race.Time < Rules.TimeLimit) race.Step(one.Think(race), two.Think(race));
                    if (race.Winner == 0) wins++;
                }
                return wins;
            }
            Assert.Greater(Wins(0.7f, 0.2f), 16);
            Assert.That(Wins(0.5f, 0.5f), Is.InRange(4, 16));
        }

        [Test]
        public void TheTapeKeepsEverything()
        {
            var race = new Race(77);
            var one = new Brain(0, 0.3f, 1); var two = new Brain(1, 0.6f, 2);
            for (int i = 0; i < 4000; i++) race.Step(one.Think(race), two.Think(race));
            var d = new float[Race.Size];
            race.Sync(new Tape(d).Start(true));
            var copy = new Race(1);
            copy.Sync(new Tape(d).Start(false));
            for (int i = 0; i < 1200; i++)
            {
                var pad = new Pad { Steer = Mathf.Sin(i * 0.01f), Left = i % 110 == 0, Right = i % 110 == 55 };
                race.Step(pad, pad); copy.Step(pad, pad);
            }
            for (int i = 0; i < 2; i++) { Assert.AreEqual(race.S[i].S, copy.S[i].S); Assert.AreEqual(race.S[i].X, copy.S[i].X); Assert.AreEqual(race.S[i].Pushes, copy.S[i].Pushes); }
            Assert.AreEqual(race.Broken, copy.Broken);
        }

        /// <summary>However slow the network, the host counts every push the joiner made, and as well timed as the joiner saw it.</summary>
        [TestCase(0.02f, 0f), TestCase(0.08f, 0.1f), TestCase(0.18f, 0.05f)]
        public void TheRhythmSurvivesTheNetwork(float wait, float lost)
        {
            var dice = new Dice(3);
            var host = new Host(4242, null, true);
            var guest = new Guest();
            var toHost = new List<(float at, float[] d)>(); var toGuest = new List<(float at, float[] d)>();
            var brain = new Brain(1, 0.8f, 9);
            var seen = new int[8]; var counted = new int[8];
            bool left = false, right = false;
            for (int frame = 0; frame < 60 * 40; frame++)
            {
                float t = frame / 60f;
                foreach (var m in toHost) if (m.at <= t) host.Receive(m.d);
                foreach (var m in toGuest) if (m.at <= t) guest.Receive(m.d);
                toHost.RemoveAll(m => m.at <= t); toGuest.RemoveAll(m => m.at <= t);
                bool on = t > 1f, over = t > 38f;
                if (on) host.Run(1f / 60f, default, default);
                var pad = over || !on ? default : brain.Think(guest.Race);
                if (!over) { left |= pad.Left; right |= pad.Right; }
                if (guest.Run(1f / 60f, new Pad { Steer = pad.Steer, Left = left, Right = right })) left = right = false;
                foreach (var e in host.Happened) if (e.Who == 1 && e.Kind == Happening.Push) counted[e.What]++;
                foreach (var e in guest.Happened) if (e.Who == 1 && e.Kind == Happening.Push) seen[e.What]++;
                host.Happened.Clear(); guest.Happened.Clear();
                if (frame % 2 == 0 && dice.Next() >= lost) toGuest.Add((t + wait + dice.Next() * 0.02f, host.Write(null, on, true)));
                if (guest.Ready && dice.Next() >= lost) toHost.Add((t + wait + dice.Next() * 0.02f, guest.Write(null)));
            }
            Assert.Greater(seen.Sum(), 30);
            CollectionAssert.AreEqual(seen, counted);
        }

        /// <summary>Someone who only watches hears every push of both, once, and has both skaters where the host has them.</summary>
        [Test]
        public void SpectatorsSeeItAll()
        {
            var host = new Host(4242, null, true);
            Guest guest = new Guest(), watcher = new Guest(true);
            Brain one = new Brain(0, 0.8f, 3), two = new Brain(1, 0.8f, 9);
            var down = new Queue<float[]>();
            int[] did = new int[2], seen = new int[2];
            bool left = false, right = false;
            float far = 0f;
            for (int frame = 0; frame < 60 * 30; frame++)
            {
                host.Run(1f / 60f, one.Think(host.Race), default);
                foreach (var e in host.Happened) if (e.Kind == Happening.Push) did[e.Who]++;
                host.Happened.Clear();
                down.Enqueue(frame % 2 == 0 ? (float[])host.Write(null, true).Clone() : null);
                if (down.Count > 4) { var d = down.Dequeue(); if (d != null) { guest.Receive(d); watcher.Receive(d); } }
                var pad = two.Think(guest.Race);
                left |= pad.Left; right |= pad.Right;
                if (guest.Run(1f / 60f, new Pad { Steer = pad.Steer, Left = left, Right = right })) left = right = false;
                host.Receive(guest.Write(null));
                watcher.Run(1f / 60f, default);
                foreach (var e in watcher.Happened) if (e.Kind == Happening.Push) seen[e.Who]++;
                watcher.Happened.Clear(); guest.Happened.Clear();
                if (frame > 60) for (int i = 0; i < 2; i++) far = Mathf.Max(far, (watcher.At(i) - host.At(i)).magnitude);
            }
            Assert.Greater(did[1], 20);
            for (int i = 0; i < 2; i++) Assert.That(seen[i], Is.InRange(did[i] - 2, did[i]), "pushes by player " + (i + 1)); // the last ones are still on their way
            Assert.Less(far, 2.5f, "skaters are where the host has them");
        }
    }
}
