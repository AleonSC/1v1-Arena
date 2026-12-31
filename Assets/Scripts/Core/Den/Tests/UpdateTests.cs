using System;
using System.Collections.Generic;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>
    /// What players have saved has to survive every update. If one of these fails, somebody would lose something. Don't change what it expects: change the game so that it can still read what's been saved.
    /// New things may be added to the lists here, at the end.
    /// </summary>
    [Parallelizable(ParallelScope.None)] // there's just one bedroom, and it changes the furniture's sizes
    public class UpdateTests
    {
        /// <summary>Saved by name, in the room, the record and the mail. To call something else by another name, change what's written on it and not Piece.Name.</summary>
        const string Pieces =
            "Cabin Bed|Race Car Bed|Nightstand|Chest of Drawers|Homework Desk|Swivel Chair|Bookcase|Toy Chest|Bean Bag Chair|Wall Shelf|Shag Rug|Checkerboard Rug|" +
            "Desk Lamp|Mega Lava Lamp|Neon Sign|String Lights|Stereo Tower|Guitar and Amp|Home Computer|Telescope|Drum Kit|Giant Teddy|Monster Poster|Mini Hoop|" +
            "Wider Room Kit|Deeper Room Kit|Window Nook|Reading Nook|Round Window|Closet on Wheels|Thunder Oval|Crazy Eight|Dog Bone 500|Grand Prix Set|Pocket Pet|Space Egg|" +
            "Vector Sector Cabinet";

        /// <summary>Outfits are saved by number, and what's been bought by name: so neither may change.</summary>
        static readonly Dictionary<Wear, string> clothes = new Dictionary<Wear, string>
        {
            { Wear.Hat, "Nothing|Backwards Cap|Beanie|Party Hat|Headphones|Bucket Hat|Cat Ears|Propeller Beanie|Chef's Hat|Space Helmet|Pirate Hat|Wizard Hat|Viking Helmet|Top Hat|Bunny Ears|Halo|Crown|Fedora|Cowboy Hat|Arrow Through the Head|Paper Bag|Jack-o'-Lantern|Rubber Horse|Shark|TV Head|Gorilla|Frog|Rubber Duck|Luchador|Disco Ball|Alien|Cheeseburger" },
            { Wear.Face, "Nothing|Round Glasses|3D Glasses|Red Nose|Shades|Monocle|Mustache|Spy Shades|X-Ray Specs|Googly Glasses" },
            { Wear.Hair, "Bowl Cut|Curtains|Spikes|Ponytail|Long|Afro|Buzz Cut|Space Buns|Hi-Top|Balding|Mullet|Curls|Butterfly Updo|Spiky Knots|Butterfly Clips|Side Part|Gelled Spikes" },
            { Wear.Dye, "Brown|Black|Blond|Ginger|Dark Brown|Frosted Tips|Electric Blue|Hot Pink|Slime Green|Grape Hair Goo|Cherry Hair Goo" },
            { Wear.Top, "Red Tee|Striped Tee|Teal Tee|Grey Hoodie|Flannel Shirt|Smiley Tee|Arena Tee|Denim Jacket|Jazz Windbreaker|Slime Hoodie|Alien Tee|Varsity Jacket|Dial-Up Tee|Champion Hoodie|Solid Gold|Best Friends Tee|Detective Jacket|Tie-Dye Tee|Ugly Sweater|Pit Crew Jacket|Camo Hoodie|Satin Jacket|Fake Fur Coat" },
            { Wear.Legs, "Blue Jeans|Black Jeans|Cargo Shorts|Track Pants|Jean Shorts|Acid Wash|Jazz Pants|Gold Pants|Wide-Leg Jeans|Pajama Pants|Parachute Pants|Camo Pants|Leopard Pants|Tie-Dye Shorts" },
            { Wear.Shoes, "White Kicks|Red High-Tops|Black Skates|Neon Runners|Light-Ups|Gold Kicks|Checkerboard Slip-Ons|Pink Light-Ups" },
            { Wear.Back, "Nothing|Backpack|Cape|Skateboard|Guitar|Wings|Teddy|Briefcase|Rocket Pack|Vampire Cape|Neon Backpack" },
            { Wear.Pad, "Grey|Black|Red|Clear Purple|Slime|Gold|Glowstick|Extension Cord|The Fifty-Footer|From Next Door|Pinky Promise|Cow Controller" },
            { Wear.Skin, "1|2|3|4|5|6" },
            { Wear.Entrance, "Classic|Superhero|Moonwalk|Kickflip|Power Up|Ninja|Rock Star" },
            { Wear.Neck, "Nothing|Puka Shells|Yin-Yang Cord|Dog Tags|Whistle|Shark Tooth|Bow Tie|First Place Medal|Dollar Chain|Bandana|Half a Heart|Candy Necklace|Giant Clock|Flower Lei" },
            { Wear.Wrist, "Nothing|Digital Watch|Friendship Bracelet|Sweatbands|Slap Bracelet|Pop Watch|Gold Watch|Spiked Cuff|Glow Bracelets|Calculator Watch|Jelly Bracelets|Spy Watch" },
        };

        [TearDown]
        public void Empty() => Floor.Furnish(new Placed[0]);

        [Test]
        public void NoFurnitureEverGoesAwayOrGetsAnotherName()
        {
            foreach (string name in Pieces.Split('|')) Assert.GreaterOrEqual(Furniture.Find(name), 0, name);
        }

        [Test]
        public void ClothesKeepTheirNumbersAndNames()
        {
            Assert.AreEqual(Outfit.Parts, clothes.Count);
            foreach (var kind in clothes)
            {
                var was = kind.Value.Split('|');
                CollectionAssert.AreEqual(was, Locker.All(kind.Key).Take(was.Length).Select(i => i.Name).ToArray(), kind.Key.ToString());
            }
        }

        // Everything in it was put there with the game as it was at the end of 2026.
        const string Room = "1|Closet;461;98;2|Race Car Bed;127;85;6|Homework Desk;205;368;4|Nightstand;337;329;3|Chest of Drawers;170;246;7|Shag Rug;382;82;7|Window Nook;461;318;2|Desk Lamp;174;363;7|Mega Lava Lamp;153;247;6|Home Computer;236;370;2|Pocket Pet;176;270;5|Neon Sign;5;418;6|Monster Poster;306;1;4|Wall Shelf;199;10;4|Giant Teddy;417;265;2|Bean Bag Chair;291;75;7|Swivel Chair;243;298;3|Bookcase;281;203;0|Telescope;42;365;1|Thunder Oval;389;423;0|Stereo Tower;128;444;4|Mini Hoop;443;182;2";

        static bool All(string name) => true;
        static string[] Names(Nest n) => n.All.Select(p => p.Of.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        [Test]
        public void AFurnishedRoomIsStillFurnished()
        {
            CollectionAssert.AreEqual(Room.Split('|').Skip(1).Select(r => r.Split(';')[0]).OrderBy(x => x, StringComparer.Ordinal).ToArray(), Names(Nest.Load(Room, All)));
        }

        /// <summary>Every piece gets a bit larger, one at a time. It may have to move, and so may what's on it, but it stays in the room and so does everything else.</summary>
        [Test]
        public void WhatHasGrownStaysInTheRoom()
        {
            var before = Nest.Load(Room, All);
            foreach (var put in before.All)
            {
                var p = put.Of;
                if (put.Piece == Furniture.Closet) continue;
                Vector2 half = p.Half;
                float high = p.High;
                try
                {
                    p.Half = half * 1.08f; p.High = high * 1.05f;
                    var after = Nest.Load(Room, All);
                    CollectionAssert.AreEqual(Names(before), Names(after), p.Name);
                    foreach (var o in after.All) Assert.IsNull(after.WhyNot(o), p.Name + ": " + o.Of.Name);
                    foreach (var o in before.All) if (o.Up > 0f && o.Of.Goes == Goes.Top) Assert.Greater(after.All[after.Where(o.Piece)].Up, 0f, p.Name + ": " + o.Of.Name + " is on the floor");
                    string again = after.Save();
                    Assert.AreEqual(again, Nest.Load(again, All).Save(), p.Name + ": it moves every time");
                }
                finally { p.Half = half; p.High = high; }
            }
        }

        [Test]
        public void WhatFitsStaysExactlyWhereItWas()
        {
            Assert.AreEqual(Room, Nest.Load(Room, All).Save());
        }

        [Test]
        public void FurnitureOfANewerVersionStaysSaved()
        {
            var n = Nest.Load("1|Closet;428;214;2|Trampoline;100;120;0|Cabin Bed;288;245;0", All);
            Assert.AreEqual(1, n.Count);
            StringAssert.EndsWith("|Trampoline;100;120;0", n.Save());
            StringAssert.EndsWith("|Trampoline;100;120;0", Nest.Load(n.Save(), All).Save());
        }

        [Test]
        public void ACopyHoldsAnythingAndKnowsWhenItsCutOff()
        {
            var k = new Keepsake { Stamp = 42 };
            k.Lines["denBedroom"] = Room; k.Lines["odd"] = "a=b\\n\n\r\\"; k.Lines["none"] = "";
            string text = k.Save();
            var back = Keepsake.Load(text);
            Assert.AreEqual(42, back.Stamp);
            CollectionAssert.AreEqual(k.Lines, back.Lines);
            Assert.IsNotNull(Keepsake.Load(text.Replace("\n", "\r\n")), "somebody has had it open in Notepad");
            for (int i = 0; i < text.Length - 4; i++) Assert.IsNull(Keepsake.Load(text.Substring(0, i)));
        }

        [Test]
        public void ACopyNeverReplacesWhatWasNeverCopied()
        {
            var k = new Keepsake { Stamp = 10 };
            Assert.IsTrue(k.Counts(0, true), "a new download");
            Assert.IsFalse(k.Counts(0, false), "somebody has played here before there were copies");
            Assert.IsTrue(k.Counts(9, false)); Assert.IsFalse(k.Counts(10, false)); Assert.IsFalse(k.Counts(11, false));
        }
    }
}
