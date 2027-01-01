using System;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>The cabin in the yard's tree, and the stairs round the trunk.</summary>
    public class TreehouseTests
    {
        const float Dt = 1f / 60f;
        static readonly Vector2[] Aloft = { Treehouse.OnPlan(8.7f, 3.0f), Treehouse.OnPlan(8.9f, 0.9f), Treehouse.OnPlan(10.5f, 0.65f), Treehouse.OnPlan(9.6f, 0.6f), Treehouse.OnPlan(10.65f, 2.05f), Treehouse.OnPlan(9.6f, 1.9f) };
        static readonly Vector2[] Lawn = { new Vector2(5.4f, 0.4f), new Vector2(9.9f, 1.2f), new Vector2(11.8f, 2.9f), new Vector2(10.3f, 4.6f), new Vector2(8.4f, 3.4f), new Vector2(9.2f, -2.6f), new Vector2(11.2f, 0.9f) };

        static (Party, Guest) Somebody(Vector2 at)
        {
            var p = new Party(1);
            p.Guests[0].Set(Doing.Free);
            p.Guests[0].At = at;
            return (p, p.Guests[0]);
        }

        /// <summary>The way a click on the floor has them walk.</summary>
        static float Stroll(Party p, Guest g, Vector2 to, float most = 30f, Action each = null)
        {
            float t = 0f;
            while (t < most)
            {
                Vector2 off = Floor.From(g.At, to) - g.At;
                if (off.magnitude < 0.1f) return t;
                p.Yard.For(0, g.At, to);
                Vector2 next = Floor.Way(g.At, to), way = next == to ? off.normalized * Mathf.Clamp(off.magnitude * 3f, 0.35f, 1f) : (Floor.From(g.At, next) - g.At).normalized;
                g.Step(Dt, way, p);
                p.StepDoor(Dt);
                each?.Invoke();
                t += Dt;
            }
            return t;
        }

        [Test]
        public void UpTheStairsAndDownAgain()
        {
            var (p, g) = Somebody(new Vector2(3.0f, 0.3f));
            Vector3 was = g.Feet;
            void Smooth()
            {
                Assert.Less((g.Feet - was).magnitude, 0.16f, $"no jump at {g.At}");
                Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.06f), $"in the way at {g.At}");
                was = g.Feet;
            }
            Assert.Less(Stroll(p, g, Aloft[2], 30f, Smooth), 16f, $"up, got to {g.At}");
            Assert.IsTrue(Treehouse.Aloft(g.At));
            Assert.AreEqual(Treehouse.Up, g.Feet.y, 1e-3f);
            Assert.AreEqual(0.65f, g.Feet.z, 0.11f, "the cabin is where it stands, whatever the plan says");
            Assert.Less(Stroll(p, g, new Vector2(3.0f, 0.3f), 30f, Smooth), 16f, $"and down, got to {g.At}");
            Assert.IsFalse(Floor.InYard(g.At));
        }

        [Test]
        public void EveryCornerOfItIsReached()
        {
            foreach (var at in Aloft.Concat(Lawn)) Assert.IsFalse(Floor.Blocked(at), at.ToString());
            foreach (var from in Aloft.Concat(Lawn))
                foreach (var to in Aloft.Concat(Lawn))
                {
                    var (p, g) = Somebody(from);
                    Assert.Less(Stroll(p, g, to), 14f, $"{from} to {to}, got to {g.At}");
                }
        }

        [Test]
        public void SomebodyUpThereGetsToASeat()
        {
            foreach (int seat in new[] { 0, 5, 12 })
            {
                var (p, g) = Somebody(Aloft[2]);
                g.Go(Use.Seat, seat);
                for (float t = 0f; t < 24f && g.Now == Doing.Walking; t += Dt) { g.Step(Dt, Vector2.zero, p); p.StepDoor(Dt); }
                Assert.AreNotEqual(Doing.Walking, g.Now);
                Assert.Less((g.At - Floor.Seats[seat].At).magnitude, 0.6f, $"seat {seat}");
            }
        }

        [Test]
        public void NothingStandsOnTheLawnBelowIt()
        {
            for (float x = Treehouse.PorchLeft; x < Treehouse.Right; x += 0.1f)
                for (float z = Treehouse.PorchNear; z < Treehouse.Far - 0.25f; z += 0.1f)
                    Assert.IsFalse(Floor.Blocked(new Vector2(x, z)), $"at {x}, {z}");
        }

        [Test]
        public void NobodyFallsOffOrWalksThroughIt()
        {
            foreach (var from in Aloft.Concat(Lawn).Concat(new[] { Treehouse.Below, Treehouse.Corners[9], Treehouse.Corners[11] }))
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI / 12f;
                    var (p, g) = Somebody(Floor.Clear(from));
                    Vector3 was = g.Feet;
                    for (int n = 0; n < 420; n++)
                    {
                        float turn = a + (n > 210 ? 1.9f : 0f); // and on along whatever stopped them
                        g.Step(Dt, new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)), p);
                        Assert.Less((g.Feet - was).magnitude, 0.21f, $"a jump from {was} to {g.Feet}, on the way {i} from {from}");
                        Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.03f), $"in the way at {g.At}, on the way {i} from {from}");
                        was = g.Feet;
                    }
                }
        }

        [Test]
        public void TheStairsAreClimbedOnTheStick()
        {
            var (p, g) = Somebody(Treehouse.Below);
            // Round the trunk, the way somebody steers who sees it: always a quarter turn from it.
            for (float t = 0f; t < 6f && !Treehouse.Aloft(g.At); t += Dt)
            {
                Vector3 feet = g.Feet;
                float a = Treehouse.Angle(new Vector2(feet.x, feet.z)) * Mathf.Deg2Rad;
                g.Step(Dt, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), p);
            }
            Assert.IsTrue(Treehouse.Aloft(g.At), $"got to {g.At}");
        }

        [Test]
        public void TwoOfThemOnlyBumpWhenTheyAreNextToEachOther()
        {
            var p = new Party(2);
            Guest a = p.Guests[0], b = p.Guests[1];
            a.Set(Doing.Free); b.Set(Doing.Free);
            a.At = Treehouse.OnPlan(9.6f, 1.9f); b.At = new Vector2(9.6f, 1.9f);
            Vector2 was = b.At;
            for (int i = 0; i < 30; i++) { a.Step(Dt, Vector2.zero, p); b.Step(Dt, new Vector2(0.01f, 0f), p); }
            Assert.Less((b.At - was).magnitude, 0.02f, "one is right over the other's head");
            a.At = Treehouse.Corners[8]; b.At = Treehouse.Below;
            for (int i = 0; i < 90; i++) { a.Step(Dt, Vector2.zero, p); b.Step(Dt, new Vector2(0.5f, 0.87f), p); }
            Assert.Greater((Floor.From(a.At, b.At) - a.At).magnitude, Floor.Body * 1.5f, "one is on the stairs, and the other one wants to get up them");
        }

        [Test]
        public void TheCameraShowsWhoeverIsUpThere([Values(1.25f, 16f / 9f, 2.3f)] float aspect)
        {
            foreach (var who in Aloft.Concat(Treehouse.Corners.Where(c => Treehouse.In(c))))
            {
                Vector3 feet = Floor.World(who, Treehouse.High(who));
                Treehouse.Seen(aspect, feet, 0f, 0f, out var at, out var look, out float fov);
                Vector3 way = (look - at).normalized, right = Vector3.Cross(Vector3.up, way).normalized, up = Vector3.Cross(way, right), to = feet + Vector3.up * 0.9f - at;
                float far = Vector3.Dot(to, way), half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * far;
                Assert.Greater(far, 0.3f, who.ToString());
                Assert.Less(Mathf.Abs(Vector3.Dot(to, up)), half, $"{feet} from {at}");
                Assert.Less(Mathf.Abs(Vector3.Dot(to, right)), half * aspect, $"{feet} from {at}");
                // Not through the floor: either all the way below it, or all the way over it.
                Vector3 chest = feet + Vector3.up * 0.95f;
                foreach (float z in new[] { Treehouse.Near - 0.1f, Treehouse.Far + 0.06f })
                    if (chest.z > z) { float y = Mathf.Lerp(at.y, chest.y, (z - at.z) / (chest.z - at.z)); Assert.IsTrue(y > Treehouse.Up || y < Treehouse.Up - 0.34f, $"{feet} is behind its floor"); }
            }
        }

        [Test]
        public void TheCameraStaysInTheYardAndOutOfTheShed()
        {
            foreach (var who in Treehouse.Corners.Where(c => Treehouse.In(c)))
                for (int yaw = -180; yaw < 180; yaw += 15)
                {
                    Vector3 feet = Floor.World(who, Treehouse.High(who));
                    Treehouse.Seen(16f / 9f, feet, yaw, 0f, out var at, out _, out _);
                    if (at.y > 2.1f) continue; // over the fences
                    Assert.IsTrue(Floor.InYard(new Vector2(at.x, at.z)), $"{at} for {feet}, turned by {yaw}");
                    Assert.IsFalse(at.x > 10.0f && at.z < -2.2f, $"{at} is in the shed, for {feet}, turned by {yaw}");
                }
        }

        [Test]
        public void AClickOnItLeadsUpThere()
        {
            Lookout.Yard(16f / 9f, new Vector2(7f, 0f), out var at, out _, out _);
            Assert.IsTrue(Treehouse.Clicked(at, new Vector3(10.4f, Treehouse.Up + 1.0f, Treehouse.Near) - at, false, out var floor));
            Assert.AreEqual(Treehouse.Porch, floor);
            Assert.IsFalse(Treehouse.Clicked(at, new Vector3(7f, 0f, 0f) - at, false, out _));
            Vector3 spot = Floor.World(Aloft[2], Treehouse.Up);
            Treehouse.Seen(16f / 9f, spot, 0f, 0f, out at, out _, out _);
            Assert.IsTrue(Treehouse.Clicked(at, spot - at, true, out floor));
            Assert.Less((floor - Aloft[2]).magnitude, 0.1f);
        }
    }
}
