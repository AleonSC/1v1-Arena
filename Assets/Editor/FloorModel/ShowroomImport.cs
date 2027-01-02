using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read Floor Model's grain and its pictures for the menu (Assets/Resources/FloorModel), so that nothing has to be set by hand.</summary>
public class ShowroomImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/FloorModel/")) return;
        var t = (TextureImporter)assetImporter;
        bool grain = assetPath.EndsWith("/Grain.png"); // four grey sheets in one, not a picture
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.sRGBTexture = !grain;
        t.alphaIsTransparency = false;
        t.filterMode = grain ? FilterMode.Trilinear : FilterMode.Bilinear;
        t.wrapMode = grain ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.mipmapEnabled = grain;
        t.textureCompression = grain ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
    }
}
