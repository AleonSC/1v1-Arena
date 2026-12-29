using NUnit.Framework;
using Ships.Sim;
using UnityEngine;

namespace Ships.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class ShipTests
    {
        const float Dt = 1f / 60f;
        static readonly Pad Hold = new Pad { Fire = true }, Take = new Pad { Use = true }, Switch = new Pad { Swap = true };

        static void Run(ShipSim sim, float seconds, Pad a = default, Pad b = default)
        {
            for (float t = 0f; t < seconds - Dt * 0.5f; t += Dt) sim.Step(a, b, Dt);
        }

        /// <summary>Side by side, both sailing north and going nowhere, clear of the rocks. Player 1's starboard guns face the rival.</summary>
        static ShipSim Alongside(float gap = 30f, int seed = 1)
        {
            var sim = new ShipSim(seed);
            var at = Clear(gap);
            for (int i = 0; i < 2; i++)
            {
                var s = sim.Ships[i];
                s.At = at + new Vector2(i == 0 ? -gap * 0.5f : gap * 0.5f, 0f);
                s.Yaw = s.Speed = s.Sail = s.SailWant = 0f;
            }
            return sim;
        }

        static Vector2 Clear(float gap)
        {
            for (float y = -80f; y <= 80f; y += 4f)
            {
                bool free = true;
                foreach (var r in Sea.Rocks)
                    if (Mathf.Abs(r.At.y - y) < r.Radius + 12f && Mathf.Abs(r.At.x) < r.Radius + gap * 0.5f + 8f) free = false;
                if (free) return new Vector2(0f, y);
            }
            Assert.Fail("no open sea");
            return default;
        }

        static void Man(ShipSim sim, int who, Post post) { sim.Ships[who].Post = post; if (post != Post.Deck) sim.Ships[who].Spot = Hull.Stand(post); }

        static int Told(ShipSim sim, Happening kind)
        {
            int n = 0;
            for (int i = Mathf.Max(0, sim.MomentCount - ShipSim.Kept); i < sim.MomentCount; i++) if (sim.Moments[i % ShipSim.Kept].Kind == kind) n++;
            return n;
        }

        /// <summary>Points a gun so that its shot comes down between the gun ports of the rival's side, then fires.</summary>
        static void ShootAt(ShipSim sim, float height = 0.6f)
        {
            Man(sim, 0, Post.StarboardFore);
            var s = sim.Ships[0];
            float far = (sim.Ships[1].At - s.At).magnitude - Hull.Beam - Hull.Guns[3].x, time = far / Rules.ShotSpeed;
            s.LookYaw = 90f + Mathf.Atan2(Hull.Guns[3].z - 0.8f, far) * Mathf.Rad2Deg;
            s.LookPitch = Mathf.Atan2(height - Hull.Guns[3].y + 0.5f * Rules.Gravity * time * time, far) * Mathf.Rad2Deg;
            Run(sim, 0.6f);
            Run(sim, Dt, Hold);
            Run(sim, time + 0.4f);
        }

        // ---------------------------------------------------------------- one pair of hands

        [Test]
        public void NobodySteersAndShootsAtOnce()
        {
            var sim = Alongside();
            Man(sim, 0, Post.Wheel);
            Run(sim, 0.5f, new Pad { Move = Vector2.right, Fire = true });
            Assert.Greater(sim.Ships[0].Rudder, 0.4f);
            Assert.AreEqual(0, Told(sim, Happening.Shot), "no guns at the wheel");

            sim = Alongside();
            Man(sim, 0, Post.StarboardAft);
            Run(sim, 0.5f, new Pad { Move = Vector2.one, Fire = true });
            Assert.AreEqual(1, Told(sim, Happening.Shot));
            Assert.AreEqual(0f, sim.Ships[0].Rudder, "no wheel at the guns");
            Assert.AreEqual(0f, sim.Ships[0].SailWant);
        }

        [Test]
        public void TheWheelStaysWhereItIsLeft()
        {
            var sim = Alongside();
            Run(sim, 0.5f, new Pad { Move = Vector2.right });
            float rudder = sim.Ships[0].Rudder;
            Run(sim, 0.1f, Take);
            Assert.AreEqual(Post.Deck, sim.Ships[0].Post);
            Run(sim, 1f, new Pad { Move = Vector2.down });
            Assert.AreEqual(rudder, sim.Ships[0].Rudder);
        }

        [Test]
        public void ASailorWalksFromTheWheelToEveryGun([Values(0, 1, 2, 3)] int gun)
        {
            var sim = Alongside();
            var s = sim.Ships[0];
            Run(sim, Dt, Take);
            var post = (Post)((int)Post.PortAft + gun);
            var stand = Hull.Stand(post);
            float side = Mathf.Sign(stand.x);
            float took = 0f;
            // Round the wheel, down the stairs and along the waist.
            foreach (var to in new[] { new Vector2(side * 1.05f, -4.9f), new Vector2(side * 1.05f, -3.8f), new Vector2(side * 0.45f, -3.7f), new Vector2(side * 0.45f, -2f), stand })
                for (int i = 0; i < 300 && (s.Spot - to).magnitude > 0.12f; i++)
                {
                    s.LookYaw = Geo.YawOf(to - s.Spot);
                    sim.Step(new Pad { Move = Vector2.up }, default, Dt);
                    took += Dt;
                }
            Run(sim, Dt, Take);
            Assert.AreEqual(post, s.Post, "stands at " + s.Spot);
            Assert.Less(took, 4.5f);
        }

        // ---------------------------------------------------------------- switching between the wheel and the guns

        /// <summary>Presses the button once and waits until they hold something.</summary>
        static float Swap(ShipSim sim)
        {
            var s = sim.Ships[0];
            Run(sim, Dt); Run(sim, Dt, Switch);
            float took = Dt;
            for (; s.Post == Post.Deck && took < 5f; took += Dt)
            {
                Assert.IsTrue(Hull.Room(s.Spot), "inside something at " + s.Spot);
                Run(sim, Dt);
            }
            return took;
        }

        [Test]
        public void AGunStaysInItsPortHoweverItSwings([Values(0, 1, 2, 3)] int gun)
        {
            const float thick = 0.12f;
            var s = new ShipSim(1).Ships[0];
            s.Yaw = 0f;
            for (float swing = -Rules.GunSwing; swing <= Rules.GunSwing; swing += 2f)
            {
                s.Guns[gun].Swing = swing;
                ShipSim.Bore(s, gun, new Berth { Right = Vector3.right, Up = Vector3.up, Ahead = Vector3.forward }, out var muzzle, out var way);
                float side = Mathf.Sign(Hull.Guns[gun].x), out_ = muzzle.x * side;
                Assert.Greater(out_, Hull.Half(muzzle.z, muzzle.y) - Hull.Skin, "looks out of the side at " + swing);
                Assert.Less(Mathf.Abs(muzzle.z - Hull.Guns[gun].z) + thick, Hull.PortHalf, "clear of the port's posts at " + swing);
            }
        }

        [Test]
        public void OneButtonGoesFromTheWheelToAGunAndBack([Values(0, 1, 2, 3)] int gun)
        {
            var sim = Alongside();
            var s = sim.Ships[0];
            if (gun < 2) s.Yaw = 180f; // the other ship is to port now
            foreach (var g in s.Guns) g.Load = 0.5f;
            s.Guns[gun].Load = 1f;
            Assert.Less(Swap(sim), 1.4f);
            Assert.AreEqual(Hull.GunPost(gun), s.Post, "the loaded one, on the side they are on");
            Run(sim, 0.5f);
            Assert.Less((s.Spot - Hull.Stand(s.Post)).magnitude, 0.01f);
            Assert.AreEqual(0f, s.Rudder);
            Assert.Less(Swap(sim), 1.4f);
            Assert.AreEqual(Post.Wheel, s.Post);
        }

        [Test]
        public void NobodyShootsSteersOrBailsOnTheRun()
        {
            var sim = Alongside();
            var s = sim.Ships[0];
            s.Flood = 0.4f;
            Run(sim, Dt, Switch);
            Run(sim, 0.4f, new Pad { Move = Vector2.one, Fire = true });
            Assert.AreEqual(Post.Deck, s.Post);
            Assert.AreEqual(0f, s.Rudder);
            Assert.AreEqual(0f, s.SailWant);
            Assert.AreEqual(0f, s.Dip);
            Assert.AreEqual(0, Told(sim, Happening.Shot));
        }

        [Test]
        public void OnTheRunTheyTurnBackOrStop()
        {
            var sim = Alongside();
            var s = sim.Ships[0];
            Run(sim, Dt, Switch); Run(sim, 0.3f);
            Assert.IsTrue(Hull.IsGun(s.Bound));
            Swap(sim);
            Assert.AreEqual(Post.Wheel, s.Post);

            Run(sim, Dt, Switch); Run(sim, 0.3f); Run(sim, Dt, Take);
            Run(sim, 2f);
            Assert.AreEqual(Post.Deck, s.Post);
            Assert.AreEqual(Post.Deck, s.Bound);
        }

        [Test]
        public void EitherIsLeftForTheBucketAndGoneBackToAfterwards([Values(Post.Wheel, Post.StarboardAft)] Post post)
        {
            var sim = Alongside();
            var s = sim.Ships[0];
            if (post != Post.Wheel) Swap(sim);
            Assert.AreEqual(post, s.Post);
            Run(sim, Dt); Run(sim, Dt, Take);
            Assert.AreEqual(Post.Deck, s.Post);
            s.Spot = new Vector2(0.4f, -1.7f); s.Flood = 0.4f;
            Run(sim, 0.6f, Hold); Run(sim, 0.6f);
            Assert.Less(s.Flood, 0.4f);
            Swap(sim);
            Assert.AreEqual(post, s.Post);
        }

        [Test]
        public void FromAnywhereOnDeckTheyGetThere()
        {
            for (float x = -2.2f; x <= 2.2f; x += 0.1f)
                for (float y = -6.4f; y <= 3.1f; y += 0.1f)
                    for (int i = 0; i < 3; i++)
                    {
                        var spot = new Vector2(x, y);
                        if (!Hull.Room(spot)) continue;
                        var sim = Alongside();
                        var s = sim.Ships[0];
                        if (i == 1) s.Yaw = 180f;
                        s.Guns[1].Load = s.Guns[3].Load = 1f; s.Guns[0].Load = s.Guns[2].Load = 0.5f;
                        s.Post = Post.Deck; s.Spot = spot; s.Last = i == 2 ? Post.Wheel : Post.PortFore;
                        Assert.Less(Swap(sim), 2f, "from " + spot);
                        Assert.AreEqual(i == 0 ? Post.StarboardFore : i == 1 ? Post.PortFore : Post.Wheel, s.Post);
                    }
        }

        // ---------------------------------------------------------------- shots, holes and water

        [Test]
        public void AShotMakesAHoleAndTheHoleLetsTheSeaIn()
        {
            var sim = Alongside();
            ShootAt(sim);
            Assert.AreEqual(1, sim.Ships[1].HoleCount);
            Assert.AreEqual(-1f, sim.Ships[1].Holes[0].Side, "the side that faced the gun");
            Assert.AreEqual(0, sim.Ships[0].HoleCount);
            float before = sim.Ships[1].Flood;
            Run(sim, 10f);
            Assert.Greater(sim.Ships[1].Flood, before + 0.02f);
            Assert.AreEqual(0f, sim.Ships[0].Flood);
        }

        [Test]
        public void ALowHoleLeaksFaster()
        {
            var sim = Alongside();
            sim.Ships[0].Holes[sim.Ships[0].HoleCount++] = new Hole { Z = 1f, X = 2.4f, Side = 1f, Y = -0.3f, Size = 1f };
            sim.Ships[1].Holes[sim.Ships[1].HoleCount++] = new Hole { Z = 1f, X = 2.4f, Side = 1f, Y = 0.9f, Size = 1f };
            Run(sim, 15f);
            Assert.Greater(sim.Ships[0].Flood, sim.Ships[1].Flood * 1.4f);
            Assert.Greater(sim.Ships[1].Flood, 0f, "the waves still throw some in");
        }

        [Test]
        public void TwoShotsInOneSpotMakeOneBigHole()
        {
            var sim = Alongside();
            for (int i = 0; i < 2; i++)
            {
                var lie = sim.Lie(1);
                var ball = sim.Balls[0];
                ball.Flying = true; ball.Who = 0; ball.At = lie.Out(new Vector3(-5f, 0.6f, 0.8f)); ball.Going = lie.OutWay(Vector3.right) * Rules.ShotSpeed;
                Run(sim, 0.3f);
            }
            Assert.AreEqual(1, sim.Ships[1].HoleCount);
            Assert.Greater(sim.Ships[1].Holes[0].Size, 1.8f);
        }

        [Test]
        public void AShotThroughTheSailGoesOnAndSlowsTheShip()
        {
            var sim = Alongside(20f);
            var foe = sim.Ships[1];
            foe.Yaw = 90f; foe.Sail = foe.SailWant = 1f; // broadside on to the ball: it comes from astern, square to the sail
            sim.Balls[0].Flying = true; sim.Balls[0].Who = 0; sim.Balls[0].Number = 1;
            sim.Balls[0].At = new Vector3(foe.At.x - 12f, 6.2f, foe.At.y + 1.2f); sim.Balls[0].Going = new Vector3(Rules.ShotSpeed, 0f, 0f);
            Run(sim, 0.4f);
            Assert.AreEqual(1, foe.RipCount);
            Assert.AreEqual(1, Told(sim, Happening.Ripped));
            Assert.AreEqual(0, foe.HoleCount);
            Assert.IsTrue(sim.Balls[0].Flying);
        }

        [Test]
        public void AGunOnlyLoadsWhileSomebodyStandsAtIt()
        {
            var sim = Alongside();
            Man(sim, 0, Post.PortAft);
            Run(sim, 0.1f); Run(sim, Dt, Hold);
            var gun = sim.Ships[0].Guns[0];
            Assert.IsFalse(gun.Ready);
            Run(sim, 2f, Take);
            float load = gun.Load;
            Run(sim, 3f);
            Assert.AreEqual(load, gun.Load);
            Man(sim, 0, Post.PortAft);
            Run(sim, Rules.ReloadTime + 1f);
            Assert.IsTrue(gun.Ready);
        }

        /// <summary>Seconds until a gun that has just been fired is loaded again, for somebody who clicks this often a second.</summary>
        static float Loads(ShipSim sim, float clicks)
        {
            Man(sim, 0, Post.StarboardAft);
            Run(sim, 0.1f); Run(sim, Dt, Hold); Run(sim, Dt);
            var gun = sim.Ships[0].Guns[2];
            Assert.IsFalse(gun.Ready);
            float took = 0f, next = 0f;
            for (; !gun.Ready && took < 9f; took += Dt)
            {
                bool click = clicks > 0f && took >= next;
                if (click) next += 1f / clicks;
                sim.Step(new Pad { Fire = click }, default, Dt);
            }
            return took;
        }

        [Test]
        public void ClickingLoadsAGunFasterUpToALimit()
        {
            float idle = Loads(Alongside(), 0f), some = Loads(Alongside(), 5f), many = Loads(Alongside(), 10f), machine = Loads(Alongside(), 30f);
            Assert.AreEqual(Rules.ReloadTime + 0.9f, idle, 0.1f, "it still loads by itself");
            Assert.Less(some, idle - 1.2f);
            Assert.Less(many, some - 0.3f);
            Assert.AreEqual(many, machine, 0.1f, "no faster than a quick hand");
        }

        [Test]
        public void HoldingTheButtonIsNotClicking()
        {
            var sim = Alongside();
            Man(sim, 0, Post.StarboardAft);
            Run(sim, 0.1f); Run(sim, 3f, Hold);
            float held = sim.Ships[0].Guns[2].Load;
            sim = Alongside();
            Man(sim, 0, Post.StarboardAft);
            Run(sim, 0.1f); Run(sim, Dt, Hold); Run(sim, 3f - Dt);
            Assert.AreEqual(sim.Ships[0].Guns[2].Load, held, 0.001f);
        }

        [Test]
        public void TheLastClickOfLoadingDoesNotShoot()
        {
            var sim = Alongside();
            Loads(sim, 8f);
            Assert.AreEqual(1, Told(sim, Happening.Shot));
            Run(sim, Dt); Run(sim, Dt, Hold);
            Assert.AreEqual(1, Told(sim, Happening.Shot), "that was one click too many");
            Run(sim, Rules.HeaveRest); Run(sim, Dt, Hold);
            Assert.AreEqual(2, Told(sim, Happening.Shot));
        }

        // ---------------------------------------------------------------- the bucket

        [Test]
        public void BailingBuysTimeButDoesNotCloseHoles()
        {
            float Left(bool bail)
            {
                var sim = Alongside();
                var s = sim.Ships[0];
                Man(sim, 0, Post.Deck); s.Spot = new Vector2(0f, -1.6f); s.Flood = 0.4f;
                s.Holes[s.HoleCount++] = new Hole { Z = 1f, X = 2.4f, Side = 1f, Y = 0f, Size = 1f };
                for (float t = 0f; t < 10f; t += Dt) sim.Step(new Pad { Fire = bail && s.Dip < 1f }, default, Dt);
                Assert.AreEqual(1, s.HoleCount);
                return s.Flood;
            }
            float idle = Left(false), busy = Left(true);
            Assert.Greater(idle, 0.4f);
            Assert.Less(busy, 0.4f, "one hole can be kept up with");
        }

        [Test]
        public void ThereIsNothingToScoopUpstairs()
        {
            var sim = Alongside();
            var s = sim.Ships[0];
            Man(sim, 0, Post.Deck); s.Spot = new Vector2(1.1f, -4.9f); s.Flood = 0.5f;
            Run(sim, 2f, Hold);
            Assert.GreaterOrEqual(s.Flood, 0.5f);
            Assert.AreEqual(0, Told(sim, Happening.Scoop));
        }

        // ---------------------------------------------------------------- the end

        [Test]
        public void AFullShipSinksAndLoses([Values(0, 1)] int who)
        {
            var sim = Alongside();
            sim.Ships[who].Flood = 1f;
            Run(sim, 0.1f);
            Assert.AreEqual(2 - who, sim.Outcome);
            Assert.IsFalse(sim.Ships[who].Afloat);
            float high = sim.Lie(who).At.y;
            Run(sim, 4f);
            Assert.Less(sim.Lie(who).At.y, high - 2f);
        }

        [Test]
        public void WhenTimeIsUpTheDrierShipWins()
        {
            var sim = Alongside();
            sim.Ships[0].Flood = 0.3f;
            for (float t = 0f; t < Rules.Seconds + 1f; t += Dt) { sim.Ships[0].Flood = 0.3f; sim.Ships[1].Flood = 0.2f; sim.Step(default, default, Dt); }
            Assert.AreEqual(2, sim.Outcome);
            Assert.IsTrue(sim.Ships[0].Afloat);
        }

        [Test]
        public void BothShipsStartTheSame()
        {
            var sim = new ShipSim(5);
            Ship a = sim.Ships[0], b = sim.Ships[1];
            Assert.AreEqual(-a.At.x, b.At.x); Assert.AreEqual(a.At.y, b.At.y);
            Assert.AreEqual(-a.Yaw, b.Yaw); Assert.AreEqual(a.Speed, b.Speed);
        }

        [Test]
        public void NoShipEndsUpInARockOrOutAtSea([Values(1, 2, 3)] int seed)
        {
            var sim = new ShipSim(seed);
            var dice = new System.Random(seed);
            Pad a = default, b = default;
            for (int i = 0; i < 60 * 120; i++)
            {
                if (i % 90 == 0) { a.Move = new Vector2((float)dice.NextDouble() * 2f - 1f, 1f); b.Move = new Vector2((float)dice.NextDouble() * 2f - 1f, 1f); }
                sim.Step(a, b, Dt);
                foreach (var s in sim.Ships)
                {
                    Assert.Less(s.At.magnitude, Rules.Rim + 25f);
                    foreach (var r in Sea.Rocks) Assert.Greater((s.At - r.At).magnitude, r.Radius, "in a rock");
                    foreach (var o in sim.Ships) if (o != s) Assert.Greater((s.At - o.At).magnitude, 1.5f, "in each other");
                }
            }
        }
    }
}
