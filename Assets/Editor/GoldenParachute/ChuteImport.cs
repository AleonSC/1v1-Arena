using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Golden Parachute's models and pictures (Assets/Resources/GoldenParachute), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class ChuteImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/GoldenParachute/";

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
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None;
        m.swapUVChannels = false;
        m.generateSecondaryUV = false;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see ChuteLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool menu = name.StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaSource = menu ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        t.alphaIsTransparency = menu;
        t.filterMode = FilterMode.Trilinear;
        t.wrapMode = menu ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.mipmapEnabled = true;
        t.anisoLevel = menu ? 1 : 8;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
