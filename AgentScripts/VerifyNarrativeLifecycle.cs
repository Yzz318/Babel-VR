using System;using System.IO;using System.Reflection;using BabelBlockout;using UnityEditor;using UnityEngine;
public static class VerifyNarrativeLifecycle
{
 const string Out="Design/Babel_Blockout/NarrativeOnboarding/";
 public static object Configure()
 {
 if(EditorApplication.isPlaying)throw new Exception("Edit mode required");string path=Out+"EditorOptionsBefore.json";if(!File.Exists(path))File.WriteAllText(path,Newtonsoft.Json.JsonConvert.SerializeObject(new{enabled=EditorSettings.enterPlayModeOptionsEnabled,options=(int)EditorSettings.enterPlayModeOptions}));
 EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;return "Next Play Mode uses disabled domain reload";
 }
 public static object Seed()
 {
 if(!Application.isPlaying)throw new Exception("Play required");foreach(string id in new[]{TrialProgress.PoolFragment,TrialProgress.A1Fragment,TrialProgress.A2Fragment,TrialProgress.A3Fragment})Call("TryCollectFragment",id);Call("CompleteTutorial","lifecycle");Call("MarkDialogueSeen","lifecycle");Call("RevealTruth");Call("CollectExitKey");Call("CompleteGame");return "Isolated lifecycle test state seeded; now stop and enter Play Mode again";
 }
 static object Call(string name,params object[] args)=>typeof(TrialProgress).GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args);
 public static object Fresh()
 {
 bool pass=Application.isPlaying&&TrialProgress.FragmentCount==0&&!TrialProgress.TruthRevealed&&!TrialProgress.ExitKey&&!TrialProgress.GameCompleted&&!TrialProgress.TutorialDone("lifecycle")&&!TrialProgress.DialogueSeen("lifecycle");if(!pass)throw new Exception("Session did not reset");
 var report=new{passed=true,mode="Actual stop/start with Editor domain reload disabled; no reset API called by this assertion",fragments=TrialProgress.FragmentCount,domainReloadDisabled=EditorSettings.enterPlayModeOptionsEnabled&&(EditorSettings.enterPlayModeOptions&EnterPlayModeOptions.DisableDomainReload)!=0};File.WriteAllText(Out+"M7_Lifecycle.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
 }
 public static object Restore(){var o=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Out+"EditorOptionsBefore.json"));EditorSettings.enterPlayModeOptionsEnabled=(bool)o["enabled"];EditorSettings.enterPlayModeOptions=(EnterPlayModeOptions)(int)o["options"];return "Editor Play Mode options restored";}
}
