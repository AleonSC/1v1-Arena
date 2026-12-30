using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Broadside's models and pictures (Assets/Resources/Broadside), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class BroadsideImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Broadside/";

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
        m.importTangents = ModelImporterTangents.None; // the shaders work them out
        m.generateSecondaryUV = false;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see ShipLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool menu = name.StartsWith("Menu") || assetPath.StartsWith(Folder + "Hud/"), numbers = name.EndsWith("Bumps") || name == "Ripples";
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = menu;
        t.filterMode = FilterMode.Bilinear;
        t.sRGBTexture = !numbers; // those hold slopes rather than colours
        t.wrapMode = menu ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        if (name == "Wave" || name == "Foam") t.wrapModeU = TextureWrapMode.Repeat; // they go round and round: see ShipPens
        t.mipmapEnabled = true;
        t.anisoLevel = menu ? 0 : 8;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
