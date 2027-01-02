using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read The Monologue's models and pictures (Assets/Resources/TheMonologue), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class MonologueImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/TheMonologue/";
    static readonly string[] Baked = { "Light", "Gloss", "Air" }, People = { "Hero", "Villain", "Henchman" };

    bool Ours => assetPath.StartsWith(Folder);
    bool Rigged => System.Array.IndexOf(People, Path.GetFileNameWithoutExtension(assetPath)) >= 0;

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
        m.importTangents = ModelImporterTangents.None;
        m.generateSecondaryUV = false; // the lair brings its own light map coordinates
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        // The code moves the bones itself, but the body only follows them if its skin comes along. Without a rig it doesn't, and
        // neither does it with generateAnimations at None: that leaves out skins too, not just animations.
        m.animationType = Rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        m.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see LairLook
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
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool baked = System.Array.IndexOf(Baked, name) >= 0, menu = name.StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        // The baked ones hold numbers rather than colours, and one island in them must not bleed into the next.
        t.sRGBTexture = !baked;
        t.alphaSource = baked ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency = menu;
        t.mipmapEnabled = !baked;
        t.anisoLevel = baked ? 0 : 4;
        t.textureCompression = name == "Air" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
    }
}
