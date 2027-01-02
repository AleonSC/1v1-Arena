using System;
using System.Collections.Generic;
using NUnit.Framework;
using Sector.Sim;

namespace Sector.Tests
{
    /// <summary>The recording has to follow the runner's legs, and nobody should hear how.</summary>
    public class ReelTests
    {
        const int Rate = 48000;
        const double Sixteenth = 15.0 / 108;

        /// <summary>A hit on every sixteenth, over a deep note.</summary>
        static float[] Song16(float hits = 0.8f)
        {
            var o = new float[Rate * 40 * 2];
            for (int i = 0; i < o.Length / 2; i++)
            {
                double t = (double)i / Rate, since = (t - Song.Before) % Sixteenth; float v = 0.1f * (float)Math.Sin(t * 2 * Math.PI * 110);
                if (t >= Song.Before && since < 0.004) v += hits * (float)Math.Sin(since * 2 * Math.PI * 1500);
                o[i * 2] = o[i * 2 + 1] = v;
            }
            return o;
        }

        [TestCase(0.66, Rate), TestCase(0.9, Rate), TestCase(1.0, 44100), TestCase(1.1, Rate), TestCase(1.26, 44100)]
        public void EveryHitComesWhenItShould(double speed, int pace)
        {
            var reel = new Reel(Song16(), 2, Rate);
            const double from = 5.0; var buffer = new float[2048]; var all = new List<float>();
            for (double t = 0; t < 10; t += 1024.0 / pace) { reel.Say(t, from + t * speed, speed, 1f, 1f, true); reel.Render(buffer, 2, t, pace); for (int i = 0; i < 1024; i++) all.Add(buffer[i * 2]); }
            double worst = 0; int seen = 0, before = -99999;
            for (int i = pace / 2; i < all.Count; i++)
            {
                if (Math.Abs(all[i]) < 0.4f) continue;
                bool first = i - before > pace / 40; before = i; if (!first) continue;
                double beat = (from + (double)i / pace * speed - Song.Before) / Sixteenth, off = (beat - Math.Round(beat)) * Sixteenth / speed;
                worst = Math.Max(worst, Math.Abs(off)); seen++;
            }
            TestContext.WriteLine($"{seen} hits, the worst {worst * 1000:F1} ms off");
            Assert.That(seen, Is.EqualTo(9.5 * speed / Sixteenth).Within(2.5));
            Assert.That(worst, Is.LessThan(0.012));
        }

        [Test]
        public void ItNeverClicks()
        {
            var reel = new Reel(Song16(0f), 2, Rate); var buffer = new float[2048]; float last = 0f, most = 0f;
            for (int n = 0; n < 700; n++)
            {
                double t = n * 1024.0 / Rate; reel.Say(t, 4 + t * 1.13, 1.13, 1f, 1f, n < 600);
                if (n == 200) reel.Sag(); if (n == 400) reel.Halt();
                reel.Render(buffer, 2, t, Rate);
                for (int i = 0; i < 1024; i++) { most = Math.Max(most, Math.Abs(buffer[i * 2] - last)); last = buffer[i * 2]; }
            }
            Assert.That(most, Is.LessThan(0.012f)); // the note itself changes by 0.0014 from one to the next
        }

        [Test]
        public void ItStopsAndComesBack()
        {
            var reel = new Reel(Song16(), 2, Rate); var buffer = new float[2048]; double t = 0;
            float Loudest(double seconds, bool on)
            {
                float most = 0f;
                for (double end = t + seconds; t < end; t += 1024.0 / Rate) { reel.Say(t, 5 + t, 1, 1f, 1f, on); reel.Render(buffer, 2, t, Rate); foreach (float v in buffer) most = Math.Max(most, Math.Abs(v)); }
                return most;
            }
            Assert.That(Loudest(0.5, true), Is.GreaterThan(0.4f));
            reel.Halt(); Loudest(0.7, false);
            Assert.That(Loudest(0.5, false), Is.Zero);
            Assert.That(Loudest(0.5, true), Is.GreaterThan(0.4f));
            Assert.That(reel.Here, Is.EqualTo(5 + t).Within(0.012));
        }

        [Test]
        public void SilenceInFrontIsFound()
        {
            var o = new float[Rate * 2]; o[(int)(Rate * (Song.Click + 0.023)) * 2] = 0.8f;
            Assert.That(Reel.Late(o, 2, Rate), Is.EqualTo(0.023).Within(0.0001));
            Assert.That(Reel.Late(new float[Rate], 2, Rate), Is.Zero);
        }
    }
}
