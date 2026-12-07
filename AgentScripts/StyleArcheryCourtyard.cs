using System;
using System.IO;
using System.Linq;
using ArcheryTrial;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Updates the existing A2 scene and its art assets. Does not build or recreate the courtyard.
public static class StyleArcheryCourtyard
{
    const string ScenePath = "Assets/Scenes/04_Archery_Trial.unity";
    const string Style = "Assets/BabelArtStyle/";
    const string Local = "Assets/ArcheryTrial/PaintStyle/";
    const string Courtyard = "Assets/ArcheryTrial/Courtyard/Materials/";

    public static object Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath ||
            scene.isDirty || SceneManager.sceneCount != 1)
            throw new InvalidOperationException("Open only the saved A2 courtyard in Edit Mode.");

        var trial = scene.GetRootGameObjects().Select(g => g.GetComponent<ArcheryTrialController>()).Single(c => c);
        var bow = trial.GetComponent<ArcheryBow>();
        var grip = bow.BowVisual.Find("Grip");
        var shaft = bow.PreviewArrow.Find("Shaft");
        var limbs = bow.BowVisual.Cast<Transform>().Where(t => t.name == "Recurved brass limb").ToArray();
        if (limbs.Any(t => t.childCount != 0 || t.GetComponents<Component>().Length != 3 ||
                           !t.GetComponent<MeshRenderer>() || !t.GetComponent<MeshFilter>()))
            throw new InvalidOperationException("A previous limb object now contains more than its visual.");
        if (Vector3.Distance(bow.UpperStringEnd.localPosition, new Vector3(0, .63f, -.08f)) > .001f ||
            Vector3.Distance(bow.LowerStringEnd.localPosition, new Vector3(0, -.63f, -.08f)) > .001f)
            throw new InvalidOperationException("Update the mesh's end rings to match the authored string anchors.");

        var paint = FindShader("Babel/Art/Painted Paper");
        var waterShader = FindShader("Babel/Art/Paper Water");
        var skyShader = FindShader("Babel/Village/Paper Night");
        var fibers = Texture("Painted fibers");
        var masonry = Texture("Running bond");
        var timber = Texture("Dry brushed timber");
        var ripples = Texture("Printed ripples");
        var palette = Texture("Painted palette", true);

        // The courtyard materials belong to A2. Update them in place so the scene keeps its asset references.
        Surface("Weathered sandstone", "AC8866", fibers, .77f);
        Surface("Pale carved sandstone", "DBC695", fibers, 1.05f);
        Surface("Babylon fired brick", "AD694F", masonry, .46f);
        Surface("Broken red brick", "BD7859", fibers, 1.36f);
        Surface("Deep lapis frieze", "365E72", fibers, .91f);
        Surface("Ancient ochre brass", "C68D49", fibers, 1.45f);
        Surface("Weathered scaffold timber", "674638", timber, .67f);
        Surface("Night garden leaves", "537556", fibers, 1.8f);
        Surface("Olive leaf edges", "8B9C61", fibers, 1.8f);
        Surface("Night silhouette", "233449", fibers, .62f);
        Surface("Sealed glyph gold", "563728", fibers, 1.23f);
        Surface("Restored language cyan", "56BFB2", fibers, 1.4f, new Color(.14f, .47f, .39f));
        Configure(trial.litBoardMaterial, paint, "7EDDAD", fibers, 1.2f, "402D28", new Color(.22f, 1.27f, .61f));

        var paletteMaterial = Material(Style + "Paper palette.mat", paint);
        Configure(paletteMaterial, paint, "FFFFFF", palette, 1f, "492D29");
        paletteMaterial.SetFloat("_UseMeshUV", 1);
        paletteMaterial.EnableKeyword("_PAPER_UV");
        paletteMaterial.SetFloat("_Cull", (float)CullMode.Off);

        var sky = Material(Style + "Paper twilight.mat", skyShader);
        sky.SetTexture("_Paper", fibers);
        sky.SetFloat("_Exposure", .77f);
        var stringInk = Material(Local + "Parchment fiber string.mat", paint);
        Configure(stringInk, paint, "E7CAA0", fibers, 1.3f, "58392D", new Color(.11f, .075f, .032f));
        stringInk.SetFloat("_Cull", (float)CullMode.Off);
        var flame = Material(Local + "Brushed ochre flame.mat", paint);
        Configure(flame, paint, "EC9851", fibers, 1.85f, "673F29", new Color(.64f, .23f, .045f));
        flame.SetFloat("_Cull", (float)CullMode.Off);
        var binding = Material(Local + "Amber seal ink.mat", paint);
        Configure(binding, paint, "D7A454", fibers, 1.25f, "65482C", new Color(.38f, .14f, .032f));

        Water("Courtyard rippling water", "315D64", "64988B", false);
        Water("Falling water", "548282", "A7C4AD", true);
        Water("Falling water 1", "548282", "A7C4AD", true);

        var bowMesh = StoreMesh(Local + "Ochre paper recurve.asset", MakeBow());
        var previewArrow = StoreMesh(Local + "Nocked paper arrow.asset", MakeArrow(bow.PreviewArrowLength));
        var flightArrow = StoreMesh(Local + "Flying paper arrow.asset", MakeArrow(0));
        SetVisual(grip, bowMesh, paletteMaterial);
        SetVisual(shaft, previewArrow, paletteMaterial);
        shaft.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var limb in limbs)
            Object.DestroyImmediate(limb.gameObject);
        bow.BowString.sharedMaterial = stringInk;

        var serializedTrial = new SerializedObject(trial);
        serializedTrial.FindProperty("arrowVisualMesh").objectReferenceValue = flightArrow;
        serializedTrial.FindProperty("arrowVisualMaterial").objectReferenceValue = paletteMaterial;
        serializedTrial.ApplyModifiedPropertiesWithoutUndo();

        var tablet = StoreMesh(Local + "Clipped paper tablet.asset", MakeTablet());
        foreach (var target in trial.targets)
            target.feedbackRenderer.GetComponent<MeshFilter>().sharedMesh = tablet;

        var reward = trial.GetComponentInChildren<ArcheryCourtyardReward>(true);
        foreach (var renderer in reward.sealedCage.GetComponentsInChildren<Renderer>(true))
            renderer.sharedMaterial = binding;
        foreach (var renderer in trial.GetComponentsInChildren<MeshRenderer>(true)
                     .Where(r => r.sharedMaterial && r.sharedMaterial.shader.name == "Babel/Stair Torch Flame"))
            renderer.sharedMaterial = flame;

        var banners = StoreMesh(Local + "Fringed courtyard banners.asset", MakeBanners());
        var hanger = trial.transform.Find("Fringed paper banners");
        if (!hanger)
        {
            hanger = new GameObject("Fringed paper banners", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            hanger.SetParent(trial.transform, false);
        }
        SetVisual(hanger, banners, paletteMaterial);

        var fragment = reward.rewardVisual.GetComponent<MeshFilter>();
        if (fragment)
            fragment.sharedMesh = StoreMesh(Local + "Folded language fragment.asset", MakeFragment());

        Lighting(trial.transform, bow.PlayerCamera, sky);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Could not save the A2 scene.");
        return new
        {
            scene = scene.path,
            isDirty = scene.isDirty,
            bowTriangles = bowMesh.triangles.Length / 3,
            arrowTriangles = flightArrow.triangles.Length / 3,
            bannersTriangles = banners.triangles.Length / 3,
            renderers = trial.GetComponentsInChildren<Renderer>(true).Length
        };

        void Surface(string name, string color, Texture2D paper, float scale, Color emission = default)
            => Configure(Load<Material>(Courtyard + name + ".mat"), paint, color, paper, scale, "58382B", emission);

        void Water(string name, string color, string highlight, bool vertical)
        {
            var material = Load<Material>(Courtyard + name + ".mat");
            material.shader = waterShader;
            material.renderQueue = -1;
            material.SetOverrideTag("RenderType", "");
            material.SetColor("_BaseColor", Pigment(color));
            material.SetColor("_FoamColor", Pigment(highlight));
            material.SetTexture("_BaseMap", ripples);
            material.SetTextureScale("_BaseMap", vertical ? new Vector2(1.2f, .91f) : new Vector2(.33f, .58f));
            material.SetFloat("_Vertical", vertical ? 1 : 0);
            material.SetFloat("_FlowSpeed", vertical ? -.29f : .14f);
            EditorUtility.SetDirty(material);
        }
    }

    static void Lighting(Transform root, Camera camera, Material sky)
    {
        foreach (var light in root.GetComponentsInChildren<Light>(true))
        {
            if (light.name == "Cool moon above open court")
            {
                light.color = Pigment("D3DEFF");
                light.intensity = 1.32f;
            }
            else if (light.name == "Amber fire pool")
            {
                light.color = Pigment("FFB579");
                light.intensity = 3.7f;
                light.range = 6.2f;
            }
            else if (light.name == "Language fragment light")
            {
                light.color = Pigment("89C5AC");
                light.intensity = 1.7f;
            }
        }

        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Pigment("8290A9");
        RenderSettings.ambientEquatorColor = Pigment("6D6771");
        RenderSettings.ambientGroundColor = Pigment("4F3E3A");
        RenderSettings.fogColor = Pigment("29374C");
        RenderSettings.fogDensity = .006f;
        camera.clearFlags = CameraClearFlags.Skybox;

        var path = Local + "Courtyard paper lighting.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (!profile)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var colors = profile.Add<ColorAdjustments>();
            AssetDatabase.AddObjectToAsset(colors, profile);
        }
        profile.TryGet(out ColorAdjustments grading);
        grading.postExposure.Override(.12f);
        grading.contrast.Override(3f);
        grading.saturation.Override(-4f);
        grading.colorFilter.Override(Pigment("FFF4E8"));
        EditorUtility.SetDirty(grading);
        EditorUtility.SetDirty(profile);

        var existing = root.Find("Courtyard paper color grading");
        var volume = existing ? existing.GetComponent<Volume>() : new GameObject("Courtyard paper color grading").AddComponent<Volume>();
        volume.transform.SetParent(root, false);
        volume.isGlobal = true;
        volume.sharedProfile = profile;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
    }

    static Color Pigment(string hex)
    {
        if (!ColorUtility.TryParseHtmlString("#" + hex, out var color))
            throw new ArgumentException(hex);
        return color;
    }

    static Shader FindShader(string name)
    {
        var shader = Shader.Find(name);
        if (!shader || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException($"Shader unavailable: {name}");
        return shader;
    }

    static T Load<T>(string path) where T : Object
        => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);

    static Texture2D Texture(string name, bool srgb = false)
    {
        var path = Style + "Textures/" + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.sRGBTexture != srgb || !importer.mipmapEnabled || importer.maxTextureSize != 512)
        {
            importer.sRGBTexture = srgb;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 512;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }
        return Load<Texture2D>(path);
    }

    static Material Material(string path, Shader shader)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    static void Configure(Material material, Shader shader, string color, Texture2D paper, float scale,
        string ink, Color emission = default)
    {
        material.shader = shader;
        material.renderQueue = -1;
        material.shaderKeywords = Array.Empty<string>();
        material.SetOverrideTag("RenderType", "");
        material.SetColor("_BaseColor", Pigment(color));
        material.SetColor("_SpecColor", Pigment(ink));
        material.SetTexture("_BaseMap", paper);
        material.SetTextureScale("_BaseMap", Vector2.one * scale);
        material.SetTextureOffset("_BaseMap", Vector2.zero);
        material.SetFloat("_Cull", (float)CullMode.Back);
        material.SetFloat("_UseEmission", emission.maxColorComponent > 0 ? 1f : 0f);
        material.SetColor("_EmissionColor", emission);
        if (emission.maxColorComponent > 0)
            material.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(material);
    }

    static Mesh StoreMesh(string path, Mesh source)
    {
        source.name = Path.GetFileNameWithoutExtension(path);
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh)
        {
            AssetDatabase.CreateAsset(source, path);
            return source;
        }
        EditorUtility.CopySerialized(source, mesh);
        Object.DestroyImmediate(source);
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static void SetVisual(Transform transform, Mesh mesh, Material material)
    {
        transform.localScale = Vector3.one;
        transform.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = transform.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    static Mesh MakeBow()
    {
        var mesh = new PaperMesh();
        int[] wood = { 2, 15, 1, 0, 3, 15, 2, 0 };
        for (int side = -1; side <= 1; side += 2)
        {
            var rings = new[]
            {
                Ring(0, .008f, .023f, .033f),
                Ring(.095f, .018f, .027f, .032f),
                Ring(.17f, .068f, .047f, .025f),
                Ring(.28f, .108f, .047f, .020f),
                Ring(.383f, .115f, .036f, .018f),
                Ring(.467f, .074f, .030f, .016f),
                Ring(.541f, .001f, .024f, .014f),
                Ring(.592f, -.095f, .017f, .012f),
                Ring(.630f, -.080f, .011f, .008f)
            };
            for (int i = 1; i < rings.Length; i++)
            {
                mesh.Join(rings[i - 1], rings[i], wood);
            }
            mesh.Cap(rings[^1], side * Vector3.up, 0);

            // Contrasting paper bindings surround the nocks.
            mesh.Join(Ring(.578f, -.070f, .022f, .016f), Ring(.594f, -.094f, .020f, .015f),
                new[] { 4, 4, 5, 4, 6, 5, 6, 5 });

            Vector3[] Ring(float y, float z, float width, float depth)
                => CrossSection(new Vector3(0, side * y, z), width, depth);
        }

        var gripStart = CrossSection(new Vector3(0, -.113f, .009f), .034f, .038f);
        var gripEnd = CrossSection(new Vector3(0, .114f, .013f), .034f, .038f);
        mesh.Join(gripStart, gripEnd, new[] { 4, 4, 5, 6, 5, 4, 5, 6 });
        mesh.Cap(gripStart, Vector3.down, 4);
        mesh.Cap(gripEnd, Vector3.up, 4);
        for (int i = 0; i < 8; i++)
        {
            float y = -.101f + i * .0275f;
            mesh.Join(Wrap(y), Wrap(y + .008f), new[] { 4, 5, 6, 4, 6, 5, 6, 4 });
        }
        for (int i = 0; i < 5; i++)
        {
            float x = -.027f + i * .012f;
            var top = new Vector3(x, -.105f, -.025f);
            var hem = new Vector3(x - .016f + i * .008f, -.196f - (i % 3) * .014f, -.071f - i * .004f);
            mesh.Panel(i % 2 == 0 ? 3 : 7, top, top + Vector3.right * .011f,
                hem + Vector3.right * .009f, hem);
        }
        return mesh.Build();

        Vector3[] Wrap(float y) => CrossSection(new Vector3(0, y, .011f), .036f, .04f)
            .Select(p => p + Vector3.up * (p.x * .26f + p.z * .12f)).ToArray();
    }

    static Mesh MakeArrow(float point)
    {
        var mesh = new PaperMesh();
        var rotation = Quaternion.Euler(90, 0, 0);
        Vector3[] ShaftRing(float z, float width, float depth) => CrossSection(Vector3.zero, width, depth)
            .Select(p => rotation * p + Vector3.forward * z).ToArray();

        var nock = ShaftRing(point - .60f, .008f, .007f);
        var neck = ShaftRing(point - .052f, .0065f, .0065f);
        mesh.Join(nock, neck, new[] { 1, 3, 2, 1, 11, 3, 2, 1 });
        mesh.Cap(nock, Vector3.back, 0);
        mesh.Join(ShaftRing(point - .599f, .0095f, .009f), ShaftRing(point - .582f, .0095f, .009f),
            new[] { 4, 5, 6, 4, 4, 5, 6, 4 });

        var ferrule = ShaftRing(point - .059f, .008f, .008f);
        var shoulders = ShaftRing(point - .039f, .018f, .008f);
        mesh.Join(ferrule, shoulders, new[] { 12, 4, 15, 4, 12, 4, 15, 4 });
        for (int i = 0; i < shoulders.Length; i++)
        {
            Vector3 a = shoulders[i];
            Vector3 b = shoulders[(i + 1) % shoulders.Length];
            mesh.Outward(i % 3 == 0 ? 11 : 4, Vector3.forward * (point - .033f), a, b, Vector3.forward * point);
        }

        for (int i = 0; i < 3; i++)
        {
            var up = Quaternion.AngleAxis(120f * i, Vector3.forward) * Vector3.up;
            Vector3 Feather(float height, float z) => up * height + Vector3.forward * (point + z);
            var root = Feather(.006f, -.568f);
            var crest = Feather(.030f, -.570f);
            var fold = Feather(.020f, -.511f);
            var front = Feather(.006f, -.471f);
            mesh.Panel(8, root, Feather(.031f, -.581f), crest);
            mesh.Panel(10, root, crest, fold);
            mesh.Panel(9, root, fold, Feather(.027f, -.519f), front);
            mesh.Panel(8, Feather(.008f, -.549f), Feather(.013f, -.524f), front);
        }
        return mesh.Build();
    }

    static Mesh MakeBanners()
    {
        var mesh = new PaperMesh();
        Banner(new Vector3(-4.34f, 4.49f, 7.6f), 13, 12, .94f, 1.78f, -1);
        Banner(new Vector3(4.36f, 4.51f, 7.62f), 9, 8, .96f, 1.87f, 1);
        Banner(new Vector3(-4.53f, 4.82f, 13.2f), 9, 8, .90f, 1.54f, -1);
        Banner(new Vector3(4.59f, 4.80f, 13.2f), 13, 12, .89f, 1.58f, 1);
        return mesh.Build();

        void Banner(Vector3 top, int cloth, int fold, float width, float height, int side)
        {
            Vector3 P(float x, float y, float relief = 0) =>
                top + new Vector3(width * x, -height * y, .43f * side * x + relief);
            float attach = side * (5.97f - Mathf.Abs(top.x)) / width;
            float rodEnd = side * .57f;
            Vector3 joint = top + new Vector3(width * attach, .13f, .25f);
            mesh.Panel(0, P(rodEnd, -.021f), joint + Vector3.up * .025f,
                joint - Vector3.up * .033f, P(rodEnd, .023f));

            mesh.Panel(0, P(-.62f, -.034f, -.008f), P(.64f, -.026f, -.008f),
                P(.65f, .022f, -.018f), P(-.61f, .023f, -.018f));

            mesh.Panel(0, P(-.51f, .01f), P(.51f, .02f), P(.46f, .87f),
                P(.14f, 1.01f), P(-.16f, 1.04f), P(-.47f, .92f));
            mesh.Panel(cloth, P(-.48f, .04f, -.017f), P(.05f, .042f, -.032f),
                P(.03f, .965f, -.052f), P(-.15f, 1.02f, -.015f), P(-.445f, .90f, -.017f));
            mesh.Panel(fold, P(.05f, .042f, -.032f), P(.48f, .05f, -.017f), P(.44f, .855f, -.017f),
                P(.14f, .985f, -.017f), P(.03f, .965f, -.052f));
            mesh.Panel(2, P(-.48f, .092f, -.048f), P(.476f, .105f, -.048f),
                P(.474f, .137f, -.06f), P(-.477f, .126f, -.056f));
            HemStripe(-.445f, .84f, -.148f, .963f);
            HemStripe(-.148f, .963f, .14f, .94f);
            HemStripe(.14f, .94f, .442f, .80f);

            for (int i = 0; i < 15; i++)
            {
                float x = -.443f + i * .060f;
                float hem = x < -.15f ? Mathf.Lerp(.90f, 1.014f, (x + .443f) / .293f)
                    : x < .14f ? Mathf.Lerp(1.014f, .984f, (x + .15f) / .29f)
                    : Mathf.Lerp(.984f, .86f, (x - .14f) / .3f);
                mesh.Panel(i % 4 == 0 ? 15 : 3, P(x, hem - .012f, -.033f), P(x + .044f, hem - .010f, -.03f),
                    P(x + .026f, hem + .052f + i % 3 * .016f, -.024f), P(x - .006f, hem + .042f, -.04f));
            }
            // A stepped gate and rosette are printed on the face of the cloth.
            StampedBand(-.31f, .31f, .51f, .63f);
            StampedBand(-.21f, .21f, .42f, .51f);
            StampedBand(-.105f, .106f, .35f, .42f);
            mesh.Panel(fold, P(-.072f, .64f, -.088f), P(-.072f, .51f, -.088f),
                P(0, .456f, -.093f), P(.072f, .51f, -.088f), P(.072f, .64f, -.088f));
            mesh.Panel(3, P(0, .204f, -.06f), P(.065f, .246f, -.06f),
                P(0, .288f, -.06f), P(-.065f, .246f, -.06f));

            void HemStripe(float x1, float y1, float x2, float y2)
                => mesh.Panel(2, P(x1, y1, -.066f), P(x2, y2, -.066f),
                    P(x2, y2 + .027f, -.066f), P(x1, y1 + .027f, -.066f));

            void StampedBand(float x1, float x2, float y1, float y2)
                => mesh.Panel(11, P(x1, y1, -.078f), P(x2, y1, -.078f),
                    P(x2, y2, -.078f), P(x1, y2, -.078f));
        }
    }

    static Mesh MakeTablet()
    {
        var outline = new[]
        {
            new Vector2(-.50f, -.38f), new Vector2(-.43f, -.50f), new Vector2(.36f, -.50f),
            new Vector2(.50f, -.43f), new Vector2(.50f, .39f), new Vector2(.40f, .47f),
            new Vector2(-.38f, .50f), new Vector2(-.50f, .42f)
        };
        var mesh = new PaperMesh();
        var front = outline.Select(p => new Vector3(p.x * .95f, p.y * .95f, -.50f)).ToArray();
        var side = outline.Select(p => new Vector3(p.x, p.y, -.32f)).ToArray();
        var back = outline.Select(p => new Vector3(p.x, p.y, .50f)).ToArray();
        mesh.Join(front, side, new[] { 0 });
        mesh.Join(side, back, new[] { 0 });
        mesh.Cap(front, Vector3.back, 0);
        mesh.Cap(back, Vector3.forward, 0);
        return mesh.Build();
    }

    static Mesh MakeFragment()
    {
        var mesh = new PaperMesh();
        var lower = CrossSection(new Vector3(.06f, -.29f, 0), .31f, .30f);
        var upper = CrossSection(new Vector3(-.04f, .23f, 0), .49f, .46f);
        var top = CrossSection(new Vector3(-.19f, .48f, .09f), .22f, .24f);
        var bottom = CrossSection(new Vector3(.18f, -.48f, -.05f), .12f, .17f);
        mesh.Join(bottom, lower, new[] { 0 });
        mesh.Join(lower, upper, new[] { 0 });
        mesh.Join(upper, top, new[] { 0 });
        mesh.Cap(bottom, Vector3.down, 0);
        mesh.Cap(top, Vector3.up, 0);
        return mesh.Build();
    }

    static Vector3[] CrossSection(Vector3 center, float width, float depth) => new[]
    {
        center + new Vector3(-width * .55f, 0, -depth), center + new Vector3(width * .55f, 0, -depth),
        center + new Vector3(width, 0, -depth * .54f), center + new Vector3(width, 0, depth * .54f),
        center + new Vector3(width * .55f, 0, depth), center + new Vector3(-width * .55f, 0, depth),
        center + new Vector3(-width, 0, depth * .54f), center + new Vector3(-width, 0, -depth * .54f)
    };

    sealed class PaperMesh
    {
        readonly System.Collections.Generic.List<Vector3> vertices = new();
        readonly System.Collections.Generic.List<Vector2> uv = new();
        readonly System.Collections.Generic.List<int> triangles = new();

        public void Join(Vector3[] start, Vector3[] end, int[] palette)
        {
            Vector3 center = (Center(start) + Center(end)) * .5f;
            for (int i = 0; i < start.Length; i++)
            {
                int j = (i + 1) % start.Length;
                Outward(palette[i % palette.Length], center, start[i], start[j], end[j], end[i]);
            }
        }

        public void Cap(Vector3[] corners, Vector3 outward, int pigment)
            => Outward(pigment, Center(corners) - outward, corners);

        public void Outward(int pigment, Vector3 inside, params Vector3[] corners)
        {
            var normal = Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]);
            if (Vector3.Dot(normal, Center(corners) - inside) < 0)
                Array.Reverse(corners);
            Panel(pigment, corners);
        }

        public void Panel(int pigment, params Vector3[] corners)
        {
            var u = (corners[1] - corners[0]).normalized;
            var normal = Vector3.Cross(u, corners[2] - corners[0]).normalized;
            var v = Vector3.Cross(normal, u);
            var projected = corners.Select(p => new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v))).ToArray();
            float minX = projected.Min(p => p.x), maxX = projected.Max(p => p.x);
            float minY = projected.Min(p => p.y), maxY = projected.Max(p => p.y);
            int start = vertices.Count;
            vertices.AddRange(corners);
            foreach (var point in projected)
                uv.Add(new Vector2(
                    (pigment % 4 + Mathf.Lerp(.09f, .91f, Mathf.InverseLerp(minX, maxX, point.x))) * .25f,
                    (pigment / 4 + Mathf.Lerp(.09f, .91f, Mathf.InverseLerp(minY, maxY, point.y))) * .25f));
            for (int i = 1; i < corners.Length - 1; i++)
                triangles.AddRange(new[] { start, start + i, start + i + 1 });
        }

        public Mesh Build()
        {
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Vector3 Center(Vector3[] corners) => corners.Aggregate(Vector3.zero, (sum, p) => sum + p) / corners.Length;
    }
}
