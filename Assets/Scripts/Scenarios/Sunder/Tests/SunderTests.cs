using System;
using System.Linq;
using NUnit.Framework;
using Sunder.Sim;
using UnityEngine;

namespace Sunder.Tests
{
    public class SunderTests
    {
        /// <summary>A fight with both standing still in the open, `gap` metres apart.</summary>
        static Duel Apart(float gap, float energy = Rules.Full)
        {
            var d = new Duel();
            for (int i = 0; i < 2; i++) { d.P[i].Pos = new Vector3((i * 2 - 1) * gap / 2f, 12f, 0f); d.P[i].Energy = energy; }
            d.Step(0, 0);
            return d;
        }

        /// <summary>Steps with these buttons held until it has happened, and says after how many frames; or fails.</summary>
        static int Until(Duel d, Ev kind, int a = 0, int b = 0, int most = 400)
        {
            for (int n = 1; n <= most; n++)
            {
                d.Events.Clear();
                d.Step(a, b);
                if (d.Events.Any(e => e.Kind == kind)) return n;
            }
            Assert.Fail(kind + " never happened");
            return 0;
        }

        static void Run(Duel d, int frames, int a = 0, int b = 0) { for (int n = 0; n < frames; n++) d.Step(a, b); }

        // ------------------------------------------------------------------ fists

        [Test]
        public void AStrikeHitsAndACombosFifthBlowSendsThemFlying()
        {
            var d = Apart(2f);
            for (int n = 0; n < 200 && d.P[1].St != St.Flung; n++) d.Step(n % 4 < 2 ? Btn.Strike : 0, 0);
            Assert.AreEqual(St.Flung, d.P[1].St);
            Assert.Less(d.P[1].Hp, Rules.Health - 60f);
            Assert.AreEqual(Rules.Health, d.P[0].Hp);
        }

        [Test]
        public void ASmashCanBeChased()
        {
            var d = Apart(2f);
            Until(d, Ev.BigHit, Btn.Smash);
            float before = d.P[1].Hp;
            Run(d, 12);
            Until(d, Ev.Vanish, Btn.Dash, 0, 12);
            Until(d, Ev.BigHit);
            Assert.Less(d.P[1].Hp, before);
        }

        [Test]
        public void AChaseCanBeSlippedAwayFrom()
        {
            var d = Apart(2f);
            Until(d, Ev.BigHit, Btn.Smash);
            Run(d, 12);
            Until(d, Ev.Vanish, Btn.Dash, 0, 12);
            Until(d, Ev.Appear);
            float before = d.P[1].Hp;
            Until(d, Ev.Counter, 0, Btn.Guard, 4);
            Run(d, 30);
            Assert.AreEqual(before, d.P[1].Hp, "the chase must miss");
            Assert.Less(d.P[0].Hp, Rules.Health, "and the one who slipped away hits instead");
        }

        [Test]
        public void AGuardRaisedJustInTimeParries()
        {
            var d = Apart(2f);
            d.Step(Btn.Strike, 0); d.Step(0, 0);
            Until(d, Ev.Parry, 0, Btn.Guard, 8);
            Assert.AreEqual(St.Stagger, d.P[0].St);
            Assert.AreEqual(Rules.Health, d.P[1].Hp);
        }

        [Test]
        public void OnlyAFullSmashBreaksAGuard()
        {
            var d = Apart(2f);
            Run(d, 20, 0, Btn.Guard);
            Until(d, Ev.Block, Btn.Strike, Btn.Guard, 20);
            d = Apart(2f);
            Run(d, 20, 0, Btn.Guard);
            Until(d, Ev.Break, Btn.Smash, Btn.Guard, 80);
            Assert.AreEqual(St.Stagger, d.P[1].St);
        }

        // ------------------------------------------------------------------ the buttons

        [Test]
        public void ADashPressedWhileTheBlowHoldsEverythingStillIsNotLost([NUnit.Framework.Range(1, 12)] int after)
        {
            var d = Apart(2f);
            Until(d, Ev.BigHit, Btn.Smash, 0, 80);
            Assert.Greater(d.Stop, 8, "a full smash holds them for a while");
            Run(d, after - 1);
            Until(d, Ev.Vanish, Btn.Dash, 0, 15);
        }

        [Test]
        public void AStickPushedHalfWayFliesHalfAsFast()
        {
            float Speed(Vector2 stick, int held)
            {
                var d = Apart(30f);
                d.P[0].Stick = stick;
                Run(d, 60, held);
                return d.P[0].Vel.magnitude;
            }
            float full = Speed(Vector2.zero, Btn.U);
            Assert.AreEqual(full, Speed(new Vector2(0f, 1f), Btn.U), 0.01f, "all the way is the same as the button");
            Assert.AreEqual(full / 2f, Speed(new Vector2(0f, 0.5f), 0), 0.1f);
        }

        [Test]
        public void GoingRoundThemDoesNotDriftFarOff()
        {
            var d = Apart(6f);
            Run(d, 120, Btn.R);
            Assert.Less(d.Gap, 8f);
        }

        [Test]
        public void ADashPullsUpInFrontOfThem()
        {
            var d = Apart(20f);
            var before = d.P[1].Pos;
            Run(d, 90, Btn.U | Btn.Dash);
            Assert.Less(d.Gap, Rules.Reach);
            Assert.Less((d.P[1].Pos - before).magnitude, 0.05f, "without running into them");
        }

        [Test]
        public void ADashStillHeldGoesOnAfterABlow()
        {
            var d = Apart(20f);
            Run(d, 5, Btn.U | Btn.Dash | Btn.Guard);
            Assert.AreEqual(St.Guard, d.P[0].St);
            Run(d, 3, Btn.U | Btn.Dash);
            Assert.AreEqual(St.Dash, d.P[0].St);
        }

        // ------------------------------------------------------------------ blasts

        [Test]
        public void ATapIsABoltAndHoldingIsABeam()
        {
            var d = Apart(20f);
            Run(d, 4, Btn.Blast);
            Until(d, Ev.Bolt, 0, 0, 3);
            Until(d, Ev.BoltHit);
            d = Apart(20f);
            Run(d, 40, Btn.Blast);
            Until(d, Ev.BeamStart, 0, 0, 15);
            Until(d, Ev.BeamHit);
            Assert.Less(d.P[1].Hp, Rules.Health);
        }

        [Test]
        public void BeamsHeadOnLockAndWhoeverHammersWins()
        {
            var d = Apart(24f);
            Run(d, 40, Btn.Blast, Btn.Blast);
            Until(d, Ev.Clash, 0, 0, 40);
            for (int n = 0; n < Rules.ClashTime && d.Locked; n++) d.Step(0, n % 4 < 2 ? Btn.Strike : 0);
            Assert.IsFalse(d.Locked);
            Assert.Less(d.P[0].Hp, Rules.Health);
            Assert.AreEqual(Rules.Health, d.P[1].Hp);
        }

        [Test]
        public void AGuardJustInTimeSendsABoltBack()
        {
            var d = Apart(20f);
            Run(d, 4, Btn.Blast);
            for (int n = 0; n < 60 && !d.Bolt.Any(k => k.On && (k.Pos - d.P[1].Heart).magnitude < 4f); n++) d.Step(0, 0);
            Until(d, Ev.Return, 0, Btn.Guard, 8);
            Until(d, Ev.BoltHit);
            Assert.Less(d.P[0].Hp, Rules.Health);
        }

        // ------------------------------------------------------------------ forms

        static Duel Climb(int who, int times)
        {
            var d = Apart(30f);
            int Of(int held, int i) => i == who ? held : 0;
            for (int k = 0; k < times; k++)
            {
                d.P[who].Surge = Rules.Full;
                Run(d, 3, Of(Btn.Power, 0), Of(Btn.Power, 1));
                Until(d, Ev.Ascended, Of(Btn.Power | Btn.Smash, 0), Of(Btn.Power | Btn.Smash, 1), 80);
                Run(d, Rules.AscendLast + 20);
            }
            return d;
        }

        [Test]
        public void AFullSurgeBuysAFormUpToTheLast([Values(0, 1)] int who)
        {
            var d = Climb(who, Rules.Top);
            Assert.AreEqual(Rules.Top, d.P[who].Form);
            Assert.AreEqual(0, d.P[1 - who].Form);
            d.P[who].Surge = Rules.Full;
            int up = Btn.Power | Btn.Smash;
            Run(d, 40, who == 0 ? up : 0, who == 1 ? up : 0);
            Assert.AreEqual(Rules.Top, d.P[who].Form, "there is nothing above it");
        }

        [Test]
        public void WithoutAFullSurgeNothingHappens()
        {
            var d = Apart(30f);
            d.P[0].Surge = Rules.Full - 20f;
            Run(d, 40, Btn.Power | Btn.Smash);
            Assert.AreEqual(0, d.P[0].Form);
        }

        [Test]
        public void WhiteHeatShrugsOffLightBlowsAndTheDeepTurnsABlastAway()
        {
            var d = Climb(0, Rules.Top);
            d.P[1].Pos = d.P[0].Pos + Vector3.right * 2f;
            Until(d, Ev.Shell, 0, Btn.Strike, 40);
            Assert.AreNotEqual(St.Stagger, d.P[0].St);

            d = Climb(1, Rules.Top);
            Run(d, 4, Btn.Blast);
            Until(d, Ev.Return);
            Assert.AreEqual(Rules.Health, d.P[1].Hp);
        }

        [Test]
        public void FinalesHurtWhoeverStaysPut([Values(0, 1)] int who)
        {
            var d = Apart(16f);
            d.P[who].Surge = Rules.Full;
            int Of(int held, int i) => i == who ? held : 0;
            Run(d, 3, Of(Btn.Power, 0), Of(Btn.Power, 1));
            Until(d, Ev.Unleash, Of(Btn.Power | Btn.Blast, 0), Of(Btn.Power | Btn.Blast, 1), 5);
            Assert.AreEqual(0f, d.P[who].Surge);
            Until(d, who == 0 ? Ev.Erupt : Ev.Burst);
            Run(d, 20);
            Assert.Less(d.P[1 - who].Hp, Rules.Health - 100f);
        }

        // ------------------------------------------------------------------ the basin

        [Test]
        public void SomeoneThrownHardGoesThroughAColumn()
        {
            var d = Apart(30f);
            var c = Basin.Columns[0];
            var f = d.P[1];
            f.Pos = new Vector3(c.X - c.Radius - 3f, 6f, c.Z);
            f.Go(St.Flung); f.Vel = Vector3.right * 40f;
            Until(d, Ev.Column, 0, 0, 30);
            Assert.AreEqual(0, d.Standing & 1);
        }

        [Test]
        public void NobodyLeavesTheBasin()
        {
            var d = Apart(10f);
            Run(d, 900, Btn.D | Btn.Dash, Btn.D | Btn.Rise);
            foreach (var f in d.P)
            {
                Assert.LessOrEqual(new Vector2(f.Pos.x, f.Pos.z).magnitude, Rules.Radius + 0.01f);
                Assert.That(f.Pos.y, Is.InRange(0f, Rules.Roof));
            }
        }

        // ------------------------------------------------------------------ online, and whole fights

        [Test]
        public void ASavedFightGoesOnExactlyTheSame()
        {
            var d = new Duel();
            Brain a = new Brain(0.7f, 3), b = new Brain(0.7f, 4);
            for (int n = 0; n < 1500; n++) d.Step(a.Think(d, 0), b.Think(d, 1));
            var copy = new Duel();
            float[] one = new float[Duel.Size + 2], two = new float[Duel.Size + 2];
            d.Save(one, 2); copy.Load(one, 2);
            for (int n = 0; n < 600; n++)
            {
                int x = a.Think(d, 0), y = b.Think(d, 1);
                d.Step(x, y); copy.Step(x, y);
            }
            d.Save(one, 2); copy.Save(two, 2);
            Assert.AreEqual(one, two);
        }

        [Test]
        public void BotsFinishAFight([Values(1, 2, 3)] int seed)
        {
            var d = new Duel();
            Brain a = new Brain(0.8f, seed), b = new Brain(0.8f, seed + 50);
            int n = 0;
            for (; n < 60 * 240 && !d.Over; n++) { d.Events.Clear(); d.Step(a.Think(d, 0), b.Think(d, 1)); }
            Assert.IsTrue(d.Over, "nobody won within four minutes");
            Assert.Greater(n, 60 * 30, "over far too soon");
        }
    }
}
