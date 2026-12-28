using System.Collections.Generic;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>The electric race tracks: that they close, fit what the catalogue says, and can be won.</summary>
    public class SlotCarTests
    {
        const float Frame60 = 1f / 60f;

        [Test]
        public void EveryTrackClosesAndFitsItsSize()
        {
            Assert.AreEqual(Furniture.All.Count(p => p.Trick == Trick.Track), Course.All.Length);
            foreach (var c in Course.All)
            {
                var piece = Furniture.All.Single(p => p.Model == c.Model);
                Assert.Less((c.End - c.Spots[0].At).magnitude, 0.003f, c.Model + " doesn't close");
                Assert.AreEqual(0f, Mathf.Repeat(c.Turned * Mathf.Rad2Deg + 1f, 360f) - 1f, 0.2f, c.Model);
                for (int i = 0; i < c.Spots.Length; i++)
                {
                    var s = c.Spots[i];
                    Assert.LessOrEqual(Mathf.Abs(s.At.x) + Mathf.Abs(s.Way.y) * Course.Wide / 2f, piece.Half.x, c.Model);
                    Assert.LessOrEqual(Mathf.Abs(s.At.y) + Mathf.Abs(s.Way.x) * Course.Wide / 2f, piece.Half.y, c.Model);
                    Assert.AreEqual(c.Step, (c.Spots[(i + 1) % c.Spots.Length].At - s.At).magnitude, 0.0015f, $"{c.Model} jumps at {i}");
                    // No part of it goes through another one.
                    for (int k = i + 40; k < c.Spots.Length && k < i + c.Spots.Length - 40; k++)
                        if ((c.Spots[k].At - s.At).magnitude < Course.Wide + 0.01f) Assert.Greater(Mathf.Abs(c.Spots[k].Up - s.Up), 0.06f, $"{c.Model}: {i} is in {k}");
                }
            }
        }

        [Test]
        public void FlatOutYouFlyOffAndCarefullyYouDont()
        {
            foreach (var c in Course.All)
                for (int lane = 0; lane < 2; lane++)
                {
                    var car = new SlotCar(); int flew = 0;
                    for (float t = 0f; t < 20f; t += Frame60) if (car.Step(c, lane, 1f, Frame60)) flew++;
                    Assert.Greater(flew, 1, c.Model + " can be driven flat out");
                    car = new SlotCar(); flew = 0;
                    for (float t = 0f; t < 30f; t += Frame60) if (car.Step(c, lane, car.Drive(c, lane, 0.9f), Frame60)) flew++;
                    Assert.AreEqual(0, flew, c.Model + " can't be driven at all");
                    Assert.Greater(car.Dist, c.Round(lane) * 3f);
                }
        }

        [Test]
        public void TheLanesAreEven()
        {
            foreach (var c in Course.All)
            {
                var took = new float[2];
                for (int lane = 0; lane < 2; lane++)
                {
                    var car = new SlotCar();
                    for (; car.Dist < c.Round(lane) * 12f; took[lane] += Frame60) car.Step(c, lane, car.Drive(c, lane, 0.86f), Frame60);
                }
                Assert.AreEqual(1f, took[1] / took[0], 0.004f, $"{c.Model}: Even should be {c.Even * took[1] / took[0]:0.0000}");
            }
        }

        [Test]
        public void ARaceTakesHalfAMinuteAndEitherLaneCanWin()
        {
            var dice = new System.Random(2);
            foreach (var c in Course.All)
            {
                var won = new int[2]; float all = 0f;
                for (int i = 0; i < 60; i++)
                {
                    var race = new SlotRace(c); race.Bots[0] = race.Bots[1] = true; race.Skill = 0.6f;
                    for (float t = 0f; t < 120f && !race.Over; t += Frame60) { race.Tick(Frame60); race.Drive(0, 0f, Frame60, dice, out _); race.Drive(1, 0f, Frame60, dice, out _); }
                    Assert.IsTrue(race.Over, c.Model);
                    won[race.Winner]++; all += race.Cars[race.Winner].Done;
                }
                TestContext.WriteLine($"{c.Model}: {c.Long:0.00} m, {all / 60f:0.0} s, {won[0]} to {won[1]}");
                Assert.That(all / 60f, Is.InRange(18f, 42f), c.Model);
                Assert.Greater(Mathf.Min(won[0], won[1]), 6, c.Model + " is decided by the lane");
            }
        }

        [Test]
        public void NothingMovesBeforeTheStart()
        {
            var race = new SlotRace(Course.All[0]);
            for (float t = 0f; t < SlotRace.Count - 0.1f; t += Frame60) { race.Tick(Frame60); race.Drive(0, 1f, Frame60, new System.Random(1), out _); }
            Assert.AreEqual(0f, race.Cars[0].Dist);
            Assert.AreEqual(-1, race.Winner);
        }

        [Test]
        public void TheOtherMachineSeesTheSameCar()
        {
            var a = new SlotRace(Course.All[1]) { Clock = 1f }; var b = new SlotRace(Course.All[1]);
            var dice = new System.Random(1);
            for (float t = 0f; t < 9f; t += Frame60)
            {
                a.Tick(Frame60); a.Drive(0, 1f, Frame60, dice, out _);
                var d = new List<float>(); a.Tell(0, d); Assert.AreEqual(SlotRace.Size, d.Count);
                b.Hear(0, d.ToArray(), true);
                Assert.AreEqual(a.Cars[0].Dist, b.Cars[0].Dist); Assert.AreEqual(a.Cars[0].Off, b.Cars[0].Off); Assert.AreEqual(a.Clock, b.Clock, 0.1f);
            }
        }
    }
}
