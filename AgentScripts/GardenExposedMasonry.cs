using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static class GardenExposedMasonry
{
    const string F="Assets/BabelBlockout/Village/Construction/UpperDamage/";
    const string Name="16 Unfinished upper masonry | reference inspired brick shell";
    static Transform root;static int bricks;
    static List<GameObject> hidden=new List<GameObject>();
    sealed class MeshBatch
    {
        public List<Vector3> v=new List<Vector3>();public List<int> t=new List<int>();
        public void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int i=v.Count;v.AddRange(new[]{a,b,c,d});t.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});}
        public void Box(Vector3 p,Vector3 s,Quaternion rotation)
        {
            var c=new[]{new Vector3(-1,-1,-1),new Vector3(1,-1,-1),new Vector3(1,1,-1),new Vector3(-1,1,-1),new Vector3(-1,-1,1),new Vector3(1,-1,1),new Vector3(1,1,1),new Vector3(-1,1,1)};
            var f=new[]{0,3,2,1,4,5,6,7,0,4,7,3,1,2,6,5,3,7,6,2,0,1,5,4};
            for(int i=0;i<6;i++){Vector3 V(int k)=>p+rotation*Vector3.Scale(c[f[i*4+k]],s*.5f);Q(V(0),V(1),V(2),V(3));}bricks++;
        }
        public void Beam(Vector3 a,Vector3 b,float w){Box((a+b)/2,new Vector3(w,w,(b-a).magnitude),Quaternion.LookRotation((b-a).normalized));}
        public void Save(string n,Material mat,bool collider=false)
        {var mesh=new Mesh{name=n};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(F+n+".asset"));var g=new GameObject(n,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=mat;g.isStatic=true;if(collider)g.AddComponent<MeshCollider>().sharedMesh=mesh;}
    }
    static Material Mat(string n,Color c){var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=n};m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",.04f);m.enableInstancing=true;AssetDatabase.CreateAsset(m,F+n+".mat");return m;}
    static float Height(float x){if(x<-5.1f)return 1.55f;if(x<-3.8f)return 2.7f;if(x<-2.6f)return 2.45f;if(x<-1.25f)return 3.5f;if(x<-.05f)return 3.1f;if(x<1.3f)return 2.45f;return 1.25f;}
    static void Hide(GameObject g){if(!g.activeSelf)return;Undo.RecordObject(g,"Expose unfinished upper masonry");hidden.Add(g);g.SetActive(false);}
    public static object Build()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(EditorApplication.isPlaying||EditorApplication.isCompiling||scene.path!="Assets/Scenes/02_Village_Blockout.unity")throw new Exception("Idle 02 scene required.");
        var village=scene.GetRootGameObjects().First(g=>g.name.StartsWith("02 VILLAGE")).transform;if(village.Find(Name)!=null)throw new Exception("Reference masonry already exists.");
        var palace=village.Cast<Transform>().First(t=>t.name.StartsWith("03 "));
        string backup=AssetDatabase.GenerateUniqueAssetPath(F+"02_Village_BeforeReferenceMasonry.unity");if(!EditorSceneManager.SaveScene(scene,backup,true))throw new Exception("Backup failed.");
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Add reference inspired unfinished upper brickwork");
        root=new GameObject(Name).transform;root.SetParent(village,false);
        var a=new MeshBatch();var b=new MeshBatch();var light=new MeshBatch();var timber=new MeshBatch();
        var red=Mat("Exposed ochre red structural bricks",new Color(.53f,.25f,.12f));var alternate=Mat("Exposed clay brick variation",new Color(.65f,.34f,.17f));var pale=Mat("Remaining pale mortar and plaster",new Color(.71f,.61f,.43f));
        var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/Construction/Materials/Weathered palm scaffold timber.mat");
        var rng=new System.Random(619);
        MeshBatch Choose()=>rng.Next(5)==0?b:a;
        float[] windows={-4.4f,-2.2f,0};
        // Main bare wall rises above the completed left roof line. Each opening is left unglazed.
        for(int row=0;row<14;row++)for(int col=0;col<18;col++)
        {
            float x=-5.65f+col*.47f+(row%2)*.225f,y=27.62f+row*.245f;
            if(x>2.6f||y+.11f>27.5f+Height(x))continue;
            bool opening=false;
            foreach(float center in windows){float dx=x-center,dy=y-28.95f;if(Mathf.Abs(dx)<.74f&&y>27.95f&&(y<28.95f||dx*dx+dy*dy<.83f*.83f)){opening=true;break;}}
            if(!opening)Choose().Box(new Vector3(x,y,30.3f),new Vector3(.45f,.225f,.42f),Quaternion.identity);
        }
        // Wedge-shaped voussoirs: two closed arches and one still being laid, supported by timber.
        foreach(float cx in windows)for(int i=0;i<12;i++)
        {
            if(cx==0&&i>=4&&i<=8)continue;
            float p=(i+.045f)*Mathf.PI/12,q=(i+.955f)*Mathf.PI/12;
            Vector3 V(float angle,float r,float z)=>new Vector3(cx+Mathf.Cos(angle)*r,28.95f+Mathf.Sin(angle)*r,z);
            var g=i%4==0?b:a;
            g.Q(V(p,.55f,30.075f),V(q,.55f,30.075f),V(q,.8f,30.075f),V(p,.8f,30.075f));g.Q(V(q,.55f,30.525f),V(p,.55f,30.525f),V(p,.8f,30.525f),V(q,.8f,30.525f));
            g.Q(V(p,.55f,30.525f),V(q,.55f,30.525f),V(q,.55f,30.075f),V(p,.55f,30.075f));g.Q(V(p,.8f,30.075f),V(q,.8f,30.075f),V(q,.8f,30.525f),V(p,.8f,30.525f));
            g.Q(V(p,.55f,30.075f),V(p,.8f,30.075f),V(p,.8f,30.525f),V(p,.55f,30.525f));g.Q(V(q,.55f,30.525f),V(q,.8f,30.525f),V(q,.8f,30.075f),V(q,.55f,30.075f));
        }
        // Incomplete side and rear returns expose the inside of the shell from elevated viewpoints.
        for(int row=0;row<10;row++)for(int col=0;col<9;col++)
        {float z=30.85f+col*.47f+(row%2)*.22f,y=27.62f+row*.245f;if(y>27.5f+(col<3?1.45f:col<6?2.5f:1.9f))continue;Choose().Box(new Vector3(-5.75f,y,z),new Vector3(.42f,.225f,.45f),Quaternion.identity);}
        for(int row=0;row<7;row++)for(int col=0;col<11-row/3;col++)Choose().Box(new Vector3(-5.3f+col*.47f+(row%2)*.22f,27.62f+row*.245f,35.15f),new Vector3(.45f,.225f,.42f),Quaternion.identity);
        // A patch of exposed brick on the upper right wing continues the finished/raw contrast below.
        var panel=palace.Cast<Transform>().First(t=>t.name=="Recessed blue upper panel"&&t.position.x>0);Hide(panel.gameObject);
        for(int row=0;row<20;row++)for(int col=0;col<8;col++)
        {float x=13.05f+col*.47f+(row%2)*.21f,y=15.55f+row*.245f;if(x>16.65f||y<16.15f+Mathf.Abs(x-15)*.4f||y>20.45f-(col%3)*.16f)continue;Choose().Box(new Vector3(x,y,24.88f),new Vector3(.45f,.225f,.25f),Quaternion.identity);}
        // Thin irregular plaster remnants cling to the base of the raw wall.
        for(int i=0;i<7;i++)light.Box(new Vector3(-5.65f+i*.47f,27.68f+(i%3)*.08f,30.055f),new Vector3(.46f,.27f+(i%3)*.15f,.045f),Quaternion.identity);
        foreach(float x in new[]{-.65f,.65f})timber.Beam(new Vector3(x,27.5f,29.95f),new Vector3(x,29.1f,29.95f),.12f);
        timber.Beam(new Vector3(-.85f,29.05f,29.95f),new Vector3(.85f,29.05f,29.95f),.14f);
        timber.Beam(new Vector3(-.65f,27.6f,29.95f),new Vector3(.65f,29.05f,29.95f),.09f);
        a.Save("Upper shell running bond brickwork",red,true);b.Save("Upper shell varied bricks and arch voussoirs",alternate,true);light.Save("Uneven remnants of pale plaster",pale);timber.Save("Unfinished arch timber centering",wood);WorkLamp(root);
        Undo.RegisterCreatedObjectUndo(root.gameObject,"Unfinished masonry shell");Undo.CollapseUndoOperations(undo);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        File.WriteAllText(F+"ReferenceMasonryRestore.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{backup,hidden=hidden.Select(g=>new{id=GlobalObjectId.GetGlobalObjectIdSlow(g).ToString(),g.name}).ToArray()},Newtonsoft.Json.Formatting.Indented));
        Selection.activeObject=root.gameObject;return new{backup,bricks,renderers=4,triangles=root.GetComponentsInChildren<MeshFilter>().Sum(m=>m.sharedMesh.triangles.Length/3),saved=!scene.isDirty};
    }
    static void WorkLamp(Transform parent)
    {
        if(parent.Find("Upper masonry work brazier")!=null)return;
        var lamp=new GameObject("Upper masonry work brazier").transform;lamp.SetParent(parent,false);lamp.position=new Vector3(-3.2f,27.5f,28.75f);
        var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/Construction/Materials/Weathered palm scaffold timber.mat");var fire=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Brazier flame.mat");
        void Shape(string n,PrimitiveType type,Vector3 p,Vector3 scale,Material mat){var g=GameObject.CreatePrimitive(type);g.name=n;g.transform.SetParent(lamp,false);g.transform.localPosition=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;Object.DestroyImmediate(g.GetComponent<Collider>());}
        Shape("Timber work brazier stand",PrimitiveType.Cylinder,new Vector3(0,.36f,0),new Vector3(.18f,.36f,.18f),wood);
        Shape("Work brazier bowl",PrimitiveType.Cylinder,new Vector3(0,.76f,0),new Vector3(.48f,.065f,.48f),wood);
        Shape("Low warm brazier flame",PrimitiveType.Sphere,new Vector3(0,.94f,0),new Vector3(.20f,.30f,.20f),fire);
        var l=new GameObject("Warm task light over unfinished masonry",typeof(Light)).GetComponent<Light>();l.transform.SetParent(lamp,false);l.transform.localPosition=new Vector3(0,1.1f,0);l.type=LightType.Point;l.color=new Color(1,.65f,.32f);l.intensity=12;l.range=7;l.shadows=LightShadows.None;
    }
    public static object Finish()
    {
        root=GameObject.Find(Name).transform;WorkLamp(root);var scene=root.gameObject.scene;EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var sv=SceneView.lastActiveSceneView;if(sv!=null){sv.sceneLighting=true;sv.sceneViewState.showSkybox=true;sv.LookAt(new Vector3(0,25.5f,30),Quaternion.Euler(14,-24,0),24,false,true);sv.Repaint();}return new{saved=!scene.isDirty};
    }
    public static object CaptureDetail()
    {
        var source=Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).First(c=>c.name=="Review | plaza and basin");
        var go=Object.Instantiate(source.gameObject);go.name="Temporary upper masonry review";go.hideFlags=HideFlags.HideAndDontSave;var camera=go.GetComponent<Camera>();camera.enabled=false;camera.transform.position=new Vector3(25,33,-2);camera.transform.LookAt(new Vector3(0,25.5f,30));camera.orthographic=false;camera.fieldOfView=38;
        var rt=new RenderTexture(1600,1100,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var previous=RenderTexture.active;var image=new Texture2D(1600,1100,TextureFormat.RGB24,false);
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,1100),0,0);image.Apply();File.WriteAllBytes("Assets/Temp/pipeline-screenshots/garden_reference_upper_detail.png",image.EncodeToPNG());}
        finally{RenderTexture.active=previous;camera.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(image);Object.DestroyImmediate(go);}
        return "Assets/Temp/pipeline-screenshots/garden_reference_upper_detail.png";
    }
}
