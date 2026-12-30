using System;
using System.IO;
using System.Linq;
using Cosplay.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Cosplay.Tests
{
    public class CosplayTests
    {
        static Venue venue;
        static Venue Hall => venue ?? (venue = new Venue(File.ReadAllBytes(Path.Combine(Application.dataPath, "Resources", "Cosplay", "World.bytes"))));
        static Shoot New(int seed = 3) => new Shoot(Hall, seed);

        /// <summary>Points the phone at somebody's chest, zoomed in as far as it goes.</summary>
        static Gaze Aim(Shoot s, int person, float zoom = Rules.ZoomTo)
        {
            Vector3 d = s.At(person) + Vector3.up * 1.2f - s.Venue.Eye;
            return new Gaze { Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Pitch = Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg, Zoom = zoom };
        }

        static int Stranger(Shoot s) => Enumerable.Range(0, s.People.Length).First(i => s.Entry(i) < 0);

        // ---------------------------------------------------------------- the hall

        [Test]
        public void TheHallIsWhole()
        {
            Assert.AreEqual(10, Hall.Heads.Length); Assert.AreEqual(10, Hall.Bodies.Length);
            Assert.Greater(Hall.Visitors.Length, 80); Assert.Greater(Hall.Spots.Length, 4000);
            Assert.AreEqual(Hall.Costumes, Enumerable.Range(0, Hall.Costumes).Select(Hall.Name).Distinct().Count());
            var all = Hall.Heads.Concat(Hall.Bodies).Select(h => h.Levels).Concat(Hall.Visitors).SelectMany(l => l).Concat(new[] { Hall.Hall }).ToArray();
            foreach (var s in all)
            {
                Assert.AreEqual(0, s.Corners.Length % 3);
                Assert.Less(s.Corners.Max(), s.At.Length); Assert.GreaterOrEqual(s.Corners.Min(), 0);
                // Unity shows the side from which the corners go round clockwise, which is where they face
                int right = 0, wrong = 0;
                for (int i = 0; i < s.Corners.Length; i += 3)
                {
                    int a = s.Corners[i], b = s.Corners[i + 1], c = s.Corners[i + 2];
                    float d = Vector3.Dot(Vector3.Cross(s.At[b] - s.At[a], s.At[c] - s.At[a]), s.Facing[a] + s.Facing[b] + s.Facing[c]);
                    if (d > 0f) right++; else if (d < 0f) wrong++;
                }
                Assert.Less(wrong, right * 0.05f + 1f);
            }
            foreach (var l in Hall.Visitors.Concat(Hall.Bodies.Select(b => b.Levels)))
            {
                Assert.Greater(l[0].Corners.Length, l[1].Corners.Length); Assert.Greater(l[1].Corners.Length, l[2].Corners.Length); Assert.Greater(l[2].Corners.Length, l[3].Corners.Length);
                foreach (var s in l) { Assert.That(s.At.Min(v => v.y), Is.InRange(-0.12f, 0.1f), "stands on the floor"); Assert.That(s.At.Max(v => v.y), Is.InRange(1.3f, 3.6f)); }
            }
        }

        [Test]
        public void SignsCanBeRead()
        {
            Assert.Greater(Hall.Signs.Length, 80);
            foreach (var s in Hall.Signs)
            {
                Assert.Greater(Vector3.Dot(Vector3.Cross(s.A - s.B, s.C - s.B), Hall.Eye - s.A), 0f, "seen from behind");
                Assert.Greater(Vector3.Dot(s.B - s.A, new Vector3(s.A.z, 0f, -s.A.x)), 0f, "from left to right");
                Assert.That(s.Part.x, Is.InRange(0f, 1f)); Assert.That(s.Part.x + s.Part.width, Is.InRange(0f, 1f)); Assert.That(s.Part.y + s.Part.height, Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void OneSeesAsFarAsTheHall()
        {
            // Down to the floor, 20 m away
            float floor = Hall.Far(new Vector3(0f, -Hall.Eye.y, 8f));
            Assert.That(floor, Is.InRange(4f, 12f));
            foreach (var s in Hall.Spots.Where(s => s.Shows == 18).Take(300))
            {
                var way = new Vector3(s.At.x, 1.2f, s.At.y) - Hall.Eye;
                Assert.Greater(Hall.Far(way), way.magnitude - 1f);
            }
            Assert.Greater(Hall.Far(Vector3.back), 500f, "nobody looks there");
        }

        // ---------------------------------------------------------------- who is there

        [Test]
        public void BothMachinesFillItTheSame()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                Shoot a = New(seed), b = New(seed);
                CollectionAssert.AreEqual(a.People, b.People); CollectionAssert.AreEqual(a.List, b.List);
            }
            CollectionAssert.AreNotEqual(New(1).People.Select(p => p.Look), New(2).People.Select(p => p.Look));
        }

        [Test]
        public void NobodyLooksLikeSomebodyOnTheList()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var s = New(seed);
                Assert.AreEqual(Rules.List, s.List.Distinct().Count());
                var looks = s.List.Select(i => s.People[i].Look).ToArray();
                Assert.AreEqual(Rules.List, looks.Select(l => l / Hall.Bodies.Length).Distinct().Count(), "heads"); Assert.AreEqual(Rules.List, looks.Select(l => l % Hall.Bodies.Length).Distinct().Count(), "bodies");
                foreach (int look in looks)
                {
                    Assert.AreEqual(1, s.People.Count(p => p.Look == look), "only one " + Hall.Name(look));
                    Assert.Greater(s.People.Count(p => p.Look < Hall.Costumes && p.Look / Hall.Bodies.Length == look / Hall.Bodies.Length), 5, "and others with the head");
                    Assert.Greater(s.People.Count(p => p.Look < Hall.Costumes && p.Look % Hall.Bodies.Length == look % Hall.Bodies.Length), 5, "and with the body");
                }
                Assert.Greater(s.People.Length, 4000);
            }
        }

        [Test]
        public void EverybodyOnTheListCanBePhotographed()
        {
            float nearest = 999f, furthest = 0f;
            for (int seed = 1; seed <= 40; seed++)
            {
                var s = New(seed);
                for (int e = 0; e < Rules.List; e++)
                {
                    int who = s.List[e];
                    float far = s.People[who].At.magnitude;
                    nearest = Mathf.Min(nearest, far); furthest = Mathf.Max(furthest, far);
                    Assert.That(far, Is.InRange(Rules.Nearest, Rules.Furthest));
                    for (int f = 0; f < e; f++) Assert.Greater((s.At(who) - s.At(s.List[f])).magnitude, 3f);
                    var g = Aim(s, who);
                    Assert.That(g.Yaw, Is.InRange(-Rules.Aside, Rules.Aside)); Assert.That(g.Pitch, Is.InRange(Rules.Down, Rules.Up));
                    Assert.AreEqual(who, g.At(s, out float big), $"seed {seed}: something is in front of the {s.Name(e)}");
                    Assert.Greater(big, Rules.Big, "too far away to photograph");
                }
            }
            Assert.Less(nearest, 25f); Assert.Greater(furthest, 60f);
        }

        // ---------------------------------------------------------------- the phone

        [Test]
        public void ThePhoneShowsWhoIsInTheMiddle()
        {
            var s = New();
            int who = s.List[0];
            var g = Aim(s, who);
            Assert.Less(g.Spot(s.At(who) + Vector3.up * 1.2f - Hall.Eye, g.Tall).magnitude - g.Spot(s.At(who) + Vector3.up * 1.2f - Hall.Eye, g.Tall).z, 0.01f);
            // A little beside them still counts, for those on the list
            g.Yaw += g.Tall * 0.05f; Assert.AreEqual(who, g.At(s, out _));
            g.Yaw += g.Tall * 1.5f; Assert.AreNotEqual(who, g.At(s, out _));
            // Up in the air there's nobody
            g.Pitch = Rules.Up; Assert.AreEqual(-1, g.At(s, out _));
        }

        [Test]
        public void ZoomingInMakesThemBigger()
        {
            var s = New();
            int same = 0;
            foreach (int who in s.List)
            {
                Assert.AreEqual(who, Aim(s, who).At(s, out float near));
                if (Aim(s, who, 5f).At(s, out float half) != who) continue; // a hand's breadth beside them is somebody else
                same++;
                Assert.AreEqual(near * 0.5f, half, near * 0.03f);
            }
            Assert.Greater(same, 1);
        }

        [Test]
        public void TheViewKeepsThePhoneInSightAndStandsStillOtherwise()
        {
            var g = new Gaze(); g.Reset(0f);
            float yaw = g.ViewYaw, pitch = g.ViewPitch;
            g.Yaw = -5f; for (int i = 0; i < 100; i++) g.Turn(1f / 60f);
            Assert.AreEqual(yaw, g.ViewYaw, 0.001f); Assert.AreEqual(pitch, g.ViewPitch, 0.001f);
            foreach (float y in new[] { -Rules.Aside, Rules.Aside })
                foreach (float p in new[] { Rules.Down, Rules.Up })
                {
                    g.Yaw = y; g.Pitch = p;
                    for (int i = 0; i < 200; i++) g.Turn(1f / 60f);
                    Assert.That(g.Aim.x, Is.InRange(-0.42f, 0.28f), "between the list and the phone"); Assert.That(g.Aim.y, Is.InRange(-0.33f, 0.33f));
                }
        }

        [Test]
        public void ThereIsLightWhereverSomebodyStands()
        {
            foreach (var s in Hall.Spots) { Assert.Greater(s.Lamp.w, 0f); Assert.AreEqual(1f, new Vector3(s.Lamp.x, s.Lamp.y, s.Lamp.z).magnitude, 0.03f); Assert.Greater(s.Lamp.y, 0f, "from above"); }
        }

        [Test]
        public void MouseKeysAndWheelWork()
        {
            var g = new Gaze(); g.Reset(0f);
            for (int i = 0; i < 200; i++) g.Read(new Vector2(1f, 0.5f), 0f, false, 1f / 60f);
            Assert.AreEqual(Rules.Aside, g.Yaw); Assert.AreEqual(Rules.Up, g.Pitch);
            for (int i = 0; i < 30; i++) g.Read(Vector2.zero, 1f, false, 1f / 60f);
            Assert.AreEqual(Rules.ZoomTo, g.Zoom, 0.1f);
            float yaw = g.Yaw; g.Read(new Vector2(-1f, 0f), 0f, false, 1f / 60f); float slow = yaw - g.Yaw;
            g.Reset(0f); yaw = g.Yaw; g.Read(new Vector2(-1f, 0f), -9f, false, 1f / 60f);
            Assert.Less(slow, (yaw - g.Yaw) * 0.6f, "slower when it's zoomed in");
            for (int i = 0; i < 60; i++) g.Read(Vector2.zero, -1f, false, 1f / 60f);
            Assert.AreEqual(Rules.ZoomFrom, g.Zoom, 0.05f);
        }

        // ---------------------------------------------------------------- the rules

        [Test]
        public void TheFirstToThreeWins()
        {
            var s = New();
            for (int i = 0; i < 4; i++) { Assert.IsFalse(s.Over); Assert.AreEqual(Photo.Found, s.Try(i % 2, s.List[i])); s.Step(Rules.Shutter + 0.01f); }
            Assert.IsFalse(s.Over);
            s.Try(1, s.List[4]);
            Assert.IsTrue(s.Over); Assert.AreEqual(1, s.Winner);
        }

        [Test]
        public void TheWrongPersonCostsAMoment()
        {
            var s = New();
            Assert.AreEqual(Photo.Wrong, s.Try(0, Stranger(s)));
            Assert.AreEqual(Photo.Nobody, s.Try(0, s.List[0]), "it has to wait");
            Assert.AreEqual(Photo.Found, s.Try(1, s.List[0]), "but its rival doesn't");
            s.Step(Rules.Wait + 0.01f);
            Assert.AreEqual(Photo.Nobody, s.Try(0, s.List[0]), "gone already");
            Assert.AreEqual(1, s.Misses[0], "which isn't wrong");
            Assert.AreEqual(Photo.Nobody, s.Try(1, -1));
        }

        [Test]
        public void TimeRunsOut()
        {
            var s = New();
            s.Try(1, s.List[4]); s.Step(Rules.Seconds + 0.1f);
            Assert.IsTrue(s.Over); Assert.AreEqual(1, s.Winner);

            s = New(); s.Step(Rules.Seconds + 0.1f);
            Assert.IsTrue(s.Sudden); Assert.IsFalse(s.Over);
            s.Try(0, s.List[2]);
            Assert.IsTrue(s.Over); Assert.AreEqual(0, s.Winner);

            s = New(); s.Step(Rules.Seconds); s.Step(Rules.Extra + 0.1f);
            Assert.IsTrue(s.Over); Assert.AreEqual(-1, s.Winner);
        }

        [Test]
        public void TheLoudspeakersHelp()
        {
            var s = New();
            Assert.AreEqual(-1, s.Called);
            s.Step(Rules.Quiet + 0.1f);
            Assert.AreEqual(0, s.Called);
            Assert.IsNotEmpty(s.Whereabouts(0));
            float wide = 0f;
            for (int i = 0; i < 12; i++)
            {
                s.Spotlight(out var at, out wide);
                Assert.Less((at - s.At(s.List[0])).magnitude, wide, "they aren't in it");
                s.Step(3f);
            }
            Assert.AreEqual(Rules.SpotTo, wide, 0.01f);
            s.Try(0, s.List[0]);
            Assert.AreEqual(-1, s.Called);
        }

        [Test]
        public void TheOtherMachineHearsItAll()
        {
            Shoot a = New(77), b = New(77);
            a.Step(12.5f); a.Try(1, a.List[3]); a.Step(1f); a.Try(0, Stranger(a)); a.Step(0.4f);
            var d = new float[Shoot.Size + 2];
            a.Save(d, 2);
            Assert.AreEqual(77, Shoot.SeedOf(d, 2));
            b.Load(d, 2);
            CollectionAssert.AreEqual(a.Owner, b.Owner); CollectionAssert.AreEqual(a.Wait, b.Wait); CollectionAssert.AreEqual(a.Misses, b.Misses);
            Assert.AreEqual(a.Clock, b.Clock); Assert.AreEqual(a.Quiet, b.Quiet);

            var g = new Gaze { Yaw = 12f, Pitch = -9f, Zoom = 6f };
            var other = new Gaze();
            g.Save(d, 0); other.Follow(d, 0, 1f);
            Assert.AreEqual(g.Yaw, other.Yaw); Assert.AreEqual(g.Pitch, other.Pitch); Assert.AreEqual(g.Zoom, other.Zoom);
            d[1] = float.NaN; other.Follow(d, 0, 1f); Assert.AreEqual(g.Pitch, other.Pitch);
        }

        // ---------------------------------------------------------------- the bot

        static float Alone(float skill, int seed)
        {
            var s = New(seed);
            var brain = new Brain(skill, seed);
            while (!s.Over) { s.Step(1f / 30f); int who = brain.Think(s, 1f / 30f); if (who >= 0) s.Try(1, who); }
            return s.Clock;
        }

        [Test]
        public void TheBotGetsBetter()
        {
            float Usual(float skill) => (float)Enumerable.Range(1, 40).Average(i => Alone(skill, i));
            float easy = Usual(0f), middle = Usual(0.5f), hard = Usual(1f);
            Debug.Log($"Say Cheese's bot needs {easy:F0}, {middle:F0} and {hard:F0} s for three");
            Assert.Less(hard, middle); Assert.Less(middle, easy);
            Assert.That(hard, Is.InRange(25f, 65f)); Assert.That(easy, Is.InRange(75f, 180f));
        }
    }
}
