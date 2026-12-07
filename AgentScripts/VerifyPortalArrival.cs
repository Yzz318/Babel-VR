using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BabelBlockout;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

// Hold forward through the real transition and for another half second after
// the fade. Then release and press again: zeroing input at the fade boundary
// would hide the unwanted continuation of the original movement command.
public static class VerifyPortalArrival
{
    public static async Task<string> Main(bool requireStable)
    {
        if (!Application.isPlaying || SceneManager.GetActiveScene().name != "01_Museum_Blockout")
            throw new Exception("Start Play mode in 01 first.");
        XROrigin destination = null;
        DynamicMoveProvider movement = null;
        Vector3 initialRoot = default, initialEye = default;
        Vector3 targetEye = default;
        float maxDrift = 0;
        float maxDriftAfterFade = 0;
        float previousTimeScale = Time.timeScale;
        int firstFrame = Time.frameCount;
        void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "02_Village_Blockout") return;
            destination = scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<XROrigin>()).Single();
            initialRoot = destination.transform.position;
            initialEye = destination.Camera.transform.position;
            targetEye = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PortalArrivalPoint>())
                .Single(p => string.IsNullOrEmpty(p.arrivalId)).transform.position;
            movement = destination.GetComponentInChildren<DynamicMoveProvider>(true);
            movement.leftHandMoveInput.inputSourceMode = XRInputValueReader.InputSourceMode.ManualValue;
            movement.leftHandMoveInput.manualValue = Vector2.up;
            movement.rightHandMoveInput.inputSourceMode = XRInputValueReader.InputSourceMode.Unused;
        }
        SceneManager.sceneLoaded += Loaded;
        try
        {
            Time.timeScale = 1;
            var portal = UnityEngine.Object.FindAnyObjectByType<PaintingScenePortal>();
            var origin = UnityEngine.Object.FindAnyObjectByType<XROrigin>();
            var body = origin.GetComponent<CharacterController>();
            bool wasEnabled = body != null && body.enabled;
            if (wasEnabled) body.enabled = false;
            origin.transform.position += portal.GetComponent<BoxCollider>().bounds.center - origin.Camera.transform.position;
            if (wasEnabled) body.enabled = true;
            float deadline = Time.realtimeSinceStartup + 20;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (destination != null)
                {
                    var fade = UnityEngine.Object.FindAnyObjectByType<PortalSceneTransition>();
                    if (fade == null || fade.Opacity <= .001f) break;
                    if (fade.Opacity < .99f)
                        maxDrift = Mathf.Max(maxDrift, Vector3.Distance(destination.Camera.transform.position, targetEye));
                }
                await Task.Delay(5);
            }
            if (destination == null)
                throw new Exception("Destination did not load.");
            var eyeAtFadeEnd = destination.Camera.transform.position;
            float heldUntil = Time.realtimeSinceStartup + .5f;
            while (Time.realtimeSinceStartup < heldUntil)
            {
                maxDriftAfterFade = Mathf.Max(maxDriftAfterFade,
                    Vector3.Distance(destination.Camera.transform.position, targetEye));
                await Task.Delay(5);
            }
            var eyeAfterHold = destination.Camera.transform.position;
            movement.leftHandMoveInput.manualValue = Vector2.zero;
            float releaseDeadline = Time.realtimeSinceStartup + 3;
            while ((PortalSceneTransition.IsActive || !movement.enabled) && Time.realtimeSinceStartup < releaseDeadline)
                await Task.Delay(5);
            if (PortalSceneTransition.IsActive || !movement.enabled)
                throw new Exception("Movement did not unlock after release.");
            var beforeNewPress = destination.Camera.transform.position;
            movement.leftHandMoveInput.manualValue = Vector2.up;
            await Task.Delay(150);
            movement.leftHandMoveInput.manualValue = Vector2.zero;
            float movementOnNewPress = Vector3.ProjectOnPlane(destination.Camera.transform.position - beforeNewPress, Vector3.up).magnitude;
            var report = new
            {
                passed = maxDrift < .03f && maxDriftAfterFade < .03f && movementOnNewPress > .1f,
                heldForwardInput = true,
                timeScale = Time.timeScale,
                maxDriftDuringFade = maxDrift,
                heldAfterFadeSeconds = .5f,
                maxDriftAfterFade,
                movementOnNewPress,
                initialRoot = initialRoot.ToString("F4"),
                initialEye = initialEye.ToString("F4"),
                targetEye = targetEye.ToString("F4"),
                eyeAtFadeEnd = eyeAtFadeEnd.ToString("F4"),
                eyeAfterHold = eyeAfterHold.ToString("F4"),
                movementRestored = movement.enabled,
                framesAdvanced = Time.frameCount - firstFrame,
                hardwareTested = false
            };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText("Temp/portal-arrival-held-input.json", json);
            if (requireStable && !report.passed) throw new Exception("Arrival hold/release check failed: " + json);
            if (!movement.enabled) throw new Exception("Movement was not restored.");
            return json;
        }
        finally
        {
            SceneManager.sceneLoaded -= Loaded;
            if (movement != null) movement.leftHandMoveInput.manualValue = Vector2.zero;
            Time.timeScale = previousTimeScale;
        }
    }
}
