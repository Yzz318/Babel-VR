// WRITES only Boss-owned objects in Assets/Scenes/Boss.unity and Assets/boss/*.png import metadata.
// unity cmd script run --file AgentScripts/InstallBossChase.cs --entry InstallBossChase.Main --timeout 120
// Edit Mode; Boss active; ALL loaded scenes clean. Idempotent; no scene reconstruction or XR rig creation.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using BabelBlockout;
using BabelBlockout.Boss;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using Object = UnityEngine.Object;

public static class InstallBossChase
{
    const string Root = "Boss Chase | room-scale", Path = "Assets/Scenes/Boss.unity";
    const float Scale = 1.8f / 2299;
    sealed class Part
    {
        public string name; public float depth; public Texture2D source; public Color32[] pixels;
        public Rect rect; public Vector2 pivot; public Sprite sprite;
        public Part(string n,float d){name=n;depth=d;}
    }
    static readonly Part[] Parts = { new Part("head",.004f),new Part("handle",.002f),new Part("L_eye",.014f),new Part("R_eye",.014f),new Part("L_pupil",.024f),new Part("R_pupil",.024f),new Part("L_eyebrow",.034f),new Part("R_eyebrow",.034f) };
    static void RequireClean()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit Mode required");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Unsaved scene preserved: "+SceneManager.GetSceneAt(i).path);
        if(SceneManager.GetActiveScene().path!=Path)throw new Exception("Boss scene required");
    }
    static void Import(Part p)
    {
        string path="Assets/boss/"+p.name+".png";
        p.source=new Texture2D(2,2,TextureFormat.RGBA32,false);p.source.LoadImage(File.ReadAllBytes(path));p.pixels=p.source.GetPixels32();
        int w=p.source.width,h=p.source.height,x0=w,y0=h,x1=0,y1=0;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(p.pixels[y*w+x].a>30){x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x);y1=Math.Max(y1,y);}
        if(x0>=x1)throw new Exception("Empty Boss part "+p.name);
        p.rect=Rect.MinMaxRect(Math.Max(0,x0-2),Math.Max(0,y0-2),Math.Min(w,x1+3),Math.Min(h,y1+3));p.pivot=p.rect.center;
        var t=(TextureImporter)AssetImporter.GetAtPath(path);
        t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Multiple;t.spritePixelsPerUnit=1/Scale;
        t.alphaIsTransparency=true;t.mipmapEnabled=true;t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;
        t.npotScale=TextureImporterNPOTScale.None;t.maxTextureSize=2048;t.textureCompression=TextureImporterCompression.CompressedHQ;t.isReadable=false;
        var android=t.GetPlatformTextureSettings("Android");android.overridden=true;android.maxTextureSize=2048;android.format=TextureImporterFormat.ASTC_6x6;android.compressionQuality=100;t.SetPlatformTextureSettings(android);
        var settings=new TextureImporterSettings();t.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.Tight;settings.spriteExtrude=1;t.SetTextureSettings(settings);
        var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(t);provider.InitSpriteEditorDataProvider();
        var id=provider.GetSpriteRects().FirstOrDefault(r=>r.name==p.name)?.spriteID??GUID.Generate();
        provider.SetSpriteRects(new[]{new SpriteRect{name=p.name,rect=p.rect,alignment=SpriteAlignment.Center,pivot=new Vector2(.5f,.5f),spriteID=id}});
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(new[]{new SpriteNameFileIdPair(p.name,id)});
        provider.Apply();t.SaveAndReimport();p.sprite=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single(s=>s.name==p.name);
    }
    static Transform Child(Transform parent,string name)
    {var t=parent.Find(name);if(!t){t=new GameObject(name).transform;t.SetParent(parent,false);}return t;}
    static Material PaperMaterial(string name,Color color)
    {var m=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name=name};m.SetColor("_BaseColor",color);m.SetFloat("_Cull",2);return m;}
    static Transform Surface(Part p,Transform parent,Material rim)
    {
        var t=Child(parent,p.name);t.localPosition=new Vector3((p.pivot.x-1225)*Scale,(p.pivot.y-91)*Scale+.04f,0);
        var v=p.sprite.vertices;var uv=p.sprite.uv;var tri=p.sprite.triangles;int n=v.Length;
        var verts=new List<Vector3>();var uvs=new List<Vector2>();var faces=new List<int>();var sides=new List<int>();
        for(int side=0;side<2;side++)for(int i=0;i<n;i++){verts.Add(new Vector3(v[i].x,v[i].y,side==0?-p.depth:p.depth));uvs.Add(uv[i]);}
        for(int i=0;i<tri.Length;i+=3)faces.AddRange(new[]{(int)tri[i],(int)tri[i+1],(int)tri[i+2],tri[i+2]+n,tri[i+1]+n,tri[i]+n});
        // Marching squares on the real alpha contour, not the convex sprite hull.
        float Alpha(Vector2 q){int x=Mathf.RoundToInt(q.x),y=Mathf.RoundToInt(q.y);return x<0||y<0||x>=p.source.width||y>=p.source.height?0:p.pixels[y*p.source.width+x].a;}
        Vector3 Local(Vector2 q,float z)=>new Vector3((q.x-p.pivot.x)*Scale,(q.y-p.pivot.y)*Scale,z);
        for(float y=p.rect.yMin-4;y<p.rect.yMax+4;y+=4)for(float x=p.rect.xMin-4;x<p.rect.xMax+4;x+=4)
        {
            var q=new[]{new Vector2(x,y),new Vector2(x+4,y),new Vector2(x+4,y+4),new Vector2(x,y+4)};var cross=new List<Vector2>();
            for(int e=0;e<4;e++){int k=(e+1)%4;float a=Alpha(q[e]),b=Alpha(q[k]);if((a>=30.6f)!=(b>=30.6f))cross.Add(Vector2.Lerp(q[e],q[k],(30.6f-a)/(b-a)));}
            for(int e=0;e+1<cross.Count;e+=2){int k=verts.Count;verts.AddRange(new[]{Local(cross[e],-p.depth),Local(cross[e+1],-p.depth),Local(cross[e+1],p.depth),Local(cross[e],p.depth)});uvs.AddRange(new[]{Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero});sides.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        }
        var mesh=new Mesh{name="Boss "+p.name+" | embedded double-sided paper",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(verts);mesh.SetUVs(0,uvs);mesh.subMeshCount=2;mesh.SetTriangles(faces,0);mesh.SetTriangles(sides,1);mesh.RecalculateNormals();mesh.RecalculateBounds();
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var material=PaperMaterial("Boss "+p.name+" | alpha cutout",Color.white);material.SetTexture("_BaseMap",p.sprite.texture);material.SetFloat("_AlphaClip",1);material.SetFloat("_Cutoff",.12f);material.EnableKeyword("_ALPHATEST_ON");material.renderQueue=2450;
        var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=new[]{material,rim};r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
        return t;
    }
    static Vector2[] SafeOffsets(string side)
    {
        var eye=Parts.Single(p=>p.name==side+"_eye");var pupil=Parts.Single(p=>p.name==side+"_pupil");var offsets=new List<Vector2>();int w=eye.source.width;
        for(int dy=-35;dy<=35;dy+=5)for(int dx=-60;dx<=60;dx+=5)
        {
            bool safe=true;
            for(int y=(int)pupil.rect.yMin;y<pupil.rect.yMax&&safe;y+=3)for(int x=(int)pupil.rect.xMin;x<pupil.rect.xMax;x+=3)
                if(pupil.pixels[y*w+x].a>30 && eye.pixels[(y+dy)*w+x+dx].a<230){safe=false;break;}
            if(safe)offsets.Add(new Vector2(dx*Scale,dy*Scale));
        }
        if(offsets.Count==0)throw new Exception("No safe pupil offset: "+side);
        return offsets.ToArray();
    }
    static LineRenderer Line(Transform root,string name,Color color,float width)
    {
        var go=Child(root,name).gameObject;var line=go.GetComponent<LineRenderer>();if(!line)line=go.AddComponent<LineRenderer>();
        line.sharedMaterial=PaperMaterial("Boss "+name,color);line.sharedMaterial.SetFloat("_Cull",0);line.useWorldSpace=true;line.widthMultiplier=width;
        line.numCornerVertices=3;line.numCapVertices=3;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return line;
    }
    public static object Main()
    {
        RequireClean();var scene=SceneManager.GetActiveScene();
        var origin=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<XROrigin>(true)).Single();
        var arrival=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PortalArrivalPoint>(true)).Single(p=>p.arrivalId=="BossEntry");
        var root=scene.GetRootGameObjects().FirstOrDefault(g=>g.name==Root)??new GameObject(Root);
        var c=root.GetComponent<BossChaseController>();if(!c)c=root.AddComponent<BossChaseController>();
        c.origin=origin;c.head=origin.Camera.transform;
        c.entry=Child(root.transform,"BossEntry | start circle");c.entry.position=new Vector3(arrival.transform.position.x,origin.transform.position.y,arrival.transform.position.z);c.entry.rotation=arrival.transform.rotation;
        c.actor=Child(root.transform,"Paper Boss");
        var old=c.actor.Find("Cutout layers");if(old)Object.DestroyImmediate(old.gameObject);
        var floating=Child(c.actor,"Cutout layers");
        foreach(var p in Parts)Import(p);
        var rim=PaperMaterial("Boss warm paper edge",new Color(.28f,.18f,.07f));rim.SetFloat("_Cull",0);
        var joints=Parts.ToDictionary(p=>p.name,p=>Surface(p,floating,rim));
        var paper=c.actor.GetComponent<BossPaperVisual>();if(!paper)paper=c.actor.gameObject.AddComponent<BossPaperVisual>();
        paper.viewer=c.head;paper.floating=floating;paper.leftPupil=joints["L_pupil"];paper.rightPupil=joints["R_pupil"];paper.leftBrow=joints["L_eyebrow"];paper.rightBrow=joints["R_eyebrow"];
        paper.surfaces=floating.GetComponentsInChildren<MeshRenderer>();paper.leftSafeOffsets=SafeOffsets("L");paper.rightSafeOffsets=SafeOffsets("R");c.paper=paper;
        c.actor.position=c.entry.position+c.entry.rotation*new Vector3(-1.225f,0,1.225f);c.actor.rotation=Quaternion.LookRotation(c.actor.position-c.entry.position);
        c.boundary=Line(root.transform,"Battle boundary",new Color(.1f,.8f,.8f),.025f);c.boundary.positionCount=4;c.boundary.loop=true;
        for(int i=0;i<4;i++)c.boundary.SetPosition(i,c.entry.position+c.entry.rotation*new Vector3((i==0||i==3?-1:1)*c.arenaSize.x/2,.018f,(i<2?-1:1)*c.arenaSize.y/2));
        c.startRing=Line(root.transform,"Start ring",new Color(1,.7f,.18f),.035f);c.startRing.positionCount=64;c.startRing.loop=true;
        for(int i=0;i<64;i++)c.startRing.SetPosition(i,c.entry.position+new Vector3(Mathf.Cos(i*Mathf.PI/32)*c.entryRadius,.022f,Mathf.Sin(i*Mathf.PI/32)*c.entryRadius));
        c.dashLine=Line(root.transform,"Locked charge warning",new Color(1,.15f,.04f),.055f);c.dashLine.positionCount=2;c.dashLine.enabled=false;
        var label=Child(root.transform,"Instructions | room-scale only");label.position=c.entry.position+c.entry.forward*1.1f+Vector3.up*.85f;label.rotation=Quaternion.LookRotation(label.position-c.head.position);
        c.prompt=label.GetComponent<TextMeshPro>();if(!c.prompt)c.prompt=label.gameObject.AddComponent<TextMeshPro>();
        c.prompt.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset");c.prompt.fontSize=.65f;c.prompt.alignment=TextAlignmentOptions.Center;c.prompt.color=new Color(1,.85f,.5f);c.prompt.rectTransform.sizeDelta=new Vector2(2.5f,.75f);
        c.prompt.text="ROOM-SCALE BOSS\nStand in the ring for 3 seconds\nDodge physically / Editor: arrow keys";
        c.audioSource=c.actor.GetComponent<AudioSource>();if(!c.audioSource)c.audioSource=c.actor.gameObject.AddComponent<AudioSource>();c.audioSource.playOnAwake=false;c.audioSource.spatialBlend=1;c.audioSource.minDistance=.5f;c.audioSource.maxDistance=8;
        c.translationControls=origin.GetComponentsInChildren<MonoBehaviour>(true).Where(b=>b is EditorSimulatorWalking || (b is LocomotionProvider && !b.GetType().Name.Contains("Turn"))).Cast<Behaviour>()
            .Concat(scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TrialDoorPortal>(true)).Cast<Behaviour>()).ToArray();
        var walk=root.GetComponent<BossEditorHeadWalking>();if(!walk)walk=root.AddComponent<BossEditorHeadWalking>();walk.battle=c;walk.trackingSpace=origin.Camera.transform.parent;
        EditorUtility.SetDirty(c);EditorUtility.SetDirty(paper);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        foreach(var p in Parts)Object.DestroyImmediate(p.source);
        return new{passed=true,scene=scene.path,parts=Parts.Length,headHeight=1.8f,arena=c.arenaSize.ToString(),controls=c.translationControls.Select(b=>b.GetType().Name).ToArray(),pupilSafePositions=new[]{paper.leftSafeOffsets.Length,paper.rightSafeOffsets.Length}};
    }
}
