using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Hush's models and pictures (Assets/Resources/Hush), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class HushImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Hush/";
    static readonly string[] Baked = { "Light", "Air", "Around", "TrainLight", "TrainAround" };
    static readonly string[] People = { "Overcoat", "Puffer", "Suit", "Trench", "Lady", "Denim", "Beret", "Hoodie", "Police", "Agent", "Shadow" };

    bool Ours => assetPath.StartsWith(Folder);
    bool Rigged => System.Array.IndexOf(People, Path.GetFileNameWithoutExtension(assetPath)) >= 0;

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.preserveHierarchy = true; // the game looks parts and bones up by name
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None; // the shader works them out
        m.generateSecondaryUV = false; // the station and the train bring their own light map coordinates
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        // The code moves the bones itself, but the body only follows them if its skin comes along: without a rig, or with
        // generateAnimations at None, it doesn't.
        m.animationType = Rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        m.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see HushLook
    }

    void OnPostprocessModel(GameObject model)
    {
        if (Ours && Rigged && model.GetComponentInChildren<SkinnedMeshRenderer>(true) == null)
            Debug.LogError(assetPath + " came in without its skin: the body will stand still while its bones move.");
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool baked = System.Array.IndexOf(Baked, name) >= 0, bumps = name.EndsWith("Bumps"), menu = name.StartsWith("Menu"), letters = name == "Board";
        bool somebody = assetPath.StartsWith(Folder + "People/"); // their own pictures, laid out once: nothing repeats
        t.textureType = bumps ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = menu;
        t.filterMode = FilterMode.Bilinear;
        // Numbers rather than colours. Only the panoramas are ever wanted blurred.
        t.sRGBTexture = !baked && !bumps && !letters;
        t.alphaSource = baked || letters ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput; // it's smoothness, but for the menu's
        t.wrapMode = baked || menu || letters || somebody || name == "Posters" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.mipmapEnabled = !baked || name.EndsWith("Around");
        t.anisoLevel = baked || menu ? 0 : 8;
        t.textureCompression = name == "Air" || letters ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
    }
}
