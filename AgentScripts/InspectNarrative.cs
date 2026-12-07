using System; using System.Linq; using System.IO; using BabelBlockout; using TMPro; using Unity.XR.CoreUtils; using UnityEngine; using UnityEngine.SceneManagement; using UnityEditor; using UnityEditor.SceneManagement;
public static class InspectNarrative {
 public static object Main(){
 if(EditorApplication.isPlaying)throw new Exception("Edit required");
 var setup=EditorSceneManager.GetSceneManagerSetup(); var reports=new System.Collections.Generic.List<object>();
 foreach(var path in new[]{"Assets/Scenes/01_Museum_Blockout.unity","Assets/Scenes/02_Village_Blockout.unity","Assets/Scenes/03_LavaPillar_Blockout.unity"}) {
 var s=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);var all=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
 reports.Add(new {path, xr=all.Select(t=>t.GetComponent<XROrigin>()).Where(x=>x!=null).Select(x=>new{x.name,eye=x.Camera.transform.position.ToString(),root=x.transform.position.ToString()}).ToArray(),objects=all.Where(t=>t.GetComponent<TrialDoorPortal>()!=null||t.GetComponent<PortalArrivalPoint>()!=null||t.GetComponent<LavaTrialGoal>()!=null||t.GetComponent<PaintingScenePortal>()!=null||t.name.Contains("A2 Guide")|| t.name.ToLower().Contains("pool")||t.name.Contains("入口")||t.name.ToLower().Contains("central")||t.name.Contains("塔")||t.name.ToLower().Contains("entry slab")).Select(t=>new{t.name,pos=t.position.ToString(),rot=t.eulerAngles.ToString(),scale=t.lossyScale.ToString(),parent=t.parent?.name,components=t.GetComponents<Component>().Select(c=>c?.GetType().Name).ToArray()}).ToArray(),arrivals=all.Select(t=>t.GetComponent<PortalArrivalPoint>()).Where(p=>p!=null).Select(p=>new{p.arrivalId,pos=p.transform.position.ToString()}).ToArray()});
 EditorSceneManager.CloseScene(s,true);
 }
 EditorSceneManager.RestoreSceneManagerSetup(setup);var profile=UnityEditor.Build.Profile.BuildProfile.GetActiveBuildProfile(); var so=new SerializedObject(profile); var scenes=so.FindProperty("m_Scenes");
 var profileScenes=new System.Collections.Generic.List<string>();for(int i=0;i<scenes.arraySize;i++)profileScenes.Add(scenes.GetArrayElementAtIndex(i).FindPropertyRelative("m_path").stringValue);
 var result=new{reports,profileScenes};Directory.CreateDirectory("Design/Babel_Blockout/NarrativeOnboarding");File.WriteAllText("Design/Babel_Blockout/NarrativeOnboarding/M0.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
 }
}
