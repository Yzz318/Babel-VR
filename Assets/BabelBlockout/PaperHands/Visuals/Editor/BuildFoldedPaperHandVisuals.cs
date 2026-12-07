using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BuildFoldedPaperHandVisuals
{
    const string Folder = "Assets/BabelBlockout/PaperHands/Visuals/";

    // These guide curves follow the printed digits on Paper Hand Open as viewed from above.
    static readonly Digit[] Digits =
    {
        new Digit("Index", new Vector3(.024f, .001f, .088f), new Vector3(.26f, 0, .965f),
            Vector3.up, new Vector3(.030f, .024f, .022f), .0106f, .0012f,
            new Vector2(614, 572), new Vector2(691, 439), new Vector2(765, 315), new Vector2(825, 198), 65),
        new Digit("Middle", new Vector3(-.001f, .003f, .096f), new Vector3(.07f, 0, .998f),
            Vector3.up, new Vector3(.031f, .027f, .023f), .0111f, .0024f,
            new Vector2(473, 566), new Vector2(494, 421), new Vector2(539, 261), new Vector2(583, 136), 68),
        new Digit("Outer", new Vector3(-.027f, 0, .087f), new Vector3(-.24f, 0, .971f),
            Vector3.up, new Vector3(.025f, .023f, .021f), .0103f, 0f,
            new Vector2(394, 615), new Vector2(341, 494), new Vector2(313, 364), new Vector2(321, 228), 66),
        new Digit("Thumb", new Vector3(.033f, -.004f, .052f), new Vector3(.68f, -.11f, .724f),
            new Vector3(.72f, .67f, -.48f), new Vector3(.023f, .018f, .012f), .0114f, .0008f,
            new Vector2(662, 795), new Vector2(732, 735), new Vector2(790, 672), new Vector2(838, 626), 63),
    };

    // The perimeter wraps the wrist, palm and knuckles. Long fingers overlap under the folds.
    static readonly Vector2[] PalmOutline =
    {
        new Vector2(-.022f, -.007f), new Vector2(-.023f, .022f), new Vector2(-.032f, .039f),
        new Vector2(-.042f, .058f), new Vector2(-.041f, .077f), new Vector2(-.037f, .091f),
        new Vector2(-.024f, .099f), new Vector2(-.013f, .095f), new Vector2(0, .104f),
        new Vector2(.014f, .099f), new Vector2(.029f, .102f), new Vector2(.038f, .092f),
        new Vector2(.033f, .071f), new Vector2(.047f, .061f), new Vector2(.045f, .049f),
        new Vector2(.028f, .032f), new Vector2(.024f, .018f), new Vector2(.023f, -.007f),
    };

    static readonly Vector2[] PalmInk =
    {
        new Vector2(398, 1236), new Vector2(403, 1039), new Vector2(391, 939),
        new Vector2(320, 814), new Vector2(298, 724), new Vector2(281, 643),
        new Vector2(339, 545), new Vector2(420, 551), new Vector2(470, 506),
        new Vector2(549, 540), new Vector2(630, 539), new Vector2(730, 518),
        new Vector2(675, 657), new Vector2(782, 637), new Vector2(809, 778),
        new Vector2(718, 935), new Vector2(679, 1040), new Vector2(674, 1236),
    };

    static readonly Vector2[] Section =
    {
        new Vector2(-1, 0), new Vector2(-.70f, .54f), new Vector2(-.12f, 1),
        new Vector2(.67f, .61f), new Vector2(1, 0), new Vector2(.69f, -.59f),
        new Vector2(.10f, -.88f), new Vector2(-.70f, -.64f),
    };

    public static void Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before building folded paper hand assets.");

        var ink = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Paper Hand Open.mat");
        var artwork = AssetImporter.GetAtPath(Folder + "Paper Hand Open.png") as TextureImporter;
        if (ink == null || artwork == null)
            throw new InvalidOperationException("Folded hands need the original Paper Hand Open artwork and material.");
        artwork.GetSourceTextureWidthAndHeight(out int width, out int height);

        BuildHand("Left", 1, ink, new Vector2(width, height));
        BuildHand("Right", -1, ink, new Vector2(width, height));
        AssetDatabase.SaveAssets();
    }

    static void BuildHand(string side, int mirror, Material material, Vector2 textureSize)
    {
        string name = "Folded Paper Hand " + side;
        string meshPath = Folder + name + " Meshes.asset";
        string prefabPath = Folder + name + ".prefab";
        var existing = AssetDatabase.LoadAllAssetsAtPath(meshPath).OfType<Mesh>().ToDictionary(mesh => mesh.name);
        // Unity imports the main mesh under the asset filename, while nested meshes retain their names.
        if (!existing.ContainsKey("Folded Palm") && AssetDatabase.LoadMainAssetAtPath(meshPath) is Mesh mainMesh)
            existing.Add("Folded Palm", mainMesh);

        // Refresh only the mesh data on an existing installation. Replacing the prefab from a new
        // hierarchy can reassign file IDs for repeated joint names and invalidate scene references.
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
        {
            SaveMesh(BuildPalm(mirror, textureSize), meshPath, existing);
            foreach (Digit digit in Digits)
                for (int index = 0; index < 3; index++)
                    SaveMesh(BuildPhalanx(digit, index, mirror, textureSize), meshPath, existing);
            return;
        }

        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, preview);

            var palm = Child(root.transform, "Palm", new Vector3(0, -.010f, .064f));
            palm.localRotation = Quaternion.identity;
            var jar = Child(root.transform, "Jar Grip", new Vector3(.014f * mirror, -.060f, .100f));
            jar.localRotation = Quaternion.LookRotation(Vector3.forward, mirror * Vector3.right);

            Mesh palmMesh = BuildPalm(mirror, textureSize);
            Render(Child(root.transform, "Folded Palm", Vector3.zero), SaveMesh(palmMesh, meshPath, existing), material);
            foreach (Digit digit in Digits)
                BuildDigit(root.transform, digit, mirror, textureSize, material, meshPath, existing);

            if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                throw new InvalidOperationException("Could not save the " + side.ToLowerInvariant() + " folded paper hand prefab.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    static void BuildDigit(Transform root, Digit digit, int mirror, Vector2 textureSize, Material material,
        string meshPath, Dictionary<string, Mesh> existing)
    {
        Transform joint = Child(root, digit.Name, Mirror(digit.Base, mirror));
        joint.localRotation = Quaternion.LookRotation(Mirror(digit.Forward, mirror), Mirror(digit.Up, mirror));
        for (int index = 0; index < 3; index++)
        {
            Mesh fold = BuildPhalanx(digit, index, mirror, textureSize);
            Render(Child(joint, "Folded Segment", Vector3.zero), SaveMesh(fold, meshPath, existing), material);

            string next = index == 0 ? "Middle Joint" : index == 1 ? "Tip Joint" : "Fingertip";
            joint = Child(joint, next, new Vector3(0, 0, digit.Lengths[index]));
        }
    }

    static Mesh BuildPalm(int mirror, Vector2 textureSize)
    {
        var geometry = new Geometry(textureSize);
        // A narrow creased ridge and sloped gussets give the palm a real side profile.
        var wrist = new Vector3(-.002f * mirror, .015f, .016f);
        var palm = new Vector3(.001f * mirror, .018f, .061f);
        var knuckle = new Vector3(-.002f * mirror, .014f, .086f);
        var underside = new Vector3(0, -.014f, .053f);
        Vector2 wristInk = new Vector2(529, 1050);
        Vector2 palmInk = new Vector2(520, 746);
        Vector2 knuckleInk = new Vector2(481, 621);
        Vector2 undersideInk = new Vector2(529, 806);

        for (int i = 0; i < PalmOutline.Length; i++)
        {
            int next = (i + 1) % PalmOutline.Length;
            Vector2 a = PalmOutline[i];
            Vector2 b = PalmOutline[next];
            float z = (a.y + b.y) * .5f;
            Vector3 ridge = z < .03f ? wrist : z < .072f ? palm : knuckle;
            Vector2 ridgeInk = z < .03f ? wristInk : z < .072f ? palmInk : knuckleInk;
            var edgeA = new Vector3(a.x * mirror, .0032f, a.y);
            var edgeB = new Vector3(b.x * mirror, .0032f, b.y);
            var underA = new Vector3(a.x * mirror * .96f, -.0067f, a.y);
            var underB = new Vector3(b.x * mirror * .96f, -.0067f, b.y);
            geometry.Triangle(edgeA, edgeB, ridge, PalmInk[i], PalmInk[next], ridgeInk, Vector3.up);
            geometry.Triangle(underA, underB, underside, PalmInk[i], PalmInk[next], undersideInk, Vector3.down);

            var normal = new Vector3((b.y - a.y) * -mirror, 0, b.x - a.x);
            geometry.Quad(edgeA, underA, underB, edgeB,
                new Vector2(414, 1040), new Vector2(428, 1040), new Vector2(428, 1190), new Vector2(414, 1190), normal);

            Vector2 after = PalmOutline[(next + 1) % PalmOutline.Length];
            float nextZ = (b.y + after.y) * .5f;
            Vector3 nextRidge = nextZ < .03f ? wrist : nextZ < .072f ? palm : knuckle;
            if (nextRidge != ridge)
            {
                Vector2 nextInk = nextZ < .03f ? wristInk : nextZ < .072f ? palmInk : knuckleInk;
                geometry.Triangle(edgeB, ridge, nextRidge, PalmInk[next], ridgeInk, nextInk, Vector3.up);
            }
        }

        return geometry.ToMesh("Folded Palm");
    }

    static Mesh BuildPhalanx(Digit digit, int index, int mirror, Vector2 textureSize)
    {
        var geometry = new Geometry(textureSize);
        float length = digit.Lengths[index];
        float[] z = { -.0036f, .0032f, length - .0042f, length + (index == 2 ? 0 : .0030f) };
        float[] width = { .67f, 1f, .88f, index == 2 ? .36f : .67f };
        float sectionWidth = digit.Width * (1 - index * .14f);
        float dorsalDepth = (index == 0 ? .012f : index == 1 ? .011f : .010f) + digit.RidgeHeight;
        float palmDepth = index == 0 ? .0075f : index == 1 ? .007f : .0065f;
        var rings = new Vector3[z.Length, Section.Length];
        var ink = new Vector2[z.Length, Section.Length];
        Vector2 start = digit.Ink[index];
        Vector2 end = digit.Ink[index + 1];
        Vector2 cross = new Vector2(start.y - end.y, end.x - start.x).normalized;
        for (int ring = 0; ring < z.Length; ring++)
        {
            float depthScale = ring == 0 || ring == z.Length - 1 ? .67f : 1f;
            Vector2 centerInk = Vector2.Lerp(start, end, z[ring] / length);
            for (int vertex = 0; vertex < Section.Length; vertex++)
            {
                Vector2 radial = Section[vertex];
                rings[ring, vertex] = new Vector3(radial.x * sectionWidth * width[ring] * mirror,
                    radial.y * (radial.y >= 0 ? dorsalDepth : palmDepth) * depthScale, z[ring]);
                ink[ring, vertex] = centerInk + cross * (radial.x * digit.InkWidth * width[ring] * 1.19f);
            }
        }

        for (int ring = 0; ring < z.Length - 1; ring++)
        {
            for (int vertex = 0; vertex < Section.Length; vertex++)
            {
                int next = (vertex + 1) % Section.Length;
                Vector2 radial = Section[vertex] + Section[next];
                var normal = new Vector3(radial.x * mirror, radial.y, 0);
                // The exposed lower side facets fold under the print, leaving a wide cream paper edge.
                if (vertex == 4 || vertex == Section.Length - 1)
                {
                    geometry.Quad(rings[ring, vertex], rings[ring + 1, vertex], rings[ring + 1, next], rings[ring, next],
                        EdgeInk(ring, 0), EdgeInk(ring + 1, 0), EdgeInk(ring + 1, 1), EdgeInk(ring, 1), normal);
                    continue;
                }
                geometry.Quad(rings[ring, vertex], rings[ring + 1, vertex], rings[ring + 1, next], rings[ring, next],
                    ink[ring, vertex], ink[ring + 1, vertex], ink[ring + 1, next], ink[ring, next], normal);
            }
        }

        Vector2 seamInk = new Vector2(421, 1080);
        for (int vertex = 0; vertex < Section.Length; vertex++)
        {
            int next = (vertex + 1) % Section.Length;
            geometry.Triangle(rings[0, vertex], rings[0, next], new Vector3(0, 0, z[0]),
                seamInk, seamInk, seamInk, Vector3.back);
            int last = z.Length - 1;
            geometry.Triangle(rings[last, vertex], rings[last, next], new Vector3(0, 0, z[last]),
                seamInk, seamInk, seamInk, Vector3.forward);
        }

        return geometry.ToMesh(digit.Name + " Segment " + (index + 1));
    }

    static Vector2 EdgeInk(int ring, int edge) => new Vector2(416f + edge * 23f, 1040f + ring * 50f);

    static Transform Child(Transform parent, string name, Vector3 position)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = position;
        return child;
    }

    static void Render(Transform target, Mesh mesh, Material material)
    {
        target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = target.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    static Mesh SaveMesh(Mesh mesh, string path, Dictionary<string, Mesh> existing)
    {
        if (existing.TryGetValue(mesh.name, out Mesh saved))
        {
            EditorUtility.CopySerialized(mesh, saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(mesh);
            return saved;
        }

        if (existing.Count == 0)
            AssetDatabase.CreateAsset(mesh, path);
        else
            AssetDatabase.AddObjectToAsset(mesh, path);
        existing.Add(mesh.name, mesh);
        return mesh;
    }

    static Vector3 Mirror(Vector3 vector, int mirror) => new Vector3(vector.x * mirror, vector.y, vector.z);

    sealed class Digit
    {
        public readonly string Name;
        public readonly Vector3 Base, Forward, Up, Lengths;
        public readonly float Width, InkWidth, RidgeHeight;
        public readonly Vector2[] Ink;

        public Digit(string name, Vector3 start, Vector3 forward, Vector3 up, Vector3 lengths,
            float width, float ridgeHeight, Vector2 inkRoot, Vector2 inkMiddle, Vector2 inkDistal, Vector2 inkTip,
            float inkWidth)
        {
            Name = name;
            Base = start;
            Forward = forward;
            Up = up;
            Lengths = lengths;
            Width = width;
            RidgeHeight = ridgeHeight;
            InkWidth = inkWidth;
            Ink = new[] { inkRoot, inkMiddle, inkDistal, inkTip };
        }
    }

    sealed class Geometry
    {
        readonly Vector2 textureSize;
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        public Geometry(Vector2 textureSize) => this.textureSize = textureSize;

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 pa, Vector2 pb, Vector2 pc, Vector2 pd,
            Vector3 normal)
        {
            Triangle(a, b, c, pa, pb, pc, normal);
            Triangle(a, c, d, pa, pc, pd, normal);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector2 pa, Vector2 pb, Vector2 pc, Vector3 normal)
        {
            int start = vertices.Count;
            vertices.AddRange(new[] { a, b, c });
            uv.AddRange(new[] { Address(pa), Address(pb), Address(pc) });
            bool outward = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0;
            triangles.AddRange(new[] { start, start + (outward ? 1 : 2), start + (outward ? 2 : 1) });
        }

        Vector2 Address(Vector2 pixel) => new Vector2(pixel.x / textureSize.x, 1 - pixel.y / textureSize.y);

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
