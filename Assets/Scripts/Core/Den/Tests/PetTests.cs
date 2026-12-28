using System.Linq;
using Den.Sim;
using NUnit.Framework;

namespace Den.Tests
{
    /// <summary>The creatures in the plastic eggs: what they need, and that they forgive.</summary>
    public class PetTests
    {
        const double Day = 86400, Noon = 1000 * Day + 12 * 3600; // by the clock of a kid who lives at the zero meridian
        static float Hour(double now) => (float)(now % Day / 3600);

        [Test]
        public void ItHatchesAndGrowsUp()
        {
            var p = new Pet(false, Noon);
            Assert.AreEqual(Age.Egg, p.Age); Assert.IsFalse(p.Meal(12f, out string says)); Assert.IsNotEmpty(says);
            p.Live(Noon + 119, 0f); Assert.AreEqual(Age.Egg, p.Age);
            p.Live(Noon + 121, 0f); Assert.AreEqual(Age.Baby, p.Age);
            p.Live(Noon + 6 * 3600, 0f); Assert.AreEqual(Age.Kid, p.Age);
            p.Live(Noon + 3 * Day, 0f); Assert.AreEqual(Age.Grown, p.Age);
        }

        [Test]
        public void LookedAfterItGrowsUpLovelyAndOtherwiseItDoesnt()
        {
            Pet good = new Pet(true, Noon), bad = new Pet(true, Noon);
            for (double now = Noon; now < Noon + 5 * Day; now += 4 * 3600)
            {
                good.Live(now, 0f);
                float h = Hour(now);
                if (good.Sleeps(h)) { if (!good.Dark) good.Switch(h, out _); continue; }
                good.Heal(out _); while (good.Food < 0.8f && good.Meal(h, out _)) { }
                good.Wash(out _); if (good.Ready(h, out _)) good.Played(3);
                Assert.IsFalse(good.Ill);
            }
            bad.Live(Noon + 5 * Day, 0f);
            Assert.IsTrue(good.Lovely, $"{good.Care}"); Assert.AreEqual("Captain Blorp", good.Name);
            Assert.IsFalse(bad.Lovely, $"{bad.Care}"); Assert.AreEqual("Grumblorp", bad.Name);
            Assert.IsTrue(bad.Ill); Assert.AreEqual(Want.Medicine, bad.Wants(12f));
            // It's never too late.
            for (double now = Noon + 5 * Day; now < Noon + 12 * Day; now += 4 * 3600)
            {
                bad.Live(now, 0f);
                float h = Hour(now);
                if (bad.Sleeps(h)) { if (!bad.Dark) bad.Switch(h, out _); continue; }
                bad.Heal(out _); while (bad.Food < 0.8f && bad.Meal(h, out _)) { }
                bad.Wash(out _); if (bad.Ready(h, out _)) bad.Played(5);
            }
            Assert.IsTrue(bad.Lovely, $"{bad.Care}");
        }

        [Test]
        public void ItWantsSomethingAfterADayButIsFineAfterAnHour()
        {
            var p = new Pet(false, Noon); p.Live(Noon + 200, 0f);
            while (p.Meal(12f, out _)) { }
            p.Live(Noon + 3600, 0f); Assert.AreEqual(Want.Nothing, p.Wants(13f));
            p.Live(Noon + Day, 0f); Assert.AreNotEqual(Want.Nothing, p.Wants(12f));
        }

        [Test]
        public void ItSleepsAtNight()
        {
            var p = new Pet(false, Noon); p.Live(Noon + 10 * 3600, 0f);
            Assert.IsTrue(p.Sleeps(22f)); Assert.AreEqual(Want.Dark, p.Wants(22f));
            Assert.IsFalse(p.Meal(22f, out _)); Assert.IsFalse(p.Ready(22f, out _));
            p.Switch(22f, out _); Assert.AreEqual(Want.Nothing, p.Wants(22f));
            p.Live(Noon + 20 * 3600, 0f); Assert.IsFalse(p.Dark, "it's morning");
            p.Switch(8f, out _); Assert.IsFalse(p.Dark, "not in the middle of the day");
        }

        [Test]
        public void TooMuchCandyMakesItIll()
        {
            var p = new Pet(false, Noon); p.Live(Noon + 200, 0f);
            for (int i = 0; i < 5; i++) p.Treat(12f, out _);
            Assert.IsTrue(p.Ill); Assert.IsFalse(p.Meal(12f, out _));
            Assert.IsTrue(p.Heal(out _)); Assert.IsFalse(p.Ill);
        }

        [Test]
        public void ItRemembers()
        {
            var p = new Pet(true, Noon); p.Live(Noon + 9 * 3600, 0f); p.Played(4);
            var q = Pet.Load(p.Save(), true);
            Assert.AreEqual(p.Save(), q.Save());
            p.Live(Noon + 30 * 3600, 0f); q.Live(Noon + 30 * 3600, 0f);
            Assert.AreEqual(p.Food, q.Food, 0.01f); Assert.AreEqual(p.Mess, q.Mess);
            foreach (var bad in new[] { null, "", "1|2", "1|a|b|c|d|e|f|g|h|i|j|k|l", "1|NaN|1|1|1|1|1|1|1|1|1|1|1" }) Assert.IsNull(Pet.Load(bad, false));
            p.Live(Noon, 0f); Assert.LessOrEqual(p.Seen, Noon + 1, "the clock was turned back"); p.Live(Noon + 100, 0f);
        }

        [Test]
        public void EverythingIsOnItsScreen()
        {
            var dots = new bool[Pet.Wide * Pet.Tall];
            foreach (bool space in new[] { false, true })
                foreach (double old in new[] { 0.0, 1000, 9 * 3600, 4 * Day })
                    foreach (float care in new[] { 0f, 1f })
                    {
                        var p = new Pet(space, Noon) { Seen = Noon + old, Care = care, Mess = 3 };
                        Assert.IsTrue(p.Shape.All(row => row.Length == p.Shape[0].Length), p.Name);
                        foreach (Pet.Act act in System.Enum.GetValues(typeof(Pet.Act)))
                            for (float t = 0f; t < 9f; t += 0.3f) { p.Draw(dots, t, 12f, act, t / 9f); Assert.That(dots.Count(d => d), Is.InRange(60, 700), $"{p.Name} {act}"); }
                    }
        }
    }
}
