using UnityEditor;

/// <summary>
/// Scripts that change while you're playing (after a git pull, say) wait until you press Stop. The game lives in memory only, so if Unity
/// swapped them in halfway, everybody's profile and the whole living room would be gone, with an error every frame.
/// </summary>
[InitializeOnLoad]
public static class NoReloadInPlay
{
    static bool locked;

    static NoReloadInPlay() { EditorApplication.playModeStateChanged += Changed; }

    static void Changed(PlayModeStateChange now)
    {
        if (now == PlayModeStateChange.EnteredPlayMode && !locked)
        {
            locked = true;
            EditorApplication.LockReloadAssemblies();
        }
        else if (now == PlayModeStateChange.EnteredEditMode && locked)
        {
            locked = false;
            EditorApplication.UnlockReloadAssemblies();
        }
    }
}
