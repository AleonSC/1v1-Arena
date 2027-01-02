using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read Hard Shoulder's pictures (Assets/Resources/HardShoulder), so that nothing has to be set by hand.</summary>
public class ShoulderImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        const string folder = "Assets/Resources/HardShoulder/";
        if (!assetPath.StartsWith(folder)) return;
        bool flat = assetPath.StartsWith(folder + "Icon") || assetPath.StartsWith(folder + "Menu"); // for the screen. The other holds the neon signs
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = flat; // the shader does that itself
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = flat;
        t.wrapMode = flat ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.mipmapEnabled = !assetPath.StartsWith(folder + "Menu");
        t.filterMode = flat ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.anisoLevel = flat ? 1 : 8;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
