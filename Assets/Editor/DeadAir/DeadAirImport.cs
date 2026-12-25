using System.IO;
using Derelict.Sim;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Dead Air's models and pictures (Assets/Resources/DeadAir), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class DeadAirImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/DeadAir/";
    static readonly string[] Baked = { "Light", "Air", "Rooms" }, People = { "Boarder", "Operator" };

    bool Ours => assetPath.StartsWith(Folder);
    bool Rigged => System.Array.IndexOf(People, Path.GetFileNameWithoutExtension(assetPath)) >= 0;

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
        m.generateSecondaryUV = false; // the ship brings its own light map coordinates
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        // The code moves the bones itself, but the body only follows them if its skin comes along. Without a rig it doesn't, and
        // neither does it with generateAnimations at None: that leaves out skins too, not just animations.
        m.animationType = Rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        m.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see DeadAirLook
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
        bool baked = System.Array.IndexOf(Baked, name) >= 0, bumps = name.EndsWith("Bumps");
        t.textureType = bumps ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = false; // it's smoothness
        t.filterMode = FilterMode.Bilinear;
        if (baked)
        {
            // Numbers rather than colours. Only the panoramas are ever wanted blurred.
            t.sRGBTexture = false;
            t.alphaSource = TextureImporterAlphaSource.None;
            t.wrapMode = TextureWrapMode.Clamp;
            t.mipmapEnabled = name == "Rooms";
            t.anisoLevel = 0;
            t.textureCompression = name == "Air" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        }
        else
        {
            bool menu = name.StartsWith("Menu"); // the picture on the menu: see GameArt
            if (!bumps) t.sRGBTexture = true;
            if (menu) t.alphaIsTransparency = true;
            t.wrapMode = menu ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.mipmapEnabled = true;
            t.anisoLevel = 8;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }

    /// <summary>Blender builds the ship from the same deck plan as the rules. Run this after changing Ship.cs, then see Art/DeadAir/README.md.</summary>
    [MenuItem("Tools/1v1 Arena/Write Dead Air Layout For Blender")]
    static void WriteLayout()
    {
        string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "DeadAir", "layout.json");
        File.WriteAllText(path, Layout.Json());
        Debug.Log("1v1 Arena: wrote " + path);
    }
}
