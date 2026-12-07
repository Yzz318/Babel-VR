using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using BabelBlockout;

public static class VerifyPaintingPortalEffects
{
    static readonly string Output = "Design/Babel_Blockout/PortalFX_Preview";
    static async Task Until(Func<bool> condition, float seconds, string failure)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(16);
        if (!condition()) throw new Exception(failure);
    }

    static void Position(XROrigin xr, Vector3 position)
    {
        var body = xr.GetComponent<CharacterController>();
        if (body != null) body.enabled = false;
        xr.transform.position = position;
        if (body != null) body.enabled = true;
    }

    static float Capture(Camera camera, string name)
    {
        var rt = new RenderTexture(1280, 800, 24, RenderTextureFormat.ARGB32);
        var old = camera.targetTexture;
        var active = RenderTexture.active;
        var texture = new Texture2D(1280, 800, TextureFormat.RGB24, false);
        var stereo = camera.stereoTargetEye;
        try
        {
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            texture.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(Output, name), texture.EncodeToPNG());
            return texture.GetPixels().Average(c => Mathf.Max(c.r, Mathf.Max(c.g, c.b)));
        }
        finally
        {
            camera.targetTexture = old;
            camera.stereoTargetEye = stereo;
            RenderTexture.active = active;
            rt.Release();
            UnityEngine.Object.Destroy(rt);
            UnityEngine.Object.Destroy(texture);
        }
    }

    public static async Task<string> Main(float spawnX, float spawnY, float spawnZ)
    {
        if (!Application.isPlaying || !SceneManager.GetActiveScene().path.Contains("01_Museum_Blockout"))
            throw new Exception("Start Play mode in the museum first.");
        Directory.CreateDirectory(Output);
        int frame = Time.frameCount;
        float timeScale = Time.timeScale;
        try
        {
            var xr = UnityEngine.Object.FindAnyObjectByType<XROrigin>();
            xr.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
            xr.CameraYOffset = 1.65f;
            xr.Camera.transform.localPosition = Vector3.zero;
            xr.Camera.transform.localRotation = Quaternion.Euler(-8, 0, 0);
            var effects = UnityEngine.Object.FindAnyObjectByType<PaintingPortalEffects>();
            var particles = effects.GetComponentInChildren<ParticleSystem>();
            var rim = effects.GetComponentInChildren<LineRenderer>();
            await Task.Delay(250);
            float distantAlpha = rim.startColor.a;
            Position(xr, new Vector3(0, 0, 2));
            await Task.Delay(1200);
            Capture(xr.Camera, "01_Painting_Glow.png");
            Position(xr, new Vector3(0, 0, 4.2f));
            await Task.Delay(700);
            float closeAlpha = rim.startColor.a;
            int particleCount = particles.particleCount;
            if (closeAlpha <= distantAlpha || particleCount == 0)
                throw new Exception("Proximity glow or particles did not activate.");
            Capture(xr.Camera, "02_Painting_Approach.png");
            Time.timeScale = 0; // Pull and fade must both work with paused gameplay time.
            Position(xr, new Vector3(0, 0, 5.7f));
            Vector3 pullStart = xr.transform.position;
            Quaternion viewRotation = xr.Camera.transform.rotation;
            await Task.Delay(110);
            int triggerParticles = particles.particleCount;
            if (triggerParticles < particleCount + 35) throw new Exception("Inward particle flow did not activate.");
            Capture(xr.Camera, "02b_Painting_Trigger.png");
            await Task.Delay(420);
            float pullDistance = Vector3.Distance(pullStart, xr.transform.position);
            float viewRotationChange = Quaternion.Angle(viewRotation, xr.Camera.transform.rotation);
            var suction = effects.GetComponentInChildren<PaintingPortalSuction>();
            int streamCount = suction != null ? suction.GetComponentsInChildren<LineRenderer>()
                .Count(line => line.name.StartsWith("Inward spiral light stream")) : 0;
            if (pullDistance < .25f || xr.transform.position.z <= pullStart.z)
                throw new Exception("Player was not pulled toward the painting: " + pullDistance);
            if (viewRotationChange > .1f) throw new Exception("Suction changed the tracked view rotation.");
            if (streamCount != 18) throw new Exception("Inward spiral streams missing.");
            if (xr.GetComponent<CharacterController>().enabled)
                throw new Exception("Collision controller was not suspended during suction.");
            Capture(xr.Camera, "02c_Painting_Suction.png");
            await Until(() => PortalSceneTransition.IsActive, 2, "Walking into the painting did not start the transition.");
            await Until(() => UnityEngine.Object.FindAnyObjectByType<PortalSceneTransition>()?.Opacity >= 1f,
                4, "Fade did not cover the source scene.");
            float coveredBrightness = Capture(Camera.main, "03_Transition_Covered.png");
            if (coveredBrightness > .12f) throw new Exception("Fade shell failed to cover the camera: " + coveredBrightness);
            await Until(() => SceneManager.GetActiveScene().path.Contains("02_Village_Blockout"),
                15, "Destination scene did not load.");
            await Until(() => !PortalSceneTransition.IsActive, 8, "Fade did not clear after arrival.");
            xr = UnityEngine.Object.FindAnyObjectByType<XROrigin>();
            xr.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
            xr.CameraYOffset = 1.65f;
            xr.Camera.transform.localPosition = Vector3.zero;
            await Task.Delay(200);
            float arrivalBrightness = Capture(xr.Camera, "04_Garden_Arrival.png");
            if (arrivalBrightness <= coveredBrightness + .01f) throw new Exception("Destination remained covered.");
            if (Vector3.Distance(xr.transform.position, new Vector3(spawnX, spawnY, spawnZ)) > .3f)
                throw new Exception("Wrong garden spawn: " + xr.transform.position);
            int cameras = UnityEngine.Object.FindObjectsByType<Camera>().Count(c => c.isActiveAndEnabled);
            int listeners = UnityEngine.Object.FindObjectsByType<AudioListener>().Count(c => c.isActiveAndEnabled);
            if (cameras != 1 || listeners != 1) throw new Exception("Duplicate camera or audio listener.");
            if (!xr.GetComponent<CharacterController>().enabled ||
                !xr.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.XRBodyTransformer>().enabled ||
                !xr.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationProvider>().enabled)
                throw new Exception("Destination movement controls did not remain enabled.");
            if (UnityEngine.Object.FindAnyObjectByType<PaintingPortalSuction>() != null)
                throw new Exception("Suction effects leaked into the destination.");
            if (Time.frameCount <= frame + 20) throw new Exception("Player loop did not advance.");
            string report = Newtonsoft.Json.JsonConvert.SerializeObject(new {
                passed = true, framesAdvanced = Time.frameCount - frame, particleCount, triggerParticles,
                pullDistance, viewRotationChange, streamCount, distantAlpha, closeAlpha,
                coveredBrightness, arrivalBrightness, destination = SceneManager.GetActiveScene().path,
                spawn = xr.transform.position.ToString(), activeCameras = cameras, activeListeners = listeners,
                transitionCleared = !PortalSceneTransition.IsActive, unscaledPullAndFadeVerified = true, hardwareTested = false
            }, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(Path.Combine(Output, "verification.json"), report);
            return report;
        }
        finally { Time.timeScale = timeScale; }
    }
}
