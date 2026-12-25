using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Ripcord's models and pictures (Assets/Resources/Ripcord), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class RipcordImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Ripcord/";

    bool Ours => assetPath.StartsWith(Folder);

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 1;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.bakeAxisConversion = false; // RipBeast.shader counts on the beasts lying as Blender left them
        m.preserveHierarchy = true; // the game tells parts and materials by their names
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None;
        m.swapUVChannels = false; // the beasts' movements are in these
        m.generateSecondaryUV = false;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see RipLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        bool menu = Path.GetFileNameWithoutExtension(assetPath).StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = true;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaSource = TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency = true;
        t.filterMode = FilterMode.Trilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = true;
        t.anisoLevel = menu ? 1 : 0;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
