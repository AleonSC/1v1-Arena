using System;
using System.Linq;
using NUnit.Framework;
using Scrap.Sim;
using UnityEngine;

namespace Scrap.Tests
{
    /// <summary>Building, driving, hitting and breaking. How to run these: README, "Tests".</summary>
    public class ScrapTests
    {
        static readonly Build[] Ready = Build.Presets.Select(p => p.Build).ToArray();

        static Box Fight(Build a, Build b, int seed = 1)
        {
            var box = new Box(seed);
            box.Robots[0].Build = a; box.Robots[1].Build = b;
            var ok = new Pad { Act = true };
            for (int i = 0; i < 4 && box.Phase == Phase.Build; i++) box.Step(box.Robots[0].Done ? default : ok, box.Robots[1].Done ? default : ok);
            Assert.AreEqual(Phase.Set, box.Phase);
            while (box.Phase == Phase.Set) box.Step(default, default);
            return box;
        }
        static Build Known(Weapon w) => Ready.First(b => b.Weapon == w);

        [Test]
        public void EveryReadyMadeRobotMayFight()
        {
            foreach (var (name, build) in Build.Presets)
            {
                Assert.IsTrue(build.Legal, name + " is too heavy: " + build.Mass);
                Assert.IsTrue(new Build[] { build }[0].Known >= 0);
            }
            foreach (Weapon w in Enum.GetValues(typeof(Weapon))) Assert.IsTrue(Ready.Any(b => b.Weapon == w), "nobody has a " + w);
            foreach (Drive d in Enum.GetValues(typeof(Drive))) Assert.IsTrue(Ready.Any(b => b.Drive == d), "nobody has " + d);
        }

        /// <summary>A favorite is loaded with presses, whatever stands on the table, and is the same one that was saved.</summary>
        [Test]
        public void AFavoriteIsPutTogetherAgain()
        {
            var random = new System.Random(5);
            Build Any() { var b = new Build(); for (int r = 1; r < Build.Rows; r++) b[r] = random.Next(Build.Choices(r)); b.Slim(); return b; }
            for (int i = 0; i < 400; i++)
            {
                Build from = Any(), want = Any();
                if (!want.Legal) continue;
                Assert.IsTrue(Build.Read(want.Text(), out var read) && read.Same(want), want.Text());
                var box = new Box(i + 1);
                box.Robots[0].Build = from;
                int steps = 0;
                for (; box.Robots[0].Build.Towards(read, out var pad); steps++) { Assert.Less(steps, 70); box.Step(pad, default); }
                Assert.IsTrue(box.Robots[0].Build.Same(want));
                Assert.IsFalse(box.Robots[0].Done);
            }
            foreach (string no in new[] { null, "", "1,2,3", "1,2,3,4,5,6,7,8,9,10,x", "99,0,0,0,0,0,0,0,0,0,0", "-1,0,0,0,0,0,0,0,0,0,0", "0,0,0,2,0,6,6,6,6,6,0" }) Assert.IsFalse(Build.Read(no, out _), no);
        }

        /// <summary>The next round has the robots of the last one, whole again.</summary>
        [Test]
        public void TheNextRoundKeepsTheRobots()
        {
            var last = Fight(Ready[2], Ready[5]);
            last.Robots[0].Frame = 0.2f;
            var box = new Box(9);
            box.Rebuild(last);
            Assert.IsTrue(box.Robots[0].Build.Same(Ready[2]) && box.Robots[1].Build.Same(Ready[5]));
            Assert.AreEqual(1f, box.Robots[0].Frame);
            Assert.Less(box.Clock, Rules.BuildSeconds);
        }

        /// <summary>Whatever is put together: its hull is closed, its middle is inside, and time running out makes it light enough.</summary>
        [Test]
        public void AnythingCanBeBuilt()
        {
            var random = new System.Random(2);
            for (int i = 0; i < 3000; i++)
            {
                var b = new Build();
                for (int row = 1; row < Build.Rows; row++) b[row] = random.Next(Build.Choices(row));
                var s = new Spec(b);
                for (int f = 0; f < 6; f++) { Assert.Greater(s.Offsets[f], 0f); Assert.AreEqual(1f, s.Normals[f].magnitude, 1e-4f); Assert.Greater(s.Strength[f], 0f); }
                foreach (var p in s.Parts) Assert.Greater(s.Depth(p, out _), 0f, "a part sticks out");
                for (int c = 0; c < Rules.Cells; c++) Assert.AreEqual(c, s.Cell(Spec.FaceOf(c), s.CellAt(c)));
                Assert.AreEqual(b.Mass, s.Mass, 1e-3f);
                b.Slim();
                Assert.IsTrue(b.Legal);
            }
        }

        [Test]
        public void TooHeavyIsntReady()
        {
            var box = new Box(3);
            var b = Known(Weapon.Shell);
            b.Size = 2; b.Metal = Metal.Steel; b.Front = b.Sides = b.Back = b.Top = b.Belly = 6;
            box.Robots[0].Build = b;
            box.Step(new Pad { Act = true }, default); box.Step(new Pad { Act = true }, default);
            Assert.IsFalse(box.Robots[0].Done);
            for (int i = 0; i < 100f / Rules.Frame && box.Phase == Phase.Build; i++) box.Step(default, default);
            Assert.AreEqual(Phase.Set, box.Phase, "time is up");
            Assert.IsTrue(box.Robots[0].Build.Legal);
        }

        [Test]
        public void ItStandsStill([ValueSource(nameof(Ready))] Build b)
        {
            var box = Fight(b, b);
            var r = box.Robots[0];
            Vector3 at = r.At;
            for (int i = 0; i < 180; i++) box.Step(default, default);
            Assert.Less((r.At - at).magnitude, 0.02f);
            Assert.Less(r.Vel.magnitude + r.Spin.magnitude, 0.01f);
            Assert.Greater(r.Ay.y, 0.995f);
        }

        [Test]
        public void ItDrivesAndTurns([ValueSource(nameof(Ready))] Build b)
        {
            var box = Fight(b, b);
            var r = box.Robots[0];
            float top = 0f;
            for (int i = 0; i < 70; i++) { box.Step(new Pad { Go = 1f }, default); top = Mathf.Max(top, r.Vel.magnitude); }
            Assert.That(top, Is.InRange(r.Spec.TopSpeed * 0.8f, r.Spec.TopSpeed * 1.2f));
            Assert.Less(Mathf.Abs(r.At.z), 0.5f, $"not straight ahead: {b.Drive}");
            box = Fight(b, b); r = box.Robots[0];
            for (int i = 0; i < 60; i++) box.Step(new Pad { Turn = 1f }, default);
            Assert.Greater(r.Spin.y, 1.5f, "it should turn right");
            if (!r.Spec.Drive.Strafes) return;
            box = Fight(b, b); r = box.Robots[0];
            for (int i = 0; i < 60; i++) box.Step(new Pad { Side = 1f }, default);
            Assert.Less(r.At.z, -0.7f, "it should slide right");
        }

        /// <summary>Nothing comes from nothing: on the floor or in the air, energy only ever gets less without a motor.</summary>
        [Test]
        public void WhatIsThrownComesToRest([ValueSource(nameof(Ready))] Build b)
        {
            var box = Fight(b, b);
            var r = box.Robots[0];
            r.At += new Vector3(1.5f, 1.2f, 0f); r.Spin = new Vector3(5f, 3f, -6f); r.Vel = new Vector3(2f, 3f, 1f);
            float Energy() { var w = r.In(r.Spin); var i = r.Spec.Inertia; return 0.5f * r.Spec.Mass * r.Vel.sqrMagnitude + 0.5f * (w.x * w.x * i.x + w.y * w.y * i.y + w.z * w.z * i.z) + r.Spec.Mass * Rules.Gravity * r.At.y; }
            float most = Energy() * 1.05f;
            for (int i = 0; i < 400; i++) { box.Step(default, default); Assert.Less(Energy(), most); Assert.Greater(r.At.y, 0f); }
            Assert.Less(r.Vel.magnitude, 0.3f);
        }

        [TestCase(Weapon.Disc)] [TestCase(Weapon.Drum)] [TestCase(Weapon.Bar)] [TestCase(Weapon.Shell)]
        public void ItHitsHard(Weapon w)
        {
            var box = Fight(Known(w), Known(Weapon.Saw));
            Robot r = box.Robots[0], o = box.Robots[1];
            for (int i = 0; i < 420; i++) box.Step(new Pad { Fire = i == 0 }, default);
            Assert.Greater(Mathf.Abs(r.Rate), r.Spec.Weapon.Rate * 0.9f, "not up to speed after seven seconds");
            float most = 0f, before = 0.5f * r.Spec.WeaponInertia * r.Rate * r.Rate;
            int seen = box.Moments.Count;
            for (int i = 0; i < 180; i++)
            {
                box.Step(new Pad { Go = 1f }, default);
                for (; seen < box.Moments.Count; seen++) if (box.Moments[seen].Kind == Happening.Strike && box.Moments[seen].What < 2) most = Mathf.Max(most, box.Moments[seen].Power);
            }
            TestContext.WriteLine($"{w}: {before / 1000f:0.0} kJ spinning, {most / 1000f:0.0} kJ in the hardest hit");
            Assert.Greater(most, 2500f);
            Assert.Less(most, before * 1.3f);
            Assert.Greater(o.Wear.Sum() + 1f - o.Frame, 0.3f);
        }

        /// <summary>Wound up, or with a run at it, every weapon lands blows: each costs a good piece of the frame and breaks something.</summary>
        [Test]
        public void ABlowBreaksSomething([ValueSource(nameof(Ready))] Build b)
        {
            int blows = 0;
            for (int seed = 1; seed <= 5; seed++)
            {
                var box = Fight(b, Known(b.Weapon == Weapon.Saw ? Weapon.Disc : Weapon.Saw), seed);
                Brain one = new Brain(seed, 0.9f), two = new Brain(seed + 50, 0.3f);
                while (box.Phase == Phase.Fight)
                {
                    int seen = box.Moments.Count;
                    bool broke = false;
                    float frame = box.Robots[1].Frame;
                    box.Step(one.Think(box, 0), two.Think(box, 1));
                    Assert.LessOrEqual(box.Moments.Count - seen, box.Moments.Kept, "more happened in a step than is told");
                    for (; seen < box.Moments.Count; seen++)
                    {
                        var e = box.Moments[seen];
                        if (e.Who == 1 && e.Kind >= Happening.Hole && e.Kind <= Happening.Part) broke = true;
                        if (e.Kind != Happening.Toll || e.What != 1 || e.Who != 1) continue;
                        blows++;
                        Assert.Greater(e.Power, Mathf.Min(frame, 0.035f) - 0.001f);
                        Assert.IsTrue(broke, "nothing broke");
                    }
                }
            }
            TestContext.WriteLine($"{b.Weapon}: {blows / 5f:0.0} blows a fight");
            Assert.GreaterOrEqual(blows, 5);
        }

        /// <summary>A weapon that has only just been switched on scrapes; it takes nothing worth telling.</summary>
        [TestCase(Weapon.Disc)] [TestCase(Weapon.Drum)] [TestCase(Weapon.Bar)] [TestCase(Weapon.Shell)]
        public void WithoutWindingUpItOnlyScrapes(Weapon w)
        {
            var box = Fight(Known(w), Known(Weapon.Ram));
            Robot r = box.Robots[0], o = box.Robots[1];
            for (int i = 0; i < 240; i++)
            {
                r.Rate = Mathf.Clamp(r.Rate, -r.Spec.Weapon.Rate * 0.35f, r.Spec.Weapon.Rate * 0.35f);
                box.Step(new Pad { Go = 1f, Fire = i == 0 }, default);
            }
            Assert.Greater(o.Frame, 0.9f);
        }

        /// <summary>What one gets, the other gets too.</summary>
        [Test]
        public void HitsThrowBothBack()
        {
            var box = Fight(Known(Weapon.Disc), Known(Weapon.Ram));
            for (int i = 0; i < 420; i++) box.Step(new Pad { Fire = i == 0 }, default);
            Robot r = box.Robots[0], o = box.Robots[1];
            int seen = box.Moments.Count;
            for (int i = 0; i < 200; i++)
            {
                box.Step(new Pad { Go = 1f }, default);
                bool hit = false;
                for (; seen < box.Moments.Count; seen++) hit |= box.Moments[seen].Kind == Happening.Strike && box.Moments[seen].Power > 2000f;
                if (!hit) continue;
                Assert.Greater(o.Vel.magnitude, 0.5f);
                Assert.Less(Vector3.Dot(r.Vel, r.Az), r.Spec.TopSpeed * 0.9f);
                return;
            }
            Assert.Fail("it never hit");
        }

        [Test]
        public void TheFlipperThrows()
        {
            var box = Fight(Known(Weapon.Flipper), Known(Weapon.Saw));
            float top = 0f;
            for (int i = 0; i < 240; i++)
            {
                Robot r = box.Robots[0], o = box.Robots[1];
                box.Step(new Pad { Go = 1f, Fire = o.At.x - r.At.x < 1f }, default);
                top = Mathf.Max(top, o.At.y);
            }
            Assert.Greater(top, 0.7f);
        }

        [TestCase(Weapon.Hammer)] [TestCase(Weapon.Flipper)] [TestCase(Weapon.Crusher)] [TestCase(Weapon.Saw)] [TestCase(Weapon.Ram)]
        public void ItGetsBackOnItsFeet(Weapon w)
        {
            var b = Known(w);
            var box = Fight(b, Known(Weapon.Disc));
            var r = box.Robots[0];
            r.At.y += 0.4f; r.Turn *= Quaternion.AngleAxis(180f, Vector3.forward);
            for (int i = 0; i < 540; i++)
            {
                box.Step(new Pad { Fire = i % 90 < 8 && b.Extra != Extra.Righter, Alt = i % 110 < 8 }, default);
                if (i > 60 && r.Ay.y > 0.95f) return;
            }
            Assert.Fail("still on its back");
        }

        [Test]
        public void OnlyWhatWasHitBreaks()
        {
            var box = Fight(Known(Weapon.Disc), Known(Weapon.Saw));
            for (int i = 0; i < 420; i++) box.Step(new Pad { Fire = i == 0 }, default);
            var o = box.Robots[1];
            int seen = box.Moments.Count;
            for (int i = 0, after = 0; i < 300 && after < 1; i++) // after that it has been thrown round
            {
                box.Step(new Pad { Go = 1f }, default);
                for (; seen < box.Moments.Count; seen++) if (box.Moments[seen].Kind == Happening.Strike && box.Moments[seen].What == 0) after++;
            }
            float Of(Face f) { Rules.Grid((int)f, out int a, out int b); float sum = 0f; for (int i = 0; i < a * b; i++) sum += o.Wear[Rules.FirstCell((int)f) + i]; return sum; }
            Assert.Greater(Of(Face.Front) + Of(Face.Belly) + Of(Face.Top), 0f);
            Assert.AreEqual(0f, Of(Face.Back), "nothing touched its back");
        }

        [Test]
        public void WhoCantMoveIsCountedOut()
        {
            var box = Fight(Known(Weapon.Disc), Known(Weapon.Saw));
            for (int i = 0; i < 6; i++) box.Robots[1].Feet[i] = 0f;
            int ticks = 0;
            for (; box.Phase == Phase.Fight && ticks < 1200; ticks++) box.Step(default, default);
            Assert.AreEqual((Phase.Over, Ending.CountedOut, 0), (box.Phase, box.End, box.Winner));
            Assert.AreEqual(Rules.CountSeconds + Rules.CountGrace, ticks * Rules.Frame, 0.2f);
        }

        [Test]
        public void ThePitIsTheEnd()
        {
            var box = Fight(Known(Weapon.Disc), Known(Weapon.Saw));
            while (!box.PitOpen) box.Step(default, default);
            var o = box.Robots[1];
            Vector3 at = o.At; at.x = 0f; o.At = at;
            for (int i = 0; i < 90; i++) box.Step(default, default);
            Assert.AreEqual((Phase.Over, Ending.Pit, 0), (box.Phase, box.End, box.Winner));
        }

        [Test]
        public void ALostBrainIsTheEnd()
        {
            var box = Fight(Known(Weapon.Disc), Known(Weapon.Saw));
            box.Robots[0].Parts[(int)Part.Battery] = 0.0001f; box.Robots[0].Heat = 1.2f;
            for (int i = 0; i < 30; i++) box.Step(default, default);
            Assert.AreEqual((Ending.Unplugged, 1), (box.End, box.Winner));
        }

        /// <summary>Everybody against everybody: it ends, nobody leaves the box, and nobody always wins.</summary>
        [Test]
        public void AllAgainstAll()
        {
            int n = Ready.Length;
            var wins = new float[n]; var left = new int[n * n];
            System.Threading.Tasks.Parallel.For(0, n * n, k =>
            {
                int a = k / n, b = k % n;
                if (a >= b) return;
                var box = Fight(Ready[a], Ready[b], k);
                Brain one = new Brain(k, 0.7f), two = new Brain(k + 500, 0.7f);
                for (int i = 0; box.Phase == Phase.Fight; i++)
                {
                    box.Step(one.Think(box, 0), two.Think(box, 1));
                    foreach (var r in box.Robots) if (!(Mathf.Abs(r.At.x) < Rules.Half + 0.6f && Mathf.Abs(r.At.z) < Rules.Half + 0.6f && r.At.y > -3f && r.At.y < 8f)) left[k] = 1;
                }
                lock (wins) { wins[a] += box.Winner == 0 ? 1f : box.Winner < 0 ? 0.5f : 0f; wins[b] += box.Winner == 1 ? 1f : box.Winner < 0 ? 0.5f : 0f; }
            });
            for (int i = 0; i < n; i++) TestContext.WriteLine($"{Build.Presets[i].Name}: {wins[i]} of {n - 1}");
            Assert.AreEqual(0, left.Sum(), "somebody left the box");
            foreach (float w in wins) Assert.That(w, Is.InRange(0.5f, n - 1.5f));
        }

        [Test]
        public void LitterComesToRest()
        {
            var box = Fight(Known(Weapon.Disc), Known(Weapon.Saw));
            var litter = new Litter();
            for (int i = 0; i < 20; i++) litter.Shed(Litter.Plate, 0, i, new Vector3(-1f + i * 0.1f, 1f, 2f), Quaternion.identity, new Vector3(0.2f, 0.003f + 0.01f * (i % 4), 0.1f), 4f, new Vector3(i % 3 - 1f, 4f, i % 5 - 2f), new Vector3(i, 7f, -i));
            for (int i = 0; i < 600; i++) litter.Step(box, Rules.Frame);
            foreach (var p in litter.All) { if (!p.On) continue; Assert.That(p.At.y, Is.InRange(-0.02f, 0.35f)); Assert.Less(p.Vel.magnitude, 0.15f); }
        }
    }
}
