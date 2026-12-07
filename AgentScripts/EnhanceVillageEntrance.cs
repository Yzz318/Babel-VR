using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Object = UnityEngine.Object;

// Run in the open village with `unity command script run`.
// Extends the existing doorway; never rebuilds the palace or XR rig.
public static class EnhanceVillageEntrance
{
    const string ScenePath = "Assets/Scenes/02_Village_Blockout.unity";
    const string Folder = "Assets/BabelBlockout/Village/EntranceGuidance/";
    const string RootName = "12 Entrance invitation | warm vestibule";
    static Transform root;
    static Material stone, blue, gold, glow;

    static Transform[] Transforms() => UnityEngine.SceneManagement.SceneManager.GetActiveScene()
        .GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
    static Transform Find(string name) => Transforms().Single(t => t.name == name);

    public static object Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || EditorApplication.isCompiling || scene.path != ScenePath)
            throw new Exception("Requires the idle village scene.");
        if (scene.isDirty) throw new Exception("Scene has unsaved changes; preserve them before applying.");
        if (Transforms().Any(t => t.name == RootName)) throw new Exception("Entrance already enhanced.");
        var door = Find("Next interior warm doorway");
        var wall = Find("03 connection rear wall");
        var steps = Find("Broad central ceremonial stair").GetComponentsInChildren<Collider>()
            .Where(c => c.name == "Processional step").OrderBy(c => c.bounds.center.z).ToArray();
        if (steps.Length != 48) throw new Exception("Unexpected stair layout.");
        Directory.CreateDirectory(Folder + "Materials");
        Directory.CreateDirectory("Design/Babel_Blockout/DoorGuidance");
        var backup = "Design/Babel_Blockout/DoorGuidance/02_Village_BeforeEntranceInvitation.unity";
        if (File.Exists(backup)) throw new Exception("Backup already exists; do not overwrite.");
        if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new Exception("Backup failed.");
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Invite players to royal entrance");
        try
        {
            root = new GameObject(RootName).transform;
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Entrance guidance");
            root.SetParent(door.parent.parent, false);
            stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Cream limestone.mat");
            blue = AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Lapis blue glazed brick.mat");
            gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Ochre gold inlay.mat");
            if (stone == null || blue == null || gold == null) throw new Exception("Palace materials missing.");
            glow = Material("Quiet amber inlay", Shader.Find("Babel/Guiding Amber Glow"), new Color(1.5f, .71f, .18f));
            glow.SetFloat("_Pulse", .025f);
            // Keep the original objects and references, while opening the blocked passage.
            Undo.RecordObject(door.GetComponent<Renderer>(), "Open doorway view");
            door.GetComponent<Renderer>().enabled = false;
            Undo.RecordObject(wall.gameObject, "Open rear wall");
            wall.gameObject.SetActive(false);
            Vestibule();
            Lighting();
            Undo.CollapseUndoOperations(undo);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Scene save failed.");
            return new { scene = scene.path, backup, approach = "Existing basin and paving retained; no guide lines", stairSteps = steps.Length,
                entrance = "Open walk-in vestibule with lit lapis floral relief", saved = true };
        }
        catch { Undo.RevertAllDownToGroup(undo); throw; }
    }

    static Material Material(string name, Shader shader, Color color)
    {
        if (shader == null) throw new Exception("Required shader missing: " + name);
        string location = Folder + "Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(location);
        if (material == null) { material = new Material(shader) { name = name }; AssetDatabase.CreateAsset(material, location); }
        else Undo.RecordObject(material, name);
        material.SetColor(shader.name == "Babel/Guiding Amber Glow" ? "_Color" : "_BaseColor", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    static GameObject Box(string name, Vector3 position, Vector3 size, Material material, bool collision = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(root, false);
        go.transform.position = position;
        go.transform.localScale = size;
        var renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        if (!collision) { Object.DestroyImmediate(go.GetComponent<Collider>()); renderer.shadowCastingMode = ShadowCastingMode.Off; }
        return go;
    }

    static void Vestibule()
    {
        // Recreate only the jambs/header, preserving the original rear wall dimensions.
        for (int side = -1; side <= 1; side += 2)
        {
            Box("Rear doorway stone jamb", new Vector3(side * 2.25f, 11.4f, 24.35f), new Vector3(.9f, 8, .2f), stone, true);
            Box("Vestibule side wall", new Vector3(side * 2.6f, 10.7f, 27.65f), new Vector3(.2f, 6.45f, 6.8f), stone, true);
            Box("Recessed lapis wall panel", new Vector3(side * 2.48f, 10.6f, 27.8f), new Vector3(.025f, 4.8f, 4.8f), blue);
            Box("Interior gold pilaster", new Vector3(side * 1.65f, 10.0f, 30.72f), new Vector3(.16f, 5, .2f), gold);
        }
        Box("Rear doorway stone header", new Vector3(0, 14.15f, 24.35f), new Vector3(3.6f, 2.5f, .2f), stone, true);
        var floor=Box("Vestibule floor", new Vector3(0, 7.35f, 27.65f), new Vector3(5.4f, .25f, 6.8f), stone, true);
        ConfigureTeleportFloor(floor);
        Box("Vestibule ceiling", new Vector3(0, 13.82f, 27.65f), new Vector3(5.4f, .2f, 6.8f), stone, true);
        Box("Vestibule end wall", new Vector3(0, 10.7f, 31.05f), new Vector3(5.4f, 6.45f, .2f), stone, true);
        Box("Lapis botanical relief background", new Vector3(0, 10.2f, 30.92f), new Vector3(3.2f, 4.8f, .04f), blue);
        Box("Relief lower gold course", new Vector3(0, 7.86f, 30.8f), new Vector3(3.3f, .12f, .1f), gold);
        Box("Relief upper gold course", new Vector3(0, 12.56f, 30.8f), new Vector3(3.3f, .12f, .1f), gold);
        // Eight-petal rosette repeats the palace's existing floral ornament language.
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4;
            var petal = Box("Golden botanical relief petal", new Vector3(Mathf.Sin(a) * .67f, 10.55f + Mathf.Cos(a) * .67f, 30.77f), new Vector3(.21f, .68f, .14f), gold);
            petal.transform.rotation = Quaternion.Euler(0, 0, -i * 45);
        }
        Box("Botanical relief amber center", new Vector3(0, 10.55f, 30.67f), new Vector3(.32f, .32f, .10f), glow)
            .transform.rotation = Quaternion.Euler(0, 0, 45);
        for (int side = -1; side <= 1; side += 2)
        {
            Box("Interior lantern bracket", new Vector3(side * 1.4f, 11.5f, 27.3f), new Vector3(.2f, .12f, .55f), gold);
            Box("Interior amber lantern", new Vector3(side * 1.4f, 11.15f, 27.1f), new Vector3(.22f, .55f, .22f), glow);
        }
    }

    static Light AddLight(string name, Vector3 position, Vector3 target, float intensity, float range, float angle=70)
    {
        var go=new GameObject(name);go.transform.SetParent(root,false);go.transform.position=position;go.transform.LookAt(target);
        var light=go.AddComponent<Light>();light.type=LightType.Spot;light.color=new Color(1,.69f,.34f);
        light.intensity=intensity;light.range=range;light.spotAngle=angle;light.innerSpotAngle=angle*.6f;light.shadows=LightShadows.None;
        return light;
    }

    static void Lighting()
    {
        var spill=Find("Door light spilling onto stair landing").GetComponent<Light>();
        Undo.RecordObjects(new Object[]{spill,spill.transform},"Extend entrance light onto stairs");
        // Place outside the arch: the old light was behind its soffit, hiding the spill.
        spill.transform.position=new Vector3(0,11.9f,18.95f);spill.transform.LookAt(new Vector3(0,5.6f,11.8f));
        spill.intensity=105;spill.range=23;spill.spotAngle=67;spill.innerSpotAngle=40;
        AddLight("Warm invitation across lower stair",new Vector3(0,8.5f,12.9f),new Vector3(0,1.2f,4.0f),70,18,70);
        AddLight("Warm stair riser bounce",new Vector3(0,3.4f,-.6f),new Vector3(0,5.3f,10),48,26,115).innerSpotAngle=15;
        AddLight("Vestibule relief warm wash",new Vector3(0,12.7f,26.3f),new Vector3(0,10.2f,30.8f),62,9,64);
        AddLight("Vestibule threshold bounce",new Vector3(0,12.0f,27.2f),new Vector3(0,7.48f,24.0f),38,10,85);
        foreach(var l in Transforms().Select(t=>t.GetComponent<Light>()).Where(l=>l!=null&&l.name=="Amber beacon light"&&l.transform.position.y>15))
        {Undo.RecordObject(l,"Reduce competing upper lights");l.intensity=9.5f;}
    }

    static void ConfigureTeleportFloor(GameObject floor)
    {
        var source=Find("Royal gate floor").GetComponent<TeleportationArea>();
        if(source==null) throw new Exception("Original XR floor configuration missing.");
        var area=floor.GetComponent<TeleportationArea>();
        if(area==null) area=Undo.AddComponent<TeleportationArea>(floor);
        Undo.RecordObject(area,"Preserve XR teleport destination");
        area.colliders.Clear();area.colliders.Add(floor.GetComponent<Collider>());
        area.interactionManager=source.interactionManager;
        area.interactionLayers=source.interactionLayers;
        area.teleportationProvider=source.teleportationProvider;
        area.matchOrientation=source.matchOrientation;
        area.filterSelectionByHitNormal=source.filterSelectionByHitNormal;
        area.upNormalToleranceDegrees=source.upNormalToleranceDegrees;
        EditorUtility.SetDirty(area);
    }

    public static object RemoveGuideLines()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||scene.path!=ScenePath||scene.isDirty)
            throw new Exception("Requires the saved village in Edit Mode.");
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Remove entrance guide lines");
        var targets=Transforms().Where(t=>t.name=="Processional gold paving | basin bypass to doorway"
            ||t.name=="Soft amber route inlays"||t.name=="Vestibule floor gold inlay").ToArray();
        foreach(var target in targets)Undo.DestroyObjectImmediate(target.gameObject);
        var oldRoot=Transforms().FirstOrDefault(t=>t.name=="12 Entrance invitation | paths and warm vestibule");
        if(oldRoot!=null){Undo.RecordObject(oldRoot.gameObject,"Rename entrance group");oldRoot.name=RootName;}
        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return new{removedObjects=targets.Length,guideLinesRemaining=0,saved=true};
    }

    // Finishing pass after inspecting the first render; also useful for the saved scene.
    public static object Finish()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||scene.path!=ScenePath)throw new Exception("Requires village Edit Mode.");
        root=Find(RootName);
        if(!Transforms().Any(t=>t.name=="Warm stair riser bounce"))
            AddLight("Warm stair riser bounce",new Vector3(0,3.4f,-.6f),new Vector3(0,5.3f,10),48,26,115);
        var bounce=Find("Warm stair riser bounce").GetComponent<Light>();Undo.RecordObject(bounce,"Soften stair bounce");
        bounce.intensity=48;bounce.range=26;bounce.spotAngle=115;bounce.innerSpotAngle=15;
        ConfigureTeleportFloor(Find("Vestibule floor").gameObject);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return new {saved=true,teleportFloor=true};
    }

    public static object Capture()
    {
        string output=Path.GetFullPath("Design/Babel_Blockout/DoorGuidance");Directory.CreateDirectory(output);
        var camera=Object.FindObjectsByType<Camera>().First(c=>c.enabled&&c.gameObject.activeInHierarchy);
        SaveView(camera,output+"/After.png");
        var go=new GameObject("Temporary entrance inspection camera");var close=go.AddComponent<Camera>();
        close.CopyFrom(camera);close.enabled=false;
        var data=close.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;data.allowXRRendering=false;
        try
        {
            close.transform.position=new Vector3(0,9.1f,19.0f);close.transform.LookAt(new Vector3(0,10.2f,29.4f));
            SaveView(close,output+"/Vestibule.png");
            close.transform.position=new Vector3(0,1.65f,-10.6f);close.transform.LookAt(new Vector3(0,6.5f,13));
            SaveView(close,output+"/Approach.png");
        }
        finally {Object.DestroyImmediate(go);}
        return new{output,views=new[]{"After.png","Vestibule.png","Approach.png"}};
    }

    static void SaveView(Camera camera,string filename)
    {
        var rt=RenderTexture.GetTemporary(1454,662,24,RenderTextureFormat.ARGB32);
        var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;float oldAspect=camera.aspect;
        var texture=new Texture2D(1454,662,TextureFormat.RGB24,false);
        try {camera.aspect=1454f/662;camera.targetTexture=rt;camera.Render();camera.Render();RenderTexture.active=rt;
            texture.ReadPixels(new Rect(0,0,1454,662),0,0);texture.Apply();File.WriteAllBytes(filename,texture.EncodeToPNG());}
        finally {camera.targetTexture=oldTarget;camera.aspect=oldAspect;RenderTexture.active=oldActive;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(texture);}
    }
}
