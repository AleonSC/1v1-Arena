using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>What this machine remembers of a player: how they look, what they've won, their life savings, and which games they like. Player 1 and player 2 each have one; online you're always the first.</summary>
    public sealed class Profile
    {
        public Outfit Outfit;
        public Record Record;
        /// <summary>Before the last match, to tell what's new.</summary>
        public Record Before;
        public Savings Savings;
        public ulong Picks;
        readonly int slot;

        Profile(int slot) => this.slot = slot;

        string Key(string what) => "den" + what + (slot == 0 ? "" : "2");

        public static Profile Load(int slot, ulong picks)
        {
            var p = new Profile(slot) { Picks = picks };
            p.Outfit = Outfit.Parse(PlayerPrefs.GetString(p.Key("Outfit"), ""), Locker.First(slot));
            p.Record = Record.Load(PlayerPrefs.GetString(p.Key("Record"), ""));
            p.Before = Record.Load(p.Record.Save());
            p.Savings = Savings.Load(PlayerPrefs.GetString(p.Key("Savings"), ""));
            return p;
        }

        public void SaveOutfit() => PlayerPrefs.SetString(Key("Outfit"), Outfit.ToString());
        public void SaveSavings() { PlayerPrefs.SetString(Key("Savings"), Savings.Save()); PlayerPrefs.Save(); }
        public void SaveRecord() { PlayerPrefs.SetString(Key("Record"), Record.Save()); PlayerPrefs.Save(); }
    }
}
