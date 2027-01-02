using System.Globalization;
using System.IO;
using System.Linq;
using Rainbow.Sim;
using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read the models and pictures of Rainbow's End (Assets/Resources/RainbowsEnd), so that nothing has to be set by
/// hand. It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class RainbowImport : AssetPostprocessor
{
    bool Ours => assetPath.StartsWith("Assets/Resources/RainbowsEnd/");

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.bakeAxisConversion = false; // RainLook counts on the parts standing as Blender left them
        m.preserveHierarchy = true; // the game tells parts and materials by their names
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None;
        m.generateSecondaryUV = false; // light and shade are in the vertices
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see RainLook
    }

    void OnPreprocessTexture() // the picture in the menu
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
        t.sRGBTexture = true;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        t.mipmapEnabled = true;
        t.anisoLevel = 1;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }

    /// <summary>The scripts in Art/RainbowsEnd build round these numbers: do this after changing Course.cs, then run them again.</summary>
    [MenuItem("Tools/1v1 Arena/Write Rainbow's End Course For Blender")]
    static void WriteCourse()
    {
        var path = Path.Combine(Application.dataPath, "../Art/RainbowsEnd/course.json");
        File.WriteAllText(path, Json(new Course()));
        Debug.Log("Written: " + Path.GetFullPath(path));
    }

    static string Json(Course c)
    {
        string climbs = string.Join(",\n", c.Climbs.Select(k => $"  {{\"name\": \"{k.Name}\", \"left\": {F(k.Left)}, \"right\": {F(k.Right)}, \"bottom\": {F(k.Bottom)}, \"top\": {F(k.Top)}, \"z\": {F(k.Z)}, "
            + $"\"bare\": [{string.Join(", ", k.Bare.Select(r => $"[{F(r.x)}, {F(r.y)}, {F(r.width)}, {F(r.height)}]"))}]}}"));
        string solids = string.Join(",\n", c.Solids.Select(s => $"  {{\"name\": \"{s.Name}\", \"shape\": \"{s.Shape}\", \"way\": \"{s.Way}\", \"at\": {V(s.Home)}, \"half\": {V(s.Half)}, "
            + $"\"turn\": [{F(s.HomeTurn.x)}, {F(s.HomeTurn.y)}, {F(s.HomeTurn.z)}, {F(s.HomeTurn.w)}], \"far\": {F(s.Far)}}}"));
        return $"{{\n\"apart\": {F(Rules.Apart)}, \"pot\": {V(c.Pot)}, \"potRadius\": {F(Course.PotRadius)}, \"potHigh\": {F(Course.PotHigh)},\n"
            + $"\"wind\": [{F(c.WindFrom)}, {F(c.WindTo)}], \"bow\": [{F(c.BowFrom)}, {F(c.BowTop)}, {F(c.BowTo)}],\n"
            + $"\"flags\": [{string.Join(", ", c.Flags.Select(V))}],\n\"climbs\": [\n{climbs}],\n\"solids\": [\n{solids}]\n}}\n";
    }

    static string F(float v) => ((double)Mathf.Round(v * 10000f) / 10000.0).ToString("0.####", CultureInfo.InvariantCulture);
    static string V(Vector3 v) => $"[{F(v.x)}, {F(v.y)}, {F(v.z)}]";
}
