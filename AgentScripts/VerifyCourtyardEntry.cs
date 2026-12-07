using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using ArcheryTrial;
using BabelBlockout;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
public static class VerifyCourtyardEntry
{
    public static async Task<object> Main()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        typeof(TrialProgress).GetMethod("TryCollectA1Fragment",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
        SceneManager.LoadScene("Assets/Scenes/02_Village_Blockout.unity");
        await Until(()=>SceneManager.GetActiveScene().name=="02_Village_Blockout",8);
        var seq=Object.FindAnyObjectByType<TrialPortalSequence>();var portal=seq.portals[1];
        await Until(()=>portal.IsLit&&!portal.IsOpening,5);
        if(seq.PassedCount!=1||TrialProgress.HasA2Fragment)throw new Exception("A2 prerequisite state incorrect");
        var xr=Object.FindAnyObjectByType<XROrigin>();var body=xr.GetComponent<CharacterController>();
        bool was=body.enabled;body.enabled=false;xr.MoveCameraToWorldLocation(portal.transform.TransformPoint(new Vector3(0,0,-.8f)));body.enabled=was;
        float deadline=Time.realtimeSinceStartup+5;
        while(!PortalSceneTransition.IsActive&&Time.realtimeSinceStartup<deadline){body.Move(portal.transform.forward*.035f);await Task.Delay(16);}
        if(!PortalSceneTransition.IsActive)throw new Exception("A2 entry crossing did not trigger");
        await Until(()=>SceneManager.GetActiveScene().name=="04_Archery_Trial"&&!PortalSceneTransition.IsActive,20);
        var bow=Object.FindAnyObjectByType<ArcheryBow>();await Until(()=>bow.IsInShootingZone,3);
        var c=bow.Controller;float error=Vector3.Distance(bow.PlayerCamera.transform.position,new Vector3(0,1.65f,-.7f));
        if(error>.15f||c.CompletedTargets!=0||c.CurrentRound!=0||!c.useCourtyardRounds)throw new Exception("Entry pose/progress incorrect");
        var report=new{passed=true,source="Editor A1 prerequisite setup followed by physical A2 doorway crossing and actual scene transition",arrivalError=error,bow.IsInShootingZone,round=c.CurrentRound+1,targets=c.targets.Length,a2NotCollected=!TrialProgress.HasA2Fragment};
        File.WriteAllText("Design/Babel_Blockout/ArcheryTrial/CourtyardEntryVerification.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
    }
    static async Task Until(Func<bool> condition,float seconds){float end=Time.realtimeSinceStartup+seconds;while(!condition()){if(Time.realtimeSinceStartup>end)throw new Exception("Entry timeout");await Task.Delay(30);}}
}
