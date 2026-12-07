using System;
using System.IO;
using System.Threading.Tasks;
using BabelBlockout;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

public static class VerifySimulatorWalking
{
    public static async Task<string> Main()
    {
        var sim = UnityEngine.Object.FindAnyObjectByType<XRInteractionSimulator>();
        var xr = UnityEngine.Object.FindAnyObjectByType<XROrigin>();
        if (!Application.isPlaying || sim == null || !sim.currentState.manipulatingFPS)
            throw new Exception("Run the 02 scene with the simulator in FPS mode.");
        var walking = xr.GetComponent<EditorSimulatorWalking>();
        var move = xr.GetComponentInChildren<ContinuousMoveProvider>();
        var body = xr.GetComponent<CharacterController>();
        var input = sim.translateZInput;
        var mode = input.inputSourceMode;
        float simulatorSpeed = sim.translateZSpeed;
        float walkingSpeed = move.moveSpeed;
        var originalEye = xr.Camera.transform.position;
        bool wasEnabled = walking.enabled;
        void PlaceEye(Vector3 position)
        {
            body.enabled = false;
            xr.MoveCameraToWorldLocation(position);
            body.enabled = true;
        }
        try
        {
            int firstFrame = Time.frameCount;
            input.inputSourceMode = XRInputValueReader.InputSourceMode.ManualValue;
            input.manualValue = 0;
            walking.enabled = false;
            sim.translateZSpeed = 1;
            PlaceEye(new Vector3(0, 1.67f, 1));
            Vector3 oldRig = xr.transform.position;
            input.manualValue = 1;
            await Task.Delay(1700);
            input.manualValue = 0;
            Vector3 oldEye = xr.Camera.transform.position;
            bool reproduced = oldEye.z > 6 && oldEye.y < 2 && Vector3.Distance(oldRig, xr.transform.position) < .1f;

            walking.enabled = true;
            await Task.Delay(150);
            move.moveSpeed = 3;
            PlaceEye(originalEye);
            input.manualValue = 1;
            await Task.Delay(1200);
            input.manualValue = 0;
            Vector3 streetEye = xr.Camera.transform.position;
            bool crossedArrivalCurb = streetEye.z > originalEye.z + 1 && streetEye.y > originalEye.y + .2f;
            PlaceEye(new Vector3(0, 1.67f, 1));
            Vector3 localHead = xr.Camera.transform.localPosition;
            input.manualValue = 1;
            float deadline = Time.realtimeSinceStartup + 20;
            float minimumClearance = float.MaxValue;
            while (Time.realtimeSinceStartup < deadline && xr.Camera.transform.position.z < 30.6f)
            {
                Vector3 eye = xr.Camera.transform.position;
                if (eye.z > 2 && eye.z < 15.4f)
                {
                    int step = Mathf.Clamp(Mathf.FloorToInt((eye.z - (1.7f - (13.9f / 47f + .01f) / 2)) / (13.9f / 47f)), 0, 47);
                    minimumClearance = Mathf.Min(minimumClearance, eye.y - (.02f + (step + 1) * 7.45f / 48));
                }
                await Task.Delay(15);
            }
            await Task.Delay(800);
            Vector3 wallEye = xr.Camera.transform.position;
            await Task.Delay(600);
            float wallDrift = Vector3.Distance(wallEye, xr.Camera.transform.position);
            input.manualValue = 0;
            float trackedDrift = Vector3.Distance(localHead, xr.Camera.transform.localPosition);
            bool passed = reproduced && crossedArrivalCurb && wallEye.z > 30.5f && wallEye.z < 30.95f && wallEye.y > 9
                && wallDrift < .03f && minimumClearance > 1.3f && trackedDrift < .03f;
            var report = new { passed, reproducedOriginalPenetration = reproduced,
                originalEyeInsideStairs = oldEye.ToString("F3"), crossedArrivalCurb, streetEye = streetEye.ToString("F3"),
                correctedEyeAtWall = wallEye.ToString("F3"),
                minimumEyeClearanceOverStairs = minimumClearance, wallDrift, trackedDrift,
                framesAdvanced = Time.frameCount - firstFrame, hardwareTested = false };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText("Temp/simulator-walking-verification.json", json);
            if (!passed) throw new Exception(json);
            return json;
        }
        finally
        {
            input.manualValue = 0;
            input.inputSourceMode = mode;
            sim.translateZSpeed = simulatorSpeed;
            move.moveSpeed = walkingSpeed;
            walking.enabled = wasEnabled;
            PlaceEye(originalEye);
        }
    }
}
