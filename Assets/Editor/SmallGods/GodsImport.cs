using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Small Gods' models and pictures (Assets/Resources/SmallGods), so that nothing has to be set by hand: every
/// pixel of theirs is meant to be seen. It has an assembly of its own: it must be there before the models are, even while
/// something else doesn't compile.
/// </summary>
public class GodsImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/SmallGods/";
    static readonly string[] Endless = { "Wall", "Floor", "Wood" };

    bool Ours => assetPath.StartsWith(Folder);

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
        m.generateSecondaryUV = false;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see GodsLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool menu = name.StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = menu;
        t.filterMode = menu ? FilterMode.Bilinear : FilterMode.Point;
        t.sRGBTexture = true;
        t.wrapMode = System.Array.IndexOf(Endless, name) >= 0 ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.mipmapEnabled = false; // what is far away crackles
        t.anisoLevel = 0;
        t.textureCompression = menu ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
    }
}
