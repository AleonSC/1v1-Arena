using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Cube Rage's models and pictures (Assets/Resources/CubeRage), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class CubeRageImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/CubeRage/";

    bool Ours => assetPath.StartsWith(Folder);

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 1;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.bakeAxisConversion = false;
        m.preserveHierarchy = true; // the game tells parts and materials by their names
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None;
        m.swapUVChannels = false; // the second one says where on Light.png a spot is
        m.generateSecondaryUV = false;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see CubeLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool light = name == "Light", menu = name.StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !light; // numbers, not colours
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaSource = menu ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        t.alphaIsTransparency = menu;
        t.filterMode = light ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.wrapMode = light || menu ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.mipmapEnabled = !light; // its pieces lie too close to each other for that
        t.anisoLevel = menu || light ? 1 : 8;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
