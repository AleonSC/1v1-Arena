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
        public ulong Picks;
        /// <summary>What's theirs in the kitchen, and what they've had since their last match.</summary>
        public Fridge Fridge;
        /// <summary>The bedroom, and which of the lamps in it are switched off: a bit for each piece.</summary>
        public Nest Nest;
        public ulong LampsOff;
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

        public static Profile Load(ulong picks)
        {
            var p = new Profile { Picks = picks };
            p.Outfit = Outfit.Parse(PlayerPrefs.GetString(Key("Outfit"), ""), Locker.First(0));
            p.Record = Record.Load(PlayerPrefs.GetString(Key("Record"), ""));
            p.Before = Record.Load(p.Record.Save());
            p.Fridge = Fridge.Load(PlayerPrefs.GetString(Key("Fridge"), ""));
            p.Savings = Savings.Load(PlayerPrefs.GetString(Key("Savings"), ""));
            p.Nest = Nest.Load(PlayerPrefs.GetString(Key("Bedroom"), ""), name => p.Record.Has(Catalogue.Of(name)));
            foreach (string name in PlayerPrefs.GetString(Key("LampsOff"), "").Split(';')) { int i = Furniture.Find(name); if (i >= 0) p.LampsOff |= 1ul << i; }
            for (int i = 0; i < p.Pets.Length; i++) p.Pets[i] = Pet.Load(PlayerPrefs.GetString(Key("Pet" + i), ""), i == 1);
            p.Keys = Keymaps.Load(PlayerPrefs.GetString(Key("Keys"), ""));
            p.Robot = PlayerPrefs.GetString(Key("Robot"), "");
            p.Kit = PlayerPrefs.GetInt(Key("Kit"), 0);
            p.Robe = Mathf.Clamp(PlayerPrefs.GetInt(Key("Robe"), 0), 0, 3);
            return p;
        }

        public void SaveOutfit() => PlayerPrefs.SetString(Key("Outfit"), Outfit.ToString());
        public void SaveFridge() { PlayerPrefs.SetString(Key("Fridge"), Fridge.Save()); PlayerPrefs.Save(); }
        public void SaveSavings() { PlayerPrefs.SetString(Key("Savings"), Savings.Save()); PlayerPrefs.Save(); }
        public void SaveRecord() { PlayerPrefs.SetString(Key("Record"), Record.Save()); PlayerPrefs.Save(); }
        public void SavePets() { for (int i = 0; i < Pets.Length; i++) if (Pets[i] != null) PlayerPrefs.SetString(Key("Pet" + i), Pets[i].Save()); PlayerPrefs.Save(); }

        public void SaveRobot() { PlayerPrefs.SetString(Key("Robot"), Robot); PlayerPrefs.Save(); }
        public void SaveKit() { PlayerPrefs.SetInt(Key("Kit"), Kit); PlayerPrefs.Save(); }
        public void SaveRobe() { PlayerPrefs.SetInt(Key("Robe"), Robe); PlayerPrefs.Save(); }
        public void SaveKeys() { PlayerPrefs.SetString(Key("Keys"), Keys.Save()); PlayerPrefs.Save(); }

        public void SaveNest()
        {
            PlayerPrefs.SetString(Key("Bedroom"), Nest.Save());
            var off = new System.Collections.Generic.List<string>();
            for (int i = 0; i < Furniture.All.Length; i++) if ((LampsOff >> i & 1ul) != 0) off.Add(Furniture.All[i].Name); // by name: the catalogue may grow
            PlayerPrefs.SetString(Key("LampsOff"), string.Join(";", off));
            PlayerPrefs.Save();
        }
    }
}
