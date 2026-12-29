using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Racing.Sim;
using UnityEngine;

namespace Racing.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class RaceTests
    {
        const float Degrees = 57.29578f;

        [Test]
        public void EveryCircuitIsTested() => Assert.AreEqual(5, Layout.All.Length, "the numbers below are all the circuits there are");

        [Test]
        public void TrackIsSmoothAndClosed([Values(0, 1, 2, 3, 4)] int circuit)
        {
            Track track = Track.Of(circuit);
            Assert.AreEqual(circuit, track.Which);
            Assert.AreSame(track, Track.Of(circuit));
            Assert.That(track.Length, Is.InRange(3000f, 7000f));
            foreach (var f in track.Frames)
                Assert.Less(Math.Abs(f.curve), 1f / (Track.HalfWidth * 6), "a bend is too tight to drive at speed");
            Assert.Less((track.At(track.Length - 0.01f).pos - track.At(0).pos).magnitude, 0.1f);
        }

        [Test]
        public void ComputerDriversFinishFastAndStayOnTheRoad([Values(0, 1, 2, 3, 4)] int circuit)
        {
            var race = new Race(Track.Of(circuit));
            race.Computer[0] = race.Computer[1] = true;
            var idle = new CarInput[Race.Players];
            while (race.Time < 240 && race.Cars.Any(c => c.finishTime < 0))
            {
                race.Step(idle);
                foreach (var c in race.Cars)
                {
                    if (c.Inside) continue; // a wormhole has walls of its own
                    race.Track.Walls(c.pose.lane, c.pose.progress, c.pose.x, out float left, out float right, out _, out _);
                    Assert.That(c.pose.x, Is.InRange(left, right), "through a wall");
                    Assert.IsFalse(float.IsNaN(c.pose.progress) || float.IsNaN(c.pose.yaw));
                }
            }
            Assert.IsTrue(race.Cars.All(c => c.finishTime > 0), "every car should finish");
            CollectionAssert.AreEquivalent(Enumerable.Range(1, Race.CarCount), race.Cars.Select(c => c.place));
        }

        [Test]
        public void SideLanesAreSmoothAndSplitFromTheMainRoad([Values(0, 1, 2, 3, 4)] int circuit)
        {
            Track track = Track.Of(circuit);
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
        public void ChangingRoadsLeavesACarWhereItWas([Values(0, 1, 2, 3, 4)] int circuit)
        {
            Track track = Track.Of(circuit);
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
        public void TheComputerTakesEverySideLane([Values(0, 1, 2, 3, 4)] int circuit)
        {
            var race = new Race(Track.Of(circuit), 1f, 3);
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
        public void TheWallsDoNotJumpWhereTheRoadSplits([Values(0, 1, 2, 3, 4)] int circuit)
        {
            Track track = Track.Of(circuit);
            // On the very spot as well: a car there used to be thrown to the other side of the road.
            foreach (var fork in track.Forks)
                foreach (float s in new[] { fork.Nose - 0.01f, fork.Nose, fork.Rejoin, fork.Rejoin + 0.01f })
                    foreach (float x in new[] { 0, fork.Offset(s) * fork.Side })
                    {
                        track.Walls(0, s, x, out float left, out float right, out float leftSlope, out float rightSlope);
                        Assert.That(x, Is.InRange(left, right), $"{fork.Name}, {s - fork.Nose:F2} m from the split");
                        Assert.Less(Math.Max(Math.Abs(leftSlope), Math.Abs(rightSlope)), 3f, $"{fork.Name}, {s - fork.Nose:F2} m from the split");
                    }
        }

        [Test]
        public void EveryCircuitHasBoxesForEverybodyAndRoomToSendThem([Values(0, 1, 2, 3, 4)] int circuit)
        {
            Track track = Track.Of(circuit);
            Box[] boxes = Items.Layout(track);
            Assert.That(boxes.Length, Is.InRange(Race.CarCount * 2, 48), "RaceState.MaxBoxes");
            foreach (var box in boxes)
            {
                track.Walls(box.lane, box.s, box.x, out float left, out float right, out _, out _);
                Assert.That(box.x, Is.InRange(left + 1, right - 1), "a box in the wall");
            }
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
            Assert.AreNotEqual(Item.None, car.Held);
            Assert.Greater(race.Items.Boxes[0].away, 0, "the box should be gone for a while");
            for (int i = 0; i < 120; i++) race.Step(inputs);
            Assert.AreEqual(0, car.uses, "holding the button from before the draw doesn't count");
            inputs[0].use = false;
            race.Step(inputs);
            inputs[0].use = true;
            race.Step(inputs);
            Assert.AreEqual(1, car.uses);
            Assert.AreEqual(Item.None, car.Held);
        }

        [Test]
        public void BoxesFillThreeSlotsAndThenTheBoostBar()
        {
            var race = Duel(0);
            Car car = race.Cars[0];
            for (int n = 1; n <= Items.Slots + 1; n++)
            {
                Box box = race.Items.Boxes[0];
                race.Items.Boxes[0].away = 0;
                car.pose.progress = box.s - 5;
                car.pose.x = box.x;
                car.along = 80;
                car.meter = 0;
                for (int i = 0; i < 60; i++) race.Step(new[] { new CarInput { throttle = 1 }, default });
                Assert.AreEqual(n, car.boxes);
                Assert.AreEqual(Math.Min(n, Items.Slots), car.slots.Count(s => s.item != Item.None));
                Assert.AreEqual(0, car.chosen, "what is chosen stays chosen");
                if (n <= Items.Slots) Assert.Less(car.meter, 0.15f);
                else Assert.Greater(car.meter, 0.19f);
            }
        }

        [Test]
        public void ScrollingPicksWhichItemIsUsedAndKeepsTheRest()
        {
            var race = Duel(0);
            Car car = race.Cars[0];
            void Press(CarInput input)
            {
                race.Step(new[] { input, default });
                race.Step(new CarInput[Race.Players]);
            }
            car.slots[0].item = Item.Shield;
            car.slots[1].item = Item.Turbo;
            car.slots[2].item = Item.Mine;
            for (int i = 0; i < 30; i++) race.Step(new[] { new CarInput { scroll = 1 }, default });
            Assert.AreEqual(Item.Turbo, car.Held, "holding the button only counts once");
            race.Step(new CarInput[Race.Players]);
            Press(new CarInput { scroll = 1 });
            Assert.AreEqual(Item.Mine, car.Held);
            Press(new CarInput { scroll = 1 });
            Assert.AreEqual(Item.Shield, car.Held, "round to the first one again");
            Press(new CarInput { scroll = -1 });
            Assert.AreEqual(Item.Mine, car.Held, "and back");
            Press(new CarInput { scroll = -1 });
            Press(new CarInput { use = true });
            Assert.Greater(car.turbo, 0);
            Assert.AreEqual(Item.Mine, car.Held, "on to the next one");
            Press(new CarInput { scroll = 1 });
            Assert.AreEqual(Item.Shield, car.Held);
            Press(new CarInput { scroll = 1 });
            Assert.AreEqual(Item.Mine, car.Held, "past the empty slot");
            Press(new CarInput { use = true });
            Assert.AreEqual(Item.Shield, car.Held);
            Assert.AreEqual(0, car.shield, "still stored");
            Press(new CarInput { scroll = 1 });
            Assert.AreEqual(Item.Shield, car.Held, "nowhere else to go");
            Press(new CarInput { use = true });
            Assert.Greater(car.shield, 0);
            Assert.AreEqual(Item.None, car.Held);
            Assert.AreEqual(3, car.uses);
        }

        [Test]
        public void AnItemThatIsStillBeingDrawnDoesNotHoldUpTheOthers()
        {
            var race = Duel(0);
            Car car = race.Cars[0];
            car.slots[0].item = Item.Shield;
            car.slots[1] = new Slot { item = Item.Turbo, roulette = 0.5f };
            Use(race);
            Assert.Greater(car.shield, 0);
            race.Step(new CarInput[Race.Players]);
            Use(race);
            Assert.AreEqual(0, car.turbo, "not before the draw is over");
            for (int i = 0; i < 60; i++) race.Step(new CarInput[Race.Players]);
            Use(race);
            Assert.Greater(car.turbo, 0);
        }

        [Test]
        public void ASecondWormholeIsNotWastedWhileTheFirstOpens()
        {
            var race = Duel(-150);
            Car me = race.Cars[0];
            me.along = race.Cars[1].along = 80;
            me.slots[0].item = me.slots[1].item = Item.Wormhole;
            Use(race);
            Drive(race);
            Use(race);
            Assert.AreEqual(1, me.uses);
            Assert.AreEqual(Item.Wormhole, me.Held);
            Travel(race);
            Assert.AreEqual(Item.Wormhole, me.Held);
        }

        [Test]
        public void TheComputerScrollsToTheItemItNeeds()
        {
            var race = Duel(-150);
            race.Computer[0] = true;
            Car me = race.Cars[0];
            me.along = race.Cars[1].along = 85;
            me.slots[0].item = Item.Mine; // no use from behind
            me.slots[1].item = Item.Shield;
            me.slots[2].item = Item.Seeker;
            for (int i = 0; i < 360 && me.uses == 0; i++) Drive(race);
            Assert.AreEqual(1, me.uses);
            Assert.AreEqual(Item.Seeker, me.lastUsed);
            Assert.AreEqual(Item.Mine, me.slots[0].item);
            Assert.AreEqual(Item.Shield, me.slots[1].item);
        }

        [Test]
        public void ATurboIsFasterThanTheAcceleratorAlone()
        {
            float Speed(Item item)
            {
                var race = Duel(300);
                race.Cars[0].Held = item;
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
                race.Cars[0].Held = Item.Mine;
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
            race.Cars[0].Held = Item.Seeker;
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
            race.Cars[0].Held = Item.Pulse;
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
                rocket.Cars[0].Held = Item.Seeker;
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
                mine.Cars[0].Held = Item.Mine;
                mine.Cars[0].along = mine.Cars[1].along = 80;
                Use(mine, phased);
                for (int i = 0; i < 90; i++) Drive(mine);
                Assert.AreEqual(phased, mine.Items.Mines[0].live, "still there for the next one");

                var pulse = Duel(20);
                pulse.Cars[0].Held = Item.Pulse;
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

        [Test]
        public void AWormholeComesOutJustAheadOfWhoeverIsInFront()
        {
            foreach (float gap in new[] { 30f, 400f, 1500f })
            {
                var race = Duel(-gap);
                Car me = race.Cars[0], rival = race.Cars[1];
                for (int i = Race.Players; i < Race.CarCount; i++) race.Cars[i].pose.progress = 330 + gap / 2 + i; // in between, and not who it is about
                me.Held = Item.Wormhole;
                me.along = rival.along = 90;
                Use(race);
                Assert.AreEqual(Item.None, me.Held);
                Assert.IsFalse(me.Inside, "the portal is in front of the car, not on top of it");
                float fastest = 0, last = me.pose.progress;
                int ticks = Travel(race, () =>
                {
                    fastest = Math.Max(fastest, me.along);
                    if (me.Inside) Assert.GreaterOrEqual(me.pose.progress, last);
                    last = me.pose.progress;
                });
                Assert.AreEqual(Wormholes.WayInTime + Wormholes.InsideTime, ticks * Race.Dt, 0.05f);
                Assert.AreEqual(Wormholes.Speed, fastest, 1f);
                Assert.That(me.pose.progress - rival.pose.progress, Is.InRange(10f, 40f), "a little ahead of them, " + gap + " m behind before");
                Assert.Greater(me.along, rival.along);
                Assert.AreEqual(1, me.place);
                for (int i = 0; i < 60; i++) { Drive(race); Assert.Less(me.wallHit + me.bump, 5f, "it should be put on a clear road"); }
                Assert.AreEqual(1, me.place);
            }
        }

        [Test]
        public void WithTheRivalBehindAWormholePassesTheNextCar()
        {
            var race = Duel(100);
            Car me = race.Cars[0], next = race.Cars[2];
            next.pose.progress = 420;
            me.Held = Item.Wormhole;
            me.along = race.Cars[1].along = next.along = 90;
            Use(race);
            Travel(race);
            Assert.That(me.pose.progress - next.pose.progress, Is.InRange(10f, 60f));
            Assert.Less(me.pose.progress, race.Cars[3].pose.progress);
        }

        [Test]
        public void TheLeaderGetsAShortCutOutOfAWormhole()
        {
            float Driven(Item item)
            {
                var race = Duel(100);
                foreach (var car in race.Cars) if (car != race.Cars[0]) car.pose.progress = 0;
                race.Cars[0].Held = item;
                race.Cars[0].along = 95;
                Use(race);
                for (int i = 0; i < 400; i++) Drive(race);
                return race.Cars[0].pose.progress;
            }
            Assert.That(Driven(Item.Wormhole) - Driven(Item.None), Is.InRange(30f, 120f));
        }

        [Test]
        public void NothingReachesACarInAWormhole()
        {
            var race = Duel(-20);
            Car me = race.Cars[0], rival = race.Cars[1];
            me.Held = Item.Wormhole;
            me.along = rival.along = 85;
            Use(race);
            while (!me.Inside) Drive(race);
            race.Items.Seekers[0] = new Seeker { live = true, owner = 1, target = 0, s = me.pose.progress - 30, speed = 150 };
            race.Items.Mines[0] = new Mine { live = true, owner = 1, s = me.pose.progress + 80, age = 2 };
            for (int i = 0; i < Race.Players; i++) race.Items.Boxes[i] = new Box { s = me.pose.progress + 60 + i * 20 };
            rival.Held = Item.Pulse;
            for (int i = 0; me.Inside; i++)
            {
                race.Step(new[] { new CarInput { steer = 1, phase = true, use = true }, new CarInput { throttle = 1, use = i == 20 } });
                Assert.AreEqual(0, me.bump + me.wallHit);
            }
            Assert.AreEqual(1, rival.uses);
            Assert.AreEqual(0, me.hits + me.boxes);
            Assert.AreEqual(0, me.recharge, "there is nothing to phase out of");
            Assert.IsFalse(race.Items.Seekers[0].live, "the rocket lost it");
        }

        [Test]
        public void WormholesWorkFromAndToEverywhere()
        {
            var track = new Track();
            for (float at = 0; at < track.Length; at += 37)
            {
                var race = new Race(track, 1f, (int)at + 1);
                for (int i = 0; i < Race.CarCount; i++)
                {
                    race.Computer[i] = true;
                    race.Cars[i].pose.progress = at + i * 12;
                    race.Cars[i].along = 90;
                }
                race.Cars[1].pose.progress = at + 260;
                Car me = race.Cars[0], rival = race.Cars[1];
                foreach (var car in race.Cars)
                {
                    // Every other time, those next to a side lane start in it.
                    Fork fork = track.ForkAt(car.pose.progress);
                    if ((int)(at / 37) % 2 == 0 && fork != null && fork.Apart(track.Wrap(car.pose.progress))) car.pose.lane = fork.Lane;
                }
                race.Computer[0] = false;
                me.Held = Item.Wormhole;
                Use(race);
                race.Computer[0] = true;
                while (!me.Inside) race.Step(new CarInput[Race.Players]);
                while (me.Inside) race.Step(new CarInput[Race.Players]);
                string where = "from " + at + " to " + track.Wrap(me.pose.progress) + " on " + me.pose.lane;
                Assert.That(me.pose.progress - rival.pose.progress, Is.InRange(8f, 60f), where);
                track.Walls(me.pose.lane, me.pose.progress, me.pose.x, out float left, out float right, out _, out _);
                Assert.That(me.pose.x, Is.InRange(left + 1, right - 1), where);
                for (int i = 0; i < 60; i++)
                {
                    race.Step(new CarInput[Race.Players]);
                    Assert.Less(me.wallHit, 12f, "into a wall, " + where);
                    Assert.Less(me.bump, 12f, "into a car, " + where);
                }
            }
        }

        [Test]
        public void LapsCountThroughAWormholeButTheFinishHasToBeDriven()
        {
            var race = Duel(-200);
            Car me = race.Cars[0], rival = race.Cars[1];
            float lap = race.Track.Length;
            for (int i = 0; i < Race.CarCount; i++) race.Cars[i].pose.progress = 0;
            me.pose.progress = lap - 200;
            rival.pose.progress = lap - 100;
            me.along = rival.along = 90;
            me.Held = Item.Wormhole;
            Use(race);
            Travel(race);
            Assert.AreEqual(1, me.lapsDone);

            // On the last straight: out before the line, still ahead of the rival.
            race = Duel(-200);
            me = race.Cars[0];
            rival = race.Cars[1];
            foreach (var car in race.Cars) { car.pose.progress = 0; car.lapsDone = Race.LapCount - 1; car.along = 90; }
            float finish = Race.LapCount * lap;
            me.pose.progress = finish - 300;
            rival.pose.progress = finish - 250;
            me.Held = Item.Wormhole;
            Use(race);
            Travel(race);
            Assert.Less(me.finishTime, 0);
            Assert.Greater(finish - me.pose.progress, 5f);
            Assert.Greater(me.pose.progress, rival.pose.progress);
            while (rival.finishTime < 0) Drive(race);
            Assert.AreEqual(1, me.place);

            // Right in front of the line there is no point any more, so it stays in the slot.
            race = Duel(-200);
            race.Cars[0].pose.progress = finish - 60;
            race.Cars[0].Held = Item.Wormhole;
            Use(race);
            Assert.AreEqual(Item.Wormhole, race.Cars[0].Held);
        }

        /// <summary>Until the first player has been in a wormhole and come out again. Returns the steps that took.</summary>
        static int Travel(Race race, Action after = null)
        {
            int steps = 0;
            for (bool been = false; !been || race.Cars[0].Inside; steps++)
            {
                Assert.Less(steps, 1000, "it should have come out by now");
                Drive(race);
                been |= race.Cars[0].Inside;
                after?.Invoke();
            }
            return steps;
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
            Assert.GreaterOrEqual(car.slingshot, 1);
            Assert.IsTrue(car.IsBoosting);
            for (int i = 0; i < 120; i++) car.Step(track, new CarInput { throttle = 1 }, Race.Dt);
            Assert.Less(Math.Abs(car.SlideAngle) * Degrees, 10f);
        }

        /// <summary>Drifts round the tightest bend, steering into it for a moment and then as told: 1 is into the bend, -1 away from it.</summary>
        static Car Drifting(float seconds, float steering, out Track track, out float widest, out float least, out float wall)
        {
            track = new Track();
            var car = InBend(track, 90, out float into);
            car.pose.x = 0;
            widest = wall = 0;
            least = 180;
            for (int i = 0; i < seconds * 120; i++)
            {
                car.Step(track, new CarInput { throttle = 1, steer = into * (i < 40 ? 1 : steering), drift = true }, Race.Dt);
                float angle = car.SlideAngle * Degrees * into;
                widest = Math.Max(widest, angle);
                if (i > 60) least = Math.Min(least, angle);
                wall = Math.Max(wall, car.wallHit);
            }
            return car;
        }

        [Test]
        public void ADriftKeepsItsAngleWhateverTheSteeringDoes([Values(1f, 0.5f, 0f, -0.5f, -1f)] float steering)
        {
            var car = Drifting(1.6f, steering, out _, out float widest, out float least, out float wall);
            Assert.IsTrue(car.drifting);
            Assert.Greater(least, 8f, "it never straightens or swings across");
            Assert.Less(widest, 45f, "it never spins");
            Assert.Less(wall, 3f);
            Assert.Greater(car.Speed, 78f, "it keeps its speed");
        }

        [Test]
        public void SteeringMovesTheLineOfADrift()
        {
            float x(float steering)
            {
                var car = Drifting(0.9f, steering, out _, out _, out _, out _);
                return car.pose.x * car.driftSide;
            }
            Assert.Greater(x(1), x(0) + 1.5f, "into the bend is tighter");
            Assert.Less(x(-1), x(0) - 1.5f, "away from it is wider");
        }

        [Test]
        public void LongerDriftsGiveBiggerSlingshots()
        {
            float fastest = 0;
            int size = 0;
            foreach (float seconds in new[] { 0.3f, 0.75f, 1.4f, 2.4f })
            {
                float charge = Drifting(seconds, 0.3f, out _, out _, out _, out _).charge;
                // Let go of it on the straight, so that each has the same road ahead.
                var car = OnStraight(new Track(), 85, out var track);
                car.drifting = true;
                car.charge = charge;
                car.Step(track, new CarInput { throttle = 1 }, Race.Dt);
                Assert.AreEqual(size, car.slingshot, $"after {seconds} s");
                float top = 0;
                for (int i = 0; i < 200; i++)
                {
                    car.Step(track, new CarInput { throttle = 1 }, Race.Dt);
                    top = Math.Max(top, car.Speed);
                }
                if (size++ > 0) Assert.Greater(top, fastest + 3f, $"slingshot {size - 1}");
                fastest = top;
            }
        }

        [Test]
        public void AWallOrAHardShoveCostsTheCharge()
        {
            var car = Drifting(1.5f, 0, out var track, out _, out _, out _);
            Assert.Greater(Car.LevelOf(car.charge), 0);
            car.Knock(0, -car.driftSide * 9f, -2, 0);
            car.Step(track, new CarInput { throttle = 1, drift = true }, Race.Dt);
            Assert.IsFalse(car.drifting, "shoved out of it");
            Assert.AreEqual(0, car.charge);
            Assert.AreEqual(0, car.slingshot);

            car = Drifting(1.5f, 0, out track, out _, out _, out _);
            car.pose.x = -car.driftSide * 7.4f;
            car.side = -car.driftSide * 25f;
            for (int i = 0; i < 20 && car.wallHit <= 6; i++) car.Step(track, new CarInput { throttle = 1, drift = true }, Race.Dt);
            Assert.Greater(car.wallHit, 6f);
            Assert.AreEqual(0, car.charge);
        }

        [Test]
        public void ADriftSwingsAcrossForTheNextBendAndKeepsItsCharge()
        {
            var car = Drifting(1f, 0, out var track, out _, out _, out _);
            int was = car.driftSide;
            float charge = car.charge;
            // Move it to the nearest bend the other way.
            while (track.At(car.pose.progress).curve * was > -0.004f) car.pose.progress += 5;
            for (int i = 0; i < 90; i++)
            {
                car.Step(track, new CarInput { throttle = 1, steer = -was, drift = true }, Race.Dt);
                Assert.Less(Math.Abs(car.SlideAngle) * Degrees, 50f);
            }
            Assert.IsTrue(car.drifting);
            Assert.AreEqual(-was, car.driftSide);
            Assert.Greater(car.SlideAngle * -was * Degrees, 15f);
            Assert.GreaterOrEqual(car.charge, charge);
        }

        [Test]
        public void WeavingDownTheStraightGainsNothing()
        {
            float Time(bool weaving)
            {
                var car = OnStraight(new Track(), 90, out var track);
                car.pose.progress = 20;
                int i = 0;
                for (; car.pose.progress < 680; i++)
                {
                    float beat = i * Race.Dt % 0.9f, way = (int)(i * Race.Dt / 0.9f) % 2 == 0 ? 1 : -1;
                    car.Step(track, new CarInput { throttle = 1, steer = weaving ? way * (beat < 0.3f ? 1 : -0.3f) : 0, drift = weaving && beat < 0.75f }, Race.Dt);
                }
                return i * Race.Dt;
            }
            Assert.Greater(Time(true), Time(false));
        }

        [Test]
        public void SideLanesCanBeDriftedThrough()
        {
            var track = new Track();
            foreach (var fork in track.Forks)
            {
                var car = new Car { along = 85 };
                car.pose.lane = fork.Lane;
                car.pose.progress = fork.Nose + 60;
                car.previous = car.pose;
                float wall = 0, drifted = 0;
                while (car.pose.progress < fork.To + 100)
                {
                    float bend = track.At(car.pose.lane, car.pose.progress + 12).curve, keep = Mathf.Clamp(bend * 90 - car.pose.yaw * 4 - car.pose.x * 0.12f, -1, 1);
                    bool slide = Math.Abs(bend) > (car.drifting ? 0.002f : 0.0045f);
                    car.Step(track, new CarInput { throttle = 1, drift = slide, steer = !slide ? keep : car.drifting ? 0 : Math.Sign(bend) }, Race.Dt);
                    wall = Math.Max(wall, car.wallHit);
                    if (car.drifting) drifted += Race.Dt;
                }
                Assert.Greater(drifted, 0.4f, fork.Name);
                Assert.Less(wall, 12f, fork.Name); // the Skyway's jump lands in a bend
            }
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

        [Test]
        public void RunningIntoTheBackOfACarDoesNotSpinYou([Values(-1.6f, -0.8f, 0.8f, 1.6f)] float offset, [Values(10f, 25f, 40f)] float closing)
        {
            var race = new Race(new Track());
            Car player = race.Cars[0], rival = race.Cars[1];
            for (int i = 0; i < Race.CarCount; i++) race.Cars[i].pose.progress = 2000 + i * 300;
            player.pose.progress = 330;
            player.pose.x = 0;
            player.along = 60 + closing;
            rival.pose.progress = 336;
            rival.pose.x = offset;
            rival.along = 60;
            float bump = 0, mine = 0;
            var inputs = new[] { new CarInput { throttle = 1 }, new CarInput { throttle = 1 } };
            for (int i = 0; i < 240; i++)
            {
                race.Step(inputs);
                bump = Math.Max(bump, player.bump);
                mine = Math.Max(mine, Math.Abs(player.SlideAngle) * Degrees);
            }
            Assert.Greater(bump, closing * 0.5f, "they should have touched");
            Assert.Less(mine, 20f);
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
