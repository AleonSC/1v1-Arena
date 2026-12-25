using System.IO;
using Moon.Sim;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read the models and pictures of Moonshadow (Assets/Resources/Moonshadow), so that nothing has to be set by
/// hand. It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class MoonImport : AssetPostprocessor
{
    bool Ours => assetPath.StartsWith("Assets/Resources/Moonshadow/");

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 1;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.bakeAxisConversion = false; // MoonLook counts on the parts standing as Blender left them
        m.preserveHierarchy = true; // the game tells parts and materials by their names
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None;
        m.generateSecondaryUV = false; // the ninja keeps its bones where the second set would go
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.indexFormat = ModelImporterIndexFormat.Auto;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see MoonLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool bumps = name.EndsWith("Bumps"), flat = name.StartsWith("Menu") || name.StartsWith("Icon");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = flat;
        t.sRGBTexture = !bumps; // those hold slopes rather than colours
        t.wrapMode = flat ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.filterMode = flat ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.mipmapEnabled = true;
        t.anisoLevel = flat ? 1 : 8;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }

    /// <summary>The scripts in Art/Moonshadow build round these numbers: do this after changing Village.cs, then run them again.</summary>
    [MenuItem("Tools/1v1 Arena/Write Moonshadow Village For Blender")]
    static void WriteVillage()
    {
        var path = Path.Combine(Application.dataPath, "../Art/Moonshadow/village.json");
        File.WriteAllText(path, VillageJson.Write(Village.Place));
        Debug.Log("Written: " + Path.GetFullPath(path));
    }
}
