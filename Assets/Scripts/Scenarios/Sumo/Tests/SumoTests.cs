using System;
using NUnit.Framework;
using Sumo.Sim;
using UnityEngine;

namespace Sumo.Tests
{
    public class SumoTests
    {
        static SumoState Bout(float time, float x, Stage stage = Stage.Playing)
        {
            var s = new SumoState { Time = time, Since = time, Stage = stage, Radius = 6f, Progress = 0.4f, Winner = -1 };
            s.Balls[0].At = new Vector3(x, 0.6f, 0f); s.Balls[0].Yaw = 90f;
            s.Balls[1].At = new Vector3(2f, 0.6f, 1f); s.Balls[1].Yaw = -90f;
            return s;
        }

        [Test]
        public void EverythingArrives()
        {
            var s = Bout(3.5f, -2f);
            s.Winner = 1; s.Rice = true; s.RiceAt = new Vector3(1f, 0.75f, -3f); s.Pace = 0.08f;
            s.Balls[1].Planted = true; s.Balls[1].PlantReady = 0.3f; s.Balls[1].Giant = 0.6f; s.Balls[1].Grow = 1.4f; s.Balls[0].Dash = 0.2f; s.Balls[0].Speed = new Vector3(14f, 0f, 1f);
            s.Hold.On = s.Hold.Showing = true; s.Hold.Lead = -0.4f; s.Hold.Left = 0.7f; s.Hold.Played = 2; s.Hold.Won = 1; s.Hold.Did[0] = 2; s.Hold.Did[1] = 1; s.Hold.Will[0] = 1; s.Hold.Axis = new Vector2(0.6f, 0.8f);
            for (int i = 0; i < 13; i++) s.Happen((Happening)(i % 12), i % 2, i, new Vector3(i, 1f, 2f), Vector3.up);

            var sent = s.Write(null);
            var other = new SumoState();
            Assert.That(sent.Length, Is.EqualTo(SumoState.Size));
            Assert.That(other.Read(sent));
            Assert.That(other.Write(null), Is.EqualTo(sent));
            Assert.That(other.Balls[1].Planted && other.Rice && other.Hold.On && other.Hold.Showing);
            Assert.That(other.Hold.Did[0], Is.EqualTo(2));
            Assert.That(other.Count, Is.EqualTo(13));
            var last = other.Moments[12 % SumoState.Kept];
            Assert.That(last.Hard, Is.EqualTo(12f)); Assert.That(last.Who, Is.EqualTo(0));
            Assert.That(other.Moments[11 % SumoState.Kept].Kind, Is.EqualTo(Happening.Shrink)); Assert.That(other.Moments[11 % SumoState.Kept].Who, Is.EqualTo(1));
        }

        [Test]
        public void NumbersOfAnotherGameAreRefused()
        {
            Assert.That(new SumoState().Read(null), Is.False);
            Assert.That(new SumoState().Read(new float[7]), Is.False);
        }

        [Test]
        public void EveryHappeningFitsNextToWhoDidIt()
        {
            foreach (Happening k in Enum.GetValues(typeof(Happening)))
                for (int who = 0; who < 2; who++)
                {
                    var s = new SumoState();
                    s.Happen(k, who, 1f, Vector3.zero, Vector3.up);
                    var other = new SumoState();
                    other.Read(s.Write(null));
                    Assert.That(other.Moments[0].Kind, Is.EqualTo(k)); Assert.That(other.Moments[0].Who, Is.EqualTo(who));
                }
        }

        [Test]
        public void TheJoinerSeesItGlide()
        {
            var stream = new SumoStream();
            var seen = new SumoState();
            Assert.That(stream.Sample(seen, 0.01f), Is.False);
            float host = 0f, before = -100f;
            for (int n = 0; n < 240; n++) // the host sends 30 times a second, the joiner draws 120 times
            {
                if (n % 4 == 0) { host += 1f / 30f; stream.Add(Bout(host, host * 3f).Write(null)); }
                Assert.That(stream.Sample(seen, 1f / 120f));
                if (n > 30)
                {
                    Assert.That(seen.Balls[0].At.x, Is.GreaterThanOrEqualTo(before));
                    Assert.That(seen.Balls[0].At.x - before, Is.LessThan(0.08f)); // 0.025 on average
                    Assert.That(host - seen.Time, Is.LessThan(0.15f));
                }
                before = seen.Balls[0].At.x;
            }
        }

        [Test]
        public void ANewRoundIsNoGlideFromTheOld()
        {
            var stream = new SumoStream();
            var seen = new SumoState();
            for (int n = 1; n < 12; n++) { stream.Add(Bout(20f + n / 30f, 5f).Write(null)); stream.Sample(seen, 1f / 30f); }
            stream.Add(Bout(0.1f, -2.6f).Write(null));
            stream.Sample(seen, 1f / 60f);
            Assert.That(seen.Balls[0].At.x, Is.EqualTo(-2.6f).Within(1e-4f));
        }

        [Test]
        public void SlowMotionIsSlowForTheJoinerToo()
        {
            var stream = new SumoStream();
            var seen = new SumoState();
            float host = 0f;
            for (int n = 0; n < 20; n++) { host += 1f / 30f; stream.Add(Bout(host, host).Write(null)); stream.Sample(seen, 1f / 30f); }
            for (int n = 0; n < 10; n++)
            {
                host += 0.08f / 30f;
                var s = Bout(host, host); s.Pace = 0.08f;
                stream.Add(s.Write(null)); stream.Sample(seen, 1f / 30f);
                Assert.That(seen.Time, Is.LessThanOrEqualTo(host + 1e-4f));
            }
        }

        // ---------------------------------------------------------------- the wrestlers

        static Vector3 Where(SumoFigure f, int bone, Vector3 rest)
        {
            Vector4 x = f.Rows[bone * 3], y = f.Rows[bone * 3 + 1], z = f.Rows[bone * 3 + 2];
            return new Vector3(x.x * rest.x + x.y * rest.y + x.z * rest.z + x.w, y.x * rest.x + y.y * rest.y + y.z * rest.z + y.w, z.x * rest.x + z.y * rest.y + z.z * rest.z + z.w);
        }

        static void Sound(SumoFigure f, string when)
        {
            foreach (var r in f.Rows) for (int k = 0; k < 4; k++) Assert.That(!float.IsNaN(r[k]) && Mathf.Abs(r[k]) < 60f, when);
        }

        [Test]
        public void WhateverTheyDoTheyStayInOnePiece()
        {
            var dice = new System.Random(3);
            float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            for (int run = 0; run < 12; run++)
            {
                var s = Bout(0f, -2f);
                var figures = new[] { new SumoFigure(0), new SumoFigure(1) };
                for (int n = 0; n < 400; n++)
                {
                    if (n % 40 == 0)
                    {
                        s.Stage = (Stage)dice.Next(4); s.Since = 0f; s.Winner = dice.Next(-1, 2);
                        s.Hold.On = dice.Next(3) == 0; s.Hold.Showing = dice.Next(2) == 0; s.Hold.Lead = Any(-1f, 1f); s.Hold.Won = dice.Next(-1, 2);
                        for (int i = 0; i < 2; i++)
                        {
                            s.Hold.Did[i] = dice.Next(3);
                            var b = s.Balls[i];
                            b.At = new Vector3(Any(-8f, 8f), dice.Next(4) == 0 ? Any(-30f, 0f) : 0.6f, Any(-8f, 8f)); b.Speed = new Vector3(Any(-20f, 20f), Any(-20f, 2f), Any(-20f, 20f));
                            b.Planted = dice.Next(3) == 0; b.Dash = dice.Next(3) == 0 ? 0.3f : 0f; b.Grow = dice.Next(3) == 0 ? 1.4f : 1f; b.Yaw = Any(-180f, 180f); b.Squash = Any(-0.3f, 0.35f);
                        }
                    }
                    s.Since += 1f / 60f; s.Time += 1f / 60f;
                    if (n % 90 == 0) s.Happen(Happening.Hit, dice.Next(2), 12f, Vector3.zero, Vector3.right);
                    foreach (var f in figures) { if (n % 90 == 0) f.Happen(s.Moments[(s.Count - 1) % SumoState.Kept]); f.Set(s, n % 7 == 0 ? 0f : n % 11 == 0 ? 0.1f : 1f / 60f); Sound(f, "run " + run + ", step " + n); }
                }
            }
        }

        [Test]
        public void TheyStandOnTheClay([Values(1f, 1.4f)] float grow, [Values(0f, 6f)] float fast)
        {
            var s = Bout(0f, -2f);
            var b = s.Balls[0];
            b.Grow = grow; b.At.y = Ball.Radius * grow; b.Speed = new Vector3(fast, 0f, 0f);
            var f = new SumoFigure(0);
            for (int n = 0; n < 200; n++)
            {
                f.Set(s, 1f / 60f);
                if (n < 30) continue;
                float left = Where(f, 13, SumoFigure.Rest[13]).y, right = Where(f, 16, SumoFigure.Rest[16]).y; // the ankles
                Assert.That(Mathf.Min(left, right), Is.InRange(0.02f * grow, 0.24f * grow), "step " + n);
                Assert.That(f.Skull.y, Is.InRange(1.0f * grow, 1.9f * grow), "step " + n);
            }
        }

        [Test]
        public void ALoserSwimsAndAWinnerStamps()
        {
            var s = Bout(0f, 0f);
            var f = new[] { new SumoFigure(0), new SumoFigure(1) };
            int stamps = 0;
            for (int n = 0; n < 300; n++)
            {
                float t = n / 60f;
                s.Balls[1].At = new Vector3(6f + t * 4f, 0.6f - 9.8f * t * t, 0f); // it falls for ever
                s.Stage = t > 0.5f ? Stage.Over : Stage.Playing; s.Since = t > 0.5f ? t - 0.5f : t; s.Winner = t > 0.5f ? 0 : -1;
                foreach (var one in f) one.Set(s, 1f / 60f);
                if (f[0].Stamped) stamps++;
            }
            Assert.That(f[1].Skull.y, Is.InRange(SumoFigure.Water, SumoFigure.Water + 1f));
            Assert.That(f[1].Skull.x, Is.LessThan(12f));
            Assert.That(stamps, Is.InRange(2, 4));
        }
    }
}
