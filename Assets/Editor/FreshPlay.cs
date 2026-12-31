using UnityEditor;

/// <summary>
/// Every press of Play begins with nothing left over from the last one. Unity 6.7 no longer sees to that by itself: static fields keep
/// what they had, but the sounds and pictures in them are gone, so games go silent and the console fills up with null textures and clips.
/// The setting isn't in git, so it's put right here, on editor load.
/// </summary>
[InitializeOnLoad]
public static class FreshPlay
{
    static FreshPlay() { EditorApplication.delayCall += Apply; }

    static void Apply()
    {
        if (EditorSettings.enterPlayModeOptionsEnabled && EditorSettings.enterPlayModeOptions == EnterPlayModeOptions.None) return;
        EditorSettings.enterPlayModeOptionsEnabled = true; // or Unity's own default counts, whatever the options say
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.None; // none left out: reload the scripts and the scene
    }
}
