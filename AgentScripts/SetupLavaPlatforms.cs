using System;
using System.Linq;
using BabelBlockout;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupLavaPlatforms
{
    private const string ScenePath = "Assets/Scenes/03_LavaPillar_Blockout.unity";
    private const string UndoLabel = "Configure A1 moving pillars";

    public static object Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            EditorUtility.scriptCompilationFailed)
            throw new InvalidOperationException("Requires compiled scripts and idle Edit Mode.");

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException("Make the A1 lava pillar scene active before configuring it.");

        var route = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Single(transform => transform.name.StartsWith("02 Jump route |", StringComparison.Ordinal));
        var settings = new[]
        {
            (id: "P02", amplitude: new Vector3(0f, 0.22f, 0f), period: 5.8f),
            (id: "P03", amplitude: new Vector3(0.55f, 0f, 0f), period: 6.4f),
            (id: "P05", amplitude: new Vector3(0f, -0.42f, 0f), period: 6.8f),
            (id: "P07", amplitude: new Vector3(0.70f, 0f, 0f), period: 7.2f),
        };
        var pillars = settings.Select(setting => route.Cast<Transform>()
            .Single(child => child.name.StartsWith(setting.id + " |", StringComparison.Ordinal))).ToArray();

        foreach (var pillar in pillars)
        {
            var cap = pillar.Cast<Transform>()
                .Single(child => child.name.StartsWith("Landing cap |", StringComparison.Ordinal));
            if (!cap.TryGetComponent<BoxCollider>(out var collider) || !collider.enabled || collider.isTrigger)
                throw new InvalidOperationException(pillar.name + " is missing its solid landing collider.");
            if (pillar.GetComponentsInChildren<Rigidbody>(true).Any(body => body.transform != pillar))
                throw new InvalidOperationException(pillar.name + " contains an unexpected child Rigidbody.");
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoLabel);
        try
        {
            for (int index = 0; index < pillars.Length; index++)
                Configure(pillars[index], settings[index].amplitude, settings[index].period);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        return new
        {
            scene = scene.path,
            movingPillars = settings.Select(setting => new
            {
                pillar = setting.id,
                amplitude = setting.amplitude.ToString("F2"),
                cycleSeconds = setting.period
            }).ToArray()
        };
    }

    private static void Configure(Transform pillar, Vector3 amplitude, float period)
    {
        foreach (var child in pillar.GetComponentsInChildren<Transform>(true))
        {
            GameObject obj = child.gameObject;
            if (GameObjectUtility.GetStaticEditorFlags(obj) == 0)
                continue;

            Undo.RecordObject(obj, UndoLabel);
            GameObjectUtility.SetStaticEditorFlags(obj, 0);
        }

        var body = pillar.GetComponent<Rigidbody>();
        if (body == null)
            body = Undo.AddComponent<Rigidbody>(pillar.gameObject);
        Undo.RecordObject(body, UndoLabel);
        body.useGravity = false;
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.None;

        var platform = pillar.GetComponent<LavaMovingPlatform>();
        if (platform == null)
            platform = Undo.AddComponent<LavaMovingPlatform>(pillar.gameObject);
        var serialized = new SerializedObject(platform);
        serialized.FindProperty("localAmplitude").vector3Value = amplitude;
        serialized.FindProperty("cycleSeconds").floatValue = period;
        serialized.ApplyModifiedProperties();
    }
}
