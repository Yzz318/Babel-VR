using System;
using System.Linq;
using BabelBlockout;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupVillageControlsUI
{
    const string ScenePath = "Assets/Scenes/02_Village_Blockout.unity";
    const string VillageRootName = "02 VILLAGE | NIGHT ARRIVAL AT THE HANGING GARDENS";
    const string BoardName = "Village Controls Guide";

    public static object Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Open the village scene in Edit Mode.");

        var roots = scene.GetRootGameObjects();
        var village = roots.Single(root => root.name == VillageRootName);
        var arrival = roots.SelectMany(root => root.GetComponentsInChildren<PortalArrivalPoint>())
            .Single(point => string.IsNullOrEmpty(point.arrivalId)).transform;

        // Put the board at the right of the arrival view, clear of the palace's central sightline.
        var forward = Vector3.ProjectOnPlane(arrival.forward, Vector3.up).normalized;
        var right = Vector3.Cross(Vector3.up, forward);
        var horizontalOffset = 3.15f * forward + 1.42f * right;
        var position = arrival.position + horizontalOffset - .34f * Vector3.up;
        var rotation = Quaternion.LookRotation(horizontalOffset, Vector3.up);

        var board = VRControlsUIBuilder.PrepareBoard(village.transform, BoardName, position, rotation,
            2.15f, new Vector2(1200f, 760f));
        VRControlsUIBuilder.Text(board, "Title", new Rect(44f, 25f, 680f, 79f), "Controls", 63f);

        var left = VRControlsUIBuilder.DrawController(board, "Left Controller", new Rect(250f, 238f, 201f, 272f), false);
        var rightController = VRControlsUIBuilder.DrawController(board, "Right Controller", new Rect(473f, 238f, 201f, 272f), true);

        VRControlsUIBuilder.Line(board, left.Stick, new Vector2(281f, 254f), new Vector2(263f, 254f));
        VRControlsUIBuilder.Dot(board, left.Stick);
        VRControlsUIBuilder.Text(board, "Move Label", new Rect(44f, 225f, 216f, 58f), "Left stick", 40f, true);
        VRControlsUIBuilder.Text(board, "Move", new Rect(44f, 282f, 216f, 96f), "Walk where\nyou look", 36f);

        RightCallout(board, rightController.Stick, 152f, "Right stick");
        VRControlsUIBuilder.Text(board, "Turn and Teleport", new Rect(733f, 177f, 422f, 194f),
            "Left/right turns 45 deg\nBack turns 180 deg\nPush forward to aim\nRelease to teleport", 36f);

        // Keep the A printed on the controller visible beside the line endpoint.
        RightCallout(board, rightController.Primary + new Vector2(12f, 8f), 400f, "A button");
        VRControlsUIBuilder.Text(board, "Jump", new Rect(733f, 425f, 422f, 47f), "Jump", 36f);
        // A1 body-motion block sits in the free lower-left area, clear of the Grip leader line.
        VRControlsUIBuilder.Text(board, "A1 Label", new Rect(160f, 548f, 430f, 44f), "A1 lava trial only", 34f, true);
        VRControlsUIBuilder.Text(board, "Leap and Glide", new Rect(160f, 596f, 430f, 110f),
            "Hop in place to leap\nSwing both arms down to flap\nThumbstick move is off in A1", 28f);
        VRControlsUIBuilder.Line(board, new Vector2(85, 565), new Vector2(95, 570),
            new Vector2(100, 580), new Vector2(95, 590), new Vector2(85, 595),
            new Vector2(75, 590), new Vector2(70, 580), new Vector2(75, 570), new Vector2(85, 565));
        VRControlsUIBuilder.Line(board, new Vector2(85, 595), new Vector2(85, 626));
        VRControlsUIBuilder.Line(board, new Vector2(44, 602), new Vector2(85, 606), new Vector2(126, 602));
        VRControlsUIBuilder.Line(board, new Vector2(63, 652), new Vector2(85, 626), new Vector2(107, 652));
        VRControlsUIBuilder.Line(board, new Vector2(135, 644), new Vector2(135, 575));
        VRControlsUIBuilder.Line(board, new Vector2(126, 586), new Vector2(135, 575), new Vector2(144, 586));

        RightCallout(board, rightController.Grip, 648f, "Grip button");
        VRControlsUIBuilder.Text(board, "Cancel Teleport", new Rect(733f, 674f, 422f, 49f), "Cancel while aiming", 36f);

        return new { scene = scene.path, board = board.name, position = position.ToString("F2") };
    }

    static void RightCallout(RectTransform board, Vector2 anchor, float y, string label)
    {
        VRControlsUIBuilder.Line(board, anchor, new Vector2(683f, y), new Vector2(716f, y));
        VRControlsUIBuilder.Dot(board, anchor);
        VRControlsUIBuilder.Text(board, label + " Label", new Rect(733f, y - 26f, 422f, 52f), label, 40f, true);
    }
}
