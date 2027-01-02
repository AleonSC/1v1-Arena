using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Spy.Sim;
using UnityEngine;

namespace Spy.Tests
{
    public class SpyTests
    {
        static Isle isle;
        static Isle Island => isle ?? (isle = new Isle(File.ReadAllBytes(Path.Combine(Application.dataPath, "Resources", "EyeSpy", "World.bytes"))));
        static Hunt New(int seed = 3) => new Hunt(Island, seed);

        /// <summary>Turns until the thing is right under the ring and nothing is in the way. False if it never shows.</summary>
        static bool Aim(Hunt h, Lens lens, int placed)
        {
            foreach (float pitch in new[] { 34f, 55f, 20f, 72f })
                for (int yaw = 0; yaw < 360; yaw += 15)
                {
                    lens.Yaw = yaw; lens.Pitch = pitch;
                    foreach (float up in new[] { 0.5f, 0.25f, 0.8f })
                    {
                        lens.Ring = lens.Spot(h.At(placed) + Vector3.up * (h.Shape(placed).Height * up));
                        if (Finger.At(h, lens) == placed) return true;
                    }
                }
            return false;
        }

        [Test]
        public void TheIslandIsFullOfThings()
        {
            Assert.GreaterOrEqual(Island.Things.Length, Rules.Around);
            Assert.GreaterOrEqual(Island.Spots.Length, Rules.Around);
            Assert.AreEqual(Island.Things.Length, Island.Things.Select(t => t.Name).Distinct().Count(), "two things with the same name");
            foreach (var t in Island.Things)
            {
                Assert.Greater(t.Shape.At.Length, 30, t.Name);
                Assert.That(t.Shape.Reach, Is.InRange(0.2f, 0.75f), t.Name);
                Assert.That(t.Shape.At.Min(v => v.y), Is.InRange(-0.01f, 0.01f), t.Name + " doesn't stand on the ground");
            }
            foreach (var s in Island.Spots) Assert.Less(new Vector2(s.At.x, s.At.z).magnitude, 8f);
        }

        [Test]
        public void BothMachinesDealTheSame()
        {
            for (int seed = 1; seed < 60; seed++)
            {
                Hunt a = New(seed), b = New(seed);
                CollectionAssert.AreEqual(a.All, b.All);
                CollectionAssert.AreEqual(a.List, b.List);
                Assert.AreEqual(Rules.Around, a.All.Select(p => p.What).Distinct().Count());
                Assert.AreEqual(Rules.Around, a.All.Select(p => p.Spot).Distinct().Count());
                Assert.AreEqual(Rules.List, a.List.Distinct().Count());
                for (int i = 0; i < Rules.List; i++) for (int j = 0; j < i; j++) Assert.GreaterOrEqual((a.At(a.List[i]) - a.At(a.List[j])).magnitude, Rules.Apart - 0.001f);
            }
            CollectionAssert.AreNotEqual(New(1).List, New(2).List);
        }

        [Test]
        public void EverythingOnTheListCanBeFound()
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                var h = New(seed);
                var lens = new Lens { Aspect = 0.89f };
                foreach (int placed in h.List) Assert.IsTrue(Aim(h, lens, placed), $"seed {seed}: nobody can see the {h.Isle.Things[h.All[placed].What].Name} at {h.At(placed)}");
            }
        }

        [Test]
        public void EveryHidingPlaceShowsFromSomewhere()
        {
            // Four deals see to it that every spot has had something on it
            var seen = new bool[Island.Spots.Length];
            for (int seed = 1; seed <= 6; seed++)
            {
                var h = New(seed);
                for (int i = 0; i < h.All.Length; i++) if (!seen[h.All[i].Spot]) seen[h.All[i].Spot] = Aim(h, new Lens(), i);
            }
            Assert.That(seen.Count(s => s), Is.GreaterThanOrEqualTo(seen.Length * 97 / 100));
        }

        [Test]
        public void TheFirstToFiveWins()
        {
            var h = New();
            for (int i = 0; i < 8; i++) { Assert.IsFalse(h.Over); Assert.AreEqual(Pick.Found, h.Try(i % 2, h.List[i])); }
            Assert.AreEqual(4, h.Count(0)); Assert.AreEqual(4, h.Count(1)); Assert.IsFalse(h.Over);
            h.Try(1, h.List[8]);
            Assert.IsTrue(h.Over); Assert.AreEqual(1, h.Winner);
        }

        [Test]
        public void TheWrongThingCostsAMoment()
        {
            var h = New();
            int other = Enumerable.Range(0, h.All.Length).First(i => h.Entry(i) < 0);
            Assert.AreEqual(Pick.Wrong, h.Try(0, other));
            Assert.AreEqual(Pick.Nothing, h.Try(0, h.List[0]), "it has to wait");
            Assert.AreEqual(Pick.Found, h.Try(1, h.List[0]), "but its rival doesn't");
            h.Step(Rules.Wait + 0.01f);
            Assert.AreEqual(Pick.Nothing, h.Try(0, h.List[0]), "gone already");
            Assert.AreEqual(0f, h.Wait[0], "which isn't wrong");
            Assert.AreEqual(Pick.Wrong, h.Try(0, Finger.Island));
            Assert.AreEqual(2, h.Misses[0]);
        }

        [Test]
        public void TimeRunsOut()
        {
            var h = New();
            h.Try(1, h.List[4]);
            h.Step(Rules.Seconds + 0.1f);
            Assert.IsTrue(h.Over); Assert.AreEqual(1, h.Winner);

            h = New();
            h.Step(Rules.Seconds + 0.1f);
            Assert.IsTrue(h.Sudden); Assert.IsFalse(h.Over);
            h.Try(0, h.List[2]);
            Assert.IsTrue(h.Over); Assert.AreEqual(0, h.Winner);

            h = New();
            h.Step(Rules.Seconds); h.Step(Rules.Extra + 0.1f);
            Assert.IsTrue(h.Over); Assert.AreEqual(-1, h.Winner);
        }

        [Test]
        public void ARingHelpsWhenNobodyFindsAnything()
        {
            var h = New();
            Assert.AreEqual(-1, h.Hinted);
            h.Step(Rules.Quiet + 0.1f);
            Assert.AreEqual(0, h.Hinted);
            h.Ring(out var at, out float wide);
            Assert.Greater(wide, Rules.RingTo * 2f);
            for (int i = 0; i < 12; i++)
            {
                h.Step(3f);
                h.Ring(out at, out wide);
                Vector3 off = at - h.At(h.List[0]); off.y = 0f;
                Assert.Less(off.magnitude, wide, "it isn't in there");
            }
            Assert.AreEqual(Rules.RingTo, wide, 0.01f);
            h.Try(0, h.List[0]);
            Assert.AreEqual(-1, h.Hinted);
        }

        [Test]
        public void TheOtherMachineHearsItAll()
        {
            Hunt a = New(77), b = New(77);
            a.Step(12.5f); a.Try(1, a.List[3]); a.Step(1f); a.Try(0, Finger.Island); a.Step(0.4f);
            var d = new float[Hunt.Size + 2];
            a.Save(d, 2);
            Assert.AreEqual(77, Hunt.SeedOf(d, 2));
            b.Load(d, 2);
            CollectionAssert.AreEqual(a.Owner, b.Owner); CollectionAssert.AreEqual(a.Wait, b.Wait); CollectionAssert.AreEqual(a.Misses, b.Misses);
            Assert.AreEqual(a.Clock, b.Clock); Assert.AreEqual(a.Quiet, b.Quiet);
        }

        // ---------------------------------------------------------------- the eye

        [Test]
        public void TheRingPointsWhereItShows([Values(0.89f, 1.78f)] float aspect, [Values(1f, 2.3f)] float zoom)
        {
            var lens = new Lens { Aspect = aspect, Yaw = 77f, Pitch = 41f, Zoom = zoom, Ring = new Vector2(-0.4f, 0.3f) };
            var spot = new Vector3(2.5f, 0.8f, -4f);
            Vector2 at = lens.Spot(spot);
            Assert.Less(Vector3.Cross(lens.Way(at), (spot - lens.Eye).normalized).magnitude, 0.001f);

            // And what the graphics card makes of it is the same
            Matrix4x4 v = lens.View, p = lens.Projection;
            Vector3 e = v.MultiplyPoint3x4(spot);
            float w = -e.z;
            Assert.AreEqual(at.x, (p.m00 * e.x + p.m02 * e.z) / w, 0.001f);
            Assert.AreEqual(at.y, (p.m11 * e.y + p.m12 * e.z) / w, 0.001f);
            Assert.That((p.m22 * e.z + p.m23) / w, Is.InRange(-1f, 1f));
        }

        [Test]
        public void LookingCloselyKeepsWhatIsUnderTheRing()
        {
            var lens = new Lens { Yaw = 200f, Ring = new Vector2(0.5f, -0.2f) };
            Vector3 way = lens.Way(lens.Ring);
            for (int i = 0; i < 60; i++) lens.Read(Vector2.zero, Vector2.zero, true, false, 1f / 60f);
            Assert.Greater(lens.Zoom, Rules.Near * 0.99f);
            Assert.Less((lens.Way(lens.Ring) - way).magnitude, 0.0001f);
        }

        [Test]
        public void TheIslandFitsInThePicture([Values(0.89f, 1.33f, 1.78f, 2.37f)] float aspect)
        {
            var lens = new Lens { Aspect = aspect };
            for (int yaw = 0; yaw < 360; yaw += 10)
            {
                lens.Yaw = yaw;
                for (int a = 0; a < 360; a += 10)
                {
                    Vector2 at = lens.Spot(new Vector3(8.35f * Mathf.Sin(a * Mathf.Deg2Rad), -0.6f, 8.35f * Mathf.Cos(a * Mathf.Deg2Rad)));
                    Assert.Less(Mathf.Abs(at.x), 1f);
                    Assert.That(at.y, Is.InRange(-0.68f, 1f), "under the list");
                }
                Assert.Less(lens.Spot(new Vector3(0f, 4.5f, 0f)).y, 0.75f, "behind the score");
            }
        }

        [Test]
        public void KeysAndMouseGetThere()
        {
            var lens = new Lens();
            for (int i = 0; i < 120; i++) lens.Read(new Vector2(1f, 0f), Vector2.zero, false, false, 1f / 60f);
            Assert.That(Mathf.DeltaAngle(0f, lens.Yaw), Is.Not.EqualTo(0f).Within(90f), "going round");
            lens.Reset(0f);
            for (int i = 0; i < 90; i++) lens.Read(Vector2.zero, new Vector2(2f, 0f), false, false, 1f / 60f);
            Assert.Greater(lens.Ring.x, 0.98f);
            Assert.AreNotEqual(0f, lens.Yaw, "pushed past the edge it turns the island");
            for (int i = 0; i < 300; i++) lens.Read(new Vector2(0f, 1f), new Vector2(0f, -9f), false, false, 1f / 60f);
            Assert.That(lens.Pitch, Is.InRange(Rules.Lowest, Rules.Highest));
            Assert.Greater(lens.Ring.y, -0.7f, "not onto the list");
        }

        // ---------------------------------------------------------------- the rest

        [Test]
        public void TheSunCastsShadows()
        {
            var h = New();
            var sun = new Sun(h);
            bool Lit(Vector3 at)
            {
                Vector3 m = Sun.ToMap.MultiplyPoint3x4(at);
                Assert.That(m.x, Is.InRange(0f, 1f)); Assert.That(m.y, Is.InRange(0f, 1f));
                return m.z < sun.Far[(int)(m.y * Sun.Wide) * Sun.Wide + (int)(m.x * Sun.Wide)] + 0.07f;
            }
            Assert.IsTrue(Lit(new Vector3(0f, 9f, 0f)));
            Assert.IsFalse(Lit(new Vector3(0f, 1f, 0f)), "inside the hill");
            int lit = 0, all = 0;
            for (float x = -7f; x <= 7f; x += 0.25f) for (float z = -7f; z <= 7f; z += 0.25f) if (x * x + z * z < 49f && x * x + z * z > 16f) { all++; if (Lit(new Vector3(x, 0.05f, z))) lit++; }
            Assert.That((float)lit / all, Is.InRange(0.3f, 0.9f));
        }

        static float Alone(float skill, int seed)
        {
            var h = New(seed);
            var brain = new Brain(skill, seed);
            while (!h.Over)
            {
                h.Step(1f / 60f);
                int pick = brain.Think(h, 1f / 60f);
                if (pick != Finger.Air) h.Try(1, pick);
            }
            Assert.AreEqual(1, h.Winner);
            return h.Clock;
        }

        [Test]
        public void TheBotGetsBetter()
        {
            float Usual(float skill) => (float)Enumerable.Range(1, 40).Average(i => Alone(skill, i));
            float easy = Usual(0f), middle = Usual(0.5f), hard = Usual(1f);
            Debug.Log($"Eye Spy's bot needs {easy:F0}, {middle:F0} and {hard:F0} s for five");
            Assert.Less(hard, middle); Assert.Less(middle, easy);
            Assert.That(hard, Is.InRange(18f, 50f)); Assert.That(easy, Is.InRange(50f, 130f));
        }
    }
}
