using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Racing.Sim;
using UnityEngine;

namespace Racing.Tests
{
    /// <summary>Compiled only once the Test Framework package is installed (Window → Package Manager).</summary>
    public class RaceTests
    {
        const float Degrees = 57.29578f;

        [Test]
        public void TrackIsSmoothAndClosed()
        {
            var track = new Track();
            Assert.That(track.Length, Is.InRange(3000f, 7000f));
            foreach (var f in track.Frames)
                Assert.Less(Math.Abs(f.curve), 1f / (Track.HalfWidth * 6), "a bend is too tight to drive at speed");
            Assert.Less((track.At(track.Length - 0.01f).pos - track.At(0).pos).magnitude, 0.1f);
        }

        [Test]
        public void ComputerDriversFinishFastAndStayOnTheRoad()
        {
            var race = new Race(new Track());
            race.Computer[0] = race.Computer[1] = true;
            var idle = new CarInput[Race.Players];
            while (race.Time < 240 && race.Cars.Any(c => c.finishTime < 0))
            {
                race.Step(idle);
                foreach (var c in race.Cars)
                {
                    race.Track.Walls(c.pose.lane, c.pose.progress, c.pose.x, out float left, out float right, out _, out _);
                    Assert.That(c.pose.x, Is.InRange(left, right), "through a wall");
                    Assert.IsFalse(float.IsNaN(c.pose.progress) || float.IsNaN(c.pose.yaw));
                }
            }
            Assert.IsTrue(race.Cars.All(c => c.finishTime > 0), "every car should finish");
            CollectionAssert.AreEquivalent(Enumerable.Range(1, Race.CarCount), race.Cars.Select(c => c.place));
        }

        [Test]
        public void SideLanesAreSmoothAndSplitFromTheMainRoad()
        {
            var track = new Track();
            Assert.AreEqual(3, track.Forks.Count);
            foreach (var fork in track.Forks)
            {
                Assert.Less(fork.From, fork.Nose);
                Assert.Less(fork.Nose, fork.Rejoin);
                Assert.Less(fork.Rejoin, fork.To);
                Frame last = track.At(fork.Lane, fork.From + 1);
                for (float s = fork.From + 2; s < fork.To - 1; s++)
                {
                    Frame f = track.At(fork.Lane, s);
                    Assert.That((f.pos - last.pos).magnitude, Is.InRange(0.5f, 1.7f), fork.Name + " jumps at " + s);
                    Assert.Greater(Vector3.Dot(f.forward, last.forward), 0.997f, fork.Name + " kinks at " + s);
                    last = f;
                }
                // Between the split and the join there is room for a wall between the two.
                for (float s = fork.Nose; s < fork.Rejoin; s += 5)
                    Assert.Greater(fork.Offset(s), Track.HalfWidth + Fork.HalfWidth - 0.01f, fork.Name);
            }
        }

        [Test]
        public void ChangingRoadsLeavesACarWhereItWas()
        {
            var track = new Track();
            foreach (var fork in track.Forks)
                foreach (float s in new[] { fork.Nose + 2, fork.Rejoin - 2 })
                {
                    var pose = new CarPose { progress = track.Length + s, x = fork.Offset(s) * fork.Side + 1.5f, yaw = 0.1f };
                    Vector3 before = track.At(0, pose.progress).Point(pose.x, 0);
                    CarPose moved = pose;
                    track.Shift(ref moved, fork.Lane);
                    Assert.AreEqual(fork.Lane, moved.lane);
                    Assert.Less((track.At(moved.lane, moved.progress).Point(moved.x, 0) - before).magnitude, 0.35f, fork.Name);
                    track.Shift(ref moved, 0);
                    Assert.AreEqual(pose.progress, moved.progress, 0.35f);
                    Assert.AreEqual(pose.x, moved.x, 0.1f);
                    Assert.AreEqual(pose.yaw, moved.yaw, 0.02f);
                }
        }

        [Test]
        public void TheComputerTakesEverySideLane()
        {
            var race = new Race(new Track(), 1f, 3);
            race.Computer[0] = race.Computer[1] = true;
            var idle = new CarInput[Race.Players];
            var used = new HashSet<int>();
            while (race.Time < 200 && used.Count < 4)
            {
                race.Step(idle);
                foreach (var c in race.Cars) used.Add(c.pose.lane);
            }
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, used);
        }

        [Test]
        public void ABoxGivesAnItemOnceTheDrawIsOver()
        {
            var race = Duel(0);
            Car car = race.Cars[0];
            Box box = race.Items.Boxes[0];
            car.pose.progress = box.s - 20;
            car.pose.x = box.x;
            car.along = 80;
            var inputs = new[] { new CarInput { throttle = 1, use = true }, default };
            for (int i = 0; i < 40; i++) race.Step(inputs);
            Assert.AreEqual(1, car.boxes);
            Assert.AreNotEqual(Item.None, car.item);
            Assert.Greater(race.Items.Boxes[0].away, 0, "the box should be gone for a while");
            for (int i = 0; i < 120; i++) race.Step(inputs);
            Assert.AreEqual(0, car.uses, "holding the button from before the draw doesn't count");
            inputs[0].use = false;
            race.Step(inputs);
            inputs[0].use = true;
            race.Step(inputs);
            Assert.AreEqual(1, car.uses);
            Assert.AreEqual(Item.None, car.item);
        }

        [Test]
        public void ATurboIsFasterThanTheAcceleratorAlone()
        {
            float Speed(Item item)
            {
                var race = Duel(300);
                race.Cars[0].item = item;
                race.Cars[0].along = 90;
                Use(race);
                for (int i = 0; i < 180; i++) race.Step(new[] { new CarInput { throttle = 1 }, default });
                return race.Cars[0].along;
            }
            Assert.Greater(Speed(Item.Turbo), Speed(Item.None) + 15f);
        }

        [Test]
        public void AMineBlowsUpWhoeverComesNextUnlessTheyAreShielded()
        {
            foreach (bool shielded in new[] { false, true })
            {
                var race = Duel(30);
                race.Cars[0].item = Item.Mine;
                race.Cars[0].along = race.Cars[1].along = 80;
                if (shielded) race.Cars[1].shield = 5;
                Use(race);
                Assert.IsTrue(race.Items.Mines[0].live);
                for (int i = 0; i < 90; i++) race.Step(new[] { new CarInput { throttle = 1 }, new CarInput { throttle = 1 } });
                Assert.IsFalse(race.Items.Mines[0].live);
                Assert.AreEqual(0, race.Cars[0].hits, "not the one who dropped it");
                Assert.AreEqual(shielded ? 0 : 1, race.Cars[1].hits);
                Assert.AreEqual(0, race.Cars[1].shield, "a shield only takes one hit");
                if (shielded) Assert.Greater(race.Cars[1].along, 75f);
                else Assert.Less(race.Cars[1].along, 75f);
            }
        }

        [Test]
        public void ARocketFindsTheRivalAhead()
        {
            var race = Duel(-150);
            Car rival = race.Cars[1];
            rival.pose.x = -5;
            race.Cars[0].item = Item.Seeker;
            race.Cars[0].along = rival.along = 85;
            Use(race);
            float threat = 0;
            for (int i = 0; i < 600 && rival.hits == 0; i++)
            {
                race.Step(new[] { new CarInput { throttle = 1 }, new CarInput { throttle = 1 } });
                threat = Math.Max(threat, rival.threat);
            }
            Assert.AreEqual(1, rival.hits);
            Assert.Greater(threat, 0.8f, "they should have been warned");
        }

        [Test]
        public void APulseStallsTheCarsNearby()
        {
            var race = Duel(20);
            race.Cars[0].item = Item.Pulse;
            race.Cars[0].along = race.Cars[1].along = 80;
            Use(race);
            Assert.Greater(race.Cars[1].stall, 1f);
            Assert.AreEqual(0, race.Cars[0].stall);
            Assert.AreEqual(0, race.Cars[2].stall, "far away");
        }

        [Test]
        public void PhasingOutDodgesRocketsMinesAndPulses()
        {
            foreach (bool phased in new[] { false, true })
            {
                var rocket = Duel(-60);
                rocket.Cars[0].item = Item.Seeker;
                rocket.Cars[0].along = rocket.Cars[1].along = 85;
                Use(rocket, phased);
                Assert.AreEqual(phased, rocket.Cars[1].Phased);
                bool wasPhased = phased;
                for (int i = 0; i < 360; i++)
                {
                    Drive(rocket);
                    if (rocket.Items.Seekers[0].live) wasPhased = rocket.Cars[1].Phased;
                }
                Assert.AreEqual(phased, wasPhased, "the rocket should get there before the phase is over");
                Assert.IsFalse(rocket.Items.Seekers[0].live);

                var mine = Duel(30);
                mine.Cars[0].item = Item.Mine;
                mine.Cars[0].along = mine.Cars[1].along = 80;
                Use(mine, phased);
                for (int i = 0; i < 90; i++) Drive(mine);
                Assert.AreEqual(phased, mine.Items.Mines[0].live, "still there for the next one");

                var pulse = Duel(20);
                pulse.Cars[0].item = Item.Pulse;
                Use(pulse, phased);

                foreach (var race in new[] { rocket, mine, pulse }) Assert.AreEqual(phased ? 0 : 1, race.Cars[1].hits);
            }
        }

        [Test]
        public void APhasedCarDrivesThroughOthersAndComesBackOnlyOnceClear()
        {
            var race = Duel(12);
            Car front = race.Cars[0], back = race.Cars[1];
            front.along = 60;
            back.along = 66; // two seconds to reach it, so the phase would run out inside
            for (int i = 0; i < 120; i++) race.Step(new[] { new CarInput { throttle = 0.6f }, new CarInput { throttle = 0.6f, phase = i == 60 } });
            float longest = 0;
            for (int i = 0; i < 600 && back.pose.progress - front.pose.progress < 8; i++)
            {
                front.along = 60;
                back.along = 63;
                race.Step(new[] { new CarInput { throttle = 0.6f }, new CarInput { throttle = 0.6f } });
                Assert.AreEqual(0, front.bump, "nothing should have touched");
                if (back.Phased) longest += Race.Dt;
            }
            Assert.Greater(back.pose.progress - front.pose.progress, 7.9f, "all the way through");
            Assert.Greater(longest, Items.PhaseTime, "it should have waited until it was clear");
            Assert.IsFalse(back.Phased);
        }

        [Test]
        public void PhasingTakesAPressAndTimeToRecharge()
        {
            var race = Duel(0);
            Car car = race.Cars[0];
            var held = new[] { new CarInput { throttle = 1, phase = true }, default };
            var free = new[] { new CarInput { throttle = 1 }, default };
            int starts = 0, ticks = 0;
            void Run(CarInput[] inputs, float seconds)
            {
                for (float t = 0; t < seconds; t += Race.Dt)
                {
                    bool was = car.Phased;
                    race.Step(inputs);
                    if (car.Phased) ticks++;
                    if (car.Phased && !was) starts++;
                }
            }
            Run(held, Items.PhaseWait + 1);
            Assert.AreEqual(1, starts, "holding the button only counts once");
            Assert.AreEqual(Items.PhaseTime, ticks * Race.Dt, 0.05f);
            Run(free, 0.1f);
            Run(held, 0.1f);
            Assert.AreEqual(2, starts, "ready again");
            Run(free, 3);
            Run(held, 0.1f);
            Assert.AreEqual(2, starts, "still recharging");
        }

        [Test]
        public void APhasedCarGoesThroughBoxesToo()
        {
            var race = Duel(0);
            Car car = race.Cars[0];
            Box box = race.Items.Boxes[0];
            car.pose.progress = box.s - 20;
            car.pose.x = box.x;
            car.along = 80;
            for (int i = 0; i < 60; i++) race.Step(new[] { new CarInput { throttle = 1, phase = true }, default });
            Assert.AreEqual(0, car.boxes);
            Assert.AreEqual(0, race.Items.Boxes[0].away);
        }

        /// <summary>The two players on the straight, the rival this far behind, and the traffic out of the way.</summary>
        static Race Duel(float behind)
        {
            var race = new Race(new Track());
            for (int i = 0; i < Race.CarCount; i++) race.Cars[i].pose.progress = 2000 + i * 200;
            race.Cars[0].pose.progress = 330;
            race.Cars[1].pose.progress = 330 - behind;
            race.Cars[0].pose.x = race.Cars[1].pose.x = 0;
            if (behind == 0) race.Cars[1].pose.progress = 1500;
            return race;
        }

        /// <summary>The first player uses what they hold, and the rival may phase out.</summary>
        static void Use(Race race, bool phase = false)
        {
            if (phase) race.Step(new[] { new CarInput { throttle = 1 }, new CarInput { throttle = 1, phase = true } });
            race.Step(new[] { new CarInput { throttle = 1, use = true }, new CarInput { throttle = 1 } });
        }

        static void Drive(Race race) => race.Step(new[] { new CarInput { throttle = 1 }, new CarInput { throttle = 1 } });

        [Test]
        public void BoostRaisesSpeedAndDrainsTheMeter()
        {
            Assert.Greater(TopSpeedOver(3f, true), TopSpeedOver(3f, false) + 10f);
        }

        [Test]
        public void ReleasingADriftGivesASlingshotAndStraightensOut()
        {
            var track = new Track();
            var car = InBend(track, 90, out float lockTo);
            for (int i = 0; i < 100; i++) car.Step(track, new CarInput { throttle = 1, steer = lockTo, drift = true }, Race.Dt);
            Assert.IsTrue(car.drifting);
            Assert.That(Math.Abs(car.SlideAngle) * Degrees, Is.InRange(20f, 50f), "drift angle");
            car.Step(track, new CarInput { throttle = 1 }, Race.Dt);
            Assert.IsTrue(car.slingshot);
            Assert.IsTrue(car.IsBoosting);
            for (int i = 0; i < 120; i++) car.Step(track, new CarInput { throttle = 1 }, Race.Dt);
            Assert.Less(Math.Abs(car.SlideAngle) * Degrees, 10f);
        }

        // The heart of it: there is no "spun out" switch, so what a hit does has to grow with the hit.
        [Test]
        public void HarderTapsOnTheTailMakeBiggerSlides()
        {
            float light = WidestAfterTap(2), firm = WidestAfterTap(3), hard = WidestAfterTap(4), huge = WidestAfterTap(8);
            Assert.Less(light, 6f, "a brush is a wiggle");
            Assert.That(firm, Is.InRange(light * 1.5f, 20f));
            Assert.That(hard, Is.InRange(firm * 1.5f, 60f), "a hard tap is a slide, not a spin");
            Assert.Greater(huge, 150f, "a big hit sends the car right round");
        }

        [Test]
        public void AHitOnTheTailTurnsACarMoreThanOneInTheMiddle()
        {
            Assert.Less(WidestAfterTap(5, at: 0), WidestAfterTap(5) * 0.5f);
        }

        [Test]
        public void LeaningOnATailBreaksItsGripAndLettingGoGivesItBack()
        {
            var car = OnStraight(new Track(), 90, out var track);
            float before = car.rearSlide;
            for (int i = 0; i < 36; i++)
            {
                car.Knock(0, 0.35f, -Car.HalfLength, 0); // a steady push, not one blow
                car.Step(track, new CarInput { throttle = 1 }, Race.Dt);
            }
            Assert.AreEqual(0, before);
            Assert.Greater(car.rearSlide, 0.3f, "the rear tyres should be past their limit");
            for (int i = 0; i < 480; i++) car.Step(track, new CarInput { throttle = 1 }, Race.Dt);
            Assert.Less(car.rearSlide, 0.05f);
        }

        [Test]
        public void ASpunCarCanDriveAway()
        {
            var race = new Race(new Track());
            race.Computer[0] = race.Computer[1] = true;
            foreach (var c in race.Cars) c.pose.progress += 400 + 200 * Array.IndexOf(race.Cars, c);
            Car car = race.Cars[1];
            car.along = 60;
            car.pose.yaw = 2.6f;
            var idle = new CarInput[Race.Players];
            float t = 0;
            while (t < 10 && (car.along < 45 || Math.Abs(car.pose.yaw) > 0.3f)) { race.Step(idle); t += Race.Dt; }
            Assert.Less(t, 8f);
        }

        [Test]
        public void ARearCornerRamSpinsTheOtherCar()
        {
            var race = new Race(new Track());
            Car player = race.Cars[0], rival = race.Cars[1];
            for (int i = 0; i < Race.CarCount; i++) race.Cars[i].pose.progress = 2000 + i * 300;
            rival.pose.progress = 103.4f;
            rival.pose.x = 2.3f;
            rival.along = player.along = 80;
            player.pose.progress = 100;
            player.pose.x = 0;
            player.side = 22;
            float mine = 0, theirs = 0;
            var inputs = new[] { new CarInput { throttle = 1 }, new CarInput { throttle = 1 } };
            for (int i = 0; i < 180; i++)
            {
                race.Step(inputs);
                mine = Math.Max(mine, Math.Abs(player.SlideAngle) * Degrees);
                theirs = Math.Max(theirs, Math.Abs(rival.SlideAngle) * Degrees);
            }
            Assert.Greater(theirs, 60f);
            Assert.Less(mine, theirs * 0.5f, "whoever does the ramming should come off better");
        }

        /// <summary>Widest slide, in degrees, in the three seconds after a sideways knock (m/s) at 90 m/s.</summary>
        static float WidestAfterTap(float size, float at = -Car.HalfLength)
        {
            var car = OnStraight(new Track(), 90, out var track);
            car.Knock(0, size, at, 0);
            float widest = 0;
            for (int i = 0; i < 360; i++)
            {
                car.Step(track, new CarInput { throttle = 1 }, Race.Dt);
                widest = Math.Max(widest, Math.Abs(car.SlideAngle) * Degrees);
            }
            return widest;
        }

        static Car OnStraight(Track track, float speed, out Track same)
        {
            same = track;
            var car = new Car { along = speed };
            car.pose.progress = 330;
            car.previous = car.pose;
            return car;
        }

        // Mid-way through the tightest bend, on the outside, with full lock towards the inside.
        static Car InBend(Track track, float speed, out float steer)
        {
            int tightest = 0;
            for (int i = 0; i < track.Frames.Length; i++)
                if (Math.Abs(track.Frames[i].curve) > Math.Abs(track.Frames[tightest].curve)) tightest = i;
            steer = Math.Sign(track.Frames[tightest].curve);
            var car = new Car { along = speed };
            car.pose.progress = tightest * track.Step - 60;
            car.pose.x = -steer * 6;
            return car;
        }

        static float TopSpeedOver(float seconds, bool boost)
        {
            var track = new Track();
            var car = new Car { along = 80, meter = 1 };
            car.pose.x = 6;
            float top = 0;
            for (float t = 0; t < seconds; t += Race.Dt)
            {
                car.Step(track, new CarInput { throttle = 1, boost = boost }, Race.Dt);
                top = Math.Max(top, car.along);
            }
            if (boost) Assert.Less(car.meter, 0.5f);
            return top;
        }
    }
}
