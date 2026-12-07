using System;using System.IO;using System.Linq;using System.Collections.Generic;using BabelBlockout;using BabelBlockout.Narrative;using ArcheryTrial;using UnityEngine;using UnityEngine.SceneManagement;using UnityEditor;using UnityEditor.SceneManagement;
public static class AuditNarrative
{
 public static object Main()
 {
 if(EditorApplication.isPlaying)throw new Exception("Edit Mode required");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Unsaved changes preserved");
 var setup=EditorSceneManager.GetSceneManagerSetup();var results=new List<object>();
 foreach(var path in new[]{"Assets/Scenes/01_Museum_Blockout.unity","Assets/Scenes/02_Village_Blockout.unity","Assets/Scenes/03_LavaPillar_Blockout.unity","Assets/Scenes/04_Archery_Trial.unity","Assets/Scenes/05_Symbol_Trial.unity","Assets/Scenes/06_Tower_Maze.unity"}){
 var s=SceneManager.GetSceneByPath(path);bool existing=s.isLoaded;if(!existing)s=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);var all=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();int missing=all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));if(missing>0)throw new Exception("Missing scripts in "+path);
 var arrivals=all.Select(t=>t.GetComponent<PortalArrivalPoint>()).Where(p=>p!=null).ToArray();if(arrivals.GroupBy(p=>p.arrivalId??"").Any(g=>g.Count()>1))throw new Exception("Duplicate arrival in "+path);
 if(path.Contains("02_")){if(all.Count(t=>t.GetComponent<NpcGuideController>()!=null)!=1||all.Any(t=>t.GetComponent<ArcheryNpcWordReveal>()!=null))throw new Exception("Guide migration incomplete");if(all.Single(t=>t.GetComponent<TrialPortalSequence>()!=null).GetComponent<TrialPortalSequence>().portals.Distinct().Count()!=6)throw new Exception("Six doors lost");}
 if(path.Contains("04_")){var trial=all.Select(t=>t.GetComponent<ArcheryTrialController>()).Single(t=>t!=null);if(trial.targets.Length!=15||!trial.useCourtyardRounds)throw new Exception("A2 courtyard changed");}
 results.Add(new{path,missingScripts=missing,arrivals=arrivals.Select(p=>p.arrivalId??"").ToArray(),guid=AssetDatabase.AssetPathToGUID(path)});if(!existing)EditorSceneManager.CloseScene(s,true);
 }
 EditorSceneManager.RestoreSceneManagerSetup(setup);var profile=UnityEditor.Build.Profile.BuildProfile.GetActiveBuildProfile();var scenes=profile.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();if(scenes.Length!=6||scenes.Distinct().Count()!=6)throw new Exception("Profile should contain six unique scenes");
 var report=new{passed=true,profile=profile.name,scenes,results};File.WriteAllText("Design/Babel_Blockout/NarrativeOnboarding/M7_SceneAudit.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
 }
}
