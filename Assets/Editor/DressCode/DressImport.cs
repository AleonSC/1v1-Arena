using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read Dress Code's pictures (Assets/Resources/DressCode), so that nothing has to be set by hand.</summary>
public class DressImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        const string folder = "Assets/Resources/DressCode/";
        if (!assetPath.StartsWith(folder)) return;
        bool flat = assetPath.StartsWith(folder + "Menu"); // for the screen. The others are worn, or lie on the stage
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = flat; // the shaders do that themselves
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = flat;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = !flat;
        t.filterMode = flat ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.anisoLevel = flat ? 1 : 8;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
