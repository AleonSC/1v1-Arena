using System;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>The basement, the way down there, and what's kept in it.</summary>
    [NonParallelizable]
    public class BasementTests
    {
        const float Dt = 1f / 60f;
        static readonly ulong everything = Storeroom.Of(new Nest(), _ => true);
        static readonly Vector2 Down = new Vector2(-7.0f, -0.8f - Floor.Under);

        [TearDown] public void Empty() => Floor.Stow(0);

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
                p.Yard.For(0, g.At, to); p.Cellar.For(0, g.At, to);
                Vector2 next = Floor.Way(g.At, to), way = next == to ? off.normalized * Mathf.Clamp(off.magnitude * 3f, 0.35f, 1f) : (Floor.From(g.At, next) - g.At).normalized;
                g.Step(Dt, way, p);
                p.StepDoor(Dt);
                each?.Invoke();
                t += Dt;
            }
            return t;
        }

        [Test]
        public void EverythingThatCanBeBoughtHasAPlace()
        {
            var all = Storeroom.Lay(everything);
            for (int i = 0; i < Furniture.All.Length; i++)
            {
                bool kept = i != Furniture.Closet && Furniture.All[i].Goes != Goes.Work;
                Assert.AreEqual(kept ? 1 : 0, all.Count(k => k.Piece == i), Furniture.All[i].Name);
            }
            foreach (var k in all)
            {
                Vector3 at = Floor.World(k.At, Floor.CellarFloor + k.Up);
                Assert.IsTrue(at.x - k.Half.y + 0.01f > Floor.GarageLeft && at.x + 0.2f < Floor.GarageRight && at.z - 0.04f > Floor.GarageNear && at.z + 0.04f < Floor.GarageFar, k.Name + " is in the room");
                Assert.Less(at.y + k.High, Floor.CellarRoof - 0.1f, k.Name + " fits under the ceiling");
                foreach (var o in all)
                    if (o.Piece != k.Piece && o.Low == k.Low && k.Up < o.Up + o.High - 0.001f && o.Up < k.Up + k.High - 0.001f)
                        Assert.Greater(new Placed { At = o.At, Half = o.Half, Turn = o.Turn }.Off(k.At), Mathf.Min(k.Half.x, k.Half.y) - 0.03f, k.Name + " isn't in " + o.Name);
            }
        }

        [Test]
        public void OnlyWhatIsNotInUseIsKept()
        {
            int teddy = Furniture.Find("Giant Teddy"), lights = Furniture.Find("String Lights"), hoop = Furniture.Find("Mini Hoop");
            var nest = new Nest();
            Func<int, bool> owns = i => i == teddy || i == lights;
            Assert.AreEqual(1ul << teddy | 1ul << lights, Storeroom.Of(nest, owns));
            Assert.AreEqual(0ul, Storeroom.Of(nest, _ => false) , "nothing bought, nothing there");
            Assert.IsTrue(nest.Fit(teddy, out var put) && nest.Place(put));
            ulong now = Storeroom.Of(nest, owns);
            Assert.AreEqual(1ul << lights, now);
            Assert.AreEqual(0f, Storeroom.Lay(now)[0].Up, "what was on top of it has come down");
            Vector2 Hoop(ulong with) => Storeroom.Lay(with | 1ul << hoop).Find(k => k.Piece == hoop).At;
            Assert.AreEqual(Hoop(0), Hoop(everything), "everything keeps its place");
        }

        [Test]
        public void TheWayDownAndUpAgain([Values(false, true)] bool full)
        {
            Floor.Stow(full ? everything : 0);
            var (p, g) = Somebody(new Vector2(-1.40f, 1.50f));
            float last = 0f, lowest = 0f;
            void Smooth()
            {
                float now = Floor.Step(g.At.x, g.At.y);
                Assert.Less(Mathf.Abs(now - last), 0.12f, $"no jump at {g.At}");
                last = now; lowest = Mathf.Min(lowest, now);
                Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.06f), $"in the way at {g.At}");
            }
            Assert.Less(Stroll(p, g, Down, 30f, Smooth), 16f, "down");
            Assert.IsTrue(Floor.InCellar(g.At));
            Assert.AreEqual(Floor.CellarFloor, lowest, 1e-3f);
            Assert.IsTrue(p.Cellar.Open, "the door stays open behind them");
            Assert.Less(Stroll(p, g, new Vector2(3.0f, 0.3f), 30f, Smooth), 20f, $"and up, got to {g.At}");
            Assert.IsFalse(Floor.Below(g.At));
        }

        [Test]
        public void AroundEverythingThatIsKept([Values(false, true)] bool full)
        {
            Floor.Stow(full ? everything : 0);
            var spots = new[] { new Vector2(-8.2f, -2.9f), new Vector2(-9.0f, -2.0f - Floor.Under), new Vector2(-6.2f, -1.9f - Floor.Under), new Vector2(-6.4f, 1.0f - Floor.Under), new Vector2(-7.6f, 1.75f - Floor.Under), new Vector2(-9.4f, 1.4f - Floor.Under), new Vector2(-9.2f, 0.2f - Floor.Under) };
            foreach (var from in spots)
                foreach (var to in spots)
                {
                    var (p, g) = Somebody(Floor.Clear(from));
                    Assert.Less(Stroll(p, g, Floor.Clear(to)), 12f, $"{from} to {to}, got to {g.At}");
                }
        }

        [Test]
        public void ShutMeansShut()
        {
            var (p, g) = Somebody(Floor.CellarIn);
            for (int i = 0; i < 120; i++) { g.Step(Dt, Vector2.down, p); p.StepDoor(Dt); }
            Assert.IsFalse(Floor.Below(g.At));
            Assert.AreEqual(Use.Cellar, g.Near(p, out _));
            p.Cellar.Push(0, true);
            for (int i = 0; i < 120; i++) { g.Step(Dt, Vector2.down, p); p.StepDoor(Dt); }
            Assert.IsTrue(Floor.OnStairs(g.At));
            Assert.AreEqual(1f, p.Cellar.Slid);
            // On the landing they're in its way: it waits until they've gone down a bit.
            p.Cellar.Push(0, false);
            for (int i = 0; i < 60; i++) { g.Step(Dt, Vector2.zero, p); p.StepDoor(Dt); }
            Assert.AreEqual(1f, p.Cellar.Slid);
            for (int i = 0; i < 60; i++) { g.Step(Dt, Vector2.left, p); p.StepDoor(Dt); }
            for (int i = 0; i < 90; i++) { g.Step(Dt, Vector2.zero, p); p.StepDoor(Dt); }
            Assert.AreEqual(0f, p.Cellar.Slid);
            // From in there it has to be opened again, and it comes towards them.
            for (int i = 0; i < 200; i++) { g.Step(Dt, new Vector2(1f, 0.5f), p); p.StepDoor(Dt); }
            Assert.IsTrue(Floor.OnStairs(g.At));
            Assert.AreEqual(Use.Cellar, g.Near(p, out _));
            p.Cellar.Push(0, true);
            for (int i = 0; i < 90; i++) { g.Step(Dt, Vector2.zero, p); p.StepDoor(Dt); }
            Assert.AreEqual(1f, p.Cellar.Slid);
            Assert.GreaterOrEqual((g.At - CellarDoor.Hinge).magnitude, CellarDoor.Leaf + 0.2f, "out of its way");
        }

        [Test]
        public void SomebodyDownThereGetsToASeat()
        {
            Floor.Stow(everything);
            var (p, g) = Somebody(Down);
            g.Go(Use.Seat, 0);
            for (float t = 0f; t < 24f && g.Now == Doing.Walking; t += Dt) { g.Step(Dt, Vector2.zero, p); p.StepDoor(Dt); }
            Assert.AreNotEqual(Doing.Walking, g.Now);
            Assert.Less((g.At - Floor.Seats[0].From).magnitude, 0.6f);
        }

        [Test]
        public void TheBasementIsUnderTheGarage()
        {
            foreach (var p in new[] { Down, new Vector2(-10f, 2f - Floor.Under), new Vector2(-8.2f, -3f), new Vector2(-4.5f, -3f), new Vector2(-7f, 1f), new Vector2(0f, 0f), new Vector2(-4f, -6f) })
                Assert.Less((Floor.OnPlan(Floor.World(p, Floor.Step(p.x, p.y) + 1.2f)) - p).magnitude, 1e-3f, p.ToString());
            Assert.IsFalse(Floor.InBedroom(new Vector2(-6f, -3f)));
            Assert.IsTrue(Floor.InBedroom(new Vector2(-4f, -4f)));
            Vector3 room = new Vector3(-8f, -1.2f, 0f), foot = new Vector3(-8.2f, -1.2f, -3f), landing = new Vector3(-4.5f, 1.2f, -3f), kitchen = new Vector3(-4.4f, 1.2f, 0f), garage = new Vector3(-8f, 1.2f, 0f);
            Assert.IsTrue(Floor.Sees(room, foot) && Floor.Sees(foot, landing) && Floor.Sees(landing, kitchen));
            Assert.IsFalse(Floor.Sees(room, garage) || Floor.Sees(garage, room) || Floor.Sees(room, landing) || Floor.Sees(foot, kitchen) || Floor.Sees(landing, garage));
        }

        [Test]
        public void TheCameraShowsWhoeverIsDownThere([Values(1.25f, 16f / 9f, 2.3f)] float aspect)
        {
            void Shown(Vector2 who, Vector3 at, Vector3 look, float fov, in Lookout.Gap gap)
            {
                Lookout.Keep(ref at, ref look, fov, aspect, gap);
                at = Lookout.Down(at); look = Lookout.Down(look);
                Vector3 way = (look - at).normalized, right = Vector3.Cross(Vector3.up, way).normalized, up = Vector3.Cross(way, right), to = Floor.World(who, Floor.Step(who.x, who.y) + 0.8f) - at;
                float far = Vector3.Dot(to, way), half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * far;
                Assert.Greater(far, 0.3f, who.ToString());
                Assert.Less(Mathf.Abs(Vector3.Dot(to, up)), half, $"{who} from {at}");
                Assert.Less(Mathf.Abs(Vector3.Dot(to, right)), half * aspect, $"{who} from {at}");
            }
            for (float x = Floor.StairsLeft + 0.3f; x < Floor.StairsRight - 0.3f; x += 0.3f)
            {
                var who = new Vector2(x, -3f);
                Lookout.Stairs(aspect, who, out var at, out var look, out float fov);
                Shown(who, at, look, fov, Lookout.StairsGap);
            }
            foreach (var who in new[] { new Vector2(-9.2f, -1.6f), new Vector2(-6.2f, -1.6f), new Vector2(-9.0f, 1.4f), new Vector2(-6.4f, 1.4f), new Vector2(-8f, -2.2f) })
            {
                Lookout.Cellar(aspect, who, out var at, out var look, out float fov);
                Shown(who + new Vector2(0f, -Floor.Under), at, look, fov, Lookout.CellarGap);
            }
        }
    }
}
