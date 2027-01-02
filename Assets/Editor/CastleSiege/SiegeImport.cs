using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read the pictures of Castle Siege's kings (Assets/Resources/CastleSiege), so that nothing has to be set by hand.</summary>
public class SiegeImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/CastleSiege/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.alphaIsTransparency = true;
        t.filterMode = FilterMode.Trilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = true; // they are drawn at about a third of their size
        t.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
