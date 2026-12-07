// WRITES only Boss-owned objects in Assets/Scenes/Boss.unity, including its XR Origin and BossEntry.
// unity cmd script run --file AgentScripts/InstallBossCorridor.cs --entry InstallBossCorridor.Main --timeout 120
// Edit Mode; Boss active; all loaded scenes clean. Idempotent; reuses the paper meshes and victory event.
using System;
using System.Linq;
using BabelBlockout;
using BabelBlockout.Boss;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class InstallBossCorridor
{
    const string ScenePath = "Assets/Scenes/Boss.unity";
    static readonly Quaternion Facing = Quaternion.LookRotation(Vector3.back);

    static Transform Child(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child) return child;
        child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    static T Component<T>(GameObject go) where T : Component =>
        go.TryGetComponent<T>(out var component) ? component : go.AddComponent<T>();

    static Transform Mark(Transform root, string name, Vector3 point)
    {
        var marker = Child(root, name);
        marker.SetPositionAndRotation(point, Facing);
        return marker;
    }

    static BossCorridorGuard Guard(Transform root, string name, BossPaperVisual paper,
        float startX, float endX, float z)
    {
        var guard = Component<BossCorridorGuard>(paper.gameObject);
        guard.paper = paper;
        guard.patrolStart = Mark(root, name + " | A", new Vector3(startX, 1.85f, z));
        guard.patrolEnd = Mark(root, name + " | B", new Vector3(endX, 1.85f, z));
        paper.transform.position = guard.patrolStart.position;
        return guard;
    }

    static Mesh MakeGem()
    {
        const int sides = 6;
        var verts = new Vector3[sides * 6];
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2 / sides;
            float next = (i + 1) * Mathf.PI * 2 / sides;
            var a = new Vector3(.115f * Mathf.Cos(angle), .035f, .115f * Mathf.Sin(angle));
            var b = new Vector3(.115f * Mathf.Cos(next), .035f, .115f * Mathf.Sin(next));
            int k = i * 6;
            verts[k] = Vector3.up * .21f; verts[k + 1] = b; verts[k + 2] = a;
            verts[k + 3] = Vector3.down * .19f; verts[k + 4] = a; verts[k + 5] = b;
        }
        var mesh = new Mesh { name = "Boss summit crystal", vertices = verts };
        mesh.triangles = Enumerable.Range(0, verts.Length).ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static BossGoalCrystal Crystal(Transform root, Transform viewer)
    {
        var gem = Child(root, "Summit crystal");
        gem.position = new Vector3(-.75f, 7.19f, -27.9f);
        var mesh = Component<MeshFilter>(gem.gameObject);
        if (!mesh.sharedMesh) mesh.sharedMesh = MakeGem();
        var renderer = Component<MeshRenderer>(gem.gameObject);
        if (!renderer.sharedMaterial)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Boss crystal | turquoise" };
            mat.SetColor("_BaseColor", new Color(.05f, .82f, .95f));
            mat.SetFloat("_Smoothness", .8f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(.03f, .38f, .48f));
            renderer.sharedMaterial = mat;
        }
        var collider = Component<CapsuleCollider>(gem.gameObject);
        collider.radius = .12f;
        collider.height = .4f;
        var rb = Component<Rigidbody>(gem.gameObject);
        rb.isKinematic = true;
        rb.useGravity = false;
        var grab = Component<BossGoalCrystal>(gem.gameObject);
        grab.viewer = viewer;
        grab.throwOnDetach = false;
        grab.useDynamicAttach = true;
        return grab;
    }

    static void StairRamp(Transform root)
    {
        // A continuous collision surface just above the existing treads, below the rig's 45° slope limit.
        var low = new Vector3(-.56f, 1.85f, -19.15f);
        var high = new Vector3(-.56f, 6.09f, -24.55f);
        var ramp = Child(root, "Stair walking surface");
        ramp.SetPositionAndRotation((low + high) * .5f, Quaternion.LookRotation(low - high));
        var box = Component<BoxCollider>(ramp.gameObject);
        box.center = Vector3.down * .05f;
        box.size = new Vector3(3.25f, .1f, Vector3.Distance(low, high));
    }

    public static object Main()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
            throw new Exception("Open Boss in Edit Mode.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new Exception("Unsaved scene preserved.");
        var roots = scene.GetRootGameObjects();
        var boss = roots.SelectMany(g => g.GetComponentsInChildren<BossChaseController>(true)).Single();
        var arrival = roots.SelectMany(g => g.GetComponentsInChildren<PortalArrivalPoint>(true))
            .Single(p => p.arrivalId == "BossEntry");
        var root = boss.transform;
        var trial = Component<BossCorridorTrial>(root.gameObject);
        trial.boss = boss;
        boss.enabled = false;
        root.GetComponent<BossEditorHeadWalking>().enabled = false;
        foreach (var obj in new Component[] { boss.boundary, boss.startRing, boss.dashLine, boss.prompt })
            obj.gameObject.SetActive(false);
        var placeholder = arrival.transform.parent.Find("通往 Boss | Boss Passage Placeholder");
        if (placeholder) placeholder.gameObject.SetActive(false);

        // Floor hit at the marked foreground tile in the reference Scene view.
        var spawn = new Vector3(-.46f, 1.85f, 3.82f);
        boss.entry.SetPositionAndRotation(spawn, Facing);
        boss.origin.transform.SetPositionAndRotation(spawn, Facing);
        PrefabUtility.RecordPrefabInstancePropertyModifications(boss.origin.transform);
        arrival.transform.SetPositionAndRotation(spawn + Vector3.up * 1.65f, Facing);
        trial.checkpoints = new[] { boss.entry, Mark(root, "Checkpoint | middle shelves", new Vector3(-.8f, 1.85f, -9f)),
            Mark(root, "Checkpoint | stairs", new Vector3(-.7f, 1.85f, -19f)) };
        trial.summit = Mark(root, "Summit | dialogue resume", new Vector3(-.75f, 6.06f, -26.65f));

        var second = root.Find("Paper Boss | upper aisle");
        if (!second)
        {
            second = Object.Instantiate(boss.paper.transform, root);
            second.name = "Paper Boss | upper aisle";
        }
        trial.guards = new[] { Guard(root, "Lower patrol", boss.paper, -2.4f, 1.4f, -6f),
            Guard(root, "Upper patrol", second.GetComponent<BossPaperVisual>(), 1.2f, -2.6f, -14f) };
        trial.crystal = Crystal(root, boss.head);
        StairRamp(root);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Could not save Boss scene.");
        return new { saved = scene.path, guards = trial.guards.Length, checkpoints = trial.checkpoints.Length };
    }
}
