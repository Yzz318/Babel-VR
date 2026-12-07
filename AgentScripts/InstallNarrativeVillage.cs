using System; using System.IO; using System.Linq; using BabelBlockout; using BabelBlockout.Narrative; using ArcheryTrial; using PaperStage; using TMPro; using Unity.XR.CoreUtils; using UnityEngine; using UnityEngine.SceneManagement; using UnityEngine.Events; using UnityEngine.Rendering; using UnityEngine.XR.Interaction.Toolkit.Interactables; using UnityEngine.XR.Interaction.Toolkit.Interactors; using UnityEditor; using UnityEditor.Events; using UnityEditor.SceneManagement; using Object=UnityEngine.Object;
public static class InstallNarrativeVillage
{
 const string Folder="Assets/BabelBlockout/Narrative/";
 static Material gold,ink,teal,paper;static TMP_FontAsset font;
 static void Init(){Directory.CreateDirectory(Folder+"Materials");Directory.CreateDirectory(Folder+"Prefabs");AssetDatabase.Refresh();gold=Mat("Guide gold",new Color(.9f,.6f,.22f));ink=Mat("Guide ink",new Color(.025f,.055f,.08f));teal=Mat("Fragment teal",new Color(.25f,.85f,.76f),true);paper=Mat("Guide paper",new Color(.85f,.72f,.48f));font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset");}
 static Material Mat(string n,Color c,bool glow=false){string p=Folder+"Materials/"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m!=null)return m;m=new Material(Shader.Find(glow?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit")){name=n};m.SetColor("_BaseColor",c);m.SetFloat("_Cull",0);AssetDatabase.CreateAsset(m,p);return m;}
 static Transform Group(string n,Transform parent,Vector3 p){var t=new GameObject(n).transform;t.SetParent(parent,false);t.localPosition=p;return t;}
 static GameObject Box(string n,Transform p,Vector3 v,Vector3 s,Material m,bool collider=true){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=v;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=m;if(!collider)Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
 static TextMeshPro Label(string n,Transform p,Vector3 v,string text,float size,Vector2 area){var t=Group(n,p,v).gameObject.AddComponent<TextMeshPro>();t.font=font;t.fontSize=size*2.2f;t.color=new Color(.8f,.95f,.88f);t.text=text;t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=area;t.textWrappingMode=TextWrappingModes.Normal;return t;}
 static NarrativeAction Button(string title,Transform parent,Vector3 pos,UnityAction action,float width=.95f){var root=Group(title,parent,pos);Box("Tablet",root,Vector3.zero,new Vector3(width,.26f,.09f),gold);var txt=Label("Label",root,new Vector3(0,0,-.055f),title,.22f,new Vector2(width-.04f,.24f));txt.color=Color.black;root.gameObject.AddComponent<XRSimpleInteractable>();var button=root.gameObject.AddComponent<NarrativeAction>();UnityEventTools.AddPersistentListener(button.onPressed,action);return button;}
 static T[] All<T>(Scene scene)where T:Component=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
 public static object Main()
 {
 if(EditorApplication.isPlaying)throw new Exception("Edit Mode required");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Unsaved changes preserved");Init();
 var s=SceneManager.GetActiveScene();if(s.path!="Assets/Scenes/02_Village_Blockout.unity")throw new Exception("Open village first");
 if(s.GetRootGameObjects().Any(g=>g.name=="Narrative | four fragments"))return "Already installed; use a targeted repair";
 var root=Group("Narrative | four fragments",null,Vector3.zero);var sequence=All<TrialPortalSequence>(s).Single();var xr=All<XROrigin>(s).Single();var viewer=xr.Camera.transform;
 var legacy=All<ArcheryNpcWordReveal>(s).Single();var old=legacy.gameObject;var bubble=legacy.dialogueGroup;Object.DestroyImmediate(legacy);Object.DestroyImmediate(old.GetComponent<PaperNpcFacePlayer>());Object.DestroyImmediate(bubble);
 old.name="Original paper guide visual";old.transform.SetParent(root,false);old.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
 PrefabUtility.SaveAsPrefabAsset(old,Folder+"Prefabs/OriginalPaperGuide.prefab");
 var actorRoot=Group("Paper guide | single narrative actor",root,new Vector3(-1.65f,.055f,-18.3f));old.transform.SetParent(actorRoot,false);old.transform.localPosition=Vector3.zero;
 var actor=actorRoot.gameObject.AddComponent<NpcGuideController>();actor.viewer=viewer;actor.visual=old.transform;
 actor.leftArm=Group("Left paper arm pivot",old.transform,new Vector3(-.4f,1.05f,-.08f));actor.rightArm=Group("Right paper arm pivot",old.transform,new Vector3(.4f,1.05f,-.08f));
 foreach(var arm in new[]{actor.leftArm,actor.rightArm}){Box("Folded sleeve",arm,new Vector3(0,-.23f,0),new Vector3(.12f,.46f,.035f),paper,false);Box("Paper hand",arm,new Vector3(0,-.48f,0),new Vector3(.17f,.14f,.04f),gold,false);}
 var routeRoot=Group("Guide route | checked plaza path",root,Vector3.zero);actor.route=new[]{Group("Path 1",routeRoot,new Vector3(-1.65f,.055f,-12.8f)),Group("Pool stop",routeRoot,new Vector3(-1.65f,.055f,-7.2f))};
 var pickupRoot=Group("Pool_01 | near shore",root,new Vector3(-.45f,1.35f,-5.48f));
 Box("Near shore pedestal",root,new Vector3(-.45f,.95f,-5.48f),new Vector3(.35f,.45f,.35f),gold,false);
 var shard=Box("First language fragment",pickupRoot,Vector3.zero,new Vector3(.20f,.36f,.09f),teal,false);shard.transform.localRotation=Quaternion.Euler(0,30,25);
 var pool=pickupRoot.gameObject.AddComponent<FragmentPickup>();pool.kind=PickupKind.Pool;pool.viewer=viewer;pool.visual=shard.transform;pool.radius=1.6f;
 pool.safeFloors=All<Collider>(s).Where(c=>c.name=="Central civic plaza"||c.name=="Expanded village ground"||c.name=="Broad circular plinth"||c.name=="Stepped stone base").ToArray();if(pool.safeFloors.Length==0)throw new Exception("No safe pool floor");
 pool.prompt=Label("Pickup guidance",root,new Vector3(-.45f,1.95f,-5.50f),"",.35f,new Vector2(2.9f,.6f));
 pool.sound=pickupRoot.gameObject.AddComponent<AudioSource>();pool.sound.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ArcheryTrial/Audio/TargetHit.wav");pool.sound.playOnAwake=false;pool.sound.spatialBlend=1;
 var bubbleRoot=Group("Shared dialogue | one writer",actorRoot,new Vector3(0,2.5f,-.1f));Box("Ink subtitle backing",bubbleRoot,Vector3.zero,new Vector3(3.8f,1.25f,.035f),ink,false);
 var d=actorRoot.gameObject.AddComponent<DialoguePresenter>();d.viewer=viewer;d.speaker=actorRoot;d.actor=actor;d.bubble=bubbleRoot.gameObject;d.subtitle=Label("Known words",bubbleRoot,new Vector3(0,.19f,-.04f),"",.42f,new Vector2(3.55f,.76f));d.controls=Label("Readable controls",bubbleRoot,new Vector3(0,-.26f,-.04f),"",.19f,new Vector2(3.5f,.28f));
 d.nextButton=Button("NEXT",bubbleRoot,new Vector3(-.61f,-.52f,-.07f),d.Next).gameObject;d.skipButton=Button("SKIP STORY",bubbleRoot,new Vector3(.61f,-.52f,-.07f),d.SkipTruth,1.15f).gameObject;
 var director=root.gameObject.AddComponent<NarrativeDirector>();director.viewer=viewer;director.actor=actor;director.dialogue=d;director.trials=sequence;director.poolTarget=pickupRoot;
 director.objective=Label("Current objective",root,new Vector3(-1.7f,1.35f,-16.9f),"",.3f,new Vector2(3.3f,.8f));
 Button("REPLAY / HINT",bubbleRoot,new Vector3(0,-.84f,0),director.Replay,1.5f);
 director.targetBeacon=Box("Objective diamond | pulse hint",root,Vector3.zero,new Vector3(.12f,.12f,.05f),teal,false);director.targetBeacon.transform.rotation=Quaternion.Euler(0,0,45);
 director.hintSound=root.gameObject.AddComponent<AudioSource>();director.hintSound.clip=pool.sound.clip;director.hintSound.playOnAwake=false;director.hintSound.volume=.3f;director.hintSound.spatialBlend=1;
 director.fragmentSound=root.gameObject.AddComponent<AudioSource>();director.fragmentSound.clip=pool.sound.clip;director.fragmentSound.playOnAwake=false;director.fragmentSound.volume=.4f; // pool sound is the pickup sound; avoid two simultaneous clips.
 director.fragmentSound=null;
 sequence.portals[2].destinationScene="Assets/Scenes/05_Symbol_Trial.unity";sequence.portals[2].destinationArrivalId="SymbolEntry";sequence.portals[2].fadeShader=sequence.portals[0].fadeShader;
 for(int i=0;i<6;i++){sequence.portals[i].SetState(false,false);sequence.portals[i].requiredGate=i<3?(NarrativeGate)(i+1):NarrativeGate.None;}
 var a3=Group("A3 Return | eye",root,sequence.portals[2].transform.TransformPoint(new Vector3(0,.12f,-2.2f)));a3.rotation=Quaternion.LookRotation(Vector3.right);a3.gameObject.AddComponent<PortalArrivalPoint>().arrivalId=TrialProgress.A3ReturnArrivalId;
 var gateRoot=Group("Central tower threshold | before existing arch",root,new Vector3(0,8.95f,18.4f));
 var gate=gateRoot.gameObject.AddComponent<TrialDoorPortal>();gate.requiredGate=NarrativeGate.Tower;gate.destinationScene="Assets/Scenes/06_Tower_Maze.unity";gate.destinationArrivalId="MazeEntry";gate.fadeShader=sequence.portals[0].fadeShader;gate.opening=new Vector2(3.3f,3.1f);
 gate.sealVisual=Box("Tower seal",gateRoot,Vector3.zero,new Vector3(3.3f,3.0f,.08f),ink);gate.sealBlocker=gate.sealVisual.GetComponent<Collider>();gate.activeEffects=Box("Tower unlocked lintel",gateRoot,new Vector3(0,1.5f,0),new Vector3(3.5f,.10f,.10f),teal,false);gate.SetState(false,false);
 var gateLogic=gateRoot.gameObject.AddComponent<NarrativeGateController>();gateLogic.viewer=viewer;gateLogic.sign=Label("Tower task",gateRoot,new Vector3(0,.35f,-.13f),"TOWER SEALED",.4f,new Vector2(3.2f,1.1f));director.towerTarget=gateRoot;
 Button("REPLAY STORY",gateRoot,new Vector3(1.95f,-.45f,-.65f),director.ReplayAtTower,1.6f);
 // Keep a return-stage actor position in scene data; runtime selects it before the fade lifts.
 var placement=root.gameObject.AddComponent<NarrativePlacement>();placement.actor=actor;placement.dialogue=d;placement.objective=director.objective;
 placement.afterA1=Group("Guide After A1",root,new Vector3(-18.15f,.055f,-8.4f));placement.afterA2=Group("Guide After A2",root,new Vector3(-18.25f,.055f,2.25f));placement.afterA3=Group("Guide After A3",root,new Vector3(-18.2f,.055f,13.9f));
 EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);AssetDatabase.SaveAssets();return new{scene=s.path,poolFloors=pool.safeFloors.Select(c=>c.name).ToArray(),guide="Original paper actor reused; legacy subtitle/face controllers removed",sixDoors=sequence.portals.Length};
 }
 public static object RepairPoolAndType()
 {
 Init();var s=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||s.path!="Assets/Scenes/02_Village_Blockout.unity")throw new Exception("Village Edit required");
 var basin=All<Transform>(s).Single(t=>t.name=="04 Central village basin");int replaced=0;
 foreach(var capsule in basin.GetComponentsInChildren<CapsuleCollider>(true)){var g=capsule.gameObject;var mesh=g.GetComponent<MeshFilter>();if(mesh==null)continue;Object.DestroyImmediate(capsule);g.AddComponent<MeshCollider>().sharedMesh=mesh.sharedMesh;replaced++;}
 var root=s.GetRootGameObjects().Single(g=>g.name=="Narrative | four fragments");foreach(var text in root.GetComponentsInChildren<TextMeshPro>(true)){if(text.name=="Known words")text.fontSize=1.12f;else if(text.name=="Readable controls")text.fontSize=.42f;else if(text.name=="Pickup guidance")text.fontSize=.77f;else if(text.name=="Label")text.fontSize=.65f;}
 var dialogue=All<DialoguePresenter>(s).Single();dialogue.bubble.transform.localPosition=new Vector3(0,2.5f,-.1f);
 var pickup=All<FragmentPickup>(s).Single();pickup.safeFloors=All<Collider>(s).Where(c=>c.name=="Central civic plaza"||c.name=="Broad circular plinth"||c.name=="Stepped stone base").ToArray();
 EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);return new{replaced,reason="Replace oversized nonuniform cylinder capsule volumes with their existing surface meshes; preserve visible basin"};
 }
 public static object Lava()
 {
 Init();var s=SceneManager.GetActiveScene();if(s.path!="Assets/Scenes/03_LavaPillar_Blockout.unity"||EditorApplication.isPlaying)throw new Exception("Open A1 Edit Mode");
 if(All<LavaPractice>(s).Length>0)return "Practice already installed";
 var root=Group("Narrative | safe entry practice",null,Vector3.zero);var practice=root.gameObject.AddComponent<LavaPractice>();practice.flight=All<LavaTrialFlight>(s).Single();
 practice.instruction=Label("Jump and glide practice",root,new Vector3(0,1.65f,2.6f),"",.36f,new Vector2(3.8f,1.1f));Box("Practice stone backing",root,new Vector3(0,1.65f,2.66f),new Vector3(4,1.3f,.06f),ink,false);
 // The wide existing entry slab is the safe practice floor. No change to the nine-pillar course.
 EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);return "Behavior-based jump/glide practice added on existing safe entry floor; flight tuning untouched";
 }
}
