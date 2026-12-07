using System;using System.Reflection;using System.IO;using System.Linq;using BabelBlockout;using BabelBlockout.Narrative;using UnityEngine;
public static class VerifyNarrativeCore {
 static object Call(string name,params object[] a)=>typeof(TrialProgress).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,a);
 static void Check(bool c,string message){if(!c)throw new Exception(message);}
 public static object Main(){
 Check(Application.isPlaying,"Play required");Call("ResetSession");var story=NarrativeStory.Load();int events=0;Action<string> handler=_=>events++;TrialProgress.FragmentCollected+=handler;
 Check(TrialProgress.FragmentCount==0&&!TrialProgress.TruthRevealed&&!TrialProgress.ExitKey&&!TrialProgress.GameCompleted,"fresh session");
 var unknown=story.Render("You come home. You help. <b>Door</b>");Check(!unknown.Contains("YOU")&&unknown==story.Render("You come home. You help. <b>Door</b>"),"stable mask");Check(unknown.Contains("<b>")&&unknown.Contains("</b>"),"rich text tags preserved");
 Check(!(bool)Call("TryCollectFragment","Unknown"),"unknown rejected");Check(!(bool)Call("RevealTruth"),"truth gate");
 string[] ids={TrialProgress.PoolFragment,TrialProgress.A1Fragment,TrialProgress.A2Fragment,TrialProgress.A3Fragment};
 foreach(var id in ids){Check((bool)Call("TryCollectFragment",id),"first pickup");Check(!(bool)Call("TryCollectFragment",id),"duplicate rejected");Check(story.Render("You come")=="YOU COME","known words monotonic");}
 Check(events==4&&TrialProgress.TowerFragmentsRestored&&!TrialProgress.LanguageRestored&&TrialProgress.HasA1Fragment&&TrialProgress.HasA2Fragment,"first four exact ids unlock tower and legacy API");
 Check((bool)Call("TryCollectFragment",TrialProgress.BossFragment)&&TrialProgress.LanguageRestored&&TrialProgress.LanguageLevel==5,"fifth shard restores language");
 Check((bool)Call("RevealTruth")&&(bool)Call("CollectExitKey"),"truth then key");Call("CompleteGame");Check(TrialProgress.GameCompleted,"completion");
 Call("CompleteTutorial","jump");Call("MarkDialogueSeen","truth0");Call("ResetSession");
 Check(TrialProgress.FragmentCount==0&&!TrialProgress.ExitKey&&!TrialProgress.GameCompleted&&!TrialProgress.TutorialDone("jump")&&!TrialProgress.DialogueSeen("truth0"),"subsystem reset including no domain reload");
 var report=new{passed=true,mode="Editor Play Mode; isolated state injection via internal API, not gameplay",events,checks=new[]{"exact IDs","duplicate event","stable whole-word mask","monotonic vocabulary","legacy API","truth/key order","subsystem reset"}};
 File.WriteAllText("Design/Babel_Blockout/NarrativeOnboarding/M1_Core.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
 }
}
