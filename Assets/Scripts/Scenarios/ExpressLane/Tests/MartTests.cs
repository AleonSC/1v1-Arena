using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mart.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Mart.Tests
{
    /// <summary>Compiled only once the Test Framework package is installed (Window → Package Manager).</summary>
    public class MartTests
    {
        const float Dt = 1f / 60f;

        static void Play(MartSim sim, float seconds, Pad a, Pad b = default)
        {
            for (float t = 0f; t < seconds; t += Dt) sim.Step(a, b, Dt);
        }

        static int Told(MartSim sim, Happening kind) => sim.Moments.Take(sim.MomentCount).Count(m => m.Kind == kind);

        /// <summary>Somebody who stands at x, z with so much of their list in the cart.</summary>
        static void Put(MartSim sim, int who, float x, float z, float yaw, int has = 0)
        {
            var s = sim.Shoppers[who];
            s.At = new Vector2(x, z); s.Yaw = yaw; s.Vel = Vector2.zero; s.Spin = 0f;
            for (int i = 0; i < s.Has.Length; i++) s.Has[i] = i < has;
        }

        // ---------------------------------------------------------------- the shop

        [Test]
        public void Every_product_is_somewhere_and_stays_with_its_department()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var shop = new Shop(seed);
                CollectionAssert.AreEquivalent(Enumerable.Range(0, Goods.Count), shop.Bays.Select(b => b.Product));
                for (int p = 0; p < Goods.Count; p++) Assert.AreEqual(p, shop.BayOf(p).Product);
                foreach (var zone in shop.Bays.GroupBy(b => b.Zone)) Assert.AreEqual(1, zone.Select(b => Goods.Of(b.Product)).Distinct().Count());
                for (int d = 0; d < Goods.OnWalls; d++) Assert.AreEqual(d, shop.BayOf(d * Goods.Each).Zone);
            }
            Assert.AreEqual(Goods.Count, Goods.Name.Distinct().Count());
            Assert.AreEqual(Goods.Departments, Goods.Department.Length);
        }

        [Test]
        public void The_same_number_stacks_the_same_shelves()
        {
            CollectionAssert.AreEqual(new Shop(77).Where, new Shop(77).Where);
            CollectionAssert.AreNotEqual(new Shop(77).Where, new Shop(78).Where);
            for (int seed = 0; seed < 200; seed++) { int n = new MartSim(seed).Shop.Seed; Assert.AreEqual(n, (int)(float)n); }
        }

        [Test]
        public void Lists_are_fair()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var lists = Shop.Lists(seed);
                Assert.AreEqual(0, lists[0].Intersect(lists[1]).Count(), "nobody needs what the other one does");
                CollectionAssert.AreEquivalent(lists[0].Select(Goods.Of), lists[1].Select(Goods.Of), "both have to go to the same departments");
                Assert.AreEqual(Rules.Items, lists[0].Select(Goods.Of).Distinct().Count());
            }
        }

        [Test]
        public void Every_bay_can_be_reached_from_the_middle_of_its_aisle()
        {
            var sim = new MartSim(5);
            foreach (var bay in sim.Shop.Bays)
            {
                Vector2 stand = bay.At + bay.Out * 1.3f;
                foreach (var b in Shop.Blocks) Assert.Greater((b.Nearest(stand) - stand).magnitude, 0.6f, Goods.Name[bay.Product]);
                Assert.Less((bay.Nearest(stand) - stand).magnitude, Rules.Reach);
            }
        }

        // ---------------------------------------------------------------- shopping

        [Test]
        public void Grab_puts_what_is_on_the_list_into_the_cart_and_nothing_else()
        {
            var sim = new MartSim(3);
            var me = sim.Shoppers[0];
            var bay = sim.Shop.BayOf(me.List[4]);
            Vector2 stand = bay.At + bay.Out * 1.2f;
            Put(sim, 0, stand.x, stand.y, bay.Yaw + 90f);
            Play(sim, 0.1f, default);
            Assert.AreEqual(4, me.Near);
            Play(sim, 0.2f, new Pad { Grab = true });
            Assert.IsFalse(me.Has[4], "it is still in the air");
            Play(sim, 0.4f, new Pad { Grab = true });
            Assert.IsTrue(me.Has[4]);
            Assert.AreEqual(1, me.Count);
            var other = sim.Shop.Bays.First(b => !me.List.Contains(b.Product) && b.Fixture == Fixture.Shelf);
            stand = other.At + other.Out * 0.9f;
            Put(sim, 0, stand.x, stand.y, other.Yaw + 90f, 0);
            Play(sim, 0.05f, default);
            Assert.IsTrue(me.Near < 0 || me.List[me.Near] != other.Product);
        }

        [Test]
        public void Everything_in_the_cart_at_a_register_wins()
        {
            for (int lane = 0; lane < 3; lane++)
            {
                var sim = new MartSim(lane);
                Put(sim, 0, Shop.Lanes[lane], 5.5f, 180f, Rules.Items);
                Play(sim, 0.4f, default);
                Assert.AreEqual(0, sim.Outcome);
                Assert.AreEqual(0, sim.Shoppers[0].Scanned, "not in the lane yet");
                for (float t = 0f; t < 4f && sim.Outcome == 0; t += Dt) sim.Step(new Pad { Gas = sim.Shoppers[0].Lane < 0 ? 1f : 0f }, default, Dt);
                Assert.AreEqual(1, sim.Outcome);
                Assert.AreEqual(1, Told(sim, Happening.Paid));
            }
        }

        [Test]
        public void One_thing_short_does_not()
        {
            var sim = new MartSim(1);
            Put(sim, 1, 0f, 3.4f, 180f, Rules.Items - 1);
            Play(sim, 6f, default);
            Assert.AreEqual(0, sim.Outcome);
            Assert.AreEqual(1, Told(sim, Happening.Short));
            Assert.AreEqual(0, sim.Shoppers[1].Scanned);
        }

        [Test]
        public void Leaving_the_lane_starts_the_scan_again()
        {
            var sim = new MartSim(1);
            Put(sim, 0, 0f, 3.6f, 180f, Rules.Items);
            Play(sim, Rules.Scan * 4.5f, default);
            Assert.AreEqual(4, sim.Shoppers[0].Scanned);
            Put(sim, 0, 0f, 6f, 180f, Rules.Items);
            Play(sim, 0.05f, default);
            Assert.AreEqual(0, sim.Shoppers[0].Scanned);
        }

        [Test]
        public void When_the_shop_closes_the_fuller_cart_wins()
        {
            foreach (var (a, b, outcome) in new[] { (5, 3, 1), (2, 3, 2), (4, 4, 3) })
            {
                var sim = new MartSim(9) { Clock = 0.5f };
                Put(sim, 0, -3.9f, 6f, 0f, a); Put(sim, 1, 3.9f, 6f, 0f, b);
                Play(sim, 0.6f, default);
                Assert.AreEqual(outcome, sim.Outcome);
            }
        }

        // ---------------------------------------------------------------- driving

        [Test]
        public void Riding_is_faster_and_takes_breath()
        {
            var sim = new MartSim(2);
            Put(sim, 0, 0f, 6f, 0f); Put(sim, 1, -7.8f, 6f, 0f);
            Play(sim, 1.5f, new Pad { Gas = 1f }, new Pad { Gas = 1f, Ride = true });
            Assert.AreEqual(Rules.Push, sim.Shoppers[0].Speed, 0.05f);
            Assert.AreEqual(Rules.Ride, sim.Shoppers[1].Speed, 0.05f);
            Assert.Less(sim.Shoppers[1].Breath, 0.6f);
            for (int i = 0; i < 6000 && sim.Shoppers[1].Riding; i++) { sim.Step(default, new Pad { Gas = 1f, Ride = true }, Dt); if (sim.Shoppers[1].At.y > 18f) Put(sim, 1, -7.8f, 6f, 0f); }
            Assert.IsFalse(sim.Shoppers[1].Riding);
        }

        [Test]
        public void Nobody_gets_through_anything()
        {
            var random = new System.Random(4);
            for (int game = 0; game < 6; game++)
            {
                var sim = new MartSim(game);
                Pad a = default, b = default;
                for (int i = 0; i < 60 * 60; i++)
                {
                    if (i % 20 == 0) { a = Wild(random); b = Wild(random); }
                    sim.Step(a, b, Dt);
                    foreach (var s in sim.Shoppers)
                        for (int c = 0; c < Shopper.Circles; c++)
                            foreach (var block in Shop.Blocks)
                                Assert.Greater((block.Nearest(s.Circle(c)) - s.Circle(c)).magnitude, Shopper.WideOf(c) - 0.12f, $"game {game}, step {i}");
                    foreach (var it in sim.Floor)
                        if (it.Product >= 0) Assert.IsTrue(Mathf.Abs(it.At.x) < Shop.Wide + 0.1f && it.At.z > -0.1f && it.At.z < Shop.Deep + 0.1f && it.At.y > 0f, $"{Goods.Name[it.Product]} at {it.At.x}, {it.At.y}, {it.At.z}");
                }
            }
        }

        static Pad Wild(System.Random r) => new Pad { Steer = r.Next(3) - 1, Gas = r.Next(4) > 0 ? 1 : 0, Brake = r.Next(5) == 0 ? 1 : 0, Ride = r.Next(2) == 0, Grab = r.Next(2) == 0 };

        [Test]
        public void Riding_into_somebody_knocks_things_out_of_their_cart_and_walking_does_not()
        {
            var sim = new MartSim(6);
            Put(sim, 0, 0f, 6f, 0f, 5); Put(sim, 1, 0f, 10.5f, 0f, 5);
            for (float t = 0f; t < 2f; t += Dt) sim.Step(new Pad { Gas = 1f }, default, Dt);
            Assert.AreEqual(5, sim.Shoppers[1].Count);
            Put(sim, 0, 0f, 6f, 0f, 5); Put(sim, 1, 0f, 10.5f, 0f, 5);
            for (float t = 0f; t < 1.2f; t += Dt) sim.Step(new Pad { Gas = 1f, Ride = true }, default, Dt);
            int lost = 5 - sim.Shoppers[1].Count;
            Assert.IsTrue(lost >= 1 && lost <= Rules.MostSpilled, $"lost {lost}");
            Assert.AreEqual(5, sim.Shoppers[0].Count, "whoever rams keeps theirs");
            Assert.AreEqual(lost, sim.Floor.Count(l => l.Product >= 0));
        }

        [Test]
        public void What_fell_out_can_be_picked_up_again()
        {
            var sim = new MartSim(6);
            Put(sim, 0, 0f, 6f, 0f); Put(sim, 1, 0f, 10.5f, 0f, 5);
            for (float t = 0f; t < 1.2f; t += Dt) sim.Step(new Pad { Gas = 1f, Ride = true }, default, Dt);
            var it = sim.Floor.First(l => l.Product >= 0);
            Play(sim, 2f, default);
            it = sim.Floor.First(l => l.Product == it.Product);
            Put(sim, 0, -7.8f, 6f, 0f);
            sim.Shoppers[1].At = new Vector2(it.At.x, it.At.z - 0.9f); sim.Shoppers[1].Yaw = 180f; sim.Shoppers[1].Vel = Vector2.zero;
            int had = sim.Shoppers[1].Count;
            Play(sim, 0.6f, default, new Pad { Grab = true });
            Assert.Greater(sim.Shoppers[1].Count, had);
        }

        [Test]
        public void A_tower_of_tins_stops_a_walk_and_falls_to_a_ride()
        {
            var sim = new MartSim(1);
            Put(sim, 0, -1.95f, 12.3f, 0f);
            Vector2 tower = Shop.Towers[0];
            sim.Shoppers[0].At = tower + new Vector2(-2.2f, 0f); sim.Shoppers[0].Yaw = 90f; sim.Shoppers[0].Vel = new Vector2(1f, 0f);
            Play(sim, 0.8f, default);
            Assert.Less(sim.Fell[0], 0f);
            sim.Shoppers[0].At = tower + new Vector2(-2.6f, 0f); sim.Shoppers[0].Yaw = 90f; sim.Shoppers[0].Vel = new Vector2(6f, 0f);
            Play(sim, 0.5f, new Pad { Gas = 1f, Ride = true });
            Assert.GreaterOrEqual(sim.Fell[0], 0f);
            Assert.AreEqual(90f, sim.FellTo[0], 15f);
        }

        // ---------------------------------------------------------------- the bot

        [Test]
        public void The_bot_finishes_its_shopping_and_better_ones_sooner()
        {
            var took = new List<float>();
            foreach (float skill in new[] { 0f, 0.5f, 1f })
            {
                float sum = 0f;
                for (int seed = 0; seed < 6; seed++)
                {
                    var sim = new MartSim(seed);
                    var brain = new Brain(sim, 1, skill, seed);
                    while (sim.Outcome == 0) sim.Step(default, brain.Think(Dt), Dt);
                    Assert.AreEqual(2, sim.Outcome);
                    Assert.Greater(sim.Clock, 0f);
                    sum += sim.Time;
                }
                took.Add(sum / 6f);
            }
            Assert.Greater(took[0], took[1] * 1.15f);
            Assert.Greater(took[1], took[2] * 1.15f);
        }

        // ---------------------------------------------------------------- the models

        /// <summary>The shop was built, and its light worked out, from the numbers in Art/ExpressLane/plan.py.</summary>
        [Test]
        public void Blender_has_the_same_floor_plan()
        {
            string dir = Directory.GetCurrentDirectory();
            while (dir != null && !File.Exists(Path.Combine(dir, "Art/ExpressLane/plan.py"))) dir = Path.GetDirectoryName(dir);
            if (dir == null) Assert.Ignore("Art/ExpressLane/plan.py isn't there");
            string plan = File.ReadAllText(Path.Combine(dir, "Art/ExpressLane/plan.py"));
            float Of(string name) => float.Parse(Regex.Match(plan, @"^" + name + @"\s*=\s*([-\d.]+)", RegexOptions.Multiline).Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            foreach (var (name, value) in new[]
            {
                ("WIDE", Shop.Wide), ("DEEP", Shop.Deep), ("HIGH", Shop.High), ("ROW_HALF", Shop.RowHalf), ("SHELF_HIGH", Shop.ShelfHigh),
                ("FRONT_FROM", Shop.FrontFrom), ("FRONT_TO", Shop.FrontTo), ("BACK_FROM", Shop.BackFrom), ("BACK_TO", Shop.BackTo), ("SIDE", Shop.Side), ("REAR", Shop.Rear),
                ("COUNTER_HALF", Shop.CounterHalf), ("COUNTER_FROM", Shop.CounterFrom), ("COUNTER_TO", Shop.CounterTo), ("CORNER_FROM", Shop.CornerFrom),
                ("LANE_HALF", Shop.LaneHalf), ("PAY_FROM", Shop.PayFrom), ("PAY_TO", Shop.PayTo), ("BAY", Bay.Wide),
            }) Assert.AreEqual(value, Of(name), 1e-4f, name);
            string goods = File.ReadAllText(Path.Combine(dir, "Art/ExpressLane/goods.py"));
            var names = Regex.Matches(goods, "^@good\\('([^']+)'", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
            CollectionAssert.AreEqual(Goods.Name, names);
        }
    }
}
