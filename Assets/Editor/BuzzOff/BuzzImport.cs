using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Buzz Off's models and pictures (Assets/Resources/BuzzOff), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class BuzzImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/BuzzOff/";

    bool Ours => assetPath.StartsWith(Folder);
    string Name => Path.GetFileNameWithoutExtension(assetPath);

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
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see BuzzLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        bool light = Name.StartsWith("Light") || Name == "RugLight", table = Name == "Air" || Name == "Shine", menu = Name.StartsWith("Menu"), cut = Name == "Twig" || Name == "Fluff" || Name == "Pile", bumps = Name.EndsWith("Bumps");
        t.textureType = bumps ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.maxTextureSize = 4096;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = menu;
        t.filterMode = light || table || menu ? FilterMode.Bilinear : FilterMode.Trilinear;
        if (!bumps) t.sRGBTexture = !light && !table; // the rest hold colours
        t.wrapMode = light || table || menu || Name == "Rug" || Name == "Print" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.mipmapEnabled = !light && !table && !menu;
        t.mipMapsPreserveCoverage = cut; // or needles and pile would thin out with the distance
        t.alphaTestReferenceValue = 0.42f;
        t.anisoLevel = light || table || menu ? 0 : 8;
        t.textureCompression = table ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
    }
}
