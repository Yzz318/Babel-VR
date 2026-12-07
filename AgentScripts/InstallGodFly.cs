// WRITES Assets/Scenes/Boss.unity and creates tinted materials under Assets/BabelBlockout/Narrative/Materials/GodFly/.
// CLI: unity command script run --file AgentScripts/InstallGodFly.cs --entry InstallGodFly.Main
// Requires Edit Mode with all loaded scenes clean. Idempotent. Re-run after InstallScriptDialogue (which rebuilds the God presence).
// God becomes a larger, gold-tinted copy of the old fly's cutout rig, animated by its own NpcGuideController.
using System.IO;
using System.Linq;
using System.Collections.Generic;
using BabelBlockout.Narrative;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class InstallGodFly
{
    const string Village = "Assets/Scenes/02_Village_Blockout.unity", Boss = "Assets/Scenes/Boss.unity";
    const string MaterialFolder = "Assets/BabelBlockout/Narrative/Materials/GodFly";
    const string RigName = "Cutout paper guide rig", GodRigName = "God fly | gold cutout rig";
    const float Scale = 1.5f, Hover = .25f;
    static readonly Color Tint = new Color(1.35f, 1.12f, .55f, 1);

    static string PathFrom(Transform root, Transform t)
    {
        if (t == null) return null;
        if (t == root) return "";
        var path = t.name;
        while (t.parent != null && t.parent != root) { t = t.parent; path = t.name + "/" + path; }
        return t.parent == root ? path : null;
    }

    public static object Main()
    {
        if (EditorApplication.isPlaying) return "Leave Play Mode first";
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) return "Unsaved changes in " + SceneManager.GetSceneAt(i).path;

        var boss = EditorSceneManager.OpenScene(Boss, OpenSceneMode.Single);
        var village = EditorSceneManager.OpenScene(Village, OpenSceneMode.Additive);
        var old = village.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ScriptDialogueActor>(true)).Single(a => a.role == ScriptSpeaker.OldFly);
        var oldGuide = old.presenter.actor;
        var oldRig = old.transform.Find(RigName);
        var god = boss.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ScriptDialogueActor>(true)).Single(a => a.role == ScriptSpeaker.God);
        if (oldRig == null || oldGuide == null || god.presence == null) return "Old fly rig or God presence missing";

        // God appears where the summit crystal sits, hovering slightly above the floor under it.
        var crystal = boss.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BabelBlockout.Boss.BossGoalCrystal>(true)).FirstOrDefault();
        if (crystal == null) return "Summit crystal (BossGoalCrystal) missing";
        var stand = crystal.transform.position;
        float floorY = float.NaN, best = float.PositiveInfinity;
        foreach (var hit in Physics.RaycastAll(stand + Vector3.up * 3, Vector3.down, 8, ~0, QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(crystal.transform) && !hit.transform.IsChildOf(god.transform) && hit.distance < best) { best = hit.distance; floorY = hit.point.y; }
        if (!float.IsNaN(floorY)) stand.y = floorY + Hover;
        god.transform.position = stand;
        var presence = god.presence.transform;
        // Replace the light-pillar primitives and any earlier fly copy; keep the presence light.
        foreach (Transform child in presence.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);

        var rig = Object.Instantiate(oldRig.gameObject, presence, false);
        rig.name = GodRigName;
        rig.transform.localPosition = Vector3.zero;
        rig.transform.localRotation = Quaternion.identity;
        rig.transform.localScale = oldRig.localScale * Scale;
        foreach (var t in rig.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Script | ")).ToArray())
            Object.DestroyImmediate(t.gameObject); // the old fly's offered crystal

        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder(Path.GetDirectoryName(MaterialFolder).Replace('\\', '/'), Path.GetFileName(MaterialFolder));
        var tinted = new Dictionary<Material, Material>();
        int missingTextures = 0;
        foreach (var renderer in rig.GetComponentsInChildren<Renderer>(true))
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var source = mats[i];
                if (source == null) continue;
                if (!tinted.TryGetValue(source, out var copy))
                {
                    var safe = new string(source.name.Select(c => char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-' ? c : '_').ToArray()).Trim();
                    var path = MaterialFolder + "/God " + safe + ".mat";
                    copy = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (copy == null) { copy = new Material(source); AssetDatabase.CreateAsset(copy, path); }
                    else copy.CopyPropertiesFromMaterial(source);
                    var baseColor = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : Color.white;
                    if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", baseColor * Tint);
                    var tex = copy.HasProperty("_BaseMap") ? copy.GetTexture("_BaseMap") : null;
                    if (tex != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(tex))) missingTextures++;
                    EditorUtility.SetDirty(copy);
                    tinted[source] = copy;
                }
                mats[i] = copy;
            }
            renderer.sharedMaterials = mats;
        }

        // Animate the copy with the same joints as the old fly.
        var guide = rig.AddComponent<NpcGuideController>();
        Transform Map(Transform t) { var p = PathFrom(oldRig, t); return p == null ? null : p == "" ? rig.transform : rig.transform.Find(p); }
        guide.viewer = god.viewer;
        guide.visual = Map(oldGuide.visual);
        guide.body = Map(oldGuide.body); guide.head = Map(oldGuide.head); guide.mouth = Map(oldGuide.mouth);
        guide.leftArm = Map(oldGuide.leftArm); guide.rightArm = Map(oldGuide.rightArm);
        guide.leftForearm = Map(oldGuide.leftForearm); guide.rightForearm = Map(oldGuide.rightForearm);
        guide.leftHand = Map(oldGuide.leftHand); guide.rightHand = Map(oldGuide.rightHand);
        guide.leftWing = Map(oldGuide.leftWing); guide.rightWing = Map(oldGuide.rightWing);
        guide.leftLeg = Map(oldGuide.leftLeg); guide.rightLeg = Map(oldGuide.rightLeg);
        guide.eyes = Map(oldGuide.eyes);
        god.presenter.actor = guide;

        // Speech bubble just above the larger head.
        var bounds = rig.GetComponentsInChildren<Renderer>(true).Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
        var bubble = god.presenter.bubble.transform;
        var lp = bubble.localPosition;
        lp.y = bounds.max.y - god.transform.position.y + .35f;
        bubble.localPosition = lp;

        EditorUtility.SetDirty(god.presenter);
        EditorSceneManager.MarkSceneDirty(boss);
        EditorSceneManager.SaveScene(boss);
        AssetDatabase.SaveAssets();
        EditorSceneManager.CloseScene(village, true);
        return new { passed = true, position = god.transform.position, crystal = crystal.transform.position, scale = Scale, materials = tinted.Count, missingTextures, height = bounds.max.y - god.transform.position.y, bubbleY = lp.y };
    }
}
