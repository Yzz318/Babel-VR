using System;
using System.IO;
using System.Linq;
using BabelBlockout;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class SetupTrialDoorPortals
{
    const string Folder = "Assets/BabelBlockout/Village/TrialPortals/";
    const string RootName = "13 Six trial doorways | sequential portals";
    static Material stone, gold, rim, veil;

    public static object Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || EditorApplication.isCompiling || scene.isDirty ||
            scene.path != "Assets/Scenes/02_Village_Blockout.unity")
            throw new Exception("Requires the saved village scene in idle Edit Mode.");
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        if (all.Any(t => t.name == RootName)) throw new Exception("Trial portals already exist.");
        string[] order = { "A1", "A2", "A3", "B1", "B2", "B3" };
        var houses = order.Select(id => all.Single(t => t.name == id + " | courtyard dwelling")).ToArray();
        foreach (var h in houses)
            if (h.Find("Street facade | narrow entrance") == null) throw new Exception("Doorway missing: " + h.name);
        Directory.CreateDirectory("Design/Babel_Blockout/TrialPortals");
        string backup = "Design/Babel_Blockout/TrialPortals/02_Village_BeforeTrialPortals.unity";
        if (File.Exists(backup)) throw new Exception("Preserve existing backup before rebuilding.");
        if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new Exception("Backup failed.");
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Lapis blue glazed brick.mat");
        gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Ochre gold inlay.mat");
        var glowShader = Shader.Find("BabelBlockout/Portal Glow");
        var veilShader = Shader.Find("BabelBlockout/Trial Door Veil");
        if (stone == null || gold == null || glowShader == null || veilShader == null) throw new Exception("Portal materials or shaders missing.");
        rim = new Material(glowShader) { name = "Trial portal cyan and gold rim" };
        rim.SetFloat("_Ribbon", 1); rim.SetFloat("_Intensity", 3.2f);
        veil = new Material(veilShader) { name = "Trial portal flowing cyan veil" };
        AssetDatabase.CreateAsset(rim, Folder + "Portal_Rim.mat");
        AssetDatabase.CreateAsset(veil, Folder + "Portal_Veil.mat");
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Six sequential trial portals");
        try
        {
            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Trial portal sequence");
            var sequence = root.AddComponent<TrialPortalSequence>();
            for (int i = 0; i < houses.Length; i++)
            {
                var h = houses[i];
                float depth = h.Find("Outer wall rear").localPosition.z + h.Find("Outer wall rear").localScale.z / 2;
                var door = new GameObject(order[i] + " | trial portal " + (i + 1)).transform;
                Undo.RegisterCreatedObjectUndo(door.gameObject, "Trial doorway");
                door.SetParent(h, false); door.localPosition = new Vector3(0, 1.43f, -depth - .16f);
                var portal = door.gameObject.AddComponent<TrialDoorPortal>();
                sequence.portals[i] = portal;
                Arch("Lapis arch surround", door, stone, .135f, Color.white, 1.07f);
                Arch("Gold arch inlay", door, gold, .035f, Color.white, 1.10f);
                var effects = new GameObject("Active | cyan veil, halo and motes").transform;
                effects.SetParent(door, false); effects.localPosition = new Vector3(0, 0, -.025f);
                portal.activeEffects = effects.gameObject;
                Arch("Luminous cyan arch", effects, rim, .046f, new Color(.12f,.8f,1,.85f), 1);
                Arch("Soft outer halo", effects, rim, .15f, new Color(.1f,.65f,1,.12f), 1);
                var surface = GameObject.CreatePrimitive(PrimitiveType.Quad);
                surface.name = "Transparent flowing portal surface";
                surface.transform.SetParent(effects, false); surface.transform.localScale = new Vector3(1.5f, 2.2f, 1);
                Object.DestroyImmediate(surface.GetComponent<Collider>());
                surface.GetComponent<Renderer>().sharedMaterial = veil;
                surface.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Motes(effects, glowShader);
                var mark = new GameObject("Passed | quiet gold seal").transform; mark.SetParent(door, false);
                portal.completedMark = mark.gameObject;
                Diamond("Completion seal", mark, new Vector3(0, 1.47f, -.06f), .13f, gold);
                // Small ordinal pips avoid introducing a new font dependency.
                for (int p = 0; p <= i; p++)
                    Diamond("Room order pip " + (p + 1), door, new Vector3((p-i*.5f)*.12f, 1.3f, -.09f), .055f, gold);
                portal.SetState(i == 0, false);
            }
            Undo.CollapseUndoOperations(undo);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Scene save failed.");
            return new { saved = true, order, initiallyLit = "A1", backup, addedColliders = 0 };
        }
        catch { Undo.RevertAllDownToGroup(undo); throw; }
    }

    static void Arch(string name, Transform parent, Material material, float width, Color color, float scale)
    {
        var line = new GameObject(name).AddComponent<LineRenderer>(); line.transform.SetParent(parent, false);
        if (name == "Gold arch inlay") line.transform.localPosition = new Vector3(0, 0, -.016f);
        line.sharedMaterial = material; line.useWorldSpace = false; line.loop = true;
        line.alignment = LineAlignment.TransformZ; line.widthMultiplier = width;
        line.startColor = line.endColor = color; line.numCornerVertices = 3;
        line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
        var points = new Vector3[27]; points[0] = new Vector3(-.75f, -1.1f, 0)*scale;
        for (int j = 0; j <= 24; j++)
        {
            float a = Mathf.PI-j*Mathf.PI/24;
            points[j+1] = new Vector3(Mathf.Cos(a)*.75f, .275f+Mathf.Sin(a)*.825f, 0)*scale;
        }
        points[26] = new Vector3(.75f, -1.1f, 0)*scale;
        line.positionCount = points.Length; line.SetPositions(points);
    }

    static void Diamond(string name, Transform parent, Vector3 position, float size, Material material)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = position; g.transform.localRotation = Quaternion.Euler(0, 0, 45);
        g.transform.localScale = new Vector3(size, size, .04f);
        g.GetComponent<Renderer>().sharedMaterial = material; Object.DestroyImmediate(g.GetComponent<Collider>());
    }

    static void Motes(Transform parent, Shader shader)
    {
        var ps = new GameObject("Slow rising cyan sparks").AddComponent<ParticleSystem>();
        ps.transform.SetParent(parent, false); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.startLifetime = 2.4f; main.startSpeed = .055f;
        main.startSize = new ParticleSystem.MinMaxCurve(.015f, .035f); main.startColor = new Color(.15f,.85f,1,.65f);
        main.maxParticles = 32; main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = ps.emission; emission.rateOverTime = 9;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(1.35f, 1.7f, .2f);
        var velocity = ps.velocityOverLifetime; velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local; velocity.y = .14f;
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        var spark = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Portal_Sparks.mat");
        if (spark == null)
        { spark = new Material(shader) { name = "Trial portal sparks" }; spark.SetFloat("_Intensity", 3); AssetDatabase.CreateAsset(spark, Folder + "Portal_Sparks.mat"); }
        renderer.sharedMaterial = spark; renderer.shadowCastingMode = ShadowCastingMode.Off; ps.Play();
    }
}
