using System;
using System.IO;
using System.Linq;
using BabelBlockout;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

// Adds seals to the existing doors without rebuilding houses, portals, or their references.
public static class UpgradeTrialDoorSeals
{
    const string Folder = "Assets/BabelBlockout/Village/TrialPortals/";
    public static object Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || EditorApplication.isCompiling || scene.isDirty ||
            scene.path != "Assets/Scenes/02_Village_Blockout.unity")
            throw new Exception("Requires the saved village scene in idle Edit Mode.");
        var sequence = Object.FindAnyObjectByType<TrialPortalSequence>();
        if (sequence == null || sequence.portals.Length != 6 || sequence.portals.Any(p => p == null))
            throw new Exception("Six existing trial doors are required.");
        if (sequence.portals.Any(p => p.sealVisual != null || p.transform.Find("Dormant | lapis seal") != null))
            throw new Exception("Seals already installed; edit them explicitly.");
        AssetDatabase.Refresh();
        var shader = Shader.Find("BabelBlockout/Trial Door Seal");
        var rimShader = Shader.Find("BabelBlockout/Trial Door Rim");
        var rim = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Portal_Rim.mat");
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "Seal_Awakening.wav");
        if (shader == null || rimShader == null || rim == null || clip == null) throw new Exception("Seal shader, rim material or awakening audio missing.");
        string backup = "Design/Babel_Blockout/TrialPortals/02_Village_BeforeDoorSeals.unity";
        if (File.Exists(backup)) throw new Exception("Keep existing backup intact.");
        if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new Exception("Backup failed.");
        var stone = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Seal_Stone.mat");
        if (stone == null)
        {
            stone = new Material(shader) { name = "Sleeping lapis seal with bronze runes" };
            AssetDatabase.CreateAsset(stone, Folder + "Seal_Stone.mat");
        }
        Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Sealed trial entrances");
        try
        {
            Undo.RecordObject(rim, "Animated trial arch rim");
            rim.shader = rimShader; rim.SetFloat("_Intensity", 3.2f); rim.SetFloat("_Reveal", 1);
            EditorUtility.SetDirty(rim);
            for (int i = 0; i < sequence.portals.Length; i++)
            {
                var portal = sequence.portals[i];
                Undo.RecordObject(portal, "Connect seal to trial door");
                var slab = GameObject.CreatePrimitive(PrimitiveType.Quad);
                slab.name = "Dormant | lapis seal";
                Undo.RegisterCreatedObjectUndo(slab, "Lapis seal slab");
                slab.transform.SetParent(portal.transform, false);
                slab.transform.localPosition = new Vector3(0,0,-.075f);
                slab.transform.localScale = new Vector3(1.5f,2.2f,1);
                Object.DestroyImmediate(slab.GetComponent<Collider>());
                var renderer = slab.GetComponent<Renderer>(); renderer.sharedMaterial = stone;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                portal.sealVisual = slab; portal.sealRenderer = renderer;
                var blocker = new GameObject("Seal collision | closed until awakened");
                Undo.RegisterCreatedObjectUndo(blocker, "Seal collision");
                blocker.transform.SetParent(portal.transform, false);
                var collider = blocker.AddComponent<BoxCollider>();
                collider.center = new Vector3(0,-.03f,.09f);
                collider.size = new Vector3(1.7f,2.6f,.25f);
                portal.sealBlocker = collider;
                var audio = Undo.AddComponent<AudioSource>(portal.gameObject);
                audio.clip = clip; audio.playOnAwake = false; audio.loop = false;
                audio.spatialBlend = 1; audio.volume = .4f; audio.minDistance = 2;
                audio.maxDistance = 80; audio.rolloffMode = AudioRolloffMode.Linear;
                portal.awakeningAudio = audio;
                portal.awakeningDuration = 1.6f;
                portal.SetState(i == 0, false);
                var oldFrame = portal.transform.parent.Find("Timber lintel");
                if (oldFrame != null)
                {
                    Undo.RecordObject(oldFrame.gameObject, "Remove old square doorway frame");
                    oldFrame.gameObject.SetActive(false);
                }
                EditorUtility.SetDirty(portal);
            }
            Undo.CollapseUndoOperations(undo);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Scene save failed.");
            return new { saved = true, doors = 6, sealedDoors = 5, initiallyOpen = "A1", awakeningSeconds = 1.6f, backup };
        }
        catch { Undo.RevertAllDownToGroup(undo); throw; }
    }

    public static object RemoveOldFrames()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Scenes/02_Village_Blockout.unity")
            throw new Exception("Requires village Edit Mode.");
        var sequence = Object.FindAnyObjectByType<TrialPortalSequence>();
        if (sequence == null || sequence.portals.Length != 6) throw new Exception("Six trial doors required.");
        var frames = sequence.portals.Select(p => p.transform.parent.Find("Timber lintel")).ToArray();
        if (frames.Any(f => f == null)) throw new Exception("Old doorway layout has changed.");
        foreach (var frame in frames)
        {
            Undo.RecordObject(frame.gameObject, "Remove old square doorway frame");
            frame.gameObject.SetActive(false);
        }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return new { saved = true, squareFramesRemoved = frames.Length };
    }
}
