using System.IO;
using UnityEditor;

/// <summary>
/// How Unity should read Post Haste's pictures for the menu and its briefing (Assets/Resources/PostHaste), so that nothing has to be set by hand. The two
/// masters are Master0.bytes and Master1.bytes, which the game reads by itself.
/// </summary>
public class PostsImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 3;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/PostHaste/") || !Path.GetFileName(assetPath).StartsWith("Menu") && !Path.GetFileName(assetPath).StartsWith("Signs")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
        t.sRGBTexture = true;
        t.filterMode = UnityEngine.FilterMode.Bilinear;
        t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        t.mipmapEnabled = false;
        t.anisoLevel = 0;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
