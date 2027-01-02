using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Mixed Signals' pictures (Assets/Resources/MixedSignals), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before they are, even while something else doesn't compile.
/// </summary>
public class BeltImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/MixedSignals/";

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 3;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool menu = name.StartsWith("Menu"), light = name == "Light" || name == "Around", bumps = name.EndsWith("Normal");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 4096; // the words are 3072 wide
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = name.StartsWith("Person") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.filterMode = light ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.sRGBTexture = !light && !bumps; // numbers, not colours: the shaders work them out themselves
        t.alphaIsTransparency = menu;
        t.mipmapEnabled = !menu && !light;
        t.anisoLevel = menu || light ? 0 : 8;
        t.textureCompression = light ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; // squeezed light shows blocks on white walls
    }
}
