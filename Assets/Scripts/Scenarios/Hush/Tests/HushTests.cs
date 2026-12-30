using System.Collections.Generic;
using System.Linq;
using Hushed.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hushed.Tests
{
    /// <summary>The rules of Hush, without a scene. See README "Tests".</summary>
    public class HushTests
    {
        const float Dt = 1f / 60f;

        static void Run(HushSim sim, float seconds, Pad a = default, Pad b = default) { for (int n = Mathf.RoundToInt(seconds * 60f); n > 0; n--) sim.Step(a, b, Dt); }
        static bool Told(HushSim sim, Happening what) => sim.Moments.Take(Mathf.Min(sim.MomentCount, HushSim.Kept)).Any(m => m.Kind == what);

        /// <summary>An empty platform, with the two of them in the open and looking at each other.</summary>
        static HushSim Alone(float gap = 6f)
        {
            var sim = new HushSim(3);
            foreach (var p in sim.Crowd.All) { p.Gone = true; p.Sits = false; }
            Empty(sim);
            sim.Seats[0].At = new Vector2(-5f, -gap / 2f); sim.Seats[1].At = new Vector2(-5f, gap / 2f);
            sim.Seats[0].Yaw = 0f; sim.Seats[1].Yaw = 180f;
            return sim;
        }

        static void Empty(HushSim sim) { foreach (var p in sim.Crowd.All) if (p.Gone) p.At = new Vector2(6f, 21f); sim.Crowd.Close(); }

        /// <summary>Somebody who stands there and looks one way.</summary>
        static Person Stand(HushSim sim, int i, Vector2 at, float gaze)
        {
            var p = sim.Crowd.All[i];
            p.Gone = false; p.Up = 0f; p.Sits = true; p.At = at; p.Yaw = p.Gaze = gaze; p.Mood = Mood.Calm;
            return p;
        }

        static void Aim(HushSim sim, int i, Vector3 at)
        {
            var s = sim.Seats[i];
            for (int n = 0; n < 4; n++) { var d = at - Sight.Pivot(s.At, s.Yaw); s.Yaw = Geo.YawOf(Geo.Flat(d)); s.Pitch = Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg; }
        }

        static HushSim Ride(float gap = 0.8f)
        {
            var sim = new HushSim(3) { Phase = Phase.Boarding, Clock = Rules.TrainSeconds };
            Run(sim, HushSim.DrawTime + 0.1f);
            sim.Seats[0].At = new Vector2(0f, -gap / 2f); sim.Seats[1].At = new Vector2(0f, gap / 2f);
            return sim;
        }

        static readonly Pad Ready = new Pad { Ready = true }, Fire = new Pad { Fire = true }, Shot = new Pad { Ready = true, Fire = true };

        // ---------------------------------------------------------------- the platform

        [Test]
        public void EverybodyStandsOnThePlatform([Values(1, 2, 3, 4)] int seed)
        {
            var sim = new HushSim(seed);
            for (int n = 0; n < 40 * 60; n++)
            {
                sim.Step(default, default, Dt);
                foreach (var p in sim.Crowd.All) if (!p.Away && !p.Sits) Assert.That(Station.Open(p.At, Rules.Body - 0.05f), $"{p.At} at {sim.Time}");
                foreach (var s in sim.Seats) Assert.That(Station.Open(s.At, Rules.Body - 0.05f), $"{s.At}");
            }
        }

        [Test]
        public void TheCrowdIsDifferentEveryTimeButTheSameForTheSameSeed()
        {
            HushSim a = new HushSim(7), b = new HushSim(7), c = new HushSim(8);
            Run(a, 10f); Run(b, 10f); Run(c, 10f);
            Assert.That(a.Crowd.All.Zip(b.Crowd.All, (p, q) => p.At == q.At).All(x => x));
            Assert.That(a.Crowd.All.Zip(c.Crowd.All, (p, q) => p.At == q.At).Any(x => !x));
        }

        [Test]
        public void PathsGoRoundWhatStandsThere()
        {
            var way = new List<Vector2>();
            var from = new Vector2(0f, 18f);
            Station.Path(from, new Vector2(0f, 3f), way);
            Assert.That(way.Count, Is.GreaterThan(1));
            foreach (var p in way) { Assert.That(Station.Walkable(from, p, 0.2f), $"{from} to {p}"); from = p; }
            Assert.That((from - new Vector2(0f, 3f)).magnitude, Is.LessThan(0.01f));
        }

        [Test]
        public void ThreeHitsAreEnough()
        {
            var sim = Alone(4f);
            for (int hit = 0; hit < 3; hit++)
            {
                Aim(sim, 0, Geo.Up(sim.Seats[1].At, 1.2f));
                Run(sim, 1f, Ready);
                sim.Step(Shot, default, Dt);
                Run(sim, Rules.Lining + 0.1f, Ready);
            }
            Assert.That(sim.Seats[1].Health, Is.Zero);
            Assert.That(sim.Outcome, Is.EqualTo(1));
            Assert.That(sim.How, Is.EqualTo(How.Shot));
        }

        [Test]
        public void TheLiningTakesTheNextShot()
        {
            var sim = Alone(3f);
            Aim(sim, 0, Geo.Up(sim.Seats[1].At, 1.2f));
            Run(sim, 1f, Ready);
            sim.Step(Shot, default, Dt); Run(sim, Rules.Again + 0.05f, Ready); sim.Step(Shot, default, Dt);
            Assert.That(sim.Seats[0].Ammo, Is.EqualTo(Rules.Magazine - 2));
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f - Rules.Bullet));
        }

        [Test]
        public void HoldingTheButtonFiresOnce()
        {
            var sim = Alone();
            Run(sim, 2f, Shot);
            Assert.That(sim.Seats[0].Ammo, Is.EqualTo(Rules.Magazine - 1));
        }

        [Test]
        public void AnEmptyGunReloadsByItself()
        {
            var sim = Alone();
            sim.Seats[0].Ammo = 1;
            sim.Step(Fire, default, Dt); sim.Step(default, default, Dt);
            Assert.That(sim.Seats[0].Reload, Is.GreaterThan(0f));
            Run(sim, Rules.ReloadTime + 0.1f);
            Assert.That(sim.Seats[0].Ammo, Is.EqualTo(Rules.Magazine));
        }

        [Test]
        public void StandingStillShootsStraighter()
        {
            var sim = Alone();
            Run(sim, 1.5f, Ready, new Pad { Move = Vector2.up, Hurry = true });
            Assert.That(sim.Seats[0].Stray, Is.LessThan(sim.Seats[1].Stray * 0.4f));
        }

        [Test]
        public void PillarsStopShots()
        {
            var sim = Alone();
            sim.Seats[0].At = new Vector2(Station.PillarX, 3f); sim.Seats[1].At = new Vector2(Station.PillarX, 7.4f);
            Assert.That(Station.Sight(sim.Seats[0].At, sim.Seats[1].At), Is.False);
            sim.Seats[0].Yaw = 0f;
            for (int n = 0; n < 5; n++) { sim.Step(Shot, default, Dt); Run(sim, 0.8f, Ready); }
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f));
        }

        [Test]
        public void StandingStillAndSteadyItGoesWhereOneAims([Values(-0.2f, 0f, 0.2f)] float aside)
        {
            var sim = Alone(12f);
            Aim(sim, 0, Geo.Up(sim.Seats[1].At + new Vector2(aside, 0f), 1.2f));
            Run(sim, 1.2f, Ready);
            Assert.That(sim.Seats[0].Stray, Is.Zero);
            Assert.That(sim.Seats[0].On, Is.EqualTo(1));
            sim.Step(Shot, default, Dt);
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f - Rules.Bullet));
        }

        // ---------------------------------------------------------------- what people make of shots

        static void Shoot(HushSim sim, int times, float every = 0.8f) { for (int n = 0; n < times; n++) { sim.Step(Fire, default, Dt); Run(sim, every); } }

        [Test]
        public void OnlyThoseRightBesideAShotNoticeIt()
        {
            var sim = Alone();
            Aim(sim, 0, new Vector3(-9f, 1f, -3f));
            Person near = Stand(sim, 0, new Vector2(-4f, -4.5f), 0f), far = Stand(sim, 1, new Vector2(-0.5f, -3f), -90f);
            Run(sim, 0.1f);
            Assert.That(far.Sighted(0));
            Shoot(sim, 1, 0.1f);
            Assert.That(near.Noticed[0], Is.EqualTo(1));
            Assert.That(near.Mood, Is.EqualTo(Mood.Curious));
            Assert.That(far.Noticed[0], Is.Zero);
            Assert.That(near.Noticed[1], Is.Zero);
            Assert.That(sim.Seats[0].Heat, Is.Zero, "a shot alone fills nothing");
        }

        [Test]
        public void EveryShotMakesThemLookFurther()
        {
            var sim = Alone();
            Aim(sim, 0, new Vector3(-9f, 1f, -3f));
            var p = Stand(sim, 0, new Vector2(-4f, -4.5f), 0f);
            bool Sees() { p.Mood = Mood.Calm; p.At = new Vector2(-5f, -3f - Rules.SeeFar - 1f); p.Yaw = p.Gaze = 0f; Run(sim, 0.06f); return p.Sighted(0); }
            Assert.That(Sees(), Is.False);
            p.At = new Vector2(-4f, -4.5f);
            Shoot(sim, 1, 0.05f);
            Assert.That(Sees(), Is.True);
        }

        [Test]
        public void TheyForgetAfterAWhile()
        {
            var sim = Alone();
            Aim(sim, 0, new Vector3(-9f, 1f, -3f));
            var p = Stand(sim, 0, new Vector2(-4f, -4.5f), 0f);
            Shoot(sim, 2);
            Assert.That(p.Noticed[0], Is.EqualTo(2));
            Run(sim, Rules.CalmTime * 2f + 0.5f);
            Assert.That(p.Noticed[0], Is.Zero);
        }

        /// <summary>Somebody beside the first player, and a guard further up the platform.</summary>
        static HushSim Told(out Person witness, out Person guard)
        {
            var sim = Alone();
            sim.Seats[1].At = new Vector2(5f, 20f);
            Aim(sim, 0, new Vector3(-9f, 1f, -3f));
            witness = Stand(sim, 0, new Vector2(-4f, -4.5f), 0f);
            guard = Stand(sim, Rules.Sitters, new Vector2(-4.5f, 9f), 0f);
            guard.Police = true;
            Shoot(sim, 2);
            Assert.That(sim.Seats[0].Tell, Is.EqualTo(Tell.None));
            guard.Sits = false;
            Shoot(sim, 1, 0.1f);
            Assert.That(witness.Mood, Is.EqualTo(Mood.Telling));
            Assert.That(sim.Seats[0].Tell, Is.EqualTo(Tell.Fetching));
            return sim;
        }

        [Test]
        public void TheThirdShotFetchesAGuardWhoFindsWhoeverStays()
        {
            var sim = Told(out _, out var guard);
            var spot = sim.Seats[0].At;
            for (int n = 0; n < 60 * 25 && sim.Outcome == 0; n++) sim.Step(default, default, Dt);
            Assert.That(sim.How, Is.EqualTo(How.Caught));
            Assert.That(sim.Outcome, Is.EqualTo(2));
            Assert.That((guard.At - spot).magnitude, Is.LessThan(Rules.Area));
        }

        [Test]
        public void WhoeverLeavesTheAreaIsNotFound()
        {
            var sim = Told(out var witness, out var guard);
            sim.Seats[0].Yaw = 180f; sim.Seats[0].Pitch = 0f;
            bool searched = false;
            for (int n = 0; n < 60 * 28 && !Told(sim, Happening.GivenUp); n++)
            {
                sim.Step(new Pad { Move = (sim.Seats[0].At - sim.Seats[0].Spot).magnitude < Rules.Area + 1f ? Vector2.up : Vector2.zero }, default, Dt);
                searched |= sim.Seats[0].Tell == Tell.Searching;
            }
            Assert.That(searched);
            Assert.That(Told(sim, Happening.GivenUp));
            Assert.That(sim.Outcome, Is.Zero);
            Assert.That(sim.Seats[0].Heat, Is.LessThan(0.1f));
            Assert.That(sim.Seats[0].Tell, Is.EqualTo(Tell.None));
            Assert.That(new[] { witness.Mood, guard.Mood }, Has.None.EqualTo(Mood.Telling));
        }

        // ---------------------------------------------------------------- the quiet way

        static HushSim Behind()
        {
            var sim = Alone();
            sim.Seats[0].At = sim.Seats[1].At - new Vector2(0f, 0.9f); sim.Seats[1].Yaw = 0f;
            Run(sim, 0.05f);
            return sim;
        }

        [Test]
        public void AKnifeFromBehindEndsIt()
        {
            var sim = Behind();
            Assert.That(sim.Seats[0].Sneak, Is.EqualTo(2));
            Assert.That(sim.Seats[1].Sneak, Is.Zero);
            sim.Step(Fire, default, Dt);
            Assert.That(sim.Outcome, Is.Zero, "they still have a moment");
            Run(sim, Rules.SneakTime + 0.05f);
            Assert.That(sim.Outcome, Is.EqualTo(1));
            Assert.That(sim.How, Is.EqualTo(How.Quiet));
            Assert.That(sim.Seats[0].Ammo, Is.EqualTo(Rules.Magazine));
        }

        [Test]
        public void WhoeverTurnsRoundOrRunsLives([Values] bool runs)
        {
            var sim = Behind();
            sim.Step(Fire, default, Dt); Run(sim, 0.1f);
            if (runs) Run(sim, 0.4f, default, new Pad { Move = Vector2.up, Hurry = true });
            else { sim.Step(default, new Pad { Look = new Vector2(180f, 0f) }, Dt); Run(sim, 0.4f); }
            Assert.That(sim.Outcome, Is.Zero);
            Assert.That(Told(sim, Happening.SneakMiss));
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f));
        }

        [Test]
        public void NotInFrontOfAnybodyAndNotFromTheFront()
        {
            var sim = Behind();
            Stand(sim, 1, sim.Seats[0].At + new Vector2(3f, 0f), -90f);
            Run(sim, 0.1f);
            Assert.That(sim.Seats[0].Sneak, Is.EqualTo(1));
            sim.Step(Fire, default, Dt);
            Assert.That(sim.Seats[0].Act, Is.EqualTo(Act.None));
            sim = Behind();
            sim.Seats[1].Yaw = 180f;
            Run(sim, 0.1f);
            Assert.That(sim.Seats[0].Sneak, Is.Zero);
        }

        // ---------------------------------------------------------------- the rest of the platform

        [Test]
        public void NobodySeesThroughPillarsOrOtherPeople()
        {
            var sim = Alone();
            sim.Seats[0].At = new Vector2(Station.PillarX, 7f);
            var p = Stand(sim, 1, new Vector2(Station.PillarX, 3f), 0f);
            Run(sim, 0.1f);
            Assert.That(p.Sighted(0), Is.False);
            sim.Seats[0].At = new Vector2(-5f, 0f); sim.Seats[1].At = new Vector2(5f, 18f);
            p.At = new Vector2(-5f, 4f); p.Gaze = p.Yaw = 180f;
            Run(sim, 0.1f);
            Assert.That(p.Sighted(0), Is.True);
            var between = Stand(sim, 3, new Vector2(-5f, 2f), 0f);
            between.Sits = false; // somebody on a bench is too low to hide anybody
            Run(sim, 0.05f);
            Assert.That(p.Sighted(0), Is.False);
        }

        [Test]
        public void ATrainDrownsTheShot()
        {
            var sim = Alone();
            Run(sim, sim.Passing[0] + 1.5f);
            Assert.That(sim.Loud);
            Stand(sim, 0, new Vector2(-1.8f, -3f), -90f);
            sim.Step(Fire, default, Dt);
            Assert.That(sim.Seats[0].Ammo, Is.EqualTo(Rules.Magazine - 1));
            Assert.That(sim.Seats[0].Heat, Is.Zero);
            Assert.That(sim.Crowd.All[0].Noticed[0], Is.Zero);
        }

        [Test]
        public void HittingABystanderCostsAlmostHalf()
        {
            var sim = Alone();
            var p = Stand(sim, 0, new Vector2(-5f, -0.5f), 0f);
            Aim(sim, 0, Geo.Up(p.At, 1.0f));
            Run(sim, 1f, Ready);
            sim.Step(Shot, default, Dt);
            Assert.That(Told(sim, Happening.HitInnocent));
            Assert.That(p.Mood, Is.EqualTo(Mood.Hurt));
            Assert.That(sim.Seats[0].Heat, Is.GreaterThanOrEqualTo(Rules.InnocentHit));
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f));
        }

        [Test]
        public void ABrokenLampTurnsHeadsToTheRival()
        {
            var sim = Alone();
            int lamp = System.Array.FindIndex(Station.Fixtures, f => f.x < 0f && f.z > 2f);
            sim.Seats[0].At = new Vector2(-4.9f, -5f); sim.Seats[1].At = Geo.Flat(Station.Fixtures[lamp]) + new Vector2(0f, 0.5f);
            var p = Stand(sim, 0, new Vector2(-4.9f, 9f), 90f);
            p.Yaw = 180f; p.Gaze = 90f;
            Aim(sim, 0, Station.Fixtures[lamp]);
            Assert.That(sim.Under(0, out _, out int which), Is.EqualTo(3));
            Assert.That(which, Is.EqualTo(lamp));
            for (int n = 0; n < 6 && !Told(sim, Happening.Smash); n++) { Aim(sim, 0, Station.Fixtures[lamp]); Run(sim, 1.2f, Ready); sim.Step(Shot, default, Dt); }
            Assert.That(sim.Broken >> lamp & 1, Is.EqualTo(1));
            Assert.That(p.Mood, Is.EqualTo(Mood.Curious));
            Assert.That(sim.Seats[1].Heat, Is.GreaterThan(sim.Seats[0].Heat));
        }

        [Test]
        public void AFullBarMeansCaught()
        {
            var sim = Alone();
            sim.Seats[0].Heat = 0.999f;
            Stand(sim, 1, new Vector2(-5f, 0f), 180f);
            Run(sim, 0.4f, new Pad { Move = Vector2.right, Hurry = true });
            Assert.That(sim.Outcome, Is.EqualTo(2));
            Assert.That(sim.How, Is.EqualTo(How.Caught));
            Assert.That(Told(sim, Happening.Caught));
        }

        [Test]
        public void AttentionFadesWhenNothingHappens()
        {
            var sim = Alone();
            sim.Seats[0].Heat = 0.5f;
            Run(sim, 6f, new Pad { Move = Vector2.up });
            Assert.That(sim.Seats[0].Heat, Is.LessThan(0.35f));
        }

        [Test]
        public void PressingAWoundMendsPartOfIt()
        {
            var sim = Alone();
            sim.Seats[0].Health = 66f; sim.Seats[0].Bleeding = true;
            Run(sim, Rules.PressTime + 0.1f, new Pad { Press = true, Move = Vector2.up });
            Assert.That(sim.Seats[0].Bleeding, Is.False);
            Assert.That(sim.Seats[0].Health, Is.EqualTo(66f + Rules.Mend));
            Assert.That(sim.Seats[0].At.y, Is.EqualTo(-3f).Within(0.3f));
        }

        [Test]
        public void EverybodyGetsOnTheTrain()
        {
            var sim = new HushSim(3);
            sim.Seats[0].Health = 20f;
            Run(sim, Rules.StationSeconds + Rules.BoardingSeconds + 0.1f);
            Assert.That(sim.Outcome, Is.Zero);
            Assert.That(sim.Phase, Is.EqualTo(Phase.Train));
            Assert.That(sim.Seats[0].Health, Is.EqualTo(Rules.AtLeast));
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f));
        }

        // ---------------------------------------------------------------- the train

        static readonly Pad Cut = new Pad { Fire = true }, Guard = new Pad { Ready = true };

        /// <summary>One press, and then whatever is left of the time.</summary>
        static void Tap(HushSim sim, float seconds, Pad other = default) { Run(sim, 0.1f, Cut, other); Run(sim, seconds - 0.1f, default, other); }

        [Test]
        public void ACutIsSmall()
        {
            var sim = Ride();
            Tap(sim, 0.6f);
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f - Rules.CutHurt));
        }

        [Test]
        public void HoldingTheButtonCutsOnce()
        {
            var sim = Ride();
            Run(sim, 2f, Cut);
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f - Rules.CutHurt));
        }

        [Test]
        public void CutsFollowOnEachOtherAndThenTheyNeedARest()
        {
            var sim = Ride();
            int most = 0;
            for (int n = 0; n < 60 && sim.Seats[0].Flurry < Rules.Flurry; n++) sim.Step(n % 6 < 3 ? Cut : default, default, Dt);
            Assert.That(sim.Seats[0].Flurry, Is.EqualTo(Rules.Flurry));
            bool first = sim.Seats[0].Left;
            for (int n = 0; n < 34; n++) { sim.Step(n % 6 < 3 ? Cut : default, default, Dt); most = Mathf.Max(most, sim.Seats[0].Flurry); if (sim.Seats[0].Act == Act.Cut && sim.Seats[0].Flurry == Rules.Flurry) Assert.That(sim.Seats[0].Left, Is.EqualTo(first)); }
            Assert.That(most, Is.EqualTo(Rules.Flurry));
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f - Rules.CutHurt * 3f));
        }

        [Test]
        public void AGuardStopsACut()
        {
            var sim = Ride();
            Run(sim, 0.4f, default, Guard);
            Tap(sim, 0.45f, Guard);
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f));
            Assert.That(sim.Seats[0].Act, Is.EqualTo(Act.Recoil));
            Assert.That(Told(sim, Happening.Blocked));
        }

        [Test]
        public void AGuardWithoutBreathGivesWay()
        {
            var sim = Ride();
            Run(sim, 0.4f, default, Guard);
            sim.Seats[1].Breath = Rules.BlockCost;
            Tap(sim, 0.4f, Guard);
            Assert.That(Told(sim, Happening.Broken));
            Assert.That(sim.Seats[1].Act, Is.EqualTo(Act.Stagger));
            Tap(sim, 0.5f, Guard);
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f - Rules.CutHurt * Rules.FreeHurt));
        }

        [Test]
        public void AGuardAtTheLastMomentTurnsTheKnifeAside()
        {
            var sim = Ride();
            Tap(sim, 0.2f); Run(sim, 0.12f, default, Guard);
            Assert.That(Told(sim, Happening.Parried));
            Assert.That(sim.Seats[0].Act, Is.EqualTo(Act.Stagger));
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f));
        }

        [Test]
        public void SlippingAsideMakesACutMiss()
        {
            var sim = Ride();
            Tap(sim, 0.15f);
            Run(sim, 0.5f, default, new Pad { Hurry = true, Move = Vector2.down });
            Assert.That(sim.Seats[1].Health, Is.EqualTo(100f));
        }

        [Test]
        public void TwoCutsAtOnceMeet()
        {
            var sim = Ride();
            Run(sim, 0.4f, Cut, Cut);
            Assert.That(Told(sim, Happening.Clash));
            Assert.That(sim.Seats[0].Health + sim.Seats[1].Health, Is.EqualTo(200f));
        }

        [Test]
        public void TheCarriageIsPackedButNobodyStandsInAnybody()
        {
            var all = Carriage.Riders;
            Assert.That(all.Length, Is.InRange(40, Rules.People - Rules.Police));
            for (int i = 0; i < all.Length; i++)
            {
                Assert.That(Mathf.Abs(all[i].At.x) < Carriage.HalfWidth && Mathf.Abs(all[i].At.y) < Carriage.HalfLength - 0.2f, $"{all[i].At}");
                for (int j = 0; j < i; j++) Assert.That((all[i].At - all[j].At).magnitude, Is.GreaterThan(0.42f), $"{all[i].At} and {all[j].At}");
                for (float y = -Carriage.FightHalf; y <= Carriage.FightHalf; y += 0.1f)
                    for (int side = -1; side < 2; side += 2) Assert.That((all[i].At - Carriage.Settle(new Vector2(side, y))).magnitude, Is.GreaterThan(0.5f), $"{all[i].At} leaves no room at {y}");
            }
        }

        [Test]
        public void TheyStayInTheCarriageAndApart()
        {
            var sim = Ride();
            var dice = new System.Random(4);
            Pad a = default, b = default;
            for (int n = 0; n < 30 * 60; n++)
            {
                if (n % 12 == 0) { a = Wild(dice); b = Wild(dice); }
                sim.Seats[0].Health = sim.Seats[1].Health = 100f;
                sim.Step(a, b, Dt);
                foreach (var s in sim.Seats) Assert.That(Mathf.Abs(s.At.x) <= Carriage.Room(s.At.y) + 1e-3f && Mathf.Abs(s.At.y) <= Carriage.FightHalf + 1e-3f, $"{s.At}");
                Assert.That((sim.Seats[0].At - sim.Seats[1].At).magnitude, Is.GreaterThan(Rules.Apart - 0.12f));
            }
        }

        static Pad Wild(System.Random dice) => new Pad { Move = new Vector2((float)dice.NextDouble() * 2f - 1f, (float)dice.NextDouble() * 2f - 1f), Fire = dice.Next(3) == 0, Ready = dice.Next(4) == 0, Hurry = dice.Next(4) == 0 };

        [Test]
        public void TheNextStopEndsIt()
        {
            var sim = Ride();
            sim.Seats[1].Health = 60f;
            Run(sim, Rules.TrainSeconds);
            Assert.That(sim.Outcome, Is.EqualTo(1));
            Assert.That(sim.How, Is.EqualTo(How.NextStop));
        }

        // ---------------------------------------------------------------- bots

        [Test]
        public void BotsFinishWhatTheyStart([Values(0f, 0.5f, 1f)] float skill)
        {
            int trains = 0;
            for (int g = 0; g < 6; g++)
            {
                var sim = new HushSim(g);
                Brain a = new Brain(sim, 0, skill, g), b = new Brain(sim, 1, skill, g + 50);
                while (sim.Outcome == 0) { sim.Step(a.Think(Dt), b.Think(Dt), Dt); Assert.That(sim.Time, Is.LessThan(Rules.Seconds + 1f)); }
                if (sim.Phase == Phase.Train) trains++;
            }
            Assert.That(trains, Is.GreaterThan(0));
        }

        [Test]
        public void AGoodBotBeatsABadOne()
        {
            int won = 0;
            for (int g = 0; g < 14; g++)
            {
                var sim = new HushSim(g);
                Brain a = new Brain(sim, 0, 1f, g), b = new Brain(sim, 1, 0f, g + 50);
                while (sim.Outcome == 0) sim.Step(a.Think(Dt), b.Think(Dt), Dt);
                if (sim.Outcome == 1) won++;
            }
            Assert.That(won, Is.GreaterThanOrEqualTo(9));
        }
    }
}
