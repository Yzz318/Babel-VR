using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

// Localized static damage. Original objects stay serialized and can be restored.
public static class GardenUpperDamage
{
    const string F="Assets/BabelBlockout/Village/Construction/UpperDamage/";
    const string RootName="15 Upper garden damage | chipped stone and repair rubble";
    static Transform root;
    static List<GameObject> hidden=new List<GameObject>();
    static Material stone,core,blue,gold,dark;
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
    static void Hide(GameObject g)
    {if(!g.activeSelf)return;Undo.RecordObject(g,"Upper garden stone damage");hidden.Add(g);g.SetActive(false);}
    static void Folder(string path)
    {path=path.TrimEnd('/');if(AssetDatabase.IsValidFolder(path))return;Folder(Path.GetDirectoryName(path).Replace('\\','/'));AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\','/'),Path.GetFileName(path));}
    static void Roof(Transform palace)
    {
        var original=palace.Find("Crown pavilion roof");Hide(original.gameObject);
        var skin=new Geometry();var cut=new Geometry();
        float[] xs={-7.7f,-3.2f,-1.8f,-.9f,.1f,1.2f,2.2f,3.1f,3.8f,4.1f,7.7f};
        float[] zs={26.6f,26.6f,26.78f,26.68f,27.2f,27.65f,28.1f,27.85f,27.05f,26.6f,26.6f};
        for(int i=0;i<xs.Length-1;i++)
        {
            var a=new Vector3(xs[i],27.5f,zs[i]);var b=new Vector3(xs[i+1],27.5f,zs[i+1]);var c=new Vector3(xs[i],27.5f,37.4f);var d=new Vector3(xs[i+1],27.5f,37.4f);
            skin.Q(a,c,d,b);skin.Q(a-Vector3.up*.5f,b-Vector3.up*.5f,d-Vector3.up*.5f,c-Vector3.up*.5f);
            (i>=3&&i<=7?cut:skin).Q(b-Vector3.up*.5f,a-Vector3.up*.5f,a,b);
            skin.Q(c-Vector3.up*.5f,d-Vector3.up*.5f,d,c);
        }
        skin.Q(new Vector3(-7.7f,27,26.6f),new Vector3(-7.7f,27,37.4f),new Vector3(-7.7f,27.5f,37.4f),new Vector3(-7.7f,27.5f,26.6f));
        skin.Q(new Vector3(7.7f,27,37.4f),new Vector3(7.7f,27,26.6f),new Vector3(7.7f,27.5f,26.6f),new Vector3(7.7f,27.5f,37.4f));
        skin.Save("Crown roof with fractured front edge",stone,true);cut.Save("Exposed crown roof stone core",core);
        Hide(palace.Find("Crown lapis frieze").gameObject);
        var frieze=new Geometry();
        frieze.Box(new Vector3(-4.1f,26.9f,26.5f),new Vector3(7.4f,.38f,.25f),Quaternion.identity);
        frieze.Box(new Vector3(5.95f,26.9f,26.5f),new Vector3(3.7f,.38f,.25f),Quaternion.identity);
        frieze.Shard(new Vector3(-.27f,26.88f,26.5f),new Vector3(.5f,.38f,.28f),Quaternion.Euler(0,0,-11),12);
        frieze.Shard(new Vector3(4.12f,26.88f,26.5f),new Vector3(.45f,.4f,.28f),Quaternion.Euler(0,0,12),13);
        frieze.Save("Interrupted lapis band at broken roof",blue);
        foreach(var t in palace.Cast<Transform>().Where(t=>t.name=="Crown parapet teeth"&&t.position.x>=-.01f&&t.position.x<=3))Hide(t.gameObject);
        // Remnant coping on the stable side of the cut.
        var remnant=new Geometry();remnant.Shard(new Vector3(.05f,27.6f,27.42f),new Vector3(.5f,.3f,.62f),Quaternion.Euler(0,7,-9),31);remnant.Save("Crown broken coping remnant",core);
    }
    static void Parapet(Transform palace)
    {
        var original=palace.Cast<Transform>().First(t=>t.name=="Garden parapet with open spillways"&&Mathf.Abs(t.position.y-21.84f)<.05f&&Mathf.Abs(t.position.x)<.05f);
        Hide(original.gameObject);
        var wall=new Geometry();var raw=new Geometry();
        float[] xs={-8.15f,-5.4f,-4.9f,-4.3f,-3.8f,-3.15f,-2.55f,-2.05f,-1.5f,-.85f,-.25f,.4f,8.15f};
        float[] heights={.9f,.9f,.81f,.62f,.72f,.29f,.12f,.17f,.32f,.56f,.77f,.9f,.9f};
        float bottom=21.39f;
        for(int i=0;i<xs.Length-1;i++)
        {
            var a=new Vector3(xs[i],bottom,23.5f);var b=new Vector3(xs[i+1],bottom,23.5f);var at=a+Vector3.up*heights[i];var bt=b+Vector3.up*heights[i+1];var depth=Vector3.forward*.4f;
            wall.Q(b,a,at,bt);wall.Q(a+depth,b+depth,bt+depth,at+depth);
            (i>0&&i<10?raw:wall).Q(at,at+depth,bt+depth,bt);
            wall.Q(a,b,b+depth,a+depth);
        }
        foreach(int i in new[]{0,xs.Length-1}){float x=xs[i],h=heights[i];if(i==0)wall.Q(new Vector3(x,bottom,23.5f),new Vector3(x,bottom,23.9f),new Vector3(x,bottom+h,23.9f),new Vector3(x,bottom+h,23.5f));else wall.Q(new Vector3(x,bottom,23.9f),new Vector3(x,bottom,23.5f),new Vector3(x,bottom+h,23.5f),new Vector3(x,bottom+h,23.9f));}
        wall.Save("Third terrace chipped parapet",stone,true);raw.Save("Parapet irregular exposed fracture surface",core);
    }
    static void Arcade(Transform palace)
    {
        var arch=palace.Cast<Transform>().First(t=>t.name=="Crown garden pavilion"&&t.position.x>4);
        var old=arch.GetComponentsInChildren<MeshFilter>().First(m=>m.name=="Arch voussoirs");Hide(old.gameObject);
        var g=new Geometry();var ends=new Geometry();Vector3 center=arch.position+Vector3.up*3.55f;
        Vector3 V(float a,float radius,float z)=>center+new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,z);
        for(int i=0;i<24;i++)
        {
            // Crown wedge missing immediately above the existing finishing scaffold.
            if(i>=8&&i<=12)continue;
            float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;
            g.Q(V(a,1.6f,-.4f),V(b,1.6f,-.4f),V(b,2.02f,-.4f),V(a,2.02f,-.4f));
            g.Q(V(b,1.6f,.4f),V(a,1.6f,.4f),V(a,2.02f,.4f),V(b,2.02f,.4f));
            g.Q(V(a,1.6f,.4f),V(b,1.6f,.4f),V(b,1.6f,-.4f),V(a,1.6f,-.4f));
            g.Q(V(a,2.02f,-.4f),V(b,2.02f,-.4f),V(b,2.02f,.4f),V(a,2.02f,.4f));
        }
        foreach(int i in new[]{0,8,13,24}){float a=i*Mathf.PI/24;var p=V(a,1.6f,-.4f);var q=V(a,2.02f,-.4f);var r=V(a,2.02f,.4f);var s=V(a,1.6f,.4f);if(i==8||i==24)ends.Q(p,s,r,q);else ends.Q(p,q,r,s);}
        g.Save("Crown arcade missing masonry wedge",stone,true);ends.Save("Crown arcade exposed broken ends",core);
    }
    static void Crack(Geometry g,Vector3[] points,float width)
    {
        for(int i=0;i<points.Length-1;i++){var d=points[i+1]-points[i];var p=new Vector3(-d.y,d.x,0).normalized*width*.5f;g.Q(points[i]-p,points[i+1]-p,points[i+1]+p,points[i]+p);}
    }
    static void DebrisAndCracks()
    {
        var s=new Geometry();var c=new Geometry();var tile=new Geometry();var cracks=new Geometry();var rng=new System.Random(31027);
        for(int i=0;i<42;i++)
        {
            bool roof=i<16;float x=roof?.1f+(float)rng.NextDouble()*3.9f:-4.7f+(float)rng.NextDouble()*4.5f;
            // Roof pieces remain on intact stone behind the notch, terrace pieces sit on its floor.
            float z=roof?29+(float)rng.NextDouble()*1.8f:24.15f+(float)rng.NextDouble()*1.5f;
            float floor=roof?27.5f:21.475f;float h=.13f+(float)rng.NextDouble()*.28f;
            var size=new Vector3(.2f+(float)rng.NextDouble()*.5f,h,.2f+(float)rng.NextDouble()*.4f);
            (i%3==0?c:s).Shard(new Vector3(x,floor+h*.5f,z),size,Quaternion.Euler(0,(float)rng.NextDouble()*360,0),i+41);
            if(i%7==0)tile.Shard(new Vector3(x+.15f,floor+.06f,z-.1f),new Vector3(.32f,.10f,.22f),Quaternion.Euler(0,i*19,0),i);
        }
        Crack(cracks,new[]{new Vector3(-5.4f,22.27f,23.493f),new Vector3(-5.23f,22.08f,23.493f),new Vector3(-5.3f,21.94f,23.493f),new Vector3(-5.08f,21.7f,23.493f),new Vector3(-5.02f,21.4f,23.493f)},.035f);
        Crack(cracks,new[]{new Vector3(.64f,22.28f,23.493f),new Vector3(.48f,22.09f,23.493f),new Vector3(.57f,21.95f,23.493f),new Vector3(.35f,21.73f,23.493f)},.026f);
        Crack(cracks,new[]{new Vector3(-5.28f,21.94f,23.49f),new Vector3(-5.6f,22.01f,23.49f),new Vector3(-5.8f,21.96f,23.49f)},.02f);
        s.Save("Scattered fractured limestone pieces",stone);c.Save("Scattered warm stone cores",core);tile.Save("Broken lapis tile fragments",blue);cracks.Save("Fine branching cracks on upper parapet",dark);
    }
    public static object Build()
    {
        if(EditorApplication.isPlaying||EditorApplication.isCompiling)throw new Exception("Editor must be idle.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/02_Village_Blockout.unity")throw new Exception("Open 02 Village.");
        var village=scene.GetRootGameObjects().First(g=>g.name.StartsWith("02 VILLAGE")).transform;if(village.Find(RootName)!=null)throw new Exception("Damage already exists.");
        var palace=village.Cast<Transform>().First(t=>t.name.StartsWith("03 "));
        if(palace.Find("Crown pavilion roof")==null)throw new Exception("Roof target missing.");
        Folder(F);string backup=AssetDatabase.GenerateUniqueAssetPath(F+"02_Village_BeforeUpperDamage.unity");if(!EditorSceneManager.SaveScene(scene,backup,true))throw new Exception("Backup failed.");
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Add localized upper garden damage");
        root=new GameObject(RootName).transform;root.SetParent(village,false);
        stone=palace.Find("Crown pavilion roof").GetComponent<Renderer>().sharedMaterial;
        blue=palace.Find("Crown lapis frieze").GetComponent<Renderer>().sharedMaterial;
        gold=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Ochre gold inlay.mat");
        core=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Fresh fractured limestone core"};core.SetColor("_BaseColor",new Color(.66f,.52f,.35f));core.SetFloat("_Smoothness",.03f);AssetDatabase.CreateAsset(core,F+"Fractured limestone core.mat");
        dark=new Material(core){name="Hairline stone fissures"};dark.SetColor("_BaseColor",new Color(.13f,.10f,.07f));AssetDatabase.CreateAsset(dark,F+"Stone fissures.mat");
        try
        {
            Roof(palace);Parapet(palace);Arcade(palace);DebrisAndCracks();
            var garden=village.Cast<Transform>().First(t=>t.name.StartsWith("09 "));
            foreach(var t in garden.Cast<Transform>())if(t.position.x>-5.2f&&t.position.x<.6f&&t.position.y>21.5f&&t.position.y<23.5f&&t.position.z>23&&t.position.z<25.6f)Hide(t.gameObject);
            Undo.RegisterCreatedObjectUndo(root.gameObject,"Upper damage meshes");Undo.CollapseUndoOperations(undo);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.WriteAllText(F+"UpperDamageRestore.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{backup,hidden=hidden.Select(g=>new{id=GlobalObjectId.GetGlobalObjectIdSlow(g).ToString(),g.name}).ToArray()},Newtonsoft.Json.Formatting.Indented));
            Selection.activeObject=root.gameObject;
            return new{scene=scene.path,backup,hidden=hidden.Count,renderers=root.GetComponentsInChildren<Renderer>().Length,triangles=root.GetComponentsInChildren<MeshFilter>().Sum(m=>m.sharedMesh.triangles.Length/3),saved=!scene.isDirty};
        }
        catch{foreach(var g in hidden)if(g!=null)g.SetActive(true);if(root!=null)Object.DestroyImmediate(root.gameObject);throw;}
    }
}
