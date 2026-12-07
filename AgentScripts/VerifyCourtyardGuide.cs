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
public static class VerifyCourtyardGuide
{
    public static async Task<object> Main()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        typeof(TrialProgress).GetMethod("ResetSession",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
        SceneManager.LoadScene("Assets/Scenes/02_Village_Blockout.unity");
        await Until(()=>SceneManager.GetActiveScene().name=="02_Village_Blockout",10);
        var guide=Object.FindAnyObjectByType<ArcheryNpcWordReveal>();
        if(guide==null)throw new Exception("Village guide missing");
        var xr=Object.FindAnyObjectByType<XROrigin>();var body=xr.GetComponent<CharacterController>();
        body.enabled=false;xr.MoveCameraToWorldLocation(guide.transform.position+new Vector3(0,1.65f,-2.5f));body.enabled=true;
        xr.Camera.transform.LookAt(guide.dialogue.transform.position-Vector3.up*.55f);
        await Task.Delay(250);
        if(!guide.dialogueGroup.activeInHierarchy||!guide.dialogue.text.Contains("///"))throw new Exception("Pre-fragment words missing");
        string before=guide.dialogue.text;
        typeof(TrialProgress).GetMethod("TryCollectA2Fragment",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
        await Task.Delay(150);
        if(!guide.dialogue.text.Contains("VOICE")||!guide.dialogueGroup.activeInHierarchy)throw new Exception("Readable words not revealed");
        var result=new{passed=true,source="Isolated Editor progress fixture; reward pickup tested separately",before,after=guide.dialogue.text,guidePosition=guide.transform.position.ToString(),bubbleVisible=guide.dialogueGroup.activeInHierarchy};
        File.WriteAllText("Design/Babel_Blockout/ArcheryTrial/CourtyardGuideVerification.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
    }
    static async Task Until(Func<bool> f,float s){float end=Time.realtimeSinceStartup+s;while(!f()){if(Time.realtimeSinceStartup>end)throw new Exception("Scene timeout");await Task.Delay(30);}}
}
