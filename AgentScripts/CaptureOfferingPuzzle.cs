// Capture: renders the A3 offering puzzle in Assets/Scenes/05.unity to Design/Babel_Blockout/OfferingPuzzle/.
// Read-only: the solved state is staged in memory and the scene is reopened without saving.
// Run with: unity cmd script run --file AgentScripts/CaptureOfferingPuzzle.cs --entry CaptureOfferingPuzzle.Main
using System;
using System.IO;
using System.Linq;
using BabelBlockout.Narrative;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CaptureOfferingPuzzle
{
    const string ScenePath = "Assets/Scenes/05.unity";
    const string Dir = "Design/Babel_Blockout/OfferingPuzzle/";

    public static object Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
        if (EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Active scene has unsaved changes.");
        Directory.CreateDirectory(Dir);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var p = Object.FindFirstObjectByType<OfferingPuzzle>();
        var board = p.riddleText.transform.position;
        try
        {
            p.riddleText.text = string.Join("\n", p.riddles.Select((r, i) => i == 0 ? r.ToUpperInvariant() : new string(r.Select(c => char.IsLetter(c) ? '*' : c).ToArray())));
            p.riddleText.ForceMeshUpdate();
            Shot("Entry_View.png", new Vector3(1.15f, 1.65f, 3.65f), new Vector3(-1.2f, .9f, -2.2f), 70);
            Shot("Overview_Unsolved.png", new Vector3(3.6f, 3.1f, 4.6f), new Vector3(-1.4f, .8f, -1.2f), 60);
            Shot("Riddle_Board.png", board + new Vector3(2.4f, -.35f, 0), board, 50);

            foreach (var s in p.slots)
            {
                var a = s.socket.attachTransform;
                s.item.transform.SetPositionAndRotation(a.position, a.rotation);
                foreach (var r in s.glow) r.sharedMaterial = p.lit;
            }
            foreach (var b in p.beams) b.enabled = true;
            if (p.reward.cage) p.reward.cage.SetActive(false);
            p.riddleText.text = "THE OFFERINGS ARE ACCEPTED\n" + string.Join("\n", p.riddles.Select(r => r.ToUpperInvariant()));
            p.riddleText.ForceMeshUpdate();
            Shot("Overview_Solved.png", new Vector3(3.6f, 3.1f, 4.6f), new Vector3(-1.4f, .8f, -1.2f), 60);
        }
        finally { EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); }
        return new { dir = Dir, files = new[] { "Entry_View.png", "Overview_Unsolved.png", "Riddle_Board.png", "Overview_Solved.png" } };
    }

    static void Shot(string file, Vector3 from, Vector3 at, float fov)
    {
        var go = new GameObject("Offering capture camera");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            cam.fieldOfView = fov; cam.nearClipPlane = .05f;
            var rt = new RenderTexture(1600, 900, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            File.WriteAllBytes(Dir + file, tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
        }
        finally { Object.DestroyImmediate(go); }
    }
}
