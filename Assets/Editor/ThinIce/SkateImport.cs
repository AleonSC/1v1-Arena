using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Thin Ice's models and pictures (Assets/Resources/ThinIce), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class SkateImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/ThinIce/";

    bool Ours => assetPath.StartsWith(Folder);
    string Name => Path.GetFileNameWithoutExtension(assetPath);
    bool Rigged => Name == "Skater";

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
        m.importTangents = ModelImporterTangents.None; // the shader works them out
        m.generateSecondaryUV = false; // the canal brings its own light map coordinates
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        // The code moves the bones itself, but the body only follows them if its skin comes along. Without a rig it doesn't, and
        // neither does it with generateAnimations at None: that leaves out skins too, not just animations.
        m.animationType = Rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        m.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see SkateLook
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
        bool light = Name == "Fields" || Name == "Town" || Name == "Air", sky = Name == "Sky", menu = Name.StartsWith("Menu"), numbers = light || sky || Name == "Ice", bumps = Name.EndsWith("Bumps");
        t.textureType = bumps ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.maxTextureSize = 4096;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = menu;
        t.filterMode = light || menu ? FilterMode.Bilinear : FilterMode.Trilinear;
        if (!bumps) t.sRGBTexture = !numbers; // the rest hold colours
        if (light || sky) t.alphaSource = TextureImporterAlphaSource.None;
        t.wrapModeU = light || menu ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.wrapModeV = light || menu || sky ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.mipmapEnabled = !light && !menu; // the sky is blurred for dull surfaces
        t.anisoLevel = light || sky || menu ? 0 : 8;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
