using System.IO;
using FloorIsLava.Sim;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read the models and pictures of The Floor Is Lava (Assets/Resources/TheFloorIsLava), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class LavaImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/TheFloorIsLava/";
    static readonly string[] Baked = { "Light", "Heat", "AirRoom", "AirHeat", "Map" };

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
        m.importTangents = ModelImporterTangents.None; // the shader works them out
        m.generateSecondaryUV = false; // the house brings its own light map coordinates
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see LavaLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool baked = System.Array.IndexOf(Baked, name) >= 0, bumps = name.EndsWith("Bumps"), menu = name.StartsWith("Menu");
        t.textureType = bumps ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = menu; // elsewhere it's smoothness
        t.filterMode = FilterMode.Bilinear;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
        if (!bumps) t.sRGBTexture = !baked && name != "Flow"; // those are numbers rather than colours
        t.wrapMode = baked || menu ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.mipmapEnabled = !baked;
        t.anisoLevel = baked || menu ? 0 : 8;
        if (baked) t.alphaSource = TextureImporterAlphaSource.None;
    }

    /// <summary>Blender builds the house from the same plan as the game. Run this after changing House.cs, then see Art/TheFloorIsLava/README.md.</summary>
    [MenuItem("Tools/1v1 Arena/Write Lava Layout For Blender")]
    static void WriteLayout()
    {
        string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "TheFloorIsLava", "layout.json");
        File.WriteAllText(path, Layout.Json());
        Debug.Log("1v1 Arena: wrote " + path);
    }
}
