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
            for (int i = 0; i < 2; i++) { d.P[i].Pos = new Vector3((i * 2 - 1) * gap / 2f, 12f, 0f); d.P[i].Face = Vector3.right * (1 - i * 2); d.P[i].Energy = energy; }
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

        // ------------------------------------------------------------------ the stages

        /// <summary>Both of them on a stage, out of each other's way, one of them here.</summary>
        static Duel On(Twist twist, Vector3 at, out Fighter f)
        {
            int n = Enumerable.Range(0, Stages.Count).First(k => Stages.Of(k).Twist == twist);
            var d = new Duel(n);
            f = d.P[1]; f.Pos = at;
            return d;
        }

        [Test]
        public void EveryStageHasANameAndRoomToStart([NUnit.Framework.Range(0, Stages.Count - 1)] int stage)
        {
            var s = Stages.Of(stage);
            Assert.IsNotEmpty(s.Name); Assert.IsNotEmpty(s.Says);
            Assert.AreNotEqual(Twist.None, s.Twist);
            Assert.That(s.Breaks, Is.InRange(1, Duel.Breakable));
            for (int i = 0; i < 2; i++) Assert.Less(s.Touch(s.All, Stages.Start(i) + Vector3.up, 2.5f), 0, "a stone in the way");
            Vector3 a = Stages.Start(0) + Vector3.up, b = Stages.Start(1) + Vector3.up;
            Assert.AreEqual((b - a).magnitude, s.Along(s.All, a, (b - a).normalized, (b - a).magnitude, 0.6f), 0.001f, "a stone in between");
        }

        /// <summary>What is seen and what is run into are the same thing: nothing sticks out of its own flats.</summary>
        [Test]
        public void TheStonesAreWhatTheyLookLike([NUnit.Framework.Range(0, Stages.Count - 1)] int stage)
        {
            var s = Stages.Of(stage);
            foreach (var h in s.Pieces.SelectMany(p => p.Hulls).Where(h => h.Flats != null))
            {
                Assert.Greater(h.Faces.Count, 3);
                Assert.Less(h.Away(h.Mid, out _), 0f, "its middle is outside");
                foreach (var f in h.Faces) foreach (var p in f.Corners) Assert.Less(Mathf.Abs(h.Away(p, out _)), 0.02f, "a corner isn't on it");
            }
        }

        [Test]
        public void BrokenStonesAreAsBigAsWholeOnes()
        {
            float Size(Hull h) { float v = 0f; foreach (var f in h.Faces) for (int i = 1; i + 1 < f.Corners.Length; i++) v += Vector3.Dot(f.Corners[0] - h.Mid, Vector3.Cross(f.Corners[i] - h.Mid, f.Corners[i + 1] - h.Mid)) / 6f; return Mathf.Abs(v); }
            foreach (var p in Stages.Of(1).Pieces.Take(8))
            {
                var bits = p.Hulls.SelectMany(h => h.Broken(3f, new System.Random(1))).ToList();
                Assert.Greater(bits.Count, 4);
                Assert.AreEqual(p.Hulls.Sum(Size), bits.Sum(Size), p.Hulls.Sum(Size) * 0.03f);
            }
        }

        [Test]
        public void SomeoneThrownHardGoesThroughAStone([NUnit.Framework.Range(0, Stages.Count - 1)] int stage)
        {
            var d = new Duel(stage);
            var f = d.P[1];
            for (int c = 0; c < d.Stage.Breaks; c++)
            {
                // From right beside it, so that nothing else is in between.
                var h = d.Stage.Pieces[c].Hulls.OrderByDescending(k => k.Solid ? k.Reach : 0f).First();
                var way = new[] { Vector3.right, Vector3.forward, Vector3.left, Vector3.back, Vector3.up }.Select(w => { var from = h.Mid - w * (h.Reach + 3f); d.Stage.Along(d.Standing, from, w, 60f, 0.6f, out int hit, out _); return (from, w, hit); }).FirstOrDefault(w => w.hit == c && Duel.Inside(w.from) == w.from);
                if (way.hit != c || way.w == Vector3.zero) continue;
                f.Pos = way.from; f.Go(St.Flung); f.Vel = way.w * 45f; f.Hp = Rules.Health;
                d.P[0].Pos = Duel.Inside(new Vector3(-f.Pos.x, 40f, -f.Pos.z)); d.P[0].Go(St.Fly); d.Stop = 0;
                for (int n = 0; n < 60 && (d.Standing & 1 << c) != 0 && f.St == St.Flung; n++) d.Step(0, 0);
                if ((d.Standing & 1 << c) != 0) continue;
                Assert.Less(f.Hp, Rules.Health);
                return;
            }
            Assert.Fail("nothing could be broken");
        }

        [Test]
        public void SomeoneThrownDownOntoAStoneLiesThere()
        {
            var d = On(Twist.Hole, Stages.Start(1), out var f);
            f.Go(St.Flung); f.Vel = Vector3.down * 40f;
            Until(d, Ev.Crash, 0, 0, 60);
            Assert.AreEqual(St.Down, f.St);
            Assert.Less(f.Hp, Rules.Health);
            Assert.Less(Mathf.Abs(d.Under(f.Pos, 3f)), 0.3f, "not on top of it");
        }

        [Test]
        public void FlyingIntoAStoneDoesNothing([NUnit.Framework.Range(0, Stages.Count - 1)] int stage)
        {
            var d = new Duel(stage);
            var random = new System.Random(stage);
            int[] ways = { Btn.U, Btn.L, Btn.R, Btn.D, Btn.Rise, Btn.Sink };
            for (int n = 0; n < 60 * 60; n++)
            {
                int a = ways[random.Next(6)], b = ways[random.Next(6)];
                for (int k = 0; k < 20; k++) d.Step(a, b);
                foreach (var f in d.P)
                {
                    Assert.IsFalse(float.IsNaN(f.Pos.x));
                    if (d.Stage.Touch(d.Standing, f.Pos + Vector3.up * Rules.BodyRadius, 0f, out _, out float gap) >= 0) Assert.Greater(gap, -0.7f, "inside a stone");
                }
                n += 20;
            }
            Assert.AreEqual(d.Stage.All, d.Standing);
            if (d.Stage.Twist != Twist.Star) foreach (var f in d.P) Assert.AreEqual(Rules.Health, f.Hp);
        }

        [Test]
        public void TheHoleDragsWhoeverIsSentTowardsIt()
        {
            float Far(float way)
            {
                var d = On(Twist.Hole, new Vector3(0f, 42f, 0f), out var f);
                var to = d.Stage.Way * way; to.y = 0f;
                var from = f.Pos;
                f.Go(St.Flung); f.Vel = to.normalized * 35f;
                Run(d, 46);
                return Vector3.Dot(f.Pos - from, to.normalized);
            }
            Assert.Greater(Far(1f), Far(-1f) + 6f);
        }

        [Test]
        public void TheStarGivesKiAndBurnsButNeverKills()
        {
            var s = Stages.Of(3);
            Duel Near(float gap, out Fighter f) { var d = On(Twist.Star, s.At + Vector3.up * (s.Radius + gap), out f); f.Energy = 0f; d.P[0].Pos = new Vector3(0f, 40f, 60f); return d; }
            var far = Near(30f, out var cold); Run(far, 60);
            var near = Near(7f, out var warm); Run(near, 60);
            Assert.Greater(warm.Energy, cold.Energy * 2f);
            Assert.AreEqual(Rules.Health, warm.Hp);
            var on = Near(0.5f, out var hot); hot.Hp = 30f;
            Run(on, 120, 0, 0);
            Assert.AreEqual(1f, hot.Hp);
        }

        [Test]
        public void TheGateComesOutBehindTheOtherOne([Values(false, true)] bool flung)
        {
            var s = Stages.Of(5);
            var d = On(Twist.Gate, s.At + Vector3.forward * 3f, out var f);
            var o = d.P[0];
            f.Vel = Vector3.back * 40f;
            if (flung) f.Go(St.Flung); else f.Go(St.Step);
            f.Way = Vector3.back;
            int leaps = f.Leaps;
            Until(d, Ev.Gate, 0, 0, 30);
            Assert.AreEqual(leaps + 1, f.Leaps);
            Assert.Less(Vector3.Dot(f.Pos - o.Pos, o.Face), -2f, "not behind them");
            Assert.Less(d.Gap, 8f);
            Assert.AreEqual(flung ? St.Flung : St.Step, f.St);
            Assert.AreEqual(!flung, Vector3.Dot(f.Vel, o.Pos - f.Pos) > 0f);
        }

        /// <summary>Somewhere in the reef with a clear view of a crystal that turns a line towards them.</summary>
        static Duel AtACrystal(out Fighter a, out Fighter b)
        {
            var random = new System.Random(5);
            float Any(float most) => ((float)random.NextDouble() * 2f - 1f) * most;
            var d = On(Twist.Mirrors, Vector3.zero, out b);
            a = d.P[0];
            for (int n = 0; n < 20000; n++)
            {
                Vector3 from = new Vector3(Any(50f), 23f + Any(14f), Any(50f)), way = new Vector3(Any(1f), Any(0.3f), Any(1f)).normalized;
                float far = d.Stage.Along(d.Standing, from, way, 20f, 0f, out int c, out var off);
                if (c < 0 || far < 8f) continue;
                Vector3 at = from + way * far, on = Vector3.Reflect(way, off), to = at + on * 9f;
                if (d.Stage.Along(d.Standing, at + off * 0.05f, on, 12f, 1f) < 12f || d.Stage.Touch(d.Standing, from, 3f) >= 0) continue;
                a.Pos = from - Vector3.up * 1.3f - a.Face * 0.9f; b.Pos = to - Vector3.up * Rules.Middle;
                a.Way = way;
                return d;
            }
            Assert.Fail("no such place");
            return d;
        }

        [Test]
        public void CrystalsTurnBeamsAndBoltsAside()
        {
            var d = AtACrystal(out var a, out var b);
            a.Go(St.Beam, 60); a.F = Rules.BeamAt;
            // Held still: it is about the beam, not about turning round with it.
            Vector3 way = a.Way, from = a.Pos, to = b.Pos, face = a.Face;
            for (int n = 0; n < 40 && b.Hp == Rules.Health; n++) { a.Way = way; a.Pos = from; a.Face = face; b.Pos = to; d.Step(0, 0); }
            Assert.IsTrue(d.Bend(0, out _, out var on, out float first));
            Assert.Less(b.Hp, Rules.Health, "it never got there");
            Assert.Greater(a.Beam, first + 4f);

            d = AtACrystal(out a, out b);
            d.Bolt[0] = new Bolt { Pos = d.Mouth(0), Vel = a.Way * Rules.BoltSpeed, Owner = 0, Left = 100, Damage = 10f };
            b.Pos = Duel.Inside(new Vector3(-b.Pos.x, 2f, -b.Pos.z)); d.P[1].Safe = 1000;
            Until(d, Ev.Bounce, 0, 0, 60);
            Assert.IsTrue(d.Bolt[0].On);
        }

        [Test]
        public void StonesStopBlastsAndBeamsWearThemOut()
        {
            var d = new Duel(1);
            var s = d.Stage;
            // Right underneath a plate, and the other one on top of it.
            int c = Enumerable.Range(0, s.Breaks).First(k => s.Pieces[k].Name == "Plate" && s.Pieces[k].Mid.y > 20f && s.Pieces[k].Mid.y < 30f);
            var mid = s.Pieces[c].Mid;
            d.P[0].Pos = mid + Vector3.down * 16f; d.P[1].Pos = mid + Vector3.up * 16f;
            var f = d.P[0];
            f.Go(St.Beam, 60); f.F = Rules.BeamAt; f.Way = Vector3.up;
            for (int n = 0; n < 6; n++) d.Step(0, 0);
            Assert.AreEqual(Rules.Health, d.P[1].Hp, "straight through it");
            Until(d, Ev.Column, 0, 0, 60);
            Assert.AreEqual(0, d.Standing & 1 << c);
        }

        [Test]
        public void NobodyLeavesTheVoid()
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
        public void ASavedFightGoesOnExactlyTheSame([NUnit.Framework.Range(0, Stages.Count - 1)] int stage)
        {
            var d = new Duel(stage);
            Brain a = new Brain(0.7f, 3), b = new Brain(0.7f, 4);
            for (int n = 0; n < 1500; n++) d.Step(a.Think(d, 0), b.Think(d, 1));
            var copy = new Duel(stage);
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
        public void BotsFinishAFight([Values(1, 2, 3)] int seed, [NUnit.Framework.Range(Stages.Open, Stages.Count - 1)] int stage)
        {
            var d = new Duel(stage);
            Brain a = new Brain(0.8f, seed), b = new Brain(0.8f, seed + 50);
            int n = 0;
            for (; n < 60 * 240 && !d.Over; n++) { d.Events.Clear(); d.Step(a.Think(d, 0), b.Think(d, 1)); }
            Assert.IsTrue(d.Over, "nobody won within four minutes");
            Assert.Greater(n, 60 * 30, "over far too soon");
            TestContext.WriteLine($"{n / 60} s, {d.Stage.Breaks - Enumerable.Range(0, d.Stage.Breaks).Count(k => d.Stage.Stands(d.Standing, k))} of {d.Stage.Breaks} pieces broken");
        }
    }
}
