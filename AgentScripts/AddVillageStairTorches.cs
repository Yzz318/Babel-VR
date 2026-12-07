using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Adds only a separate, undoable group to the current village. Existing unsaved edits are backed up.
public static class AddVillageStairTorches
{
    const string ScenePath="Assets/Scenes/02_Village_Blockout.unity";
    const string Folder="Assets/BabelBlockout/Village/EntranceGuidance/";
    const string GroupName="13 Stair guiding torches | four paired beacons";
    static Material stone,gold,fire;
    static Mesh flameMesh;

    public static object Build()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||EditorApplication.isCompiling||scene.path!=ScenePath)
            throw new Exception("Requires idle village Edit Mode.");
        var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        if(all.Any(t=>t.name==GroupName))throw new Exception("Stair torches already exist.");
        var stair=all.Single(t=>t.name=="Broad central ceremonial stair");
        var rails=stair.GetComponentsInChildren<Collider>().Where(c=>c.name=="Stone stair parapet").ToArray();
        if(rails.Length!=2)throw new Exception("Expected the two central stair parapets.");
        AssetDatabase.ImportAsset(Folder+"StairTorchFlame.shader",ImportAssetOptions.ForceSynchronousImport);
        var shader=Shader.Find("Babel/Stair Torch Flame");
        if(shader==null||UnityEditor.ShaderUtil.ShaderHasError(shader))throw new Exception("Torch flame shader failed to compile.");
        stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Cream limestone.mat");
        gold=AssetDatabase.LoadAssetAtPath<Material>("Assets/BabelBlockout/Village/NightGardens/Materials/Ochre gold inlay.mat");
        if(stone==null||gold==null)throw new Exception("Existing palace materials missing.");
        // Establish all mounting points before modifying the scene.
        var mounts=new List<Vector3>();
        foreach(float z in new[]{2.2f,6.4f,10.6f,14.7f})
            foreach(int side in new[]{-1,1})
            {
                var rail=rails.Single(c=>Mathf.Sign(c.bounds.center.x)==side);
                float x=rail.transform.position.x;
                if(!rail.Raycast(new Ray(new Vector3(x,18,z),Vector3.down),out var hit,20))
                    throw new Exception("No parapet support at "+x+", "+z);
                mounts.Add(hit.point);
            }
        Directory.CreateDirectory("Design/Babel_Blockout/DoorGuidance");
        string backup="Design/Babel_Blockout/DoorGuidance/BeforeStairTorches_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss")+".unity";
        bool includedUnsavedChanges=scene.isDirty;
        if(!EditorSceneManager.SaveScene(scene,backup,true))throw new Exception("Could not preserve current scene.");
        Directory.CreateDirectory(Folder+"Materials");Directory.CreateDirectory(Folder+"Meshes");
        fire=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Materials/Stair torch fire.mat");
        if(fire==null){fire=new Material(shader){name="Stair torch fire"};AssetDatabase.CreateAsset(fire,Folder+"Materials/Stair torch fire.mat");}
        fire.SetColor("_Color",new Color(2.4f,.85f,.12f));EditorUtility.SetDirty(fire);
        flameMesh=MakeFlame();
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Add paired torches along stair");
        try
        {
            var group=new GameObject(GroupName);Undo.RegisterCreatedObjectUndo(group,"Stair guiding torches");
            group.transform.SetParent(stair.parent.parent,false);
            for(int i=0;i<mounts.Count;i++)Torch(group.transform,mounts[i],i/2+1,i%2==0?"Left":"Right");
            Undo.CollapseUndoOperations(undo);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save stair torches.");
            return new{scene=scene.path,backup,includedUnsavedChanges,torches=mounts.Count,pairs=4,walkwayWidthUnchanged=true,guideLines=0,saved=true};
        }
        catch{Undo.RevertAllDownToGroup(undo);throw;}
    }

    static void Shape(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);
        go.transform.localPosition=position;go.transform.localScale=scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
    }

    static void Torch(Transform parent,Vector3 mount,int pair,string side)
    {
        var go=new GameObject("Stair torch "+pair+" | "+side);go.transform.SetParent(parent,false);go.transform.position=mount;
        var t=go.transform;
        Shape(t,"Stone mounting foot",PrimitiveType.Cube,new Vector3(0,.07f,0),new Vector3(.58f,.14f,.58f),stone);
        Shape(t,"Carved torch pedestal",PrimitiveType.Cube,new Vector3(0,.6f,0),new Vector3(.30f,.98f,.30f),stone);
        Shape(t,"Lower gold band",PrimitiveType.Cube,new Vector3(0,.21f,0),new Vector3(.36f,.08f,.36f),gold);
        Shape(t,"Upper gold capital",PrimitiveType.Cube,new Vector3(0,1.07f,0),new Vector3(.46f,.13f,.46f),gold);
        Shape(t,"Gold brazier bowl",PrimitiveType.Cylinder,new Vector3(0,1.2f,0),new Vector3(.68f,.12f,.68f),gold);
        var flame=new GameObject("Swaying warm flame",typeof(MeshFilter),typeof(MeshRenderer));flame.transform.SetParent(t,false);
        flame.transform.localPosition=new Vector3(0,1.32f,0);flame.transform.localScale=new Vector3(.64f,.86f,.64f);
        flame.GetComponent<MeshFilter>().sharedMesh=flameMesh;
        var r=flame.GetComponent<MeshRenderer>();r.sharedMaterial=fire;r.shadowCastingMode=ShadowCastingMode.Off;
        var lightGo=new GameObject("Stair torch warm pool");lightGo.transform.SetParent(t,false);lightGo.transform.localPosition=new Vector3(0,1.62f,0);
        var light=lightGo.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.55f,.18f);
        light.intensity=22;light.range=5.6f;light.shadows=LightShadows.None;
    }

    static Mesh MakeFlame()
    {
        string asset=Folder+"Meshes/Stair torch tapered flame.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(asset);if(mesh!=null)return mesh;
        var vertices=new List<Vector3>();var indices=new List<int>();
        float[] heights={0,.16f,.42f,.7f,1};float[] radii={.16f,.34f,.28f,.13f,.005f};
        const int sides=7;
        for(int ring=0;ring<heights.Length;ring++)
            for(int i=0;i<sides;i++)
            {
                float a=i*Mathf.PI*2/sides+ring*.19f;
                vertices.Add(new Vector3(Mathf.Cos(a)*radii[ring]+heights[ring]*.075f,heights[ring],Mathf.Sin(a)*radii[ring]));
                if(ring<heights.Length-1){int n=ring*sides+i,next=ring*sides+(i+1)%sides;
                    indices.AddRange(new[]{n,next,n+sides,next,next+sides,n+sides});}
            }
        mesh=new Mesh{name="Tapered low poly torch flame"};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        mesh.bounds=new Bounds(new Vector3(.05f,.53f,0),new Vector3(1.05f,1.2f,1));
        AssetDatabase.CreateAsset(mesh,asset);return mesh;
    }

    public static object Verify()
    {
        var group=GameObject.Find(GroupName);if(group==null)throw new Exception("Stair torch group missing.");
        var torches=group.transform.Cast<Transform>().ToArray();
        if(torches.Length!=8||group.GetComponentsInChildren<Light>().Length!=8)throw new Exception("Expected four paired torches.");
        if(group.GetComponentsInChildren<Collider>().Length!=0)throw new Exception("Torches must not obstruct teleport rays or locomotion.");
        if(torches.Any(t=>Mathf.Abs(t.position.x)<4.1f))throw new Exception("Torch intrudes onto stair walkway.");
        var shader=Shader.Find("Babel/Stair Torch Flame");
        if(shader==null||ShaderUtil.ShaderHasError(shader))throw new Exception("Flame shader error.");
        return new{torches=torches.Length,paired=true,nonBlocking=true,shaderErrors=false,positions=torches.Select(t=>t.position.ToString("F2")).ToArray(),saved=!UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty};
    }
}
