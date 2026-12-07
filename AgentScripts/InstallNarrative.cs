using System; using System.IO; using System.Linq; using BabelBlockout; using BabelBlockout.Narrative; using UnityEngine; using UnityEditor;
public static class InstallNarrative
{
 public static object Story()
 {
 const string path="Assets/BabelBlockout/Narrative/Resources/NarrativeStory.asset";
 var story=AssetDatabase.LoadAssetAtPath<NarrativeStory>(path);
 if(story==null){story=ScriptableObject.CreateInstance<NarrativeStory>();AssetDatabase.CreateAsset(story,path);}
 story.words=new[]{W("YOU",TrialProgress.PoolFragment),W("COME",TrialProgress.PoolFragment),W("HELP",TrialProgress.A1Fragment),W("FRAGMENT",TrialProgress.A1Fragment),W("MORE",TrialProgress.A1Fragment),W("DOOR",TrialProgress.A1Fragment),W("HOME",TrialProgress.A2Fragment),W("VOICE",TrialProgress.A2Fragment),W("TOWER",TrialProgress.A2Fragment),W("GUARDIAN",TrialProgress.A2Fragment),W("HIDE",TrialProgress.A2Fragment),W("WATER",TrialProgress.A2Fragment),W("LIGHT",TrialProgress.A2Fragment)};
 story.lines=new[]{L("comfort","Don't be afraid. I will help you get home.",NpcGesture.Wave,6),L("pool","You can hear a little now. Come with me.",NpcGesture.Celebrate,7),L("a1","You found a fragment. There are more beyond that door.",NpcGesture.Point,8),L("a2","The guardian broke our voice. Hide when you enter the tower.",NpcGesture.Worried,9),L("truth0","Don't be afraid. I will help you get home.",NpcGesture.Speak,6),L("truth1","You can finally understand me.",NpcGesture.Celebrate,5),L("truth2","The guardian broke our language.\nWe could no longer understand each other.",NpcGesture.Worried,8),L("truth3","The key is inside the maze in the tower.",NpcGesture.Point,6),L("truth4","Stay out of the guardian's sight.\nFind the key, then reach the frame at the top.",NpcGesture.Worried,9),L("truth5","The frame will take you home.",NpcGesture.Farewell,6)};
 EditorUtility.SetDirty(story);AssetDatabase.SaveAssets();return "Story data installed: four required fragment IDs, shared lexicon and 10 replayable lines";
 }
 static NarrativeStory.Word W(string id,string fragment)=>new NarrativeStory.Word{id=id,fragment=fragment};
 static NarrativeStory.Line L(string id,string text,NpcGesture gesture,float seconds)=>new NarrativeStory.Line{id=id,text=text,gesture=gesture,seconds=seconds};
}
