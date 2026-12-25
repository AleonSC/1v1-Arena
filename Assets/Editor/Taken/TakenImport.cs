using System.IO;
using Abduction.Sim;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Taken's models and pictures (Assets/Resources/Taken), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class TakenImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Taken/";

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
        m.importTangents = ModelImporterTangents.None; // the shader has no use for them
        m.generateSecondaryUV = false; // the second set says what everything is made of
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = Path.GetFileNameWithoutExtension(assetPath) == "Plants"; // the fields are put together from these: see TakenFields
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see TakenLook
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

    /// <summary>Blender builds the farm from the same plan as the rules. Run this after changing Farm.cs, then see Art/Taken/README.md.</summary>
    [MenuItem("Tools/1v1 Arena/Write Farm Layout For Blender")]
    static void WriteLayout()
    {
        string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "Taken", "farm.json");
        File.WriteAllText(path, Layout.Json());
        Debug.Log("1v1 Arena: wrote " + path);
    }
}
