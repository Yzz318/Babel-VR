using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using BabelBlockout;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Scene-owned render optimization. Execute with Unity CLI script run.</summary>
public static class Optimize02Village
{
    const string ScenePath = "Assets/Scenes/02_Village_Blockout.unity";
    const string Folder = "Assets/BabelBlockout/Village/Optimized";
    const string PaletteFolder = "Assets/BabelArtStyle/VillageOptimized";
    const string ManifestPath = Folder + "/Sources.json";
    const string PipelinePath = Folder + "/Village_Forward_ThreeAdditional.asset";
    const string GeneratedName = "02 Village | combined static paper";
    const string ArtRoot = "02 VILLAGE | NIGHT ARRIVAL AT THE HANGING GARDENS";
    const int MaxTriangles = 30000;
    const int ShadowCascades = 1;
    const float ShadowDistance = 16;
    const string PaletteShader = "Babel/Art/Combined Painted Paper";
    const int AdditionalLights = 3; // Four pixel lights including the directional light.

    static readonly HashSet<string> ArtAreas = new HashSet<string>
    {
        "01 Expanded plaza and streets | 48 x 40u",
        "02 Mudbrick courtyard houses | flat roofs",
        "03 Royal hanging gardens | monumental palace",
        "04 Central village basin",
        "08 Outer walls and distant settlement",
        "09 Lush gardens | palms trees flowers and vines",
        "10 Palace and residential ornament",
        "11 Cascades pools and flowing channels",
        "13 Stair guiding torches | four paired beacons",
        "14 Construction works | timber scaffolds and supply yards",
        "16 Unfinished upper masonry | reference inspired brick shell",
        "17 Continuous second tier scaffold and exposed brick construction",
        "18 Village torch lighting | upper terraces and wall torches",
        "Paper Craft | stair nosings and basin laminations",
    };

    static readonly HashSet<string> NamedReferences = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Vestibule floor", "Cloud paper", "Ink subtitle backing", "Pool end",
    };

    [Serializable]
    sealed class Manifest
    {
        public string sourcePipeline;
        public string[] sources = Array.Empty<string>();
    }

    readonly struct State : IEquatable<State>
    {
        public readonly Material Material;
        public readonly bool UsesPalette;
        public readonly string MaterialKey;
        public readonly int Layer;
        public readonly uint LightLayers;
        public readonly ShadowCastingMode Shadows;
        public readonly bool ReceiveShadows;
        public readonly LightProbeUsage LightProbes;
        public readonly ReflectionProbeUsage ReflectionProbes;
        public readonly MotionVectorGenerationMode Motion;
        public readonly int SortingLayer;
        public readonly int SortingOrder;
        public readonly int Priority;
        public readonly bool Occlusion;
        public readonly bool StaticShadow;

        public State(MeshRenderer r, Material material)
        {
            Material = material;
            var texture = material.mainTexture;
            UsesPalette = texture && !material.IsKeywordEnabled("_PAPER_UV")
                && !material.IsKeywordEnabled("_PAPER_PROJECTED_COLOR") && !material.IsKeywordEnabled("_EMISSION");
            MaterialKey = UsesPalette ? Id(texture) + "_" + (int)material.GetFloat("_Cull") : Id(material);
            Layer = r.gameObject.layer;
            LightLayers = r.renderingLayerMask;
            Shadows = r.shadowCastingMode;
            ReceiveShadows = r.receiveShadows;
            LightProbes = r.lightProbeUsage;
            ReflectionProbes = r.reflectionProbeUsage;
            Motion = r.motionVectorGenerationMode;
            SortingLayer = r.sortingLayerID;
            SortingOrder = r.sortingOrder;
            Priority = r.rendererPriority;
            Occlusion = r.allowOcclusionWhenDynamic;
            StaticShadow = r.staticShadowCaster;
        }

        public void CopyTo(MeshRenderer r, Material material)
        {
            r.sharedMaterial = material;
            r.gameObject.layer = Layer;
            r.renderingLayerMask = LightLayers;
            r.shadowCastingMode = Shadows;
            r.receiveShadows = ReceiveShadows;
            r.lightProbeUsage = LightProbes;
            r.reflectionProbeUsage = ReflectionProbes;
            r.motionVectorGenerationMode = Motion;
            r.sortingLayerID = SortingLayer;
            r.sortingOrder = SortingOrder;
            r.rendererPriority = Priority;
            r.allowOcclusionWhenDynamic = Occlusion;
            r.staticShadowCaster = StaticShadow;
        }

        public string Key => string.Join("_", MaterialKey, Layer, LightLayers, Shadows, ReceiveShadows,
            LightProbes, ReflectionProbes, Motion, SortingLayer, SortingOrder, Priority, Occlusion, StaticShadow);

        public bool Equals(State other) => Key == other.Key;
        public override bool Equals(object other) => other is State state && Equals(state);
        public override int GetHashCode() => HashCode.Combine(MaterialKey, Layer, LightLayers, Shadows, SortingLayer, SortingOrder);
    }

    sealed class Source
    {
        public MeshRenderer Renderer;
        public Mesh Mesh;
        public State State;
        public Vector3Int Cell;
        public int Triangles;
        public string Id;
    }

    sealed class Chunk
    {
        public string Name;
        public Vector3 Origin;
        public State State;
        public Source[] Sources;
        public Mesh Mesh;
        public Material Material;
    }

    public static object Main(bool dryRun = true)
    {
        var scene = RequireVillage();
        var oldRoot = scene.GetRootGameObjects().SingleOrDefault(r => r.name == GeneratedName);
        var manifest = ReadManifest(oldRoot);
        var previousSources = new HashSet<string>(manifest.sources);
        var lighting = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MuseumSceneLighting>(true)).Single();
        var pipeline = GetOriginalPipeline(lighting, manifest);
        RequireForward(pipeline);

        var roots = scene.GetRootGameObjects().Where(r => r != oldRoot).ToArray();
        var all = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
        var references = GetReferencedObjects(all);
        var sourceList = all.Select(t => GetSource(t, references, previousSources)).Where(s => s != null).ToArray();
        var chunks = PlanChunks(sourceList);
        var merged = chunks.SelectMany(c => c.Sources).ToArray();

        var compatibility = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Renderer>(true))
            .Where(r => r.enabled && r.gameObject.activeInHierarchy || r is MeshRenderer && previousSources.Contains(Id(r)))
            .SelectMany(r => r.sharedMaterials);
        var canvasMaterials = roots.SelectMany(r => r.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
            .Where(g => g.isActiveAndEnabled).Select(g => g.material);
        var report = new
        {
            dryRun,
            candidates = sourceList.Length,
            merged = merged.Length,
            chunks = chunks.Count,
            minTris = chunks.Count == 0 ? 0 : chunks.Min(c => c.Sources.Sum(s => s.Triangles)),
            maxTris = chunks.Count == 0 ? 0 : chunks.Max(c => c.Sources.Sum(s => s.Triangles)),
            tris = merged.Sum(s => s.Triangles),
            alreadyDisabled = previousSources.Count,
            otherScenePipelineUsers = Directory.GetFiles("Assets/Scenes", "*.unity")
                .Where(path => path != ScenePath && AssetDatabase.GetDependencies(path).Contains(AssetDatabase.GetAssetPath(pipeline)))
                .Select(Path.GetFileName).ToArray(),
            shaderCompatibility = DescribeShaders(compatibility.Concat(canvasMaterials))
        };

        if (dryRun)
            return report;

        if (chunks.Count == 0)
            throw new InvalidOperationException("No approved static paper chunks found.");
        var baked = new Dictionary<(Mesh, Material), Mesh>();
        try
        {
            foreach (var chunk in chunks)
                chunk.Mesh = BuildMesh(chunk, baked);
        }
        finally
        {
            foreach (var mesh in baked.Values)
                Object.DestroyImmediate(mesh);
        }

        WriteAssetsAndScene(scene, oldRoot, lighting, pipeline, previousSources, chunks, merged);
        return report;
    }

    // Restore first if changing the authored on/off state of an already combined renderer.
    public static object Restore()
    {
        var scene = RequireVillage();
        var root = scene.GetRootGameObjects().SingleOrDefault(r => r.name == GeneratedName);
        if (!root)
            return new { restored = 0 };

        var manifest = ReadManifest(root);
        var lighting = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MuseumSceneLighting>(true)).Single();
        var pipeline = GetOriginalPipeline(lighting, manifest);
        int restored = SetSourceState(manifest.sources, true);

        Undo.DestroyObjectImmediate(root);
        SetPipeline(lighting, pipeline);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Could not save the restored village.");
        return new { restored };
    }

    static Scene RequireVillage()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath ||
            SceneManager.sceneCount != 1 || scene.isDirty)
            throw new InvalidOperationException("Open the saved 02_Village_Blockout scene alone in Edit Mode.");
        return scene;
    }

    static Manifest ReadManifest(GameObject oldRoot)
    {
        if (!oldRoot)
            return new Manifest();
        if (!File.Exists(ManifestPath))
            throw new FileNotFoundException("Combined root exists but its source manifest is missing.", ManifestPath);
        var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
        if (manifest?.sources == null || string.IsNullOrEmpty(manifest.sourcePipeline))
            throw new InvalidDataException("Invalid combined render source manifest.");
        return manifest;
    }

    static UniversalRenderPipelineAsset GetOriginalPipeline(MuseumSceneLighting lighting, Manifest manifest)
    {
        var pipeline = AssetDatabase.GetAssetPath(lighting.museumPipeline) == PipelinePath
            ? AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(manifest.sourcePipeline)
            : lighting.museumPipeline as UniversalRenderPipelineAsset;
        if (!pipeline)
            throw new InvalidOperationException("The source village URP asset was not found.");
        return pipeline;
    }

    static void RequireForward(UniversalRenderPipelineAsset pipeline)
    {
        var data = pipeline.rendererDataList.ToArray().OfType<UniversalRendererData>().ToArray();
        if (data.Length == 0 || data.Any(d => d.renderingMode != RenderingMode.Forward)
            || pipeline.additionalLightsRenderingMode != LightRenderingMode.PerPixel)
            throw new InvalidOperationException("Expected the authored URP Forward per-pixel lighting setup.");
    }

    static HashSet<Transform> GetReferencedObjects(Transform[] all)
    {
        var referenced = new HashSet<Transform>();
        foreach (var component in all.SelectMany(t => t.GetComponents<Component>()))
        {
            // Transform has built-in parent and children references for every object.
            if (!component || component is Transform)
                continue;
            using var serialized = new SerializedObject(component);
            using var property = serialized.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference
                    || property.propertyPath == "m_GameObject")
                    continue;
                var value = property.objectReferenceValue;
                var target = value is GameObject go ? go.transform : (value as Component)?.transform;
                if (target && !EditorUtility.IsPersistent(target))
                    referenced.Add(target);
            }
        }
        return referenced;
    }

    static Source GetSource(Transform t, HashSet<Transform> references, HashSet<string> previous)
    {
        if (!t.gameObject.activeInHierarchy || t.root.name != ArtRoot
            || !t.TryGetComponent(out MeshRenderer r) || !t.TryGetComponent(out MeshFilter filter))
            return null;
        string id = Id(r);
        if ((!r.enabled && !previous.Contains(id)) || r.forceRenderingOff || r.HasPropertyBlock()
            || r.probeAnchor || r.lightProbeProxyVolumeOverride || r.additionalVertexStreams
            || (r.lightmapIndex >= 0 && r.lightmapIndex < 65534)
            || t.localToWorldMatrix.determinant <= 0 || r.bounds.size.magnitude > 25f)
            return null;

        // A control component or referenced hierarchy can move, hide, animate or replace any child.
        for (var ancestor = t; ancestor != null; ancestor = ancestor.parent)
        {
            if (references.Contains(ancestor) || NamedReferences.Contains(ancestor.name)
                || ancestor.name.IndexOf("trial portal", StringComparison.OrdinalIgnoreCase) >= 0
                || ancestor.GetComponents<Component>().Any(c => !c || !(c is Transform || c is MeshFilter
                    || c is MeshRenderer || c is Collider)))
                return null;
        }

        var area = t;
        while (area.parent != t.root && area.parent != null)
            area = area.parent;
        if (!ArtAreas.Contains(area.name))
            return null;

        var mesh = filter.sharedMesh;
        var materials = r.sharedMaterials;
        if (!mesh || !mesh.isReadable || mesh.subMeshCount != 1 || mesh.GetTopology(0) != MeshTopology.Triangles
            || materials.Length != 1 || !materials[0] || materials[0].shader.name != "Babel/Art/Painted Paper"
            || materials[0].renderQueue != (int)RenderQueue.Geometry)
            return null;

        int triangles = (int)mesh.GetIndexCount(0) / 3;
        if (triangles == 0 || triangles > MaxTriangles)
            return null;

        var p = r.bounds.center;
        return new Source
        {
            Id = id, Renderer = r, Mesh = mesh, Triangles = triangles, State = new State(r, materials[0]),
            Cell = new Vector3Int(Mathf.FloorToInt((p.x + 8) / 16), Mathf.FloorToInt((p.y + 5) / 10), Mathf.FloorToInt((p.z + 8) / 16))
        };
    }

    static List<Chunk> PlanChunks(IEnumerable<Source> sources)
    {
        var chunks = new List<Chunk>();
        foreach (var group in sources.GroupBy(s => (s.State, s.Cell)).OrderBy(g => g.Key.Cell.x)
            .ThenBy(g => g.Key.Cell.y).ThenBy(g => g.Key.Cell.z).ThenBy(g => g.Key.State.Key, StringComparer.Ordinal))
        {
            var (state, cell) = group.Key;
            var partition = new List<Source>();
            int triangles = 0;
            int part = 0;
            void AddChunk()
            {
                if (partition.Count > 1)
                {
                    string key = $"{cell.x}_{cell.y}_{cell.z}_{part}_{StableHash(state.Key)}";
                    chunks.Add(new Chunk
                    {
                        Name = "Paper_" + key, Origin = new Vector3(cell.x * 16, cell.y * 10, cell.z * 16),
                        State = state, Sources = partition.ToArray()
                    });
                }
                partition.Clear();
                triangles = 0;
                part++;
            }

            foreach (var source in group.OrderBy(s => s.Id, StringComparer.Ordinal))
            {
                if (triangles + source.Triangles > MaxTriangles)
                    AddChunk();
                partition.Add(source);
                triangles += source.Triangles;
            }
            AddChunk();
        }
        return chunks;
    }

    static Mesh WithPalette(Source source, Dictionary<(Mesh, Material), Mesh> cache)
    {
        var material = source.State.Material;
        if (cache.TryGetValue((source.Mesh, material), out var baked))
            return baked;

        baked = Object.Instantiate(source.Mesh);
        Color pigment = material.GetColor("_BaseColor");
        Color ink = material.GetColor("_SpecColor");
        if (QualitySettings.activeColorSpace == ColorSpace.Linear)
        {
            pigment = pigment.linear;
            ink = ink.linear;
        }

        var scale = material.mainTextureScale;
        var offset = material.mainTextureOffset;
        int count = baked.vertexCount;
        baked.SetUVs(4, Enumerable.Repeat((Vector4)pigment, count).ToList());
        baked.SetUVs(5, Enumerable.Repeat((Vector4)ink, count).ToList());
        baked.SetUVs(6, Enumerable.Repeat(new Vector4(scale.x, scale.y, offset.x, offset.y), count).ToList());
        cache.Add((source.Mesh, material), baked);
        return baked;
    }

    static Mesh BuildMesh(Chunk chunk, Dictionary<(Mesh, Material), Mesh> baked)
    {
        var local = Matrix4x4.Translate(-chunk.Origin);
        var inputs = chunk.Sources.Select(s => new CombineInstance
        {
            mesh = s.State.UsesPalette ? WithPalette(s, baked) : s.Mesh, subMeshIndex = 0, transform = local * s.Renderer.localToWorldMatrix
        }).ToArray();
        var mesh = new Mesh { name = chunk.Name };
        if (chunk.Sources.Sum(s => s.Mesh.vertexCount) > ushort.MaxValue)
            mesh.indexFormat = IndexFormat.UInt32;
        mesh.CombineMeshes(inputs, true, true, false);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void WriteAssetsAndScene(Scene scene, GameObject oldRoot, MuseumSceneLighting lighting,
        UniversalRenderPipelineAsset originalPipeline, HashSet<string> previous, List<Chunk> chunks, Source[] merged)
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder(Path.GetDirectoryName(Folder), Path.GetFileName(Folder));

        if (!AssetDatabase.IsValidFolder(PaletteFolder))
            AssetDatabase.CreateFolder(Path.GetDirectoryName(PaletteFolder), Path.GetFileName(PaletteFolder));

        var sourceIds = merged.Select(s => s.Id).ToHashSet();
        var shader = Shader.Find(PaletteShader);
        if (!shader || !shader.isSupported)
            throw new InvalidOperationException("The combined painted paper shader is unavailable.");
        var paletteMaterials = new Dictionary<string, Material>();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var chunk in chunks)
            {
                chunk.Mesh = SaveAsset(chunk.Mesh, Folder + "/" + chunk.Name + ".asset");
                chunk.Material = chunk.State.Material;
                if (!chunk.State.UsesPalette)
                    continue;
                string key = chunk.State.MaterialKey;
                if (!paletteMaterials.TryGetValue(key, out var palette))
                {
                    string name = "Pigment_" + StableHash(key);
                    palette = new Material(shader) { name = name, mainTexture = chunk.State.Material.mainTexture };
                    palette.SetFloat("_Cull", chunk.State.Material.GetFloat("_Cull"));
                    palette = SaveAsset(palette, PaletteFolder + "/" + name + ".mat");
                    paletteMaterials.Add(key, palette);
                }
                chunk.Material = palette;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }

        var profile = Object.Instantiate(originalPipeline);
        profile.name = Path.GetFileNameWithoutExtension(PipelinePath);
        profile.maxAdditionalLightsCount = AdditionalLights;
        profile.shadowCascadeCount = ShadowCascades;
        profile.shadowDistance = ShadowDistance;
        profile = SaveAsset(profile, PipelinePath);
        foreach (var chunk in chunks)
            AssetDatabase.SaveAssetIfDirty(chunk.Mesh);
        foreach (var palette in paletteMaterials.Values)
            AssetDatabase.SaveAssetIfDirty(palette);
        AssetDatabase.SaveAssetIfDirty(profile);

        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Optimize static paper in village");
        try
        {
            var root = oldRoot;
            if (!root)
            {
                root = new GameObject(GeneratedName);
                Undo.RegisterCreatedObjectUndo(root, "Create combined village meshes");
            }

            var existing = root.transform.Cast<Transform>().ToDictionary(t => t.name, t => t.gameObject);
            foreach (var chunk in chunks)
            {
                if (!existing.Remove(chunk.Name, out var child))
                {
                    child = new GameObject(chunk.Name);
                    child.transform.SetParent(root.transform, false);
                    child.AddComponent<MeshFilter>();
                    child.AddComponent<MeshRenderer>();
                    Undo.RegisterCreatedObjectUndo(child, "Create combined village chunk");
                }

                var filter = child.GetComponent<MeshFilter>();
                var renderer = child.GetComponent<MeshRenderer>();
                Undo.RecordObjects(new Object[] { child, child.transform, filter, renderer }, "Update combined village chunk");
                child.transform.position = chunk.Origin;
                filter.sharedMesh = chunk.Mesh;
                chunk.State.CopyTo(renderer, chunk.Material);
            }
            foreach (var obsolete in existing.Values)
                Undo.DestroyObjectImmediate(obsolete);
            SetSourceState(previous.Except(sourceIds), true);
            SetSourceState(sourceIds, false);
            SetPipeline(lighting, profile);

            var manifest = new Manifest
            {
                sourcePipeline = AssetDatabase.GetAssetPath(originalPipeline),
                sources = sourceIds.OrderBy(id => id, StringComparer.Ordinal).ToArray()
            };
            File.WriteAllText(ManifestPath, JsonUtility.ToJson(manifest, true) + "\n");
            AssetDatabase.ImportAsset(ManifestPath);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the optimized village.");
            Undo.CollapseUndoOperations(undo);
        }
        catch
        {
            Undo.RevertAllDownToGroup(undo);
            throw;
        }
    }

    static T SaveAsset<T>(T value, string path) where T : Object
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing)
        {
            EditorUtility.CopySerialized(value, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(value);
            return existing;
        }
        AssetDatabase.CreateAsset(value, path);
        return value;
    }

    static void SetPipeline(MuseumSceneLighting lighting, UniversalRenderPipelineAsset profile)
    {
        if (lighting.museumPipeline == profile)
            return;
        Undo.RecordObject(lighting, "Assign scene-owned village lighting budget");
        bool enabled = lighting.enabled;
        if (enabled)
            lighting.enabled = false;
        lighting.museumPipeline = profile;
        lighting.enabled = enabled;
        EditorUtility.SetDirty(lighting);
    }

    static int SetSourceState(IEnumerable<string> ids, bool enabled)
    {
        int changed = 0;
        foreach (string id in ids)
        {
            if (!GlobalObjectId.TryParse(id, out var key)
                || !(GlobalObjectId.GlobalObjectIdentifierToObjectSlow(key) is MeshRenderer renderer)
                || renderer.enabled == enabled)
                continue;
            Undo.RecordObject(renderer, "Set original village renderer");
            renderer.enabled = enabled;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            changed++;
        }
        return changed;
    }

    static object[] DescribeShaders(IEnumerable<Material> all)
    {
        var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var type = typeof(ShaderUtil);
        var code = type.GetMethod("GetSRPBatcherCompatibilityCode", flags);
        var reason = type.GetMethod("GetSRPBatcherCompatibilityIssueReason", flags);
        return all.Where(m => m && m.shader).Distinct().GroupBy(m => m.shader).OrderBy(g => g.Key.name)
            .Select(g =>
            {
                var args = new object[] { g.Key, 0 };
                int result = (int)code.Invoke(null, args);
                return (object)new
                {
                    shader = g.Key.name, materials = g.Count(), compatible = result == 0,
                    issue = result == 0 ? null : reason.Invoke(null, new object[] { g.Key, 0, result })
                };
            }).ToArray();
    }

    static string Id(Object obj) => GlobalObjectId.GetGlobalObjectIdSlow(obj).ToString();

    static string StableHash(string key)
    {
        using var hash = SHA256.Create();
        return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(key)), 0, 8).Replace("-", "");
    }
}
