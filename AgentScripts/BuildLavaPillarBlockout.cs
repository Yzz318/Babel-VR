using System;
using System.IO;
using System.Linq;
using BabelBlockout;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Scene construction only. Does not modify the village, portals or gameplay settings.
public static class BuildLavaPillarBlockout
{
    const string ScenePath = "Assets/Scenes/03_LavaPillar_Blockout.unity";
    const string Folder = "Assets/BabelBlockout/LavaPillarBlockout/";
    const string Output = "Design/Babel_Blockout/LavaTrial/";
    static Material[] stones;
    static Material dark, trim, lava, glow, flame;
    static Transform architecture, route, dressing, lights;
    static Mesh flameMesh;

    public static object Build()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            throw new Exception("Requires idle Edit Mode.");
        if (File.Exists(ScenePath)) throw new Exception("Scene already exists; refusing to overwrite it.");
        var source = SceneManager.GetActiveScene();
        if (source.path != "Assets/Scenes/02_Village_Blockout.unity")
            throw new Exception("Open the village as the XR source first.");
        Directory.CreateDirectory(Output);
        if (source.isDirty)
        {
            var backup = AssetDatabase.GenerateUniqueAssetPath(Output + "02_Village_UnsavedSnapshot.unity");
            if (!EditorSceneManager.SaveScene(source, backup, true)) throw new Exception("Snapshot failed.");
        }
        var sourceXR = source.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<XROrigin>(true)).Single();
        var sourcePlayers = sourceXR.transform.parent;
        Directory.CreateDirectory(Folder + "Materials");
        Directory.CreateDirectory(Folder + "Meshes");
        AssetDatabase.Refresh();
        stones = new[] {
            Lit("Sandstone warm", new Color(.32f,.265f,.17f)),
            Lit("Sandstone pale", new Color(.40f,.34f,.23f)),
            Lit("Sandstone aged", new Color(.255f,.27f,.18f)),
            Lit("Sandstone dark", new Color(.245f,.20f,.135f))
        };
        dark = Lit("Obsidian bands", new Color(.065f,.055f,.045f));
        trim = Lit("Antique bronze", new Color(.38f,.235f,.07f), .45f);
        lava = Custom("Lava surface", "BabelBlockout/Blockout Lava");
        glow = Lit("Amber route inlay", new Color(.65f,.32f,.06f));
        glow.EnableKeyword("_EMISSION"); glow.SetColor("_EmissionColor", new Color(1.6f,.6f,.08f));
        flame = Custom("Torch flame", "Babel/Stair Torch Flame");
        flameMesh = FlameMesh();
        AssetDatabase.CreateAsset(flameMesh, Folder + "Meshes/BlockoutFlame.asset");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var root = new GameObject("03 LAVA TEMPLE | PILLAR JUMP BLOCKOUT").transform;
        architecture = Group("01 Stone chamber", root);
        route = Group("02 Jump route | nine separate square pillars", root);
        dressing = Group("03 Torch brackets and ruins", root);
        lights = Group("04 Warm lava and torch lighting", root);
        var shell = Group("Walls | hide for cutaway", architecture);

        // No solid floor across the lava basin: each landing is a separate collider.
        Box("Basin bed", architecture, new Vector3(0,-3.5f,16),new Vector3(19,1,35),dark);
        Box("Lava | visual only, no collider", architecture,new Vector3(0,-1.15f,16),new Vector3(18,.12f,34),lava,false);
        Box("Entry platform",route,new Vector3(0,-.65f,1.1f),new Vector3(8,1.3f,6.2f),stones[0]);
        Box("Goal platform",route,new Vector3(0,-.3f,30.5f),new Vector3(8,1.3f,5.5f),stones[1]);
        DeckTiles(route,0,1.1f,0,7.9f,6.1f);
        DeckTiles(route,0,30.5f,.35f,7.9f,5.4f);

        var landings = new[] {
            new Vector3(0,.35f,6.2f), new Vector3(-.7f,.7f,9),
            new Vector3(1,1.05f,11.8f), new Vector3(3,.75f,14),
            new Vector3(1.2f,1.15f,16.6f), new Vector3(-1,1.45f,18.9f),
            new Vector3(-3.1f,1.05f,21.1f), new Vector3(-1.4f,.7f,23.5f),
            new Vector3(0,.4f,26)
        };
        for (int i=0;i<landings.Length;i++)
        {
            var top = landings[i];
            var pillar = Group("P"+(i+1).ToString("00")+" | landing top "+top.y.ToString("F2")+"m",route);
            pillar.position = new Vector3(top.x,0,top.z);
            float bottom=-3;
            Box("Square shaft",pillar,new Vector3(0,(top.y+bottom)/2,0),new Vector3(1.86f,top.y-bottom,1.86f),stones[i%4]);
            Box("Upper collar",pillar,new Vector3(0,top.y-.28f,0),new Vector3(2.02f,.18f,2.02f),trim);
            Box("Landing cap | 2.2m square",pillar,new Vector3(0,top.y-.09f,0),new Vector3(2.2f,.18f,2.2f),stones[1]);
            for(int band=0;band<3;band++)
                Box("Shaft masonry joint "+band,pillar,new Vector3(0,-.6f-band*.8f,0),new Vector3(1.88f,.035f,1.88f),dark,false);
            // A small amber bar on the near edge makes the landing silhouette readable.
            Box("Near-edge amber landing marker",pillar,new Vector3(0,top.y+.012f,-.94f),new Vector3(.65f,.025f,.065f),glow,false);
            Box("Cap centre inset",pillar,new Vector3(0,top.y+.008f,0),new Vector3(.65f,.016f,.65f),stones[2],false);
        }

        // Substantial masonry, separated by narrow, visible block joints.
        for(int side=-1;side<=1;side+=2)
        {
            var wall=Group(side<0?"West wall":"East wall",shell);
            for(int row=0;row<8;row++) for(int col=0;col<17;col++)
            {
                float z=-.85f+col*2.05f;
                Box("Ashlar "+row+"-"+col,wall,new Vector3(side*9.4f,row*.84f+.35f,z),new Vector3(.85f,.81f,2.01f),stones[(row+col*3)%4]);
            }
            Box("Recessed dark frieze",wall,new Vector3(side*8.94f,5.65f,15.6f),new Vector3(.11f,.3f,34.5f),dark);
            Box("Lower plinth",wall,new Vector3(side*8.9f,-.3f,15.6f),new Vector3(.3f,.75f,34.5f),stones[3]);
            Box("Ceiling cornice",wall,new Vector3(side*8.87f,6.45f,15.6f),new Vector3(.5f,.32f,34.5f),stones[1]);
        }
        EndWall(shell,-2.25f,"Entrance wall");
        EndWall(shell,33.4f,"Goal wall");
        var roof=Group("Ceiling | hide for cutaway",architecture);
        for(int z=0;z<9;z++) for(int x=0;x<5;x++)
            Box("Ceiling coffer "+x+"-"+z,roof,new Vector3(-7.2f+x*3.6f,7.12f,-.2f+z*4),new Vector3(3.56f,.45f,3.96f),stones[(x+z)%4]);
        for(int z=4;z<=28;z+=8)
            Box("Heavy transverse roof beam "+z,roof,new Vector3(0,6.7f,z),new Vector3(18,.55f,.65f),stones[3]);
        foreach(int side in new[]{-1,1}) for(int k=0;k<3;k++)
        {
            float x=side*6.7f,z=7+k*9;
            var column=Group((side<0?"West":"East")+" structural pier "+k,dressing);
            column.position=new Vector3(x,0,z);
            Box("Plinth",column,new Vector3(0,-.25f,0),new Vector3(2.1f,1.5f,2.1f),stones[3]);
            for(int course=0;course<7;course++)
                Box("Square stone course "+course,column,new Vector3(0,.85f+course*.8f,0),new Vector3(1.48f,.77f,1.48f),stones[(course+k)%4]);
            Box("Capital",column,new Vector3(0,6.3f,0),new Vector3(2.1f,.5f,2.1f),stones[1]);
            Box("Bronze neck band",column,new Vector3(0,5.5f,0),new Vector3(1.59f,.16f,1.59f),trim);
            Torch(new Vector3(x-side*.95f,3.6f,z),k==0);
        }
        // Door recesses sit beyond the chamber walls and give the goal a dark focal point.
        PortalFrame(dressing,new Vector3(0,0,-1.9f),false);
        PortalFrame(dressing,new Vector3(0,.35f,33.05f),true);
        Box("Goal recess back",dressing,new Vector3(0,2.7f,35.3f),new Vector3(3.4f,5.5f,.5f),dark);
        Box("Goal recess floor",dressing,new Vector3(0,.1f,34.1f),new Vector3(3.4f,.5f,3),stones[3]);
        Box("Goal recess left",dressing,new Vector3(-1.8f,2.7f,34.2f),new Vector3(.4f,5.5f,2.8f),dark);
        Box("Goal recess right",dressing,new Vector3(1.8f,2.7f,34.2f),new Vector3(.4f,5.5f,2.8f),dark);
        for(int side=-1;side<=1;side+=2)
        {
            var altar=Group("Goal fire pedestal "+side,dressing);
            altar.position=new Vector3(side*3,.35f,31.7f);
            Box("Altar base",altar,new Vector3(0,.25f,0),new Vector3(1,.5f,1),stones[3]);
            Box("Altar block",altar,new Vector3(0,.8f,0),new Vector3(.7f,.65f,.7f),stones[1]);
            Box("Brazier lip",altar,new Vector3(0,1.18f,0),new Vector3(1,.16f,1),trim);
            Flame(altar,new Vector3(0,1.26f,0),new Vector3(.5f,1.2f,.5f));
        }
        for(int z=7;z<=28;z+=7)
        {
            Point("Lava bounce west "+z,new Vector3(-3,-.4f,z),new Color(1,.24f,.035f),3.5f,9,false);
            Point("Lava bounce east "+z,new Vector3(4,-.4f,z+1),new Color(1,.32f,.05f),3.5f,9,false);
        }
        Point("Entrance warm fill",new Vector3(0,3,1),new Color(1,.65f,.29f),2.5f,9,false);
        Point("Goal amber focus",new Vector3(0,3,31),new Color(1,.68f,.25f),3.5f,10,false);
        for(int z=1;z<=33;z+=8)
            Point("Chamber warm reflected fill "+z,new Vector3(0,4.8f,z),new Color(1,.76f,.43f),9,12,false);
        RenderSettings.skybox=null;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.5f,.43f,.32f);
        RenderSettings.ambientIntensity=1;
        RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Exponential;
        RenderSettings.fogColor=new Color(.09f,.047f,.019f);RenderSettings.fogDensity=.015f;
        var volumeGo=new GameObject("Local warm atmosphere");volumeGo.transform.SetParent(lights,false);
        var volume=volumeGo.AddComponent<Volume>();volume.isGlobal=true;
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.24f);bloom.threshold.Override(1.2f);
        var tonemap=profile.Add<Tonemapping>(true);tonemap.mode.Override(TonemappingMode.ACES);
        AssetDatabase.CreateAsset(profile,Folder+"Atmosphere.asset");volume.sharedProfile=profile;

        var players=Group("05 Player and review cameras",root);
        // Clone the existing whole player group so XR manager references remain internal.
        var playerCopy=Object.Instantiate(sourcePlayers.gameObject,players,false);
        playerCopy.name="Existing XR setup | copied from village";
        foreach(var c in playerCopy.GetComponentsInChildren<Camera>(true))
            if(!c.CompareTag("MainCamera")) Object.DestroyImmediate(c.gameObject);
        var fly=playerCopy.GetComponentInChildren<MuseumFlythrough>(true);
        if(fly!=null) Object.DestroyImmediate(fly.gameObject);
        var xr=playerCopy.GetComponentInChildren<XROrigin>(true);
        xr.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        xr.Camera.transform.localPosition=Vector3.zero;
        xr.Camera.transform.localRotation=Quaternion.identity;
        var arrivalGo=new GameObject("Arrival | eye position facing jump route");arrivalGo.transform.SetParent(players,false);
        arrivalGo.transform.position=new Vector3(0,1.65f,.7f);
        var arrival=arrivalGo.AddComponent<PortalArrivalPoint>();arrival.PlaceViewer(xr.Camera.transform);
        xr.Camera.clearFlags=CameraClearFlags.SolidColor;xr.Camera.backgroundColor=new Color(.08f,.04f,.02f);
        xr.Camera.farClipPlane=80;xr.Camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        var sourceLighting=source.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MuseumSceneLighting>(true)).FirstOrDefault();
        if(sourceLighting!=null)
        {
            var scope=root.gameObject.AddComponent<MuseumSceneLighting>();scope.enabled=false;
            scope.museumPipeline=sourceLighting.museumPipeline;scope.enabled=true;
        }
        var review=new GameObject("Review | entrance perspective").AddComponent<Camera>();
        review.transform.SetParent(players,false);review.CopyFrom(xr.Camera);review.tag="Untagged";
        review.enabled=false;review.stereoTargetEye=StereoTargetEyeMask.None;review.fieldOfView=64;
        review.transform.position=new Vector3(-2.8f,2.5f,.7f);review.transform.LookAt(new Vector3(.2f,1.3f,16));
        review.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        var overview=new GameObject("Review | cutaway overview").AddComponent<Camera>();
        overview.transform.SetParent(players,false);overview.CopyFrom(review);overview.enabled=false;
        overview.transform.position=new Vector3(24,26,-10);overview.transform.LookAt(new Vector3(0,1,16));overview.fieldOfView=48;
        overview.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new Exception("Scene save failed.");
        // Preserve an unsaved source in the hierarchy; otherwise show only the new scene.
        if(!source.isDirty) EditorSceneManager.CloseScene(source,true);
        Selection.activeGameObject=root.gameObject;
        var sv=SceneView.lastActiveSceneView;
        if(sv!=null){sv.in2DMode=false;sv.LookAt(new Vector3(0,1.5f,16),Quaternion.Euler(24,-27,0),24);sv.Repaint();}
        return new{scene=ScenePath,pillars=landings.Length,geometry=root.GetComponentsInChildren<MeshRenderer>(true).Length,sourceModified=false,gameplayAdded=false};
    }

    static Transform Group(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
    static GameObject Box(string name,Transform parent,Vector3 pos,Vector3 size,Material mat,bool collider=true)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);
        g.transform.localPosition=pos;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=mat;
        g.isStatic=true;if(!collider)Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }
    static Material Lit(string name,Color color,float metallic=0)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};
        m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.18f);m.SetFloat("_Metallic",metallic);
        AssetDatabase.CreateAsset(m,Folder+"Materials/"+name+".mat");return m;
    }
    static Material Custom(string name,string shader)
    {
        var s=Shader.Find(shader);if(s==null)throw new Exception("Shader missing: "+shader);
        var m=new Material(s){name=name,enableInstancing=true};AssetDatabase.CreateAsset(m,Folder+"Materials/"+name+".mat");return m;
    }
    static void DeckTiles(Transform parent,float x,float z,float y,float width,float length)
    {
        for(int row=0;row<4;row++)for(int col=0;col<5;col++)
            Box("Platform paving "+row+"-"+col,parent,new Vector3(x-width/2+width/5*(col+.5f),y+.018f,z-length/2+length/4*(row+.5f)),new Vector3(width/5-.035f,.035f,length/4-.035f),stones[(row+col)%4],false);
    }
    static void EndWall(Transform parent,float z,string name)
    {
        var t=Group(name,parent);
        for(int row=0;row<8;row++)for(int col=0;col<9;col++)
        {
            float x=-8.2f+col*2.05f;if(Mathf.Abs(x)<1.8f&&row<6)continue;
            Box("End ashlar "+row+"-"+col,t,new Vector3(x,row*.84f+.35f,z),new Vector3(2.01f,.81f,.9f),stones[(row+col)%4]);
        }
    }
    static void PortalFrame(Transform parent,Vector3 pos,bool goal)
    {
        var t=Group(goal?"Goal | stepped dark doorway":"Entry | stepped stone doorway",parent);t.position=pos;
        foreach(int side in new[]{-1,1})
        {
            Box("Jamb "+side,t,new Vector3(side*2,2.3f,0),new Vector3(.75f,4.6f,1.2f),stones[1]);
            Box("Bronze inset "+side,t,new Vector3(side*1.6f,2.1f,-.62f),new Vector3(.08f,4.1f,.05f),trim,false);
        }
        Box("Lower lintel",t,new Vector3(0,4.5f,0),new Vector3(4.8f,.6f,1.35f),stones[3]);
        Box("Stepped crown",t,new Vector3(0,5.1f,0),new Vector3(3.2f,.6f,1.2f),stones[1]);
        Box("Dark keystone",t,new Vector3(0,4.8f,-.72f),new Vector3(.7f,.6f,.2f),trim,false);
    }
    static void Torch(Vector3 pos,bool shadows)
    {
        var t=Group("Wall brazier",dressing);t.position=pos;
        Box("Mount",t,new Vector3(0,-.4f,0),new Vector3(.5f,.6f,.5f),dark);
        Box("Square bowl",t,Vector3.zero,new Vector3(.8f,.2f,.8f),trim);
        Flame(t,new Vector3(0,.1f,0),new Vector3(.55f,1.35f,.55f));
        Point("Torch amber pool",pos+Vector3.up*.6f,new Color(1,.52f,.16f),5,8,shadows);
    }
    static void Flame(Transform parent,Vector3 pos,Vector3 scale)
    {
        var g=new GameObject("Angular flame blocking");g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;
        g.AddComponent<MeshFilter>().sharedMesh=flameMesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=flame;r.shadowCastingMode=ShadowCastingMode.Off;
    }
    static Mesh FlameMesh()
    {
        var mesh=new Mesh{name="Five-sided stylised flame"};
        var v=new Vector3[11];for(int i=0;i<5;i++){float a=i*Mathf.PI*2/5;v[i]=new Vector3(Mathf.Cos(a)*.5f,0,Mathf.Sin(a)*.5f);v[i+5]=new Vector3(Mathf.Cos(a)*.25f+.1f,.6f,Mathf.Sin(a)*.25f);}
        v[10]=new Vector3(-.12f,1,0);var tris=new int[45];int k=0;
        for(int i=0;i<5;i++){int n=(i+1)%5;tris[k++]=i;tris[k++]=n;tris[k++]=i+5;tris[k++]=n;tris[k++]=n+5;tris[k++]=i+5;tris[k++]=i+5;tris[k++]=n+5;tris[k++]=10;}
        mesh.vertices=v;mesh.triangles=tris;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    static void Point(string name,Vector3 pos,Color color,float intensity,float range,bool shadows)
    {
        var go=new GameObject(name);go.transform.SetParent(lights,false);go.transform.position=pos;
        var l=go.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.intensity=intensity;l.range=range;l.shadows=shadows?LightShadows.Soft:LightShadows.None;
    }

    public static object Capture()
    {
        if(SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Open the lava scene first.");
        Directory.CreateDirectory(Output);
        var root=SceneManager.GetActiveScene().GetRootGameObjects().Single(t=>t.name.StartsWith("03 LAVA"));
        var cameras=root.GetComponentsInChildren<Camera>(true);
        SaveView(cameras.Single(c=>c.name=="Review | entrance perspective"),Output+"LavaPillar_Entrance.png");
        SaveView(root.GetComponentInChildren<XROrigin>(true).Camera,Output+"LavaPillar_Player.png");
        var roof=root.transform.Find("01 Stone chamber/Ceiling | hide for cutaway").gameObject;
        var walls=root.transform.Find("01 Stone chamber/Walls | hide for cutaway").gameObject;
        var fill=new GameObject("Temporary cutaway fill").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=1.4f;fill.transform.rotation=Quaternion.Euler(45,-35,0);
        try{roof.SetActive(false);walls.SetActive(false);SaveView(cameras.Single(c=>c.name=="Review | cutaway overview"),Output+"LavaPillar_Cutaway.png");}
        finally{roof.SetActive(true);walls.SetActive(true);Object.DestroyImmediate(fill.gameObject);}
        return new{entrance=Output+"LavaPillar_Entrance.png",player=Output+"LavaPillar_Player.png",cutaway=Output+"LavaPillar_Cutaway.png"};
    }
    static void SaveView(Camera camera,string path)
    {
        var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);
        var texture=new Texture2D(1440,900,TextureFormat.RGB24,false);var old=RenderTexture.active;
        var oldTarget=camera.targetTexture;var oldAspect=camera.aspect;var oldStereo=camera.stereoTargetEye;
        try{camera.stereoTargetEye=StereoTargetEyeMask.None;camera.aspect=1.6f;camera.targetTexture=rt;camera.Render();camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1440,900),0,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());}
        finally{camera.targetTexture=oldTarget;camera.aspect=oldAspect;camera.stereoTargetEye=oldStereo;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(texture);}
    }
}
