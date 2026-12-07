using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BabelBlockout;
using BabelBlockout.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object=UnityEngine.Object;

// Isolated UI review. Camera and prerequisite changes exist only in this Play session.
public static class VerifyNpcCloudBubble
{
    const string Out="Design/Babel_Blockout/NpcDialogueBubble/";
    static object Call(string name,params object[] args)=>typeof(TrialProgress).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,args);
    static DialoguePresenter D=>Object.FindAnyObjectByType<DialoguePresenter>();
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    public static async Task<string> Prepare()
    {
        Check(Application.isPlaying,"Play Mode required");Directory.CreateDirectory(Out);
        var d=D;var director=Object.FindAnyObjectByType<NarrativeDirector>();director.enabled=false;d.actor.StopWalking();
        var go=new GameObject("NPC UI review camera");var camera=go.AddComponent<Camera>();
        camera.CopyFrom(Camera.main);camera.fieldOfView=55;
        camera.nearClipPlane=.05f;camera.farClipPlane=120;
        Camera.main.tag="Untagged";camera.tag="MainCamera";
        camera.transform.position=d.actor.transform.position+new Vector3(0,1.93f,-4.0f);
        camera.transform.LookAt(d.actor.transform.position+new Vector3(.45f,1.94f,0));
        d.viewer=camera.transform;d.actor.viewer=camera.transform;
        d.Show("comfort");d.readingSeconds=120;
        await Task.Delay(180);
        Check(d.InRange&&d.bubble.activeSelf,"Nearby bubble must be visible");
        return "Isolated runtime review camera ready; authored game camera and all scene data restored by exiting Play Mode.";
    }
    public static async Task<string> CheckLayout()
    {
        var d=D;var story=NarrativeStory.Load();var layouts=new System.Collections.Generic.List<object>();
        var fragments=new[]{TrialProgress.PoolFragment,TrialProgress.A1Fragment,TrialProgress.A2Fragment,TrialProgress.A3Fragment};
        for(int stage=0;stage<=fragments.Length;stage++){
        foreach(var line in story.lines){
            d.Show(line.id);d.readingSeconds=120;d.subtitle.ForceMeshUpdate();
            await Task.Delay(40);d.subtitle.ForceMeshUpdate();
            Check(!d.subtitle.isTextOverflowing,"Text overflow: "+line.id);
            Check(d.subtitle.renderedWidth<=d.subtitle.rectTransform.rect.width+.01f&&d.subtitle.renderedHeight<=d.subtitle.rectTransform.rect.height+.01f,"Rendered bounds exceed text region: "+line.id);
            var outline=d.bubble.transform.Find("Paper cloud artwork/Cloud paper").GetComponent<MeshFilter>().sharedMesh.vertices.Skip(1).Select(v=>(Vector2)v).ToArray();
            foreach(var ch in d.subtitle.textInfo.characterInfo.Take(d.subtitle.textInfo.characterCount).Where(c=>c.isVisible))
                foreach(var point in new[]{ch.bottomLeft,ch.topLeft,ch.bottomRight,ch.topRight}){
                    var local=d.bubble.transform.InverseTransformPoint(d.subtitle.transform.TransformPoint(point));
                    Check(Inside(local,outline),"Glyph outside cloud silhouette: "+line.id+" / "+ch.character);
                }
            layouts.Add(new{stage,line.id,d.subtitle.fontSize,width=d.subtitle.renderedWidth,height=d.subtitle.renderedHeight,lines=d.subtitle.textInfo.lineCount});
        }
        if(stage<fragments.Length)Call("TryCollectFragment",fragments[stage]);
        }
        var original=d.viewer.position;d.viewer.position=d.speaker.position+Vector3.back*7;await Task.Delay(80);
        Check(!d.InRange&&!d.bubble.activeSelf,"Far bubble must hide");d.viewer.position=original;await Task.Delay(80);Check(d.InRange&&d.bubble.activeSelf,"Near bubble must reappear");
        var parent=d.bubble.transform.parent;var home=d.bubble.transform.localPosition;
        var tower=Object.FindAnyObjectByType<NarrativeDirector>().towerTarget;d.UseSpeaker(tower);d.viewer.position=tower.position+new Vector3(0,0,-2);
        await Task.Delay(80);Check(d.speaker==tower&&d.bubble.transform.parent==null,"Tower anchoring");
        d.RestoreSpeaker();d.viewer.position=original;await Task.Delay(80);
        Check(d.bubble.transform.parent==parent&&Vector3.Distance(d.bubble.transform.localPosition,home)<.001f,"Paper cloud home restoration");
        // Exercise the same selectEntered listener and persistent onPressed binding used by XRI.
        d.viewer.position=d.actor.transform.position+new Vector3(0,2.3f,-2.9f);await Task.Delay(80);
        d.BeginTruth();d.readingSeconds=120;await Task.Delay(80);
        var next=d.nextButton.GetComponent<XRSimpleInteractable>();next.selectEntered.Invoke(new SelectEnterEventArgs());
        Check(d.CurrentLine=="truth1","NEXT XRI select must advance truth");
        d.skipButton.GetComponent<XRSimpleInteractable>().selectEntered.Invoke(new SelectEnterEventArgs());
        Check(TrialProgress.TruthRevealed&&!d.ReadingTruth,"SKIP XRI select must reveal truth");
        d.BeginTruth();d.readingSeconds=120;await Task.Delay(80);
        var replay=d.bubble.GetComponentsInChildren<NarrativeAction>(true).Single(a=>a.name=="REPLAY / HINT");
        Check(replay.onPressed.GetPersistentEventCount()==1&&replay.onPressed.GetPersistentMethodName(0)=="Replay","REPLAY binding preserved");
        Check(d.bubble.transform.Find("Ink subtitle backing").GetComponent<Renderer>().enabled==false,"Old rectangle hidden");
        Check(d.subtitle.color.r<.3f&&d.subtitle.color.g<.2f,"Readable brown ink survives word refresh");
        foreach(var r in d.bubble.GetComponentsInChildren<MeshRenderer>(true))Check(r.sharedMaterials.All(m=>m!=null&&m.shader!=null&&m.shader.isSupported),"Supported materials: "+r.name);
        d.viewer.position=original;d.viewer.LookAt(d.actor.transform.position+new Vector3(.45f,1.94f,0));
        var report=new{passed=true,mode="Editor Play Mode; temporary review camera, fragment prerequisites injected; XRI selectEntered events simulated, no headset",layout=layouts,rangeVisibility=true,towerAnchorRestored=true,nextSelect=true,skipSelect=true,replayBindingPreserved=true,materialsSupported=true};
        string json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);File.WriteAllText(Out+"Verification.json",json);
        return "Passed 50 dialogue layouts across five language stages, near/far visibility, tower anchor restoration, NEXT/SKIP XRI selection and REPLAY binding. Report: "+Out+"Verification.json";
    }
    public static async Task<string> LongLine()
    {
        D.BeginTruth();for(int i=0;i<4;i++)D.Next();D.readingSeconds=120;await Task.Delay(100);return D.subtitle.text;
    }
    public static async Task<string> Partial()
    {
        Call("ResetSession");Call("TryCollectFragment",TrialProgress.PoolFragment);
        D.Show("pool");D.readingSeconds=120;await Task.Delay(100);return D.subtitle.text;
    }
    static bool Inside(Vector2 point,Vector2[] poly)
    {
        bool inside=false;
        for(int i=0,j=poly.Length-1;i<poly.Length;j=i++)
            if((poly[i].y>point.y)!=(poly[j].y>point.y)&&point.x<(poly[j].x-poly[i].x)*(point.y-poly[i].y)/(poly[j].y-poly[i].y)+poly[i].x)inside=!inside;
        return inside;
    }
}
