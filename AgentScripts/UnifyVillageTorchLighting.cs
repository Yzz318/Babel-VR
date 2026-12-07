using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

// Current-village lighting pass. Leaves original objects/references available for Undo and backup recovery.
public static class UnifyVillageTorchLighting
{
    const string GroupName="18 Village torch lighting | upper terraces and wall torches";
    const string Folder="Assets/BabelBlockout/Village/EntranceGuidance/";
    static Transform root;
    static Material stone,gold,wood,fire;
    static Mesh flameMesh;
    static readonly List<Light> added=new List<Light>();
    static Transform[] All()=>UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
        .SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();

    public static object Build()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||EditorApplication.isCompiling||scene.path!="Assets/Scenes/02_Village_Blockout.unity")
            throw new Exception("Requires idle village Edit Mode.");
        var all=All();if(all.Any(t=>t.name==GroupName))throw new Exception("Torch unification already applied.");
        var village=scene.GetRootGameObjects().Single(g=>g.name.StartsWith("02 VILLAGE")).transform;
        fire=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Materials/Stair torch fire.mat");
        flameMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Meshes/Stair torch tapered flame.asset");
        stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Cream limestone.mat");
        gold=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Ochre gold inlay.mat");
        wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/Construction/Materials/Weathered palm scaffold timber.mat");
        if(fire==null||flameMesh==null||stone==null||gold==null||wood==null)throw new Exception("Existing torch assets missing.");
        if(ShaderUtil.ShaderHasError(fire.shader))throw new Exception("Torch flame shader has errors.");
        string backup="Design/Babel_Blockout/DoorGuidance/BeforeAllTorchLighting_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss")+".unity";
        if(!EditorSceneManager.SaveScene(scene,backup,true))throw new Exception("Backup failed.");
        var originalLights=all.Select(t=>t.GetComponent<Light>()).Where(l=>l!=null).ToArray();
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Unify village firelight and illuminate upper terraces");
        int convertedFlames=0,disabledHelpers=0;
        try
        {
            root=new GameObject(GroupName).transform;root.SetParent(village,false);Undo.RegisterCreatedObjectUndo(root.gameObject,"Village firelight");
            foreach(var t in all.Where(t=>t.name=="Warm fire"||t.name=="Flame blockout"||t.name=="Low warm brazier flame"))
            {
                var filter=t.GetComponent<MeshFilter>();var renderer=t.GetComponent<Renderer>();if(filter==null||renderer==null)continue;
                Undo.RecordObjects(new Object[]{t,filter,renderer},"Replace unlit legacy flame geometry");
                float oldHeight=renderer.bounds.size.y;
                Vector3 bottom=renderer.bounds.center-Vector3.up*oldHeight*.5f;
                filter.sharedMesh=flameMesh;renderer.sharedMaterial=fire;renderer.enabled=true;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                t.position=bottom;t.rotation=Quaternion.identity;
                float height=t.name=="Low warm brazier flame"?.6f:Mathf.Max(.82f,oldHeight*1.1f);
                t.localScale=new Vector3(.65f,height,.65f);
                convertedFlames++;
            }
            // Batched ember meshes use world-sized local coordinates, so use a non-deforming glow material.
            var embers=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Materials/Torch ember glow.mat");
            if(embers==null){embers=new Material(Shader.Find("Babel/Guiding Amber Glow")){name="Torch ember glow"};
                embers.SetColor("_Color",new Color(2.4f,.85f,.12f));embers.SetFloat("_Pulse",.04f);AssetDatabase.CreateAsset(embers,Folder+"Materials/Torch ember glow.mat");}
            foreach(var t in all.Where(t=>t.name=="Construction brazier embers"))
            {var r=t.GetComponent<Renderer>();Undo.RecordObject(r,"Light construction embers");r.sharedMaterial=embers;}
            foreach(var light in originalLights)
            {
                if(light.type==LightType.Directional)continue; // Natural moon illumination is not a fixture.
                string parent=light.transform.parent==null?"":light.transform.parent.name;
                bool isTorch=parent=="Palace beacon"||parent=="Warm brazier"||parent=="Upper masonry work brazier"||parent.StartsWith("Stair torch ");
                Undo.RecordObject(light,"Use only physical torch light sources");
                if(!isTorch){light.enabled=false;disabledHelpers++;continue;}
                light.type=LightType.Point;light.color=new Color(1,.57f,.22f);light.shadows=LightShadows.None;
                if(parent=="Palace beacon")
                {
                    light.intensity=light.transform.position.y>26?42:light.transform.position.y>15?28:20;
                    light.range=light.transform.position.y>26?12:10;
                }
                else if(parent=="Upper masonry work brazier"){light.intensity=38;light.range=11;}
                // Existing lower-stair torches keep their intensity and placement.
            }
            // Remove the visible strip lights and lantern blocks, keeping all original references.
            foreach(var t in all.Where(t=>t.name=="Thin amber frame light"||t.name=="Interior amber lantern"||t.name=="Interior lantern bracket"))
            {var r=t.GetComponent<Renderer>();if(r!=null){Undo.RecordObject(r,"Replace lamp fixture with torch");r.enabled=false;}}
            foreach(int side in new[]{-1,1})
            {
                WallTorch("Gate exterior wall torch",new Vector3(side*2.56f,10.5f,18.85f),0,36,9);
                WallTorch("Inner doorway wall torch",new Vector3(side*2.13f,10.4f,24.0f),0,26,8);
                WallTorch("Vestibule wall torch",new Vector3(side*2.22f,10.5f,27.4f),side*90,26,8);
                WallTorch("Podium facade wall torch",new Vector3(side*11,9.9f,15.55f),0,18,8);
            }
            // Actual scaffold deck support is measured instead of placing floating lights.
            var deck=all.Single(t=>t.name=="Connected second tier work decks ladders and access bridges"&&t.gameObject.activeInHierarchy).GetComponent<Collider>();
            foreach(float x in new[]{-13f,-5f,5f,13f})
            {
                if(!deck.Raycast(new Ray(new Vector3(x,23.2f,22.7f),Vector3.down),out var hit,4))throw new Exception("Scaffold mounting surface missing at "+x);
                StandingTorch("Upper scaffold torch",hit.point,25,8);
            }
            WallTorch("Crown brickwork torch",new Vector3(1.8f,28.8f,27.85f),0,38,11);
            Undo.CollapseUndoOperations(undo);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene save failed.");
            return new{backup,convertedFlames,disabledHelpers,addedTorches=added.Count,activeLocalLights=All().Select(t=>t.GetComponent<Light>()).Count(l=>l!=null&&l.isActiveAndEnabled&&l.type!=LightType.Directional),saved=true};
        }
        catch{Undo.RevertAllDownToGroup(undo);throw;}
    }

    static void Shape(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());var r=go.GetComponent<Renderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
    }
    static void FlameAndLight(Transform parent,Vector3 position,float intensity,float range)
    {
        var g=new GameObject("Visible torch flame",typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent,false);
        g.transform.localPosition=position;g.transform.localScale=new Vector3(.64f,.86f,.64f);
        g.GetComponent<MeshFilter>().sharedMesh=flameMesh;var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=fire;r.shadowCastingMode=ShadowCastingMode.Off;
        var light=new GameObject("Torch firelight").AddComponent<Light>();light.transform.SetParent(parent,false);light.transform.localPosition=position+Vector3.up*.3f;
        light.type=LightType.Point;light.color=new Color(1,.57f,.22f);light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;added.Add(light);
    }
    static void StandingTorch(string name,Vector3 position,float intensity,float range)
    {
        var t=new GameObject(name).transform;t.SetParent(root,false);t.position=position;
        Shape(t,"Torch mounting foot",PrimitiveType.Cube,new Vector3(0,.07f,0),new Vector3(.52f,.14f,.52f),stone);
        Shape(t,"Torch stone pedestal",PrimitiveType.Cube,new Vector3(0,.58f,0),new Vector3(.28f,.94f,.28f),stone);
        Shape(t,"Gold torch capital",PrimitiveType.Cube,new Vector3(0,1.03f,0),new Vector3(.44f,.12f,.44f),gold);
        Shape(t,"Gold torch bowl",PrimitiveType.Cylinder,new Vector3(0,1.16f,0),new Vector3(.65f,.1f,.65f),gold);
        FlameAndLight(t,new Vector3(0,1.26f,0),intensity,range);
    }
    static void WallTorch(string name,Vector3 flameBase,float yaw,float intensity,float range)
    {
        var t=new GameObject(name).transform;t.SetParent(root,false);t.position=flameBase;t.rotation=Quaternion.Euler(0,yaw,0);
        Shape(t,"Wall torch bracket",PrimitiveType.Cube,new Vector3(0,-.53f,.22f),new Vector3(.15f,.12f,.6f),gold);
        Shape(t,"Wall torch mounting plate",PrimitiveType.Cube,new Vector3(0,-.45f,.48f),new Vector3(.28f,.55f,.08f),gold);
        Shape(t,"Torch wood handle",PrimitiveType.Cylinder,new Vector3(0,-.42f,0),new Vector3(.13f,.4f,.13f),wood);
        Shape(t,"Torch gold collar",PrimitiveType.Cylinder,new Vector3(0,-.13f,0),new Vector3(.24f,.10f,.24f),gold);
        Shape(t,"Torch bowl",PrimitiveType.Cylinder,new Vector3(0,-.06f,0),new Vector3(.48f,.07f,.48f),gold);
        FlameAndLight(t,Vector3.zero,intensity,range);
    }

    public static object Verify()
    {
        var all=All();var group=all.Single(t=>t.name==GroupName);
        var lights=all.Select(t=>t.GetComponent<Light>()).Where(l=>l!=null&&l.isActiveAndEnabled).ToArray();
        var bad=lights.Where(l=>l.type!=LightType.Directional&&!l.transform.parent.name.ToLowerInvariant().Contains("torch")
            &&l.transform.parent.name!="Palace beacon"&&l.transform.parent.name!="Warm brazier"&&l.transform.parent.name!="Upper masonry work brazier").ToArray();
        if(bad.Length>0)throw new Exception("Artificial lights without torches: "+string.Join(",",bad.Select(l=>l.name)));
        var legacy=all.Select(t=>t.GetComponent<Renderer>()).Where(r=>r!=null&&r.enabled&&r.gameObject.activeInHierarchy&&r.sharedMaterial!=null&&r.sharedMaterial.name=="Brazier flame").ToArray();
        if(legacy.Length>0)throw new Exception("Non-emitting legacy flame material remains.");
        if(group.GetComponentsInChildren<Collider>().Length>0)throw new Exception("New torch decorations must not block walking or teleporting.");
        var shader=Shader.Find("Babel/Stair Torch Flame");if(ShaderUtil.ShaderHasError(shader))throw new Exception("Torch shader error.");
        var result=new{passed=true,physicalTorchLights=lights.Count(l=>l.type!=LightType.Directional),naturalMoon=lights.Count(l=>l.type==LightType.Directional),activeSpotlights=lights.Count(l=>l.type==LightType.Spot),upperTorchLights=lights.Count(l=>l.type!=LightType.Directional&&l.transform.position.y>17),legacyFlames=legacy.Length,newFixturesNonBlocking=true,saved=!UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty};
        File.WriteAllText("Design/Babel_Blockout/DoorGuidance/TorchLightingVerification.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
    }

    public static object CaptureUpper()
    {
        var source=Object.FindObjectsByType<Camera>().First(c=>c.isActiveAndEnabled);
        var g=new GameObject("Temporary upper torch review");var c=g.AddComponent<Camera>();c.CopyFrom(source);c.enabled=false;
        var data=c.GetUniversalAdditionalCameraData();data.allowXRRendering=false;data.renderPostProcessing=true;
        c.transform.position=new Vector3(0,13,-10);c.transform.LookAt(new Vector3(0,23.8f,27));c.fieldOfView=44;
        var rt=RenderTexture.GetTemporary(1454,850,24,RenderTextureFormat.ARGB32);var old=RenderTexture.active;var texture=new Texture2D(1454,850,TextureFormat.RGB24,false);
        try{c.aspect=1454f/850;c.targetTexture=rt;c.Render();c.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1454,850),0,0);texture.Apply();File.WriteAllBytes("Design/Babel_Blockout/DoorGuidance/UpperTorches.png",texture.EncodeToPNG());}
        finally{c.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(texture);Object.DestroyImmediate(g);}
        return "Design/Babel_Blockout/DoorGuidance/UpperTorches.png";
    }
}
