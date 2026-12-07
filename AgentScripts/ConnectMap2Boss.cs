// Setup: writes Assets/Scenes/02_Village_Blockout.unity, 05.unity and Boss.unity,
// ProjectSettings/EditorBuildSettings.asset and the Quest 3 - Museum and Gardens Build Profile.
// Run with: unity cmd script run --file AgentScripts/ConnectMap2Boss.cs --entry ConnectMap2Boss.Main
using System;
using System.Collections.Generic;
using System.Linq;
using BabelBlockout;
using BabelBlockout.Narrative;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Object = UnityEngine.Object;

public static class ConnectMap2Boss
{
    const string Village = "Assets/Scenes/02_Village_Blockout.unity";
    const string Map2 = "Assets/Scenes/05.unity";
    const string Boss = "Assets/Scenes/Boss.unity";
    const string Profile = "Assets/Settings/Build Profiles/Quest 3 - Museum and Gardens.asset";
    const string Map2Entry = "Map2Entry";
    const string BossEntry = "BossEntry";
    const string BossReturn = "BossReturn";
    const string IntegrationRoot = "Main story | XR and portals";
    const float EyeHeight = 1.65f;
    const string Materials = "Assets/BabelBlockout/Narrative/Materials/";

    public static object Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Edit Mode required.");
        CheckCleanScenes();

        var original = SceneManager.GetActiveScene();
        var opened = new List<Scene>();
        try
        {
            var village = Open(Village, opened);
            var map = Open(Map2, opened);
            var boss = Open(Boss, opened);
            CheckCleanScenes();

            var profile = RequireAsset<BuildProfile>(Profile);
            var sequence = All<TrialPortalSequence>(village).Single();
            var a3 = sequence.portals[2];
            var tower = All<TrialDoorPortal>(village).Single(p => p.requiredGate == NarrativeGate.Tower);
            var fade = sequence.portals[0].fadeShader;
            if (!fade) throw new InvalidOperationException("A1 fade shader is missing.");
            var rigSource = All<XROrigin>(village).Single();
            var managerSource = All<XRInteractionManager>(village).Single();
            if (rigSource.transform.parent == null || managerSource.transform.parent != rigSource.transform.parent)
                throw new InvalidOperationException("The village XR origin and interaction manager must share a parent.");
            var previousBossReturn = All<PortalArrivalPoint>(village).SingleOrDefault(p => p.arrivalId == BossReturn);
            var mapRoot = ExistingIntegration(map, Map2Entry);
            var bossRoot = ExistingIntegration(boss, BossEntry);

            var gold = RequireAsset<Material>(Materials + "Guide gold.mat");
            var ink = RequireAsset<Material>(Materials + "Guide ink.mat");
            var teal = RequireAsset<Material>(Materials + "Fragment teal.mat");
            var font = RequireAsset<TMP_FontAsset>("Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset");
            Physics.SyncTransforms();

            var a3Return = All<PortalArrivalPoint>(village).Single(p => p.arrivalId == TrialProgress.A3ReturnArrivalId);
            Vector3 towerApproach = tower.transform.TransformPoint(new Vector3(0, 0, -2f));
            var towerFloor = Floor(village, towerApproach, 3f);
            var mapEntryFloor = Floor(map, new Vector3(1.15f, .4f, 3.65f));
            var mapThreshold = Floor(map, new Vector3(3.15f, .4f, -3.65f));
            var mapApproach = Floor(map, new Vector3(1.15f, .4f, -6.27f));
            var pedestal = All<Renderer>(map).Single(r => r.name == "Crystal_Stand").bounds;
            var mapPickup = new Vector3(pedestal.center.x, pedestal.max.y + .24f, pedestal.center.z);
            var bossEntryFloor = Floor(boss, new Vector3(-.75f, 6.45f, -26.65f));
            var bossThreshold = Floor(boss, new Vector3(-4.15f, 6.45f, -27f));
            var bossPassage = Floor(boss, new Vector3(-.75f, 6.45f, -27.7f));

            SceneManager.SetActiveScene(village);
            if (!previousBossReturn)
            {
                Arrival(tower.transform.parent, BossReturn, towerFloor.point + EyeHeight * Vector3.up, -tower.transform.forward);
                EditorSceneManager.MarkSceneDirty(village);
            }
            Connect(a3, Map2, Map2Entry, fade);
            Connect(tower, Boss, BossEntry, fade);
            SaveIfDirty(village);

            if (!mapRoot)
            {
                SceneManager.SetActiveScene(map);
                mapRoot = PrepareRoom(map, rigSource, mapEntryFloor.point, Vector3.back, Map2Entry);
                var viewer = mapRoot.GetComponentInChildren<XROrigin>().Camera.transform;
                var reward = Group("A3_01 | trial fragment", mapRoot, mapPickup, Quaternion.LookRotation(Vector3.back));
                var pickup = reward.gameObject.AddComponent<FragmentPickup>();
                pickup.kind = PickupKind.Symbol;
                pickup.symbolReadyOnApproach = true;
                pickup.viewer = viewer;
                pickup.radius = 1.5f;
                pickup.safeFloors = new[] {mapApproach.collider};
                pickup.visual = Box("Fragment", reward, Vector3.zero, new Vector3(.22f, .38f, .14f), teal).transform;
                pickup.visual.localRotation = Quaternion.Euler(15, 30, 25);
                pickup.prompt = Label("Fragment status", reward, new Vector3(0, .43f, -.10f),
                    "FRAGMENT  |  COME CLOSER", font, .62f, new Vector2(3f, .5f));
                ReturnPortal(mapRoot, mapThreshold.point, Vector3.right, viewer, TrialProgress.A3ReturnArrivalId,
                    NarrativeGate.A3Return, fade, gold, ink, teal, font);
                EditorSceneManager.MarkSceneDirty(map);
            }
            Place(mapRoot.GetComponentInChildren<TrialDoorPortal>().transform,
                mapThreshold.point + Vector3.up * 1.45f, Vector3.right);
            SaveIfDirty(map);

            if (!bossRoot)
            {
                SceneManager.SetActiveScene(boss);
                bossRoot = PrepareRoom(boss, rigSource, bossEntryFloor.point, Vector3.back, BossEntry);
                var viewer = bossRoot.GetComponentInChildren<XROrigin>().Camera.transform;
                var passage = Group("通往 Boss | Boss Passage Placeholder", bossRoot, bossPassage.point,
                    Quaternion.LookRotation(Vector3.back));
                Label("Boss passage sign", passage, new Vector3(0, 2.15f, -.05f),
                    "BOSS PASSAGE\nCOMING SOON", font, .72f, new Vector2(3.4f, .65f));
                ReturnPortal(bossRoot, bossThreshold.point, Vector3.left, viewer, BossReturn,
                    NarrativeGate.None, fade, gold, ink, teal, font);
                EditorSceneManager.MarkSceneDirty(boss);
            }
            Place(bossRoot.Find("通往 Boss | Boss Passage Placeholder"), bossPassage.point, Vector3.back);
            Place(bossRoot.GetComponentInChildren<TrialDoorPortal>().transform,
                bossThreshold.point + Vector3.up * 1.45f, Vector3.left);
            SaveIfDirty(boss);

            AddScenesToBuildLists(profile);
            return new
            {
                village = new { a3Return = a3Return.transform.position.ToString("F3"),
                    bossReturn = All<PortalArrivalPoint>(village).Single(p => p.arrivalId == BossReturn).transform.position.ToString("F3") },
                map2 = new { entryFeet = mapEntryFloor.point.ToString("F3"), pickup = mapPickup.ToString("F3"), returnFeet = mapThreshold.point.ToString("F3") },
                boss = new { entryFeet = bossEntryFloor.point.ToString("F3"), passage = bossPassage.point.ToString("F3"), returnFeet = bossThreshold.point.ToString("F3") }
            };
        }
        finally
        {
            if (original.isLoaded) SceneManager.SetActiveScene(original);
            foreach (var scene in opened)
                if (scene.isLoaded && !scene.isDirty) EditorSceneManager.CloseScene(scene, true);
        }
    }

    static T[] All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

    static void CheckCleanScenes()
    {
        var dirty = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Where(s => s.isDirty).ToArray();
        if (dirty.Length != 0)
            throw new InvalidOperationException("Unsaved scenes: " + string.Join(", ", dirty.Select(s => s.path)));
    }

    static Scene Open(string path, List<Scene> opened)
    {
        var scene = SceneManager.GetSceneByPath(path);
        if (scene.isLoaded) return scene;
        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        opened.Add(scene);
        return scene;
    }

    static T RequireAsset<T>(string path) where T : Object =>
        AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing asset: " + path);

    static Transform ExistingIntegration(Scene scene, string id)
    {
        var root = scene.GetRootGameObjects().SingleOrDefault(g => g.name == IntegrationRoot);
        if (root)
        {
            if (All<XROrigin>(scene).Length != 1 ||
                root.GetComponentsInChildren<PortalArrivalPoint>(true).Count(p => p.arrivalId == id) != 1 ||
                root.GetComponentsInChildren<TrialDoorPortal>(true).Length != 1)
                throw new InvalidOperationException("Incomplete existing integration in " + scene.path);
            return root.transform;
        }
        if (All<XROrigin>(scene).Length != 0 || All<PortalArrivalPoint>(scene).Any(p => p.arrivalId == id))
            throw new InvalidOperationException("Unexpected pre-existing XR rig or arrival in " + scene.path);
        _ = All<Camera>(scene).Single(c => c.CompareTag("MainCamera"));
        return null;
    }

    static RaycastHit Floor(Scene scene, Vector3 from, float distance = .65f)
    {
        var floor = Physics.RaycastAll(from, Vector3.down, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Where(h => h.collider.gameObject.scene == scene && h.normal.y > .7f)
            .OrderBy(h => h.distance)
            .FirstOrDefault();
        if (!floor.collider) throw new InvalidOperationException($"No walkable floor at {from:F3} in {scene.path}.");
        return floor;
    }

    static Transform PrepareRoom(Scene scene, XROrigin source, Vector3 feet, Vector3 facing, string id)
    {
        var importedCamera = All<Camera>(scene).Single(c => c.CompareTag("MainCamera"));
        importedCamera.gameObject.SetActive(false);
        var root = Group(IntegrationRoot, null, Vector3.zero, Quaternion.identity);
        var copy = Object.Instantiate(source.transform.parent.gameObject, root, true);
        copy.name = "Player | village XR rig and interaction manager";
        var rig = copy.GetComponentInChildren<XROrigin>(true);
        var manager = copy.GetComponentInChildren<XRInteractionManager>(true);
        foreach (var child in copy.transform.Cast<Transform>().ToArray())
            if (child != rig.transform && child != manager.transform) Object.DestroyImmediate(child.gameObject);
        rig.transform.SetPositionAndRotation(feet, Quaternion.LookRotation(facing));
        var camera = rig.Camera;
        rig.CameraFloorOffsetObject.transform.localPosition = Vector3.up * EyeHeight;
        camera.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        camera.enabled = true;
        foreach (var provider in rig.GetComponentsInChildren<LocomotionProvider>(true))
            if (provider is TeleportationProvider) provider.enabled = false;
        Arrival(root, id, feet + Vector3.up * EyeHeight, facing);
        return root;
    }

    static void Arrival(Transform parent, string id, Vector3 eye, Vector3 facing)
    {
        var point = Group("Arrival | " + id, parent, eye, Quaternion.LookRotation(facing));
        point.gameObject.AddComponent<PortalArrivalPoint>().arrivalId = id;
    }

    static void Connect(TrialDoorPortal portal, string scene, string arrival, Shader fade)
    {
        if (portal.destinationScene == scene && portal.destinationArrivalId == arrival && portal.fadeShader == fade)
            return;
        portal.destinationScene = scene;
        portal.destinationArrivalId = arrival;
        portal.fadeShader = fade;
        EditorSceneManager.MarkSceneDirty(portal.gameObject.scene);
    }

    static void ReturnPortal(Transform parent, Vector3 feet, Vector3 facing, Transform viewer,
        string arrival, NarrativeGate gate, Shader fade, Material frame, Material seal, Material lit, TMP_FontAsset font)
    {
        var threshold = Group("Return portal | village", parent, feet + Vector3.up * 1.45f, Quaternion.LookRotation(facing));
        var portal = threshold.gameObject.AddComponent<TrialDoorPortal>();
        portal.destinationScene = Village;
        portal.destinationArrivalId = arrival;
        portal.requiredGate = gate;
        portal.fadeShader = fade;
        portal.opening = new Vector2(1.55f, 2.6f);
        foreach (float x in new[] {-.865f, .865f})
            Box("Portal upright", threshold, new Vector3(x, -.12f, 0), new Vector3(.18f, 2.65f, .24f), frame);
        Box("Portal lintel", threshold, new Vector3(0, 1.3f, 0), new Vector3(1.92f, .17f, .24f), frame);
        if (gate != NarrativeGate.None)
            portal.sealVisual = Box("Fragment seal", threshold, new Vector3(0, -.12f, 0), new Vector3(1.55f, 2.65f, .07f), seal);
        portal.activeEffects = Box("Portal light", threshold, new Vector3(0, 1.24f, -.13f), new Vector3(1.55f, .055f, .06f), lit);
        portal.SetState(gate == NarrativeGate.None, false);
        var controller = threshold.gameObject.AddComponent<NarrativeGateController>();
        controller.viewer = viewer;
        controller.sign = Label("Return portal sign", threshold, new Vector3(0, 1.58f, -.14f),
            gate == NarrativeGate.None ? "RETURN TO THE COURTYARD" : "COLLECT THE FRAGMENT TO RETURN",
            font, .65f, new Vector2(2.75f, .65f));
    }

    static void Place(Transform target, Vector3 position, Vector3 facing)
    {
        var rotation = Quaternion.LookRotation(facing);
        if (target.position == position && target.rotation == rotation) return;
        target.SetPositionAndRotation(position, rotation);
        EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
    }

    static Transform Group(string name, Transform parent, Vector3 position, Quaternion rotation)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.SetPositionAndRotation(position, rotation);
        return group;
    }

    static GameObject Box(string name, Transform parent, Vector3 local, Vector3 size, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = local;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(box.GetComponent<Collider>());
        return box;
    }

    static TextMeshPro Label(string name, Transform parent, Vector3 local, string value, TMP_FontAsset font,
        float size, Vector2 bounds)
    {
        var label = Group(name, parent, parent.TransformPoint(local), parent.rotation).gameObject.AddComponent<TextMeshPro>();
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.color = new Color(.95f, .9f, .72f);
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = bounds;
        return label;
    }

    static void SaveIfDirty(Scene scene)
    {
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save " + scene.path);
    }

    static void AddScenesToBuildLists(BuildProfile profile)
    {
        var global = AddScenes(EditorBuildSettings.globalScenes);
        if (global != null) EditorBuildSettings.globalScenes = global;

        var quest = AddScenes(profile.scenes);
        if (quest != null)
        {
            profile.scenes = quest;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
        }
    }

    static EditorBuildSettingsScene[] AddScenes(EditorBuildSettingsScene[] current)
    {
        var updated = current.ToList();
        bool changed = false;
        foreach (string path in new[] {Map2, Boss})
        {
            int index = updated.FindIndex(s => s.path == path);
            if (index < 0) updated.Add(new EditorBuildSettingsScene(path, true));
            else if (!updated[index].enabled) updated[index] = new EditorBuildSettingsScene(path, true);
            else continue;
            changed = true;
        }
        return changed ? updated.ToArray() : null;
    }
}
