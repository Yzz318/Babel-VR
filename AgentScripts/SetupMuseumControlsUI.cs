using System;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupMuseumControlsUI
{
    const string ScenePath = "Assets/Scenes/01_Museum_Blockout.unity";

    public static string Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play Mode and wait for compilation.");

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var openScene = SceneManager.GetSceneAt(i);
            if (openScene.isDirty)
                throw new InvalidOperationException($"Unsaved scene: {openScene.path}");
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var museum = scene.GetRootGameObjects().Single(root => root.name == "01 MUSEUM | BABEL BLOCKOUT");
        var rig = museum.GetComponentsInChildren<XROrigin>().Single();
        var position = new Vector3(0.84f, 1.10f, -1.70f);
        var facing = Vector3.ProjectOnPlane(position - rig.Camera.transform.position, Vector3.up);
        var board = VRControlsUIBuilder.PrepareBoard(museum.transform, "Museum Movement Guide", position,
            Quaternion.LookRotation(facing), 1.44f, new Vector2(900f, 388f));

        VRControlsUIBuilder.Text(board, "Title", new Rect(42f, 27f, 810f, 76f), "HOW TO MOVE", 55f);
        var controller = VRControlsUIBuilder.DrawController(board, "Left Controller",
            new Rect(105f, 109f, 189f, 252f), false);
        var stick = controller.Stick + new Vector2(8f, -1f);
        VRControlsUIBuilder.Line(board, stick, new Vector2(333f, 140f), new Vector2(384f, 140f));
        VRControlsUIBuilder.Dot(board, stick);
        VRControlsUIBuilder.Text(board, "Left Stick", new Rect(404f, 116f, 441f, 62f), "LEFT STICK", 39f, true);
        VRControlsUIBuilder.Text(board, "Move", new Rect(404f, 188f, 441f, 133f),
            "Move in the direction\nyou are facing.", 38f);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException($"Could not save {ScenePath}.");

        return $"{board.name} at {position:F2}, {Vector3.Distance(rig.Camera.transform.position, position):F2} m from the starting view.";
    }
}
