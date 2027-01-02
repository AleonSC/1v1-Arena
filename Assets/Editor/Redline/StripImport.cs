using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Redline's models and pictures (Assets/Resources/Redline), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class StripImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Redline/";

    bool Ours => assetPath.StartsWith(Folder);
    string Name => Path.GetFileNameWithoutExtension(assetPath);

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 3;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.preserveHierarchy = true; // the game looks parts up by name
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None;
        m.generateSecondaryUV = false; // the light is in the vertices
        m.meshCompression = ModelImporterMeshCompression.Off; // the texture coordinates hold colours, bit by bit
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see StripLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        bool light = Name.EndsWith("Light"), menu = Name.StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 4096;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = menu;
        t.filterMode = FilterMode.Bilinear;
        t.sRGBTexture = !light; // light, as the root of a quarter of it: numbers, not colours
        if (light) t.alphaSource = TextureImporterAlphaSource.None;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = light; // what stands on the ground looks it up blurred
        t.anisoLevel = 0;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
