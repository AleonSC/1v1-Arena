using System;
using System.IO;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;
using Stage = Den.Sim.VectorSector.Stage;

namespace Den.Tests
{
    /// <summary>The arcade cabinet, and the wave of Vector Sector that's on it.</summary>
    public class ArcadeTests
    {
        const float Frame60 = 1f / 60f;

        /// <summary>From the coin to the end of a game that the machine's own player plays.</summary>
        static VectorSector Play(int seed, out float seconds, Func<VectorSector, VectorSector.Keys> hands = null)
        {
            var s = new VectorSector();
            s.Step(Frame60, new VectorSector.Keys { Start = true }, true);
            s.Seed(seed);
            Assert.AreEqual(Stage.Coin, s.Now);
            seconds = 0f;
            while (s.Now < Stage.Cleared)
            {
                s.Step(Frame60, hands != null ? hands(s) : s.Demo(), true);
                if (s.Now == Stage.Wave) seconds += Frame60;
                Assert.Less(seconds, 180f, "it goes on for ever");
                Fine(s);
            }
            return s;
        }

        static void Fine(VectorSector s)
        {
            Assert.IsTrue(Mathf.Abs(s.At.x) <= VectorSector.Wide / 2f && Mathf.Abs(s.At.y) <= VectorSector.Tall / 2f, "out of the arena");
            Assert.IsFalse(VectorSector.Wall(s.At, s.At + new Vector2(0.01f, 0f), 0f, out _), "in a wall");
            Assert.IsTrue(s.Health >= 0f && s.Health <= VectorSector.FullHealth && s.Spin >= 0f && s.Spin <= 1f);
            Assert.LessOrEqual(s.Left, VectorSector.Total);
            foreach (var e in s.Enemies) Assert.IsFalse(float.IsNaN(e.At.x + e.At.y) || Mathf.Abs(e.At.x) > VectorSector.Wide / 2f || Mathf.Abs(e.At.y) > VectorSector.Tall / 2f);
        }

        /// <summary>Somebody who has never played it: slow to see things, not a good shot, and only runs once it's nearly too late.</summary>
        static Func<VectorSector, VectorSector.Keys> Beginner(int seed)
        {
            var dice = new System.Random(seed);
            float until = 0f;
            var keys = new VectorSector.Keys();
            return s =>
            {
                if (s.Age < until) return keys;
                until = s.Age + 0.3f;
                VectorSector.Enemy near = null;
                foreach (var e in s.Enemies) if (e.Ready && (near == null || (e.At - s.At).sqrMagnitude < (near.At - s.At).sqrMagnitude)) near = e;
                keys = new VectorSector.Keys { Move = VectorSector.Way(s.Age * 0.5f) * 0.6f - s.At * 0.001f };
                if (near == null) return keys;
                Vector2 to = near.At - s.At;
                keys.Fire = to.magnitude < 520f;
                keys.Aim = VectorSector.Way(Mathf.Atan2(to.y, to.x) + ((float)dice.NextDouble() - 0.5f) * 0.3f);
                if (to.magnitude < 110f) keys.Move = -to.normalized;
                keys.Dump = to.magnitude < 90f;
                return keys;
            };
        }

        [Test]
        public void OneWaveIsAboutAMinuteAndCanBeWon()
        {
            int won = 0, lucky = 0;
            float all = 0f, best = 0f, health = 0f, least = 1e9f;
            for (int seed = 0; seed < 40; seed++)
            {
                var s = Play(seed, out float seconds);
                if (s.Now == Stage.Cleared) { won++; all += seconds; Assert.AreEqual(0, s.Left); Assert.AreEqual(VectorSector.Total, s.Killed); Assert.IsTrue(s.Alive); }
                else Assert.IsFalse(s.Alive);
                Assert.GreaterOrEqual(s.Hi, s.Score);
                best = Mathf.Max(best, s.Score); health += s.Health / 40f; least = Mathf.Min(least, s.Score);
                if (Play(seed, out _, Beginner(seed)).Now == Stage.Cleared) lucky++;
            }
            Debug.Log($"the machine wins {won} of 40, in {all / Mathf.Max(1, won):0} s; its scores are {least} to {best}, with {health:0} of its health left. A beginner wins {lucky} of 40");
            Assert.Greater(won, 25, "too hard");
            Assert.That(lucky, Is.InRange(4, 28), "too easy, or too hard, the first time");
            Assert.That(all / won, Is.InRange(35f, 80f));
            Assert.Greater(best, VectorSector.FirstHi, "nobody could ever beat what's on it");
        }

        [Test]
        public void StandingThereIsNoWayToWin()
        {
            for (int seed = 0; seed < 5; seed++) Assert.AreEqual(Stage.Over, Play(seed, out _, s => default).Now);
        }

        [Test]
        public void TheGunSpinsUpAndMagDumpEmptiesIt()
        {
            var s = new VectorSector();
            s.Step(Frame60, new VectorSector.Keys { Start = true }, true);
            while (s.Now != Stage.Wave) s.Step(Frame60, default, true);
            var fire = new VectorSector.Keys { Fire = true, Aim = Vector2.right };
            int before = s.Fired;
            for (int i = 0; i < 60; i++) s.Step(Frame60, fire, true);
            Assert.That(s.Fired - before, Is.InRange(17, 20)); // every 0.055 s
            Assert.That(s.Spin, Is.EqualTo(0.5f).Within(0.02f));
            before = s.Fired;
            fire.Dump = true;
            for (int i = 0; i < 60; i++) { s.Step(Frame60, fire, true); fire.Dump = false; Assert.AreEqual(1f, s.Spin); }
            Assert.That(s.Fired - before, Is.InRange(34, 39));
            before = s.Fired;
            for (int i = 0; i < 80; i++) s.Step(Frame60, fire, true);
            Assert.That(s.Fired - before, Is.LessThan(3), "it's too hot");
            for (int i = 0; i < 30; i++) s.Step(Frame60, fire, true);
            Assert.That(s.Fired - before, Is.GreaterThan(3));
        }

        [Test]
        public void ItGoesBackToPlayingByItself()
        {
            var s = new VectorSector();
            for (int i = 0; i < 60 * 200; i++) { s.Step(Frame60, new VectorSector.Keys { Start = true }, false); Assert.AreEqual(Stage.Attract, s.Now); Assert.AreEqual(0, s.Score); }
            Assert.Greater(s.Killed, 40);
            Assert.AreEqual(VectorSector.FirstHi, s.Hi);
            s.Step(Frame60, new VectorSector.Keys { Start = true }, true);
            for (int i = 0; i < 300; i++) s.Step(Frame60, s.Demo(), true);
            Assert.AreEqual(Stage.Wave, s.Now);
            for (int i = 0; i < 100; i++) s.Step(Frame60, default, false);
            Assert.AreEqual(Stage.Wave, s.Now, "back in a moment");
            for (int i = 0; i < 60; i++) s.Step(Frame60, default, false);
            Assert.AreEqual(Stage.Attract, s.Now, "gone for good");
        }

        [Test]
        public void OnlyOneAtATimeStandsAtIt()
        {
            var p = new Party();
            for (int i = 0; i < 2; i++) { p.Guests[i].Arrive(); }
            void Run(float s) { for (float t = 0f; t < s; t += Frame60) { foreach (var g in p.Guests) if (g.Here) g.Step(Frame60, Vector2.zero, p); p.StepDoor(Frame60); } }
            Run(8f);
            Guest one = p.Guests[0], two = p.Guests[1];
            Assert.AreEqual(Doing.Free, one.Now); Assert.AreEqual(Doing.Free, two.Now);
            Assert.AreEqual(-1, p.Player);
            one.Go(Use.Arcade);
            Run(0.6f);
            two.Go(Use.Arcade);
            Run(6f);
            Assert.AreEqual(Doing.Arcade, one.Now); Assert.AreEqual(Doing.Free, two.Now, "it's taken");
            Assert.AreEqual(0, p.Player);
            Assert.That((one.At - Floor.ArcadeStand).magnitude, Is.LessThan(0.01f)); Assert.That(one.Turn, Is.EqualTo(90f).Within(0.5f));
            Assert.AreNotEqual(Use.Arcade, two.Near(p, out _));
            one.Set(Doing.Free);
            Run(0.1f);
            Assert.AreEqual(Use.Arcade, one.Near(p, out _));
        }

        [Test]
        public void BothHandsReachTheirSideOfThePanel()
        {
            var g = new Guest { Now = Doing.Arcade, Clock = 2f, At = Floor.ArcadeStand, Turn = 90f };
            var s = new Stance();
            Vector3 In(Vector3 p) => new Vector3(g.At.y - p.z, p.y, p.x - g.At.x); // as they see it
            foreach (var way in new[] { Vector2.zero, Vector2.up, Vector2.down, Vector2.left, Vector2.right, new Vector2(0.7f, 0.7f) })
            {
                s.Stick = way; s.Fires = true;
                s.Take(g, 1f, 1f, Floor.ArcadeGlass);
                Vector3 left = s.At[(int)Limb.HandL], right = s.At[(int)Limb.HandR];
                Assert.That((left - In(Floor.StickBall)).magnitude, Is.LessThan(0.09f), "the stick"); Assert.That((right - In(Floor.ArcadeButtons)).magnitude, Is.LessThan(0.09f), "the buttons");
                Assert.Greater(left.y, 0.82f); Assert.Greater(right.y, 0.82f);
                Assert.That((s.At[(int)Limb.ForeL] - left).magnitude, Is.EqualTo(Frame.Fore).Within(0.002f));
            }
            // And their screen is where Pixel Clicker's cabinet has it.
            Assert.That(Floor.ArcadeGlass.y, Is.EqualTo(1.3f * Floor.ArcadeSize).Within(1e-4f)); Assert.That(Floor.ArcadeGlass.z, Is.EqualTo(Floor.ArcadeZ).Within(1e-4f));
            Assert.That(Floor.ArcadeWide / Floor.ArcadeTall, Is.EqualTo(VectorSector.ViewWide / VectorSector.ViewTall).Within(0.001f));
        }

        [Test]
        public void EveryWordOnItHasItsLetters()
        {
            foreach (char c in "VECTOR SECTOR ONE WAVE * DPS SOLDIER * BURST SMG INSERT COIN PRESS START CREDIT 0123456789 GET READY GO! LEFT CLEARED HEALTH BONUS + GAME OVER NEW HIGH SCORE! 1UP HI MAG DUMP HOT! MOMENTUM /") Assert.IsTrue(VectorPicture.Has(c), c.ToString());
            var picture = new VectorPicture();
            var s = new VectorSector();
            int most = 0;
            for (int i = 0; i < 60 * 90; i++)
            {
                s.Step(Frame60, s.Demo(), i > 600);
                if (i == 600) s.Step(Frame60, new VectorSector.Keys { Start = true }, true);
                if (i % 7 != 0) continue;
                picture.Draw(s, i > 600);
                most = Mathf.Max(most, picture.Count);
                Assert.AreEqual(0, picture.Count % 3);
                for (int k = 0; k < picture.Count; k += 97) Assert.IsFalse(float.IsNaN(picture.Corners[k].At.x + picture.Corners[k].At.y + picture.Corners[k].Tint.w));
            }
            Assert.That(most, Is.InRange(10000, 60000));
        }

        static byte[] Said(VectorSector s)
        {
            var ms = new MemoryStream();
            s.Write(new BinaryWriter(ms));
            return ms.ToArray();
        }

        [Test]
        public void WhoeverStandsNextToItSeesTheSame()
        {
            var s = new VectorSector();
            var far = new VectorSector();
            s.Step(Frame60, new VectorSector.Keys { Start = true }, true);
            s.Seed(4);
            int most = 0;
            float worst = 0f;
            for (int i = 0; s.Now < Stage.Cleared; i++)
            {
                s.Step(Frame60, s.Demo(), true);
                if (i % 2 == 0)
                {
                    var all = Said(s);
                    most = Mathf.Max(most, all.Length);
                    Assert.LessOrEqual(all.Length, VectorSector.Most);
                    var body = new byte[all.Length + 3];
                    Array.Copy(all, 0, body, 3, all.Length);
                    Assert.IsTrue(far.Read(body, 3));
                    Assert.AreEqual(s.Now, far.Now); Assert.AreEqual(s.Score, far.Score); Assert.AreEqual(s.Hi, far.Hi); Assert.AreEqual(s.Left, far.Left); Assert.AreEqual(s.Alive, far.Alive);
                    Assert.AreEqual(s.Enemies.Count, far.Enemies.Count); Assert.AreEqual(s.Theirs.Count, far.Theirs.Count); Assert.AreEqual(s.Firing, far.Firing);
                    Assert.That(far.Health, Is.EqualTo(s.Health).Within(1f));
                }
                far.Follow(Frame60);
                if (s.Now == Stage.Wave && s.Clock > 0.5f) worst = Mathf.Max(worst, (s.At - far.At).magnitude);
                Fine(far);
            }
            Debug.Log($"{most} bytes at most, and {worst:0.0} px off");
            Assert.Less(worst, 12f);
            Assert.IsTrue(far.Told);
            far.Step(Frame60, default, false); // they've gone, and it's ours again
            Assert.IsFalse(far.Told); Assert.AreEqual(Stage.Attract, far.Now);
        }

        [Test]
        public void NonsenseFromAnotherMachineDoesNoHarm()
        {
            var dice = new System.Random(8);
            var s = Play(3, out _);
            for (int seed = 0; seed < 5; seed++) for (int i = 0; i < 200 + seed * 300; i++) s.Step(Frame60, s.Demo(), true);
            var good = Said(s);
            var far = new VectorSector();
            Assert.IsFalse(far.Read(new byte[0], 0)); Assert.IsFalse(far.Read(new byte[3], 5)); Assert.IsFalse(far.Read(new byte[VectorSector.Most + 1], 0));
            int took = 0;
            for (int i = 0; i < 4000; i++)
            {
                var bad = i % 3 == 0 ? new byte[dice.Next(VectorSector.Most + 9)] : (byte[])good.Clone();
                if (i % 3 == 0) dice.NextBytes(bad); else for (int k = 0; k < 12; k++) bad[dice.Next(bad.Length)] = (byte)dice.Next(256);
                if (far.Read(bad, 0)) took++;
                far.Follow(Frame60);
                Fine(far);
                Assert.IsFalse(float.IsNaN(far.Aim + far.Clock + far.Eye.x + far.Eye.y));
                Assert.LessOrEqual(far.Bits.Count, 300);
            }
            Assert.Greater(took, 1000);
        }
    }
}
