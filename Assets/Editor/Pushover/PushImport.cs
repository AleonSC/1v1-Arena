using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Pushover's pictures (Assets/Resources/Pushover), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before they are, even while something else doesn't compile.
/// </summary>
public class PushImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Pushover/";

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool flat = name == "Icons" || name.StartsWith("Menu"), coin = name == "Coin"; // on the screen; and numbers, not colours
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 4096; // the panels are 3072 wide
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Trilinear;
        t.sRGBTexture = !coin;
        t.alphaIsTransparency = flat;
        t.mipmapEnabled = !name.StartsWith("Menu"); // the icons are drawn at half their size, or less
        t.anisoLevel = flat ? 0 : 8;
        t.textureCompression = coin || name == "Icons" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
    }
}
