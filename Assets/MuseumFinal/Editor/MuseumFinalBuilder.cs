using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;
using BabelBlockout;
using Object = UnityEngine.Object;

// Explicitly invoked through the connected Unity Editor. Never runs on import.
public static class MuseumFinalBuilder
{
    const string F = "Assets/MuseumFinal/";
    static Transform root, structure, trim, exhibits, lighting, ceiling;
    static Material stone, ivory, walnut, bronze, gold, marble, darkMarble, carpet, black, glow, terracotta, leaf;
    static Dictionary<string, Mesh> meshes;
    static TMP_FontAsset font;

    public static object Build()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play mode first.");
        foreach (string folder in new[]{"Materials","Textures","Meshes","Settings","Backups"}) Directory.CreateDirectory(F+folder);
        for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
        {
            var s=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if(s.isDirty) EditorSceneManager.SaveScene(s,AssetDatabase.GenerateUniqueAssetPath(F+"Backups/"+s.name+"_unsaved_snapshot.unity"),true);
        }
        AssetDatabase.Refresh();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        root=new GameObject("01 MUSEUM | THE BABEL COLLECTION").transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject,"Create Museum Final Render");
        structure=Group("01 Architecture | stone and walnut");
        trim=Group("02 Architectural ornament");
        ceiling=Group("03 Coffered ceiling [hide for cutaway]");
        exhibits=Group("04 Collection and furnishings");
        lighting=Group("05 Lighting and atmosphere");
        meshes=new Dictionary<string,Mesh>();
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        CreateMaterials();
        ConfigurePipeline();
        BuildShell();
        BuildFloor();
        BuildWoodwork();
        BuildCeiling();
        BuildPainting();
        BuildCollection();
        BuildLights();
        BuildCameras();
        BuildPostProcessing();
        RenderSettings.skybox=null;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.26f,.29f,.33f);
        RenderSettings.reflectionIntensity=.8f;
        RenderSettings.fog=false;
        var ls=new LightingSettings(); ls.name="Museum baked indirect lighting";
        ls.bakedGI=true;ls.realtimeGI=false;
        ls.lightmapper=LightingSettings.Lightmapper.ProgressiveCPU;
        ls.lightmapResolution=16;ls.lightmapMaxSize=2048;
        ls.lightmapPadding=4;ls.indirectSampleCount=128;ls.directSampleCount=32;ls.environmentSampleCount=64;
        ls.maxBounces=3;ls.ao=true;ls.aoMaxDistance=.65f;
        AssetDatabase.CreateAsset(ls,AssetDatabase.GenerateUniqueAssetPath(F+"Settings/Museum_Lighting.asset"));
        Lightmapping.lightingSettings=ls;
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            if(r.GetComponent<TMP_Text>()!=null) continue;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject,StaticEditorFlags.BatchingStatic|StaticEditorFlags.ContributeGI|StaticEditorFlags.ReflectionProbeStatic);
            r.receiveGI=ReceiveGI.Lightmaps;
            r.scaleInLightmap=.6f;
        }
        string scenePath=AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/01_Museum_FinalRender.unity");
        EditorSceneManager.SaveScene(scene,scenePath);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject=root.gameObject;
        var hero=root.GetComponentsInChildren<Camera>(true).First(c=>c.name.StartsWith("02 Hero"));
        var sv=SceneView.lastActiveSceneView;
        if(sv!=null){sv.AlignViewToObject(hero.transform);sv.Repaint();}
        return new {scene=scenePath,objects=root.GetComponentsInChildren<Transform>(true).Length,materials=AssetDatabase.FindAssets("t:Material",new[]{F}).Length,meshes=meshes.Count,lights=root.GetComponentsInChildren<Light>().Length};
    }

    static Transform Group(string name,Transform parent=null)
    {
        var t=new GameObject(name).transform;t.SetParent(parent==null?root:parent,false);return t;
    }

    static void CreateMaterials()
    {
        var marbleTex=SurfaceTexture("Ivory_Marble",0,new Color(.78f,.76f,.68f),new Color(.37f,.39f,.36f));
        var greenTex=SurfaceTexture("Verde_Marble",0,new Color(.065f,.105f,.10f),new Color(.24f,.31f,.26f));
        var woodTex=SurfaceTexture("Walnut",1,new Color(.372f,.16275f,.0651f),new Color(.155f,.05425f,.02015f));
        var plasterTex=SurfaceTexture("Limestone",2,new Color(.69f,.63f,.50f),new Color(.63f,.57f,.45f));
        var fabricTex=SurfaceTexture("Burgundy_Wool",3,new Color(.26f,.025f,.035f),new Color(.14f,.012f,.021f));
        stone=Mat("Honed limestone",Color.white,0,.20f,plasterTex);
        ivory=Mat("Carved ivory stone",new Color(.95f,.93f,.87f),0,.32f,marbleTex);
        ivory.SetFloat("_BumpScale",.12f);
        marble=Mat("Polished Carrara",Color.white,0,.66f,marbleTex);
        darkMarble=Mat("Verde antique marble",Color.white,.08f,.67f,greenTex);
        walnut=Mat("Oiled walnut",Color.white,0,.36f,woodTex);
        bronze=Mat("Aged bronze",new Color(.22f,.14f,.065f),.82f,.45f);
        gold=Mat("Satin gold leaf",new Color(.68f,.45f,.16f),.75f,.63f);
        carpet=Mat("Oxblood wool",Color.white,0,.1f,fabricTex);
        black=Mat("Blackened iron",new Color(.025f,.032f,.034f),.65f,.32f);
        glow=Mat("Warm alabaster diffuser",new Color(1,.76f,.46f),0,.35f);
        glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(1,.56f,.20f)*2.5f);
        terracotta=Mat("Burnished earthenware",new Color(.48f,.22f,.10f),.08f,.38f);
        leaf=Mat("Laurel leaf",new Color(.13f,.28f,.095f),0,.32f);
    }

    static Material Mat(string name,Color color,float metallic,float smooth,Texture2D tex=null)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};
        m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smooth);
        if(tex!=null)m.SetTexture("_BaseMap",tex);
        var normal=tex==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(F+"Textures/"+tex.name+"_Normal.png");
        if(normal!=null){m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",.35f);m.EnableKeyword("_NORMALMAP");}
        AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(F+"Materials/"+name+".mat"));return m;
    }

    static Texture2D SurfaceTexture(string name,int type,Color a,Color b)
    {
        const int n=512;var pixels=new Color[n*n];var heights=new float[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=x/(float)n,v=y/(float)n;
            float noise=Mathf.PerlinNoise(u*12.5f+3.2f,v*12.5f+7.4f);
            float t=0;
            if(type==0)
            {
                float warp=Mathf.PerlinNoise(u*3.4f+12,v*3.4f+4)*2.9f;
                float veins=Mathf.Abs(Mathf.Sin((u*3.5f+v*2.8f+warp)*Mathf.PI));
                t=Mathf.Pow(1-veins,13)*.55f+noise*.11f;
            }
            else if(type==1)
            {
                float bend=Mathf.PerlinNoise(u*2.3f,v*7f)*6f;
                t=.23f+Mathf.Pow(Mathf.Abs(Mathf.Sin(u*190+bend)),12)*.3f+Mathf.PerlinNoise(u*120,v*3f)*.35f;
            }
            else if(type==2)t=noise*.45f+Mathf.PerlinNoise(u*150,v*150)*.12f;
            else t=((x%3==0||y%3==0)?.16f:.03f)+noise*.3f;
            pixels[y*n+x]=Color.Lerp(a,b,Mathf.Clamp01(t));heights[y*n+x]=t;
        }
        var texture=new Texture2D(n,n,TextureFormat.RGB24,true);texture.SetPixels(pixels);texture.Apply();
        string path=F+"Textures/"+name+".png";File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
        var normals=new Color[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float dx=heights[y*n+(x+1)%n]-heights[y*n+(x+n-1)%n];
            float dy=heights[((y+1)%n)*n+x]-heights[((y+n-1)%n)*n+x];
            var normal=new Vector3(-dx*1.7f,-dy*1.7f,1).normalized;
            normals[y*n+x]=new Color(normal.x*.5f+.5f,normal.y*.5f+.5f,normal.z*.5f+.5f);
        }
        var normalTex=new Texture2D(n,n,TextureFormat.RGB24,false,true);normalTex.SetPixels(normals);normalTex.Apply();
        string normalPath=F+"Textures/"+name+"_Normal.png";File.WriteAllBytes(normalPath,normalTex.EncodeToPNG());Object.DestroyImmediate(normalTex);
        AssetDatabase.ImportAsset(path);AssetDatabase.ImportAsset(normalPath);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.wrapMode=TextureWrapMode.Repeat;importer.anisoLevel=8;importer.SaveAndReimport();
        var ni=(TextureImporter)AssetImporter.GetAtPath(normalPath);ni.textureType=TextureImporterType.NormalMap;ni.wrapMode=TextureWrapMode.Repeat;ni.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void ConfigurePipeline()
    {
        var pipeline=Object.Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);
        pipeline.name="Museum Final URP";pipeline.renderScale=1;pipeline.msaaSampleCount=4;
        var p=new SerializedObject(pipeline);
        p.FindProperty("m_AdditionalLightsRenderingMode").intValue=1;
        p.FindProperty("m_AdditionalLightsPerObjectLimit").intValue=8;
        p.FindProperty("m_AdditionalLightShadowsSupported").boolValue=true;
        p.FindProperty("m_SupportsHDR").boolValue=true;
        var dataList=p.FindProperty("m_RendererDataList");
        var source=dataList.GetArrayElementAtIndex(0).objectReferenceValue as UniversalRendererData;
        var renderer=Object.Instantiate(source);renderer.name="Museum Final Renderer";
        // Own all features; never share a mutable renderer with the VR template.
        renderer.rendererFeatures.Clear();
        var rs=new SerializedObject(renderer);
        rs.FindProperty("m_RenderingMode").intValue=2;rs.ApplyModifiedPropertiesWithoutUndo();
        if(renderer.postProcessData==null)
        {
            string pp=AssetDatabase.FindAssets("t:PostProcessData").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            if(pp!=null)renderer.postProcessData=AssetDatabase.LoadAssetAtPath<PostProcessData>(pp);
        }
        AssetDatabase.CreateAsset(renderer,AssetDatabase.GenerateUniqueAssetPath(F+"Settings/Museum_Renderer.asset"));
        var ao=ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();ao.name="Museum contact shadows";
        var aos=new SerializedObject(ao);var settings=aos.FindProperty("m_Settings");
        settings.FindPropertyRelative("Intensity").floatValue=.85f;
        settings.FindPropertyRelative("Radius").floatValue=.24f;
        settings.FindPropertyRelative("Downsample").boolValue=true;
        settings.FindPropertyRelative("DirectLightingStrength").floatValue=.12f;
        aos.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.AddObjectToAsset(ao,renderer);renderer.rendererFeatures.Add(ao);ao.Create();renderer.SetDirty();
        dataList.GetArrayElementAtIndex(0).objectReferenceValue=renderer;
        p.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(pipeline,AssetDatabase.GenerateUniqueAssetPath(F+"Settings/Museum_Final_URP.asset"));
        var scope=root.gameObject.AddComponent<MuseumSceneLighting>();scope.enabled=false;scope.museumPipeline=pipeline;scope.enabled=true;
        if(!pipeline.supportsHDR||renderer.postProcessData==null)throw new Exception("Museum HDR or post-process resources are missing.");
    }

    static Mesh SaveMesh(string key,Mesh m)
    {
        m.name=key;m.RecalculateBounds();
        if(m.normals.Length==0)m.RecalculateNormals();m.RecalculateTangents();
        Unwrapping.GenerateSecondaryUVSet(m);
        AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(F+"Meshes/"+key+".asset"));meshes[key]=m;return m;
    }

    static GameObject MeshObject(string name,Mesh mesh,Material mat,Vector3 pos,Transform parent,bool collision=false)
    {
        var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.position=pos;
        g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;
        if(collision)g.AddComponent<MeshCollider>().sharedMesh=mesh;return g;
    }

    static GameObject Box(string name,Vector3 pos,Vector3 size,Material mat,Transform parent,bool collision=false,float bevel=.025f)
    {
        bevel=Mathf.Min(bevel,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.45f);
        string key="Box_"+size.x.ToString("F3")+"_"+size.y.ToString("F3")+"_"+size.z.ToString("F3")+"_"+bevel.ToString("F3");
        Mesh m;
        if(!meshes.TryGetValue(key,out m))
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            Vector3[] ns={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            foreach(var n in ns)
            {
                var u=n.y!=0?Vector3.right:(n.x!=0?Vector3.forward:Vector3.right);
                var v=Vector3.Cross(n,u);
                float hx=Vector3.Dot(new Vector3(Mathf.Abs(u.x),Mathf.Abs(u.y),Mathf.Abs(u.z)),size)*.5f;
                float hy=Vector3.Dot(new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z)),size)*.5f;
                float hz=Vector3.Dot(new Vector3(Mathf.Abs(n.x),Mathf.Abs(n.y),Mathf.Abs(n.z)),size)*.5f;
                float[] xs={-hx,-hx+bevel,hx-bevel,hx};float[] ys={-hy,-hy+bevel,hy-bevel,hy};int start=vertices.Count;
                for(int y=0;y<4;y++)for(int x=0;x<4;x++)
                {
                    Vector3 pt=u*xs[x]+v*ys[y]+n*hz;
                    Vector3 half=size*.5f-Vector3.one*bevel;
                    Vector3 c=new Vector3(Mathf.Clamp(pt.x,-half.x,half.x),Mathf.Clamp(pt.y,-half.y,half.y),Mathf.Clamp(pt.z,-half.z,half.z));
                    Vector3 norm=(pt-c).normalized;
                    vertices.Add(c+norm*bevel);normals.Add(norm);uv.Add(new Vector2(xs[x]/(hx*2)+.5f,ys[y]/(hy*2)+.5f));
                }
                for(int y=0;y<3;y++)for(int x=0;x<3;x++)
                {int a=start+y*4+x;triangles.AddRange(new[]{a,a+1,a+5,a,a+5,a+4});}
            }
            m=new Mesh();m.SetVertices(vertices);m.SetNormals(normals);m.SetUVs(0,uv);m.SetTriangles(triangles,0);SaveMesh(key,m);
        }
        var g=MeshObject(name,m,mat,pos,parent);
        if(collision)g.AddComponent<BoxCollider>().size=size;
        return g;
    }

    static GameObject Sphere(string name,Vector3 pos,Vector3 size,Material mat,Transform parent)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name=name;g.transform.SetParent(parent,false);g.transform.position=pos;g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=mat;Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }

    static Mesh Lathe(string key,Vector2[] profile,int sides=48,float fluting=0)
    {
        if(meshes.ContainsKey(key))return meshes[key];
        var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
        for(int y=0;y<profile.Length;y++)for(int x=0;x<=sides;x++)
        {
            float angle=x/(float)sides*Mathf.PI*2;float r=Mathf.Max(.0005f,profile[y].x)*(1+Mathf.Cos(angle*20)*fluting);
            v.Add(new Vector3(Mathf.Cos(angle)*r,profile[y].y,Mathf.Sin(angle)*r));uv.Add(new Vector2(x/(float)sides,profile[y].y*.5f));
            if(y<profile.Length-1&&x<sides){int a=y*(sides+1)+x;t.AddRange(new[]{a,a+sides+1,a+1,a+1,a+sides+1,a+sides+2});}
        }
        var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();return SaveMesh(key,m);
    }

    static Mesh Torus(string key,float radius,float tube,int around=48,int cross=10)
    {
        if(meshes.ContainsKey(key))return meshes[key];
        var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
        for(int y=0;y<=around;y++)for(int x=0;x<=cross;x++)
        {
            float a=y/(float)around*Mathf.PI*2,b=x/(float)cross*Mathf.PI*2;
            v.Add(new Vector3((radius+Mathf.Cos(b)*tube)*Mathf.Cos(a),Mathf.Sin(b)*tube,(radius+Mathf.Cos(b)*tube)*Mathf.Sin(a)));
            uv.Add(new Vector2(y/(float)around,x/(float)cross));
            if(y<around&&x<cross){int i=y*(cross+1)+x;t.AddRange(new[]{i,i+1,i+cross+2,i,i+cross+2,i+cross+1});}
        }
        var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();return SaveMesh(key,m);
    }

    static Mesh Extrude(string key,Vector2[] p,float depth)
    {
        if(meshes.ContainsKey(key))return meshes[key];
        var vs=new List<Vector3>();var uv=new List<Vector2>();var ts=new List<int>();
        float area=0;for(int i=0;i<p.Length;i++)area+=p[i].x*p[(i+1)%p.Length].y-p[(i+1)%p.Length].x*p[i].y;
        if(area<0)Array.Reverse(p);
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int k=vs.Count;vs.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});ts.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        // All uses here are convex quadrilaterals.
        Face(new Vector3(p[3].x,p[3].y,-depth/2),new Vector3(p[2].x,p[2].y,-depth/2),new Vector3(p[1].x,p[1].y,-depth/2),new Vector3(p[0].x,p[0].y,-depth/2));
        Face(new Vector3(p[0].x,p[0].y,depth/2),new Vector3(p[1].x,p[1].y,depth/2),new Vector3(p[2].x,p[2].y,depth/2),new Vector3(p[3].x,p[3].y,depth/2));
        for(int i=0;i<4;i++){var a=p[i];var b=p[(i+1)%4];Face(new Vector3(a.x,a.y,-depth/2),new Vector3(b.x,b.y,-depth/2),new Vector3(b.x,b.y,depth/2),new Vector3(a.x,a.y,depth/2));}
        var m=new Mesh();m.SetVertices(vs);m.SetUVs(0,uv);m.SetTriangles(ts,0);m.RecalculateNormals();return SaveMesh(key,m);
    }

    static void BuildShell()
    {
        Box("Museum foundation",new Vector3(0,-.2f,4),new Vector3(12.5f,.4f,8.5f),black,structure,true);
        Box("Corridor foundation",new Vector3(0,-.2f,-2.5f),new Vector3(3.65f,.4f,5),black,structure,true);
        Box("West limestone wall",new Vector3(-6.12f,2.65f,4),new Vector3(.24f,5.3f,8.3f),stone,structure,true);
        Box("East limestone wall [hide for cutaway]",new Vector3(6.12f,2.65f,4),new Vector3(.24f,5.3f,8.3f),stone,structure,true);
        Box("Back wall",new Vector3(0,2.65f,8.12f),new Vector3(12.5f,5.3f,.24f),stone,structure,true);
        foreach(float x in new[]{-3.94f,3.94f})Box("Entrance flanking wall",new Vector3(x,2.65f,-.13f),new Vector3(4.4f,5.3f,.26f),stone,structure,true);
        foreach(float x in new[]{-1.73f,1.73f})Box("Corridor plaster wall",new Vector3(x,2.2f,-2.5f),new Vector3(.26f,4.4f,5),stone,structure,true);
        Box("Corridor end wall",new Vector3(0,2.2f,-5.13f),new Vector3(3.7f,4.4f,.26f),walnut,structure,true);
        Box("Arched entry top lintel",new Vector3(0,4.8f,-.13f),new Vector3(3.5f,1,.26f),stone,structure,true);
        for(int i=0;i<20;i++)
        {
            float a=i*Mathf.PI/20,b=(i+1)*Mathf.PI/20;
            Vector2 innerA=new Vector2(Mathf.Cos(a)*1.6f,2.6f+Mathf.Sin(a)*1.6f),innerB=new Vector2(Mathf.Cos(b)*1.6f,2.6f+Mathf.Sin(b)*1.6f);
            Vector2 outerA=new Vector2(Mathf.Cos(a)*1.88f,2.6f+Mathf.Sin(a)*1.88f),outerB=new Vector2(Mathf.Cos(b)*1.88f,2.6f+Mathf.Sin(b)*1.88f);
            MeshObject("Carved arch voussoir "+i,Extrude("ArchStone_"+i,new[]{innerA,outerA,outerB,innerB},.48f),i%3==0?ivory:stone,new Vector3(0,0,-.13f),trim,true);
            Vector2 p0=new Vector2(outerA.x,4.48f),p1=new Vector2(outerB.x,4.48f);
            if(Mathf.Abs(outerA.x-outerB.x)>.001f)MeshObject("Arch spandrel "+i,Extrude("ArchFill_"+i,new[]{outerA,p0,p1,outerB},.27f),stone,new Vector3(0,0,-.13f),structure,true);
        }
        foreach(float x in new[]{-1.74f,1.74f})
        {
            Box("Portal jamb",new Vector3(x,1.3f,-.13f),new Vector3(.28f,2.6f,.5f),ivory,trim,true);
            Box("Portal foot",new Vector3(x,.16f,-.13f),new Vector3(.5f,.32f,.65f),marble,trim,true);
            Box("Portal capital",new Vector3(x,2.58f,-.13f),new Vector3(.5f,.2f,.6f),ivory,trim);
        }
        foreach(float x in new[]{-4.85f,4.85f})foreach(float z in new[]{.48f,7.3f})Column(new Vector3(x,0,z),4.65f);
        foreach(float x in new[]{-2.85f,2.85f})Column(new Vector3(x,0,7.75f),4.65f);
    }

    static void Column(Vector3 pos,float h)
    {
        Box("Column square plinth",pos+Vector3.up*.12f,new Vector3(.8f,.24f,.8f),darkMarble,trim,true);
        Box("Column stepped base",pos+Vector3.up*.29f,new Vector3(.66f,.1f,.66f),marble,trim);
        var profile=new[]{new Vector2(.005f,.32f),new Vector2(.33f,.32f),new Vector2(.34f,.40f),new Vector2(.29f,.47f),new Vector2(.27f,.54f),new Vector2(.27f,.72f),new Vector2(.255f,1.6f),new Vector2(.24f,2.8f),new Vector2(.225f,h-.6f),new Vector2(.26f,h-.52f),new Vector2(.32f,h-.4f),new Vector2(.34f,h-.28f),new Vector2(.005f,h-.28f)};
        MeshObject("Fluted limestone column",Lathe("FlutedColumn",profile,80,.055f),ivory,pos,trim,true);
        Box("Column capital abacus",pos+Vector3.up*(h-.2f),new Vector3(.75f,.18f,.75f),marble,trim);
        MeshObject("Bronze column collar",Torus("ColumnCollar",.279f,.027f),gold,pos+Vector3.up*.6f,trim);
        MeshObject("Bronze capital collar",Torus("CapitalCollar",.29f,.025f),gold,pos+Vector3.up*(h-.46f),trim);
    }

    static void BuildFloor()
    {
        for(int z=0;z<8;z++)for(int x=0;x<12;x++)
        {
            var g=Box("Marble slab "+x+" "+z,new Vector3(x-5.5f,.025f,z+.5f),new Vector3(.985f,.05f,.985f),(x+z)%2==0?marble:darkMarble,structure,false,.012f);
            g.transform.rotation=Quaternion.Euler(0,(x*37+z*11)%4*90,0);
        }
        for(int z=0;z<5;z++)for(int x=0;x<3;x++)Box("Vestibule marble",new Vector3(x-1,.025f,-z-.5f),new Vector3(.985f,.05f,.985f),(x+z)%2==0?marble:darkMarble,structure,false,.012f);
        foreach(float x in new[]{-5.68f,5.68f})Box("Perimeter brass floor inlay",new Vector3(x,.054f,4),new Vector3(.025f,.008f,7.5f),gold,trim);
        foreach(float z in new[]{.25f,7.75f})Box("Perimeter cross inlay",new Vector3(0,.054f,z),new Vector3(11.4f,.008f,.025f),gold,trim);
        Box("Burgundy gallery runner",new Vector3(0,.069f,3.05f),new Vector3(2.65f,.035f,5.8f),carpet,exhibits);
        foreach(float x in new[]{-1.22f,1.22f})
        {
            Box("Runner woven gold border",new Vector3(x,.09f,3.05f),new Vector3(.045f,.008f,5.55f),gold,exhibits,false,.002f);
            for(int i=0;i<30;i++)Box("Runner border stitch",new Vector3(x-Mathf.Sign(x)*.09f,.091f,.4f+i*.18f),new Vector3(.035f,.008f,.075f),bronze,exhibits,false,.002f);
        }
        for(int i=0;i<5;i++)
        {
            var g=Box("Woven diamond motif",new Vector3(0,.092f,.9f+i*1.05f),new Vector3(.24f,.006f,.24f),bronze,exhibits,false,.002f);g.transform.rotation=Quaternion.Euler(0,45,0);
        }
    }

    static void BuildWoodwork()
    {
        foreach(float x in new[]{-5.96f,5.96f})
        {
            Box("Walnut dado wall",new Vector3(x,.72f,4),new Vector3(.16f,1.35f,8),walnut,structure);
            foreach(float y in new[]{.15f,1.32f})Box("Dado moulding",new Vector3(x-Mathf.Sign(x)*.035f,y,4),new Vector3(.23f,.10f,8),bronze,trim);
            for(int i=0;i<8;i++)
            {
                float z=i+.5f;
                foreach(float zz in new[]{z-.43f,z+.43f})Box("Dado vertical stile",new Vector3(x-Mathf.Sign(x)*.1f,.73f,zz),new Vector3(.06f,.93f,.055f),gold,trim);
                foreach(float yy in new[]{.29f,1.17f})Box("Dado panel rail",new Vector3(x-Mathf.Sign(x)*.1f,yy,z),new Vector3(.06f,.04f,.87f),gold,trim);
            }
            Box("Stone cornice lower",new Vector3(x-Mathf.Sign(x)*.06f,4.8f,4),new Vector3(.35f,.18f,8.2f),ivory,trim);
            Box("Cornice bronze line",new Vector3(x-Mathf.Sign(x)*.12f,4.94f,4),new Vector3(.4f,.055f,8.2f),gold,trim);
        }
        Box("Main walnut display wall",new Vector3(0,2.68f,7.94f),new Vector3(6.25f,4.95f,.15f),walnut,structure);
        foreach(float x in new[]{-2.98f,2.98f})Box("Display wall vertical gold fillet",new Vector3(x,2.65f,7.83f),new Vector3(.045f,4.6f,.05f),gold,trim);
        foreach(float y in new[]{.35f,4.92f})Box("Display wall horizontal gold fillet",new Vector3(0,y,7.83f),new Vector3(6,.045f,.05f),gold,trim);
        Box("Back wall cornice",new Vector3(0,4.82f,7.92f),new Vector3(12.3f,.24f,.34f),ivory,trim);
        foreach(float x in new[]{-1.56f,1.56f})
        {
            Box("Corridor walnut dado",new Vector3(x,.68f,-2.5f),new Vector3(.10f,1.25f,5),walnut,structure);
            Box("Corridor dado cap",new Vector3(x,.01f+1.3f,-2.5f),new Vector3(.16f,.08f,5),gold,trim);
        }
    }

    static void BuildCeiling()
    {
        Box("Gallery ceiling slab",new Vector3(0,5.35f,4),new Vector3(12.5f,.3f,8.5f),stone,ceiling,true);
        Box("Vestibule ceiling slab",new Vector3(0,4.55f,-2.5f),new Vector3(3.7f,.3f,5.3f),stone,ceiling,true);
        foreach(float x in new[]{-6f,-2f,2f,6f})
        {
            Box("Walnut coffer longitudinal beam",new Vector3(x,5.05f,4),new Vector3(.19f,.26f,8.2f),walnut,ceiling);
            Box("Coffer gold reveal",new Vector3(x,4.9f,4),new Vector3(.22f,.035f,8.2f),gold,ceiling);
        }
        foreach(float z in new[]{0f,2.66f,5.33f,8f})
        {
            Box("Walnut coffer cross beam",new Vector3(0,5.05f,z),new Vector3(12,.26f,.19f),walnut,ceiling);
            Box("Cross beam gold reveal",new Vector3(0,4.9f,z),new Vector3(12,.035f,.22f),gold,ceiling);
        }
        foreach(float x in new[]{-4f,0f,4f})foreach(float z in new[]{1.33f,4f,6.66f})
        {
            Box("Recessed plaster coffer",new Vector3(x,5.16f,z),new Vector3(3.65f,.08f,2.3f),ivory,ceiling);
            var med=MeshObject("Coffer rosette",Lathe("CeilingRosette",new[]{new Vector2(.005f,0),new Vector2(.36f,0),new Vector2(.39f,.035f),new Vector2(.28f,.09f),new Vector2(.005f,.12f)}),gold,new Vector3(x,5.09f,z),ceiling);
            med.transform.rotation=Quaternion.Euler(180,0,0);
        }
    }

    static void Frame(string name,Vector3 center,float w,float h,Transform parent)
    {
        for(int i=0;i<4;i++)
        {
            float d=i*.055f;float line=i==0?.16f:.055f;Material mat=i%2==0?gold:bronze;
            foreach(float x in new[]{-w/2-d,w/2+d})Box(name+" upright moulding",center+new Vector3(x,0,-d),new Vector3(line,h+2*d+line,.10f),mat,parent);
            foreach(float y in new[]{-h/2-d,h/2+d})Box(name+" horizontal moulding",center+new Vector3(0,y,-d),new Vector3(w+2*d+line,line,.10f),mat,parent);
        }
        for(int i=0;i<35;i++)foreach(float y in new[]{-h/2-.085f,h/2+.085f})Sphere(name+" beaded edge",center+new Vector3(-w/2+i*w/34,y,-.13f),Vector3.one*.04f,gold,parent);
        foreach(float x in new[]{-w/2-.12f,w/2+.12f})foreach(float y in new[]{-h/2-.12f,h/2+.12f})
            Sphere(name+" corner rosette",center+new Vector3(x,y,-.19f),new Vector3(.18f,.18f,.06f),gold,parent);
    }

    static void BuildPainting()
    {
        var g=Group("Babel | original oil painting",exhibits);
        Vector3 center=new Vector3(0,2.8f,7.66f);
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(F+"Art/Babel_OilPainting.png");
        if(tex==null)throw new Exception("The Babel artwork texture is missing.");
        var art=Mat("Babel oil on canvas",new Color(.88f,.88f,.88f),0,.18f,tex);
        // A dedicated flat mesh keeps the entire artwork undistorted and right-way up.
        var m=new Mesh();m.vertices=new[]{new Vector3(-2,-1.333f,0),new Vector3(2,-1.333f,0),new Vector3(2,1.333f,0),new Vector3(-2,1.333f,0)};
        m.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};m.triangles=new[]{0,2,1,0,3,2};m.RecalculateNormals();SaveMesh("BabelCanvas",m);
        MeshObject("Oil painting canvas",m,art,center,g);
        Box("Canvas solid backing",center+new Vector3(0,0,.055f),new Vector3(4.12f,2.78f,.1f),walnut,g);
        Frame("Gilded Babel frame",center,4.18f,2.85f,g);
        Label("Gallery collection title","THE BABEL COLLECTION",new Vector3(0,4.57f,7.70f),2.35f,new Color(.83f,.65f,.32f),7,exhibits);
        Box("Title plaque backing",new Vector3(0,.91f,7.65f),new Vector3(2.7f,.57f,.065f),bronze,g);
        Label("Artwork title","THE TOWER OF BABEL",new Vector3(0,1.02f,7.60f),2.4f,new Color(.88f,.79f,.58f),2.5f,g);
        Label("Artwork caption","LANGUAGE  /  MEMORY  /  UNITY",new Vector3(0,.82f,7.60f),1.2f,new Color(.72f,.65f,.49f),2.5f,g);
        // Dark red velvet ropes reinforce the museum setting and leave lateral access.
        foreach(float x in new[]{-2.35f,0f,2.35f})
        {
            var profile=new[]{new Vector2(.001f,0),new Vector2(.16f,0),new Vector2(.17f,.04f),new Vector2(.08f,.09f),new Vector2(.045f,.17f),new Vector2(.045f,.82f),new Vector2(.09f,.84f),new Vector2(.001f,.88f)};
            MeshObject("Bronze stanchion",Lathe("Stanchion",profile),bronze,new Vector3(x,.055f,6.18f),g);
            Sphere("Stanchion finial",new Vector3(x,1.0f,6.18f),Vector3.one*.14f,gold,g);
        }
        for(int side=-1;side<=1;side+=2)for(int i=0;i<14;i++)
        {
            float x0=side*(i/14f*2.35f),x1=side*((i+1)/14f*2.35f);
            float y0=.91f-Mathf.Sin(i/14f*Mathf.PI)*.17f,y1=.91f-Mathf.Sin((i+1)/14f*Mathf.PI)*.17f;
            Rod("Burgundy velvet rope",new Vector3(x0,y0,6.18f),new Vector3(x1,y1,6.18f),.022f,carpet,g);
        }
    }

    static void Label(string name,string text,Vector3 pos,float fontSize,Color color,float width,Transform parent)
    {
        var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.position=pos;
        var t=g.AddComponent<TextMeshPro>();t.font=font;t.text=text;t.fontSize=fontSize;t.color=color;t.alignment=TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta=new Vector2(width,.55f);t.textWrappingMode=TextWrappingModes.NoWrap;t.overflowMode=TextOverflowModes.Overflow;
    }

    static void Rod(string name,Vector3 a,Vector3 b,float radius,Material mat,Transform parent)
    {
        var profile=new[]{new Vector2(.001f,0),new Vector2(radius,0),new Vector2(radius,1),new Vector2(.001f,1)};
        var mesh=Lathe("Rod_"+radius.ToString("F3"),profile,12);
        var g=MeshObject(name,mesh,mat,a,parent);g.transform.rotation=Quaternion.FromToRotation(Vector3.up,b-a);g.transform.localScale=new Vector3(1,Vector3.Distance(a,b),1);
    }

    static void Plinth(Vector3 p,string name)
    {
        Box(name+" footing",p+Vector3.up*.1f,new Vector3(1.15f,.2f,1.15f),darkMarble,exhibits,true);
        Box(name+" marble pedestal",p+Vector3.up*.63f,new Vector3(.85f,.92f,.85f),marble,exhibits,true);
        Box(name+" bronze neck",p+Vector3.up*1.11f,new Vector3(.91f,.06f,.91f),gold,exhibits);
        Box(name+" cornice",p+Vector3.up*1.19f,new Vector3(1.08f,.12f,1.08f),darkMarble,exhibits);
    }

    static void BuildCollection()
    {
        Vector3 left=new Vector3(-3.75f,.05f,3.5f),right=new Vector3(3.75f,.05f,3.5f);
        Plinth(left,"Celestial instrument");Plinth(right,"Ancient vessel");
        Vector3 orb=left+Vector3.up*1.95f;
        for(int i=0;i<4;i++)
        {
            var r=MeshObject("Armillary celestial ring",Torus("ArmillaryRing",.52f,.025f),i%2==0?gold:bronze,orb,exhibits);
            r.transform.rotation=Quaternion.Euler(25+i*37,i*34,i*22);
        }
        Sphere("Celestial core",orb,Vector3.one*.25f,gold,exhibits);
        Rod("Instrument spindle",left+Vector3.up*1.27f,left+Vector3.up*2.55f,.025f,gold,exhibits);
        Label("Instrument caption","01   /   CELESTIAL ORDER",left+new Vector3(0,.75f,-.445f),1.15f,new Color(.38f,.29f,.15f),1.1f,exhibits);
        var vessel=new[]{new Vector2(.001f,0),new Vector2(.18f,0),new Vector2(.23f,.09f),new Vector2(.20f,.15f),new Vector2(.32f,.34f),new Vector2(.38f,.57f),new Vector2(.34f,.77f),new Vector2(.18f,.96f),new Vector2(.16f,1.14f),new Vector2(.24f,1.19f),new Vector2(.24f,1.27f),new Vector2(.17f,1.27f),new Vector2(.15f,1.19f)};
        MeshObject("Ceramic amphora",Lathe("Amphora",vessel,64),terracotta,right+Vector3.up*1.26f,exhibits);
        foreach(float side in new[]{-1f,1f})
        {
            var handle=MeshObject("Amphora loop handle",Torus("VesselHandle",.19f,.039f),terracotta,right+new Vector3(side*.3f,2.18f,0),exhibits);
            handle.transform.rotation=Quaternion.Euler(90,0,0);handle.transform.localScale=new Vector3(.7f,1,1.5f);
        }
        MeshObject("Amphora engraved band",Torus("VesselBand",.357f,.012f),gold,right+Vector3.up*1.98f,exhibits);
        Label("Vessel caption","02   /   FRAGMENTS OF SPEECH",right+new Vector3(0,.75f,-.445f),1f,new Color(.38f,.29f,.15f),1.1f,exhibits);
        foreach(float x in new[]{-4.85f,4.85f})Plant(new Vector3(x,.05f,6.5f));
        // Two upholstered benches along the walls keep the center clear.
        foreach(float x in new[]{-5.05f,5.05f})
        {
            Box("Walnut bench frame",new Vector3(x,.50f,1.8f),new Vector3(.82f,.14f,1.8f),walnut,exhibits,true);
            Box("Burgundy upholstered seat",new Vector3(x,.62f,1.8f),new Vector3(.78f,.16f,1.72f),carpet,exhibits,true,.06f);
            foreach(float z in new[]{1.15f,2.45f})foreach(float dx in new[]{-.28f,.28f})Box("Bench tapered leg",new Vector3(x+dx,.25f,z),new Vector3(.08f,.5f,.08f),bronze,exhibits);
        }
        // Framed bronze relief panels on both side walls.
        foreach(float side in new[]{-1f,1f})
        {
            var panel=Group("Side relief display",exhibits);panel.position=new Vector3(side*5.88f,2.85f,4.5f);panel.rotation=Quaternion.Euler(0,side*90,0);
            var backing=Box("Relief walnut panel",Vector3.zero,new Vector3(1.65f,2.2f,.11f),walnut,panel);backing.transform.localPosition=Vector3.zero;backing.transform.localRotation=Quaternion.identity;
            for(int j=0;j<4;j++)
            {
                var bar=Box("Relief stepped glyph",Vector3.zero,new Vector3(1.12f-j*.21f,.15f,.10f),bronze,panel);bar.transform.localPosition=new Vector3(0,-.55f+j*.32f,-.1f);bar.transform.localRotation=Quaternion.identity;
            }
            foreach(float xx in new[]{-.87f,.87f})
            {
                var bar=Box("Side panel fillet",Vector3.zero,new Vector3(.045f,2.3f,.06f),gold,panel);bar.transform.localPosition=new Vector3(xx,0,-.1f);bar.transform.localRotation=Quaternion.identity;
            }
        }
    }

    static void Plant(Vector3 p)
    {
        var profile=new[]{new Vector2(.001f,0),new Vector2(.28f,0),new Vector2(.31f,.08f),new Vector2(.26f,.13f),new Vector2(.32f,.4f),new Vector2(.4f,.55f),new Vector2(.42f,.63f),new Vector2(.36f,.67f),new Vector2(.34f,.56f)};
        MeshObject("Bronze laurel planter",Lathe("Planter",profile),bronze,p,exhibits);
        var rng=new System.Random(p.x>0?28:15);
        for(int i=0;i<16;i++)
        {
            float angle=i*2.399f,len=.6f+(float)rng.NextDouble()*.9f;
            Vector3 a=p+Vector3.up*.6f,b=a+new Vector3(Mathf.Cos(angle)*.35f,len,Mathf.Sin(angle)*.35f);
            Rod("Laurel stem",a,b,.009f,leaf,exhibits);
            for(int j=1;j<=3;j++)
            {
                float t=j/3f;var c=Vector3.Lerp(a,b,t);
                var l=Sphere("Laurel lanceolate leaf",c,new Vector3(.10f,.025f,.38f),leaf,exhibits);
                l.transform.rotation=Quaternion.Euler(-25,angle*Mathf.Rad2Deg+j*65,20);
            }
        }
    }

    static Light Lamp(string name,Vector3 pos,Vector3 aim,Color color,float intensity,float range,float angle,bool shadows=true)
    {
        var l=new GameObject(name).AddComponent<Light>();l.transform.SetParent(lighting,false);l.transform.position=pos;l.transform.LookAt(aim);
        l.type=angle>0?LightType.Spot:LightType.Point;l.color=color;l.intensity=intensity;l.range=range;
        if(angle>0){l.spotAngle=angle;l.innerSpotAngle=angle*.65f;}
        l.shadows=shadows?LightShadows.Soft:LightShadows.None;l.shadowBias=.035f;l.shadowNormalBias=.2f;
        l.lightmapBakeType=LightmapBakeType.Mixed;
        return l;
    }

    static void BuildLights()
    {
        Color warm=new Color(1,.80f,.57f),neutral=new Color(1,.94f,.82f);
        foreach(float x in new[]{-1.6f,1.6f})
        {
            Box("Picture spotlight housing",new Vector3(x,4.55f,6.25f),new Vector3(.22f,.18f,.32f),black,lighting);
            Lamp("Painting museum spotlight",new Vector3(x,4.44f,6.25f),new Vector3(x*.5f,2.7f,7.65f),neutral,19f,7,78);
        }
        foreach(float x in new[]{-3.75f,3.75f})Lamp("Collection accent",new Vector3(x,4.55f,3.3f),new Vector3(x,1.6f,3.5f),warm,9f,5.5f,56);
        foreach(float z in new[]{1.5f,4.6f})
        {
            Rod("Pendant suspension",new Vector3(0,5.1f,z),new Vector3(0,4.35f,z),.018f,bronze,lighting);
            var shade=new[]{new Vector2(.001f,0),new Vector2(.37f,0),new Vector2(.40f,.10f),new Vector2(.32f,.28f),new Vector2(.12f,.35f),new Vector2(.001f,.35f)};
            MeshObject("Alabaster pendant bowl",Lathe("PendantShade",shade),glow,new Vector3(0,4.05f,z),lighting);
            MeshObject("Pendant bronze rim",Torus("PendantRim",.385f,.028f),gold,new Vector3(0,4.12f,z),lighting);
            Lamp("Pendant soft room fill",new Vector3(0,3.95f,z),Vector3.zero,new Color(1,.91f,.78f),6f,7,0,false);
        }
        foreach(float side in new[]{-1f,1f})foreach(float z in new[]{-2.7f,5.8f})
        {
            float x=z<0?side*1.45f:side*5.75f;
            Box("Sconce wall plate",new Vector3(x,2.4f,z),new Vector3(.16f,.55f,.25f),bronze,lighting);
            Sphere("Sconce alabaster globe",new Vector3(x-side*.14f,2.65f,z),new Vector3(.22f,.38f,.22f),glow,lighting);
            Lamp("Warm wall sconce",new Vector3(x-side*.25f,2.7f,z),Vector3.zero,warm,z<0?2f:3f,4,0,false);
        }
        // Invisible photographic bounce mimics broad indirect light until lightmaps finish.
        var bounce=Lamp("Soft cool ambient bounce",new Vector3(0,3.4f,2.8f),Vector3.zero,new Color(.65f,.77f,1),7f,9,0,false);
        bounce.lightmapBakeType=LightmapBakeType.Realtime;
        var broad=Lamp("Broad neutral architectural bounce",new Vector3(0,3.9f,.9f),new Vector3(0,2.3f,6),new Color(.87f,.92f,1),9f,12,140,false);
        broad.innerSpotAngle=100;broad.lightmapBakeType=LightmapBakeType.Realtime;
        var soft=new GameObject("Soft architectural bounce | cool fill").AddComponent<Light>();soft.transform.SetParent(lighting,false);
        soft.type=LightType.Directional;soft.transform.rotation=Quaternion.Euler(40,25,0);soft.intensity=.65f;soft.color=new Color(.82f,.89f,1);soft.shadows=LightShadows.None;soft.lightmapBakeType=LightmapBakeType.Realtime;
        var probe=new GameObject("Gallery baked reflection probe").AddComponent<ReflectionProbe>();probe.transform.SetParent(lighting,false);probe.transform.position=new Vector3(0,2.5f,4);
        probe.mode=ReflectionProbeMode.Baked;probe.resolution=256;probe.boxProjection=true;probe.size=new Vector3(12.2f,5.3f,8.2f);probe.clearFlags=ReflectionProbeClearFlags.SolidColor;probe.backgroundColor=new Color(.17f,.16f,.13f);probe.intensity=.8f;
    }

    static void BuildCameras()
    {
        var group=Group("06 Cameras and walkthrough");
        var player=new GameObject("Player | WASD RMB QE Shift R");player.transform.SetParent(group,false);player.transform.position=new Vector3(0,1.75f,.7f);
        var controller=player.AddComponent<CharacterController>();controller.height=.7f;controller.radius=.22f;controller.center=Vector3.zero;controller.stepOffset=.1f;controller.skinWidth=.025f;
        Camera Cam(string name,Vector3 pos,Vector3 target,bool active,float fov)
        {
            var c=new GameObject(name).AddComponent<Camera>();c.transform.SetParent(group,false);c.transform.position=pos;c.transform.LookAt(target);
            c.fieldOfView=fov;c.nearClipPlane=.08f;c.farClipPlane=80;c.allowHDR=true;c.enabled=active;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.025f,.03f,.04f);
            var data=c.gameObject.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=true;data.volumeLayerMask=1;data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            return c;
        }
        var main=Cam("Main Camera | gallery entrance",player.transform.position,new Vector3(0,1.75f,8),true,64);main.tag="MainCamera";main.transform.SetParent(player.transform,true);main.gameObject.AddComponent<AudioListener>();
        var fly=player.AddComponent<MuseumFlythrough>();fly.viewCamera=main;fly.spawnPosition=player.transform.position;fly.movementSpeed=2.3f;
        Cam("02 Hero | collection view",new Vector3(2.5f,2.2f,.45f),new Vector3(-.2f,2.45f,6.9f),false,62);
        Cam("03 Entrance | arched first sight",new Vector3(0,1.75f,-3.9f),new Vector3(0,2.0f,7.7f),false,59);
        Cam("04 Detail | oil and gold",new Vector3(2.6f,2.05f,4.25f),new Vector3(-.3f,2.65f,7.65f),false,55);
        Cam("05 Cutaway | architecture",new Vector3(16,16,-17),new Vector3(0,1.6f,2),false,38);
        var trigger=new GameObject("Future painting transition trigger [placeholder]");trigger.transform.SetParent(group,false);trigger.transform.position=new Vector3(0,1.7f,5.65f);var col=trigger.AddComponent<BoxCollider>();col.isTrigger=true;col.size=new Vector3(3.5f,2.6f,.7f);
    }

    static void BuildPostProcessing()
    {
        var vol=new GameObject("Museum Global Volume | ACES warm gallery").AddComponent<Volume>();vol.transform.SetParent(lighting,false);vol.isGlobal=true;vol.gameObject.layer=0;vol.priority=10;
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="Museum Final Color";AssetDatabase.CreateAsset(profile,AssetDatabase.GenerateUniqueAssetPath(F+"Settings/Museum_Final_Volume.asset"));
        var tone=profile.Add<Tonemapping>(true);tone.mode.value=TonemappingMode.ACES;
        var color=profile.Add<ColorAdjustments>(true);color.postExposure.value=.65f;color.contrast.value=8;color.saturation.value=-5;
        var bloom=profile.Add<Bloom>(true);bloom.threshold.value=1.25f;bloom.intensity.value=.20f;bloom.scatter.value=.55f;
        var vignette=profile.Add<Vignette>(true);vignette.intensity.value=.13f;vignette.smoothness.value=.55f;
        foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);
        vol.sharedProfile=profile;EditorUtility.SetDirty(profile);
    }
}
