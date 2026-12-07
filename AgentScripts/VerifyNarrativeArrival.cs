using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BabelBlockout;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

// Exercise the simulator's real HMD path, not a replacement locomotion input.
// Accumulate a ten-metre tracked offset before entering the painting, hold WASD
// through arrival, release it, then verify a fresh press works normally.
public static class VerifyNarrativeArrival
{
    public static async Task<string> Main()
    {
        if (!Application.isPlaying || SceneManager.GetActiveScene().name != "01_Museum_Blockout")
            throw new Exception("Start Play mode in 01 first.");
        var simulator = UnityEngine.Object.FindAnyObjectByType<XRInteractionSimulator>();
        var source = UnityEngine.Object.FindAnyObjectByType<XROrigin>();
        var portal = UnityEngine.Object.FindAnyObjectByType<PaintingScenePortal>();
        if (simulator == null) throw new Exception("XR Interaction Simulator is required.");
        var previousMode = simulator.translateZInput.inputSourceMode;
        float previousSpeed = simulator.translateZSpeed;
        float previousTimeScale = Time.timeScale;
        bool portalEnabled = portal.enabled;
        XROrigin destination = null;
        Vector3 target = default;
        int startFrame = Time.frameCount;
        void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "02_Village_Blockout") return;
            destination = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<XROrigin>()).Single();
            target = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .Single(t => t.name == "Teleportation point").position;
        }
        SceneManager.sceneLoaded += Loaded;
        try
        {
            Time.timeScale = 1;
            portal.enabled = false;
            simulator.translateZInput.inputSourceMode = XRInputValueReader.InputSourceMode.ManualValue;
            simulator.translateZInput.manualValue = 1;
            simulator.translateZSpeed = 20;
            float deadline = Time.realtimeSinceStartup + 5;
            while (source.Camera.transform.localPosition.z < 10.4f && Time.realtimeSinceStartup < deadline)
                await Task.Delay(5);
            simulator.translateZInput.manualValue = 0;
            simulator.translateZSpeed = previousSpeed;
            await Task.Delay(100);
            float trackedOffsetBeforeTravel = source.Camera.transform.localPosition.z;
            if (trackedOffsetBeforeTravel < 10)
                throw new Exception("Simulator did not create a real tracked HMD offset: " + trackedOffsetBeforeTravel);
            var body = source.GetComponent<CharacterController>();
            bool wasEnabled = body != null && body.enabled;
            if (wasEnabled) body.enabled = false;
            source.transform.position += portal.GetComponent<BoxCollider>().bounds.center - source.Camera.transform.position;
            if (wasEnabled) body.enabled = true;
            simulator.translateZInput.manualValue = 1;
            portal.enabled = portalEnabled;

            float maxVisibleError = 0;
            deadline = Time.realtimeSinceStartup + 20;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (destination != null)
                {
                    var fade = UnityEngine.Object.FindAnyObjectByType<PortalSceneTransition>();
                    if (fade == null || fade.Opacity < .99f)
                        maxVisibleError = Mathf.Max(maxVisibleError, Vector3.Distance(destination.Camera.transform.position, target));
                    if (fade == null || fade.Opacity <= .001f) break;
                }
                await Task.Delay(5);
            }
            if (destination == null) throw new Exception("Destination did not load.");
            var eyeAtFadeEnd = destination.Camera.transform.position;
            deadline = Time.realtimeSinceStartup + .5f;
            while (Time.realtimeSinceStartup < deadline)
            {
                maxVisibleError = Mathf.Max(maxVisibleError, Vector3.Distance(destination.Camera.transform.position, target));
                await Task.Delay(5);
            }
            var eyeWhileHeld = destination.Camera.transform.position;
            simulator.translateZInput.manualValue = 0;
            deadline = Time.realtimeSinceStartup + 3;
            while (PortalSceneTransition.IsActive && Time.realtimeSinceStartup < deadline) await Task.Delay(5);
            if (PortalSceneTransition.IsActive) throw new Exception("Simulator input did not unlock after release.");
            await Task.Delay(1000);
            float idleError = Vector3.Distance(destination.Camera.transform.position, target);
            var eyeBeforePress = destination.Camera.transform.position;
            simulator.translateZInput.manualValue = 1;
            await Task.Delay(150);
            simulator.translateZInput.manualValue = 0;
            float movementOnNewPress = Vector3.ProjectOnPlane(destination.Camera.transform.position - eyeBeforePress, Vector3.up).magnitude;
            var report = new
            {
                passed = maxVisibleError < .03f && idleError < .03f && movementOnNewPress > .1f,
                realSimulatorHmdInput = true,
                trackedOffsetBeforeTravel,
                targetEye = target.ToString("F4"),
                eyeAtFadeEnd = eyeAtFadeEnd.ToString("F4"),
                eyeWhileHeld = eyeWhileHeld.ToString("F4"),
                trackedOffsetAfterTravel = destination.Camera.transform.localPosition.ToString("F4"),
                maxVisibleError,
                idleErrorAfterOneSecond = idleError,
                movementOnNewPress,
                simulatorMovementRestored = destination.GetComponent<EditorSimulatorWalking>() != null
                    ? destination.GetComponent<EditorSimulatorWalking>().GetTranslationMultiplier(simulator) > 0
                    : simulator.bodyTranslateMultiplier > 0,
                framesAdvanced = Time.frameCount - startFrame,
                hardwareTested = false
            };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText("Design/Babel_Blockout/NarrativeOnboarding/M7_TrackedArrival.json", json);
            if (!report.passed) throw new Exception("Tracked arrival check failed: " + json);
            return json;
        }
        finally
        {
            SceneManager.sceneLoaded -= Loaded;
            if (simulator != null)
            {
                simulator.translateZInput.manualValue = 0;
                simulator.translateZSpeed = previousSpeed;
                simulator.translateZInput.inputSourceMode = previousMode;
            }
            if (portal != null) portal.enabled = portalEnabled;
            Time.timeScale = previousTimeScale;
        }
    }
}
