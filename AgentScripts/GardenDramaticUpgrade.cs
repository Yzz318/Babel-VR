using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static class GardenDramaticUpgrade
{
    const string F="Assets/BabelBlockout/Village/Construction/Dramatic/";
    const string Name="17 Continuous second tier scaffold and exposed brick construction";
    static Transform root;
    static List<GameObject> hidden=new List<GameObject>();
    static Material red,clay,stone,core,wood,planks,rope;
    static System.Random random=new System.Random(3181);
    sealed class Geometry
    {
        public readonly List<Vector3> v=new List<Vector3>();
        public readonly List<int> t=new List<int>();
        public void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {int i=v.Count;v.AddRange(new[]{a,b,c,d});t.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});}
        public void Box(Vector3 p,Vector3 s,Quaternion rotation)
        {
            var c=new[]{new Vector3(-1,-1,-1),new Vector3(1,-1,-1),new Vector3(1,1,-1),new Vector3(-1,1,-1),new Vector3(-1,-1,1),new Vector3(1,-1,1),new Vector3(1,1,1),new Vector3(-1,1,1)};
            var f=new[]{0,3,2,1,4,5,6,7,0,4,7,3,1,2,6,5,3,7,6,2,0,1,5,4};
            for(int i=0;i<6;i++){Vector3 V(int k)=>p+rotation*Vector3.Scale(c[f[i*4+k]],s*.5f);Q(V(0),V(1),V(2),V(3));}
        }
        public void Shard(Vector3 p,Vector3 s,Quaternion rotation,int seed)
        {
            var rng=new System.Random(seed);
            // Unequal upper and lower corners make low-poly fractured stones.
            var c=new[]{new Vector3(-1,-1,-1),new Vector3(1,-1,-1),new Vector3(1,1,-1),new Vector3(-1,1,-1),new Vector3(-1,-1,1),new Vector3(1,-1,1),new Vector3(1,1,1),new Vector3(-1,1,1)};
            for(int i=0;i<8;i++)c[i]=p+rotation*Vector3.Scale(c[i],s*(.36f+(float)rng.NextDouble()*.14f));
            var f=new[]{0,3,2,1,4,5,6,7,0,4,7,3,1,2,6,5,3,7,6,2,0,1,5,4};
            for(int i=0;i<6;i++)Q(c[f[i*4]],c[f[i*4+1]],c[f[i*4+2]],c[f[i*4+3]]);
        }
        public GameObject Save(string name,Material mat,bool collision=false)
        {
            var m=new Mesh{name=name};m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();
            AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(F+name+".asset"));
            var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);g.GetComponent<MeshFilter>().sharedMesh=m;g.GetComponent<MeshRenderer>().sharedMaterial=mat;g.isStatic=true;
            if(collision)g.AddComponent<MeshCollider>().sharedMesh=m;return g;
        }
    }
    static void Hide(GameObject g){if(!g.activeSelf)return;Undo.RecordObject(g,"Expand unfinished garden works");hidden.Add(g);g.SetActive(false);}
    static void Beam(Geometry g,Vector3 a,Vector3 b,float width,float depth=0){g.Box((a+b)/2,new Vector3(width,depth==0?width:depth,(b-a).magnitude),Quaternion.LookRotation((b-a).normalized));}
    static void Brick(Geometry a,Geometry b,Vector3 p,Vector3 size){(random.Next(5)==0?b:a).Box(p,size,Quaternion.identity);}
    static void Slab(Geometry g,float[] xs,float[] fronts,float back,float bottom,float top)
    {
        for(int i=0;i<xs.Length-1;i++)
        {var a=new Vector3(xs[i],top,fronts[i]);var b=new Vector3(xs[i+1],top,fronts[i+1]);var c=new Vector3(xs[i],top,back);var d=new Vector3(xs[i+1],top,back);var down=Vector3.down*(top-bottom);g.Q(a,c,d,b);g.Q(a+down,b+down,d+down,c+down);g.Q(b+down,a+down,a,b);g.Q(c+down,d+down,d,c);}
        g.Q(new Vector3(xs[0],bottom,fronts[0]),new Vector3(xs[0],bottom,back),new Vector3(xs[0],top,back),new Vector3(xs[0],top,fronts[0]));int j=xs.Length-1;
        g.Q(new Vector3(xs[j],bottom,back),new Vector3(xs[j],bottom,fronts[j]),new Vector3(xs[j],top,fronts[j]),new Vector3(xs[j],top,back));
    }
    static void Arch(Geometry a,Geometry b,float x,float y,float z,float radius,float spring,float depth,int mode)
    {
        // A missing crown or half arch changes the silhouette instead of only adding surface marks.
        for(int i=0;i<24;i++)
        {
            if(mode==1&&i>4&&i<19)continue;if(mode==2&&i<12)continue;if(mode==3)continue;
            float p=(i+.035f)*Mathf.PI/24,q=(i+.965f)*Mathf.PI/24;
            Vector3 V(float angle,float r,float d)=>new Vector3(x+Mathf.Cos(angle)*r,y+spring+Mathf.Sin(angle)*r,z+d);
            var g=i%4==0?b:a;float outer=radius+.42f,d0=-depth/2,d1=depth/2;
            g.Q(V(p,radius,d0),V(q,radius,d0),V(q,outer,d0),V(p,outer,d0));g.Q(V(q,radius,d1),V(p,radius,d1),V(p,outer,d1),V(q,outer,d1));
            g.Q(V(p,radius,d1),V(q,radius,d1),V(q,radius,d0),V(p,radius,d0));g.Q(V(p,outer,d0),V(q,outer,d0),V(q,outer,d1),V(p,outer,d1));
            g.Q(V(p,radius,d0),V(p,outer,d0),V(p,outer,d1),V(p,radius,d1));g.Q(V(q,radius,d1),V(q,outer,d1),V(q,outer,d0),V(q,radius,d0));
        }
        for(int side=-1;side<=1;side+=2)
        {float h=mode==3?(side<0?1.0f:2.1f):spring;for(float row=.15f;row<h;row+=.30f)Brick(a,b,new Vector3(x+side*(radius+.23f),y+row,z),new Vector3(.55f,.28f,depth));}
    }
    static void BrickWall(Geometry a,Geometry b,Vector3 start,int cols,int rows,bool sideWall,int seed)
    {
        for(int row=0;row<rows;row++)for(int col=0;col<cols;col++)
        {int max=rows-(col%7==0?3:col%7==1?1:0);if(row>=max)continue;float along=col*.60f+(row%2)*.28f;var p=start+Vector3.up*(row*.30f+.14f)+(sideWall?Vector3.forward:Vector3.right)*along;
            Brick(a,b,p,sideWall?new Vector3(.52f,.28f,.57f):new Vector3(.57f,.28f,.52f));}
    }
    static void SecondTier(Transform palace)
    {
        var a=new Geometry();var b=new Geometry();var supports=new Geometry();
        foreach(var arch in palace.Cast<Transform>().Where(t=>t.name=="Upper palace garden arcade").ToArray())
        {Hide(arch.gameObject);float x=arch.position.x;int mode=x< -7?0:x< -2?3:x<2?0:x<7?2:0;Arch(a,b,x,15.175f,23.8f,1.8f,3.65f,1.05f,mode);}
        foreach(var wing in palace.Cast<Transform>().Where(t=>t.name=="Upper palace wing").ToArray())
        {
            Hide(wing.gameObject);float sign=Mathf.Sign(wing.position.x);
            BrickWall(a,b,new Vector3(sign>0?12.6f:-17.05f,15.175f,25),8,19,false,0);
            BrickWall(a,b,new Vector3(sign*17.05f,15.175f,25.35f),23,19,true,0);
            BrickWall(a,b,new Vector3(sign*12.55f,15.175f,25.35f),23,17,true,0);
            BrickWall(a,b,new Vector3(sign>0?12.6f:-17.05f,15.175f,38.7f),8,14,false,0);
        }
        foreach(var p in palace.Cast<Transform>().Where(t=>t.name=="Recessed blue upper panel"||t.name=="Second planted terrace lapis frieze"||t.name=="Second planted terrace gold course").ToArray())Hide(p.gameObject);
        foreach(var p in palace.Cast<Transform>().Where(t=>t.name=="Garden parapet with open spillways"&&Mathf.Abs(t.position.y-15.54f)<.1f).ToArray())Hide(p.gameObject);
        // Most of the second-tier front is raw brick, with irregular low remaining parapet courses.
        for(int col=0;col<45;col++)for(int row=0;row<3;row++)
        {float x=-13.2f+col*.6f;if((col>9&&col<16&&row>0)||(col>30&&col<35))continue;Brick(a,b,new Vector3(x,15.30f+row*.30f,19.7f),new Vector3(.57f,.28f,.48f));}
        for(int col=0;col<59;col++)Brick(a,b,new Vector3(-17.4f+col*.6f,14.73f,19.43f),new Vector3(.57f,.30f,.36f));
        foreach(float x in new[]{-6.1f,-3.8f,4.0f,6.2f}){Beam(supports,new Vector3(x,15.18f,23.1f),new Vector3(x,20.85f,23.2f),.22f);Beam(supports,new Vector3(x-1.0f,15.18f,22.4f),new Vector3(x,19.8f,23.2f),.16f);}
        a.Save("Second tier exposed red brick arches and outer walls",red,true);b.Save("Second tier varied broken brick courses",clay,true);supports.Save("Second tier timber shoring under incomplete arches",wood);
    }
    static void Upper(Transform village,Transform palace)
    {
        Hide(village.Cast<Transform>().First(t=>t.name.StartsWith("15 ")).gameObject);
        Hide(palace.Find("Third planted terrace slab").gameObject);Hide(palace.Find("Third planted terrace lapis frieze").gameObject);Hide(palace.Find("Third planted terrace gold course").gameObject);
        var slabs=new Geometry();Slab(slabs,new[]{-12.75f,-7.4f,-6.8f,-5.5f,-4.2f,-3.0f,-2.3f,12.75f},new[]{23.5f,23.5f,24.3f,25.9f,26.2f,25.5f,23.5f,23.5f},40.5f,21.025f,21.475f);
        Slab(slabs,new[]{-7.7f,-6f,-4.5f,-3.8f},new[]{26.6f,26.6f,27.1f,27.9f},37.4f,27,27.5f);
        Slab(slabs,new[]{3.8f,7.7f},new[]{26.6f,26.6f},37.4f,27,27.5f);
        slabs.Box(new Vector3(0,27.25f,28.6f),new Vector3(7.6f,.5f,1.4f),Quaternion.identity);slabs.Box(new Vector3(0,27.25f,35.2f),new Vector3(7.6f,.5f,4.4f),Quaternion.identity);slabs.Save("Open roof islands and deeply broken upper terrace",stone,true);
        foreach(var t in palace.Cast<Transform>().Where(t=>t.name=="Crown parapet teeth"&&t.position.x> -5.7f).ToArray())Hide(t.gameObject);
        Hide(palace.Find("Crown temple rear hall").gameObject);
        var a=new Geometry();var b=new Geometry();var shoring=new Geometry();
        // Hollow bare masonry replaces the formerly solid finished rear hall.
        BrickWall(a,b,new Vector3(-6.25f,21.475f,38.65f),22,18,false,0);
        BrickWall(a,b,new Vector3(-6.25f,21.475f,31.1f),13,18,true,0);BrickWall(a,b,new Vector3(6.25f,21.475f,31.1f),13,16,true,0);
        foreach(var arch in palace.Cast<Transform>().Where(t=>t.name=="Crown garden pavilion"&&t.position.x>=0).ToArray())
        {Hide(arch.gameObject);Arch(a,b,arch.position.x,21.475f,27.2f,1.6f,3.55f,.8f,arch.position.x<1?3:1);}
        // Broken upper parapets remain only where there is still a slab below.
        for(int col=0;col<43;col++)for(int row=0;row<(col%8<3?1:3);row++)
        {float x=-12.55f+col*.6f;if(x> -7.4f&&x< -2.3f)continue;if(Mathf.Abs(Mathf.Abs(x)-9.4f)<1.5f)continue;Brick(a,b,new Vector3(x,21.61f+row*.30f,23.7f),new Vector3(.57f,.28f,.45f));}
        foreach(float z in new[]{29.45f,32.2f}){Beam(shoring,new Vector3(-4.3f,27.10f,z),new Vector3(4.3f,27.10f,z),.32f);Beam(shoring,new Vector3(-3.8f,21.48f,z),new Vector3(-3.8f,27.1f,z),.24f);Beam(shoring,new Vector3(3.8f,21.48f,z),new Vector3(3.8f,27.1f,z),.24f);}
        a.Save("Crown hollow brick shell and fractured arcades",red,true);b.Save("Crown unfinished brick ends",clay,true);shoring.Save("Visible temporary roof support beams",wood);
        // Raise and move the existing unfinished crown brickwork toward the front, making its skyline visible from the plaza.
        var old=village.Cast<Transform>().First(t=>t.name.StartsWith("16 "));
        foreach(var child in old.Cast<Transform>().Where(t=>t.GetComponent<MeshFilter>()!=null).ToArray())
        {
            var src=child.GetComponent<MeshFilter>().sharedMesh;var verts=src.vertices;var triangles=src.triangles;var g=new Geometry();
            for(int i=0;i<triangles.Length;i+=3){if(verts[triangles[i]].y<27.4f&&verts[triangles[i+1]].y<27.4f&&verts[triangles[i+2]].y<27.4f)continue;int start=g.v.Count;
                for(int k=0;k<3;k++){var p=verts[triangles[i+k]];p.y=27.5f+(p.y-27.5f)*1.6f;p.z-=1.8f;g.v.Add(p);}g.t.AddRange(new[]{start,start+1,start+2});}
            Hide(child.gameObject);g.Save("Raised "+child.name,child.GetComponent<Renderer>().sharedMaterial,child.GetComponent<Collider>()!=null);
        }
        var lamp=old.Find("Upper masonry work brazier");if(lamp!=null){Undo.RecordObject(lamp,"Move work brazier to retained roof");lamp.position=new Vector3(-5.3f,27.5f,27.9f);}
    }
    static void RingSide(Geometry posts,Geometry deck,Geometry ties,Vector3 a,Vector3 b,Vector3 inner,float bottom,float[] levels)
    {
        Vector3 along=(b-a).normalized;int bays=Mathf.CeilToInt(Vector3.Distance(a,b)/2.6f);float step=Vector3.Distance(a,b)/bays;
        for(int i=0;i<=bays;i++)foreach(float d in new[]{0f,1.2f})
        {var p=a+along*(i*step)+inner*d;Beam(posts,p+Vector3.up*bottom,p+Vector3.up*(levels.Last()+1.08f),.13f);}
        foreach(float y in levels)
        {
            for(int plank=0;plank<5;plank++)Beam(deck,a+inner*(.12f+plank*.24f)+Vector3.up*y,b+inner*(.12f+plank*.24f)+Vector3.up*y,.21f,.12f);
            foreach(float d in new[]{0f,1.2f}){Beam(posts,a+inner*d+Vector3.up*(y-.14f),b+inner*d+Vector3.up*(y-.14f),.14f);Beam(posts,a+inner*d+Vector3.up*(y+1),b+inner*d+Vector3.up*(y+1),.085f);}
            for(int i=0;i<=bays;i++)
            {var p=a+along*(i*step);Beam(posts,p+Vector3.up*(y-.18f),p+inner*1.2f+Vector3.up*(y-.18f),.14f);
                foreach(float dy in new[]{-.08f,0f,.08f})Beam(ties,p+along*.16f+Vector3.up*(y+dy),p-along*.16f+Vector3.up*(y+dy),.04f,.25f);}
        }
        for(int j=0;j<levels.Length;j++)for(int i=0;i<bays;i++)
        {float y0=j==0?bottom:levels[j-1];var p=a+along*(i*step);Beam(posts,p+Vector3.up*(y0+.12f),p+along*step+Vector3.up*(levels[j]-.2f),.095f);}
        // Stagger ladders so each level remains visibly accessible.
        for(int j=0;j<levels.Length-1;j++)
        {var c=a+along*step*Mathf.Min(bays-.5f,.5f+j*2);float lo=levels[j],hi=levels[j+1];foreach(float dx in new[]{-.25f,.25f})Beam(posts,c+along*dx+inner*.15f+Vector3.up*lo,c+along*dx+inner*.55f+Vector3.up*(hi+.3f),.065f);
            for(float h=lo+.25f;h<hi+.2f;h+=.3f){var p=c+inner*Mathf.Lerp(.15f,.55f,(h-lo)/(hi+.3f-lo))+Vector3.up*h;Beam(deck,p-along*.29f,p+along*.29f,.055f);}}
    }
    static void Scaffold(Transform village)
    {
        var old=village.Cast<Transform>().First(t=>t.name.StartsWith("14 "));var separate=old.Find("B | East arcade scaffold");if(separate!=null)Hide(separate.gameObject);
        var p=new Geometry();var d=new Geometry();var r=new Geometry();float[] levels={16.0f,18.4f,20.9f};
        RingSide(p,d,r,new Vector3(-18.5f,0,22.1f),new Vector3(18.5f,0,22.1f),Vector3.forward,15.175f,levels);
        RingSide(p,d,r,new Vector3(18.5f,0,22.1f),new Vector3(18.5f,0,42.6f),Vector3.left,15.175f,levels);
        RingSide(p,d,r,new Vector3(18.5f,0,42.6f),new Vector3(-18.5f,0,42.6f),Vector3.back,15.175f,levels);
        RingSide(p,d,r,new Vector3(-18.5f,0,42.6f),new Vector3(-18.5f,0,22.1f),Vector3.right,15.175f,levels);
        // Cantilever brackets support the outer walkways from the existing terrace structure.
        foreach(float sign in new[]{-1f,1f})for(float z=24;z<42;z+=3)
        {Beam(p,new Vector3(sign*16.4f,13.8f,z),new Vector3(sign*18.5f,15.22f,z),.19f);Beam(p,new Vector3(sign*16.4f,15.2f,z),new Vector3(sign*18.5f,15.2f,z),.19f);}
        for(float x=-17;x<=17;x+=3)Beam(p,new Vector3(x,13.9f,40.7f),new Vector3(x,15.2f,42.6f),.19f);
        // Lower access tower joins the perimeter, replacing the formerly isolated tall scaffold.
        RingSide(p,d,r,new Vector3(9.6f,0,17.5f),new Vector3(12.2f,0,17.5f),Vector3.forward,7.49f,new[]{10.15f,12.65f,16.0f});
        for(int i=0;i<5;i++)Beam(d,new Vector3(10.15f+i*.24f,16.0f,18.7f),new Vector3(10.15f+i*.24f,16.0f,23.3f),.21f,.12f);
        foreach(float x in new[]{10.0f,11.3f}){Beam(p,new Vector3(x,17.0f,18.7f),new Vector3(x,17.0f,23.3f),.08f);foreach(float z in new[]{18.7f,20.9f,23.3f})Beam(p,new Vector3(x,15.8f,z),new Vector3(x,17.0f,z),.09f);}
        for(int i=0;i<5;i++)Beam(d,new Vector3(6.2f+i*.24f,21.0f,23.3f),new Vector3(6.2f+i*.24f,21.5f,25.4f),.21f,.12f);
        p.Save("Continuous perimeter timber posts braces and connecting rails",wood);d.Save("Connected second tier work decks ladders and access bridges",planks,true);r.Save("Perimeter scaffold rope lashings",rope);
    }
    static void Debris()
    {
        var a=new Geometry();var b=new Geometry();var pale=new Geometry();
        for(int i=0;i<110;i++)
        {
            bool second=i<70;float floor=second?15.175f:21.475f;float cx=second?(i%2==0?-5.2f:5.4f):-4.5f;float x=cx+((float)random.NextDouble()-.5f)*4;float z=second?21.5f+(float)random.NextDouble()*1.7f:27+(float)random.NextDouble()*1.6f;
            float height=.25f+(float)random.NextDouble()*.65f;var size=new Vector3(.40f+(float)random.NextDouble()*1.0f,height,.35f+(float)random.NextDouble()*.85f);var p=new Vector3(x,floor+height*.48f,z);(i%5==0?pale:i%3==0?b:a).Shard(p,size,Quaternion.Euler(0,(float)random.NextDouble()*360,0),i+771);
        }
        a.Save("Large fallen red brick fragments on second and upper terraces",red);b.Save("Loose terracotta fragments and brick rubble",clay);pale.Save("Broken pale plaster and stone blocks among brick rubble",core);
    }
    public static object RegenerateScaffold()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();var village=scene.GetRootGameObjects().First(g=>g.name.StartsWith("02 VILLAGE")).transform;root=village.Find(Name);if(root==null||EditorApplication.isPlaying)throw new Exception("Expected edit scene with upgrade.");
        string folder="Assets/BabelBlockout/Village/Construction/Materials/";wood=AssetDatabase.LoadAssetAtPath<Material>(folder+"Weathered palm scaffold timber.mat");planks=AssetDatabase.LoadAssetAtPath<Material>(folder+"Fresh cut scaffold planks.mat");rope=AssetDatabase.LoadAssetAtPath<Material>(folder+"Natural fibre rope lashings.mat");
        var before=root.Cast<Transform>().ToArray();foreach(var t in before.Where(t=>t.name=="Continuous perimeter timber posts braces and connecting rails"||t.name=="Connected second tier work decks ladders and access bridges"||t.name=="Perimeter scaffold rope lashings"))Hide(t.gameObject);
        Scaffold(village);foreach(var t in root.Cast<Transform>().Except(before))Undo.RegisterCreatedObjectUndo(t.gameObject,"Correct scaffold ladder placement");AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return new{saved=!scene.isDirty};
    }
    public static object Build()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(EditorApplication.isPlaying||EditorApplication.isCompiling||scene.path!="Assets/Scenes/02_Village_Blockout.unity")throw new Exception("Idle 02 scene required.");
        var village=scene.GetRootGameObjects().First(g=>g.name.StartsWith("02 VILLAGE")).transform;if(village.Find(Name)!=null)throw new Exception("Already upgraded.");
        if(!AssetDatabase.IsValidFolder(F.TrimEnd('/')))AssetDatabase.CreateFolder("Assets/BabelBlockout/Village/Construction","Dramatic");
        string backup=AssetDatabase.GenerateUniqueAssetPath(F+"02_Village_BeforeContinuousScaffold.unity");if(!EditorSceneManager.SaveScene(scene,backup,true))throw new Exception("Backup failed.");
        var palace=village.Cast<Transform>().First(t=>t.name.StartsWith("03 "));
        string old="Assets/BabelBlockout/Village/Construction/";
        red=AssetDatabase.LoadAssetAtPath<Material>(old+"UpperDamage/Exposed ochre red structural bricks.mat");clay=AssetDatabase.LoadAssetAtPath<Material>(old+"UpperDamage/Exposed clay brick variation.mat");stone=palace.Find("Crown pavilion roof").GetComponent<Renderer>().sharedMaterial;core=AssetDatabase.LoadAssetAtPath<Material>(old+"UpperDamage/Fractured limestone core.mat");
        wood=AssetDatabase.LoadAssetAtPath<Material>(old+"Materials/Weathered palm scaffold timber.mat");planks=AssetDatabase.LoadAssetAtPath<Material>(old+"Materials/Fresh cut scaffold planks.mat");rope=AssetDatabase.LoadAssetAtPath<Material>(old+"Materials/Natural fibre rope lashings.mat");
        if(new[]{red,clay,stone,core,wood,planks,rope}.Any(m=>m==null))throw new Exception("Required project material missing.");
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Wrap second tier in scaffolding and expose brick construction");root=new GameObject(Name).transform;root.SetParent(village,false);
        try
        {
            SecondTier(palace);Upper(village,palace);Scaffold(village);Debris();
            var water=village.Cast<Transform>().First(t=>t.name.StartsWith("11 "));
            foreach(var t in water.Cast<Transform>())if(t.position.y>7.6f&&(t.name.Contains("water")||t.name.Contains("Waterfall")||t.name.Contains("irrigation")))Hide(t.gameObject);
            var garden=village.Cast<Transform>().First(t=>t.name.StartsWith("09 "));
            foreach(var t in garden.Cast<Transform>()){var p=t.position;bool second=p.y>15&&p.y<20.9f&&p.z<39;bool brokenUpper=p.y>21.5f&&p.y<25&&p.x>-7.5f&&p.x<-2.0f&&p.z<27.0f;if(second||brokenUpper)Hide(t.gameObject);}
            Undo.RegisterCreatedObjectUndo(root.gameObject,"Continuous scaffold and exposed brick works");Undo.CollapseUndoOperations(undo);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.WriteAllText(F+"Restore.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{backup,hidden=hidden.Select(g=>new{id=GlobalObjectId.GetGlobalObjectIdSlow(g).ToString(),g.name}).ToArray()},Newtonsoft.Json.Formatting.Indented));
            Selection.activeObject=root.gameObject;var sv=SceneView.lastActiveSceneView;if(sv!=null){sv.sceneLighting=true;sv.LookAt(new Vector3(0,22,29),Quaternion.Euler(14,-24,0),34,false,true);sv.Repaint();}
            return new{backup,hidden=hidden.Count,renderers=root.GetComponentsInChildren<Renderer>().Length,triangles=root.GetComponentsInChildren<MeshFilter>().Sum(m=>m.sharedMesh.triangles.Length/3),saved=!scene.isDirty};
        }
        catch{foreach(var g in hidden)if(g!=null)g.SetActive(true);Object.DestroyImmediate(root.gameObject);throw;}
    }
}
