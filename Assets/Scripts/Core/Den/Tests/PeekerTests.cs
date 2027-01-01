using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>What's behind the bathroom's door.</summary>
    public class PeekerTests
    {
        const float Frame60 = 1f / 60f;
        static readonly Vector3 Eye = new Vector3(-1.4f, 1.15f, -5.6f);
        static readonly Vector3 Into = (new Vector3(0.13f, 0.9f, -6.25f) - Eye).normalized;

        static void Run(Peeker p, Vector3 eye, Vector3 way, float seconds) { for (float t = 0f; t < seconds; t += Frame60) p.Step(eye, way, Frame60); }

        static Peeker Lured()
        {
            var p = new Peeker();
            Run(p, Eye, Into, Peeker.Patience + Peeker.Creeps + 0.2f);
            Assert.AreEqual(1f, p.Out);
            return p;
        }

        [Test]
        public void ItOnlyComesOutForWhoeverStaresLongEnough()
        {
            var p = new Peeker();
            Run(p, Eye, Into, Peeker.Patience - 0.5f);
            Assert.IsFalse(p.Here);
            Run(p, Eye, Into, 1f);
            Assert.IsTrue(p.Here);
            Assert.Less(p.Out, 0.5f, "slowly");
        }

        [Test]
        public void NobodyElseGetsToSeeIt()
        {
            foreach (var (eye, to, why) in new[]
            {
                (Eye, new Vector3(-1.4f, 1.1f, -2f), "looks up the hallway"), (Eye, new Vector3(-3f, 1.1f, -5.7f), "looks into the bedroom"), (Eye, new Vector3(-0.78f, 1.1f, -5.45f), "looks at the door"),
                (new Vector3(-1.4f, 1.15f, -1f), new Vector3(0.13f, 0.9f, -6.25f), "is in the living room"), (new Vector3(1.2f, 1.15f, -3.5f), new Vector3(0.13f, 0.9f, -6.25f), "is in the nook, with a wall in between"),
                (new Vector3(-1.4f, 1.15f, -7f), new Vector3(0.13f, 0.9f, -5.6f), "is too far down the hallway to see in"),
            })
            {
                var p = new Peeker();
                for (int i = 0; i < 60 * 30; i++) { p.Step(eye, (to - eye).normalized, Frame60); Assert.IsFalse(p.Here, why); }
            }
        }

        [Test]
        public void AGlanceAsideIsForgivenButNotALongOne()
        {
            Vector3 aside = Vector3.forward;
            var p = new Peeker();
            Run(p, Eye, Into, 6f); Run(p, Eye, aside, 0.3f); Run(p, Eye, Into, 5f);
            Assert.IsTrue(p.Here);
            p = new Peeker();
            Run(p, Eye, Into, 6f); Run(p, Eye, aside, 3f); Run(p, Eye, Into, 6f);
            Assert.IsFalse(p.Here);
        }

        [Test]
        public void ItIsGoneBeforeTheyCanBeSure()
        {
            var p = Lured();
            Run(p, Eye, Vector3.forward, Peeker.Ducks + 0.05f);
            Assert.IsFalse(p.Here, "they looked away");

            p = Lured();
            Run(p, Eye + Vector3.back * 0.3f, Into, Peeker.Ducks + 0.05f);
            Assert.IsFalse(p.Here, "they took a step");

            p = Lured();
            Run(p, Eye, Into, Peeker.Stays);
            Assert.IsFalse(p.Here, "it doesn't stay forever");

            p = Lured();
            p.Step(new Vector3(0f, 1.2f, 0f), Into, Frame60);
            Assert.IsFalse(p.Here, "the picture is of another room");
        }

        [Test]
        public void ItPullsTheDoorShutAfterIt()
        {
            var p = Lured();
            Assert.AreEqual(0f, p.Shut);
            int slams = 0;
            for (float t = 0f; t < 90f; t += Frame60)
            {
                p.Step(Eye, t < 1f ? Vector3.forward : Into, Frame60); // and then they stare at the door
                if (p.Slammed) slams++;
                if (t > 0.6f) { Assert.AreEqual(1f, p.Shut); Assert.IsFalse(p.Here, "nobody looks through a door that's shut"); }
            }
            Assert.AreEqual(1, slams);

            var sofa = new Vector3(-1.4f, 1.1f, -1f);
            Run(p, sofa, Into, Peeker.Waits - 1f); Run(p, Eye, Into, 1f);
            Assert.AreEqual(1f, p.Shut, "they were back too soon");
            Run(p, sofa, Into, Peeker.Waits + Peeker.Airs + 0.2f);
            Assert.AreEqual(0f, p.Shut, "ajar again");
            Run(p, Eye, Into, Peeker.Patience + 0.5f);
            Assert.IsTrue(p.Here, "and it's still in there");
        }

        [Test]
        public void TheDoorIsShutAsWellIfTheyRunForIt()
        {
            var p = Lured();
            p.Step(new Vector3(-1.4f, 1.1f, -1f), Into, Frame60);
            Assert.IsTrue(p.Slammed); Assert.AreEqual(1f, p.Shut); Assert.IsFalse(p.Here);
            p = new Peeker();
            Run(p, Eye, Into, 5f);
            p.Step(new Vector3(-1.4f, 1.1f, -1f), Into, Frame60);
            Assert.AreEqual(0f, p.Shut, "it never showed itself");
        }

        [Test]
        public void TheyCanLookItInTheFace()
        {
            var p = new Peeker();
            Run(p, Eye, Into, Peeker.Patience + 0.1f);
            Vector3 face = (Peeker.Up(1f, Peeker.Face) - Eye).normalized;
            Run(p, Eye, face, Peeker.Creeps);
            Assert.AreEqual(1f, p.Out);
        }

        [Test]
        public void FromAllOverTheHallwayItPeeksRatherThanStandsThere()
        {
            int places = 0;
            for (float x = Floor.HallLeft + 0.2f; x < Floor.HallRight - 0.2f; x += 0.1f)
                for (float z = Floor.HallEnd + 0.2f; z < -Floor.Deep; z += 0.1f)
                {
                    var eye = new Vector3(x, 1.15f, z);
                    if (Peeker.Gap(eye) > 0f) for (float high = 0.05f; high < Peeker.High; high += 0.1f) Assert.LessOrEqual(Peeker.Seen(eye, 0f, high), 0.02f, $"before it comes out, from {eye}");
                    var way = (new Vector3(0.1f, 0.9f, -6.3f) - eye).normalized;
                    if (!Peeker.Stares(eye, way)) continue;
                    places++;
                    var p = new Peeker();
                    Run(p, eye, way, Peeker.Patience + Peeker.Creeps + 0.2f);
                    Assert.AreEqual(1f, p.Out, $"from {eye}");
                    float seen = Peeker.Seen(eye, p.Way, Peeker.Face), all = Peeker.Round(Peeker.Face) * 2f;
                    Assert.Greater(seen, 0.19f, $"too little of it, from {eye}");
                    Assert.Less(seen, all * 0.75f, $"too much of it, from {eye}");
                }
            Assert.Greater(places, 20);
        }

        [Test]
        public void ItFitsInThere()
        {
            const float rim = 0.52f, tub = Floor.BathNear + 0.74f; // hall.py: Tub
            for (float way = 0f; way <= 1f; way += 0.05f)
                for (float high = 0.02f; high < Peeker.High; high += 0.02f)
                {
                    Vector3 mid = Peeker.Up(way, high);
                    float r = Peeker.Round(high), a = Peeker.Lean(way) * Mathf.Deg2Rad;
                    Assert.Greater((new Vector2(mid.x, mid.z) - Peeker.Tip).magnitude, r - 0.015f, $"through the door, {way} out, at {high}");
                    Vector3 front = mid + new Vector3(0f, -Mathf.Sin(a), -Mathf.Cos(a)) * r;
                    if (front.y < rim - 0.04f) Assert.Greater(front.z, tub - 0.04f, $"through the tub, {way} out, at {high}");
                    Assert.Greater(front.y, -0.01f, "through the floor");
                }
        }
    }
}
