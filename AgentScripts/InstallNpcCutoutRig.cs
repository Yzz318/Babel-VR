// WRITES Assets/Scenes/02_Village_Blockout.unity and selected old/short/tall source texture .meta files.
// CLI: unity cmd script run --file AgentScripts/InstallNpcCutoutRig.cs --entry InstallNpcCutoutRig.Main
// Requires Edit Mode, the village active and ALL loaded scenes clean. Idempotent; preserves legacy visual.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using BabelBlockout.Narrative;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class InstallNpcCutoutRig
{
    const string ScenePath="Assets/Scenes/02_Village_Blockout.unity", RigName="Cutout paper guide rig";
    static string Folder="Assets/NPCS (seperated)/old/";
    static Vector2 canvasOrigin=new Vector2(1200,3123);
    static float canvasWidth=1819,canvasHeight=2884;
    // Coordinates below are ORIGINAL canvas pixels, top-left origin. 24px overlap covers bending seams.
    sealed class Part
    {
        public string file, name; public Vector2 pivot; public Rect? window; public Sprite sprite; public List<Vector2> rim;
        public Part(string f,string n,float x,float y,Rect? w=null){file=f;name=n;pivot=new Vector2(x,y);window=w;}
    }
    static Rect Window(float x0,float y0,float x1,float y1)=>Rect.MinMaxRect(x0,y0,x1,y1);
    static readonly Part[] OldParts={
        new Part("body","Body",1200,2040),new Part("head","Head",1200,1730),new Part("mouth","Mouth",1230,1380),
        new Part("L_wing","Left wing",1450,1870),new Part("R_wing","Right wing",970,1850),
        new Part("L_leg","Left leg",1510,2390),new Part("R_leg","Right leg",1055,2380),
        new Part("L_upperhand","Left upper arm",1640,1690,Window(0,0,1794,3508)),
        new Part("L_upperhand","Left hand",1890,1850,Window(1878,0,2480,3508)),
        // These are translated copies, NOT extra arms: map the lower sources back to their upper canvas pose.
        new Part("R_lowerhand(1)","Left forearm",1782,2133,Window(1770,0,1902,3508)),
        new Part("R_upperhand","Right upper arm",805,1765,Window(558,0,2480,3508)),
        new Part("R_lowerhand","Right forearm",570,2171,Window(456,0,582,3508)),
        new Part("R_hand","Right hand",468,1950,Window(0,0,480,3508))
    };
    static Part[] Parts=OldParts;
    static Vector2 RightElbow=new Vector2(570,1855),LeftElbow=new Vector2(1782,1770);
    public static object Additional(string kind,string actorName,float height)
    {
        RequireClean();Folder="Assets/NPCS (seperated)/"+kind+"/1/";
        var actor=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<NpcGuideController>(true)).Single(a=>a.name==actorName);
        if(kind=="short"){
            canvasOrigin=new Vector2(1240,2870);canvasWidth=1684;canvasHeight=1990;
            RightElbow=new Vector2(735,1485);LeftElbow=new Vector2(1820,1485);
            Parts=new[]{
                new Part("body","Body",1240,1850),new Part("eyes","Head",1240,1390,Window(0,0,2480,1020)),
                new Part("eyes","Eyes",1220,1260,Window(0,1008,2480,3508)),new Part("mouth","Mouth",1180,1505),
                new Part("L_wing","Left wing",1550,1630),new Part("R_wing","Right wing",920,1630),
                new Part("L_leg","Left leg",1510,2110),new Part("R_leg","Right leg",1010,2140),
                new Part("L_upperhand","Left upper arm",1545,1660,Window(0,1473,2480,3508)),
                new Part("L_upperhand","Left hand",1920,1310,Window(0,0,2480,1322)),
                new Part("L_upperhand","Left forearm",1820,1485,Window(0,1298,2480,1497)),
                new Part("R_upperhand","Right upper arm",985,1660,Window(0,1473,2480,3508)),
                new Part("R_upperhand","Right forearm",735,1485,Window(0,1298,2480,1497)),
                new Part("R_upperhand","Right hand",620,1310,Window(0,0,2480,1322))
            };
        }else if(kind=="tall"){
            canvasOrigin=new Vector2(1240,3335);canvasWidth=1798;canvasHeight=3195;
            RightElbow=new Vector2(775,1765);LeftElbow=new Vector2(1900,1640);
            Parts=new[]{
                new Part("body","Body",1330,1990),new Part("eyes","Head",1280,1040,Window(0,0,2480,500)),
                new Part("eyes","Eyes",1250,780,Window(0,488,2480,3508)),new Part("mouth","Mouth",1380,970),
                new Part("L_wing","Left wing",1580,1570),new Part("R_wing","Right wing",980,1580),
                new Part("L_leg","Left leg",1530,2350),new Part("R_leg","Right leg",1130,2370),
                // The two L_upperhand files are opposite canvas sides, not interchangeable duplicates.
                new Part("L_upperhand(1)","Left upper arm",1660,1520,Window(0,0,1912,3508)),
                new Part("L_upperhand(1)","Left forearm",1900,1640,Window(1888,0,2022,3508)),
                new Part("L_upperhand(1)","Left hand",2010,1740,Window(1998,0,2480,3508)),
                new Part("L_upperhand","Right upper arm",1080,1510,Window(0,0,2480,1777)),
                new Part("L_upperhand","Right forearm",775,1765,Window(0,1753,2480,2072)),
                new Part("L_upperhand","Right hand",655,2060,Window(0,2048,2480,3508))
            };
            float factor=6887f/2480;canvasOrigin*=factor;canvasWidth*=factor;canvasHeight*=factor;RightElbow*=factor;LeftElbow*=factor;
            foreach(var part in Parts){part.pivot*=factor;if(part.window.HasValue){var w=part.window.Value;part.window=new Rect(w.position*factor,w.size*factor);}}
        }else throw new Exception("Expected short or tall");
        Import();
        var result=Install(actor,new Bounds(new Vector3(0,height*.5f,0),new Vector3(height*canvasWidth/canvasHeight,height,.02f)),null);
        return result;
    }
    static void RequireClean()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit Mode required");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Unsaved scene changes preserved");
        if(SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Open 02 village first");
    }
    static Rect AlphaRect(Color32[] pixels,int width,int height,Rect? window)
    {
        int xmin=width,ymin=height,xmax=-1,ymax=-1;
        for(int y=0;y<height;y++)for(int x=0;x<width;x++){
            if(window.HasValue&&!window.Value.Contains(new Vector2(x,height-1-y)))continue;
            if(pixels[y*width+x].a<=12)continue;
            xmin=Math.Min(xmin,x);ymin=Math.Min(ymin,y);xmax=Math.Max(xmax,x);ymax=Math.Max(ymax,y);
        }
        if(xmax<xmin)throw new Exception("Empty alpha slice");
        // Include faint edge pixels and a two-pixel gutter without crossing the deliberate slice cut.
        int x0=Math.Max(0,xmin-2),y0=Math.Max(0,ymin-2),x1=Math.Min(width,xmax+3),y1=Math.Min(height,ymax+3);
        if(window.HasValue){var w=window.Value;x0=Math.Max(x0,(int)w.xMin);x1=Math.Min(x1,(int)w.xMax);y0=Math.Max(y0,height-(int)w.yMax);y1=Math.Min(y1,height-(int)w.yMin);}
        return Rect.MinMaxRect(x0,y0,x1,y1);
    }
    // Marching-squares edge at the same alpha threshold as the material. Sprite tight meshes
    // can span transparent concavities, so their outer hull is NOT suitable for an opaque paper rim.
    static List<Vector2> AlphaRim(Part part,Color32[] pixels,int width,int height,Rect rect)
    {
        int step=Math.Max(4,width/620);const float threshold=30.6f;var rim=new List<Vector2>();
        float Alpha(Vector2 p){int x=Mathf.RoundToInt(p.x),y=Mathf.RoundToInt(p.y);if(x<0||y<0||x>=width||y>=height)return 0;if(part.window.HasValue&&!part.window.Value.Contains(new Vector2(x,height-1-y)))return 0;return pixels[y*width+x].a;}
        Vector2 Local(Vector2 p)=>new Vector2((p.x-part.pivot.x)/1000,(p.y-(height-part.pivot.y))/1000);
        for(float y=rect.yMin-step;y<rect.yMax+step;y+=step)for(float x=rect.xMin-step;x<rect.xMax+step;x+=step){
            var corners=new[]{new Vector2(x,y),new Vector2(x+step,y),new Vector2(x+step,y+step),new Vector2(x,y+step)};
            var values=corners.Select(Alpha).ToArray();var crossings=new List<Vector2>(4);
            for(int e=0;e<4;e++){int next=(e+1)%4;if((values[e]>=threshold)==(values[next]>=threshold))continue;crossings.Add(Vector2.Lerp(corners[e],corners[next],(threshold-values[e])/(values[next]-values[e])));}
            for(int i=0;i+1<crossings.Count;i+=2){rim.Add(Local(crossings[i]));rim.Add(Local(crossings[i+1]));}
        }
        return rim;
    }
    static void Import()
    {
        var factories=new SpriteDataProviderFactories();factories.Init();
        foreach(var group in Parts.GroupBy(p=>p.file)){
            string path=Folder+group.Key+".png";
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);source.LoadImage(File.ReadAllBytes(path));
            var pixels=source.GetPixels32();int w=source.width,h=source.height;
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit=1000;importer.alphaIsTransparency=true;importer.mipmapEnabled=true;
            importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.npotScale=TextureImporterNPOTScale.None;
            importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.isReadable=false;
            var android=importer.GetPlatformTextureSettings("Android");android.overridden=true;android.maxTextureSize=2048;android.format=TextureImporterFormat.ASTC_6x6;android.compressionQuality=100;importer.SetPlatformTextureSettings(android);
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.Tight;settings.spriteExtrude=1;importer.SetTextureSettings(settings);
            var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
            var old=provider.GetSpriteRects();var rects=new List<SpriteRect>();
            // Preserve one full alpha-cropped sprite as well as the articulated slices for each source.
            foreach(var p in new[]{new Part(group.Key,group.Key+" full",group.First().pivot.x,group.First().pivot.y)}.Concat(group)){
                Rect rect=AlphaRect(pixels,w,h,p.window);if(p.window.HasValue||group.Any(g=>ReferenceEquals(g,p)))p.rim=AlphaRim(p,pixels,w,h,rect);Vector2 bottomPivot=new Vector2(p.pivot.x,h-p.pivot.y);
                var id=old.FirstOrDefault(o=>o.name==p.name)?.spriteID??GUID.Generate();
                rects.Add(new SpriteRect{name=p.name,rect=rect,alignment=SpriteAlignment.Custom,pivot=new Vector2((bottomPivot.x-rect.x)/rect.width,(bottomPivot.y-rect.y)/rect.height),spriteID=id});
            }
            provider.SetSpriteRects(rects.ToArray());
            var names=provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names.SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
            provider.Apply();importer.SaveAndReimport();Object.DestroyImmediate(source);
            foreach(var p in group)p.sprite=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single(s=>s.name==p.name);
        }
    }
    static Vector3 Canvas(Vector2 p)=>new Vector3((p.x-canvasOrigin.x)/1000,(canvasOrigin.y-p.y)/1000,0);
    static Transform Pivot(string name,Transform parent,Vector2 canvas)
    {
        var t=new GameObject(name).transform;t.SetParent(parent,false);// Positions are measured in the shared source canvas, then converted to the chosen parent.
        var rig=parent;while(rig.name!=RigName)rig=rig.parent;
        t.position=rig.TransformPoint(Canvas(canvas));t.localRotation=Quaternion.identity;return t;
    }
    // Extrude imported tight sprite geometry. Each outward face uses backface culling; symmetric depth preserves front/rear ordering.
    // Meshes/materials are embedded in the village scene; no generated assets or extra GUIDs.
    static void Surface(Part p,Transform pivot,float depth,Dictionary<string,Material> materials)
    {
        var go=new GameObject(p.name+" | double-sided cutout");go.transform.SetParent(pivot,false);
        var v=p.sprite.vertices;var uv=p.sprite.uv;var tri=p.sprite.triangles;int n=v.Length;
        var verts=new List<Vector3>();var uvs=new List<Vector2>();var indices=new List<int>();var sides=new List<int>();
        for(int side=0;side<2;side++)for(int i=0;i<n;i++){verts.Add(new Vector3(v[i].x,v[i].y,side==0?-depth:depth));uvs.Add(uv[i]);}
        for(int i=0;i<tri.Length;i+=3){indices.AddRange(new[]{(int)tri[i],(int)tri[i+1],(int)tri[i+2],tri[i+2]+n,tri[i+1]+n,tri[i]+n});}
        for(int i=0;i<p.rim.Count;i+=2){
            var a=p.rim[i];var b=p.rim[i+1];int k=verts.Count;
            verts.Add(new Vector3(a.x,a.y,-depth));verts.Add(new Vector3(b.x,b.y,-depth));verts.Add(new Vector3(b.x,b.y,depth));verts.Add(new Vector3(a.x,a.y,depth));
            uvs.AddRange(new[]{Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero});sides.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        var mesh=new Mesh{name="Cutout "+p.name+" | embedded paper thickness"};mesh.SetVertices(verts);mesh.SetUVs(0,uvs);mesh.subMeshCount=2;mesh.SetTriangles(indices,0);mesh.SetTriangles(sides,1);mesh.RecalculateNormals();mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        if(!materials.TryGetValue(p.file,out var material)){
            material=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="Cutout "+p.file+" | embedded alpha paper"};
            material.SetTexture("_BaseMap",p.sprite.texture);material.SetColor("_BaseColor",Color.white);material.SetFloat("_Cull",2);material.SetFloat("_AlphaClip",1);material.SetFloat("_Cutoff",.12f);material.EnableKeyword("_ALPHATEST_ON");material.renderQueue=2450;
            materials.Add(p.file,material);
        }
        if(!materials.TryGetValue("Paper edge",out var edge)){
            edge=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="Cutout paper edge | embedded solid rim"};edge.SetColor("_BaseColor",new Color(.23f,.19f,.10f));edge.SetFloat("_Cull",0);materials.Add("Paper edge",edge);
        }
        var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=new[]{material,edge};renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
    public static object Main()
    {
        RequireClean();Folder="Assets/NPCS (seperated)/old/";Parts=OldParts;
        canvasOrigin=new Vector2(1200,3123);canvasWidth=1819;canvasHeight=2884;RightElbow=new Vector2(570,1855);LeftElbow=new Vector2(1782,1770);
        var scene=SceneManager.GetActiveScene();
        var actor=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<NpcGuideController>(true)).Single(a=>a.name=="Paper guide | single narrative actor");
        var legacy=actor.transform.Find("Original paper guide visual");if(legacy==null)throw new Exception("Legacy fallback missing");
        var legacyMesh=legacy.GetComponent<MeshFilter>().sharedMesh;
        var corners=new[]{legacyMesh.bounds.min,legacyMesh.bounds.max}.Select(v=>actor.transform.InverseTransformPoint(legacy.TransformPoint(v))).ToArray();
        var bounds=new Bounds((corners[0]+corners[1])*.5f,corners[1]-corners[0]);
        Import();return Install(actor,bounds,legacy);
    }
    static object Install(NpcGuideController actor,Bounds bounds,Transform legacy)
    {
        var scene=actor.gameObject.scene;var previous=actor.transform.Find(RigName);
        // Keep the scripted crystal and its serialized reference when rebuilding the arm hierarchy.
        var gift=actor.GetComponent<ScriptDialogueActor>()?.giftVisual;
        if(gift!=null)gift.transform.SetParent(actor.transform,false);
        if(previous!=null)Object.DestroyImmediate(previous.gameObject);
        var rig=new GameObject(RigName).transform;rig.SetParent(actor.transform,false);rig.localPosition=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        // Same authored height, width and foot baseline as the original mesh, independent of its texture margins.
        rig.localScale=new Vector3(bounds.size.x/(canvasWidth/1000),bounds.size.y/(canvasHeight/1000),1);
        var body=Pivot("Body breathing pivot",rig,Parts.Single(p=>p.name=="Body").pivot);
        var joints=new Dictionary<string,Transform>{{"Body",body}};
        foreach(var name in new[]{"Left leg","Right leg"})joints[name]=Pivot(name+" hip pivot",rig,Parts.Single(p=>p.name==name).pivot);
        foreach(var name in new[]{"Head","Left wing","Right wing","Left upper arm","Right upper arm"})joints[name]=Pivot(name+" pivot",body,Parts.Single(p=>p.name==name).pivot);
        if(Parts.Any(p=>p.name=="Eyes"))joints["Eyes"]=Pivot("Eyes blink pivot",joints["Head"],Parts.Single(p=>p.name=="Eyes").pivot);
        joints["Mouth"]=Pivot("Mouth pivot",joints["Head"],Parts.Single(p=>p.name=="Mouth").pivot);
        joints["Right forearm"]=Pivot("Right elbow pivot",joints["Right upper arm"],RightElbow);
        joints["Right hand"]=Pivot("Right wrist pivot",joints["Right forearm"],Parts.Single(p=>p.name=="Right hand").pivot);
        joints["Left forearm"]=Pivot("Left elbow pivot",joints["Left upper arm"],LeftElbow);
        joints["Left hand"]=Pivot("Left wrist pivot",joints["Left forearm"],Parts.Single(p=>p.name=="Left hand").pivot);
        var materials=new Dictionary<string,Material>();
        foreach(var p in Parts){
            // Entire arm chains are moved toward local -Z after binding, with thin overlapping paper joints.
            float depth=p.name.Contains("wing")?.002f:p.name.Contains("leg")?.004f:
                p.name=="Body"?.006f:p.name=="Head"?.012f:p.name=="Eyes"?.013f:p.name=="Mouth"?.015f:.003f;
            Surface(p,joints[p.name],depth,materials);
        }
        if(legacy!=null)legacy.gameObject.SetActive(false);actor.visual=rig;actor.leftArm=joints["Left upper arm"];actor.rightArm=joints["Right upper arm"];
        actor.eyes=joints.ContainsKey("Eyes")?joints["Eyes"]:null;
        if(gift!=null)gift.transform.SetParent(joints["Right hand"],false);
        actor.body=body;actor.head=joints["Head"];actor.mouth=joints["Mouth"];actor.leftWing=joints["Left wing"];actor.rightWing=joints["Right wing"];
        actor.leftLeg=joints["Left leg"];actor.rightLeg=joints["Right leg"];actor.leftForearm=joints["Left forearm"];actor.rightForearm=joints["Right forearm"];actor.leftHand=joints["Left hand"];actor.rightHand=joints["Right hand"];
        // Bake the same absolute front/back distances used by the runtime migration.
        actor.ApplyCutoutArmDepths();
        EditorUtility.SetDirty(actor);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        return new{passed=true,scene=scene.path,parts=Parts.Length,legacyPreserved=legacy!=null&&!legacy.gameObject.activeSelf,height=bounds.size.y,width=bounds.size.x,android="2048 ASTC 6x6; mipmaps",depth="Whole arms 6/7 cm toward player (local -Z), ordinary depth test"};
    }
}
