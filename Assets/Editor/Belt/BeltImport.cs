using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Mixed Signals' pictures (Assets/Resources/Belt), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before they are, even while something else doesn't compile.
/// </summary>
public class BeltImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Belt/";

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 1;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var t = (TextureImporter)assetImporter;
        bool menu = Path.GetFileNameWithoutExtension(assetPath).StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 4096; // the words are 3072 wide
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Trilinear;
        t.sRGBTexture = true;
        t.alphaIsTransparency = menu;
        t.mipmapEnabled = !menu;
        t.anisoLevel = menu ? 0 : 8;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
