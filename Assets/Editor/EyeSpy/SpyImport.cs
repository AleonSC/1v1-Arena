using System.IO;
using UnityEditor;

/// <summary>
/// How Unity should read Eye Spy's pictures (Assets/Resources/EyeSpy), so that nothing has to be set by hand. The island itself is
/// World.bytes, which the game reads by itself.
/// </summary>
public class SpyImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/EyeSpy/")) return;
        var t = (TextureImporter)assetImporter;
        bool menu = Path.GetFileNameWithoutExtension(assetPath).StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
        t.filterMode = menu ? UnityEngine.FilterMode.Bilinear : UnityEngine.FilterMode.Trilinear;
        t.sRGBTexture = true;
        t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        t.mipmapEnabled = !menu;
        t.anisoLevel = 0;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
