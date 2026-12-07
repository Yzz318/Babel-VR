using System;using System.Reflection;using System.IO;using System.Linq;using System.Threading.Tasks;using BabelBlockout;using BabelBlockout.Narrative;using Unity.XR.CoreUtils;using UnityEngine;using UnityEngine.SceneManagement;using Object=UnityEngine.Object;
public static class VerifyNarrativeGuardian
{
 static void Check(bool c,string m){if(!c)throw new Exception(m);}
 static object Call(string n,params object[] a)=>typeof(TrialProgress).GetMethod(n,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,a);
 static async Task Wait(Func<bool> condition,float seconds,string m){float end=Time.realtimeSinceStartup+seconds;while(!condition()){if(Time.realtimeSinceStartup>end)throw new Exception(m);await Task.Delay(20);}}
 static void Place(Vector3 eye){var xr=Object.FindAnyObjectByType<XROrigin>();var b=xr.GetComponent<CharacterController>();b.enabled=false;xr.MoveCameraToWorldLocation(eye);b.enabled=true;Physics.SyncTransforms();}
 public static async Task<object> Main()
 {
 Check(Application.isPlaying&&SceneManager.GetActiveScene().name=="06_Tower_Maze","Start isolated maze Play Mode");
 foreach(var id in new[]{TrialProgress.PoolFragment,TrialProgress.A1Fragment,TrialProgress.A2Fragment,TrialProgress.A3Fragment})Call("TryCollectFragment",id);Call("RevealTruth");
 var g=Object.FindAnyObjectByType<MazeGuardian>();g.enabled=false;
 g.transform.SetPositionAndRotation(new Vector3(6,0,6),Quaternion.identity);Place(new Vector3(6,1.65f,9));Check(g.CanSee(g.viewer.position),"unobstructed view");
 g.transform.SetPositionAndRotation(new Vector3(6,0,9),Quaternion.LookRotation(Vector3.right));Place(new Vector3(12,1.65f,9));Check(!g.CanSee(g.viewer.position),"solid wall blocks in-range, in-cone target");
 Place(new Vector3(0,1.65f,0));Check(!g.CanSee(g.viewer.position),"start sanctuary excluded");
 var gate=Object.FindAnyObjectByType<NarrativeGateController>().GetComponent<TrialDoorPortal>();Check(!gate.TryTravel(g.viewer)&&!NarrativeAccess.Allows(NarrativeGate.Exit),"no key cannot travel");
 g.ResetPatrol();Place(new Vector3(6,1.65f,9));g.enabled=true;await Wait(()=>g.State==GuardianState.Suspicious,2,"suspicious state");float warningStart=Time.time;await Wait(()=>g.State==GuardianState.Chase,3,"chase after warning");float warningSeconds=Time.time-warningStart;Check(warningSeconds>.7f,"reaction window");
 Place(new Vector3(12,1.65f,9));await Wait(()=>g.State==GuardianState.Search,4,"search after losing sight");await Wait(()=>g.State==GuardianState.Return||g.State==GuardianState.Patrol,6,"return to patrol");
 await Capture(g,false);g=Object.FindAnyObjectByType<MazeGuardian>();Check(TrialProgress.FragmentCount==4&&!TrialProgress.ExitKey,"pre-key capture preserves language");Check(Vector3.Distance(g.viewer.position,g.checkpoint.startPoint.transform.position)<.12f&&!g.CanSee(g.viewer.position),"safe start after capture");
 Place(new Vector3(15,1.65f,3.9f));await Wait(()=>TrialProgress.ExitKey,3,"actual safe key pickup");await Capture(g,true);g=Object.FindAnyObjectByType<MazeGuardian>();Check(TrialProgress.ExitKey&&TrialProgress.FragmentCount==4,"post-key capture preserves key and language");float error=Vector3.Distance(g.viewer.position,g.checkpoint.keyPoint.transform.position);Check(error<.12f&&!g.CanSee(g.viewer.position),"safe key checkpoint");
 var body=g.viewer.GetComponentInParent<CharacterController>();Check(Physics.OverlapCapsule(new Vector3(15,.3f,3.9f),new Vector3(15,1.3f,3.9f),.19f,1<<0,QueryTriggerInteraction.Ignore).All(c=>c.transform.IsChildOf(body.transform)),"key checkpoint does not intersect solid geometry");
 var report=new{passed=true,mode="Isolated Editor Play Mode; four language fragments and truth injected as explicit prerequisites, viewer poses simulated for sight/capture; key itself collected by qualified proximity pickup",warningSeconds,wallBlocksSight=true,states=new[]{"Patrol","Suspicious","Chase","Search","Return"},capturedBeforeAndAfterKey=true,keyCheckpointError=error};
 File.WriteAllText("Design/Babel_Blockout/NarrativeOnboarding/M6_Guardian.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
 }
 static async Task Capture(MazeGuardian g,bool hasKey)
 {
 g.ResetPatrol();Place(g.transform.position+g.transform.forward*.48f+Vector3.up*1.65f);var old=SceneManager.GetActiveScene().handle;
 await Wait(()=>PortalSceneTransition.IsActive,4,"capture begins with key="+hasKey);await Wait(()=>SceneManager.GetActiveScene().handle!=old&&!PortalSceneTransition.IsActive,20,"capture checkpoint reload");
 }
}
