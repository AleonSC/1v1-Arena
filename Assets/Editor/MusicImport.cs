using UnityEditor;
using UnityEngine;

/// <summary>
/// Songs dropped into Assets/Resources/Music are set to stream from disk. Unity would otherwise unpack a whole song
/// into memory at once, which freezes the game for a moment and takes tens of megabytes.
/// </summary>
public class MusicImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Music/") || !assetImporter.importSettingsMissing) return; // only the first time: your own changes stay
        var importer = (AudioImporter)assetImporter;
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.Streaming;
        importer.defaultSampleSettings = settings;
    }
}
