using System;
using System.IO;
using System.Threading.Tasks;
using ArcheryTrial;
using BabelBlockout;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
public static class VerifyCourtyardTravel
{
    public static async Task<object> Main()
    {
        var reward=Object.FindAnyObjectByType<ArcheryCourtyardReward>();
        if(!Application.isPlaying||reward==null||!TrialProgress.HasA2Fragment)throw new Exception("Run the courtyard course verification first");
        var body=reward.viewer.GetComponentInParent<CharacterController>();
        // Physical capsule movement along the full accessible side walk, not teleporting across the basin.
        await Walk(body,new Vector3(4.8f,body.transform.position.y,.5f));
        await Walk(body,new Vector3(4.8f,body.transform.position.y,12.45f));
        var door=reward.returnPortal;var camera=reward.viewer;
        float end=Time.realtimeSinceStartup+4;
        while(!PortalSceneTransition.IsActive&&Time.realtimeSinceStartup<end){body.Move(Vector3.forward*(2.4f*Time.deltaTime));await Task.Delay(15);}
        if(!PortalSceneTransition.IsActive)throw new Exception("Walking through the lit return arch did not travel");
        await Until(()=>SceneManager.GetActiveScene().name=="02_Village_Blockout"&&!PortalSceneTransition.IsActive,20);
        var sequence=Object.FindAnyObjectByType<TrialPortalSequence>();var xr=Object.FindAnyObjectByType<XROrigin>();
        if(sequence.PassedCount!=2||!sequence.portals[1].IsPassed||!sequence.portals[2].IsLit)throw new Exception("A2 did not unlock A3 on return");
        var arrival=Array.Find(Object.FindObjectsByType<PortalArrivalPoint>(),p=>p.arrivalId==TrialProgress.A2ReturnArrivalId);
        float error=Vector3.Distance(xr.Camera.transform.position,arrival.transform.position);
        if(error>.15f)throw new Exception("Wrong A2 return eye position: "+error);
        var report=new{passed=true,source="Editor capsule movement along courtyard side path and real scene transition",a1=TrialProgress.HasA1Fragment,a2=TrialProgress.HasA2Fragment,sequence.PassedCount,a3Lit=sequence.portals[2].IsLit,arrivalError=error};
        File.WriteAllText("Design/Babel_Blockout/ArcheryTrial/CourtyardTravelVerification.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
    }
    static async Task Walk(CharacterController body,Vector3 goal)
    {
        float end=Time.realtimeSinceStartup+12;
        while(Time.realtimeSinceStartup<end)
        {
            Vector3 delta=goal-body.transform.position;delta.y=0;if(delta.magnitude<.10f)return;
            body.Move(Vector3.ClampMagnitude(delta,2.5f*.016f));await Task.Delay(16);
        }
        throw new Exception("Side path blocked near "+body.transform.position+" heading "+goal);
    }
    static async Task Until(Func<bool> condition,float seconds){float end=Time.realtimeSinceStartup+seconds;while(!condition()){if(Time.realtimeSinceStartup>end)throw new Exception("Travel timeout");await Task.Delay(30);}}
}
