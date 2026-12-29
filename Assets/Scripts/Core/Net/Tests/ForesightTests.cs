using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Foresight.Tests
{
    /// <summary>What the games that play ahead have in common. How to run these: README, "Tests".</summary>
    public class ForesightTests
    {
        [Test]
        public void WhatIsNothingTakesNoPlaceOnTheTape()
        {
            var tape = new Tape();
            float a = 0f, b = 3.5f, c = 0f; bool yes = true, no = false; Vector2 v = new Vector2(0f, -2f);
            void All(Tape t) { t.Open(); t.Rare(ref a); t.Rare(ref b); t.Rare(ref yes); t.Rare(ref c); t.Rare(ref no); t.Rare(ref v); t.Close(); }
            All(tape.Start(true));
            Assert.AreEqual(3, tape.At, "which, and the two that are something");
            a = c = 9f; b = 0f; yes = false; no = true; v = Vector2.one;
            All(tape.Start(false));
            Assert.AreEqual((0f, 3.5f, 0f, true, false, new Vector2(0f, -2f)), (a, b, c, yes, no, v));
        }

        [Test]
        public void TooMuchForOneNumberIsNoticed()
        {
            var tape = new Tape().Start(true);
            tape.Open();
            float v = 1f;
            for (int i = 0; i < 25; i++) tape.Rare(ref v);
            Assert.Throws<InvalidOperationException>(tape.Close);
        }

        [Test]
        public void AListOfYesAndNoGoesOver([Values(1, 24, 25, 100)] int many)
        {
            var random = new System.Random(many);
            var list = Enumerable.Range(0, many).Select(_ => random.Next(2) == 0).ToArray();
            var copy = new bool[many];
            var tape = new Tape();
            tape.Start(true).Do(list);
            Assert.AreEqual((many + 23) / 24, tape.At);
            tape.Start(false).Do(copy);
            CollectionAssert.AreEqual(list, copy);
        }

        [Test]
        public void TheDiceFallTheSameOnBothMachines()
        {
            var one = new Dice(12);
            for (int i = 0; i < 50; i++) one.Next(6);
            var other = new Dice(1);
            var tape = new Tape();
            one.Sync(tape.Start(true)); other.Sync(tape.Start(false));
            for (int i = 0; i < 50; i++) Assert.AreEqual(one.NextDouble(), other.NextDouble());
        }

        [Test]
        public void TheDiceAreFair()
        {
            var dice = new Dice(3);
            var fell = new int[6];
            double sum = 0;
            for (int i = 0; i < 60000; i++) { fell[dice.Next(6)]++; double v = dice.NextDouble(); sum += v; Assert.That(v, Is.InRange(0.0, 0.9999999999)); }
            foreach (int n in fell) Assert.That(n, Is.InRange(9500, 10500));
            Assert.AreEqual(0.5, sum / 60000, 0.01);
            Assert.AreNotEqual(new Dice(1).Next(1 << 24), new Dice(2).Next(1 << 24));
        }
    }
}
