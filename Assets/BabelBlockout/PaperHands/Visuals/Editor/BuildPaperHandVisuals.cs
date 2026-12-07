using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildPaperHandVisuals
{
    const string Folder = "Assets/BabelBlockout/PaperHands/Visuals/";
    const float HalfThickness = 0.00085f;

    // The outline and landmarks are measured on each texture, from its upper-left corner.
    static readonly Vector2[] OpenOutline =
    {
        new Vector2(562, 61), new Vector2(666, 99), new Vector2(695, 194),
        new Vector2(764, 142), new Vector2(873, 140), new Vector2(936, 229),
        new Vector2(936, 243), new Vector2(868, 387), new Vector2(767, 475),
        new Vector2(698, 633), new Vector2(717, 622), new Vector2(783, 562),
        new Vector2(850, 555), new Vector2(913, 625), new Vector2(912, 648),
        new Vector2(888, 805), new Vector2(761, 938), new Vector2(691, 1021),
        new Vector2(693, 1229), new Vector2(688, 1240), new Vector2(674, 1248),
        new Vector2(407, 1249), new Vector2(396, 1244), new Vector2(388, 1231),
        new Vector2(388, 1015), new Vector2(282, 858), new Vector2(288, 743),
        new Vector2(220, 563), new Vector2(171, 330), new Vector2(238, 208),
        new Vector2(340, 168), new Vector2(412, 220), new Vector2(456, 127)
    };
    static readonly Vector2[] GripOutline =
    {
        new Vector2(640, 175), new Vector2(812, 213), new Vector2(854, 274),
        new Vector2(881, 324), new Vector2(852, 380), new Vector2(751, 370),
        new Vector2(729, 378), new Vector2(759, 415), new Vector2(759, 435),
        new Vector2(752, 442), new Vector2(725, 446), new Vector2(647, 428),
        new Vector2(586, 472), new Vector2(564, 496), new Vector2(609, 478),
        new Vector2(642, 479), new Vector2(706, 518), new Vector2(721, 537),
        new Vector2(723, 553), new Vector2(718, 563), new Vector2(700, 569),
        new Vector2(623, 557), new Vector2(584, 587), new Vector2(608, 615),
        new Vector2(728, 614), new Vector2(763, 567), new Vector2(787, 521),
        new Vector2(816, 507), new Vector2(863, 506), new Vector2(901, 549),
        new Vector2(918, 577), new Vector2(888, 761), new Vector2(745, 906),
        new Vector2(743, 1065), new Vector2(733, 1081), new Vector2(718, 1084),
        new Vector2(478, 1084), new Vector2(463, 1070), new Vector2(463, 905),
        new Vector2(409, 837), new Vector2(358, 782), new Vector2(358, 707),
        new Vector2(288, 532), new Vector2(315, 469), new Vector2(423, 284)
    };
    static readonly Vector2 OpenWrist = new Vector2(539, 1190);
    static readonly Vector2 GripWrist = new Vector2(603, 1020);
    static readonly Vector2 OpenPalm = new Vector2(526, 754);
    static readonly Vector2 OpenFinger = new Vector2(586, 120);
    const float OpenScale = 0.000145f;
    const float GripScale = 0.000158f;

    public static object Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before generating paper hand prefabs.");

        string leftPath = Folder + "Paper Hand Left.prefab";
        string rightPath = Folder + "Paper Hand Right.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(leftPath) != null &&
            AssetDatabase.LoadAssetAtPath<GameObject>(rightPath) != null)
            return new { left = leftPath, right = rightPath, existing = true };

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            throw new InvalidOperationException("The paper hand visuals require URP/Lit.");

        var open = LoadArtwork("Paper Hand Open");
        var grip = LoadArtwork("Paper Hand Grip");
        var openMaterial = MakeMaterial("Paper Hand Open", shader, open);
        var gripMaterial = MakeMaterial("Paper Hand Grip", shader, grip);
        var edge = MakeMaterial("Paper Hand Edge", shader, null);

        MakeHand(leftPath, "Paper Hand Left", 1, open, grip, openMaterial, gripMaterial, edge);
        MakeHand(rightPath, "Paper Hand Right", -1, open, grip, openMaterial, gripMaterial, edge);
        AssetDatabase.SaveAssets();
        return new { left = leftPath, right = rightPath, existing = false };
    }

    static Texture2D LoadArtwork(string name)
    {
        string path = Folder + name + ".png";
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null)
            throw new InvalidOperationException("Missing paper hand artwork: " + path);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Trilinear;
        importer.maxTextureSize = 2048;
        var android = importer.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.maxTextureSize = 1024;
        android.format = TextureImporterFormat.ASTC_6x6;
        importer.SetPlatformTextureSettings(android);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material MakeMaterial(string name, Shader shader, Texture2D art)
    {
        string path = Folder + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;

        var material = new Material(shader) { name = name };
        material.SetFloat("_Smoothness", 0.05f);
        material.SetFloat("_ReceiveShadows", 0);
        material.EnableKeyword("_RECEIVE_SHADOWS_OFF");
        if (art == null)
            material.SetColor("_BaseColor", new Color(0.29f, 0.21f, 0.15f));
        else
        {
            material.SetTexture("_BaseMap", art);
            material.SetFloat("_AlphaClip", 1);
            material.SetFloat("_Cutoff", 0.4f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.SetTexture("_EmissionMap", art);
            material.SetColor("_EmissionColor", new Color(0.24f, 0.24f, 0.24f));
            material.EnableKeyword("_EMISSION");
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static void MakeHand(string path, string name, int mirror, Texture2D open, Texture2D grip,
        Material openMaterial, Material gripMaterial, Material edge)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            return;

        var previewScene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(name);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, previewScene);
            AddPose(root.transform, "Open", OpenOutline, OpenWrist, OpenScale, mirror, open, openMaterial, edge);
            AddPose(root.transform, "Grip", GripOutline, GripWrist, GripScale, mirror, grip, gripMaterial, edge).SetActive(false);
            AddAnchor(root.transform, "Palm", Place(OpenPalm, OpenWrist, OpenScale, mirror, -0.004f));
            AddAnchor(root.transform, "PokePoint", Place(OpenFinger, OpenWrist, OpenScale, mirror, 0));
            if (PrefabUtility.SaveAsPrefabAsset(root, path) == null)
                throw new InvalidOperationException("Could not save paper hand prefab: " + path);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(previewScene);
        }
    }

    static void AddAnchor(Transform parent, string name, Vector3 localPosition)
    {
        var anchor = new GameObject(name).transform;
        anchor.SetParent(parent, false);
        anchor.localPosition = localPosition;
    }

    static GameObject AddPose(Transform parent, string name, Vector2[] outline, Vector2 wrist,
        float scale, int mirror, Texture2D art, Material face, Material edge)
    {
        string assetName = parent.name + " " + name;
        string path = Folder + assetName + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = MakeMesh(assetName, outline, wrist, scale, mirror, art);
            AssetDatabase.CreateAsset(mesh, path);
        }
        var pose = new GameObject(name);
        pose.transform.SetParent(parent, false);
        pose.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = pose.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterials = new[] { face, edge };
        return pose;
    }

    static Vector3 Place(Vector2 pixel, Vector2 wrist, float scale, int mirror, float depth)
    {
        return new Vector3((pixel.x - wrist.x) * scale * mirror, depth, (wrist.y - pixel.y) * scale);
    }

    static Mesh MakeMesh(string name, Vector2[] outline, Vector2 wrist, float scale, int mirror, Texture2D art)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(art));
        importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
        int count = outline.Length;
        var vertices = new List<Vector3>(count * 6);
        var uv = new List<Vector2>(count * 6);
        var faces = new List<int>((count - 2) * 6);
        var sides = new List<int>(count * 6);
        foreach (float depth in new[] { HalfThickness, -HalfThickness })
        {
            foreach (Vector2 pixel in outline)
            {
                vertices.Add(Place(pixel, wrist, scale, mirror, depth));
                uv.Add(new Vector2(pixel.x / sourceWidth, 1 - pixel.y / sourceHeight));
            }
        }

        var triangles = Triangulate(outline);
        for (int i = 0; i < triangles.Count; i += 3)
        {
            int a = triangles[i];
            int b = triangles[i + 1];
            int c = triangles[i + 2];
            faces.Add(a);
            faces.Add(mirror > 0 ? b : c);
            faces.Add(mirror > 0 ? c : b);
            faces.Add(a + count);
            faces.Add((mirror > 0 ? c : b) + count);
            faces.Add((mirror > 0 ? b : c) + count);
        }

        // Separate the side vertices to retain a crisp paper edge and flat printed faces.
        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            int side = vertices.Count;
            vertices.Add(vertices[i]);
            vertices.Add(vertices[next]);
            vertices.Add(vertices[next + count]);
            vertices.Add(vertices[i + count]);
            uv.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });
            if (mirror > 0)
                sides.AddRange(new[] { side, side + 3, side + 2, side, side + 2, side + 1 });
            else
                sides.AddRange(new[] { side, side + 2, side + 3, side, side + 1, side + 2 });
        }

        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(faces, 0);
        mesh.SetTriangles(sides, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static List<int> Triangulate(Vector2[] points)
    {
        var remaining = new List<int>();
        for (int i = 0; i < points.Length; i++)
            remaining.Add(i);

        var triangles = new List<int>();
        while (remaining.Count > 2)
        {
            bool clipped = false;
            for (int i = 0; i < remaining.Count; i++)
            {
                int a = remaining[(i + remaining.Count - 1) % remaining.Count];
                int b = remaining[i];
                int c = remaining[(i + 1) % remaining.Count];
                if (Cross(points[b] - points[a], points[c] - points[b]) <= 0)
                    continue;
                if (remaining.Exists(j => j != a && j != b && j != c &&
                    Cross(points[b] - points[a], points[j] - points[a]) >= 0 &&
                    Cross(points[c] - points[b], points[j] - points[b]) >= 0 &&
                    Cross(points[a] - points[c], points[j] - points[c]) >= 0))
                    continue;
                triangles.AddRange(new[] { a, b, c });
                remaining.RemoveAt(i);
                clipped = true;
                break;
            }
            if (!clipped)
                throw new InvalidOperationException("A clockwise paper hand outline could not be triangulated.");
        }
        return triangles;
    }

    static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }
}
