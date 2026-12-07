using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Profile;

public static class FinalizeA1BuildScenes
{
    const string Lava = "Assets/Scenes/03_LavaPillar_Blockout.unity";
    public static object Main()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            throw new Exception("Requires idle Edit Mode.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Lava) == null)
            throw new Exception("A1 scene is missing.");
        EditorBuildSettings.globalScenes = IncludeLava(EditorBuildSettings.globalScenes);
        var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(
            "Assets/Settings/Build Profiles/Quest 3 - Museum and Gardens.asset");
        if (profile == null) throw new Exception("Quest build profile is missing.");
        Undo.RecordObject(profile, "Include A1 in Quest build");
        profile.scenes = IncludeLava(profile.scenes);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return new {
            globalScenes = EditorBuildSettings.globalScenes.Select(s => new {s.path, s.enabled}).ToArray(),
            questScenes = profile.scenes.Select(s => new {s.path, s.enabled}).ToArray(),
            effectiveScenes = EditorBuildSettings.scenes.Select(s => new {s.path, s.enabled}).ToArray()
        };
    }
    static EditorBuildSettingsScene[] IncludeLava(EditorBuildSettingsScene[] current)
    {
        var scenes = current.ToList();
        var existing = scenes.FirstOrDefault(s => s.path == Lava);
        if (existing == null) scenes.Add(new EditorBuildSettingsScene(Lava, true));
        else existing.enabled = true;
        return scenes.ToArray();
    }
}
