using System;
using System.Collections.Generic;
using System.Linq;
using BabelBlockout.Narrative;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Targeted authoring only: does not reinstall the narrative or rebuild the village.
public static class StyleNpcCloudBubble
{
    const string Folder = "Assets/BabelBlockout/Narrative/DialogueArt/";
    static Material paper, ink, edge, shade;
    static readonly Color Ink = new Color(.24f,.15f,.085f);

    public static string Main()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode required");
        for (int i=0;i<SceneManager.sceneCount;i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new Exception("Preserve unsaved scenes first");
        var s=SceneManager.GetSceneByPath("Assets/Scenes/02_Village_Blockout.unity");
        if (!s.isLoaded) throw new Exception("Open village additively first");
        var d=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<DialoguePresenter>(true)).Single();
        var root=d.bubble.transform;
        var backing=root.Find("Ink subtitle backing");
        if (backing==null) throw new Exception("Existing subtitle backing missing");
        System.IO.Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        paper=Mat("Warm paper",new Color(.96f,.91f,.77f),true);
        ink=Mat("Brown pencil",Ink,false);
        edge=Mat("Cut cardboard edge",new Color(.48f,.32f,.18f),false);
        shade=Mat("Paper fold",new Color(.81f,.73f,.57f),true);
        // Keep the original object and any serialized references; replace only its geometry.
        backing.GetComponent<MeshRenderer>().enabled=false;
        var previous=root.Find("Paper cloud artwork");
        if (previous!=null) Object.DestroyImmediate(previous.gameObject);
        var art=new GameObject("Paper cloud artwork").transform;
        SceneManager.MoveGameObjectToScene(art.gameObject,s);art.SetParent(root,false);
        var cloud=Cloud();
        Shape("Cloud",art,cloud,Vector2.zero,1);
        Shape("Thought 1",art,Circle(.105f),new Vector2(-.64f,-.91f),1);
        Shape("Thought 2",art,Circle(.069f),new Vector2(-.47f,-1.12f),1);
        Shape("Thought 3",art,Circle(.044f),new Vector2(-.28f,-1.28f),1);
        // A few quiet pencil strokes and folded corners echo the paper puppet's illustration.
        Stroke("Upper pencil echo",art,new[]{new Vector2(-1.28f,.48f),new Vector2(-1.20f,.55f),new Vector2(-1.12f,.57f)},.005f,ink,-.024f);
        Stroke("Lower pencil echo",art,new[]{new Vector2(.85f,-.55f),new Vector2(.96f,-.52f),new Vector2(1.02f,-.46f)},.005f,ink,-.024f);
        Face("Fold",art,new[]{new Vector2(1.22f,-.35f),new Vector2(1.40f,-.33f),new Vector2(1.32f,-.47f)},shade,-.023f);
        Stroke("Fold crease",art,new[]{new Vector2(1.22f,-.35f),new Vector2(1.32f,-.47f)},.006f,ink,-.026f);
        root.localPosition=new Vector3(0,2.82f,-.1f);
        Text(d.subtitle,new Vector3(0,.06f,-.055f),new Vector2(2.30f,.70f),1.45f,Ink);
        d.subtitle.enableAutoSizing=true;d.subtitle.fontSizeMin=1.10f;d.subtitle.fontSizeMax=1.45f;
        d.subtitle.textWrappingMode=TextWrappingModes.Normal;d.subtitle.overflowMode=TextOverflowModes.Overflow;
        Text(d.controls,new Vector3(0,-.49f,-.055f),new Vector2(2.68f,.22f),.52f,new Color(.40f,.29f,.17f));
        Tab(d.nextButton.transform,new Vector3(.21f,-.92f,-.04f),.82f);
        Tab(d.skipButton.transform,new Vector3(1.23f,-.92f,-.04f),1.10f);
        Tab(root.Cast<Transform>().Single(t=>t.name=="REPLAY / HINT"),new Vector3(2.35f,-.34f,-.04f),1.32f);
        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);AssetDatabase.SaveAssets();
        return "Saved village paper cloud; original presenter, TMP references, tablet colliders and XRI events preserved.";
    }

    static void Text(TMP_Text t,Vector3 p,Vector2 size,float font,Color color)
    {
        t.transform.localPosition=p;t.rectTransform.sizeDelta=size;t.fontSize=font;
        t.color=color;t.alignment=TextAlignmentOptions.Center;t.margin=Vector4.zero;
    }

    static void Tab(Transform tab,Vector3 p,float width)
    {
        tab.localPosition=p;
        var tablet=tab.Find("Tablet");
        tablet.localScale=new Vector3(width,.30f,.045f);
        tablet.GetComponent<MeshRenderer>().sharedMaterial=edge;
        var previous=tab.Find("Paper tab artwork");
        if(previous!=null)Object.DestroyImmediate(previous.gameObject);
        var art=new GameObject("Paper tab artwork").transform;art.SetParent(tab,false);
        var poly=new[]{new Vector2(-width/2+.035f,-.125f),new Vector2(width/2-.045f,-.125f),new Vector2(width/2,-.08f),new Vector2(width/2-.014f,.12f),new Vector2(-width/2+.015f,.128f),new Vector2(-width/2,-.07f)};
        Face(tab.name+" paper tab",art,poly,paper,-.03f);
        var loop=poly.Concat(new[]{poly[0]}).ToArray();
        Stroke(tab.name+" pencil tab rim",art,loop,.006f,ink,-.034f);
        var label=tab.GetComponentInChildren<TMP_Text>(true);
        Text(label,new Vector3(0,0,-.06f),new Vector2(width-.09f,.25f),.70f,Ink);
    }

    static Material Mat(string name,Color color,bool texture)
    {
        var path=Folder+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));AssetDatabase.CreateAsset(mat,path);}
        mat.SetColor("_BaseColor",color);mat.SetFloat("_Cull",0);
        if(texture)mat.SetTexture("_BaseMap",PaperTexture());
        EditorUtility.SetDirty(mat);return mat;
    }

    static Texture2D PaperTexture()
    {
        var path=Folder+"Paper fibres.asset";
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(tex!=null)return tex;
        tex=new Texture2D(256,256,TextureFormat.RGB24,true){name="Paper fibres",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
        var pixels=new Color[256*256];var random=new System.Random(8713);
        for(int y=0;y<256;y++)for(int x=0;x<256;x++){
            float n=.94f+(float)random.NextDouble()*.045f+Mathf.PerlinNoise(x*.042f,y*.12f)*.015f;
            pixels[y*256+x]=new Color(n,n,n);
        }
        tex.SetPixels(pixels);tex.Apply();AssetDatabase.CreateAsset(tex,path);return tex;
    }

    static List<Vector2> Cloud()
    {
        var points=new List<Vector2>();Vector2 start=new Vector2(-1.26f,-.32f);points.Add(start);
        Curve(points,new Vector2(-1.90f,-.22f),new Vector2(-1.90f,.34f),new Vector2(-1.46f,.32f));
        Curve(points,new Vector2(-1.50f,.68f),new Vector2(-1.16f,.76f),new Vector2(-.90f,.62f));
        Curve(points,new Vector2(-.82f,1.04f),new Vector2(-.42f,1.05f),new Vector2(-.28f,.82f));
        Curve(points,new Vector2(-.12f,1.13f),new Vector2(.32f,1.03f),new Vector2(.41f,.79f));
        Curve(points,new Vector2(.72f,.95f),new Vector2(1.03f,.83f),new Vector2(1.04f,.53f));
        Curve(points,new Vector2(1.64f,.56f),new Vector2(1.83f,.28f),new Vector2(1.47f,.19f));
        Curve(points,new Vector2(1.93f,-.10f),new Vector2(1.70f,-.53f),new Vector2(1.25f,-.42f));
        Curve(points,new Vector2(1.15f,-.84f),new Vector2(.77f,-.91f),new Vector2(.58f,-.65f));
        Curve(points,new Vector2(.34f,-.94f),new Vector2(0,-1),new Vector2(-.17f,-.70f));
        Curve(points,new Vector2(-.40f,-.95f),new Vector2(-.78f,-.90f),new Vector2(-.85f,-.59f));
        Curve(points,new Vector2(-1.12f,-.74f),new Vector2(-1.42f,-.63f),start);
        points.RemoveAt(points.Count-1);
        return points.Select((p,i)=>new Vector2(p.x,p.y*.80f)+new Vector2(Mathf.Sin(i*2.17f)*.003f,Mathf.Cos(i*1.37f)*.003f)).ToList();
    }
    static void Curve(List<Vector2> points,Vector2 b,Vector2 c,Vector2 d)
    {
        var a=points[points.Count-1];
        for(int i=1;i<=10;i++){float t=i/10f,u=1-t;points.Add(u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d);}
    }
    static List<Vector2> Circle(float radius)=>Enumerable.Range(0,28).Select(i=>new Vector2(Mathf.Cos(i*Mathf.PI/14),Mathf.Sin(i*Mathf.PI/14))*radius*(1+Mathf.Sin(i*2.3f)*.025f)).ToList();
    static void Shape(string name,Transform parent,IList<Vector2> points,Vector2 offset,float scale)
    {
        Face(name+" cardboard",parent,points.Select(p=>p*scale*1.025f+offset+new Vector2(.008f,-.014f)).ToArray(),edge,.021f);
        Face(name+" paper",parent,points.Select(p=>p*scale+offset).ToArray(),paper,0);
        var line=points.Select(p=>p*scale*.982f+offset).ToList();line.Add(line[0]);
        Stroke(name+" pencil outline",parent,line,.010f*scale,ink,-.009f);
    }
    static void Face(string name,Transform parent,IList<Vector2> points,Material material,float z)
    {
        var center=points.Aggregate(Vector2.zero,(a,b)=>a+b)/points.Count;
        var verts=new List<Vector3>{new Vector3(center.x,center.y,z)};
        verts.AddRange(points.Select(p=>new Vector3(p.x,p.y,z)));
        var indices=new List<int>();for(int i=0;i<points.Count;i++){indices.Add(0);indices.Add(i+1);indices.Add((i+1)%points.Count+1);}
        MeshObject(name,parent,verts,indices,material);
    }
    static void Stroke(string name,Transform parent,IList<Vector2> points,float width,Material material,float z)
    {
        var v=new List<Vector3>();var tris=new List<int>();
        for(int i=0;i<points.Count-1;i++){
            var a=points[i];var b=points[i+1];var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;
            int j=v.Count;v.Add(new Vector3(a.x+n.x,a.y+n.y,z));v.Add(new Vector3(a.x-n.x,a.y-n.y,z));v.Add(new Vector3(b.x+n.x,b.y+n.y,z));v.Add(new Vector3(b.x-n.x,b.y-n.y,z));
            tris.AddRange(new[]{j,j+1,j+2,j+2,j+1,j+3});
        }
        MeshObject(name,parent,v,tris,material);
    }
    static void MeshObject(string name,Transform parent,List<Vector3> verts,List<int> indices,Material material)
    {
        string safe=name.Replace("/","-");var path=Folder+safe+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh==null){mesh=new Mesh{name=name};AssetDatabase.CreateAsset(mesh,path);}else mesh.Clear();
        mesh.SetVertices(verts);mesh.SetTriangles(indices,0);mesh.SetUVs(0,verts.Select(p=>new Vector2(p.x*.65f,p.y*.65f)).ToList());mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);
        go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
}
