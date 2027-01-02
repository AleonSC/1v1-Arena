using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read the pictures of No Picnic (Assets/Resources/NoPicnic), so that nothing has to be set by hand.</summary>
public class PicnicImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/NoPicnic/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 1024;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = true; // the cards are drawn much smaller than they are
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
