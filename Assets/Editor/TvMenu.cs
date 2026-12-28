using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The TVs in the living room show the end of rounds that were played on the same machine (see Highlights), and the list of games
/// four shots of them. This puts those from this one into the game, for everybody who hasn't played them yet. It can also play a
/// bit of every game that has no shots so far (see GameManager.Tour.cs).
/// </summary>
public static class TvMenu
{
    const string Asked = "TvMenu.Asked", Filming = "TvMenu.Filming"; // they last while Unity reloads the scripts for Play

    [MenuItem("Tools/1v1 Arena/Ship My TV Highlights")]
    static void Ship()
    {
        string to = Path.Combine(Application.dataPath, "Resources", Highlights.Shipped);
        var all = Directory.Exists(Highlights.Folder) ? Directory.GetFiles(Highlights.Folder, "*.jpg") : new string[0];
        Directory.CreateDirectory(to);
        foreach (string file in all) File.Copy(file, Path.Combine(to, Path.GetFileNameWithoutExtension(file) + ".bytes"), true); // as a picture Unity would unpack it, to ten times the size
        AssetDatabase.Refresh();
        int shots = Array.FindAll(all, f => f.EndsWith(Highlights.ShotsOf + ".jpg")).Length;
        Debug.Log($"1v1 Arena: the highlights of {all.Length - shots} games, and the shots of {shots}, are in {to}");
    }

    [MenuItem("Tools/1v1 Arena/Film Every Game")]
    static void Film()
    {
        SessionState.SetBool(Asked, true);
        if (!EditorApplication.isPlaying) EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Open() => EditorApplication.update += Watch;

    static void Watch()
    {
        if (SessionState.GetBool(Asked, false) && EditorApplication.isPlaying && GameManager.Instance != null)
        {
            SessionState.SetBool(Asked, false);
            int games = GameManager.Instance.StartTour();
            SessionState.SetBool(Filming, games > 0);
            Debug.Log(games > 0 ? $"1v1 Arena: filming {games} games, about {Mathf.CeilToInt(games * 21f / 60f)} minutes. Play along if you like; leave the match to stop."
                : "1v1 Arena: nothing to film. Every game has shots, or a match is on: go back to the living room first.");
        }
        else if (SessionState.GetBool(Filming, false) && !(EditorApplication.isPlaying && GameManager.Touring))
        {
            SessionState.SetBool(Filming, false);
            Ship();
        }
    }
}
