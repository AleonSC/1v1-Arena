using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read the space station's models and pictures (Assets/Resources/LooseEnds), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class EndsImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/LooseEnds/";
    static readonly string[] Baked = { "Light", "Air", "Around" };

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
        m.importTangents = ModelImporterTangents.None; // the shader works them out
        m.generateSecondaryUV = false; // the station brings its own light map coordinates
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see EndsLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool baked = System.Array.IndexOf(Baked, name) >= 0, menu = name.StartsWith("Menu");
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = menu;
        t.filterMode = FilterMode.Bilinear;
        t.sRGBTexture = !baked; // numbers rather than colours
        t.alphaSource = TextureImporterAlphaSource.FromInput; // the lights' is the alarm, on its own
        t.wrapMode = name == "Earth" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.mipmapEnabled = name != "Light" && name != "Air" && !menu; // only the panorama is ever wanted blurred
        t.anisoLevel = baked || menu ? 0 : 8;
        t.textureCompression = name == "Air" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
    }
}
