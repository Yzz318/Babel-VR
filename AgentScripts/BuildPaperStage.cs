using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PaperStage;

public static class BuildPaperStage
{
    const string Folder = "Assets/PaperStage/";
    const string ScenePath = "Assets/Scenes/03_Paper_Stage_Study.unity";
    static Transform root;
    static Material cream, edge, sage, sageDark, sageLight, teal, rust, ochre, ink;
    static Texture2D grain;
    static int meshId;
    static System.Random random = new System.Random(731);
    static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);

    public static object Main()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play mode before building the study.");
        for (int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new Exception("Unsaved scene detected. Existing work has not been touched.");
        if (File.Exists(ScenePath) || Directory.Exists(Folder+"Materials"))
            throw new Exception("The paper study already exists; refusing to overwrite it.");
        foreach(var sub in new[]{"Materials","Meshes","Textures","Settings","Reference"})
            Directory.CreateDirectory(Folder+sub);
        // Preserve the supplied image byte-for-byte. Only the mesh silhouette selects its visible pixels.
        File.Copy("/var/folders/7p/7192jlfd0wd5fp25_02jmmmm0000gn/T/codex-clipboard-7482667c-8165-4125-aaa6-532d08eb2c8b.png", Folder+"Reference/Original_Character_Design.png");
        AssetDatabase.Refresh();
        var importer = (TextureImporter)AssetImporter.GetAtPath(Folder+"Reference/Original_Character_Design.png");
        importer.textureType=TextureImporterType.Default;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.maxTextureSize=2048;
        importer.mipmapEnabled=true;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.filterMode=FilterMode.Bilinear;
        importer.SaveAndReimport();

        var originalPipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        var originalPipelineName = originalPipeline.name;
        var originalOverridePath = AssetDatabase.GetAssetPath(QualitySettings.renderPipeline);
        var pipeline = UnityEngine.Object.Instantiate(originalPipeline);
        pipeline.name="Paper Stage Preview URP";
        pipeline.shadowDistance=40;
        pipeline.shadowCascadeCount=2;
        pipeline.msaaSampleCount=4;
        pipeline.supportsHDR=false;
        AssetDatabase.CreateAsset(pipeline,Folder+"Settings/Paper_Stage_Preview_URP.asset");
        // Clone its renderer as well, so the study has no write path into the museum renderer.
        var pipelineSO=new SerializedObject(pipeline);
        var renderers=pipelineSO.FindProperty("m_RendererDataList");
        for(int i=0;i<renderers.arraySize;i++)
        {
            var source=renderers.GetArrayElementAtIndex(i).objectReferenceValue;
            if(source==null)continue;
            var clone=UnityEngine.Object.Instantiate(source);
            clone.name="Paper Stage Forward Renderer "+i;
            AssetDatabase.CreateAsset(clone,Folder+"Settings/Paper_Stage_Renderer_"+i+".asset");
            var so=new SerializedObject(clone);
            var mode=so.FindProperty("m_RenderingMode"); if(mode!=null)mode.intValue=0;
            var features=so.FindProperty("m_RendererFeatures"); if(features!=null)features.ClearArray();
            var featureMap=so.FindProperty("m_RendererFeatureMap"); if(featureMap!=null)featureMap.ClearArray();
            var priming=so.FindProperty("m_DepthPrimingMode"); if(priming!=null)priming.intValue=0;
            so.ApplyModifiedPropertiesWithoutUndo();
            renderers.GetArrayElementAtIndex(i).objectReferenceValue=clone;
        }
        pipelineSO.ApplyModifiedPropertiesWithoutUndo();

        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        // Existing scene lighting components can restore their own override while unloading.
        QualitySettings.renderPipeline=String.IsNullOrEmpty(originalOverridePath) ? null : AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(originalOverridePath);
        root=new GameObject("PAPER STAGE | Original character art study").transform;
        grain=MakeGrain();
        cream=Mat("01 Warm ivory paper",new Color(.88f,.81f,.65f));
        edge=Mat("02 Cut cardboard edge",new Color(.53f,.35f,.19f));
        sage=Mat("03 Sage paper",new Color(.48f,.58f,.36f));
        sageDark=Mat("04 Forest paper",new Color(.23f,.37f,.28f));
        sageLight=Mat("05 Pale leaf paper",new Color(.68f,.72f,.45f));
        teal=Mat("06 Hand painted teal",new Color(.10f,.36f,.37f));
        rust=Mat("07 Rust red paper",new Color(.65f,.25f,.13f));
        ochre=Mat("08 Ochre paper",new Color(.74f,.48f,.20f));
        ink=Mat("09 Brown drawn lines",new Color(.25f,.16f,.10f));

        // A low, layered cardboard diorama with a clear front edge.
        Box("Thick ivory base sheet",V(0,-.22f,1),V(13,.36f,10),cream);
        Box("Corrugated core",V(0,-.13f,1),V(12.9f,.12f,9.9f),edge);
        Box("Sage top sheet",V(0,-.025f,1),V(12.75f,.10f,9.75f),sage);
        for(int i=0;i<65;i++)
            Box("Cardboard edge flute "+i,V(-6.3f+i*.197f,-.125f,-3.96f),V(.014f,.085f,.012f),ochre);
        for(int i=0;i<11;i++)
        {
            float z=-3.55f+i*.57f;
            float x=1.05f+Mathf.Sin(i*.6f)*.45f;
            var step=Box("Loose paper path tile "+i,V(x,.045f,z),V(1.16f,.025f,.48f),cream);
            step.transform.localEulerAngles=V(0,Mathf.Sin(i*1.8f)*8,0);
            Box("Path hand drawn dash "+i,V(x-.36f,.061f,z-.14f),V(.22f,.006f,.012f),ochre);
        }

        // Layered landscape silhouettes, with real gaps between the sheets.
        Poly("Back olive rolling hill",Points(-6,0,-6,1.4f,-4.9f,2.25f,-3.6f,2.6f,-2.3f,1.85f,-.8f,1.2f,1,1.5f,3,2.1f,4.8f,1.6f,6,1,6,0),V(0,0,5.45f),.08f,sageLight);
        Poly("Middle sage rolling hill",Points(-6,0,-6,.65f,-4.2f,1.5f,-2.6f,1.8f,-.9f,.8f,1.5f,.55f,3,1.4f,4.8f,1.8f,6,.9f,6,0),V(0,0,5.12f),.07f,sage);
        Poly("Folded mountain left",Points(-1.6f,0,0,3.15f,1.7f,0),V(-.6f,.15f,5.65f),.14f,cream);
        Poly("Mountain folded shade",Points(0,3.15f,.32f,.45f,1.7f,0),V(-.6f,.15f,5.54f),.012f,ochre);
        Cloud("Cloud left",V(-3.9f,4.05f,5.7f),1.1f);
        Cloud("Cloud right",V(3.0f,4.5f,5.7f),.85f);

        Tree(V(-4.1f,0,2.0f),1.15f);
        Tree(V(-5.1f,0,4.15f),.72f);
        Tree(V(4.9f,0,4.0f),.72f);
        Cottage(V(2.75f,0,2.7f));

        // All three supplied drawings remain intact, including their cream border and brown line.
        var art=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Reference/Original_Character_Design.png");
        var artMat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Original character art - unchanged image"};
        artMat.SetTexture("_BaseMap",art); artMat.SetColor("_BaseColor",Color.white);
        artMat.SetFloat("_Smoothness",0); artMat.SetFloat("_Metallic",0); artMat.SetFloat("_Cull",0);
        artMat.SetFloat("_ReceiveShadows",0); artMat.EnableKeyword("_RECEIVE_SHADOWS_OFF");
        AssetDatabase.CreateAsset(artMat,Folder+"Materials/10 Original character art.mat");
        Character("Character A - original tall design",new[]{149,108,187,94,229,100,270,134,274,158,284,177,275,220,279,245,303,269,325,293,321,331,308,353,312,392,330,431,310,458,272,470,267,503,280,524,255,538,231,518,183,540,142,522,137,503,105,478,70,477,57,451,51,403,61,374,78,348,98,315,115,293,127,265,109,249,101,226,90,208,96,183,105,150,147,124},V(-2.20f,.045f,-.75f),2.35f,artMat);
        Character("Character B - original small design",new[]{390,280,408,249,430,263,460,244,465,224,485,211,504,225,532,215,552,212,566,240,590,245,600,264,623,280,635,304,626,325,606,341,620,376,627,409,621,449,603,469,566,469,578,493,583,511,557,529,526,548,500,529,474,539,432,538,422,521,438,502,448,488,425,478,399,478,373,463,359,437,363,400,376,374,393,353,401,331,380,316,369,296},V(-.2f,.045f,-.92f),1.78f,artMat);
        Character("Character C - original elder design",new[]{748,106,770,76,837,72,857,98,863,121,859,155,874,174,887,199,885,227,906,260,920,291,936,328,958,342,964,366,960,392,947,418,920,429,915,463,900,485,910,509,898,531,847,552,820,531,777,538,737,531,731,512,749,491,741,468,715,462,699,434,683,415,662,402,654,382,662,351,676,324,694,306,698,278,712,257,693,242,688,228,699,192,721,178,731,155,744,146},V(1.75f,.045f,-.6f),2.50f,artMat);

        // Small craft details tie the set to the drawn character palette.
        for(int i=0;i<18;i++)
        {
            float x=(float)random.NextDouble()*11-5.5f;
            float z=(float)random.NextDouble()*7.2f-2.8f;
            if(Mathf.Abs(x-1)<1.0f || (z<.4f && x>-3.1f && x<2.8f) || (x>1.5f&&z>1.4f))continue;
            Grass(V(x,.04f,z),.22f+(float)random.NextDouble()*.20f);
        }
        Flower(V(-3.9f,.04f,-1.55f),.38f);
        Flower(V(3.5f,.04f,-2.05f),.30f);
        Flower(V(-2.85f,.04f,2.3f),.32f);
        Fence(V(-4.7f,0,-.05f),2.5f);
        Fence(V(4.8f,0,.25f),1.8f);
        Box("Study label ivory backing",V(-3.7f,.19f,-3.4f),V(3.65f,.075f,.62f),cream);
        var title=Label("PAPER / FIELD NOTES",V(-3.7f,.233f,-3.4f),.125f,ink.color);
        title.transform.rotation=Quaternion.Euler(90,0,0);

        var sun=new GameObject("Warm soft key light").AddComponent<Light>();
        sun.transform.SetParent(root);sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(48,-32,0);
        sun.color=new Color(1,.94f,.84f);sun.intensity=1.25f;
        sun.shadows=LightShadows.Soft;sun.shadowStrength=.72f;sun.shadowBias=.025f;sun.shadowNormalBias=.1f;
        RenderSettings.sun=sun;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.68f,.75f,.76f);
        RenderSettings.ambientEquatorColor=new Color(.57f,.58f,.47f);
        RenderSettings.ambientGroundColor=new Color(.37f,.32f,.23f);
        RenderSettings.fog=false;RenderSettings.skybox=null;

        var camera=new GameObject("Main Camera - paper stage overview").AddComponent<Camera>();
        camera.transform.SetParent(root);camera.tag="MainCamera";
        camera.transform.position=V(9,7.7f,-16);camera.transform.LookAt(V(0,1,1));
        camera.fieldOfView=34;camera.nearClipPlane=.1f;camera.farClipPlane=80;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.79f,.83f,.77f);
        camera.allowHDR=false;camera.allowMSAA=true;camera.stereoTargetEye=StereoTargetEyeMask.None;
        camera.AdditionalCameraData().renderPostProcessing=false;
        camera.gameObject.AddComponent<AudioListener>();
        var preview=root.gameObject.AddComponent<PaperStagePreview>();
        preview.previewPipeline=pipeline;preview.previewCamera=camera;
        EditorSceneManager.SaveScene(scene,ScenePath);
        AssetDatabase.SaveAssets();
        if(SceneView.lastActiveSceneView!=null)
        {
            SceneView.lastActiveSceneView.pivot=V(0,1,1);
            SceneView.lastActiveSceneView.rotation=camera.transform.rotation;
            SceneView.lastActiveSceneView.size=11;
            SceneView.lastActiveSceneView.Repaint();
        }
        Selection.activeGameObject=root.gameObject;
        return new {scene=ScenePath,characters=3,meshes=meshId,originalArt=Folder+"Reference/Original_Character_Design.png",pipeline=AssetDatabase.GetAssetPath(pipeline),previousPipeline=originalPipelineName};
    }

    static UniversalAdditionalCameraData AdditionalCameraData(this Camera camera) => camera.GetUniversalAdditionalCameraData();

    static Texture2D MakeGrain()
    {
        var t=new Texture2D(256,256,TextureFormat.RGB24,true){name="Subtle handmade paper fibers",wrapMode=TextureWrapMode.Repeat};
        var pixels=new Color[256*256];
        for(int y=0;y<256;y++)for(int x=0;x<256;x++)
        {
            float n=.92f+(float)random.NextDouble()*.08f;
            if(random.NextDouble()<.018)n-=.08f;
            pixels[y*256+x]=new Color(n,n,n);
        }
        t.SetPixels(pixels);t.Apply();
        File.WriteAllBytes(Folder+"Textures/Paper_Grain.png",t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(Folder+"Textures/Paper_Grain.png");
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Textures/Paper_Grain.png");
    }
    static Material Mat(string name,Color color)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};
        m.SetColor("_BaseColor",color);m.SetTexture("_BaseMap",grain);
        m.SetFloat("_Smoothness",.04f);m.SetFloat("_Metallic",0);m.SetFloat("_Cull",0);
        AssetDatabase.CreateAsset(m,Folder+"Materials/"+name+".mat");return m;
    }
    static GameObject Box(string name,Vector3 position,Vector3 size,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;
        go.transform.SetParent(root);go.transform.position=position;go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=material;return go;
    }
    static Vector2[] Points(params float[] xy)
    {
        var points=new Vector2[xy.Length/2];for(int i=0;i<points.Length;i++)points[i]=new Vector2(xy[i*2],xy[i*2+1]);return points;
    }
    static GameObject Poly(string name,Vector2[] points,Vector3 position,float depth,Material face,Vector2[] uv=null)
    {
        var vertices=new List<Vector3>();var uvs=new List<Vector2>();
        for(int layer=0;layer<2;layer++)for(int i=0;i<points.Length;i++)
        {vertices.Add(V(points[i].x,points[i].y,layer*depth));uvs.Add(uv==null?points[i]*.4f:uv[i]);}
        var faceTris=Triangulate(points);var triangles=new List<int>();
        foreach(var i in faceTris.AsEnumerable().Reverse())triangles.Add(i);
        foreach(var i in faceTris)triangles.Add(i+points.Length);
        var sides=new List<int>();
        for(int i=0;i<points.Length;i++)
        {int j=(i+1)%points.Length,n=points.Length;sides.AddRange(new[]{i,j,j+n,i,j+n,i+n});}
        var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.subMeshCount=2;
        mesh.SetTriangles(triangles,0);mesh.SetTriangles(sides,1);mesh.RecalculateNormals();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,Folder+"Meshes/"+(++meshId).ToString("D3")+"_"+name.Replace('/','-')+".asset");
        var go=new GameObject(name);go.transform.SetParent(root);go.transform.position=position;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials=new[]{face,edge};return go;
    }
    static List<int> Triangulate(Vector2[] points)
    {
        var indices=Enumerable.Range(0,points.Length).ToList();
        float area=0;for(int i=0;i<points.Length;i++){var a=points[i];var b=points[(i+1)%points.Length];area+=a.x*b.y-b.x*a.y;}
        if(area<0)indices.Reverse();
        var result=new List<int>();int guard=0;
        while(indices.Count>2&&guard++<points.Length*points.Length)
        {
            bool clipped=false;
            for(int k=0;k<indices.Count;k++)
            {
                int a=indices[(k+indices.Count-1)%indices.Count],b=indices[k],c=indices[(k+1)%indices.Count];
                if(Cross(points[b]-points[a],points[c]-points[b])<=.000001f)continue;
                bool contains=false;
                foreach(int j in indices)
                    if(j!=a&&j!=b&&j!=c&&Inside(points[j],points[a],points[b],points[c])){contains=true;break;}
                if(contains)continue;
                result.AddRange(new[]{a,b,c});indices.RemoveAt(k);clipped=true;break;
            }
            if(!clipped)throw new Exception("Could not triangulate a paper outline.");
        }
        return result;
    }
    static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
    static bool Inside(Vector2 p,Vector2 a,Vector2 b,Vector2 c)=>Cross(b-a,p-a)>=0&&Cross(c-b,p-b)>=0&&Cross(a-c,p-c)>=0;
    static void Character(string name,int[] pixels,Vector3 position,float height,Material material)
    {
        int minX=int.MaxValue,maxX=0,minY=int.MaxValue,maxY=0;
        for(int i=0;i<pixels.Length;i+=2){minX=Math.Min(minX,pixels[i]);maxX=Math.Max(maxX,pixels[i]);minY=Math.Min(minY,pixels[i+1]);maxY=Math.Max(maxY,pixels[i+1]);}
        float scale=height/(maxY-minY);var points=new Vector2[pixels.Length/2];var uv=new Vector2[points.Length];
        for(int i=0;i<points.Length;i++)
        {points[i]=new Vector2((pixels[2*i]-(minX+maxX)*.5f)*scale,(maxY-pixels[2*i+1])*scale);uv[i]=new Vector2(pixels[2*i]/1018f,1-pixels[2*i+1]/617f);}
        var go=Poly(name,points,position,.015f,material,uv);go.transform.eulerAngles=V(0,-17,0);
    }
    static void Tree(Vector3 p,float scale)
    {
        var trunk=Poly("Folded tree trunk",Points(-.19f,0,-.15f,2.3f,.10f,2.65f,.23f,0),p,.12f,ochre);trunk.transform.localScale=Vector3.one*scale;
        var leaf=Points(-1.3f,.25f,-1.55f,.65f,-1.28f,1.12f,-1.35f,1.6f,-.8f,1.83f,-.52f,2.17f,.04f,2.02f,.58f,2.2f,.94f,1.75f,1.38f,1.58f,1.23f,.96f,1.48f,.55f,.88f,.18f,.22f,.32f,-.45f,.12f);
        var a=Poly("Tree canopy back sheet",leaf,p+V(0,1.15f*scale,.13f),.07f,sageDark);a.transform.localScale=Vector3.one*scale;
        var b=Poly("Tree canopy middle sheet",leaf,p+V(.10f,1.24f*scale,-.07f),.045f,sage);b.transform.localScale=Vector3.one*scale*.86f;
        var c=Poly("Tree canopy top sheet",leaf,p+V(-.11f,1.48f*scale,-.20f),.035f,sageLight);c.transform.localScale=Vector3.one*scale*.62f;
        Line("Tree pencil branch",p+V(0,.45f*scale,-.025f),p+V(.06f,2.4f*scale,-.025f),.018f,edge);
        Line("Tree pencil left fork",p+V(.03f,1.5f*scale,-.03f),p+V(-.5f,2.03f*scale,-.25f),.018f,edge);
    }
    static void Cottage(Vector3 p)
    {
        Box("Cottage ivory cardboard walls",p+V(0,1.03f,0),V(2.9f,2.06f,2.25f),cream);
        Poly("Cottage front gable",Points(-1.45f,0,0,1.18f,1.45f,0),p+V(0,2.06f,-1.135f),.10f,cream);
        Poly("Cottage back gable",Points(-1.45f,0,0,1.18f,1.45f,0),p+V(0,2.06f,1.04f),.10f,cream);
        foreach(int sign in new[]{-1,1})
        {
            var roof=Box("Teal folded roof "+sign,p+V(sign*.83f,2.66f,0),V(2.18f,.085f,2.75f),teal);
            roof.transform.eulerAngles=V(0,0,-sign*38);
            Line("Roof cut edge "+sign,p+V(0,3.34f,-1.39f),p+V(sign*1.69f,2.03f,-1.39f),.047f,edge);
        }
        Line("Roof ridge fold",p+V(0,3.34f,-1.4f),p+V(0,3.34f,1.4f),.045f,ochre);
        Box("Layered rust doorway",p+V(-.25f,.68f,-1.165f),V(.78f,1.36f,.055f),rust);
        Box("Door inset paper",p+V(-.25f,.68f,-1.203f),V(.63f,1.22f,.025f),ochre);
        Box("Door handle",p+V(-.05f,.65f,-1.225f),V(.055f,.09f,.025f),ink);
        foreach(float x in new[]{-.94f,.91f})
        {
            Box("Window ivory frame",p+V(x,1.36f,-1.185f),V(.66f,.65f,.075f),edge);
            Box("Window blue paper glass",p+V(x,1.36f,-1.232f),V(.53f,.52f,.025f),teal);
            Box("Window horizontal mullion",p+V(x,1.36f,-1.252f),V(.57f,.033f,.015f),cream);
            Box("Window vertical mullion",p+V(x,1.36f,-1.253f),V(.033f,.57f,.015f),cream);
        }
        Box("Side window cream frame",p+V(1.47f,1.35f,.15f),V(.045f,.82f,.75f),edge);
        Box("Side window teal inset",p+V(1.50f,1.35f,.15f),V(.025f,.66f,.59f),teal);
        Box("Fold tab on side wall",p+V(1.464f,.42f,-.82f),V(.023f,.67f,.18f),ochre);
        for(int i=0;i<7;i++)Box("Visible tab stitch",p+V(1.48f,.16f+i*.08f,-.82f),V(.014f,.025f,.05f),edge);
        Box("Paper doorstep",p+V(-.25f,.08f,-1.5f),V(1.12f,.12f,.5f),cream);
        Box("Little hanging sign",p+V(0,1.94f,-1.2f),V(1.25f,.24f,.045f),sageLight);
        Label("PAPER HOUSE",p+V(0,1.94f,-1.234f),.095f,ink.color);
        Line("Bunting string",p+V(-1.5f,2.02f,-1.42f),p+V(1.5f,2.02f,-1.42f),.012f,edge);
        for(int i=0;i<7;i++)Poly("Folded bunting flag "+i,Points(-.13f,0,.13f,0,0,-.28f),p+V(-1.2f+i*.4f,2.02f,-1.44f),.015f,i%2==0?rust:ochre);
    }
    static void Cloud(string name,Vector3 p,float scale)
    {
        var go=Poly(name,Points(-1,0,-1.18f,.2f,-1.08f,.42f,-.77f,.45f,-.68f,.72f,-.36f,.8f,-.10f,.58f,.2f,.65f,.41f,.43f,.77f,.45f,.97f,.20f,.88f,0),p,.06f,cream);
        go.transform.localScale=Vector3.one*scale;
    }
    static void Grass(Vector3 p,float scale)
    {
        var go=Poly("Hand cut paper grass",Points(-.9f,0,-.6f,1,-.15f,.25f,.05f,1.35f,.35f,.3f,.8f,.95f,.65f,0),p,.018f,sageDark);
        go.transform.localScale=Vector3.one*scale;go.transform.eulerAngles=V(0,-15,0);
    }
    static void Flower(Vector3 p,float scale)
    {
        Line("Flower folded stem",p,p+V(0,scale*1.6f,0),.022f,sageDark);
        var petal=Points(-.3f,0,-.58f,.2f,-.4f,.5f,-.18f,.44f,0,.76f,.23f,.52f,.51f,.55f,.62f,.22f,.37f,0,.14f,.15f,0,-.1f);
        var go=Poly("Rust paper flower",petal,p+V(0,scale*1.65f,-.03f),.025f,rust);go.transform.localScale=Vector3.one*scale;
        var center=Poly("Ochre flower center",Points(-.12f,0,-.18f,.17f,0,.29f,.19f,.15f,.12f,-.02f),p+V(0,scale*1.73f,-.06f),.012f,ochre);center.transform.localScale=Vector3.one*scale;
    }
    static void Fence(Vector3 p,float width)
    {
        for(int i=0;i<5;i++)Box("Paper fence post",p+V(i*width/4-width*.5f,.36f,0),V(.11f,.72f,.055f),cream);
        foreach(float y in new[]{.22f,.50f})Box("Paper fence cross strip",p+V(0,y,-.04f),V(width+.14f,.09f,.04f),ochre);
    }
    static void Line(string name,Vector3 start,Vector3 end,float width,Material material)
    {
        var go=Box(name,(start+end)*.5f,V(width,(end-start).magnitude,width),material);
        go.transform.rotation=Quaternion.FromToRotation(Vector3.up,end-start);
    }
    static TextMesh Label(string value,Vector3 p,float size,Color color)
    {
        var go=new GameObject(value);go.transform.SetParent(root);go.transform.position=p;
        var text=go.AddComponent<TextMesh>();text.text=value;text.fontSize=80;text.characterSize=size;
        text.characterSize*=.2f;
        text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=color;return text;
    }
}
