using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Standing.Sim;
using UnityEngine;
using Event = Standing.Sim.Event;

namespace Standing.Tests
{
    /// <summary>The rules of Last Two Standing. How to run these: README, "Tests".</summary>
    public class StandingTests
    {
        static Kit With(int main, int side, GadgetId a, GadgetId b) => new Kit { Main = main, Side = side, A = (int)a, B = (int)b };

        /// <summary>They have chosen these, and may go.</summary>
        static Duel Fight(Kit a, Kit b, int seed = 1)
        {
            var g = new Duel(seed);
            while (g.Phase == Phase.Kit) g.Step(new Stick { Choosing = true, Kit = a, Ready = true }, new Stick { Choosing = true, Kit = b, Ready = true });
            while (g.Phase == Phase.Count) g.Step(Stick.Idle(g.P[0]), Stick.Idle(g.P[1]));
            Assert.AreEqual(Phase.Live, g.Phase);
            g.Events.Clear();
            return g;
        }

        static Duel Fight(params GadgetId[] first) => Fight(With(0, 0, first.Length > 0 ? first[0] : GadgetId.Frag, first.Length > 1 ? first[1] : GadgetId.Medkit), Kit.First);

        static void Put(Soldier p, float x, float z, float y = 0f, float yaw = 0f) { p.At = new Vector3(x, y, z); p.Speed = default; p.Ground = true; p.Yaw = yaw; p.WallAgo = 9f; p.Act = Act.None; }

        /// <summary>So that the middle of the screen is on that spot.</summary>
        static Stick At(Soldier p, Vector3 spot)
        {
            float yaw = p.Yaw, pitch = p.Pitch;
            for (int i = 0; i < 6; i++) { var d = spot - p.Shoulder; p.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; p.Pitch = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; }
            var s = new Stick { Yaw = p.Yaw, Pitch = p.Pitch };
            p.Yaw = yaw; p.Pitch = pitch;
            return s;
        }

        static void Run(Duel g, float seconds, Func<Stick> a = null, Func<Stick> b = null)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Rules.Frame); i++) g.Step(a != null ? a() : Stick.Idle(g.P[0]), b != null ? b() : Stick.Idle(g.P[1]));
        }

        static int Count(Duel g, Ev kind, int who) => g.Events.Count(e => e.Kind == kind && e.Who == who);

        /// <summary>A place without anything for a good way ahead (z).</summary>
        const float X = 7.4f, Z = -12f;

        // ---------------------------------------------------------------- the street and the kits

        [Test]
        public void TheStreetIsFairAndEveryFloorCanBeReached()
        {
            foreach (var s in Street.Solids) Assert.IsTrue(Street.Solids.Any(o => Mathf.Abs(o.Min.x + s.Max.x) < 0.01f && Mathf.Abs(o.Min.z + s.Max.z) < 0.01f && Mathf.Abs(o.Max.x + s.Min.x) < 0.01f && Mathf.Abs(o.Max.z + s.Min.z) < 0.01f && o.Max.y == s.Max.y) || s.Min.x < 0f && s.Max.x > 0f, "nothing opposite of " + s.Min);
            for (int i = 0; i < 2; i++) foreach (var v in Street.Spawns[i]) Assert.Less(Street.Inside(v.x, 0.01f, v.y, 1.8f), 0f);
            var path = new List<Paths.Step>();
            int up = 0;
            foreach (var at in Paths.One.All)
            {
                if (at.y < 2.9f) continue;
                up++;
                Assert.IsTrue(Paths.One.Find(new Vector3(-2f, 0f, -27f), at, default, path), "no way up to " + at);
            }
            Assert.Greater(up, 60);
        }

        [Test]
        public void KitsAreChosenFirst()
        {
            var g = new Duel(1);
            Kit a = With(2, 1, GadgetId.Medkit, GadgetId.Hook), b = With(1, 2, GadgetId.Medkit, GadgetId.Medkit);
            for (int i = 0; i < 60; i++) g.Step(new Stick { Choosing = true, Kit = a, Ready = true }, new Stick { Choosing = true, Kit = b });
            Assert.AreEqual(Phase.Kit, g.Phase, "only one of them is ready");
            g.Step(new Stick { Choosing = true, Kit = a, Ready = true }, new Stick { Choosing = true, Kit = b, Ready = true });
            Assert.AreEqual(Phase.Count, g.Phase);
            Assert.AreEqual(GunId.Sniper, g.P[0].InSlot(0)); Assert.AreEqual(GunId.Shotgun, g.P[0].InSlot(1));
            Assert.AreEqual(GadgetId.Medkit, g.P[0].Pouch[0].Id); Assert.AreEqual(2, g.P[0].Pouch[0].Left);
            Assert.AreNotEqual(g.P[1].Pouch[0].Kind, g.P[1].Pouch[1].Kind, "two of the same");
            var next = new Duel(2);
            next.Again(g);
            Assert.AreEqual(GunId.Sniper, next.P[0].InSlot(0));
            for (int i = 0; i < 60 * (Rules.KitNext + 1f); i++) next.Step(default, default);
            Assert.AreEqual(Phase.Count, next.Phase, "it doesn't wait for ever");
            for (int n = 0; n < 1024; n++) { var k = Kit.Of(n); Assert.AreEqual(k.Number, Kit.Of(k.Number).Number); Assert.AreNotEqual(k.A, k.B); }
        }

        [Test]
        public void TheIntroTakesNothingFromTheKit()
        {
            var g = new Duel(1);
            Assert.AreEqual(0f, g.Filmed, 1e-4f);
            var slow = new Stick { Choosing = true, Kit = Kit.First };
            var done = new Stick { Choosing = true, Kit = Kit.First, Ready = true };
            for (int i = 0; i < 60 * Rules.Film; i++) g.Step(done, slow); // one has skipped it, the other one watches
            Assert.AreEqual(Phase.Kit, g.Phase, "nobody is torn out of it");
            Assert.AreEqual(Rules.Film, g.Filmed, 0.02f); Assert.AreEqual(Rules.KitFirst, g.Left, 0.02f);
            g.Step(done, done);
            Assert.AreEqual(Phase.Count, g.Phase); Assert.AreEqual(Rules.Film, g.Filmed, "it is over");

            var both = new Duel(1);
            both.Step(done, done);
            Assert.AreEqual(Phase.Count, both.Phase, "both have skipped it");
            var next = new Duel(2);
            next.Again(g);
            Assert.Greater(next.Filmed, Rules.Film, "only before the first round");
        }

        [Test]
        public void WhatIsPressedSurvivesTheLine()
        {
            var dice = new System.Random(3);
            for (int i = 0; i < 500; i++)
            {
                float turn = dice.Next(32) / 32f * 2f * Mathf.PI;
                var s = new Stick { Move = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)), Yaw = (float)dice.NextDouble() * 360f - 180f, Pitch = (float)dice.NextDouble() * 160f - 80f, Fire = dice.Next(2) == 0, Sprint = dice.Next(2) == 0, B = dice.Next(2) == 0, Slot = dice.Next(4), Sure = dice.Next(3) };
                var t = Stick.Unpack(s.Pack());
                Assert.Less((t.Move - s.Move).magnitude, 0.001f); Assert.Less(Mathf.Abs(Mathf.DeltaAngle(t.Yaw, s.Yaw)), 0.006f); Assert.Less(Mathf.Abs(t.Pitch - s.Pitch), 0.011f);
                Assert.AreEqual((s.Fire, s.Sprint, s.B, s.Slot, s.Sure, false), (t.Fire, t.Sprint, t.B, t.Slot, t.Sure, t.Choosing));
            }
            var k = Stick.Unpack(new Stick { Choosing = true, Ready = true, Kit = With(2, 1, GadgetId.Medkit, GadgetId.Flash) }.Pack());
            Assert.IsTrue(k.Choosing && k.Ready && k.Kit.Number == With(2, 1, GadgetId.Medkit, GadgetId.Flash).Number);
        }

        // ---------------------------------------------------------------- the more they are hurt, the slower

        static float Fast(float hp, bool sprint)
        {
            var g = Fight();
            Put(g.P[0], X, Z); g.P[0].Hp = hp;
            Run(g, 0.8f, () => new Stick { Move = Vector2.up, Sprint = sprint });
            Assert.AreEqual(Act.None, g.P[0].Act);
            return g.P[0].Flat.magnitude;
        }

        [Test]
        public void EveryHitCostsSpeed()
        {
            foreach (bool sprint in new[] { false, true })
            {
                float full = Fast(100f, sprint), was = full;
                Assert.AreEqual(sprint ? Rules.Sprint : Rules.Run, full, 0.05f);
                for (float hp = 90f; hp > 0f; hp -= 10f)
                {
                    float now = Fast(hp, sprint);
                    Assert.Less(now, was - 0.05f, "no slower with " + hp);
                    Assert.AreEqual(full * Mathf.Lerp(Rules.Slowest, 1f, hp / 100f), now, 0.05f);
                    was = now;
                }
            }
        }

        [Test]
        public void TheWoundedSlideAndDiveLessFar()
        {
            float Far(float hp, bool dive)
            {
                var g = Fight();
                Put(g.P[0], X, Z); g.P[0].Hp = hp;
                Run(g, 0.7f, () => new Stick { Move = Vector2.up, Sprint = true });
                float from = g.P[0].At.z;
                Run(g, 0.6f, () => new Stick { Move = Vector2.up, Dive = dive, Crouch = !dive });
                Assert.AreEqual(1, Count(g, dive ? Ev.Dive : Ev.Slide, 0), "with " + hp);
                return g.P[0].At.z - from;
            }
            foreach (bool dive in new[] { false, true }) Assert.Less(Far(5f, dive), Far(100f, dive) * 0.85f);
        }

        [Test]
        public void TheWoundedStillGetEverywhere()
        {
            var g = Fight();
            Put(g.P[0], X, Z); g.P[0].Hp = 1f;
            Run(g, 0.3f, () => new Stick { Jump = true });
            Assert.Greater(g.P[0].At.y, 1f, "jumping is as high as ever");
        }

        // ---------------------------------------------------------------- the medkit

        static Duel Wounded(float hp)
        {
            var g = Fight(GadgetId.Medkit, GadgetId.Smoke);
            Put(g.P[0], X, Z); g.P[0].Hp = hp;
            return g;
        }

        [Test]
        public void AMedkitTakesAWhile()
        {
            var g = Wounded(30f);
            Run(g, Rules.HealFor - 0.1f, () => new Stick { A = true });
            Assert.AreEqual(30f, g.P[0].Hp); Assert.AreEqual(1, g.P[0].Healing);
            Run(g, 0.2f, () => new Stick { A = true });
            Assert.AreEqual(30f + Rules.Heal, g.P[0].Hp); Assert.AreEqual(1, g.P[0].Pouch[0].Left); Assert.AreEqual(1, Count(g, Ev.Healed, 0));
            Run(g, Rules.HealFor + 0.5f, () => new Stick { A = true });
            Assert.AreEqual(1, g.P[0].Pouch[0].Left, "one press is one medkit");
            Run(g, 0.1f); Run(g, Rules.HealFor + 0.5f, () => new Stick { A = true });
            Assert.AreEqual(100f, g.P[0].Hp, "never more than all of it"); Assert.AreEqual(0, g.P[0].Pouch[0].Left);
            g.P[0].Hp = 20f;
            Run(g, 0.1f); Run(g, Rules.HealFor + 0.5f, () => new Stick { A = true });
            Assert.AreEqual(20f, g.P[0].Hp, "there were only two");
        }

        [Test]
        public void NobodyBandagesWhatIsWhole()
        {
            var g = Wounded(100f);
            Run(g, 1f, () => new Stick { A = true });
            Assert.AreEqual(0, g.P[0].Healing); Assert.AreEqual(2, g.P[0].Pouch[0].Left); Assert.AreEqual(1, Count(g, Ev.Healthy, 0));
        }

        [Test]
        public void AHitOrLettingGoStopsIt()
        {
            var g = Wounded(60f);
            Put(g.P[1], X, Z + 8f, 0f, 180f);
            Run(g, 1.5f, () => new Stick { A = true });
            var aim = At(g.P[1], g.P[0].Chest);
            aim.Fire = true;
            Run(g, 0.1f, () => new Stick { A = true }, () => aim);
            Assert.Less(g.P[0].Hp, 60f); Assert.AreEqual(0, g.P[0].Healing); Assert.AreEqual(1, g.Events.Count(e => e.Kind == Ev.Stopped && e.N == 1));
            float hp = g.P[0].Hp;
            Put(g.P[1], X, 25f);
            Run(g, Rules.HealFor, () => new Stick { A = true });
            Assert.AreEqual(hp, g.P[0].Hp, "it has to be pressed again");
            Run(g, 0.4f); Run(g, 2f, () => new Stick { A = true }); Run(g, 0.4f); Run(g, 2f, () => new Stick { A = true });
            Assert.AreEqual(hp, g.P[0].Hp, "it starts over"); Assert.AreEqual(2, g.P[0].Pouch[0].Left);
        }

        [Test]
        public void HandsAreFullMeanwhile()
        {
            var g = Wounded(50f);
            Run(g, 1f, () => new Stick { A = true, Fire = true, Move = Vector2.up, Sprint = true, Aim = true });
            Assert.AreEqual(0, Count(g, Ev.Shot, 0));
            Assert.Less(g.P[0].Flat.magnitude, Rules.Healing + 0.01f);
            Assert.AreEqual(1, g.P[0].Healing);
            Run(g, 0.1f, () => new Stick { A = true, Jump = true });
            Assert.AreEqual(0, g.P[0].Healing, "a jump stops it");
        }

        [Test]
        public void HealingGivesTheSpeedBack()
        {
            var g = Wounded(30f);
            float slow = g.P[0].Fit;
            Run(g, Rules.HealFor + 0.1f, () => new Stick { A = true });
            Assert.AreEqual(slow + (1f - Rules.Slowest) * Rules.Heal / Rules.Hp, g.P[0].Fit, 1e-4f);
        }

        // ---------------------------------------------------------------- guns, fists and gadgets

        [Test]
        public void AimedShotsGoWhereTheScreenSays()
        {
            for (int main = 0; main < 3; main++)
                foreach (float far in new[] { 4f, 10f, 17f })
                {
                    var g = Fight(With(main, 0, GadgetId.Frag, GadgetId.Smoke), Kit.First);
                    Put(g.P[0], X, Z - 6f); Put(g.P[1], X, Z - 6f + far, 0f, 180f);
                    Run(g, 0.4f, () => { var s = At(g.P[0], g.P[1].Chest); s.Aim = true; return s; });
                    Run(g, 0.05f, () => { var s = At(g.P[0], g.P[1].Chest); s.Aim = s.Fire = true; return s; });
                    Assert.Less(g.P[1].Hp, 100f, Rules.Guns[main].Name + " at " + far);
                }
        }

        [Test]
        public void ASniperNeedsTheHead()
        {
            foreach (bool head in new[] { false, true })
            {
                var g = Fight(With(2, 0, GadgetId.Frag, GadgetId.Smoke), Kit.First);
                Put(g.P[0], X, Z - 6f); Put(g.P[1], X, Z + 10f, 0f, 180f);
                Stick S(bool fire) { var s = At(g.P[0], head ? g.P[1].At + Vector3.up * 1.63f : g.P[1].Chest); s.Aim = true; s.Fire = fire; return s; }
                Run(g, 0.4f, () => S(false)); Run(g, 0.05f, () => S(true));
                Assert.AreEqual(head, g.P[1].Dead);
                Assert.AreEqual(head ? Phase.Over : Phase.Live, g.Phase);
                if (head) Assert.AreEqual(0, g.Winner); else Assert.AreEqual(20f, g.P[1].Hp, 0.01f);
            }
        }

        [Test]
        public void WallsStopBullets()
        {
            var g = Fight();
            Put(g.P[0], -6.85f, -9f); Put(g.P[1], -6.85f, 1.5f, 0f, 180f); // a container and a crate between them
            Assert.IsFalse(g.Sees(g.P[0], g.P[1]));
            Run(g, 1f, () => { var s = At(g.P[0], g.P[1].Chest); s.Fire = s.Aim = true; return s; });
            Assert.AreEqual(100f, g.P[1].Hp);
        }

        [Test]
        public void ThreePunchesInARow()
        {
            var g = Fight();
            Put(g.P[0], X, Z); Put(g.P[1], X, Z + 1.3f, 0f, 180f);
            Run(g, 0.4f, () => new Stick { Slot = 3 });
            Run(g, 1.2f, () => new Stick { Fire = true });
            Assert.AreEqual(3, Count(g, Ev.Punch, 0));
            Assert.AreEqual(100f - 21f - 21f - 36f, g.P[1].Hp, 0.01f);
        }

        [Test]
        public void TheShieldStopsBulletsInFrontOnly()
        {
            foreach (float yaw in new[] { 180f, 0f })
            {
                var g = Fight(Kit.First, With(0, 0, GadgetId.Shield, GadgetId.Frag));
                Put(g.P[0], X, Z); Put(g.P[1], X, Z + 6f, 0f, yaw);
                Run(g, 0.1f, null, () => new Stick { Yaw = yaw, A = true });
                Assert.IsTrue(g.P[1].Shield);
                Run(g, 0.5f, () => { var s = At(g.P[0], g.P[1].Chest); s.Fire = s.Aim = true; return s; }, () => new Stick { Yaw = yaw });
                if (yaw > 0f) { Assert.AreEqual(100f, g.P[1].Hp); Assert.Less(g.P[1].Pouch[0].Hp, Rules.ShieldHp); }
                else Assert.Less(g.P[1].Hp, 60f);
            }
        }

        [Test]
        public void EveryGadgetDoesSomething()
        {
            Duel g;
            void Throw(GadgetId id) { g = Fight(id, GadgetId.Medkit); Put(g.P[0], X, Z - 4f); Put(g.P[1], X, Z + 9f, 0f, 180f); Run(g, 0.2f, () => new Stick { A = true }); Run(g, 2.2f, () => new Stick()); Assert.AreEqual(1, g.P[0].Pouch[0].Left, id.ToString()); }
            g = null;
            Throw(GadgetId.Frag); Assert.AreEqual(1, Count(g, Ev.Frag, 0)); Assert.Less(g.P[1].Hp, 100f);
            Throw(GadgetId.Flash); Assert.AreEqual(1, Count(g, Ev.Dazed, 1));
            Throw(GadgetId.Smoke); Assert.AreEqual(1, g.Smokes.Count); Assert.IsFalse(g.Sees(g.P[0], g.P[1]));
            g = Fight(GadgetId.Decoy); Put(g.P[0], X, Z);
            Run(g, 0.1f, () => new Stick { A = true }); Assert.AreEqual(1, g.Decoys.Count);
            Run(g, Rules.DecoyFor + 0.2f); Assert.AreEqual(0, g.Decoys.Count); Assert.AreEqual(1, Count(g, Ev.Pop, 0));
            // Up to the roof of the shop
            g = Fight(GadgetId.Hook); Put(g.P[0], 5.5f, -4f);
            var wall = new Vector3(11f, 3.8f, -12f);
            Run(g, 0.1f, () => { var s = At(g.P[0], wall); s.A = true; return s; });
            Assert.AreEqual(Act.Hook, g.P[0].Act);
            Run(g, 1.6f, () => { var s = At(g.P[0], wall); s.Move = Vector2.up; return s; });
            Assert.Greater(g.P[0].At.y, 2.9f, "not up on the roof but at " + g.P[0].At);
        }

        [Test]
        public void BoltsCanBePickedUpAgain()
        {
            var g = Fight(With(0, 2, GadgetId.Frag, GadgetId.Smoke), Kit.First);
            Put(g.P[0], X, Z);
            Run(g, 0.4f, () => new Stick { Slot = 2, Pitch = -40f });
            Run(g, 0.1f, () => new Stick { Pitch = -40f, Fire = true });
            Run(g, 1.5f, () => new Stick());
            Assert.AreEqual(3, g.P[0].Spare[1]); Assert.IsTrue(g.Bolts[0].Stuck);
            Run(g, 1f, () => new Stick { Move = Vector2.up });
            Assert.AreEqual(4, g.P[0].Spare[1]); Assert.AreEqual(0, g.Bolts.Count);
        }

        [Test]
        public void WhenTheTimeIsUpHealthCounts()
        {
            var g = Fight();
            g.P[1].Hp = 80f; g.Time = Rules.Seconds - 0.1f;
            Run(g, 0.2f);
            Assert.AreEqual(Phase.Over, g.Phase); Assert.AreEqual(0, g.Winner);
            g = Fight();
            g.Time = Rules.Seconds - 0.1f;
            Run(g, 1f);
            Assert.IsTrue(g.Last); Assert.AreEqual(Phase.Live, g.Phase);
            g.P[0].Hp = 99f;
            Run(g, 0.1f);
            Assert.AreEqual(1, g.Winner, "the next hit wins");
        }

        /// <summary>The joiner sees the other one a little elsewhere. What they hit there counts, but not through a wall or far off.</summary>
        [Test]
        public void WhatTheJoinerHitsOnTheirScreenCounts()
        {
            int Harm(float off, int sure, float x = X, float z = Z)
            {
                var g = Fight(); g.Trust = true;
                Put(g.P[0], x, z); Put(g.P[1], x, z + 10f, 0f, 180f);
                Run(g, 0.4f, null, () => { var s = At(g.P[1], g.P[0].Chest + Vector3.right * off); s.Aim = true; return s; });
                g.Step(Stick.Idle(g.P[0]), new Stick { Yaw = At(g.P[1], g.P[0].Chest + Vector3.right * off).Yaw, Pitch = At(g.P[1], g.P[0].Chest).Pitch, Aim = true, Fire = true, Sure = sure });
                return Mathf.RoundToInt(100f - g.P[0].Hp);
            }
            Assert.AreEqual(16, Harm(0f, 1)); Assert.AreEqual(0, Harm(0f, 0), "on their screen it was a miss");
            Assert.AreEqual(16, Harm(0.9f, 1)); Assert.AreEqual(0, Harm(0.9f, 0)); Assert.AreEqual(27, Harm(0.6f, 2));
            Assert.AreEqual(0, Harm(4f, 1), "that far off can't be");
        }

        // ---------------------------------------------------------------- anything goes

        static void NotInside(Soldier p, string when)
        {
            Assert.LessOrEqual(Mathf.Abs(p.At.x), Street.HalfWide, when); Assert.LessOrEqual(Mathf.Abs(p.At.z), Street.HalfLong, when); Assert.Greater(p.At.y, -0.01f, when);
            if (p.Act != Act.Vault && p.Act != Act.Mantle) Assert.Less(Street.Inside(p.At.x, p.At.y + 0.02f, p.At.z, 0.6f, 0.3f), 0f, $"inside something at {p.At}, {when}");
        }

        [Test]
        public void NobodyGetsStuckOrOut([Values(1, 2, 3)] int seed)
        {
            var dice = new System.Random(seed);
            var g = Fight(With(0, 0, GadgetId.Hook, GadgetId.Medkit), With(1, 1, GadgetId.Hook, GadgetId.Decoy));
            var s = new Stick[2];
            var far = new HashSet<int>();
            for (int i = 0; i < 60 * 400; i++)
            {
                if (i % 30 == 0) for (int k = 0; k < 2; k++) s[k] = new Stick { Move = new Vector2((float)dice.NextDouble() - 0.5f, 1f), Yaw = (float)dice.NextDouble() * 360f, Pitch = dice.Next(40), Sprint = dice.Next(3) > 0, Jump = dice.Next(2) == 0, Crouch = dice.Next(4) == 0, Dive = dice.Next(6) == 0, A = dice.Next(4) == 0 };
                foreach (var p in g.P) { p.Hp = 60f; p.Pouch[0].Left = 2; }
                g.Time = 1f;
                var was = g.P.Select(p => $"{p.At.x:0.000} {p.At.y:0.000} {p.At.z:0.000} {p.Act} {p.Tall:0.00} {p.Speed}").ToArray();
                g.Step(s[0], s[1]);
                foreach (var p in g.P) NotInside(p, $"{p.Act}, step {i}, before that {was[p.Who]}");
                far.Add(Mathf.FloorToInt(g.P[0].At.x / 6f) * 100 + Mathf.FloorToInt(g.P[0].At.z / 6f));
            }
            Assert.Greater(far.Count, 25);
        }

        /// <summary>Nobody gets through a floor, neither from below nor by going over its edge and ending up under it. From everywhere, by climbing and with the hook.</summary>
        [Test]
        public void NobodyGoesThroughAFloor([Values(1, 2, 3, 4)] int seed)
        {
            var floors = Street.Solids.Where(s => s.Min.y > 2.5f && s.Max.y - s.Min.y < 0.3f && s.Max.x - s.Min.x > 1f && s.Max.z - s.Min.z > 1f).ToArray();
            Assert.AreEqual(10, floors.Length);
            var dice = new System.Random(seed);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            var g = Fight(GadgetId.Hook);
            var p = g.P[0];
            int climbed = 0, hooked = 0;
            for (int n = 0; n < 4000; n++)
            {
                var at = new Vector3(R(-23f, 23f), 0f, R(-29f, 29f));
                if (Street.Inside(at.x, 0.01f, at.z, 1.8f) >= 0f) continue;
                Put(p, at.x, at.z); p.Tall = Rules.Tall; p.Climb = Rules.Climb; p.Held = default; p.Pouch[0] = new Pouch { Kind = (int)GadgetId.Hook, Left = 2 };
                bool hook = dice.Next(2) == 0;
                int again = dice.Next(8, 40);
                float pitch = hook ? R(-5f, 70f) : 0f, yaw = R(0f, 360f);
                string told = $"from {at}, yaw {yaw}, pitch {pitch}";
                for (int i = 0; i < 90; i++)
                {
                    var was = p.At; var act = p.Act;
                    g.Time = 1f;
                    g.Step(new Stick { Move = Vector2.up, Yaw = yaw, Pitch = pitch, Sprint = n % 2 == 0, A = hook && i == 2, Jump = (!hook || i > 50) && i % again > 1 }, Stick.Idle(g.P[1]));
                    if (p.Act != act) { told += $", {p.Act} at {p.At}"; if (p.Act == Act.Mantle) climbed++; else if (p.Act == Act.Hook) hooked++; }
                    foreach (var f in floors)
                    {
                        bool In(Vector3 v) => v.x > f.Min.x + 0.05f && v.x < f.Max.x - 0.05f && v.z > f.Min.z + 0.05f && v.z < f.Max.z - 0.05f;
                        if (In(p.At) && In(was)) Assert.IsFalse(was.y < f.Min.y && p.At.y >= f.Min.y || was.y > f.Max.y - 0.01f && p.At.y < f.Min.y, "through a floor: " + told);
                        if (p.Act != act && (p.Act == Act.Vault || p.Act == Act.Mantle) && In(p.To)) Assert.IsFalse(p.Top > f.Max.y - 0.3f && p.To.y < f.Min.y, "put under a floor: " + told);
                    }
                }
                g.Events.Clear();
            }
            Assert.Greater(climbed, 200); Assert.Greater(hooked, 400);
        }

        sealed class Tally { public int Medkits, Healed, Stopped, Still; public float Time; public readonly Dictionary<Ev, int> Did = new Dictionary<Ev, int>(); }

        static Duel Play(float red, float blue, int seed, Tally t)
        {
            var g = new Duel(seed);
            Brain a = new Brain(red, seed * 2 + 1), b = new Brain(blue, seed * 2 + 2);
            var was = new Vector3[2];
            for (int i = 0; g.Phase != Phase.Over; i++)
            {
                Assert.Less(i, 60 * 260, "it never ends");
                g.Step(a.Think(g, 0), b.Think(g, 1));
                foreach (var p in g.P) if (!p.Dead) NotInside(p, $"{p.Act}, seed {seed}, step {i}");
                if (g.Phase != Phase.Live || i % 900 != 0) continue;
                for (int k = 0; k < 2; k++) { if ((g.P[k].At - was[k]).magnitude < 0.3f) t.Still++; was[k] = g.P[k].At; }
            }
            foreach (var e in g.Events) t.Did[e.Kind] = t.Did.TryGetValue(e.Kind, out int n) ? n + 1 : 1;
            t.Time += g.Time;
            return g;
        }

        [Test]
        public void ItIsFairAndWorthPlaying()
        {
            const int Games = 60;
            var t = new Tally();
            var times = new List<float>();
            int red = 0, draws = 0, better = 0;
            for (int n = 0; n < Games; n++)
            {
                var g = Play(0.5f, 0.5f, n, t);
                if (g.Winner == 0) red++; else if (g.Winner < 0) draws++;
                times.Add(g.Time);
            }
            int Did(Ev e) => t.Did.TryGetValue(e, out int n) ? n : 0;
            var hard = new Tally();
            for (int n = 0; n < 24; n++) if (Play(n % 2, 1 - n % 2, 100 + n, hard).Winner == (n % 2 == 1 ? 0 : 1)) better++;
            times.Sort();
            TestContext.WriteLine($"red wins {red} of {Games}, {draws} draws; rounds of {times[0]:0} to {times[Games - 1]:0} s, half under {times[Games / 2]:0}; {Did(Ev.Bandage)} medkits taken out, {Did(Ev.Healed)} finished; hard beats easy {better} of 24; stood still {t.Still} times");
            TestContext.WriteLine(string.Join(", ", t.Did.OrderBy(e => e.Key).Select(e => e.Key + " " + e.Value)));
            Assert.That(red + draws * 0.5f, Is.InRange(Games * 0.3f, Games * 0.7f));
            Assert.LessOrEqual(draws, 4);
            Assert.That(times[Games / 2], Is.InRange(8f, 60f));
            Assert.Greater(Did(Ev.Healed), Games / 12);
            Assert.GreaterOrEqual(better, 18);
        }
    }
}
