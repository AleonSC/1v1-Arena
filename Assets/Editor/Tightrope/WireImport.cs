using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Tightrope's models and pictures (Assets/Resources/Tightrope), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class WireImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Tightrope/";

    bool Ours => assetPath.StartsWith(Folder);
    bool Rigged => Path.GetFileNameWithoutExtension(assetPath) == "Walker";

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 1;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.preserveHierarchy = true; // the game looks parts up by name
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None;
        m.generateSecondaryUV = false;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        // The code moves the bones itself, but the body only follows them if its skin comes along. Without a rig it doesn't, and
        // neither does it with generateAnimations at None: that leaves out skins too, not just animations.
        m.animationType = Rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        m.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see WireLook
    }

    void OnPostprocessModel(GameObject model)
    {
        if (Ours && Rigged && model.GetComponentInChildren<SkinnedMeshRenderer>(true) == null)
            Debug.LogError(assetPath + " came in without its skin: the body will stand still while its bones move.");
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = true;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
