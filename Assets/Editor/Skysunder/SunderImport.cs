using UnityEditor;
using UnityEngine;

/// <summary>
/// How Unity should read Skysunder's models (Assets/Resources/Skysunder), so that nothing has to be set by hand.
/// It has an assembly of its own: it must be there before the models are, even while something else doesn't compile.
/// </summary>
public class SunderImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 3;

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Resources/Skysunder/")) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = 1f;
        m.useFileScale = true;
        m.bakeAxisConversion = false; // SunderLook counts on the parts standing as Blender left them
        m.preserveHierarchy = true; // the game tells the parts by their names
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None;
        m.generateSecondaryUV = false;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.isReadable = false;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; // see SunderLook
    }

    /// <summary>The fighters' tangents aren't what they usually are, but the way out for the ink round them: see SunderEdge and SunderBody.shader.</summary>
    void OnPostprocessModel(GameObject model)
    {
        if (assetPath != "Assets/Resources/Skysunder/Kiln.fbx" && assetPath != "Assets/Resources/Skysunder/Tarn.fbx") return;
        foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = filter.sharedMesh;
            if (mesh != null) mesh.tangents = SunderEdge.Outward(mesh.vertices, mesh.normals, mesh.triangles);
        }
    }
}
