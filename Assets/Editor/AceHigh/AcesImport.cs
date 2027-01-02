using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Ace High's models and pictures (Assets/Resources/AceHigh), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class AcesImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/AceHigh/";

    bool Ours => assetPath.StartsWith(Folder);

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.bakeAxisConversion = false; // AcesLook counts on the parts standing as Blender left them
        m.preserveHierarchy = true; // the game tells the parts by their names
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None;
        m.generateSecondaryUV = false;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see AcesLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool menu = name.StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 4096;
        t.npotScale = TextureImporterNPOTScale.None;
        t.filterMode = FilterMode.Bilinear;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
        // The clouds and the shore hold numbers rather than colours.
        t.sRGBTexture = menu;
        t.alphaIsTransparency = menu;
        t.wrapMode = TextureWrapMode.Clamp;
        if (name == "Horizon") t.wrapModeU = TextureWrapMode.Repeat; // all the way round
        t.mipmapEnabled = name != "Horizon" && name != "Shore";
        t.anisoLevel = 1;
    }
}
