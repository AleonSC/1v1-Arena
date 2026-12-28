using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The TVs in the living room show the end of rounds that were played on the same machine (see Highlights), and the list of games four shots of them. This puts those from
/// this one into the game, for everybody who hasn't played them yet.
/// </summary>
public static class TvMenu
{
    [MenuItem("Tools/1v1 Arena/Ship My TV Highlights")]
    static void Ship()
    {
        string to = Path.Combine(Application.dataPath, "Resources", Highlights.Shipped);
        var all = Directory.Exists(Highlights.Folder) ? Directory.GetFiles(Highlights.Folder, "*.jpg") : new string[0];
        Directory.CreateDirectory(to);
        foreach (string file in all) File.Copy(file, Path.Combine(to, Path.GetFileNameWithoutExtension(file) + ".bytes"), true); // as a picture Unity would unpack it, to ten times the size
        AssetDatabase.Refresh();
        Debug.Log($"1v1 Arena: the highlights of {System.Array.FindAll(all, f => !f.EndsWith(Highlights.ShotsOf + ".jpg")).Length} games are in {to}");
    }
}
