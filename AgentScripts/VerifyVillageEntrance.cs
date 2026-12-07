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

// Hardware-free checks against the real XR locomotion providers. Runtime changes disappear on Stop.
public static class VerifyVillageEntrance
{
    public static async Task<object> Main()
    {
        if(!Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/Scenes/02_Village_Blockout.unity")
            throw new Exception("Start Play in village first.");
        int frame=Time.frameCount;
        var xr=UnityEngine.Object.FindAnyObjectByType<XROrigin>();
        var move=xr.GetComponentInChildren<DynamicMoveProvider>();
        var teleport=xr.GetComponentInChildren<TeleportationProvider>();
        xr.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Device;
        xr.CameraYOffset=1.65f;xr.Camera.transform.localPosition=Vector3.zero;xr.Camera.transform.localRotation=Quaternion.identity;
        move.leftHandMoveInput.inputSourceMode=XRInputValueReader.InputSourceMode.ManualValue;
        move.leftHandMoveInput.manualValue=Vector2.zero;
        move.rightHandMoveInput.inputSourceMode=XRInputValueReader.InputSourceMode.Unused;
        xr.transform.rotation=Quaternion.identity;
        teleport.QueueTeleportRequest(new TeleportRequest{destinationPosition=new Vector3(0,7.48f,21),destinationRotation=Quaternion.identity,matchOrientation=MatchOrientation.WorldSpaceUp});
        await Task.Delay(600);
        var start=xr.transform.position;
        if(Vector3.Distance(start,new Vector3(0,7.48f,21))>.5f)throw new Exception("Gate teleport failed: "+start);
        try {move.leftHandMoveInput.manualValue=Vector2.up;await Task.Delay(2300);}
        finally {move.leftHandMoveInput.manualValue=Vector2.zero;}
        var walked=xr.transform.position;
        if(walked.z<25.4f||Mathf.Abs(walked.x)>.5f||Mathf.Abs(walked.y-7.48f)>.5f)
            throw new Exception("Walking through old doorway is blocked: "+walked);
        var floor=GameObject.Find("Vestibule floor");
        var area=floor.GetComponent<TeleportationArea>();
        if(area==null||area.teleportationProvider!=teleport||!area.colliders.Contains(floor.GetComponent<Collider>()))
            throw new Exception("Vestibule teleport area is not wired to current XR provider.");
        var floorHit=Physics.RaycastAll(new Vector3(0,9,29),Vector3.down,3,~0,QueryTriggerInteraction.Ignore)
            .OrderBy(h=>h.distance).First();
        if(floorHit.collider.GetComponent<TeleportationArea>()==null)throw new Exception("Destination floor cannot be selected for teleport.");
        teleport.QueueTeleportRequest(new TeleportRequest{destinationPosition=new Vector3(0,7.48f,29),destinationRotation=Quaternion.identity,matchOrientation=MatchOrientation.WorldSpaceUp});
        await Task.Delay(600);
        var destination=xr.transform.position;
        if(Vector3.Distance(destination,new Vector3(0,7.48f,29))>.5f)throw new Exception("Vestibule teleport failed: "+destination);
        var bypass=new[]{-1,1}.Select(side=>new {side,obstacles=Physics.OverlapCapsule(new Vector3(side*4.6f,.45f,-3.79f),new Vector3(side*4.6f,1.5f,-3.79f),.25f,~0,QueryTriggerInteraction.Ignore)
            .Where(c=>!c.transform.IsChildOf(xr.transform)).Select(c=>c.name).ToArray()}).ToArray();
        if(bypass.Any(b=>b.obstacles.Length>0))throw new Exception("Basin bypass is obstructed.");
        int frames=Time.frameCount-frame;
        if(frames<20)throw new Exception("Player loop did not advance.");
        int cameras=UnityEngine.Object.FindObjectsByType<Camera>().Count(c=>c.isActiveAndEnabled);
        int listeners=UnityEngine.Object.FindObjectsByType<AudioListener>().Count(c=>c.isActiveAndEnabled);
        if(cameras!=1||listeners!=1)throw new Exception("Duplicate camera/listener.");
        var result=new {passed=true,framesAdvanced=frames,gate=start.ToString("F3"),walkedIntoVestibule=walked.ToString("F3"),teleportedIntoVestibule=destination.ToString("F3"),floorHit=floorHit.collider.name,bypassClear=true,activeCameras=cameras,activeListeners=listeners,hardwareTested=false};
        File.WriteAllText("Design/Babel_Blockout/DoorGuidance/PlayModeVerification.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
        return result;
    }
}
