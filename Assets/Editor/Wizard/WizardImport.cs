using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Wizard Duel's models and pictures (Assets/Resources/Wizard), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class WizardImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Wizard/";

    bool Ours => assetPath.StartsWith(Folder);
    string Name => Path.GetFileNameWithoutExtension(assetPath);

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 1;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.preserveHierarchy = true; // the game looks parts up by name, and wicks are empty objects
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.CalculateMikk;
        m.generateSecondaryUV = false; // the hall brings its own light map coordinates
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        // The code moves the bones itself, but without a rig the robes might not follow them.
        m.animationType = Name == "Ember" || Name == "Frost" ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None;
        m.generateAnimations = ModelImporterGenerateAnimations.None;
        m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; // only for their names: see SaberRig.cs
    }

    /// <summary>The project leaves Unity's animation module out, so nothing of it may stay on a model.</summary>
    void OnPostprocessModel(GameObject model)
    {
        if (!Ours) return;
        var player = model.GetComponent("Animation");
        if (player != null) Object.DestroyImmediate(player);
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        bool icon = Name.StartsWith("Icon_");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        t.anisoLevel = 0;
        // The hall's light is numbers rather than colours, and nothing like its neighbours at the edge of a patch.
        t.sRGBTexture = icon;
        t.mipmapEnabled = icon;
        t.alphaSource = icon ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        t.alphaIsTransparency = icon;
        t.textureCompression = Name == "HallLight" ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
    }
}
