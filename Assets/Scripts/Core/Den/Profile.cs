using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>What this machine remembers of a player: how they look, what they've won, their life savings, their bedroom, which games they like, and the keys they've moved in each. Player 1 and player 2 each have one; online you're always the first.</summary>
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
        /// <summary>The bedroom, and which of the lamps in it are switched off: a bit for each piece. Only the first player's counts.</summary>
        public Nest Nest;
        public ulong LampsOff;
        /// <summary>The Pocket Pet and the Space Egg, or null for whichever they don't have.</summary>
        public readonly Pet[] Pets = new Pet[2];
        /// <summary>Their favorite robot in Spare Parts, or nothing: see Build.Text there.</summary>
        public string Robot;
        /// <summary>The keys they've moved, for each game apart. See GameManager.Keys.cs.</summary>
        public Keymaps Keys;
        readonly int slot;

        Profile(int slot) => this.slot = slot;

        string Key(string what) => "den" + what + (slot == 0 ? "" : "2");

        public static Profile Load(int slot, ulong picks)
        {
            var p = new Profile(slot) { Picks = picks };
            p.Outfit = Outfit.Parse(PlayerPrefs.GetString(p.Key("Outfit"), ""), Locker.First(slot));
            p.Record = Record.Load(PlayerPrefs.GetString(p.Key("Record"), ""));
            p.Before = Record.Load(p.Record.Save());
            p.Fridge = Fridge.Load(PlayerPrefs.GetString(p.Key("Fridge"), ""));
            p.Savings = Savings.Load(PlayerPrefs.GetString(p.Key("Savings"), ""));
            p.Nest = Nest.Load(PlayerPrefs.GetString(p.Key("Bedroom"), ""), name => p.Record.Has(Catalogue.Of(name)));
            foreach (string name in PlayerPrefs.GetString(p.Key("LampsOff"), "").Split(';')) { int i = Furniture.Find(name); if (i >= 0) p.LampsOff |= 1ul << i; }
            for (int i = 0; i < p.Pets.Length; i++) p.Pets[i] = Pet.Load(PlayerPrefs.GetString(p.Key("Pet" + i), ""), i == 1);
            p.Keys = Keymaps.Load(PlayerPrefs.GetString(p.Key("Keys"), ""));
            p.Robot = PlayerPrefs.GetString(p.Key("Robot"), "");
            return p;
        }

        public void SaveOutfit() => PlayerPrefs.SetString(Key("Outfit"), Outfit.ToString());
        public void SaveFridge() { PlayerPrefs.SetString(Key("Fridge"), Fridge.Save()); PlayerPrefs.Save(); }
        public void SaveSavings() { PlayerPrefs.SetString(Key("Savings"), Savings.Save()); PlayerPrefs.Save(); }
        public void SaveRecord() { PlayerPrefs.SetString(Key("Record"), Record.Save()); PlayerPrefs.Save(); }
        public void SavePets() { for (int i = 0; i < Pets.Length; i++) if (Pets[i] != null) PlayerPrefs.SetString(Key("Pet" + i), Pets[i].Save()); PlayerPrefs.Save(); }

        public void SaveRobot() { PlayerPrefs.SetString(Key("Robot"), Robot); PlayerPrefs.Save(); }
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
