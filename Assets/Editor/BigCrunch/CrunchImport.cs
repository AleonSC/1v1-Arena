using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read Big Crunch's pictures for the menu (Assets/Resources/BigCrunch), so that nothing has to be set by hand.</summary>
public class CrunchImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/BigCrunch/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 1024;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = false;
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = false;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
