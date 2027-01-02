using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Ricochet's suit and pictures (Assets/Resources/Ricochet), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before they are, even while something else doesn't compile.
/// </summary>
public class NeonImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Ricochet/";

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
        m.preserveHierarchy = true;
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None;
        m.generateSecondaryUV = false; // the second pair says which bones a corner hangs on, the third how much
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see NeonLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        bool menu = Name.StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Trilinear;
        t.alphaIsTransparency = menu;
        t.sRGBTexture = menu; // which way the suit looks, and how far to a strip of light: numbers, not colours
        if (!menu) t.alphaSource = TextureImporterAlphaSource.None;
        t.mipmapEnabled = !menu;
        t.anisoLevel = menu ? 0 : 4;
        t.textureCompression = menu ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed; // the strips have sharp edges
    }
}
