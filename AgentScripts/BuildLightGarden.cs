using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using LightGarden;

public static class BuildLightGarden
{
    static Transform root;
    static Material navy, stone, brass, wood, leaf, teal, dark, warm, off, ivory;
    const string Folder = "Assets/LightGarden/";
    public static object Main()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying) throw new Exception("Stop Play mode before building.");
        Directory.CreateDirectory(Folder + "Materials");
        Directory.CreateDirectory(Folder + "Meshes");
        Directory.CreateDirectory(Folder + "Backup");
        AssetDatabase.Refresh();
        string backup = Folder + "Backup/SampleScene_BeforeLightGarden.unity";
        if (!File.Exists(backup)) EditorSceneManager.SaveScene(scene, backup, true);
        var old = GameObject.Find("Light Garden Pavilion");
        if (old != null) throw new Exception("Pavilion already exists; refusing to overwrite.");
        root = new GameObject("Light Garden Pavilion").transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Create Light Garden Pavilion");
        navy = Mat("Midnight blue", new Color(.035f,.075f,.1f), .08f, .25f);
        dark = Mat("Graphite", new Color(.04f,.05f,.055f), .3f,.3f);
        stone = Mat("Warm limestone", new Color(.44f,.41f,.34f), 0,.25f);
        brass = Mat("Champagne brass", new Color(.63f,.38f,.13f), .7f,.7f);
        wood = Mat("Honey oak", new Color(.28f,.135f,.058f), 0,.3f);
        leaf = Mat("Botanical green", new Color(.055f,.22f,.13f), 0,.2f);
        teal = Mat("Visitor teal", new Color(.08f,.62f,.63f), .45f,.55f);
        ivory = Mat("Ceramic ivory", new Color(.75f,.69f,.54f), .15f,.6f);
        warm = Mat("Lamp ON", new Color(1,.75f,.32f),0,.4f, new Color(1,.5f,.08f)*3);
        off = Mat("Lamp OFF", new Color(.12f,.16f,.17f),.2f,.3f);
        var guide = Mat("Zone guide", new Color(.8f,.46f,.13f),.4f,.4f,new Color(.35f,.18f,.025f));

        // An open-front pavilion extends the existing sample scene, which stays intact.
        Box("Foundation", V(0,-.15f,13), V(10,.3f,12), navy);
        Box("Stone floor", V(0,.015f,13), V(9.6f,.035f,11.6f), stone);
        for(int z=0;z<19;z++)
        {
            Box("Oak floor plank " + z, V(0,.045f,9.2f+z*.48f), V(8.9f,.045f,.45f), wood);
        }
        Box("Backdrop", V(0,2.1f,18.5f), V(9.6f,4.2f,.25f), navy);
        Box("Left gallery wall", V(-4.65f,1.8f,15.4f), V(.18f,3.6f,6), navy);
        for(int i=0;i<11;i++) Box("Backdrop brass fin " + i,V(-4.2f+i*.84f,1.9f,18.31f), V(.035f,3.5f,.08f), brass);
        foreach(float x in new[]{-4.45f,4.45f})
        {
            foreach(float z in new[]{10f,18f}) Box("Pavilion column",V(x,2,z),V(.15f,4,.15f),dark);
            Box("Canopy side rail", V(x,4,14),V(.18f,.2f,8.2f),wood);
        }
        for(int i=0;i<10;i++) Box("Canopy slat " + i,V(0,4.05f,14.2f+i*.44f),V(9.1f,.12f,.18f),wood);
        // A low inner zone border stays readable even while its lamps are off.
        foreach(float x in new[]{-3f,3f}) Box("Zone boundary",V(x,.085f,14),V(.035f,.02f,6),guide);
        foreach(float z in new[]{11f,17f}) Box("Zone threshold",V(0,.085f,z),V(6,.02f,.055f),guide);
        for(int i=0;i<5;i++) Box("Entry path inlay",V(0,.085f,8.8f+i*.44f),V(.10f,.015f,.18f),brass);

        Text("Gallery title", "L U M E N", V(0,3.25f,18.28f), .55f, new Color(.95f,.87f,.67f));
        Text("Gallery subtitle", "A   S P A T I A L   L I G H T   S T U D Y", V(0,2.7f,18.27f), .115f, new Color(.62f,.71f,.7f));
        Box("Status board",V(0,2.18f,18.24f),V(4.5f,.46f,.055f),dark);
        var state = Text("Occupancy status", "VACANT  /  LIGHTS OFF", V(0,2.18f,18.19f), .17f, new Color(.42f,.76f,.78f));
        Text("Entrance sign", "WALK INTO THE GOLD OUTLINE", V(0,.17f,10.35f), .16f, new Color(.9f,.8f,.55f)).transform.eulerAngles = V(90,0,0);
        Box("Instruction plaque", V(-2.8f,.66f,8.8f),V(3.4f,1.1f,.12f), navy);
        Text("Instructions title", "01  /  LIGHT GARDEN", V(-2.8f,.95f,8.72f), .18f, new Color(.98f,.79f,.4f));
        Text("Instructions", "WASD / ARROWS   Move\nR   Replay entry + exit\nVR   Walk or teleport inside", V(-2.8f,.57f,8.71f), .13f,new Color(.75f,.82f,.81f));

        // Three varied 3D exhibits, a bench and four stylised plants.
        Plinth(-2.1f,15.8f,.8f);
        var ring = Torus("Orbit sculpture",V(-2.1f,1.55f,15.8f), .60f,.1f,brass);
        ring.transform.eulerAngles = V(8,25,0);
        var core = Sphere("Orbit ceramic core",V(-2.1f,1.55f,15.8f),V(.48f,.48f,.48f),ivory);
        Plinth(2.1f,15.8f,1.0f);
        var crystal = Box("Tilted cube sculpture",V(2.1f,1.52f,15.8f),V(.75f,.75f,.75f),teal);
        crystal.transform.eulerAngles = V(22,35,18);
        Plinth(0,16.6f,.54f);
        Sphere("Pearl sphere",V(0,1.03f,16.6f),V(.75f,.75f,.75f),ivory);
        Text("Orbit caption","ORBIT / 01",V(-2.1f,.5f,15.32f),.12f,new Color(.8f,.76f,.63f));
        Text("Cube caption","FORM / 02",V(2.1f,.6f,15.32f),.12f,new Color(.8f,.76f,.63f));
        foreach(float x in new[]{-3.8f,3.8f}) foreach(float z in new[]{11.8f,17.6f}) Plant(x,z);
        Box("Gallery bench seat",V(3.8f,.55f,13.8f),V(.65f,.16f,1.8f),wood);
        foreach(float z in new[]{13.2f,14.4f}) Box("Bench leg",V(3.8f,.27f,z),V(.55f,.5f,.12f),dark);
        // Architectural fins add visible 3D depth beside the exhibits.
        for(int i=0;i<3;i++) Box("Sculptural screen fin",V(-4f+i*.25f,1.5f,14.4f),V(.08f,2.8f,1.4f),brass);

        var lamps = new List<Light>(); var diffusers = new List<Renderer>();
        foreach(float x in new[]{-2.1f,2.1f})
        {
            Box("Pendant suspension",V(x,3.62f,15.4f),V(.025f,.75f,.025f),dark);
            Cylinder("Pendant housing",V(x,3.23f,15.4f),V(.58f,.10f,.58f),brass);
            diffusers.Add(Cylinder("Pendant diffuser",V(x,3.12f,15.4f),V(.48f,.018f,.48f),off).GetComponent<Renderer>());
            var spot = new GameObject("Zone pendant spotlight").AddComponent<Light>();
            spot.transform.SetParent(root); spot.transform.position = V(x,3.08f,15.4f);
            spot.transform.eulerAngles = V(90,0,0); spot.type = LightType.Spot;
            spot.spotAngle=100; spot.innerSpotAngle=60; spot.range=8; spot.intensity=14;
            spot.color = new Color(1,.72f,.38f); spot.shadows = LightShadows.Soft;
            lamps.Add(spot);
        }
        foreach(float x in new[]{-2.8f,2.8f})
        {
            var fill = new GameObject("Zone warm fill").AddComponent<Light>();
            fill.transform.SetParent(root); fill.transform.position=V(x,1.9f,13.7f);
            fill.type=LightType.Point;fill.range=5;fill.intensity=3.5f;fill.color=new Color(1,.59f,.23f);
            lamps.Add(fill);
        }
        // Permanent cool exterior lights distinguish safe ambient light from the zone lamps.
        foreach(float x in new[]{-4.2f,4.2f})
        {
            var l=new GameObject("Exterior cool guide light").AddComponent<Light>();l.transform.SetParent(root);
            l.transform.position=V(x,1.2f,10.2f);l.type=LightType.Point;l.range=5;l.intensity=2;l.color=new Color(.18f,.6f,1);
        }

        var camObject = new GameObject("Light Garden Overview Camera"); camObject.transform.SetParent(root);
        var camera = camObject.AddComponent<Camera>();camera.transform.position=V(8,5.8f,1.5f);
        camera.transform.LookAt(V(0,1.5f,13.5f));camera.fieldOfView=44;camera.nearClipPlane=.1f;camera.farClipPlane=120;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.055f,.075f);camera.depth=5;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        var xrCamera=Camera.main;
        var visitorObject = new GameObject("Desktop demonstration player");visitorObject.transform.SetParent(root);
        visitorObject.transform.position=V(0,.95f,8.7f);
        var visitorBody=visitorObject.AddComponent<Rigidbody>();visitorBody.isKinematic=true;visitorBody.useGravity=false;
        var collider=visitorObject.AddComponent<CapsuleCollider>();collider.radius=.28f;collider.height=1.8f;
        var visual = new GameObject("Visitor visual").transform;visual.SetParent(visitorObject.transform,false);
        var suit = Capsule("Visitor body",V(0,.7f,8.7f),V(.52f,.60f,.52f),teal);suit.transform.SetParent(visual,true);
        var head = Sphere("Visitor head",V(0,1.48f,8.7f),V(.43f,.43f,.43f),ivory);head.transform.SetParent(visual,true);
        var visor = Box("Visitor visor",V(0,1.5f,8.91f),V(.28f,.12f,.04f),dark);visor.transform.SetParent(visual,true);
        var visitor=visitorObject.AddComponent<ZoneVisitor>();visitor.overviewCamera=camera;visitor.xrCamera=xrCamera;visitor.avatarVisual=visual;
        Text("Player caption","PLAYER",V(0,2,8.7f),.14f,new Color(.45f,.9f,.9f)).transform.SetParent(visual,true);

        var zoneObject = new GameObject("Light activation zone (6m x 6m)");zoneObject.transform.SetParent(root);
        zoneObject.transform.position=V(0,1.65f,14);var box=zoneObject.AddComponent<BoxCollider>();box.size=V(6,3.3f,6);box.isTrigger=true;
        var body=zoneObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
        var zone=zoneObject.AddComponent<LightZone>();zone.trackedHead=xrCamera.transform;zone.zoneLights=lamps.ToArray();
        zone.lampDiffusers=diffusers.ToArray();zone.litMaterial=warm;zone.unlitMaterial=off;zone.statusLabel=state;state.characterSize*=2.2f;root.Find("Gallery title").GetComponent<TextMesh>().characterSize*=1.4f;
        var capture=root.gameObject.AddComponent<ZoneDemoCapture>();capture.visitor=visitor;capture.zone=zone;capture.recordingCamera=camera;

        // The sample starts on a mobile pipeline with additional lights disabled.
        // Use a separate pipeline asset only while this scene is running.
        var pipeline=UnityEngine.Object.Instantiate(GraphicsSettings.currentRenderPipeline);
        pipeline.name="Light Garden Lighting";
        AssetDatabase.CreateAsset(pipeline,Folder+"Light Garden Lighting.asset");
        ((UniversalRenderPipelineAsset)pipeline).renderScale=1;((UniversalRenderPipelineAsset)pipeline).msaaSampleCount=4;
        var serialized=new SerializedObject(pipeline);serialized.FindProperty("m_AdditionalLightsRenderingMode").intValue=1;
        serialized.FindProperty("m_AdditionalLightsPerObjectLimit").intValue=8;
        serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(pipeline);
        root.gameObject.AddComponent<LightGardenRendering>().lightingPipeline=pipeline;

        // Place the existing XR rig at the new entrance, retaining the full rig and interactions.
        if (xrCamera != null)
        {
            var origin=xrCamera.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
            if(origin!=null) { Undo.RecordObject(origin.transform,"Place XR player at pavilion"); origin.transform.position=V(0,0,8.4f);origin.transform.rotation=Quaternion.identity; }
        }
        // XR teleport surfaces reuse the project's existing interaction layer conventions.
        var floor=root.Find("Stone floor");
        var area=floor.gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea>();
        area.colliders.Add(floor.GetComponent<Collider>());
        foreach(var follow in UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.UI.LazyFollow>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if(follow.target==null) {follow.target=xrCamera.transform;EditorUtility.SetDirty(follow);}
        camObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        if(SceneView.lastActiveSceneView!=null) SceneView.lastActiveSceneView.LookAt(V(0,1.6f,14),Quaternion.Euler(28,-35,0),15);
        Selection.activeGameObject=root.gameObject;
        return new {scene=scene.path,backup,objects=root.GetComponentsInChildren<Transform>(true).Length,lights=lamps.Count};
    }
    static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
    static Material Mat(string name,Color color,float metal,float smooth,Color? emission=null)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
        if(emission.HasValue){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",emission.Value);}
        AssetDatabase.CreateAsset(m,Folder+"Materials/"+name+".mat");return m;
    }
    static GameObject Primitive(string name,PrimitiveType type,Vector3 position,Vector3 scale,Material mat)
    {
        var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(root);g.transform.position=position;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;return g;
    }
    static GameObject Box(string n,Vector3 p,Vector3 s,Material m)=>Primitive(n,PrimitiveType.Cube,p,s,m);
    static GameObject Sphere(string n,Vector3 p,Vector3 s,Material m)=>Primitive(n,PrimitiveType.Sphere,p,s,m);
    static GameObject Cylinder(string n,Vector3 p,Vector3 s,Material m)=>Primitive(n,PrimitiveType.Cylinder,p,s,m);
    static GameObject Capsule(string n,Vector3 p,Vector3 s,Material m)=>Primitive(n,PrimitiveType.Capsule,p,s,m);
    static TextMesh Text(string n,string text,Vector3 p,float size,Color c)
    {
        var g=new GameObject(n);g.transform.SetParent(root);g.transform.position=p;var t=g.AddComponent<TextMesh>();t.text=text;t.characterSize=size*0.1f;t.fontSize=80;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=c;
        t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");g.GetComponent<MeshRenderer>().sharedMaterial=t.font.material;return t;
    }
    static void Plinth(float x,float z,float height)
    {
        Cylinder("Display plinth",V(x,height/2+.08f,z),V(1.15f,height/2,1.15f),navy);
        Cylinder("Plinth brass rim",V(x,height+.08f,z),V(1.16f,.025f,1.16f),brass);
    }
    static void Plant(float x,float z)
    {
        Cylinder("Ceramic planter",V(x,.3f,z),V(.7f,.3f,.7f),ivory);
        Cylinder("Planter soil",V(x,.605f,z),V(.62f,.015f,.62f),dark);
        for(int i=0;i<7;i++)
        {
            float a=i*Mathf.PI*2/7;var frond=Sphere("Plant leaf",V(x+Mathf.Cos(a)*.2f,1.1f+(i%2)*.12f,z+Mathf.Sin(a)*.2f),V(.22f,1.05f,.16f),leaf);
            frond.transform.rotation=Quaternion.Euler(Mathf.Sin(a)*28,i*360/7,Mathf.Cos(a)*28);
        }
    }
    static GameObject Torus(string name,Vector3 p,float radius,float tube,Material material)
    {
        int segments=64,sides=12;var vertices=new Vector3[(segments+1)*(sides+1)];var uv=new Vector2[vertices.Length];var tris=new List<int>();
        for(int i=0;i<=segments;i++) for(int j=0;j<=sides;j++)
        {
            float a=i*2*Mathf.PI/segments,b=j*2*Mathf.PI/sides;int k=i*(sides+1)+j;
            vertices[k]=V((radius+tube*Mathf.Cos(b))*Mathf.Cos(a),(radius+tube*Mathf.Cos(b))*Mathf.Sin(a),tube*Mathf.Sin(b));uv[k]=new Vector2((float)i/segments,(float)j/sides);
            if(i<segments&&j<sides){int next=k+sides+1;tris.AddRange(new[]{k,next,k+1,k+1,next,next+1});}
        }
        var mesh=new Mesh();mesh.name=name;mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=tris.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"Meshes/Orbit.asset");
        var g=new GameObject(name);g.transform.SetParent(root);g.transform.position=p;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=material;return g;
    }
}
