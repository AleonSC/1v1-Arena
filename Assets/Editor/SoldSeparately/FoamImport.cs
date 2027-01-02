using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Sold Separately's models and pictures (Assets/Resources/SoldSeparately), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class FoamImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/SoldSeparately/";

    bool Ours => assetPath.StartsWith(Folder);

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.bakeAxisConversion = false;
        m.preserveHierarchy = true; // the game tells parts and materials by their names
        m.importNormals = ModelImporterNormals.Import; // leaves have those of the tree they're on
        m.importTangents = ModelImporterTangents.None;
        m.swapUVChannels = false;
        m.generateSecondaryUV = false;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.indexFormat = ModelImporterIndexFormat.Auto;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see FoamLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        // Only the menu's picture is one: everything else is painted corner by corner
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaSource = TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency = Path.GetFileNameWithoutExtension(assetPath).StartsWith("Menu");
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = false;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
