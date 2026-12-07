// WRITES ONLY 01_Museum_FinalRender, 02_Village_Blockout, Boss, and project-owned narrative assets.
// Requires every loaded scene clean and Edit Mode. Re-runnable; keeps all existing asset GUIDs.
// Run InstallScriptFonts first. Then run Main, InstallNpcCutoutRig.Additional for short/tall, and validate.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using BabelBlockout;
using BabelBlockout.Boss;
using BabelBlockout.Narrative;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class InstallScriptDialogue
{
    const string Village="Assets/Scenes/02_Village_Blockout.unity",Museum="Assets/Scenes/01_Museum_FinalRender.unity",Boss="Assets/Scenes/Boss.unity";
    const string BookPath="Assets/BabelBlockout/Narrative/Resources/ScriptDialogueBook.asset";
    static T[] All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
    static void Clean(){if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit Mode required");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Unsaved changes preserved");}
    static ScriptDialogueBook Book()
    {
        var book=AssetDatabase.LoadAssetAtPath<ScriptDialogueBook>(BookPath);
        if(book==null){book=ScriptableObject.CreateInstance<ScriptDialogueBook>();AssetDatabase.CreateAsset(book,BookPath);}
        var sections=new Dictionary<string,List<string>>();string key="";int old=0;
        foreach(string line in File.ReadAllLines("Design/Babel_Blockout/NarrativeOnboarding/3036_script.txt")){
            if(line.StartsWith("—")){
                key=line.Contains("MUSEUM")?"museum":line.Contains("AFTER TELEPORTING")?"arrival":line.Contains("OLD FLY")?(++old==1?"oldUnknown":"farewell"):line.Contains("NPC1")?"shortUnknown":line.Contains("NPC2")?"tallUnknown":"god";
                if(!sections.ContainsKey(key))sections[key]=new List<string>();continue;
            }
            if(string.IsNullOrWhiteSpace(line))continue;
            if(line.StartsWith("(")||line.StartsWith("[")){
                if(line.StartsWith("[Old fly"))key="oldEnglish";
                if(line.StartsWith("(After finding language shard 2"))key="shortEnglish";
                if(line.StartsWith("(After finding language shard 4"))key="tallEnglish";
                if(!sections.ContainsKey(key))sections[key]=new List<string>();continue;
            }
            sections[key].Add(line);
        }
        foreach(var p in sections)typeof(ScriptDialogueBook).GetField(p.Key).SetValue(book,p.Value.ToArray());
        book.diary=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/BabelBlockout/Narrative/GodNotes/GodNote_01_Diary.png");
        book.drawing=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/BabelBlockout/Narrative/GodNotes/GodNote_02_Drawing.png");
        book.primaryFont=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/BabelBlockout/Fonts/MushinScript.asset");
        book.combiningFont=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/BabelBlockout/Fonts/NotoScript.asset");
        if(book.primaryFont==null||book.combiningFont==null)throw new Exception("InstallScriptFonts first");
        EditorUtility.SetDirty(book);
        var legacy=AssetDatabase.LoadAssetAtPath<NarrativeStory>("Assets/BabelBlockout/Narrative/Resources/NarrativeStory.asset");
        legacy.requiredFragments=new[]{TrialProgress.PoolFragment,TrialProgress.A1Fragment,TrialProgress.A2Fragment,TrialProgress.A3Fragment,TrialProgress.BossFragment};EditorUtility.SetDirty(legacy);
        return book;
    }
    static void Bind(NarrativeAction action,UnityAction callback)
    {
        while(action.onPressed.GetPersistentEventCount()>0)UnityEventTools.RemovePersistentListener(action.onPressed,0);
        UnityEventTools.AddPersistentListener(action.onPressed,callback);
    }
    static void Typography(DialoguePresenter d,ScriptDialogueBook book)
    {
        d.scriptInstalled=true;d.subtitle.font=book.primaryFont;
        d.subtitle.rectTransform.sizeDelta=new Vector2(2.62f,1.4f);d.subtitle.margin=new Vector4(.13f,.18f,.13f,.18f);
        d.subtitle.enableAutoSizing=true;d.subtitle.fontSizeMin=.48f;d.subtitle.fontSizeMax=1.15f;
        d.subtitle.lineSpacing=32;d.subtitle.paragraphSpacing=8;d.subtitle.alignment=TextAlignmentOptions.Center;
        d.subtitle.textWrappingMode=TextWrappingModes.Normal;d.subtitle.overflowMode=TextOverflowModes.Overflow;
        d.subtitle.fontFeatures=new List<UnityEngine.TextCore.OTL_FeatureTag>{UnityEngine.TextCore.OTL_FeatureTag.kern,UnityEngine.TextCore.OTL_FeatureTag.mark,UnityEngine.TextCore.OTL_FeatureTag.mkmk};
        var art=d.bubble.transform.Find("Paper cloud artwork");if(art!=null)art.localScale=new Vector3(1.15f,1.35f,1);
        d.subtitle.transform.localPosition=new Vector3(0,.06f,-.055f);
        d.bubble.SetActive(false);
    }
    static ScriptDialogueActor Configure(GameObject root,DialoguePresenter d,ScriptSpeaker role,ScriptDialogueBook book,Transform viewer,Shader fade)
    {
        var actor=root.GetComponent<ScriptDialogueActor>()??root.AddComponent<ScriptDialogueActor>();
        actor.role=role;actor.book=book;actor.presenter=d;actor.viewer=viewer;actor.fadeShader=fade;actor.triggerDistance=3.6f;
        d.hideAfterScript=role==ScriptSpeaker.Museum||role==ScriptSpeaker.Arrival||role==ScriptSpeaker.God;
        Typography(d,book);
        if(d.nextButton!=null)Object.DestroyImmediate(d.nextButton);
        if(d.skipButton!=null)Object.DestroyImmediate(d.skipButton);
        d.nextButton=d.skipButton=d.replayButton=null;d.triggerPaging=true;
        foreach(var action in d.bubble.GetComponentsInChildren<NarrativeAction>(true)){
            if(role==ScriptSpeaker.Museum||role==ScriptSpeaker.Arrival||role==ScriptSpeaker.God)Object.DestroyImmediate(action.gameObject);
            else {Bind(action,actor.Replay);d.replayButton=action.gameObject;action.gameObject.SetActive(false);}
        }
        return actor;
    }
    static DialoguePresenter CloneBubble(GameObject root,DialoguePresenter source,Transform viewer,Transform speaker,NpcGuideController npc)
    {
        var prior=root.transform.Find("Script dialogue bubble");if(prior!=null)Object.DestroyImmediate(prior.gameObject);
        var bubble=Object.Instantiate(source.bubble,root.transform,false);bubble.name="Script dialogue bubble";
        bubble.transform.localPosition=new Vector3(0,2.82f,-.1f);bubble.transform.localRotation=Quaternion.identity;
        var d=root.GetComponent<DialoguePresenter>()??root.AddComponent<DialoguePresenter>();
        d.viewer=viewer;d.speaker=speaker;d.actor=npc;d.bubble=bubble;d.distance=5;
        d.subtitle=bubble.GetComponentsInChildren<TMP_Text>(true).Single(t=>t.name==source.subtitle.name);
        d.controls=bubble.GetComponentsInChildren<TMP_Text>(true).Single(t=>t.name==source.controls.name);
        d.nextButton=source.nextButton==null?null:bubble.GetComponentsInChildren<Transform>(true).Single(t=>t.name==source.nextButton.name).gameObject;
        d.skipButton=source.skipButton==null?null:bubble.GetComponentsInChildren<Transform>(true).Single(t=>t.name==source.skipButton.name).gameObject;
        return d;
    }
    static GameObject Root(Scene s,string name,Vector3 position)
    {
        var g=All<Transform>(s).Where(t=>t.name==name).Select(t=>t.gameObject).SingleOrDefault();if(g==null){g=new GameObject(name);SceneManager.MoveGameObjectToScene(g,s);}g.transform.position=position;return g;
    }
    static ScriptDialogueActor Monologue(Scene s,DialoguePresenter source,ScriptDialogueBook book,Transform viewer,ScriptSpeaker role,Shader fade)
    {
        var root=Root(s,"Script | "+role+" monologue",Vector3.zero);root.transform.SetParent(viewer,false);root.transform.localPosition=Vector3.zero;root.transform.localRotation=Quaternion.identity;root.transform.localScale=Vector3.one;
        var d=CloneBubble(root,source,viewer,viewer,null);d.bubble.transform.localPosition=new Vector3(0,-.18f,2.1f);d.bubble.transform.localRotation=Quaternion.Euler(0,180,0);d.bubble.transform.localScale=Vector3.one*.32f;d.distance=100;
        return Configure(root,d,role,book,viewer,fade);
    }
    static void Save(Scene s){EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);}
    public static object Main()
    {
        Clean();var book=Book();AssetDatabase.SaveAssets();
        var village=EditorSceneManager.OpenScene(Village);var old=All<NarrativeDirector>(village).Single();var viewer=old.viewer;var fade=old.trials.portals[0].fadeShader;
        var oldScript=Configure(old.actor.gameObject,old.dialogue,ScriptSpeaker.OldFly,book,viewer,fade);
        oldScript.replayStand=All<NarrativeGateController>(village).Single(g=>g.GetComponent<TrialDoorPortal>().requiredGate==NarrativeGate.Tower).transform;
        foreach(var action in All<NarrativeAction>(village))if(action.onPressed.GetPersistentEventCount()>0&&action.onPressed.GetPersistentMethodName(0)=="ReplayAtTower")Bind(action,oldScript.ReplayAtTower);
        var previousGift=old.actor.rightHand.Find("Script | offered crystal");if(previousGift!=null)Object.DestroyImmediate(previousGift.gameObject);
        var gift=GameObject.CreatePrimitive(PrimitiveType.Cube);gift.name="Script | offered crystal";gift.transform.SetParent(old.actor.rightHand,false);gift.transform.localPosition=new Vector3(0,.08f,-.025f);gift.transform.localScale=new Vector3(.11f,.16f,.07f);gift.transform.localRotation=Quaternion.Euler(0,30,25);Object.DestroyImmediate(gift.GetComponent<Collider>());gift.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Narrative/Materials/Fragment teal.mat");gift.SetActive(false);oldScript.giftVisual=gift;
        var bossReturn=All<PortalArrivalPoint>(village).Single(p=>p.arrivalId=="BossReturn");
        var stand=Root(village,"Script | farewell stand",bossReturn.transform.position+bossReturn.transform.right*1.4f+bossReturn.transform.forward*1.2f-Vector3.up*1.65f);oldScript.farewellStand=stand.transform;
        var pool=All<FragmentPickup>(village).Single(p=>p.kind==PickupKind.Pool);pool.enabled=false;pool.visual.gameObject.SetActive(false);if(pool.prompt!=null)pool.prompt.gameObject.SetActive(false);oldScript.poolPickup=pool; // runtime enables it after oldUnknown
        foreach(var item in new[]{("Short fly | NPC1",ScriptSpeaker.Short,new Vector3(-4.5f,.055f,-15)),("Tall fly | NPC2",ScriptSpeaker.Tall,new Vector3(4.3f,.055f,-13))}){
            var root=Root(village,item.Item1,item.Item3);var npc=root.GetComponent<NpcGuideController>()??root.AddComponent<NpcGuideController>();npc.viewer=viewer;npc.route=Array.Empty<Transform>();
            var d=CloneBubble(root,old.dialogue,viewer,root.transform,npc);d.bubble.transform.localPosition=new Vector3(0,item.Item2==ScriptSpeaker.Short?2.29f:3.14f,-.1f);Configure(root,d,item.Item2,book,viewer,fade);
        }
        Monologue(village,old.dialogue,book,viewer,ScriptSpeaker.Arrival,fade);Save(village);
        // Source UI is cloned across scenes while the clean village is open additively.
        var museum=EditorSceneManager.OpenScene(Museum,OpenSceneMode.Additive);SceneManager.SetActiveScene(museum);
        var museumViewer=All<XROrigin>(museum).Single().Camera.transform;
        var thought=Monologue(museum,old.dialogue,book,museumViewer,ScriptSpeaker.Museum,fade);
        thought.trigger=All<PaintingScenePortal>(museum).Single().transform;Save(museum);
        var bossScene=EditorSceneManager.OpenScene(Boss,OpenSceneMode.Additive);SceneManager.SetActiveScene(bossScene);
        var boss=All<BossChaseController>(bossScene).Single();var god=Root(bossScene,"Script | God",boss.entry.position+boss.entry.forward*2.3f);
        var godDialogue=CloneBubble(god,old.dialogue,boss.head,god.transform,null);godDialogue.bubble.transform.localPosition=new Vector3(0,2.82f,-.45f);
        var godScript=Configure(god,godDialogue,ScriptSpeaker.God,book,boss.head,fade);godScript.boss=boss;godScript.victoryGates=All<NarrativeGateController>(bossScene).Where(g=>g.GetComponent<TrialDoorPortal>().destinationScene==Village).Cast<Behaviour>().ToArray();
        var previous=god.transform.Find("Paper light presence");if(previous!=null)Object.DestroyImmediate(previous.gameObject);
        var presence=new GameObject("Paper light presence");presence.transform.SetParent(god.transform,false);godScript.presence=presence;
        var glow=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="Script | warm divine paper light"};glow.SetColor("_BaseColor",new Color(3.5f,2.1f,.65f));
        foreach(var shape in new[]{(PrimitiveType.Cylinder,new Vector3(0,1.1f,0),new Vector3(.24f,1.1f,.24f)),(PrimitiveType.Sphere,new Vector3(0,2.25f,0),Vector3.one*.4f)}){
            var g=GameObject.CreatePrimitive(shape.Item1);g.transform.SetParent(presence.transform,false);g.transform.localPosition=shape.Item2;g.transform.localScale=shape.Item3;Object.DestroyImmediate(g.GetComponent<Collider>());g.GetComponent<Renderer>().sharedMaterial=glow;
        }
        var light=presence.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.78f,.35f);light.intensity=3;light.range=5;presence.SetActive(false);
        for(int i=boss.onBossDefeated.GetPersistentEventCount()-1;i>=0;i--)if(boss.onBossDefeated.GetPersistentTarget(i) is ScriptDialogueActor)UnityEventTools.RemovePersistentListener(boss.onBossDefeated,i);
        UnityEventTools.AddPersistentListener(boss.onBossDefeated,godScript.OnBossVictory);Save(bossScene);
        EditorSceneManager.CloseScene(bossScene,true);EditorSceneManager.CloseScene(museum,true);SceneManager.SetActiveScene(village);AssetDatabase.SaveAssets();
        return new{passed=true,sections=new[]{book.museum.Length,book.arrival.Length,book.oldUnknown.Length,book.oldEnglish.Length,book.shortEnglish.Length,book.tallEnglish.Length,book.god.Length,book.farewell.Length},modifiedScenes=new[]{Museum,Village,Boss},next=All<NpcGuideController>(village).All(n=>n.visual!=null)?"Ready for Play":"Build short and tall cutout rigs before entering Play Mode"};
    }
}
