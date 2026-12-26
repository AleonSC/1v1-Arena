using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>The free build that friends play on (see Edition.cs): to make it, and to try it out without one.</summary>
public static class FriendPassMenu
{
    const string Try = "Tools/1v1 Arena/Play As Friend's Pass", Make = "Tools/1v1 Arena/Build Friend's Pass";

    /// <summary>Until the editor is closed.</summary>
    [MenuItem(Try)]
    static void Swap() => SessionState.SetBool(Edition.Trying, !Edition.Pass);

    [MenuItem(Try, true)]
    static bool Mark() { Menu.SetChecked(Try, Edition.Pass); return true; }

    /// <summary>For the platform that's chosen in Build Profiles, in a folder of its own, so that it never replaces the full game.</summary>
    [MenuItem(Make)]
    static void Build()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) scenes = new[] { SceneManager.GetActiveScene().path }; // the game doesn't mind which one it starts in
        if (scenes[0] == "") { EditorUtility.DisplayDialog("Friend's Pass", "Save the open scene first: a build needs one to start in.", "OK"); return; }

        var target = EditorUserBuildSettings.activeBuildTarget;
        string end = target == BuildTarget.StandaloneWindows64 || target == BuildTarget.StandaloneWindows ? ".exe" : target == BuildTarget.StandaloneOSX ? ".app" : target == BuildTarget.StandaloneLinux64 ? ".x86_64" : "";
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes, target = target, targetGroup = BuildPipeline.GetBuildTargetGroup(target),
            locationPathName = $"Builds/Friend Pass/{target}/{Application.productName}{end}", // the same name as the full game: that's how both find the same saves
            extraScriptingDefines = new[] { "FRIEND_PASS" },
        });
        if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(report.summary.outputPath);
        else if (report.summary.result == BuildResult.Failed) Debug.LogError("The Friend's Pass wasn't built: see the errors above.");
    }
}
