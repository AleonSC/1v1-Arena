using System.Collections.Generic;
using System.Linq;
using Den.Sim;
using NUnit.Framework;

namespace Den.Tests
{
    public class KeymapTests
    {
        // As in most first-person games.
        static readonly string[] First = { "W", "A", "S", "D", "Space", "Click", "Right click", "C", "R", "M" };
        static readonly string[] Second = { "Up", "Left", "Down", "Right", "I", "J", "K", "L", "Right Shift", "Enter", "O", "H", "U", "M" };

        static void AllReachable(Keymap map, IEnumerable<string> own)
        {
            var now = own.Select(map.Now).ToList();
            Assert.That(now, Has.None.Null);
            Assert.That(now, Is.Unique);
        }

        [Test]
        public void EveryKeyDoesItsOwnWorkUntilItIsMoved()
        {
            var map = new Keymap();
            Assert.That(map.Empty);
            foreach (string key in Keymap.Names) Assert.That(map.Now(key), Is.EqualTo(key));
            Assert.That(Keymap.Names, Is.Unique);
        }

        [Test]
        public void AFreeKeyTakesOver()
        {
            var map = new Keymap();
            Assert.That(map.Bind("C", "Left Ctrl", First), Is.Null);
            Assert.That(map.Now("C"), Is.EqualTo("Left Ctrl"));
            Assert.That(map.Now("Left Ctrl"), Is.Null, "what it did on the side is over");
            Assert.That(map.Now("R"), Is.EqualTo("R"));
            map.Bind("C", "C", First);
            Assert.That(map.Empty, "and back again");
        }

        [Test]
        public void ABusyKeySwaps()
        {
            var map = new Keymap();
            Assert.That(map.Bind("Click", "Space", First), Is.EqualTo("Space"));
            Assert.That(map.Now("Click"), Is.EqualTo("Space"));
            Assert.That(map.Now("Space"), Is.EqualTo("Click"));
            Assert.That(map.Bind("R", "Click", First), Is.EqualTo("Space"), "by what it does now");
            Assert.That(map.Now("Space"), Is.EqualTo("R"));
            AllReachable(map, First);
        }

        [Test]
        public void NothingIsEverOutOfReach()
        {
            var random = new System.Random(4);
            var map = new Keymap();
            for (int i = 0; i < 3000; i++)
            {
                string key = First[random.Next(First.Length)], to = Keymap.Names[random.Next(Keymap.Names.Length)];
                map.Bind(key, to, First);
                Assert.That(map.Now(key), Is.EqualTo(to));
                AllReachable(map, First);
            }
            map.Reset(First);
            Assert.That(map.Empty);
        }

        [Test]
        public void TwoAtOneKeyboardNeverShareAKeyByAccident()
        {
            var random = new System.Random(11);
            var theirs = Second.Where(k => k != "M").ToList();
            for (int round = 0; round < 300; round++)
            {
                Keymap one = new Keymap(), two = new Keymap();
                for (int i = 0; i < 6; i++)
                {
                    one.Bind(First[random.Next(First.Length)], Keymap.Names[random.Next(Keymap.Names.Length)], First); // each on their own
                    two.Bind(Second[random.Next(Second.Length)], Keymap.Names[random.Next(Keymap.Names.Length)], Second);
                }
                AllReachable(Keymap.Both(one, First, two, Second), First.Concat(theirs));
            }
        }

        [Test]
        public void WhatIsInTheOthersWayGoesBackForTheTimeBeing()
        {
            Keymap one = new Keymap(), two = new Keymap();
            one.Bind("Space", "O", First);
            one.Bind("R", "T", First);
            var both = Keymap.Both(one, First, two, Second);
            Assert.That(both.Now("Space"), Is.EqualTo("Space"));
            Assert.That(both.Now("O"), Is.EqualTo("O"));
            Assert.That(both.Now("R"), Is.EqualTo("T"));
            Assert.That(one.Now("Space"), Is.EqualTo("O"), "alone it's still there");
            one.Settle(both, First);
            Assert.That(one.Now("Space"), Is.EqualTo("Space"));
            Assert.That(one.Now("R"), Is.EqualTo("T"));
        }

        [Test]
        public void AKeyTheyBothHaveIsTheFirstPlayers()
        {
            Keymap one = new Keymap(), two = new Keymap();
            two.Bind("M", "N", Second);
            Assert.That(Keymap.Both(one, First, two, Second).Now("M"), Is.EqualTo("M"));
            one.Bind("M", "B", First);
            Assert.That(Keymap.Both(one, First, two, Second).Now("M"), Is.EqualTo("B"));
        }

        [Test]
        public void EveryGameHasItsOwnAndTheyAreKept()
        {
            var all = new Keymaps();
            all.Of("SoldSeparately").Bind("C", "Left Ctrl", First);
            all.Of("SoldSeparately").Bind("Click", "Space", First);
            all.Of("ApexRush").Bind("Q", ";", First);
            all.Of("ThinIce"); // only looked at
            var again = Keymaps.Load(all.Save());
            Assert.That(again.Save(), Is.EqualTo(all.Save()));
            Assert.That(again.Of("SoldSeparately").Now("C"), Is.EqualTo("Left Ctrl"));
            Assert.That(again.Of("SoldSeparately").Now("Space"), Is.EqualTo("Click"));
            Assert.That(again.Of("ApexRush").Now("Q"), Is.EqualTo(";"));
            Assert.That(again.Of("ApexRush").Now("C"), Is.EqualTo("C"));
            Assert.That(again.Of("ThinIce").Empty);
        }

        [Test]
        public void AnyKeyCanBeKept()
        {
            foreach (string key in Keymap.Names)
            {
                if (key == "F") continue;
                var all = new Keymaps();
                all.Of("Heist").Bind("F", key, First);
                Assert.That(Keymaps.Load(all.Save()).Of("Heist").Now("F"), Is.EqualTo(key));
            }
        }

        [Test]
        public void NonsenseIsLeftOut()
        {
            Assert.That(Keymaps.Load("").Save(), Is.EqualTo(""));
            var map = Keymaps.Load("~:~x~Heist:A>Esc|Wheel>B|C>D|E>D|C>F|G|>|H>H~").Of("Heist");
            Assert.That(map.Moved.Count(), Is.EqualTo(1));
            Assert.That(map.Now("C"), Is.EqualTo("D"));
        }

        [TestCase("Right click", "left shift", "right click", "left shift")]
        [TestCase("Right click", "Left Shift", "R-Click", "Left Shift")]
        [TestCase("Right click", "Left Shift", "[Right click]", "[Left Shift]")]
        [TestCase("Click", "F", "[click]", "[F]")]
        [TestCase("Click", "F", "right click", "right click")]
        [TestCase("Space", "Left Ctrl", "SPACE", "LEFT CTRL")]
        [TestCase("Right Shift", "P", "R Shift", "P")]
        [TestCase("Left Shift", "V", "Space and Shift", "Space and V")]
        [TestCase("Left Shift", "V", "Right Shift", "Right Shift")]
        [TestCase("W", "Up", "Hold Space and W A S D", "Hold Space and Up A S D")]
        [TestCase("W", "E", "WASD", "EASD")]
        [TestCase("W", "Tab", "WASD", "TAB A S D")]
        [TestCase("Up", "T", "the arrows", "T Left Down Right")]
        [TestCase("Up", "T", "ARROWS", "T LEFT DOWN RIGHT")]
        [TestCase("T", "Up", "the arrows", "- Left Down Right")]
        [TestCase("A", "Q", "A] [D", "Q] [D")]
        [TestCase(",", "N", "[,] [.]", "[N] [.]")]
        [TestCase(",", "N", "[Comma]", "[N]")]
        [TestCase(",", "N", "Aim, then click", "Aim, then click")]
        [TestCase("1", "Z", "[1]", "[Z]")]
        [TestCase("Q", "[", "[Q]", "[Left bracket]")]
        public void WhatAGameSaysOfItsKeysFollows(string key, string to, string text, string said)
        {
            var map = new Keymap();
            map.Bind(key, System.Array.Find(Keymap.Names, k => string.Equals(k, to, System.StringComparison.OrdinalIgnoreCase)), new[] { key });
            Assert.That(map.Say(text), Is.EqualTo(said));
            Assert.That(new Keymap().Say(text), Is.EqualTo(text));
        }
    }
}
