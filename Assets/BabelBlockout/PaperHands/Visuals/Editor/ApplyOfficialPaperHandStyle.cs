using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Changes only the material of the project-owned official hand wrappers.</summary>
public static class ApplyOfficialPaperHandStyle
{
    public const string ShaderName = "Babel/Paper Hands/Teal Paper";
    public const string MaterialPath = "Assets/BabelBlockout/PaperHands/Visuals/Unity Official Hand Paper.mat";
    const string Folder = "Assets/BabelBlockout/PaperHands/Visuals/";

    [MenuItem("Babel/Paper Hands/Apply Paper Style to Official Hands")]
    public static void Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before changing hand materials.");

        Shader shader = Shader.Find(ShaderName);
        if (!shader || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Import and compile the Teal Paper hand shader first.");

        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (!material)
        {
            material = new Material(shader) { name = "Unity Official Hand Paper" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        else
            material.shader = shader;

        material.SetColor("_InkColor", new Color(.065f, .29f, .29f, 1f));
        material.SetColor("_BrushColor", new Color(.14f, .40f, .355f, 1f));
        material.SetColor("_PaperColor", new Color(.94f, .89f, .76f, 1f));
        material.SetFloat("_BrushScale", 22f);
        material.SetFloat("_FiberStrength", .055f);
        material.SetFloat("_RimWidth", .38f);
        material.SetFloat("_Surface", 0f);
        material.SetFloat("_Smoothness", 0f);
        material.SetFloat("_Metallic", 0f);
        material.enableInstancing = true;
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
        EditorUtility.SetDirty(material);

        AssignMaterial(material);
    }

    [MenuItem("Babel/Paper Hands/Use Official Transparent Hands")]
    public static void UseOfficialTransparentHands()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before changing hand materials.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Samples/XR Hands/1.8.1/HandVisualizer/Materials/HandsDefaultMaterial.mat");
        if (!material || ShaderUtil.ShaderHasError(material.shader))
            throw new InvalidOperationException("The official XR Hands transparent material is unavailable.");
        AssignMaterial(material);
    }

    static void AssignMaterial(Material material)
    {
        foreach (string side in new[] { "Left", "Right" })
        {
            string path = Folder + "Unity Official Hand " + side + ".prefab";
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var skins = contents.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (skins.Length != 1 || !skins[0].sharedMesh)
                    throw new InvalidOperationException("Expected one unchanged official hand skin in " + path);

                skins[0].sharedMaterials = Enumerable.Repeat(material, skins[0].sharedMesh.subMeshCount).ToArray();
                // Save the loaded prefab in place so all serialized bone and interaction IDs remain stable.
                if (!PrefabUtility.SaveAsPrefabAsset(contents, path))
                    throw new InvalidOperationException("Could not save hand material assignment for " + side);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
        AssetDatabase.SaveAssets();
    }
}
