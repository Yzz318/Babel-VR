// Verify: A3 offering puzzle in Assets/Scenes/05.unity. Does not save scenes.
// Play Mode is spread over several calls (frames must pass between them):
//   unity cmd script run --file AgentScripts/VerifyOfferingPuzzle.cs --entry VerifyOfferingPuzzle.Begin   (Edit Mode: opens 05, enters Play)
//   ... --entry VerifyOfferingPuzzle.Wrong      (fixture Pool/A1/A2, initial seal, wrong placement, drop an item)
//   ... --entry VerifyOfferingPuzzle.Solve      (wrong item returned, fallen item returned, four correct offerings)
//   ... --entry VerifyOfferingPuzzle.Collect    (fragment unsealed, walk the XR body to the pickup)
//   ... --entry VerifyOfferingPuzzle.Finish     (fragment collected, return gate open; writes report, exits Play)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BabelBlockout;
using BabelBlockout.Narrative;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

public static class VerifyOfferingPuzzle
{
    const string ScenePath = "Assets/Scenes/05.unity";
    const string Report = "Design/Babel_Blockout/OfferingPuzzle/Verification.json";
    const string Key = "VerifyOfferingPuzzle.checks";

    static List<string> Checks => SessionState.GetString(Key, "").Split('\n').Where(s => s.Length > 0).ToList();
    static void Record(string name, bool pass, string detail = "")
    {
        var list = Checks; list.Add((pass ? "PASS " : "FAIL ") + name + (detail.Length > 0 ? " | " + detail : ""));
        SessionState.SetString(Key, string.Join("\n", list));
    }
    static object Summary(string step) => new { step, checks = Checks, failed = Checks.Count(c => c.StartsWith("FAIL")) };

    static OfferingPuzzle Puzzle => Object.FindFirstObjectByType<OfferingPuzzle>();
    static XRInteractionManager Manager => Puzzle.slots[0].socket.interactionManager;

    public static object Begin()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Start from Edit Mode.");
        SessionState.SetString(Key, "");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var p = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<OfferingPuzzle>(true)).SingleOrDefault();
        Record("edit: puzzle installed", p != null && p.slots.Length == 4 && p.riddles.Length == 4);
        Record("edit: reward wired", p != null && p.reward != null && p.reward.offering == p && !p.reward.symbolReadyOnApproach);
        EditorApplication.isPlaying = true;
        return Summary("Begin");
    }

    public static object Wrong()
    {
        var collect = typeof(TrialProgress).GetMethod("TryCollectFragment", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (var id in new[] { TrialProgress.PoolFragment, TrialProgress.A1Fragment, TrialProgress.A2Fragment })
            collect.Invoke(null, new object[] { id });
        var p = Puzzle;
        Record("play: fixture Pool/A1/A2 (test setup, not played)", TrialProgress.HasA2Fragment && !TrialProgress.HasA3Fragment);
        Record("initial: fragment sealed", !p.reward.Ready && p.reward.cage.activeInHierarchy);
        var lines = p.RenderRiddles().Split('\n');
        Record("initial: line 1 readable", lines[0] == p.riddles[0].ToUpperInvariant(), lines[0]);
        Record("initial: later lines masked", lines.Skip(1).All(l => l.Contains("*")), string.Join(" / ", lines.Skip(1)));

        // Bread into the water stand (slot 0): wrong.
        var water = p.slots[0].socket; var bread = p.slots[1].item;
        SessionState.SetString("VerifyOfferingPuzzle.breadHome", JsonUtility.ToJson(bread.transform.position));
        bread.transform.position = water.attachTransform.position;
        Manager.SelectEnter(water, (IXRSelectInteractable)bread);
        // Drop the tablet to the floor; it should return to the table after ~3 s.
        var tablet = p.slots[2].item;
        SessionState.SetString("VerifyOfferingPuzzle.tabletHome", JsonUtility.ToJson(tablet.transform.position));
        tablet.transform.position = new Vector3(-2.6f, .3f, -.5f);
        tablet.GetComponent<Rigidbody>().position = tablet.transform.position;
        return Summary("Wrong");
    }

    public static object Solve()
    {
        var p = Puzzle;
        var breadHome = JsonUtility.FromJson<Vector3>(SessionState.GetString("VerifyOfferingPuzzle.breadHome", ""));
        var tabletHome = JsonUtility.FromJson<Vector3>(SessionState.GetString("VerifyOfferingPuzzle.tabletHome", ""));
        var bread = p.slots[1].item; var tablet = p.slots[2].item;
        Record("wrong: counted, no progress", p.Mistakes == 1 && p.Solved == 0, "mistakes=" + p.Mistakes);
        Record("wrong: item released and sent home", !bread.isSelected && Vector3.Distance(bread.transform.position, breadHome) < .25f,
            bread.transform.position.ToString("F2"));
        Record("fallen: item back on table", Vector3.Distance(tablet.transform.position, tabletHome) < .25f, tablet.transform.position.ToString("F2"));

        var progress = new List<string>();
        for (int i = 0; i < p.slots.Length; i++)
        {
            var s = p.slots[i];
            s.item.transform.position = s.socket.attachTransform.position;
            Manager.SelectEnter(s.socket, (IXRSelectInteractable)s.item);
            var lines = p.RenderRiddles().Split('\n');
            bool readable = Enumerable.Range(0, Math.Min(i + 2, 4)).All(k => lines[k] == p.riddles[k].ToUpperInvariant());
            progress.Add($"{s.label}: solved={p.Solved} readable={readable}");
            Record("correct " + (i + 1) + ": " + s.label, p.IsSlotSolved(i) && p.Solved == i + 1 && readable && !s.item.enabled);
        }
        Record("complete: fragment unsealed", p.IsComplete && p.reward.Ready && !p.reward.cage.activeInHierarchy);
        Record("complete: beams on", p.beams.All(b => b.enabled));
        return Summary("Solve");
    }

    public static object Collect()
    {
        var p = Puzzle;
        var body = p.reward.viewer.GetComponentInParent<CharacterController>();
        var origin = body.transform;
        var target = new Vector3(1.15f, 0f, -6.27f);
        // Move the XR body (not the camera) so the camera sits over the approach floor.
        var camOffset = Vector3.ProjectOnPlane(p.reward.viewer.position - origin.position, Vector3.up);
        body.enabled = false;
        origin.position = new Vector3(target.x - camOffset.x, origin.position.y, target.z - camOffset.z);
        body.enabled = true;
        Physics.SyncTransforms();
        Record("collect: viewer within reach", p.reward.IsSafelyWithinReach(), p.reward.viewer.position.ToString("F2"));
        return Summary("Collect");
    }

    public static object Finish()
    {
        var p = Puzzle;
        Record("collect: A3 fragment collected", TrialProgress.HasA3Fragment);
        Record("return: gate open", NarrativeAccess.Allows(NarrativeGate.A3Return));
        var result = Summary("Finish");
        Directory.CreateDirectory(Path.GetDirectoryName(Report));
        File.WriteAllText(Report, JsonUtility.ToJson(new ReportData
        {
            date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            scene = ScenePath,
            note = "Editor Play Mode. Placements via XRInteractionManager.SelectEnter (simulated socket selection); Pool/A1/A2 set by test fixture. Not tested on Quest.",
            checks = Checks.ToArray(),
            passed = Checks.All(c => c.StartsWith("PASS")),
        }, true));
        EditorApplication.isPlaying = false;
        return result;
    }

    [Serializable] class ReportData { public string date, scene, note; public string[] checks; public bool passed; }
}
