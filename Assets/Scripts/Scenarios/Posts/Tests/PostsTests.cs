using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Posts.Sim;
using UnityEngine;
using RangeAttribute = NUnit.Framework.RangeAttribute;

namespace Posts.Tests
{
    public class PostsTests
    {
        const float Dt = Rules.Frame;
        static readonly Stick Still = default;
        /// <summary>The blows that have a button of their own.</summary>
        static readonly Blow[] Plain = { Blow.Jab, Blow.Hook, Blow.Kick };
        /// <summary>One thumb bends, the other one blocks.</summary>
        static Stick Bend(float x, float y) => new Stick { Move = new Vector2(x, y), Dodge = true };
        static Stick Block(float x, float y) => new Stick { Arms = new Vector2(x, y) };
        static readonly Stick Cover = Block(0f, 1f);
        static int Steps(float seconds) => Mathf.RoundToInt(seconds / Dt);

        static List<Sim.Event> Run(Game g, float seconds, System.Func<int, Stick> a = null, System.Func<int, Stick> b = null)
        {
            var all = new List<Sim.Event>();
            for (int n = 0; n < Steps(seconds); n++)
            {
                g.Step(a != null ? a(n) : Still, b != null ? b(n) : Still);
                all.AddRange(g.Events);
                g.Events.Clear();
            }
            return all;
        }

        /// <summary>Buttons for one blow: Y or A first, if it takes one, and X or B three steps later.</summary>
        static Stick Press(int n, Blow kind, int hand, int start = 0)
        {
            n -= start;
            var s = new Stick();
            if (kind != Blow.Jab && n >= 0 && n < 3) { s.High = kind == Blow.Hook; s.Low = kind == Blow.Kick; }
            int at = kind == Blow.Jab ? 0 : 3;
            if (n >= at && n < at + 3) { s.Left = hand == 0; s.Right = hand == 1; }
            return s;
        }

        static int Count(List<Sim.Event> all, Ev kind, int who = -1) => all.Count(e => e.Kind == kind && (who < 0 || e.Who == who));

        /// <summary>One blow at somebody who does the same all the time.</summary>
        static List<Sim.Event> One(Blow kind, int hand, Stick other, out Game g, float seconds = 1.2f)
        {
            g = new Game();
            return Run(g, seconds, n => Press(n, kind, hand), _ => other);
        }

        // ---------------------------------------------------------------- blows

        [Test]
        public void TheRightButtonsMakeTheRightBlow([Values(Blow.Jab, Blow.Hook, Blow.Kick)] Blow kind, [Values(0, 1)] int hand)
        {
            var all = One(kind, hand, Still, out var g);
            var thrown = all.Single(e => e.Kind == Ev.Throw);
            Assert.AreEqual(kind, Game.Kind(thrown.N));
            Assert.AreEqual(hand, Game.Hand(thrown.N));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1));
            Assert.AreEqual(Rules.Health - Rules.Hurts[(int)kind], g.F[1].Health, 1e-3f);
            Assert.AreEqual(Rules.Health, g.F[0].Health, 1e-3f);
        }

        [Test]
        public void ItLandsWhenItShould([Values(Blow.Jab, Blow.Hook, Blow.Kick)] Blow kind)
        {
            var g = new Game();
            int first = -1, landed = -1;
            for (int n = 0; n < 90 && landed < 0; n++)
            {
                g.Step(Press(n, kind, 1), Still);
                if (first < 0 && g.Events.Any(e => e.Kind == Ev.Throw)) first = n;
                if (g.Events.Any(e => e.Kind == Ev.Hit)) landed = n;
                g.Events.Clear();
            }
            Assert.AreEqual(Rules.Lands[(int)kind], (landed - first) * Dt, 0.02f);
        }

        [Test]
        public void ThePrefixIsForgottenAfterAWhile()
        {
            var g = new Game();
            var all = Run(g, 2f, n => new Stick { High = n < 3, Left = n > Steps(Rules.Combo) + 6 && n < Steps(Rules.Combo) + 10 });
            Assert.AreEqual(Blow.Jab, Game.Kind(all.Single(e => e.Kind == Ev.Throw).N));
        }

        [Test]
        public void ThePrefixCanBeHeldAndIsUsedUpByOneBlow()
        {
            var g = new Game();
            var all = Run(g, 3.2f, n => new Stick { Low = n < 150, Left = n > 80 && n < 84, Right = n > 140 && n < 144 });
            var thrown = all.Where(e => e.Kind == Ev.Throw).Select(e => Game.Kind(e.N)).ToArray();
            Assert.AreEqual(new[] { Blow.Kick, Blow.Jab }, thrown);
        }

        [Test]
        public void ThePrefixAndThePunchTogetherAreOneToo()
        {
            var all = Run(new Game(), 1f, n => new Stick { High = n == 0, Right = n == 0 });
            Assert.AreEqual(Blow.Hook, Game.Kind(all.Single(e => e.Kind == Ev.Throw).N));
        }

        [Test]
        public void AButtonPressedTooEarlyWaits()
        {
            var g = new Game();
            var all = Run(g, 1.4f, n => new Stick { Left = n < 3, Right = n > 14 && n < 18 });
            Assert.AreEqual(2, Count(all, Ev.Throw, 0));
            Assert.AreEqual(2, Count(all, Ev.Hit, 1));
        }

        [Test]
        public void ThereIsNoWayOutOfAPunchButThereIsAlwaysOneAfterIt([Values(Blow.Jab, Blow.Hook, Blow.Kick)] Blow first, [Values(Blow.Jab, Blow.Hook, Blow.Kick)] Blow then)
        {
            // Whatever hits, and however fast the next one comes: there is time to get the arms up before it lands
            var g = new Game();
            bool hit = false;
            var all = Run(g, 2.4f, n =>
            {
                var s = Press(n, first, 0);
                int at = Steps(Rules.Lands[(int)first]) + 4;
                var t = Press(n, then, 1, at);
                return n < at ? s : t;
            }, _ => { hit |= g.F[1].SinceHurt < 1f; return hit ? Cover : Still; });
            Assert.AreEqual(2, Count(all, Ev.Throw, 0));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1));
            Assert.AreEqual(1, Count(all, Ev.Block, 1));
        }

        [Test]
        public void WhoeverIsHitDoesntFinishTheirOwn()
        {
            var g = new Game();
            var all = Run(g, 1.5f, n => Press(n, Blow.Jab, 0), n => Press(n, Blow.Hook, 0));
            Assert.AreEqual(1, Count(all, Ev.Throw, 1));
            Assert.AreEqual(0, Count(all, Ev.Hit, 0));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1));
        }

        [Test]
        public void BothAtOnceIsATrade()
        {
            var g = new Game();
            var all = Run(g, 1f, n => Press(n, Blow.Jab, 0), n => Press(n, Blow.Jab, 1));
            Assert.AreEqual(1, Count(all, Ev.Hit, 0));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1));
            Assert.AreEqual(g.F[0].Health, g.F[1].Health);
        }

        // ---------------------------------------------------------------- getting out of the way

        static readonly Stick Weave = Bend(1f, 0f), WeaveL = Bend(-1f, 0f), Duck = Bend(0f, -1f);

        [Test]
        public void AJabGoesPastAWeaveAndOverADuck([Values(0, 1)] int hand)
        {
            foreach (var s in new[] { Weave, WeaveL, Duck })
            {
                var all = One(Blow.Jab, hand, s, out var g);
                Assert.AreEqual(1, Count(all, Ev.Miss, 1));
                Assert.AreEqual(Rules.Health, g.F[1].Health);
            }
        }

        [Test]
        public void AHookGetsAWeaveAndOnlyADuckGetsUnderIt([Values(0, 1)] int hand)
        {
            Assert.AreEqual(1, Count(One(Blow.Hook, hand, Weave, out _), Ev.Hit, 1));
            Assert.AreEqual(1, Count(One(Blow.Hook, hand, WeaveL, out _), Ev.Hit, 1));
            Assert.AreEqual(1, Count(One(Blow.Hook, hand, Duck, out _), Ev.Miss, 1));
        }

        [Test]
        public void AKickGetsEverythingThatStandsAndADuckWorstOfAll([Values(0, 1)] int hand)
        {
            One(Blow.Kick, hand, Weave, out var g);
            Assert.AreEqual(Rules.Hurts[2], Rules.Health - g.F[1].Health, 1e-3f);
            One(Blow.Kick, hand, Duck, out g);
            Assert.AreEqual(Rules.Hurts[2] * Rules.Crouched, Rules.Health - g.F[1].Health, 1e-3f);
        }

        [Test]
        public void AHopGetsOverAKickButNotOverAPunch([Values(Blow.Jab, Blow.Hook, Blow.Kick)] Blow kind)
        {
            var g = new Game();
            int lands = Steps(Rules.Lands[(int)kind]) + (kind == Blow.Jab ? 0 : 3);
            var all = Run(g, 1.2f, n => Press(n, kind, 0), n => n > lands - 15 ? Bend(0f, n > lands - 13 ? 1f : 0f) : Still);
            Assert.AreEqual(1, Count(all, Ev.Hop, 1));
            Assert.AreEqual(kind == Blow.Kick ? 1 : 0, Count(all, Ev.Miss, 1));
            Assert.AreEqual(kind == Blow.Kick ? 0 : 1, Count(all, Ev.Hit, 1));
        }

        [Test]
        public void TheStickHasToComeBackBetweenTwoHops()
        {
            var all = Run(new Game(), 3f, _ => Bend(0f, 1f));
            Assert.AreEqual(1, Count(all, Ev.Hop, 0));
        }

        [Test]
        public void ASwayLastsAsLongAsItIsHeld([Values(-1f, 0f)] float y)
        {
            var push = Bend(y == 0f ? 1f : 0f, y);
            var g = new Game();
            Run(g, 0.3f, _ => push);
            for (int n = 0; n < 300; n++) { g.Step(push, Still); Assert.IsTrue(g.F[0].Clear(Blow.Jab, 0)); }
            Run(g, 0.4f);
            Assert.AreEqual(Act.Stand, g.F[0].Act);
            Assert.Less(g.F[0].Lean.magnitude, 0.05f);
        }

        [Test]
        public void AHeldSwayIsNoHidingPlace([Values(0, 1)] int hand)
        {
            // Held long before it comes: a hook or a kick gets a lean, and a kick gets a duck
            foreach (var (held, kind) in new[] { (Weave, Blow.Hook), (WeaveL, Blow.Hook), (Weave, Blow.Kick), (WeaveL, Blow.Kick), (Duck, Blow.Kick) })
                Assert.AreEqual(1, Count(Run(new Game(), 2.5f, n => Press(n, kind, hand, 90), _ => held), Ev.Hit, 1));
        }

        [Test]
        public void ASwayGoesFromSideToSide()
        {
            var g = new Game();
            Run(g, 0.4f, _ => Weave);
            Assert.Greater(g.F[0].Lean.x, Rules.Slip);
            var all = Run(g, 0.4f, _ => WeaveL);
            Assert.Less(g.F[0].Lean.x, -Rules.Slip);
            Assert.AreEqual(0, Count(all, Ev.Dodge)); // still the same one
        }

        [Test]
        public void AFlickIsADodgeToo()
        {
            // Not even all the way over, and let go at once
            var g = new Game();
            Run(g, 0.2f, n => n < 2 ? Bend(0.5f, 0f) : Still);
            Assert.IsTrue(g.F[0].Clear(Blow.Jab, 0));
            Run(g, 0.6f);
            Assert.AreEqual(Act.Stand, g.F[0].Act);
        }

        [Test]
        public void AThumbThatOnlyRestsOnTheStickDoesNothing()
        {
            var g = new Game();
            Assert.AreEqual(0, Run(g, 2f, _ => Bend(0.2f, -0.2f)).Count);
            Assert.AreEqual(Act.Stand, g.F[0].Act);
        }

        [Test]
        public void APunchComesOutOfADodge()
        {
            var g = new Game();
            var all = Run(g, 1f, n => n < 10 ? Weave : Press(n, Blow.Jab, 1, 10));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1));
        }

        // ---------------------------------------------------------------- one foot

        static readonly Stick FootL = Bend(1f, 1f), FootR = Bend(-1f, 1f); // the foot that goes up: the body goes with the stick

        [Test]
        public void AFootThatIsUpIsOutOfTheWayOfItsOwnKickOnly([Values(0, 1)] int hand, [Values(0, 90)] int wait)
        {
            // Their left leg comes from this one's right. It can be held as long as they like
            foreach (var (held, right) in new[] { (FootR, hand == 0), (FootL, hand == 1) })
            {
                var all = Run(new Game(), 2.7f, n => Press(n, Blow.Kick, hand, wait), _ => held);
                Assert.AreEqual(right ? 1 : 0, Count(all, Ev.Miss, 1)); Assert.AreEqual(right ? 0 : 1, Count(all, Ev.Hit, 1));
                Assert.AreEqual(0, Count(all, Ev.Hop));
                foreach (var kind in new[] { Blow.Jab, Blow.Hook }) Assert.AreEqual(1, Count(One(kind, hand, held, out _), Ev.Hit, 1));
            }
        }

        [Test]
        public void AKickCanBeSeenToMissTheFoot([Values(0, 1)] int hand)
        {
            var g = new Game();
            int leg = hand == 0 ? Stance.CalfR : Stance.CalfL, foot = hand == 0 ? Stance.FootL : Stance.FootR;
            float least = 9f;
            for (int n = 0; n < 70; n++)
            {
                g.Step(Press(n, Blow.Kick, hand), hand == 0 ? FootR : FootL);
                if (n < 12) continue;
                Vector3 a = g.Poses[1].At[leg], way = g.Poses[1].At[leg + 1] - a, p = g.Poses[0].At[foot];
                least = Mathf.Min(least, (p - a - way * Mathf.Clamp01(Vector3.Dot(p - a, way) / way.sqrMagnitude)).magnitude);
            }
            TestContext.WriteLine("as near as " + least);
            Assert.Greater(least, 0.12f);
        }

        [Test]
        public void TheBodyGoesWithTheStickAndTheOtherFootComesUp([Values(-1f, 1f)] float side)
        {
            var g = new Game();
            Vector3 hips = g.Poses[0].At[Stance.Hips], left = g.Poses[0].At[Stance.FootL], right = g.Poses[0].At[Stance.FootR];
            Vector3 mine = g.F[0].Turn * Vector3.right;
            Run(g, 0.4f, _ => Bend(side, 1f));
            var p = g.Poses[0].At;
            Assert.Greater(Vector3.Dot(p[Stance.Hips] - hips, mine) * side, 0.03f);
            float l = p[Stance.FootL].y - left.y, r = p[Stance.FootR].y - right.y;
            Assert.Greater(side < 0f ? r : l, 0.1f); Assert.Less(side < 0f ? l : r, 0.07f);
        }

        [Test]
        public void TheFeetTakeTurnsAndComeDownAgain()
        {
            var g = new Game();
            var all = Run(g, 0.4f, _ => FootL);
            Assert.IsTrue(g.F[0].Clear(Blow.Kick, 1)); Assert.IsFalse(g.F[0].Clear(Blow.Kick, 0));
            all.AddRange(Run(g, 0.4f, _ => FootR));
            Assert.IsTrue(g.F[0].Clear(Blow.Kick, 0)); Assert.IsFalse(g.F[0].Clear(Blow.Kick, 1));
            Assert.AreEqual(1, Count(all, Ev.Dodge)); Assert.AreEqual(0, Count(all, Ev.Hop));
            Run(g, 0.5f);
            Assert.AreEqual(Act.Stand, g.F[0].Act); Assert.AreEqual(0f, g.F[0].Feet.magnitude);
        }

        [Test]
        public void TwoKeysNeverComeAtTheSameMoment([Values(-3, -2, -1, 0, 1, 2, 3)] int apart)
        {
            // Up that much sooner or later than the side, and the same when they let go
            foreach (float side in new[] { -1f, 1f })
            {
                var g = new Game();
                var was = new Vector3[Stance.Bones];
                float most = 0f;
                for (int n = 0; n < 90; n++)
                {
                    bool up = n >= 10 + Mathf.Max(0, apart) && n < 50 + Mathf.Max(0, apart), over = n >= 10 + Mathf.Max(0, -apart) && n < 50 + Mathf.Max(0, -apart);
                    g.Step(new Stick { Dodge = true, Move = Vector2.ClampMagnitude(new Vector2(over ? side : 0f, up ? 1f : 0f), 1f) }, Still);
                    if (n == 40) Assert.IsTrue(g.F[0].Clear(Blow.Kick, side > 0f ? 1 : 0));
                    if (n > 40) Assert.AreNotEqual(Act.Hop, g.F[0].Act);
                    for (int k = 0; k < Stance.Bones; k++) { if (n > 0) most = Mathf.Max(most, (g.Poses[0].At[k] - was[k]).magnitude); was[k] = g.Poses[0].At[k]; }
                }
                Assert.AreEqual(Act.Stand, g.F[0].Act);
                TestContext.WriteLine("most " + most);
                Assert.Less(most, 0.14f);
            }
        }

        [Test]
        public void AHopStillComesOutOfALiftedFoot()
        {
            var all = Run(new Game(), 1f, n => n < 20 ? FootL : Bend(0f, 1f));
            Assert.AreEqual(1, Count(all, Ev.Hop, 0));
        }

        [Test]
        public void TheFeetStayWhereTheyAre([Values(-1f, 0f, 1f)] float x, [Values(-1f, 0f)] float y)
        {
            var g = new Game();
            Vector3 left = g.Poses[0].At[Stance.FootL], right = g.Poses[0].At[Stance.FootR];
            Run(g, 0.4f, _ => Bend(x, y));
            Assert.Less((g.Poses[0].At[Stance.FootL] - left).magnitude, 0.07f);
            Assert.Less((g.Poses[0].At[Stance.FootR] - right).magnitude, 0.07f);
        }

        // ---------------------------------------------------------------- arms up

        [Test]
        public void ABlockLetsALittleThroughAndAnAimedOneAlmostNothing([Values(Blow.Jab, Blow.Hook, Blow.Kick)] Blow kind, [Values(0, 1)] int hand)
        {
            float Lost(Stick s) { One(kind, hand, s, out var g); return (Rules.Health - g.F[1].Health) / Rules.Hurts[(int)kind]; }
            // Their left comes from my right
            float side = hand == 0 ? 1f : -1f;
            Vector2 fits = kind == Blow.Kick ? Vector2.down : new Vector2(side, 0f);
            Assert.AreEqual(Rules.Block, Lost(Cover), 1e-3f);
            Assert.AreEqual(Rules.Aimed, Lost(Block(fits.x, fits.y)), 1e-3f);
            Assert.AreEqual(Rules.Wrong, Lost(Block(-side, 0f)), 1e-3f);
            Assert.AreEqual(Rules.Wrong, Lost(kind == Blow.Kick ? Block(side, 0f) : Block(0f, -1f)), 1e-3f);
            Assert.AreEqual(1f, Lost(Still), 1e-3f);
            Assert.AreEqual(1f, Lost(Block(fits.x * 0.3f, fits.y * 0.3f)), 1e-3f); // a thumb that only rests on it
        }

        [Test]
        public void ABlockDownAndToASideIsOnlyDown([Values(-1f, 1f)] float x, [Values(0, 1)] int hand)
        {
            // As two keys have it, and a little to either side of that: never two at once
            foreach (float tilt in new[] { 0.8f, 0.95f, 1f, 1.05f, 1.2f })
            {
                var way = new Vector2(x, -tilt).normalized;
                bool Aimed(Blow kind) => One(kind, hand, Block(way.x, way.y), out _).Any(e => e.Kind == Ev.Block && e.M == (int)Went.Aimed);
                bool down = tilt >= 1f, side = !down && x > 0f == (hand == 0);
                Assert.AreEqual(down, Aimed(Blow.Kick), "a kick at " + tilt);
                Assert.AreEqual(side, Aimed(Blow.Jab), "a jab at " + tilt);
                Assert.AreEqual(side, Aimed(Blow.Hook), "a hook at " + tilt);
            }
        }

        [Test]
        public void NobodyHitsWhileTheyBlock()
        {
            var g = new Game();
            var all = Run(g, 3f, n => new Stick { Arms = Vector2.up, Left = n < 150 && n % 20 < 3, Right = n < 150 && n % 20 > 10 && n % 20 < 13, High = n % 60 == 0 });
            Assert.AreEqual(0, Count(all, Ev.Throw));
            // ...and what was pressed long ago doesn't come out afterwards
            Assert.AreEqual(0, Count(Run(g, 1f), Ev.Throw));
        }

        [Test]
        public void TheArmsComeUpWhileTheyBend([Values(0, 1)] int hand)
        {
            Stick Both(float x, float y, float armX, float armY) => new Stick { Dodge = true, Move = new Vector2(x, y), Arms = new Vector2(armX, armY) };
            float side = hand == 0 ? 1f : -1f;
            // Held, but not leaning: a block like any other
            var all = One(Blow.Hook, hand, Both(0f, 0f, side, 0f), out var g);
            Assert.AreEqual((int)Went.Aimed, all.Single(e => e.Kind == Ev.Block).M);
            // Leaning out of the way of a jab, but not of a hook: that one meets the arms
            Assert.AreEqual(1, Count(One(Blow.Jab, hand, Both(1f, 0f, side, 0f), out g), Ev.Miss, 1));
            all = One(Blow.Hook, hand, Both(1f, 0f, side, 0f), out g);
            Assert.AreEqual((int)Went.Aimed, all.Single(e => e.Kind == Ev.Block).M);
            // Down there and with the arms down as well: that is how a kick can be blocked without a hop
            Assert.AreEqual((int)Went.Aimed, One(Blow.Kick, hand, Both(0f, -1f, 0f, -1f), out g).Single(e => e.Kind == Ev.Block).M);
        }

        [Test]
        public void TheArmsDontUndoTheBending([Values(-1f, 0f, 1f)] float x, [Values(-1f, 0f, 1f)] float armX, [Values(-1f, 1f)] float armY)
        {
            // Whoever counts as out of the way has to look like it, whatever their arms do
            Vector3 Skull(Stick s) { var g = new Game(); Run(g, 0.4f, _ => s); return g.Poses[0].Skull; }
            var bend = Bend(x, x == 0f ? -1f : 0f);
            var both = bend;
            both.Arms = new Vector2(armX, armY).normalized;
            Assert.Less((Skull(both) - Skull(bend)).magnitude, 0.10f);
        }

        // ---------------------------------------------------------------- pretending

        /// <summary>The left trigger, and a punch.</summary>
        static Stick Testing(int n, int hand, int start = 0) { bool on = n >= start && n < start + 3; return new Stick { Test = on, Left = on && hand == 0, Right = on && hand == 1 }; }

        [Test]
        public void ATestJabNeverLands([Values(0, 1)] int hand)
        {
            var g = new Game();
            var all = Run(g, 1.2f, n => Testing(n, hand));
            var thrown = all.Single(e => e.Kind == Ev.Throw);
            Assert.AreEqual(Blow.Jab, Game.Kind(thrown.N));
            Assert.AreEqual(hand, Game.Hand(thrown.N));
            Assert.AreEqual(0, Count(all, Ev.Hit) + Count(all, Ev.Block) + Count(all, Ev.Miss));
            Assert.AreEqual(Rules.Health, g.F[1].Health);
            Assert.AreEqual(0f, g.F[0].Trick);
        }

        [Test]
        public void ATestJabLooksLikeARealOneUntilItIsTakenBack([Values(0, 1)] int hand)
        {
            Game real = new Game(), test = new Game();
            for (int n = 0; n < Steps(Rules.Pull) - 1; n++)
            {
                real.Step(Press(n, Blow.Jab, hand), Still); test.Step(Testing(n, hand), Still);
                Assert.AreEqual(real.F[0].Limbs[hand].Glint, test.F[0].Limbs[hand].Glint);
                if (n == 0) Assert.Greater(test.F[0].Limbs[hand].Glint, 0.9f);
                for (int k = 0; k < Stance.Bones; k++) Assert.Less((real.Poses[0].At[k] - test.Poses[0].At[k]).magnitude, 1e-3f);
            }
            for (int n = 0; n < 3; n++) test.Step(Still, Still);
            Assert.AreNotEqual(Act.Blow, test.F[0].Act);
        }

        [Test]
        public void AfterATestJabTheRealOneComes()
        {
            var g = new Game();
            var all = Run(g, 1.2f, n => n < 6 ? Testing(n, 0) : Press(n, Blow.Jab, 1, 8));
            Assert.AreEqual(2, Count(all, Ev.Throw, 0));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1));
        }

        [Test]
        public void OneThatLandsADodgeAndABlockFillTheBar()
        {
            float Trick(int who, Blow kind, Stick other) { One(kind, 0, other, out var g); return g.F[who].Trick; }
            foreach (Blow kind in Plain) { Assert.AreEqual(Rules.Landed[(int)kind], Trick(0, kind, Still), 1e-4f); Assert.AreEqual(0f, Trick(1, kind, Still)); }
            Assert.AreEqual(Rules.Dodged, Trick(1, Blow.Jab, Weave), 1e-4f);
            Assert.AreEqual(Rules.Parry, Trick(1, Blow.Jab, Block(1f, 0f)), 1e-4f);
            Assert.AreEqual(Rules.Covered, Trick(1, Blow.Jab, Cover), 1e-4f);
            Assert.AreEqual(0f, Trick(1, Blow.Jab, Block(-1f, 0f)));
            Assert.AreEqual(0f, Trick(0, Blow.Jab, Cover));
        }

        /// <summary>A left jab, and a moment later the fake out button and something else.</summary>
        static List<Sim.Event> Fakes(float trick, Stick then, out Game g, int at = 8)
        {
            g = new Game();
            g.F[0].Trick = trick;
            then.Fake = true;
            return Run(g, 1.4f, n => n < 3 ? Press(n, Blow.Jab, 0) : n >= at && n < at + 3 ? then : Still);
        }

        [Test]
        public void AFakeOutPutsAnotherOneInItsPlace()
        {
            // A hook or a kick alone comes from the other side
            foreach (var (then, n) in new[] { (new Stick { High = true }, 4), (new Stick { Low = true }, 5), (new Stick { Right = true }, 3), (new Stick { High = true, Left = true }, 1), (new Stick { Low = true, Left = true }, 2) })
            {
                var all = Fakes(1f, then, out var g);
                var thrown = all.Where(e => e.Kind == Ev.Throw).ToArray();
                Assert.AreEqual(2, thrown.Length);
                Assert.AreEqual(n, thrown[1].N);
                Assert.AreEqual(2, thrown[1].M);
                var hit = all.Single(e => e.Kind == Ev.Hit);
                Assert.AreEqual(n, hit.N);
                Assert.AreEqual(Rules.Landed[n % 3], g.F[0].Trick, 1e-4f); // used up, and what that one was worth
            }
        }

        [Test]
        public void AFakeOutHasToBeSavedUpAndComeInTime()
        {
            // Not full: the hook button goes for the next punch, as always
            var all = Fakes(0.99f, new Stick { High = true }, out var g);
            Assert.AreEqual(1, Count(all, Ev.Throw, 0));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1));
            // Too late: it has landed
            all = Fakes(1f, new Stick { High = true }, out g, Steps(Rules.Lands[0]));
            Assert.AreEqual(1, Count(all, Ev.Throw, 0));
            Assert.AreEqual(0, all.Single(e => e.Kind == Ev.Hit).N);
            // The same one again isn't another one
            all = Fakes(1f, new Stick { Left = true }, out g);
            Assert.IsFalse(all.Any(e => e.Kind == Ev.Throw && e.M == 2));
        }

        [Test]
        public void AFakeOutIsQuickerAndLightsUpAgain()
        {
            var g = new Game();
            g.F[0].Trick = 1f;
            int second = -1, landed = -1;
            for (int n = 0; n < 90 && landed < 0; n++)
            {
                g.Step(n < 3 ? Press(n, Blow.Jab, 0) : n >= 8 ? new Stick { Fake = true, High = true } : Still, Still);
                if (g.Events.Any(e => e.Kind == Ev.Throw && e.M == 2)) { second = n; Assert.Greater(g.F[0].Limbs[1].Glint, 0.9f); Assert.AreEqual(0f, g.F[0].Limbs[0].Glint); }
                if (g.Events.Any(e => e.Kind == Ev.Hit)) landed = n;
                g.Events.Clear();
            }
            Assert.AreEqual(Rules.Lands[1] / Rules.Rush, (landed - second) * Dt, 0.03f);
        }

        [Test]
        public void AfterADodgeOrAnAimedBlockTheNextOneIsACounter([Values(false, true)] bool block)
        {
            var g = new Game();
            int after = Steps(Rules.Lands[0]) + 2;
            var all = Run(g, 1.6f, n => Press(n, Blow.Jab, 0), n => n < after ? block ? Block(1f, 0f) : Weave : Press(n, Blow.Jab, 1, after + 4));
            Assert.AreEqual(1, all.Single(e => e.Kind == Ev.Hit && e.Who == 0).M);
            Assert.AreEqual(Rules.Hurts[0] * Rules.Counter, Rules.Health - g.F[0].Health, 1e-3f);
        }

        // ---------------------------------------------------------------- three jabs in a row

        /// <summary>Left, right, left and so on, each one pressed a moment after the last has landed. When they were thrown, and when they landed.</summary>
        static List<Sim.Event> Jabs(int many, System.Func<Game, Stick> other, out Game g, List<int> thrown, List<int> landed, bool sameHand = false)
        {
            var all = new List<Sim.Event>();
            g = new Game();
            int next = 0;
            for (int n = 0; n < 240; n++)
            {
                bool press = next < many && (next == 0 || landed.Count == next && n > landed[next - 1] + (next % Rules.Jabs == 0 ? 12 : 1)); // the third takes longer to come back from
                int hand = sameHand ? 0 : next % 2;
                g.Step(press ? new Stick { Left = hand == 0, Right = hand == 1 } : Still, other(g));
                if (press) next++;
                foreach (var e in g.Events)
                {
                    if (e.Kind == Ev.Throw && e.Who == 0) thrown.Add(n);
                    if ((e.Kind == Ev.Hit || e.Kind == Ev.Block || e.Kind == Ev.Miss) && e.Who == 1) landed.Add(n);
                }
                all.AddRange(g.Events);
                g.Events.Clear();
            }
            return all;
        }

        [Test]
        public void AJabThatLandsMakesTheNextTwoQuicker([Values(false, true)] bool sameHand)
        {
            var thrown = new List<int>(); var landed = new List<int>();
            var all = Jabs(6, _ => Still, out var g, thrown, landed, sameHand);
            Assert.AreEqual(6, Count(all, Ev.Hit, 1));
            float usual = Rules.Lands[0], quick = usual / Rules.Quick;
            var takes = new[] { usual, quick, quick, usual, quick, quick }; // the fourth is a first one again
            for (int k = 0; k < 6; k++) Assert.AreEqual(takes[k], (landed[k] - thrown[k]) * Dt, 0.02f, "jab " + k);
            Assert.AreEqual(new[] { 0, 0, 2, 0, 0, 2 }, all.Where(e => e.Kind == Ev.Hit).Select(e => e.M).ToArray());
            Assert.AreEqual(Rules.Health - 6f * Rules.Hurts[0], g.F[1].Health, 1e-3f);
        }

        [Test]
        public void OnlyOneThatLandsMakesTheNextOneQuicker([Values(0, 1, 2)] int how)
        {
            // Blocked, blocked where it comes from, and dodged
            var thrown = new List<int>(); var landed = new List<int>();
            Jabs(3, _ => how == 0 ? Cover : how == 1 ? Block(1f, 0f) : Duck, out _, thrown, landed);
            Assert.AreEqual(3, thrown.Count);
            for (int k = 0; k < 3; k++) Assert.AreEqual(Rules.Lands[0], (landed[k] - thrown[k]) * Dt, 0.02f);
        }

        [Test]
        public void ItHasToComeSoonAndAHookIsNoneOfThem()
        {
            // Too late: a jab like any other
            var g = new Game();
            int at = Steps(Rules.Lands[0] + Rules.Chain) + 8;
            Run(g, (at + 2) * Dt, n => n < at ? Press(n, Blow.Jab, 0) : Press(n, Blow.Jab, 1, at));
            Assert.AreEqual(1, g.F[0].Jabs);
            Assert.AreEqual(1f, g.F[0].Pace);
            // A hook comes as it always does, and what comes after it starts again
            g = new Game();
            at = Steps(Rules.Lands[0]) + 4;
            int hook = -1, landed = -1;
            for (int n = 0; n < 120 && landed < 0; n++)
            {
                g.Step(n < at ? Press(n, Blow.Jab, 0) : Press(n, Blow.Hook, 1, at), Still);
                if (g.Events.Any(e => e.Kind == Ev.Throw && Game.Kind(e.N) == Blow.Hook)) hook = n;
                if (g.Events.Any(e => e.Kind == Ev.Hit && Game.Kind(e.N) == Blow.Hook)) landed = n;
                g.Events.Clear();
            }
            Assert.AreEqual(Rules.Lands[1], (landed - hook) * Dt, 0.02f);
            Assert.AreEqual(0, g.F[0].Jabs);
        }

        [Test]
        public void TheArmsCanComeUpAfterAnyOfTheThree([Values(1, 2)] int hits)
        {
            var all = Jabs(3, g => g.F[1].Health <= Rules.Health - hits * Rules.Hurts[0] ? Cover : Still, out _, new List<int>(), new List<int>());
            Assert.AreEqual(hits, Count(all, Ev.Hit, 1));
            Assert.AreEqual(3 - hits, Count(all, Ev.Block, 1));
        }

        [Test]
        public void AfterTheThirdItIsTheOthersTurn()
        {
            // Both jab as soon as they can: whoever has just been hit three times is quicker now
            var g = new Game();
            var all = Run(g, 2.2f, n => new Stick { Left = n % 12 < 3, Right = n % 12 >= 6 && n % 12 < 9 }, _ => g.F[1].Health <= Rules.Health - 3f * Rules.Hurts[0] ? new Stick { Left = g.Tick % 4 < 2 } : Still);
            var hits = all.Where(e => e.Kind == Ev.Hit).Take(4).Select(e => e.Who).ToArray();
            Assert.AreEqual(new[] { 1, 1, 1, 0 }, hits);
        }

        [Test]
        public void ATradeMakesNobodyQuicker()
        {
            var g = new Game();
            Run(g, 0.75f, n => n < 6 ? Press(n, Blow.Jab, 0) : Press(n, Blow.Jab, 1, Steps(0.6f)), n => n < 6 ? Press(n, Blow.Jab, 0) : Press(n, Blow.Jab, 1, Steps(0.6f)));
            for (int i = 0; i < 2; i++) { Assert.AreEqual(Act.Blow, g.F[i].Act); Assert.AreEqual(1, g.F[i].Jabs); }
        }

        [Test]
        public void AQuickTestJabLooksLikeAQuickOne()
        {
            Game real = new Game(), test = new Game();
            int at = Steps(Rules.Lands[0]) + 14, until = at + Steps(Rules.Pull / Rules.Quick) - 1;
            for (int n = 0; n < until; n++)
            {
                real.Step(n < at ? Press(n, Blow.Jab, 0) : Press(n, Blow.Jab, 1, at), Still);
                test.Step(n < at ? Press(n, Blow.Jab, 0) : Testing(n, 1, at), Still);
                for (int k = 0; k < Stance.Bones; k++) Assert.Less((real.Poses[0].At[k] - test.Poses[0].At[k]).magnitude, 1e-3f);
            }
            Assert.IsTrue(test.F[0].Limbs[1].Test);
            Assert.AreEqual(Rules.Quick, test.F[0].Pace);
        }

        // ---------------------------------------------------------------- out of a duck, and out of a hop

        /// <summary>Down for a moment, and a right punch while they are.</summary>
        static Stick Upper(int n) => new Stick { Dodge = n < 12, Move = n < 12 ? Vector2.down : Vector2.zero, Right = n >= 8 && n < 11 };
        /// <summary>Up, and a right punch on the way.</summary>
        static Stick Leap(int n) => new Stick { Dodge = n < 10, Move = n < 10 ? Vector2.up : Vector2.zero, Right = n >= 6 && n < 9 };

        static Blow Only(List<Sim.Event> all, Ev what, int who = 0) => Game.Kind(all.Single(e => e.Kind == what && e.Who == who).N);

        [Test]
        public void APunchOutOfADuckIsAnUppercut()
        {
            var all = Run(new Game(), 1.4f, Upper);
            Assert.AreEqual(Blow.Uppercut, Only(all, Ev.Throw));
            Assert.AreEqual(Blow.Uppercut, Only(all, Ev.Hit, 1));
            // Only right down there: a lean, and one that hangs down a little, are jabs. And the hook button still makes a hook of it
            foreach (var bend in new[] { Bend(1f, 0f), Bend(0.7f, -0.7f), Bend(-0.8f, -0.6f) })
                Assert.AreEqual(Blow.Jab, Only(Run(new Game(), 1f, n => { var s = n < 14 ? bend : Still; s.Right = n >= 8 && n < 11; return s; }), Ev.Throw));
            Assert.AreEqual(Blow.Hook, Only(Run(new Game(), 1f, n => { var s = n < 14 ? Duck : Still; s.High = n == 7; s.Right = n >= 8 && n < 11; return s; }), Ev.Throw));
        }

        [Test]
        public void AnUppercutGetsADuckAndAHighBlockButNotALean()
        {
            float Lost(Stick s, out List<Sim.Event> all) { var g = new Game(); all = Run(g, 1.4f, Upper, _ => s); return Rules.Health - g.F[1].Health; }
            float much = Rules.Hurts[(int)Blow.Uppercut];
            Assert.AreEqual(much, Lost(Still, out _), 1e-3f);
            Assert.AreEqual(much * Rules.Crouched, Lost(Duck, out _), 1e-3f);
            Assert.AreEqual(much, Lost(Cover, out var up), 1e-3f); // right between the arms
            Assert.AreEqual(0, Count(up, Ev.Block));
            Assert.AreEqual(much * Rules.Aimed, Lost(Block(0f, -1f), out _), 1e-3f);
            Assert.AreEqual(much * Rules.Wrong, Lost(Block(1f, 0f), out _), 1e-3f);
            foreach (var lean in new[] { Weave, WeaveL }) { Assert.AreEqual(0f, Lost(lean, out var all)); Assert.AreEqual(1, Count(all, Ev.Miss, 1)); }
        }

        [Test]
        public void ADuckToASideIsStillADuck([Values(-0.7f, 0.7f)] float x, [Values(0, 1)] int hand)
        {
            // Under what goes for the head, and right into what comes from below, which can be seen to get there
            var low = Bend(x, -0.7f);
            foreach (var kind in new[] { Blow.Jab, Blow.Hook }) Assert.AreEqual(1, Count(One(kind, hand, low, out _), Ev.Miss, 1));
            var g = new Game();
            float near = 9f, off = 0f;
            Vector3 left = g.Poses[0].At[Stance.FootL], right = g.Poses[0].At[Stance.FootR];
            var all = Run(g, 1.5f, n => { off = Mathf.Max(off, Mathf.Max((g.Poses[0].At[Stance.FootL] - left).magnitude, (g.Poses[0].At[Stance.FootR] - right).magnitude)); if (g.F[1].SinceHurt < 0.001f) near = (g.Poses[0].At[Stance.Fist(Blow.Uppercut, hand)] - g.Poses[1].Skull).magnitude; return new Stick { Dodge = n < 26, Move = new Vector2(0f, n < 26 ? -1f : 0f), Left = hand == 0 && n > 21 && n < 25, Right = hand == 1 && n > 21 && n < 25 }; }, _ => low);
            Assert.AreEqual(1, all.Count(e => e.Kind == Ev.Hit && e.Who == 1 && Game.Kind(e.N) == Blow.Uppercut));
            Assert.AreEqual(Rules.Hurts[(int)Blow.Uppercut] * Rules.Crouched, Rules.Health - g.F[1].Health, 1e-3f);
            Assert.Less(near, 0.25f);
            Assert.Less(off, 0.08f); // and nobody leaves their posts for it
        }

        [Test]
        public void APunchOutOfAHopFlies()
        {
            var g = new Game();
            var all = Run(g, 1.6f, Leap);
            Assert.AreEqual(Blow.Superman, Only(all, Ev.Throw));
            Assert.AreEqual(Blow.Superman, Only(all, Ev.Hit, 1));
            Assert.AreEqual(Rules.Hurts[(int)Blow.Superman], Rules.Health - g.F[1].Health, 1e-3f);
            // Leaning is no help, but a duck is, and then they are open for long
            Assert.AreEqual(1, Count(Run(new Game(), 1.6f, Leap, _ => Weave), Ev.Hit, 1));
            g = new Game();
            Assert.AreEqual(1, Count(Run(g, 1.6f, Leap, _ => Duck), Ev.Miss, 1));
            // Too late in the hop: a jab, once they are down again
            Assert.AreEqual(Blow.Jab, Only(Run(new Game(), 1.4f, n => new Stick { Dodge = n < 6, Move = Vector2.up, Right = n >= 24 && n < 27 }), Ev.Throw));
        }

        [Test]
        public void WhoeverDucksASupermanPunchGetsAHookIn()
        {
            var g = new Game();
            bool missed = false; int at = 0;
            var all = Run(g, 2.4f, n => n < 60 ? Leap(n) : Cover, n =>
            {
                if (!missed && g.F[0].Limbs[1].Went == Went.Air) { missed = true; at = n + 2; }
                return missed ? Press(n, Blow.Hook, 1, at) : Duck;
            });
            Assert.AreEqual(1, all.Single(e => e.Kind == Ev.Hit && e.Who == 0).M);
        }

        [Test]
        public void OverAKickAndIntoAPunch([Range(4, 12)] int press)
        {
            // Hopped just in time, and a punch at any moment on the way up: the kick goes under it, and the punch gets there while they are open
            var g = new Game();
            int hop = Steps(Rules.Lands[2]) + 3 - 14;
            var all = Run(g, 1.6f, n => new Stick { Dodge = n >= hop && n < hop + 6, Move = n >= hop && n < hop + 6 ? Vector2.up : Vector2.zero, Left = n >= hop + press && n < hop + press + 3 }, n => Press(n, Blow.Kick, 0));
            Assert.AreEqual(1, Count(all, Ev.Miss, 0));
            var hit = all.Single(e => e.Kind == Ev.Hit);
            Assert.AreEqual(1, hit.Who);
            Assert.AreEqual(Blow.Superman, Game.Kind(hit.N));
        }

        [Test]
        public void TheFeetAreBackOnThePostsWhenAFlyingPunchHasLanded()
        {
            var g = new Game();
            float most = 0f;
            for (int n = 0; n < 90; n++) { g.Step(Leap(n), Still); most = Mathf.Max(most, g.F[0].Air); if (g.F[0].Act == Act.Blow && g.F[0].T > Rules.Lands[(int)Blow.Superman] + 0.06f) Assert.AreEqual(0f, g.F[0].Air, 1e-4f); }
            Assert.Greater(most, 0.25f);
            Assert.Less((g.Poses[0].At[Stance.FootR] - new Game().Poses[0].At[Stance.FootR]).magnitude, 0.03f);
        }

        // ---------------------------------------------------------------- close up

        /// <summary>Both punches, so many steps apart.</summary>
        static Stick Both(int n, int start = 0, int apart = 0, int first = 0)
        {
            n -= start;
            bool a = n >= 0 && n < 4, b = n >= apart && n < apart + 4;
            return new Stick { Left = first == 0 ? a : b, Right = first == 0 ? b : a };
        }

        [Test]
        public void BothPunchesAreAClinchAndAKnee([Values(0, 1, 2, 3)] int apart, [Values(0, 1)] int first)
        {
            var g = new Game();
            var all = Run(g, 2.4f, n => Both(n, 0, apart, first));
            Assert.AreEqual(1, Count(all, Ev.Grab, 1));
            Assert.AreEqual(Blow.Knee, Only(all, Ev.Hit, 1));
            Assert.AreEqual(Rules.Health - Rules.Hurts[(int)Blow.Knee], g.F[1].Health, 1e-3f);
            Assert.AreEqual(Act.Stand, g.F[0].Act); Assert.AreEqual(Act.Stand, g.F[1].Act);
        }

        [Test]
        public void TwoJabsOneAfterTheOtherAreNoClinch([Values(4, 6, 10)] int apart)
        {
            var all = Run(new Game(), 1.4f, n => Both(n, 0, apart));
            Assert.IsTrue(all.Where(e => e.Kind == Ev.Throw).All(e => Game.Kind(e.N) == Blow.Jab));
            Assert.AreEqual(1, Count(all, Ev.Hit, 1) - (apart >= 10 ? 1 : 0)); // the second one waits its turn, but not forever
        }

        [Test]
        public void NoBlockHelpsAgainstAClinchButADuckAndAJabDo()
        {
            foreach (var s in new[] { Cover, Block(1f, 0f), Block(-1f, 0f), Block(0f, -1f) })
            {
                var g = new Game();
                Assert.AreEqual(1, Count(Run(g, 2f, n => Both(n), _ => s), Ev.Hit, 1));
                Assert.AreEqual(Rules.Health - Rules.Hurts[(int)Blow.Knee], g.F[1].Health, 1e-3f);
            }
            var all = Run(new Game(), 2f, n => Both(n), _ => Duck);
            Assert.AreEqual(1, Count(all, Ev.Miss, 1)); Assert.AreEqual(0, Count(all, Ev.Grab));
            all = Run(new Game(), 2f, n => Both(n), n => Press(n, Blow.Jab, 0, 2));
            Assert.AreEqual(1, Count(all, Ev.Hit, 0)); Assert.AreEqual(0, Count(all, Ev.Grab));
        }

        [Test]
        public void AFistAtTheSameMomentIsWorthMoreThanAGrab([Values(0, 1)] int grabs)
        {
            var g = new Game();
            int later = Steps(Rules.Lands[(int)Blow.Grab]) - Steps(Rules.Lands[0]);
            var all = Run(g, 2f, n => grabs == 0 ? Both(n) : Press(n, Blow.Jab, 0, later), n => grabs == 1 ? Both(n) : Press(n, Blow.Jab, 0, later));
            Assert.AreEqual(1, Count(all, Ev.Hit, grabs));
            Assert.AreEqual(0, Count(all, Ev.Grab)); Assert.AreEqual(0, Count(all, Ev.Hit, 1 - grabs));
        }

        [Test]
        public void BothPunchesGetOutOfAClinchInTime([Values(0, 6)] int apart)
        {
            int Since(Game g) => Steps(g.F[1].T);
            List<Sim.Event> Try(float after, out Game game)
            {
                var g = game = new Game();
                int from = -1;
                return Run(g, 2.4f, n => Both(n), n => { if (from < 0 && g.F[1].Act == Act.Held && Since(g) >= Steps(after)) from = n; return from >= 0 ? Both(n, from, apart) : Cover; });
            }
            var all = Try(0.15f, out var free);
            Assert.AreEqual(1, Count(all, Ev.Free, 1)); Assert.AreEqual(0, Count(all, Ev.Hit));
            Assert.AreEqual(Rules.Health, free.F[1].Health);
            Assert.AreEqual(Act.Stand, free.F[0].Act); Assert.AreEqual(Act.Stand, free.F[1].Act);
            all = Try(Rules.Break + 0.04f, out _);
            Assert.AreEqual(0, Count(all, Ev.Free)); Assert.AreEqual(1, Count(all, Ev.Hit, 1));
        }

        [Test]
        public void OnePunchDoesntGetOutOfAClinch()
        {
            var g = new Game();
            var all = Run(g, 1.3f, n => Both(n), n => new Stick { Left = g.F[1].Act == Act.Held && n % 6 < 3 });
            Assert.AreEqual(0, Count(all, Ev.Free)); Assert.AreEqual(1, Count(all, Ev.Hit, 1));
        }

        [Test]
        public void TwoWhoGrabEachOtherPushEachOtherAway()
        {
            var g = new Game();
            var all = Run(g, 2f, n => Both(n), n => Both(n));
            Assert.AreEqual(1, Count(all, Ev.Free)); Assert.AreEqual(0, Count(all, Ev.Hit)); Assert.AreEqual(0, Count(all, Ev.Grab));
            for (int i = 0; i < 2; i++) Assert.AreEqual(Act.Stand, g.F[i].Act);
        }

        [Test]
        public void NobodyIsHeldByNobody()
        {
            // The time is up in the middle of a clinch, and whoever holds has less left
            var g = new Game();
            g.F[0].Health = 40f;
            Run(g, Rules.Seconds - 0.8f);
            var all = Run(g, 4f, n => Both(n));
            Assert.AreEqual(1, Count(all, Ev.Grab, 1));
            Assert.AreEqual(1, g.Winner);
            Assert.AreEqual(Act.Stand, g.F[1].Act);
        }

        [Test]
        public void AKneeCanBeTheLastBlow([Values(false, true)] bool sudden)
        {
            var g = new Game();
            if (sudden) Run(g, Rules.Seconds + 0.1f); else g.F[1].Health = 1f;
            var all = Run(g, 4f, n => Both(n));
            Assert.AreEqual(1, Count(all, Ev.Grab, 1)); Assert.AreEqual(1, Count(all, Ev.Splash, 1));
            Assert.AreEqual(0, g.Winner);
        }

        /// <summary>A kick from red, blocked by blue where it comes from; then blue does something else, so many steps after that.</summary>
        static List<Sim.Event> Kicked(int hand, System.Func<int, Stick> then, out Game g, float seconds = 2.6f, Stick? block = null)
        {
            var game = g = new Game();
            int at = -1;
            return Run(game, seconds, n => n < 40 ? Press(n, Blow.Kick, hand) : Cover, n => { if (at < 0 && game.F[1].SinceBlock < 1f) at = n; return at < 0 ? block ?? Block(0f, -1f) : then(n - at); });
        }

        [Test]
        public void APunchAfterABlockedKickCatchesTheLeg([Values(0, 1)] int hand, [Values(false, true)] bool stillDown)
        {
            // Then a hook gets there before they are steady again, and no arms are in the way
            var all = Kicked(hand, n => { var s = Press(n, Blow.Jab, 1 - hand, 6); if (n > 16) s = Press(n, Blow.Hook, hand, 20); else if (stillDown) s.Arms = Vector2.down; return s; }, out var g);
            Assert.AreEqual(1, Count(all, Ev.Catch, 0));
            Assert.AreEqual(Blow.Hook, Only(all, Ev.Hit, 0));
            Assert.AreEqual(Rules.Health - Rules.Hurts[1], g.F[0].Health, 1e-3f);
        }

        [Test]
        public void OnlyTheHandOnTheSideOfTheKickCatchesTheLeg([Values(0, 1)] int kick, [Values(0, 1)] int punch)
        {
            var all = Kicked(kick, n => Press(n, Blow.Jab, punch, 6), out _);
            bool same = punch != kick; // they face each other
            Assert.AreEqual(same ? 1 : 0, Count(all, Ev.Catch, 0));
            Assert.AreEqual(same ? 0 : 1, all.Count(e => e.Kind == Ev.Throw && e.Who == 1 && Game.Kind(e.N) == Blow.Jab)); // the other one is a jab
        }

        [Test]
        public void OnlyAnAimedBlockOfAKickCatchesALeg()
        {
            Stick Jab(int n) => Press(n, Blow.Jab, 1, 6);
            Assert.AreEqual(0, Count(Kicked(0, Jab, out _, 2f, Cover), Ev.Catch)); // up
            Assert.AreEqual(0, Count(Kicked(0, n => Press(n, Blow.Jab, 1, Steps(Rules.CatchFor) + 8), out _), Ev.Catch)); // too late
            Assert.AreEqual(0, Count(Kicked(0, n => Press(n, Blow.Hook, 1, 4), out _), Ev.Catch)); // a hook is a counter, as always
            var g = new Game();
            Assert.AreEqual(0, Count(Run(g, 2f, n => Press(n, Blow.Jab, 0), n => n < 25 ? Block(1f, 0f) : Press(n, Blow.Jab, 0, 28)), Ev.Catch)); // no leg
        }

        [Test]
        public void TheHandsReallyHaveTheFootAndTheNeck()
        {
            float leg = 9f, neck = 0f, knee = 9f; int seen = 0;
            var game = new Game();
            for (int n = 0; n < 110; n++)
            {
                game.Step(Press(n, Blow.Kick, 0), n < 36 ? Block(0f, -1f) : Press(n, Blow.Jab, 1, 40));
                if (game.F[0].Act == Act.Reel && game.F[0].T > 0.08f && game.F[0].T < 0.2f) for (int k = 0; k < 2; k++) leg = Mathf.Min(leg, (game.Poses[1].At[k == 0 ? Stance.HandL : Stance.HandR] - game.Poses[0].At[Stance.FootL]).magnitude);
            }
            Assert.Less(leg, 0.20f);
            game = new Game();
            for (int n = 0; n < 110; n++)
            {
                game.Step(Both(n), Still);
                knee = Mathf.Min(knee, (game.Poses[0].At[Stance.CalfR] - game.Poses[1].Face).magnitude);
                if (!game.F[0].Holding || game.F[0].T < 0.1f) continue;
                seen++;
                for (int k = 0; k < 2; k++) neck = Mathf.Max(neck, (game.Poses[0].At[k == 0 ? Stance.HandL : Stance.HandR] - game.Poses[1].At[Stance.Neck]).magnitude);
            }
            Assert.Greater(seen, 20);
            Assert.Less(neck, 0.23f);
            Assert.Less(knee, 0.15f);
        }

        [Test]
        public void OneNumberIsOneBlowAndOneSide()
        {
            var all = new HashSet<int>();
            foreach (Blow kind in System.Enum.GetValues(typeof(Blow))) for (int hand = 0; hand < 2; hand++)
            {
                int n = Game.Num(kind, hand);
                Assert.IsTrue(all.Add(n)); Assert.AreEqual(kind, Game.Kind(n)); Assert.AreEqual(hand, Game.Hand(n));
            }
            foreach (var row in new System.Array[] { Rules.Lands, Rules.Next, Rules.Free, Rules.Whiff, Rules.Hurts, Rules.Stuns, Rules.Stops, Rules.Landed }) Assert.AreEqual(all.Count / 2, row.Length);
        }

        // ---------------------------------------------------------------- the end

        static Game Nearly(int who, float left = 1f) { var g = new Game(); g.F[who].Health = left; return g; }

        [Test]
        public void WhoeverHasNothingLeftFallsIntoTheLake([Values(Blow.Jab, Blow.Hook, Blow.Kick)] Blow kind, [Values(0, 1)] int hand)
        {
            var g = Nearly(1);
            var all = Run(g, 3f, n => Press(n, kind, hand));
            Assert.IsTrue(g.Over);
            Assert.AreEqual(0, g.Winner);
            Assert.AreEqual(1, Count(all, Ev.Out, 1));
            Assert.AreEqual(1, Count(all, Ev.Splash, 1));
            Assert.AreEqual(1, Count(all, Ev.Won, 0));
            Assert.Less(g.Poses[1].At[Stance.Head].y, Rules.Water);
        }

        [Test]
        public void ABlockCanBeTheLastStraw()
        {
            var g = Nearly(1, 0.5f);
            Run(g, 1f, n => Press(n, Blow.Hook, 0), _ => Cover);
            Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void BothInTheLakeIsADraw()
        {
            var g = Nearly(1);
            g.F[0].Health = 1f;
            var all = Run(g, 3f, n => Press(n, Blow.Jab, 0), n => Press(n, Blow.Jab, 0));
            Assert.IsTrue(g.Over);
            Assert.AreEqual(-1, g.Winner);
            Assert.AreEqual(2, Count(all, Ev.Splash));
        }

        [Test]
        public void WhenTheTimeIsUpWhoeverHasLessFalls()
        {
            var g = new Game();
            g.F[0].Health = 40f;
            var all = Run(g, Rules.Seconds + 3f);
            Assert.AreEqual(1, g.Winner);
            Assert.AreEqual(1, Count(all, Ev.Splash, 0));
        }

        [Test]
        public void LevelMeansOneMoreBlow()
        {
            var g = new Game();
            var all = Run(g, Rules.Seconds + 0.1f);
            Assert.IsTrue(g.Sudden);
            Assert.IsFalse(g.Over);
            Run(g, 0.6f, null, n => Press(n, Blow.Jab, 1));
            Assert.AreEqual(1, g.Winner);

            g = new Game();
            Run(g, Rules.Seconds + Rules.Overtime + 0.2f);
            Assert.IsTrue(g.Over);
            Assert.AreEqual(-1, g.Winner);
        }

        // ---------------------------------------------------------------- how it looks

        [Test]
        public void AFistOrAFootReallyGetsThere([Values(Blow.Jab, Blow.Hook, Blow.Kick)] Blow kind, [Values(0, 1)] int hand)
        {
            var g = new Game();
            Vector3 at = default, aim = default;
            Run(g, 1f, n =>
            {
                if (g.F[1].SinceHurt < 0.001f || g.F[1].Health == Rules.Health) { at = g.Poses[0].At[Stance.Fist(kind, hand)]; aim = kind == Blow.Kick ? (g.Poses[1].At[Stance.FootL] + g.Poses[1].At[Stance.CalfL]) * 0.5f : g.Poses[1].Skull; }
                return Press(n, kind, hand);
            });
            if (kind == Blow.Kick) aim = hand == 0 ? (g.Poses[1].At[Stance.FootR] + g.Poses[1].At[Stance.CalfR]) * 0.5f : aim;
            Assert.Less((at - aim).magnitude, kind == Blow.Kick ? 0.24f : 0.25f, "{0} against {1}", at, aim);
        }

        [Test]
        public void AKickThatHitsNothingTakesThemRoundWithIt([Values(0, 1)] int hand)
        {
            // How far round the hips go from where they stand, and only if nothing stops them
            float Round(Stick other)
            {
                var g = new Game();
                float start = g.Poses[0].Turn[Stance.Hips].eulerAngles.y, most = 0f;
                Run(g, 2f, n => { most = Mathf.Max(most, Mathf.Abs(Mathf.DeltaAngle(start, g.Poses[0].Turn[Stance.Hips].eulerAngles.y))); return Press(n, Blow.Kick, hand); }, _ => other);
                Assert.AreEqual(Act.Stand, g.F[0].Act);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(start, g.Poses[0].Turn[Stance.Hips].eulerAngles.y)), 1f);
                return most;
            }
            float missed = Round(hand == 0 ? FootR : FootL), met = Round(Still);
            TestContext.WriteLine("round " + missed + ", met " + met);
            Assert.Greater(missed, met + 30f);
        }

        [Test]
        public void WhoeverKicksNothingIsWideOpen([Values(0, 1)] int hand, [Values(Blow.Jab, Blow.Hook)] Blow kind)
        {
            // A blow right after it lands before they can do a thing, and counts as a counter
            var g = new Game();
            int at = -1;
            var all = Run(g, 2.2f, n => { if (n > 0 && at >= 0) return Cover; return Press(n, Blow.Kick, hand); }, n =>
            {
                if (at < 0 && g.F[0].Limbs[hand].Kind == Blow.Kick && g.F[0].Limbs[hand].Went == Went.Air) at = n;
                return at < 0 ? hand == 0 ? FootR : FootL : Press(n, kind, 0, at + 4);
            });
            Assert.AreEqual(1, all.Count(e => e.Kind == Ev.Hit && e.Who == 0 && e.M == 1));
        }

        [Test]
        public void AKickThatMissesGoesPastBothLegs([Values(0, 1)] int hand)
        {
            var g = new Game();
            float least = 9f; int when = 0;
            int leg = hand == 0 ? Stance.CalfL : Stance.CalfR;
            for (int n = 0; n < 110; n++)
            {
                g.Step(Press(n, Blow.Kick, hand), hand == 0 ? FootR : FootL);
                foreach (int other in new[] { Stance.CalfL, Stance.CalfR })
                    for (int a = 0; a <= 10; a++) for (int b = 0; b <= 10; b++)
                    {
                        float far = (Vector3.Lerp(g.Poses[0].At[leg], g.Poses[0].At[leg + 1], a / 10f) - Vector3.Lerp(g.Poses[1].At[other], g.Poses[1].At[other + 1], b / 10f)).magnitude;
                        if (far < least) { least = far; when = n; }
                    }
            }
            TestContext.WriteLine("as near as " + least + " at " + when);
            Assert.Greater(least, 0.07f);
        }

        /// <summary>The least that is between a fist and the middle of a head, over a whole blow.</summary>
        static float Nearest(Blow kind, int hand, Stick other)
        {
            var g = new Game();
            float least = 9f;
            Run(g, 1.2f, n => { least = Mathf.Min(least, (g.Poses[0].At[Stance.Fist(kind, hand)] - g.Poses[1].Skull).magnitude); return Press(n, kind, hand); }, _ => other);
            return least;
        }

        [Test]
        public void WhatMissesCanBeSeenToMiss([Values(0, 1)] int hand)
        {
            TestContext.WriteLine("jab {0} {1} {2}, hook {3} {4} {5}", Nearest(Blow.Jab, hand, Weave), Nearest(Blow.Jab, hand, WeaveL), Nearest(Blow.Jab, hand, Duck), Nearest(Blow.Hook, hand, Duck), Nearest(Blow.Hook, hand, Weave), Nearest(Blow.Hook, hand, WeaveL));
            Assert.Greater(Nearest(Blow.Jab, hand, Weave), 0.20f);
            Assert.Greater(Nearest(Blow.Jab, hand, WeaveL), 0.20f);
            Assert.Greater(Nearest(Blow.Jab, hand, Duck), 0.20f);
            Assert.Greater(Nearest(Blow.Hook, hand, Duck), 0.20f);
            Assert.Less(Nearest(Blow.Hook, hand, Weave), 0.26f);
            Assert.Less(Nearest(Blow.Hook, hand, WeaveL), 0.26f);
        }

        [Test]
        public void NothingJumps()
        {
            // Many fights, as one alone may be lucky. A hand that is thrown again before it is quite back goes furthest
            float most = 0f;
            string where = "";
            for (int seed = 0; seed < 20; seed++)
            {
                var g = new Game();
                var brains = new[] { new Brain(0.9f, seed * 2), new Brain(0.5f, seed * 2 + 1) };
                var was = new Vector3[2, Stance.Bones];
                for (int n = 0; n < Steps(60f); n++)
                {
                    g.Step(brains[0].Think(g, 0), brains[1].Think(g, 1));
                    g.Events.Clear();
                    for (int i = 0; i < 2; i++)
                        for (int k = 0; k < Stance.Bones; k++)
                        {
                            var p = g.Poses[i].At[k];
                            Assert.IsFalse(float.IsNaN(p.x + p.y + p.z));
                            float far = (p - was[i, k]).magnitude;
                            if (n > 0 && far > most) { most = far; where = "fight " + seed + ", bone " + k + " of " + i + " at step " + n + ": " + g.F[i].Act + " " + g.F[i].T + ", " + string.Join(", ", g.F[i].Limbs.Select(l => l.Kind + " " + l.T + " " + l.Went + " " + l.Broken)); }
                            was[i, k] = p;
                        }
                }
            }
            Assert.Less(most, 0.42f, where);
        }

        [Test]
        public void ArmsAndLegsKeepTheirLength()
        {
            var g = new Game();
            var brains = new[] { new Brain(1f, 8), new Brain(1f, 9) };
            for (int n = 0; n < Steps(40f); n++)
            {
                g.Step(brains[0].Think(g, 0), brains[1].Think(g, 1));
                foreach (var p in g.Poses)
                    foreach (int k in new[] { Stance.ForeL, Stance.HandL, Stance.ForeR, Stance.HandR, Stance.CalfL, Stance.FootL, Stance.CalfR, Stance.FootR })
                        Assert.AreEqual((Stance.Rest[k] - Stance.Rest[Stance.Parent[k]]).magnitude, (p.At[k] - p.At[Stance.Parent[k]]).magnitude, 0.004f);
            }
        }

        // ---------------------------------------------------------------- bots

        static int Match(float a, float b, int seed, out Game g, out float took, List<Sim.Event> all = null)
        {
            g = new Game();
            var brains = new[] { new Brain(a, seed * 2 + 1), new Brain(b, seed * 2 + 2) };
            while (!g.Over && g.Time < Rules.Seconds + Rules.Overtime + 5f) { g.Step(brains[0].Think(g, 0), brains[1].Think(g, 1)); all?.AddRange(g.Events); g.Events.Clear(); }
            took = g.Time;
            return g.Winner;
        }

        [Test]
        public void TheBetterBotUsuallyWins()
        {
            int better = 0;
            for (int n = 0; n < 24; n++) if (Match(n % 2 == 0 ? 0.95f : 0.2f, n % 2 == 0 ? 0.2f : 0.95f, n, out _, out _) == n % 2) better++;
            Assert.GreaterOrEqual(better, 20);
        }

        [Test]
        public void NeitherSideIsTheBetterOne()
        {
            int first = 0, played = 0;
            for (int n = 0; n < 60; n++) { int w = Match(0.6f, 0.6f, 100 + n, out _, out _); if (w >= 0) played++; if (w == 0) first++; }
            Assert.That(first / (float)played, Is.InRange(0.3f, 0.7f));
        }

        [Test]
        public void BotsUseEverythingAndGetDone()
        {
            const int Fights = 60; // a knee lands in every fourth: fewer fights, and it is down to luck
            var all = new List<Sim.Event>();
            float sum = 0f;
            for (int n = 0; n < Fights; n++) { Match(0.7f, 0.7f, 40 + n, out var g, out float took, all); Assert.IsTrue(g.Over); sum += took; }
            TestContext.WriteLine("took {0:0.0} s on average", sum / (float)Fights);
            foreach (var group in all.GroupBy(e => e.Kind + " " + (e.Kind == Ev.Hit || e.Kind == Ev.Miss || e.Kind == Ev.Throw ? Game.Kind(e.N).ToString() : e.Kind == Ev.Block ? ((Went)e.M).ToString() : "")).OrderBy(x => x.Key)) TestContext.WriteLine("{0}: {1:0.0} a match", group.Key, group.Count() / (float)Fights);
            foreach (Blow kind in Plain) for (int hand = 0; hand < 2; hand++) Assert.Greater(all.Count(e => e.Kind == Ev.Hit && Game.Kind(e.N) == kind && Game.Hand(e.N) == hand), 4, kind + " " + hand);
            foreach (var went in new[] { Went.Blocked, Went.Aimed }) Assert.Greater(all.Count(e => e.Kind == Ev.Block && e.M == (int)went), 10, went.ToString());
            foreach (Blow kind in Plain) Assert.Greater(all.Count(e => e.Kind == Ev.Miss && Game.Kind(e.N) == kind), 5, "missed " + kind);
            foreach (var kind in new[] { Blow.Uppercut, Blow.Superman, Blow.Knee }) Assert.Greater(all.Count(e => e.Kind == Ev.Hit && Game.Kind(e.N) == kind), 5, kind.ToString());
            foreach (var kind in new[] { Ev.Grab, Ev.Free, Ev.Catch }) Assert.Greater(all.Count(e => e.Kind == kind), 3, kind.ToString());
            int combos = all.Count(e => e.Kind == Ev.Hit && e.M == 2);
            TestContext.WriteLine("three jabs in a row: {0:0.0} a match", combos / (float)Fights);
            Assert.Greater(combos, 10);
            TestContext.WriteLine("test jabs {0:0.0}, fake outs {1:0.0} a match", all.Count(e => e.Kind == Ev.Throw && e.M == 1) / (float)Fights, all.Count(e => e.Kind == Ev.Throw && e.M == 2) / (float)Fights);
            for (int how = 1; how <= 2; how++) Assert.Greater(all.Count(e => e.Kind == Ev.Throw && e.M == how), 10);
            Assert.That(sum / (float)Fights, Is.InRange(20f, 80f));
        }

        // ---------------------------------------------------------------- over the network

        [Test]
        public void SavingAndLoadingIsTheSameGame()
        {
            Assert.AreEqual(Fighter.Size, new Fighter(0).Counted());
            var a = new Game();
            var b = new Game();
            var brains = new[] { new Brain(0.8f, 1), new Brain(0.8f, 2) };
            var d = new float[Game.Size + 3];
            for (int n = 0; n < Steps(50f); n++)
            {
                Stick one = brains[0].Think(a, 0), two = brains[1].Think(a, 1);
                a.Save(d, 3);
                Assert.IsTrue(b.Load(d, 3));
                a.Step(one, two); b.Step(one, two);
                Assert.AreEqual(a.Events.Count, b.Events.Count);
                a.Events.Clear(); b.Events.Clear();
                for (int i = 0; i < 2; i++)
                {
                    Assert.AreEqual(a.F[i].Health, b.F[i].Health);
                    Assert.AreEqual(a.F[i].Act, b.F[i].Act);
                    for (int k = 0; k < Stance.Bones; k++) Assert.Less((a.Poses[i].At[k] - b.Poses[i].At[k]).magnitude, 1e-5f);
                }
            }
        }

        [Test]
        public void NonsenseIsNotLoaded()
        {
            var g = new Game();
            var d = new float[Game.Size];
            g.Save(d, 0);
            d[20] = float.NaN;
            Assert.IsFalse(g.Load(d, 0));
            Assert.IsFalse(g.Load(new float[4], 0));
        }

        [Test]
        public void WhoeverOnlyPlaysAlongHurtsNobody()
        {
            var g = new Game { Judge = false };
            var all = Run(g, 1f, n => Press(n, Blow.Hook, 0));
            Assert.AreEqual(1, Count(all, Ev.Throw, 0));
            Assert.AreEqual(0, Count(all, Ev.Hit));
            Assert.AreEqual(Rules.Health, g.F[1].Health);
        }

        // ---------------------------------------------------------------- hands, and the way to the host

        [Test]
        public void AQuickPressIsOneBlow()
        {
            var h = new Hands();
            h.Read(new Stick { Left = true }); h.Read(Still); // down and up again before the game asks
            Assert.IsTrue(h.Take().Left);
            Assert.IsFalse(h.Take().Left);
            h.Read(new Stick { Left = true });
            for (int n = 0; n < 5; n++) Assert.IsTrue(h.Take().Left); // held
            h.Read(Still); h.Read(new Stick { Left = true }); // again, with no step between
            Assert.IsFalse(h.Take().Left);
            Assert.IsTrue(h.Take().Left);
        }

        [Test]
        public void APressThatOnlyShowsInTheCountIsHeard()
        {
            Hands there = new Hands(), here = new Hands();
            var d = new float[Hands.Size];
            there.Write(d, 1); here.Hear(d); here.Take();
            there.Read(new Stick { Right = true }); there.Read(Still); // the message with it in got lost
            there.Write(d, 1); here.Hear(d);
            Assert.IsTrue(here.Take().Right);
            Assert.IsFalse(here.Take().Right);
            there.Read(new Stick { Move = new Vector2(1f, 0f), Arms = new Vector2(0f, -1f) }); there.Write(d, 1); here.Hear(d);
            var s = here.Take();
            Assert.AreEqual(1f, s.Move.x); Assert.AreEqual(-1f, s.Arms.y);
            d[4] = float.NaN;
            here.Hear(d);
            Assert.AreEqual(0f, here.Take().Arms.x);
        }

        /// <summary>A host and a joiner, so many steps apart. Every other message gets lost on the way back.</summary>
        static void Online(int late, float seconds, System.Func<int, Game, Stick> one, System.Func<int, Game, Stick> two, System.Action<int, Game, Game> look)
        {
            Game host = new Game(), said = new Game { Judge = false };
            Hands far = new Hands { Own = true }, heard = new Hands();
            Queue<float[]> up = new Queue<float[]>(), down = new Queue<float[]>();
            float[] last = null;
            var own = new Stick[Hands.Kept];
            int waited = 0, reached = 0;
            for (int n = 0; n < Steps(seconds); n++)
            {
                // The host
                if (up.Count > late) heard.Hear(up.Dequeue());
                host.Step(one(n, host), heard.Take());
                host.Events.Clear();
                var d = new float[Game.Size + 1];
                d[0] = heard.Reached;
                host.Save(d, 1);
                down.Enqueue(d);
                // The joiner
                far.Read(two(n, said));
                far.Take();
                waited++;
                if (down.Count > late) { d = down.Dequeue(); if (n % 2 == 0) { last = d; waited = 0; reached = (int)d[0]; } }
                d = new float[Hands.Size]; far.Write(d, 1); up.Enqueue(d);
                if (last == null) continue;
                Assert.IsTrue(said.Load(last, 1));
                said.Guess(Mathf.Min(waited, 5), own, far.Since(reached, own));
                look(n, host, said);
            }
        }

        [TestCase(0), TestCase(3), TestCase(6)]
        public void TheJoinersOwnBlowStartsAtOnceAndNeverGoesBack(int late)
        {
            foreach (var kind in new[] { Blow.Jab, Blow.Hook, Blow.Kick })
            {
                int start = 40, first = -1; float was = -1f;
                Online(late, 2f, (n, g) => Still, (n, g) => Press(n, kind, 1, start), (n, host, g) =>
                {
                    var f = g.F[1];
                    if (first < 0 && f.Act == Act.Blow) first = n;
                    if (first < 0 || n - first > Steps(Rules.Lands[(int)kind])) return;
                    Assert.AreEqual(Act.Blow, f.Act, kind + " at " + n);
                    Assert.GreaterOrEqual(f.T, was - 1e-4f);
                    was = f.T;
                });
                Assert.LessOrEqual(first, start + (kind == Blow.Jab ? 0 : 3));
            }
        }

        [Test]
        public void AFastOnlineFightHardlyJumps()
        {
            const int Fights = 12;
            float most = 0f; int hits = 0;
            for (int seed = 0; seed < Fights; seed++)
            {
                var bots = new[] { new Brain(0.9f, seed * 2 + 1), new Brain(0.9f, seed * 2 + 2) };
                var was = new Vector3[2, Stance.Bones];
                bool met = false;
                Online(4, 30f, (n, g) => bots[0].Think(g, 0), (n, g) => bots[1].Think(g, 1), (n, host, g) =>
                {
                    for (int i = 0; i < 2; i++)
                        for (int k = 0; k < Stance.Bones; k++)
                        {
                            if (met) { float far = (g.Poses[i].At[k] - was[i, k]).magnitude; most = Mathf.Max(most, far); if (far > 0.3f) hits++; }
                            was[i, k] = g.Poses[i].At[k];
                        }
                    met = true;
                });
            }
            TestContext.WriteLine("most " + most + ", over 30 cm " + hits / (float)Fights + " a fight");
            Assert.Less(hits / (float)Fights, 75f); // of 60000: whenever a blow of theirs turns out to have been stopped. The view slides over those
        }
    }
}
