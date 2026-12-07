using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using BabelBlockout;
using Object=UnityEngine.Object;

// Explicit Editor operation. Save a full scene copy before replacing the blockout architecture.
public static class VillageBabylonUpgrade
{
    const string F="Assets/BabelBlockout/Village/Babylon/";
    static Transform root, ground, houses, temple, env, lighting, cameras, markers;
    static Material clay, pale, brick, paving, sand, wood, dark, glow;
    static int houseCount;
    public static object Upgrade()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play mode first.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/02_Village_Blockout.unity")throw new Exception("Open 02 Village first.");
        foreach(var s in new[]{"Materials","Meshes","Textures","Settings"})Directory.CreateDirectory(F+s);
        Directory.CreateDirectory("Assets/BabelBlockout/Village/Backups");
        var backup=AssetDatabase.GenerateUniqueAssetPath("Assets/BabelBlockout/Village/Backups/02_Village_BeforeBabylonExpansion.unity");
        EditorSceneManager.SaveScene(scene,backup,true);
        root=scene.GetRootGameObjects().First(g=>g.name.StartsWith("02 VILLAGE")).transform;
        var pool=root.Find("04 Central village basin");
        if(pool==null)throw new Exception("Central basin missing.");
        Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Expand Babylon village");
        foreach(var t in root.Cast<Transform>().ToArray())if(t!=pool)Undo.DestroyObjectImmediate(t.gameObject);
        root.name="02 VILLAGE | BABYLON | 48 x 40u";
        ground=Group("01 Expanded plaza and streets | 48 x 40u");
        houses=Group("02 Mudbrick courtyard houses | flat roofs");
        temple=Group("03 Stepped tower and sanctuary approach");
        lighting=Group("05 Sun sky and warm threshold");
        cameras=Group("06 Player and review cameras");
        markers=Group("07 Layout and flight boundaries");
        env=Group("08 Outer walls and distant settlement");
        Materials();
        Ground();
        var west=Group("A | West residential lane",houses);
        House("A1",new Vector3(-16,0,-10.8f),9,4.1f,9,270,west);
        House("A2",new Vector3(-16.8f,0,.5f),10,4.6f,10,270,west);
        House("A3",new Vector3(-16,0,12),9,3.9f,9,270,west);
        var east=Group("B | East residential lane",houses);
        House("B1",new Vector3(16.5f,0,-10.5f),9,4.4f,9,90,east);
        House("B2",new Vector3(16,0,1),10,4,10,90,east);
        House("B3",new Vector3(16,0,12.4f),9,4.7f,9,90,east);
        var arrival=Group("C | Arrival court houses",houses);
        House("C1",new Vector3(-7,0,-15.6f),7,3.7f,6.5f,180,arrival);
        House("C2",new Vector3(7.5f,0,-16),7.5f,3.9f,6.5f,180,arrival);
        Tower(); Environment();
        pool.localScale=Vector3.one*1.45f;pool.localPosition=new Vector3(0,0,-3.5f);
        foreach(var r in pool.GetComponentsInChildren<Renderer>())
        {
            if(r.name.Contains("water"))continue;
            r.sharedMaterial=r.name.Contains("bottom")?dark:r.name.Contains("plinth")?brick:pale;
        }
        Lighting(); Player(); Bounds();
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject=root.gameObject;
        FrameScene();
        return new{scene=scene.path,backup,footprint="48 x 40u",houses=houseCount,objects=root.GetComponentsInChildren<Transform>(true).Length,sky=RenderSettings.skybox.name};
    }
    static Transform Group(string n,Transform parent=null)
    {
        var t=new GameObject(n).transform;t.SetParent(parent==null?root:parent,false);return t;
    }
    static Material Mat(string n,Color color,float smooth=.15f)
    {
        var m=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/"+n+".mat");
        if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=n};AssetDatabase.CreateAsset(m,F+"Materials/"+n+".mat");}
        m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",smooth);return m;
    }
    static void Materials()
    {
        clay=Mat("Sun dried mudbrick",new Color(.64f,.46f,.29f));
        pale=Mat("Lime and clay plaster",new Color(.78f,.66f,.47f));
        brick=Mat("Fired brick base",new Color(.43f,.25f,.14f));
        paving=Mat("Baked clay paving",new Color(.56f,.40f,.25f));
        sand=Mat("Silt and sand",new Color(.63f,.50f,.32f));
        wood=Mat("Date palm timber",new Color(.24f,.15f,.075f));
        dark=Mat("Deep recess",new Color(.13f,.10f,.07f));
        glow=Mat("Warm entry diffuser",new Color(.85f,.43f,.13f));glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(1,.39f,.07f)*1.3f);
        // Small plaster variation gives light a readable surface while keeping the geometry a blockout.
        var texPath=F+"Textures/Mud_plaster.png";
        if(!File.Exists(texPath))
        {
            int n=256;var tex=new Texture2D(n,n,TextureFormat.RGB24,true);var pixels=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {float noise=Mathf.PerlinNoise(x*.09f,y*.09f)*.055f+Mathf.PerlinNoise(x*.61f,y*.61f)*.025f;pixels[y*n+x]=new Color(.94f+noise,.94f+noise,.94f+noise);}
            tex.SetPixels(pixels);tex.Apply();File.WriteAllBytes(texPath,tex.EncodeToPNG());Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(texPath);
        }
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        foreach(var m in new[]{clay,pale,sand}){m.SetTexture("_BaseMap",texture);m.SetTextureScale("_BaseMap",new Vector2(3,3));}
    }
    static GameObject Box(string n,Vector3 p,Vector3 size,Material m,Transform parent,bool collision=true)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=m;if(!collision)Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }
    static void Ground()
    {
        Box("Village foundation | 48 x 40",new Vector3(0,-.25f,0),new Vector3(48,.5f,40),sand,ground);
        Box("Continuous desert ground",new Vector3(0,-.65f,0),new Vector3(1400,.8f,1400),sand,ground);
        Box("Central civic plaza",new Vector3(0,.025f,0),new Vector3(21,.05f,25),paving,ground);
        Box("Arrival street | 6u wide",new Vector3(0,.055f,-15.3f),new Vector3(6,.07f,12),pale,ground);
        Box("Sanctuary approach",new Vector3(0,.055f,8),new Vector3(8,.07f,12),pale,ground);
        for(int i=-9;i<=9;i++)
        {
            Box("Plaza paving joint",new Vector3(i, .058f,0),new Vector3(.018f,.008f,25),brick,ground,false);
            if(i%2==0)Box("Transverse paving joint",new Vector3(0,.058f,i*1.3f),new Vector3(20,.008f,.018f),brick,ground,false);
        }
        for(int side=-1;side<=1;side+=2)
        {
            Box("Residential lane",new Vector3(side*9.6f,.035f,0),new Vector3(3,.04f,32),sand,ground);
            Box("Low seating edge",new Vector3(side*9.8f,.24f,-5),new Vector3(.55f,.48f,5),pale,ground);
            Box("Low seating edge",new Vector3(side*9.8f,.24f,5),new Vector3(.55f,.48f,4),pale,ground);
        }
        Ramp("Sanctuary ramp | 6u wide",new Vector3(0,.08f,10),6,5,.52f,pale,ground);
        for(int side=-1;side<=1;side+=2)for(int i=0;i<4;i++)
            Box("Sanctuary side step",new Vector3(side*4.4f,.075f*(i+1),11.5f+i*.88f),new Vector3(2,.15f*(i+1),.9f),brick,ground);
    }
    static void House(string n,Vector3 p,float w,float h,float d,float yaw,Transform parent)
    {
        houseCount++;
        var g=Group(n+" | courtyard dwelling",parent);g.localPosition=p;g.localRotation=Quaternion.Euler(0,yaw,0);
        float t=.65f,door=1.7f,dh=2.6f;
        Box("Fired brick damp course",new Vector3(0,.13f,0),new Vector3(w+.12f,.26f,d+.12f),brick,g);
        Box("Interior floor",new Vector3(0,.28f,0),new Vector3(w-.2f,.06f,d-.2f),paving,g);
        Box("Outer wall west | thick mudbrick",new Vector3(-w/2+t/2,h/2,0),new Vector3(t,h,d-2*t),clay,g);
        Box("Outer wall east | thick mudbrick",new Vector3(w/2-t/2,h/2,0),new Vector3(t,h,d-2*t),clay,g);
        Box("Outer wall rear",new Vector3(0,h/2,d/2-t/2),new Vector3(w,h,t),clay,g);
        for(int side=-1;side<=1;side+=2)
            Box("Street facade | narrow entrance",new Vector3(side*(w+door)/4,h/2,-d/2+t/2),new Vector3((w-door)/2,h,t),pale,g);
        Box("Entrance lintel",new Vector3(0,(h+dh)/2,-d/2+t/2),new Vector3(door,h-dh,t),pale,g);
        Box("Timber lintel",new Vector3(0,dh-.07f,-d/2-.025f),new Vector3(door+.24f,.18f,.19f),wood,g);
        Box("Low entry threshold",new Vector3(0,.20f,-d/2-.3f),new Vector3(1.9f,.13f,.6f),brick,g);
        // Inner court supplies light; roof slabs sit over the surrounding rooms only.
        float courtW=w*.40f,courtD=d*.36f;
        float sideW=(w-courtW)/2,stripD=(d-courtD)/2;
        for(int side=-1;side<=1;side+=2)
        {
            Box("Flat earth roof over side room",new Vector3(side*(w+courtW)/4,h+.11f,0),new Vector3(sideW,.22f,d),clay,g);
            Box("Flat earth roof over end room",new Vector3(0,h+.11f,side*(d+courtD)/4),new Vector3(courtW,.22f,stripD),clay,g);
            Box("Roof parapet side",new Vector3(side*(w/2-.18f),h+.5f,0),new Vector3(.36f,.8f,d),pale,g);
            Box("Roof parapet end",new Vector3(0,h+.5f,side*(d/2-.18f)),new Vector3(w,.8f,.36f),pale,g);
            Box("Courtyard roof coping",new Vector3(side*(courtW/2+.09f),h+.29f,0),new Vector3(.18f,.28f,courtD+.2f),pale,g);
            Box("Courtyard roof coping",new Vector3(0,h+.29f,side*(courtD/2+.09f)),new Vector3(courtW,.28f,.18f),pale,g);
            // A small high vent, rather than modern paired street windows.
            Box("High ventilation recess",new Vector3(side*w*.31f,h-.65f,-d/2-.012f),new Vector3(.46f,.23f,.025f),dark,g,false);
        }
        Box("Courtyard paving",new Vector3(0,.33f,0),new Vector3(courtW,.04f,courtD),pale,g);
        // Offset short wall keeps the doorway from exposing the whole dwelling.
        Box("Bent entrance screen",new Vector3(.92f,1.4f,-d*.29f),new Vector3(.35f,2.8f,1.45f),clay,g);
        Box("Rear room partition left",new Vector3(-(courtW+1.5f)/4,1.6f,courtD/2+.15f),new Vector3((courtW-1.5f)/2,3.2f,.3f),pale,g);
        Box("Rear room partition right",new Vector3((courtW+1.5f)/4,1.6f,courtD/2+.15f),new Vector3((courtW-1.5f)/2,3.2f,.3f),pale,g);
        Box("Rear room doorway head",new Vector3(0,2.95f,courtD/2+.15f),new Vector3(1.5f,.5f,.3f),pale,g);
        // Low coarse brick courses at the exposed base are geometry, so the scale reads in blockout.
        for(int row=0;row<3;row++)
            Box("Base brick course",new Vector3(0,.13f+row*.16f,-d/2-.018f),new Vector3(w,.018f,.025f),brick,g,false);
        // Short visible beam ends express a timber/reed/earth flat roof construction.
        for(float x=-w/2+.9f;x<w/2-.5f;x+=1.25f)
            Box("Roof beam end",new Vector3(x,h-.14f,-d/2-.12f),new Vector3(.16f,.18f,.34f),wood,g,false);
        if(n=="A2"||n=="B3")
        {
            var stair=Group("Terrace access stair",g);
            for(int i=0;i<15;i++)
                Box("Roof stair "+i,new Vector3(-w/2+.95f,.15f*(i+1),-d/2+1.25f+i*.43f),new Vector3(1.1f,.3f*(i+1),.44f),brick,stair);
        }
    }
    static void Tower()
    {
        Box("Sanctuary terrace",new Vector3(0,.3f,20),new Vector3(25,.6f,13),brick,temple);
        for(int side=-1;side<=1;side+=2)
        {
            Box("Tower gate flank",new Vector3(side*5.25f,5.3f,19.5f),new Vector3(6.1f,9.4f,9),clay,temple);
            Box("Portal brick reveal",new Vector3(side*2.3f,3.45f,15),new Vector3(.25f,5.7f,.5f),brick,temple);
            Box("Portal subtle warm inset",new Vector3(side*2.16f,3.3f,15.15f),new Vector3(.065f,5.4f,.18f),glow,temple,false);
        }
        Box("Gateway head",new Vector3(0,8,19.5f),new Vector3(4.4f,4,9),clay,temple);
        Box("Portal cross lintel",new Vector3(0,6.15f,15),new Vector3(4.85f,.3f,.55f),brick,temple);
        Box("Gateway floor",new Vector3(0,.47f,19.5f),new Vector3(4.4f,.26f,9),pale,temple);
        Box("03 connection rear placeholder",new Vector3(0,3.3f,23.95f),new Vector3(4.4f,5.4f,.25f),dark,temple);
        Box("Warm inner doorway",new Vector3(0,3.3f,23.8f),new Vector3(3.5f,4.8f,.04f),glow,temple,false);
        Tier("Second terrace",new Vector3(0,14.5f,20),new Vector3(13.8f,9,8),clay);
        Tier("Third terrace",new Vector3(0,22,20.7f),new Vector3(10.7f,6,6.7f),pale);
        Tier("Fourth terrace",new Vector3(0,27,21.1f),new Vector3(7.7f,4,5.5f),clay);
        Tier("Crown shrine | silhouette",new Vector3(0,30.7f,21.1f),new Vector3(4.4f,3.4f,4),pale);
        for(int side=-1;side<=1;side+=2)
            Box("Temple facade buttress",new Vector3(side*7.3f,5.3f,14.7f),new Vector3(.7f,9.4f,1.2f),brick,temple);
        for(float x=-6.3f;x<=6.4f;x+=2.1f)
        {
            Box("Upper recessed facade panel",new Vector3(x,14.2f,15.97f),new Vector3(.8f,5.4f,.04f),brick,temple,false);
            Box("Upper facade pier",new Vector3(x+.58f,14.4f,15.84f),new Vector3(.25f,7.7f,.35f),pale,temple);
        }
    }
    static void Tier(string n,Vector3 p,Vector3 size,Material m)
    {
        Box(n,p,size,m,temple);
        Box(n+" projecting baked brick course",p+Vector3.up*(size.y/2+.1f),new Vector3(size.x+.6f,.2f,size.z+.6f),brick,temple);
        Box(n+" upper coping",p+Vector3.up*(size.y/2+.27f),new Vector3(size.x+.35f,.17f,size.z+.35f),pale,temple);
    }
    static void Ramp(string n,Vector3 p,float width,float length,float rise,Material m,Transform parent)
    {
        float w=width/2;
        var v=new[]{new Vector3(-w,0,0),new Vector3(w,0,0),new Vector3(-w,rise,length),new Vector3(w,rise,length),new Vector3(-w,0,length),new Vector3(w,0,length)};
        int[] t={0,2,1,1,2,3,0,4,2,1,3,5,2,4,5,2,5,3,0,1,5,0,5,4};
        var mesh=new Mesh{name=n};mesh.vertices=t.Select(i=>v[i]).ToArray();mesh.triangles=Enumerable.Range(0,t.Length).ToArray();mesh.RecalculateNormals();
        var path=AssetDatabase.GenerateUniqueAssetPath(F+"Meshes/SanctuaryRamp.asset");AssetDatabase.CreateAsset(mesh,path);
        var g=new GameObject(n,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));g.transform.SetParent(parent,false);g.transform.localPosition=p;
        g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=m;g.GetComponent<MeshCollider>().sharedMesh=mesh;
    }
    static void Environment()
    {
        for(int side=-1;side<=1;side+=2)
        {
            Box("Village enclosure wall",new Vector3(side*24.4f,1.8f,0),new Vector3(.8f,3.6f,42),clay,env);
            Box("Village enclosure coping",new Vector3(side*24.4f,3.65f,0),new Vector3(1,.18f,42),pale,env);
            Box("Arrival enclosure wall",new Vector3(side*15,1.8f,-20.7f),new Vector3(18,3.6f,.8f),clay,env);
            Box("Entrance pylon",new Vector3(side*5.2f,2.5f,-20.5f),new Vector3(2.2f,5,2.4f),clay,env);
            Box("Entrance pylon coping",new Vector3(side*5.2f,5.1f,-20.5f),new Vector3(2.5f,.2f,2.7f),pale,env);
        }
        Box("Rear precinct wall",new Vector3(0,2,26.8f),new Vector3(49,4,.8f),clay,env);
        // Distant low roofs keep the playable village in a wider settlement context.
        for(int i=0;i<13;i++)
        {
            float x=-94+i*15.5f,z=86+(i%3)*9,h=3.5f+(i%4)*1.3f;
            if(Mathf.Abs(x)<12)continue;
            Box("Distant mudbrick roofline",new Vector3(x,h/2-.24f,z),new Vector3(11+(i%3)*3,h,10),clay,env,false);
        }
    }
    static void Lighting()
    {
        var src=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/BabelBlockout/Settings/Museum_URP.asset");
        var pipeline=Object.Instantiate(src);pipeline.name="Village daylight URP";
        var pipelineFields=new SerializedObject(pipeline);
        var originalRenderer=pipelineFields.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue;
        var renderer=Object.Instantiate(originalRenderer);renderer.name="Village daylight renderer";
        AssetDatabase.CreateAsset(renderer,AssetDatabase.GenerateUniqueAssetPath(F+"Settings/Village_Daylight_Renderer.asset"));
        var rendererFields=new SerializedObject(renderer);
        rendererFields.FindProperty("postProcessData").objectReferenceValue=AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        rendererFields.ApplyModifiedPropertiesWithoutUndo();
        pipelineFields.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue=renderer;
        pipelineFields.ApplyModifiedPropertiesWithoutUndo();
        pipeline.supportsHDR=true;pipeline.shadowDistance=140;pipeline.shadowCascadeCount=4;pipeline.msaaSampleCount=4;
        pipeline.shadowDepthBias=.3f;pipeline.shadowNormalBias=.25f;
        AssetDatabase.CreateAsset(pipeline,AssetDatabase.GenerateUniqueAssetPath(F+"Settings/Village_Daylight_URP.asset"));
        var rig=lighting.gameObject.AddComponent<MuseumSceneLighting>();rig.museumPipeline=pipeline;rig.enabled=false;rig.enabled=true;
        var sun=NewLight("Sun | late afternoon",LightType.Directional,new Vector3(0,35,-10),new Color(1,.94f,.84f),1.6f,200);
        sun.transform.rotation=Quaternion.Euler(32,-38,0);sun.shadowStrength=.88f;sun.shadowBias=.035f;sun.shadowNormalBias=.15f;
        RenderSettings.sun=sun;
        var sky=new Material(Shader.Find("Skybox/Procedural")){name="Village blue sky and dusty horizon"};
        sky.SetFloat("_SunDisk",2);sky.EnableKeyword("_SUNDISK_HIGH_QUALITY");sky.SetFloat("_SunSize",.035f);
        sky.SetFloat("_AtmosphereThickness",1.05f);sky.SetColor("_SkyTint",new Color(.5f,.5f,.5f));sky.SetColor("_GroundColor",new Color(.55f,.51f,.45f));sky.SetFloat("_Exposure",1.1f);
        AssetDatabase.CreateAsset(sky,AssetDatabase.GenerateUniqueAssetPath(F+"Materials/Procedural_Sky.mat"));RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.58f,.66f,.73f);RenderSettings.ambientEquatorColor=new Color(.43f,.42f,.38f);RenderSettings.ambientGroundColor=new Color(.29f,.23f,.17f);RenderSettings.reflectionIntensity=.65f;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.0028f;RenderSettings.fogColor=new Color(.73f,.70f,.62f);
        DynamicGI.UpdateEnvironment();
        NewLight("Tower threshold warm bounce",LightType.Point,new Vector3(0,3.5f,16.8f),new Color(1,.72f,.4f),3,10);
        NewLight("Tower inner amber light",LightType.Point,new Vector3(0,3,22),new Color(1,.7f,.36f),3,7);
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="Village daylight grade";
        AssetDatabase.CreateAsset(profile,AssetDatabase.GenerateUniqueAssetPath(F+"Settings/Village_Daylight_Volume.asset"));
        var tonemap=profile.Add<Tonemapping>(true);tonemap.mode.value=TonemappingMode.Neutral;AssetDatabase.AddObjectToAsset(tonemap,profile);
        var color=profile.Add<ColorAdjustments>(true);color.postExposure.value=.15f;color.contrast.value=8;color.saturation.value=-5;AssetDatabase.AddObjectToAsset(color,profile);
        var bloom=profile.Add<Bloom>(true);bloom.threshold.value=1.4f;bloom.intensity.value=.12f;bloom.scatter.value=.5f;AssetDatabase.AddObjectToAsset(bloom,profile);
        var volume=Group("Global Volume | neutral daylight grade",lighting).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=profile;
    }
    static Light NewLight(string n,LightType type,Vector3 p,Color c,float intensity,float range)
    {
        var l=Group(n,lighting).gameObject.AddComponent<Light>();l.transform.position=p;l.type=type;l.color=c;l.intensity=intensity;l.range=range;l.shadows=LightShadows.Soft;return l;
    }
    static void Player()
    {
        var p=Group("Player | architecture review flythrough",cameras);p.position=new Vector3(0,1.6f,-19);
        var cc=p.gameObject.AddComponent<CharacterController>();cc.height=.9f;cc.radius=.22f;cc.center=Vector3.zero;cc.stepOffset=.25f;
        var main=Camera("Main Camera",p.position,p.position+Vector3.forward,68,false);main.transform.SetParent(p,true);main.tag="MainCamera";main.enabled=true;main.gameObject.AddComponent<AudioListener>();
        var controller=p.gameObject.AddComponent<MuseumFlythrough>();controller.viewCamera=main;controller.spawnPosition=p.position;controller.movementSpeed=5;
        Camera("Review | entrance tower reveal",new Vector3(0,2,-18),new Vector3(0,9,16),65,false);
        Camera("Review | village axonometric",new Vector3(55,52,-62),new Vector3(0,6.5f,2),45,true);
        Camera("Review | plaza and basin",new Vector3(8,5.2f,-12.5f),new Vector3(-1,2.3f,5),66,false);
        Camera("Review | courtyard house",new Vector3(-10,8,-7),new Vector3(-16,2,-10.8f),63,false);
        var spawn=Group("Spawn | arrival from museum",markers);spawn.position=p.position;
        Group("Exit | future 03 connection",markers).position=new Vector3(0,1.4f,23);
    }
    static Camera Camera(string n,Vector3 p,Vector3 target,float fov,bool ortho)
    {
        var c=Group(n,cameras).gameObject.AddComponent<Camera>();c.transform.position=p;c.transform.LookAt(target);c.fieldOfView=fov;c.nearClipPlane=.08f;c.farClipPlane=1200;
        c.orthographic=ortho;c.orthographicSize=35;c.clearFlags=CameraClearFlags.Skybox;c.allowHDR=true;c.enabled=false;
        var data=c.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;data.volumeLayerMask=1;data.renderShadows=true;return c;
    }
    static void Bounds()
    {
        foreach(var s in new[]{new[]{-25.4f,20f,2f,.4f,40f,54f},new[]{25.4f,20f,2f,.4f,40f,54f},new[]{0f,20f,-23.4f,51f,40f,.4f},new[]{0f,20f,28.4f,51f,40f,.4f},new[]{0f,40f,2f,51f,.4f,54f}})
        {var g=Box("Invisible flythrough limit",new Vector3(s[0],s[1],s[2]),new Vector3(s[3],s[4],s[5]),dark,markers);g.GetComponent<Renderer>().enabled=false;}
    }
    public static object Capture()
    {
        var paths=new List<string>();
        foreach(var c in Object.FindObjectsByType<Camera>())
        {
            string n=c.name=="Main Camera"?"Village_FirstSight":c.name.Contains("axonometric")?"Village_Overview":c.name.Contains("basin")?"Village_Basin":c.name.Contains("courtyard")?"Village_Courtyard":null;
            if(n==null)continue;
            var rt=RenderTexture.GetTemporary(1600,1100,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var prev=c.targetTexture;var active=RenderTexture.active;
            c.targetTexture=rt;c.Render();RenderTexture.active=rt;var tex=new Texture2D(1600,1100,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,1100),0,0);tex.Apply();
            string path="Design/Babel_Blockout/"+n+".png";File.WriteAllBytes(path,tex.EncodeToPNG());paths.Add(path);Object.DestroyImmediate(tex);c.targetTexture=prev;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        return paths.ToArray();
    }
    public static object FrameScene()
    {
        var sv=SceneView.lastActiveSceneView;
        if(sv!=null){sv.sceneLighting=true;sv.sceneViewState.showSkybox=true;sv.sceneViewState.showFog=true;sv.sceneViewState.showImageEffects=true;sv.LookAt(new Vector3(0,6,1),Quaternion.Euler(32,-28,0),57,false,true);sv.Repaint();}
        return "Scene View: sky, lighting, fog and image effects enabled";
    }
}
