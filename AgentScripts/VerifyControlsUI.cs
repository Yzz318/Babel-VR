// READ-ONLY Edit verification (Main); Play verifies real Input System Y presses across six scenes.
// Writes ControlsUI reports/screenshots only. Main restores original scene setup; Play ends in Boss.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using BabelBlockout;
using BabelBlockout.Narrative;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using TMPro;
using Object=UnityEngine.Object;

public static class VerifyControlsUI
{
    static readonly Dictionary<int,XRSimulatedControllerState> DeviceStates=new Dictionary<int,XRSimulatedControllerState>();
    const string Output="Design/Babel_Blockout/ControlsUI/";
    static readonly string[] Names={"01_Museum_FinalRender","02_Village_Blockout","03_LavaPillar_Blockout","04_Archery_Trial","05","Boss"};
    static void Check(bool b,string reason){if(!b)throw new Exception(reason);}
    static T[] All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
    static object Content(Transform t)=>new{text=t.GetComponentsInChildren<TMP_Text>(true).Select(x=>new{x.name,x.text}).ToArray(),images=t.GetComponentsInChildren<UnityEngine.UI.RawImage>(true).Select(i=>new{i.name,texture=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(i.texture))}).ToArray()};
    static void OriginalContent(NarrativePlayerInput input,string scene)
    {
        var baseline=Newtonsoft.Json.Linq.JArray.Parse(File.ReadAllText(Output+"Contents.json")).Single(j=>(string)j["scene"]==scene)["content"];
        Check(Newtonsoft.Json.Linq.JToken.DeepEquals(baseline,Newtonsoft.Json.Linq.JToken.FromObject(Content(input.controlsBoard))),"Original controls content preserved: "+scene);
    }
    public static object Main()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling,"Idle Edit Mode required");
        for(int i=0;i<SceneManager.sceneCount;i++)Check(!SceneManager.GetSceneAt(i).isDirty,"Unsaved changes preserved");
        Directory.CreateDirectory(Output);var setup=EditorSceneManager.GetSceneManagerSetup();var reports=new List<object>();
        try{foreach(var name in Names){
            var s=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");var input=All<NarrativePlayerInput>(s).Single();
            Check(input.viewer==All<XROrigin>(s).Single().Camera.transform,"Correct XR viewer: "+name);
            Check(input.controlsBoard!=null&&!input.controlsBoard.gameObject.activeSelf,"Controls default hidden: "+name);OriginalContent(input,name);
            Check(input.controlsBoard.Find("General controls")!=null,"General controls in every scene");
            if(name=="05"||name=="Boss")Check(input.controlsBoard.Find("Scene help")==null,"05 / Boss general-only, no scene hints");
            else Check(input.controlsBoard.Find("Scene help")!=null,"Scene-specific help present");
            Check(input.controlsBoard.GetComponentsInChildren<Collider>(true).Length==0,"Controls must not capture selections");
            Check(input.controlsBoard.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).All(g=>!g.raycastTarget),"Controls pointer pass-through");
            foreach(var d in All<DialoguePresenter>(s))Check(d.triggerPaging&&d.nextButton==null&&d.skipButton==null,"Cloud buttons removed");
            if(name.StartsWith("03"))Check(input.controlsBoard.GetComponentsInChildren<TMP_Text>(true).Any(t=>t.text.Contains("LEAP WITH YOUR BODY")),"A1 keeps body-motion instructions");
            if(name.StartsWith("04"))Check(input.controlsBoard.GetComponentsInChildren<TMP_Text>(true).Any(t=>t.text.Contains("RESTORE 15 LOST WORDS")),"A2 keeps its bow instructions");
            var original=input.transform.Find("Controls | preserved originals");
            if(name.StartsWith("03")||name.StartsWith("04")){
                // A1 (03) shows a copy of the scene's paper hop board (2026-12-08): check it describes arm flapping.
                var help=input.controlsBoard.Find("Scene help");
                var shown=help.GetComponentsInChildren<TMP_Text>(true).Single(t=>t.name==(name.StartsWith("03")?"Instructions":"Scene instructions")).text;
                if(name.StartsWith("03"))Check(shown.Contains("flap")&&!shown.Contains("glide"),"A1 help describes arm flapping: "+name);
                else{string raw=original.GetComponentsInChildren<TMP_Text>(true).Single(t=>t.name=="Bow controls").text;
                Check(shown==raw,"Scene instructions copied verbatim: "+name);}
            }
            reports.Add(new{scene=name,defaultHidden=true,originalContent=true});
        }}finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        var report=new{passed=true,mode="Edit",hardwareTested=false,scenes=reports};File.WriteAllText(Output+"SceneVerification.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
    }
    static async Task Button(XRSimulatedController device,string name,float value){if(!DeviceStates.TryGetValue(device.deviceId,out var state))state=new XRSimulatedControllerState{isTracked=true,trackingState=3,devicePosition=new Vector3(.35f,-.4f,.4f),deviceRotation=Quaternion.identity};
        var button=name=="triggerPressed"?ControllerButton.TriggerButton:name=="gripPressed"?ControllerButton.GripButton:ControllerButton.SecondaryButton;
        state=state.WithButton(button,value>.5f);if(button==ControllerButton.TriggerButton)state.trigger=value;
        DeviceStates[device.deviceId]=state;InputSystem.QueueStateEvent(device,state);await Task.Delay(110);}
    public static async Task<object> Play()
    {
        Check(Application.isPlaying,"Play Mode required");Directory.CreateDirectory(Output);
        var left=InputSystem.AddDevice<XRSimulatedController>("Controls QA left");var right=InputSystem.AddDevice<XRSimulatedController>("Controls QA right");
        InputSystem.SetDeviceUsage(left,UnityEngine.InputSystem.CommonUsages.LeftHand);InputSystem.SetDeviceUsage(right,UnityEngine.InputSystem.CommonUsages.RightHand);
        var reports=new List<object>();
        try{foreach(var name in Names){
            if(SceneManager.GetActiveScene().name!=name){var op=SceneManager.LoadSceneAsync("Assets/Scenes/"+name+".unity");while(!op.isDone)await Task.Delay(25);}
            await Task.Delay(180);var input=Object.FindAnyObjectByType<NarrativePlayerInput>();
            var boss=Object.FindAnyObjectByType<BabelBlockout.Boss.BossChaseController>();if(boss!=null)boss.manualSimulation=true;
            Check(input!=null&&!input.BoardVisible,"Default hidden after scene entry: "+name);OriginalContent(input,name);
            await Button(right,"secondaryButton",1);Check(!input.BoardVisible,"Right B must not open Controls");await Button(right,"secondaryButton",0);
            var equipment=input.bow==null?new Dictionary<Renderer,bool>():input.bow.BowVisual.GetComponentsInChildren<Renderer>(true).ToDictionary(r=>r,r=>r.forceRenderingOff);
            await Button(left,"secondaryButton",1);Check(input.BoardVisible,"Left Y opens Controls: "+name);
            Check(equipment.Keys.All(r=>r.forceRenderingOff),"Bow must not obscure help");
            await Task.Delay(180);Check(input.BoardVisible,"Holding Y does not repeatedly toggle");
            Check(!Object.FindObjectsByType<DialoguePresenter>().Any(d=>d.bubble.activeInHierarchy),"Dialogue yields to Controls");
            var offset=input.controlsBoard.position-input.viewer.position;
            Check(Mathf.Abs(Vector3.Dot(offset,input.viewer.forward)-1.2f)<.12f&&Mathf.Abs(Vector3.Dot(offset,input.viewer.up)+.18f)<.16f,"Controls 1.2m ahead, below eye level");
            var panels=input.controlsBoard.GetComponentsInChildren<Canvas>();var bounds=new Bounds(input.controlsBoard.position,Vector3.zero);
            foreach(var panel in panels){
                var corners=new Vector3[4];var rect=(RectTransform)panel.transform;rect.GetWorldCorners(corners);
                foreach(var corner in corners){bounds.Encapsulate(corner);var p=rigCamera(input).WorldToViewportPoint(corner);Check(p.z>0&&p.x>.02f&&p.x<.98f&&p.y>.02f&&p.y<.98f,"Entire help view fits: "+name);}
                foreach(var text in panel.GetComponentsInChildren<TMP_Text>(true)){
                    text.ForceMeshUpdate(true,true);Check(!text.isTextOverflowing,"Text overflow: "+name+" / "+text.name);
                    for(int i=0;i<text.textInfo.characterCount;i++){
                        var c=text.textInfo.characterInfo[i];if(!c.isVisible)continue;
                        foreach(var vertex in new[]{c.bottomLeft,c.topRight}){
                            var p=rect.InverseTransformPoint(text.transform.TransformPoint(vertex));
                            Check(p.x>=rect.rect.xMin-1&&p.x<=rect.rect.xMax+1&&p.y>=rect.rect.yMin-1&&p.y<=rect.rect.yMax+1,"Glyph outside paper: "+name+" / "+text.name);
                        }
                    }
                }
            }
            var rig=input.viewer.GetComponentInParent<XROrigin>();var renderers=rig.GetComponentsInChildren<Renderer>(true).ToDictionary(r=>r,r=>r.forceRenderingOff);
            try{foreach(var r in renderers.Keys)r.forceRenderingOff=true;Capture(rig.Camera,Output+name+"_Y_Open.png");}
            finally{foreach(var r in renderers)if(r.Key!=null)r.Key.forceRenderingOff=r.Value;}
            await Button(left,"secondaryButton",0);await Button(left,"secondaryButton",1);Check(!input.BoardVisible,"Second Y press hides Controls");Check(equipment.All(p=>p.Key.forceRenderingOff==p.Value),"Bow presentation restored after closing help");await Button(left,"secondaryButton",0);
            reports.Add(new{scene=name,defaultHidden=true,leftYToggle=true,noHeldRepeat=true,rightBIgnored=true,dialogueNoOverlap=true,originalContent=true,allPanelsInView=true,textInsidePaper=true,offset=offset.ToString("F3")});
        }}finally{InputSystem.RemoveDevice(left);InputSystem.RemoveDevice(right);}
        var report=new{passed=true,hardwareTested=false,mode="Editor Play; simulated XR controller inputs and isolated direct scene loads",scenes=reports};File.WriteAllText(Output+"PlayVerification.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
    }
    static Camera rigCamera(NarrativePlayerInput input)=>input.viewer.GetComponent<Camera>();
    public static void Capture(Camera camera, string path)
    {
        var rt=new RenderTexture(1600,1000,24,RenderTextureFormat.ARGB32);
        var oldTarget=camera.targetTexture; var oldActive=RenderTexture.active;
        var oldAspect=camera.aspect;
        var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false);
        try {
            camera.aspect=1.6f;camera.targetTexture=rt;
            Canvas.ForceUpdateCanvases();camera.Render();camera.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1600,1000),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());
        } finally {camera.targetTexture=oldTarget; camera.aspect=oldAspect;
            RenderTexture.active=oldActive;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
    }
}
