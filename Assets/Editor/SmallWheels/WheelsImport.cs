using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read what is painted in Small Wheels (Assets/Resources/SmallWheels), so that nothing has to be set by hand.</summary>
public class WheelsImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/SmallWheels/")) return;
        var t = (TextureImporter)assetImporter;
        bool menu = System.IO.Path.GetFileName(assetPath).StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = menu; // the shaders of the game want the numbers just as they are: see Wheels.cginc
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = false;
        t.filterMode = menu ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.anisoLevel = menu ? 1 : 8;
        t.mipmapEnabled = !menu;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
