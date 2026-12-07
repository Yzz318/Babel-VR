// Setup: writes Assets/Scenes/05.unity (A3 offering puzzle) and creates
// Assets/BabelBlockout/Narrative/Materials/Offering wrong.mat if missing.
// Idempotent: rebuilds only the "A3 offering puzzle" root and the components it owns on the four table items.
// Run with: unity cmd script run --file AgentScripts/InstallOfferingPuzzle.cs --entry InstallOfferingPuzzle.Main
using System;
using System.Linq;
using BabelBlockout.Narrative;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

public static class InstallOfferingPuzzle
{
    const string ScenePath = "Assets/Scenes/05.unity";
    const string Mats = "Assets/BabelBlockout/Narrative/Materials/";
    const string RootName = "A3 offering puzzle";

    // stand, item, label: the stand textures are NightFire, Scribe, Water, Wheat.
    static readonly (string stand, string item, string label)[] Pairs =
    {
        ("Puzzle_Stand_3", "Pot_2", "Water | clay jar"),
        ("Puzzle_Stand_4", "Bread", "Wheat | bread"),
        ("Puzzle_Stand_2", "Scribe", "Scribe | clay tablet"),
        ("Puzzle_Stand_1", "Pot_!", "Night fire | black bowl"),
    };
    static readonly string[] Riddles =
    {
        "The river fills the jar.",
        "The sun ripens the wheat for our bread.",
        "The hand that writes keeps the tablet.",
        "At night the fire sleeps in the black bowl.",
    };

    public static object Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Unsaved scene: " + SceneManager.GetSceneAt(i).path);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
        if (old) Object.DestroyImmediate(old);
        var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
        Transform Find(string n) => all.Single(t => t.name == n);

        var idle = Load<Material>(Mats + "Room deep ink.mat");
        var lit = Load<Material>(Mats + "Room jade light.mat");
        var paper = Load<Material>(Mats + "Guide paper.mat");
        var wrong = WrongMaterial(lit);
        var font = Load<TMP_FontAsset>("Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset");
        var clip = Load<AudioClip>("Assets/ArcheryTrial/Audio/TargetHit.wav");

        var root = new GameObject(RootName).transform;
        var puzzle = root.gameObject.AddComponent<OfferingPuzzle>();
        puzzle.idle = idle; puzzle.lit = lit; puzzle.wrong = wrong;
        puzzle.riddles = Riddles;
        puzzle.correctSound = Sound(root, clip, 1f);
        puzzle.wrongSound = Sound(root, clip, .55f);
        puzzle.slots = new OfferingPuzzle.Slot[Pairs.Length];

        var crystal = Bounds(Find("Crystal_Stand"));
        var crystalTop = new Vector3(crystal.center.x, crystal.max.y + .25f, crystal.center.z);
        puzzle.beams = new LineRenderer[Pairs.Length];

        for (int i = 0; i < Pairs.Length; i++)
        {
            var standT = Find(Pairs[i].stand);
            var itemT = Find(Pairs[i].item);
            var sb = Bounds(standT);
            var top = new Vector3(sb.center.x, sb.max.y, sb.center.z);

            var grab = PrepareItem(itemT.gameObject);
            var ib = Bounds(itemT);
            float lift = itemT.position.y - ib.min.y + .01f;
            Vector3 pivotToCenter = itemT.position - ib.center; pivotToCenter.y = 0;

            var socketGo = new GameObject("Offering socket | " + Pairs[i].label);
            socketGo.transform.SetParent(root, false);
            socketGo.transform.position = top + Vector3.up * .2f;
            var trigger = socketGo.AddComponent<SphereCollider>();
            trigger.isTrigger = true; trigger.radius = .42f;
            var attach = new GameObject("Attach").transform;
            attach.SetParent(socketGo.transform, false);
            attach.SetPositionAndRotation(top + Vector3.up * lift + pivotToCenter, itemT.rotation);
            var socket = socketGo.AddComponent<XRSocketInteractor>();
            socket.attachTransform = attach;
            socket.recycleDelayTime = .6f;

            var glow = Frame(root, "Offering glow | " + Pairs[i].label, sb, idle);
            puzzle.slots[i] = new OfferingPuzzle.Slot { label = Pairs[i].label, socket = socket, item = grab, glow = glow };

            var beam = new GameObject("Offering beam | " + Pairs[i].label).AddComponent<LineRenderer>();
            beam.transform.SetParent(root, false);
            beam.useWorldSpace = true; beam.positionCount = 2;
            beam.SetPositions(new[] { top + Vector3.up * .05f, crystalTop });
            beam.startWidth = beam.endWidth = .035f; beam.sharedMaterial = lit; beam.enabled = false;
            puzzle.beams[i] = beam;
        }

        // Riddle board above the table, facing the room (+X).
        var table = Bounds(Find("Table"));
        var board = new GameObject("Riddle board").transform;
        board.SetParent(root, false);
        board.SetPositionAndRotation(new Vector3(table.max.x - .55f, 2.05f, table.center.z), Quaternion.LookRotation(Vector3.left));
        var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
        back.name = "Riddle paper"; Object.DestroyImmediate(back.GetComponent<Collider>());
        back.transform.SetParent(board, false);
        back.transform.localPosition = new Vector3(0, 0, .03f); back.transform.localScale = new Vector3(2.7f, .95f, .02f);
        back.GetComponent<Renderer>().sharedMaterial = paper;
        var text = new GameObject("Riddle text").AddComponent<TextMeshPro>();
        text.transform.SetParent(board, false);
        text.rectTransform.sizeDelta = new Vector2(2.55f, .85f);
        text.font = font; text.fontSize = 1.15f; text.enableAutoSizing = true; text.fontSizeMin = .55f; text.fontSizeMax = 1.15f; text.color = new Color(.12f, .17f, .2f);
        text.alignment = TextAlignmentOptions.Center; text.textWrappingMode = TextWrappingModes.Normal;
        text.text = string.Join("\n", Riddles);
        puzzle.riddleText = text;

        // Fragment: sealed until the offerings are made.
        var reward = all.Select(t => t.GetComponent<FragmentPickup>()).Single(p => p != null && p.kind == PickupKind.Symbol);
        reward.symbolReadyOnApproach = false;
        reward.offering = puzzle;
        if (reward.cage != null && reward.cage.name == "Offering seal") Object.DestroyImmediate(reward.cage);
        var seal = GameObject.CreatePrimitive(PrimitiveType.Cube);
        seal.name = "Offering seal"; Object.DestroyImmediate(seal.GetComponent<Collider>());
        seal.transform.SetParent(reward.transform, false);
        seal.transform.localScale = new Vector3(.42f, .55f, .42f);
        var sealMat = all.Where(t => t).Select(t => t.GetComponent<Renderer>()).FirstOrDefault(r => r && r.name == "Fragment seal");
        seal.GetComponent<Renderer>().sharedMaterial = sealMat ? sealMat.sharedMaterial : idle;
        reward.cage = seal;
        puzzle.reward = reward;
        EditorUtility.SetDirty(reward);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save " + ScenePath);
        return new { scene = ScenePath, slots = Pairs.Select(p => p.stand + " <- " + p.item).ToArray(), board = board.position.ToString("F2") };
    }

    static XRGrabInteractable PrepareItem(GameObject go)
    {
        var mc = go.GetComponent<MeshCollider>();
        if (mc) mc.convex = true;
        else if (!go.GetComponent<Collider>())
        {
            var b = Bounds(go.transform);
            var box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(b.center);
            var s = go.transform.lossyScale;
            box.size = new Vector3(b.size.x / Mathf.Abs(s.x), b.size.y / Mathf.Abs(s.y), b.size.z / Mathf.Abs(s.z));
        }
        var body = go.GetComponent<Rigidbody>(); if (!body) body = go.AddComponent<Rigidbody>();
        body.mass = .6f; body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var grab = go.GetComponent<XRGrabInteractable>(); if (!grab) grab = go.AddComponent<XRGrabInteractable>();
        grab.throwOnDetach = false;
        grab.useDynamicAttach = true;
        return grab;
    }

    static Renderer[] Frame(Transform parent, string name, Bounds b, Material m)
    {
        var g = new GameObject(name).transform; g.SetParent(parent, false);
        b = new Bounds(b.center, new Vector3(b.size.x * .8f, b.size.y, b.size.z * .8f)); // top plate is narrower than the plinth
        float y = b.max.y + .006f, w = .05f, h = .012f;
        var parts = new[]
        {
            (new Vector3(b.center.x, y, b.min.z + w / 2), new Vector3(b.size.x, h, w)),
            (new Vector3(b.center.x, y, b.max.z - w / 2), new Vector3(b.size.x, h, w)),
            (new Vector3(b.min.x + w / 2, y, b.center.z), new Vector3(w, h, b.size.z)),
            (new Vector3(b.max.x - w / 2, y, b.center.z), new Vector3(w, h, b.size.z)),
        };
        return parts.Select((p, i) =>
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = "Edge " + i; Object.DestroyImmediate(c.GetComponent<Collider>());
            c.transform.SetParent(g, false); c.transform.position = p.Item1; c.transform.localScale = p.Item2;
            var r = c.GetComponent<Renderer>(); r.sharedMaterial = m; return r;
        }).ToArray();
    }

    static Material WrongMaterial(Material template)
    {
        string path = Mats + "Offering wrong.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        m = new Material(template) { name = "Offering wrong" };
        var red = new Color(.85f, .22f, .16f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", red);
        if (m.HasProperty("_Color")) m.SetColor("_Color", red);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", red * 1.5f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static AudioSource Sound(Transform p, AudioClip clip, float pitch)
    {
        var s = p.gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false; s.clip = clip; s.spatialBlend = 0; s.pitch = pitch; s.volume = .5f;
        return s;
    }

    static Bounds Bounds(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    static T Load<T>(string path) where T : Object
        { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) throw new InvalidOperationException("Missing " + path); return a; }
}
