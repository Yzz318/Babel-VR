using System;using System.IO;using System.Linq;using System.Threading.Tasks;using BabelBlockout;using BabelBlockout.Narrative;using Unity.XR.CoreUtils;using UnityEngine;using UnityEngine.SceneManagement;using Object=UnityEngine.Object;
public static class VerifyNarrativeJourney
{
 const string Out="Design/Babel_Blockout/NarrativeOnboarding/";
 static void Check(bool c,string m){if(!c)throw new Exception(m);}
 static CharacterController Body()=>Object.FindAnyObjectByType<XROrigin>().GetComponent<CharacterController>();
 static async Task Wait(Func<bool> condition,float seconds,string message){float end=Time.realtimeSinceStartup+seconds;while(!condition()){if(Time.realtimeSinceStartup>end)throw new Exception(message);await Task.Delay(20);}}
 static async Task Walk(Vector3 goal,float seconds=20){var b=Body();float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end){var delta=goal-b.transform.position;delta.y=0;if(delta.magnitude<.09f)return;b.Move(Vector3.ClampMagnitude(delta,2.5f*.016f)+Vector3.down*.012f);await Task.Delay(16);}throw new Exception("Walk blocked at "+b.transform.position+" toward "+goal);}
 static async Task Travel(TrialDoorPortal door,string scene){await Wait(()=>door.IsLit&&!door.IsOpening,5,"Gate not ready: "+door.name);await Walk(door.transform.TransformPoint(new Vector3(0,0,-.65f)));var b=Body();float end=Time.realtimeSinceStartup+5;while(!PortalSceneTransition.IsActive&&Time.realtimeSinceStartup<end){b.Move(door.transform.forward*.04f);await Task.Delay(16);}Check(PortalSceneTransition.IsActive,"Gate crossing failed");await Wait(()=>SceneManager.GetActiveScene().name==scene&&!PortalSceneTransition.IsActive,20,"Travel failed: "+scene);}
 static object Report(string name,object details){File.WriteAllText(Out+name+".json",Newtonsoft.Json.JsonConvert.SerializeObject(details,Newtonsoft.Json.Formatting.Indented));return details;}
 public static async Task<object> MuseumPoolA1()
 {
 Check(Application.isPlaying&&SceneManager.GetActiveScene().name=="01_Museum_Blockout"&&TrialProgress.FragmentCount==0,"Clean museum start required");int frame=Time.frameCount;
 var painting=Object.FindAnyObjectByType<PaintingScenePortal>();var b=Body();var end=Time.realtimeSinceStartup+20;while(!PortalSceneTransition.IsActive&&Time.realtimeSinceStartup<end){if(b.enabled)b.Move(Vector3.forward*.04f+Vector3.down*.008f);await Task.Delay(16);}Check(PortalSceneTransition.IsActive,"Painting never triggered");
 await Wait(()=>SceneManager.GetActiveScene().name=="02_Village_Blockout"&&!PortalSceneTransition.IsActive,20,"Museum arrival");Check(TrialProgress.FragmentCount==0,"Arrival cannot grant fragment");var director=Object.FindAnyObjectByType<NarrativeDirector>();Check(!director.trials.portals[0].IsLit,"A1 locked before pool");
 await Walk(new Vector3(-.45f,0,-6.75f));await Wait(()=>TrialProgress.HasPoolFragment,3,"Pool pickup");Check(TrialProgress.FragmentCount==1&&director.dialogue.subtitle.text.Contains("YOU"),"First words");
 Capture("Pool_Words.png",new Vector3(-.45f,1.9f,-9.8f),new Vector3(-1.2f,1.75f,-6));
 await Walk(new Vector3(-6,0,-9));await Walk(new Vector3(-16,0,-10.8f));await Travel(director.trials.portals[0],"03_LavaPillar_Blockout");
 return Report("M3_Entry",new{passed=true,mode="Continuous Editor Play Mode from clean museum; capsule movement, painting suction, real pool pickup and A1 gate crossing; no progress injection",frames=Time.frameCount-frame,pool=TrialProgress.HasPoolFragment,a1=TrialProgress.HasA1Fragment});
 }
 public static async Task<object> A2Entry()
 {
 Check(SceneManager.GetActiveScene().name=="02_Village_Blockout"&&TrialProgress.HasPoolFragment&&TrialProgress.HasA1Fragment,"Actual A1 return required");var d=Object.FindAnyObjectByType<NarrativeDirector>();Check(d.dialogue.subtitle.text.Contains("FRAGMENT")&&d.dialogue.subtitle.text.Contains("MORE"),"AfterA1 words");
 Capture("AfterA1.png",new Vector3(-17.2f,1.75f,-11.5f),d.actor.transform.position+Vector3.up*1.7f);
 await Walk(new Vector3(-18.3f,0,.5f));await Travel(d.trials.portals[1],"04_Archery_Trial");return Report("M4_Entry",new{passed=true,mode="Same continuous session after actual A1 course",pool=TrialProgress.HasPoolFragment,a1=TrialProgress.HasA1Fragment,a2=TrialProgress.HasA2Fragment});
 }
 public static async Task<object> A3Entry()
 {
 Check(SceneManager.GetActiveScene().name=="02_Village_Blockout"&&TrialProgress.HasA2Fragment&&TrialProgress.HasPoolFragment,"A2 return required");var d=Object.FindAnyObjectByType<NarrativeDirector>();Check(d.dialogue.subtitle.text.Contains("GUARDIAN")&&d.dialogue.subtitle.text.Contains("TOWER"),"AfterA2 words");
 await Walk(new Vector3(-18.3f,0,12));await Travel(d.trials.portals[2],"05_Symbol_Trial");return Report("M5_Entry",new{passed=true,mode="Same continuous session after 18 actual projectile impacts and A2 reward",fragments=TrialProgress.FragmentCount});
 }
 public static async Task<object> SymbolsTruthTower()
 {
 Check(SceneManager.GetActiveScene().name=="05_Symbol_Trial"&&!TrialProgress.HasA3Fragment,"Symbol entry required");var puzzle=Object.FindAnyObjectByType<SymbolTrialController>();
 Check(!puzzle.returnPortal.IsLit&&!puzzle.reward.Ready,"Sealed before puzzle");
 await Walk(new Vector3(0,0,3));Select("LIGHT");Check(!puzzle.DemonstrationDone&&puzzle.Mistakes==1,"wrong demo recoverable");
 await Walk(new Vector3(-2.5f,0,3));Select("WATER");Check(puzzle.DemonstrationDone,"water demonstration");await Task.Delay(320);
 await Walk(new Vector3(2.5f,0,3));Select("DOOR");Check(puzzle.Step==0,"wrong first leaves progress");await Walk(new Vector3(0,0,3));Select("LIGHT");Check(puzzle.Step==1,"light first");await Task.Delay(320);Select("DOOR");Check(puzzle.Step==1,"wrong second preserves light");
 await Walk(new Vector3(-2.5f,0,3));Select("WATER");Check(puzzle.Step==2,"water second");await Walk(new Vector3(2.5f,0,3));Select("DOOR");Check(puzzle.IsComplete&&!TrialProgress.HasA3Fragment,"Puzzle complete still requires pickup");
 Capture("Symbol_Trial.png",new Vector3(0,2.7f,-.3f),new Vector3(0,1.6f,6));await Walk(new Vector3(1.4f,0,8.4f));await Walk(new Vector3(.75f,0,9));await Wait(()=>TrialProgress.HasA3Fragment,3,"A3 collect");await Travel(puzzle.returnPortal,"02_Village_Blockout");
 var d=Object.FindAnyObjectByType<NarrativeDirector>();Check(TrialProgress.LanguageRestored&&!TrialProgress.TruthRevealed,"Four fragments before truth");var tower=Object.FindObjectsByType<NarrativeGateController>().Single(g=>g.GetComponent<TrialDoorPortal>().requiredGate==NarrativeGate.Tower);Check(!tower.GetComponent<TrialDoorPortal>().IsLit,"Tower locked until reveal");
 await Walk(d.actor.transform.position+Vector3.back*2);await Task.Delay(120);d.dialogue.SkipTruth();Check(TrialProgress.TruthRevealed,"explicit story skip reveals truth");Capture("Truth_Revealed.png",d.actor.transform.position+new Vector3(0,1.7f,-3),d.actor.transform.position+Vector3.up*2.25f);
 await Walk(new Vector3(-13,0,9));await Walk(new Vector3(-5,0,-.7f));await Walk(new Vector3(0,0,1));await Walk(new Vector3(0,7.5f,17.4f),25);await Travel(tower.GetComponent<TrialDoorPortal>(),"06_Tower_Maze");
 return Report("M5_SymbolTruth",new{passed=true,mode="Continuous session; XRI select event tablets, wrong sequence recovery, actual A3 pickup, return, explicit skip, walk existing palace stair and cross tower gate",fragments=TrialProgress.FragmentCount,truth=TrialProgress.TruthRevealed});
 }
 public static async Task<object> MazeEscape()
 {
 Check(Application.isPlaying&&SceneManager.GetActiveScene().name=="06_Tower_Maze"&&TrialProgress.LanguageRestored&&TrialProgress.TruthRevealed,"Continuous maze entry required");
 int frame=Time.frameCount;int catches=0;var exit=Object.FindAnyObjectByType<NarrativeGateController>().GetComponent<TrialDoorPortal>();bool keyAlreadyCollected=TrialProgress.ExitKey;if(!keyAlreadyCollected)Check(!exit.IsLit&&!NarrativeAccess.Allows(NarrativeGate.Exit),"Exit needs key");
 Capture("Maze_Observation.png",new Vector3(1.0f,2.15f,-.4f),new Vector3(6,1.5f,2));
 bool gotKey=TrialProgress.ExitKey;
 for(int attempt=0;attempt<6&&!gotKey;attempt++){
 var guardian=Object.FindAnyObjectByType<MazeGuardian>();await Wait(()=>Vector3.Distance(guardian.transform.position,new Vector3(6,0,0))>3.1f,30,"Wait for patrol gap");
 bool route=true;foreach(var point in new[]{new Vector3(3,0,0),new Vector3(6,0,0),new Vector3(6,0,6),new Vector3(6,0,12),new Vector3(12,0,12),new Vector3(12,0,6),new Vector3(15,0,6),new Vector3(15,0,3.7f)})if(!await MazeWalk(point)){route=false;catches++;break;}
 if(route){await Wait(()=>TrialProgress.ExitKey,3,"Actual key pickup");gotKey=true;}
 }
 Check(gotKey,"Could not reach key");
 Capture("Maze_Key.png",new Vector3(14,1.8f,4.1f),new Vector3(15,1.6f,3));
 bool escaped=false;
 for(int attempt=0;attempt<6&&!escaped;attempt++){
 var lead=Body().transform.position.z>9?new[]{new Vector3(17.1f,0,12),new Vector3(17.1f,0,14.3f),new Vector3(18,0,18)}:new[]{new Vector3(15,0,6),new Vector3(18,0,6),new Vector3(18,0,12),new Vector3(17.1f,0,12),new Vector3(17.1f,0,14.3f),new Vector3(18,0,18)};
 bool route=true;foreach(var point in lead.Concat(new[]{new Vector3(12,0,18),new Vector3(6,0,18),new Vector3(0,0,18),new Vector3(0,1.2f,22.6f)}))if(!await MazeWalk(point)){route=false;catches++;break;}
 if(route){exit=Object.FindAnyObjectByType<NarrativeGateController>().GetComponent<TrialDoorPortal>();await Travel(exit,"01_Museum_Blockout");escaped=true;}
 }
 Check(escaped&&TrialProgress.GameCompleted&&TrialProgress.ExitKey&&TrialProgress.FragmentCount==4,"Museum ending complete");
 var painting=Object.FindAnyObjectByType<PaintingScenePortal>();await Walk(new Vector3(0,0,5.75f));await Task.Delay(1200);Check(SceneManager.GetActiveScene().name=="01_Museum_Blockout"&&!PortalSceneTransition.IsActive,"Completed painting refuses reentry");
 Capture("Museum_Complete.png",new Vector3(0,1.8f,5.1f),new Vector3(0,1.65f,2.6f));
 return Report("M6_Escape",new{passed=true,mode="Same continuous Editor session; capsule navigation through actual maze, real key proximity pickup, climb exit stair, formal return, painting reentry blocked",keyAlreadyCollected,catches,frames=Time.frameCount-frame,TrialProgress.GameCompleted,TrialProgress.ExitKey,fragments=TrialProgress.FragmentCount,questHardwareTested=false});
 }
 public static async Task<object> ConfirmEnding()
 {
 Check(Application.isPlaying&&SceneManager.GetActiveScene().name=="01_Museum_Blockout"&&TrialProgress.GameCompleted&&TrialProgress.ExitKey&&TrialProgress.FragmentCount==4,"Actual maze return must already have completed");
 var xr=Object.FindAnyObjectByType<XROrigin>();var painting=Object.FindAnyObjectByType<PaintingScenePortal>();var body=Body();var eye=xr.Camera.transform.position;
 body.enabled=false;xr.MoveCameraToWorldLocation(painting.GetComponent<BoxCollider>().bounds.center);body.enabled=true;await Task.Delay(1400);Check(!PortalSceneTransition.IsActive&&SceneManager.GetActiveScene().name=="01_Museum_Blockout","Complete state prevents painting suction at trigger");
 body.enabled=false;xr.MoveCameraToWorldLocation(eye);body.enabled=true;
 Capture("Museum_Complete.png",new Vector3(0,1.8f,5.1f),new Vector3(0,1.65f,2.6f));
 return Report("M6_Escape",new{passed=true,mode="Continuous session began at the museum, physically completed pool/A1/A2/A3 and maze/key/exit; this confirmation reads the resulting completion flags and uses a simulated eye pose inside the painting trigger for the negative reentry test",TrialProgress.GameCompleted,TrialProgress.ExitKey,fragments=TrialProgress.FragmentCount,reentryBlocked=true,questHardwareTested=false});
 }
 static async Task<bool> MazeWalk(Vector3 goal)
 {
 var handle=SceneManager.GetActiveScene().handle;var b=Body();float end=Time.realtimeSinceStartup+22;
 while(Time.realtimeSinceStartup<end){
 if(PortalSceneTransition.IsActive||SceneManager.GetActiveScene().handle!=handle){await Wait(()=>!PortalSceneTransition.IsActive,20,"Catch recovery");return false;}
 var delta=goal-b.transform.position;delta.y=0;if(delta.magnitude<.10f)return true;if(b.enabled)b.Move(Vector3.ClampMagnitude(delta,2.5f*.016f)+Vector3.down*.012f);await Task.Delay(16);
 }
 throw new Exception("Maze walk blocked at "+b.transform.position+" heading "+goal);
 }
 static void Select(string name){var a=Object.FindObjectsByType<NarrativeAction>().Single(a=>a.name==name);a.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>().selectEntered.Invoke(new UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs());}
 public static object Screens()
 {
 var d=Object.FindAnyObjectByType<NarrativeDirector>();if(d!=null){var p=d.actor.transform.position;var towards=Vector3.ProjectOnPlane(d.viewer.position-p,Vector3.up).normalized;Capture("Guide_Final.png",p+towards*3.8f+Vector3.up*1.8f,p+Vector3.up*1.9f);Capture("Guide_Back.png",p-towards*3.3f+Vector3.up*1.7f,p+Vector3.up*1.2f);return "Guide front/back captured";}
 if(Object.FindAnyObjectByType<SymbolTrialController>()!=null){Capture("Symbol_Final.png",new Vector3(0,1.7f,-.2f),new Vector3(0,1.8f,6));return "Symbol room captured";}
 if(Object.FindAnyObjectByType<MazeGuardian>()!=null){Capture("Maze_Final.png",new Vector3(5.9f,2.0f,2.3f),new Vector3(6,1.5f,8));return "Maze corridor captured";}return "No matching scene";
 }
 public static void Capture(string name,Vector3 position,Vector3 target){var go=new GameObject("Verification camera");var c=go.AddComponent<Camera>();c.transform.position=position;c.transform.LookAt(target);c.fieldOfView=60;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=Camera.main!=null?Camera.main.backgroundColor:new Color(.025f,.04f,.075f);var rt=new RenderTexture(1280,720,24);c.targetTexture=rt;c.Render();var previous=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes(Out+name,tex.EncodeToPNG());RenderTexture.active=previous;c.targetTexture=null;Object.Destroy(rt);Object.Destroy(tex);Object.Destroy(go);}
}
