using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BabelBlockout;
using BabelBlockout.Narrative;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Run in a fresh 02 Play Mode session. Only this test seeds progress.
public static class VerifyVillageMystery
{
    public static async Task<object> Main()
    {
        Require(Application.isPlaying && SceneManager.GetActiveScene().name == "02_Village_Blockout"
            && TrialProgress.FragmentCount == 0, "Start in a fresh 02 Play Mode session.");

        var lighting = Object.FindAnyObjectByType<VillageMysteryLighting>();
        var director = Object.FindAnyObjectByType<NarrativeDirector>();
        var tower = director.towerTarget.GetComponent<TrialDoorPortal>();
        var portals = director.trials.portals;
        var samples = new List<object>();
        var ids = new[]{TrialProgress.PoolFragment, TrialProgress.A1Fragment, TrialProgress.A2Fragment, TrialProgress.A3Fragment};
        int events = 0;
        void Count() => events++;
        TrialProgress.ProgressChanged += Count;
        try
        {
            Vector4 previous = Vector4.zero;
            float previousFog = float.PositiveInfinity;
            for (int stage = 0; stage <= 5; stage++)
            {
                if (stage > 0 && stage <= ids.Length) InvokeProgress("TryCollectFragment", ids[stage - 1]);
                if (stage == 5) InvokeProgress("RevealTruth");
                int count = Math.Min(stage, 4);
                bool truth = stage == 5;
                int activeDoor = stage >= 1 && stage <= 3 ? stage - 1 : -1;
                var expectedTrial = Vector4.zero;
                if (activeDoor >= 0) expectedTrial[activeDoor] = 1;

                await Until(() => !tower.IsOpening && portals.All(p => !p.IsOpening)
                    && tower.IsLit == truth && (activeDoor < 0 || portals[activeDoor].IsLit));
                await Task.Delay(1350);
                var gains = Shader.GetGlobalVector("_BabelMysteryGains");
                var trial = Shader.GetGlobalVector("_BabelMysteryTrial");
                float fog = RenderSettings.fogDensity;
                Require(gains.x > previous.x && gains.y > previous.y && gains.z > previous.z && fog < previousFog,
                    "Glyphs, tower, and stairs must brighten while fog thins at stage " + stage);
                if (stage > 0)
                    Require(gains.w < previous.w, "Collected pool must give way to the next objective.");
                Require((trial - expectedTrial).sqrMagnitude < .0001f, "Incorrect active trial accent at stage " + stage);
                Require(events == stage && TrialProgress.FragmentCount == count && TrialProgress.TruthRevealed == truth
                    && !TrialProgress.ExitKey && !TrialProgress.GameCompleted
                    && ids.Select(TrialProgress.HasFragment).SequenceEqual(ids.Select((_, i) => i < count)),
                    "Progress changed outside the test fixture at stage " + stage);
                for (int i = 0; i < portals.Length; i++)
                {
                    var p = portals[i];
                    bool passed = i < 3 && i < stage - 1;
                    bool opened = i == activeDoor;
                    bool sealedDoor = !passed && !opened;
                    Require(p.IsPassed == passed && p.IsLit == opened && p.activeEffects.activeSelf == opened
                        && p.sealVisual.activeSelf == sealedDoor && p.sealBlocker.enabled == sealedDoor,
                        "Incorrect trial seal, collision or FX at stage " + stage + " for " + p.name);
                    if (i >= 3)
                    {
                        var t = p.transform;
                        Require(Physics.RaycastAll(t.position - t.forward * .8f, t.forward, 1.6f,
                            ~0, QueryTriggerInteraction.Ignore).Any(hit => hit.collider == p.sealBlocker),
                            "B seal must physically block its entrance: " + p.name);
                    }
                }
                Require(tower.sealBlocker.enabled == !truth && tower.activeEffects.activeSelf == truth, "Incorrect tower gate.");
                samples.Add(new { fragments = count, truth, glyphs = gains.x, tower = gains.y,
                    stairPath = gains.z, pool = gains.w, fog, nextTrial = activeDoor + 1 });
                previous = gains;
                previousFog = fog;
            }

            lighting.enabled = false;
            Require(Shader.GetGlobalVector("_BabelMysteryGains") == Vector4.zero, "Village gains must be cleared when disabled.");
            lighting.enabled = true;
            Require(Shader.GetGlobalVector("_BabelMysteryGains") == previous && Mathf.Approximately(RenderSettings.fogDensity, previousFog),
                "Re-enabling must immediately read existing progress.");
            Require(events == 5 && TrialProgress.FragmentCount == 4 && TrialProgress.TruthRevealed,
                "Lighting lifecycle must preserve progress.");
            return new { passed = true, progressWritesFromLighting = 0, trialStates = true, towerState = true, samples };
        }
        finally
        {
            TrialProgress.ProgressChanged -= Count;
        }
    }

    static void InvokeProgress(string method, params object[] arguments)
    {
        var writer = typeof(TrialProgress).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic);
        Require(writer != null && (bool)writer.Invoke(null, arguments), "Could not seed fixture via " + method);
    }

    static async Task Until(Func<bool> ready)
    {
        float limit = Time.realtimeSinceStartup + 6;
        while (!ready())
        {
            Require(Time.realtimeSinceStartup < limit, "The trial or tower seal did not settle.");
            await Task.Delay(30);
        }
    }

    static void Require(bool condition, string error)
    {
        if (!condition) throw new InvalidOperationException(error);
    }
}
