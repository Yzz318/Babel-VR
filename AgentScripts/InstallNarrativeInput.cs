// WRITES the six mainline scenes; Edit Mode and all loaded scenes clean required.
// Builds a Y-only general + scene help view. Original boards are retained, hidden, for fallback.
// Reuses 02 Controls artwork/text; copies A1/A2 instruction strings verbatim. Does not rebuild gameplay.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using BabelBlockout;
using BabelBlockout.Boss;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class InstallNarrativeInput
{
    const string Display="Controls | general and scene help",Archive="Controls | preserved originals";
    static readonly string[] Names={"01_Museum_FinalRender","02_Village_Blockout","03_LavaPillar_Blockout","04_Archery_Trial","05","Boss"};
    static T[] All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
    static object Content(Transform t)=>new{text=t.GetComponentsInChildren<TMP_Text>(true).Select(x=>new{x.name,x.text}).ToArray(),images=t.GetComponentsInChildren<UnityEngine.UI.RawImage>(true).Select(i=>new{i.name,texture=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(i.texture))}).ToArray()};
    static Transform Group(Transform parent,string name){var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
    // Rebuild one scene only, e.g. Museum() for 01; Main() rebuilds all six.
    static string only;
    const string OldGlide="Spread your arms to glide",NewFlap="Swing both arms down to flap";
    const string A1Hop="Hop in place to leap\nSwing both arms down together to flap, up to 3 times\nThe target shows how many flaps you need\nKeep your play area clear";
    public static object Museum()=>Only("01_Museum_FinalRender");
    public static object A1()=>Only("02_Village_Blockout","03_LavaPillar_Blockout");
    static object Only(params string[] names){object last=null;try{foreach(var n in names){only=n;last=Main();}return last;}finally{only=null;}}
    public static object Main()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit Mode required");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Unsaved changes preserved");
        var village=EditorSceneManager.OpenScene("Assets/Scenes/02_Village_Blockout.unity");
        var source=All<Canvas>(village).Single(c=>c.name=="Village Controls Guide").transform;
        var reports=new List<object>();
        foreach(var name in Names){
            if(only!=null&&name!=only)continue;
            bool close=name!="02_Village_Blockout";
            var s=close?EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity",OpenSceneMode.Additive):village;
            SceneManager.SetActiveScene(s);var input=All<NarrativePlayerInput>(s).Single();
            var archive=input.transform.Find(Archive)??Group(input.transform,Archive);archive.gameObject.SetActive(false);
            if(input.controlsBoard.name!=Display)input.controlsBoard.SetParent(archive,true);
            var boss=All<BossChaseController>(s).SingleOrDefault();
            var originalBoss=boss==null?null:archive.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name=="Instructions | room-scale only");
            if(boss!=null&&originalBoss!=null){boss.prompt=originalBoss;originalBoss.transform.SetParent(boss.transform,true);originalBoss.gameObject.SetActive(true);}
            string heading="",body="";RectTransform plaqueSource=null;
            if(name.StartsWith("01")){heading="THE MUSEUM";body="Walk up to the painting.";}
            else if(name.StartsWith("02")){heading=source.GetComponentsInChildren<TMP_Text>(true).Single(t=>t.name=="A1 Label").text;body=source.GetComponentsInChildren<TMP_Text>(true).Single(t=>t.name=="Leap and Glide").text.Replace(OldGlide,NewFlap);}
            else if(name.StartsWith("03")){
                var original=All<Canvas>(s).Single(c=>c.name=="Body hop | paper instructions"&&!c.transform.IsChildOf(input.transform)); // skip archived copies
                plaqueSource=(RectTransform)original.transform; // show the entrance plaque itself (stick figure + text) in the Y help
                heading=original.GetComponentsInChildren<TMP_Text>(true).Single(t=>t.name=="Heading").text;
                body=A1Hop; // A1 changed from arm-spread glide to arm-flap (LavaBodyJump, 2026-12-08)
            }else if(name.StartsWith("04")){heading="ARCHERY TRIAL";body=All<TMP_Text>(s).Single(t=>t.name=="Bow controls").text;}
            var previous=input.transform.Find(Display);if(previous!=null)Object.DestroyImmediate(previous.gameObject);
            var view=Group(input.transform,Display);input.controlsBoard=view;
            var general=Object.Instantiate(source.gameObject,view,false).GetComponent<RectTransform>();general.name="General controls";
            general.localRotation=Quaternion.identity;general.localScale=Vector3.one*((body.Length==0?1.1f:.78f)/general.rect.width);
            general.localPosition=new Vector3(body.Length==0?0:-.2375f,0,0)-Vector3.Scale(general.rect.center,general.localScale);
            general.GetComponent<Canvas>().worldCamera=input.viewer.GetComponent<Camera>();general.gameObject.SetActive(true);
            // The original A1 note belongs in the scene column (02), rather than every general page.
            foreach(var text in general.GetComponentsInChildren<TMP_Text>(true))if(text.name=="A1 Label"||text.name=="Leap and Glide")text.gameObject.SetActive(false);
            foreach(var rect in general.GetComponentsInChildren<RectTransform>(true))
                if(rect.name.StartsWith("Callout Line")&&rect.anchoredPosition.x<160&&rect.anchoredPosition.y< -535)rect.gameObject.SetActive(false);
            if(plaqueSource!=null){
                var copy=Object.Instantiate(plaqueSource.gameObject,view,false).GetComponent<RectTransform>();copy.name="Scene help";
                copy.localRotation=Quaternion.identity;copy.localScale=Vector3.one*(.78f/copy.rect.width); // same width as the general column (user, 2026-12-08)
                copy.localPosition=new Vector3(.41f,0,0)-Vector3.Scale(copy.rect.center,copy.localScale);
                general.localPosition=new Vector3(-.41f,0,0)-Vector3.Scale(general.rect.center,general.localScale);general.anchoredPosition=general.localPosition; // re-centre the wider pair
                // Under a plain Transform, reload restores x/y from anchoredPosition (copied from the scene plaque); keep both in step.
                copy.anchoredPosition=copy.localPosition;
                copy.GetComponent<Canvas>().worldCamera=input.viewer.GetComponent<Camera>();copy.gameObject.SetActive(true);
            }
            else if(body.Length>0){
                var pane=VRControlsUIBuilder.PrepareBoard(view,"Scene help",Vector3.zero,Quaternion.identity,.44f,new Vector2(720,808));
                pane.localPosition=new Vector3(.4075f,0,0);pane.localRotation=Quaternion.identity;
                VRControlsUIBuilder.Text(pane,"Scene heading",new Rect(38,28,644,90),heading,48,true);
                VRControlsUIBuilder.Text(pane,"Scene instructions",new Rect(38,140,644,620),body,46);
            }
            if(name.StartsWith("04")){
                var locator=VRControlsUIBuilder.PrepareBoard(input.transform,"Bow help locator",new Vector3(-1.45f,1.3f,.4f),Quaternion.Euler(0,20,0),.48f,new Vector2(620,110));
                VRControlsUIBuilder.Text(locator,"Help locator",new Rect(24,20,570,70),"Press Y for help",46);
            }
            foreach(var graphic in view.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))graphic.raycastTarget=false;
            input.SetControlsVisible(true);input.SetControlsVisible(false);
            reports.Add(new{scene=name,content=Content(view),hidden=!view.gameObject.activeSelf,sceneHint=body,originalsPreserved=archive.childCount});
            EditorSceneManager.MarkSceneDirty(s);if(!EditorSceneManager.SaveScene(s))throw new Exception("Save failed: "+name);
            if(close)EditorSceneManager.CloseScene(s,true);
        }
        SceneManager.SetActiveScene(village);Directory.CreateDirectory("Design/Babel_Blockout/ControlsUI");
        const string json="Design/Babel_Blockout/ControlsUI/Contents.json";
        var merged=Newtonsoft.Json.Linq.JArray.FromObject(reports);
        if(only!=null&&File.Exists(json)){var all=Newtonsoft.Json.Linq.JArray.Parse(File.ReadAllText(json));foreach(var j in all.ToList())if((string)j["scene"]==only)all.Remove(j);foreach(var r in merged)all.Add(r);merged=new Newtonsoft.Json.Linq.JArray(all.OrderBy(j=>Array.IndexOf(Names,(string)j["scene"])));}
        File.WriteAllText(json,merged.ToString(Newtonsoft.Json.Formatting.Indented));
        return new{passed=true,scenes=reports};
    }
}
