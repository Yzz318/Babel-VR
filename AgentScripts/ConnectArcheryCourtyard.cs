using System;
using System.IO;
using System.Linq;
using BabelBlockout;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class ConnectArcheryCourtyard
{
    public static object Main()
    {
        if(EditorApplication.isPlaying)throw new Exception("Requires Edit Mode");
        var current=SceneManager.GetActiveScene();if(current.isDirty)throw new Exception("Unsaved scene preserved");
        var village=EditorSceneManager.OpenScene("Assets/Scenes/02_Village_Blockout.unity",OpenSceneMode.Additive);
        var sequence=village.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TrialPortalSequence>(true)).Single();
        var a2=sequence.portals[1];var a3=sequence.portals[2];
        Undo.RecordObject(a2,"Connect archery A2");a2.destinationScene="Assets/Scenes/04_Archery_Trial.unity";a2.destinationArrivalId="ArcheryEntry";a2.fadeShader=sequence.portals[0].fadeShader;
        var arrival=village.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PortalArrivalPoint>(true)).FirstOrDefault(p=>p.arrivalId==TrialProgress.A2ReturnArrivalId);
        if(arrival==null){var g=new GameObject("A2 Return | courtyard fragment restored");SceneManager.MoveGameObjectToScene(g,village);arrival=g.AddComponent<PortalArrivalPoint>();arrival.arrivalId=TrialProgress.A2ReturnArrivalId;}
        var eye=a2.transform.TransformPoint(new Vector3(0,.12f,-2.2f));var facing=Vector3.ProjectOnPlane(a3.transform.position-eye,Vector3.up).normalized;arrival.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(facing));
        EditorSceneManager.MarkSceneDirty(village);EditorSceneManager.SaveScene(village);EditorSceneManager.CloseScene(village,true);SceneManager.SetActiveScene(current);
        string profilePath="Assets/Settings/Build Profiles/Quest 3 - Museum and Gardens.asset";
        string backup="Design/Babel_Blockout/ArcheryTrial/BeforeCourtyard/Quest 3 - Museum and Gardens.asset";
        if(!File.Exists(backup))File.Copy(profilePath,backup);
        var profile=AssetDatabase.LoadMainAssetAtPath(profilePath);var so=new SerializedObject(profile);var scenes=so.FindProperty("m_Scenes");
        if(scenes==null)throw new Exception("Profile scene list not found");
        string path="Assets/Scenes/04_Archery_Trial.unity";bool exists=false;
        for(int i=0;i<scenes.arraySize;i++)if(scenes.GetArrayElementAtIndex(i).FindPropertyRelative("m_path").stringValue==path)exists=true;
        if(!exists){scenes.InsertArrayElementAtIndex(scenes.arraySize);var item=scenes.GetArrayElementAtIndex(scenes.arraySize-1);item.FindPropertyRelative("m_path").stringValue=path;item.FindPropertyRelative("m_enabled").boolValue=true;item.FindPropertyRelative("m_guid").stringValue=AssetDatabase.AssetPathToGUID(path);so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();}
        EditorUtility.SetDirty(profile);AssetDatabase.SaveAssetIfDirty(profile);AssetDatabase.ForceReserializeAssets(new[]{profilePath});
        return new{a2Destination=path,arrival=eye.ToString(),profileIncluded=true,archeryGuid=AssetDatabase.AssetPathToGUID(path)};
    }
}
