// Writes and saves Assets/Scenes/02_Village_Blockout.unity and its tower gate mesh asset.
// Run with: unity cmd script run --file AgentScripts/RedesignTowerGate.cs --entry RedesignTowerGate.Main
using System;
using System.Collections.Generic;
using System.Linq;
using BabelBlockout;
using BabelBlockout.Narrative;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

public static class RedesignTowerGate
{
    const string ScenePath = "Assets/Scenes/02_Village_Blockout.unity";
    const string TrialArt = "Assets/BabelBlockout/Village/TrialPortals/";
    const string GateArt = TrialArt + "TowerGateLattice.asset";
    const string PaperArt = "Assets/BabelArtStyle/";
    const string GateName = "Central tower threshold | royal arch";
    const string OldGateName = "Central tower threshold | before existing arch";
    const string SealName = "Sealed | bronze cuneiform lattice";
    const string BlockerName = "Tower seal | collision only";
    const string EffectsName = "Unlocked | flowing threshold";
    const string PlaqueName = "Tower task | ochre-edged plaque";
    const string TrimName = "Tower gate | pier lights and button mount";
    const string LatticeName = "Tower gate | fitted bronze lattice";
    const string VeilName = "Tower gate | arched veil";
    const string ColliderName = "Tower gate | arched collision";
    const string PassageMarksName = "Tower gate | wall-mounted passage marks";
    const string OriginalPassageMarks = "Assets/BabelBlockout/Village/Mystery/Restored words on the tower path.asset";
    // World-space measurements of the Monumental arched royal doorway and first terrace slab.
    const float Floor = 7.475f;
    const float StoneRadius = 2.300f;
    const float SpringHeight = 4f;
    const float ArchFront = 19.150f;
    const float GateDepth = ArchFront + .290f;
    const float PanelFront = 19.610f;
    const float TabletHeight = 9.470f;
    const float CapitalHalfWidth = 2.195f;
    const float Clearance = .020f;
    const float Height = SpringHeight + StoneRadius;
    const float Bottom = -Height * .5f;
    const float Spring = Bottom + SpringHeight;
    const float Radius = StoneRadius - Clearance;
    const int ArchSegments = 20;

    public static object Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Idle Edit Mode required.");
        var dirty = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
            .Where(s => s.isDirty).Select(s => s.name).ToArray();
        if (dirty.Length != 0)
            throw new InvalidOperationException("Unsaved scenes: " + string.Join(", ", dirty));

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException("Open the village as the active scene first.");
        var roots = scene.GetRootGameObjects();
        var portal = roots.SelectMany(g => g.GetComponentsInChildren<TrialDoorPortal>(true))
            .Single(p => p.requiredGate == NarrativeGate.Tower && (p.name == GateName || p.name == OldGateName));
        var root = portal.transform;
        var sign = portal.GetComponent<NarrativeGateController>().sign;
        var replay = root.Find("REPLAY STORY");
        var blocker = portal.sealBlocker;
        if (sign == null || replay == null || replay.GetComponent<XRSimpleInteractable>() == null ||
            blocker == null || blocker.transform.parent != root || blocker.isTrigger)
            throw new InvalidOperationException("Tower sign, replay, or collision wiring has changed.");
        var replayText = replay.GetComponentInChildren<TMP_Text>(true);
        var replayTablet = replay.Find("Tablet");
        if (replayText == null || replayTablet == null || replayTablet.GetComponent<BoxCollider>() == null)
            throw new InvalidOperationException("Replay button tablet or label is missing.");
        var passageMarks = roots.SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true))
            .SingleOrDefault(m => m.name == "Restored words on the tower path"); // optional: removed by request 2026-12-07

        var threshold = new Vector3(0, Floor - Bottom, GateDepth);
        var plaquePosition = new Vector3(-4.25f, TabletHeight - threshold.y, PanelFront - GateDepth - .043f);
        var replayPosition = new Vector3(4.25f, plaquePosition.y, PanelFront - GateDepth - .099f);
        if (root.name == GateName && root.position == threshold &&
            portal.opening == new Vector2(2 * Radius, Height) &&
            blocker is MeshCollider fitted && fitted.sharedMesh != null && fitted.sharedMesh.name == ColliderName &&
            portal.sealVisual == root.Find(SealName)?.gameObject &&
            portal.sealVisual != null && portal.sealVisual.TryGetComponent<MeshFilter>(out var sealFilter) &&
            sealFilter.sharedMesh != null && sealFilter.sharedMesh.name == LatticeName &&
            portal.activeEffects == root.Find(EffectsName)?.gameObject &&
            root.Find(PlaqueName)?.localPosition == plaquePosition && replay.localPosition == replayPosition &&
            root.Find(TrimName) != null && (passageMarks == null || passageMarks.sharedMesh.name == PassageMarksName))
            return new { scene = scene.path, alreadyInstalled = true };

        bool original = portal.sealVisual == blocker.gameObject && blocker.name == "Tower seal" &&
            portal.activeEffects == root.Find("Tower unlocked lintel")?.gameObject;
        bool previous = portal.sealVisual == root.Find(SealName)?.gameObject && blocker.name == BlockerName &&
            portal.activeEffects == root.Find(EffectsName)?.gameObject;
        if (portal.activeEffects == null || (!original && !previous))
            throw new InvalidOperationException("Expected an existing tower seal and its unlock effects.");

        var stone = MaterialAt(TrialArt + "Seal_Stone.mat");
        var veil = MaterialAt(TrialArt + "Portal_Veil.mat");
        var rim = MaterialAt(TrialArt + "Portal_Rim.mat");
        var lapis = MaterialAt(PaperArt + "Paper Lapis exhibit paper.mat");
        var ochre = MaterialAt(PaperArt + "Paper Ochre-gold frame.mat");
        var oldLights = roots.SelectMany(g => g.GetComponentsInChildren<Renderer>(true))
            .Where(r => r.name == "Tower gate | illuminated arch" || r.name == "Marks on the tower threshold").ToArray();
        if (oldLights.Length > 2)
            throw new InvalidOperationException("Expected at most two tower threshold overlays.");

        var mesh = SaveMesh(BuildLattice(), LatticeName, mainAsset: true);
        var veilMesh = SaveMesh(BuildOpening(false), VeilName);
        var collisionMesh = SaveMesh(BuildOpening(true), ColliderName);
        var passageMesh = passageMarks != null ? SaveMesh(BuildPassageMarks(passageMarks.transform), PassageMarksName) : null;
        var bronze = SealMaterial("Tower lattice | bronze", stone, new Color(.51f, .26f, .088f));
        var gold = SealMaterial("Tower lattice | gold", stone, new Color(.92f, .60f, .24f));
        AssetDatabase.SaveAssets();

        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Fit tower gate into royal arch");
        try
        {
            Undo.RecordObjects(new Object[] { portal, root, root.gameObject, blocker.transform, blocker.gameObject,
                sign, sign.transform, replay, replayText, passageMarks }.Where(o => o != null).ToArray(),
                "Place tower gate and controls");
            root.name = GateName;
            root.position = threshold;
            portal.opening = new Vector2(2 * Radius, Height);
            if (passageMarks != null) passageMarks.sharedMesh = passageMesh;
            foreach (var overlay in oldLights)
            {
                Undo.RecordObject(overlay, "Retire floating tower overlay");
                overlay.enabled = false;
            }

            var collisionRoot = blocker.transform;
            collisionRoot.name = BlockerName;
            collisionRoot.localPosition = Vector3.zero;
            collisionRoot.localRotation = Quaternion.identity;
            collisionRoot.localScale = Vector3.one;
            if (original)
            {
                Undo.DestroyObjectImmediate(collisionRoot.GetComponent<MeshRenderer>());
                Undo.DestroyObjectImmediate(collisionRoot.GetComponent<MeshFilter>());
            }
            else
                Undo.DestroyObjectImmediate(portal.sealVisual);
            Undo.DestroyObjectImmediate(blocker);
            portal.sealBlocker = Undo.AddComponent<MeshCollider>(collisionRoot.gameObject);
            ((MeshCollider)portal.sealBlocker).sharedMesh = collisionMesh;
            Undo.DestroyObjectImmediate(portal.activeEffects);
            foreach (string name in new[] { PlaqueName, TrimName })
                if (root.Find(name) is Transform item)
                    Undo.DestroyObjectImmediate(item.gameObject);

            var seal = Group(SealName, root, Vector3.zero);
            portal.sealVisual = seal.gameObject;
            portal.sealRenderer = MeshRenderer(seal, mesh, bronze, gold);
            LightLine("Amber light | bronze frame", seal, -.041f, rim, .032f,
                new Color(1f, .57f, .23f, .35f), Outline(.073f));

            var effects = Group(EffectsName, root, Vector3.zero);
            var surface = Group("Flowing portal surface", effects, Vector3.zero);
            MeshRenderer(surface, veilMesh, veil);
            LightLine("Blue light | inner arch", effects, -.027f, rim, .074f,
                new Color(.16f, .65f, 1f, .70f), Outline(.056f));
            portal.activeEffects = effects.gameObject;

            var plaque = Group(PlaqueName, root, plaquePosition);
            Primitive("Ochre tablet edge", PrimitiveType.Cube, plaque, Vector3.zero,
                new Vector3(1.92f, .94f, .085f), ochre);
            Primitive("Lapis tablet inset", PrimitiveType.Cube, plaque, new Vector3(0, 0, -.047f),
                new Vector3(1.80f, .82f, .025f), lapis);
            sign.transform.localPosition = plaque.localPosition + new Vector3(0, 0, -.064f);
            sign.rectTransform.sizeDelta = new Vector2(1.65f, .75f);
            sign.enableAutoSizing = false;
            sign.fontSize = 1.30f;
            sign.color = new Color(1f, .92f, .73f);
            var trim = Group(TrimName, root, Vector3.zero);
            replay.localPosition = replayPosition;
            Primitive("Replay tablet mount", PrimitiveType.Cube, trim,
                replay.localPosition + new Vector3(0, 0, .050f), new Vector3(1.76f, .43f, .098f), ochre);
            replayText.fontSize = 1.11f;

            // These strokes sit flush against the exposed 42 cm stone piers.
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * (StoneRadius + .21f);
                for (int i = 0; i < 5; i++)
                {
                    float y = Bottom + .87f + i * .54f;
                    LightLine("Pier light", trim, ArchFront - GateDepth - .005f, rim, .027f,
                        new Color(.22f, .75f, 1f, .48f), new[]
                        {
                            new Vector3(x - .121f, y, 0),
                            new Vector3(x + .074f, y, 0),
                            new Vector3(x + .125f, y + .048f, 0)
                        });
                }
            }

            seal.gameObject.SetActive(true);
            portal.sealBlocker.enabled = true;
            effects.gameObject.SetActive(false);
            if (portal.completedMark != null)
            {
                Undo.RecordObject(portal.completedMark, "Save the tower in its sealed state");
                portal.completedMark.SetActive(false);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the village scene.");
            Undo.CollapseUndoOperations(undo);
            return new { scene = scene.path, saved = true, gate = threshold.ToString("F3"),
                width = 2 * Radius, height = SpringHeight + Radius, destination = portal.destinationScene,
                arrival = portal.destinationArrivalId };
        }
        catch
        {
            Undo.RevertAllDownToGroup(undo);
            throw;
        }
    }

    static Mesh SaveMesh(Mesh source, string name, bool mainAsset = false)
    {
        source.name = name;
        var mesh = mainAsset ? AssetDatabase.LoadAssetAtPath<Mesh>(GateArt) :
            AssetDatabase.LoadAllAssetsAtPath(GateArt).OfType<Mesh>().SingleOrDefault(m => m.name == name);
        if (mesh != null)
        {
            // Refresh both the serialized mesh and the live renderer's buffers while retaining its asset ID.
            mesh.Clear();
            mesh.name = name;
            mesh.vertices = source.vertices;
            mesh.uv = source.uv;
            mesh.normals = source.normals;
            mesh.colors = source.colors;
            mesh.subMeshCount = source.subMeshCount;
            for (int i = 0; i < source.subMeshCount; i++)
                mesh.SetTriangles(source.GetTriangles(i), i, false);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            Object.DestroyImmediate(source);
            return mesh;
        }
        if (mainAsset)
            AssetDatabase.CreateAsset(source, GateArt);
        else
            AssetDatabase.AddObjectToAsset(source, GateArt);
        return source;
    }

    static Mesh BuildPassageMarks(Transform mount)
    {
        var original = AssetDatabase.LoadAssetAtPath<Mesh>(OriginalPassageMarks);
        if (original == null)
            throw new InvalidOperationException("Missing original tower path marks.");
        var mesh = Object.Instantiate(original);
        var vertices = mesh.vertices;
        var world = vertices.Select(mount.TransformPoint).ToArray();

        // The old horizontal strokes climb through the passage in midair.
        // Turn each onto the nearest interior wall, retaining the approach and upper trail.
        var strokes = Enumerable.Range(0, world.Length)
            .Where(i => Mathf.Abs(world[i].x) > 2.20f && Mathf.Abs(world[i].x) < 2.93f &&
                world[i].z >= 19.85f && world[i].z <= 30.75f)
            .GroupBy(i => new { world[i].y, side = Mathf.Sign(world[i].x) });
        foreach (var stroke in strokes)
        {
            float center = (stroke.Min(i => world[i].z) + stroke.Max(i => world[i].z)) * .5f;
            float wall = center < 24.25f ? 2.75f : center >= 25.4f && center <= 30.2f ? 2.468f : 2.5f;
            float depth = center < 24.25f ? Mathf.Clamp(center, 19.98f, 24.10f) : center;
            foreach (int i in stroke)
            {
                Vector3 p = world[i];
                vertices[i] = mount.InverseTransformPoint(new Vector3(stroke.Key.side * (wall - .004f),
                    p.y + (p.z - center) * .34f, depth + (Mathf.Abs(p.x) - 2.565f) * .34f));
            }
        }
        mesh.vertices = vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Material MaterialAt(string path) =>
        AssetDatabase.LoadAssetAtPath<Material>(path) ?? throw new InvalidOperationException("Missing material: " + path);

    static Material SealMaterial(string name, Material source, Color face)
    {
        var material = AssetDatabase.LoadAllAssetsAtPath(GateArt).OfType<Material>().SingleOrDefault(m => m.name == name);
        if (material != null) return material;
        material = new Material(source) { name = name };
        material.SetColor("_BaseColor", face);
        material.SetColor("_RuneColor", new Color(.065f, .041f, .014f));
        AssetDatabase.AddObjectToAsset(material, GateArt);
        return material;
    }

    static Transform Group(string name, Transform parent, Vector3 position)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent, false);
        group.transform.localPosition = position;
        Undo.RegisterCreatedObjectUndo(group, "Create tower gate geometry");
        return group.transform;
    }

    static GameObject Primitive(string name, PrimitiveType shape, Transform parent, Vector3 position,
        Vector3 scale, Material material)
    {
        var g = GameObject.CreatePrimitive(shape);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = position;
        g.transform.localScale = scale;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        var renderer = g.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        NoShadows(renderer);
        Undo.RegisterCreatedObjectUndo(g, "Create tower gate geometry");
        return g;
    }

    static void NoShadows(Renderer r)
    {
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    static MeshRenderer MeshRenderer(Transform target, Mesh mesh, params Material[] materials)
    {
        Undo.AddComponent<MeshFilter>(target.gameObject).sharedMesh = mesh;
        var renderer = Undo.AddComponent<MeshRenderer>(target.gameObject);
        renderer.sharedMaterials = materials;
        NoShadows(renderer);
        return renderer;
    }

    static void LightLine(string name, Transform parent, float z, Material material, float width,
        Color color, Vector3[] points)
    {
        var line = Undo.AddComponent<LineRenderer>(Group(name, parent, new Vector3(0, 0, z)).gameObject);
        line.sharedMaterial = material;
        line.startColor = line.endColor = color;
        line.widthMultiplier = width;
        line.alignment = LineAlignment.TransformZ;
        line.useWorldSpace = false;
        line.textureMode = LineTextureMode.Stretch;
        line.positionCount = points.Length;
        line.SetPositions(points);
        line.sortingOrder = 1;
        NoShadows(line);
    }

    // Right edge, bottom to crown. Follow the stone's 20-segment semicircle and
    // leave a shallow relief where the capital intrudes at world Y 11.315–11.535.
    static Vector2[] HalfProfile(float inset)
    {
        float radius = StoneRadius - inset;
        float notchStart = 11.295f - Floor + Bottom;
        float notchEnd = 11.555f - Floor + Bottom;
        float topOfNotch = radius - (notchEnd - Spring) * Mathf.Tan(Mathf.PI / (2 * ArchSegments));
        var points = new List<Vector2>
        {
            new(radius, Bottom), new(radius, notchStart),
            new(CapitalHalfWidth - inset, notchStart + .001f),
            new(CapitalHalfWidth - inset, notchEnd), new(topOfNotch, notchEnd + .001f)
        };
        for (int i = 1; i <= ArchSegments / 2; i++)
        {
            float angle = i * Mathf.PI / ArchSegments;
            points.Add(new Vector2(i == ArchSegments / 2 ? 0 : radius * Mathf.Cos(angle),
                Spring + radius * Mathf.Sin(angle)));
        }
        return points.ToArray();
    }

    static Vector2[] FullProfile(float inset)
    {
        var right = HalfProfile(inset);
        return right.Select(p => new Vector2(-p.x, p.y)).Concat(right.Reverse().Skip(1)).ToArray();
    }

    static Vector3[] Outline(float inset)
    {
        var points = FullProfile(inset);
        points[0].y += .04f;
        points[^1].y += .04f;
        return points.Select(p => (Vector3)p).ToArray();
    }

    static Mesh BuildOpening(bool collision)
    {
        var mesh = new LatticeMesh();
        var edge = HalfProfile(Clearance);
        float front = collision ? -.06f : 0;
        const float back = .075f;
        Vector3 Point(Vector2 p, float side, float z) => new Vector3(p.x * side, p.y, z);
        for (int i = 1; i < edge.Length; i++)
        {
            var a = edge[i - 1];
            var b = edge[i];
            mesh.Face(new[] { Point(a, -1, front), Point(b, -1, front), Point(b, 1, front), Point(a, 1, front) });
            if (!collision) continue;
            mesh.Face(new[] { Point(a, 1, back), Point(b, 1, back), Point(b, -1, back), Point(a, -1, back) });
            mesh.Face(new[] { Point(a, 1, front), Point(b, 1, front), Point(b, 1, back), Point(a, 1, back) });
            mesh.Face(new[] { Point(b, -1, front), Point(a, -1, front), Point(a, -1, back), Point(b, -1, back) });
        }
        if (collision)
        {
            var foot = edge[0];
            mesh.Face(new[] { Point(foot, 1, front), Point(foot, 1, back), Point(foot, -1, back), Point(foot, -1, front) });
        }
        return mesh.ToMesh();
    }

    static Mesh BuildLattice()
    {
        var lattice = new LatticeMesh();
        var outer = FullProfile(Clearance);
        var inner = FullProfile(.154f);
        for (int i = 1; i < outer.Length; i++)
            lattice.Prism(new[] { outer[i - 1], outer[i], inner[i], inner[i - 1] }, -.035f, .075f);
        lattice.Rail(new Vector2(outer[0].x, Bottom + .067f), new Vector2(outer[^1].x, Bottom + .067f),
            .134f, -.043f, .073f);

        const float barRadius = 2.17f;
        for (int i = -4; i <= 4; i++)
        {
            float x = i * .442f;
            float cap = Spring + Mathf.Sqrt(barRadius * barRadius - x * x);
            lattice.Rail(new Vector2(x, Bottom + .113f), new Vector2(x, cap), i == 0 ? .108f : .079f,
                -.01f, .07f);
        }
        foreach (float y in new[] { -2.54f, -1.66f, -.84f, .67f, 1.34f, 1.94f })
        {
            float rise = Mathf.Max(0, y - Spring);
            float halfSpan = Mathf.Sqrt(barRadius * barRadius - rise * rise);
            lattice.Rail(new Vector2(-halfSpan, y), new Vector2(halfSpan, y), .093f, -.06f, .032f);
        }

        // Incised wedge shapes in the rails, with wider inscribed panels beside the center.
        foreach (int side in new[] { -1, 1 })
        {
            foreach (float y in new[] { -2.30f, -1.39f, .49f, 1.17f, 1.77f })
            {
                lattice.Wedge(new Vector2(side * 1.70f, y), side * 60f, .22f);
                lattice.Wedge(new Vector2(side * 1.31f, y - .07f), side * -25f, .177f);
            }
            lattice.Rail(new Vector2(side * 1.91f, -1.18f), new Vector2(side * 1.91f, .265f),
                .146f, -.06f, .03f);
            for (int i = 0; i < 5; i++)
            {
                float y = -1.03f + i * .244f;
                lattice.Wedge(new Vector2(side * 1.85f, y), side > 0 ? 176f : 4f, .197f);
                lattice.Wedge(new Vector2(side * 1.58f, y - .037f), side * 58f, .162f);
            }
        }

        var hub = new Vector2(0, -.46f);
        lattice.Prism(RingPoints(hub, .762f, 14), -.077f, .013f);
        var lip = RingPoints(hub, .721f, 14);
        var inset = RingPoints(hub, .658f, 14);
        for (int i = 0; i < lip.Length; i++)
        {
            int next = (i + 1) % lip.Length;
            lattice.Prism(new[] { lip[i], lip[next], inset[next], inset[i] }, -.105f, -.073f, 1);
        }
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4f;
            Vector2 axis = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            Vector2 tangent = new Vector2(-axis.y, axis.x);
            float length = i % 2 == 0 ? .56f : .414f;
            lattice.Prism(new[] { hub + axis * length, hub + axis * .168f + tangent * .103f,
                hub + axis * .066f, hub + axis * .168f - tangent * .103f }, -.114f, -.076f, 1);
        }
        lattice.Prism(RingPoints(hub, .152f, 8), -.124f, -.079f, 1);
        lattice.Wedge(new Vector2(0, 2.58f), 90, .278f);
        lattice.Wedge(new Vector2(0, -2.19f), -90, .270f);
        return lattice.ToMesh();
    }

    static Vector2[] RingPoints(Vector2 center, float radius, int sides) =>
        Enumerable.Range(0, sides).Select(i =>
        {
            float a = 2 * Mathf.PI * i / sides;
            return center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }).ToArray();

    sealed class LatticeMesh
    {
        readonly List<Vector3> vertices = new();
        readonly List<Vector2> uvs = new();
        readonly List<int>[] triangles = { new(), new() };

        public void Rail(Vector2 from, Vector2 to, float width, float front, float back)
        {
            Vector2 axis = (to - from).normalized;
            Vector2 side = new Vector2(-axis.y, axis.x) * (width * .5f);
            Prism(new[] { from - side, to - side, to + side, from + side }, front, back);
        }

        public void Wedge(Vector2 center, float degrees, float length)
        {
            float angle = degrees * Mathf.Deg2Rad;
            var axis = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            var wing = new Vector2(-axis.y, axis.x) * (length * .24f);
            Vector2 basePoint = center - axis * (length * .37f);
            Prism(new[] { center + axis * (length * .62f), basePoint + wing,
                basePoint - axis * (length * .16f), basePoint - wing }, -.085f, -.024f, 1);
        }

        public void Prism(Vector2[] polygon, float front, float back, int material = 0)
        {
            float area = 0;
            for (int i = 0; i < polygon.Length; i++)
                area += Vector3.Cross(polygon[i], polygon[(i + 1) % polygon.Length]).z;
            if (area < 0) Array.Reverse(polygon);
            var face = polygon.Select(p => new Vector3(p.x, p.y, front)).ToArray();
            var rear = polygon.Select(p => new Vector3(p.x, p.y, back)).ToArray();
            Face(face.Reverse().ToArray(), material);
            Face(rear, material);
            for (int i = 0; i < polygon.Length; i++)
            {
                int next = (i + 1) % polygon.Length;
                Face(new[] { face[i], face[next], rear[next], rear[i] }, material);
            }
        }

        public void Face(Vector3[] points, int material = 0)
        {
            int first = vertices.Count;
            foreach (var point in points)
            {
                vertices.Add(point);
                // The veil shader expects the spring line at V=.625.
                float v = point.y <= Spring ? .625f * (point.y - Bottom) / SpringHeight :
                    .625f + .375f * (point.y - Spring) / Radius;
                uvs.Add(new Vector2(.5f + point.x / (2 * Radius), v));
            }
            for (int i = 1; i < points.Length - 1; i++)
            {
                triangles[material].Add(first);
                triangles[material].Add(first + i);
                triangles[material].Add(first + i + 1);
            }
        }

        public Mesh ToMesh()
        {
            var mesh = new Mesh { name = "Tower gate | bronze lattice", subMeshCount = triangles.Length };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            for (int i = 0; i < triangles.Length; i++)
                mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
