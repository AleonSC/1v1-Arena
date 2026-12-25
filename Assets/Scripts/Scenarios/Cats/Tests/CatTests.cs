using System;
using System.Linq;
using Cats.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Cats.Tests
{
    /// <summary>Compiled only once the Test Framework package is installed (Window → Package Manager).</summary>
    public class CatTests
    {
        const float Dt = 1f / 60f;
        static readonly Vector2 Lawn = new Vector2(-2f, 3.6f);

        static void Run(GiftSim sim, float seconds, Pad one = default, Pad two = default, Func<bool> until = null)
        {
            for (float t = 0f; t < seconds && !sim.Over && (until == null || !until()); t += Dt) sim.Step(Dt, one, two);
        }

        static bool Happened(GiftSim sim, Happening kind) => sim.Moments.Take(Math.Min(sim.MomentCount, GiftSim.Kept)).Any(m => m.Kind == kind);

        /// <summary>An empty garden: cats far apart, the owner on the deck, and nothing to hunt but what a test puts there.</summary>
        static GiftSim Empty()
        {
            var sim = new GiftSim(1);
            foreach (var p in sim.Prey) p.State = Life.Carried; // out of everybody's way
            sim.Cats[0].At = Lawn; sim.Cats[0].View = sim.Cats[0].Yaw = 90f;
            sim.Cats[1].At = new Vector2(12.5f, -4.5f);
            return sim;
        }

        static Prey Put(GiftSim sim, Kind kind, Vector2 at, float high = 0f, Life state = Life.Out)
        {
            var p = sim.Prey.First(q => q.Kind == kind);
            p.State = state; p.At = at; p.High = high; p.Alarm = 0f; p.Going = Vector2.zero; p.By = -1;
            return p;
        }

        static void Give(GiftSim sim, int who, Kind kind)
        {
            var p = Put(sim, kind, sim.Cats[who].At, 0f, Life.Carried);
            sim.Cats[who].Carry = Array.IndexOf(sim.Prey, p);
            p.By = who;
        }

        [Test]
        public void EverywhereCanBeReached()
        {
            var cat = new Field(Field.Cat, Lawn); var small = new Field(Field.Small, Lawn); var big = new Field(Field.Big, Lawn);
            foreach (var s in Garden.Starts) Assert.Less(cat.From(s), 30f, "start at " + s);
            foreach (var h in Garden.Holes)
            {
                var front = h.At + Garden.Heading(h.Way) * 0.3f;
                Assert.Less(small.From(front), 40f, "a mouse can't leave the hole at " + h.At);
                Assert.Less(cat.From(front), 40f, "a cat can't get to the hole at " + h.At);
                var q = front;
                Assert.False(Garden.Settle(ref q, 0.05f, 0.17f, 0.3f) && (q - front).magnitude > 0.15f, "something is in front of the hole at " + h.At);
            }
            foreach (var c in Garden.Chores)
            {
                Assert.Less(big.From(c.At), 40f, "the owner can't get to " + c.At);
                Assert.Less((Field.Point(Field.At(c.At)) - c.At).magnitude, 0.4f);
                var q = c.At;
                Garden.Settle(ref q, 0.2f, 0.35f, 1.8f);
                Assert.Less((q - c.At).magnitude, 0.05f, "something is where the owner stands at " + c.At);
            }
            foreach (var r in Garden.RatSpots) Assert.Less(small.From(r), 40f, "the rat can't get to " + r);
            foreach (var c in Garden.Crumbs)
            {
                float g = Garden.Ground(new Vector2(c.x, c.z), c.y + 0.05f, 0.05f);
                Assert.AreEqual(c.y, g, 0.02f, "a sparrow would hang in the air or sink in at " + c);
            }
        }

        [Test]
        public void ALongerWiggleLeapsFurther()
        {
            float Leap(float held)
            {
                var sim = Empty();
                Run(sim, held, new Pad { Fire = true });
                var from = sim.Cats[0].At;
                Run(sim, 2f, default, default, () => Happened(sim, Happening.Miss));
                return (sim.Cats[0].At - from).magnitude;
            }
            float hop = Leap(0.03f), far = Leap(Rules.WindTime + 0.1f);
            Assert.Greater(hop, 1f);
            Assert.Greater(far, hop * 2f);
            Assert.Less(far, 5f);
        }

        [Test]
        public void APounceCatchesAndRunningIntoItDoesNot()
        {
            var sim = Empty();
            Put(sim, Kind.Mouse, Lawn + new Vector2(2.6f, 0.2f));
            Run(sim, 0.35f, new Pad { Fire = true });
            Assert.GreaterOrEqual(sim.Cats[0].Aim, 0, "it should be aiming at the mouse");
            Run(sim, 0.8f);
            Assert.GreaterOrEqual(sim.Cats[0].Carry, 0);

            sim = Empty();
            var p = Put(sim, Kind.Mouse, Lawn + new Vector2(0.4f, 0f));
            Run(sim, 0.4f, new Pad { Move = Vector2.up });
            Assert.Less(sim.Cats[0].Carry, 0);
            Assert.AreEqual(Life.Flee, p.State);
        }

        [Test]
        public void SneakingGetsCloserThanRunning()
        {
            float Noticed(bool sneak)
            {
                var sim = Empty();
                var p = Put(sim, Kind.Mouse, Lawn + new Vector2(5f, 0f));
                Run(sim, 8f, new Pad { Move = Vector2.up, Sneak = sneak }, default, () => { p.At = Lawn + new Vector2(5f, 0f); return p.State == Life.Flee; });
                return (p.At - sim.Cats[0].At).magnitude;
            }
            float loud = Noticed(false), quiet = Noticed(true);
            Assert.Greater(loud, 1.1f);
            Assert.Less(quiet, loud * 0.65f);
        }

        [Test]
        public void OnlyTheOwnerTurnsACatchIntoAGift()
        {
            foreach (Kind kind in Enum.GetValues(typeof(Kind)))
            {
                if (kind == Kind.Count) continue;
                var sim = Empty();
                Give(sim, 0, kind);
                Run(sim, 0.5f);
                Assert.AreEqual(0, sim.Cats[0].Gifts, "too far away for that");
                sim.Cats[0].At = sim.Owner.At + Vector2.down * 0.7f; sim.Cats[0].High = Garden.DeckHigh;
                Run(sim, 0.1f);
                Assert.AreEqual(Rules.Worth[(int)kind], sim.Cats[0].Gifts, kind.ToString());
                Assert.AreEqual(1, sim.GiftCount);
                Assert.AreEqual(-1, sim.Cats[0].Carry);
                Assert.AreEqual(Mood.Admire, sim.Owner.Mood);
                Run(sim, Rules.GiveTime + 0.1f);
                Assert.Greater(sim.Cats[0].Zoom, 1f);
            }
        }

        [Test]
        public void ASwatMakesTheOtherCatDropItAndAnyoneCanTakeIt()
        {
            var sim = Empty();
            sim.Cats[1].At = Lawn + new Vector2(0.7f, 0f);
            Give(sim, 1, Kind.Rat);
            int rat = sim.Cats[1].Carry;
            Run(sim, 0.05f, new Pad { Swat = true });
            Run(sim, 0.2f);
            Assert.AreEqual(Doing.Stun, sim.Cats[1].Doing);
            Assert.AreEqual(-1, sim.Cats[1].Carry);
            Assert.AreEqual(Life.Dazed, sim.Prey[rat].State);
            Run(sim, 1.5f, new Pad { Move = Vector2.up }, default, () => { sim.Cats[0].View = Garden.Bearing(sim.Prey[rat].At - sim.Cats[0].At); return sim.Cats[0].Carry >= 0; });
            Assert.AreEqual(rat, sim.Cats[0].Carry);
            Assert.AreEqual(1, sim.Cats[0].Stolen);
            Assert.True(Happened(sim, Happening.Snatched));
        }

        [Test]
        public void ACatThatWasBowledOverIsLeftAloneForAMoment()
        {
            var sim = Empty();
            sim.Cats[1].At = Lawn + new Vector2(0.7f, 0f);
            Run(sim, 0.05f, new Pad { Swat = true });
            Run(sim, 2f, default, default, () => sim.Cats[1].Doing == Doing.Free && sim.Cats[1].Safe > 0f);
            sim.Cats[1].At = sim.Cats[0].At + new Vector2(0.6f, 0f);
            sim.Cats[0].SwatWait = 0f;
            Run(sim, 0.05f, new Pad { Swat = true });
            Run(sim, 0.2f);
            Assert.AreEqual(Doing.Free, sim.Cats[1].Doing);
        }

        [Test]
        public void DroppedPreyGetsAwayAfterAWhile()
        {
            var sim = Empty();
            var p = Put(sim, Kind.Mouse, Lawn + new Vector2(4f, 0f), 0f, Life.Dazed);
            Run(sim, Rules.Dazed + 0.2f);
            Assert.AreNotEqual(Life.Dazed, p.State);
        }

        [Test]
        public void TheRatBitesFromTheFrontOnly()
        {
            foreach (bool front in new[] { true, false })
            {
                var sim = Empty();
                var p = Put(sim, Kind.Rat, Lawn + new Vector2(2f, 0f));
                p.Yaw = front ? 270f : 90f;
                sim.Cats[0].Doing = Doing.Free;
                Run(sim, 0.2f, new Pad { Fire = true });
                p.Yaw = front ? 270f : 90f; p.Alarm = 0f;
                Run(sim, 1f, default, default, () => { p.Yaw = front ? 270f : 90f; return sim.Cats[0].Carry >= 0 || sim.Cats[0].Doing == Doing.Stun; });
                Assert.AreEqual(front, sim.Cats[0].Doing == Doing.Stun, "front: " + front);
                Assert.AreEqual(!front, sim.Cats[0].Carry >= 0, "front: " + front);
            }
        }

        [Test]
        public void FishingFromTheEdgeStaysDryAndAPounceDoesNot()
        {
            var sim = Empty();
            var c = sim.Cats[0];
            c.At = Garden.Pond + new Vector2(Garden.PondHalf.x + 0.25f, 0f); c.View = c.Yaw = 270f;
            Put(sim, Kind.Fish, Garden.Pond + new Vector2(Garden.PondHalf.x * 0.8f, 0f), -Rules.FishDeep);
            Run(sim, 0.03f, new Pad { Swat = true });
            Run(sim, 0.2f);
            Assert.GreaterOrEqual(c.Carry, 0);
            Assert.AreEqual(0f, c.Wet);

            sim = Empty();
            c = sim.Cats[0];
            c.At = Garden.Pond + new Vector2(Garden.PondHalf.x + 1f, 0f); c.View = c.Yaw = 270f;
            Run(sim, 0.4f, new Pad { Fire = true });
            Run(sim, 1f, default, default, () => c.Wet > 0f);
            Assert.Greater(c.Wet, 0f);
            Assert.Less(sim.TopSpeed(c), Rules.RunSpeed * 0.8f);
        }

        [Test]
        public void AMeowBringsTheOwner()
        {
            var sim = Empty();
            sim.Cats[0].At = new Vector2(3f, 4.6f);
            float before = (sim.Owner.At - sim.Cats[0].At).magnitude;
            Run(sim, 0.03f, new Pad { Meow = true });
            Run(sim, 7f);
            Assert.Less((sim.Owner.At - sim.Cats[0].At).magnitude, before - 2f);
            Assert.Greater(sim.Cats[0].MeowWait, 0f);
        }

        [Test]
        public void MiceStreamOutAtTheEnd()
        {
            var sim = new GiftSim(3);
            foreach (var c in sim.Cats) c.At = new Vector2(c == sim.Cats[0] ? -2.8f : -0.4f, 7.2f);
            Run(sim, 40f);
            int calm = sim.Prey.Count(p => p.Kind == Kind.Mouse && p.Loose);
            sim.Clock = Rules.RushAt;
            Run(sim, 12f);
            Assert.True(sim.Rush);
            Assert.Greater(sim.Prey.Count(p => p.Kind == Kind.Mouse && p.Loose), Math.Min(calm, 5));
        }

        [Test]
        public void ATieGoesToTheNextGift()
        {
            var sim = Empty();
            sim.Clock = 0.05f;
            Run(sim, 0.2f);
            Assert.True(sim.Overtime);
            Assert.False(sim.Over);
            Give(sim, 1, Kind.Mouse);
            sim.Cats[1].At = sim.Owner.At + Vector2.down * 0.7f; sim.Cats[1].High = Garden.DeckHigh;
            Run(sim, 0.1f);
            Assert.True(sim.Over);
            Assert.AreEqual(1, sim.Winner);

            sim = Empty();
            sim.Clock = 0.05f;
            Run(sim, Rules.OvertimeSeconds + 1f);
            Assert.True(sim.Over);
            Assert.AreEqual(-1, sim.Winner);
        }

        [Test]
        public void MostGiftsWins()
        {
            var sim = Empty();
            sim.Cats[0].Gifts = 3; sim.Cats[1].Gifts = 5; sim.Clock = 0.05f;
            Run(sim, 0.2f);
            Assert.True(sim.Over);
            Assert.AreEqual(1, sim.Winner);
        }

        [Test]
        public void TheFenceCanBeClimbedButNotLeft()
        {
            var sim = Empty();
            var luck = new System.Random(5);
            for (int i = 0; i < 60 * 90; i++)
            {
                Pad Any() => new Pad { Move = new Vector2((float)luck.NextDouble() * 2f - 1f, 1f), Look = new Vector2(((float)luck.NextDouble() - 0.5f) * 14f, 0f), Jump = luck.Next(40) == 0, JumpHeld = true, Fire = luck.Next(90) < 30, Swat = luck.Next(80) == 0 };
                sim.Step(Dt, Any(), Any());
                foreach (var c in sim.Cats)
                {
                    Assert.LessOrEqual(Mathf.Abs(c.At.x), Garden.X + 0.1f);
                    Assert.LessOrEqual(Mathf.Abs(c.At.y), Garden.Z + 0.1f);
                    Assert.Greater(c.High, -0.2f);
                }
            }
        }

        [Test]
        public void BotsPlayFullGamesAndTheBetterOneWins()
        {
            int won = 0, some = 0;
            for (int g = 0; g < 6; g++)
            {
                var sim = new GiftSim(50 + g);
                Brain easy = new Brain(sim, 0, 0f, g), hard = new Brain(sim, 1, 1f, g + 100);
                while (!sim.Over) sim.Step(Dt, easy.Think(Dt), hard.Think(Dt));
                some += sim.Cats[0].Gifts;
                Assert.Greater(sim.Cats[1].Gifts, 8);
                if (sim.Winner == 1) won++;
            }
            Assert.GreaterOrEqual(won, 5);
            Assert.Greater(some, 24);
        }
    }
}
