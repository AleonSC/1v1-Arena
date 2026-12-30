using System.IO;
using Den.Sim;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read the living room's models and pictures (Assets/Resources/Den), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class DenImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Den/";
    static readonly string[] Baked = { "Lamps", "Lamps1", "Lamps2", "Night", "Extra", "Around", "Bare", "YardLight", "GarageLamp", "GarageNight", "AtticLight", "AtticAround", "BasementLamp", "BasementNight" };

    bool Ours => assetPath.StartsWith(Folder);

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 10;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.preserveHierarchy = true; // the game looks parts up by name
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None; // the shader works them out
        m.generateSecondaryUV = false; // the room brings its own light map coordinates
        m.meshCompression = ModelImporterMeshCompression.Off;
        string model = Path.GetFileNameWithoutExtension(assetPath);
        m.isReadable = model == "Kid" || model == "Wear" || model == "Street"; // DenSkin.cs makes them bend, and DenStreet.cs turns them
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see DenLook
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool baked = System.Array.IndexOf(Baked, name) >= 0, bumps = name.EndsWith("Bumps");
        t.textureType = bumps ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.maxTextureSize = name == "Outside" ? 8192 : 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = name == "Prints" || name == "Shop"; // elsewhere it's smoothness
        t.filterMode = FilterMode.Bilinear;
        if (assetPath.StartsWith(Folder + "Tv/"))
        {
            // Pixel art: every dot stays a sharp square of the colour it is.
            t.sRGBTexture = true;
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.mipmapEnabled = name == "Sky"; // also seen from across the room
            t.anisoLevel = 0;
            t.textureCompression = TextureImporterCompression.Uncompressed;
        }
        else if (baked)
        {
            // Numbers rather than colours. Only the panoramas are ever wanted blurred.
            t.sRGBTexture = false;
            t.alphaSource = name == "Lamps1" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; // there it's one more lamp's
            t.wrapMode = name.EndsWith("Around") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.mipmapEnabled = name.EndsWith("Around");
            t.anisoLevel = 0;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
        else
        {
            if (!bumps) t.sRGBTexture = true;
            t.wrapMode = name == "ArcadeAd" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.mipmapEnabled = true;
            t.anisoLevel = 8;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }

    /// <summary>Blender builds the room from the same floor plan as the game. Run this after changing Floor.cs, then see Art/Den/README.md.</summary>
    [MenuItem("Tools/1v1 Arena/Write Den Layout For Blender")]
    static void WriteLayout()
    {
        string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art", "Den", "layout.json");
        File.WriteAllText(path, Floor.Json());
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(path), "tracks.json"), Course.Json());
        Debug.Log("1v1 Arena: wrote " + path + " and tracks.json");
    }
}
