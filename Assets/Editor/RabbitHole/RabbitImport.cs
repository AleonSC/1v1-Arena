using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read Rabbit Hole's pictures for the menu (Assets/Resources/RabbitHole), so that nothing has to be set by hand.</summary>
public class RabbitImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/RabbitHole/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = false;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
