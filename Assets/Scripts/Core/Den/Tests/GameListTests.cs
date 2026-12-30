using System.Linq;
using Den.Sim;
using NUnit.Framework;

namespace Den.Tests
{
    public class GameListTests
    {
        static readonly (string name, string line)[] Games =
        {
            ("Zombie Survival", "Outlive your rival"),
            ("Sumo Ring", "Shove them off the ring"),
            ("Spray Rush", "Paint over everything"),
            ("Apex Rush", "Neon, rockets, no manners"),
            ("The Curse", "Pass it on before it gets you"),
            ("Skysunder", "Five forms. One sky"),
            ("Ace High", "Two planes, one sky"),
            ("The Floor Is Lava", "Bed to couch, no floor"),
            ("You're Welcome", "Two cats, one proud owner"),
            ("Floor War", "Freeze when Mom comes in"),
            ("Pop 'Em", "You brought guns to a dart game"),
        };

        static GameList List() => new GameList(Games.Select(g => g.name).ToArray(), Games.Select(g => g.line).ToArray());
        static string[] Find(string search, GameSort sort = GameSort.Oldest, params int[] scores) =>
            List().Show(search, sort, i => i < scores.Length ? scores[i] : 0).Select(i => Games[i].name).ToArray();

        [Test]
        public void WithoutASearchAllOfThemAreThereOnce()
        {
            foreach (GameSort sort in System.Enum.GetValues(typeof(GameSort)))
                foreach (string nothing in new[] { "", null, "  ", "'" })
                    CollectionAssert.AreEquivalent(Enumerable.Range(0, Games.Length), List().Show(nothing, sort, i => i % 3), sort.ToString());
        }

        [Test]
        public void EveryOrderHasAName() => Assert.AreEqual(System.Enum.GetValues(typeof(GameSort)).Length, GameList.Sorts.Length);

        [Test]
        public void Orders()
        {
            var made = Games.Select(g => g.name).ToArray();
            CollectionAssert.AreEqual(made, Find("", GameSort.Oldest));
            CollectionAssert.AreEqual(made.Reverse(), Find("", GameSort.Newest));
            CollectionAssert.AreEqual(new[] { "Ace High", "Apex Rush", "Floor War", "Pop 'Em", "Skysunder", "Spray Rush", "Sumo Ring", "The Curse", "The Floor Is Lava", "You're Welcome", "Zombie Survival" }, Find("", GameSort.Name));
        }

        [Test]
        public void TheHighestScoreIsOnTopAndTheRestStaysInOrder()
        {
            foreach (var sort in new[] { GameSort.Picked, GameSort.Wins })
                CollectionAssert.AreEqual(new[] { "Apex Rush", "Sumo Ring", "The Curse", "Zombie Survival", "Spray Rush" }, Find("", sort, 0, 1, 0, 2, 1).Take(5));
        }

        [TestCase("sumo", "Sumo Ring")]
        [TestCase("  SUMO r", "Sumo Ring")]
        [TestCase("sumoring", "Sumo Ring")]
        [TestCase("ring sumo", "Sumo Ring")]
        [TestCase("rush", "Spray Rush", "Apex Rush")]
        [TestCase("floor", "The Floor Is Lava", "Floor War")]
        [TestCase("youre", "You're Welcome")]
        [TestCase("you're", "You're Welcome")]
        [TestCase("popem", "Pop 'Em")]
        [TestCase("pop em", "Pop 'Em")]
        [TestCase("xyz")]
        [TestCase("sumo rush")]
        public void ByName(string search, params string[] found) => CollectionAssert.AreEqual(found, Find(search));

        [Test]
        public void ANameThatBeginsLikeItComesFirstWhateverTheOrder()
        {
            CollectionAssert.AreEqual(new[] { "Skysunder", "Ace High" }, Find("sky", GameSort.Name));
            CollectionAssert.AreEqual(new[] { "Zombie Survival", "Sumo Ring", "Skysunder" }, Find("su"));
            CollectionAssert.AreEqual(new[] { "Sumo Ring", "Zombie Survival", "Skysunder" }, Find("su", GameSort.Newest), "Skysunder only has it in the middle");
        }

        [Test]
        public void ByItsLineOnlyWithThreeLetters()
        {
            CollectionAssert.AreEqual(new[] { "Pop 'Em" }, Find("gun"));
            CollectionAssert.AreEqual(new[] { "Ace High" }, Find("two planes"));
            CollectionAssert.DoesNotContain(Find("tw"), "Ace High");
        }

        [Test]
        public void WhatIsLeftOutIsNotFoundEither()
        {
            CollectionAssert.AreEqual(new[] { 1, 3 }, List().Show("", GameSort.Oldest, i => 0, i => i == 1 || i == 3));
            CollectionAssert.AreEqual(new[] { 3 }, List().Show("rush", GameSort.Oldest, i => 0, i => i == 1 || i == 3));
            CollectionAssert.IsEmpty(List().Show("", GameSort.Oldest, i => 0, i => false));
        }

        [Test]
        public void OneLetterOnlyFindsTheBeginningsOfWords() =>
            CollectionAssert.AreEqual(new[] { "Zombie Survival", "Sumo Ring", "Spray Rush", "Skysunder" }, Find("s"));

        [Test]
        public void LettersThatANameCanGoOnWith()
        {
            var list = List();
            Assert.AreEqual("ACEFHILPRSTWYZ", list.Letters(""));
            Assert.AreEqual("KPU", list.Letters("S"));
            Assert.AreEqual("MR", list.Letters("su")); // Sumo and Survival: Skysunder doesn't begin with it
            Assert.AreEqual("R", list.Letters("sumo"), "on to the next word");
            Assert.AreEqual("", list.Letters("sumoring"));
            Assert.AreEqual("", list.Letters("xyz"));
        }

        [Test]
        public void EveryLetterItOffersFindsSomething()
        {
            var list = List();
            void Go(string so, int deep)
            {
                foreach (char c in list.Letters(so))
                {
                    Assert.IsNotEmpty(Find(so + c), so + c);
                    if (deep > 0) Go(so + c, deep - 1);
                }
            }
            Go("", 4);
        }
    }
}
