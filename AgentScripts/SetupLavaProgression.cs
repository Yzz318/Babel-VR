using System;
using System.Linq;
using BabelBlockout;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class SetupLavaProgression
{
    const string Village = "Assets/Scenes/02_Village_Blockout.unity";
    const string Lava = "Assets/Scenes/03_LavaPillar_Blockout.unity";
    const string LavaAssets = "Assets/BabelBlockout/LavaPillarBlockout/";
    const string PortalAssets = "Assets/BabelBlockout/Village/TrialPortals/";
    const string RootName = "06 A1 shard and courtyard return";
    const string ReturnName = "Arrival | return from A1";
    static readonly Color Aqua = new Color(.43f, 1f, .91f);
    static readonly Color Gold = new Color(1f, .82f, .44f);

    public static object ConfigureLava()
    {
        var scene = RequireScene(Lava);
        var root = scene.GetRootGameObjects().Single(go => go.name.StartsWith("03 LAVA TEMPLE"));
        var existing = root.transform.Find(RootName);
        if (existing != null)
        {
            var configured = existing.GetComponent<LavaTrialGoal>();
            if (configured == null || configured.flight == null || configured.shardAnchor == null ||
                configured.returnPortal == null)
                throw new Exception("The existing A1 goal needs an assigned rig, shard and return portal.");
            return new { scene = scene.path, alreadyConfigured = true };
        }

        var origin = root.GetComponentsInChildren<XROrigin>(true).Single();
        var flight = origin.GetComponent<LavaTrialFlight>();
        if (flight == null || origin.Camera == null)
            throw new Exception("Configure A1 flight on the XR Origin before adding the goal.");
        var goalPlatform = root.GetComponentsInChildren<BoxCollider>(true).Single(box => box.name == "Goal platform");
        var doorway = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Goal | stepped dark doorway");
        var font = Asset<TMP_FontAsset>("Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset");
        var bronze = Asset<Material>(LavaAssets + "Materials/Antique bronze.mat");
        var amber = Asset<Material>(LavaAssets + "Materials/Amber route inlay.mat");
        var dark = Asset<Material>(LavaAssets + "Materials/Obsidian bands.mat");
        var sealMaterial = Asset<Material>(PortalAssets + "Seal_Stone.mat");
        var rim = Asset<Material>(PortalAssets + "Portal_Rim.mat");
        var veil = Asset<Material>(PortalAssets + "Portal_Veil.mat");
        var chime = Asset<AudioClip>(PortalAssets + "Seal_Awakening.wav");
        var fade = Asset<Shader>("Assets/BabelBlockout/PortalFX/PortalFade.shader");

        var shardMaterial = ShardMaterial();
        var shardMesh = ShardMesh();
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Set up the A1 shard and return portal");
        try
        {
            var setup = Child(RootName, root.transform);
            Undo.RegisterCreatedObjectUndo(setup, "A1 shard and courtyard return");
            var goal = setup.AddComponent<LavaTrialGoal>();
            goal.flight = flight;
            goal.viewer = origin.Camera.transform;
            goal.goalPlatform = goalPlatform;

            var floor = goalPlatform.transform.TransformPoint(goalPlatform.center + Vector3.up * goalPlatform.size.y * .5f);
            var stand = Child("Shard pickup circle", setup.transform).transform;
            stand.position = floor;
            stand.rotation = doorway.rotation;
            Primitive("Obsidian inlay", PrimitiveType.Cylinder, stand, Vector3.up * .023f,
                new Vector3(1.31f, .018f, 1.31f), dark);
            Ring("A1 pickup boundary", stand, .64f, .055f, .027f, amber);
            Ring("Inner bronze inlay", stand, .51f, .05f, .012f, bronze);

            goal.shardAnchor = Child("Language shard pickup anchor", stand).transform;
            goal.shardAnchor.localPosition = new Vector3(0, 1.32f, 0);
            goal.shardVisual = Child("Floating language shard", goal.shardAnchor);
            goal.shardVisual.AddComponent<MeshFilter>().sharedMesh = shardMesh;
            var shardRenderer = goal.shardVisual.AddComponent<MeshRenderer>();
            shardRenderer.sharedMaterial = shardMaterial;
            shardRenderer.shadowCastingMode = ShadowCastingMode.Off;
            shardRenderer.receiveShadows = false;

            goal.pickupPrompt = Plaque("Shard pickup prompt", stand, new Vector3(0, 2.16f, 1.80f),
                Quaternion.identity, 1.72f, .65f, font, Aqua, "LANGUAGE SHARD", "Step into the ring to collect");
            goal.restoredPrompt = Plaque("Shard restored and return prompt", stand, new Vector3(0, 2.16f, 1.80f),
                Quaternion.identity, 1.88f, .65f, font, Gold, "SHARD RESTORED", "Walk through the return portal");
            goal.restoredPrompt.SetActive(false);

            var audio = stand.gameObject.AddComponent<AudioSource>();
            audio.clip = chime;
            audio.playOnAwake = false;
            audio.spatialBlend = .85f;
            audio.minDistance = 1.3f;
            audio.maxDistance = 9f;
            audio.pitch = 1.55f;
            audio.volume = .55f;
            goal.pickupAudio = audio;

            var exit = Child("Return to courtyard | A1 complete", setup.transform);
            exit.transform.SetPositionAndRotation(doorway.position + doorway.up * 1.23f - doorway.forward * .34f,
                doorway.rotation);
            var portal = exit.AddComponent<TrialDoorPortal>();
            portal.opening = new Vector2(2.92f, 2.46f);
            portal.destinationScene = Village;
            portal.destinationArrivalId = TrialProgress.A1ReturnArrivalId;
            portal.fadeShader = fade;
            portal.awakeningDuration = .65f;
            goal.returnPortal = portal;

            var seal = Primitive("Closed return seal", PrimitiveType.Quad, exit.transform, Vector3.zero,
                new Vector3(2.92f, 2.46f, 1f), sealMaterial);
            portal.sealVisual = seal;
            portal.sealRenderer = seal.GetComponent<Renderer>();
            var blocker = exit.AddComponent<BoxCollider>();
            blocker.center = new Vector3(0f, 0f, .07f);
            blocker.size = new Vector3(3.12f, 2.48f, .19f);
            portal.sealBlocker = blocker;

            var active = Child("Open return portal", exit.transform);
            portal.activeEffects = active;
            Primitive("Flowing portal surface", PrimitiveType.Quad, active.transform, Vector3.zero,
                new Vector3(2.92f, 2.46f, 1f), veil);
            var half = portal.opening * .5f;
            Line("Return portal frame", active.transform, new[]
            {
                new Vector3(-half.x, -half.y, -.025f), new Vector3(-half.x, half.y, -.025f),
                new Vector3(half.x, half.y, -.025f), new Vector3(half.x, -half.y, -.025f)
            }, .065f, rim, Gold);
            portal.SetState(false, false);

            Save(scene, group);
            return new { scene = scene.path, goal = floor.ToString("F3"), shard = goal.shardAnchor.position.ToString("F3"),
                returnPortal = exit.transform.position.ToString("F3"), returnArrival = portal.destinationArrivalId };
        }
        catch { Undo.RevertAllDownToGroup(group); throw; }
    }

    public static object ConfigureVillage()
    {
        var scene = RequireScene(Village);
        var sequence = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<TrialPortalSequence>(true)).Single();
        if (sequence.portals == null || sequence.portals.Length != 6 || sequence.portals.Any(portal => portal == null) ||
            !sequence.portals[0].name.StartsWith("A1 |") || !sequence.portals[1].name.StartsWith("A2 |"))
            throw new Exception("The village requires the six trial doorways in their original order.");
        var a1 = sequence.portals[0];
        var a2 = sequence.portals[1];
        if (a1.destinationScene != Lava || a1.fadeShader == null)
            throw new Exception("Configure A1 entrance travel before adding its return arrival.");

        var arrivalPoints = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<PortalArrivalPoint>(true)).ToArray();
        var defaultArrival = arrivalPoints.Single(p => string.IsNullOrEmpty(p.arrivalId));
        var returnArrival = arrivalPoints.SingleOrDefault(p => p.arrivalId == TrialProgress.A1ReturnArrivalId);
        if (returnArrival != null && sequence.useSessionProgress)
            return new { scene = scene.path, alreadyConfigured = true };

        var eye = a1.transform.TransformPoint(new Vector3(0f, .12f, -2.2f));
        var facing = Vector3.ProjectOnPlane(a2.transform.position - eye, Vector3.up).normalized;
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Connect A1 progress and return arrival");
        try
        {
            if (returnArrival == null)
            {
                var arrival = Child(ReturnName, defaultArrival.transform.parent);
                if (arrival.scene != scene) SceneManager.MoveGameObjectToScene(arrival, scene);
                Undo.RegisterCreatedObjectUndo(arrival, "A1 return arrival");
                returnArrival = arrival.AddComponent<PortalArrivalPoint>();
            }
            else Undo.RecordObjects(new Object[] { returnArrival, returnArrival.transform }, "Place A1 return arrival");

            returnArrival.arrivalId = TrialProgress.A1ReturnArrivalId;
            returnArrival.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(facing, Vector3.up));
            Undo.RecordObject(sequence, "Read A1 session progress");
            sequence.useSessionProgress = true;
            Save(scene, group);
            return new { scene = scene.path, arrival = returnArrival.transform.position.ToString("F3"),
                towards = a2.name, museumArrival = defaultArrival.transform.position.ToString("F3") };
        }
        catch { Undo.RevertAllDownToGroup(group); throw; }
    }

    static Scene RequireScene(string path)
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            EditorUtility.scriptCompilationFailed || scene.path != path || scene.isDirty)
            throw new Exception("Open the saved scene in idle Edit Mode first: " + path);
        return scene;
    }

    static void Save(Scene scene, int undoGroup)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Scene save failed: " + scene.path);
        Undo.CollapseUndoOperations(undoGroup);
    }

    static T Asset<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new Exception("Missing asset: " + path);
        return asset;
    }

    static GameObject Child(string name, Transform parent)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child;
    }

    static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale,
        Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return go;
    }

    static void Ring(string name, Transform parent, float radius, float height, float width, Material material)
    {
        var points = new Vector3[64];
        for (int i = 0; i < points.Length; i++)
        {
            float angle = i * Mathf.PI * 2f / points.Length;
            points[i] = new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
        }
        Line(name, parent, points, width, material, Color.white);
    }

    static void Line(string name, Transform parent, Vector3[] points, float width, Material material, Color color)
    {
        var line = Child(name, parent).AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.useWorldSpace = false;
        line.loop = true;
        line.widthMultiplier = width;
        line.startColor = line.endColor = color;
        line.positionCount = points.Length;
        line.SetPositions(points);
    }

    static GameObject Plaque(string name, Transform parent, Vector3 position, Quaternion rotation,
        float width, float height, TMP_FontAsset font, Color accent, string heading, string body)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        go.transform.SetParent(parent, false);
        go.transform.SetLocalPositionAndRotation(position, rotation);
        go.transform.localScale = Vector3.one * .001f;
        go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width, height) * 1000f;

        var background = UiChild<UnityEngine.UI.Image>("Background", rect, Vector2.zero, Vector2.one);
        background.color = new Color(.047f, .037f, .032f, 1f);
        var edge = UiChild<UnityEngine.UI.Image>("Gold edge", rect, new Vector2(0, .976f), Vector2.one);
        edge.color = Gold;

        float headingBottom = body.Contains('\n') ? .70f : .49f;
        var title = UiChild<TextMeshProUGUI>("Heading", rect, new Vector2(.055f, headingBottom), new Vector2(.945f, .926f));
        SetText(title, font, heading, accent, 116f, FontStyles.Bold);
        var instructions = UiChild<TextMeshProUGUI>("Instructions", rect, new Vector2(.055f, .09f), new Vector2(.945f, headingBottom));
        SetText(instructions, font, body, new Color(1f, .96f, .86f), 94f, FontStyles.Normal);
        return go;
    }

    static T UiChild<T>(string name, RectTransform parent, Vector2 min, Vector2 max) where T : UnityEngine.UI.Graphic
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(T));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var graphic = go.GetComponent<T>();
        graphic.raycastTarget = false;
        return graphic;
    }

    static void SetText(TextMeshProUGUI text, TMP_FontAsset font, string content, Color color, float size,
        FontStyles style)
    {
        text.font = font;
        text.text = content;
        text.color = color;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = size;
        text.enableAutoSizing = true;
        text.fontSizeMin = size * .7f;
        text.fontSizeMax = size;
        text.textWrappingMode = TextWrappingModes.NoWrap;
    }

    static Material ShardMaterial()
    {
        const string path = LavaAssets + "Materials/A1 Language Shard.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new Exception("The language shard needs the URP Lit shader.");
        var material = new Material(shader) { name = "A1 Language Shard" };
        material.SetColor("_BaseColor", new Color(.22f, .83f, .72f));
        material.SetColor("_EmissionColor", new Color(.11f, .58f, .46f));
        material.SetFloat("_Metallic", .24f);
        material.SetFloat("_Smoothness", .54f);
        material.EnableKeyword("_EMISSION");
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Mesh ShardMesh()
    {
        const string path = LavaAssets + "Meshes/A1 Language Shard.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        var peak = new Vector3(-.075f, .39f, .035f);
        var tip = new Vector3(.09f, -.34f, -.06f);
        var belt = new[]
        {
            new Vector3(.205f, -.025f, .04f), new Vector3(.025f, .055f, .17f),
            new Vector3(-.22f, -.06f, .025f), new Vector3(-.025f, .03f, -.145f)
        };
        var vertices = new Vector3[belt.Length * 6];
        for (int i = 0; i < belt.Length; i++)
        {
            var next = belt[(i + 1) % belt.Length];
            int start = i * 6;
            vertices[start] = peak;
            vertices[start + 1] = next;
            vertices[start + 2] = belt[i];
            vertices[start + 3] = tip;
            vertices[start + 4] = belt[i];
            vertices[start + 5] = next;
        }
        var mesh = new Mesh { name = "A1 Language Shard", vertices = vertices,
            triangles = Enumerable.Range(0, vertices.Length).ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}
