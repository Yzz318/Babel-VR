using System;using System.IO;using System.Linq;using System.Reflection;using System.Threading.Tasks;using BabelBlockout;using BabelBlockout.Narrative;using Unity.XR.CoreUtils;using UnityEngine;using UnityEngine.SceneManagement;using Object=UnityEngine.Object;
public static class VerifyNarrativeNewGame
{
 static object Call(string n,params object[] a)=>typeof(TrialProgress).GetMethod(n,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,a);
 static async Task Wait(Func<bool> c,float seconds){float end=Time.realtimeSinceStartup+seconds;while(!c()){if(Time.realtimeSinceStartup>end)throw new Exception("New game timeout");await Task.Delay(20);}}
 public static async Task<object> Main()
 {
 if(!Application.isPlaying)throw new Exception("Play required");var xr=Object.FindAnyObjectByType<XROrigin>();var shader=Object.FindAnyObjectByType<TrialPortalSequence>().portals[0].fadeShader;
 foreach(string id in new[]{TrialProgress.PoolFragment,TrialProgress.A1Fragment,TrialProgress.A2Fragment,TrialProgress.A3Fragment})Call("TryCollectFragment",id);Call("RevealTruth");Call("CollectExitKey");
 PortalSceneTransition.Begin("Assets/Scenes/01_Museum_Blockout.unity",xr.Camera.transform,shader,.2f,.3f,null,TrialProgress.MuseumReturnArrivalId);
 await Wait(()=>SceneManager.GetActiveScene().name=="01_Museum_Blockout"&&!PortalSceneTransition.IsActive&&TrialProgress.GameCompleted,20);
 var old=SceneManager.GetActiveScene().handle;var button=Object.FindObjectsByType<NarrativeAction>().Single(a=>a.name=="NEW GAME");button.Press();
 await Wait(()=>SceneManager.GetActiveScene().handle!=old&&!PortalSceneTransition.IsActive,20);
 bool fresh=TrialProgress.FragmentCount==0&&!TrialProgress.TruthRevealed&&!TrialProgress.ExitKey&&!TrialProgress.GameCompleted;
 if(!fresh)throw new Exception("New game did not clear progress");xr=Object.FindAnyObjectByType<XROrigin>();var arrival=Object.FindObjectsByType<PortalArrivalPoint>().Single(a=>a.arrivalId=="MuseumStart");float error=Vector3.Distance(xr.Camera.transform.position,arrival.transform.position);if(error>.1f)throw new Exception("Wrong new game arrival");
 var report=new{passed=true,mode="Isolated Editor ending prerequisites injected; real NEW GAME tablet Press and formal scene transition",fresh,arrivalError=error};File.WriteAllText("Design/Babel_Blockout/NarrativeOnboarding/M7_NewGame.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
 }
}
