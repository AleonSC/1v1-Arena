using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Crash Test's models and pictures (Assets/Resources/CrashTest), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class CrashImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/CrashTest/";

    bool Ours => assetPath.StartsWith(Folder);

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
        m.importTangents = ModelImporterTangents.None; // the shader works them out
        m.generateSecondaryUV = false; // the lab brings its own light map coordinates, and people where their wounds go
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        // The code moves the bones itself, but without a rig the body might not follow them.
        m.animationType = Path.GetFileNameWithoutExtension(assetPath) == "Tester" ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None;
        m.generateAnimations = ModelImporterGenerateAnimations.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see CrashLook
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
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool light = name == "Light", around = name == "Around";
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = false;
        t.filterMode = FilterMode.Bilinear;
        t.sRGBTexture = !light && !around; // those two hold numbers rather than colours
        if (light || around) t.alphaSource = TextureImporterAlphaSource.None;
        t.wrapModeU = around ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.wrapModeV = TextureWrapMode.Clamp;
        t.mipmapEnabled = !light; // the panorama is blurred for dull surfaces
        t.anisoLevel = light || around ? 0 : 8;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
