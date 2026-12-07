// PLAY MODE integration verification. Start fresh in 01_Museum_FinalRender.
// Simulates player poses and prerequisite trial pickups, uses trigger input, Boss victory event,
// painting transition, God -> village -> MuseumReturn transitions, and NEW GAME reset. No scene saves.
// CLI: unity cmd script run --file AgentScripts/VerifyScriptDialogue.cs --timeout 240
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using BabelBlockout;
using BabelBlockout.Boss;
using BabelBlockout.Narrative;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class VerifyScriptDialogue
{
    static readonly Dictionary<int,XRSimulatedControllerState> DeviceStates=new Dictionary<int,XRSimulatedControllerState>();
    const string Out="Design/Babel_Blockout/ScriptDialogue/";
    const BindingFlags Hidden=BindingFlags.Static|BindingFlags.NonPublic;
    static readonly List<object> states=new List<object>(),layouts=new List<object>();
    static int marks;
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static ScriptDialogueActor Speaker(ScriptSpeaker role)=>Object.FindObjectsByType<ScriptDialogueActor>().Single(s=>s.role==role);
    static object Progress(string method,params object[] args)=>typeof(TrialProgress).GetMethod(method,Hidden).Invoke(null,args);
    static void Place(Vector3 eye)
    {
        var xr=Object.FindAnyObjectByType<XROrigin>();var body=xr.GetComponent<CharacterController>();bool enabled=body.enabled;
        body.enabled=false;xr.MoveCameraToWorldLocation(eye);body.enabled=enabled;Physics.SyncTransforms();
    }
    static async Task Wait(Func<bool> ready,string reason,float seconds=15)
    {
        float end=Time.realtimeSinceStartup+seconds;
        while(!ready()){if(Time.realtimeSinceStartup>end)throw new Exception("Timed out: "+reason);await Task.Delay(30);}
    }
    static async Task Cross(TrialDoorPortal portal,string scene)
    {
        await Wait(()=>portal.IsLit&&!portal.IsOpening,"Door ready: "+scene);
        // Move the eye across the production threshold; its ordinary controller initiates travel.
        Place(portal.transform.TransformPoint(new Vector3(0,.1f,-.65f)));await Task.Delay(120);
        Place(portal.transform.TransformPoint(new Vector3(0,.1f,.35f)));
        await Wait(()=>SceneManager.GetActiveScene().name==scene&&!PortalSceneTransition.IsActive,"Door crossing: "+scene,25);
    }
    static void PlayerView(string name)
    {
        var camera=Object.FindAnyObjectByType<XROrigin>().Camera;
        // Put simulated controllers at the player's lowered hands for readable eye-level QA.
        var hands=camera.GetComponentInParent<XROrigin>().GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Left Controller"||t.name=="Right Controller").ToArray();
        var poses=hands.ToDictionary(t=>t,t=>(t.position,t.rotation));
        var lines=hands.SelectMany(t=>t.GetComponentsInChildren<LineRenderer>(true)).ToDictionary(r=>r,r=>r.forceRenderingOff);
        try{
            foreach(var hand in hands)hand.SetPositionAndRotation(camera.transform.TransformPoint(new Vector3(hand.name.StartsWith("Left")?-.35f:.35f,-.55f,.4f)),camera.transform.rotation);
            foreach(var line in lines.Keys)line.forceRenderingOff=true;
            Capture(name,camera.transform.position+camera.transform.forward*3,camera.transform.position,null,camera.fieldOfView);
        }finally{foreach(var p in poses)p.Key.SetPositionAndRotation(p.Value.Item1,p.Value.Item2);foreach(var p in lines)p.Key.forceRenderingOff=p.Value;}
    }
    static async Task Near(ScriptDialogueActor actor)
    {
        Place(actor.transform.position+Vector3.back*2.4f+Vector3.up*1.6f);await Task.Delay(80);
    }
    static void Text(DialoguePresenter d)
    {
        Check(d.triggerPaging&&d.nextButton==null&&d.skipButton==null,"Cloud NEXT / SKIP objects removed");
        var owner=d.GetComponent<ScriptDialogueActor>();
        if(owner!=null&&(owner.role==ScriptSpeaker.Museum||owner.role==ScriptSpeaker.Arrival||owner.role==ScriptSpeaker.God))
            Check(d.bubble.GetComponentsInChildren<NarrativeAction>(true).Length==0,"No replay action in monologues / God");
        d.readingSeconds=float.PositiveInfinity;var t=d.subtitle;t.ForceMeshUpdate(true,true);
        Check(t.GetParsedText()==d.RawText,"Source text changed: "+d.ScriptSection+" / "+d.ScriptPage);
        Check(!t.isTextOverflowing,"TMP overflow: "+d.ScriptSection+" / "+d.ScriptPage);
        var rectangle=t.rectTransform.rect;int count=0;
        for(int i=0;i<t.textInfo.characterCount;i++){
            var c=t.textInfo.characterInfo[i];if(char.IsWhiteSpace(c.character))continue;
            Check(c.textElement!=null&&c.textElement.glyph.index!=0,"Missing glyph U+"+((int)c.character).ToString("X4"));
            if(c.isVisible){
                Check(c.bottomLeft.x>=rectangle.xMin-.01f&&c.topRight.x<=rectangle.xMax+.01f&&c.bottomLeft.y>=rectangle.yMin-.01f&&c.topRight.y<=rectangle.yMax+.01f,"Glyph outside text region: "+d.ScriptSection+" / "+d.ScriptPage+" U+"+((int)c.character).ToString("X4"));
            }
            var category=CharUnicodeInfo.GetUnicodeCategory(c.character);
            if(category==UnicodeCategory.NonSpacingMark||category==UnicodeCategory.SpacingCombiningMark||category==UnicodeCategory.EnclosingMark){
                Check(c.fontAsset.name=="NotoScript","Combining mark must use Noto GPOS font");count++;marks++;
                int b=i-1;while(b>=0&&CharUnicodeInfo.GetUnicodeCategory(t.textInfo.characterInfo[b].character) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark)b--;
                Check(b>=0&&t.textInfo.characterInfo[b].fontAsset==c.fontAsset,"Base and mark share GPOS font");
                Check(c.lineNumber==t.textInfo.characterInfo[b].lineNumber&&Mathf.Abs(c.xAdvance-t.textInfo.characterInfo[b].xAdvance)<.001f,"Marks stay on the base line without consuming letter advance: "+d.ScriptSection+" / "+d.ScriptPage+" U+"+((int)c.character).ToString("X4"));
            }
        }
        var bases=t.textInfo.characterInfo.Take(t.textInfo.characterCount).Where(c=>char.IsLetter(c.character)&&CharUnicodeInfo.GetUnicodeCategory(c.character)!=UnicodeCategory.NonSpacingMark).ToArray();
        float minimumBaseSize=bases.Length==0?0:bases.Min(c=>c.pointSize);
        if(count>0)Check(minimumBaseSize>=t.fontSizeMax*1.25f,"Garbled base letters remain at least as legible as English");
        layouts.Add(new{section=d.ScriptSection,page=d.ScriptPage,font=t.font.name,size=t.fontSize,minimumBaseSize,baseFonts=bases.Select(c=>c.fontAsset.name).Distinct().ToArray(),characters=t.textInfo.characterCount,marks=count});
    }
    static void Capture(string name,Vector3 center,Vector3 position,IEnumerable<Renderer> isolated=null,float fieldOfView=50)
    {
        var go=new GameObject("Script verification camera");var camera=go.AddComponent<Camera>();camera.enabled=false;
        camera.fieldOfView=fieldOfView;camera.nearClipPlane=.03f;camera.stereoTargetEye=StereoTargetEyeMask.None;
        camera.transform.SetPositionAndRotation(position,Quaternion.LookRotation(center-position));
        var layers=isolated?.Distinct().ToDictionary(r=>r.gameObject,r=>r.gameObject.layer);
        if(layers!=null){foreach(var r in layers.Keys)r.layer=31;camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.17f,.19f,.21f);}
        var rt=RenderTexture.GetTemporary(1440,1440,24,RenderTextureFormat.ARGB32);var active=RenderTexture.active;var image=new Texture2D(1440,1440,TextureFormat.RGB24,false);
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1440,1440),0,0);image.Apply();File.WriteAllBytes(Out+name+".png",image.EncodeToPNG());}
        finally{if(layers!=null)foreach(var pair in layers)if(pair.Key!=null)pair.Key.layer=pair.Value;camera.targetTexture=null;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(image);Object.DestroyImmediate(go);}
    }
    static void Bubble(ScriptDialogueActor actor,string name)
    {
        var d=actor.presenter;d.subtitle.ForceMeshUpdate(true,true);
        var center=d.bubble.transform.TransformPoint(new Vector3(.45f,-.1f,0));
        Capture(name,center,center-d.bubble.transform.forward*(6.3f*d.bubble.transform.lossyScale.x),d.bubble.GetComponentsInChildren<Renderer>(true));
    }
    static void Portrait(ScriptDialogueActor actor,string name)
    {
        var renderers=actor.presenter.actor.visual.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;
        foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        Capture(name,bounds.center,bounds.center-actor.transform.forward*Mathf.Max(2,bounds.size.y*1.6f),renderers);
    }
    static async Task Pages(ScriptDialogueActor actor,bool finish)
    {
        var d=actor.presenter;string section=d.ScriptSection;int length=actor.book.Section(section).Length;
        for(int i=0;i<length;i++){
            Text(d);if(i+1<length){d.Next();await Task.Delay(25);}
        }
        if(finish){d.Next();await Task.Delay(40);}
    }
    static async Task CheckState(int count,bool screenshot=false)
    {
        Check(TrialProgress.FragmentCount==count,"Fragment state "+count);
        foreach(var role in new[]{ScriptSpeaker.OldFly,ScriptSpeaker.Short,ScriptSpeaker.Tall}){
            var actor=Speaker(role);await Near(actor);actor.Replay();await Task.Delay(40);Text(actor.presenter);
            string expected=role==ScriptSpeaker.OldFly?(count==0?"oldUnknown":TrialProgress.WorldReunited?"farewell":"oldEnglish"):role==ScriptSpeaker.Short?(count<2?"shortUnknown":"shortEnglish"):(count<4?"tallUnknown":"tallEnglish");
            Check(actor.presenter.ScriptSection==expected,"Wrong section: "+role+" at "+count);
            states.Add(new{fragments=count,speaker=role.ToString(),section=expected,raw=actor.presenter.RawText});
            if(screenshot){Bubble(actor,role+"_Gibberish");Portrait(actor,role+"_Front");}
        }
    }
    static async Task SetButton(XRSimulatedController device,string control,float value)
    {
        if(!DeviceStates.TryGetValue(device.deviceId,out var state))state=new XRSimulatedControllerState{isTracked=true,trackingState=3,devicePosition=new Vector3(.35f,-.4f,.4f),deviceRotation=Quaternion.identity};
        var button=control=="triggerPressed"?ControllerButton.TriggerButton:control=="gripPressed"?ControllerButton.GripButton:ControllerButton.SecondaryButton;
        state=state.WithButton(button,value>.5f);if(button==ControllerButton.TriggerButton)state.trigger=value;
        DeviceStates[device.deviceId]=state;InputSystem.QueueStateEvent(device,state);await Task.Delay(110);
    }
    static async Task InputScenario(ScriptDialogueActor actor)
    {
        var left=InputSystem.AddDevice<XRSimulatedController>("Dialogue QA left");
        var right=InputSystem.AddDevice<XRSimulatedController>("Dialogue QA right");
        InputSystem.SetDeviceUsage(left,UnityEngine.InputSystem.CommonUsages.LeftHand);
        InputSystem.SetDeviceUsage(right,UnityEngine.InputSystem.CommonUsages.RightHand);
        var menu=Object.FindAnyObjectByType<NarrativePlayerInput>();var d=actor.presenter;
        XRBaseInteractor interactor=null;GameObject target=null;
        try{
            await Task.Delay(120);await Near(actor);actor.Replay();await Task.Delay(80);d.readingSeconds=30;
            Check(!menu.BoardVisible&&d.bubble.activeInHierarchy,"Default controls hidden, dialogue shown");
            await SetButton(left,"triggerPressed",1);Check(d.ScriptPage==1,"Left trigger advances once");d.readingSeconds=30;
            Check(d.RawText=="Press Y on your left controller to see the controls.","Only new line immediately follows Pardon me");Bubble(actor,"OldFly_Y_Hint");
            await Task.Delay(220);Check(d.ScriptPage==1,"Held trigger does not repeat");
            await SetButton(left,"triggerPressed",0);
            await SetButton(left,"secondaryButton",1);Check(menu.BoardVisible&&!d.bubble.activeInHierarchy,"Y opens Controls and dialogue yields");
            float clock=d.readingSeconds;PlayerView("Controls_Y_Open");await SetButton(right,"triggerPressed",1);await Task.Delay(120);
            Check(d.ScriptPage==1&&Mathf.Abs(d.readingSeconds-clock)<.01f,"Controls pauses dialogue and rejects triggers");
            await SetButton(left,"secondaryButton",0);await SetButton(left,"secondaryButton",1);await SetButton(left,"secondaryButton",0);
            Check(!menu.BoardVisible&&d.bubble.activeInHierarchy&&d.ScriptPage==1,"Y closes Controls and resumes same sentence");
            await SetButton(right,"triggerPressed",0);await SetButton(right,"triggerPressed",1);Check(d.ScriptPage==2,"Right trigger advances after release");d.readingSeconds=30;
            await SetButton(right,"triggerPressed",0);
            Place(new Vector3(90,1.65f,90));await Task.Delay(90);await SetButton(left,"triggerPressed",1);
            Check(!d.bubble.activeInHierarchy&&d.ScriptPage==2,"Out-of-range trigger rejected");
            await Near(actor);Check(d.ScriptPage==2,"Holding trigger while reentering does not advance");await SetButton(left,"triggerPressed",0);
            target=GameObject.CreatePrimitive(PrimitiveType.Cube);target.name="XRI selection QA";target.transform.position=actor.viewer.position+Vector3.up*10;
            var selectable=target.AddComponent<XRSimpleInteractable>();await Task.Delay(100);
            interactor=Object.FindObjectsByType<XRBaseInteractor>().First(i=>i.isActiveAndEnabled&&i.name=="Near-Far Interactor");
            interactor.StartManualInteraction((IXRSelectInteractable)selectable);await Task.Delay(80);Check(interactor.hasSelection,"Real XRI selection acquired");
            await SetButton(left,"triggerPressed",1);Check(d.ScriptPage==2,"XRI selecting / grabbing blocks trigger paging");
            interactor.EndManualInteraction();await Task.Delay(100);Check(d.ScriptPage==2,"Ending selection while held does not advance");
            await SetButton(left,"triggerPressed",0);await SetButton(left,"triggerPressed",1);Check(d.ScriptPage==3,"Released new press advances");
            await SetButton(left,"triggerPressed",0);d.readingSeconds=.12f;await Wait(()=>d.ScriptPage==4,"Automatic advance without button",3);
            d.readingSeconds=30;
        }finally{
            if(interactor!=null&&interactor.isPerformingManualInteraction)interactor.EndManualInteraction();
            if(target!=null)Object.DestroyImmediate(target);
            if(menu!=null)menu.SetControlsVisible(false);
            InputSystem.RemoveDevice(left);InputSystem.RemoveDevice(right);
        }
    }
    // Can also run independently to verify the museum opening.
    public static async Task<object> MuseumOpening()
    {
        Directory.CreateDirectory(Out);
        Check(Application.isPlaying&&SceneManager.GetActiveScene().name=="01_Museum_FinalRender"&&TrialProgress.FragmentCount==0,"Fresh Museum Play Mode required");
        var museum=Speaker(ScriptSpeaker.Museum);var painting=museum.trigger;
        var ordered=new[]{"museum","arrival","oldUnknown","oldEnglish","shortUnknown","shortEnglish","tallUnknown","tallEnglish","god","farewell"}.SelectMany(museum.book.Section).ToArray();
        var original=File.ReadAllLines("Design/Babel_Blockout/NarrativeOnboarding/3036_script.txt").Where(line=>!string.IsNullOrWhiteSpace(line)&&!line.StartsWith("—")&&!line.StartsWith("(")&&!line.StartsWith("[")).ToArray();
        Check(ordered.SequenceEqual(original),"Every stored script line must equal source verbatim, in order");
        Place(new Vector3(painting.position.x,1.65f,painting.position.z)-painting.forward*2.4f);
        await Wait(()=>museum.presenter.ScriptRunning,"Museum approach monologue");Text(museum.presenter);Bubble(museum,"Museum_Monologue");PlayerView("FinalRender_Monologue");
        await Pages(museum,true);Check(TrialProgress.DialogueSeen("script:museum:done"),"Museum monologue completed");
        var portal=painting.GetComponent<PaintingScenePortal>();Place(portal.GetComponent<BoxCollider>().bounds.center);
        await Wait(()=>SceneManager.GetActiveScene().name=="02_Village_Blockout"&&!PortalSceneTransition.IsActive,"Painting to village",25);
        return new{passed=true,from="01_Museum_FinalRender",to=SceneManager.GetActiveScene().name,monologue=true,paintingTransition=true};
    }
    static async Task ReadNotes(ScriptDialogueActor actor,string section)
    {
        var dialogue=actor.presenter;
        Check(dialogue.ScriptSection==section,"Expected notes before continuing: "+section);
        for(int i=0;i<2;i++){
            var page=Object.FindAnyObjectByType<GodNotePage>();
            Check(page!=null && dialogue.ScriptPage==i,"Note visible: "+section+" / "+i);
            var texture=page.GetComponent<UnityEngine.UI.RawImage>().texture;
            Check(texture!=null && texture==(i==0?actor.book.diary:actor.book.drawing),"Correct note artwork");
            Check(texture.width==2000 && texture.height==1414 && ((Texture2D)texture).mipmapCount==1,"Full-resolution note");
            Capture(section+"_"+(i+1),page.transform.position,page.transform.position-page.transform.forward*1.2f,null,55);
            dialogue.Next();await Task.Delay(80);
        }
    }
    // Standalone entry requires four prerequisite shards, the notes and truth in a fresh Boss Play session.
    public static async Task<object> BossEnding()
    {
        Directory.CreateDirectory(Out);
        var god=Speaker(ScriptSpeaker.God);var boss=god.boss;boss.manualSimulation=true;
        Check(!god.presence.activeSelf&&TrialProgress.FragmentCount==4,"God and fifth shard absent before victory");
        god.OnBossVictory();Check(TrialProgress.FragmentCount==4&&!god.presence.activeSelf,"No reward without Defeated phase");
        typeof(BossChaseController).GetMethod("Defeat",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(boss,null);
        await Task.Delay(100);Check(god.presence.activeSelf&&TrialProgress.HasBossFragment&&TrialProgress.FragmentCount==5&&TrialProgress.LanguageRestored&&TrialProgress.LanguageLevel==5,"Boss victory grants fifth shard and reveals God");
        Check(!boss.enabled&&god.victoryGates.All(g=>!g.enabled),"Battle and return gates wait for God's dialogue");
        await Near(god);await ReadNotes(god,"offerNotes");
        Check(god.presenter.ScriptSection=="god" && god.presenter.ScriptPage==0,"God speaks after both pages");
        Text(god.presenter);Bubble(god,"God_Dialogue");
        Capture("God_Presence",god.transform.position+Vector3.up*1.8f,god.transform.position+Vector3.up*1.9f-god.presenter.bubble.transform.forward*7f,god.GetComponentsInChildren<Renderer>(true));
        states.Add(new{fragments=5,speaker="God",section=god.presenter.ScriptSection,raw=god.presenter.RawText});
        await Pages(god,true);
        await Wait(()=>SceneManager.GetActiveScene().name=="02_Village_Blockout"&&!PortalSceneTransition.IsActive,"God sends player outside tower");
        var old=Speaker(ScriptSpeaker.OldFly);await Wait(()=>old.presenter.ScriptSection=="farewell"&&old.presenter.ScriptRunning,"Old fly ending after God");
        Check(TrialProgress.WorldReunited&&TrialProgress.HasBossFragment,"Reunion survives scene transition");
        foreach(var actor in Object.FindObjectsByType<ScriptDialogueActor>())actor.manualSimulation=true;
        await CheckState(5);await Near(old);old.Replay();await Task.Delay(50);Text(old.presenter);Bubble(old,"OldFly_Farewell");await Pages(old,true);
        await Wait(()=>SceneManager.GetActiveScene().name=="01_Museum_FinalRender"&&!PortalSceneTransition.IsActive,"Return home",20);
        var ending=Object.FindAnyObjectByType<MuseumEnding>();Check(TrialProgress.GameCompleted&&ending.completion.activeSelf,"Existing YOU ARE HOME ending retained");
        var homeText=ending.completion.GetComponentsInChildren<TMP_Text>(true).First(t=>t.text.Contains("YOU ARE HOME"));
        Capture("Museum_Home",homeText.transform.position,homeText.transform.position-homeText.transform.forward*4,ending.completion.GetComponentsInChildren<Renderer>(true));
        PlayerView("FinalRender_Ending");
        ending.StartNewGame();await Wait(()=>!PortalSceneTransition.IsActive&&Object.FindAnyObjectByType<MuseumEnding>()!=ending,"NEW GAME",20);
        Check(TrialProgress.FragmentCount==0&&!TrialProgress.HasGodNotes&&!TrialProgress.WorldReunited&&!TrialProgress.TruthRevealed&&!TrialProgress.ExitKey&&!TrialProgress.GameCompleted,"NEW GAME clears five shards, reunion, truth, key and ending");
        return new{passed=true,bossVictory=true,godToVillage=true,oldFlyFarewell=true,home="01_Museum_FinalRender",newGameReset=true};
    }
    public static async Task<object> Main()
    {
        Directory.CreateDirectory(Out);states.Clear();layouts.Clear();marks=0;
        Check(Application.CanStreamedLevelBeLoaded("Assets/Scenes/05.unity"),"Confirmed A3 scene Assets/Scenes/05.unity is missing from the effective build list; resolve the A3 filename and profile first");
        await MuseumOpening();
        var arrival=Speaker(ScriptSpeaker.Arrival);await Wait(()=>arrival.presenter.ScriptRunning,"Arrival monologue");Text(arrival.presenter);Bubble(arrival,"Village_Arrival_Monologue");PlayerView("Village_Arrival_Player");await Pages(arrival,true);
        var actors=Object.FindObjectsByType<ScriptDialogueActor>();foreach(var a in actors)a.manualSimulation=true;
        await CheckState(0,true);
        var old=Speaker(ScriptSpeaker.OldFly);await Near(old);old.Replay();await Task.Delay(60);await Pages(old,true);
        await Wait(()=>TrialProgress.HasPoolFragment&&old.presenter.ScriptSection=="oldEnglish","Gift Pool_01 after three gibberish lines");
        Check(TrialProgress.FragmentCount==1&&TrialProgress.CanEnterTrial(0),"First gift unlocks A1");Text(old.presenter);Bubble(old,"OldFly_English");await InputScenario(old);old.Replay();await Task.Delay(80);await Pages(old,true);
        await CheckState(1);
        Progress("TryCollectFragment",TrialProgress.A1Fragment);await CheckState(2);
        var shortNpc=Speaker(ScriptSpeaker.Short);await Near(shortNpc);shortNpc.Replay();await Task.Delay(40);Bubble(shortNpc,"Short_English");await Pages(shortNpc,true);
        Progress("TryCollectFragment",TrialProgress.A2Fragment);await CheckState(3);
        var a3=Object.FindAnyObjectByType<TrialPortalSequence>().portals[2];
        Check(a3.destinationScene=="Assets/Scenes/05.unity","A3 destination is the confirmed 05 scene");
        await Cross(a3,"05");PlayerView("A3_05_Arrival");
        var reward=Object.FindObjectsByType<FragmentPickup>().Single(p=>p.kind==PickupKind.Symbol);
        Check(reward.Ready&&reward.safeFloors.Length>0,"A3 reward ready on original safe floor");
        var approach=new Vector3(1.15f,0,-6.27f);bool floorFound=false;
        foreach(var floor in reward.safeFloors)if(floor!=null&&floor.Raycast(new Ray(approach+Vector3.up*100,Vector3.down),out var hit,150)){
            approach.y=hit.point.y;floorFound=true;break;
        }
        Check(floorFound,"A3 pickup approach floor exists");Place(approach+Vector3.up*1.65f);
        await Wait(()=>TrialProgress.HasA3Fragment,"Actual A3 safe-floor pickup");
        var exit=Object.FindObjectsByType<TrialDoorPortal>().Single(p=>p.destinationScene=="Assets/Scenes/02_Village_Blockout.unity");
        Check(exit.destinationArrivalId==TrialProgress.A3ReturnArrivalId,"A3 named return");await Cross(exit,"02_Village_Blockout");
        foreach(var actor in Object.FindObjectsByType<ScriptDialogueActor>())actor.manualSimulation=true;
        old=Speaker(ScriptSpeaker.OldFly);await CheckState(4);
        Check(TrialProgress.TowerFragmentsRestored&&!TrialProgress.LanguageRestored&&TrialProgress.LanguageLevel==4,"Four fragments are tower-ready, language still awaits fifth");
        old.manualSimulation=false;await Wait(()=>TrialProgress.TruthRevealed,"Previously read story unlocks tower when fourth shard arrives");old.manualSimulation=true;
        Check(!TrialProgress.HasGodNotes&&!NarrativeAccess.Allows(NarrativeGate.Tower),"Tower waits for the notes");
        var tall=Speaker(ScriptSpeaker.Tall);await Near(tall);tall.Replay();await Task.Delay(40);
        await ReadNotes(tall,"receiveNotes");Check(TrialProgress.HasGodNotes,"Tall fly hands over both notes");
        tall.Replay();await Task.Delay(40);Bubble(tall,"Tall_English");await Pages(tall,true);
        await Near(old);old.Replay();await Task.Delay(40);old.presenter.SkipTruth();await Task.Delay(40);
        Check(TrialProgress.TruthRevealed&&NarrativeAccess.Allows(NarrativeGate.Tower),"Four plus read truth unlock tower before fifth");
        // Check every authored line with the same production typeface, mark features and bubble layout.
        foreach(var section in new[]{"museum","arrival","oldUnknown","oldEnglish","shortUnknown","shortEnglish","tallUnknown","tallEnglish","god","farewell"}){
            old.presenter.BeginScript(old.book,section);await Task.Delay(20);await Pages(old,false);
        }
        var blinking=new[]{Speaker(ScriptSpeaker.Short).presenter.actor,Speaker(ScriptSpeaker.Tall).presenter.actor};
        var minimum=new[]{1f,1f};float end=Time.realtimeSinceStartup+4.6f;
        while(Time.realtimeSinceStartup<end){for(int i=0;i<2;i++)minimum[i]=Mathf.Min(minimum[i],blinking[i].eyes.localScale.y);await Task.Delay(20);}
        Check(minimum.All(s=>s<.4f),"Short and tall blink");
        var tower=Object.FindObjectsByType<TrialDoorPortal>().Single(p=>p.requiredGate==NarrativeGate.Tower);
        Check(tower.destinationScene=="Assets/Scenes/Boss.unity","Tower leads to Boss");await Cross(tower,"Boss");
        await BossEnding();
        var report=new{passed=true,mode="Editor Play Mode; A1/A2 prerequisite fragments and Boss Defeat injected; actual FinalRender painting, A3 door to 05 and pickup/return, tower door, God/village/MuseumReturn transitions and NEW GAME",states,layouts,combiningGlyphsChecked=marks,minimumEyeScale=minimum,triggerInputVerified=true,controlsYVerified=true,xriSelectionBlocksPaging=true,autoAdvanceVerified=true,towerOpenedAtFour=true,allFiveRestoreLanguage=true,realSceneTransitions=true,finalRenderEntryAndEnding=true,a3DoorPickupAndReturn=true,towerDoorCrossed=true,newGameReset=true,screenshots=Directory.GetFiles(Out,"*.png").Select(Path.GetFileName).ToArray()};
        File.WriteAllText(Out+"Verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
    }
}
