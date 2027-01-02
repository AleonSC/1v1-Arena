using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Kick the Can's pictures for the menu and its scoreboard (Assets/Resources/KickTheCan), so that nothing has to be set by hand. Everything else
/// in there is shaders, and shapes that TinStage reads itself.
/// It has an assembly of its own: it must be there before they are, even while something else doesn't compile.
/// </summary>
public class TinImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 3;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/KickTheCan/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 4096;
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Trilinear;
        t.alphaIsTransparency = true;
        t.sRGBTexture = true;
        t.mipmapEnabled = false;
        t.anisoLevel = 0;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
