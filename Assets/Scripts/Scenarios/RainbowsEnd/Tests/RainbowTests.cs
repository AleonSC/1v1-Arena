using NUnit.Framework;
using Rainbow.Sim;
using UnityEngine;

namespace Rainbow.Tests
{
    /// <summary>How to run these: README, "Tests".</summary>
    public class RainbowTests
    {
        const float Dt = 1f / 60f;

        static Pad Go(float x, float z, bool jump = false, bool hug = false) => new Pad { Move = new Vector2(x, z), Jump = jump, Hug = hug };

        /// <summary>Somebody at the start with so many coins, standing still for long enough for them to settle.</summary>
        static Runner Alone(int coins = Rules.Coins, float z = -3f)
        {
            var r = new Runner();
            r.Put(new Vector3(0f, 0f, z), coins);
            Play(r, 1f, default);
            return r;
        }

        /// <summary>Plays on with the same buttons held. Returns how many coins went over the rim.</summary>
        static int Play(Runner r, float seconds, Pad pad)
        {
            int spilled = 0;
            r.Tell = (kind, at, much) => { if (kind == Happening.Spill) spilled += (int)much; };
            for (float t = 0f; t < seconds; t += Dt) { r.Step(pad, 0f, Dt); pad.Jump = false; }
            return spilled;
        }

        [Test]
        public void Standing_still_keeps_every_coin()
        {
            var r = Alone();
            Assert.AreEqual(0, Play(r, 5f, default));
            Assert.AreEqual(Rules.Coins, r.Sack.Count);
        }

        [Test]
        public void An_easy_pace_spills_nothing_and_turning_on_the_spot_does()
        {
            var r = Alone();
            Assert.AreEqual(0, Play(r, 1.5f, Go(0f, 0.7f)) + Play(r, 1f, default));
            r = Alone();
            Play(r, 1f, Go(0f, 1f));
            Assert.Greater(Play(r, 1f, Go(0f, -1f)), 0);
        }

        [Test]
        public void Holding_it_tight_saves_gold_in_a_sharp_turn()
        {
            var r = Alone();
            Play(r, 1f, Go(0f, 1f));
            int open = Play(r, 0.8f, Go(0f, -1f));
            r = Alone();
            Play(r, 1f, Go(0f, 1f));
            int shut = Play(r, 0.8f, Go(0f, -1f, false, true));
            Assert.Less(shut, open);
        }

        [Test]
        public void Nobody_jumps_with_both_arms_round_the_sack()
        {
            var r = Alone();
            Play(r, 0.5f, Go(0f, 0f, false, true));
            Play(r, 0.2f, Go(0f, 0f, true, true));
            Assert.AreEqual(Doing.Ground, r.Doing);
        }

        [Test]
        public void Spilled_coins_can_be_picked_up_again()
        {
            var r = Alone();
            Play(r, 1f, Go(0f, 1f));
            int spilled = Play(r, 0.5f, Go(0f, -1f)) + Play(r, 1.5f, default);
            Assert.Greater(spilled, 0);
            int left = r.Sack.Count;
            // Up and down over the spot.
            for (int i = 0; i < 4; i++) Play(r, 1f, Go(0f, i % 2 == 0 ? 0.5f : -0.5f));
            Assert.Greater(r.Sack.Count, left);
        }

        [Test]
        public void A_fall_costs_a_toll_and_goes_back_to_the_last_flag()
        {
            var r = Alone();
            r.Flag = 1;
            r.At = new Vector3(9f, 0f, 30f);
            Play(r, 4f, default);
            Assert.AreEqual(Doing.Ground, r.Doing);
            Assert.Less((r.At - r.Course.Flags[1]).magnitude, 0.5f);
            Assert.AreEqual(Rules.Coins - Rules.FallToll, r.Sack.Count); // however wildly they fell
        }

        [Test]
        public void Every_flag_gives_ten_coins_once()
        {
            var course = new Course();
            Assert.AreEqual(Rules.Flags, course.Flags.Count - 1); // Rules.Most, and with it every sack, counts on it
            var r = Alone();
            for (int flag = 1; flag <= Rules.Flags; flag++)
            {
                r.Put(course.Flags[flag] + new Vector3(0f, 0f, 0.3f), Rules.Most);
                Assert.AreEqual(0, Play(r, 2f, default)); // and there is room for them
                Assert.AreEqual(flag, r.Flag);
                Assert.AreEqual(Rules.Coins + flag * Rules.FlagCoins, r.Sack.Count);
            }
            Assert.AreEqual(Rules.Most, r.Sack.Count);
        }

        [Test]
        public void A_fall_right_after_a_flag_keeps_what_it_gave()
        {
            var r = Alone();
            r.Put(new Vector3(0f, 1f, 45f), Rules.Coins);
            Play(r, 0.1f, default);
            r.At = new Vector3(9f, -9f, 45f);
            Play(r, 3f, default);
            Assert.AreEqual(Rules.Coins + Rules.FlagCoins - Rules.FallToll, r.Sack.Count);
        }

        /// <summary>Somebody with keys who sees everything a fifth of a second late, over the rolling log.</summary>
        [Test]
        public void The_log_can_be_crossed_with_keys()
        {
            for (int round = 0; round < 12; round++)
            {
                var r = Alone(10);
                r.Put(new Vector3(0f, 1f, 25f), 10);
                bool fell = false;
                r.Tell = (kind, at, much) => fell |= kind == Happening.Fall;
                var seen = new System.Collections.Generic.Queue<float>();
                float time = 5.6f * round / 12f, key = 0f;
                for (int i = 0; i < 480 && r.At.z < 44f && !fell; i++, time += Dt)
                {
                    seen.Enqueue(r.At.x);
                    float x = seen.Count > 12 ? seen.Dequeue() : 0f;
                    if (i % 6 == 0) key = x > 0.2f ? -1f : x < -0.2f ? 1f : 0f;
                    r.Step(Go(key, 1f), time, Dt);
                }
                Assert.IsFalse(fell, "round " + round);
                Assert.GreaterOrEqual(r.At.z, 44f);
            }
        }

        [Test]
        public void Bare_rock_gives_no_hold()
        {
            var ivy = new Course().Climbs.Find(c => c.Name == "Ivy");
            foreach (var bare in ivy.Bare)
            {
                Assert.IsFalse(ivy.Holds(bare.center.x, bare.center.y));
                // but there is a way round it
                Assert.IsTrue(ivy.Holds(bare.x < ivy.Left ? ivy.Right - 0.2f : ivy.Left + 0.2f, bare.center.y));
            }
        }

        [Test]
        public void The_courses_never_touch()
        {
            var course = new Course();
            for (float time = 0f; time < 30f; time += 0.25f)
            {
                course.Step(time, 0.25f, null, Vector3.zero);
                foreach (var s in course.Solids) Assert.Less(Mathf.Abs(s.At.x) + (s.Shape == Shape.Ball ? s.Half.x : s.Half.x + 0.2f), Rules.Apart / 2f - 1f, s.Name);
            }
        }

        [Test]
        public void Both_have_the_same_course()
        {
            var sim = new RainbowSim();
            for (int i = 0; i < 600; i++) sim.Step(default, default, Dt);
            for (int i = 0; i < sim.Runners[0].Course.Solids.Count; i++)
                Assert.AreEqual(sim.Runners[0].Course.Solids[i].At, sim.Runners[1].Course.Solids[i].At);
        }

        [TestCase(0f)] [TestCase(0.6f)] [TestCase(1f)]
        public void The_bot_gets_home_with_gold(float skill)
        {
            var sim = new RainbowSim();
            var brains = new[] { new Brain(sim, 0, skill, 4), new Brain(sim, 1, skill, 5) };
            while (sim.Outcome == 0 && sim.Time < 170f) sim.Step(brains[0].Think(Dt), brains[1].Think(Dt), Dt);
            Assert.AreNotEqual(0, sim.Outcome);
            Assert.GreaterOrEqual(sim.First, 0);
            Assert.Greater(sim.Runners[sim.First].Banked, 10);
        }

        static RainbowSim AtTheEnd(int a, int b)
        {
            var sim = new RainbowSim();
            Vector3 pot = sim.Runners[0].Course.Pot;
            sim.Runners[0].Put(pot + new Vector3(0f, 0f, -4.5f), a);
            sim.Runners[1].Put(pot + new Vector3(0f, 0f, -4.5f), b);
            foreach (var r in sim.Runners) r.Flag = Rules.Flags; // they have been past them all
            return sim;
        }

        static void Finish(RainbowSim sim, Pad a, Pad b) { for (float t = 0f; t < 40f && sim.Outcome == 0; t += Dt) sim.Step(a, b, Dt); }

        [Test]
        public void Most_gold_wins_even_if_it_comes_second()
        {
            var sim = AtTheEnd(20, 45);
            for (int i = 0; i < 60; i++) sim.Step(Go(0f, 0.7f), default, Dt);
            Finish(sim, Go(0f, 0.7f), Go(0f, 0.7f));
            Assert.AreEqual(0, sim.First);
            Assert.AreEqual(2, sim.Outcome);
        }

        [Test]
        public void Being_first_is_worth_something()
        {
            var sim = AtTheEnd(30, 35);
            for (int i = 0; i < 60; i++) sim.Step(Go(0f, 0.7f), default, Dt);
            Finish(sim, Go(0f, 0.7f), Go(0f, 0.7f));
            Assert.AreEqual(1, sim.Outcome);
            Assert.AreEqual(sim.Runners[0].Banked + Rules.FirstBonus, sim.Total(0));
        }

        [Test]
        public void Too_late_is_too_late()
        {
            var sim = AtTheEnd(20, 60);
            Finish(sim, Go(0f, 0.7f), default);
            Assert.AreEqual(1, sim.Outcome);
            Assert.AreEqual(0f, sim.LastCall);
        }

        [Test]
        public void An_empty_sack_loses()
        {
            var sim = new RainbowSim();
            for (int i = 0; i < Rules.Coins; i++) sim.Runners[1].Sack.State[i] = Sack.Is.Gone;
            Finish(sim, default, default);
            Assert.AreEqual(1, sim.Outcome);
            Assert.Less(sim.Time, Rules.EmptyFor + 0.5f);
        }

        [Test]
        public void Out_of_time_whoever_got_further_wins()
        {
            var sim = new RainbowSim();
            sim.Runners[1].Put(new Vector3(0f, 1f, 45f));
            sim.Clock = 1f;
            Finish(sim, default, default);
            Assert.AreEqual(2, sim.Outcome);
        }
    }
}
