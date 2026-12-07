using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using BabelBlockout;
using Object = UnityEngine.Object;

// Run explicitly with Unity CLI script run; never executes on import.
public static class VillageBlockoutBuilder
{
    const string F = "Assets/BabelBlockout/Village/";
    static Transform root, ground, houses, tower, props, lights, cameras, markers;
    static Material floor, wall, roof, dark, edge, warm;

    public static object Build()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play mode before building.");
        if (File.Exists("Assets/Scenes/02_Village_Blockout.unity")) throw new Exception("Village already exists; edit it explicitly instead of overwriting.");
        foreach (var folder in new[]{"Materials", "Meshes", "Backups"}) Directory.CreateDirectory(F + folder);
        for (int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
        {
            var s=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if(s.isDirty) EditorSceneManager.SaveScene(s,AssetDatabase.GenerateUniqueAssetPath(F+"Backups/"+s.name+"_unsaved.unity"),true);
        }
        AssetDatabase.Refresh();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        root=Group("02 VILLAGE | 24 x 18u | BLOCKOUT",null);
        Undo.RegisterCreatedObjectUndo(root.gameObject,"Build 02 Village blockout");
        ground=Group("01 Ground and circulation | central route 4u");
        houses=Group("02 Three low house clusters");
        tower=Group("03 Tower silhouette and warm entrance | to 03");
        props=Group("04 Central village basin");
        lights=Group("05 Lighting | cool ambient + warm goal");
        cameras=Group("06 Player and review cameras");
        markers=Group("07 Layout markers and flight boundaries");
        floor=Mat("Ground",new Color(.37f,.40f,.42f));
        wall=Mat("Gray plaster",new Color(.57f,.59f,.60f));
        roof=Mat("Roof gray",new Color(.32f,.36f,.39f));
        dark=Mat("Recess charcoal",new Color(.12f,.16f,.19f));
        edge=Mat("Pale stone",new Color(.67f,.68f,.65f));
        warm=Mat("Warm goal",new Color(1f,.65f,.24f),new Color(1f,.43f,.09f)*2);
        Ground(); Houses(); Tower(); Basin(); Lighting(); Player(); Bounds();
        RenderSettings.skybox=null;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.45f,.53f,.62f);
        RenderSettings.ambientEquatorColor=new Color(.29f,.34f,.40f);
        RenderSettings.ambientGroundColor=new Color(.16f,.19f,.22f);
        RenderSettings.fog=false;
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/02_Village_Blockout.unity");
        Selection.activeGameObject=root.gameObject;
        var sv=SceneView.lastActiveSceneView;
        if(sv!=null) { sv.LookAt(new Vector3(0,5,2),Quaternion.Euler(36,-32,0),30,false,true); sv.Repaint(); }
        return new { scene=scene.path,objects=root.GetComponentsInChildren<Transform>(true).Length,
            colliders=root.GetComponentsInChildren<Collider>(true).Length,houseClusters=3,basins=1 };
    }

    static Transform Group(string name,Transform parent=null)
    {
        var t=new GameObject(name).transform;
        if(parent!=null || root!=null)t.SetParent(parent!=null?parent:root,false);
        return t;
    }
    static Material Mat(string name,Color c,Color emission=default(Color))
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Village "+name};
        m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",.12f);
        if(emission.maxColorComponent>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",emission);}
        AssetDatabase.CreateAsset(m,F+"Materials/"+name+".mat");return m;
    }
    static GameObject Shape(string name,PrimitiveType type,Vector3 p,Vector3 scale,Material m,Transform parent,bool collision=true)
    {
        var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);
        g.transform.localPosition=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=m;
        if(!collision)Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static GameObject Box(string n,Vector3 p,Vector3 s,Material m,Transform parent,bool collision=true)
        =>Shape(n,PrimitiveType.Cube,p,s,m,parent,collision);
    static GameObject MeshObject(string name,Vector3[] verts,int[] triangles,Material m,Transform parent,Vector3 position)
    {
        var flat=triangles.Select(i=>verts[i]).ToArray();
        var mesh=new Mesh{name=name};mesh.vertices=flat;mesh.triangles=Enumerable.Range(0,flat.Length).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,F+"Meshes/"+name+".asset");
        var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));
        g.transform.SetParent(parent,false);g.transform.localPosition=position;
        g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=m;
        g.GetComponent<MeshCollider>().sharedMesh=mesh;return g;
    }
    static void Ground()
    {
        Box("Village footprint | 24 x 18",new Vector3(0,-.2f,0),new Vector3(24,.4f,18),floor,ground);
        Box("Context ground",new Vector3(0,-.65f,2),new Vector3(34,.5f,32),roof,ground);
        Box("Main street | 4u clear",new Vector3(0,.025f,-1),new Vector3(4,.05f,16),edge,ground);
        Box("Meeting plaza",new Vector3(0,.035f,1),new Vector3(10,.05f,7),floor,ground);
        // Sparse physical joints express scale, without route arrows or colored carpet.
        for(int z=-8;z<9;z+=2)
            Box("Paving joint "+z,new Vector3(0,.065f,z),new Vector3(3.96f,.012f,.025f),roof,ground,false);
        for(int side=-1;side<=1;side+=2)
            Box("Street edge",new Vector3(side*2.15f,.10f,-5.5f),new Vector3(.18f,.20f,5),wall,ground);
        // Approach ramp: 4u wide, 0.6u rise over 3u; all stairs are off the central route.
        MeshObject("Tower approach ramp",new[]{new Vector3(-2,0,0),new Vector3(2,0,0),new Vector3(-2,.6f,3),new Vector3(2,.6f,3),new Vector3(-2,0,3),new Vector3(2,0,3)},
            new[]{0,2,1,1,2,3,0,4,2,1,3,5,2,4,5,2,5,3,0,1,5,0,5,4},edge,ground,new Vector3(0,0,6));
        for(int side=-1;side<=1;side+=2)for(int i=0;i<3;i++)
            Box("Side step",new Vector3(side*2.6f,.1f*(i+1),6.5f+i),new Vector3(1.1f,.2f*(i+1),1),wall,ground);
    }
    static void Houses()
    {
        var a=Group("A | West lane",houses);
        House("A1",new Vector3(-8,0,-3.5f),4.5f,3,4,270,a);
        House("A2",new Vector3(-8.6f,0,.8f),4,3.5f,3.4f,270,a);
        var b=Group("B | Northwest courtyard",houses);
        House("B1",new Vector3(-8.4f,0,5.5f),4.2f,3.3f,4,-35,b);
        House("B2",new Vector3(-4.8f,0,6.6f),2.7f,2.6f,2.6f,0,b);
        var c=Group("C | East frontage",houses);
        House("C1",new Vector3(8,0,-4.8f),4.8f,3.2f,4,90,c);
        House("C2",new Vector3(8.3f,0,.2f),4.6f,3.6f,4,90,c);
        House("C3",new Vector3(8.2f,0,5.2f),4.2f,3,3.8f,90,c);
    }
    static void House(string name,Vector3 p,float w,float h,float d,float yaw,Transform parent)
    {
        var g=Group(name+" | low house",parent);g.localPosition=p;g.localRotation=Quaternion.Euler(0,yaw,0);
        Box("Solid blocking volume",new Vector3(0,h/2,0),new Vector3(w,h,d),wall,g);
        Box("Plinth",new Vector3(0,.15f,0),new Vector3(w+.3f,.3f,d+.3f),roof,g);
        Box("Roof slab",new Vector3(0,h+.12f,0),new Vector3(w+.45f,.24f,d+.45f),roof,g);
        // Simple pitched roof, kept deliberately low against the tower.
        float x=w/2+.22f,z=d/2+.22f;
        MeshObject(name+" pitched roof",new[]{new Vector3(-x,0,-z),new Vector3(x,0,-z),new Vector3(0,.9f,-z),new Vector3(-x,0,z),new Vector3(x,0,z),new Vector3(0,.9f,z)},
            new[]{0,2,1,3,4,5,0,3,5,0,5,2,2,5,4,2,4,1,0,1,4,0,4,3},roof,g,new Vector3(0,h+.24f,0));
        Box("Door recess | placeholder",new Vector3(0,1,-d/2-.015f),new Vector3(.95f,2,.05f),dark,g);
        for(int side=-1;side<=1;side+=2)
            Box("Window recess",new Vector3(side*w*.31f,h*.65f,-d/2-.03f),new Vector3(.62f,.72f,.05f),dark,g,false);
        Box("Door lintel",new Vector3(0,2.1f,-d/2-.12f),new Vector3(1.25f,.16f,.25f),edge,g);
    }
    static void Tower()
    {
        Box("Tower lower west",new Vector3(-4,3.5f,11.4f),new Vector3(4.4f,7,5.2f),wall,tower);
        Box("Tower lower east",new Vector3(4,3.5f,11.4f),new Vector3(4.4f,7,5.2f),wall,tower);
        Box("Entrance lintel",new Vector3(0,6,11.4f),new Vector3(3.6f,2,5.2f),wall,tower);
        Box("Tower rear wall | 03 connection placeholder",new Vector3(0,3.5f,14.1f),new Vector3(12.4f,7,.35f),roof,tower);
        Box("Entrance tunnel floor",new Vector3(0,.45f,11.4f),new Vector3(3.6f,.3f,5.4f),edge,tower);
        Box("Tower middle mass",new Vector3(0,12,11.4f),new Vector3(10.8f,10,5.4f),wall,tower);
        Box("Tower crown mass",new Vector3(0,19.2f,11.4f),new Vector3(8.4f,4.4f,4.6f),roof,tower);
        Box("Tower crown cap",new Vector3(0,21.5f,11.4f),new Vector3(8.9f,.25f,5),edge,tower);
        for(int side=-1;side<=1;side+=2)
        {
            Box("Outer buttress",new Vector3(side*5.3f,4.7f,8.65f),new Vector3(.6f,9.4f,1),roof,tower);
            Box("Inner vertical rib",new Vector3(side*2.35f,10.3f,8.47f),new Vector3(.38f,13.6f,.5f),edge,tower);
            Box("Warm doorway jamb",new Vector3(side*1.85f,2.8f,8.65f),new Vector3(.16f,4.4f,.22f),warm,tower,false);
        }
        Box("Warm doorway head",new Vector3(0,5,8.65f),new Vector3(3.86f,.18f,.22f),warm,tower,false);
        Box("Distant warm recess",new Vector3(0,2.8f,13.88f),new Vector3(3.4f,4.4f,.05f),warm,tower,false);
        foreach(float y in new[]{10f,14f,18.6f})
            Box("Narrow tower recess",new Vector3(0,y,y>17?9.08f:8.67f),new Vector3(.9f,1.9f,.04f),dark,tower,false);
    }
    static void Basin()
    {
        var pool=Group("Circular basin | village focal point",props);
        pool.localPosition=new Vector3(0,0,-.2f);
        Shape("Broad circular plinth",PrimitiveType.Cylinder,new Vector3(0,.07f,0),new Vector3(4.4f,.07f,4.4f),roof,pool);
        Shape("Stepped stone base",PrimitiveType.Cylinder,new Vector3(0,.18f,0),new Vector3(3.9f,.08f,3.9f),edge,pool);
        var vertices=new System.Collections.Generic.List<Vector3>();
        var indices=new System.Collections.Generic.List<int>();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int j=vertices.Count;vertices.AddRange(new[]{a,b,c,d});indices.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});
        }
        Vector3 P(float radius,float angle,float y) => new Vector3(Mathf.Cos(angle)*radius,y,Mathf.Sin(angle)*radius);
        for(int i=0;i<32;i++)
        {
            float a=i*Mathf.PI*2/32,b=(i+1)*Mathf.PI*2/32;
            Quad(P(1.7f,a,.26f),P(1.7f,a,.79f),P(1.7f,b,.79f),P(1.7f,b,.26f));
            Quad(P(1.32f,b,.26f),P(1.32f,b,.79f),P(1.32f,a,.79f),P(1.32f,a,.26f));
            Quad(P(1.7f,a,.79f),P(1.32f,a,.79f),P(1.32f,b,.79f),P(1.7f,b,.79f));
        }
        MeshObject("Hollow circular stone rim",vertices.ToArray(),indices.ToArray(),wall,pool,Vector3.zero);
        Shape("Basin bottom",PrimitiveType.Cylinder,new Vector3(0,.29f,0),new Vector3(2.64f,.03f,2.64f),dark,pool);
        var water=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Still water.mat");
        if(water==null)water=Mat("Still water",new Color(.12f,.28f,.34f));
        water.SetFloat("_Smoothness",.85f);water.SetFloat("_Metallic",.15f);
        Shape("Still water | blockout surface",PrimitiveType.Cylinder,new Vector3(0,.55f,0),new Vector3(2.62f,.008f,2.62f),water,pool,false);
    }
    public static object RefineArchitecture()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play mode first.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/02_Village_Blockout.unity")throw new Exception("Open village scene first.");
        root=scene.GetRootGameObjects().First(g=>g.name.StartsWith("02 VILLAGE")).transform;
        props=root.Find("04 Villagers and S1");
        if(props==null)props=root.Find("04 Central village basin");
        if(props==null)throw new Exception("Missing basin group.");
        for(int i=props.childCount-1;i>=0;i--)Undo.DestroyObjectImmediate(props.GetChild(i).gameObject);
        props.name="04 Central village basin";
        floor=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Ground.mat");
        roof=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Roof gray.mat");
        wall=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Gray plaster.mat");
        edge=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Pale stone.mat");
        dark=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Recess charcoal.mat");
        var beacon=root.GetComponentsInChildren<Light>(true).FirstOrDefault(l=>l.name.StartsWith("S1"));
        if(beacon!=null)Undo.DestroyObjectImmediate(beacon.gameObject);
        Basin();
        var review=root.GetComponentsInChildren<Camera>(true).FirstOrDefault(c=>c.name.Contains("S1"));
        if(review!=null)review.name="Review | plaza and basin";
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        return new {scene=scene.path,basin=true,npcs=0,shards=0};
    }
    static Light Light(string n,LightType type,Vector3 p,Color c,float intensity,float range)
    {
        var g=new GameObject(n);g.transform.SetParent(lights,false);g.transform.position=p;
        var l=g.AddComponent<Light>();l.type=type;l.color=c;l.intensity=intensity;l.range=range;l.shadows=LightShadows.Soft;return l;
    }
    static void Lighting()
    {
        var rig=lights.gameObject.AddComponent<MuseumSceneLighting>();
        rig.museumPipeline=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/BabelBlockout/Settings/Museum_URP.asset");
        rig.enabled=false;rig.enabled=true;
        var sun=Light("Cool late daylight",LightType.Directional,new Vector3(0,12,-5),new Color(.80f,.88f,1),1.15f,100);
        sun.transform.rotation=Quaternion.Euler(38,-32,0);
        Light("Tower threshold warm pool",LightType.Point,new Vector3(0,3,8),new Color(1,.61f,.25f),9,8);
        Light("Tower interior warm bounce",LightType.Point,new Vector3(0,3,12),new Color(1,.55f,.2f),5,6);
    }
    static void Player()
    {
        var player=Group("Player | flythrough | WASD RMB QE Shift R",cameras);player.position=new Vector3(0,1,-8);
        var cc=player.gameObject.AddComponent<CharacterController>();cc.height=.9f;cc.radius=.22f;cc.center=Vector3.zero;cc.stepOffset=.22f;
        var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.transform.SetParent(player,false);
        camera.tag="MainCamera";camera.fieldOfView=68;camera.nearClipPlane=.08f;camera.farClipPlane=160;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.20f,.29f,.38f);
        camera.gameObject.AddComponent<AudioListener>();
        var control=player.gameObject.AddComponent<MuseumFlythrough>();control.viewCamera=camera;control.spawnPosition=player.position;control.movementSpeed=3;
        ReviewCamera("Review | entrance tower reveal",new Vector3(0,1,-8),new Vector3(0,7,9),60,false);
        ReviewCamera("Review | village axonometric",new Vector3(29,32,-31),new Vector3(0,7,2),50,true);
        ReviewCamera("Review | plaza and basin",new Vector3(6,5,-7),new Vector3(0,1,1.8f),67,false);
        var spawn=Group("Spawn | arrival from 01 museum",markers);spawn.position=player.position;
        var next=Group("Exit | future connection to 03 lower gallery",markers);next.position=new Vector3(0,1.2f,13.4f);
    }
    static void ReviewCamera(string n,Vector3 p,Vector3 target,float fov,bool ortho)
    {
        var c=new GameObject(n).AddComponent<Camera>();c.transform.SetParent(cameras,false);c.transform.position=p;c.transform.LookAt(target);
        c.fieldOfView=fov;c.orthographic=ortho;c.orthographicSize=22;c.nearClipPlane=.1f;c.farClipPlane=200;
        c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.20f,.29f,.38f);c.enabled=false;
    }
    static void Bounds()
    {
        foreach(var b in new[]{
            new[]{-12.3f,12f,2f,.4f,24f,26f},new[]{12.3f,12f,2f,.4f,24f,26f},
            new[]{0f,12f,-10f,25f,24f,.4f},new[]{0f,12f,14.6f,25f,24f,.4f},new[]{0f,24f,2f,25f,.4f,26f}})
        {
            var g=Box("Flight limit | invisible collider",new Vector3(b[0],b[1],b[2]),new Vector3(b[3],b[4],b[5]),dark,markers);
            g.GetComponent<Renderer>().enabled=false;
        }
    }
    public static object Capture()
    {
        Directory.CreateDirectory("Design/Babel_Blockout");
        foreach(var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            string name=c.name=="Main Camera"?"Village_FirstSight":c.name.Contains("axonometric")?"Village_Overview":c.name.Contains("basin")?"Village_Basin":null;
            if(name==null)continue;
            var rt=RenderTexture.GetTemporary(1440,1000,24);var old=c.targetTexture;var active=RenderTexture.active;
            c.targetTexture=rt;c.Render();RenderTexture.active=rt;
            var tex=new Texture2D(1440,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1440,1000),0,0);tex.Apply();
            File.WriteAllBytes("Design/Babel_Blockout/"+name+".png",tex.EncodeToPNG());
            c.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);
        }
        return "Village_FirstSight.png, Village_Overview.png, Village_Basin.png";
    }
}
