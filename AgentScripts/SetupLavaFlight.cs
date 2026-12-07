using System;
using System.Linq;
using BabelBlockout;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Climbing;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

// Configures only the existing A1 rig. The caller saves the scene after editing.
public static class SetupLavaFlight
{
    const string ScenePath = "Assets/Scenes/03_LavaPillar_Blockout.unity";

    public static object Main()
    {
        var flight = Configure(SceneManager.GetActiveScene());
        return new { scene = flight.gameObject.scene.path, rig = flight.name };
    }

    public static LavaTrialFlight Configure(Scene scene)
    {
        if (EditorApplication.isPlaying || !scene.isLoaded || scene.path != ScenePath)
            throw new InvalidOperationException("Open the A1 lava scene in Edit Mode.");

        var roots = scene.GetRootGameObjects();
        var rig = roots.SelectMany(root => root.GetComponentsInChildren<XROrigin>(true)).Single();
        var arrival = roots.SelectMany(root => root.GetComponentsInChildren<PortalArrivalPoint>(true)).Single();
        var entry = roots.SelectMany(root => root.GetComponentsInChildren<BoxCollider>(true))
            .Single(collider => collider.name == "Entry platform");
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BabelBlockout/PortalFX/PortalFade.shader");
        if (shader == null || rig.Camera == null || rig.GetComponent<CharacterController>() == null)
            throw new InvalidOperationException("A1 needs its fade shader and tracked CharacterController rig.");

        var move = rig.GetComponentsInChildren<ContinuousMoveProvider>(true).Single();
        var gravity = rig.GetComponentsInChildren<GravityProvider>(true).Single();
        Undo.RecordObjects(new UnityEngine.Object[] { move, gravity }, "Configure A1 trial locomotion");
        // Cover both the GravityProvider and ContinuousMoveProvider's fallback.
        gravity.useGravity = false;
        gravity.updateCharacterControllerCenterEachFrame = false;
#pragma warning disable CS0618
        move.useGravity = false;
#pragma warning restore CS0618
        move.enableFly = false;
        EditorUtility.SetDirty(move);
        EditorUtility.SetDirty(gravity);

        foreach (var provider in rig.GetComponentsInChildren<LocomotionProvider>(true))
        {
            if (provider is not (JumpProvider or TeleportationProvider or ClimbProvider or GrabMoveProvider or TwoHandedGrabMoveProvider))
                continue;
            Undo.RecordObject(provider, "Disable inherited A1 locomotion shortcuts");
            provider.enabled = false;
            EditorUtility.SetDirty(provider);
        }

        var flight = rig.GetComponent<LavaTrialFlight>();
        if (flight == null) flight = Undo.AddComponent<LavaTrialFlight>(rig.gameObject);
        Undo.RecordObject(flight, "Configure A1 flight and fall reset");
        flight.Configure(arrival, entry, shader);
        EditorUtility.SetDirty(flight);
        EditorSceneManager.MarkSceneDirty(scene);
        return flight;
    }
}
