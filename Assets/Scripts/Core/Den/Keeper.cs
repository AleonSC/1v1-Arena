using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// Sees to it that an update never costs anybody their bedroom, clothes or money. Unity keeps PlayerPrefs under the project's name, and without project settings in git that's the name of the
    /// folder it's in: download the game into another one, or give it another name, and everything would be gone. So there's a copy in a folder that never changes. A game that's new here starts from that one.
    ///
    /// The copies of before the last few times it was played are in Before/, one for each. To go back to one: close the game, put it in place of Save.txt, and raise the number in its second line above the one in there now.
    /// </summary>
    public static class Keeper
    {
        /// <summary>Everything that's worth keeping, by the name it has in PlayerPrefs. s: text, i: a whole number, f: any number. Whatever else gets saved for a player belongs in here too.</summary>
        static readonly (string Name, char Kind)[] all = All();
        const string StampName = "keptAt";
        const int Copies = 20;

        static (string, char)[] All()
        {
            var a = new List<(string, char)>();
            void Add(char kind, params string[] names) { foreach (string n in names) a.Add((n, kind)); }
            Add('s', "denOutfit", "denRecord", "denTrophies", "denFridge", "denSavings", "denBedroom", "denLampsOff", "denLampsDim", "denPet0", "denPet1", "denKeys", "denFavorites", "denRobot", "denSong", "gamesLeftOut", "DropQuizAsked", "joinAddress");
            Add('i', "denKit", "denRobe", "denGestured", "denEyes", "denTape", "arcadeHi", "muted", "postFx", "filmFlicker", "difficulty", "winScore", "wildcards", "gameSort");
            Add('f', "mouseSensitivity", "volume", "effectsVolume", "musicVolume", "denLamps", "apexBestLap2", "apexBestLapHarbour", "apexBestLapPass", "apexBestLapMesa", "apexBestLapOrbit");
            foreach (string lamp in Enum.GetNames(typeof(Lamp))) Add('f', "denLamp" + lamp);
            return a.ToArray();
        }

        static Keepsake last; // what's in the file
        static string folder;

        /// <summary>The same for every version. The editor has its own, so that one computer can play against itself.</summary>
        public static string Folder
        {
            get
            {
                if (folder != null) return folder;
                string home = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return folder = Path.Combine(string.IsNullOrEmpty(home) ? Application.persistentDataPath : home, "ThatDidntCount", Application.isEditor ? "Editor" : "Game");
            }
            set { folder = value; last = null; }
        }

        static string Kept => Path.Combine(Folder, "Save.txt");

        /// <summary>Before anything else is read from PlayerPrefs.</summary>
        public static void Open()
        {
            last = null;
            Try("read", () =>
            {
                if (!File.Exists(Kept)) return;
                last = Keepsake.Load(File.ReadAllText(Kept));
                PutBy();
            });
            bool bare = Bare;
            if (last != null && last.Counts(Own, bare)) { Take(last); return; }
            if (!bare) Save();
        }

        /// <summary>Everything that has changed, here and in the copy.</summary>
        public static void Save()
        {
            Try("write", () =>
            {
                var now = new Keepsake();
                if (last != null) foreach (var l in last.Lines) now.Lines[l.Key] = l.Value;
                foreach (var (name, kind) in all) if (PlayerPrefs.HasKey(name)) now.Lines[name] = Read(name, kind);
                if (last != null && last.Stamp == Own)
                {
                    now.Stamp = last.Stamp;
                    if (now.Save() == last.Save()) return;
                }
                now.Stamp = Math.Max(DateTime.UtcNow.Ticks, Math.Max(Own, last?.Stamp ?? 0) + 1);
                Directory.CreateDirectory(Folder);
                // Written next to the old one first, so that there's always a whole one.
                File.WriteAllText(Kept + ".new", now.Save());
                File.Copy(Kept + ".new", Kept, true);
                File.Delete(Kept + ".new");
                last = now;
                PlayerPrefs.SetString(StampName, now.Stamp.ToString(CultureInfo.InvariantCulture));
            });
            PlayerPrefs.Save();
        }

        /// <summary>Where a file or folder of the player's own is. It used to be with Unity's data, which goes by the project's name too: what's there comes along the first time.</summary>
        public static string Home(string name)
        {
            string to = Path.Combine(Folder, name), from = Path.Combine(Application.persistentDataPath, name);
            if (File.Exists(to) || Directory.Exists(to)) return to;
            bool there = true;
            Try("move", () =>
            {
                Directory.CreateDirectory(Folder);
                if (File.Exists(from)) File.Copy(from, to);
                else if (Directory.Exists(from))
                {
                    there = false;
                    string half = to + ".new"; // all of it or nothing
                    Directory.CreateDirectory(half);
                    foreach (string f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(half, Path.GetFileName(f)), true);
                    Directory.Move(half, to);
                    there = true;
                }
            });
            return there ? to : from;
        }

        static long Own => long.TryParse(PlayerPrefs.GetString(StampName, ""), NumberStyles.None, CultureInfo.InvariantCulture, out long n) ? n : 0;

        /// <summary>Nobody has played here yet.</summary>
        static bool Bare => !Array.Exists(all, k => k.Name.StartsWith("den", StringComparison.Ordinal) && PlayerPrefs.HasKey(k.Name));

        static string Read(string name, char kind) =>
            kind == 's' ? PlayerPrefs.GetString(name, "") : kind == 'i' ? PlayerPrefs.GetInt(name, 0).ToString(CultureInfo.InvariantCulture) : PlayerPrefs.GetFloat(name, 0f).ToString("R", CultureInfo.InvariantCulture);

        static void Take(Keepsake from)
        {
            foreach (var (name, kind) in all)
            {
                if (!from.Lines.TryGetValue(name, out string v)) continue;
                if (kind == 's') PlayerPrefs.SetString(name, v);
                else if (kind == 'i') { if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i)) PlayerPrefs.SetInt(name, i); }
                else if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float f)) PlayerPrefs.SetFloat(name, f);
            }
            PlayerPrefs.SetString(StampName, from.Stamp.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        /// <summary>A copy of the copy, whatever is in it, the way it was before today's game.</summary>
        static void PutBy()
        {
            string before = Path.Combine(Folder, "Before");
            string name = (last != null ? new DateTime(Math.Min(last.Stamp, DateTime.MaxValue.Ticks), DateTimeKind.Utc) : File.GetLastWriteTimeUtc(Kept)).ToString("yyyy-MM-dd HH-mm-ss-fff", CultureInfo.InvariantCulture);
            Directory.CreateDirectory(before);
            string to = Path.Combine(before, name + ".txt");
            if (!File.Exists(to)) File.Copy(Kept, to);
            var old = Directory.GetFiles(before, "????-??-?? ??-??-??-???.txt");
            Array.Sort(old, StringComparer.Ordinal);
            for (int i = 0; i < old.Length - Copies; i++) File.Delete(old[i]);
        }

        /// <summary>If the disk doesn't like it, there's still PlayerPrefs.</summary>
        static void Try(string what, Action it)
        {
            try { it(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException) { Debug.LogWarning($"Can't {what} the copy of what's saved: {e.Message}"); }
        }
    }
}
