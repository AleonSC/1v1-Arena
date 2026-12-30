using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>What goes past the house, over hours of it.</summary>
    public class TrafficTests
    {
        const double From = 1_700_000_000.0; // a time of day like any other
        static List<Traffic.Mover> At(double t) { var all = new List<Traffic.Mover>(); Traffic.Now(t, all); return all; }

        [Test]
        public void TheSameTimeIsTheSameStreet()
        {
            var a = At(From + 12.34); var b = At(From + 12.34);
            Assert.IsNotEmpty(a);
            Assert.IsTrue(a.Select(m => (m.Id, m.At, m.Turn)).SequenceEqual(b.Select(m => (m.Id, m.At, m.Turn))));
            Assert.AreEqual(a.Count, a.Select(m => m.Id + m.Kind * 0L).Distinct().Count(), "everybody has a number of their own");
        }

        [Test]
        public void NobodyDrivesIntoAnybody()
        {
            for (double t = From; t < From + 4 * 3600; t += 0.25)
            {
                var cars = At(t).Where(m => m.Kind == 1).ToList();
                for (int i = 0; i < cars.Count; i++)
                    for (int j = 0; j < i; j++)
                    {
                        // Each of them a row of three circles.
                        Vector3 a = cars[i].At, b = cars[j].At;
                        if ((a - b).magnitude > 6f) continue;
                        Vector3 fa = Quaternion.Euler(0f, cars[i].Turn, 0f) * Vector3.forward * 1.5f, fb = Quaternion.Euler(0f, cars[j].Turn, 0f) * Vector3.forward * 1.5f;
                        for (int p = -1; p <= 1; p++) for (int q = -1; q <= 1; q++) Assert.Greater((a + fa * p - b - fb * q).magnitude, 2.0f, $"{t - From} s: {a} and {b}");
                    }
            }
        }

        [Test]
        public void NobodyJumps()
        {
            var was = At(From).ToDictionary(m => m.Id);
            for (double t = From + 0.05; t < From + 900; t += 0.05)
            {
                var now = At(t).ToDictionary(m => m.Id);
                foreach (var m in now.Values)
                {
                    if (!was.TryGetValue(m.Id, out var b)) { Assert.Less(m.There, 0.1f, "out of nowhere"); continue; }
                    Assert.Less((m.At - b.At).magnitude, (m.Kind == 1 ? 10.8f : 3.6f) * 0.05f + 0.01f, $"{m.Model} at {m.At}");
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(m.Turn, b.Turn)), m.Kind == 1 ? 5f : 14f, $"{m.Model} at {m.At}");
                    if (m.Kind == 1 && m.Speed < 0.05f) Assert.AreEqual(b.Gone, m.Gone, 0.02f);
                }
                foreach (var b in was.Values) if (!now.ContainsKey(b.Id)) Assert.Less(b.There, 0.1f, "into nothing");
                was = now;
            }
        }

        /// <summary>How far that is from the middle of the nearest street.</summary>
        static float Off(Vector3 p)
        {
            float a = -16f * Mathf.Deg2Rad;
            var d = new Vector2(p.x - (-1.07f + 21.25f * Mathf.Tan(a)), p.z - 20f);
            float s = d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a), q = d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a), front = Mathf.Abs(p.z - Traffic.Middle);
            return s > -3f ? Mathf.Min(front, Mathf.Abs(q)) : front;
        }

        [Test]
        public void CarsKeepToTheRoadAndPeopleToTheSidewalk()
        {
            for (double t = From; t < From + 1800; t += 0.7)
                foreach (var m in At(t))
                {
                    float off = Off(m.At);
                    if (m.Kind == 1) Assert.Less(off, 2.95f, $"{m.Model} at {m.At}"); // round the corner, where the kerb makes room
                    else { Assert.Greater(off, 4.0f, $"{m.Model} at {m.At}"); Assert.Less(off, 6.6f, $"{m.Model} at {m.At}"); }
                    Assert.AreEqual(Traffic.Land(m.At.x, m.At.z) + (m.Kind == 1 ? 0.112f : 0.05f), m.At.y, 0.04f);
                }
        }

        [Test]
        public void ThereIsSomethingToSee()
        {
            // From the front door: cars that pass, and people that do.
            int cars = 0, folk = 0, turns = 0;
            var seen = new HashSet<int>();
            for (double t = From; t < From + 3600; t += 0.5)
                foreach (var m in At(t))
                    if (Mathf.Abs(m.At.x + 2.3f) < 12f && m.At.z < 24f && seen.Add(m.Id)) { if (m.Kind == 1) cars++; else folk++; if (m.Kind == 1 && Off(m.At) > 0f && Mathf.Abs(Mathf.DeltaAngle(m.Turn, 90f)) > 8f && Mathf.Abs(Mathf.DeltaAngle(m.Turn, -90f)) > 8f) turns++; }
            Assert.Greater(cars, 200); Assert.Less(cars, 360);
            Assert.Greater(folk, 120);
            Assert.Greater(turns, 20);
        }

        [Test]
        public void StepsFitTheGround()
        {
            foreach (string who in new[] { "Man", "Runner", "Kid", "Dog" })
            {
                Vector3 a = Traffic.Gait(who, 100f), b = Traffic.Gait(who, 100.2f);
                Assert.Greater(Mathf.Repeat(b.x - a.x, Mathf.PI * 2f), 0.1f, who);
            }
        }

        [Test]
        public void WhatStandsThereStandsOnTheGround()
        {
            var lines = File.ReadAllLines(Path.Combine(Application.dataPath, "Resources", "Den", "StreetPlan.txt")).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split(' ')).ToList();
            float N(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            Assert.IsTrue(lines.Any(l => l[0] == "Land"), "the ground itself");
            Assert.GreaterOrEqual(lines.Count(l => l[0] == "lamp"), 8);
            int things = 0;
            foreach (var l in lines)
            {
                if (l[0] == "lamp" || l[0] == "Land" || l[0] == "Wires" || l[0] == "Boards") continue;
                Assert.AreEqual(10, l.Length, string.Join(" ", l));
                Assert.AreEqual(Traffic.Land(N(l[1]), N(l[3])), N(l[2]), l[0].StartsWith("Bush") ? 0.4f : 0.1f, string.Join(" ", l) + ": build it again (Art/Den/README.md)");
                float off = Off(new Vector3(N(l[1]), 0f, N(l[3])));
                Assert.Greater(off, 3.6f, string.Join(" ", l) + " stands in the road");
                things++;
            }
            Assert.Greater(things, 200);
        }
    }
}
