using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read Half Light's pictures for the menu (Assets/Resources/HalfPipe), so that nothing has to be set by hand.</summary>
public class HalfImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 1;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/HalfPipe/")) return;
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
