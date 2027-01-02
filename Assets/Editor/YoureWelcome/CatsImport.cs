using System.IO;
using Cats.Sim;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read You're Welcome's models and pictures (Assets/Resources/YoureWelcome), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class CatsImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/YoureWelcome/";

    bool Ours => assetPath.StartsWith(Folder);
    bool Rigged => Path.GetFileNameWithoutExtension(assetPath) is "Cat" or "Owner";

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.preserveHierarchy = true; // the game looks parts up by name
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None; // the shader has no use for them
        m.generateSecondaryUV = false; // the second set says what everything is made of
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        // The code moves the bones itself, but the body only follows them if its skin comes along. Without a rig it doesn't, and
        // neither does it with generateAnimations at None: that leaves out skins too, not just animations.
        m.animationType = Rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        m.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see CatsLook
    }

    void OnPostprocessModel(GameObject model)
    {
        if (Ours && Rigged && model.GetComponentInChildren<SkinnedMeshRenderer>(true) == null)
            Debug.LogError(assetPath + " came in without its skin: the body will stand still while its bones move.");
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        // Only the picture on the menu: see GameArt.
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
        t.filterMode = FilterMode.Bilinear;
        t.sRGBTexture = true;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = true;
        t.anisoLevel = 0;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }

    /// <summary>Blender builds the garden from the same plan as the rules. Run this after changing Garden.cs, then see Art/YoureWelcome/README.md.</summary>
    [MenuItem("Tools/1v1 Arena/Write Garden Layout For Blender")]
    static void WriteLayout()
    {
        string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "YoureWelcome", "garden.json");
        File.WriteAllText(path, Layout.Json());
        Debug.Log("1v1 Arena: wrote " + path);
    }
}
