using UnityEditor;

/// <summary>
/// Hard mode takes the duelists apart while the game runs (SaberDuel/SaberGore.cs), so it has to be able to read their models.
/// Everything else about them is as Unity does it by itself.
/// </summary>
public class SaberImport : AssetPostprocessor
{
    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 1;

    void OnPreprocessModel()
    {
        if (assetPath.StartsWith("Assets/Resources/Saber/")) ((ModelImporter)assetImporter).isReadable = true;
    }
}
