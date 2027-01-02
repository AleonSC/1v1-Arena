using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read Pointed Out's pictures for the menu (Assets/Resources/PointedOut), so that nothing has to be set by hand.</summary>
public class PointedImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/PointedOut/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 1024;
        t.npotScale = TextureImporterNPOTScale.None;
        t.filterMode = FilterMode.Trilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = true;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
