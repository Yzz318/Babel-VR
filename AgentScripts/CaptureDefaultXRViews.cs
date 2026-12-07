using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;

// Explicit, temporary preview only. Original scenes are restored without saving.
public static class CaptureDefaultXRViews
{
    public static string Main()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            throw new Exception("Preview requires the idle Editor.");
        for (int i=0; i<SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
                throw new Exception("Preserve unsaved scene edits before previewing.");
        var setup=EditorSceneManager.GetSceneManagerSetup();
        var pipeline=QualitySettings.renderPipeline;
        string output=Path.GetFullPath("Design/Babel_Blockout/VR_Preview");
        Directory.CreateDirectory(output);
        var results=new List<object>();
        try
        {
            foreach (var scenePath in new[]{"Assets/Scenes/01_Museum_Blockout.unity", "Assets/Scenes/02_Village_Blockout.unity"})
            {
                var scene=EditorSceneManager.OpenScene(scenePath,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                var oldPlayer=roots.SelectMany(r=>r.GetComponentsInChildren<BabelBlockout.MuseumFlythrough>(true)).First();
                var spawn=oldPlayer.spawnPosition;
                foreach (var c in roots.SelectMany(r=>r.GetComponentsInChildren<Camera>(true))) c.enabled=false;
                oldPlayer.gameObject.SetActive(false);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab");
                var rig=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                rig.name="Temporary default XR preview";
                rig.transform.SetPositionAndRotation(new Vector3(spawn.x,0f,spawn.z),Quaternion.identity);
                var xr=rig.GetComponent<XROrigin>();
                var camera=xr.Camera;
                camera.stereoTargetEye=StereoTargetEyeMask.None;
                camera.aspect=1.6f;
                if (scenePath.Contains("01_"))
                {
                    Capture(camera,output,"01_Museum_DefaultXR_Entrance.png");
                    results.Add(Describe(camera,"01 entrance"));
                    rig.transform.position=new Vector3(0,0,2);
                    Capture(camera,output,"01_Museum_DefaultXR_Gallery.png");
                    results.Add(Describe(camera,"01 gallery"));
                }
                else
                {
                    Capture(camera,output,"02_Village_DefaultXR_Level.png");
                    results.Add(Describe(camera,"02 level"));
                    camera.transform.localRotation=Quaternion.Euler(-15,0,0);
                    Capture(camera,output,"02_Village_DefaultXR_LookUp15.png");
                    results.Add(Describe(camera,"02 look up 15 degrees"));
                }
                UnityEngine.Object.DestroyImmediate(rig);
            }
        }
        finally
        {
            EditorSceneManager.RestoreSceneManagerSetup(setup);
            QualitySettings.renderPipeline=pipeline;
        }
        var json=Newtonsoft.Json.JsonConvert.SerializeObject(new {output,views=results,restored=true},Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText(Path.Combine(output,"capture-settings.json"),json);
        return json;
    }
    static object Describe(Camera c,string view) => new {view,position=c.transform.position.ToString("F5"),euler=c.transform.eulerAngles.ToString("F2"),fov=c.fieldOfView,near=c.nearClipPlane};
    static void Capture(Camera c,string output,string name)
    {
        var rt=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32);
        var previous=c.targetTexture;
        var active=RenderTexture.active;
        var texture=new Texture2D(1440,900,TextureFormat.RGB24,false);
        try
        {
            c.targetTexture=rt;
            c.Render();
            c.Render();
            RenderTexture.active=rt;
            texture.ReadPixels(new Rect(0,0,1440,900),0,0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output,name),texture.EncodeToPNG());
        }
        finally
        {
            c.targetTexture=previous;
            RenderTexture.active=active;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
