using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using BabelBlockout;
using Object=UnityEngine.Object;

// Reference adaptation: the central building becomes a broad, planted palace at night.
public static class VillageNightGardens
{
    const string F="Assets/BabelBlockout/Village/NightGardens/";
    static Transform root,palace,gardens,details,lights;
    static Material stone,blue,gold,leaf,leafLight,trunk,soil,flame,night;
    static Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
    static System.Random random=new System.Random(7401);
    static int lightCount,treeCount;

    public static object Build()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play mode first.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/02_Village_Blockout.unity")throw new Exception("Open village first.");
        foreach(string s in new[]{"Materials","Meshes","Settings"})Directory.CreateDirectory(F+s);
        var backup=AssetDatabase.GenerateUniqueAssetPath("Assets/BabelBlockout/Village/Backups/02_Village_BeforeNightGardens.unity");
        EditorSceneManager.SaveScene(scene,backup,true);
        root=scene.GetRootGameObjects().First(g=>g.name.StartsWith("02 VILLAGE")).transform;
        root.name="02 VILLAGE | NIGHT ARRIVAL AT THE HANGING GARDENS";
        var old=root.Find("03 Stepped tower and sanctuary approach");
        if(old==null)throw new Exception("Original tower group missing; refusing duplicate upgrade.");
        Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Build night hanging gardens palace");
        Undo.DestroyObjectImmediate(old.gameObject);
        palace=Group("03 Hanging gardens palace | blue and gold gate");
        gardens=Group("09 Terraced gardens | trees and hanging vines");
        details=Group("10 Palace and residential ornament");
        lights=root.Find("05 Sun sky and warm threshold");
        foreach(var l in lights.GetComponentsInChildren<Light>())Undo.DestroyObjectImmediate(l.gameObject);
        stone=Mat("Cream limestone",new Color(.76f,.70f,.55f));
        blue=Mat("Lapis blue glazed brick",new Color(.035f,.10f,.36f),.40f,.18f);
        gold=Mat("Ochre gold inlay",new Color(.85f,.53f,.12f),.35f,.42f);
        leaf=Mat("Deep garden foliage",new Color(.055f,.20f,.075f));
        leafLight=Mat("Olive green foliage",new Color(.15f,.29f,.09f));
        trunk=Mat("Palm trunks",new Color(.25f,.15f,.065f));soil=Mat("Planter earth",new Color(.13f,.10f,.055f));
        flame=Mat("Brazier flame",new Color(1,.65f,.12f));flame.EnableKeyword("_EMISSION");flame.SetColor("_EmissionColor",new Color(1,.45f,.07f)*6);
        MainGate();Terraces();GrandStairs();Residential();NightLighting();Arrival();
        // Remove seating blocks crossed by the new garden staircases.
        foreach(var t in root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Low seating edge").ToArray())Undo.DestroyObjectImmediate(t.gameObject);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Frame();
        return new{scene=scene.path,backup,trees=treeCount,warmLights=lightCount,objects=root.GetComponentsInChildren<Transform>(true).Length};
    }
    static Transform Group(string n,Transform parent=null)
    {var t=new GameObject(n).transform;t.SetParent(parent==null?root:parent,false);return t;}
    static Material Mat(string n,Color c,float smooth=.15f,float metal=0)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=n};m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metal);
        AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(F+"Materials/"+n+".mat"));return m;
    }
    static GameObject Shape(string n,PrimitiveType type,Vector3 p,Vector3 s,Material m,Transform parent,bool collider=true)
    {
        var g=GameObject.CreatePrimitive(type);g.name=n;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=m;
        if(!collider)Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }
    static GameObject Box(string n,Vector3 p,Vector3 s,Material m,Transform parent,bool collider=true)=>Shape(n,PrimitiveType.Cube,p,s,m,parent,collider);
    static void MeshGO(string n,Mesh mesh,Material mat,Transform parent,bool collider=true)
    {var g=new GameObject(n,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=mat;if(collider)g.AddComponent<MeshCollider>().sharedMesh=mesh;}
    static Mesh ArcMesh(float radius,float band,float depth,float above=0)
    {
        string key=$"Arch_{radius:F2}_{band:F2}_{depth:F2}_{above:F2}";
        if(meshes.TryGetValue(key,out var cached))return cached;
        var v=new List<Vector3>();var tri=new List<int>();
        void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {int j=v.Count;v.AddRange(new[]{a,b,c,d});tri.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});}
        const int segments=20;
        for(int i=0;i<segments;i++)
        {
            float a=i*Mathf.PI/segments,b=(i+1)*Mathf.PI/segments;
            Vector3 I(float angle,float z)=>new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,z);
            Vector3 O(float angle,float z)=>above>0?new Vector3(Mathf.Cos(angle)*radius,above,z):new Vector3(Mathf.Cos(angle)*(radius+band),Mathf.Sin(angle)*(radius+band),z);
            Q(I(a,-depth/2),I(b,-depth/2),O(b,-depth/2),O(a,-depth/2));
            Q(I(b,depth/2),I(a,depth/2),O(a,depth/2),O(b,depth/2));
            Q(I(a,depth/2),I(b,depth/2),I(b,-depth/2),I(a,-depth/2));
            Q(O(a,-depth/2),O(b,-depth/2),O(b,depth/2),O(a,depth/2));
        }
        var m=new Mesh{name=key};m.SetVertices(v);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateBounds();
        AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(F+"Meshes/"+key+".asset"));meshes[key]=m;return m;
    }
    static void Arch(string n,Vector3 position,float width,float height,float depth,Material mat,Transform parent,float yaw=0)
    {
        var g=Group(n,parent);g.localPosition=position;g.localRotation=Quaternion.Euler(0,yaw,0);float r=width/2,spring=height-r;
        for(int side=-1;side<=1;side+=2)
            Box("Pier",new Vector3(side*(r+.21f),spring/2,0),new Vector3(.42f,spring,depth),mat,g);
        var arc=Group("Arch ring",g);arc.localPosition=Vector3.up*spring;MeshGO("Voussoirs",ArcMesh(r,.42f,depth),mat,arc);
        for(int side=-1;side<=1;side+=2)
            Box("Pier capital",new Vector3(side*(r+.21f),spring-.07f,0),new Vector3(.58f,.22f,depth+.12f),gold,g);
    }
    static void MainGate()
    {
        Box("Palace foundation",new Vector3(0,.3f,20),new Vector3(28,.6f,15),stone,palace);
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*5.2f;
            Box("Blue gate pylon mass",new Vector3(x,5.3f,19.5f),new Vector3(6,9.4f,9),stone,palace);
            Box("Lapis glazed pylon face",new Vector3(x,5.1f,14.92f),new Vector3(4.65f,7.65f,.18f),blue,palace,false);
            for(int edge=-1;edge<=1;edge+=2)
                Box("Cream pylon border",new Vector3(x+edge*2.52f,5.1f,14.78f),new Vector3(.25f,8.2f,.38f),stone,palace);
            Box("Gold glazed pylon band",new Vector3(x,9.2f,14.72f),new Vector3(6.1f,.28f,.45f),gold,palace);
            Box("Blue pylon upper frieze",new Vector3(x,9.55f,14.78f),new Vector3(6.1f,.30f,.4f),blue,palace);
            for(float y=2.1f;y<9;y+=2.15f)Rosette(new Vector3(x+(y<4?-.7f:.6f)*side,y,14.78f),.7f,palace);
            for(int j=0;j<5;j++)Box("Stepped pylon coping",new Vector3(x-2.4f+j*1.2f,10.25f,19.5f),new Vector3(.6f,.5f,9.3f),stone,palace);
        }
        Box("Palace entry floor",new Vector3(0,.47f,19.5f),new Vector3(4.4f,.26f,9),stone,palace);
        var fill=Group("Solid structure above arched doorway",palace);fill.position=new Vector3(0,4.2f,19.5f);
        MeshGO("Arched gate ceiling",ArcMesh(2.2f,.1f,9,5.8f),stone,fill);
        Arch("Central royal gateway",new Vector3(0,.6f,14.75f),4.4f,5.8f,.45f,gold,palace);
        Box("03 interior connection placeholder",new Vector3(0,4.6f,23.95f),new Vector3(4.4f,8,.22f),soil,palace);
        var oldGlow=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/Babylon/Materials/Warm entry diffuser.mat");
        Box("Inner amber doorway",new Vector3(0,3.1f,23.79f),new Vector3(3.3f,4.6f,.035f),oldGlow,palace,false);
        for(int side=-1;side<=1;side+=2)
        {
            Box("Outer lower wing",new Vector3(side*9.6f,4,19),new Vector3(2.7f,6.8f,7.6f),stone,palace);
            Box("Blue wing inset",new Vector3(side*9.6f,4.1f,15.16f),new Vector3(1.5f,4.9f,.08f),blue,palace,false);
            Rosette(new Vector3(side*9.6f,4.1f,15.08f),.7f,palace);
            Torch(new Vector3(side*7.95f,1,13.9f),2.7f,palace);
        }
        for(int j=-3;j<=3;j++)Box("Gateway parapet teeth",new Vector3(j*.65f,10.25f,15),new Vector3(.38f,.5f,.65f),stone,palace);
    }
    static void Rosette(Vector3 p,float scale,Transform parent)
    {
        var g=Group("Gold geometric rosette",parent);g.localPosition=p;
        Box("Inlay center",Vector3.zero,new Vector3(scale*.32f,scale*.32f,.10f),gold,g,false);
        foreach(var xy in new[]{new Vector2(-.34f,0),new Vector2(.34f,0),new Vector2(0,-.34f),new Vector2(0,.34f)})
            Box("Inlay arm",new Vector3(xy.x*scale,xy.y*scale,0),new Vector3(scale*.28f,scale*.28f,.1f),gold,g,false);
    }
    static void Terraces()
    {
        Deck("First hanging terrace",new Vector3(0,10.25f,20.5f),28.8f,16.2f);
        Deck("Second hanging terrace",new Vector3(0,16.35f,21.3f),24.2f,13.8f);
        Deck("Third hanging terrace",new Vector3(0,22.45f,22),18.4f,11.2f);
        for(int i=-2;i<=2;i++)Arch("First tier open arcade",new Vector3(i*4.7f,10.5f,13.85f),3.6f,4.9f,1.05f,stone,palace);
        for(int i=0;i<4;i++)Arch("Second tier open arcade",new Vector3(-7.6f+i*5.05f,16.6f,15.65f),3.8f,4.9f,1,stone,palace);
        for(int side=-1;side<=1;side+=2)
        {
            for(int j=0;j<2;j++)Arch("Side garden arcade",new Vector3(side*11.1f,10.5f,19+j*5),3.6f,4.9f,.85f,stone,palace,90);
            Box("Rear garden support",new Vector3(side*9.9f,13.4f,26),new Vector3(1,5.8f,3),stone,palace);
            Planter(new Vector3(side*12.3f,10.5f,16),1.5f);Tree(new Vector3(side*12.3f,11.05f,16),4.5f);
            Planter(new Vector3(side*11.9f,10.5f,24.5f),1.7f);Tree(new Vector3(side*11.9f,11.05f,24.5f),4.2f);
            Planter(new Vector3(side*9.4f,16.6f,20),1.5f);Tree(new Vector3(side*9.4f,17.15f,20),4.3f);
            Planter(new Vector3(side*7.2f,22.7f,22),1.5f);Tree(new Vector3(side*7.2f,23.25f,22),4);
            Torch(new Vector3(side*6.8f,22.75f,18),2.1f,palace);
        }
        // Rear cores support roofs while the front arcades stay open to the plaza.
        Box("Garden rear core",new Vector3(0,16.5f,25.5f),new Vector3(12,12,3.5f),stone,palace);
        Box("Crown shrine rear",new Vector3(0,25.2f,25),new Vector3(9.5f,5,4),stone,palace);
        Arch("Crown shrine arch",new Vector3(0,22.7f,20.4f),3.8f,4.7f,.7f,stone,palace);
        Box("Crown roof",new Vector3(0,28,23.2f),new Vector3(10.1f,.45f,7.4f),stone,palace);
        Box("Crown blue frieze",new Vector3(0,27.5f,19.4f),new Vector3(10.2f,.4f,.16f),blue,palace,false);
        for(int i=-6;i<=6;i++)Box("Crown coping teeth",new Vector3(i*.78f,28.6f,19.5f),new Vector3(.42f,.7f,.6f),stone,palace);
        foreach(float x in new[]{-5.1f,5.1f})Torch(new Vector3(x,28.25f,20),2.5f,palace);
        foreach(var level in new[]{new Vector3(13.7f,10.55f,12.35f),new Vector3(11.3f,16.65f,14.35f),new Vector3(8.5f,22.75f,16.25f)})
        {
            for(float x=-level.x;x<=level.x;x+=1.4f)
            {
                if(level.y<12 && Mathf.Abs(Mathf.Abs(x)-9.2f)<1.4f)continue;
                Bush(new Vector3(x,level.y+.36f,level.z),new Vector3(1.5f,.65f,.75f));
                if(((int)(x*10))%3!=0)Vine(new Vector3(x,level.y+.1f,level.z-.15f),1.7f+(float)random.NextDouble()*1.8f);
            }
        }
    }
    static void Deck(string n,Vector3 p,float w,float d)
    {
        Box(n+" structural slab",p,new Vector3(w,.45f,d),stone,palace);
        Box(n+" blue edge",p-Vector3.up*.2f,new Vector3(w+.1f,.24f,d+.1f),blue,palace);
        Box(n+" gold string course",p-Vector3.up*.35f,new Vector3(w+.18f,.1f,d+.18f),gold,palace);
        for(int side=-1;side<=1;side+=2)
        {
            Box(n+" planter parapet",p+new Vector3(side*(w/2-.22f),.5f,0),new Vector3(.42f,.75f,d),stone,palace);
            Box(n+" rear parapet",p+new Vector3(0,.5f,side*(d/2-.22f)),new Vector3(w,.75f,.42f),stone,palace);
        }
    }
    static void GrandStairs()
    {
        for(int side=-1;side<=1;side+=2)
        {
            var stairs=Group("Grand garden stair "+side,palace);
            for(int i=0;i<44;i++)
                Box("Stone stair "+i,new Vector3(side*9.2f,.1f+(i+1)*.235f/2,-1.3f+i*.35f),new Vector3(2.3f,(i+1)*.235f,.36f),stone,stairs);
            for(int edge=-1;edge<=1;edge+=2)
            {
                var rail=Box("Sloping stair balustrade",new Vector3(side*9.2f+edge*1.3f,5.8f,6.2f),new Vector3(.26f,.55f,18.7f),stone,stairs);
                rail.transform.localRotation=Quaternion.Euler(-33.9f,0,0);
            }
            Torch(new Vector3(side*10.7f,.15f,-1.8f),2.9f,palace);
            Torch(new Vector3(side*10.7f,10.5f,13),2.6f,palace);
        }
        // Openings in the first terrace railing align with the two stair landings.
        foreach(var t in palace.GetComponentsInChildren<Transform>().Where(t=>t.name=="First hanging terrace rear parapet"&&t.localPosition.z<15).ToArray())
        {
            var p=t.localPosition;Object.DestroyImmediate(t.gameObject);
            Box("Front terrace central balustrade",new Vector3(0,p.y,p.z),new Vector3(15.3f,.75f,.42f),stone,palace);
            for(int side=-1;side<=1;side+=2)Box("Front terrace corner balustrade",new Vector3(side*12.7f,p.y,p.z),new Vector3(2.8f,.75f,.42f),stone,palace);
        }
    }
    static void Planter(Vector3 p,float size)
    {Box("Raised terrace planter",p+Vector3.up*.25f,new Vector3(size,.5f,size),stone,gardens);Box("Planter soil",p+Vector3.up*.51f,new Vector3(size-.15f,.04f,size-.15f),soil,gardens,false);}
    static void Bush(Vector3 p,Vector3 size)
    {Shape("Garden foliage mass",PrimitiveType.Sphere,p,size,random.Next(2)==0?leaf:leafLight,gardens,false);}
    static void Vine(Vector3 p,float length)
    {
        for(float y=0;y<length;y+=.36f)
            Bush(p+new Vector3(Mathf.Sin(y*2)*.14f,-y,0),new Vector3(.45f,.58f,.32f));
    }
    static void Tree(Vector3 p,float h)
    {
        treeCount++;Shape("Garden tree trunk",PrimitiveType.Cylinder,p+Vector3.up*h*.36f,new Vector3(.3f,h*.36f,.3f),trunk,gardens,false);
        Bush(p+Vector3.up*h*.82f,new Vector3(h*.75f,h*.62f,h*.7f));
        Bush(p+new Vector3(h*.23f,h*.70f,0),new Vector3(h*.48f,h*.5f,h*.5f));
        Bush(p+new Vector3(-h*.20f,h*.77f,h*.12f),new Vector3(h*.5f,h*.55f,h*.48f));
    }
    static void Residential()
    {
        var houses=root.GetComponentsInChildren<Transform>().Where(t=>t.name.Contains("courtyard dwelling")).ToArray();
        foreach(var h in houses)
        {
            var facade=h.Find("Entrance lintel");float height=facade.localPosition.y+facade.localScale.y/2;
            var outer=h.Find("Outer wall rear");float w=outer.localScale.x,d=outer.localPosition.z*2+outer.localScale.z;
            var band=Box("Lapis residential frieze",new Vector3(0,height-.42f,-d/2-.027f),new Vector3(w-.2f,.3f,.055f),blue,h,false);
            for(int i=-2;i<=2;i++)Box("Gold frieze inset",new Vector3(i*w*.17f,height-.42f,-d/2-.064f),new Vector3(.12f,.12f,.03f),gold,h,false);
            var front=h.Find("Street facade | narrow entrance");
            foreach(var r in h.GetComponentsInChildren<MeshRenderer>())
                if(r.name.Contains("Street facade")||r.name.Contains("parapet")||r.name.Contains("coping")||r.name=="Entrance lintel")r.sharedMaterial=stone;
            Vector3 planter=h.TransformPoint(new Vector3(w*.32f,height+.62f,-d*.25f));Planter(planter,.9f);Bush(planter+Vector3.up*.8f,new Vector3(1.6f,1.2f,1.4f));
            Vine(h.TransformPoint(new Vector3(w*.31f,height+.3f,-d/2-.12f)),1.5f);
            Torch(h.TransformPoint(new Vector3(-w*.22f,.15f,-d/2-1)),1.6f,details);
        }
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<3;i++){Vector3 p=new Vector3(side*6.9f,0,-6.4f+i*6.1f);Planter(p,1);Tree(p+Vector3.up*.55f,3.4f);}
            Torch(new Vector3(side*3.8f,0,-11.5f),2.8f,details);
        }
    }
    static void Torch(Vector3 p,float height,Transform parent)
    {
        var g=Group("Warm brazier",parent);g.position=p;
        Box("Brazier pedestal",Vector3.up*height/2,new Vector3(.48f,height,.48f),stone,g);
        Shape("Gold brazier bowl",PrimitiveType.Cylinder,new Vector3(0,height+.1f,0),new Vector3(.78f,.13f,.78f),gold,g,false);
        Shape("Flame blockout",PrimitiveType.Sphere,new Vector3(0,height+.45f,0),new Vector3(.35f,.65f,.35f),flame,g,false);
        var l=Group("Amber light",g).gameObject.AddComponent<Light>();l.transform.localPosition=new Vector3(0,height+.6f,0);l.type=LightType.Point;l.color=new Color(1,.60f,.22f);l.intensity=11;l.range=7.3f;l.shadows=LightShadows.None;lightCount++;
    }
    static void NightLighting()
    {
        var shader=Shader.Find("Babel/Starry Night Sky");if(shader==null)throw new Exception("Night shader did not import.");
        night=new Material(shader){name="Babylon starry night"};AssetDatabase.CreateAsset(night,AssetDatabase.GenerateUniqueAssetPath(F+"Materials/Babylon_Starry_Night.mat"));RenderSettings.skybox=night;
        var moon=Group("Moonlight",lights).gameObject.AddComponent<Light>();moon.type=LightType.Directional;moon.color=new Color(.44f,.61f,1);moon.intensity=.85f;moon.shadows=LightShadows.Soft;moon.shadowStrength=.65f;moon.transform.rotation=Quaternion.Euler(38,-32,0);RenderSettings.sun=moon;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.14f,.20f,.32f);RenderSettings.ambientEquatorColor=new Color(.085f,.115f,.18f);RenderSettings.ambientGroundColor=new Color(.045f,.055f,.08f);
        RenderSettings.fog=true;RenderSettings.fogDensity=.004f;RenderSettings.fogColor=new Color(.045f,.075f,.12f);RenderSettings.reflectionIntensity=.45f;
        var volume=lights.GetComponentInChildren<Volume>();var copy=Object.Instantiate(volume.sharedProfile);copy.name="Night garden grade";
        // Explicit clone of all overrides keeps the daylight backup's profile intact.
        copy.components=new List<VolumeComponent>();
        foreach(var c in volume.sharedProfile.components){var component=Object.Instantiate(c);copy.components.Add(component);}
        AssetDatabase.CreateAsset(copy,AssetDatabase.GenerateUniqueAssetPath(F+"Settings/Night_Garden_Volume.asset"));
        foreach(var c in copy.components)AssetDatabase.AddObjectToAsset(c,copy);
        if(copy.TryGet<ColorAdjustments>(out var ca)){ca.postExposure.Override(.4f);ca.contrast.Override(6);ca.saturation.Override(3);}
        if(copy.TryGet<Bloom>(out var bloom)){bloom.intensity.Override(.3f);bloom.threshold.Override(1.2f);}
        volume.sharedProfile=copy;
        var water=root.GetComponentsInChildren<Renderer>().First(r=>r.name.Contains("Still water"));var wm=Object.Instantiate(water.sharedMaterial);wm.name="Night basin water";
        wm.SetColor("_BaseColor",new Color(.07f,.19f,.25f));wm.SetFloat("_Smoothness",.9f);AssetDatabase.CreateAsset(wm,AssetDatabase.GenerateUniqueAssetPath(F+"Materials/Night_Water.mat"));water.sharedMaterial=wm;
        var poolLight=Group("Basin reflected warm light",lights).gameObject.AddComponent<Light>();poolLight.type=LightType.Point;poolLight.transform.position=new Vector3(-2,2,-3.5f);poolLight.color=new Color(1,.65f,.3f);poolLight.intensity=3.5f;poolLight.range=6;
        foreach(var p in new[]{new Vector3(0,3,18.8f),new Vector3(0,4,22)})
        {var l=Group("Garden gate interior amber light",lights).gameObject.AddComponent<Light>();l.type=LightType.Point;l.transform.position=p;l.color=new Color(1,.62f,.28f);l.intensity=8;l.range=8;}
    }
    static void Arrival()
    {
        var control=root.GetComponentInChildren<MuseumFlythrough>();control.spawnPosition=new Vector3(0,1.6f,-11);control.spawnEulerAngles=new Vector3(-14,0,0);
        var cc=control.GetComponent<CharacterController>();cc.enabled=false;control.transform.SetPositionAndRotation(control.spawnPosition,Quaternion.identity);cc.enabled=true;
        control.viewCamera.transform.localRotation=Quaternion.Euler(-14,0,0);
        foreach(var c in root.GetComponentsInChildren<Camera>())
        {
            if(c.name.Contains("entrance")){c.transform.position=control.spawnPosition;c.transform.LookAt(new Vector3(0,10,18));}
            if(c.name.Contains("basin")){c.transform.position=new Vector3(3.1f,3.2f,-13.5f);c.transform.LookAt(new Vector3(0,9,18));c.fieldOfView=65;}
            if(c.name.Contains("axonometric")){c.transform.position=new Vector3(55,47,-57);c.transform.LookAt(new Vector3(0,9,9));c.orthographicSize=34;}
            c.clearFlags=CameraClearFlags.Skybox;
        }
        root.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("Spawn |")).position=control.spawnPosition;
    }
    public static object Frame()
    {var sv=SceneView.lastActiveSceneView;if(sv!=null){sv.sceneLighting=true;sv.sceneViewState.showSkybox=true;sv.sceneViewState.showFog=true;sv.sceneViewState.showImageEffects=true;sv.LookAt(new Vector3(0,10,15),Quaternion.Euler(9,0,0),39,false,true);sv.Repaint();}return "Night gardens framed";}
}
