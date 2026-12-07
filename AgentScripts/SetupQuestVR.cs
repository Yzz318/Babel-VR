using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Unity.XR.CoreUtils;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using BabelBlockout;

// Run explicitly. Uses the project's original XR Rig prefab; never edits that prefab.
public static class SetupQuestVR
{
    public static string Main()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            throw new Exception("Stop Play and wait for compilation first.");
        for (int i=0;i<SceneManager.sceneCount;i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new Exception("Unsaved scene: "+SceneManager.GetSceneAt(i).path);
        var result=new List<object>();
        foreach(var path in new[]{"Assets/Scenes/01_Museum_Blockout.unity","Assets/Scenes/02_Village_Blockout.unity"})
        {
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
            var root=scene.GetRootGameObjects().First(g=>g.name.StartsWith(path.Contains("01_")?"01 MUSEUM":"02 VILLAGE"));
            var old=root.GetComponentInChildren<MuseumFlythrough>(true);
            Vector3 spawn=old.spawnPosition;
            foreach(var camera in root.GetComponentsInChildren<Camera>(true))
            {
                camera.enabled=false;
                if(camera.CompareTag("MainCamera"))camera.tag="Untagged";
            }
            old.gameObject.SetActive(false);
            Physics.SyncTransforms();
            float ground=0;
            if(Physics.Raycast(new Vector3(spawn.x,.6f,spawn.z),Vector3.down,out var hit,3f,~0,QueryTriggerInteraction.Ignore))
                ground=hit.point.y;
            var xr=root.GetComponentInChildren<XROrigin>(true);
            if(xr==null)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab");
                xr=((GameObject)PrefabUtility.InstantiatePrefab(prefab,scene)).GetComponent<XROrigin>();
                xr.transform.SetParent(old.transform.parent,true);
            }
            xr.name="XR Origin (XR Rig) | Quest 3";
            xr.transform.SetPositionAndRotation(new Vector3(spawn.x,ground+.03f,spawn.z),Quaternion.identity);
            xr.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Floor;
            xr.CameraYOffset=1.65f;
            xr.CameraFloorOffsetObject.transform.localPosition=Vector3.up*1.65f;
            xr.Camera.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            xr.Camera.enabled=true;
            xr.Camera.tag="MainCamera";
            xr.Camera.stereoTargetEye=StereoTargetEyeMask.Both;
            xr.Camera.nearClipPlane=.05f;
            xr.Camera.farClipPlane=path.Contains("01_")?80f:250f;
            var body=xr.GetComponent<CharacterController>();
            body.radius=.2f;
            body.height=1.65f;
            body.skinWidth=.02f;
            body.center=Vector3.up*(body.height/2+body.skinWidth);
            body.stepOffset=.3f;
            body.slopeLimit=45;
            var move=xr.GetComponentInChildren<DynamicMoveProvider>(true);
            move.moveSpeed=2f;
            move.enableFly=false;
            move.leftHandMovementDirection=DynamicMoveProvider.MovementDirection.HeadRelative;
            foreach(var manager in xr.GetComponentsInChildren<ControllerInputActionManager>(true))
            {
                manager.smoothMotionEnabled=manager.name.Contains("Left");
                manager.smoothTurnEnabled=false;
                EditorUtility.SetDirty(manager);
            }
            var interaction=root.GetComponentInChildren<XRInteractionManager>(true);
            if(interaction==null)
            {
                var go=new GameObject("XR Interaction Manager");
                go.transform.SetParent(xr.transform.parent,false);
                interaction=go.AddComponent<XRInteractionManager>();
            }
            var teleport=xr.GetComponentInChildren<TeleportationProvider>(true);
            var teleportRay=xr.GetComponentsInChildren<XRRayInteractor>(true).First(r=>r.name.Contains("Teleport"));
            int areas=0;
            foreach(var collider in root.GetComponentsInChildren<Collider>(true).Where(c=>c.enabled&&!c.isTrigger&&c.gameObject.activeInHierarchy&&Walkable(c.name,path.Contains("01_"))).ToArray())
            {
                var area=collider.GetComponent<TeleportationArea>();
                if(area==null)area=collider.gameObject.AddComponent<TeleportationArea>();
                area.colliders.Clear(); area.colliders.Add(collider);
                area.interactionManager=interaction;
                area.interactionLayers=teleportRay.interactionLayers;
                area.teleportationProvider=teleport;
                area.matchOrientation=MatchOrientation.WorldSpaceUp;
                area.filterSelectionByHitNormal=true;
                area.upNormalToleranceDegrees=35;
                EditorUtility.SetDirty(area);
                areas++;
            }
            var portal=root.GetComponentInChildren<PaintingScenePortal>(true);
            if(portal!=null)
            {
                portal.player=xr.Camera.transform;
                var box=portal.GetComponent<BoxCollider>();
                box.center=new Vector3(0,-.5f,-.8f);
                box.size=new Vector3(3.8f,3.4f,2.2f);
                EditorUtility.SetDirty(portal);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(xr);
            foreach(var component in xr.GetComponentsInChildren<Component>(true))
                if(component!=null)PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            if(root.GetComponentsInChildren<Component>(true).Any(c=>c==null))throw new Exception("Missing component in "+path);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            result.Add(new{scene=path,spawn=xr.transform.position.ToString(),tracking="Floor",cameras=root.GetComponentsInChildren<Camera>(true).Count(c=>c.isActiveAndEnabled),teleportAreas=areas});
        }
        var settings=OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        var disabled=new List<string>();
        foreach(var feature in settings.GetFeatures<OpenXRFeature>())
        {
            if(feature.enabled&&feature.GetType().Namespace=="UnityEngine.XR.OpenXR.Features.Android")
            { feature.enabled=false; EditorUtility.SetDirty(feature); disabled.Add(feature.name); }
        }
        settings.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
        EditorUtility.SetDirty(settings);
        var general=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        general.InitManagerOnStart=true;
        EditorUtility.SetDirty(general);
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan});
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        EditorUserBuildSettings.buildAppBundle=false;
        // Start at 01 when using the ordinary Build button as well as the Quest profile.
        var others=EditorBuildSettings.scenes.Where(s=>!s.path.Contains("01_Museum_Blockout")&&!s.path.Contains("02_Village_Blockout"));
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/01_Museum_Blockout.unity",true),new EditorBuildSettingsScene("Assets/Scenes/02_Village_Blockout.unity",true)}.Concat(others).ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/01_Museum_Blockout.unity",OpenSceneMode.Single);
        var issues=new List<OpenXRFeature.ValidationRule>();
        string validationNote=null;
        // Some vendor validation callbacks need Android to be the active target.
        if(EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android)
            UnityEditor.XR.OpenXR.OpenXRProjectValidation.GetCurrentValidationIssues(issues,BuildTargetGroup.Android);
        else validationNote="Run Android project validation after switching the active build target to Android.";
        var json=Newtonsoft.Json.JsonConvert.SerializeObject(new{scenes=result,disabledOtherPlatformFeatures=disabled,validationNote,validation=issues.Select(i=>new{i.message,i.error}).ToArray()},Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText("Design/Babel_Blockout/VR_Preview/quest-vr-setup.json",json);
        return json;
    }
    static bool Walkable(string name,bool museum)
    {
        if(museum)return name.Contains("floor",StringComparison.OrdinalIgnoreCase);
        return name.StartsWith("Village foundation")||name=="Central civic plaza"||name.StartsWith("Arrival street")||name=="Sanctuary approach"||name=="Residential lane"||name=="Interior floor"||name=="Courtyard paving"||name=="Royal gate floor"||name=="Plaza waterway crossing bridge"||name=="Terrace stair landing bridge"||name=="Processional step"||name.EndsWith("planted terrace slab");
    }
}
