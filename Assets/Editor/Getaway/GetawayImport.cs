using System.IO;
using Pursuit.Sim;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Getaway's models and pictures (Assets/Resources/Getaway), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class GetawayImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Getaway/";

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
        m.importTangents = ModelImporterTangents.None; // the shaders have no use for them
        m.generateSecondaryUV = false; // the second set says what everything is made of
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = Path.GetFileNameWithoutExtension(assetPath) == "Props"; // each block's are put together in one mesh: see GetawayCity
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see GetawayLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        bool light = Path.GetFileNameWithoutExtension(assetPath) == "Glow"; // the street lamps' light, not a picture of anything: see light.py
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = !light;
        t.filterMode = FilterMode.Bilinear;
        t.sRGBTexture = !light;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = !light;
        t.anisoLevel = 0;
        t.textureCompression = light ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
    }

    /// <summary>Blender builds the city from the same plan as the rules. Run this after changing City.cs, then see Art/Getaway/README.md.</summary>
    [MenuItem("Tools/1v1 Arena/Write City Layout For Blender")]
    static void WriteLayout()
    {
        string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "Getaway", "city.json");
        File.WriteAllText(path, Layout.Json());
        Debug.Log("1v1 Arena: wrote " + path);
    }
}
