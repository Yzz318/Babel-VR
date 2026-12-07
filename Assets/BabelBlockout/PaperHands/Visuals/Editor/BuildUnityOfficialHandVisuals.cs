using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Controller-driven wrappers around Unity's unchanged XR Hands sample meshes.</summary>
public static class BuildUnityOfficialHandVisuals
{
    const string Folder = "Assets/BabelBlockout/PaperHands/Visuals/";
    const string ModelFolder = "Assets/Samples/XR Hands/1.8.1/HandVisualizer/Models/";

    [MenuItem("Babel/Paper Hands/Build Unity Official Hand Visuals")]
    public static void Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before building the official hand assets.");

        Material material = GetMaterial();
        BuildHand("Left", "L_", 1f, material);
        BuildHand("Right", "R_", -1f, material);
        AssetDatabase.SaveAssets();
    }

    static Material GetMaterial()
    {
        const string path = "Assets/Samples/XR Hands/1.8.1/HandVisualizer/Materials/HandsDefaultMaterial.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
            throw new InvalidOperationException("Import the official XR Hands HandVisualizer material first.");

        return material;
    }

    static void BuildHand(string side, string prefix, float mirror, Material material)
    {
        string name = "Unity Official Hand " + side;
        string prefabPath = Folder + name + ".prefab";
        // A rerun must preserve child file IDs already referenced by the scene.
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath))
            return;

        var source = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + side + "Hand.fbx");
        if (!source)
            throw new InvalidOperationException("Import Unity XR Hands HandVisualizer samples before building official hands.");

        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, preview);

            // The official mesh supplies the skin, bind poses and all five fingers.
            // No XRHandSkeletonDriver or tracking-visibility script is copied: these
            // hands are driven by the motion controllers, even without bare-hand tracking.
            var model = Object.Instantiate(source, root.transform);
            model.name = "Official Model";
            model.transform.localPosition = new Vector3(0f, 0f, .08f);
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            foreach (Animator animator in model.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(animator);

            Transform[] bones = model.GetComponentsInChildren<Transform>(true);
            Transform palmBone = bones.Single(bone => bone.name == prefix + "Palm");
            if (!bones.Any(bone => bone.name == prefix + "IndexTip"))
                throw new InvalidOperationException("The official hand model is missing its index fingertip.");

            SkinnedMeshRenderer[] skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skins.Length != 1 || skins[0].sharedMesh == null)
                throw new InvalidOperationException("Expected one official skinned hand mesh.");
            foreach (SkinnedMeshRenderer skin in skins)
            {
                skin.sharedMaterials = Enumerable.Repeat(material, skin.sharedMesh.subMeshCount).ToArray();
                skin.enabled = true;
                skin.updateWhenOffscreen = true;
                skin.shadowCastingMode = ShadowCastingMode.On;
                skin.receiveShadows = true;
            }

            Child(root.transform, "Palm", root.transform.InverseTransformPoint(palmBone.position) + Vector3.down * .008f);
            Transform jar = Child(root.transform, "Jar Grip", new Vector3(.014f * mirror, -.085f, .125f));
            jar.localRotation = Quaternion.LookRotation(Vector3.forward, mirror * Vector3.right);

            // Match the existing tracked controller origin: palm sits just in front
            // of the grip, with the wrist behind it. Rotation always follows the controller.
            root.transform.localPosition = new Vector3(0f, 0f, -.07f);
            if (!PrefabUtility.SaveAsPrefabAsset(root, prefabPath))
                throw new InvalidOperationException("Could not save " + name + ".");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    static Transform Child(Transform parent, string name, Vector3 position)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = position;
        return child;
    }
}
