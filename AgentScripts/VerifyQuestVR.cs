using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

// Hardware-free Play-mode checks, using the real locomotion providers.
// All input and tracking overrides are runtime-only and disappear on Stop.
public static class VerifyQuestVR
{
    static XROrigin Origin()=>UnityEngine.Object.FindAnyObjectByType<XROrigin>();
    static DynamicMoveProvider Move(XROrigin xr)=>xr.GetComponentInChildren<DynamicMoveProvider>();
    static void Prepare(XROrigin xr)
    {
        xr.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Device;
        xr.CameraYOffset=1.65f;
        xr.Camera.transform.localPosition=Vector3.zero;
        var move=Move(xr);
        move.leftHandMoveInput.inputSourceMode=XRInputValueReader.InputSourceMode.ManualValue;
        move.leftHandMoveInput.manualValue=Vector2.zero;
        move.rightHandMoveInput.inputSourceMode=XRInputValueReader.InputSourceMode.Unused;
    }
    public static async Task<string> Main()
    {
        if(!Application.isPlaying||!SceneManager.GetActiveScene().path.Contains("01_Museum_Blockout"))throw new Exception("Start Play in 01 first.");
        int startFrame=Time.frameCount;
        var xr=Origin(); Prepare(xr);
        await Task.Delay(300);
        var spawn=xr.transform.position;
        var move=Move(xr);
        move.leftHandMoveInput.manualValue=Vector2.left;
        await Task.Delay(1800);
        move.leftHandMoveInput.manualValue=Vector2.zero;
        float wallX=xr.transform.position.x;
        if(wallX< -1.5f || wallX>-.5f)throw new Exception("Corridor wall collision failed: "+wallX);
        var body=xr.GetComponent<CharacterController>();
        body.enabled=false;xr.transform.position=spawn;body.enabled=true;
        move.leftHandMoveInput.manualValue=Vector2.up;
        float started=Time.realtimeSinceStartup;
        while(SceneManager.GetActiveScene().path.Contains("01_Museum_Blockout")&&Time.realtimeSinceStartup-started<10f)
            await Task.Delay(50);
        if(!SceneManager.GetActiveScene().path.Contains("02_Village_Blockout"))
            throw new Exception("Walking into painting failed to load Village; player="+xr.transform.position);
        await Task.Delay(300);
        xr=Origin(); Prepare(xr);
        await Task.Delay(300);
        var arrival=xr.transform.position;
        if(Vector2.Distance(new Vector2(arrival.x,arrival.z),new Vector2(0,-13.5f))>.15f)
            throw new Exception("Wrong Village arrival: "+arrival);
        // Teleportation to the gate platform goes through the real provider/mediator/body transformer.
        var provider=xr.GetComponentInChildren<TeleportationProvider>();
        provider.QueueTeleportRequest(new TeleportRequest{destinationPosition=new Vector3(0,7.55f,21),matchOrientation=MatchOrientation.WorldSpaceUp,destinationRotation=Quaternion.identity});
        await Task.Delay(500);
        var teleported=xr.transform.position;
        if(Vector3.Distance(teleported,new Vector3(0,7.55f,21))>.4f)throw new Exception("Teleport provider failed: "+teleported);
        if(Time.frameCount<=startFrame+30)throw new Exception("Player loop did not advance.");
        var cameras=UnityEngine.Object.FindObjectsByType<Camera>().Count(c=>c.isActiveAndEnabled);
        var listeners=UnityEngine.Object.FindObjectsByType<AudioListener>().Count(c=>c.isActiveAndEnabled);
        if(cameras!=1||listeners!=1)throw new Exception("Duplicate active camera/listener: "+cameras+"/"+listeners);
        var json=Newtonsoft.Json.JsonConvert.SerializeObject(new{wallCollisionX=wallX,walkedThroughPainting=true,arrival=arrival.ToString(),teleportDestination=teleported.ToString(),framesAdvanced=Time.frameCount-startFrame,activeCameras=cameras,activeListeners=listeners,hardwareTested=false},Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText("Design/Babel_Blockout/VR_Preview/quest-play-verification.json",json);
        return json;
    }
}
