using System;using System.IO;using System.Linq;using System.Collections.Generic;using BabelBlockout;using BabelBlockout.Narrative;using TMPro;using Unity.XR.CoreUtils;using UnityEngine;using UnityEngine.Events;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEngine.SceneManagement;using UnityEngine.XR.Interaction.Toolkit.Interactables;using UnityEngine.XR.Interaction.Toolkit.Interactors;using UnityEngine.XR.Interaction.Toolkit.Locomotion;using UnityEditor;using UnityEditor.Events;using UnityEditor.SceneManagement;using Object=UnityEngine.Object;
public static class BuildNarrativeRooms
{
 const string F="Assets/BabelBlockout/Narrative/";
 static Material sandstone,brick,ink,gold,jade,leaf;static TMP_FontAsset font;static Shader fade;static AudioClip hitClip;static GameObject playerSource;
 static Scene source;
 static void Init()
 {
 if(EditorApplication.isPlaying)throw new Exception("Edit Mode only");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Unsaved changes preserved");
 Directory.CreateDirectory(F+"Materials");AssetDatabase.Refresh();sandstone=Mat("Room sandstone","9C8767");brick=Mat("Room red brick","70463A");ink=Mat("Room deep ink","132C35");gold=Mat("Room antique gold","C69B53");jade=Mat("Room jade light","59DBC1",true);leaf=Mat("Room garden leaves","3A5945");font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset");hitClip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ArcheryTrial/Audio/TargetHit.wav");
 source=SceneManager.GetActiveScene();bool loaded=source.path=="Assets/Scenes/02_Village_Blockout.unity";if(!loaded)source=EditorSceneManager.OpenScene("Assets/Scenes/02_Village_Blockout.unity",OpenSceneMode.Additive);
 var xr=source.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<XROrigin>(true)).Single();playerSource=xr.transform.parent.gameObject;fade=source.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TrialPortalSequence>(true)).Single().portals[0].fadeShader;
 }
 static Material Mat(string n,string hex,bool glow=false){string path=F+"Materials/"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m!=null)return m;ColorUtility.TryParseHtmlString("#"+hex,out var c);m=new Material(Shader.Find(glow?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit")){name=n};m.SetColor("_BaseColor",c);m.SetFloat("_Cull",0);AssetDatabase.CreateAsset(m,path);return m;}
 static Transform Group(string n,Transform parent,Vector3 pos=default){var t=new GameObject(n).transform;t.SetParent(parent,false);t.localPosition=pos;return t;}
 static GameObject Box(string n,Transform p,Vector3 pos,Vector3 size,Material m,bool collision=true){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=pos;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;if(!collision)Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
 static TMP_Text Text(string n,Transform p,Vector3 pos,string value,float size,Vector2 bounds){var t=Group(n,p,pos).gameObject.AddComponent<TextMeshPro>();t.font=font;t.text=value;t.fontSize=size;t.color=new Color(.92f,.87f,.7f);t.alignment=TextAlignmentOptions.Center;t.textWrappingMode=TextWrappingModes.Normal;t.rectTransform.sizeDelta=bounds;return t;}
 static AudioSource Sound(Transform p,float pitch=1){var s=p.gameObject.AddComponent<AudioSource>();s.playOnAwake=false;s.clip=hitClip;s.spatialBlend=1;s.pitch=pitch;s.volume=.45f;return s;}
 static NarrativeAction Action(string title,Transform p,Vector3 pos,UnityAction method,float width=1.65f){var t=Group(title,p,pos);Box("Carved tablet",t,Vector3.zero,new Vector3(width,.75f,.18f),gold);var txt=Text("Readable word",t,new Vector3(0,-.17f,-.105f),title,.62f,new Vector2(width-.08f,.3f));txt.color=new Color(.06f,.1f,.12f);t.gameObject.AddComponent<XRSimpleInteractable>();var a=t.gameObject.AddComponent<NarrativeAction>();UnityEventTools.AddPersistentListener(a.onPressed,method);return a;}
 static XROrigin Rig(Transform root,Vector3 spawn)
 {
 var copy=Object.Instantiate(playerSource,root,false);copy.name="Existing XR input | walking and selection";foreach(var c in copy.GetComponentsInChildren<Camera>(true))if(!c.CompareTag("MainCamera"))Object.DestroyImmediate(c.gameObject);
 var xr=copy.GetComponentInChildren<XROrigin>(true);xr.transform.SetPositionAndRotation(spawn,Quaternion.identity);xr.CameraFloorOffsetObject.transform.localPosition=new Vector3(0,1.65f,0);xr.Camera.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
 foreach(var p in xr.GetComponentsInChildren<LocomotionProvider>(true))if(p.GetType().Name.Contains("Teleport"))p.enabled=false;
 foreach(var flight in copy.GetComponentsInChildren<LavaTrialFlight>(true))Object.DestroyImmediate(flight);
 // Existing village ray/direct interactors retain their bindings and group priorities.
 return xr;
 }
 static PortalArrivalPoint Arrival(string id,Transform root,Vector3 eye,Vector3 forward){var t=Group("Arrival | "+id,root,eye);t.rotation=Quaternion.LookRotation(forward);var a=t.gameObject.AddComponent<PortalArrivalPoint>();a.arrivalId=id;return a;}
 static TrialDoorPortal Portal(string name,Transform p,Vector3 pos,string scene,string arrival,NarrativeGate gate){var t=Group(name,p,pos);var d=t.gameObject.AddComponent<TrialDoorPortal>();d.destinationScene=scene;d.destinationArrivalId=arrival;d.fadeShader=fade;d.requiredGate=gate;d.opening=new Vector2(2.4f,2.9f);
 Box("Left frame",t,new Vector3(-1.3f,0,0),new Vector3(.22f,3.2f,.3f),gold);Box("Right frame",t,new Vector3(1.3f,0,0),new Vector3(.22f,3.2f,.3f),gold);Box("Frame lintel",t,new Vector3(0,1.5f,0),new Vector3(2.8f,.22f,.3f),gold);
 d.sealVisual=Box("Language seal",t,Vector3.zero,new Vector3(2.35f,2.8f,.09f),ink);d.sealBlocker=d.sealVisual.GetComponent<Collider>();d.activeEffects=Box("Awakened frame light",t,new Vector3(0,1.35f,-.08f),new Vector3(2.3f,.07f,.08f),jade,false);d.SetState(false,false);return d;}
 static FragmentPickup Pickup(string name,PickupKind kind,Transform root,Vector3 pos,Transform viewer,Collider[] floors){var t=Group(name,root,pos);Box("Relic pedestal",root,new Vector3(pos.x,.35f,pos.z),new Vector3(.6f,.7f,.6f),sandstone);var v=Box(kind==PickupKind.ExitKey?"The final key":"Language fragment",t,Vector3.zero,new Vector3(.16f,.38f,.1f),jade,false);v.transform.localRotation=Quaternion.Euler(10,30,25);
 if(kind==PickupKind.ExitKey){Box("Key tooth",v.transform,new Vector3(.6f,-.30f,0),new Vector3(1.6f,.18f,.7f),gold,false);Box("Key bow",v.transform,new Vector3(0,.6f,0),new Vector3(2,.24f,1),gold,false);}
 var pickup=t.gameObject.AddComponent<FragmentPickup>();pickup.kind=kind;pickup.viewer=viewer;pickup.visual=v.transform;pickup.safeFloors=floors;pickup.radius=1.1f;pickup.sound=Sound(t);pickup.prompt=Text("Pickup status",root,pos+Vector3.up*.82f,"",.72f,new Vector2(3.8f,.65f));return pickup;}
 static void Lighting(Transform root)
 {
 RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.25f,.32f,.4f);RenderSettings.ambientEquatorColor=new Color(.18f,.19f,.2f);RenderSettings.ambientGroundColor=new Color(.08f,.09f,.1f);RenderSettings.fog=false;
 var moon=Group("Moonlight | one directional",root).gameObject.AddComponent<Light>();moon.type=LightType.Directional;moon.color=new Color(.64f,.78f,1);moon.intensity=.9f;moon.transform.rotation=Quaternion.Euler(52,-25,0);moon.shadows=LightShadows.Soft;
 }
 static void GardenColumn(Transform p,Vector3 pos){Box("Sandstone pier",p,pos+Vector3.up*1.6f,new Vector3(.4f,3.2f,.4f),sandstone);Box("Pier capital",p,pos+Vector3.up*3.1f,new Vector3(.6f,.24f,.6f),gold,false);for(int i=0;i<4;i++)Box("Hanging paper leaves",p,pos+new Vector3(.22f,2.9f-i*.28f,.05f),new Vector3(.32f,.17f,.025f),leaf,false);}
 static void Finish(Scene s,string path){AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(s,path))throw new Exception("Save failed");EditorSceneManager.CloseScene(source,true);Selection.activeGameObject=s.GetRootGameObjects().First();}
 public static object Symbol()
 {
 const string path="Assets/Scenes/05_Symbol_Trial.unity";if(File.Exists(path))return "Symbol scene already exists; no overwrite";Init();
 var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(s);var root=Group("05 SYMBOL GARDEN | LIGHT WATER DOOR",null);
 var floor=Box("Walkable sandstone court",root,new Vector3(0,-.15f,6),new Vector3(11,.3f,17),sandstone).GetComponent<Collider>();
 Box("Left red brick wall",root,new Vector3(-5.5f,1.65f,6),new Vector3(.3f,3.3f,17),brick);Box("Right red brick wall",root,new Vector3(5.5f,1.65f,6),new Vector3(.3f,3.3f,17),brick);Box("Rear garden wall",root,new Vector3(0,1.65f,14.5f),new Vector3(11,3.3f,.3f),brick);Box("Entry garden wall",root,new Vector3(0,1.65f,-2.5f),new Vector3(11,3.3f,.3f),brick);
 for(int i=0;i<4;i++)foreach(int side in new[]{-1,1})GardenColumn(root,new Vector3(side*5.1f,0,i*4));
 var xr=Rig(root,Vector3.zero);Arrival("SymbolEntry",root,new Vector3(0,1.65f,0),Vector3.forward);
 var puzzle=Group("Symbol sequence | no penalty retry",root).gameObject.AddComponent<SymbolTrialController>();puzzle.viewer=xr.Camera.transform;
 puzzle.instruction=Text("Demonstration and current step",root,new Vector3(0,2.25f,5.6f),"",.95f,new Vector2(5.2f,1.4f));Box("Instruction stone",root,new Vector3(0,2.25f,5.7f),new Vector3(5.5f,1.6f,.15f),ink,false);
 Text("Controls",root,new Vector3(0,1.35f,1.8f),"WALK + SELECT A TABLET\nVR: aim the ray and select\nPC: left click the carved sign",.6f,new Vector2(3.5f,.85f));
 var actions=new[]{Action("WATER",root,new Vector3(-3,1.05f,4.1f),puzzle.Water),Action("LIGHT",root,new Vector3(0,1.05f,4.1f),puzzle.Light),Action("DOOR",root,new Vector3(3,1.05f,4.1f),puzzle.Door)};
 // Simple non-colour symbols: three waves, rays around a diamond, and an open frame.
 for(int i=0;i<3;i++)Box("Water wave",actions[0].transform,new Vector3(0,.08f+i*.08f,-.12f),new Vector3(.58f,.025f,.025f),ink,false);
 for(int i=0;i<4;i++){var ray=Box("Light ray",actions[1].transform,new Vector3(0,.15f,-.12f),new Vector3(.025f,.40f,.025f),ink,false);ray.transform.localRotation=Quaternion.Euler(0,0,i*45);}
 foreach(float x in new[]{-.23f,.23f})Box("Door upright",actions[2].transform,new Vector3(x,.13f,-.12f),new Vector3(.04f,.28f,.025f),ink,false);Box("Door lintel",actions[2].transform,new Vector3(0,.27f,-.12f),new Vector3(.5f,.04f,.025f),ink,false);
 puzzle.lamps=Enumerable.Range(0,3).Select(i=>Box("Sequence lamp "+(i+1),root,new Vector3((i-1)*.6f,3.3f,5.6f),new Vector3(.3f,.18f,.1f),ink,false).GetComponent<Renderer>()).ToArray();puzzle.waiting=ink;puzzle.lit=jade;puzzle.correctSound=Sound(puzzle.transform);puzzle.wrongSound=Sound(puzzle.transform,.55f);
 var reward=Pickup("A3_01 | fourth fragment",PickupKind.Symbol,root,new Vector3(0,1.15f,9),xr.Camera.transform,new[]{floor});reward.puzzle=puzzle;reward.cage=Box("A3 seal",root,new Vector3(0,1.15f,9),new Vector3(.75f,.9f,.75f),ink,false);puzzle.reward=reward;
 puzzle.returnPortal=Portal("A3 return arch",root,new Vector3(0,1.5f,12.7f),"Assets/Scenes/02_Village_Blockout.unity",TrialProgress.A3ReturnArrivalId,NarrativeGate.None);
 Text("Return",root,new Vector3(0,3.3f,12.65f),"COURTYARD",.9f,new Vector2(3,.5f));Lighting(root);Finish(s,path);return new{path,tablets=3,puzzle="Demonstrate WATER, then LIGHT > WATER > DOOR",walkingOnly=true};
 }
 public static object Maze()
 {
 const string path="Assets/Scenes/06_Tower_Maze.unity";if(File.Exists(path))return "Maze already exists; no overwrite";Init();var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(s);var root=Group("06 TOWER MAZE | guardian and final key",null);
 string[] map={"...####","##.##.#","...#...",".#.#.#.",".#...#.",".#####.","......."};
 var cells=new Dictionary<Vector2Int,Transform>();var floors=new List<Collider>();
 for(int z=0;z<map.Length;z++)for(int x=0;x<map[z].Length;x++)if(map[z][x]=='.'){var pos=new Vector3(x*3,0,z*3);var c=new Vector2Int(x,z);cells[c]=Group("Corridor "+x+","+z,root,pos);floors.Add(Box("Maze walkable floor",cells[c],new Vector3(0,-.15f,0),new Vector3(3,.3f,3),sandstone).GetComponent<Collider>());}
 foreach(var pair in cells){foreach(var d in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})if(!cells.ContainsKey(pair.Key+d)&&!(pair.Key==new Vector2Int(0,6)&&d==Vector2Int.up)){
 bool x=d.x!=0;var center=new Vector3(d.x*1.5f,1.5f,d.y*1.5f);Box("Solid maze wall",pair.Value,center,x?new Vector3(.23f,3,3.15f):new Vector3(3.15f,3,.23f),brick);Box("Sandstone wall crown",pair.Value,center+Vector3.up*1.45f,x?new Vector3(.28f,.14f,3.1f):new Vector3(3.1f,.14f,.28f),gold,false);
 }}
 var xr=Rig(root,Vector3.zero);var entry=Arrival("MazeEntry",root,new Vector3(0,1.65f,0),Vector3.right);var safeStart=Arrival("MazeSafeStart",root,new Vector3(0,1.65f,0),Vector3.right);var keyPoint=Arrival("MazeKeyCheckpoint",root,new Vector3(15,1.65f,3),Vector3.forward);
 BoxCollider Safe(string name,Vector3 pos,Vector3 size){var t=Group(name,root,pos);var box=t.gameObject.AddComponent<BoxCollider>();box.size=size;box.isTrigger=true;box.gameObject.layer=2;return box;}
 var safe=new[]{Safe("Safe observation alcove",new Vector3(1.5f,1.5f,0),new Vector3(6,4,2.8f)),Safe("Key checkpoint shelter",new Vector3(15,1.5f,3),new Vector3(2.8f,4,2.8f)),Safe("Exit stair shelter",new Vector3(0,2,22),new Vector3(2.8f,5,7))};
 var info=Text("Safe start tutorial",root,new Vector3(1.4f,1.8f,1.3f),"WATCH THE GUARDIAN PASS\n! watched  /  !! chase  /  ? searching\nHide behind stone. Walk when it passes.\nStanding cover works without crouching.\nWALKING ONLY  |  no teleport in the maze",.66f,new Vector2(3.7f,1.6f));info.transform.rotation=Quaternion.Euler(0,90,0);
 foreach(var pos in new[]{new Vector3(-.9f,0,6),new Vector3(12.9f,0,12),new Vector3(18,0,12.9f)}){Box("Standing-height cover",root,pos+Vector3.up*1.25f,new Vector3(.8f,2.5f,.8f),sandstone);Text("Cover mark",root,pos+Vector3.up*2.65f,"COVER",.52f,new Vector2(1.4f,.35f));}
 var checkpoint=root.gameObject.AddComponent<MazeCheckpoint>();checkpoint.viewer=xr.Camera.transform;checkpoint.startPoint=safeStart;checkpoint.keyPoint=keyPoint;checkpoint.fadeShader=fade;
 var g=Group("Guardian | paper sentinel",root,new Vector3(6,0,6));var guardian=g.gameObject.AddComponent<MazeGuardian>();guardian.viewer=xr.Camera.transform;guardian.eye=Group("Guardian eye",g,new Vector3(0,1.75f,.22f));guardian.sanctuaries=safe;guardian.checkpoint=checkpoint;checkpoint.guardian=guardian;
 Box("Sentinel folded body",g,new Vector3(0,1.0f,0),new Vector3(.62f,1.7f,.3f),ink,false);var head=Box("Sentinel paper mask",g,new Vector3(0,1.95f,0),new Vector3(.7f,.55f,.12f),gold,false);head.transform.localRotation=Quaternion.Euler(0,0,15);Box("Watchful eye slit",g,new Vector3(0,1.96f,.075f),new Vector3(.48f,.07f,.05f),jade,false);
 foreach(var t in g.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
 guardian.warning=Text("Guardian readable state",root,new Vector3(6,2.7f,6),"",.65f,new Vector2(4.6f,.75f));guardian.sightOutline=Group("Guardian sight boundary | clipped by walls",g).gameObject.AddComponent<LineRenderer>();guardian.sightOutline.sharedMaterial=jade;guardian.sightOutline.startWidth=guardian.sightOutline.endWidth=.025f;guardian.sightOutline.useWorldSpace=true;
 guardian.nodes=cells.Where(p=>p.Key!=new Vector2Int(0,0)&&p.Key!=new Vector2Int(1,0)&&p.Key!=new Vector2Int(5,1)).Select(p=>p.Value).ToArray();
 guardian.patrol=new[]{new Vector2Int(2,2),new Vector2Int(2,0),new Vector2Int(2,2),new Vector2Int(2,4),new Vector2Int(4,4),new Vector2Int(4,2),new Vector2Int(6,2),new Vector2Int(6,6),new Vector2Int(0,6),new Vector2Int(0,2)}.Select(c=>cells[c]).ToArray();
 var key=Pickup("ExitKey | unique final key",PickupKind.ExitKey,root,new Vector3(15,1.15f,3),xr.Camera.transform,floors.ToArray());Text("Key shelter",root,new Vector3(15,2.4f,3.6f),"THE KEY\nA safe checkpoint",.65f,new Vector2(2.5f,.7f));
 // Short, walkable staircase rises to the exit painting; sanctuary extends over every step.
 for(int i=0;i<8;i++){float h=(i+1)*.15f;Box("Exit stone step "+i,root,new Vector3(0,h*.5f,19.6f+i*.4f),new Vector3(2.7f,h,.42f),sandstone);}
 Box("Exit landing",root,new Vector3(0,.60f,23.3f),new Vector3(2.7f,1.2f,2.6f),sandstone);foreach(float x in new[]{-1.5f,1.5f})Box("Exit stair wall",root,new Vector3(x,2,21.8f),new Vector3(.25f,4,6.1f),brick);Box("Exit rear wall",root,new Vector3(0,2,24.8f),new Vector3(3.2f,4,.25f),brick);
 var exit=Portal("Exit painting | key required",root,new Vector3(0,2.7f,23.7f),"Assets/Scenes/01_Museum_Blockout.unity",TrialProgress.MuseumReturnArrivalId,NarrativeGate.Exit);var gate=exit.gameObject.AddComponent<NarrativeGateController>();gate.viewer=xr.Camera.transform;gate.sign=Text("Exit lock and key",exit.transform,new Vector3(0,.35f,-.12f),"",.8f,new Vector2(2.2f,1));
 foreach(var pos in new[]{new Vector3(6,0,0),new Vector3(12,0,12),new Vector3(18,0,6),new Vector3(0,0,18)})GardenColumn(root,pos+new Vector3(1.1f,0,1.1f));
 Lighting(root);Finish(s,path);return new{path,corridors=cells.Count,covers=3,safeZones=3,guardian="Patrol / Suspicious / Chase / Search / Return",walkingOnly=true};
 }
 public static object Museum()
 {
 Init();var museum=EditorSceneManager.OpenScene("Assets/Scenes/01_Museum_Blockout.unity",OpenSceneMode.Additive);SceneManager.SetActiveScene(museum);var all=museum.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();if(all.Any(t=>t.GetComponent<MuseumEnding>()!=null))return "Ending already installed";
 var xr=all.Select(t=>t.GetComponent<XROrigin>()).Single(x=>x!=null);var root=Group("Narrative | museum homecoming",null);var e=root.gameObject.AddComponent<MuseumEnding>();e.viewer=xr.Camera.transform;e.fadeShader=fade;
 Arrival("MuseumStart",root,xr.Camera.transform.position,Vector3.forward);Arrival(TrialProgress.MuseumReturnArrivalId,root,new Vector3(0,1.68f,4.9f),Vector3.back);
 var board=Group("Homecoming",root,new Vector3(0,1.65f,2.6f));board.rotation=Quaternion.Euler(0,180,0);e.completion=board.gameObject;Box("Homecoming stone",board,Vector3.zero,new Vector3(3.8f,1.5f,.08f),ink,false);Text("Completion",board,new Vector3(0,.24f,-.06f),"YOU ARE HOME\nLanguage restored. The painting remembers.",.9f,new Vector2(3.5f,.9f));Action("NEW GAME",board,new Vector3(0,-.48f,-.1f),e.StartNewGame,1.6f);
 board.gameObject.SetActive(false);EditorSceneManager.MarkSceneDirty(museum);EditorSceneManager.SaveScene(museum);EditorSceneManager.CloseScene(source,true);return "MuseumReturn and explicit NEW GAME; completed painting cannot pull the player back";
 }
 public static object Profile()
 {
 var profile=UnityEditor.Build.Profile.BuildProfile.GetActiveBuildProfile();if(profile==null)throw new Exception("Active profile required");
 var list=profile.scenes.GroupBy(s=>s.path).Select(g=>g.First()).ToList();
 foreach(var path in new[]{"Assets/Scenes/05_Symbol_Trial.unity","Assets/Scenes/06_Tower_Maze.unity"}){if(!File.Exists(path))throw new Exception("Scene missing");if(!list.Any(s=>s.path==path))list.Add(new EditorBuildSettingsScene(path,true));}
 profile.scenes=list.ToArray();EditorUtility.SetDirty(profile);AssetDatabase.SaveAssetIfDirty(profile);AssetDatabase.ForceReserializeAssets(new[]{AssetDatabase.GetAssetPath(profile)});return new{profile=profile.name,scenes=profile.scenes.Select(s=>s.path).ToArray()};
 }
}
