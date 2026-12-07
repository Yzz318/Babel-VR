using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using BabelBlockout;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

public static class FillTrialDoorArchCorners
{
    const string Folder = "Assets/BabelBlockout/Village/TrialPortals/";
    const string InfillName = "Arched facade infill | square opening filled";

    public static object Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Scenes/02_Village_Blockout.unity")
            throw new Exception("Requires saved village Edit Mode.");
        var sequence = Object.FindAnyObjectByType<TrialPortalSequence>();
        if (sequence == null || sequence.portals.Length != 6) throw new Exception("Six trial portals required.");
        var houses = sequence.portals.Select(p => p.transform.parent).ToArray();
        if (houses.Any(h => h.Find(InfillName) != null || h.Find("Entrance lintel") == null))
            throw new Exception("Infill already exists or original facade changed.");
        string backup = "Design/Babel_Blockout/TrialPortals/02_Village_BeforeArchInfill.unity";
        if (File.Exists(backup)) throw new Exception("Keep existing infill backup intact.");
        if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new Exception("Backup failed.");
        Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Fill square openings around trial arches");
        try
        {
            foreach (var house in houses)
            {
                var header = house.Find("Entrance lintel");
                float top = header.localPosition.y + header.localScale.y*.5f;
                float front = header.localPosition.z - header.localScale.z*.5f;
                float back = header.localPosition.z + header.localScale.z*.5f;
                float half = header.localScale.x*.5f;
                var vertices = new List<Vector3>(); var triangles = new List<int>();
                void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
                {
                    int n = vertices.Count; vertices.AddRange(new[]{a,b,c,d});
                    triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                }
                void Strip(float left, float right, float bottomLeft, float bottomRight)
                {
                    var a = new Vector3(left,bottomLeft,front); var b = new Vector3(right,bottomRight,front);
                    var c = new Vector3(right,top,front); var d = new Vector3(left,top,front);
                    var e = new Vector3(left,bottomLeft,back); var f = new Vector3(right,bottomRight,back);
                    var g = new Vector3(right,top,back); var h = new Vector3(left,top,back);
                    Quad(a,d,c,b); Quad(e,f,g,h); Quad(a,b,f,e);
                    Quad(d,h,g,c); Quad(a,e,h,d); Quad(b,c,g,f);
                }
                // The cut runs behind the existing lapis arch frame, overlapping its middle.
                const float radius = .80f, spring = 1.724f, rise = .88f;
                float Curve(float x) => spring + rise*Mathf.Sqrt(Mathf.Max(0,1-x*x/(radius*radius)));
                Strip(-half,-radius,.31f,.31f);
                for (int i = 0; i < 32; i++)
                {
                    float left = Mathf.Lerp(-radius,radius,i/32f);
                    float right = Mathf.Lerp(-radius,radius,(i+1)/32f);
                    Strip(left,right,Curve(left),Curve(right));
                }
                Strip(radius,half,.31f,.31f);
                var mesh = new Mesh { name = house.name.Substring(0,2) + " arched doorway masonry" };
                mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                string path = Folder + house.name.Substring(0,2) + "_ArchedFacade.asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) throw new Exception("Mesh already exists: " + path);
                AssetDatabase.CreateAsset(mesh,path);
                var infill = new GameObject(InfillName,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));
                Undo.RegisterCreatedObjectUndo(infill,"Arched wall infill");
                infill.transform.SetParent(house,false);
                infill.GetComponent<MeshFilter>().sharedMesh = mesh;
                infill.GetComponent<MeshRenderer>().sharedMaterial = header.GetComponent<Renderer>().sharedMaterial;
                infill.GetComponent<MeshCollider>().sharedMesh = mesh;
                Undo.RecordObject(header.gameObject,"Replace straight lintel with arch-shaped wall");
                header.gameObject.SetActive(false);
            }
            Undo.CollapseUndoOperations(undo); AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return new { saved = true, archedFacades = 6, originalWallMaterial = true, clearWidth = 1.6f, backup };
        }
        catch { Undo.RevertAllDownToGroup(undo); throw; }
    }
}
