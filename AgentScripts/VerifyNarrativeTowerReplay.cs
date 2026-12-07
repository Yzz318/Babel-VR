using System;using System.IO;using System.Reflection;using System.Threading.Tasks;using BabelBlockout;using BabelBlockout.Narrative;using Unity.XR.CoreUtils;using UnityEngine;using Object=UnityEngine.Object;
public static class VerifyNarrativeTowerReplay
{
 static object Call(string n,params object[] a)=>typeof(TrialProgress).GetMethod(n,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,a);
 static void Check(bool c,string m){if(!c)throw new Exception(m);}
 static void Place(Vector3 pos){var xr=Object.FindAnyObjectByType<XROrigin>();var b=xr.GetComponent<CharacterController>();b.enabled=false;xr.MoveCameraToWorldLocation(pos);b.enabled=true;Physics.SyncTransforms();}
 public static async Task<object> Main()
 {
 var d=Object.FindAnyObjectByType<NarrativeDirector>();if(!Application.isPlaying||d==null)throw new Exception("Village Play required");
 foreach(var id in new[]{TrialProgress.PoolFragment,TrialProgress.A1Fragment,TrialProgress.A2Fragment,TrialProgress.A3Fragment})Call("TryCollectFragment",id);
 var parent=d.dialogue.bubble.transform.parent;var local=d.dialogue.bubble.transform.localPosition;
 Place(d.actor.transform.position+Vector3.back*2+Vector3.up*1.65f);await Task.Delay(120);for(int i=0;i<6;i++)d.dialogue.Next();Check(TrialProgress.TruthRevealed,"truth complete");
 d.repeatAt=.1f;d.pulseAt=.2f;d.textAt=.3f;await Task.Delay(650);Check(d.objective.text.StartsWith("ENTER THE TOWER")&&d.HintLevel==0&&d.actor.Gesture==NpcGesture.Point,"finished story cannot overwrite objective");
 Place(d.towerTarget.TransformPoint(new Vector3(0,0,-1.6f)));d.ReplayAtTower();await Task.Delay(100);var world=d.dialogue.bubble.transform.position;Check(d.dialogue.bubble.transform.parent==null&&d.dialogue.speaker==d.towerTarget,"independent tower anchor");
 Place(d.towerTarget.TransformPoint(new Vector3(1,0,-1.7f)));await Task.Delay(450);Check(Vector3.Distance(world,d.dialogue.bubble.transform.position)<.02f,"actor rotation does not orbit tower caption");
 d.Replay();await Task.Delay(100);Check(d.dialogue.speaker==d.towerTarget&&Vector3.Distance(world,d.dialogue.bubble.transform.position)<.02f,"tower bubble replay stays at tower");
 Place(d.actor.transform.position+Vector3.back*2+Vector3.up*1.65f);await Task.Delay(150);Check(d.dialogue.speaker==d.actor.transform&&d.dialogue.bubble.transform.parent==parent&&Vector3.Distance(local,d.dialogue.bubble.transform.localPosition)<.01f,"leaving tower restores authored NPC pose");d.Replay();await Task.Delay(50);Check(d.dialogue.InRange&&d.dialogue.ReadingTruth,"NPC can replay after tower");d.dialogue.SkipTruth();
 var report=new{passed=true,mode="Isolated Editor prerequisites; actual director/presenter updates, simulated viewer poses, NEXT/skip methods",towerCaptionStable=true,npcCaptionRestored=true,objectivePreserved=true};File.WriteAllText("Design/Babel_Blockout/NarrativeOnboarding/M7_TowerReplay.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
 }
}
