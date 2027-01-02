using UnityEditor;
using UnityEngine;

/// <summary>How Unity should read Double Time's song and pictures (Assets/Resources/DoubleTime), so that nothing has to be set by hand.</summary>
public class SectorImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/DoubleTime/";

    // Raise this after changing anything below: Unity then imports the files again.
    public override uint GetVersion() => 2;

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var a = (AudioImporter)assetImporter;
        a.forceToMono = false;
        a.loadInBackground = true;
        var s = a.defaultSampleSettings;
        s.loadType = AudioClipLoadType.DecompressOnLoad; // the game cuts it up itself, and can only do that with all of it unpacked
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = 0.9f;
        s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        s.preloadAudioData = false;
        a.defaultSampleSettings = s;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var t = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("Signs.png") || assetPath.EndsWith("Koi.png"); // their colours are numbers for the shaders
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !data;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = !data;
        t.filterMode = data ? FilterMode.Trilinear : FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.mipmapEnabled = data;
        t.textureCompression = data ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
    }
}
