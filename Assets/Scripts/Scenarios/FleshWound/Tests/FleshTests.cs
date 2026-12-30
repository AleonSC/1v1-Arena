using System;
using System.Linq;
using Flesh.Sim;
using NUnit.Framework;

namespace Flesh.Tests
{
    public class FleshTests
    {
        const double Gap = 1.3;

        /// <summary>Tells the attacker where to point: seconds since it began, the attacker, the target.</summary>
        delegate void Steer(double t, Fighter a, Fighter b);

        sealed class Blow { public Steer Ready, Go; }

        /// <summary>From over the head down past `y`, pulling through as far as `pull`.</summary>
        static Blow Cut(double y, double pull = 0.95) => new Blow
        {
            Ready = (t, a, b) => { a.Pad.High = 1; a.Pad.X = a.X + 0.1; a.Pad.Y = 2.4; },
            Go = (t, a, b) => { a.Pad.High = 0; a.Pad.X = b.X - 0.05; a.Pad.Y = y - pull; },
        };
        static Blow Thrust(double y, double into = 0.35) => new Blow
        {
            Ready = (t, a, b) => { a.Pad.X = a.X + 0.72; a.Pad.Y = y; },
            Go = (t, a, b) => { a.Pad.X = b.X + into; a.Pad.Y = y; },
        };

        /// <summary>One strike at a body that stands still, by default with its sword out of the way.</summary>
        static Duel Strike(Blow blow, double seconds = 0.7, Action<Fighter> foe = null)
        {
            var d = new Duel();
            Fighter a = d.Fighters[0], b = d.Fighters[1];
            a.X = -Gap / 2; b.X = Gap / 2;
            foreach (var f in d.Fighters) { f.Feet[0].X = f.X + f.Face * 0.36; f.Feet[1].X = f.X - f.Face * 0.34; f.Settle(); }
            b.Pad.X = b.X + 0.4; b.Pad.Y = 0.1;
            foe?.Invoke(b);
            void Run(double secs, Steer steer) { for (double t = 0; t < secs; t += Rules.Step) { steer(t, a, b); d.Step(); } }
            Run(0.5, blow.Ready);
            d.Moments.Clear();
            Run(seconds, blow.Go);
            return d;
        }
        static double Deepest(Duel d) => d.Fighters[1].Wounds.Select(w => w.Depth).DefaultIfEmpty(0).Max();
        static double All(Duel d) => d.Fighters[1].Wounds.Sum(w => w.Depth);

        static void Play(Duel d, Brain[] brains)
        {
            foreach (var b in brains) b.Think();
            for (int i = 0; i < Brain.Every; i++) d.Step();
        }

        [Test]
        public void AFullCutWoundsAndARestingBladeDoesNot()
        {
            Assert.Greater(Deepest(Strike(Cut(1.4))), 0.008);
            var laid = new Blow { Ready = Cut(1.4).Ready, Go = (t, a, b) => { a.Pad.High = 0; double k = Math.Min(1, t / 2.4); a.Pad.X = a.X + 0.1 + k * 1.1; a.Pad.Y = 2.4 - k * 1.4; } };
            Assert.Less(Deepest(Strike(laid, 2.4)), 0.002);
        }

        [Test]
        public void FasterGoesDeeper()
        {
            var cut = Cut(1.4);
            var depths = new[] { 0.3, 0.6, 1.0 }.Select(power => Deepest(Strike(new Blow { Ready = (t, a, b) => { cut.Ready(t, a, b); a.Arms[0] = power; }, Go = cut.Go }))).ToArray();
            Assert.Less(depths[0], depths[1]);
            Assert.Less(depths[1], depths[2]);
        }

        [Test]
        public void AThrustGoesDeeperThanACutForLessSpeed()
        {
            Wound cut = Strike(Cut(1.4)).Fighters[1].Wounds[0], thrust = Strike(Thrust(1.0)).Fighters[1].Wounds[0];
            Assert.IsTrue(thrust.Thrust);
            Assert.Greater(thrust.Depth, cut.Depth);
            Assert.Less(thrust.Speed, cut.Speed);
        }

        [TestCase(1.62, "head")]
        [TestCase(1.28, "chest")]
        [TestCase(1.0, "belly")]
        [TestCase(0.7, "thigh")]
        public void HeightDecidesWhatIsHit(double height, string part)
        {
            var hit = Strike(Thrust(height)).Fighters[1].Wounds.Select(w => Part.All[w.Part].Label).ToArray();
            Assert.IsTrue(hit.Any(p => p.Contains(part)), "got " + string.Join(", ", hit));
        }

        [Test]
        public void ABladeHeldAcrossStopsTheCut()
        {
            Duel open = Strike(Cut(1.5)), held = Strike(Cut(1.5), 0.7, b => { b.Pad.X = b.X - 1.0; b.Pad.Y = 2.05; b.Pad.High = 1; });
            Assert.IsTrue(held.Moments.Any(m => m.Kind == Happening.Clash), "the swords never met");
            Assert.Less(All(held), All(open) * 0.35);
        }

        [Test]
        public void AShieldStopsWhatItFacesAndOnlyThat()
        {
            Duel With(bool shield, double y) => Strike(Cut(1.4), 0.7, b => { b.Pad.X = b.X - 1; b.Pad.Y = y; b.Pad.Shield = shield; });
            Duel open = With(false, 1), up = With(true, 1), low = With(true, 0.6);
            Assert.Greater(All(open), 0.008, "the cut missed anyway");
            Assert.IsTrue(up.Moments.Any(m => m.Kind == Happening.Clash && m.Flag), "it never met the shield");
            Assert.AreEqual(0, All(up), "it got through");
            Assert.Greater(All(low), 0.008, "a shield held low stopped a cut to the head");
        }

        /// <summary>Runs a sword into a thigh, then moves the mouse 1.1 m back over and over, at `speed`. How long until it's out (0: never), the hardest wrench, and how hard it was held.</summary>
        static (double Free, double Most, double Held) Lodge(double speed, double seconds)
        {
            var d = Strike(Thrust(0.74), 0.5, b => { b.Pad.X = b.X - 0.3; b.Pad.Y = 2.3; });
            var a = d.Fighters[0];
            double x = a.Pad.X, up = 1.1 / speed, most = 0, held = a.StuckHold;
            for (double t = 0; t < seconds; t += Rules.Step)
            {
                double u = t % (up + 0.3), p = u < up ? u / up : Math.Max(0, 1 - (u - up) / 0.3);
                a.Pad.X = x - 1.1 * p;
                d.Step();
                most = Math.Max(most, a.Burst);
                if (a.Stuck == null) return (t, most, held);
            }
            return (0, most, held);
        }

        [Test]
        public void AStuckBladeStaysPutWhenPulledAndComesOutWhenWrenched()
        {
            var pull = Lodge(1.2, 1);
            Assert.Greater(pull.Held, Rules.GripArm, "it never stuck");
            Assert.AreEqual(0, pull.Free, "a steady pull was enough");
            Assert.AreEqual(0, pull.Most, "a steady pull counted as a flick");
            Assert.Greater(Lodge(14, 3).Free, 0, "flicking never freed it");
        }

        /// <summary>Newtons on the shin for a seventh of a second, forwards being the wrong way.</summary>
        static (bool Broken, double Least, double Most, double Leg) Shove(double force)
        {
            var d = new Duel();
            var b = d.Fighters[1];
            double least = 9, most = -9;
            for (int i = 0; i < 160; i++)
            {
                if (i < 85) b.Shove(11, 0.8, b.Face * force * Rules.Step, 0);
                d.Step();
                double a = b.Angle(Bones.Bends[0]);
                least = Math.Min(least, a); most = Math.Max(most, a);
            }
            return (b.IsBroken(0), least, most, b.Legs[0]);
        }

        [Test]
        public void AKneeBendsOneWayAndBreaksIfForcedTheOther()
        {
            Assert.IsFalse(Shove(150).Broken, "a light push broke it");
            var hard = Shove(700);
            Assert.IsTrue(hard.Broken);
            Assert.Less(hard.Leg, 0.1);
            Assert.Less(hard.Least, -0.3, "broken, but it still won't bend the wrong way");
            var back = Shove(-700);
            Assert.IsFalse(back.Broken);
            Assert.Greater(back.Most, 0.4, "it didn't simply fold the right way");
        }

        [Test]
        public void NoJointGoesPastItsEndUnlessItIsBroken()
        {
            double worst = 0;
            for (int s = 1; s <= 5; s++)
            {
                var d = new Duel();
                var brains = new[] { new Brain(d, 0, 1, s * 99), new Brain(d, 1, 1, s * 99 + 1) };
                for (double after = 0; after < 1.5 && d.Time < 25;)
                {
                    if (d.Over) after += Rules.Step * Brain.Every;
                    foreach (var b in brains) b.Think();
                    for (int i = 0; i < Brain.Every; i++)
                    {
                        d.Step();
                        foreach (var f in d.Fighters)
                            for (int n = 0; n < Bones.Bends.Length; n++)
                            {
                                if (f.IsBroken(n)) continue;
                                double a = f.Angle(Bones.Bends[n]);
                                worst = Math.Max(worst, Math.Max(Bones.Bends[n].Least - a, a - Bones.Bends[n].Most));
                            }
                    }
                }
            }
            Assert.Less(worst, 0.12);
        }

        [Test]
        public void TheEdgeFindsWhatItTouchesNotJustThePoint()
        {
            var d = new Duel();
            Fighter a = d.Fighters[0], b = d.Fighters[1];
            var heart = Part.All[2].Of.Inside[0];
            var at = b.World(2, heart.T * b.Length(2), heart.O);
            a.A = 0.4; a.Hx = at.X - a.Dx * 0.5; a.Hy = at.Y - a.Dy * 0.5; // the middle of the blade, not its end
            var t = new Touch { Part = 2, Depth = 0.1 };
            d.Find(a, b, t);
            Assert.AreEqual(1, t.Found & 1);
        }

        [Test]
        public void BladesNeverEndUpThroughEachOther()
        {
            for (int s = 1; s <= 6; s++)
            {
                var d = new Duel();
                var brains = new[] { new Brain(d, 0, 2, s * 31), new Brain(d, 1, 2, s * 77) };
                int bad = 0, all = 0;
                while (!d.Over && d.Time < 40)
                {
                    Play(d, brains);
                    all++;
                    if (!d.Fighters[0].Down && !d.Fighters[1].Down && Geo.Cross(d.Fighters[0].BladeLine, d.Fighters[1].BladeLine, out double t, out double u) && t > 0.05 && t < 0.95 && u > 0.05 && u < 0.95) bad++;
                    foreach (var f in d.Fighters) foreach (double v in new[] { f.X, f.Hx, f.Hy, f.A, f.W, f.Blood }) Assert.IsFalse(double.IsNaN(v) || double.IsInfinity(v));
                }
                Assert.Less(bad / (double)all, 0.01);
            }
        }

        [Test]
        public void TheSameInputsGiveTheSameFight()
        {
            string Once()
            {
                var m = new Match(5, 1, 1);
                for (int i = 0; i < 900; i++) m.Run(1 / 60.0);
                return string.Join(" ", m.Duel.Fighters.Select(f => $"{f.X:R} {f.Hx:R} {f.A:R} {f.Blood:R}")) + m.Bout;
            }
            Assert.AreEqual(Once(), Once());
        }

        [Test]
        public void LosingTheSwordArmMovesTheSwordToTheOtherHand()
        {
            var d = new Duel();
            var a = d.Fighters[0];
            a.Arms[0] = 0.05;
            for (int i = 0; i < 60; i++) d.Step();
            Assert.AreEqual(1, a.Arm);
            Assert.IsTrue(a.ShieldLost);
            Assert.IsFalse(a.Down);
            a.Arms[1] = 0.05;
            for (int i = 0; i < 60; i++) d.Step();
            Assert.IsTrue(a.Down);
        }

        [Test]
        public void SteppingWhileStuckIsNotAFlick()
        {
            // Somebody with a mouse aims from where they stand: being pulled along must not count as moving it.
            var d = Strike(Thrust(0.74), 0.5, b => { b.Pad.X = b.X - 0.3; b.Pad.Y = 2.3; });
            var a = d.Fighters[0];
            Assert.IsNotNull(a.Stuck);
            a.Pad.Carried = true; a.Pad.Dx = a.Pad.X - a.X;
            for (int i = 0; i < 60; i++) d.Step();
            double most = 0;
            for (int i = 0; i < 400; i++) { a.Pad.Move = i % 100 < 50 ? -1 : 1; d.Step(); most = Math.Max(most, a.Burst); }
            Assert.AreEqual(0, most);
        }

        [Test]
        public void TheHardBotBeatsTheEasyOneAndFightsEnd()
        {
            int hard = 0, easy = 0;
            for (int s = 1; s <= 40; s++)
            {
                var d = new Duel();
                int side = s % 2;
                var brains = new[] { new Brain(d, 0, side == 0 ? 2 : 0, s * 101), new Brain(d, 1, side == 1 ? 2 : 0, s * 7919) };
                while (!d.Over && d.Time < 60) Play(d, brains);
                Assert.IsTrue(d.Over, "a fight went on for a minute");
                if (d.Winner == side) hard++; else if (d.Winner >= 0) easy++;
            }
            Assert.Greater(hard, easy * 1.5);
        }

        /// <summary>Fights between bots, each looked at after every few steps until a while after it's over.</summary>
        static void Watch(int fights, double after, Action<Duel> look)
        {
            for (int s = 1; s <= fights; s++)
            {
                var d = new Duel();
                var brains = new[] { new Brain(d, 0, s % 3, s * 53), new Brain(d, 1, 1, s * 131) };
                for (double left = after; left > 0 && d.Time < 40;)
                {
                    Play(d, brains);
                    if (d.Over) left -= Rules.Step * Brain.Every;
                    look(d);
                }
            }
        }

        [Test]
        public void TheFallenGoDownAndLieStill()
        {
            double high = 0, fast = 0;
            int bodies = 0, up = 0;
            Duel now = null;
            var since = new double[2];
            Watch(12, 3, d =>
            {
                if (now != d) { now = d; since[0] = since[1] = 0; }
                for (int i = 0; i < 2; i++)
                {
                    var f = d.Fighters[i];
                    if (!f.Down) continue;
                    double was = since[i];
                    since[i] += Rules.Step * Brain.Every;
                    if (was > 0.4) high = Math.Max(high, f.Joints.Max(j => j.Y));
                    if (was > 0.4) fast = Math.Max(fast, f.Joints.Max(j => Geo.Hypot(j.Vx, j.Vy)));
                    if (was < 2.5 && since[i] >= 2.5) { bodies++; if (Math.Max(f.Joints[Bones.Hip].Y, f.Joints[Bones.Neck].Y) > 0.6) up++; }
                }
            });
            Assert.Greater(bodies, 8);
            Assert.Less(high, 1.7, "a body flew up");
            Assert.Less(fast, 13, "a body was flung about");
            Assert.LessOrEqual(up, bodies / 4, "they don't lie down");
        }

        [Test]
        public void ASwordStaysInItsHandAndAboveTheFloor()
        {
            double loose = 0, under = 0;
            Watch(12, 1, d =>
            {
                foreach (var f in d.Fighters)
                {
                    under = Math.Max(under, -Math.Min(f.Hy, f.Tip().Y));
                    if (f.Down || f.Holds < 1) continue;
                    var w = f.Joints[Bones.Wrist(f.Arm)];
                    loose = Math.Max(loose, Geo.Hypot(f.Hx - w.X, f.Hy - w.Y));
                }
            });
            Assert.Less(loose, 0.09);
            Assert.Less(under, 0.05);
        }

        [Test]
        public void AStabGoesInWhereverItIsAimed()
        {
            for (double y = 0.6; y < 1.7; y += 0.05) Assert.Greater(Deepest(Strike(Thrust(y))), 0.008, $"it glanced off at {y:0.00}");
        }

        [Test]
        public void ARaisedShieldDoesNotFlail()
        {
            var d = new Duel();
            var f = d.Fighters[0];
            f.X = -3.5; d.Fighters[1].X = 4;
            f.Pad.Carried = true;
            double back = 0;
            for (int i = 0; i < 6000; i++)
            {
                double t = i * Rules.Step;
                f.Pad.Dx = 0.4 + 1.4 * Math.Cos(t * 2); f.Pad.Y = 1.3 + 1.2 * Math.Sin(t * 2); f.Pad.Shield = t % 0.5 < 0.35;
                d.Step();
                back = Math.Max(back, f.Sx - f.Joints[Bones.Wrist(1)].X);
            }
            Assert.Less(back, 0.35);
        }

        // ---------------------------------------------------------------- the match

        [Test]
        public void TwoFallsWinIt()
        {
            for (int s = 1; s <= 10; s++)
            {
                var m = new Match(s, 1, 1);
                int bout = 1;
                for (int i = 0; i < 60 * 60 * 10 && !m.Over; i++)
                {
                    m.Run(1 / 60.0);
                    Assert.IsTrue(m.Bout == bout || m.Bout == bout + 1);
                    bout = m.Bout;
                }
                Assert.IsTrue(m.Over, "it never ended");
                Assert.IsTrue(m.Bout == Rules.MostBouts || Math.Max(m.Falls[0], m.Falls[1]) == Rules.Falls);
                Assert.AreEqual(m.Falls[0] == m.Falls[1] ? -1 : m.Falls[0] > m.Falls[1] ? 0 : 1, m.Winner);
            }
        }

        [Test]
        public void WhenTimeRunsOutMostBloodWinsTheBout()
        {
            var m = new Match(1, -1, -1);
            m.Duel.Fighters[0].Blood = 0.9;
            for (int i = 0; i < 60 * ((int)Rules.Seconds + 1) && !m.Ended; i++) m.Run(1 / 60.0);
            Assert.IsTrue(m.Ended && m.OnTime);
            Assert.AreEqual(1, m.Called);
            Assert.AreEqual(1, m.Falls[1]);
            Assert.IsFalse(m.Over);
        }

        [Test]
        public void ItNeverGoesOnForever()
        {
            var m = new Match(1, -1, -1); // two people who don't touch anything
            for (int i = 0; i < 60 * ((int)Rules.Seconds + 5) * Rules.MostBouts && !m.Over; i++) m.Run(1 / 60.0);
            Assert.IsTrue(m.Over);
            Assert.AreEqual(-1, m.Winner);
        }
    }
}
