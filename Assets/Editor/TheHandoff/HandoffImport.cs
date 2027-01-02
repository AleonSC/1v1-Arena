using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read the Handoff's models and pictures (Assets/Resources/TheHandoff), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class HandoffImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/TheHandoff/";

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
        m.generateSecondaryUV = false;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see BridgeLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool fog = name == "Fog", menu = name.StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !fog; // numbers, not colours
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaSource = menu ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        t.alphaIsTransparency = menu;
        t.filterMode = FilterMode.Trilinear;
        t.wrapMode = fog ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.mipmapEnabled = true;
        t.anisoLevel = 1;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
