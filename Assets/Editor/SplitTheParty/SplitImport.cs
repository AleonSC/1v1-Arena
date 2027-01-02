using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read the pictures of Split the Party (Assets/Resources/SplitTheParty), so that nothing has to be set by hand.</summary>
public class SplitImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/SplitTheParty/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 1024;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = true; // faces and icons are drawn much smaller than they are;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
