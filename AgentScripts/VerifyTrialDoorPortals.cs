using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BabelBlockout;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class VerifyTrialDoorPortals
{
    const string Output = "Design/Babel_Blockout/TrialPortals/";

    public static object Capture()
    {
        var sequence = Object.FindAnyObjectByType<TrialPortalSequence>();
        if (sequence == null) throw new Exception("Trial portal sequence missing.");
        var go = new GameObject("Temporary portal review camera");
        var camera = go.AddComponent<Camera>(); camera.enabled = false;
        camera.CopyFrom(Camera.main); camera.enabled = false;
        camera.stereoTargetEye = StereoTargetEyeMask.None;
        camera.fieldOfView = 55;
        var data = camera.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        try
        {
            SaveView(camera, sequence.portals[0].transform, Output + "A1_Active.png");
            SaveView(camera, sequence.portals[1].transform, Output + "A2_Dormant.png");
        }
        finally { Object.DestroyImmediate(go); }
        return new { active = Output + "A1_Active.png", dormant = Output + "A2_Dormant.png" };
    }

    static void CaptureState(Transform portal, string filename)
    {
        var go = new GameObject("Temporary seal animation review camera");
        var camera = go.AddComponent<Camera>(); camera.CopyFrom(Camera.main); camera.enabled = false;
        camera.stereoTargetEye = StereoTargetEyeMask.None; camera.fieldOfView = 55;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camera.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        try { SaveView(camera, portal, Output + filename); }
        finally { Object.DestroyImmediate(go); }
    }

    static void SaveView(Camera camera, Transform portal, string path)
    {
        camera.transform.position = portal.TransformPoint(new Vector3(-.65f,.65f,-4));
        camera.transform.LookAt(portal.position + Vector3.up*.25f);
        var rt = RenderTexture.GetTemporary(1024, 768, 24, RenderTextureFormat.ARGB32);
        var oldActive = RenderTexture.active;
        var texture = new Texture2D(1024, 768, TextureFormat.RGB24, false);
        try
        {
            camera.aspect = 4f/3; camera.targetTexture = rt;
            camera.Render(); camera.Render(); RenderTexture.active = rt;
            texture.ReadPixels(new Rect(0,0,1024,768),0,0); texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null; RenderTexture.active = oldActive;
            RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(texture);
        }
    }

    public static async Task<object> Play()
    {
        if (!Application.isPlaying) throw new Exception("Requires Play Mode.");
        var sequence = Object.FindAnyObjectByType<TrialPortalSequence>();
        var xr = Object.FindAnyObjectByType<XROrigin>();
        if (sequence == null || xr == null || xr.Camera == null) throw new Exception("XR or sequence missing.");
        int startFrame = Time.frameCount;
        float initialTimeScale = Time.timeScale;
        var initialPosition = xr.Camera.transform.position;
        var initialRotation = xr.transform.rotation;
        sequence.viewer = xr.Camera.transform;
        int finishedEvents = 0;
        sequence.onAllPassed.AddListener(() => finishedEvents++);
        var controller = xr.GetComponent<CharacterController>();
        bool wasEnabled = controller != null && controller.enabled;
        Action<Vector3> place = position =>
        {
            if (controller != null) controller.enabled = false;
            xr.MoveCameraToWorldLocation(position);
            if (controller != null) controller.enabled = wasEnabled;
        };
        Action<int> assertState = count =>
        {
            if (sequence.PassedCount != count) throw new Exception("Unexpected passed count: " + sequence.PassedCount);
            for (int j = 0; j < 6; j++)
            {
                if (sequence.portals[j].IsLit != (j == count) || sequence.portals[j].IsPassed != (j < count) ||
                    sequence.portals[j].activeEffects.activeSelf != (j == count))
                    throw new Exception("Incorrect portal visual state: " + j);
                bool sealedDoor = j > count;
                if (sequence.portals[j].IsOpening || sequence.portals[j].sealVisual.activeSelf != sealedDoor ||
                    sequence.portals[j].sealBlocker.enabled != sealedDoor)
                    throw new Exception("Incorrect seal/collision state: " + j);
            }
        };
        try
        {
            if (controller == null || !controller.enabled) throw new Exception("Requires the real XR CharacterController.");
            assertState(0);
            // Move the real body into a locked entrance; it must stop outside the seal.
            var locked = sequence.portals[1];
            place(locked.transform.TransformPoint(new Vector3(0,.55f,-.9f))); await Task.Delay(150);
            for (int step = 0; step < 22; step++)
            { controller.Move(locked.transform.forward*.07f); await Task.Delay(20); }
            float blockedZ = locked.transform.InverseTransformPoint(xr.Camera.transform.position).z;
            if (blockedZ > -.03f) throw new Exception("XR body walked through the sealed door: " + blockedZ);
            if (!Physics.RaycastAll(locked.transform.TransformPoint(new Vector3(0,.15f,-.8f)),
                locked.transform.forward, 1.5f, ~0, QueryTriggerInteraction.Ignore).Any(hit => hit.collider == locked.sealBlocker))
                throw new Exception("Locked door does not block the doorway ray.");
            assertState(0);
            var last = sequence.portals[5].transform;
            place(last.TransformPoint(new Vector3(0,.15f,-.6f))); await Task.Delay(200);
            place(last.TransformPoint(new Vector3(0,.15f,.5f))); await Task.Delay(200);
            assertState(0); // Dormant door cannot advance the chain.
            if (sequence.CompletePortal(5) || sequence.CompletePortal(-1)) throw new Exception("Out-of-order completion accepted.");
            for (int i = 0; i < 6; i++)
            {
                var p = sequence.portals[i].transform;
                // Starting inside and leaving the room must not count as entering it.
                place(p.TransformPoint(new Vector3(0,.55f,.5f))); await Task.Delay(200);
                assertState(i);
                place(p.TransformPoint(new Vector3(0,.55f,-.6f))); await Task.Delay(200);
                assertState(i);
                // Actual body movement also checks the open door has released collision.
                for (int step = 0; step < 18; step++)
                { controller.Move(p.forward*.07f); await Task.Delay(20); }
                if (sequence.PassedCount != i+1) throw new Exception("Open doorway blocked the XR body: " + i);
                if (i < 5)
                {
                    var next = sequence.portals[i+1];
                    if (!next.IsOpening || !next.sealVisual.activeSelf || !next.sealBlocker.enabled)
                        throw new Exception("Seal opened before awakening finished.");
                    if (i == 0)
                    {
                        // Awakening must complete even if the game is paused.
                        Time.timeScale = 0;
                        await Task.Delay(400);
                        CaptureState(next.transform, "A2_Awakening.png");
                    }
                    float deadline = Time.realtimeSinceStartup + 5;
                    while (next.IsOpening && Time.realtimeSinceStartup < deadline) await Task.Delay(80);
                    if (next.IsOpening) throw new Exception("Seal awakening timed out.");
                    Time.timeScale = initialTimeScale;
                }
                assertState(i+1);
                if (sequence.CompletePortal(i)) throw new Exception("Duplicate completion accepted.");
            }
            await Task.Delay(300);
            assertState(6);
            if (finishedEvents != 1) throw new Exception("Final event was not raised exactly once.");
            CaptureState(sequence.portals[0].transform, "A1_Passed.png");
            int frames = Time.frameCount-startFrame;
            if (frames < 20) throw new Exception("Player loop did not advance.");
            var result = new { passed = true, framesAdvanced = frames, orderedCrossings = 6,
                dormantSkipped = false, reverseCrossingIgnored = true, duplicatesIgnored = true,
                sealedEntranceBlocksXRBody = true, blockedEyeZ = blockedZ, openEntrancesWalkable = 6,
                awakeningReleasesCollisionAtEnd = true, awakeningWorksWhilePaused = true,
                finalEventCount = finishedEvents, sceneTravelAdded = false, questHardwareTested = false };
            File.WriteAllText(Output+"PlayModeVerification.json", Newtonsoft.Json.JsonConvert.SerializeObject(result, Newtonsoft.Json.Formatting.Indented));
            return result;
        }
        finally { Time.timeScale = initialTimeScale; place(initialPosition); xr.transform.rotation = initialRotation; }
    }
}
