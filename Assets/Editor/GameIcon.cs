using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// The icon of the built game: its file, its window and the taskbar. The settings that would hold it aren't in git, so it's put in here,
/// on editor load and before builds. An icon you've picked yourself in the Player settings stays. Drawn by Art/Icon/icon.py.
/// </summary>
[InitializeOnLoad]
public class GameIcon : IPreprocessBuildWithReport
{
    const string Folder = "Assets/Editor/Icon/", Big = Folder + "Icon.png", Small = Folder + "IconSmall.png";

    static GameIcon() { EditorApplication.delayCall += Apply; }

    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport report) => Apply();

    [MenuItem("Tools/1v1 Arena/Put The Icon In Builds")]
    static void Apply()
    {
        Texture2D big = Load(Big), small = Load(Small);
        if (big == null || small == null) return;
        var target = NamedBuildTarget.Standalone;
        var now = PlayerSettings.GetIcons(target, IconKind.Any);
        if (now.Any(icon => icon != null && !AssetDatabase.GetAssetPath(icon).StartsWith(Folder))) return;
        var icons = PlayerSettings.GetIconSizes(target, IconKind.Any).Select(size => size <= 48 ? small : big).ToArray();
        if (!icons.SequenceEqual(now)) PlayerSettings.SetIcons(target, icons, IconKind.Any);
    }

    static Texture2D Load(string path)
    {
        if (AssetImporter.GetAtPath(path) is TextureImporter importer && (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.npotScale != TextureImporterNPOTScale.None || !importer.alphaIsTransparency))
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
