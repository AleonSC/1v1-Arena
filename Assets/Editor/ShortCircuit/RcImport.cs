using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read Short Circuit's pictures (Assets/Resources/ShortCircuit), so that nothing has to be set by hand.</summary>
public class RcImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/ShortCircuit/")) return;
        bool menu = assetPath.EndsWith("Menu.png");
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = true;
        t.maxTextureSize = menu ? 2048 : 4096; // a place fills the whole screen, and more
        t.npotScale = TextureImporterNPOTScale.None;
        t.filterMode = menu ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = !menu;
        t.anisoLevel = 0;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
