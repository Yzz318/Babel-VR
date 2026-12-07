using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BabelBlockout;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using Object = UnityEngine.Object;

// Drives existing input readers and the same leap API as A. Never teleports between pillars.
public static class VerifyNarrativeA1
{
    const string Output = "Design/Babel_Blockout/NarrativeOnboarding/";
    static XROrigin rig;
    static DynamicMoveProvider move;
    static LavaTrialFlight flight;
    static CharacterController body;
    static readonly List<object> steps = new List<object>();
    static int startFrame;

    public static async Task<object> Main()
    {
        if (!Application.isPlaying || SceneManager.GetActiveScene().name != "03_LavaPillar_Blockout")
            throw new Exception("Start Play Mode in A1, with uncollected session progress.");
        if (!TrialProgress.HasPoolFragment) throw new Exception("Pool must be collected through gameplay first.");
        if (TrialProgress.HasA1Fragment) throw new Exception("Restart Play Mode before course verification.");
        steps.Clear();
        startFrame = Time.frameCount;
        rig = Object.FindAnyObjectByType<XROrigin>();
        flight = Object.FindAnyObjectByType<LavaTrialFlight>();
        move = rig.GetComponentInChildren<DynamicMoveProvider>();
        body = rig.GetComponent<CharacterController>();
        var originalRight = move.rightHandMoveInput;
        var originalDirection = move.rightHandMovementDirection;
        var keyboard = Keyboard.current;
        bool temporaryKeyboard = keyboard == null;
        if (temporaryKeyboard) keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            move.rightHandMoveInput = new XRInputValueReader<Vector2>("A1 course verifier")
            { inputSourceMode = XRInputValueReader.InputSourceMode.ManualValue };
            move.rightHandMovementDirection = DynamicMoveProvider.MovementDirection.HeadRelative;
            await Wait(() => !PortalSceneTransition.IsActive && flight.IsGrounded, 8, "initial grounded state");
            var goal = Object.FindAnyObjectByType<LavaTrialGoal>();
            Require(!goal.returnPortal.IsLit && !TrialProgress.HasA1Fragment, "reward/return locked before completion");

            // Actual Space press proves the editor binding; holding cannot launch again after landing.
            int jumps = flight.JumpCount;
            float feetBefore = body.bounds.min.y;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            await Wait(() => flight.JumpCount > jumps, 2, "Space binding starts a leap");
            await Wait(() => !flight.IsGrounded, 1, "leap leaves the platform");
            flight.RequestJump();
            await Task.Delay(100);
            Require(flight.JumpCount == jumps + 1, "no additional midair leap");
            float highest = body.bounds.min.y;
            bool glided = false;
            float deadline = Time.realtimeSinceStartup + 5;
            while (!flight.IsGrounded && Time.realtimeSinceStartup < deadline)
            {
                highest = Mathf.Max(highest, body.bounds.min.y);
                glided |= flight.IsGliding;
                await Task.Delay(15);
            }
            Require(flight.IsGrounded, "held glide eventually lands");
            await Task.Delay(350);
            Require(flight.JumpCount == jumps + 1, "held Space does not relaunch on landing");
            Require(highest - feetBefore > .8f && highest - feetBefore < 1.7f, "bounded leap height");
            Require(glided, "holding Space activates glide");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Task.Delay(150);
            Record("Leap and finite glide", new { height = highest - feetBefore, glided, jumps = flight.JumpCount });

            // Walk beyond the actual entry edge; the reset must come from gameplay, not a test teleport.
            int resets = flight.ResetCount;
            deadline = Time.realtimeSinceStartup + 10;
            while (flight.ResetCount == resets && Time.realtimeSinceStartup < deadline)
            {
                if (flight.IsResetting) Steer(Vector3.zero);
                else SteerToward(new Vector3(5.6f, 0, 1.1f), 1);
                await Task.Delay(15);
            }
            Steer(Vector3.zero);
            await Wait(() => !flight.IsResetting && flight.IsGrounded, 5, "fall reset settles at entry");
            Require(flight.ResetCount == resets + 1 && !TrialProgress.HasA1Fragment, "fall resets once without reward");
            Require(Mathf.Abs(body.bounds.center.x) < .5f && body.bounds.center.z < 2, "fall returns to entrance");
            Record("Fall reset", new { resets = flight.ResetCount, eye = rig.Camera.transform.position.ToString("F3") });

            var route = SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .Single(t => t.name.StartsWith("02 Jump route |"));
            var targets = route.Cast<Transform>()
                .Where(t => t.name.StartsWith("P") && t.name.Length > 2 && char.IsDigit(t.name[1]))
                .OrderBy(t => t.name)
                .Select(t => t.GetComponentsInChildren<BoxCollider>().Single(c => c.name.StartsWith("Landing cap |")))
                .ToList();
            Require(targets.Count == 9, "nine pillar landing targets");
            await WalkTo(new Vector3(0, 0, 3.2f), 5);
            int courseResets = flight.ResetCount;
            foreach (var target in targets)
            {
                await HopTo(target, courseResets);
                var platform = target.GetComponentInParent<LavaMovingPlatform>();
                if (platform != null)
                {
                    Steer(Vector3.zero);
                    var localBefore = platform.transform.InverseTransformPoint(body.bounds.center);
                    var platformBefore = platform.transform.position;
                    await Task.Delay(900);
                    var localAfter = platform.transform.InverseTransformPoint(body.bounds.center);
                    float relativeDrift = Vector3.Distance(localBefore, localAfter);
                    Require(flight.IsGrounded && flight.StandingPlatform == platform && relativeDrift < .15f,
                        "stable ride on " + platform.name + ", drift=" + relativeDrift);
                    Record("Platform carry", new { platform = platform.name, relativeDrift,
                        travelled = Vector3.Distance(platformBefore, platform.transform.position) });
                }
            }
            await HopTo(goal.goalPlatform, courseResets);
            await WalkTo(goal.shardAnchor.position, 5);
            await Wait(() => TrialProgress.HasA1Fragment, 3, "nearby grounded shard pickup");
            Require(TrialProgress.IsA1Complete && !goal.shardVisual.activeSelf, "shard rewards completion once");
            Capture(rig.Camera, Output + "A1_Playable_Completed.png");
            Record("Shard collected", new { eye = rig.Camera.transform.position.ToString("F3"), courseResets = flight.ResetCount - courseResets });

            await Wait(() => goal.returnPortal.IsLit && !goal.returnPortal.IsOpening, 4, "return gate awakens");
            await WalkTo(goal.returnPortal.transform.TransformPoint(new Vector3(0, 0, -.7f)), 5);
            deadline = Time.realtimeSinceStartup + 5;
            while (!PortalSceneTransition.IsActive && Time.realtimeSinceStartup < deadline)
            {
                Steer(goal.returnPortal.transform.forward);
                await Task.Delay(15);
            }
            Require(PortalSceneTransition.IsActive, "walk through return gate starts travel");
            Steer(Vector3.zero);
            await Wait(() => SceneManager.GetActiveScene().name == "02_Village_Blockout", 15, "return scene loads");
            await Wait(() => !PortalSceneTransition.IsActive, 10, "return fade and release gate complete");
            var sequence = Object.FindAnyObjectByType<TrialPortalSequence>();
            Require(sequence != null && sequence.PassedCount == 1 && sequence.portals[0].IsPassed,
                "A1 completion restored in courtyard");
            Require(sequence.portals[1].IsLit && !sequence.portals[1].sealBlocker.enabled,
                "A2 unlocked after return");
            Require(sequence.portals.Skip(2).All(p => !p.IsLit && p.sealBlocker.enabled), "later doors stay sealed");
            Require(TrialProgress.HasA1Fragment, "shard survives scene transition");
            var returnedRig = Object.FindAnyObjectByType<XROrigin>();
            var arrival = Object.FindObjectsByType<PortalArrivalPoint>()
                .Single(p => p.arrivalId == TrialProgress.A1ReturnArrivalId);
            float arrivalError = Vector3.Distance(returnedRig.Camera.transform.position, arrival.transform.position);
            Require(arrivalError < .1f, "return uses A1Return arrival, error=" + arrivalError);
            Capture(returnedRig.Camera, Output + "A1_Return_A2_Unlocked.png");
            Record("Returned and unlocked A2", new { arrivalError, sequence.PassedCount });
            var report = new { passed = true, framesAdvanced = Time.frameCount - startFrame,
                source = "Editor Play Mode: input-driven complete route, no pillar teleports", steps,
                questHardwareTested = false };
            File.WriteAllText(Output + "A1_PlayableVerification.json", Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented));
            return report;
        }
        catch (Exception e)
        {
            var report = new { passed = false, error = e.Message, framesAdvanced = Time.frameCount - startFrame, steps,
                scene = SceneManager.GetActiveScene().path, eye = rig == null ? null : rig.Camera.transform.position.ToString("F3") };
            File.WriteAllText(Output + "A1_PlayableVerification.json", Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented));
            throw;
        }
        finally
        {
            if (keyboard != null) InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            if (temporaryKeyboard && keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (flight != null) flight.SetGlide(false);
            if (move != null) { move.rightHandMoveInput = originalRight; move.rightHandMovementDirection = originalDirection; }
        }
    }

    static async Task HopTo(BoxCollider target, int resetBaseline)
    {
        await Wait(() => flight.IsGrounded && !flight.IsResetting, 3, "grounded before " + target.name);
        int before = flight.JumpCount;
        SteerToward(target.bounds.center, 1);
        await Task.Delay(35);
        flight.SetGlide(true);
        flight.RequestJump();
        await Wait(() => flight.JumpCount > before, 1, "jump accepted");
        bool airborne = false;
        float deadline = Time.realtimeSinceStartup + 4;
        while (Time.realtimeSinceStartup < deadline)
        {
            Require(flight.ResetCount == resetBaseline && !flight.IsResetting, "route fall before " + target.transform.parent.name);
            airborne |= !flight.IsGrounded;
            bool landedOnTarget = flight.GroundCollider == target ||
                (target.name.StartsWith("Landing cap |") && flight.GroundCollider != null &&
                 flight.GroundCollider.transform.IsChildOf(target.transform.parent));
            if (airborne && flight.IsGrounded && landedOnTarget)
            {
                flight.SetGlide(false);
                Steer(Vector3.zero);
                Record("Landed", new { target = target.transform.parent.name + "/" + target.name,
                    position = body.bounds.center.ToString("F3"), leap = flight.JumpCount });
                await Task.Delay(60);
                return;
            }
            SteerToward(target.bounds.center, .7f);
            await Task.Delay(15);
        }
        throw new Exception("Did not land on " + target.transform.parent.name + "/" + target.name +
            "; grounded=" + flight.IsGrounded + "; ground=" + (flight.GroundCollider == null ? "none" : flight.GroundCollider.name));
    }

    static async Task WalkTo(Vector3 target, float timeout)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (Time.realtimeSinceStartup < end)
        {
            var delta = Vector3.ProjectOnPlane(target - body.bounds.center, Vector3.up);
            if (delta.magnitude < .14f) { Steer(Vector3.zero); return; }
            Require(!flight.IsResetting, "unexpected reset while walking");
            SteerToward(target, .35f);
            await Task.Delay(15);
        }
        Steer(Vector3.zero);
        throw new Exception("Walk target not reached: " + target + "; body=" + body.bounds.center);
    }

    static void SteerToward(Vector3 target, float slowingDistance)
    {
        var delta = Vector3.ProjectOnPlane(target - body.bounds.center, Vector3.up);
        Steer(delta.normalized * Mathf.Clamp01(delta.magnitude / slowingDistance));
    }
    static void Steer(Vector3 worldInput)
    {
        if (move == null || rig == null) return;
        var forward = Vector3.ProjectOnPlane(rig.Camera.transform.forward, Vector3.up).normalized;
        var right = Vector3.Cross(Vector3.up, forward);
        move.rightHandMoveInput.manualValue = new Vector2(Vector3.Dot(worldInput, right), Vector3.Dot(worldInput, forward));
    }
    static async Task Wait(Func<bool> predicate, float seconds, string label)
    {
        int firstFrame = Time.frameCount;
        float deadline = Time.realtimeSinceStartup + seconds;
        var wall = System.Diagnostics.Stopwatch.StartNew();
        while (!predicate() && Time.realtimeSinceStartup < deadline && wall.Elapsed.TotalSeconds < seconds + 3)
            await Task.Delay(20);
        Require(predicate(), label + " timed out (frames advanced " + (Time.frameCount - firstFrame) + ")");
    }
    static void Require(bool condition, string label) { if (!condition) throw new Exception(label); }
    static void Record(string stage, object data)
    {
        steps.Add(new {stage, data});
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "A1_VerificationProgress.json", Newtonsoft.Json.JsonConvert.SerializeObject(steps, Newtonsoft.Json.Formatting.Indented));
    }
    public static object CaptureCurrent()
    {
        Capture(Camera.main, Output + "A1_Playable_Entrance.png");
        return new { path = Output + "A1_Playable_Entrance.png" };
    }
    public static object CapturePresentation()
    {
        if (Application.isPlaying || SceneManager.GetActiveScene().name != "03_LavaPillar_Blockout")
            throw new Exception("Open A1 in Edit Mode for presentation captures.");
        var preview = new GameObject("Temporary A1 review camera");
        var camera = preview.AddComponent<Camera>();
        camera.CopyFrom(Camera.main);
        camera.enabled = false;
        camera.fieldOfView = 70;
        try
        {
            Canvas.ForceUpdateCanvases();
            preview.transform.SetPositionAndRotation(new Vector3(0, 1.65f, .75f), Quaternion.identity);
            Capture(camera, Output + "A1_Playable_Entrance.png");
            preview.transform.position = new Vector3(0, 2f, 28.4f);
            Capture(camera, Output + "A1_Playable_Goal.png");
            return new { entrance = Output + "A1_Playable_Entrance.png", goal = Output + "A1_Playable_Goal.png" };
        }
        finally { Object.DestroyImmediate(preview); }
    }
    static void Capture(Camera camera, string path)
    {
        Directory.CreateDirectory(Output);
        var rt = RenderTexture.GetTemporary(1280, 800, 24);
        var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false);
        var old = RenderTexture.active; var target = camera.targetTexture;
        float aspect = camera.aspect; var stereo = camera.stereoTargetEye;
        try
        {
            camera.stereoTargetEye = StereoTargetEyeMask.None; camera.aspect = 1.6f; camera.targetTexture = rt;
            camera.Render(); RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = target; camera.aspect = aspect; camera.stereoTargetEye = stereo;
            RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tex);
        }
    }
}
