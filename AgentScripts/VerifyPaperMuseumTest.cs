using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

public static class VerifyPaperMuseumTest
{
    public static object Main()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||scene.path!="Assets/Scenes/01_Museum_Paper_VR_Test.unity")throw new Exception("Open the test copy outside Play mode.");
        var root=GameObject.Find("PAPER VR | 360 degree material study");
        var crowns=root.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Closed faceted")).ToArray();
        int repaired=0;
        foreach(var f in crowns)
        {
            var mesh=f.sharedMesh;var vertices=mesh.vertices;var center=mesh.bounds.center;
            for(int s=0;s<mesh.subMeshCount;s++)
            {
                var triangles=mesh.GetTriangles(s);
                for(int i=0;i<triangles.Length;i+=3)
                {
                    var a=vertices[triangles[i]];var b=vertices[triangles[i+1]];var c=vertices[triangles[i+2]];
                    if(Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c)/3-center)<0)
                    {int t=triangles[i+1];triangles[i+1]=triangles[i+2];triangles[i+2]=t;repaired++;}
                }
                mesh.SetTriangles(triangles,s);
            }
            mesh.RecalculateNormals();EditorUtility.SetDirty(mesh);
            var collider=f.GetComponent<MeshCollider>();
            if(collider==null)collider=f.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh=mesh;collider.convex=true;
        }
        int meshes=0,openEdges=0,trianglesTotal=0;
        foreach(var filter in root.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Closed faceted")||f.name.StartsWith("360 closed")))
        {
            var mesh=filter.sharedMesh;var vs=mesh.vertices;var ts=mesh.triangles;var edges=new Dictionary<string,int>();
            for(int i=0;i<ts.Length;i+=3)for(int e=0;e<3;e++)
            {
                string a=Key(vs[ts[i+e]]),b=Key(vs[ts[i+(e+1)%3]]);
                string key=String.CompareOrdinal(a,b)<0?a+"|"+b:b+"|"+a;
                edges.TryGetValue(key,out int count);edges[key]=count+1;
            }
            int bad=edges.Values.Count(count=>count!=2);openEdges+=bad;trianglesTotal+=ts.Length/3;meshes++;
            if(bad!=0)throw new Exception("Open or non-manifold foliage mesh: "+filter.name+" edges="+bad);
        }
        CameraAt("Paper VR Preview - gallery",new Vector3(0,3.5f,.5f),new Vector3(0,1.0f,4.1f),83);
        CameraAt("Paper VR Preview - tree front",new Vector3(-1.1f,1.65f,.65f),new Vector3(-3.45f,1.5f,3.25f),72);
        CameraAt("Paper VR Preview - tree back",new Vector3(-4.8f,1.65f,6.4f),new Vector3(-3.45f,1.5f,3.25f),72);
        CameraAt("Paper VR Preview - tree side",new Vector3(-.15f,1.65f,3.65f),new Vector3(-3.45f,1.5f,3.25f),72);
        Physics.SyncTransforms();int clearPositions=0;var blocked=new List<string>();
        foreach(var tree in root.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("360 solid folded tree")))
        for(int i=0;i<8;i++)
        {
            float angle=i*Mathf.PI/4;var p=tree.position+new Vector3(Mathf.Cos(angle)*1.6f,0,Mathf.Sin(angle)*1.6f);
            var hits=Physics.OverlapCapsule(p+Vector3.up*.4f,p+Vector3.up*1.4f,.2f,~0,QueryTriggerInteraction.Ignore)
                .Where(c=>c.GetComponentInParent<XROrigin>()==null).ToArray();
            if(hits.Length==0)clearPositions++;else blocked.Add(tree.name+" "+i+": "+String.Join(",",hits.Select(c=>c.name)));
        }
        var xr=UnityEngine.Object.FindAnyObjectByType<XROrigin>();
        if(xr==null||xr.Camera.stereoTargetEye!=StereoTargetEyeMask.Both)throw new Exception("Original stereo XR rig missing.");
        if(blocked.Count!=0)throw new Exception("Blocked walking positions: "+String.Join(";",blocked));
        string sourceHash;using(var sha=System.Security.Cryptography.SHA256.Create())sourceHash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes("Assets/Scenes/01_Museum_Blockout.unity"))).Replace("-","").ToLowerInvariant();
        if(sourceHash!="40b4bc28e685be07abc6783ced099065e7f2620789de91a58946c23bd8f1b423")throw new Exception("Original scene hash changed.");
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        var result=new{scene=scene.path,sourceUnchanged=true,sealedFoliageMeshes=meshes,nonManifoldEdges=openEdges,foliageTriangles=trianglesTotal,repairedCapTriangles=repaired,clearOrbitPositions=clearPositions,xrRig=xr.name,stereo=xr.Camera.stereoTargetEye.ToString(),teleportAreas=UnityEngine.Object.FindObjectsByType<TeleportationArea>().Length};
        Directory.CreateDirectory("Design/PaperStage");File.WriteAllText("Design/PaperStage/MuseumVR_Verification.json",JsonUtility.ToJson(new Report{sourceUnchanged=true,closedMeshes=meshes,openEdges=openEdges,triangles=trianglesTotal,clearOrbitPositions=clearPositions},true));
        return result;
    }
    [Serializable]public class Report{public bool sourceUnchanged;public int closedMeshes,openEdges,triangles,clearOrbitPositions;}
    static string Key(Vector3 v)=>Mathf.RoundToInt(v.x*100000)+","+Mathf.RoundToInt(v.y*100000)+","+Mathf.RoundToInt(v.z*100000);
    static void CameraAt(string name,Vector3 p,Vector3 target,float fov){var camera=GameObject.Find(name).GetComponent<Camera>();camera.transform.position=p;camera.transform.LookAt(target);camera.fieldOfView=fov;}
}
