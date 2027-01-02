using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read Guest of Horror's rooms, its people and its pictures for the menu (Assets/Resources/GuestOfHorror), so that nothing has to be set by hand.</summary>
public class ManorImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/GuestOfHorror/")) return;
        var t = (TextureImporter)assetImporter;
        bool menu = assetPath.Contains("/Menu"), cards = assetPath.EndsWith("/Cards.png");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.mipmapEnabled = false;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Point;
        t.alphaIsTransparency = menu || cards;
        t.sRGBTexture = menu || cards; // the rest is light and depth, or turned into light by the shader: what is read has to be what was written
        t.textureCompression = menu ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed; // half of a depth is no depth
    }
}
