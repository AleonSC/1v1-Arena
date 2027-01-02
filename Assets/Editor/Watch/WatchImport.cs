using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read the pictures of You Watch It (Assets/Resources/Watch), so that nothing has to be set by hand.</summary>
public class WatchImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 1;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Watch/")) return;
        var t = (TextureImporter)assetImporter;
        bool flat = assetPath.Contains("/Hud/") || assetPath.Contains("/Menu");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 4096;
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = TextureWrapMode.Clamp;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
        t.mipmapEnabled = !flat;
        t.filterMode = flat ? FilterMode.Bilinear : FilterMode.Trilinear;
        if (flat) { t.alphaIsTransparency = true; return; }
        t.sRGBTexture = false; // WatchFilm.shader works with the numbers as they are
        t.alphaSource = TextureImporterAlphaSource.None;
    }
}
