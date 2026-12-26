using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Again's models and pictures (Assets/Resources/Loops), so that nothing has to be set by hand. It has an
/// assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class LoopsImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Loops/";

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
        m.importTangents = ModelImporterTangents.None;
        m.generateSecondaryUV = false;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see LoopsLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool menu = name.StartsWith("Menu"), light = name == "Light", digits = name == "Digits", brush = name == "Brush";
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = menu;
        t.filterMode = light || menu ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.sRGBTexture = true;
        t.wrapMode = brush ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.mipmapEnabled = !light && !menu && !digits; // the light's pieces lie too close together for smaller versions
        t.anisoLevel = light || menu || digits ? 1 : 8;
        t.textureCompression = light || digits || brush ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
    }
}
