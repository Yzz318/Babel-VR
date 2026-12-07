using System;
using System.IO;
using System.Linq;
using BabelBlockout;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Connects only A1 and the scene build list. Does not rebuild either scene.
public static class SetupLavaPillarPortal
{
    const string Village = "Assets/Scenes/02_Village_Blockout.unity";
    const string Destination = "Assets/Scenes/03_LavaPillar_Blockout.unity";
    const string Output = "Design/Babel_Blockout/LavaTrial/";

    public static object Main()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
            throw new Exception("Requires compiled scripts and idle Edit Mode.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination) == null)
            throw new Exception("Lava scene is missing.");
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BabelBlockout/PortalFX/PortalFade.shader");
        if (shader == null) throw new Exception("Portal fade shader is missing.");
        var village = SceneManager.GetSceneByPath(Village);
        if (!village.IsValid() || !village.isLoaded) village = EditorSceneManager.OpenScene(Village, OpenSceneMode.Additive);
        var sequence = village.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TrialPortalSequence>(true)).Single();
        if (sequence.portals.Length != 6 || sequence.portals[0] == null || !sequence.portals[0].name.StartsWith("A1 |"))
            throw new Exception("Expected A1 as the first of six portals.");
        var destination = SceneManager.GetSceneByPath(Destination);
        if (!destination.IsValid() || !destination.isLoaded)
            destination = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Additive);
        var arrival = destination.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PortalArrivalPoint>()).Single();
        Directory.CreateDirectory(Output);
        string backup = AssetDatabase.GenerateUniqueAssetPath(Output + "02_Village_BeforeA1SceneTravel.unity");
        if (!EditorSceneManager.SaveScene(village, backup, true)) throw new Exception("Village backup failed.");
        string buildBackup = Path.ChangeExtension(backup, ".BuildScenes.json");
        File.WriteAllText(buildBackup,
            Newtonsoft.Json.JsonConvert.SerializeObject(EditorBuildSettings.scenes.Select(s => new {s.path, s.enabled}).ToArray(), Newtonsoft.Json.Formatting.Indented));
        Undo.RecordObject(sequence.portals[0], "Connect A1 to lava pillar scene");
        sequence.portals[0].destinationScene = Destination;
        sequence.portals[0].fadeShader = shader;
        EditorUtility.SetDirty(sequence.portals[0]);
        var scenes = EditorBuildSettings.scenes.ToList();
        var entry = scenes.FirstOrDefault(s => s.path == Destination);
        if (entry == null) scenes.Add(new EditorBuildSettingsScene(Destination, true));
        else entry.enabled = true;
        EditorBuildSettings.scenes = scenes.ToArray();
        EditorSceneManager.MarkSceneDirty(village);
        if (!EditorSceneManager.SaveScene(village)) throw new Exception("Village save failed.");
        AssetDatabase.SaveAssets();
        return new {source = Village, portal = sequence.portals[0].name, destination = Destination,
            arrivalEye = arrival.transform.position.ToString("F3"), backup, buildBackup,
            otherPortalDestinations = sequence.portals.Skip(1).Select(p => p.destinationScene).ToArray(),
            buildScenes = scenes.Select(s => new {s.path,s.enabled}).ToArray()};
    }
}
