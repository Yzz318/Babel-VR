using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using BabelBlockout;
using Object=UnityEngine.Object;

// The reference is a planted palace, with a heavy podium, central ceremonial stair and cascading water.
public static class VillageLushPalace
{
    const string F="Assets/BabelBlockout/Village/LushPalace/";
    static Transform root,building,garden,water;
    static Material stone,blue,gold,earth,bark,green,olive,pink,ivory,flame,flow,still;
    static Dictionary<string,Mesh> cache=new Dictionary<string,Mesh>();
    static System.Random rng=new System.Random(7613);
    static int palms,trees,flowers,falls;

    public static object Build()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play mode first.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/02_Village_Blockout.unity")throw new Exception("Open 02 village first.");
        foreach(var s in new[]{"Materials","Meshes"})Directory.CreateDirectory(F+s);
        var backup=AssetDatabase.GenerateUniqueAssetPath("Assets/BabelBlockout/Village/Backups/02_Village_BeforeLushPalace.unity");
        EditorSceneManager.SaveScene(scene,backup,true);
        root=scene.GetRootGameObjects().First(g=>g.name.StartsWith("02 VILLAGE")).transform;
        var old=root.Cast<Transform>().First(t=>t.name.StartsWith("03 "));
        Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Redesign lush hanging garden palace");
        Undo.DestroyObjectImmediate(old.gameObject);
        var oldPlants=root.Cast<Transform>().FirstOrDefault(t=>t.name.StartsWith("09 "));
        if(oldPlants!=null)Undo.DestroyObjectImmediate(oldPlants.gameObject);
        building=Group("03 Royal hanging gardens | monumental palace");
        garden=Group("09 Lush gardens | palms trees flowers and vines");
        water=Group("11 Cascades pools and flowing channels");
        LoadMaterials();Podium();RoyalGate();UpperGardens();Greenery();WaterSystem();Context();
        var controller=root.GetComponentInChildren<MuseumFlythrough>();
        controller.spawnPosition=new Vector3(0,1.6f,-13.5f);controller.spawnEulerAngles=new Vector3(-15,0,0);
        var cc=controller.GetComponent<CharacterController>();cc.enabled=false;controller.transform.SetPositionAndRotation(controller.spawnPosition,Quaternion.identity);cc.enabled=true;
        controller.viewCamera.transform.localRotation=Quaternion.Euler(-15,0,0);
        root.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("Spawn |")).position=controller.spawnPosition;
        root.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("Exit |")).position=new Vector3(0,8.5f,23);
        foreach(var c in root.GetComponentsInChildren<Camera>())
        {
            if(c.name.Contains("axonometric")){c.transform.position=new Vector3(60,49,-49);c.transform.LookAt(new Vector3(0,10,18));c.orthographicSize=39;}
            if(c.name.Contains("basin")){c.transform.position=new Vector3(4,3.6f,-16);c.transform.LookAt(new Vector3(0,10,26));c.fieldOfView=67;}
            if(c.name.Contains("entrance")){c.transform.position=controller.spawnPosition;c.transform.LookAt(new Vector3(0,10,26));}
        }
        var lighting=root.Cast<Transform>().First(t=>t.name.StartsWith("05 "));
        foreach(var l in lighting.GetComponentsInChildren<Light>().Where(l=>l.name.Contains("gate interior")))
        {l.transform.position=new Vector3(0,10.5f,l.transform.position.z<20?21:24);l.intensity=13;l.range=10;}
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Frame();
        return new{scene=scene.path,backup,palaceWidth=44.8f,terraces=3,palms,trees,flowerBeds=flowers,waterfalls=falls,objects=root.GetComponentsInChildren<Transform>(true).Length};
    }
    static Transform Group(string n,Transform parent=null)
    {var t=new GameObject(n).transform;t.SetParent(parent==null?root:parent,false);return t;}
    static Material Mat(string n,Color c,float smooth=.15f)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=n};m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",smooth);
        AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(F+"Materials/"+n+".mat"));return m;
    }
    static void LoadMaterials()
    {
        string old="Assets/BabelBlockout/Village/NightGardens/Materials/";
        stone=AssetDatabase.LoadAssetAtPath<Material>(old+"Cream limestone.mat");blue=AssetDatabase.LoadAssetAtPath<Material>(old+"Lapis blue glazed brick.mat");gold=AssetDatabase.LoadAssetAtPath<Material>(old+"Ochre gold inlay.mat");flame=AssetDatabase.LoadAssetAtPath<Material>(old+"Brazier flame.mat");
        earth=Mat("Rich garden earth",new Color(.13f,.095f,.045f));bark=Mat("Palm and tree bark",new Color(.24f,.13f,.055f));
        green=Mat("Deep green leaves",new Color(.07f,.25f,.095f));olive=Mat("Fresh olive leaves",new Color(.19f,.34f,.075f));
        foreach(var m in new[]{green,olive})m.SetFloat("_Cull",0);
        pink=Mat("Garden flowers coral",new Color(.82f,.28f,.31f));ivory=Mat("Garden flowers ivory",new Color(.95f,.81f,.52f));
        var shader=Shader.Find("Babel/Flowing Garden Water");if(shader==null)throw new Exception("Water shader missing.");
        flow=new Material(shader){name="Flowing waterfall sheets"};flow.SetFloat("_Vertical",1);flow.SetFloat("_FlowSpeed",1.1f);
        flow.SetColor("_BaseColor",new Color(.055f,.24f,.32f,.8f));flow.SetColor("_FoamColor",new Color(.55f,.72f,.77f,1));
        AssetDatabase.CreateAsset(flow,F+"Materials/Flowing_Waterfalls.mat");
        still=new Material(flow){name="Rippling garden pools"};still.SetFloat("_Vertical",0);still.SetFloat("_FlowSpeed",.45f);AssetDatabase.CreateAsset(still,F+"Materials/Rippling_Pools.mat");
    }
    static GameObject Shape(string n,PrimitiveType type,Vector3 p,Vector3 s,Material m,Transform parent,bool collision=true)
    {var g=GameObject.CreatePrimitive(type);g.name=n;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=m;if(!collision)Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
    static GameObject Box(string n,Vector3 p,Vector3 s,Material m,Transform parent,bool collision=true)=>Shape(n,PrimitiveType.Cube,p,s,m,parent,collision);
    static GameObject MeshGO(string n,Mesh mesh,Material m,Vector3 p,Transform parent,bool collision=false)
    {var g=new GameObject(n,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent,false);g.transform.localPosition=p;g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=m;if(collision)g.AddComponent<MeshCollider>().sharedMesh=mesh;return g;}
    static Mesh SaveMesh(string n,List<Vector3> v,List<int> t,List<Vector2> uv=null)
    {var m=new Mesh{name=n};m.SetVertices(v);m.SetTriangles(t,0);if(uv!=null)m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(F+"Meshes/"+n+".asset"));return m;}
    static Mesh ArchMesh(float r,float depth,float above=0)
    {
        string key=$"Arc_{r:F2}_{depth:F2}_{above:F2}";if(cache.TryGetValue(key,out var m))return m;
        var v=new List<Vector3>();var t=new List<int>();
        void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int j=v.Count;v.AddRange(new[]{a,b,c,d});t.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});}
        for(int i=0;i<20;i++)
        {
            float a=i*Mathf.PI/20,b=(i+1)*Mathf.PI/20;
            Vector3 I(float f,float z)=>new Vector3(Mathf.Cos(f)*r,Mathf.Sin(f)*r,z);
            Vector3 O(float f,float z)=>above>0?new Vector3(Mathf.Cos(f)*r,above,z):new Vector3(Mathf.Cos(f)*(r+.42f),Mathf.Sin(f)*(r+.42f),z);
            Q(I(a,-depth/2),I(b,-depth/2),O(b,-depth/2),O(a,-depth/2));Q(I(b,depth/2),I(a,depth/2),O(a,depth/2),O(b,depth/2));Q(I(a,depth/2),I(b,depth/2),I(b,-depth/2),I(a,-depth/2));Q(O(a,-depth/2),O(b,-depth/2),O(b,depth/2),O(a,depth/2));
        }
        m=SaveMesh(key,v,t);cache[key]=m;return m;
    }
    static void Arch(string n,Vector3 p,float width,float h,float depth,Transform parent)
    {
        var g=Group(n,parent);g.localPosition=p;float r=width/2,spring=h-r;
        for(int s=-1;s<=1;s+=2){Box("Carved pier",new Vector3(s*(r+.21f),spring/2,0),new Vector3(.42f,spring,depth),stone,g);Box("Gold capital",new Vector3(s*(r+.21f),spring-.05f,0),new Vector3(.63f,.22f,depth+.13f),gold,g);}
        MeshGO("Arch voussoirs",ArchMesh(r,depth),stone,Vector3.up*spring,g,true);
    }
    static void Deck(string n,Vector3 p,float w,float d,bool centerOpening=false)
    {
        Box(n+" slab",p,new Vector3(w,.45f,d),stone,building);Box(n+" lapis frieze",p-Vector3.up*.25f,new Vector3(w+.16f,.35f,d+.16f),blue,building);Box(n+" gold course",p-Vector3.up*.46f,new Vector3(w+.24f,.1f,d+.24f),gold,building);
        for(int s=-1;s<=1;s+=2)Box(n+" side balustrade",p+new Vector3(s*(w/2-.2f),.59f,0),new Vector3(.4f,.9f,d),stone,building);
        Box(n+" rear balustrade",p+new Vector3(0,.59f,d/2-.2f),new Vector3(w,.9f,.4f),stone,building);
        if(centerOpening)for(int s=-1;s<=1;s+=2)Box(n+" front balustrade",p+new Vector3(s*(w+9)/4,.59f,-d/2+.2f),new Vector3((w-9)/2,.9f,.4f),stone,building);
        else Box(n+" front balustrade",p+new Vector3(0,.59f,-d/2+.2f),new Vector3(w,.9f,.4f),stone,building);
    }
    static void Stairs(string n,Vector3 start,float width,float run,float rise,int count)
    {
        var g=Group(n,building);float depth=run/(count-1);
        for(int i=0;i<count;i++){float h=(i+1)*rise/count;Box("Processional step",start+new Vector3(0,h/2,i*depth),new Vector3(width,h,depth+.01f),stone,g);}
        float angle=-Mathf.Atan2(rise,run)*Mathf.Rad2Deg;
        for(int s=-1;s<=1;s+=2){var rail=Box("Stone stair parapet",start+new Vector3(s*(width/2+.2f),rise/2+.65f,run/2),new Vector3(.38f,.75f,Mathf.Sqrt(run*run+rise*rise)),stone,g);rail.transform.localRotation=Quaternion.Euler(angle,0,0);}
    }
    static void Podium()
    {
        for(int s=-1;s<=1;s+=2)
        {
            Box("Massive palace podium",new Vector3(s*13,3.6f,29),new Vector3(18,7.2f,26),stone,building);
            Box("Lapis podium relief field",new Vector3(s*13,3.65f,15.92f),new Vector3(15.3f,5,.16f),blue,building,false);
            for(int j=-1;j<=1;j++)Rosette(new Vector3(s*13+j*4.2f,3.7f,15.78f),1.9f);
            Box("Podium end buttress",new Vector3(s*21.25f,4,15.5f),new Vector3(1,8,1.4f),stone,building);
            Torch(new Vector3(s*6.7f,.1f,12.5f),4.1f);
        }
        Deck("First planted terrace",new Vector3(0,7.25f,29),44.8f,26.6f,true);
        Stairs("Broad central ceremonial stair",new Vector3(0,.02f,1.7f),8,13.9f,7.45f,48);
    }
    static void RoyalGate()
    {
        const float foot=7.475f;
        for(int s=-1;s<=1;s+=2)
        {
            Box("Royal gate pylon",new Vector3(s*5.5f,foot+3.5f,22),new Vector3(5.5f,7,4.5f),stone,building);
            Box("Royal blue gate face",new Vector3(s*5.5f,foot+3.4f,19.68f),new Vector3(4.5f,5.8f,.14f),blue,building,false);
            for(int j=0;j<3;j++)Rosette(new Vector3(s*5.5f,foot+1.4f+j*1.9f,19.55f),.85f);
            for(int k=-2;k<=2;k++)Box("Royal coping merlon",new Vector3(s*5.5f+k*1.05f,foot+7.4f,22),new Vector3(.55f,.6f,4.8f),stone,building);
            Torch(new Vector3(s*8.3f,foot,18.3f),2.5f);
            for(int j=0;j<2;j++)Arch("First terrace wing colonnade",new Vector3(s*(10.8f+j*4.7f),foot,20.15f),3.2f,6.6f,1.1f,building);
            Box("Wing column entablature",new Vector3(s*13.2f,14.4f,20.15f),new Vector3(9.8f,.5f,1.35f),stone,building);
        }
        Arch("Monumental arched royal doorway",new Vector3(0,foot,19.5f),4.6f,6.3f,.7f,building);
        MeshGO("Royal gate spandrel",ArchMesh(2.3f,4.5f,3.25f),stone,new Vector3(0,foot+4,22),building,true);
        Box("Royal gate floor",new Vector3(0,7.35f,22),new Vector3(5.4f,.25f,5),stone,building);
        Box("03 connection rear wall",new Vector3(0,11.4f,24.35f),new Vector3(5.4f,8,.2f),earth,building);
        var amber=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/Babylon/Materials/Warm entry diffuser.mat");
        Box("Next interior warm doorway",new Vector3(0,10.25f,24.2f),new Vector3(3.6f,5.3f,.03f),amber,building,false);
    }
    static void UpperGardens()
    {
        Deck("Second planted terrace",new Vector3(0,14.95f,30.5f),35.5f,22);
        Deck("Third planted terrace",new Vector3(0,21.25f,32),25.5f,17);
        foreach(float x in new[]{-10,-5,0,5,10})Arch("Upper palace garden arcade",new Vector3(x,15.175f,23.8f),3.6f,5.45f,1.1f,building);
        for(int s=-1;s<=1;s+=2)
        {
            Box("Upper palace wing",new Vector3(s*14.8f,18,32),new Vector3(4.7f,5.6f,14),stone,building);
            Box("Recessed blue upper panel",new Vector3(s*14.8f,17.9f,24.94f),new Vector3(3.1f,3.8f,.1f),blue,building,false);
            Stairs("Side terrace ascent",new Vector3(s*19,7.475f,20),2.3f,14,7.7f,44);
            Box("Terrace stair landing bridge",new Vector3(s*18.5f,14.95f,35.3f),new Vector3(4,.45f,2.4f),stone,building);
            Torch(new Vector3(s*16.5f,15.175f,21),2.7f);
            Torch(new Vector3(s*10.3f,21.475f,24.5f),2.5f);
        }
        // Side openings let the two outer stairs join the second terrace.
        foreach(var t in building.GetComponentsInChildren<Transform>().Where(t=>t.name=="Second planted terrace side balustrade").ToArray())
        {
            float x=t.localPosition.x;Object.DestroyImmediate(t.gameObject);
            Box("Second terrace side rail front",new Vector3(x,15.54f,26.5f),new Vector3(.4f,.9f,14),stone,building);
            Box("Second terrace side rail rear",new Vector3(x,15.54f,39.8f),new Vector3(.4f,.9f,3.4f),stone,building);
        }
        Box("Crown temple rear hall",new Vector3(0,24.2f,35),new Vector3(13,5.5f,8),stone,building);
        foreach(float x in new[]{-4.6f,0,4.6f})Arch("Crown garden pavilion",new Vector3(x,21.475f,27.2f),3.2f,5.15f,.8f,building);
        Box("Crown pavilion roof",new Vector3(0,27.25f,32),new Vector3(15.4f,.5f,10.8f),stone,building);
        Box("Crown lapis frieze",new Vector3(0,26.9f,26.5f),new Vector3(15.6f,.38f,.25f),blue,building,false);
        for(int i=-9;i<=9;i++)Box("Crown parapet teeth",new Vector3(i*.8f,27.9f,26.6f),new Vector3(.42f,.7f,.6f),stone,building);
        for(int s=-1;s<=1;s+=2)Torch(new Vector3(s*7.1f,27.5f,27.5f),3.1f);
    }
    static void Rosette(Vector3 p,float size)
    {var g=Group("Golden floral relief",building);g.localPosition=p;foreach(var xy in new[]{Vector2.zero,new Vector2(-.35f,0),new Vector2(.35f,0),new Vector2(0,-.35f),new Vector2(0,.35f)})Box("Relief inlay",new Vector3(xy.x*size,xy.y*size,0),new Vector3(size*.3f,size*.3f,.12f),gold,g,false);}
    static void Torch(Vector3 p,float h)
    {
        var g=Group("Palace beacon",building);g.position=p;Box("Carved beacon shaft",Vector3.up*h/2,new Vector3(.6f,h,.6f),stone,g);Box("Beacon capital",Vector3.up*h,new Vector3(.94f,.24f,.94f),gold,g);
        Shape("Warm fire",PrimitiveType.Sphere,Vector3.up*(h+.45f),new Vector3(.4f,.75f,.4f),flame,g,false);
        var l=Group("Amber beacon light",g).gameObject.AddComponent<Light>();l.transform.localPosition=Vector3.up*(h+.55f);l.type=LightType.Point;l.color=new Color(1,.63f,.28f);l.intensity=16;l.range=9;
    }
    static void Bed(Vector3 p,float w,float d)
    {
        flowers++;Box("Flower bed stone edge",p+Vector3.up*.2f,new Vector3(w,.4f,d),stone,garden);Box("Flower bed earth",p+Vector3.up*.42f,new Vector3(w-.12f,.05f,d-.12f),earth,garden,false);
        Shape("Dense low planting",PrimitiveType.Sphere,p+Vector3.up*.53f,new Vector3(w-.1f,.5f,d-.1f),green,garden,false);
        for(int i=0;i<10;i++){var q=p+new Vector3(((float)rng.NextDouble()-.5f)*(w-.3f),.72f,((float)rng.NextDouble()-.5f)*(d-.3f));Shape("Garden blossom",PrimitiveType.Sphere,q,new Vector3(.18f,.10f,.18f),i%3==0?pink:ivory,garden,false);}
    }
    static Mesh PalmLeaf()
    {
        if(cache.TryGetValue("PalmFrond",out var old))return old;var v=new List<Vector3>();var t=new List<int>();
        for(int i=0;i<=10;i++){float u=i/10f,width=Mathf.Sin(u*Mathf.PI)*.17f;float y=Mathf.Sin(u*Mathf.PI)*.18f-u*u*.28f;v.Add(new Vector3(u,y,-width));v.Add(new Vector3(u,y,width));if(i<10){int j=i*2;t.AddRange(new[]{j,j+1,j+2,j+1,j+3,j+2});}}
        var m=SaveMesh("PalmFrond",v,t);cache["PalmFrond"]=m;return m;
    }
    static void Palm(Vector3 p,float h)
    {
        palms++;var g=Group("Date palm",garden);g.position=p;Shape("Palm trunk",PrimitiveType.Cylinder,Vector3.up*h*.45f,new Vector3(.29f,h*.45f,.29f),bark,g,false);
        for(int i=0;i<9;i++){var f=MeshGO("Palm frond",PalmLeaf(),i%3==0?olive:green,new Vector3(0,h*.92f,0),g);f.transform.localScale=Vector3.one*h*.75f;f.transform.localRotation=Quaternion.Euler(0,i*40+(float)rng.NextDouble()*12,-5-i%3*7);}
    }
    static void Tree(Vector3 p,float h)
    {
        trees++;var g=Group("Spreading garden tree",garden);g.position=p;Shape("Tree trunk",PrimitiveType.Cylinder,Vector3.up*h*.33f,new Vector3(.34f,h*.33f,.34f),bark,g,false);
        for(int i=0;i<11;i++){float angle=i*2.4f,r=(i%3)*h*.14f;var q=new Vector3(Mathf.Cos(angle)*r,h*(.66f+(i%3)*.08f),Mathf.Sin(angle)*r);Shape("Irregular leaf canopy",PrimitiveType.Sphere,q,new Vector3(h*.48f,h*.34f,h*.46f),i%3==0?olive:green,g,false);}
    }
    static void Vine(Vector3 p,float length)
    {
        string key="Vine"+length.ToString("F1");if(!cache.TryGetValue(key,out var mesh))
        {
            var v=new List<Vector3>();var t=new List<int>();
            for(int stem=0;stem<3;stem++)for(float y=0;y<length-stem*.18f;y+=.22f)
            {float x=(stem-1)*.18f+Mathf.Sin(y*2+stem)*.12f;float side=((int)(y/.22f)%2==0?1:-1);int j=v.Count;var c=new Vector3(x,-y,0);v.AddRange(new[]{c+new Vector3(0,.09f,0),c+new Vector3(side*.22f,-.01f,.02f),c+new Vector3(side*.08f,-.19f,0),c+new Vector3(-side*.06f,-.03f,-.015f)});t.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});}
            mesh=SaveMesh(key,v,t);cache[key]=mesh;
        }
        MeshGO("Cascading vine leaves",mesh,green,p,garden);
    }
    static void Greenery()
    {
        foreach(var level in new[]{new Vector4(21,7.475f,16.3f,40),new Vector4(16.6f,15.175f,20.1f,39.7f),new Vector4(11.8f,21.475f,24.2f,39.7f)})
        {
            for(float x=-level.x;x<=level.x;x+=3)
            {if(level.y<8&&Mathf.Abs(x)<5)continue;Bed(new Vector3(x,level.y,level.z),2.3f,1.2f);Vine(new Vector3(x,level.y+.5f,level.z-.7f),2.2f+(float)rng.NextDouble()*1.9f);}
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<3;i++){float z=level.z+3.5f+i*5.3f;if(z>level.w)continue;Bed(new Vector3(s*(level.x-.7f),level.y,z),1.7f,2);Palm(new Vector3(s*(level.x-.7f),level.y+.45f,z),4.3f+(i%2)*.7f);}
                Tree(new Vector3(s*(level.x-3),level.y,level.w-1.5f),4.6f);
            }
        }
        foreach(int s in new[]{-1,1})
        {
            foreach(float z in new[]{-7f,1f,9f}){Bed(new Vector3(s*7,0,z),1.6f,2.2f);Palm(new Vector3(s*7,.45f,z),3.8f);}
            foreach(float z in new[]{-5f,4f})Bed(new Vector3(s*11,0,z),3.6f,1.5f);
        }
        foreach(var h in root.GetComponentsInChildren<Transform>().Where(t=>t.name.Contains("courtyard dwelling")))
        {var cap=h.Find("Entrance lintel");float y=cap.localPosition.y+cap.localScale.y/2;var p=h.TransformPoint(new Vector3(0,y+.25f,0));Bed(p,1.7f,1.4f);}
    }
    static Mesh WaterPlane()
    {
        if(cache.TryGetValue("WaterPlane",out var m))return m;
        m=SaveMesh("WaterPlane",new List<Vector3>{new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(-.5f,1,0),new Vector3(.5f,1,0)},new List<int>{0,2,1,1,2,3},new List<Vector2>{new Vector2(0,0),new Vector2(1,0),new Vector2(0,1),new Vector2(1,1)});cache["WaterPlane"]=m;return m;
    }
    static void Pool(Vector3 p,float w,float d)
    {
        Box("Catch basin foundation",p+Vector3.up*.07f,new Vector3(w+.5f,.14f,d+.5f),blue,water);
        for(int s=-1;s<=1;s+=2){Box("Catch basin edge",p+new Vector3(s*(w/2+.13f),.28f,0),new Vector3(.26f,.42f,d+.5f),stone,water);Box("Catch basin edge",p+new Vector3(0,.28f,s*(d/2+.13f)),new Vector3(w,.42f,.26f),stone,water);}
        var plane=MeshGO("Rippling pool water",WaterPlane(),still,p+new Vector3(0,.24f,-d/2),water);plane.transform.localRotation=Quaternion.Euler(90,0,0);plane.transform.localScale=new Vector3(w,d,1);
    }
    static void Fall(Vector3 bottom,float width,float height)
    {
        falls++;var g=MeshGO("Flowing waterfall",WaterPlane(),flow,bottom,water);g.transform.localScale=new Vector3(width,height,1);
        Shape("Waterfall splash foam",PrimitiveType.Sphere,bottom+new Vector3(0,.2f,-.35f),new Vector3(width*1.2f,.25f,1),ivory,water,false);
        var l=Group("Waterfall reflected moonlight",water).gameObject.AddComponent<Light>();l.transform.position=bottom+new Vector3(0,height*.35f,-1.3f);l.type=LightType.Point;l.color=new Color(.18f,.53f,.7f);l.intensity=5;l.range=height*.8f+2;
    }
    static void Channel(Vector3 a,Vector3 b,float width)
    {
        Vector3 c=(a+b)/2;float length=Vector3.Distance(a,b);var g=Group("Flowing irrigation channel",water);g.position=c;g.rotation=Quaternion.LookRotation((b-a).normalized);
        Box("Channel bed",Vector3.up*.04f,new Vector3(width+.24f,.08f,length),blue,g);
        for(int s=-1;s<=1;s+=2)Box("Channel stone coping",new Vector3(s*(width/2+.12f),.16f,0),new Vector3(.24f,.25f,length),stone,g);
        var plane=MeshGO("Flowing channel water",WaterPlane(),still,new Vector3(0,.13f,-length/2),g);plane.transform.localRotation=Quaternion.Euler(90,0,0);plane.transform.localScale=new Vector3(width,length,1);
    }
    static void WaterSystem()
    {
        for(int s=-1;s<=1;s+=2)
        {
            Pool(new Vector3(s*9.4f,21.475f,24.25f),2.4f,1.5f);Fall(new Vector3(s*9.4f,15.42f,23.3f),1.9f,6.3f);
            Pool(new Vector3(s*9.4f,15.175f,22.8f),3.2f,2.1f);
            Channel(new Vector3(s*9.4f,15.175f,22),new Vector3(s*14.9f,15.175f,20.15f),1);
            Fall(new Vector3(s*14.9f,7.72f,19.35f),2.2f,7.7f);Pool(new Vector3(s*14.9f,7.475f,18.9f),3.4f,2.2f);
            Channel(new Vector3(s*14.9f,7.475f,18.2f),new Vector3(s*17.5f,7.475f,16.1f),1.1f);
            Fall(new Vector3(s*17.5f,.25f,15.48f),2.7f,7.55f);Pool(new Vector3(s*17.5f,0,14.4f),4.1f,2.8f);
            Channel(new Vector3(s*17.5f,0,13),new Vector3(s*17.5f,0,-6.5f),1.1f);
            Channel(new Vector3(s*17.5f,0,-6.5f),new Vector3(s*2.5f,0,-6.5f),1.1f);
            Box("Plaza waterway crossing bridge",new Vector3(s*5,.22f,-6.5f),new Vector3(2.4f,.18f,2.2f),stone,water);
        }
        var basin=root.GetComponentsInChildren<Renderer>().First(r=>r.name.Contains("Still water"));basin.sharedMaterial=still;
    }
    static void Context()
    {
        var foundation=root.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("Village foundation"));foundation.name="Village and palace foundation | 48 x 68u";foundation.position=new Vector3(0,-.25f,14);foundation.localScale=new Vector3(48,.5f,68);
        foreach(var t in root.GetComponentsInChildren<Transform>())
        {
            if(t.name=="Village enclosure wall"||t.name=="Village enclosure coping"){t.position=new Vector3(t.position.x,t.position.y,13);t.localScale=new Vector3(t.localScale.x,t.localScale.y,68);}
            if(t.name=="Rear precinct wall")t.position=new Vector3(0,2,46.7f);
            if(t.name=="Invisible flythrough limit"&&t.localScale.z<1&&t.position.z>0)t.position=new Vector3(0,20,49.4f);
            if(t.name=="Invisible flythrough limit"&&t.localScale.x<1){t.position=new Vector3(t.position.x,20,13);t.localScale=new Vector3(.4f,40,74);}
            if(t.name=="Invisible flythrough limit"&&t.localScale.y<1){t.position=new Vector3(0,40,13);t.localScale=new Vector3(51,.4f,74);}
        }
        // Remove the original short central approach, now superseded by the ceremonial stair.
        foreach(var t in root.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Sanctuary ramp")||t.name=="Sanctuary side step"||t.name=="Sanctuary approach").ToArray())Object.DestroyImmediate(t.gameObject);
    }
    public static object Frame()
    {var sv=SceneView.lastActiveSceneView;if(sv!=null){sv.sceneLighting=true;sv.sceneViewState.showSkybox=true;sv.sceneViewState.showFog=true;sv.sceneViewState.showImageEffects=true;sv.LookAt(new Vector3(0,11,27),Quaternion.Euler(11,0,0),45,false,true);sv.Repaint();}return "Lush palace arrival framed";}

    public static object Finish()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play mode first.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        root=scene.GetRootGameObjects().First(g=>g.name.StartsWith("02 VILLAGE")).transform;
        if(root.Find("12 Completed garden spillways")!=null)return "Garden finishing already applied";
        building=root.Cast<Transform>().First(t=>t.name.StartsWith("03 "));garden=root.Cast<Transform>().First(t=>t.name.StartsWith("09 "));water=root.Cast<Transform>().First(t=>t.name.StartsWith("11 "));
        string old="Assets/BabelBlockout/Village/NightGardens/Materials/";
        stone=AssetDatabase.LoadAssetAtPath<Material>(old+"Cream limestone.mat");bark=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Palm and tree bark.mat");green=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Deep green leaves.mat");olive=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Fresh olive leaves.mat");
        foreach(var t in garden.Cast<Transform>())
        {
            if(t.name=="Dense low planting"){t.position+=Vector3.up*.37f;var s=t.localScale;s.y=1.2f;t.localScale=s;}
            if(t.name=="Garden blossom")t.position+=Vector3.up*.64f;
        }
        foreach(var t in building.GetComponentsInChildren<Transform>().Where(t=>t.name.EndsWith("front balustrade")).ToArray())Object.DestroyImmediate(t.gameObject);
        void Rail(float y,float z,float[][] intervals)
        {foreach(var i in intervals)Box("Garden parapet with open spillways",new Vector3((i[0]+i[1])/2,y,z),new Vector3(i[1]-i[0],.9f,.4f),stone,building);}
        Rail(7.84f,15.9f,new[]{new[]{-22.4f,-19.1f},new[]{-15.9f,-4.5f},new[]{4.5f,15.9f},new[]{19.1f,22.4f}});
        Rail(15.54f,19.7f,new[]{new[]{-17.75f,-16.35f},new[]{-13.45f,13.45f},new[]{16.35f,17.75f}});
        Rail(21.84f,23.7f,new[]{new[]{-12.75f,-10.65f},new[]{-8.15f,8.15f},new[]{10.65f,12.75f}});
        foreach(var ch in water.Cast<Transform>().Where(t=>t.name=="Flowing irrigation channel"))
        {
            if(ch.position.y<7)continue;
            var bed=ch.Find("Channel bed");float len=bed.localScale.z;
            var a=ch.TransformPoint(new Vector3(0,0,-len/2));var b=ch.TransformPoint(new Vector3(0,0,len/2));
            b.z=ch.position.y>14?19.35f:15.48f;
            float newLen=Vector3.Distance(a,b);ch.position=(a+b)/2;ch.rotation=Quaternion.LookRotation((b-a).normalized);
            foreach(Transform t in ch)
            {
                if(t.name=="Flowing channel water"){t.localPosition=new Vector3(0,.13f,-newLen/2);t.localScale=new Vector3(t.localScale.x,newLen,1);}
                else{var s=t.localScale;s.z=newLen;t.localScale=s;}
            }
        }
        foreach(var t in water.Cast<Transform>().Where(t=>t.name=="Flowing waterfall"))
        {var s=t.localScale;if(t.position.y<1)s.y=7.4f;else if(t.position.y<10)s.y=7.6f;t.localScale=s;}
        // Clear the side channels by moving the residential rows outward, without scaling the palace.
        var homes=root.GetComponentsInChildren<Transform>().Where(t=>t.name.Contains("courtyard dwelling")&&(t.name.StartsWith("A")||t.name.StartsWith("B"))).ToArray();
        foreach(var h in homes)
        {
            var before=h.position;var after=new Vector3(Mathf.Sign(before.x)*26,before.y,before.z);var delta=after-before;
            foreach(Transform t in garden)
                if(t.position.y>3.4f&&t.position.y<7.3f&&Mathf.Abs(t.position.x-before.x)<1.4f&&Mathf.Abs(t.position.z-before.z)<1.4f)t.position+=delta;
            var lamps=root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Warm brazier"&&Mathf.Abs(t.position.x)>10&&Mathf.Abs(t.position.z-before.z)<4&&Mathf.Abs(t.position.x-before.x)<7).ToArray();
            foreach(var lamp in lamps)lamp.position+=delta;
            h.position=after;
        }
        foreach(var t in root.GetComponentsInChildren<Transform>())
        {
            if(t.name.StartsWith("Village and palace foundation")){t.localScale=new Vector3(64,.5f,68);t.name="Village and palace foundation | 64 x 68u";}
            if(t.name=="Village enclosure wall"||t.name=="Village enclosure coping")t.position=new Vector3(Mathf.Sign(t.position.x)*32,t.position.y,t.position.z);
            if(t.name=="Arrival enclosure wall"){t.position=new Vector3(Mathf.Sign(t.position.x)*19,t.position.y,-20.7f);t.localScale=new Vector3(26,t.localScale.y,t.localScale.z);}
            if(t.name=="Rear precinct wall")t.localScale=new Vector3(64,4,.8f);
            if(t.name=="Invisible flythrough limit"&&t.localScale.x<1)t.position=new Vector3(Mathf.Sign(t.position.x)*33.4f,t.position.y,t.position.z);
            if(t.name=="Invisible flythrough limit"&&t.localScale.z<1)t.localScale=new Vector3(67,40,.4f);
            if(t.name=="Invisible flythrough limit"&&t.localScale.y<1)t.localScale=new Vector3(67,.4f,74);
        }
        foreach(int s in new[]{-1,1})
        {
            Tree(new Vector3(s*11.2f,7.475f,18),5.2f);
            Tree(new Vector3(s*7.2f,15.175f,25),4.4f);
            var g=Group("Soft warm garden fill",building);g.position=new Vector3(s*11,10,15.5f);var l=g.gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.74f,.42f);l.intensity=9;l.range=11;
            var upper=Group("Upper garden fill",building);upper.position=new Vector3(s*7,18,22);var ul=upper.gameObject.AddComponent<Light>();ul.type=LightType.Point;ul.color=new Color(.58f,.72f,1);ul.intensity=5;ul.range=9;
        }
        var camera=root.GetComponentsInChildren<Camera>().First(c=>c.name.Contains("basin"));camera.transform.position=new Vector3(0,4.8f,-17);camera.transform.LookAt(new Vector3(0,11,26));
        Group("12 Completed garden spillways");AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Spillways opened, garden planting raised, residential lanes cleared";
    }

    public static object MorePlantsAndNaturalWater()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play mode first.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();root=scene.GetRootGameObjects().First(g=>g.name.StartsWith("02 VILLAGE")).transform;
        if(root.Find("13 Dense planting and natural water")!=null)return "Dense garden finish already applied";
        building=root.Cast<Transform>().First(t=>t.name.StartsWith("03 "));garden=root.Cast<Transform>().First(t=>t.name.StartsWith("09 "));water=root.Cast<Transform>().First(t=>t.name.StartsWith("11 "));
        bark=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Palm and tree bark.mat");green=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Deep green leaves.mat");olive=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Fresh olive leaves.mat");
        flow=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Flowing_Waterfalls.mat");still=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Rippling_Pools.mat");
        flow.SetColor("_BaseColor",new Color(.04f,.075f,.09f,.62f));flow.SetColor("_FoamColor",new Color(.54f,.65f,.69f,1));flow.SetFloat("_FlowSpeed",.82f);
        still.SetColor("_BaseColor",new Color(.018f,.052f,.07f,.87f));still.SetColor("_FoamColor",new Color(.20f,.30f,.34f,1));still.SetFloat("_FlowSpeed",.3f);
        EditorUtility.SetDirty(flow);EditorUtility.SetDirty(still);
        foreach(var t in water.GetComponentsInChildren<Transform>().Where(t=>t.name=="Waterfall splash foam"))t.gameObject.SetActive(false);
        int broadleaf=0,curtains=0;
        void Broadleaf(Vector3 p,float size)
        {
            broadleaf++;var g=Group("Broadleaf understory plant",garden);g.position=p;
            for(int i=0;i<7;i++)
            {var f=MeshGO("Large tropical leaf",PalmLeaf(),i%2==0?green:olive,new Vector3(0,size*.42f,0),g);f.transform.localScale=new Vector3(size,size,size*1.6f);f.transform.localRotation=Quaternion.Euler(0,i*51.4f,-25-(i%3)*9);}
        }
        foreach(var level in new[]{new Vector3(20.5f,7.475f,16.5f),new Vector3(16.2f,15.175f,20.5f),new Vector3(11.5f,21.475f,24.5f)})
        {
            float fallX=level.y<8?17.5f:level.y<16?14.9f:9.4f;
            for(float x=-level.x;x<=level.x;x+=2.2f)
            {
                if(level.y<8&&Mathf.Abs(x)<5.1f)continue;
                if(Mathf.Abs(Mathf.Abs(x)-fallX)<1.7f)continue;
                Broadleaf(new Vector3(x,level.y+.45f,level.z+.7f),1.35f+(float)rng.NextDouble()*.55f);
                Vine(new Vector3(x+.5f,level.y+.8f,level.z-.65f),2.8f+(float)rng.NextDouble()*1.8f);curtains++;
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<3;j++)Broadleaf(new Vector3(s*(level.x-.6f),level.y+.4f,level.z+4+j*4),1.6f);
                Tree(new Vector3(s*(level.x-3.8f),level.y,level.z+6.5f),4.6f);
            }
        }
        foreach(int s in new[]{-1,1})
        {
            foreach(float z in new[]{-9f,-2f,5f,11f})Broadleaf(new Vector3(s*11.7f,.35f,z),1.6f);
            Tree(new Vector3(s*12.3f,0,-1),4.2f);
            Tree(new Vector3(s*10.6f,0,8),4.7f);
        }
        Group("13 Dense planting and natural water");AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return new{additionalBroadleafPlants=broadleaf,additionalVineCurtains=curtains,additionalTrees=trees,water="Fine falling streams, dark pools, Fresnel and light highlights"};
    }
}
