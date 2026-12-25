using System.IO;
using Tiny.Sim;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Small Town's models and pictures (Assets/Resources/SmallTown), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class TownImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/SmallTown/";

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
        m.isReadable = Path.GetFileNameWithoutExtension(assetPath) is "Hand" or "Props"; // bones go into the one and lawns are made of the other: see TownHand and TownView
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see TownLook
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

    /// <summary>Blender builds the town from the same plan as the rules. Run this after changing Town.cs, then see Art/SmallTown/README.md.</summary>
    [MenuItem("Tools/1v1 Arena/Write Town Layout For Blender")]
    static void WriteLayout()
    {
        string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "SmallTown", "town.json");
        File.WriteAllText(path, Layout.Json());
        Debug.Log("1v1 Arena: wrote " + path);
    }
}
