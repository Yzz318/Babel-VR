using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class CreatePaperMuseumTest
{
    public const string Source="Assets/Scenes/01_Museum_Blockout.unity";
    public const string Target="Assets/Scenes/01_Museum_Paper_VR_Test.unity";
    public static object Main()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play mode first.");
        for(int i=0;i<SceneManager.sceneCount;i++)
        {
            var open=SceneManager.GetSceneAt(i);
            if(!open.isDirty)continue;
            if(open.path=="Assets/Scenes/03_Paper_Stage_Study.unity")EditorSceneManager.SaveScene(open);
            else throw new Exception("Unsaved scene preserved: "+open.path);
        }
        if(File.Exists(Target))throw new Exception("The test copy already exists; refusing to overwrite.");
        if(!AssetDatabase.CopyAsset(Source,Target))throw new Exception("Could not copy the original scene.");
        var scene=EditorSceneManager.OpenScene(Target,OpenSceneMode.Single);
        return new{scene=scene.path,roots=scene.GetRootGameObjects().Select(g=>new{name=g.name,position=g.transform.position.ToString()}).ToArray(),
            cameras=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Select(c=>new{c.name,c.enabled,active=c.gameObject.activeInHierarchy,position=c.transform.position.ToString()}).ToArray(),
            groups=UnityEngine.Object.FindObjectsByType<Transform>().Where(t=>t.parent!=null&&t.parent.parent==null).Select(t=>t.name).ToArray(),
            materials=UnityEngine.Object.FindObjectsByType<MeshRenderer>().SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.name).Distinct().ToArray()};
    }
}
