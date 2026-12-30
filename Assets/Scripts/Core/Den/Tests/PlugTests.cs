using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>Plugging in and out, the cords, and what lies about where they lie.</summary>
    public class PlugTests
    {
        const float Frame60 = 1f / 60f;

        static readonly int[] tvSeats = Enumerable.Range(0, Floor.Seats.Length).Where(i => Floor.Seats[i].Plays).ToArray();

        /// <summary>One guest who sits down there, plays for a second and gets up again. cut: when they get up already while they unpack.</summary>
        sealed class Player
        {
            public readonly Guest Guest;
            public readonly Stance Body = new Stance { Flows = true };
            public readonly Cord Cord = new Cord();
            public Vector3 Port, Out;
            readonly Party party = new Party();
            readonly float cut, side;
            float t = 1f;
            bool up;

            public Player(int seat, float cut = -1f, int port = 0, float side = 1f, int loops = 0)
            {
                Guest = party.Guests[0]; this.cut = cut; this.side = side;
                var s = Floor.Seats[seat]; var tv = Floor.Tvs[s.Tv];
                Guest.At = s.From; Guest.Turn = s.Turn; Guest.Seat = seat; Guest.Goal = Use.Seat; Guest.Set(Doing.Sitting);
                Port = tv.Port(port); Out = tv.Out;
                Cord.Reel(loops);
            }

            public Vector3 Room(Vector3 own) => Root + Q.Euler(0f, Guest.Turn, 0f) * own;
            Vector3 Root => new Vector3(Guest.At.x, Floor.Seats[Guest.Seat].Kind == Rest.Beanbag ? 0f : Floor.Ground(Guest.At.x, Guest.At.y, 0.12f), Guest.At.y);

            /// <summary>The next frame. False once they have got up.</summary>
            public bool Step()
            {
                t += Frame60;
                party.Share(); Guest.Step(Frame60, Vector2.zero, party);
                if (!up && (cut >= 0f ? Guest.Now == Doing.Unpacking && Guest.Clock > cut : Guest.Now == Doing.Linked && Guest.Clock > 1f)) { up = true; Guest.StandUp(); }
                if (Guest.Now == Doing.Free) return false;
                Body.Take(Guest, t, 0.5f, Floor.Tvs[Floor.Seats[Guest.Seat].Tv].Screen);
                if (!Body.PadShown) { Cord.Stow(); return true; }
                Quaternion turn = Q.Euler(0f, Guest.Turn, 0f), pad = Body.Turn[(int)Limb.Pad];
                Cord.OverLegs = Floor.Seats[Guest.Seat].Kind == Rest.Floor;
                Body.Legs(Cord.Legs);
                for (int i = 0; i < Cord.Legs.Length; i++) Cord.Legs[i] = Room(Cord.Legs[i]);
                Cord.Step(Frame60, Room(Body.At[(int)Limb.Pad] + pad * new Vector3(0f, 0f, 0.043f)), turn * (pad * Vector3.forward), Room(Body.Plug), turn * Body.PlugWay, Port, Out, Guest.Plug, Guest.Slack, side, Guest.Seat);
                return true;
            }

            /// <summary>As they sit there and play.</summary>
            public Player Plays() { while (!(Guest.Now == Doing.Linked && Guest.Clock > 0.95f)) Assert.IsTrue(Step(), "never plugged in"); return this; }
        }

        [Test]
        public void PluggingInAndOutIsOneSmoothMove([Values(-1f, 0.2f, 0.5f, 0.8f, 1.1f, 1.4f, 1.7f, 2f)] float cut)
        {
            foreach (int seat in tvSeats)
            {
                var p = new Player(seat, cut);
                var at = new Vector3[Frame.Limbs]; var speed = new Vector3[Frame.Limbs]; var turn = new Quaternion[Frame.Limbs]; var seen = new int[Frame.Limbs];
                while (p.Step())
                    for (int i = 0; i < Frame.Limbs; i++)
                    {
                        if ((Limb)i == Limb.Pad && !p.Body.PadShown) { seen[i] = 0; continue; }
                        Vector3 now = p.Body.At[i], fast = (now - at[i]) / Frame60;
                        string when = $"seat {seat}, up at {cut}: {(Limb)i} while {p.Guest.Now} {p.Guest.Clock:0.00}";
                        if (seen[i] > 0) Assert.Less(Quaternion.Angle(turn[i], p.Body.Turn[i]), 24f, "spins, " + when);
                        if (seen[i] > 1) Assert.Less((fast - speed[i]).magnitude, 2f, "jerks, " + when);
                        at[i] = now; speed[i] = fast; turn[i] = p.Body.Turn[i]; seen[i]++;
                    }
            }
        }

        [Test]
        public void ThePlugIsThrownIntoItsPortAndComesBack([Values(0, 1)] int port, [Values(0, 4, 16)] int loops)
        {
            foreach (int seat in tvSeats)
                foreach (float cut in new[] { -1f, 1.3f, 1.6f })
                {
                    var p = new Player(seat, cut, port, 1f, loops);
                    Vector3 plug = default, way = default; bool there = false, played = false;
                    while (p.Step())
                    {
                        string when = $"seat {seat}, up at {cut}: {p.Guest.Now} {p.Guest.Clock:0.00}";
                        if (!p.Body.PadShown) { if (there) Assert.Less((plug - p.Room(p.Body.Plug)).magnitude, 0.12f, "gone before it's back, " + when); there = false; continue; }
                        float far = (p.Port - p.Room(p.Body.Plug)).magnitude;
                        if (there) { Assert.Less((p.Cord.Plug - plug).magnitude, 0.03f + 0.09f * far, "the plug jumps, " + when); Assert.Less(Vector3.Angle(p.Cord.Way, way), 24f, "the plug spins, " + when); }
                        if (p.Guest.Now == Doing.Linked && p.Guest.Clock > 0.3f) { played = true; Assert.Less((p.Cord.Plug - p.Port).magnitude, 0.002f, "not in its port, " + when); }
                        foreach (var q in p.Cord.Line) Assert.GreaterOrEqual(q.y, Floor.Ground(q.x, q.z) + Cord.Thick - 1e-4f, "a cord in the floor, " + when);
                        plug = p.Cord.Plug; way = p.Cord.Way; there = true;
                    }
                    Assert.AreEqual(cut < 0f, played);
                }
        }

        [Test]
        public void CordsLieOverLegsNotThroughThem()
        {
            foreach (int seat in tvSeats.Where(i => Floor.Seats[i].Kind == Rest.Floor))
                foreach (int port in new[] { 0, 1 })
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var p = new Player(seat, -1f, port, side).Plays();
                        for (int leg = 0; leg < 8; leg += 4)
                            for (int i = 0; i < 3; i++)
                                foreach (var q in p.Cord.Line)
                                {
                                    Vector3 a = p.Cord.Legs[leg + i], to = p.Cord.Legs[leg + i + 1] - a;
                                    float off = (q - a - to * Mathf.Clamp01(Vector3.Dot(q - a, to) / to.sqrMagnitude)).magnitude;
                                    Assert.Greater(off, 0.05f, $"seat {seat}, port {port}, side {side}: through a leg at {q}");
                                }
                    }
        }

        [Test]
        public void CordsStayOnTheBar([Values(0, 1)] int port, [Values(-1f, 1f)] float side, [Values(0, 4, 9, 16)] int loops)
        {
            var tv = Floor.Tvs[1];
            foreach (int seat in tvSeats.Where(i => Floor.Seats[i].Kind == Rest.Bar))
            {
                var p = new Player(seat, -1f, port, side, loops);
                while (p.Step())
                {
                    if (!p.Body.PadShown || p.Guest.Now != Doing.Linked) continue;
                    foreach (var q in p.Cord.Line)
                    {
                        Assert.GreaterOrEqual(q.y, Floor.BarTop + Cord.Thick - 1e-4f, $"seat {seat}: in the bar at {q}");
                        Assert.That(q.x, Is.InRange(Floor.BarLeft, Floor.BarRight), $"seat {seat}, {loops} loops: over the edge at {q}");
                        Assert.That(q.z, Is.InRange(Floor.HatchNear, Floor.HatchFar), $"seat {seat}, {loops} loops: over the end at {q}");
                        Vector3 off = q - tv.Screen;
                        float ahead = Vector3.Dot(off, tv.Out), along = Vector3.Dot(off, tv.Right);
                        Assert.IsFalse(ahead < -0.005f && ahead > -0.17f && along > -0.10f && along < 0.185f && off.y < 0.10f, $"seat {seat}, {loops} loops: through the TV at {q}");
                    }
                }
            }
        }

        [Test]
        public void TheSmallTvAndItsConsoleStandOnTheBar()
        {
            var tv = Floor.Tvs[1];
            Assert.AreEqual(Floor.BarTop, tv.Console.y, 1e-5f);
            Assert.Greater(tv.Screen.y - tv.Tall / 2f, Floor.BarTop);
            foreach (var at in new[] { tv.Screen, tv.Console, tv.Port(0), tv.Port(1) })
            {
                Assert.That(at.x, Is.InRange(Floor.BarLeft, Floor.BarRight)); Assert.That(at.z, Is.InRange(Floor.HatchNear, Floor.HatchFar));
            }
            // Both who play there look into its glass, not along it.
            foreach (var s in Floor.Seats)
                if (s.Kind == Rest.Bar && s.Plays) Assert.Greater(Vector3.Dot(tv.Out, new Vector3(s.At.x - tv.Screen.x, 0f, s.At.y - tv.Screen.z).normalized), 0.7f, $"from {s.At}");
        }

        // ---- what lies about

        static Vector2[] Rim(Placed thing)
        {
            float a = thing.Turn * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            var all = new Vector2[32];
            for (int i = 0; i < all.Length; i++)
            {
                float t = i * 2f * Mathf.PI / all.Length, x = Mathf.Sin(t), z = Mathf.Cos(t), most = thing.Round ? 1f : Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                x *= thing.Half.x / most; z *= thing.Half.y / most;
                all[i] = thing.At + new Vector2(x * c + z * s, z * c - x * s);
            }
            return all;
        }

        [Test]
        public void WhatLiesAboutLiesOnTheRugOrOffIt()
        {
            foreach (var thing in Floor.Litter)
            {
                float high = Floor.Ground(thing.At.x, thing.At.y);
                foreach (var q in Rim(thing)) Assert.AreEqual(high, Floor.Ground(q.x, q.y), 1e-5f, $"{thing.Name} lies across the rug's edge at {q}");
                foreach (var other in Floor.Things) if (other.Name != "Rug" && other.Half.x > 0f) foreach (var q in Rim(thing)) Assert.Greater(other.Off(q), 0.005f, $"{thing.Name} is in the {other.Name}");
                foreach (var other in Floor.Litter) if (other.At != thing.At) foreach (var q in Rim(thing)) Assert.Greater(other.Off(q), 0f, $"{thing.Name} is in the {other.Name}");
            }
        }

        [Test]
        public void NobodySitsOnTheSnacksAndNoCordGoesThroughThem()
        {
            foreach (int seat in tvSeats)
                foreach (int port in new[] { 0, 1 })
                    foreach (float side in new[] { -1f, 1f })
                        foreach (int loops in new[] { 0, 4, 9, 16 })
                        {
                            var p = new Player(seat, -1f, port, side, loops).Plays();
                            foreach (var thing in Floor.Litter)
                            {
                                foreach (var q in p.Cord.Line) if (q.y < thing.High + 0.02f) Assert.Greater(thing.Off(new Vector2(q.x, q.z)), Cord.Thick, $"seat {seat}, port {port}, side {side}, {loops} loops: the cord goes through the {thing.Name} at {q}");
                                for (int i = 0; i < 7; i++)
                                    for (int k = 0; k <= 8 && i != 3; k++)
                                    {
                                        Vector3 leg = Vector3.Lerp(p.Cord.Legs[i], p.Cord.Legs[i + 1], k / 8f);
                                        if (leg.y < thing.High + 0.08f) Assert.Greater(thing.Off(new Vector2(leg.x, leg.z)), 0.06f, $"seat {seat}: a leg in the {thing.Name} at {leg}");
                                    }
                            }
                        }
        }

        [Test]
        public void WhoeverReadsTheCatalogueSitsAtTheTableNotInIt([Values(0f, 90f, 180f, 270f)] float from)
        {
            var party = new Party();
            var g = party.Guests[0];
            var body = new Stance { Flows = true };
            Placed table = Floor.Thing("KitchenTable"), book = Floor.Thing("Catalogue"), stash = Floor.Thing("Stash");
            g.At = Floor.Spots.First(s => s.What == Use.Catalogue).From; g.Turn = from; g.Set(Doing.Reading);
            bool read = false;
            for (float t = 0f; t < 6f && g.Now != Doing.Free; t += Frame60)
            {
                party.Share(); g.Step(Frame60, Vector2.zero, party);
                bool reads = g.Now == Doing.Reading && g.Clock > 1f;
                if (g.Now == Doing.Reading && g.Clock > 4f) g.StandUp();
                body.Take(g, t, 0.5f, new Vector3(book.At.x, Floor.KitchenTop, book.At.y));
                Quaternion turn = Q.Euler(0f, g.Turn, 0f);
                for (int i = 0; i < Frame.Limbs; i++)
                {
                    if ((Limb)i == Limb.Pad) continue;
                    Vector3 own = turn * body.At[i], at = new Vector3(g.At.x + own.x, own.y, g.At.y + own.z);
                    var flat = new Vector2(at.x, at.z);
                    if (table.Off(flat) < 0.02f) Assert.IsTrue(at.y > Floor.KitchenTop + 0.02f || at.y < Floor.KitchenTop - 0.15f, $"{(Limb)i} in the table at {at}, {g.Now} {g.Clock:0.00}");
                    if (!reads) continue;
                    if ((Limb)i == Limb.Hips) { Assert.Less((flat - Floor.Thing("ReadStool").At).magnitude, 0.04f, "on the stool"); Assert.AreEqual(Floor.ReadHeight + 0.085f, at.y, 0.01f); }
                    if ((Limb)i == Limb.FootL || (Limb)i == Limb.FootR) Assert.AreEqual(Frame.Ankle, at.y, 0.01f, "on the floor");
                    if ((Limb)i == Limb.HandL || (Limb)i == Limb.HandR) { read = true; Assert.AreEqual(0f, table.Off(flat), 1e-4f, $"{(Limb)i} is on the table"); Assert.Less(at.y, Floor.KitchenTop + 0.1f); Assert.Greater((flat - stash.At).magnitude, 0.13f, "not in the shoebox"); }
                    if ((Limb)i == Limb.HandR) Assert.Less((flat - book.At).magnitude, 0.25f, "on the page");
                }
            }
            Assert.IsTrue(read); Assert.AreEqual(Doing.Free, g.Now);
        }

        [Test]
        public void TheCatalogueAndTheShoeboxFitOnTheKitchenTable()
        {
            Placed table = Floor.Thing("KitchenTable"), book = Floor.Thing("Catalogue"), stash = Floor.Thing("Stash");
            void Fits(Placed what, float left, float right, float near, float far)
            {
                float a = what.Turn * Mathf.Deg2Rad;
                Vector2 ahead = new Vector2(Mathf.Sin(a), Mathf.Cos(a)), aside = new Vector2(ahead.y, -ahead.x);
                foreach (float x in new[] { -left, right }) foreach (float y in new[] { -near, far }) Assert.AreEqual(0f, table.Off(what.At + aside * x + ahead * y), 1e-4f, $"the {what.Name} hangs over the edge");
            }
            Fits(book, 0.21f, 0.28f, 0.146f, 0.146f); // with its pencil: see shop.py
            Fits(stash, 0.21f, 0.16f, 0.20f, 0.20f); // with its lid, and a bill or two in front of it
            Assert.IsTrue(Floor.InKitchen(table.At));
            foreach (var other in Floor.Things)
                if (other.Name != "KitchenTable" && other.Half != Vector2.zero)
                    for (int i = -4; i <= 4; i++)
                        for (int k = -4; k <= 4; k++) Assert.Greater(other.Off(table.At + new Vector2(i / 4f * Floor.TableWide / 2f, k / 4f * Floor.TableDeep / 2f)), other.Name == "ReadStool" ? 0.02f : 0.05f, $"the {other.Name} stands in it");
        }

        [Test]
        public void NobodyStopsToDoSomethingOnWhatLiesAbout()
        {
            foreach (var spot in Floor.Spots)
                foreach (var thing in Floor.Litter)
                    Assert.Greater(thing.Off(spot.From), 0.17f, $"the {thing.Name} is underfoot at the {spot.What}");
        }
    }
}
