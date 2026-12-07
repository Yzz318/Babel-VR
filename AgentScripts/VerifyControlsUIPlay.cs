using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using BabelBlockout;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump;

public static class VerifyControlsUIPlay
{
    const string Output = "Design/Babel_Blockout/ControlsUI/";
    public static async Task Run()
    {
        try
        {
            if(!Application.isPlaying || SceneManager.GetActiveScene().name!="01_Museum_Blockout") throw new Exception("Play 01 first");
            var rig=UnityEngine.Object.FindAnyObjectByType<XROrigin>();
            var museumCanvas=UnityEngine.Object.FindObjectsByType<Canvas>().Single(c=>c.renderMode==RenderMode.WorldSpace);
            Require(!museumCanvas.transform.IsChildOf(rig.transform),"Tutorial must be world anchored");
            var uiBefore=museumCanvas.transform.position;
            Capture(rig.Camera,"01_Play_Entrance.png");
            var move=rig.GetComponentInChildren<ContinuousMoveProvider>();
            var oldRight=move.rightHandMoveInput;
            var walking=new XRInputValueReader<Vector2>("Tutorial QA walking"){inputSourceMode=XRInputValueReader.InputSourceMode.ManualValue};
            float moved;
            try {
                move.rightHandMoveInput=walking;
                var before=rig.Camera.transform.position;
                walking.manualValue=Vector2.up;
                await Task.Delay(450);
                walking.manualValue=Vector2.zero;
                await Task.Delay(100);
                moved=Vector3.ProjectOnPlane(rig.Camera.transform.position-before,Vector3.up).magnitude;
                Require(moved>.15f,"Movement did not advance");
                Require(Vector3.Distance(uiBefore,museumCanvas.transform.position)<.001f,"UI follows the player");
            } finally {walking.manualValue=Vector2.zero; if(move!=null)move.rightHandMoveInput=oldRight;}
            var portal=UnityEngine.Object.FindAnyObjectByType<PaintingScenePortal>();
            var body=rig.GetComponent<CharacterController>();
            bool wasEnabled=body!=null && body.enabled;
            if(wasEnabled)body.enabled=false;
            rig.transform.position+=portal.GetComponent<BoxCollider>().bounds.center-rig.Camera.transform.position;
            if(wasEnabled)body.enabled=true;
            await Wait(()=>SceneManager.GetActiveScene().name=="02_Village_Blockout",20,"Painting did not load 02");
            await Wait(()=>!PortalSceneTransition.IsActive,15,"Arrival did not finish");
            await Task.Delay(500);
            var villageRig=UnityEngine.Object.FindAnyObjectByType<XROrigin>();
            var arrival=UnityEngine.Object.FindObjectsByType<PortalArrivalPoint>().Single(p=>string.IsNullOrEmpty(p.arrivalId));
            float arrivalError=Vector3.Distance(villageRig.Camera.transform.position,arrival.transform.position);
            Require(arrivalError<.05f,"Arrival eye is off marker");
            var canvases=UnityEngine.Object.FindObjectsByType<Canvas>().Where(c=>c.renderMode==RenderMode.WorldSpace).ToArray();
            Require(canvases.Length>0,"No controls UI after arrival");
            Require(museumCanvas==null,"Museum UI persisted into village");
            var jump=villageRig.GetComponentInChildren<JumpProvider>();
            bool jumpEnabled=jump!=null && jump.isActiveAndEnabled && jump.jumpInput.inputActionReferencePerformed.action.enabled;
            Require(jumpEnabled,"Village jump action is not enabled");
            Capture(villageRig.Camera,"02_Play_AfterPainting.png");
            var report=new {passed=true,hardwareTested=false,museumMovementMetres=moved,worldAnchored=true,paintingTransition=true,arrivalError,
                villageCanvasNames=canvases.Select(c=>c.name).ToArray(),villageJumpActionEnabled=jumpEnabled};
            Write(report);
        }
        catch(Exception e){Write(new{passed=false,error=e.ToString()});Debug.LogException(e);}
    }
    static async Task Wait(Func<bool> ready,float seconds,string error){float end=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>end)throw new Exception(error);await Task.Delay(30);}}
    static void Require(bool b,string error){if(!b)throw new Exception(error);}
    static void Write(object report){var t=Type.GetType("Newtonsoft.Json.JsonConvert, Newtonsoft.Json");File.WriteAllText(Output+"PlayVerification.json",(string)t.GetMethod("SerializeObject",new[]{typeof(object)}).Invoke(null,new[]{report}));}
    static void Capture(Camera camera,string filename){
        var rt=new RenderTexture(1600,1000,24,RenderTextureFormat.ARGB32);var target=camera.targetTexture;var active=RenderTexture.active;float aspect=camera.aspect;var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false);
        try{camera.aspect=1.6f;camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,1000),0,0);tex.Apply();File.WriteAllBytes(Output+filename,tex.EncodeToPNG());}
        finally{camera.targetTexture=target;camera.aspect=aspect;RenderTexture.active=active;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);}}
}
