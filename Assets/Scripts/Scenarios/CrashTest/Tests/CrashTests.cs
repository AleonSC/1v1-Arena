using System.Linq;
using Crash.Sim;
using NUnit.Framework;
using UnityEngine;
using Pose = Crash.Sim.Pose;

namespace Crash.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class CrashTests
    {
        const float Dt = 1f / 60f;

        static void Run(CrashSim sim, float seconds, Pad a = default, Pad b = default)
        {
            for (float t = 0f; t < seconds; t += Dt) sim.Step(a, b, Dt);
        }

        /// <summary>The two of them face to face in the middle, this far apart.</summary>
        static CrashSim FaceToFace(float gap, int seed = 1)
        {
            var sim = new CrashSim(seed);
            sim.Fighters[0].At = new Vector2(-gap * 0.5f, 0f);
            sim.Fighters[1].At = new Vector2(gap * 0.5f, 0f);
            Run(sim, 0.4f);
            return sim;
        }

        static void PointAt(CrashSim sim, int who, Vector3 at)
        {
            var f = sim.Fighters[who];
            for (int i = 0; i < 3; i++)
            {
                var way = at - sim.Poses[who].Eye;
                f.AimYaw = Geo.YawOf(way); f.AimPitch = Geo.PitchOf(way);
                f.Yaw += Beyond(Mathf.DeltaAngle(f.Yaw, f.AimYaw), Rules.HardX); f.Pitch += Beyond(f.AimPitch - f.Pitch, Rules.HardY);
                f.KnifeOff = f.ShieldOff = Vector2.zero;
                sim.Poses[who].Take(f, sim.Time);
            }
        }

        /// <summary>The view only turns as far as it has to.</summary>
        static float Beyond(float off, float hard) => off > hard ? off - hard : off < -hard ? off + hard : 0f;

        static bool Find(CrashSim sim, Happening kind, out Moment found, int since = 0)
        {
            for (int n = Mathf.Max(since, sim.MomentCount - CrashSim.Kept); n < sim.MomentCount; n++)
                if (sim.Moments[n % CrashSim.Kept].Kind == kind) { found = sim.Moments[n % CrashSim.Kept]; return true; }
            found = default;
            return false;
        }

        static string Story(CrashSim sim, int since) => string.Join(", ", Enumerable.Range(since, sim.MomentCount - since).Select(n => sim.Moments[n % CrashSim.Kept]).Select(m => $"{m.Kind} {m.Who} {m.What} at {m.At}"));

        [Test]
        public void TheKnifeGoesInWhereItWasClicked([Values(0, 1, 2, 3, 4, 5, 6)] int part, [Values(0.95f, 1.1f)] float gap, [Values(false, true)] bool low)
        {
            if (gap > 1f && !low && Rules.IsLeg(part)) return; // see below
            var sim = FaceToFace(gap);
            Run(sim, 0.4f, new Pad { Crouch = low });
            PointAt(sim, 0, sim.Poses[1].Middle(part));
            var see = CrashSim.Under(sim.Fighters, sim.Poses, sim.Time, 0);
            // From down there, an arm may be in front of the chest.
            if (!low) Assert.AreEqual(part, see.Part, "what the ring is on");
            Assert.GreaterOrEqual(see.Part, 0);
            Assert.IsTrue(see.Reach, "within reach");
            int before = sim.MomentCount;
            sim.Step(new Pad { Fire = true, Crouch = low }, default, Dt);
            Run(sim, 0.45f, new Pad { Crouch = low });
            Assert.IsTrue(Find(sim, Happening.Stab, out var hit, before), "it should have hit, but: " + Story(sim, before));
            Assert.AreEqual(1, hit.Who);
            Assert.AreEqual(see.Part, hit.What);
            Assert.Less((hit.At - see.At).magnitude, 0.05f, "how far from where it was clicked");
        }

        /// <summary>Turns the mouse so that someone points at a place.</summary>
        static Pad LookingAt(CrashSim sim, int who, Vector3 at, Vector2 move)
        {
            var f = sim.Fighters[who];
            var way = at - sim.Poses[who].Eye;
            return new Pad { Move = move, Look = new Vector2(Mathf.DeltaAngle(f.AimYaw, Geo.YawOf(way)), Geo.PitchOf(way) - f.AimPitch) };
        }

        static readonly Vector2 Stay = Vector2.zero, In = new Vector2(0f, 1f), Away = new Vector2(0f, -1f), Left = new Vector2(-1f, 0f), Right = new Vector2(1f, 0f);

        [Test]
        public void ARedRingMeansAHitAlsoOnTheMove()
        {
            int red = 0;
            foreach (var (mine, theirs) in new[] { (Stay, Left), (Stay, Right), (Left, Stay), (Right, Stay), (Left, Left), (Left, Right), (In, Stay), (Stay, In), (In, Away) })
                foreach (float gap in new[] { 0.8f, 0.95f, 1.1f })
                    for (int part = 0; part < 7; part++)
                    {
                        var sim = FaceToFace(gap);
                        void Go(bool fire)
                        {
                            Pad a = LookingAt(sim, 0, sim.Poses[1].Middle(part), mine), b = LookingAt(sim, 1, sim.Poses[0].Middle((int)Part.Chest), theirs);
                            if (fire) { a.Fire = true; a.Look = Vector2.zero; }
                            sim.Step(a, b, Dt);
                        }
                        for (int i = 0; i < 10; i++) Go(false);
                        var see = CrashSim.Under(sim.Fighters, sim.Poses, sim.Time, 0);
                        if (see.Part < 0 || !see.Reach) continue;
                        red++;
                        int before = sim.MomentCount;
                        Go(true);
                        for (int i = 0; i < 24; i++) Go(false);
                        string what = $"{Rules.PartNames[part]}, gap {gap}, I go {mine}, they go {theirs}: ";
                        Assert.IsTrue(Find(sim, Happening.Stab, out _, before) || Find(sim, Happening.Beat, out _, before), what + Story(sim, before));
                        Assert.IsFalse(Find(sim, Happening.Whiff, out _, before), what + "a hit isn't a miss as well");
                    }
            Assert.Greater(red, 90, "how often the ring was red");
        }

        [Test]
        public void UpCloseTheKnifeStillPointsAhead([Values(0, 1, 2, 3, 4)] int part)
        {
            var sim = FaceToFace(0.6f);
            Assert.Less(sim.Fighters[0].In(sim.Poses[0].Tip).z, 0.55f, "it's held back");
            PointAt(sim, 0, sim.Poses[1].Middle(part));
            int before = sim.MomentCount;
            sim.Step(new Pad { Fire = true, Move = In }, default, Dt);
            for (int i = 0; i < 20; i++)
            {
                Assert.Greater(sim.Fighters[0].Blade.z, 0.3f);
                sim.Step(new Pad { Move = In }, default, Dt);
            }
            Assert.IsTrue(Find(sim, Happening.Stab, out _, before), Story(sim, before));
        }

        [Test]
        public void AClickALittleEarlyStillCounts()
        {
            var sim = new CrashSim(1);
            sim.Step(new Pad { Fire = true }, default, Dt);
            while (sim.Fighters[0].Stage != Stage.Back) sim.Step(default, default, Dt);
            int before = sim.MomentCount;
            sim.Step(new Pad { Fire = true }, default, Dt);
            Run(sim, 0.5f);
            Assert.IsTrue(Find(sim, Happening.Jab, out _, before));
            Run(sim, 0.5f);
            before = sim.MomentCount;
            Run(sim, 1f);
            Assert.IsFalse(Find(sim, Happening.Jab, out _, before), "but only once");
        }

        [Test]
        public void TheJoinerHitsWhatWasOnTheirScreen([Values(false, true)] bool told)
        {
            const int late = 9; // steps
            var sim = FaceToFace(0.95f);
            var chest = sim.Poses[0].Middle((int)Part.Chest);
            float seen = sim.Time;
            // By the time the click arrives, they are somewhere else.
            Run(sim, late * Dt - 0.001f, new Pad { Move = Right });
            PointAt(sim, 1, chest);
            int before = sim.MomentCount;
            sim.Step(default, new Pad { Fire = true, Saw = told ? seen : 0f }, Dt);
            Run(sim, 0.4f);
            Assert.AreEqual(told, Find(sim, Happening.Stab, out var hit, before) && hit.What == (int)Part.Chest, Story(sim, before));
        }

        [Test]
        public void ShinsAreOutOfReachUnlessYouCrouch()
        {
            foreach (bool low in new[] { false, true })
            {
                var sim = FaceToFace(1.15f);
                Run(sim, 0.4f, new Pad { Crouch = low });
                PointAt(sim, 0, sim.Poses[1].To[(int)Bone.ShinL] + Vector3.up * 0.06f);
                Assert.AreEqual(low, CrashSim.Under(sim.Fighters, sim.Poses, sim.Time, 0).Reach);
            }
        }

        [Test]
        public void AShieldInTheWayStopsIt([Values(0, 1, 2, 3, 5, 6)] int part)
        {
            var sim = FaceToFace(1.05f);
            var guard = new Pad { Aim = true, Crouch = Rules.IsLeg(part) }; // low jabs are met low
            // The other one sees where it's going, and keeps the shield in between.
            Vector3 Knife()
            {
                Vector3 from = sim.Poses[0].Grip, to = sim.Poses[1].Middle(part), eye = sim.Poses[1].Eye;
                float t = 0f;
                while (t < 1f && (Geo.Flat(Vector3.Lerp(from, to, t)) - Geo.Flat(eye)).magnitude > 0.42f) t += 0.02f;
                return Vector3.Lerp(from, to, t);
            }
            for (int i = 0; i < 40; i++) { PointAt(sim, 1, Knife()); sim.Step(default, guard, Dt); }
            PointAt(sim, 0, sim.Poses[1].Middle(part));
            int before = sim.MomentCount;
            sim.Step(new Pad { Fire = true }, guard, Dt);
            while (sim.Fighters[0].Stage == Stage.Windup) { PointAt(sim, 1, Knife()); sim.Step(default, guard, Dt); }
            Run(sim, 0.3f, default, guard);
            Assert.IsTrue(Find(sim, Happening.Block, out var block, before), "it should have been blocked, but: " + Story(sim, before));
            Assert.AreEqual(1, block.Who);
            Assert.AreEqual(1f, sim.Fighters[1].Vitals);
            Assert.Less(sim.Fighters[1].Stamina, 1f);
        }

        [Test]
        public void AKnifeStopsAKnife()
        {
            var sim = FaceToFace(1.1f);
            PointAt(sim, 0, sim.Poses[1].Middle((int)Part.Chest));
            int before = sim.MomentCount;
            sim.Step(new Pad { Fire = true }, default, Dt);
            Run(sim, 0.08f);
            PointAt(sim, 1, Vector3.Lerp(sim.Poses[0].Heel, sim.Poses[0].Tip, 0.7f));
            Assert.IsTrue(CrashSim.Under(sim.Fighters, sim.Poses, sim.Time, 1).Knife, "the ring is on the knife");
            sim.Step(default, new Pad { Fire = true }, Dt);
            Run(sim, 0.4f);
            Assert.IsTrue(Find(sim, Happening.Clash, out _, before) || Find(sim, Happening.Beat, out _, before), "the knives should have met");
            Assert.AreEqual(1f, sim.Fighters[1].Vitals);
        }

        [Test]
        public void ThreeStabsAreTheEndOfALimb()
        {
            for (int part = 3; part < 7; part++)
            {
                var sim = FaceToFace(0.95f);
                for (int n = 1; n <= 3; n++)
                {
                    Assert.Less(sim.Fighters[1].Hurt(part), 1f);
                    Assert.AreEqual((n - 1) * Rules.LimbHurt, sim.Fighters[1].Hurt(part), 0.01f, Rules.PartNames[part]);
                    sim.Fighters[0].At = new Vector2(-0.48f, 0f); sim.Fighters[1].At = new Vector2(0.48f, 0f);
                    Run(sim, 0.1f);
                    PointAt(sim, 0, sim.Poses[1].Middle(part));
                    sim.Step(new Pad { Fire = true }, default, Dt);
                    Run(sim, 0.9f);
                }
                var f = sim.Fighters[1];
                Assert.AreEqual(1f, f.Hurt(part), Rules.PartNames[part]);
                Assert.AreEqual(Rules.IsLeg(part), f.HasShield, "a lost arm costs the shield");
                Assert.AreEqual(part == (int)Part.ArmR ? -1 : 1, f.KnifeHand, "the knife changes hands");
            }
        }

        static float Pace(CrashSim sim, Pad pad, float seconds = 1f)
        {
            var from = sim.Fighters[0].At;
            Run(sim, seconds, pad);
            return (sim.Fighters[0].At - from).magnitude / seconds;
        }

        [Test]
        public void SprintingIsALittleFasterForALittleWhile()
        {
            var sim = new CrashSim(1);
            sim.Fighters[0].At = new Vector2(-6f, 0f); sim.Fighters[1].At = new Vector2(6f, 4f);
            var walk = new Pad { Move = Vector2.up };
            Run(sim, 0.3f, walk);
            float slow = Pace(sim, walk);
            walk.Sprint = true;
            float fast = Pace(sim, walk);
            Assert.Greater(fast, slow * 1.15f);
            Assert.Less(fast, slow * 1.4f);
            Run(sim, 1.2f, walk);
            Assert.IsFalse(sim.Fighters[0].Sprinting, "out of breath");
        }

        [Test]
        public void HurtLegsLimpAndHurtArmsShake()
        {
            float last = 99f;
            foreach (var (right, left) in new[] { (0f, 0f), (0.34f, 0f), (0.68f, 0f), (1f, 0f), (1f, 1f) })
            {
                var sim = new CrashSim(1);
                sim.Fighters[0].At = new Vector2(-5f, 0f); sim.Fighters[1].At = new Vector2(6f, 4f);
                sim.Fighters[0].LegR = right; sim.Fighters[0].LegL = left;
                Run(sim, 0.3f, new Pad { Move = Vector2.up });
                float pace = Pace(sim, new Pad { Move = Vector2.up }, 1.5f);
                Assert.Less(pace, last - 0.1f);
                Assert.Greater(pace, 0.25f);
                last = pace;
            }
            float steady = 0f;
            foreach (float hurt in new[] { 0f, 0.34f, 0.68f })
            {
                var sim = new CrashSim(1);
                sim.Fighters[0].ArmR = hurt;
                float most = 0f;
                for (float t = 0f; t < 8f; t += Dt) { sim.Step(default, default, Dt); most = Mathf.Max(most, sim.Fighters[0].KnifeOff.magnitude); }
                Assert.Greater(most, steady * 1.5f);
                steady = most;
            }
        }

        [Test]
        public void PosesStayInOnePiece()
        {
            var sim = new CrashSim(3);
            Brain a = new Brain(sim, 0, 0.6f, 1), b = new Brain(sim, 1, 0.6f, 2);
            var length = new float[2, Pose.Bones];
            for (int n = 0; n < 60 * 40; n++)
            {
                sim.Step(sim.Outcome == 0 ? a.Think(Dt) : default, sim.Outcome == 0 ? b.Think(Dt) : default, Dt);
                for (int i = 0; i < 2; i++)
                {
                    var p = sim.Poses[i];
                    for (int k = 0; k < Pose.Bones; k++)
                    {
                        float m = (p.To[k] - p.From[k]).magnitude;
                        if (n == 0) length[i, k] = m;
                        Assert.AreEqual(length[i, k], m, 0.004f, ((Bone)k).ToString());
                    }
                }
            }
        }

        [Test]
        public void TheComputerFinishesItsFights()
        {
            int limbs = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var sim = new CrashSim(seed);
                Brain a = new Brain(sim, 0, 0.5f, seed * 7), b = new Brain(sim, 1, 0.5f, seed * 13);
                while (sim.Outcome == 0) sim.Step(a.Think(Dt), b.Think(Dt), Dt);
                Assert.Greater(sim.Time, 5f);
                limbs += sim.Fighters.Sum(f => new[] { f.ArmR, f.ArmL, f.LegR, f.LegL }.Count(h => h >= 1f));
            }
            Assert.Greater(limbs, 10, "limbs lost in twenty fights");
        }
    }
}
