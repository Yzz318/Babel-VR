using System;using System.Linq;using System.IO;using BabelBlockout;using BabelBlockout.Narrative;using TMPro;using UnityEngine;using UnityEngine.SceneManagement;using UnityEditor;using UnityEditor.SceneManagement;using Object=UnityEngine.Object;
public static class PolishNarrative
{
 static T[] All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
 public static object Main()
 {
 if(EditorApplication.isPlaying)throw new Exception("Edit Mode required");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Preserve unsaved changes");var setup=EditorSceneManager.GetSceneManagerSetup();
 var village=SceneManager.GetSceneByPath("Assets/Scenes/02_Village_Blockout.unity");if(!village.isLoaded)village=EditorSceneManager.OpenScene("Assets/Scenes/02_Village_Blockout.unity",OpenSceneMode.Additive);var d=All<DialoguePresenter>(village).Single();var director=All<NarrativeDirector>(village).Single();
 d.bubble.transform.Find("Ink subtitle backing").localScale=new Vector3(2.9f,1.02f,.035f);d.subtitle.rectTransform.sizeDelta=new Vector2(2.7f,.65f);d.subtitle.fontSize=1.12f;d.subtitle.transform.localPosition=new Vector3(0,.15f,-.04f);d.controls.fontSize=.42f;d.controls.rectTransform.sizeDelta=new Vector2(2.7f,.26f);d.controls.transform.localPosition=new Vector3(0,-.27f,-.04f);
 d.bubble.transform.Cast<Transform>().Single(t=>t.name=="REPLAY / HINT").localPosition=new Vector3(2.2f,-.3f,0);
 director.objective.transform.SetParent(d.actor.transform,false);director.objective.transform.localPosition=new Vector3(-2.05f,1.5f,-.12f);director.objective.rectTransform.sizeDelta=new Vector2(1.8f,1.1f);director.objective.fontSize=.64f;
 var placement=All<NarrativePlacement>(village).Single();placement.objective=null;
 foreach(var a in d.bubble.GetComponentsInChildren<NarrativeAction>(true)){var text=a.GetComponentInChildren<TMP_Text>();text.fontSize=.65f;}
 EditorSceneManager.MarkSceneDirty(village);EditorSceneManager.SaveScene(village);EditorSceneManager.CloseScene(village,true);
 foreach(var path in new[]{"Assets/Scenes/05_Symbol_Trial.unity","Assets/Scenes/06_Tower_Maze.unity"}){
 var s=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);SceneManager.SetActiveScene(s);var root=s.GetRootGameObjects().First().transform;
 if(path.Contains("06_")){
 All<PortalArrivalPoint>(s).Single(a=>a.arrivalId=="MazeKeyCheckpoint").transform.position=new Vector3(15,1.65f,3.9f);
 var guardian=All<MazeGuardian>(s).Single();var extra=new System.Collections.Generic.List<Transform>();
 foreach(var pos in new[]{new Vector3(17.1f,0,12),new Vector3(17.1f,0,14.3f)}){var n=All<Transform>(s).FirstOrDefault(t=>t.name=="Cover bypass node"&&Vector3.Distance(t.position,pos)<.02f);if(n==null){n=new GameObject("Cover bypass node").transform;n.SetParent(root,false);n.position=pos;}extra.Add(n);}guardian.nodes=guardian.nodes.Concat(extra).Distinct().ToArray();
 }
 foreach(var cam in All<Camera>(s)){cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.025f,.04f,.075f);}
 foreach(var txt in All<TMP_Text>(s)){
 if(txt.name=="Demonstration and current step")txt.fontSize=1.75f;
 if(txt.name=="Readable word")txt.fontSize=1.1f;
 if(txt.name=="Guardian readable state")txt.fontSize=.9f;
 }
 if(path.Contains("05_")&&!All<Transform>(s).Any(t=>t.name=="Narrative polish | garden pergola")){
 var deco=new GameObject("Narrative polish | garden pergola").transform;deco.SetParent(root,false);var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Narrative/Materials/Room antique gold.mat");var green=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Narrative/Materials/Room garden leaves.mat");
 void Box(string n,Vector3 p,Vector3 size,Material m){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(deco,false);g.transform.localPosition=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;Object.DestroyImmediate(g.GetComponent<Collider>());}
 foreach(float z in new[]{1f,5f,9f,13f}){Box("Open garden pergola beam",new Vector3(0,3.45f,z),new Vector3(10.5f,.12f,.18f),wood);foreach(int side in new[]{-1,1})for(int i=0;i<5;i++){Box("Paper climbing vine",new Vector3(side*(4.1f+i*.16f),3.2f-i*.11f,z),new Vector3(.3f,.23f,.035f),green);}}
 foreach(float x in new[]{-1.3f,1.3f})Box("Quiet gold route inlay",new Vector3(x,.01f,8),new Vector3(.045f,.015f,10.2f),wood);
 foreach(float x in new[]{-4.5f,4.5f}){var g=new GameObject("Warm garden torch");g.transform.SetParent(deco,false);g.transform.localPosition=new Vector3(x,2.3f,6);var l=g.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.65f,.32f);l.intensity=2.3f;l.range=8;l.shadows=LightShadows.None;Box("Torch stone bracket",new Vector3(x,1.4f,6),new Vector3(.2f,1.8f,.2f),wood);}
 }
 EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);EditorSceneManager.CloseScene(s,true);
 }
 EditorSceneManager.RestoreSceneManagerSetup(setup);return "Caption kept above paper head; replay moved to side; objective separated; symbol lettering enlarged, warm garden pergola added; maze retains its authored collisions";
 }
 public static object SymbolControls()
 {
 if(EditorApplication.isPlaying)throw new Exception("Edit required");var s=EditorSceneManager.OpenScene("Assets/Scenes/05_Symbol_Trial.unity",OpenSceneMode.Additive);
 var text=All<TMP_Text>(s).Single(t=>t.name=="Controls");text.transform.position=new Vector3(-3.5f,1.65f,.5f);text.transform.rotation=Quaternion.LookRotation(new Vector3(-3.5f,0,.5f));text.rectTransform.sizeDelta=new Vector2(2.5f,1.05f);text.fontSize=.72f;
 if(text.transform.Find("Controls stone backing")==null){var panel=GameObject.CreatePrimitive(PrimitiveType.Cube);panel.name="Controls stone backing";panel.transform.SetParent(text.transform,false);panel.transform.localPosition=new Vector3(0,0,.04f);panel.transform.localScale=new Vector3(2.7f,1.2f,.04f);panel.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Narrative/Materials/Room deep ink.mat");Object.DestroyImmediate(panel.GetComponent<Collider>());}
 EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);EditorSceneManager.CloseScene(s,true);return "Entry controls moved beside the walkway, clear of the LIGHT symbol";
 }
}
