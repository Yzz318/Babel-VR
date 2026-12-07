using System; using System.IO; using System.Linq; using System.Threading.Tasks; using BabelBlockout; using BabelBlockout.Narrative; using Unity.XR.CoreUtils; using UnityEngine; using Object=UnityEngine.Object;
public static class VerifyNarrativePool
{
 public static async Task<object> Main(){
 if(!Application.isPlaying)throw new Exception("Play required");var actor=Object.FindAnyObjectByType<NarrativeDirector>();var pool=Object.FindObjectsByType<FragmentPickup>().Single(p=>p.kind==PickupKind.Pool);var body=actor.viewer.GetComponentInParent<CharacterController>();var xr=body.GetComponent<XROrigin>();
 Require(!TrialProgress.HasPoolFragment&&!actor.trials.portals[0].IsLit,"new game pool and A1 locked");Require(!actor.dialogue.subtitle.text.Contains("YOU"),"initial gibberish");Require(Object.FindObjectsByType<ArcheryTrial.ArcheryNpcWordReveal>().Length==0,"single subtitle owner");
 int events=0;Action<string> collect=_=>events++;TrialProgress.FragmentCollected+=collect;
 int start=Time.frameCount;await Walk(body,new Vector3(-.45f,body.transform.position.y,-6.75f),15);await Task.Delay(400);
 Require(TrialProgress.HasPoolFragment&&TrialProgress.FragmentCount==1,"pool safely collected without a jump");Require(actor.dialogue.subtitle.text.Contains("YOU")&&actor.dialogue.subtitle.text.Contains("COME"),"first known words");
 Require(!NarrativeStory.Load().IsKnown("HOME")&&!NarrativeStory.Load().IsKnown("DOOR"),"only initial lexicon");await Walk(body,new Vector3(-.45f,body.transform.position.y,-8.1f),3);await Walk(body,new Vector3(-.45f,body.transform.position.y,-6.75f),3);
 Require(events==1,"once-only event");await Task.Delay(2100);Require(actor.trials.portals[0].IsLit&&!actor.trials.portals[0].IsOpening,"A1 awakened");Require(actor.trials.portals.Skip(1).All(p=>!p.IsLit),"later doors sealed");
 TrialProgress.FragmentCollected-=collect;var result=new{passed=true,source="Editor Play Mode: CharacterController walked arrival-to-pool, no fragment injection",frames=Time.frameCount-start,events,eye=xr.Camera.transform.position.ToString(),words=actor.dialogue.subtitle.text};File.WriteAllText("Design/Babel_Blockout/NarrativeOnboarding/M2_Pool.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
 }
 static void Require(bool c,string m){if(!c)throw new Exception(m);}
 static async Task Walk(CharacterController b,Vector3 goal,float seconds){float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end){var delta=goal-b.transform.position;delta.y=0;if(delta.magnitude<.1f)return;b.Move(Vector3.ClampMagnitude(delta,2.3f*.016f)+Vector3.down*.01f);await Task.Delay(16);}throw new Exception("Walk blocked at "+b.transform.position);}
}
