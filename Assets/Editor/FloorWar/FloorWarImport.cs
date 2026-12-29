using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Floor War's models and pictures (Assets/Resources/FloorWar), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class FloorWarImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/FloorWar/";

    bool Ours => assetPath.StartsWith(Folder);

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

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
        m.swapUVChannels = false;
        m.generateSecondaryUV = false;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see ToyLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool light = name.EndsWith("Light") || name.EndsWith("Air"); // baked light: numbers, not colours, and nothing may run into its neighbour
        bool cloth = name == "Sand" || name == "PlayMat";            // seen from low down, too
        var t = (TextureImporter)assetImporter;                      // the rest: the picture for the menu, in layers
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !light;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaSource = TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency = !light && !cloth; // Sand has its smoothness there
        t.filterMode = light ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.wrapMode = name == "Sand" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.mipmapEnabled = !light;
        t.anisoLevel = cloth ? 8 : 1;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
