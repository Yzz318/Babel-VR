using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static class GardenConstruction
{
    const string F="Assets/BabelBlockout/Village/Construction/";
    static Transform root;
    static Material timber,plank,rope,brick,brickLight;
    static List<object> hidden=new List<object>();
    static int pieces;
    sealed class Batch
    {
        public string name; public Material mat;
        public List<Vector3> v=new List<Vector3>(); public List<int> t=new List<int>();
        public Batch(string n,Material m){name=n;mat=m;}
        public void Box(Vector3 p,Vector3 s,Quaternion? rotation=null)
        {
            var q=rotation??Quaternion.identity;
            var c=new[]{new Vector3(-1,-1,-1),new Vector3(1,-1,-1),new Vector3(1,1,-1),new Vector3(-1,1,-1),new Vector3(-1,-1,1),new Vector3(1,-1,1),new Vector3(1,1,1),new Vector3(-1,1,1)};
            var faces=new[]{0,3,2,1,4,5,6,7,0,4,7,3,1,2,6,5,3,7,6,2,0,1,5,4};
            for(int f=0;f<6;f++){int j=v.Count;for(int k=0;k<4;k++)v.Add(p+q*Vector3.Scale(c[faces[f*4+k]],s*.5f));t.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});}
            pieces++;
        }
        public void Beam(Vector3 a,Vector3 b,float width,float depth=0)
        {Box((a+b)*.5f,new Vector3(width,depth==0?width:depth,Vector3.Distance(a,b)),Quaternion.LookRotation((b-a).normalized));}
        public void Rod(Vector3 a,Vector3 b,float radius,int sides=7)
        {
            var axis=(b-a).normalized;var u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;var w=Vector3.Cross(axis,u);
            for(int i=0;i<sides;i++)
            {float x=i*2*Mathf.PI/sides,y=(i+1)*2*Mathf.PI/sides;var r=(u*Mathf.Cos(x)+w*Mathf.Sin(x))*radius;var s=(u*Mathf.Cos(y)+w*Mathf.Sin(y))*radius;int j=v.Count;v.AddRange(new[]{a+r,b+r,b+s,a+s});t.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});}
            pieces++;
        }
        public GameObject Save(Transform parent)
        {
            var mesh=new Mesh{name=name};if(v.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(F+"Meshes/"+name.Replace(" | ","_")+".asset"));
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;go.isStatic=true;return go;
        }
    }
    static Transform Group(string n,Transform parent=null)
    {var g=new GameObject(n);g.transform.SetParent(parent??root,false);return g.transform;}
    static Material Mat(string n,Color c)
    {
        var m=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/"+n+".mat");if(m!=null)return m;
        m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=n};m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",.08f);m.enableInstancing=true;AssetDatabase.CreateAsset(m,F+"Materials/"+n+".mat");return m;
    }
    static void Tie(Batch r,Vector3 p)
    {
        for(int i=-1;i<=1;i++)
        {float y=p.y+i*.055f;float d=.16f;r.Beam(new Vector3(p.x-d,y,p.z-d),new Vector3(p.x+d,y,p.z-d),.045f);r.Beam(new Vector3(p.x+d,y,p.z-d),new Vector3(p.x+d,y,p.z+d),.045f);r.Beam(new Vector3(p.x+d,y,p.z+d),new Vector3(p.x-d,y,p.z+d),.045f);r.Beam(new Vector3(p.x-d,y,p.z+d),new Vector3(p.x-d,y,p.z-d),.045f);}
    }
    static void Scaffold(string name,float x0,float x1,float front,float rear,float bottom,float[] floors)
    {
        var parent=Group(name);var b=new Batch(name+" timber posts and diagonal braces",timber);var p=new Batch(name+" staggered plank decks",plank);var r=new Batch(name+" fibre lashings",rope);
        int bays=Mathf.RoundToInt((x1-x0)/2.6f);float bay=(x1-x0)/bays;float top=floors.Last()+1.15f;
        for(int i=0;i<=bays;i++)foreach(float z in new[]{front,rear})
        {
            float x=x0+bay*i;b.Rod(new Vector3(x,bottom,z),new Vector3(x,top+(i%2)*.15f,z),.115f);
            p.Box(new Vector3(x,bottom+.055f,z),new Vector3(.55f,.11f,.5f));
        }
        foreach(float y in floors)
        {
            foreach(float z in new[]{front,rear})
            {b.Beam(new Vector3(x0-.25f,y-.18f,z),new Vector3(x1+.25f,y-.18f,z),.17f);b.Beam(new Vector3(x0,y+1,z),new Vector3(x1,y+1,z),.095f);}
            for(int i=0;i<=bays;i++){float x=x0+bay*i;b.Beam(new Vector3(x,y-.13f,front-.22f),new Vector3(x,y-.13f,rear+.22f),.16f);Tie(r,new Vector3(x,y-.1f,front));Tie(r,new Vector3(x,y-.1f,rear));}
            for(int j=0;j<5;j++)
                p.Box(new Vector3((x0+x1)/2+(j%2)*.08f,y+.025f,Mathf.Lerp(front-.12f,rear+.12f,(j+.5f)/5)),new Vector3(x1-x0+.55f,.13f,(rear-front+.24f)/5-.025f));
        }
        float prev=bottom;
        foreach(float y in floors)
        {
            if(y-prev>.7f)for(int i=0;i<bays;i++)
            {float a=x0+i*bay;b.Beam(new Vector3(a,prev+.15f,front-.06f),new Vector3(a+bay,y-.2f,front-.06f),.105f);if(i%2==0)b.Beam(new Vector3(a+bay,prev+.15f,front-.1f),new Vector3(a,y-.2f,front-.1f),.085f);}
            prev=y;
        }
        // Timber ladders lean against each deck, offset from the visible diagonal braces.
        float lower=bottom;
        foreach(float y in floors)
        {
            if(y-lower>.7f)
            {float x=x1-.65f,z0=front-.75f,z1=front-.1f;
                foreach(float dx in new[]{-.25f,.25f})b.Beam(new Vector3(x+dx,lower,z0),new Vector3(x+dx,y+.55f,z1),.075f);
                for(float h=lower+.28f;h<y+.35f;h+=.31f){float z=Mathf.Lerp(z0,z1,(h-lower)/(y+.55f-lower));p.Beam(new Vector3(x-.29f,h,z),new Vector3(x+.29f,h,z),.065f);}
            }lower=y;
        }
        b.Save(parent);p.Save(parent);r.Save(parent);
    }
    static void BrickStack(Batch b,Batch a,Vector3 p,int rows,int columns,int depth)
    {
        for(int row=0;row<rows;row++)for(int x=0;x<columns-(row==rows-1?1:0);x++)for(int z=0;z<depth;z++)
        {var c=p+new Vector3((x-columns*.5f)*.55f+(row%2)*.22f,.13f+row*.27f,(z-depth*.5f)*.42f);(row%3==0?a:b).Box(c,new Vector3(.52f,.24f,.39f));}
    }
    static void Hoist()
    {
        var parent=Group("D | Upper terrace timber lifting frame");var b=new Batch("Hoist timber frame and suspended pallet",timber);var p=new Batch("Hoist deck planks and wooden pulley",plank);var r=new Batch("Hoist load ropes and guy lines",rope);var a=new Batch("Hoist fresh brick load",brick);
        float y=27.5f;
        foreach(float x in new[]{4.4f,7.4f}){b.Beam(new Vector3(x,y,28.2f),new Vector3(5.9f,32.5f,27.3f),.27f);p.Box(new Vector3(x,y+.09f,28.2f),new Vector3(1,.18f,1.1f));}
        b.Beam(new Vector3(5.9f,32.5f,24),new Vector3(5.9f,32.5f,30),.27f);
        b.Beam(new Vector3(5.9f,30.7f,27.6f),new Vector3(5.9f,32.45f,24.1f),.16f);
        r.Rod(new Vector3(5.9f,32.55f,27.3f),new Vector3(3.6f,y,31.7f),.035f);r.Rod(new Vector3(5.9f,32.55f,27.3f),new Vector3(8.1f,y,31.7f),.035f);
        p.Rod(new Vector3(5.74f,32.3f,24.05f),new Vector3(6.06f,32.3f,24.05f),.24f,12);
        r.Rod(new Vector3(5.9f,32.27f,24.05f),new Vector3(5.9f,26.1f,24.05f),.04f);
        for(int i=0;i<5;i++)p.Box(new Vector3(5.9f,24.85f,23.6f+i*.23f),new Vector3(1.7f,.12f,.21f));
        foreach(float x in new[]{5.18f,6.62f})foreach(float z in new[]{23.6f,24.5f})r.Rod(new Vector3(x,24.9f,z),new Vector3(5.9f,26.1f,24.05f),.028f);
        BrickStack(a,a,new Vector3(6.05f,24.93f,24.25f),2,2,2);
        b.Save(parent);p.Save(parent);r.Save(parent);a.Save(parent);
    }
    static void Supplies()
    {
        var g=Group("E | Brickwork timber stores and haul ramp");var b=new Batch("Terracotta brick stacks and unfinished courses",brick);var a=new Batch("Sun dried brick colour variation",brickLight);var p=new Batch("Stored timber and haul planks",plank);var w=new Batch("Supply supports",timber);var r=new Batch("Bound timber bundles",rope);
        BrickStack(b,a,new Vector3(-10.2f,.10f,12),4,5,3);
        BrickStack(b,a,new Vector3(11.2f,7.49f,17.8f),3,3,2);
        BrickStack(b,a,new Vector3(11.1f,15.18f,20.4f),3,6,1);
        BrickStack(b,a,new Vector3(6.6f,27.51f,29.2f),3,4,2);
        // A stepped, incomplete parapet gives the masonry a visibly unfinished edge.
        for(int row=0;row<4;row++)for(int i=0;i<9-row*2;i++)(i%3==0?a:b).Box(new Vector3(9+i*.54f+(row%2)*.24f,15.31f+row*.27f,20.05f),new Vector3(.51f,.24f,.40f));
        for(int row=0;row<3;row++)for(int i=0;i<4;i++)p.Box(new Vector3(-13.5f+i*.25f,.22f+row*.19f,12),new Vector3(.21f,.16f,3.4f));
        foreach(float z in new[]{10.9f,13.1f})for(int j=0;j<3;j++)r.Beam(new Vector3(-13.68f,.7f+j*.04f,z),new Vector3(-12.6f,.7f+j*.04f,z),.035f);
        // Short haul ramp lands on the first left scaffold deck, outside the central stair.
        Vector3 start=new Vector3(-10.4f,.2f,8.8f),end=new Vector3(-10.4f,2.65f,13.7f);
        for(int i=0;i<5;i++)p.Beam(start+Vector3.right*(i-2)*.24f,end+Vector3.right*(i-2)*.24f,.22f,.11f);
        for(int i=0;i<=15;i++){var c=Vector3.Lerp(start,end,i/15f)+Vector3.up*.08f;p.Beam(c-Vector3.right*.67f,c+Vector3.right*.67f,.055f);}
        w.Beam(new Vector3(-11,0,11.4f),new Vector3(-11,1.5f,11.4f),.14f);w.Beam(new Vector3(-9.8f,0,11.4f),new Vector3(-9.8f,1.5f,11.4f),.14f);
        b.Save(g);a.Save(g);p.Save(g);w.Save(g);r.Save(g);
    }
    static void Lantern(Vector3 at,Transform parent)
    {
        // Reuse an existing fire material. No additional realtime lights.
        var fire=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Brazier flame.mat");
        var b=new Batch("Construction brazier bowls",timber);var f=new Batch("Construction brazier embers",fire);
        foreach(var v in new[]{at,at+new Vector3(3.4f,7.7f,6.9f)}){b.Box(v+Vector3.up*.38f,new Vector3(.42f,.76f,.42f));b.Box(v+Vector3.up*.8f,new Vector3(.7f,.17f,.6f));f.Box(v+Vector3.up*.92f,new Vector3(.4f,.12f,.35f));}b.Save(parent);f.Save(parent);
    }
    public static object Build()
    {
        if(EditorApplication.isPlaying||EditorApplication.isCompiling)throw new Exception("Editor must be idle in Edit mode.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/02_Village_Blockout.unity")throw new Exception("Wrong scene.");
        var village=scene.GetRootGameObjects().First(g=>g.name.StartsWith("02 VILLAGE")).transform;
        if(village.Find("14 Construction works | timber scaffolds and supply yards")!=null)throw new Exception("Construction already present; refusing duplicate.");
        foreach(string s in new[]{"Materials","Meshes","Backup"})Directory.CreateDirectory(F+s);
        string backup=AssetDatabase.GenerateUniqueAssetPath(F+"Backup/02_Village_BeforeConstruction.unity");
        if(!EditorSceneManager.SaveScene(scene,backup,true))throw new Exception("Backup failed.");
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Add hanging gardens construction works");
        root=Group("14 Construction works | timber scaffolds and supply yards",village);
        timber=Mat("Weathered palm scaffold timber",new Color(.36f,.205f,.085f));plank=Mat("Fresh cut scaffold planks",new Color(.61f,.405f,.20f));rope=Mat("Natural fibre rope lashings",new Color(.72f,.59f,.37f));brick=Mat("Unfinished fired clay bricks",new Color(.57f,.29f,.15f));brickLight=Mat("Unfinished pale clay bricks",new Color(.68f,.44f,.25f));
        Scaffold("A | West podium scaffold",-14,-8.4f,13.45f,15,.08f,new[]{2.65f,5.1f,7.65f});
        Scaffold("B | East arcade scaffold",8.7f,13.7f,17.1f,18.6f,7.49f,new[]{10.15f,12.65f,15.3f,18.3f,21.75f});
        Scaffold("C | Crown finishing scaffold",3.5f,8.5f,25.1f,26.65f,21.5f,new[]{24.35f,27.6f});
        Hoist();Supplies();Lantern(new Vector3(9.1f,10.18f,17.6f),root);
        // Narrow work zones only: keep original objects and serialize their IDs for restoration.
        var garden=village.Cast<Transform>().First(t=>t.name.StartsWith("09 "));
        foreach(var t in garden.Cast<Transform>())
        {var p=t.position;bool upper=p.x>8.1f&&p.x<14&&p.y>15&&p.y<17&&p.z>19.2f&&p.z<21.7f;bool lower=p.x>8.4f&&p.x<14&&p.y>7.4f&&p.y<10&&p.z>16.8f&&p.z<19.1f;
            if(t.gameObject.activeSelf&&(upper||lower)){hidden.Add(new{ id=GlobalObjectId.GetGlobalObjectIdSlow(t.gameObject).ToString(),name=t.name});Undo.RecordObject(t.gameObject,"Clear narrow construction work area");t.gameObject.SetActive(false);}}
        var palace=village.Cast<Transform>().First(t=>t.name.StartsWith("03 "));
        foreach(var t in palace.Cast<Transform>().Where(t=>t.name=="Crown parapet teeth"&&t.position.x>3))
        {hidden.Add(new{id=GlobalObjectId.GetGlobalObjectIdSlow(t.gameObject).ToString(),name=t.name});Undo.RecordObject(t.gameObject,"Crown coping still under construction");t.gameObject.SetActive(false);}
        Undo.RegisterCreatedObjectUndo(root.gameObject,"Add construction works");Undo.CollapseUndoOperations(undo);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        File.WriteAllText(F+"ConstructionRestore.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{backup,hidden},Newtonsoft.Json.Formatting.Indented));
        Selection.activeObject=root.gameObject;
        var sv=SceneView.lastActiveSceneView;if(sv!=null){sv.sceneLighting=true;sv.sceneViewState.showSkybox=true;sv.LookAt(new Vector3(0,13,25),Quaternion.Euler(10,0,0),43,false,true);sv.Repaint();}
        return new{scene=scene.path,backup,addedRenderers=root.GetComponentsInChildren<Renderer>().Length,pieces,hiddenOriginals=hidden.Count,triangles=root.GetComponentsInChildren<MeshFilter>().Sum(m=>m.sharedMesh.triangles.Length/3),runtimeScriptsAdded=0};
    }
}
