using System;
using System.Linq;
using Claim.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Claim.Tests
{
    public class ClaimTests
    {
        const float Dt = Rules.Frame;
        static readonly Vector3 Open = new Vector3(0f, 100f, 0f); // nothing near

        /// <summary>A game in which both miners float high above the rocks, player 2 ahead of player 1.</summary>
        static Dig Apart(float gap, int seed = 5)
        {
            var d = new Dig(seed);
            d.M[0].Pos = Open; d.M[1].Pos = Open + Vector3.forward * gap;
            d.M[0].Yaw = 0f; d.M[1].Yaw = 180f;
            return d;
        }

        static Stick Look(Dig d, int i, Vector3 at, float ahead = 0f)
        {
            // Twice over: the eye moves as the head turns
            float yaw = d.M[i].Yaw, pitch = d.M[i].Pitch;
            for (int n = 0; n < 6; n++)
            {
                var to = at - d.Eye(d.M[i].Pos, Miner.Look(yaw, pitch), d.Time);
                yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; pitch = Mathf.Atan2(to.y, Mathf.Sqrt(to.x * to.x + to.z * to.z)) * Mathf.Rad2Deg;
            }
            return new Stick { Yaw = yaw, Pitch = pitch, Move = new Vector2(0f, ahead) };
        }

        static Stick Still(Dig d, int i) => new Stick { Yaw = d.M[i].Yaw, Pitch = d.M[i].Pitch };

        /// <summary>In front of a vein, but not so that it would have to look straight up or down at it.</summary>
        static Vector3 Before(Dig d, int vein, float far, float turn = 0f)
        {
            var way = d.Field.OutOf(vein, d.Time);
            if (Mathf.Abs(way.y) > 0.9f || turn > 0f) way = (way + Quaternion.AngleAxis(turn, Vector3.up) * Vector3.right * 0.45f).normalized;
            return d.Field.Spot(vein, d.Time) + way * far;
        }

        /// <summary>Hangs ore on a line, straight behind the miner.</summary>
        static void Load(Dig d, int i, params Ore[] ore)
        {
            var m = d.M[i];
            foreach (var kind in ore)
            {
                int k = Array.FindIndex(d.Pieces, x => !x.There);
                m.Line[m.Count] = k;
                d.Pieces[k] = new Piece { There = true, Kind = kind, On = i, By = i, Into = -1, Pos = m.Pos - m.Fwd * (Rules.Gap * (m.Count + 1)) };
                m.Count++;
            }
        }

        static int Lay(Dig d, Ore kind, Vector3 at)
        {
            int k = Array.FindIndex(d.Pieces, x => !x.There);
            d.Pieces[k] = new Piece { There = true, Kind = kind, On = -1, By = -1, Into = -1, Pos = at };
            return k;
        }

        static void Run(Dig d, float seconds, Func<Stick> a = null, Func<Stick> b = null)
        {
            for (int n = 0; n < seconds * 60f; n++) d.Step(a != null ? a() : Still(d, 0), b != null ? b() : Still(d, 1));
        }

        /// <summary>Steps until it has happened, and says after how many seconds; or fails.</summary>
        static float Until(Dig d, Ev kind, Func<Stick> a = null, Func<Stick> b = null, float most = 10f, int who = -1)
        {
            for (int n = 1; n <= most * 60f; n++)
            {
                d.Events.Clear();
                d.Step(a != null ? a() : Still(d, 0), b != null ? b() : Still(d, 1));
                if (d.Events.Any(e => e.Kind == kind && (who < 0 || e.Who == who))) return n * Dt;
            }
            Assert.Fail(kind + " never happened");
            return 0f;
        }

        static Stick With(Stick s, bool cut = false, bool pull = false, bool boost = false, bool toss = false, bool drop = false) { s.Cut = cut; s.Pull = pull; s.Boost = boost; s.Throw = toss; s.Drop = drop; return s; }

        // ------------------------------------------------------------------ the field

        [Test]
        public void BothSidesAreTheSame()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var f = new Field(seed);
                Assert.AreEqual(13, f.Rocks.Count, "seed " + seed);
                for (int k = 0; k < f.Veins.Count; k += 2)
                {
                    Assert.AreEqual(f.Veins[k].Kind, f.Veins[k + 1].Kind);
                    foreach (float time in new[] { 0f, 77f })
                    {
                        Assert.Less((Rock.Half(f.Spot(k, time)) - f.Spot(k + 1, time)).magnitude, 0.05f, $"seed {seed}, vein {k}");
                        Assert.Less((Rock.Half(f.OutOf(k, time)) - f.OutOf(k + 1, time)).magnitude, 0.05f);
                    }
                }
                var luck = new System.Random(seed);
                for (int n = 0; n < 60; n++)
                {
                    var p = new Vector3((float)luck.NextDouble() * 160f - 80f, (float)luck.NextDouble() * 90f - 45f, (float)luck.NextDouble() * 150f - 75f);
                    Assert.AreEqual(f.Room(p, 31f, out _), f.Room(Rock.Half(p), 31f, out _), 0.05f);
                }
            }
        }

        [Test]
        public void ThereIsRoomToFly()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var d = new Dig(seed);
                for (int a = 0; a < d.Field.Rocks.Count; a++)
                    for (int b = 0; b < a; b++)
                        Assert.Greater((d.Field.Rocks[a].Pos - d.Field.Rocks[b].Pos).magnitude, (d.Field.Rocks[a].Size + d.Field.Rocks[b].Size) * 1.2f + 4f);
                foreach (var s in d.Ships)
                {
                    Assert.Greater(d.Field.Room(s.Intake + s.Ahead * 8f, 0f, out _), 6f, "seed " + seed);
                    Assert.Greater(d.Field.Room(s.HatchAt, 0f, out _), 8f);
                }
                for (int k = 0; k < d.Field.Veins.Count; k++)
                {
                    var at = d.Field.Spot(k, 0f);
                    Assert.AreEqual(0f, d.Field.Room(at, 0f, out _), 0.1f);
                    Assert.IsTrue(d.Field.Clear(at + d.Field.OutOf(k, 0f) * 9f, at + d.Field.OutOf(k, 0f) * 1.2f, 0f), $"seed {seed}: vein {k} can't be reached");
                }
            }
        }

        [Test]
        public void EnoughOreForBoth()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var f = new Field(seed);
                int all = f.Veins.Sum(v => Rules.Worth[(int)v.Kind] * Rules.Stock[(int)v.Kind]);
                Assert.Greater(all, Rules.Goal * 3, "seed " + seed);
            }
        }

        // ------------------------------------------------------------------ flying

        [Test]
        public void FliesWhereItLooks()
        {
            var d = Apart(60f);
            Run(d, 1f, () => new Stick { Yaw = 90f, Move = new Vector2(0f, 1f) }, () => new Stick { Yaw = 0f, Pitch = 60f, Move = new Vector2(0f, 1f) });
            Assert.Greater(d.M[0].Vel.x, 8f);
            Assert.Greater(d.M[1].Vel.y, 6f);
            Run(d, 0.6f, () => new Stick { Yaw = 0f, Move = new Vector2(1f, 0f) });
            Assert.Greater(d.M[0].Vel.x, 8f, "right is right");
        }

        [Test]
        public void ALoadSlowsYouDown()
        {
            var d = Apart(400f);
            Load(d, 0, Ore.Gold, Ore.Gold, Ore.Gold, Ore.Gold, Ore.Gold, Ore.Gold);
            var e = Apart(400f);
            Func<Stick> go = () => new Stick { Yaw = 90f, Move = new Vector2(0f, 1f) };
            Run(d, 2f, go); Run(e, 2f, go);
            Assert.Less(d.M[0].Vel.magnitude, e.M[0].Vel.magnitude * 0.8f);
            Assert.Greater(d.M[0].Vel.magnitude, e.M[0].Vel.magnitude * 0.4f);
        }

        [Test]
        public void TheLineHolds()
        {
            var d = Apart(400f);
            Load(d, 0, Ore.Iron, Ore.Nugget, Ore.Gold, Ore.Iron, Ore.Crystal);
            float turn = 0f;
            for (int n = 0; n < 900; n++)
            {
                turn += n / 200 % 2 == 0 ? 4f : -3f;
                d.Step(new Stick { Yaw = turn, Pitch = 40f * Mathf.Sin(n * 0.02f), Move = new Vector2(0f, 1f), Boost = true }, Still(d, 1));
                Assert.AreEqual(5, d.M[0].Count);
                var last = d.M[0].Pos;
                for (int k = 0; k < 5; k++)
                {
                    var p = d.Pieces[d.M[0].Line[k]];
                    Assert.Less((p.Pos - last).magnitude, Rules.Gap + 3.4f, $"step {n}, piece {k}");
                    last = p.Pos;
                }
                Assert.Less(d.M[0].Vel.magnitude, 60.1f);
            }
        }

        [Test]
        public void RockIsSolid()
        {
            for (int seed = 0; seed < 6; seed++)
            {
                var d = new Dig(seed);
                var r = d.Field.Rocks[1];
                d.M[0].Pos = r.Pos + new Vector3(1f, 0.4f, 0.2f).normalized * r.Size * 2.2f;
                Load(d, 0, Ore.Iron, Ore.Iron, Ore.Iron);
                for (int n = 0; n < 240; n++)
                {
                    var s = Look(d, 0, r.Pos, 1f); s.Boost = true; s.Move = new Vector2(0.4f, 0.9f);
                    d.Step(s, Still(d, 1));
                    Assert.Greater(d.Field.Room(d.M[0].Pos, d.Time, out _), 0f);
                    for (int k = 0; k < d.M[0].Count; k++) Assert.Greater(d.Field.Room(d.Pieces[d.M[0].Line[k]].Pos, d.Time, out _), -0.6f);
                }
            }
        }

        // ------------------------------------------------------------------ digging

        [Test]
        public void CutOreEndsUpOnYourLine()
        {
            var d = new Dig(3);
            int v = d.Field.Veins.FindIndex(x => x.Kind == Ore.Iron);
            d.M[0].Pos = Before(d, v, 12f);
            Func<Stick> dig = () => With(Look(d, 0, d.Field.Spot(v, d.Time)), cut: true);
            float took = Until(d, Ev.Mined, dig);
            Assert.AreEqual(Rules.Hard[0], took, 0.15f);
            Until(d, Ev.Hooked, dig, null, 3f);
            Assert.AreEqual(1, d.M[0].Count);
            Until(d, Ev.Dry, dig);
            Assert.Less(d.Left[v], 0f);
            Run(d, 1f);
            Assert.AreEqual(Rules.Stock[0], d.M[0].Count);
            Run(d, Rules.Regrow);
            Assert.AreEqual(Rules.Stock[0], d.Left[v], 0.01f, "it grows back");
        }

        [Test]
        public void EveryVeinCanBeCut()
        {
            for (int seed = 0; seed < 8; seed++)
            {
                var d = new Dig(seed);
                for (int v = 0; v < d.Field.Veins.Count; v++)
                {
                    int good = 0;
                    for (float turn = 0f; turn < 360f; turn += 60f)
                    {
                        d.M[0].Pos = Before(d, v, 9f, turn); d.M[0].Vel = Vector3.zero;
                        d.Step(Look(d, 0, d.Field.Spot(v, d.Time)), Still(d, 1));
                        if (d.M[0].Target == Aim.Vein && d.M[0].Which == v) good++;
                    }
                    Assert.GreaterOrEqual(good, 3, $"seed {seed}, vein {v}: only seen from {good} sides of 6");
                }
            }
        }

        [Test]
        public void DrawsLooseOreIn()
        {
            var d = Apart(300f);
            int k = Lay(d, Ore.Gold, Open + new Vector3(2f, 1f, 25f));
            Until(d, Ev.Hooked, () => With(Look(d, 0, d.Pieces[k].Pos), pull: true), null, 3f);
            Assert.AreEqual(k, d.M[0].Line[0]);
        }

        [Test]
        public void ALineOnlyHoldsSoMuch()
        {
            var d = Apart(300f);
            Load(d, 0, Enumerable.Repeat(Ore.Iron, Rules.Most).ToArray());
            int k = Lay(d, Ore.Gold, Open + new Vector3(0f, 1.5f, 0f));
            Run(d, 0.5f, () => With(Look(d, 0, d.Pieces[k].Pos), pull: true));
            Assert.AreEqual(Rules.Most, d.M[0].Count);
            Assert.AreEqual(-1, d.Pieces[k].On);
        }

        // ------------------------------------------------------------------ bringing it home

        [Test]
        public void HomeItCounts()
        {
            var d = Apart(300f);
            d.M[0].Pos = d.Ships[0].Intake + d.Ships[0].Ahead * 4f; d.M[0].Yaw = -90f;
            Load(d, 0, Ore.Iron, Ore.Gold, Ore.Crystal);
            Run(d, 2.5f);
            Assert.AreEqual(9, d.Ships[0].Score);
            Assert.AreEqual(0, d.M[0].Count);
            Assert.AreEqual(0, d.Pieces.Count(p => p.There));
        }

        [Test]
        public void TheGoalWins()
        {
            var d = Apart(300f);
            d.Ships[1].Score = Rules.Goal - 1;
            d.M[1].Pos = d.Ships[1].Intake + d.Ships[1].Ahead * 4f;
            Load(d, 1, Ore.Iron);
            Until(d, Ev.Won, null, null, 3f);
            Assert.AreEqual(1, d.Winner);
        }

        [Test]
        public void BothAtTheGoalAtOnceIsNobodysWin()
        {
            var d = Apart(300f);
            for (int i = 0; i < 2; i++) { d.Ships[i].Score = Rules.Goal - 1; d.M[i].Pos = d.Ships[i].Intake + d.Ships[i].Ahead * 4f; d.M[i].Yaw = i == 0 ? 90f : -90f; Load(d, i, Ore.Iron); }
            Run(d, 2f);
            Assert.AreEqual(Rules.Goal, d.Ships[0].Score); Assert.AreEqual(Rules.Goal, d.Ships[1].Score);
            Assert.IsFalse(d.Over);
            Load(d, 1, Ore.Iron);
            Run(d, 2f);
            Assert.AreEqual(1, d.Winner);
        }

        // ------------------------------------------------------------------ sabotage

        [Test]
        public void CutLinesCanBeStolen()
        {
            var d = Apart(14f);
            Load(d, 1, Ore.Gold, Ore.Gold, Ore.Iron);
            d.M[1].Yaw = 90f;
            for (int k = 0; k < 3; k++) { d.Pieces[d.M[1].Line[k]].Pos = d.M[1].Pos + Vector3.left * 2.4f * (k + 1); }
            Vector3 Link() => (Claim.Sim.Dig.Belt(d.M[1]) + d.Pieces[d.M[1].Line[0]].Pos) * 0.5f;
            float took = Until(d, Ev.Cut, () => With(Look(d, 0, d.M[1].Count > 0 ? Link() : d.M[1].Pos), cut: true), () => new Stick { Yaw = 90f }, 2f);
            Assert.Less(took, Rules.LineTime + 0.15f);
            Assert.AreEqual(0, d.M[1].Count);
            Run(d, 4f, () => { int k = Array.FindIndex(d.Pieces, p => p.There && p.On < 0); return k < 0 ? Still(d, 0) : With(Look(d, 0, d.Pieces[k].Pos, 1f), pull: true); }, () => new Stick { Yaw = 90f, Move = new Vector2(0f, 1f) });
            Assert.AreEqual(3, d.M[0].Count);
        }

        [Test]
        public void ASuitGivesOutAndComesBack()
        {
            var d = Apart(14f);
            Load(d, 1, Ore.Iron);
            float took = Until(d, Ev.Dazed, () => With(Look(d, 0, d.M[1].Pos), cut: true), () => new Stick { Yaw = 0f }, 4f);
            Assert.AreEqual(Rules.SuitTime, took, 0.4f);
            Assert.AreEqual(0, d.M[1].Count);
            Until(d, Ev.Woken, null, null, Rules.DazedFor + 0.2f);
            Assert.Greater(d.M[1].Safe, 0f);
            Run(d, 1.5f, () => With(Look(d, 0, d.M[1].Pos), cut: true));
            Assert.IsTrue(d.M[1].Awake, "safe for a moment");
        }

        [Test]
        public void BothKnockEachOtherOutAtOnce()
        {
            var d = Apart(14f);
            for (int n = 0; n < 240; n++)
            {
                d.Step(With(Look(d, 0, d.M[1].Pos), cut: true), With(Look(d, 1, d.M[0].Pos), cut: true));
                Assert.AreEqual(d.M[0].Awake, d.M[1].Awake, "step " + n);
                if (!d.M[0].Awake) return;
            }
            Assert.Fail("Nobody went out");
        }

        [Test]
        public void ATrapInTheOreJamsTheShip()
        {
            var d = Apart(300f);
            d.Ships[1].Score = 20;
            int k = Lay(d, Ore.Gold, Open + new Vector3(0f, 1f, 16f));
            Until(d, Ev.Stick, () => With(Look(d, 0, d.Pieces[k].Pos), toss: d.Tick > 2), null, 2f);
            Assert.AreEqual(Stuck.Piece, d.Charges.First(c => c.State != Stuck.Not).State);
            // The rival finds it
            var m = d.M[1];
            m.Pos = d.Ships[1].Intake + d.Ships[1].Ahead * 4f;
            m.Line[0] = k; m.Count = 1; d.Pieces[k].On = 1; d.Pieces[k].Pos = m.Pos + Vector3.up;
            Until(d, Ev.Booby, null, null, 2f, 1);
            Assert.Greater(d.Ships[1].Jam, 0f);
            Assert.AreEqual(20 - Rules.JamLoss, d.Ships[1].Score);
            for (int n = 0; n < Claim.Sim.Dig.MaxPieces; n++) d.Pieces[n].There = false; // what was blown out
            Load(d, 1, Ore.Iron);
            Run(d, 2f);
            Assert.AreEqual(1, d.M[1].Count, "nothing goes in while it is stuck");
            for (int n = 0; n < Rules.JamFor * 60f; n++) { d.M[1].Pos = d.Ships[1].Intake + d.Ships[1].Ahead * 4f; d.M[1].Vel = Vector3.zero; d.Step(Still(d, 0), Still(d, 1)); }
            Assert.AreEqual(0, d.M[1].Count);
        }

        [Test]
        public void AMineWaitsForTheRival()
        {
            var d = Apart(300f);
            var r = d.Field.Rocks[0];
            d.M[0].Pos = r.Pos + Vector3.up * (r.Size * 1.4f + 12f);
            Until(d, Ev.Stick, () => With(Look(d, 0, r.Pos), toss: d.Tick > 2), null, 2f);
            int c = Array.FindIndex(d.Charges, x => x.State == Stuck.Rock);
            Assert.GreaterOrEqual(c, 0);
            d.M[0].Pos = d.Spot(c) + Vector3.up * 3f; d.M[0].Vel = Vector3.zero;
            Run(d, 2f);
            Assert.AreEqual(Stuck.Rock, d.Charges[c].State, "not for whoever laid it");
            d.M[0].Pos = Open;
            d.M[1].Pos = d.Spot(c) + Vector3.up * 4f;
            Until(d, Ev.Dazed, null, null, 0.5f, 1);
        }

        [Test]
        public void AChargeOnTheirBackGoesOff()
        {
            var d = Apart(15f);
            Load(d, 1, Ore.Gold);
            Until(d, Ev.Stick, () => With(Look(d, 0, d.M[1].Pos), toss: d.Tick > 2), null, 2f);
            Run(d, 0.5f, () => new Stick { Yaw = 180f, Move = new Vector2(0f, 1f), Boost = true });
            Assert.AreEqual(Rules.Fuse - 0.5f, Until(d, Ev.Blast, () => new Stick { Yaw = 180f, Move = new Vector2(0f, 1f) }), 0.1f);
            Assert.IsFalse(d.M[1].Awake);
            Assert.IsTrue(d.M[0].Awake);
            Assert.AreEqual(0, d.M[1].Count);
        }

        [Test]
        public void TwoChargesThenTheyComeBack()
        {
            var d = Apart(300f);
            Func<Stick> toss = () => With(new Stick { Pitch = 80f }, toss: d.Tick % 20 < 10);
            Run(d, 1f, toss);
            Assert.AreEqual(0, d.M[0].Charges);
            Until(d, Ev.Empty, toss, null, 1f);
            Until(d, Ev.Restock, null, null, Rules.ChargeEvery + 1f);
        }

        [Test]
        public void AnOpenHatchLosesOre()
        {
            var d = Apart(300f);
            var ship = d.Ships[1];
            ship.Score = 20;
            d.M[0].Pos = ship.HatchAt - ship.Ahead * 14f;
            Func<Stick> burn = () => With(Look(d, 0, ship.HatchAt), cut: true);
            Until(d, Ev.Alarm, burn, null, 0.2f);
            float took = Until(d, Ev.Spill, burn, null, 4f);
            Assert.AreEqual(Rules.HatchTime, took, 0.2f);
            Assert.AreEqual(20 - Rules.Spill, ship.Score);
            Assert.AreEqual(Rules.Spill, d.Pieces.Where(p => p.There).Sum(p => p.Worth));
            Run(d, 4f, burn);
            Assert.AreEqual(20 - Rules.Spill, ship.Score, "not again so soon");
        }

        [Test]
        public void CrystalsGoOff()
        {
            var d = Apart(15f);
            Load(d, 1, Ore.Crystal, Ore.Iron);
            d.M[1].Yaw = 90f;
            int k = d.M[1].Line[0];
            d.Pieces[k].Pos = d.M[1].Pos + Vector3.left * 2.4f; d.Pieces[d.M[1].Line[1]].Pos = d.M[1].Pos + Vector3.left * 4.8f;
            Until(d, Ev.Crystal, () => With(Look(d, 0, d.Pieces[k].Pos), cut: true), () => new Stick { Yaw = 90f }, 1.5f);
            Assert.AreEqual(0, d.M[1].Count);
            Assert.IsFalse(d.M[1].Awake);

            // And against a rock, if it hits hard
            var e = new Dig(4);
            var r = e.Field.Rocks[0];
            foreach (float speed in new[] { 5f, 25f })
            {
                int c = Lay(e, Ore.Crystal, r.Pos + Vector3.up * r.Size * 1.8f);
                e.Pieces[c].Vel = Vector3.down * speed;
                e.Events.Clear();
                Run(e, 3f);
                Assert.AreEqual(speed > Rules.Shatter, e.Events.Any(x => x.Kind == Ev.Crystal), speed + " m/s");
            }
        }

        [Test]
        public void RammingShakesTheOreOff()
        {
            var d = Apart(24f);
            Load(d, 1, Ore.Gold, Ore.Gold);
            d.M[1].Yaw = 180f;
            Until(d, Ev.Ram, () => With(Look(d, 0, d.M[1].Pos, 1f), boost: true), null, 3f, 1);
            Assert.AreEqual(0, d.M[1].Count);
        }

        [Test]
        public void TheNuggetComesToTheMiddle()
        {
            for (int seed = 0; seed < 8; seed++)
            {
                var d = new Dig(seed);
                d.Tick = (int)((Rules.Seconds - Rules.RushAt) * 60f) - 2;
                d.M[0].Pos = Open + Vector3.right * 30f;
                Until(d, Ev.Rush, null, null, 0.1f);
                Run(d, 12f);
                var p = d.Pieces.First(x => x.There);
                Assert.AreEqual(Ore.Nugget, p.Kind);
                Assert.AreEqual(0f, new Vector2(p.Pos.x, p.Pos.z).magnitude, 6f);
                Assert.Greater(d.Field.Room(p.Pos, d.Time, out _), 0.8f);
                Assert.Less(p.Pos.y, 45f);
            }
        }

        // ------------------------------------------------------------------ all of it

        static Dig Play(int seed, float a, float b, float seconds = Rules.Seconds, Action<Dig> each = null)
        {
            var d = new Dig(seed);
            Brain x = new Brain(a, seed * 7 + 1), y = new Brain(b, seed * 13 + 5);
            while (!d.Over && d.Tick < seconds * 60f) { d.Step(x.Think(d, 0), y.Think(d, 1)); each?.Invoke(d); d.Events.Clear(); }
            return d;
        }

        [Test]
        public void WhatOnlyTheHostCanSayIsWaitedFor()
        {
            // The second player's machine: their charge gets to where they think the other one is
            var d = Apart(15f);
            d.Led = 1;
            Load(d, 0, Ore.Gold);
            Run(d, 1f, null, () => With(Look(d, 1, d.M[0].Pos), toss: d.Tick == 3));
            Assert.IsTrue(d.Charges.Any(c => c.Waits), "it has gone on");
            Assert.IsFalse(d.Events.Any(e => e.Kind == Ev.Stick));
            // Nor does the cutter do more than heat them up, from either side
            d.Events.Clear();
            Run(d, 3f, () => With(Look(d, 0, d.M[1].Pos), cut: true), () => With(Look(d, 1, d.M[0].Pos), cut: true));
            Assert.IsTrue(d.M[0].Awake && d.M[1].Awake);
            Assert.AreEqual(1, d.M[0].Count);
            // The end waits too
            d.Ships[1].Score = Rules.Goal;
            Run(d, 0.1f);
            Assert.IsFalse(d.Over);
            // What goes by the clock doesn't
            d = Apart(300f);
            d.Led = 1;
            Load(d, 1, Ore.Gold);
            d.Charges[0] = new Charge { State = Stuck.Miner, Who = 0, On = 1, Pos = Vector3.up, Left = 0.5f };
            Until(d, Ev.Dazed, null, null, 0.6f, 1);
            Assert.AreEqual(0, d.M[1].Count);
        }

        [Test]
        public void NothingGoesMissing()
        {
            for (int seed = 0; seed < 6; seed++)
                Play(seed, 1f, 0.6f, Rules.Seconds, d =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        Assert.IsFalse(float.IsNaN(d.M[i].Pos.x + d.M[i].Vel.x));
                        Assert.Less(d.M[i].Pos.magnitude, Rules.Edge + 25f);
                        Assert.GreaterOrEqual(d.Ships[i].Score, 0);
                        for (int k = 0; k < d.M[i].Count; k++) { var p = d.Pieces[d.M[i].Line[k]]; Assert.IsTrue(p.There); Assert.AreEqual(i, p.On); }
                    }
                    for (int k = 0; k < d.Pieces.Length; k++)
                    {
                        var p = d.Pieces[k];
                        if (p.There && p.On >= 0) Assert.IsTrue(d.M[p.On].Line.Take(d.M[p.On].Count).Contains(k), "piece " + k + " thinks it is on a line");
                    }
                });
        }

        [Test]
        public void BotsGetTheirWorkDone()
        {
            for (int seed = 0; seed < 6; seed++)
            {
                var d = Play(seed + 40, 0f, 0f);
                Assert.Greater(d.Ships[0].Score + d.Ships[1].Score, 40, "seed " + seed);
            }
        }

        [Test]
        public void BetterBotsWin()
        {
            int hard = 0, easy = 0;
            for (int seed = 0; seed < 12; seed++)
            {
                bool swap = seed % 2 == 1;
                var d = Play(seed + 60, swap ? 0f : 1f, swap ? 1f : 0f);
                int a = d.Ships[swap ? 1 : 0].Score, b = d.Ships[swap ? 0 : 1].Score;
                if (a > b) hard++; else if (b > a) easy++;
            }
            Assert.Greater(hard, easy + 5);
        }
    }
}
