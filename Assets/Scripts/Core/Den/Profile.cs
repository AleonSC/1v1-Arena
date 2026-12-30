using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>What this machine remembers of a player: how they look, what they've won, their life savings, their bedroom, which games they like, and the keys they've moved in each.</summary>
    public sealed class Profile
    {
        public Outfit Outfit;
        public Record Record;
        /// <summary>Before the last match, to tell what's new.</summary>
        public Record Before;
        public Savings Savings;
        public GameSet Picks;
        /// <summary>The games they've put a heart on.</summary>
        public Favorites Favorites;
        /// <summary>What's theirs in the kitchen, and what they've had since their last match.</summary>
        public Fridge Fridge;
        /// <summary>The bedroom, and how the lamps in it are set.</summary>
        public Nest Nest;
        public BedLamps Lamps;
        /// <summary>What stands in the attic: which of them they have is in the record.</summary>
        public Trophies Trophies;
        /// <summary>The Pocket Pet and the Space Egg, or null for whichever they don't have.</summary>
        public readonly Pet[] Pets = new Pet[2];
        /// <summary>Their favorite robot in Spare Parts, or nothing: see Build.Text there.</summary>
        public string Robot;
        /// <summary>What they last took with them in Last Two Standing, or 0: see Kit.Number there.</summary>
        public int Kit;
        /// <summary>The robe they wear in Dress Code, 0 to 3.</summary>
        public int Robe;
        /// <summary>The keys they've moved, for each game apart. See GameManager.Keys.cs.</summary>
        public Keymaps Keys;

        static string Key(string what) => "den" + what;

        public static Profile Load(GameSet picks)
        {
            var p = new Profile { Picks = picks };
            p.Outfit = Outfit.Parse(PlayerPrefs.GetString(Key("Outfit"), ""), Locker.First(0));
            p.Record = Record.Load(PlayerPrefs.GetString(Key("Record"), ""));
            p.Trophies = Trophies.Load(PlayerPrefs.GetString(Key("Trophies"), ""), p.Record.Online);
            p.Before = Record.Load(p.Record.Save());
            p.Fridge = Fridge.Load(PlayerPrefs.GetString(Key("Fridge"), ""));
            p.Savings = Savings.Load(PlayerPrefs.GetString(Key("Savings"), ""));
            p.Nest = Nest.Load(PlayerPrefs.GetString(Key("Bedroom"), ""), name => p.Record.Has(Catalogue.Of(name)));
            p.Lamps = BedLamps.Load(PlayerPrefs.GetString(Key("LampsOff"), ""), PlayerPrefs.GetString(Key("LampsDim"), ""));
            for (int i = 0; i < p.Pets.Length; i++) p.Pets[i] = Pet.Load(PlayerPrefs.GetString(Key("Pet" + i), ""), i == 1);
            p.Keys = Keymaps.Load(PlayerPrefs.GetString(Key("Keys"), ""));
            p.Favorites = Favorites.Load(PlayerPrefs.GetString(Key("Favorites"), ""));
            p.Robot = PlayerPrefs.GetString(Key("Robot"), "");
            p.Kit = PlayerPrefs.GetInt(Key("Kit"), 0);
            p.Robe = Mathf.Clamp(PlayerPrefs.GetInt(Key("Robe"), 0), 0, 3);
            return p;
        }

        public void SaveOutfit() => PlayerPrefs.SetString(Key("Outfit"), Outfit.ToString());
        public void SaveFridge() { PlayerPrefs.SetString(Key("Fridge"), Fridge.Save()); PlayerPrefs.Save(); }
        public void SaveSavings() { PlayerPrefs.SetString(Key("Savings"), Savings.Save()); PlayerPrefs.Save(); }
        public void SaveRecord() { PlayerPrefs.SetString(Key("Record"), Record.Save()); PlayerPrefs.Save(); }
        public void SaveTrophies() { PlayerPrefs.SetString(Key("Trophies"), Trophies.Save()); PlayerPrefs.Save(); }
        public void SavePets() { for (int i = 0; i < Pets.Length; i++) if (Pets[i] != null) PlayerPrefs.SetString(Key("Pet" + i), Pets[i].Save()); PlayerPrefs.Save(); }

        public void SaveFavorites() { PlayerPrefs.SetString(Key("Favorites"), Favorites.Save()); PlayerPrefs.Save(); }
        public void SaveRobot() { PlayerPrefs.SetString(Key("Robot"), Robot); PlayerPrefs.Save(); }
        public void SaveKit() { PlayerPrefs.SetInt(Key("Kit"), Kit); PlayerPrefs.Save(); }
        public void SaveRobe() { PlayerPrefs.SetInt(Key("Robe"), Robe); PlayerPrefs.Save(); }
        public void SaveKeys() { PlayerPrefs.SetString(Key("Keys"), Keys.Save()); PlayerPrefs.Save(); }

        public void SaveNest()
        {
            PlayerPrefs.SetString(Key("Bedroom"), Nest.Save());
            PlayerPrefs.SetString(Key("LampsOff"), Lamps.SaveOff());
            PlayerPrefs.SetString(Key("LampsDim"), Lamps.SaveSteps());
            PlayerPrefs.Save();
        }
    }
}
