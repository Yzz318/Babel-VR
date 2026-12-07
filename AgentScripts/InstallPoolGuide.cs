// WRITES ONLY 02_Village_Blockout: links the old fly's ScriptDialogueActor to the disabled Pool_01 pickup
// so the old fly walks to the pool after oldUnknown and the player collects Pool_01 there. Edit Mode, re-runnable.
using System.Linq; using BabelBlockout.Narrative; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using Object=UnityEngine.Object;
public static class InstallPoolGuide
{
    public static object Main()
    {
        if(Application.isPlaying)throw new System.Exception("Edit Mode required");
        var s=EditorSceneManager.GetActiveScene();
        if(s.path!="Assets/Scenes/02_Village_Blockout.unity"){if(s.isDirty)throw new System.Exception("Active scene has unsaved changes: "+s.path);s=EditorSceneManager.OpenScene("Assets/Scenes/02_Village_Blockout.unity");}
        var old=Object.FindObjectsByType<ScriptDialogueActor>(FindObjectsInactive.Include).Single(a=>a.role==ScriptSpeaker.OldFly);
        var pool=Object.FindObjectsByType<FragmentPickup>(FindObjectsInactive.Include).Single(p=>p.kind==PickupKind.Pool);
        Undo.RecordObject(old,"Pool guide");old.poolPickup=pool;pool.enabled=false;EditorUtility.SetDirty(old);EditorUtility.SetDirty(pool);
        EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);
        return new{scene=s.path,oldFly=old.name,pickup=pool.name,route=old.presenter.actor.route.Select(r=>r.name).ToArray()};
    }
}
