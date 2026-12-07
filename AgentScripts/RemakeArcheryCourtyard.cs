using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using ArcheryTrial;
using BabelBlockout;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

// Replaces only the authorized archery scene, preserving its GUID and a full prior snapshot.
public static class RemakeArcheryCourtyard
{
    const string Path="Assets/Scenes/04_Archery_Trial.unity";
    const string F="Assets/ArcheryTrial/Courtyard/";
    static Transform root,architecture,plants,details;
    static Material stone,pale,brick,brickLight,lapis,gold,wood,leaf,leafLight,water,fire,cyan,amber,night;
    static TMP_FontAsset font;
    static int assetId;
    static System.Random random=new System.Random(3302);
    public static object Main()
    {
        if(EditorApplication.isPlaying||EditorApplication.isCompiling)throw new Exception("Requires idle Edit Mode.");
        var old=SceneManager.GetActiveScene();
        if(old.path!=Path||old.isDirty)throw new Exception("Open saved archery scene before replacing it.");
        if(old.GetRootGameObjects().Any(g=>g.name.StartsWith("04 COURTYARD")))throw new Exception("Courtyard already exists; use targeted edits, not another rebuild.");
        Directory.CreateDirectory("Design/Babel_Blockout/ArcheryTrial/BeforeCourtyard");
        var backup="Design/Babel_Blockout/ArcheryTrial/BeforeCourtyard/04_Archery_Trial_EditorSnapshot.unity";
        if(!File.Exists(backup)&&!EditorSceneManager.SaveScene(old,backup,true))throw new Exception("Backup failed.");
        var oldBow=Object.FindAnyObjectByType<ArcheryBow>();var oldXR=Object.FindAnyObjectByType<XROrigin>();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
        foreach(var p in new[]{"Materials","Meshes"})Directory.CreateDirectory(F+p);
        AssetDatabase.Refresh();
        stone=Mat("Weathered sandstone","655A4C");pale=Mat("Pale carved sandstone","A18B68");
        brick=Mat("Babylon fired brick","683D32");brickLight=Mat("Broken red brick","855340");lapis=Mat("Deep lapis frieze","1A3146");
        gold=Mat("Ancient ochre brass","AD844B",.3f);wood=Mat("Weathered scaffold timber","3B3026");
        leaf=Mat("Night garden leaves","214738");leafLight=Mat("Olive leaf edges","496C45");
        cyan=Mat("Restored language cyan","5AD6CE",0,2);amber=Mat("Sealed glyph gold","FFD18A",0,1.1f);night=Mat("Night silhouette","101F30");
        water=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Night_Water.mat");
        fire=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/EntranceGuidance/Materials/Stair torch fire.mat");
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset");
        root=Group("04 COURTYARD OF LOST WORDS | A2",null);architecture=Group("01 Brick arcades and moonlit garden",root);plants=Group("02 Hanging gardens",root);details=Group("03 Torches and carved route",root);
        var controller=root.gameObject.AddComponent<ArcheryTrialController>();controller.useCourtyardRounds=true;
        controller.lampOffMaterial=lapis;controller.lampOnMaterial=cyan;controller.arrowMaterial=gold;
        controller.hitClip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ArcheryTrial/Audio/TargetHit.wav");
        controller.wrongClip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ArcheryTrial/Audio/SealWrong.wav");
        var station=Group("04 Archer's stone dais",root);
        // Walkable front, side and rear decks. The basin is shallow and guarded by low stone edges.
        Box("Front shooting terrace",architecture,new Vector3(0,-.22f,-.5f),new Vector3(14,.44f,5.0f),stone,true);
        foreach(int side in new[]{-1,1})Box("Side garden walk",architecture,new Vector3(side*5.45f,-.22f,7.0f),new Vector3(3.1f,.44f,10.4f),stone,true);
        var rear=Box("Relic terrace | pickup floor",architecture,new Vector3(0,-.22f,13.3f),new Vector3(14,.44f,4.4f),stone,true);
        Box("Basin stone bed",architecture,new Vector3(0,-.55f,6.65f),new Vector3(7.8f,.3f,9.2f),lapis,true);
        var pool=Shape("Quiet moonlit water",PrimitiveType.Plane,architecture,new Vector3(0,-.26f,6.65f),new Vector3(.78f,1,.92f),water,false);
        foreach(int side in new[]{-1,1})Box("Low basin coping",architecture,new Vector3(side*3.9f,.12f,6.65f),new Vector3(.3f,.25f,9.5f),pale,true);
        foreach(float z in new[]{1.95f,11.35f})Box("Basin end coping",architecture,new Vector3(0,.12f,z),new Vector3(8.1f,.25f,.3f),pale,true);
        // Invisible physical boundary sits within the solid coping, not across the accessible walks.
        foreach(int side in new[]{-1,1})ColliderBox("Pool edge",architecture,new Vector3(side*3.93f,1,6.65f),new Vector3(.18f,2,9.5f));
        foreach(float z in new[]{1.95f,11.35f})ColliderBox("Pool end",architecture,new Vector3(0,1,z),new Vector3(8.1f,2,.18f));
        Disk("Round carved firing stone",station,new Vector3(0,.025f,-.4f),1.8f,.025f,lapis,Quaternion.identity);
        Ring("Dais carved ring",station,new Vector3(0,.057f,-.4f),1.68f,.035f,gold,true);
        for(int i=0;i<12;i++){float a=i*Mathf.PI/6;Box("Dais radial rune",station,new Vector3(Mathf.Cos(a)*1.47f,.06f,Mathf.Sin(a)*1.47f-.4f),new Vector3(.12f,.018f,.035f),gold);}
        var shooting=Group("Arrow test origin",root);shooting.position=new Vector3(0,1.5f,.35f);controller.shootingOrigin=shooting;
        var zone=Group("Firing dais volume",station).gameObject.AddComponent<BoxCollider>();zone.isTrigger=true;zone.center=new Vector3(0,1.6f,-.15f);zone.size=new Vector3(6,3.2f,3.5f);
        // A dark short entrance contrasts with the open-to-sky courtyard.
        Arch("Entrance stone arch",architecture,new Vector3(0,0,-2.2f),3.5f,4.4f,.7f,stone,0,false);
        Box("Entrance left screen",architecture,new Vector3(-4.5f,2,-2.5f),new Vector3(5,4,.5f),brick,true);
        Box("Entrance right screen",architecture,new Vector3(4.5f,2,-2.5f),new Vector3(5,4,.5f),brick,true);
        Box("Entry dark recess",architecture,new Vector3(0,2.4f,-3.5f),new Vector3(14,5,.3f),lapis,true);
        Box("Entry overhead beam",architecture,new Vector3(0,4.4f,-2.5f),new Vector3(7,.5f,2),stone,true);
        // Side arcades and unfinished upper masonry provide three distinct target settings.
        foreach(int side in new[]{-1,1})
        {
            Box("Outer wall collision",architecture,new Vector3(side*7.05f,3.0f,6.3f),new Vector3(.3f,6,18),brick,true);
            for(int bay=0;bay<4;bay++)
            {
                float z=2.0f+bay*3.05f;
                Arch("Garden side arch",architecture,new Vector3(side*6.4f,0,z),2.3f,4.5f,.6f,stone,90,bay==2);
                Box("Lapis recessed frieze",architecture,new Vector3(side*6.76f,1.9f,z),new Vector3(.13f,1.15f,1.9f),lapis);
                Box("Planter base",plants,new Vector3(side*6.2f,.22f,z),new Vector3(1.1f,.44f,1.15f),pale);
                Foliage(new Vector3(side*6.15f,.55f,z),.9f,12);
                if(bay%2==0)Torch(new Vector3(side*4.8f,0,z+.95f),true);
                for(int row=0;row<8;row++) for(int col=0;col<7;col++)
                {
                    if(row>4 && col>4-(bay%2))continue;
                    Box("Unfinished running bond brick",architecture,new Vector3(side*6.4f,4.5f+row*.22f,z-1.4f+col*.43f+(row%2)*.2f),new Vector3(.46f,.20f,.40f),(row+col)%3==0?brickLight:brick);
                }
                HangingVine(new Vector3(side*5.99f,4.4f,z+.8f),1.6f+(bay%2)*.5f);
            }
            for(int k=0;k<4;k++)
            {
                float z=5+k*2.4f;
                Beam("Scaffold upright",architecture,new Vector3(side*5.95f,2.9f,z),new Vector3(side*5.95f,6.1f,z),.12f,wood);
                Beam("Scaffold upper tie",architecture,new Vector3(side*5.95f,5.7f,z),new Vector3(side*5.95f,5.7f,z+2.3f),.11f,wood);
                Beam("Scaffold diagonal",architecture,new Vector3(side*5.95f,3.8f,z),new Vector3(side*5.95f,5.7f,z+2.3f),.08f,wood);
                Box("Scaffold walkway plank",architecture,new Vector3(side*6.1f,4.7f,z+1),new Vector3(1.0f,.10f,2.3f),wood);
            }
            for(int k=0;k<6;k++)Box("Walkway paving inset",architecture,new Vector3(side*5.2f,.012f,2.8f+k*1.7f),new Vector3(1.3f,.025f,1.5f),pale);
        }
        // Broken rear arcade frames the monolith without filling the sky.
        Box("Rear lower wall",architecture,new Vector3(0,1.25f,15.6f),new Vector3(14,2.5f,.5f),brick,true);
        for(int k=-2;k<=2;k++)Arch("Broken rear arch",architecture,new Vector3(k*2.8f,2.5f,15.6f),2.15f,3.25f,.6f,k%2==0?stone:brick,0,k%2!=0);
        Box("Rear lapis band",architecture,new Vector3(0,2.45f,15.25f),new Vector3(13.8f,.3f,.1f),lapis);
        foreach(int side in new[]{-1,1})
        {
            Box("Water spout pedestal",architecture,new Vector3(side*3.1f,.65f,10.6f),new Vector3(.7f,1.3f,.7f),stone);
            Box("Water spout lip",architecture,new Vector3(side*3.1f,1.2f,10.25f),new Vector3(.55f,.15f,.9f),pale);
            var falls=new Material(water);falls.name="Courtyard falling water";falls.SetFloat("_Vertical",1);AssetDatabase.CreateAsset(falls,AssetDatabase.GenerateUniqueAssetPath(F+"Materials/Falling water.mat"));
            var q=Shape("Garden trickle",PrimitiveType.Quad,architecture,new Vector3(side*3.1f,.5f,9.86f),new Vector3(.32f,1.3f,1),falls,false);
            Foliage(new Vector3(side*3.0f,.3f,10.7f),.7f,6);
        }
        // The fragment is visible from entry, enclosed by seals until all 18 tablets return.
        var shrine=Group("05 Language monolith and returning tablets",root);
        Box("Monolith footing",architecture,new Vector3(0,.24f,13.2f),new Vector3(3.8f,.48f,1.5f),stone,true);
        Box("Monolith left wing",architecture,new Vector3(-1.45f,2.2f,13.65f),new Vector3(.85f,3.9f,.7f),pale,true);
        Box("Monolith right wing",architecture,new Vector3(1.45f,2.2f,13.65f),new Vector3(.85f,3.9f,.7f),pale,true);
        Box("Monolith crown",architecture,new Vector3(0,4.2f,13.65f),new Vector3(3.7f,.45f,.7f),pale,true);
        Box("Monolith shadow recess",architecture,new Vector3(0,2.3f,14.0f),new Vector3(2.3f,3.4f,.18f),lapis);
        Box("Fragment plinth",architecture,new Vector3(0,.7f,13.35f),new Vector3(1.2f,.65f,.75f),gold,true);
        var fragment=Shape("Visible language fragment",PrimitiveType.Cube,shrine,new Vector3(0,1.65f,13.15f),new Vector3(.25f,.55f,.22f),cyan,false);fragment.transform.localRotation=Quaternion.Euler(10,40,35);
        var cage=Group("Three seals imprisoning language",shrine);
        for(int i=0;i<3;i++){var seal=Group("Fragment seal ring",cage);seal.position=new Vector3(0,1.65f,13.15f);seal.rotation=Quaternion.Euler(i*60,0,i*35);Ring("Binding",seal,Vector3.zero,.65f,.025f,amber,false);}
        controller.lampRenderers=new Renderer[3];
        for(int i=0;i<3;i++)controller.lampRenderers[i]=Box("Repaired stanza "+(i+1),shrine,new Vector3((i-1)*.85f,3.6f,13.2f),new Vector3(.65f,.12f,.06f),lapis).GetComponent<Renderer>();
        var slots=new Transform[18];
        for(int i=0;i<18;i++)
        {
            var slot=Group("Tablet slot "+(i+1),shrine);float x=i<6?-1.45f:i<12?1.45f:-1.1f+(i-12)*.44f;
            float y=i<12?.8f+(i%6)*.53f:4.18f;slot.position=new Vector3(x,y,13.22f);slot.localScale=Vector3.one*.4f;slots[i]=slot;
            Box("Empty inscription socket",architecture,new Vector3(x,y,13.28f),new Vector3(.36f,.36f,.035f),lapis);
        }
        var trials=Group("06 Eighteen floating language seals",root);
        Vector3[] poses={new Vector3(-2.3f,1.75f,3.5f),new Vector3(1.35f,1.8f,4.4f),new Vector3(-.8f,2.4f,5.7f),new Vector3(2.7f,2.6f,6.7f),new Vector3(-2.8f,2.8f,7.8f),new Vector3(.2f,3.25f,9),new Vector3(-3.6f,2.4f,5.2f),new Vector3(3.6f,2.4f,5.2f),new Vector3(-3.4f,3.5f,8.2f),new Vector3(3.4f,3.5f,8.2f),new Vector3(-1.6f,2.4f,9.4f),new Vector3(1.6f,2.4f,9.4f),new Vector3(-2.5f,3.2f,6),new Vector3(0,1.2f,4),new Vector3(2.5f,3.1f,6),new Vector3(-2,3.9f,9),new Vector3(0,3.2f,8),new Vector3(2,3.9f,9)};
        controller.targets=new ArcheryTarget[18];
        for(int i=0;i<18;i++)
        {
            var targetRoot=Group("Round "+(i/6+1)+" seal "+(i%6+1),trials);targetRoot.position=poses[i];
            var t=targetRoot.gameObject.AddComponent<ArcheryTarget>();controller.targets[i]=t;t.face=targetRoot;t.radius=.62f;t.bullseyeRadius=.17f;t.glyph=i%3;t.dockingAnchor=slots[i];
            var tablet=Group("Surviving letter tablet",targetRoot);t.visual=tablet;
            t.feedbackRenderer=Box("Carved tablet body",tablet,Vector3.zero,new Vector3(.8f,.8f,.10f),pale).GetComponent<Renderer>();
            t.idleMaterial=pale;t.activeMaterial=pale;t.completedMaterial=pale;
            Glyph("Word glyph",tablet,new Vector3(0,0,-.068f),i%3,.31f,amber);
            var border=Group("Breakable seal frame",targetRoot);t.sealVisual=border.gameObject;
            Ring("Six sided seal",border,new Vector3(0,0,-.02f),.60f,.045f,gold,false,6);
            for(int spike=0;spike<3;spike++){float a=spike*2*Mathf.PI/3;var q=Box("Seal clasp",border,new Vector3(Mathf.Cos(a)*.62f,Mathf.Sin(a)*.62f,-.04f),new Vector3(.11f,.11f,.07f),lapis);q.transform.localRotation=Quaternion.Euler(0,0,45);}
            var hit=targetRoot.gameObject.AddComponent<BoxCollider>();hit.size=new Vector3(.82f,.82f,.11f);t.hitCollider=hit;
            if(i>=12){t.movementAmplitude=.34f;t.movementSpeed=.65f;t.movementPhase=(i-12)*1.1f;}
            if(i>=6)targetRoot.gameObject.SetActive(false);
        }
        // Minimal diegetic control plaque, kept below the aiming corridor.
        var plaque=Group("07 Carved score and matching cue",root);plaque.position=new Vector3(0,.78f,1.2f);
        Box("Stone lectern",plaque,Vector3.zero,new Vector3(2.75f,.56f,.16f),lapis);
        controller.statusText=Label("Trial state",plaque,new Vector3(0,-.04f,-.09f),"ROUND 1 / 3   RESTORED 0 / 18",.065f,new Vector2(2.6f,.48f));
        var cue=Group("Match the illuminated glyph",root);cue.position=new Vector3(0,1.36f,1.18f);controller.cueGlyphRoot=cue;controller.cueGlyphs=new GameObject[3];
        for(int i=0;i<3;i++){var symbol=Group("Matching cue "+i,cue);Glyph("Cue",symbol,Vector3.zero,i,.12f,cyan);controller.cueGlyphs[i]=symbol.gameObject;symbol.gameObject.SetActive(false);}
        Label("Courtyard title",root,new Vector3(0,4.85f,13.2f),"COURTYARD OF LOST WORDS",.22f,new Vector2(6,.45f));
        var instruction=Group("Bow pedestal instruction",root);instruction.position=new Vector3(-1.45f,1.3f,.4f);instruction.rotation=Quaternion.Euler(0,20,0);
        Box("Instruction clay tablet",instruction,Vector3.zero,new Vector3(1.0f,.75f,.08f),lapis);
        Label("Bow controls",instruction,new Vector3(0,0,-.05f),"RESTORE 18 LOST WORDS\nVR  Left grip / Right pull\nPC  Hold + release left click\nR / B  Retry at the dais",.043f,new Vector2(.94f,.68f));
        Box("Bow pedestal",architecture,new Vector3(-.8f,.39f,.1f),new Vector3(.48f,.78f,.48f),stone,true);
        Box("Bow pedestal cap",architecture,new Vector3(-.8f,.81f,.1f),new Vector3(.6f,.08f,.6f),gold);
        Torch(new Vector3(-2.7f,0,-.25f),true);Torch(new Vector3(2.7f,0,-.25f),true);
        // Reuse the tested original rig and bow model, without transporting old trial components.
        var playerGroup=Object.Instantiate(oldXR.transform.parent.gameObject,root,false);playerGroup.name="08 Existing XR and desktop player";
        var xr=playerGroup.GetComponentInChildren<XROrigin>(true);xr.transform.SetPositionAndRotation(new Vector3(0,0,-.7f),Quaternion.identity);xr.Camera.transform.localPosition=Vector3.zero;xr.Camera.transform.localRotation=Quaternion.identity;xr.CameraFloorOffsetObject.transform.localPosition=new Vector3(0,1.65f,0);
        var bow=root.gameObject.AddComponent<ArcheryBow>();bow.Controller=controller;bow.PlayerCamera=xr.Camera;bow.LeftHand=xr.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Left Controller");bow.RightHand=xr.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Right Controller");bow.DesktopBody=xr.GetComponent<CharacterController>();bow.ShootingZone=zone;bow.DesktopXLimits=new Vector2(-6.6f,6.6f);bow.DesktopZLimits=new Vector2(-2.8f,15.1f);bow.DesktopBowOffset=new Vector3(-.45f,-.35f,1.05f);
        var bowModel=Object.Instantiate(oldBow.BowVisual.gameObject,root,false).transform;bowModel.position=new Vector3(-.8f,1.25f,.1f);bowModel.rotation=Quaternion.identity;
        bow.BowVisual=bowModel;bow.UpperStringEnd=bowModel.Find("Upper nock");bow.LowerStringEnd=bowModel.Find("Lower nock");bow.StringRestPoint=bowModel.Find("String centre");bow.PreviewArrow=bowModel.Find("Nocked arrow");bow.BowString=bowModel.GetComponentInChildren<LineRenderer>();
        bow.DrawStatus=Label("Pull strength",plaque,new Vector3(1.02f,.26f,-.095f),"0%",.055f,new Vector2(.4f,.2f));
        var camera=xr.Camera;camera.farClipPlane=100;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.018f,.032f,.065f);camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        var arrival=Group("Archery entry eye position",root).gameObject.AddComponent<PortalArrivalPoint>();arrival.arrivalId="ArcheryEntry";arrival.transform.position=new Vector3(0,1.65f,-.7f);
        var lighting=root.gameObject.AddComponent<MuseumSceneLighting>();lighting.museumPipeline=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(AssetDatabase.GUIDToAssetPath("d133d452174594239bbe168e81a0d40c"));lighting.enabled=false;lighting.enabled=true;
        LightAt("Cool moon above open court",new Vector3(-4,10,-2),Quaternion.Euler(42,-30,0),LightType.Directional,new Color(.43f,.61f,1),1.1f,30,true);
        LightAt("Language fragment light",new Vector3(0,2.3f,12.3f),Quaternion.identity,LightType.Point,new Color(.2f,.85f,.8f),3,5,false);
        RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.19f,.26f,.40f);RenderSettings.ambientEquatorColor=new Color(.14f,.19f,.23f);RenderSettings.ambientGroundColor=new Color(.09f,.08f,.08f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.009f;RenderSettings.fogColor=new Color(.024f,.044f,.08f);
        // Far silhouettes and sparse stars reinforce an open night courtyard.
        for(int tier=0;tier<4;tier++)Box("Distant Babel tower tier",architecture,new Vector3(-4.5f,7+tier*2.8f,30),new Vector3(12-tier*2,2.8f,8-tier),night);
        for(int i=0;i<50;i++)Shape("Night star",PrimitiveType.Quad,architecture,new Vector3(-30+(float)random.NextDouble()*60,10+(float)random.NextDouble()*22,45),Vector3.one*(.035f+(float)random.NextDouble()*.07f),cyan,false);
        var rewardComponent=root.gameObject.AddComponent<ArcheryCourtyardReward>();rewardComponent.controller=controller;rewardComponent.viewer=camera.transform;rewardComponent.pickupFloor=rear.GetComponent<Collider>();rewardComponent.rewardVisual=fragment;rewardComponent.sealedCage=cage.gameObject;
        var pickup=Label("Collect the restored language",shrine,new Vector3(0,2.65f,12.95f),"APPROACH THE FRAGMENT",.105f,new Vector2(3,.4f));rewardComponent.pickupPrompt=pickup.gameObject;pickup.gameObject.SetActive(false);
        var restored=Label("First readable words",shrine,new Vector3(0,2.6f,12.95f),"... YOU ... RESTORED ... VOICE ...\nRETURN TO THE GARDEN",.095f,new Vector2(3.6f,.65f));rewardComponent.restoredPrompt=restored.gameObject;restored.gameObject.SetActive(false);
        var returnPortal=CreateReturn(root);rewardComponent.returnPortal=returnPortal;
        // Architectural decoration is combined per material; collision remains on the few structural shapes.
        Batch(architecture);Batch(plants);Batch(details);
        foreach(var t in controller.targets){Batch(t.visual);Batch(t.sealVisual.transform);}Batch(cage);foreach(var g in controller.cueGlyphs)Batch(g.transform);
        AssetDatabase.SaveAssets();EditorSceneManager.CloseScene(old,true);
        if(!EditorSceneManager.SaveScene(scene,Path))throw new Exception("Scene save failed.");
        var build=EditorBuildSettings.scenes.ToList();if(!build.Any(s=>s.path==Path)){build.Add(new EditorBuildSettingsScene(Path,true));EditorBuildSettings.scenes=build.ToArray();}
        Selection.activeGameObject=root.gameObject;var sv=SceneView.lastActiveSceneView;if(sv!=null){sv.sceneLighting=true;sv.LookAt(new Vector3(0,2,7),Quaternion.Euler(22,-23,0),18,false,true);}
        return new{scene=Path,backup,rounds=3,targets=18,renderers=root.GetComponentsInChildren<Renderer>(true).Length,colliders=root.GetComponentsInChildren<Collider>(true).Length};
    }
    public static object Polish()
    {
        if(EditorApplication.isPlaying)throw new Exception("Edit Mode required");
        var scene=SceneManager.GetActiveScene();if(scene.path!=Path)throw new Exception("Open courtyard");if(scene.isDirty)EditorSceneManager.SaveScene(scene,AssetDatabase.GenerateUniqueAssetPath("Design/Babel_Blockout/ArcheryTrial/BeforeCourtyard/BeforePolish.unity"),true);
        var c=Object.FindAnyObjectByType<ArcheryTrialController>();
        c.targets[13].transform.localPosition=new Vector3(0,1.2f,4);c.targets[16].transform.localPosition=new Vector3(0,3.2f,8);
        foreach(var t in c.targets){Batch(t.visual);Batch(t.sealVisual.transform);}
        var reward=Object.FindAnyObjectByType<ArcheryCourtyardReward>();Batch(reward.sealedCage.transform);
        foreach(var g in c.cueGlyphs)Batch(g.transform);
        var distant=AssetDatabase.LoadAssetAtPath<Material>(F+"Materials/Night silhouette.mat");
        distant.shader=Shader.Find("Universal Render Pipeline/Unlit");distant.SetColor("_BaseColor",new Color(.018f,.028f,.052f));EditorUtility.SetDirty(distant);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return new{renderers=scene.GetRootGameObjects().Sum(g=>g.GetComponentsInChildren<Renderer>(true).Length),fixedOverlappingTargets=true};
    }
    public static object WaterAndCue()
    {
        if(EditorApplication.isPlaying)throw new Exception("Edit Mode required");var scene=SceneManager.GetActiveScene();
        if(scene.path!=Path)throw new Exception("Open courtyard");
        var shader=Shader.Find("Babel/Flowing Garden Water");if(shader==null||ShaderUtil.ShaderHasError(shader))throw new Exception("Existing garden water shader unavailable");
        var waterPath=F+"Materials/Courtyard rippling water.mat";
        var waterMat=AssetDatabase.LoadAssetAtPath<Material>(waterPath);
        if(waterMat==null){waterMat=new Material(shader){name="Courtyard rippling water"};AssetDatabase.CreateAsset(waterMat,waterPath);}
        waterMat.SetFloat("_Vertical",0);waterMat.SetFloat("_FlowSpeed",.65f);waterMat.SetColor("_BaseColor",new Color(.02f,.12f,.16f,.85f));waterMat.SetColor("_FoamColor",new Color(.15f,.38f,.40f));EditorUtility.SetDirty(waterMat);
        var surfaces=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true));
        foreach(var renderer in surfaces)
        {
            if(renderer.name=="Quiet moonlit water")renderer.sharedMaterial=waterMat;
            else if(renderer.name=="Garden trickle"&&renderer.sharedMaterial!=null)
            {var mat=renderer.sharedMaterial;mat.shader=shader;mat.SetFloat("_Vertical",1);mat.SetFloat("_FlowSpeed",.75f);mat.SetColor("_BaseColor",new Color(.08f,.25f,.3f,.5f));mat.SetColor("_FoamColor",new Color(.35f,.55f,.60f));EditorUtility.SetDirty(mat);}
        }
        var c=Object.FindAnyObjectByType<ArcheryTrialController>();
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset");
        if(c.cueGlyphRoot.Find("Matching instruction")==null)Label("Matching instruction",c.cueGlyphRoot,new Vector3(0,-.23f,0),"MATCH THIS GLYPH",.04f,new Vector2(1.4f,.18f));
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Animated pool and falling water reused from the garden shader; matching cue labelled.";
    }
    static TrialDoorPortal CreateReturn(Transform parent)
    {
        var portalRoot=Group("09 Return to the hanging gardens",parent);portalRoot.position=new Vector3(4.8f,1.5f,13.3f);
        Arch("Return arch",architecture,new Vector3(4.8f,0,13.3f),2.15f,3.4f,.5f,pale,0,false);
        var portal=portalRoot.gameObject.AddComponent<TrialDoorPortal>();portal.opening=new Vector2(2.1f,2.9f);portal.destinationScene="Assets/Scenes/02_Village_Blockout.unity";portal.destinationArrivalId=TrialProgress.A2ReturnArrivalId;portal.fadeShader=Shader.Find("BabelBlockout/Portal Fade");
        var seal=Box("Return seal",portalRoot,Vector3.zero,new Vector3(2.05f,2.9f,.12f),lapis,true);portal.sealVisual=seal;portal.sealBlocker=seal.GetComponent<Collider>();portal.sealRenderer=seal.GetComponent<Renderer>();
        var effects=Group("Awakened return outline",portalRoot);portal.activeEffects=effects.gameObject;
        foreach(int s in new[]{-1,1})Box("Cyan gate edge",effects,new Vector3(s*1.04f,0,-.08f),new Vector3(.045f,2.9f,.05f),cyan);
        Box("Cyan gate crown",effects,new Vector3(0,1.47f,-.08f),new Vector3(2.1f,.045f,.05f),cyan);
        Label("Return sign",portalRoot,new Vector3(0,1.85f,-.1f),"RETURN TO THE GARDEN",.10f,new Vector2(2.5f,.3f));portal.SetState(false,false);return portal;
    }
    static Transform Group(string n,Transform parent){var g=new GameObject(n);g.transform.SetParent(parent,false);return g.transform;}
    static Material Mat(string n,string hex,float metallic=0,float emission=0){ColorUtility.TryParseHtmlString("#"+hex,out var color);var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=n};m.color=color;m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",.15f);m.enableInstancing=true;if(emission>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*emission);}AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(F+"Materials/"+n+".mat"));return m;}
    static GameObject Shape(string n,PrimitiveType type,Transform parent,Vector3 p,Vector3 s,Material m,bool collide=false){var g=GameObject.CreatePrimitive(type);g.name=n;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=m;if(!collide)Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
    static GameObject Box(string n,Transform parent,Vector3 p,Vector3 s,Material m,bool collide=false)=>Shape(n,PrimitiveType.Cube,parent,p,s,m,collide);
    static void ColliderBox(string n,Transform parent,Vector3 p,Vector3 s){var t=Group(n,parent);t.localPosition=p;t.gameObject.layer=2;var c=t.gameObject.AddComponent<BoxCollider>();c.size=s;}
    static GameObject Disk(string n,Transform parent,Vector3 p,float r,float thickness,Material m,Quaternion rot){var d=Shape(n,PrimitiveType.Cylinder,parent,p,new Vector3(r*2,thickness,r*2),m);d.transform.localRotation=rot;return d;}
    static GameObject Beam(string n,Transform parent,Vector3 a,Vector3 b,float width,Material m){var g=Box(n,parent,(a+b)/2,new Vector3(width,(b-a).magnitude,width),m);g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);return g;}
    static void Ring(string n,Transform parent,Vector3 center,float radius,float width,Material mat,bool horizontal,int sides=32){for(int i=0;i<sides;i++){float a=i*2*Mathf.PI/sides,b=(i+1)*2*Mathf.PI/sides;Vector3 p=horizontal?new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)):new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);Vector3 q=horizontal?new Vector3(Mathf.Cos(b),0,Mathf.Sin(b)):new Vector3(Mathf.Cos(b),Mathf.Sin(b),0);Beam(n,parent,center+p*radius,center+q*radius,width,mat);}}
    static void Glyph(string n,Transform parent,Vector3 center,int glyph,float size,Material mat){var t=Group(n,parent);t.localPosition=center;if(glyph==0){Beam("Stem",t,new Vector3(0,-size,0),Vector3.zero,.055f,mat);Beam("Left fork",t,Vector3.zero,new Vector3(-size,size,0),.055f,mat);Beam("Right fork",t,Vector3.zero,new Vector3(size,size,0),.055f,mat);}else if(glyph==1){for(int k=-1;k<=1;k++)Beam("Inscribed stroke",t,new Vector3(-size,k*size*.65f,0),new Vector3(size,k*size*.65f,0),.055f,mat);}else Ring("Ring glyph",t,Vector3.zero,size,.055f,mat,false,20);}
    static TMP_Text Label(string n,Transform parent,Vector3 p,string text,float size,Vector2 bounds){var go=Group(n,parent).gameObject;go.transform.localPosition=p;var t=go.AddComponent<TextMeshPro>();t.font=font;t.text=text;t.fontSize=size*10;t.color=new Color(.85f,.80f,.64f);t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=bounds;t.textWrappingMode=TextWrappingModes.NoWrap;return t;}
    static void Arch(string n,Transform parent,Vector3 p,float width,float height,float depth,Material mat,float yaw,bool broken)
    {
        var t=Group(n,parent);t.localPosition=p;t.localRotation=Quaternion.Euler(0,yaw,0);float r=width/2,spring=height-r;
        foreach(int s in new[]{-1,1}){Box("Square pier",t,new Vector3(s*(r+.16f),spring/2,0),new Vector3(.32f,spring,depth),mat,true);Box("Carved capital",t,new Vector3(s*(r+.16f),spring,0),new Vector3(.52f,.22f,depth+.12f),gold);}
        for(int i=0;i<18;i++)
        {
            if(broken&&i>5&&i<10)continue;float a=(i+.5f)*Mathf.PI/18;var block=Box("Wedge arch stone",t,new Vector3(Mathf.Cos(a)*(r+.17f),spring+Mathf.Sin(a)*(r+.17f),0),new Vector3(.25f,.37f,depth),i%5==0?gold:mat);block.transform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);
        }
    }
    static void Foliage(Vector3 p,float spread,int count){for(int i=0;i<count;i++){float a=(float)random.NextDouble()*Mathf.PI*2;var g=Shape("Sculpted garden leaf",PrimitiveType.Sphere,plants,p+new Vector3(Mathf.Cos(a)*spread*.45f,(float)random.NextDouble()*.35f,Mathf.Sin(a)*spread*.45f),new Vector3(.17f,.05f,spread*.7f),i%3==0?leafLight:leaf);g.transform.localRotation=Quaternion.Euler(-20,a*Mathf.Rad2Deg,20);}}
    static void HangingVine(Vector3 p,float length){for(int i=0;i<9;i++){var q=p+new Vector3(Mathf.Sin(i*.7f)*.1f,-i*length/9,Mathf.Cos(i*.4f)*.08f);if(i<8)Beam("Trailing vine",plants,q,q+Vector3.down*length/9,.025f,leaf);var l=Shape("Ivy leaf",PrimitiveType.Sphere,plants,q+new Vector3(i%2==0?.10f:-.10f,0,0),new Vector3(.26f,.09f,.15f),i%3==0?leafLight:leaf);l.transform.localRotation=Quaternion.Euler(0,i*40,25);}}
    static void Torch(Vector3 p,bool light){Box("Torch sandstone pedestal",details,p+new Vector3(0,.6f,0),new Vector3(.28f,1.2f,.28f),pale);Disk("Brazier cup",details,p+new Vector3(0,1.25f,0),.24f,.10f,gold,Quaternion.identity);var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/BabelBlockout/Village/EntranceGuidance/Meshes/Stair torch tapered flame.asset");var flame=Group("Warm living flame",details);flame.position=p+new Vector3(0,1.34f,0);flame.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;flame.gameObject.AddComponent<MeshRenderer>().sharedMaterial=fire;if(light)LightAt("Amber fire pool",p+new Vector3(0,1.8f,0),Quaternion.identity,LightType.Point,new Color(1,.51f,.19f),6,5.5f,false);}
    static void LightAt(string n,Vector3 p,Quaternion rotation,LightType type,Color color,float intensity,float range,bool shadow){var l=Group(n,root).gameObject.AddComponent<Light>();l.transform.position=p;l.transform.rotation=rotation;l.type=type;l.color=color;l.intensity=intensity;l.range=range;l.shadows=shadow?LightShadows.Soft:LightShadows.None;}
    static void Batch(Transform group)
    {
        var filters=group.GetComponentsInChildren<MeshFilter>();
        foreach(var set in filters.Where(f=>f.sharedMesh!=null&&f.GetComponent<MeshRenderer>()!=null).GroupBy(f=>f.GetComponent<MeshRenderer>().sharedMaterial))
        {
            if(set.Key==null)continue;var items=set.ToArray();if(items.Length<2)continue;
            var combines=items.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=group.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray();
            var mesh=new Mesh{name="Courtyard "+set.Key.name,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(combines,true,true);mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(F+"Meshes/Combined_"+(assetId++)+".asset"));
            var holder=Group("Combined "+set.Key.name,group);holder.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;holder.gameObject.AddComponent<MeshRenderer>().sharedMaterial=set.Key;
            foreach(var f in items){Object.DestroyImmediate(f.GetComponent<MeshRenderer>());Object.DestroyImmediate(f);}
        }
    }
}
