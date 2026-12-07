// WRITES FinalRender gameplay additions, 02/05/Boss destinations, and the Quest build profile.
// Edit Mode only, all loaded scenes must be saved. Preserves gallery art and source scene GUIDs.
// Main installs gameplay; BuildList requires the confirmed A3 file at Assets/Scenes/05.unity.
using System;
using System.Linq;
using BabelBlockout;
using BabelBlockout.Narrative;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using Object=UnityEngine.Object;

public static class InstallMainlineFinalRender
{
    const string Museum="Assets/Scenes/01_Museum_FinalRender.unity",Legacy="Assets/Scenes/01_Museum_Blockout.unity",Village="Assets/Scenes/02_Village_Blockout.unity";
    static T[] All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
    static void Clean(){if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit Mode required");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Unsaved changes preserved: "+SceneManager.GetSceneAt(i).path);}
    static void Save(Scene s){EditorSceneManager.MarkSceneDirty(s);if(!EditorSceneManager.SaveScene(s))throw new Exception("Save failed: "+s.path);}
    public static object Main()
    {
        Clean();var village=EditorSceneManager.OpenScene(Village);
        var source=EditorSceneManager.OpenScene(Legacy,OpenSceneMode.Additive);
        var museum=EditorSceneManager.OpenScene(Museum,OpenSceneMode.Additive);SceneManager.SetActiveScene(museum);
        var xr=All<XROrigin>(museum).SingleOrDefault();
        if(xr==null){
            var legacy=All<XROrigin>(source).Single();
            var copy=Object.Instantiate(legacy.transform.parent.gameObject);copy.name="Mainline | museum XR player";SceneManager.MoveGameObjectToScene(copy,museum);
            xr=copy.GetComponentInChildren<XROrigin>(true);var manager=copy.GetComponentInChildren<XRInteractionManager>(true);
            foreach(var child in copy.transform.Cast<Transform>().ToArray())if(child!=xr.transform&&child!=manager.transform)Object.DestroyImmediate(child.gameObject);
            var oldCamera=All<Camera>(museum).Single(c=>c!=xr.Camera&&c.CompareTag("MainCamera"));
            var oldData=oldCamera.GetComponent<UniversalAdditionalCameraData>();var newData=xr.Camera.GetComponent<UniversalAdditionalCameraData>();
            if(oldData!=null&&newData!=null)EditorUtility.CopySerialized(oldData,newData);
            oldCamera.GetComponentInParent<MuseumFlythrough>().gameObject.SetActive(false);
            xr.transform.SetPositionAndRotation(new Vector3(0,.08f,.7f),Quaternion.identity);
            xr.CameraFloorOffsetObject.transform.localPosition=Vector3.up*1.65f;
            xr.Camera.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);xr.Camera.enabled=true;
        }
        var painting=All<PaintingScenePortal>(museum).SingleOrDefault();
        if(painting==null){
            var placeholder=All<Transform>(museum).Single(t=>t.name=="Future painting transition trigger [placeholder]");
            placeholder.name="Painting portal | to 02 village";placeholder.position=new Vector3(0,1.7f,7.1f);
            var trigger=placeholder.GetComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(3.5f,3.4f,1.1f);
            painting=placeholder.gameObject.AddComponent<PaintingScenePortal>();
            var effects=placeholder.gameObject.AddComponent<PaintingPortalEffects>();
            EditorUtility.CopySerialized(All<PaintingPortalEffects>(source).Single(),effects);
            var canvas=All<Renderer>(museum).Single(r=>r.name=="Oil painting canvas");
            effects.paintingCenter=placeholder.InverseTransformPoint(canvas.bounds.center)-Vector3.forward*.04f;
            effects.paintingSize=new Vector2(canvas.bounds.size.x,canvas.bounds.size.y);
        }
        painting.player=xr.Camera.transform;painting.destinationScene=Village;
        var ending=All<MuseumEnding>(museum).SingleOrDefault();
        if(ending==null){
            var original=All<MuseumEnding>(source).Single();var root=Object.Instantiate(original.gameObject);SceneManager.MoveGameObjectToScene(root,museum);
            ending=root.GetComponent<MuseumEnding>();
            ending.completion.transform.SetPositionAndRotation(new Vector3(0,1.75f,4.2f),Quaternion.identity);
            foreach(var point in root.GetComponentsInChildren<PortalArrivalPoint>(true))
                point.transform.SetPositionAndRotation(new Vector3(0,1.73f,point.arrivalId=="MuseumStart"?.7f:1.2f),Quaternion.identity);
        }
        ending.viewer=xr.Camera.transform;ending.completion.SetActive(false);Save(museum);
        EditorSceneManager.CloseScene(source,true);EditorSceneManager.CloseScene(museum,true);SceneManager.SetActiveScene(village);
        var sequence=All<TrialPortalSequence>(village).Single();sequence.portals[2].destinationScene="Assets/Scenes/05.unity";
        foreach(var portal in All<TrialDoorPortal>(village))if(portal.destinationScene==Legacy)portal.destinationScene=Museum;Save(village);
        var boss=EditorSceneManager.OpenScene("Assets/Scenes/Boss.unity",OpenSceneMode.Additive);
        bool changed=false;foreach(var portal in All<TrialDoorPortal>(boss))if(portal.destinationScene==Legacy){portal.destinationScene=Museum;changed=true;}
        if(changed)Save(boss);EditorSceneManager.CloseScene(boss,true);SceneManager.SetActiveScene(village);
        return new{passed=true,museum=Museum,a3=sequence.portals[2].destinationScene,artworkPreserved=true};
    }
    public static object BuildList()
    {
        Clean();var names=new[]{"01_Museum_FinalRender","02_Village_Blockout","03_LavaPillar_Blockout","04_Archery_Trial","05","Boss"};
        var scenes=names.Select(n=>new EditorBuildSettingsScene("Assets/Scenes/"+n+".unity",true)).ToArray();
        foreach(var scene in scenes)if(AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path)==null)throw new Exception("Scene missing: "+scene.path);
        var profile=AssetDatabase.LoadAssetAtPath<BuildProfile>("Assets/Settings/Build Profiles/Quest 3 - Museum and Gardens.asset");
        profile.overrideGlobalScenes=true;profile.scenes=scenes;EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
        EditorBuildSettings.globalScenes=scenes;
        return new{passed=true,scenes=profile.scenes.Select(s=>s.path).ToArray()};
    }
    public static object A3Connections()
    {
        Clean();var village=EditorSceneManager.OpenScene(Village);
        var entry=All<TrialPortalSequence>(village).Single().portals[2];
        entry.destinationScene="Assets/Scenes/05.unity";Save(village);
        var a3=EditorSceneManager.OpenScene(entry.destinationScene,OpenSceneMode.Additive);
        var exit=All<TrialDoorPortal>(a3).Single();
        exit.destinationScene=Village;exit.destinationArrivalId=TrialProgress.A3ReturnArrivalId;Save(a3);
        if(!All<PortalArrivalPoint>(a3).Any(p=>p.arrivalId==entry.destinationArrivalId))throw new Exception("A3 entry marker missing");
        EditorSceneManager.CloseScene(a3,true);SceneManager.SetActiveScene(village);
        return new{passed=true,entry=entry.destinationScene,returnScene=Village,returnArrival=TrialProgress.A3ReturnArrivalId};
    }
}
