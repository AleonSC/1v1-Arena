using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read Flesh Wound's picture for the menu (Assets/Resources/FleshWound, see GameArt), so that nothing has to be set by hand. The game itself has no art files.</summary>
public class FleshImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 1;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/FleshWound/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
        t.filterMode = FilterMode.Bilinear;
        t.sRGBTexture = true;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = true;
        t.anisoLevel = 0;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
