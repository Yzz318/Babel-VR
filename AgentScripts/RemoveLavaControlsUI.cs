using System;
using System.Collections.Generic;
using System.Linq;
using BabelBlockout;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class RemoveLavaControlsUI
{
    const string ScenePath = "Assets/Scenes/03_LavaPillar_Blockout.unity";
    const string ControlsName = "A1 entry controls";

    public static object Main()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            EditorUtility.scriptCompilationFailed || scene.path != ScenePath || scene.isDirty)
            throw new InvalidOperationException("Open the saved A1 scene in idle Edit Mode first.");

        var roots = scene.GetRootGameObjects();
        var goal = roots.SelectMany(root => root.GetComponentsInChildren<LavaTrialGoal>(true)).Single();
        var pickupCanvas = RequirePrompt(goal.pickupPrompt, "Shard pickup prompt");
        var restoredCanvas = RequirePrompt(goal.restoredPrompt, "Shard restored and return prompt");
        var retainedPrompts = new[] { pickupCanvas.name, restoredCanvas.name };
        var controls = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .SingleOrDefault(item => item.name == ControlsName);
        if (controls == null)
            return new { scene = scene.path, removed = 0, retainedPrompts, saved = true };

        var controlsCanvas = controls.GetComponent<Canvas>();
        if (controls.parent != goal.transform || controlsCanvas == null ||
            controlsCanvas.renderMode != RenderMode.WorldSpace || pickupCanvas.transform.IsChildOf(controls) ||
            restoredCanvas.transform.IsChildOf(controls))
            throw new InvalidOperationException("The A1 controls Canvas hierarchy differs from the expected layout.");

        CheckReferences(roots, controls);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Remove A1 entry controls");
        try
        {
            Undo.DestroyObjectImmediate(controls.gameObject);
            if (goal.transform.Find(ControlsName) != null || goal.pickupPrompt != pickupCanvas.gameObject ||
                goal.restoredPrompt != restoredCanvas.gameObject)
                throw new InvalidOperationException("The A1 prompt changes did not match the expected result.");

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Failed to save the A1 scene.");
            Undo.CollapseUndoOperations(group);
            return new { scene = scene.path, removed = 1, retainedPrompts, saved = !scene.isDirty };
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    static Canvas RequirePrompt(GameObject prompt, string expectedName)
    {
        if (prompt == null || prompt.name != expectedName || !prompt.TryGetComponent<Canvas>(out var canvas))
            throw new InvalidOperationException("The A1 goal is missing its prompt Canvas: " + expectedName);
        return canvas;
    }

    static void CheckReferences(GameObject[] roots, Transform controls)
    {
        var targets = new HashSet<Object>();
        foreach (var item in controls.GetComponentsInChildren<Transform>(true))
        {
            targets.Add(item.gameObject);
            foreach (var component in item.GetComponents<Component>())
                if (component != null) targets.Add(component);
        }

        var references = new List<string>();
        foreach (var component in roots.SelectMany(root => root.GetComponentsInChildren<Component>(true)))
        {
            // Undo maintains hierarchy links when it deletes the controls subtree.
            if (component == null || component is Transform || targets.Contains(component)) continue;

            using (var serialized = new SerializedObject(component))
            {
                var property = serialized.GetIterator();
                while (property.Next(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference &&
                        targets.Contains(property.objectReferenceValue))
                        references.Add(component.name + " / " + component.GetType().Name + " / " + property.propertyPath);
            }
        }

        if (references.Count > 0)
            throw new InvalidOperationException("Scene components still reference the A1 controls: " +
                string.Join(", ", references));
    }
}
