using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read Quiet Please's sheets of print and its pictures for the menu (Assets/Resources/QuietPlease), so that nothing has to be set by hand.</summary>
public class QuietImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/QuietPlease/")) return;
        var t = (TextureImporter)assetImporter;
        bool menu = assetPath.Contains("/Menu");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 4096;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = menu;
        t.filterMode = menu ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.wrapMode = menu ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.mipmapEnabled = !menu;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
        if (menu) return;
        t.sRGBTexture = false; // how much ink there is, not a colour
        t.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
        t.anisoLevel = 8; // one looks along shelves and floors
    }
}
