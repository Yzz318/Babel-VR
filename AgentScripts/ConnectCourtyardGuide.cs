using System;
using System.Linq;
using ArcheryTrial;
using BabelBlockout;
using PaperStage;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
public static class ConnectCourtyardGuide
{
    public static object Main()
    {
        if(EditorApplication.isPlaying)throw new Exception("Edit Mode required");var current=SceneManager.GetActiveScene();
        var village=EditorSceneManager.OpenScene("Assets/Scenes/02_Village_Blockout.unity",OpenSceneMode.Additive);
        if(village.GetRootGameObjects().Any(g=>g.name=="A2 Guide | words restored")){EditorSceneManager.CloseScene(village,true);return "Guide already exists";}
        var sequence=village.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TrialPortalSequence>(true)).Single();
        var xr=village.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<XROrigin>(true)).Single();
        var source=EditorSceneManager.OpenScene("Assets/Scenes/03_Paper_Stage_Study.unity",OpenSceneMode.Additive);
        var character=source.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="Character B - original small design");
        SceneManager.SetActiveScene(village);var guide=Object.Instantiate(character.gameObject);guide.name="A2 Guide | words restored";SceneManager.MoveGameObjectToScene(guide,village);
        guide.transform.position=sequence.portals[1].transform.TransformPoint(new Vector3(1.7f,-1.4f,-2.4f));guide.transform.localScale=Vector3.one;
        guide.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(guide.transform.position-xr.Camera.transform.position,Vector3.up));
        var face=guide.AddComponent<PaperNpcFacePlayer>();var so=new SerializedObject(face);so.FindProperty("playerCamera").objectReferenceValue=xr.Camera.transform;so.ApplyModifiedPropertiesWithoutUndo();
        var bubble=new GameObject("First words recovered from A2");bubble.transform.SetParent(guide.transform,false);bubble.transform.localPosition=new Vector3(0,2.1f,0);
        var text=bubble.AddComponent<TextMeshPro>();text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset");text.fontSize=.75f;text.color=new Color(.72f,.94f,.89f);text.text="... /// ... ||| ...";text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(3.5f,.6f);text.textWrappingMode=TextWrappingModes.NoWrap;
        var reveal=guide.AddComponent<ArcheryNpcWordReveal>();reveal.dialogue=text;reveal.dialogueGroup=bubble;reveal.viewer=xr.Camera.transform;reveal.revealDistance=4.5f;bubble.SetActive(false);
        EditorSceneManager.CloseScene(source,true);EditorSceneManager.MarkSceneDirty(village);EditorSceneManager.SaveScene(village);
        var position=guide.transform.position.ToString();EditorSceneManager.CloseScene(village,true);SceneManager.SetActiveScene(current);
        return new{guide="Existing original small paper character reused near A2",position,scene="Assets/Scenes/02_Village_Blockout.unity"};
    }
}
