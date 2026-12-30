using System;
using System.Linq;
using Foresight;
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

        /// <summary>A smash wound up all the way, that has just landed.</summary>
        static Duel Smashed()
        {
            var d = Apart(2f);
            Until(d, Ev.BigHit, Btn.Strike);
            Run(d, 12);
            return d;
        }

        [Test]
        public void ATapIsALightBlowAndHoldingIsASmash([Values(1, 4, 7, 11)] int held)
        {
            var d = Apart(2f);
            Run(d, held, Btn.Strike);
            Until(d, Ev.Hit, 0, 0, 10);
            Assert.AreEqual(St.Stagger, d.P[1].St);
            d = Apart(2f);
            Run(d, Rules.Tap + 6, Btn.Strike);
            Until(d, Ev.BigHit, 0, 0, 30);
            Assert.AreEqual(St.Flung, d.P[1].St);
        }

        [Test]
        public void HowLongATapIsDownForDoesNotSlowItsBlow()
        {
            int When(int held)
            {
                var d = Apart(2f);
                for (int n = 1; n < 40; n++) { d.Events.Clear(); d.Step(n <= held ? Btn.Strike : 0, 0); if (d.Events.Any(e => e.Kind == Ev.Hit)) return n; }
                return 99;
            }
            Assert.LessOrEqual(When(5) - When(1), 1);
        }

        [Test]
        public void ABlastInTheMiddleOfAComboSendsThemFlying()
        {
            var d = Apart(2f);
            Run(d, 3, Btn.Strike);
            Until(d, Ev.Hit);
            Until(d, Ev.BigHit, Btn.Blast, 0, 30);
            Assert.AreEqual(St.Flung, d.P[1].St);
        }

        [Test]
        public void AheadSmashesUpAndBackSmashesDown()
        {
            Vector3 Sent(int way) { var d = Apart(2f); Until(d, Ev.BigHit, Btn.Strike | way); return d.P[1].Vel; }
            Assert.Greater(Sent(Btn.U).y, 20f);
            Assert.Less(Sent(Btn.D).y, -20f);
            Assert.Less(Mathf.Abs(Sent(0).y), 10f);
        }

        [Test]
        public void SomeoneSentFlyingCanBeGoneAfterInThreeWays([Values(Btn.Blast, Btn.Sense, Btn.Dash)] int button)
        {
            var d = Smashed();
            float before = d.P[1].Hp;
            Until(d, button == Btn.Dash ? Ev.Rush : Ev.Vanish, button, 0, 12);
            Until(d, button == Btn.Dash ? Ev.Hit : Ev.BigHit);
            Assert.Less(d.P[1].Hp, before);
            if (button == Btn.Sense) Assert.Less(d.P[1].Vel.y, -30f, "that one goes down");
        }

        [Test]
        public void FlyingAfterThemHitsHoweverSoonItIsPressed([Values(1, 4, 8, 16)] int after, [Values(14, 30, 60)] int wound)
        {
            var d = Apart(2f);
            for (int n = 0; d.P[1].St != St.Flung; n++) d.Step(n < wound ? Btn.Strike : 0, 0);
            Run(d, after);
            Until(d, Ev.Rush, Btn.Dash, 0, 12);
            Until(d, Ev.Hit, 0, 0, 60);
        }

        [Test]
        public void TheFifthBlowCanBeFollowedUpToo()
        {
            var d = Apart(2f);
            for (int n = 0; n < 200 && d.P[1].St != St.Flung; n++) d.Step(n % 4 < 2 ? Btn.Strike : 0, 0);
            Run(d, 8);
            Until(d, Ev.Vanish, Btn.Blast, 0, 12);
        }

        [Test]
        public void FlyingAfterThemDoesNotGoOnForEver()
        {
            var d = Smashed();
            d.P[1].Chain = Rules.HomingMost + 1;
            Until(d, Ev.Tired, Btn.Dash, 0, 12);
            Assert.AreNotEqual(St.Rush, d.P[0].St);
        }

        [Test]
        public void AChaseCanBeSlippedAwayFrom()
        {
            var d = Smashed();
            Until(d, Ev.Vanish, Btn.Blast, 0, 12);
            Until(d, Ev.Appear);
            float before = d.P[1].Hp;
            Until(d, Ev.Counter, 0, Btn.Guard, 4);
            Run(d, 30);
            Assert.AreEqual(before, d.P[1].Hp, "the chase must miss");
            Assert.Less(d.P[0].Hp, Rules.Health, "and the one who slipped away hits instead");
        }

        [Test]
        public void DashAndStrikeTogetherComeFromBehind([Values(0, 2, 4)] int apart)
        {
            foreach (bool dashFirst in new[] { true, false })
            {
                var d = Apart(12f);
                int one = dashFirst ? Btn.Dash : Btn.Strike;
                Run(d, apart, one);
                Until(d, Ev.Vanish, Btn.Dash | Btn.Strike, 0, 4);
                Until(d, Ev.Appear);
                Assert.Greater(d.P[0].Pos.x, d.P[1].Pos.x);
                Until(d, Ev.Hit);
                Assert.Less(d.P[1].Hp, Rules.Health);
            }
        }

        // ------------------------------------------------------------------ not being hit

        [Test]
        public void AGuardRaisedJustInTimeIsBehindThem()
        {
            var d = Apart(2f);
            d.Step(Btn.Strike, 0); d.Step(0, 0);
            Until(d, Ev.Counter, 0, Btn.Guard, 8);
            Assert.Less(d.P[1].Pos.x, d.P[0].Pos.x, "it was on the other side");
            Assert.AreEqual(St.Stagger, d.P[0].St);
            Assert.AreEqual(Rules.Health, d.P[1].Hp);
        }

        /// <summary>Whoever draws it has to know: it is too short a way to tell from a fast move.</summary>
        [Test]
        public void SlippingBehindThemIsALeap()
        {
            var d = Apart(2f);
            d.Step(Btn.Strike, 0); d.Step(0, 0);
            int before = d.P[1].Leaps;
            Until(d, Ev.Counter, 0, Btn.Guard, 8);
            Assert.AreEqual(before + 1, d.P[1].Leaps);
        }

        [Test]
        public void TheStanceTurnsBlowsAsideForEnergy()
        {
            var d = Apart(2f);
            Run(d, 30, 0, Btn.Sense);
            Assert.AreEqual(St.Sense, d.P[1].St);
            float before = d.P[1].Energy;
            Run(d, 3, Btn.Strike, Btn.Sense);
            Until(d, Ev.Parry, 0, Btn.Sense, 10);
            Assert.AreEqual(St.Stagger, d.P[0].St);
            Assert.AreEqual(Rules.Health, d.P[1].Hp);
            Assert.Less(d.P[1].Energy, before - Rules.SenseBlow);
        }

        [Test]
        public void TheStanceRunsOutOfEnergy()
        {
            var d = Apart(2f);
            Run(d, 400, 0, Btn.Sense);
            Assert.AreNotEqual(St.Sense, d.P[1].St);
            Assert.Less(d.P[1].Energy, Rules.SenseFrom + 1f);
        }

        [Test]
        public void TheStanceTurnsABeamAside()
        {
            var d = Apart(20f);
            Run(d, 20, Btn.Power | Btn.Blast);
            Until(d, Ev.Return, 0, Btn.Sense, 60);
            Run(d, 120, 0, Btn.Sense);
            Assert.AreEqual(Rules.Health, d.P[1].Hp);
        }

        [Test]
        public void OnlyAFullSmashBreaksAGuardOrTheStance()
        {
            var d = Apart(2f);
            Run(d, 20, 0, Btn.Guard);
            Run(d, 3, Btn.Strike, Btn.Guard);
            Until(d, Ev.Block, 0, Btn.Guard, 20);
            d = Apart(2f);
            Run(d, 20, 0, Btn.Guard);
            Until(d, Ev.Break, Btn.Strike, Btn.Guard, 90);
            Assert.AreEqual(St.Stagger, d.P[1].St);
            d = Apart(2f);
            Run(d, 20, 0, Btn.Sense);
            Until(d, Ev.BigHit, Btn.Strike, Btn.Sense, 90);
        }

        [Test]
        public void RevengeThrowsThemBackForEnergy()
        {
            var d = Apart(2f);
            Run(d, 3, Btn.Strike);
            Until(d, Ev.Hit);
            Run(d, 8);
            Until(d, Ev.Revenge, 0, Btn.Revenge, 6);
            Assert.AreEqual(St.Flung, d.P[0].St);
            Assert.Less(d.P[1].Energy, Rules.Full - Rules.RevengeCost + 5f);
        }

        [Test]
        public void AheadAndStrikeAsTheNextBlowLandsTurnsItAside()
        {
            Duel Hit() { var d = Apart(2f); Run(d, 3, Btn.Strike); Until(d, Ev.Hit); return d; }
            // When does the second blow land?
            var probe = Hit();
            int Second(Duel d, Func<int, int> b) { for (int n = 1; n < 60; n++) { d.Events.Clear(); d.Step(n >= 6 && n < 9 ? Btn.Strike : 0, b(n)); if (d.Events.Any(e => e.Kind == Ev.Hit || e.Kind == Ev.Parry)) return d.Events.Any(e => e.Kind == Ev.Parry) ? -n : n; } return 0; }
            int lands = Second(probe, n => 0);
            Assert.Greater(lands, 8);
            Assert.Less(Second(Hit(), n => n >= lands - 2 ? Btn.U | Btn.Strike : 0), 0, "at the right moment");
            Assert.Greater(Second(Hit(), n => n % 4 < 2 ? Btn.U | Btn.Strike : 0), 0, "not by hammering it");
        }

        // ------------------------------------------------------------------ the buttons

        [Test]
        public void AButtonPressedWhileTheBlowHoldsEverythingStillIsNotLost([NUnit.Framework.Range(1, 12)] int after)
        {
            var d = Apart(2f);
            Until(d, Ev.BigHit, Btn.Strike, 0, 90);
            Assert.Greater(d.Stop, 8, "a full smash holds them for a while");
            Run(d, after - 1);
            Until(d, Ev.Vanish, Btn.Blast, 0, 15);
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
        public void AheadFliesAtThemWhateverTheHeight([Values(-10, -3, 0, 3, 10)] int height, [Values(0, 1, 8)] int away)
        {
            var d = Apart(16f);
            d.P[0].Pos = new Vector3(0f, 12f, 0f); d.P[1].Pos = new Vector3(away, 12f + height, height == 0 && away < 2 ? 5f : 0f);
            float turned = 0f;
            for (int n = 0; n < 180; n++)
            {
                var face = d.P[0].Face;
                d.Step(Btn.U, 0);
                turned += Vector3.Angle(face, d.P[0].Face);
            }
            Assert.Less(d.Gap, Rules.Reach * 0.8f);
            Assert.Less(turned, 181f, "it spins");
            Assert.Less(d.P[1].Vel.magnitude, 0.5f, "and pushes them along");
        }

        [Test]
        public void PassingRightUnderThemDoesNotSpinIt([Values(Btn.L, Btn.R, Btn.D)] int way)
        {
            var d = Apart(16f);
            d.P[0].Pos = new Vector3(0f, 6f, 0f); d.P[1].Pos = new Vector3(0.6f, 14f, 0f);
            float turned = 0f;
            for (int n = 0; n < 120; n++)
            {
                var face = d.P[0].Face;
                bool under = Duel.Steady(d.P[1].Pos - d.P[0].Pos) == 0f;
                d.Step(way, 0);
                if (under) Assert.Less(Vector3.Angle(face, d.P[0].Face), 1f);
                turned += Vector3.Angle(face, d.P[0].Face);
            }
            Assert.Less(turned, 400f); // once round them in two seconds is what these buttons are for
        }

        [Test]
        public void ClicksMayBeLongInACombo([Values(3, 7, 9, 11)] int held, [Values(14, 17, 20)] int each)
        {
            var d = Apart(2f);
            int hits = 0;
            for (int n = 0; n < 150 && d.P[1].St != St.Flung; n++)
            {
                d.Events.Clear();
                d.Step(n % each < held ? Btn.Strike : 0, 0);
                Assert.IsFalse(d.Events.Any(e => e.Kind == Ev.Smash), "that was no smash");
                hits += d.Events.Count(e => (e.Kind == Ev.Hit || e.Kind == Ev.BigHit) && e.Who == 1);
            }
            Assert.AreEqual(Rules.Combo, hits);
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
            Run(d, 3, Btn.Power | Btn.Dash);
            Assert.AreEqual(St.Dash, d.P[0].St);
            Run(d, 90);
            Assert.AreEqual(St.Fly, d.P[0].St, "over once it is there");
            Assert.Less(d.Gap, Rules.Reach);
            Assert.Less((d.P[1].Pos - before).magnitude, 0.05f, "without running into them");
        }

        [Test]
        public void ALongDashStopsAtAnotherPress()
        {
            var d = Apart(60f);
            Run(d, 10, Btn.Power | Btn.Dash);
            Run(d, 5, Btn.Power);
            Assert.AreEqual(St.Dash, d.P[0].St);
            Run(d, 2, Btn.Dash);
            Assert.AreEqual(St.Fly, d.P[0].St);
        }

        [Test]
        public void AStepAsideCannotBeHitButOneAtThemCan()
        {
            var d = Apart(12f);
            d.Step(Btn.Dash | Btn.R, Btn.Dash);
            Assert.Greater(d.P[0].Safe, 5);
            Assert.AreEqual(0, d.P[1].Safe);
            Run(d, 30);
            Assert.Less(d.P[1].Pos.x, 5f, "without a direction it goes at them");
        }

        // ------------------------------------------------------------------ blasts

        [Test]
        public void ATapIsALightBoltHoldingAHeavyOneAndWithPowerABeam([Values(0, 1)] int who)
        {
            int Of(int held, int i) => i == who ? held : 0;
            var d = Apart(20f);
            Run(d, 4, Of(Btn.Blast, 0), Of(Btn.Blast, 1));
            Until(d, Ev.Bolt, 0, 0, 3);
            Assert.AreEqual(Rules.Natures[who].Bolts, d.Bolt.Count(b => b.On && b.Big == 0f));
            d = Apart(20f);
            Run(d, 40, Of(Btn.Blast, 0), Of(Btn.Blast, 1));
            Until(d, Ev.Bolt, 0, 0, 3);
            Assert.AreEqual(1, d.Bolt.Count(b => b.On && b.Big > 0f));
            Until(d, Ev.BigHit);
            Assert.AreEqual(St.Flung, d.P[1 - who].St);
            foreach (int button in new[] { Btn.Blast, Btn.Strike })
            {
                d = Apart(20f);
                int held = Btn.Power | button;
                Run(d, 5, Of(held, 0), Of(held, 1));
                Until(d, Ev.BeamStart, 0, 0, 25);
                Until(d, Ev.BeamHit);
                Assert.Less(d.P[1 - who].Hp, Rules.Health);
            }
        }

        [Test]
        public void LightBoltsHitARivalWhoStandsStill([Values(0, 1)] int who, [Values(4, 8, 12, 16, 20, 24, 28, 32, 40, 50)] int gap)
        {
            var d = Apart(gap);
            int hits = 0;
            for (int n = 0; n < 120; n++)
            {
                d.Events.Clear();
                int held = n < 4 ? Btn.Blast : 0;
                d.Step(who == 0 ? held : 0, who == 1 ? held : 0);
                hits += d.Events.Count(e => e.Kind == Ev.BoltHit && e.Who == 1 - who);
            }
            Assert.AreEqual(Rules.Natures[who].Bolts, hits);
        }

        [Test]
        public void BeamsHeadOnLockAndWhoeverHammersWins()
        {
            var d = Apart(24f);
            Run(d, 40, Btn.Power | Btn.Blast, Btn.Power | Btn.Blast);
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
                Until(d, Ev.Ascended, Of(Btn.Change, 0), Of(Btn.Change, 1), 80);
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
            int up = Btn.Change;
            Run(d, 40, who == 0 ? up : 0, who == 1 ? up : 0);
            Assert.AreEqual(Rules.Top, d.P[who].Form, "there is nothing above it");
        }

        [Test]
        public void WithoutAFullSurgeNothingHappens()
        {
            var d = Apart(30f);
            d.P[0].Surge = Rules.Full - 20f;
            Run(d, 40, Btn.Change);
            Assert.AreEqual(0, d.P[0].Form);
            Run(d, 5, Btn.Power);
            Until(d, Ev.Tired, Btn.Power | Btn.Sense, 0, 4);
            Assert.Greater(d.P[0].Surge, 0f);
        }

        [Test]
        public void WhiteHeatShrugsOffLightBlowsAndTheDeepTurnsABlastAway()
        {
            var d = Climb(0, Rules.Top);
            d.P[1].Pos = d.P[0].Pos + Vector3.right * 2f;
            Run(d, 3, 0, Btn.Strike);
            Until(d, Ev.Shell, 0, 0, 40);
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
            Until(d, Ev.Unleash, Of(Btn.Power | Btn.Sense, 0), Of(Btn.Power | Btn.Sense, 1), 5);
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
            for (int n = 0; n < 900; n++) d.Step(Btn.D | (n % 40 < 3 ? Btn.Power | Btn.Dash : 0), Btn.D | Btn.Rise);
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
            Tape one = new Tape(), two = new Tape();
            d.Sync(one.Start(true)); copy.Sync(one.Start(false));
            for (int n = 0; n < 600; n++)
            {
                int x = a.Think(d, 0), y = b.Think(d, 1);
                d.Step(x, y); copy.Step(x, y);
            }
            d.Sync(one.Start(true)); copy.Sync(two.Start(true));
            Assert.AreEqual(one.At, two.At);
            Assert.AreEqual(one.Data.Take(one.At), two.Data.Take(two.At));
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
