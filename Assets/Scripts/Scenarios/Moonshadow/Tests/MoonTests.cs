using System;
using System.Collections.Generic;
using System.Linq;
using Moon.Sim;
using NUnit.Framework;
using UnityEngine;
using RangeAttribute = NUnit.Framework.RangeAttribute;

namespace Moon.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class MoonTests
    {
        static readonly Pad Forward = new Pad { Move = new Vector2(0f, 1f) }, Dash = new Pad { Move = new Vector2(0f, 1f), Dash = true };

        /// <summary>
        /// Straight into the fight, with these kits. In the first village both stand at the ends of its street, in the others where
        /// they start. hidden: nobody has noticed anybody yet.
        /// </summary>
        static MoonSim Fight(Kit a = default, Kit b = default, bool hidden = false, int village = 0)
        {
            var sim = new MoonSim(1, false, 0f, false, 0f, Village.Of(village));
            if (a.First == a.Second) a.Second = a.First == Tool.Hook ? Tool.Kunai : Tool.Hook;
            if (b.First == b.Second) b.Second = b.First == Tool.Hook ? Tool.Kunai : Tool.Hook;
            sim.Pads[0] = new Pad { Kit = a.Pack(), Ready = true };
            sim.Pads[1] = new Pad { Kit = b.Pack(), Ready = true };
            while (sim.Stage != Stage.Fight) { sim.Step(); }
            sim.Pads[0] = sim.Pads[1] = default;
            if (village == 0) { Put(sim.Ninjas[0], 0f, 0f, -20f, 0f); Put(sim.Ninjas[1], 0f, 0f, 20f, 180f); }
            sim.Combat = !hidden;
            return sim;
        }

        static void Put(Ninja n, float x, float y, float z, float yaw)
        {
            n.Pos = new Vector3(x, y, z);
            n.Vel = Vector3.zero;
            n.Yaw = n.Face = yaw;
            n.Pitch = 0f;
        }

        /// <summary>Runs on. Taps last one step only. Gives everything that happened.</summary>
        static List<Cue> Run(MoonSim sim, float seconds, Pad a = default, Pad b = default, Func<bool> until = null)
        {
            var all = new List<Cue>();
            for (int i = 0; i < Mathf.RoundToInt(seconds * 60f); i++)
            {
                sim.Pads[0] = a;
                sim.Pads[1] = b;
                sim.Step();
                all.AddRange(sim.Cues);
                Untap(ref a);
                Untap(ref b);
                if (until != null && until()) break;
            }
            return all;
        }

        static void Untap(ref Pad p) => p.Jump = p.Light = p.Heavy = p.Use = p.First = p.Second = p.Duck = p.Ability = false;

        static Pad With(Pad p, Func<Pad, Pad> f) => f(p);

        // ------------------------------------------------------------------ the villages

        [Test]
        public void EveryRoomCanBeReachedFromBothStarts([Range(0, Village.Count - 1)] int village)
        {
            var v = Village.Of(village);
            var nav = Nav.Of(v);
            foreach (int who in new[] { 0, 1 })
            {
                var seen = new HashSet<int>();
                var next = new Queue<int>();
                next.Enqueue(nav.Nearest(v.Spawn(who)));
                while (next.Count > 0) foreach (var e in nav.Edges[next.Dequeue()]) if (seen.Add(e.To)) next.Enqueue(e.To);
                foreach (var r in v.Rooms) Assert.IsTrue(seen.Any(i => r.Has(nav.Spots[i] + Vector3.up)), $"nobody gets into the room of the {v.Houses[r.House].Name} at {r.Min}");
                Assert.Greater(seen.Count, nav.Spots.Count * 0.9f);
            }
        }

        [Test]
        public void ThereIsAWayBackFromEverywhere([Range(0, Village.Count - 1)] int village)
        {
            var nav = Nav.Of(Village.Of(village));
            var into = nav.Spots.Select(_ => new List<int>()).ToList();
            foreach (int i in nav.Reached) foreach (var e in nav.Edges[i]) into[e.To].Add(i);
            var seen = new HashSet<int> { nav.Reached[0] };
            var next = new Queue<int>(seen);
            while (next.Count > 0) foreach (int i in into[next.Dequeue()]) if (seen.Add(i)) next.Enqueue(i);
            foreach (int i in nav.Reached) Assert.IsTrue(seen.Contains(i), $"stuck at {nav.Spots[i]}");
        }

        [Test]
        public void NobodyStartsInSightOfTheOther([Range(0, Village.Count - 1)] int village)
        {
            var v = Village.Of(village);
            var w = new World(v);
            for (int who = 0; who < 2; who++)
            {
                Vector3 me = v.Spawn(who), other = v.Spawn(1 - who), ahead = Solid.Dir(v.Facing(who)), right = Solid.Dir(v.Facing(who) + 90f), up = Vector3.up;
                Assert.AreEqual(me.y, w.Top(me.x, me.z, me.y + 0.5f), 0.02f);
                Assert.IsTrue(w.Free(me, Rules.Tall, 0.6f));
                Assert.Less(w.RoomAt(me + up), 0);
                // With its own eyes, and with the camera: behind it, and in front of it while it picks its kit
                var eyes = new[] { me + up * 1.6f, me + up * 1.6f + right * 0.45f, me + up * 1.6f + right * 0.58f - ahead * 3.15f, me + up * 1.35f + right * 1.1f + ahead * 2.75f };
                foreach (var eye in eyes)
                {
                    Assert.IsTrue(w.Clear(me + up * 1.4f, eye, Through.Lattice), "no room for the camera");
                    foreach (float high in new[] { 0.1f, 0.6f, 1.1f, 1.65f })
                        foreach (var side in new[] { Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                            Assert.IsFalse(w.Clear(eye, other + up * high + side * 0.35f, Through.Lattice), $"{who} sees the other one from {eye}");
                }
            }
        }

        [Test]
        public void EveryDoorHasItsOtherHalfAndEveryLampItsRoom([Range(0, Village.Count - 1)] int village)
        {
            var v = Village.Of(village);
            var w = new World(v);
            foreach (var p in v.Panels) if (p.Slides != 0) Assert.GreaterOrEqual(p.Pair, 0);
            foreach (var l in v.Lamps)
            {
                if (l.Room >= 0) Assert.IsTrue(v.Rooms[l.Room].Has(l.At), $"the lamp at {l.At}");
                else Assert.Less(w.RoomAt(l.At), 0, $"the lamp at {l.At}");
                if (l.Kind != LampKind.Stone) foreach (var s in v.Solids) Assert.IsFalse(!s.Open && s.Gap(l.At, l.At, 0.05f, out _) < 0f, $"the lamp at {l.At} is inside something");
            }
        }

        [Test]
        public void NoVillageIsMoreThanItsLightAndTheNetworkCanTake([Range(0, Village.Count - 1)] int village)
        {
            // See MoonLight and MoonState.
            var v = Village.Of(village);
            Assert.LessOrEqual(v.Rooms.Count, 16);
            Assert.LessOrEqual(v.Lamps.Count, 25);
            Assert.Less(v.Lines.Count, 255);
            foreach (var r in v.Rooms) { Assert.LessOrEqual(r.Max.x - r.Min.x, 16f); Assert.LessOrEqual(r.Max.z - r.Min.z, 16f); }
        }

        [Test]
        public void BothEndsOfALineAreSomewhereToStand([Range(0, Village.Count - 1)] int village)
        {
            var v = Village.Of(village);
            var w = new World(v);
            foreach (var l in v.Lines.Where(l => l.Kind == LineKind.Rope))
                foreach (var end in new[] { l.A, l.B }) Assert.Less(Mathf.Abs(w.Top(end.x, end.z, end.y + 0.3f) - end.y), 0.1f, $"{end}");
        }

        // ------------------------------------------------------------------ getting about

        [Test]
        public void ADashIsFasterThanARunAndRunsOutOfBreath()
        {
            var sim = Fight();
            Run(sim, 1f, Forward);
            Assert.AreEqual(Rules.Run, sim.Ninjas[0].Vel.magnitude, 0.2f);
            Run(sim, 0.8f, Dash);
            Assert.AreEqual(Rules.Dash, sim.Ninjas[0].Vel.magnitude, 0.3f);
            Put(sim.Ninjas[0], 0f, 0f, -20f, 0f);
            Run(sim, 1f, Dash);
            Put(sim.Ninjas[0], 0f, 0f, -20f, 0f);
            Run(sim, 1.4f, Dash);
            Put(sim.Ninjas[0], 0f, 0f, -20f, 0f);
            Run(sim, 0.7f, Dash);
            Assert.Less(sim.Ninjas[0].Breath, 0.1f);
            Assert.IsFalse(sim.Ninjas[0].Dashing);
        }

        [Test]
        public void ItVaultsAStallWithoutSlowingDown()
        {
            var sim = Fight();
            var n = sim.Ninjas[0];
            Put(n, -0.5f, 0f, 14.4f, 90f);
            bool vaulted = false;
            float slowest = 99f;
            Run(sim, 1.4f, Dash, default, () => { vaulted |= n.Mode == Mode.Path && n.Way == Way.Vault; if (n.Pos.x > 1f) slowest = Mathf.Min(slowest, new Vector2(n.Vel.x, n.Vel.z).magnitude); return n.Pos.x > 3.9f; });
            Assert.IsTrue(vaulted);
            Assert.Greater(n.Pos.x, 3.8f);
            Assert.Greater(slowest, 5f);
        }

        [Test]
        public void ItRunsUpAWallAndRoundTheEaveOntoTheRoof()
        {
            // The dojo's back wall is the tallest there is.
            var sim = Fight();
            var n = sim.Ninjas[0];
            Put(n, 13f, 0f, 19f, 180f);
            bool up = false, round = false;
            Run(sim, 3.5f, With(Dash, p => { p.JumpHeld = true; return p; }), default, () => { up |= n.Mode == Mode.WallUp; round |= n.Mode == Mode.Path && n.Way == Way.Eave; return n.Mode == Mode.Ground && n.Pos.y > 3f; });
            Assert.IsTrue(up, "never up the wall");
            Assert.IsTrue(round, "never round the eave");
            Assert.Greater(n.Pos.y, 3.9f);
        }

        [Test]
        public void EveryRoofCanBeClimbedFromTheGround([Range(0, Village.Count - 1)] int village)
        {
            var v = Village.Of(village);
            var w = new World(v);
            foreach (var h in v.Houses.Where(h => !h.Upper))
            {
                int tried = 0, made = 0;
                float enough = h.Top - h.Eave * h.Pitch - 0.35f;
                foreach (int side in new[] { 0, 1, 2, 3 })
                    for (float t = 0.15f; t < 0.9f; t += 0.23f)
                    {
                        float x = side < 2 ? h.X + h.Wide * t : side == 2 ? h.X - 3f : h.X + h.Wide + 3f, z = side < 2 ? (side == 0 ? h.Z - 3f : h.Z + h.Deep + 3f) : h.Z + h.Deep * t, y = w.Top(x, z, h.Top + 6f);
                        // Not from a roof next to it, nor from the bottom of a gorge
                        if (Mathf.Abs(x) > 27f || Mathf.Abs(z) > 21f || y > h.Floor || y < h.Floor - 1.1f || !w.Free(new Vector3(x, y, z), Rules.Tall)) continue;
                        var sim = Fight(default, default, false, village);
                        var n = sim.Ninjas[0];
                        Put(n, x, y, z, side == 0 ? 0f : side == 1 ? 180f : side == 2 ? 90f : -90f);
                        tried++;
                        // Held all the way: over the veranda, up the wall and round.
                        var pad = new Pad { Move = new Vector2(0f, 1f), JumpHeld = true };
                        for (int go = 0; go < 6 && n.Pos.y < enough; go++) { pad.Jump = true; Run(sim, 0.8f, pad, default, () => n.Pos.y > enough); }
                        if (n.Pos.y > enough) made++;
                    }
                Assert.IsTrue(made > tried * 0.6f || tried == 0 && (h.Shut || h.Name == "Bridge"), $"{h.Name}: {made} of {tried}");
            }
        }

        /// <summary>Between a ceiling and the roof over it, where nobody has any business.</summary>
        static bool UnderTheTiles(World w, Vector3 p) => w.Place.Houses.Any(h => !h.Lofty && h.Roof != RoofKind.Skirt && p.x > h.X && p.x < h.X + h.Wide && p.z > h.Z && p.z < h.Z + h.Deep && p.y > h.Top - 0.1f
            && w.Ray(p + Vector3.up * 0.3f, p + Vector3.up * 9f, Through.Panels, out var over) && over.Solid.Stuff == Stuff.Tile);

        [Test]
        public void FromInsideNobodyClimbsThroughTheCeiling([Range(0, Village.Count - 1)] int village)
        {
            foreach (var h in Village.Of(village).Houses.Where(h => !h.Lofty && !h.Shut && h.Roof != RoofKind.Skirt))
                for (int side = 0; side < 4; side++)
                {
                    string bays = side == 0 ? h.South : side == 1 ? h.North : side == 2 ? h.West : h.East;
                    for (int bay = 0; bay < bays.Length; bay++)
                    {
                        if (bays[bay] != 'P') continue;
                        // At a plastered wall from the inside, with everything held that gets one up it
                        float u = Mathf.Clamp(bay + 0.5f, 0.6f, bays.Length - 0.6f);
                        var at = new Vector3(h.X + (side < 2 ? u : side == 2 ? 0.6f : h.Wide - 0.6f), h.Floor, h.Z + (side >= 2 ? u : side == 0 ? 0.6f : h.Deep - 0.6f));
                        var sim = Fight(default, default, false, village);
                        var n = sim.Ninjas[0];
                        if (!sim.World.Free(at, Rules.Tall)) continue;
                        Put(n, at.x, at.y, at.z, side == 0 ? 180f : side == 1 ? 0f : side == 2 ? -90f : 90f);
                        for (int go = 0; go < 6; go++)
                            Run(sim, 0.4f, new Pad { Move = new Vector2(0f, 1f), JumpHeld = true, Jump = true, Dash = go > 3 }, default, () => { Assert.Less(n.Pos.y, h.Top, $"{h.Name}, side {side}, bay {bay}"); return false; });
                    }
                }
        }

        [Test]
        public void WhateverIsPressedNobodyGoesThroughAWallOrARoof([Range(0, Village.Count - 1)] int village)
        {
            var nav = Nav.Of(Village.Of(village));
            var spots = nav.Reached.Select(i => nav.Spots[i]).ToList();
            for (int seed = 0; seed < 240; seed++)
            {
                var random = new System.Random(seed);
                var sim = Fight(new Kit { First = Tool.Hook }, default, false, village);
                var n = sim.Ninjas[0];
                Vector3 at = spots[random.Next(spots.Count)];
                Put(n, at.x, at.y, at.z, random.Next(4) * 90f + random.Next(-8, 9));
                var pad = new Pad();
                for (int i = 0; i < 360; i++)
                {
                    if (i % 25 == 0)
                    {
                        pad = new Pad { Move = new Vector2(random.Next(-1, 2) * 0.5f, random.Next(6) == 0 ? -1f : 1f), JumpHeld = random.Next(3) > 0, Dash = random.Next(2) == 0, Sneak = random.Next(7) == 0 };
                        n.Pitch = random.Next(-20, 60);
                        if (random.Next(4) == 0) n.Yaw += random.Next(4) * 90f;
                    }
                    pad.Jump = random.Next(14) == 0;
                    pad.Duck = random.Next(70) == 0;
                    pad.First = random.Next(90) == 0;
                    sim.Pads[0] = pad;
                    Vector3 was = n.Pos + Vector3.up * 0.95f;
                    bool path = n.Mode == Mode.Path;
                    sim.Step();
                    path |= n.Mode == Mode.Path;
                    if (path) Assert.IsTrue(sim.World.Clear(was, n.Pos + Vector3.up * 0.95f, Through.Panels), $"through something, {n.Way} at {n.Pos}, seed {seed}");
                    Assert.IsFalse(UnderTheTiles(sim.World, n.Pos), $"under the tiles at {n.Pos}, seed {seed}");
                    Assert.IsTrue(Mathf.Abs(n.Pos.x) < Village.X + 1.5f && Mathf.Abs(n.Pos.z) < Village.Z + 1.5f && n.Pos.y > sim.Place.Water - 1f || sim.Place.Water < -50f && n.Pos.y > -0.1f, $"out of the village at {n.Pos}, seed {seed}");
                }
            }
        }

        [Test]
        public void FromUnderAnEaveItSwingsRoundItEvenAtAPaperWall()
        {
            // On the veranda of the tea house, in front of its paper: there's only the beam over the doors to hold on to.
            var sim = Fight();
            var n = sim.Ninjas[0];
            Put(n, 4.6f, 0.44f, -11.2f, 90f);
            bool round = false;
            for (int go = 0; go < 4 && !(round && n.Mode == Mode.Ground); go++)
                Run(sim, 1f, new Pad { Move = new Vector2(0f, 1f), Jump = true, JumpHeld = true }, default, () => { round |= n.Mode == Mode.Path && n.Way == Way.Eave; return round && n.Mode == Mode.Ground; });
            Assert.IsTrue(round);
            Assert.Greater(n.Pos.y, 2.8f);
        }

        [Test]
        public void ItLeapsFromPostToPost()
        {
            var sim = Fight();
            var n = sim.Ninjas[0];
            var posts = Village.Of(0).Lines.Where(l => l.Perch && l.A.x > 7f).OrderBy(l => l.A.x).ToList();
            Put(n, posts[0].A.x, posts[0].A.y + 0.3f, posts[0].A.z, 90f);
            Run(sim, 0.4f);
            Assert.AreEqual(Mode.Line, n.Mode);
            for (int i = 1; i < posts.Count; i++)
            {
                Vector3 to = posts[i].A - n.Pos;
                n.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                Run(sim, 0.15f, With(Forward, p => { p.Jump = true; return p; }));
                Run(sim, 1.2f, default, default, () => n.Mode == Mode.Line);
                Assert.AreEqual(Mode.Line, n.Mode, "fell short of post " + i);
                Assert.Less((n.Pos - posts[i].A).magnitude, 0.7f, "came down somewhere else than post " + i);
            }
        }

        [Test]
        public void ItCrossesTheStreetOnARope()
        {
            var sim = Fight();
            var n = sim.Ninjas[0];
            var rope = Village.Of(0).Lines.First(l => l.Kind == LineKind.Rope);
            Vector3 way = rope.B - rope.A;
            Put(n, rope.A.x - 0.9f, rope.A.y + 0.4f, rope.A.z - way.z / way.x * 0.9f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
            bool on = false;
            Run(sim, 5f, Forward, default, () => { on |= n.Mode == Mode.Line; return on && n.Mode == Mode.Ground; });
            Assert.IsTrue(on, "never got onto it");
            Assert.Greater(n.Pos.x, rope.B.x - 0.2f);
            Assert.Greater(n.Pos.y, 4f);
        }

        [Test]
        public void ItRunsAlongAWallAndKicksOff()
        {
            var sim = Fight();
            var n = sim.Ninjas[0];
            // Along the inside of the west wall of the village
            Put(n, -26.9f, 0f, -20f, -14f);
            Run(sim, 0.35f, Dash);
            bool along = false;
            Run(sim, 0.8f, With(Dash, p => { p.Jump = p.JumpHeld = true; return p; }), default, () => along = n.Mode == Mode.WallRun);
            Assert.IsTrue(along);
            float z = n.Pos.z;
            Run(sim, 0.5f, With(Dash, p => { p.JumpHeld = true; return p; }));
            Assert.Greater(n.Pos.z - z, 3f);
            Run(sim, 0.1f, With(Dash, p => { p.Jump = true; return p; }));
            Assert.Greater(n.Vel.x, 3f);
        }

        [Test]
        public void ALongFallEndsInARollAndKeepsItsSpeed()
        {
            var sim = Fight();
            var n = sim.Ninjas[0];
            Put(n, 0f, 5f, -14f, 0f);
            n.Vel = new Vector3(0f, 0f, 6f);
            var cues = Run(sim, 1.6f, Forward);
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Roll));
            Assert.AreEqual(Rules.Health, n.Health);
            Assert.Greater(n.Vel.z, 5f);
        }

        [Test]
        public void SneakingItLetsItselfDownFromAnEdgeAndHangs()
        {
            var sim = Fight();
            var n = sim.Ninjas[0];
            float y = sim.World.Top(8f, -6f, 9f);
            Put(n, 8f, y, -6f, 0f);
            Run(sim, 3f, With(Forward, p => { p.Sneak = true; return p; }), default, () => n.Mode == Mode.Hang);
            Assert.AreEqual(Mode.Hang, n.Mode);
            Assert.Less(n.Pos.y, y - 1f);
            Run(sim, 0.3f);
            Run(sim, 1f, new Pad { Jump = true });
            Assert.Greater(n.Pos.y, y - 0.6f);
        }

        static readonly Pad Duck = new Pad { Duck = true, Sneak = true };

        /// <summary>Sneak pressed for so long, and then let go of for a bit.</summary>
        static bool Sneaks(MoonSim sim, float held, Pad other = default)
        {
            Run(sim, held, With(other, p => { p.Duck = p.Sneak = true; return p; }));
            Run(sim, 0.2f, other);
            return sim.Ninjas[0].Sneaking;
        }

        [Test]
        public void ATapOfSneakKeepsItDownUntilTheNext()
        {
            var sim = Fight(hidden: true);
            Assert.IsTrue(Sneaks(sim, 0.1f));
            Run(sim, 1f, Forward);
            Assert.IsTrue(sim.Ninjas[0].Sneaking);
            Assert.AreEqual(Rules.Sneak * Rules.CreepSneak, sim.Ninjas[0].Vel.magnitude, 0.1f);
            Assert.IsFalse(Sneaks(sim, 0.1f, Forward));
            // So short that only the tap itself was seen
            Run(sim, 0.2f, new Pad { Duck = true });
            Assert.IsTrue(sim.Ninjas[0].Sneaking);
            Run(sim, 0.2f, new Pad { Duck = true });
            Assert.IsFalse(sim.Ninjas[0].Sneaking);
        }

        [Test]
        public void HeldSneakEndsWhenItIsLetGoOf()
        {
            var sim = Fight(hidden: true);
            Run(sim, 0.6f, Duck);
            Assert.IsTrue(sim.Ninjas[0].Sneaking);
            Run(sim, 0.1f);
            Assert.IsFalse(sim.Ninjas[0].Sneaking);
        }

        [Test]
        public void AJumpADashAndASlideEndATappedSneak()
        {
            var sim = Fight(hidden: true);
            var n = sim.Ninjas[0];
            Assert.IsTrue(Sneaks(sim, 0.1f));
            Run(sim, 1.5f, new Pad { Jump = true });
            Assert.AreEqual(Mode.Ground, n.Mode);
            Assert.IsFalse(n.Sneaking);
            Assert.IsTrue(Sneaks(sim, 0.1f));
            Run(sim, 0.3f, Dash);
            Run(sim, 0.3f);
            Assert.IsFalse(n.Sneaking);
            sim = Fight();
            n = sim.Ninjas[0];
            Run(sim, 0.8f, Dash);
            Run(sim, 0.1f, With(Dash, p => { p.Duck = p.Sneak = true; return p; }));
            Assert.AreEqual(Mode.Slide, n.Mode);
            Run(sim, 2f, Forward, default, () => n.Mode == Mode.Ground);
            Run(sim, 0.1f, Forward);
            Assert.AreEqual(Mode.Ground, n.Mode);
            Assert.IsFalse(n.Sneaking);
        }

        [Test]
        public void CallingOffABlinkDoesNotGetItUp()
        {
            var sim = Fight(new Kit { Ability = Ability.Blink }, hidden: true);
            var n = sim.Ninjas[0];
            Assert.IsTrue(Sneaks(sim, 0.1f));
            Run(sim, 0.3f, new Pad { Ability = true, AbilityHeld = true });
            Assert.IsTrue(n.Aiming);
            Run(sim, 0.1f, new Pad { AbilityHeld = true, Duck = true, Sneak = true });
            Assert.IsFalse(n.Aiming);
            Run(sim, 0.2f);
            Assert.IsTrue(n.Sneaking);
        }

        /// <summary>A jump, and maybe another in the air: how high it gets, how often it jumped, and how far.</summary>
        static (float High, int Jumps, Vector3 At) Hop(MoonSim sim, int more, Pad way = default)
        {
            var n = sim.Ninjas[0];
            Put(n, 0f, 0f, -20f, 0f);
            Run(sim, 0.1f);
            float high = 0f;
            int jumps = 0;
            for (int i = 0; i <= more; i++)
            {
                var p = way;
                p.Jump = true;
                jumps += Run(sim, i < more ? 0.3f : 2f, p, default, () => { high = Mathf.Max(high, n.Pos.y); return n.Mode == Mode.Ground && n.ModeFor > 0.1f; }).Count(c => c.Kind == CueKind.Jump);
            }
            return (high, jumps, n.Pos);
        }

        [Test]
        public void ItJumpsOnceMoreInTheAir()
        {
            var one = Hop(Fight(), 0);
            var two = Hop(Fight(), 1);
            Assert.AreEqual(1, one.Jumps);
            Assert.AreEqual(2, two.Jumps);
            Assert.Greater(two.High, one.High + 0.9f);
            // But not a third time
            var three = Hop(Fight(), 3);
            Assert.AreEqual(2, three.Jumps);
            Assert.AreEqual(two.High, three.High, 0.05f);
            // And again after landing
            var sim = Fight();
            Hop(sim, 1);
            Assert.AreEqual(2, Hop(sim, 1).Jumps);
        }

        [Test]
        public void TheSecondJumpGoesWhereItsOwnerWants()
        {
            var sim = Fight();
            var n = sim.Ninjas[0];
            Put(n, 0f, 0f, -20f, 0f);
            Run(sim, 0.5f, Forward);
            Run(sim, 0.35f, With(Forward, p => { p.Jump = true; return p; }));
            Assert.AreEqual(Mode.Air, n.Mode);
            Assert.Greater(n.Vel.z, 5f);
            Run(sim, 0.05f, new Pad { Jump = true, Move = new Vector2(0f, -1f) });
            Assert.Less(n.Vel.z, -4f);
            Assert.Greater(n.Vel.y, 5f);
        }

        [Test]
        public void SomebodyWhoFallsCanStillJumpOnce()
        {
            var sim = Fight();
            var n = sim.Ninjas[0];
            Put(n, 0f, 5f, -20f, 0f);
            Run(sim, 0.4f);
            Assert.Less(n.Vel.y, -5f);
            var cues = Run(sim, 0.1f, new Pad { Jump = true });
            Assert.Greater(n.Vel.y, 4f);
            Assert.AreEqual(1, cues.Count(c => c.Kind == CueKind.Jump));
        }

        [Test]
        public void ItSlides()
        {
            var sim = Fight();
            var n = sim.Ninjas[0];
            Run(sim, 0.8f, Dash);
            Run(sim, 0.2f, With(Dash, p => { p.Duck = true; return p; }));
            Assert.AreEqual(Mode.Slide, n.Mode);
            Assert.Greater(n.Vel.magnitude, Rules.Dash * 0.95f);
        }

        [Test]
        public void ItDashesThroughPaperButNotThroughWoodOrPlaster()
        {
            var sim = Fight();
            var n = sim.Ninjas[0];
            // The dojo's street side: plaster at both ends, paper in between.
            Put(n, 1f, 0f, 8.5f, 90f);
            var cues = Run(sim, 1.4f, Dash);
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Burst));
            Assert.Greater(n.Pos.x, 7f);
            sim = Fight();
            n = sim.Ninjas[0];
            Put(n, 1f, 0f, 14.9f, 90f);
            Run(sim, 0.6f, Forward);
            Assert.Less(n.Pos.x, 6f);
        }

        [Test]
        public void ADoorSlidesOpenWhenItIsWalkedInto()
        {
            var sim = Fight();
            var n = sim.Ninjas[0];
            Put(n, 1f, 0f, 11f, 90f);
            var cues = Run(sim, 2.2f, With(Forward, p => { p.Sneak = true; return p; }));
            cues.AddRange(Run(sim, 1f, Forward));
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Door), "no door opened");
            Assert.IsFalse(cues.Any(c => c.Kind == CueKind.Burst));
        }

        // ------------------------------------------------------------------ fighting

        static MoonSim Face(Weapon a, Weapon b, float gap = 1.6f, bool hidden = false)
        {
            var sim = Fight(new Kit { Weapon = a }, new Kit { Weapon = b }, hidden);
            Put(sim.Ninjas[0], 0f, 0f, -12f, 0f);
            Put(sim.Ninjas[1], 0f, 0f, -12f + gap, 180f);
            Run(sim, 0.2f);
            return sim;
        }

        [Test]
        public void LightsComboIntoAHeavyWithEveryWeapon()
        {
            foreach (Weapon w in Enum.GetValues(typeof(Weapon)))
            {
                var sim = Face(w, Weapon.Katana);
                var a = sim.Ninjas[0];
                var b = sim.Ninjas[1];
                bool free = false;
                for (int i = 0; i < 2; i++)
                {
                    Run(sim, 1f, new Pad { Light = true }, default, () => a.Act == Act.Light && a.ActFor > a.Blow.Wind + a.Blow.Live + a.Blow.Rest * 0.3f);
                    if (b.Health < Rules.Health) free |= !b.Held;
                }
                Assert.AreEqual(2, a.Flow, w + ": the lights didn't both land");
                Run(sim, 1f, new Pad { Heavy = true }, default, () => { free |= !b.Held && a.ActFor < a.Blow.Wind; return a.Act == Act.Heavy && a.ActFor > a.Blow.Wind + a.Blow.Live; });
                Assert.IsFalse(free, w + ": it could have got out of the combo");
                Assert.Less(b.Health, Rules.Health - 20f, w.ToString());
                Assert.Greater(b.Health, 40f, w.ToString());
            }
        }

        [Test]
        public void ABlockHoldsForAWhileAndThenBreaks()
        {
            var sim = Face(Weapon.Bo, Weapon.Katana);
            var b = sim.Ninjas[1];
            var guard = new Pad { Guard = true };
            Run(sim, 0.5f, default, guard);
            var cues = Run(sim, 0.4f, new Pad { Light = true }, guard);
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Block));
            Assert.AreEqual(Rules.Health, b.Health);
            cues = Run(sim, Rules.GuardFor, default, guard, () => b.Act == Act.Broken);
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Break));
            Assert.AreEqual(Act.Broken, b.Act);
        }

        [Test]
        public void APerfectParryStunsTheAttacker()
        {
            var sim = Face(Weapon.Katana, Weapon.Katana);
            var a = sim.Ninjas[0];
            Run(sim, 0.09f, new Pad { Light = true });
            var cues = Run(sim, 0.2f, default, new Pad { Guard = true });
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Parry));
            Assert.AreEqual(Act.Stunned, a.Act);
            Assert.Greater(a.Stun, 1f);
            Assert.AreEqual(Rules.Health, sim.Ninjas[1].Health);
        }

        /// <summary>The first of them is stunned for that long; how long until it's back, clicking every so many steps (0: not at all).</summary>
        static float Out(MoonSim sim, float stun, int every, Act how = Act.Stunned)
        {
            sim.Ninjas[0].Daze(stun, how);
            Assert.AreEqual(how, sim.Ninjas[0].Act);
            int steps = 0;
            for (; sim.Ninjas[0].Held; steps++)
            {
                sim.Pads[0] = new Pad { Light = every > 0 && steps % every == every - 1 };
                sim.Pads[1] = default;
                sim.Step();
            }
            sim.Pads[0] = default;
            return steps / 60f;
        }

        [Test]
        public void ClickingGetsItOutOfAStun()
        {
            foreach (var how in new[] { Act.Stunned, Act.Broken, Act.Downed })
            {
                Assert.AreEqual(Rules.BreakStun, Out(Face(Weapon.Katana, Weapon.Katana), Rules.BreakStun, 0, how), 0.05f);
                var sim = Face(Weapon.Katana, Weapon.Katana);
                Assert.Less(Out(sim, Rules.BreakStun, 9, how), Rules.BreakStun * 0.55f);
                Assert.IsTrue(sim.Cues.Any(c => c.Kind == CueKind.Freed && c.Who == 0));
                Assert.AreEqual(Act.None, sim.Ninjas[0].Act, "the last click isn't a blow");
            }
            // Too few of them
            var slow = Face(Weapon.Katana, Weapon.Katana);
            Assert.AreEqual(Rules.BreakStun, Out(slow, Rules.BreakStun, 24), 0.05f);
            Assert.AreEqual(0f, slow.Ninjas[0].Firm);
        }

        [Test]
        public void ClicksCountOnFromOneHitToTheNextButNotForever()
        {
            var sim = Face(Weapon.Katana, Weapon.Katana);
            var n = sim.Ninjas[0];
            for (int i = 1; i < Rules.Shakes; i++) { n.Daze(0.2f, Act.Stunned); Run(sim, 0.25f, new Pad { Light = true }); Assert.AreEqual(i, n.Shaken); }
            Run(sim, 1f);
            Assert.AreEqual(0, n.Shaken);
        }

        [Test]
        public void WhoeverGotOutIsHurtButNotStunnedForAWhile()
        {
            var sim = Face(Weapon.Katana, Weapon.Katana);
            var a = sim.Ninjas[0];
            var b = sim.Ninjas[1];
            Out(sim, 1f, 4);
            Assert.AreEqual(Rules.Firm, a.Firm, 0.05f);
            Run(sim, 0.4f, default, new Pad { Light = true }, () => { Assert.IsFalse(a.Held); return a.Health < Rules.Health; });
            Assert.Less(a.Health, Rules.Health);
            Assert.IsFalse(a.Held);
            // Its own blow stops at a parry all the same.
            Run(sim, 0.6f);
            Run(sim, 0.09f, new Pad { Light = true });
            var cues = Run(sim, 0.2f, default, new Pad { Guard = true }, () => a.Act != Act.Light);
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Parry));
            Assert.AreEqual(Act.None, a.Act);
            Run(sim, Rules.Firm);
            Assert.AreEqual(0f, a.Firm);
            a.Daze(0.5f, Act.Stunned);
            Assert.IsTrue(a.Held);
        }

        [Test]
        public void TwoBlowsThatMeetStopEachOther()
        {
            foreach (Weapon w in Enum.GetValues(typeof(Weapon)))
                foreach (float late in new[] { 0f, 0.05f })
                {
                    var sim = Face(w, w);
                    var cut = new Pad { Light = true };
                    var cues = new List<Cue>();
                    if (late > 0f) cues.AddRange(Run(sim, late, cut)); else sim.Pads[0] = cut;
                    cues.AddRange(Run(sim, 0.3f, late > 0f ? default : cut, cut));
                    Assert.AreEqual(1, cues.Count(c => c.Kind == CueKind.Clash), w + " " + late);
                    foreach (var n in sim.Ninjas) Assert.AreEqual(Rules.Health, n.Health, w + " " + late);
                    Assert.Greater((sim.Ninjas[0].Pos - sim.Ninjas[1].Pos).magnitude, 1.6f, w + ": they didn't recoil");
                    // Neither is any better off
                    Assert.AreEqual(sim.Ninjas[0].Stun, sim.Ninjas[1].Stun, 0.001f);
                }
        }

        [Test]
        public void AHeavyGoesThroughALight()
        {
            var sim = Face(Weapon.Katana, Weapon.Katana);
            Run(sim, 0.2f, new Pad { Heavy = true });
            var cues = Run(sim, 0.2f, default, new Pad { Light = true });
            Assert.IsFalse(cues.Any(c => c.Kind == CueKind.Clash));
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.HeavyHit || c.Kind == CueKind.Hit));
        }

        [Test]
        public void ADodgeGetsOutOfTheWayOfAHeavyAndCostsBreath()
        {
            foreach (var way in new[] { new Vector2(1f, 0f), new Vector2(0f, -1f), Vector2.zero })
            {
                var sim = Face(Weapon.Katana, Weapon.Katana);
                var b = sim.Ninjas[1];
                Vector3 from = b.Pos;
                Run(sim, 0.2f, new Pad { Heavy = true }, new Pad { Guard = true, Move = way });
                var cues = Run(sim, 0.5f, default, new Pad { Guard = true, Dash = true, Move = way });
                Assert.AreEqual(1, cues.Count(c => c.Kind == CueKind.Dodge));
                Assert.IsFalse(cues.Any(c => c.Kind == CueKind.HeavyHit || c.Kind == CueKind.Block));
                Assert.AreEqual(Rules.Health, b.Health);
                Assert.Greater((b.Pos - from).magnitude, 2.4f);
                Assert.Less(b.Breath, 1f - Rules.DodgeCost * 0.9f);
                // There's only breath for so many
                int more = 0;
                for (int i = 0; i < 6; i++) { more += Run(sim, 0.05f, default, new Pad { Guard = true, Dash = true }).Count(c => c.Kind == CueKind.Dodge); more += Run(sim, 0.45f, default, new Pad { Guard = true }).Count(c => c.Kind == CueKind.Dodge); }
                Assert.That(more, Is.InRange(1, 3));
            }
        }

        [Test]
        public void AFeintCallsAHeavyOffButOnlyEarly()
        {
            foreach (Weapon w in Enum.GetValues(typeof(Weapon)))
            {
                var sim = Face(w, Weapon.Katana);
                Run(sim, 0.1f, new Pad { Heavy = true });
                var cues = Run(sim, 0.6f, new Pad { Guard = true });
                Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Feint), w.ToString());
                Assert.IsTrue(sim.Ninjas[0].Guarding);
                Assert.AreEqual(Rules.Health, sim.Ninjas[1].Health);
                sim = Face(w, Weapon.Katana);
                Run(sim, 0.28f, new Pad { Heavy = true });
                cues = Run(sim, 0.3f, new Pad { Guard = true });
                Assert.IsFalse(cues.Any(c => c.Kind == CueKind.Feint), w.ToString());
                Assert.Less(sim.Ninjas[1].Health, Rules.Health);
            }
        }

        [Test]
        public void TheSaiCatchABlade()
        {
            var sim = Face(Weapon.Katana, Weapon.Sai);
            Run(sim, 0.04f, new Pad { Light = true });
            var cues = Run(sim, 0.3f, default, new Pad { Heavy = true });
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Catch));
            Assert.AreEqual(Act.Stunned, sim.Ninjas[0].Act);
        }

        // ------------------------------------------------------------------ before anybody has been noticed

        [Test]
        public void ASneakAttackFromBehindKills()
        {
            foreach (Weapon w in Enum.GetValues(typeof(Weapon)))
            {
                var sim = Face(w, Weapon.Katana, 1.6f, true);
                Assert.IsFalse(sim.Ninjas[0].CanKill, "it's in front");
                sim.Ninjas[1].Yaw = sim.Ninjas[1].Face = 0f;
                Run(sim, 0.1f);
                Assert.IsTrue(sim.Ninjas[0].CanKill);
                var cues = Run(sim, 2.5f, new Pad { Light = true });
                Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Kill));
                Assert.AreEqual(Stage.End, sim.Stage);
                Assert.AreEqual(1, sim.Ninjas[0].Wins);
            }
        }

        [Test]
        public void ASneakAttackFromInFrontIsVeryHardButOnlyOnce()
        {
            foreach (Weapon w in Enum.GetValues(typeof(Weapon)))
                foreach (bool heavy in new[] { false, true })
                {
                    var sim = Face(w, Weapon.Katana, 1.6f, true);
                    var b = sim.Ninjas[1];
                    var cues = Run(sim, 1f, new Pad { Light = !heavy, Heavy = heavy }, default, () => b.Health < Rules.Health);
                    Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Ambush && c.Who == 0), w.ToString());
                    Assert.That(b.Health, Is.InRange(35f, 60f), w.ToString());
                    Assert.AreEqual(Act.Downed, b.Act);
                    Assert.IsTrue(sim.Combat);
                    float left = b.Health;
                    Run(sim, 2.5f);
                    Assert.Greater(b.Health, left - 25f, w + ": it's hard once, not every time the bo comes round");
                    left = b.Health;
                    Put(sim.Ninjas[0], 0f, 0f, -12f, 0f); Put(b, 0f, 0f, -10.4f, 180f);
                    cues = Run(sim, 0.6f, new Pad { Light = true });
                    Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Hit));
                    Assert.Greater(b.Health, left - 12f);
                }
        }

        [Test]
        public void ABlockStopsASneakAttack()
        {
            var sim = Face(Weapon.Katana, Weapon.Katana, 1.6f, true);
            Run(sim, 0.5f, default, new Pad { Guard = true });
            var cues = Run(sim, 0.4f, new Pad { Light = true }, new Pad { Guard = true });
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Block));
            Assert.AreEqual(Rules.Health, sim.Ninjas[1].Health);
            Assert.IsTrue(sim.Combat);
        }

        [Test]
        public void OnceNoticedNobodyIsKilledInOneBlow()
        {
            var sim = Face(Weapon.Katana, Weapon.Katana);
            sim.Ninjas[1].Yaw = sim.Ninjas[1].Face = 0f;
            Run(sim, 1.5f);
            Assert.IsFalse(sim.Ninjas[0].CanKill);
            var cues = Run(sim, 0.6f, new Pad { Light = true });
            Assert.IsFalse(cues.Any(c => c.Kind == CueKind.Kill || c.Kind == CueKind.Ambush));
            Assert.Greater(sim.Ninjas[1].Health, 80f);
        }

        [Test]
        public void ItKillsFromAbove()
        {
            foreach (bool hidden in new[] { true, false })
            {
                var sim = Fight(default, default, hidden);
                var a = sim.Ninjas[0];
                Put(sim.Ninjas[1], 0f, 0f, -12f, 180f);
                Put(a, 0f, 5f, -12.8f, 0f);
                a.Pitch = -70f;
                Run(sim, 0.8f, default, default, () => hidden ? a.CanKill : a.Pos.y < 2.2f);
                Assert.AreEqual(hidden, a.CanKill);
                var cues = Run(sim, 0.2f, new Pad { Light = true });
                Assert.AreEqual(hidden, cues.Any(c => c.Kind == CueKind.Kill));
                Assert.AreEqual(!hidden, sim.Ninjas[1].Alive);
            }
        }

        /// <summary>Turns a ninja so that it points exactly there.</summary>
        static void Aim(Ninja n, Vector3 at)
        {
            for (int i = 0; i < 4; i++) // turning moves the eye
            {
                Vector3 off = at - n.Eye;
                n.Yaw = n.Face = Mathf.Atan2(off.x, off.z) * Mathf.Rad2Deg;
                n.Pitch = Mathf.Atan2(off.y, new Vector2(off.x, off.z).magnitude) * Mathf.Rad2Deg;
            }
        }

        static bool Notices(float far, float beside, Kit other = default, Pad others = default)
        {
            var sim = Fight(default, other, true);
            var a = sim.Ninjas[0];
            var b = sim.Ninjas[1];
            Put(a, 0f, 0f, -20f, 0f);
            Put(b, 0f, 0f, -20f + far, 90f);
            Run(sim, 0.1f, default, others);
            Aim(a, b.Pos + new Vector3(beside, 1f, 0f));
            var cues = Run(sim, 0.1f, new Pad { Light = true });
            Assert.AreEqual(sim.Combat, cues.Any(c => c.Kind == CueKind.Noticed && c.Who == 0 && c.Index == 0));
            // A click that finds somebody isn't a cut as well.
            Assert.AreEqual(sim.Combat, !cues.Any(c => c.Kind == CueKind.Swing));
            return sim.Combat;
        }

        [Test]
        public void AClickRightOnTheOtherOneNoticesThemFromAnyDistance()
        {
            foreach (float far in new[] { 6f, 15f, 38f })
            {
                Assert.IsTrue(Notices(far, 0f), far + " m");
                Assert.IsFalse(Notices(far, 0.9f), far + " m, a little beside it");
                Assert.IsFalse(Notices(far, -0.9f), far + " m, a little beside it");
            }
            Assert.IsFalse(Notices(15f, 0f, new Kit { Ability = Ability.Shadow }, new Pad { Ability = true, AbilityHeld = true }), "a shadow has no body");
        }

        [Test]
        public void NobodyIsNoticedThroughAWall()
        {
            var sim = Fight(default, default, true);
            var a = sim.Ninjas[0];
            // On either side of the dojo
            Put(a, 1f, 0f, 14.9f, 90f);
            Put(sim.Ninjas[1], 12f, 0f, 14.9f, 0f);
            Run(sim, 0.1f);
            Assert.IsFalse(sim.World.Clear(a.Eye, sim.Ninjas[1].Chest, Through.Lattice));
            Aim(a, sim.Ninjas[1].Chest);
            Run(sim, 0.1f, new Pad { Light = true });
            Assert.IsFalse(sim.Combat);
        }

        [Test]
        public void WithinReachAClickIsABlowAndIfItMissesTheOtherOneIsNoticed()
        {
            var sim = Face(Weapon.Sai, Weapon.Katana, 3.7f, true);
            Aim(sim.Ninjas[0], sim.Ninjas[1].Chest);
            var cues = Run(sim, 0.1f, new Pad { Light = true });
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Swing));
            Assert.IsFalse(sim.Combat);
            Run(sim, 0.6f);
            Assert.IsTrue(sim.Combat);
            Assert.AreEqual(Rules.Health, sim.Ninjas[1].Health);
        }

        [Test]
        public void TheJoinerNoticesWhatTheySeeALittleLate()
        {
            foreach (float late in new[] { 0f, 0.2f })
            {
                var sim = Fight(default, default, true);
                sim.Late = late;
                var b = sim.Ninjas[1];
                Put(sim.Ninjas[0], -4f, 0f, -20f, 90f);
                Put(b, 0f, 0f, -8f, 180f);
                Run(sim, 1f, Forward);
                Vector3 was = sim.Ninjas[0].Chest;
                Run(sim, 0.2f, Forward);
                Aim(b, was);
                Run(sim, 0.05f, Forward, new Pad { Light = true });
                Assert.AreEqual(late > 0f, sim.Combat);
            }
        }

        [Test]
        public void EverybodyCreepsUntilSomebodyIsNoticed()
        {
            var sim = Fight(default, default, true);
            var n = sim.Ninjas[0];
            foreach (var (pad, speed) in new[] { (Forward, Rules.Run * Rules.Creep), (With(Forward, p => { p.Sneak = true; return p; }), Rules.Sneak * Rules.CreepSneak), (Dash, Rules.Dash * Rules.Creep) })
            {
                Put(n, 0f, 0f, -20f, 0f);
                Run(sim, 1f, pad);
                Assert.AreEqual(speed, n.Vel.magnitude, 0.1f);
            }
            sim.Combat = true;
            Run(sim, 0.5f, Forward);
            Assert.AreEqual(Rules.Run, n.Vel.magnitude, 0.2f);
        }

        [Test]
        public void TheyLoseEachOtherWhenNeitherSeesTheOther()
        {
            var sim = Fight();
            Put(sim.Ninjas[0], 0f, 0f, -14f, 180f);
            Put(sim.Ninjas[1], 0f, 0f, -8f, 0f);
            var cues = Run(sim, Rules.Lose - 0.5f);
            Assert.IsTrue(sim.Combat);
            cues = Run(sim, 1f);
            Assert.IsFalse(sim.Combat);
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Lost));
            // As long as one of them keeps an eye on the other it goes on.
            sim = Fight();
            Put(sim.Ninjas[0], 0f, 0f, -14f, 0f);
            Put(sim.Ninjas[1], 0f, 0f, -8f, 0f);
            Run(sim, Rules.Lose + 2f);
            Assert.IsTrue(sim.Combat);
        }

        // ------------------------------------------------------------------ tools and abilities

        [Test]
        public void ABlinkGoesWhereTheGhostWas()
        {
            var sim = Fight(new Kit { Ability = Ability.Blink });
            var n = sim.Ninjas[0];
            Run(sim, 0.3f, new Pad { AbilityHeld = true });
            Assert.IsTrue(n.Aiming && n.SpotGood);
            Vector3 to = n.Spot, from = n.Pos;
            Run(sim, 0.05f);
            Assert.Less((n.Pos - to).magnitude, 0.3f);
            Assert.Greater((n.Pos - from).magnitude, 5f);
            Assert.Greater(n.Cool, 6f);
        }

        [Test]
        public void ABlinkReachesARoof()
        {
            var sim = Fight(new Kit { Ability = Ability.Blink });
            var n = sim.Ninjas[0];
            Put(n, 1f, 0f, -9.5f, 90f);
            float best = 0f;
            for (float pitch = 0f; pitch < 45f; pitch += 3f)
            {
                n.Pitch = pitch;
                Run(sim, 0.1f, new Pad { AbilityHeld = true });
                if (n.SpotGood) best = Mathf.Max(best, n.Spot.y);
            }
            Assert.Greater(best, 2.5f);
        }

        [Test]
        public void ABlinkStaysUnderTheCeiling()
        {
            var sim = Fight(new Kit { Ability = Ability.Blink });
            var n = sim.Ninjas[0];
            for (float yaw = 0f; yaw < 360f; yaw += 30f)
                for (float pitch = 0f; pitch < 75f; pitch += 5f)
                {
                    // In the tea house, close to the plastered end of a wall
                    Put(n, 14.6f, 0.5f, -12.6f, yaw);
                    n.Pitch = pitch;
                    Run(sim, 0.05f, new Pad { AbilityHeld = true });
                    if (n.SpotGood) Assert.Less(n.Spot.y, 2.6f, $"yaw {yaw}, pitch {pitch}");
                }
        }

        [Test]
        public void SmokeBlindsTheOtherOneOnly()
        {
            var sim = Fight(new Kit { Ability = Ability.Smoke });
            Put(sim.Ninjas[0], 0f, 0f, -12f, 0f);
            Put(sim.Ninjas[1], 0f, 0f, -6f, 180f);
            Run(sim, 0.3f);
            Assert.IsTrue(sim.Sees[0] && sim.Sees[1]);
            Run(sim, 1f, new Pad { Ability = true, AbilityHeld = true });
            Assert.IsTrue(sim.Sees[0]);
            Assert.IsFalse(sim.Sees[1]);
        }

        [Test]
        public void AShadowCannotBeHurtAndGoesThroughPaper()
        {
            var sim = Fight(new Kit { Ability = Ability.Shadow });
            var n = sim.Ninjas[0];
            Put(n, 2f, 0f, 8.5f, 90f);
            Put(sim.Ninjas[1], 0.6f, 0f, 8.5f, 90f);
            Run(sim, 0.1f, new Pad { Ability = true, AbilityHeld = true });
            Assert.IsTrue(n.IsShadow);
            Run(sim, 0.6f, default, new Pad { Heavy = true });
            Assert.AreEqual(Rules.Health, n.Health);
            var cues = Run(sim, 1.2f, Forward);
            Assert.Greater(n.Pos.x, 7f);
            Assert.IsFalse(cues.Any(c => c.Kind == CueKind.Burst || c.Kind == CueKind.Door));
            Run(sim, 3f);
            Assert.IsFalse(n.IsShadow);
        }

        [Test]
        public void KunaiFlyThroughPaperAndPutOutLamps()
        {
            var sim = Fight(new Kit { First = Tool.Kunai });
            var n = sim.Ninjas[0];
            // From the hall of the dojo, one lamp in its sights, and paper behind it
            int lamp = 8;
            Vector3 at = Village.Of(0).Lamps[lamp].At;
            Put(n, at.x + 5f, 0.5f, at.z - 1f, 0f);
            Vector3 off = at - n.Eye;
            for (int i = 0; i < 4; i++)
            {
                off = at - n.Eye;
                n.Yaw = Mathf.Atan2(off.x, off.z) * Mathf.Rad2Deg;
                n.Pitch = Mathf.Atan2(off.y, new Vector2(off.x, off.z).magnitude) * Mathf.Rad2Deg;
            }
            Assert.IsTrue(sim.World.Lit[lamp]);
            var cues = Run(sim, 1f, new Pad { First = true });
            Assert.IsFalse(sim.World.Lit[lamp]);
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.LampOff));
            Put(n, 9f, 0.5f, 11.5f, -90f);
            cues = Run(sim, 1.5f, new Pad { First = true });
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.Rip));
            Assert.Less(cues.Last(c => c.Kind == CueKind.KunaiStuck).At.x, 5.5f);
        }

        [Test]
        public void ALampCanBePutOutAndLitAgain()
        {
            var sim = Fight();
            var n = sim.Ninjas[0];
            Vector3 at = Village.Of(0).Lamps[8].At;
            Put(n, at.x + 1f, 0.5f, at.z, -90f);
            Run(sim, 0.1f);
            Assert.AreEqual(8, sim.AtHand(n));
            Run(sim, 0.2f, new Pad { Use = true });
            Assert.IsFalse(sim.World.Lit[8]);
            Run(sim, 0.2f, new Pad { Use = true });
            Assert.IsTrue(sim.World.Lit[8]);
        }

        [Test]
        public void TheHookPullsItOntoARoof()
        {
            var sim = Fight(new Kit { First = Tool.Hook });
            var n = sim.Ninjas[0];
            Put(n, 0.5f, 0f, -9.5f, 90f);
            n.Pitch = 17f;
            Run(sim, 2.5f, new Pad { First = true });
            Assert.Greater(n.Pos.y, 2.5f);
        }

        [Test]
        public void SpikesHobbleARunnerButNotASneaker()
        {
            foreach (bool sneak in new[] { false, true })
            {
                var sim = Fight(new Kit { First = Tool.Caltrops });
                Put(sim.Ninjas[0], 0f, 0f, -16f, 0f);
                Run(sim, 1.2f, new Pad { First = true });
                var at = sim.Things.First(t => t.On && t.Kind == ThingKind.Spikes).Pos;
                Put(sim.Ninjas[1], at.x, 0f, at.z + 3f, 180f);
                Run(sim, sneak ? 2.2f : 0.8f, default, new Pad { Move = new Vector2(0f, 1f), Sneak = sneak });
                Assert.AreEqual(sneak, sim.Ninjas[1].Health == Rules.Health);
            }
        }

        [Test]
        public void ADoubleFoolsWhoeverHitsIt()
        {
            var sim = Fight(new Kit { First = Tool.Double });
            Put(sim.Ninjas[0], 0f, 0f, -12f, 0f);
            Run(sim, 0.6f, new Pad { First = true });
            Put(sim.Ninjas[0], 0f, 0f, -18f, 0f);
            Put(sim.Ninjas[1], 0f, 0f, -10.4f, 180f);
            var cues = Run(sim, 0.3f, default, new Pad { Light = true });
            Assert.IsTrue(cues.Any(c => c.Kind == CueKind.DoublePop));
            Assert.AreEqual(Act.Stunned, sim.Ninjas[1].Act);
        }

        // ------------------------------------------------------------------ whole games

        [Test]
        public void BotsPlayWholeGamesAndOneOfThemWins([Range(0, Village.Count - 1)] int village)
        {
            for (int seed = 0; seed < 8; seed++)
            {
                var sim = new MoonSim(seed, true, 0.6f, true, 0.6f, Village.Of(village));
                int steps = 0;
                while (sim.Stage != Stage.Over && steps++ < 60 * 60 * 20)
                {
                    sim.Step();
                    foreach (var n in sim.Ninjas)
                    {
                        Assert.IsFalse(float.IsNaN(n.Pos.x + n.Pos.y + n.Pos.z));
                        Assert.Greater(n.Pos.y, sim.Place.Water < -50f ? -0.1f : sim.Place.Water - 0.75f);
                    }
                }
                Assert.AreEqual(Stage.Over, sim.Stage);
                Assert.GreaterOrEqual(sim.Winner, 0);
            }
        }

        [Test]
        public void TheSameSeedGivesTheSameGame()
        {
            var a = new MoonSim(5, true, 0.6f, true, 0.6f);
            var b = new MoonSim(5, true, 0.6f, true, 0.6f);
            for (int i = 0; i < 60 * 40; i++) { a.Step(); b.Step(); }
            Assert.AreEqual(a.Ninjas[0].Pos, b.Ninjas[0].Pos);
            Assert.AreEqual(a.Ninjas[1].Pos, b.Ninjas[1].Pos);
        }

        [Test]
        public void TheBetterBotWinsMoreOften()
        {
            int good = 0, games = 24;
            for (int seed = 0; seed < games; seed++)
            {
                int who = seed % 2;
                var sim = new MoonSim(seed, true, who == 0 ? 1f : 0f, true, who == 1 ? 1f : 0f);
                while (sim.Stage != Stage.Over) sim.Step();
                if (sim.Winner == who) good++;
            }
            Assert.Greater(good, games * 0.6f);
        }

        [Test]
        public void AKitSurvivesPacking()
        {
            for (int n = 0; n < 1024; n++)
            {
                var k = Kit.From(n);
                Assert.AreNotEqual(k.First, k.Second);
                Assert.AreEqual(k.Pack(), Kit.From(k.Pack()).Pack());
            }
        }
    }
}
