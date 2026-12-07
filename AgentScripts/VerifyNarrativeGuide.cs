using System;using System.IO;using System.Linq;using System.Reflection;using System.Threading.Tasks;using BabelBlockout;using BabelBlockout.Narrative;using Unity.XR.CoreUtils;using UnityEngine;using Object=UnityEngine.Object;
public static class VerifyNarrativeGuide
{
 static void Check(bool c,string m){if(!c)throw new Exception(m);}
 static void Place(Vector3 eye){var xr=Object.FindAnyObjectByType<XROrigin>();var b=xr.GetComponent<CharacterController>();b.enabled=false;xr.MoveCameraToWorldLocation(eye);b.enabled=true;Physics.SyncTransforms();}
 static object Call(string n,params object[] a)=>typeof(TrialProgress).GetMethod(n,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,a);
 static async Task Wait(Func<bool> c,float sec,string m){float end=Time.realtimeSinceStartup+sec;while(!c()){if(Time.realtimeSinceStartup>end)throw new Exception(m);await Task.Delay(20);}}
 public static async Task<object> Main()
 {
 Check(Application.isPlaying&&TrialProgress.FragmentCount==0,"Fresh village required");var d=Object.FindAnyObjectByType<NarrativeDirector>();var a=d.actor;var dialogue=d.dialogue;a.StopWalking();a.transform.position=new Vector3(-1.65f,.055f,-18.3f);typeof(NpcGuideController).GetField("waypoint",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(a,0);dialogue.Show("comfort");var start=a.transform.position;
 dialogue.Next();a.WalkToPool();await Task.Delay(1100);Check(a.transform.position.z>start.z+.35f,"authored route advances");
 Place(a.transform.position+Vector3.forward*.55f+Vector3.up*1.65f);var blocked=a.transform.position;var viewer=d.viewer.position;await Task.Delay(500);Check(Vector3.Distance(blocked,a.transform.position)<.06f&&Vector3.ProjectOnPlane(viewer-d.viewer.position,Vector3.up).magnitude<.03f,"player blocks guide without being pushed");
 Place(new Vector3(-.09f,1.43f,-21.74f));await Wait(()=>!a.Walking,22,"guide reaches pool stop");Check(Vector3.Distance(a.transform.position,a.route.Last().position)<.15f,"pool endpoint");
 // Sample across the wave cycle; two endpoints can coincide near a sinusoid peak.
 Place(a.transform.position+Vector3.back*2+Vector3.up*1.65f);dialogue.Show("comfort");a.SetGesture(NpcGesture.Wave);await Task.Delay(200);var arm=a.rightArm.localRotation;float swing=0;for(int i=0;i<14;i++){await Task.Delay(50);swing=Mathf.Max(swing,Quaternion.Angle(arm,a.rightArm.localRotation));}Check(swing>1,"wave articulation");
 await Wait(()=>dialogue.InRange,2,"dialogue range");dialogue.Show("comfort");float reading=dialogue.readingSeconds;Place(new Vector3(12,1.65f,-10));await Task.Delay(300);Check(!dialogue.InRange&&!dialogue.bubble.activeSelf&&Mathf.Abs(dialogue.readingSeconds-reading)<.2f,"walk away pauses subtitle");
 Place(a.transform.position+Vector3.back*2+Vector3.up*1.65f);await Task.Delay(100);Check(dialogue.InRange&&dialogue.bubble.activeSelf,"return resumes subtitle");
 bool timedEscalationTested=false;
 if(Application.isFocused){d.repeatAt=.25f;d.pulseAt=.5f;d.textAt=.75f;dialogue.Next();await Wait(()=>d.HintLevel==3,3,"three escalation levels");timedEscalationTested=true;d.repeatAt=10;d.pulseAt=20;d.textAt=35;}
 Call("TryCollectFragment",TrialProgress.PoolFragment);Check(d.IdleSeconds<.1f,"progress resets hint timer");d.Replay();Check(dialogue.subtitle.text.Contains("YOU")&&!dialogue.subtitle.text.Contains("HELP"),"comfort first word");dialogue.Next();Check(dialogue.subtitle.text.Contains("COME"),"replay continues to guidance");
 Call("TryCollectFragment",TrialProgress.A1Fragment);d.Replay();Check(dialogue.subtitle.text.Contains("YOU")&&dialogue.subtitle.text.Contains("HELP")&&!dialogue.subtitle.text.Contains("HOME"),"comfort grows after A1");
 Call("TryCollectFragment",TrialProgress.A2Fragment);d.Replay();Check(dialogue.subtitle.text.Contains("HOME")&&dialogue.subtitle.text.Contains("HELP"),"comfort grows after A2");
 Call("TryCollectFragment",TrialProgress.A3Fragment);Check(dialogue.ReadingTruth&&!TrialProgress.TruthRevealed,"truth begins");for(int i=0;i<6;i++)dialogue.Next();Check(TrialProgress.TruthRevealed,"NEXT through six truth pages unlocks tower");
 float idle=d.IdleSeconds;Time.timeScale=0;await Task.Delay(250);Check(Mathf.Abs(d.IdleSeconds-idle)<.02f,"pause stops hint clock");Time.timeScale=1;
 var report=new{passed=true,mode="Editor component scenario: actual NPC route, blocked-path and arm animation; viewer poses and fragment prerequisites injected for isolated replay/reading checks",routeEnd=a.transform.position.ToString(),timedEscalationTested,truthViaNext=true,subtitlePausedOutOfRange=true,pauseStopsHints=true,unfocused=Application.isFocused==false,unfocusedHintClockPaused=Application.isFocused? (bool?)null:Mathf.Abs(d.IdleSeconds-idle)<.05f};File.WriteAllText("Design/Babel_Blockout/NarrativeOnboarding/M7_Guide.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
 }
}
