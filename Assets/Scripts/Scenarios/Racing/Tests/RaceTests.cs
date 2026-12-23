using System;
using System.Linq;
using NUnit.Framework;
using Racing.Sim;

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
                    Assert.LessOrEqual(Math.Abs(c.pose.x), Track.HalfWidth);
                    Assert.IsFalse(float.IsNaN(c.pose.progress) || float.IsNaN(c.pose.yaw));
                }
            }
            Assert.IsTrue(race.Cars.All(c => c.finishTime > 0), "every car should finish");
            CollectionAssert.AreEquivalent(Enumerable.Range(1, Race.CarCount), race.Cars.Select(c => c.place));
        }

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
