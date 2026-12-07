using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.XR.CoreUtils;
using BabelBlockout;

public static class StylePaperMuseumTest
{
    const string Folder="Assets/PaperStage/MuseumVR/";
    const string ScenePath="Assets/Scenes/01_Museum_Paper_VR_Test.unity";
    static Transform root;
    static Material ivory,kraft,teal,ochre,leaf,leafLight,leafDark;
    static int meshId;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    public static object Main()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||scene.path!=ScenePath)throw new Exception("Open the test copy outside Play mode.");
        if(GameObject.Find("PAPER VR | 360 degree material study")!=null)throw new Exception("The test is already styled; refusing to rebuild it.");
        foreach(var dir in new[]{"Materials","Meshes","Settings"})Directory.CreateDirectory(Folder+dir);
        AssetDatabase.Refresh();
        var museum=scene.GetRootGameObjects().First();
        var renderers=museum.GetComponentsInChildren<MeshRenderer>(true);
        var map=new Dictionary<Material,Material>();
        foreach(var r in renderers)
        {
            if(r.GetComponentInParent<XROrigin>()!=null)continue;
            r.sharedMaterials=r.sharedMaterials.Select(source=>
            {
                if(source==null)return null;
                if(map.TryGetValue(source,out var existing))return existing;
                var copy=new Material(source){name="Paper VR "+source.name};
                string n=source.name.ToLowerInvariant();
                Color color=n.Contains("floor")?new Color(.65f,.64f,.44f):
                    n.Contains("plaster")?new Color(.90f,.84f,.70f):
                    n.Contains("tower")?new Color(.64f,.39f,.16f):
                    n.Contains("charcoal")?new Color(.25f,.29f,.25f):
                    n.Contains("exhibit")?new Color(.83f,.70f,.48f):
                    n.Contains("focal")?new Color(.63f,.30f,.13f):source.color;
                if(copy.HasProperty("_BaseColor"))copy.SetColor("_BaseColor",color);
                if(copy.HasProperty("_Smoothness"))copy.SetFloat("_Smoothness",.04f);
                if(copy.HasProperty("_Metallic"))copy.SetFloat("_Metallic",0);
                if(copy.HasProperty("_BaseMap")&&(n.Contains("floor")||n.Contains("plaster")||n.Contains("tower")||n.Contains("exhibit")))
                    copy.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PaperStage/Textures/Paper_Grain.png"));
                AssetDatabase.CreateAsset(copy,Folder+"Materials/"+copy.name+".mat");map[source]=copy;return copy;
            }).ToArray();
        }
        root=new GameObject("PAPER VR | 360 degree material study").transform;root.SetParent(museum.transform,false);
        ivory=Mat("Warm ivory",new Color(.87f,.80f,.65f));kraft=Mat("Cardboard edge",new Color(.52f,.32f,.16f));
        teal=Mat("Teal paper",new Color(.13f,.38f,.36f));ochre=Mat("Ochre paper",new Color(.72f,.47f,.21f));
        leaf=Mat("Sage leaf",new Color(.43f,.56f,.32f));leafLight=Mat("Light folded leaf",new Color(.64f,.69f,.40f));leafDark=Mat("Dark folded leaf",new Color(.27f,.40f,.27f));
        foreach(var r in renderers.Where(r=>r.name=="Secondary plinth"||r.name=="Secondary exhibit placeholder"))r.gameObject.SetActive(false);
        // Thin strips expose the sheet layering without changing architecture or floor colliders.
        foreach(float x in new[]{-5.96f,5.96f})
        {
            Box("Layered wall paper skirting",V(x,.13f,4),V(.055f,.26f,7.8f),ochre);
            Box("Dark lower paper cut edge",V(x,.025f,4),V(.07f,.035f,7.8f),kraft);
        }
        Box("Back wall paper seam",V(0,.13f,7.96f),V(11.8f,.26f,.055f),ochre);
        Tree(V(-3.45f,0,3.25f),1.0f,0);
        Tree(V(3.5f,0,4.2f),.9f,1);
        int tufts=0;
        for(int tree=0;tree<2;tree++)
        {
            var center=tree==0?V(-3.45f,0,3.25f):V(3.5f,0,4.2f);
            for(int i=0;i<9;i++)
            {
                float angle=(i*40+tree*17)*Mathf.Deg2Rad;
                Grass(center+V(Mathf.Cos(angle)*.78f,.025f,Mathf.Sin(angle)*.78f),i+tree*11);tufts++;
            }
        }
        return FinishCore(scene,museum,map.Count,tufts);
    }
    public static object Resume()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||scene.path!=ScenePath)throw new Exception("Open the test copy outside Play mode.");
        root=GameObject.Find("PAPER VR | 360 degree material study").transform;
        ivory=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Materials/Warm ivory.mat");
        return FinishCore(scene,root.parent.gameObject,8,18);
    }
    static object FinishCore(UnityEngine.SceneManagement.Scene scene,GameObject museum,int materialCount,int tufts)
    {
        // Reuse the original sampled meshes and image without touching character artwork.
        string[] names={"Character A - original tall design","Character B - original small design","Character C - original elder design"};
        var art=AssetDatabase.LoadAssetAtPath<Material>("Assets/PaperStage/Materials/10 Original character art.mat");
        for(int i=0;i<3;i++)
        {
            var mesh=AssetDatabase.FindAssets("t:Mesh",new[]{"Assets/PaperStage/Meshes"})
                .Select(g=>AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(g))).First(m=>m.name.EndsWith(names[i],StringComparison.Ordinal));
            var go=new GameObject(names[i]);go.transform.SetParent(root);go.transform.position=V(-1.65f+i*1.65f,.04f,5.3f);
            go.transform.localScale=Vector3.one*.68f;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=new[]{art,ivory};
        }
        var lighting=museum.GetComponent<MuseumSceneLighting>();
        var original=lighting.museumPipeline as UniversalRenderPipelineAsset;
        var pipeline=UnityEngine.Object.Instantiate(original);pipeline.name="Paper Museum VR URP";
        pipeline.shadowDistance=18;pipeline.shadowCascadeCount=1;pipeline.msaaSampleCount=2;pipeline.supportsHDR=false;
        pipeline.mainLightShadowmapResolution=2048;pipeline.additionalLightsShadowmapResolution=1024;
        AssetDatabase.CreateAsset(pipeline,Folder+"Settings/Paper_Museum_VR_URP.asset");
        var pipelineSO=new SerializedObject(pipeline);var rendererList=pipelineSO.FindProperty("m_RendererDataList");
        for(int i=0;i<rendererList.arraySize;i++)
        {
            var source=rendererList.GetArrayElementAtIndex(i).objectReferenceValue;if(source==null)continue;
            var clone=UnityEngine.Object.Instantiate(source);clone.name="Paper Museum VR Forward Renderer";
            AssetDatabase.CreateAsset(clone,Folder+"Settings/Paper_Museum_VR_Renderer_"+i+".asset");
            var so=new SerializedObject(clone);
            foreach(string prop in new[]{"m_RenderingMode","m_DepthPrimingMode"}){var p=so.FindProperty(prop);if(p!=null)p.intValue=0;}
            foreach(string prop in new[]{"m_RendererFeatures","m_RendererFeatureMap"}){var p=so.FindProperty(prop);if(p!=null)p.ClearArray();}
            so.ApplyModifiedPropertiesWithoutUndo();rendererList.GetArrayElementAtIndex(i).objectReferenceValue=clone;
        }
        pipelineSO.ApplyModifiedPropertiesWithoutUndo();
        // Reuse the same scene-local override mechanism as the original museum.
        lighting.enabled=false;lighting.museumPipeline=pipeline;lighting.enabled=true;
        foreach(var light in museum.GetComponentsInChildren<Light>())
        {
            light.color=new Color(1,.94f,.83f);
            if(light.type==LightType.Spot)light.intensity=Mathf.Min(light.intensity,10);
            if(light.type==LightType.Point)light.intensity=Mathf.Max(light.intensity,1.2f);
            light.shadows=LightShadows.None;
        }
        // Directional key illuminates the enclosed study without more point-light shadow maps.
        var key=new GameObject("Paper VR soft key").AddComponent<Light>();key.transform.SetParent(root);
        key.type=LightType.Directional;key.transform.rotation=Quaternion.Euler(48,-35,0);
        key.intensity=.9f;key.color=new Color(1,.96f,.88f);key.shadows=LightShadows.Soft;
        key.shadowStrength=.65f;key.shadowBias=.025f;key.shadowNormalBias=.1f;
        // The ceiling remains visible and collidable but lets the study's art-directed key through.
        foreach(var r in museum.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name.Contains("ceiling")))r.shadowCastingMode=ShadowCastingMode.Off;
        RenderSettings.sun=key;RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.62f,.68f,.68f);RenderSettings.ambientEquatorColor=new Color(.48f,.49f,.41f);RenderSettings.ambientGroundColor=new Color(.30f,.26f,.20f);
        foreach(var camera in museum.GetComponentsInChildren<Camera>(true))
        {camera.allowHDR=false;camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;}
        Preview("Paper VR Preview - gallery",V(0,1.65f,.5f),V(0,1.45f,4.3f));
        Preview("Paper VR Preview - tree front",V(-1.1f,1.65f,1.05f),V(-3.45f,1.25f,3.25f));
        Preview("Paper VR Preview - tree back",V(-4.75f,1.65f,5.65f),V(-3.45f,1.25f,3.25f));
        Preview("Paper VR Preview - tree side",V(-.95f,1.65f,4.25f),V(-3.45f,1.25f,3.25f));
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject=root.gameObject;
        if(SceneView.lastActiveSceneView!=null){SceneView.lastActiveSceneView.pivot=V(0,1.4f,3.8f);SceneView.lastActiveSceneView.size=8;SceneView.lastActiveSceneView.Repaint();}
        return new{scene=scene.path,clonedMaterials=materialCount,solidTrees=2,closedGrassTufts=tufts,xr=museum.GetComponentInChildren<XROrigin>(true).name};
    }
    static Material Mat(string name,Color color)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};m.SetColor("_BaseColor",color);
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PaperStage/Textures/Paper_Grain.png"));
        m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",.025f);
        AssetDatabase.CreateAsset(m,Folder+"Materials/"+name+".mat");return m;
    }
    static GameObject Box(string name,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(root);
        go.transform.position=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go;
    }
    static void Tree(Vector3 p,float scale,int id)
    {
        var group=new GameObject("360 solid folded tree "+id).transform;group.SetParent(root);group.position=p;
        group.localScale=Vector3.one*scale;
        var trunk=GameObject.CreatePrimitive(PrimitiveType.Cylinder);trunk.name="Solid trunk with collision";trunk.transform.SetParent(group,false);
        trunk.transform.localPosition=V(0,.85f,0);trunk.transform.localScale=V(.32f,.85f,.32f);trunk.GetComponent<Renderer>().sharedMaterial=ochre;
        Crown(group,V(0,2.1f,0),V(.90f,1.02f,.86f),id*3);
        Crown(group,V(-.52f,1.85f,.02f),V(.66f,.67f,.70f),id*3+1);
        Crown(group,V(.52f,1.98f,.12f),V(.65f,.78f,.68f),id*3+2);
        // Roots are visible folded wedges that meet the solid trunk on every side.
        for(int i=0;i<5;i++)
        {
            var strip=Box("Folded paper root",p+Quaternion.Euler(0,i*72,0)*V(0,.06f,.21f)*scale,V(.13f,.12f,.58f)*scale,kraft);
            strip.transform.eulerAngles=V(0,i*72,0);
        }
    }
    static void Crown(Transform parent,Vector3 center,Vector3 radius,int seed)
    {
        const int count=7;var rings=new List<Vector3>();
        float[] levels={-1,-.63f,.12f,.68f,1};float[] widths={.10f,.72f,1,.73f,.07f};
        for(int ring=0;ring<levels.Length;ring++)for(int i=0;i<count;i++)
        {
            float a=(i*360f/count+(ring%2)*12+seed*19)*Mathf.Deg2Rad;
            rings.Add(center+Vector3.Scale(V(Mathf.Cos(a)*widths[ring],levels[ring],Mathf.Sin(a)*widths[ring]),radius));
        }
        var verts=new List<Vector3>();var tris=new List<int>();
        for(int ring=0;ring<4;ring++)for(int i=0;i<count;i++)
        {
            int a=ring*count+i,b=ring*count+(i+1)%count,c=(ring+1)*count+(i+1)%count,d=(ring+1)*count+i;
            Quad(verts,tris,rings[a],rings[d],rings[c],rings[b]);
        }
        for(int i=1;i<count-1;i++){Tri(verts,tris,rings[0],rings[i],rings[i+1]);Tri(verts,tris,rings[4*count],rings[4*count+i+1],rings[4*count+i]);}
        var go=SaveMesh("Closed faceted paper crown "+seed,verts,tris,new[]{leaf,leafLight,leafDark},true);
        go.transform.SetParent(parent,false);
    }
    static void Grass(Vector3 p,int seed)
    {
        var verts=new List<Vector3>();var tris=new List<int>();
        var random=new System.Random(seed+17);
        for(int blade=0;blade<7;blade++)
        {
            float height=.20f+(float)random.NextDouble()*.34f;
            float w=.035f+(float)random.NextDouble()*.028f;
            var rotation=Quaternion.Euler(0,blade*137+seed*11,0);
            var origin=rotation*V(0,0,.05f);
            // A closed bent leaf, triangular in cross section, with real front/back thickness.
            var a=origin+rotation*V(-w,0,0);var b=origin+rotation*V(w,0,0);var c=origin+rotation*V(0,0,-.025f);
            var d=origin+rotation*V(-w*.6f,height*.58f,.065f);var e=origin+rotation*V(w*.6f,height*.58f,.065f);var f=origin+rotation*V(0,height*.58f,.03f);
            var tip=origin+rotation*V(0,height,.16f);
            Tri(verts,tris,a,c,b);Quad(verts,tris,a,b,e,d);Quad(verts,tris,b,c,f,e);Quad(verts,tris,c,a,d,f);
            Tri(verts,tris,d,e,tip);Tri(verts,tris,e,f,tip);Tri(verts,tris,f,d,tip);
        }
        var go=SaveMesh("360 closed folded grass "+seed,verts,tris,new[]{leafDark,leaf,leafLight},true);go.transform.position=p;
    }
    static void Quad(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d){Tri(v,t,a,b,c);Tri(v,t,a,c,d);}
    static void Tri(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c){int n=v.Count;v.AddRange(new[]{a,b,c});t.AddRange(new[]{n,n+1,n+2});}
    static GameObject SaveMesh(string name,List<Vector3> vertices,List<int> triangles,Material[] materials,bool facets)
    {
        var mesh=new Mesh{name=name};mesh.SetVertices(vertices);
        mesh.SetUVs(0,vertices.Select(v=>new Vector2(v.x+v.z*.7f,v.y)).ToList());mesh.subMeshCount=materials.Length;
        for(int m=0;m<materials.Length;m++)
        {
            var sub=new List<int>();for(int i=0;i<triangles.Count;i+=3)if((i/6)%materials.Length==m)sub.AddRange(new[]{triangles[i],triangles[i+1],triangles[i+2]});
            mesh.SetTriangles(sub,m);
        }
        mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"Meshes/"+(++meshId).ToString("D3")+" "+name+".asset");
        var go=new GameObject(name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials=materials;return go;
    }
    static void Preview(string name,Vector3 position,Vector3 target)
    {
        var camera=new GameObject(name).AddComponent<Camera>();camera.transform.SetParent(root);camera.transform.position=position;camera.transform.LookAt(target);
        camera.enabled=false;camera.fieldOfView=66;camera.nearClipPlane=.05f;camera.farClipPlane=50;camera.stereoTargetEye=StereoTargetEyeMask.None;
        camera.allowHDR=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.75f,.78f,.70f);
    }
}
