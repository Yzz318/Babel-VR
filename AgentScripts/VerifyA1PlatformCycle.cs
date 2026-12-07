using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BabelBlockout;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

// Isolated support test. Fixture placement is not used as course-completion evidence.
public static class VerifyA1PlatformCycle
{
    public static async Task<object> Main()
    {
        if (!Application.isPlaying || SceneManager.GetActiveScene().name != "03_LavaPillar_Blockout")
            throw new Exception("Start A1 in Play Mode.");
        var flight = UnityEngine.Object.FindAnyObjectByType<LavaTrialFlight>();
        var rig = flight.GetComponent<XROrigin>();
        var body = flight.GetComponent<CharacterController>();
        var results = new System.Collections.Generic.List<object>();
        foreach (string id in new[] { "P03", "P05", "P07" })
        {
            var platform = UnityEngine.Object.FindObjectsByType<LavaMovingPlatform>().Single(p => p.name.StartsWith(id));
            var cap = platform.GetComponentsInChildren<BoxCollider>().Single(c => c.name.StartsWith("Landing cap |"));
            body.enabled = false;
            rig.MoveCameraToWorldLocation(new Vector3(cap.bounds.center.x, cap.bounds.max.y + 1.65f, cap.bounds.center.z));
            body.enabled = true;
            Physics.SyncTransforms();
            await Task.Delay(400);
            if (!flight.IsGrounded || flight.StandingPlatform != platform) throw new Exception("Fixture not grounded on " + id);
            var initialLocal = platform.transform.InverseTransformPoint(body.bounds.center);
            float drift = 0;
            float end = Time.realtimeSinceStartup + 8;
            int frames = Time.frameCount;
            int resetCount = flight.ResetCount;
            while (Time.realtimeSinceStartup < end)
            {
                if (!flight.IsGrounded || flight.StandingPlatform != platform || flight.ResetCount != resetCount)
                    throw new Exception("Lost support during full cycle on " + id);
                drift = Mathf.Max(drift, Vector3.Distance(initialLocal, platform.transform.InverseTransformPoint(body.bounds.center)));
                await Task.Delay(15);
            }
            if (drift > .15f) throw new Exception("Accumulated platform drift on " + id + ": " + drift);
            results.Add(new { platform = id, seconds = 8, maxRelativeDrift = drift, framesAdvanced = Time.frameCount - frames });
        }
        var report = new { passed = true, isolatedFixturePlacement = true, results, questHardwareTested = false };
        File.WriteAllText("Design/Babel_Blockout/LavaTrial/A1_PlatformCycleVerification.json",
            Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented));
        return report;
    }
}
