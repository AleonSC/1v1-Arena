using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Claim Jumpers' models and pictures (Assets/Resources/ClaimJumpers), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class ClaimImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/ClaimJumpers/";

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
        m.importTangents = ModelImporterTangents.None;
        m.generateSecondaryUV = false; // the second pair says which bones a corner hangs on
        m.meshCompression = ModelImporterMeshCompression.Off; // the texture coordinates say what a face is made of
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see ClaimLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        bool menu = Name.StartsWith("Menu"), packed = Name == "Rock" || Name == "Hull", around = Name == "Nebula" || Name == "Planet";
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = menu;
        t.filterMode = FilterMode.Trilinear;
        t.sRGBTexture = !packed; // slopes and brightness: numbers, not colours
        if (packed || around) t.alphaSource = TextureImporterAlphaSource.None;
        t.wrapMode = packed || around ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.mipmapEnabled = packed || around; // things shine with a blurred nebula
        t.anisoLevel = packed ? 4 : 0;
        t.textureCompression = Name == "Nebula" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
    }
}
