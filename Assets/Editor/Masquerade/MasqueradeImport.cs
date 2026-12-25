using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Masquerade's models and pictures (Assets/Resources/Masquerade), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class MasqueradeImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Masquerade/";
    static readonly string[] Baked = { "Light", "Air", "Around" };

    bool Ours => assetPath.StartsWith(Folder);

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 1;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.bakeAxisConversion = false; // BallLook counts on the parts standing as Blender left them
        m.preserveHierarchy = true; // the game tells parts and materials by their names
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None; // the shader works them out
        m.generateSecondaryUV = false; // the room brings its own light map coordinates
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see BallLook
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
        t.alphaIsTransparency = menu; // elsewhere it's smoothness
        t.filterMode = FilterMode.Bilinear;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
        if (System.Array.IndexOf(Baked, name) >= 0)
        {
            // Numbers rather than colours. Only the view all round is ever wanted blurred.
            t.sRGBTexture = false;
            t.alphaSource = TextureImporterAlphaSource.None;
            t.wrapMode = TextureWrapMode.Clamp;
            t.mipmapEnabled = name == "Around";
            t.anisoLevel = 0;
            if (name == "Air") t.textureCompression = TextureImporterCompression.Uncompressed;
        }
        else
        {
            t.sRGBTexture = true;
            t.wrapMode = name == "Damask" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.mipmapEnabled = true;
            t.anisoLevel = menu ? 1 : 8;
        }
    }
}
