using System;
using Den.Sim;
using NUnit.Framework;

namespace Den.Tests
{
    public class GameFactsTests
    {
        [Test]
        public void EveryGenreHasAName() => Assert.AreEqual(Enum.GetValues(typeof(Genre)).Length, GameFacts.Genres.Length);

        [TestCase("LooseBall", 0)] // 4 points
        [TestCase("TheCurse", 0)]  // 7
        [TestCase("SprayRush", 1)] // 8
        [TestCase("AceHigh", 1)]   // 12
        [TestCase("ApexRush", 2)]  // 13
        [TestCase("Moonshadow", 2)]
        [TestCase("NoSuchGame", -1)]
        public void Tiers(string game, int tier) => Assert.AreEqual(tier, GameFacts.TierOf(game));

        [Test]
        public void GenresGoRound()
        {
            Assert.AreEqual(Genre.Fighting, GameFacts.Step(Genre.Any, 1));
            Assert.AreEqual(Genre.Horror, GameFacts.Step(Genre.Any, -1));
            Assert.AreEqual(Genre.Any, GameFacts.Step(Genre.Horror, 1));
        }

        [Test]
        public void FavoritesAreMarkedAndUnmarked()
        {
            var f = Favorites.Load("");
            f.Flip("SumoRing");
            f.Flip("Heist");
            Assert.IsTrue(f.Has("SumoRing"));
            f.Flip("SumoRing");
            Assert.IsFalse(f.Has("SumoRing"));
            Assert.AreEqual(1, f.Count);
        }

        [Test]
        public void FavoritesAreKept()
        {
            Assert.AreEqual(0, Favorites.Load(null).Count);
            Assert.AreEqual("Heist,FromALaterVersion", Favorites.Load("Heist,,FromALaterVersion,Heist").Save());
        }
    }
}
