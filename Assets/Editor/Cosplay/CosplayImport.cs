using System.IO;
using UnityEditor;

/// <summary>
/// How Unity should read Say Cheese's pictures (Assets/Resources/Cosplay), so that nothing has to be set by hand. The hall itself is
/// World.bytes, which the game reads by itself.
/// </summary>
public class CosplayImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 1;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Cosplay/")) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool menu = name.StartsWith("Menu"), signs = name == "Signs", floor = name == "Floor";
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = !signs && !floor;
        t.sRGBTexture = !floor;
        t.filterMode = menu ? UnityEngine.FilterMode.Bilinear : UnityEngine.FilterMode.Trilinear;
        t.sRGBTexture = true;
        t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        t.mipmapEnabled = !menu;
        t.anisoLevel = signs ? 4 : 0;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
