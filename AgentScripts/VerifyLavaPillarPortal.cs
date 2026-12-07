using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BabelBlockout;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using Object = UnityEngine.Object;

public static class VerifyLavaPillarPortal
{
    const string Destination = "Assets/Scenes/03_LavaPillar_Blockout.unity";
    const string Output = "Design/Babel_Blockout/LavaTrial/";

    public static async Task<object> Main()
    {
        if (!Application.isPlaying || SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().name != "02_Village_Blockout")
            throw new Exception("Start Play Mode with only the village open.");
        var sequence = Object.FindAnyObjectByType<TrialPortalSequence>();
        var source = Object.FindAnyObjectByType<XROrigin>();
        var portal = sequence.portals[0];
        if (portal.destinationScene != Destination || portal.fadeShader == null)
            throw new Exception("A1 destination or fade reference is missing.");
        if (sequence.portals.Skip(1).Any(p => !string.IsNullOrEmpty(p.destinationScene)))
            throw new Exception("Unexpected scene destination on another door.");
        var body = source.GetComponent<CharacterController>();
        if (body == null || !body.enabled) throw new Exception("Real XR body is required.");
        int startFrame = Time.frameCount;
        await Task.Delay(120);
        if (Time.frameCount <= startFrame) throw new Exception("Player loop is frozen.");
        void Place(Vector3 world)
        {
            body.enabled = false;
            source.MoveCameraToWorldLocation(world);
            body.enabled = true;
            Physics.SyncTransforms();
        }
        XROrigin destination = null;
        PortalArrivalPoint arrival = null;
        DynamicMoveProvider movement = null;
        int loadCount = 0;
        void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != Destination) return;
            loadCount++;
            destination = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<XROrigin>()).Single();
            arrival = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PortalArrivalPoint>()).Single();
            movement = destination.GetComponentInChildren<DynamicMoveProvider>(true);
            // EditorSimulatorWalking owns the left reader in FPS mode. Use the
            // right reader so its keyboard routing cannot overwrite test values.
            movement.rightHandMoveInput.inputSourceMode = XRInputValueReader.InputSourceMode.ManualValue;
            movement.rightHandMoveInput.manualValue = Vector2.up;
            movement.leftHandMoveInput.inputSourceMode = XRInputValueReader.InputSourceMode.Unused;
        }
        SceneManager.sceneLoaded += Loaded;
        bool duplicateRejected = false;
        bool passedCountUnchanged = false;
        try
        {
            // Negative sensor checks do not bypass the real body crossing below.
            sequence.enabled = false;
            bool dormantRejected = !sequence.portals[1].TryTravel(source.Camera.transform) &&
                !sequence.portals[1].ObserveViewer(sequence.portals[1].transform.TransformPoint(new Vector3(0,.22f,.4f)));
            bool reverseRejected = !portal.ObserveViewer(portal.transform.TransformPoint(new Vector3(0,.22f,.6f))) &&
                !portal.ObserveViewer(portal.transform.TransformPoint(new Vector3(0,.22f,-.6f)));
            portal.ObserveViewer(portal.transform.TransformPoint(new Vector3(2,.22f,-.6f)));
            bool outsideRejected = !portal.ObserveViewer(portal.transform.TransformPoint(new Vector3(2,.22f,.6f)));
            if (!dormantRejected || !reverseRejected || !outsideRejected || PortalSceneTransition.IsActive)
                throw new Exception("A locked, reverse or off-aperture crossing was accepted.");
            Place(portal.transform.TransformPoint(new Vector3(0,.22f,-.8f)));
            sequence.viewer = source.Camera.transform;
            sequence.enabled = true;
            await Task.Delay(100);
            int moveSteps = 0;
            while (!PortalSceneTransition.IsActive && moveSteps++ < 30)
            {
                body.Move(portal.transform.forward * .07f);
                await Task.Delay(25);
            }
            if (!PortalSceneTransition.IsActive) throw new Exception("Walking through A1 did not start travel.");
            passedCountUnchanged = sequence.PassedCount == 0 && sequence.portals[1].sealBlocker.enabled;
            duplicateRejected = !portal.TryTravel(source.Camera.transform) &&
                Object.FindObjectsByType<PortalSceneTransition>().Length == 1;
            if (!passedCountUnchanged || !duplicateRejected)
                throw new Exception("Travel advanced the trial or started twice.");

            float maxVisibleDrift = 0;
            float deadline = Time.realtimeSinceStartup + 20;
            bool fadedIn = false;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (destination != null)
                {
                    var fade = Object.FindAnyObjectByType<PortalSceneTransition>();
                    if (fade == null || fade.Opacity < .99f)
                        maxVisibleDrift = Mathf.Max(maxVisibleDrift, Vector3.Distance(destination.Camera.transform.position, arrival.transform.position));
                    if (fade == null || fade.Opacity <= .001f) { fadedIn = true; break; }
                }
                await Task.Delay(10);
            }
            if (destination == null || !fadedIn || loadCount != 1) throw new Exception("Destination failed to load and fade in once.");
            float heldUntil = Time.realtimeSinceStartup + .5f;
            while (Time.realtimeSinceStartup < heldUntil)
            {
                maxVisibleDrift = Mathf.Max(maxVisibleDrift, Vector3.Distance(destination.Camera.transform.position, arrival.transform.position));
                await Task.Delay(10);
            }
            bool heldInputBlocked = PortalSceneTransition.IsActive && !movement.enabled;
            var eyeAtArrival = destination.Camera.transform.position;
            float facingError = Vector3.Angle(Vector3.ProjectOnPlane(destination.Camera.transform.forward, Vector3.up),arrival.transform.forward);
            movement.rightHandMoveInput.manualValue = Vector2.zero;
            deadline = Time.realtimeSinceStartup + 3;
            while (PortalSceneTransition.IsActive && Time.realtimeSinceStartup < deadline) await Task.Delay(10);
            if (PortalSceneTransition.IsActive || !movement.enabled) throw new Exception("Movement did not unlock after release.");
            await Task.Delay(300);
            float idleDrift = Vector3.Distance(destination.Camera.transform.position, arrival.transform.position);
            var root = destination.gameObject.scene.GetRootGameObjects().Single(g => g.name.StartsWith("03 LAVA"));
            var entry = root.transform.Find("02 Jump route | nine separate square pillars/Entry platform").GetComponent<BoxCollider>();
            var feet = destination.GetComponent<CharacterController>().bounds;
            bool onEntryPlatform = entry.bounds.Contains(new Vector3(feet.center.x,entry.bounds.center.y,feet.center.z)) &&
                Mathf.Abs(feet.min.y-entry.bounds.max.y)<.15f;
            bool providersRestored = movement.enabled && destination.GetComponentInChildren<XRBodyTransformer>(true).enabled;
            SaveView(destination.Camera,Output+"A1_PortalArrival.png");
            var beforePress = destination.Camera.transform.position;
            movement.rightHandMoveInput.manualValue = Vector2.up;
            await Task.Delay(200);
            movement.rightHandMoveInput.manualValue = Vector2.zero;
            float newPressDistance = Vector3.ProjectOnPlane(destination.Camera.transform.position-beforePress,Vector3.up).magnitude;
            var report = new
            {
                passed = heldInputBlocked && onEntryPlatform && providersRestored && maxVisibleDrift < .03f &&
                    idleDrift < .06f && facingError < 1 && newPressDistance > .08f,
                source="Assets/Scenes/02_Village_Blockout.unity",portal="A1",destination=Destination,
                actualCharacterControllerCrossing=true,moveSteps,dormantRejected,reverseRejected,outsideRejected,
                duplicateRejected,passedCountUnchanged,loadCount,heldInputBlocked,maxVisibleDrift,
                idleDrift,facingErrorDegrees=facingError,onEntryPlatform,providersRestored,newPressDistance,
                targetEye=arrival.transform.position.ToString("F4"),eyeAtArrival=eyeAtArrival.ToString("F4"),
                framesAdvanced=Time.frameCount-startFrame,questHardwareTested=false
            };
            Directory.CreateDirectory(Output);
            var json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(Output+"A1_PortalVerification.json",json);
            if (!report.passed) throw new Exception("Portal verification failed: "+json);
            return report;
        }
        finally
        {
            SceneManager.sceneLoaded -= Loaded;
            if (movement != null) movement.rightHandMoveInput.manualValue = Vector2.zero;
            if (sequence != null) sequence.enabled = true;
        }
    }

    static void SaveView(Camera camera,string path)
    {
        var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
        var oldActive=RenderTexture.active;var oldTarget=camera.targetTexture;
        float oldAspect=camera.aspect;var stereo=camera.stereoTargetEye;
        try{camera.stereoTargetEye=StereoTargetEyeMask.None;camera.aspect=1.6f;camera.targetTexture=rt;camera.Render();camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());}
        finally{camera.targetTexture=oldTarget;camera.aspect=oldAspect;camera.stereoTargetEye=stereo;RenderTexture.active=oldActive;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);}
    }
}
