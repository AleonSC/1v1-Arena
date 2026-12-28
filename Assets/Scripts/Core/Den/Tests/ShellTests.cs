using System.Collections.Generic;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>The bedroom's walls, wherever they are.</summary>
    [Parallelizable(ParallelScope.None)]
    public class ShellTests
    {
        static Nest Nest(params string[] has)
        {
            var n = new Nest();
            foreach (string s in has) n.Build(s);
            return n;
        }

        /// <summary>The first thing that a ray hits, seen from its front.</summary>
        static float Hit(List<Shell.Part> all, Vector3 from, Vector3 way)
        {
            float best = float.MaxValue;
            foreach (var p in all)
                for (int i = 0; i < p.Corners.Count; i += 3)
                {
                    Vector3 a = p.At[p.Corners[i]], b = p.At[p.Corners[i + 1]] - a, c = p.At[p.Corners[i + 2]] - a, h = Vector3.Cross(way, c);
                    float d = Vector3.Dot(b, h);
                    if (d < 1e-9f) continue; // from behind, or along it
                    Vector3 s = from - a, q = Vector3.Cross(s, b);
                    float u = Vector3.Dot(s, h) / d, v = Vector3.Dot(way, q) / d, t = Vector3.Dot(c, q) / d;
                    if (u >= -1e-4f && v >= -1e-4f && u + v <= 1.0001f && t > 0f) best = Mathf.Min(best, t);
                }
            return best;
        }

        [Test]
        public void ItsClosedButForItsHoles()
        {
            foreach (var kits in new[] { new string[0], new[] { Furniture.Wider }, new[] { Furniture.Deeper }, new[] { Furniture.Wider, Furniture.Deeper } })
            {
                var nest = Nest(kits);
                int nook = Furniture.Find("Round Window");
                if (nest.Fit(nook, out var put)) nest.Place(put);
                var all = Shell.Build(nest.Room, nest.All).Where(p => !p.Past).ToList(); // from inside
                Vector3 mid = new Vector3((nest.Room.Left + Floor.BedRight) / 2f, 1.3f, (nest.Room.Near + Floor.BedFar) / 2f);
                int holes = 0, n = 0;
                for (float yaw = 0.7f; yaw < 360f; yaw += 7.3f)
                    for (float pitch = -80f; pitch < 85f; pitch += 9.1f)
                    {
                        Vector3 way = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
                        float far = Hit(all, mid, way);
                        n++;
                        if (far > 90f) { holes++; continue; }
                        Vector3 at = mid + way * far;
                        Assert.That(at.x, Is.InRange(nest.Room.Left - 0.01f, Floor.BedRight + 0.01f)); Assert.That(at.z, Is.InRange(nest.Room.Near - 0.01f, Floor.BedFar + 0.01f)); Assert.That(at.y, Is.InRange(-0.01f, Floor.BedTall + 0.01f));
                    }
                Assert.That(holes, Is.InRange(1, n / 6), "only the door, the closet and the window");
            }
        }

        [Test]
        public void WhoeverArrangesItSeesNoEndOfItsWalls()
        {
            foreach (var kits in new[] { new string[0], new[] { Furniture.Wider }, new[] { Furniture.Deeper }, new[] { Furniture.Wider, Furniture.Deeper } })
            {
                var nest = Nest(kits);
                Floor.Furnish(new Placed[0], nest.Room);
                var all = Shell.Build(nest.Room, nest.All).Where(p => !p.Near).ToList(); // from outside
                foreach (float aspect in new[] { 1f, 4f / 3f, 16f / 9f, 21f / 9f, 32f / 9f })
                {
                    Lookout.Bed(aspect, out var at0, out var look0, out float fov0);
                    Lookout.Above(aspect, out var at1, out var look1, out float fov1);
                    foreach (float k in new[] { 0f, 0.3f, 0.6f, 1f }) // on the way there too
                    {
                        Vector3 at = Vector3.Lerp(at0, at1, k), ahead = (Vector3.Lerp(look0, look1, k) - at).normalized, right = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, right);
                        float half = Mathf.Tan(Mathf.Lerp(fov0, fov1, k) * 0.5f * Mathf.Deg2Rad);
                        for (float x = -1f; x <= 1f; x += 0.125f)
                            for (float y = -1f; y <= 1f; y += 0.125f)
                            {
                                Vector3 way = ahead + right * (x * half * aspect) + up * (y * half);
                                if (Hit(all, at, way) < 90f) continue;
                                // Then it's through one of the holes: the closet, or the door.
                                float side = way.x < 0f ? nest.Room.Left : Floor.BedRight, z = at.z + way.z * ((side - at.x) / way.x);
                                Assert.That(z, way.x < 0f ? Is.InRange(Floor.ClosetNear - 0.01f, Floor.ClosetFar + 0.01f) : Is.InRange(Floor.BedWayNear - 0.01f, Floor.BedWayFar + 0.01f), $"{string.Join(" and ", kits)}, {aspect:0.00} wide, {k:0.0} of the way, at {x}, {y}");
                            }
                    }
                }
            }
            Floor.Furnish(new Placed[0]);
        }

        [Test]
        public void EveryModelForTheWallHasItsHole()
        {
            foreach (var p in Furniture.All)
            {
                Assert.AreEqual(p.Goes == Goes.Built, Shell.Gap(p.Model, out float half, out float low, out float high), p.Name);
                if (p.Goes != Goes.Built) continue;
                Assert.Less(half, p.Half.x, p.Name); Assert.Less(high, p.Up + p.High, p.Name); Assert.GreaterOrEqual(low, p.Up, p.Name);
                var nest = Nest(Furniture.Wider, Furniture.Deeper);
                Put put;
                if (p.Model == "Closet") put = nest.All[0]; else { Assert.IsTrue(nest.Fit(Furniture.Find(p.Name), out put), p.Name); nest.Place(put); }
                var all = Shell.Build(nest.Room, nest.All);
                Vector3 eye = new Vector3(nest.Room.Left + 0.8f, (low + high) / 2f, put.At.y);
                Assert.Greater(Hit(all, eye, Vector3.left), 90f, p.Name);
                Assert.Less(Hit(all, eye + Vector3.forward * (half + 0.03f), Vector3.left), 0.81f, p.Name);
            }
        }

        [Test]
        public void ItsWayThroughTheWallIsOpenAndItsMeshesAreSmallEnough()
        {
            var nest = Nest(Furniture.Wider, Furniture.Deeper);
            var all = Shell.Build(nest.Room, nest.All);
            Assert.Greater(Hit(all, new Vector3(Floor.BedRight - 0.5f, 1f, (Floor.BedWayNear + Floor.BedWayFar) / 2f), Vector3.right), 90f);
            foreach (var p in all)
            {
                Assert.Less(p.At.Count, 65000, p.Made);
                Assert.IsTrue(p.At.Count == p.Out.Count && p.At.Count == p.Uv.Count && p.At.Count == p.Paint.Count);
                foreach (var o in p.Out) Assert.AreEqual(1f, o.magnitude, 1e-3f);
            }
            Assert.IsTrue(all.Any(p => p.Near) && all.Any(p => !p.Near));
        }
    }
}
