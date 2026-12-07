using System;
using System.IO;
using System.Linq;
using ArcheryTrial;
using BabelBlockout;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using Object = UnityEngine.Object;

// Additive construction from the existing XR rig; refuses to overwrite any scene.
public static class BuildArcheryTrial
{
    const string ScenePath = "Assets/Scenes/04_Archery_Trial.unity";
    const string Folder = "Assets/ArcheryTrial/";
    static Material stone, floor, ink, gold, teal, ivory, red, unlitGold;
    static TMP_FontAsset font;
    public static object Main()
    {
        if (EditorApplication.isPlaying || File.Exists(ScenePath)) throw new Exception("Requires Edit Mode and a new scene path.");
        for (int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isDirty) throw new Exception("Unsaved scene preserved; save it before building.");
        var source=SceneManager.GetActiveScene();
        var sourceXR=source.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<XROrigin>(true)).Single();
        Directory.CreateDirectory(Folder+"Materials");
        AssetDatabase.Refresh();
        stone=Mat("Warm limestone", "665A48"); floor=Mat("Sandstone floor", "8C7A61"); ink=Mat("Midnight teal", "142D32");
        gold=Mat("Antique brass", "B98B46", .5f); teal=Mat("Lit jade", "39B7A8",0,1.5f);
        ivory=Mat("Parchment", "E9DEC0"); red=Mat("Ochre bullseye", "B95336"); unlitGold=Mat("Luminous brass", "F1BE63",0,1.6f);
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive); SceneManager.SetActiveScene(scene);
        var root=Group("04 ARCHERY | Trial gallery",null); var room=Group("01 Limestone chamber",root);
        Box("Floor",room,new Vector3(0,-.15f,5),new Vector3(9,.3f,16),floor);
        Box("Ceiling",room,new Vector3(0,4.9f,5),new Vector3(9,.3f,16),stone);
        Box("Entrance wall",room,new Vector3(0,2.4f,-3),new Vector3(9,4.8f,.3f),stone);
        Box("Rear wall",room,new Vector3(0,2.4f,13),new Vector3(9,4.8f,.3f),stone);
        foreach(int side in new[]{-1,1})
        {
            Box("Gallery wall",room,new Vector3(side*4.5f,2.4f,5),new Vector3(.3f,4.8f,16),stone);
            Box("Dado",room,new Vector3(side*4.3f,.6f,5),new Vector3(.15f,1.2f,15.8f),ink);
            Box("Brass dado edge",room,new Vector3(side*4.2f,1.22f,5),new Vector3(.04f,.035f,15.8f),gold,false);
            for(int k=0;k<5;k++)
            {
                float z=-1.5f+k*3;
                Box("Gallery pilaster",room,new Vector3(side*4.15f,2.4f,z),new Vector3(.35f,4.8f,.4f),floor);
                Box("Pilaster crown",room,new Vector3(side*4.08f,4.45f,z),new Vector3(.5f,.2f,.6f),gold);
            }
        }
        for(int z=-2;z<13;z+=2) Box("Floor joint",room,new Vector3(0,.006f,z),new Vector3(8.8f,.008f,.016f),stone,false);
        for(int x=-4;x<=4;x+=2) Box("Floor joint",room,new Vector3(x,.007f,5),new Vector3(.016f,.008f,15.8f),stone,false);
        var controller=root.gameObject.AddComponent<ArcheryTrialController>();
        var shot=Group("Shooting origin",root); shot.position=new Vector3(0,1.5f,.4f); controller.shootingOrigin=shot;
        var stage=Group("02 Shooting station",root);
        Box("Stand within brass outline",stage,new Vector3(0,.018f,-.25f),new Vector3(3.8f,.025f,2.6f),ink,false);
        foreach(float x in new[]{-1.9f,1.9f}) Box("Shooting boundary",stage,new Vector3(x,.036f,-.25f),new Vector3(.035f,.025f,2.6f),unlitGold,false);
        foreach(float z in new[]{-1.55f,1.05f}) Box("Shooting boundary",stage,new Vector3(0,.036f,z),new Vector3(3.8f,.025f,.035f),unlitGold,false);
        var zone=Group("Shooting zone | trigger only",stage).gameObject.AddComponent<BoxCollider>(); zone.isTrigger=true; zone.center=new Vector3(0,1.5f,-.25f); zone.size=new Vector3(4,3,3);
        Box("Bow display plinth",stage,new Vector3(-.85f,.4f,.45f),new Vector3(.5f,.8f,.45f),stone);
        Box("Bow display cap",stage,new Vector3(-.85f,.82f,.45f),new Vector3(.58f,.06f,.5f),gold);
        var range=Group("03 Three fixed targets",root);
        controller.targets=new ArcheryTarget[3]; controller.lampRenderers=new Renderer[3];
        for(int i=0;i<3;i++)
        {
            float x=(i-1)*1.8f,z=3+i*2;
            var target=Group("Target "+(i+1)+" | "+z+"m",range);target.position=new Vector3(x,1.55f,z);
            var t=target.gameObject.AddComponent<ArcheryTarget>();t.radius=.55f;t.bullseyeRadius=.13f;t.face=target;controller.targets[i]=t;
            Disk("Target body",target,Vector3.zero,.55f,.065f,ivory,true);
            Disk("Outer ink ring",target,new Vector3(0,0,-.067f),.45f,.006f,ink,false);
            Disk("Middle ivory ring",target,new Vector3(0,0,-.075f),.34f,.006f,ivory,false);
            Disk("Inner brass ring",target,new Vector3(0,0,-.083f),.24f,.006f,gold,false);
            Disk("Bullseye",target,new Vector3(0,0,-.091f),.13f,.006f,red,false);
            Box("Target stand",range,new Vector3(x,.48f,z+.10f),new Vector3(.11f,.96f,.11f),gold);
            Box("Stand foot",range,new Vector3(x,.055f,z+.1f),new Vector3(.7f,.11f,.5f),ink);
            Box("Arrow backstop",range,new Vector3(x,1.6f,z+.4f),new Vector3(1.45f,2.6f,.12f),ink);
            t.feedbackRenderer=Box("Backstop progress header",range,new Vector3(x,2.92f,z+.39f),new Vector3(1.49f,.055f,.16f),gold).GetComponent<Renderer>(); t.idleMaterial=ink; t.activeMaterial=unlitGold; t.completedMaterial=teal;
            Label("Distance",range,new Vector3(x,2.6f,z+.31f),(i+1).ToString("00")+"   /   "+z+" M",.22f,new Vector2(1.3f,.4f));
            LightAt("Target wash",root,new Vector3(x,3.6f,z-1),new Vector3(45,0,0),LightType.Spot,new Color(1,.79f,.52f),6,7,60);
        }
        var exit=Group("04 Completion gate",root);
        Box("Gate left wall",exit,new Vector3(-2.9f,2.4f,10),new Vector3(3.2f,4.8f,.3f),ink);
        Box("Gate right wall",exit,new Vector3(2.9f,2.4f,10),new Vector3(3.2f,4.8f,.3f),ink);
        Box("Gate lintel",exit,new Vector3(0,4.05f,10),new Vector3(2.7f,1.5f,.3f),ink);
        var door=Group("Gate | lifts on completion",exit);door.position=new Vector3(0,1.55f,10);
        Box("Gate panel",door,Vector3.zero,new Vector3(2.6f,3.1f,.22f),stone);
        for(int i=-1;i<=1;i++) Box("Gate brass inlay",door,new Vector3(i*.65f,0,-.13f),new Vector3(.035f,2.8f,.025f),gold,false);
        controller.door=door;controller.doorOpenOffset=new Vector3(0,3.3f,0);
        for(int i=0;i<3;i++) controller.lampRenderers[i]=Disk("Progress seal "+(i+1),exit,new Vector3((i-1)*.6f,3.7f,9.78f),.18f,.04f,ink,false).GetComponent<Renderer>();
        controller.lampOffMaterial=ink;controller.lampOnMaterial=teal;controller.arrowMaterial=gold;
        Box("Relic pedestal",exit,new Vector3(0,.5f,11.6f),new Vector3(.8f,1,.8f),stone);
        var reward=Box("Memory fragment | reward",exit,new Vector3(0,1.35f,11.6f),new Vector3(.23f,.45f,.23f),teal,false);reward.transform.localRotation=Quaternion.Euler(20,45,15);controller.reward=reward;reward.SetActive(false);
        Label("Gallery heading",root,new Vector3(0,4.3f,9.75f),"THE ARCHER'S GALLERY",.38f,new Vector2(7,.7f));
        Label("Gallery subtitle",root,new Vector3(0,3.05f,9.75f),"THREE MARKS  /  ONE MEMORY",.17f,new Vector2(5,.4f));
        var board=Group("05 Instructions and score",root);board.position=new Vector3(0,.68f,2.05f);
        Box("Score panel",board,Vector3.zero,new Vector3(3.0f,.55f,.06f),ink,false);
        controller.statusText=Label("Live score",board,new Vector3(0,0,-.045f),"TARGET 1 / 3\nSHOTS 0   ACCURACY 0%   BULLSEYES 0",.085f,new Vector2(2.9f,.5f));
        var instructions=Group("Instructions plaque",root);instructions.position=new Vector3(-2.6f,1.55f,.5f);instructions.rotation=Quaternion.Euler(0,28,0);
        Box("Instruction backing",instructions,Vector3.zero,new Vector3(1.6f,1.35f,.06f),ink,false);
        Label("Instructions",instructions,new Vector3(0,0,-.04f),"ARCHERY TRIAL\n\nHit 01 > 02 > 03\nUnlimited arrows / No timer\n\nVR  Left grip: hold bow\nRight trigger: pull + release\nPC  Hold + release left click\nR / B: retry at the line",.095f,new Vector2(1.45f,1.25f));
        var players=Group("06 Existing XR and desktop input",root);
        var copy=Object.Instantiate(sourceXR.transform.parent.gameObject,players,false);
        foreach(var c in copy.GetComponentsInChildren<Camera>(true))if(!c.CompareTag("MainCamera"))Object.DestroyImmediate(c.gameObject);
        foreach(var fly in copy.GetComponentsInChildren<MuseumFlythrough>(true)) Object.DestroyImmediate(fly.gameObject);
        var xr=copy.GetComponentInChildren<XROrigin>(true);xr.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        xr.CameraFloorOffsetObject.transform.localPosition=new Vector3(0,1.65f,0);xr.Camera.transform.localPosition=Vector3.zero;xr.Camera.transform.localRotation=Quaternion.identity;
        foreach(var provider in xr.GetComponentsInChildren<LocomotionProvider>(true))
            if(provider.GetType().Name!="DynamicMoveProvider" && provider.GetType().Name!="SnapTurnProvider" && provider.GetType().Name!="GravityProvider") provider.enabled=false;
        DisableUnusedRays(xr);
        var cam=xr.Camera;cam.enabled=true;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.06f,.1f,.11f);cam.farClipPlane=35;cam.nearClipPlane=.05f;cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        var bow=root.gameObject.AddComponent<ArcheryBow>();bow.Controller=controller;bow.PlayerCamera=cam;bow.DesktopBody=xr.GetComponent<CharacterController>();
        bow.LeftHand=xr.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Left Controller");bow.RightHand=xr.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Right Controller");bow.ShootingZone=zone;bow.DesktopBowOffset=new Vector3(-.38f,-.35f,1.05f);
        var visual=Group("Bow | walnut and brass",stage);visual.position=new Vector3(-.85f,1.3f,.45f);bow.BowVisual=visual;
        Box("Grip",visual,Vector3.zero,new Vector3(.035f,.22f,.055f),ink,false);
        Vector3 previous=new Vector3(0,-.63f,-.08f);
        for(int i=1;i<=16;i++)
        {
            float y=-.63f+1.26f*i/16;float z=.19f*Mathf.Sin(Mathf.PI*i/16)-.08f;
            Vector3 p=new Vector3(0,y,z);var limb=Box("Recurved brass limb",visual,(previous+p)/2,new Vector3(.025f,Vector3.Distance(previous,p)+.004f,.025f),gold,false);
            limb.transform.localRotation=Quaternion.FromToRotation(Vector3.up,p-previous);previous=p;
        }
        bow.UpperStringEnd=Group("Upper nock",visual);bow.UpperStringEnd.localPosition=new Vector3(0,.63f,-.08f);
        bow.LowerStringEnd=Group("Lower nock",visual);bow.LowerStringEnd.localPosition=new Vector3(0,-.63f,-.08f);
        bow.StringRestPoint=Group("String centre",visual);bow.StringRestPoint.localPosition=new Vector3(0,0,-.08f);
        var stringLine=Group("Bowstring",visual).gameObject.AddComponent<LineRenderer>();stringLine.sharedMaterial=ivory;stringLine.startWidth=stringLine.endWidth=.004f;stringLine.useWorldSpace=true;stringLine.positionCount=3;
        stringLine.SetPositions(new[]{bow.UpperStringEnd.position,bow.StringRestPoint.position,bow.LowerStringEnd.position});bow.BowString=stringLine;
        var preview=Group("Nocked arrow",visual);Box("Shaft",preview,new Vector3(0,0,.3f),new Vector3(.012f,.012f,.6f),gold,false);bow.PreviewArrow=preview;preview.gameObject.SetActive(false);
        bow.DrawStatus=Label("Draw feedback",root,new Vector3(1.05f,.95f,2.0f),"",.065f,new Vector2(.6f,.25f));
        RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.48f,.51f,.51f);RenderSettings.ambientEquatorColor=new Color(.32f,.3f,.25f);RenderSettings.ambientGroundColor=new Color(.15f,.13f,.1f);RenderSettings.fog=false;
        for(int k=0;k<4;k++)
        {
            float z=k*3;
            Box("Ceiling brass rail",room,new Vector3(0,4.72f,z),new Vector3(8.5f,.12f,.16f),gold,false);
            LightAt("Warm gallery pool",root,new Vector3(0,4.25f,z),Vector3.zero,LightType.Point,new Color(1,.82f,.6f),2.8f,7,90);
        }
        controller.hitClip=AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+"Audio/TargetHit.wav");
        PlaceProgressLamps(controller);
        AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new Exception("Save failed");EditorSceneManager.CloseScene(source,true);
        Selection.activeGameObject=root.gameObject;SceneView.lastActiveSceneView?.LookAt(new Vector3(0,1.5f,5),Quaternion.Euler(15,-20,0),12);
        return new{scene=ScenePath,targets=controller.targets.Length,camera=cam.transform.position.ToString(),objects=root.GetComponentsInChildren<Transform>(true).Length};
    }
    public static object Polish()
    {
        if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Open the archery scene in Edit Mode.");
        var controller=Object.FindAnyObjectByType<ArcheryTrialController>();
        var board=controller.statusText.transform.parent; board.position=new Vector3(0,.68f,2.05f);
        board.Find("Score panel").localScale=new Vector3(3,.55f,.06f);
        controller.statusText.fontSize=.85f;controller.statusText.rectTransform.sizeDelta=new Vector2(2.9f,.5f);
        var bow=Object.FindAnyObjectByType<ArcheryBow>();bow.DesktopBowOffset=new Vector3(-.38f,-.35f,1.05f);bow.DrawStatus.transform.position=new Vector3(1.05f,.95f,2);bow.DrawStatus.fontSize=.65f;
        DisableUnusedRays(Object.FindAnyObjectByType<XROrigin>());PlaceProgressLamps(controller);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        return "Scoreboard lowered; inactive XR rays disabled; progress lights visible from shooting station.";
    }
    static void PlaceProgressLamps(ArcheryTrialController controller)
    {
        for(int i=0;i<controller.lampRenderers.Length;i++)
        {
            var lamp=controller.lampRenderers[i].transform;lamp.position=new Vector3((i-1)*.23f,1.10f,2.0f);lamp.localScale=new Vector3(.12f,.015f,.12f);
        }
    }
    static void DisableUnusedRays(XROrigin xr)
    {
        foreach(var behaviour in xr.GetComponentsInChildren<Behaviour>(true))
            if(behaviour is UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor || behaviour.GetType().Name=="CurveVisualController" || behaviour.GetType().Name=="XRInteractorLineVisual")behaviour.enabled=false;
        foreach(var line in xr.GetComponentsInChildren<LineRenderer>(true))line.enabled=false;
    }
    static Transform Group(string name,Transform parent){var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
    static Material Mat(string name,string hex,float metallic=0,float emission=0){ColorUtility.TryParseHtmlString("#"+hex,out var c);var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};m.color=c;m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",.25f);if(emission>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*emission);}AssetDatabase.CreateAsset(m,Folder+"Materials/"+name+".mat");return m;}
    static GameObject Box(string name,Transform parent,Vector3 pos,Vector3 size,Material mat,bool collide=true){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=mat;if(!collide)Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
    static GameObject Disk(string name,Transform parent,Vector3 pos,float radius,float depth,Material mat,bool collide){var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localRotation=Quaternion.Euler(90,0,0);g.transform.localScale=new Vector3(radius*2,depth,radius*2);g.GetComponent<Renderer>().sharedMaterial=mat;Object.DestroyImmediate(g.GetComponent<Collider>());if(collide){var c=g.AddComponent<MeshCollider>();c.sharedMesh=g.GetComponent<MeshFilter>().sharedMesh;}return g;}
    static TMP_Text Label(string name,Transform parent,Vector3 pos,string text,float size,Vector2 bounds){var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=pos;var t=go.AddComponent<TextMeshPro>();t.font=font;t.text=text;t.fontSize=size*10;t.color=new Color(.94f,.85f,.66f);t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=bounds;t.textWrappingMode=TextWrappingModes.NoWrap;return t;}
    static void LightAt(string name,Transform parent,Vector3 pos,Vector3 angles,LightType type,Color color,float intensity,float range,float angle){var l=Group(name,parent).gameObject.AddComponent<Light>();l.transform.localPosition=pos;l.transform.localRotation=Quaternion.Euler(angles);l.type=type;l.color=color;l.intensity=intensity;l.range=range;l.spotAngle=angle;l.shadows=LightShadows.None;}
}
