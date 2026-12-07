// PLAY MODE verification in 02_Village_Blockout (fresh session). No scene saves.
// Old fly oldUnknown -> walks to pool, pickup appears -> player walks in -> Pool_01 -> oldEnglish, A1 lit.
using System; using System.IO; using System.Linq; using System.Reflection; using System.Threading.Tasks; using BabelBlockout; using BabelBlockout.Narrative; using Unity.XR.CoreUtils; using UnityEngine; using Object=UnityEngine.Object;
public static class VerifyPoolGuide
{
    public static async Task<object> Main()
    {
        if(!Application.isPlaying)throw new Exception("Play required");
        var old=Object.FindObjectsByType<ScriptDialogueActor>().Single(a=>a.role==ScriptSpeaker.OldFly);var pool=old.poolPickup;var d=old.presenter;var guide=d.actor;
        var director=Object.FindAnyObjectByType<NarrativeDirector>();var xr=Object.FindAnyObjectByType<XROrigin>();var body=xr.GetComponent<CharacterController>();
        Require(pool!=null,"poolPickup linked");Require(!TrialProgress.HasPoolFragment&&!pool.enabled&&!pool.visual.gameObject.activeSelf,"pickup hidden before talking");
        typeof(TrialProgress).GetMethod("MarkDialogueSeen",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,new object[]{"script:arrival:done"});
        var start=guide.transform.position;
        Place(start+Vector3.back*2.4f+Vector3.up*1.6f);await Wait(()=>d.ScriptRunning&&d.ScriptSection=="oldUnknown","oldUnknown starts",5);
        for(int i=0;i<40&&d.ScriptRunning;i++){d.Next();await Task.Delay(40);}
        Require(!d.ScriptRunning,"oldUnknown finished");Require(!TrialProgress.HasPoolFragment,"no direct handoff");
        await Task.Delay(100);Require(pool.enabled&&pool.visual.gameObject.activeInHierarchy,"pickup revealed");Require(guide.Walking,"old fly walks to pool");
        await Wait(()=>!guide.Walking,"old fly reaches pool stop",20);var stop=guide.transform.position;
        Place(new Vector3(-.45f,0,-8.4f)+Vector3.up*(xr.Camera.transform.position.y));await Task.Delay(150);Require(!TrialProgress.HasPoolFragment,"not collected from afar");
        await Walk(body,new Vector3(-.45f,body.transform.position.y,-6.75f),15);await Task.Delay(400);
        Require(TrialProgress.HasPoolFragment&&TrialProgress.FragmentCount==1,"Pool_01 collected at pool");
        Require(d.ScriptRunning&&d.ScriptSection=="oldEnglish","old fly speaks English after pickup");
        await Task.Delay(2100);bool a1=director.trials.portals[0].IsLit;Require(a1,"A1 awakened");
        var result=new{passed=true,mode="Editor Play Mode, 02 fresh session; arrival flag injected, dialogue paged by Next(), player walked by CharacterController",npcStart=start.ToString(),npcStop=stop.ToString(),section=d.ScriptSection,a1};
        File.WriteAllText("Design/Babel_Blockout/NarrativeOnboarding/PoolGuide_Verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
    }
    static void Require(bool c,string m){if(!c)throw new Exception(m);}
    static void Place(Vector3 eye){var xr=Object.FindAnyObjectByType<XROrigin>();var b=xr.GetComponent<CharacterController>();bool e=b.enabled;b.enabled=false;xr.MoveCameraToWorldLocation(eye);b.enabled=e;Physics.SyncTransforms();}
    static async Task Wait(Func<bool> ok,string why,float s){float end=Time.realtimeSinceStartup+s;while(!ok()){if(Time.realtimeSinceStartup>end)throw new Exception("Timeout: "+why);await Task.Delay(50);}}
    static async Task Walk(CharacterController b,Vector3 goal,float seconds){float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end){var delta=goal-b.transform.position;delta.y=0;if(delta.magnitude<.1f)return;b.Move(Vector3.ClampMagnitude(delta,2.3f*.016f)+Vector3.down*.01f);await Task.Delay(16);}throw new Exception("Walk blocked at "+b.transform.position);}
}
