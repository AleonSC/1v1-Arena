using System.IO;
using UnityEditor;

/// <summary>
/// How Unity should read Sumo Ring's pictures for the menu (Assets/Resources/SumoRing), so that nothing has to be set by hand. Its
/// models are the .bytes next to them, which the game reads by itself.
/// </summary>
public class SumoImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/SumoRing/") || !Path.GetFileName(assetPath).StartsWith("Menu")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.sRGBTexture = true;
        t.filterMode = UnityEngine.FilterMode.Bilinear;
        t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        t.mipmapEnabled = false;
        t.anisoLevel = 0;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
