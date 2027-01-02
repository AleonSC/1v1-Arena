using System.IO;
using TrafficStop.Sim;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read the models and pictures of Probable Cause (Assets/Resources/ProbableCause), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class CauseImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/ProbableCause/";

    bool Ours => assetPath.StartsWith(Folder);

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
        m.isReadable = Path.GetFileNameWithoutExtension(assetPath) == "Road"; // what grows there is put together from these: see CauseRoad
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see CauseLook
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

    /// <summary>Blender builds the car round the same spots as the rules. Run this after changing Car.cs, then see Art/ProbableCause/README.md.</summary>
    [MenuItem("Tools/1v1 Arena/Write Car Layout For Blender")]
    static void WriteLayout()
    {
        string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "ProbableCause", "car.json");
        File.WriteAllText(path, Layout.Json());
        Debug.Log("1v1 Arena: wrote " + path);
    }
}
