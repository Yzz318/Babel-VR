using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class CleanupUnusedVillageLights
{
    public static object Main()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||EditorApplication.isCompiling||scene.path!="Assets/Scenes/02_Village_Blockout.unity")
            throw new Exception("Requires the idle village in Edit Mode.");
        var components=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c!=null).ToArray();
        var lights=components.OfType<Light>().ToArray();
        var targets=lights.Where(l=>!l.isActiveAndEnabled).ToArray();
        var names=new HashSet<string>{"Basin reflected warm light","Soft warm garden fill","Upper garden fill",
            "Doorway warm bounce","Door light spilling onto stair landing","Royal arch warm wash","Waterfall reflected moonlight",
            "Warm invitation across lower stair","Vestibule relief warm wash","Vestibule threshold bounce","Warm stair riser bounce"};
        if(targets.Any(l=>!names.Contains(l.name)))throw new Exception("An unexpected disabled light needs inspection.");
        if(targets.Any(l=>l.transform.childCount!=0||l.GetComponents<Component>().Any(c=>!(c is Transform)&&!(c is Light)&&c.GetType().Name!="UniversalAdditionalLightData")))
            throw new Exception("Old light object contains other scene content.");
        var targetObjects=new HashSet<UnityEngine.Object>(targets.SelectMany(l=>new UnityEngine.Object[]{l,l.gameObject,l.transform}));
        var targetGos=new HashSet<GameObject>(targets.Select(l=>l.gameObject));
        var references=new List<string>();
        // Transform parent/child links are maintained automatically when an object is deleted.
        foreach(var c in components.Where(c=>!targetGos.Contains(c.gameObject)&&!(c is Transform)))
        {
            using(var serialized=new SerializedObject(c))
            {
                var iterator=serialized.GetIterator();
                while(iterator.Next(true))
                    if(iterator.propertyType==SerializedPropertyType.ObjectReference&&iterator.objectReferenceValue!=null&&targetObjects.Contains(iterator.objectReferenceValue))
                        references.Add(c.name+" / "+c.GetType().Name+" / "+iterator.propertyPath);
            }
        }
        if(references.Count>0)throw new Exception("Old lights still referenced: "+string.Join(", ",references));
        string backup="Design/Babel_Blockout/DoorGuidance/BeforeUnusedLightCleanup_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss")+".unity";
        if(!EditorSceneManager.SaveScene(scene,backup,true))throw new Exception("Backup failed.");
        int activeBefore=lights.Count(l=>l.isActiveAndEnabled);
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Delete unused village lights");
        try
        {
            var removed=targets.Select(l=>l.name).ToArray();
            foreach(var target in targets)Undo.DestroyObjectImmediate(target.gameObject);
            var remaining=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>(true)).ToArray();
            if(remaining.Count(l=>l.isActiveAndEnabled)!=activeBefore||remaining.Any(l=>!l.isActiveAndEnabled))
                throw new Exception("Active light set changed unexpectedly.");
            Undo.CollapseUndoOperations(undo);EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene save failed.");
            return new{deleted=removed.Length,removed,activeLights=activeBefore,unusedLightsRemaining=0,backup,saved=!scene.isDirty};
        }
        catch{Undo.RevertAllDownToGroup(undo);throw;}
    }
}
