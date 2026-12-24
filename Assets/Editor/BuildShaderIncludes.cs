using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The whole game is built from code at runtime, so no scene/material asset references the shaders it
/// uses. Builds then strip them (or their fog/lighting variants) and everything renders pink.
/// This forces the shaders and all fog and instancing variants into every build. Runs on editor load and before builds.
/// </summary>
[InitializeOnLoad]
public class BuildShaderIncludes : IPreprocessBuildWithReport
{
    static readonly string[] Shaders = { "Standard", "Sprites/Default" };

    static BuildShaderIncludes() { EditorApplication.delayCall += Apply; }

    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport report) => Apply();

    [MenuItem("Tools/1v1 Arena/Include Runtime Shaders In Builds")]
    static void Apply()
    {
        var settings = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
        if (settings == null) settings = GraphicsSettings.GetGraphicsSettings();
        if (settings == null) return;
        var so = new SerializedObject(settings);
        bool changed = false;

        var list = so.FindProperty("m_AlwaysIncludedShaders");
        if (list != null)
        {
            foreach (var name in Shaders)
            {
                var shader = Shader.Find(name);
                if (shader == null) continue;
                bool present = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) present = true;
                if (present) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                changed = true;
            }
        }

        // Fog is turned on from code, so automatic fog stripping would remove the fog variants.
        changed |= SetInt(so, "m_FogStripping", 1); // 1 = custom
        changed |= SetBool(so, "m_FogKeepLinear", true);
        changed |= SetBool(so, "m_FogKeepExp", true);
        changed |= SetBool(so, "m_FogKeepExp2", true);
        // Models are drawn many at a time (GPU instancing), but no material in the project says so before the game runs.
        changed |= SetInt(so, "m_InstancingStripping", 2); // 2 = keep all

        if (!changed) return;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log("1v1 Arena: added runtime shaders + fog and instancing variants to Graphics settings so builds aren't pink.");
    }

    static bool SetInt(SerializedObject so, string prop, int value)
    {
        var p = so.FindProperty(prop);
        if (p == null || p.intValue == value) return false;
        p.intValue = value;
        return true;
    }

    static bool SetBool(SerializedObject so, string prop, bool value)
    {
        var p = so.FindProperty(prop);
        if (p == null || p.boolValue == value) return false;
        p.boolValue = value;
        return true;
    }
}
