// Read-only Edit Mode verification. Opens missing scenes additively and closes them again.
// Run with: unity cmd script run --file AgentScripts/VerifyMap2Boss.cs --entry VerifyMap2Boss.Main
using System;
using System.Collections.Generic;
using System.Linq;
using BabelBlockout;
using BabelBlockout.Narrative;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

public static class VerifyMap2Boss
{
    const string Village = "Assets/Scenes/02_Village_Blockout.unity";
    const string Map2 = "Assets/Scenes/05.unity"; // Map2 was renamed to 05
    const string Boss = "Assets/Scenes/Boss.unity";
    const string Profile = "Assets/Settings/Build Profiles/Quest 3 - Museum and Gardens.asset";
    const float EyeHeight = 1.65f;

    public static object Main()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode required.");
        var dirty = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
            .Where(s => s.isDirty).Select(s => s.path).ToArray();
        Check(dirty.Length == 0, "Unsaved scenes: " + string.Join(", ", dirty));

        var active = SceneManager.GetActiveScene();
        var opened = new List<Scene>();
        try
        {
            var village = Load(Village, opened);
            var map = Load(Map2, opened);
            var boss = Load(Boss, opened);
            Physics.SyncTransforms();

            var villageRig = CheckPlayer(village);
            var sequence = All<TrialPortalSequence>(village).Single();
            var fade = sequence.portals[0].fadeShader;
            Check(fade != null, "A1 fade shader is missing.");
            CheckPortal(sequence.portals[2], Map2, "Map2Entry", NarrativeGate.A3, fade);
            var tower = All<TrialDoorPortal>(village).Single(p => p.requiredGate == NarrativeGate.Tower);
            CheckPortal(tower, Boss, "BossEntry", NarrativeGate.Tower, fade);
            Check(tower.GetComponent<NarrativeGateController>().viewer == villageRig.Camera.transform, "Tower viewer is missing.");
            var a3Return = Arrival(village, TrialProgress.A3ReturnArrivalId);
            var bossReturn = Arrival(village, "BossReturn");
            Check(sequence.portals[2].transform.InverseTransformPoint(a3Return.position).z < -.15f, "A3Return must be in front of A3.");
            Check(tower.transform.InverseTransformPoint(bossReturn.position).z < -.15f, "BossReturn must be in front of the tower threshold.");

            var mapRig = CheckPlayer(map);
            var mapEntry = Arrival(map, "Map2Entry");
            var mapExit = All<TrialDoorPortal>(map).Single();
            CheckReturn(mapExit, mapRig, TrialProgress.A3ReturnArrivalId, NarrativeGate.A3Return, fade);
            var reward = All<FragmentPickup>(map).Single();
            Check(reward.name.StartsWith(TrialProgress.A3Fragment, StringComparison.Ordinal)
                && reward.kind == PickupKind.Symbol && reward.offering != null && !reward.symbolReadyOnApproach
                && !reward.Ready && reward.visual != null
                && reward.viewer == mapRig.Camera.transform && reward.safeFloors.Length > 0,
                "Map2 must have an A3 fragment sealed by the offering puzzle and wired to the XR viewer.");
            Check(mapExit.sealVisual != null && mapExit.sealVisual.activeSelf,
                "Map2's return seal must be present in the saved scene.");
            Check(NarrativeAccess.Allows(NarrativeGate.A3Return) == TrialProgress.HasA3Fragment,
                "Map2 return gate must follow A3 fragment progress.");
            CheckEntryRig(mapEntry, mapRig);
            var pickupApproach = new Vector3(1.15f, 0f, -6.27f);
            var pickupFloor = StandingFloor(map, pickupApproach);
            Check(reward.safeFloors.Contains(pickupFloor.collider), "Map2 approach must be on a valid pickup floor.");
            var pickupOffset = Vector3.ProjectOnPlane(reward.transform.position - pickupApproach, Vector3.up);
            Check(pickupOffset.magnitude <= reward.radius, "Map2 pickup is outside the approach radius.");
            WalkableRoute(map, mapEntry.position - Vector3.up * EyeHeight, new Vector3(3.65f, 0f, 3.65f),
                new Vector3(3.65f, 0f, -3.65f), new Vector3(1.15f, 0f, -3.65f), pickupApproach,
                new Vector3(1.15f, 0f, -3.65f),
                ThresholdFeet(mapExit) - mapExit.transform.forward * .55f, ThresholdFeet(mapExit) + mapExit.transform.forward * .25f);

            var bossRig = CheckPlayer(boss);
            var bossEntry = Arrival(boss, "BossEntry");
            var bossExit = All<TrialDoorPortal>(boss).Single();
            CheckReturn(bossExit, bossRig, "BossReturn", NarrativeGate.None, fade);
            CheckEntryRig(bossEntry, bossRig);
            var passage = All<Transform>(boss).Single(t => t.name == "通往 Boss | Boss Passage Placeholder");
            Check(passage.GetComponentInChildren<TMPro.TMP_Text>() != null && passage.GetComponent<TrialDoorPortal>() == null,
                "Boss passage needs a visible placeholder sign.");
            var bossFeet = bossEntry.position - Vector3.up * EyeHeight;
            WalkableRoute(boss, bossFeet, passage.position);
            WalkableRoute(boss, bossFeet, ThresholdFeet(bossExit) - bossExit.transform.forward * .55f,
                ThresholdFeet(bossExit) + bossExit.transform.forward * .25f);

            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(Profile);
            Check(profile != null && profile.overrideGlobalScenes, "Quest profile scene override is missing.");
            CheckBuildList("EditorBuildSettings", EditorBuildSettings.globalScenes);
            CheckBuildList(profile.name, profile.scenes);

            return new
            {
                passed = true,
                activeCameras = new { village = 1, map2 = 1, boss = 1 },
                map2 = new { entryEye = mapEntry.position.ToString("F3"), reward = reward.transform.position.ToString("F3"),
                    returnPortal = mapExit.transform.position.ToString("F3"), villageReturnEye = a3Return.position.ToString("F3") },
                boss = new { entryEye = bossEntry.position.ToString("F3"), passage = passage.position.ToString("F3"),
                    returnPortal = bossExit.transform.position.ToString("F3"), villageReturnEye = bossReturn.position.ToString("F3") },
                buildLists = new[] {"EditorBuildSettings", profile.name}
            };
        }
        finally
        {
            if (active.isLoaded) SceneManager.SetActiveScene(active);
            foreach (var scene in opened)
                if (scene.isLoaded && !scene.isDirty) EditorSceneManager.CloseScene(scene, true);
        }
    }

    static T[] All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    static Scene Load(string path, List<Scene> opened)
    {
        var scene = SceneManager.GetSceneByPath(path);
        if (scene.isLoaded) return scene;
        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        opened.Add(scene);
        return scene;
    }

    static XROrigin CheckPlayer(Scene scene)
    {
        var rig = All<XROrigin>(scene).Single();
        var enabled = All<Camera>(scene).Where(c => c.isActiveAndEnabled).ToArray();
        Check(enabled.Length == 1 && enabled[0] == rig.Camera && rig.Camera.CompareTag("MainCamera") && !rig.Camera.orthographic,
            scene.name + " must have exactly one enabled perspective camera on the XR rig.");
        Check(rig.GetComponent<CharacterController>() is CharacterController body && body.enabled,
            scene.name + " has no enabled XR body.");
        Check(All<XRInteractionManager>(scene).Count(m => m.isActiveAndEnabled) == 1,
            scene.name + " must have one active XR Interaction Manager.");
        return rig;
    }

    static void CheckPortal(TrialDoorPortal portal, string path, string arrival, NarrativeGate gate, Shader fade)
    {
        Check(portal.isActiveAndEnabled && portal.destinationScene == path && portal.destinationArrivalId == arrival
            && portal.requiredGate == gate && portal.fadeShader == fade, "Incorrect portal: " + portal.name);
    }

    static void CheckReturn(TrialDoorPortal portal, XROrigin rig, string arrival, NarrativeGate gate, Shader fade)
    {
        CheckPortal(portal, Village, arrival, gate, fade);
        var controller = portal.GetComponent<NarrativeGateController>();
        Check(controller != null && controller.isActiveAndEnabled && controller.viewer == rig.Camera.transform
            && controller.sign != null, "Return portal is missing its viewer or sign.");
    }

    static Transform Arrival(Scene scene, string id)
    {
        var point = All<PortalArrivalPoint>(scene).Single(p => p.arrivalId == id);
        Check(point.isActiveAndEnabled, scene.name + " arrival is inactive: " + id);
        return point.transform;
    }

    static void CheckEntryRig(Transform arrival, XROrigin rig) =>
        Check(Vector3.Distance(arrival.position, rig.Camera.transform.position) < .02f &&
            Vector3.Angle(arrival.forward, rig.Camera.transform.forward) < 1f,
            "XR rig and arrival pose disagree in " + arrival.gameObject.scene.name);

    static Vector3 ThresholdFeet(TrialDoorPortal portal) => portal.transform.position - Vector3.up * 1.45f;

    static RaycastHit StandingFloor(Scene scene, Vector3 feet)
    {
        var floor = Physics.RaycastAll(feet + .3f * Vector3.up, Vector3.down, .6f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Where(hit => hit.collider.gameObject.scene == scene && hit.normal.y > .7f)
            .OrderBy(hit => hit.distance).FirstOrDefault();
        Check(floor.collider != null, $"Missing floor in {scene.name} at {feet:F2}.");
        var obstacle = Physics.OverlapCapsule(floor.point + .29f * Vector3.up, floor.point + 1.47f * Vector3.up, .23f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).FirstOrDefault(c =>
                c.gameObject.scene == scene && c.GetComponentInParent<XROrigin>() == null);
        Check(obstacle == null, $"Standing space blocked in {scene.name} at {feet:F2} by {obstacle?.name}.");
        return floor;
    }

    static void WalkableRoute(Scene scene, params Vector3[] points)
    {
        for (int i = 1; i < points.Length; i++)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(points[i - 1], points[i]) / .18f));
            for (int step = 0; step <= steps; step++)
                StandingFloor(scene, Vector3.Lerp(points[i - 1], points[i], (float)step / steps));
        }
    }

    static void CheckBuildList(string name, EditorBuildSettingsScene[] list)
    {
        foreach (string path in new[] {Map2, Boss})
            Check(list.Count(s => s.path == path) == 1 && list.Single(s => s.path == path).enabled,
                name + " needs exactly one enabled entry for " + path);
    }
}
