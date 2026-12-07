// Copy to Assets/Editor in an isolated verification project to use RunBatch.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BabelBlockout;
using Newtonsoft.Json;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class VerifyPaperHands
{
    const string ScenePath = "Assets/Scenes/01_Museum_Paper_VR_Test.unity";
    const string BatchKey = "VerifyPaperHands.RunBatch";
    const string DefaultResultPath = "Logs/PaperHandsVerification.json";

    static VerifyPaperHands()
    {
        EditorApplication.update += StartPendingBatch;
    }

    // Omit -quit so the editor can run Play Mode after a domain reload.
    public static void RunBatch()
    {
        if (!Application.isBatchMode)
            throw new InvalidOperationException("RunBatch is for an isolated batch editor only.");
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(BatchKey, true);
        Debug.Log("Paper hands verification requested. Entering Play Mode.");
        EditorApplication.EnterPlaymode();
    }

    static void StartPendingBatch()
    {
        if (!SessionState.GetBool(BatchKey, false) || !EditorApplication.isPlaying ||
            !Application.isPlaying || Time.frameCount < 2)
            return;

        SessionState.SetBool(BatchKey, false);
        Debug.Log("Paper hands verification started in Play Mode.");
        CompleteBatch();
    }

    static async void CompleteBatch()
    {
        try
        {
            await Main(ArgumentAfter("-paperHandsCapture"));
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    static string ArgumentAfter(string option)
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, option);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    public static Task<object> Main() => Main(null);

    public static async Task<object> Main(string capturePath)
    {
        var steps = new List<string>();
        var handMeasurements = new List<object>();
        var captures = new List<string>();
        try
        {
            Require(Application.isPlaying && SceneManager.GetActiveScene().path == ScenePath,
                "Play the paper museum test scene first.");

            var rig = Object.FindObjectsByType<XROrigin>().Single();
            Require(rig.Camera != null && rig.GetComponent<CharacterController>()?.enabled == true,
                "Original first-person camera and character collider available.");
            Require(rig.GetComponentInChildren<ContinuousMoveProvider>()?.isActiveAndEnabled == true &&
                rig.GetComponentInChildren<SnapTurnProvider>()?.isActiveAndEnabled == true &&
                rig.GetComponentInChildren<TeleportationProvider>()?.isActiveAndEnabled == true,
                "Original move, turn and teleport providers active.");
            Require(Object.FindAnyObjectByType<PaintingScenePortal>()?.isActiveAndEnabled == true,
                "Original museum painting portal active.");
            steps.Add("Original rig, camera, locomotion and painting portal present");

            var left = new TestHand(rig, "Left", UnityEngine.InputSystem.CommonUsages.LeftHand);
            var right = new TestHand(rig, "Right", UnityEngine.InputSystem.CommonUsages.RightHand);
            steps.Add("Both official skinned meshes use Unity's original semi-transparent HandVisualizer material");
            var station = GameObject.Find("Paper Hands Test");
            Require(station != null, "Paper Hands Test station is present near spawn.");
            var prop = station.GetComponentsInChildren<XRGrabInteractable>().Single();
            var button = station.GetComponentsInChildren<XRSimpleInteractable>().Single();
            var pokeFilter = button.GetComponent<XRPokeFilter>();
            var indicator = station.GetComponentsInChildren<Renderer>(true)
                .Single(renderer => renderer.name == "Paper Hands Test Indicator");
            Require(pokeFilter != null && pokeFilter.pokeCollider != null &&
                pokeFilter.pokeConfiguration.Value != null, "Configured 3D poke target exists.");
            Require(Vector3.Distance(rig.Camera.transform.position, prop.transform.position) < 1.8f,
                "Test prop is within a short walk of the spawn.");

            // Avoid overwriting simulator-owned controls in each frame. Input System actions on the
            // rig receive the same pose/button state from the temporary standard XRI devices below.
            var simulators = Object.FindObjectsByType<XRInteractionSimulator>()
                .Cast<Behaviour>().Concat(Object.FindObjectsByType<SimulatedDeviceLifecycleManager>())
                .Where(item => item.enabled).ToArray();
            foreach (var simulator in simulators)
                simulator.enabled = false;

            XRSimulatedHMD hmd = null;
            var body = prop.GetComponent<Rigidbody>();
            var propPosition = body.position;
            var propRotation = body.rotation;
            try
            {
                left.AddDevice();
                right.AddDevice();
                hmd = InputSystem.AddDevice<XRSimulatedHMD>();
                var camera = rig.Camera;
                var eyeHeight = rig.transform.TransformPoint(Vector3.up * 1.65f);
                var headPosition = camera.transform.parent.InverseTransformPoint(eyeHeight);
                SetHead(hmd, headPosition, Quaternion.identity);
                await Frames(3);
                Require(Mathf.Abs(camera.transform.position.y - eyeHeight.y) < .1f,
                    "The simulated first-person camera is at the museum spawn eye height.");
                var view = camera.transform;
                var leftShown = view.TransformPoint(new Vector3(-.24f, -.22f, .55f));
                var rightShown = view.TransformPoint(new Vector3(.24f, -.22f, .55f));
                left.SetPose(leftShown, Quaternion.identity);
                right.SetPose(rightShown, Quaternion.identity);
                await Frames(5);
                left.CheckTrackedPose(leftShown, Quaternion.identity);
                right.CheckTrackedPose(rightShown, Quaternion.identity);
                var trackingSamples = new List<object>();
                trackingSamples.Add(left.CheckNaturalTracking(view, "rest"));
                trackingSamples.Add(right.CheckNaturalTracking(view, "rest"));
                var leftRest = left.HandFrame;
                var rightRest = right.HandFrame;

                foreach (var wrist in new[] { Quaternion.Euler(85f, -70f, 155f), Quaternion.Euler(-108f, 55f, -105f) })
                {
                    left.SetPose(leftShown, wrist);
                    right.SetPose(rightShown, Quaternion.Inverse(wrist));
                    await Frames(4);
                    left.CheckTrackedPose(leftShown, wrist);
                    right.CheckTrackedPose(rightShown, Quaternion.Inverse(wrist));
                    trackingSamples.Add(left.CheckNaturalTracking(view, "extreme wrist"));
                    trackingSamples.Add(right.CheckNaturalTracking(view, "extreme wrist"));
                    left.CheckWristInfluence(leftRest);
                    right.CheckWristInfluence(rightRest);
                }
                steps.Add("Both official hands track controller position and rotation through extreme wrist roll and pitch");

                if (!string.IsNullOrEmpty(capturePath))
                {
                    string rolledPath = CaptureVariantPath(capturePath, "rolled");
                    Capture(camera, rolledPath);
                    captures.Add(rolledPath);
                }

                left.SetPose(leftShown, Quaternion.identity);
                right.SetPose(rightShown, Quaternion.identity);
                await Frames(4);
                if (!string.IsNullOrEmpty(capturePath))
                {
                    Capture(camera, capturePath);
                    captures.Add(capturePath);
                    left.SetPose(leftShown + view.up * .13f, Quaternion.Euler(65f, 0f, 0f));
                    right.SetPose(rightShown + view.up * .13f, Quaternion.Euler(65f, 0f, 0f), grip: 1f);
                    await Frames(5);
                    string fistPath = CaptureVariantPath(capturePath, "open-and-fist");
                    Capture(camera, fistPath);
                    captures.Add(fistPath);
                    left.SetPose(leftShown, Quaternion.Euler(0f, 0f, 90f));
                    right.SetPose(rightShown, Quaternion.Euler(0f, 0f, -90f));
                    await Frames(4);
                    string sidePath = CaptureVariantPath(capturePath, "side");
                    Capture(camera, sidePath);
                    captures.Add(sidePath);
                    left.SetPose(view.TransformPoint(new Vector3(-.14f, .075f, .40f)),
                        view.rotation * Quaternion.Euler(65f, 0f, 0f));
                    right.SetPose(view.TransformPoint(new Vector3(.14f, .075f, .40f)),
                        view.rotation * Quaternion.Euler(65f, 0f, 0f));
                    await Frames(4);
                    string detailPath = CaptureVariantPath(capturePath, "hand-detail");
                    Capture(camera, detailPath);
                    captures.Add(detailPath);
                    left.SetPose(leftShown, Quaternion.identity);
                    right.SetPose(rightShown, Quaternion.identity);
                    await Frames(4);
                }

                var movedHead = headPosition + new Vector3(.24f, .09f, .04f);
                SetHead(hmd, movedHead, Quaternion.Euler(15f, -24f, 18f));
                await Until(() => Vector3.Distance(camera.transform.localPosition, movedHead) < .01f &&
                    Quaternion.Angle(camera.transform.localRotation, Quaternion.Euler(15f, -24f, 18f)) < 2f,
                    "Simulated eye moved independently of both controller devices.");
                // The existing locomotion rig may compensate for a tracked head shift by
                // moving the camera-offset hierarchy. Reassert the physical hands' world poses.
                left.SetPose(leftShown, Quaternion.identity);
                right.SetPose(rightShown, Quaternion.identity);
                await Frames(4);
                left.CheckTrackedPose(leftShown, Quaternion.identity);
                right.CheckTrackedPose(rightShown, Quaternion.identity);
                trackingSamples.Add(left.CheckNaturalTracking(view, "tilted and shifted eye"));
                trackingSamples.Add(right.CheckNaturalTracking(view, "tilted and shifted eye"));
                Require(Quaternion.Angle(left.HandFrame.rotation, leftRest.rotation) < 2f &&
                    Quaternion.Angle(right.HandFrame.rotation, rightRest.rotation) < 2f &&
                    Vector3.Distance(left.HandFrame.position, leftRest.position) < .004f &&
                    Vector3.Distance(right.HandFrame.position, rightRest.position) < .004f,
                    "Moving the eye does not rotate or translate hands whose controllers stay fixed.");

                var overhead = view.position + view.up * .42f;
                right.SetPose(overhead, Quaternion.Euler(96f, 88f, -131f));
                await Frames(6);
                right.CheckTrackedPose(overhead, Quaternion.Euler(96f, 88f, -131f));
                trackingSamples.Add(right.CheckNaturalTracking(view, "overhead at camera-up pole"));
                SetHead(hmd, headPosition, Quaternion.identity);
                await Until(() => Vector3.Distance(camera.transform.localPosition, headPosition) < .01f &&
                    Quaternion.Angle(camera.transform.localRotation, Quaternion.identity) < 2f,
                    "Simulated eye returned to the rig's original view.");
                steps.Add("Both hands remain controller-driven when the eye moves and tilts, including a hand directly overhead");

                var parking = view.TransformPoint(new Vector3(0, -.8f, -.25f));
                foreach (var hand in new[] { left, right })
                {
                    (hand == left ? right : left).SetPose(parking, Quaternion.identity);
                    var thickness = hand.CheckSideThickness();
                    var curl = await VerifyAnalogCurl(hand, parking);
                    steps.Add(hand.Name + " has measurable side depth and five digits that bend progressively with analog grip");
                    string jarPath = hand == right && !string.IsNullOrEmpty(capturePath)
                        ? CaptureVariantPath(capturePath, "jar")
                        : null;
                    var grab = await VerifyGrab(hand, prop, camera, jarPath);
                    if (jarPath != null)
                        captures.Add(jarPath);
                    handMeasurements.Add(new { hand = hand.Name, thickness, curl, grab });
                    hand.SetPose(parking, Quaternion.identity);
                    await Frames(3);
                    body.position = propPosition;
                    body.rotation = propRotation;
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                    await Frames(4);
                    string pokePath = hand == right && !string.IsNullOrEmpty(capturePath)
                        ? CaptureVariantPath(capturePath, "poke")
                        : null;
                    await VerifyPoke(hand, button, pokeFilter, indicator, camera, pokePath);
                    if (pokePath != null)
                        captures.Add(pokePath);
                    steps.Add(hand.Name + " near grab, fitted jar carry and release, and animated fingertip press");
                }

                left.SetPose(parking, Quaternion.identity);
                await VerifyTeleportCancel(right, prop, rig);
                steps.Add("Right grip cancels active teleport aiming without picking up the prop");

                var report = new { passed = true, hardwareTested = false, steps, trackingSamples, handMeasurements, captures };
                Write(report);
                return report;
            }
            finally
            {
                left.RemoveDevice();
                right.RemoveDevice();
                if (hmd != null && hmd.added)
                    InputSystem.RemoveDevice(hmd);
                foreach (var simulator in simulators)
                {
                    if (simulator != null)
                        simulator.enabled = true;
                }

                if (body != null)
                {
                    body.position = propPosition;
                    body.rotation = propRotation;
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
            }
        }
        catch (Exception error)
        {
            Write(new { passed = false, hardwareTested = false, steps, handMeasurements, captures, error = error.ToString() });
            throw;
        }
    }

    static void SetHead(XRSimulatedHMD head, Vector3 position, Quaternion rotation)
    {
        InputSystem.QueueStateEvent(head, new XRSimulatedHMDState
        {
            isTracked = true,
            trackingState = 3,
            centerEyePosition = position,
            devicePosition = position,
            leftEyePosition = position,
            rightEyePosition = position,
            centerEyeRotation = rotation,
            deviceRotation = rotation,
            leftEyeRotation = rotation,
            rightEyeRotation = rotation,
        });
    }

    static async Task<object> VerifyAnalogCurl(TestHand hand, Vector3 position)
    {
        var amounts = new[] { 0f, .33f, .66f, 1f, 0f };
        var samples = new List<object>();
        float[] previousAngles = null;
        Vector3 openTip = default;
        for (int index = 0; index < amounts.Length; index++)
        {
            float amount = amounts[index];
            hand.SetPose(position, Quaternion.identity, amount);
            await Until(() => Mathf.Abs(hand.Grabber.selectInput.ReadValue() - amount) < .03f,
                $"{hand.Name} simulated grip axis reaches {amount:F2} through the XRI value reader.");
            await SettlePose();
            float[] angles = hand.DigitCurlAngles();
            Vector3 tip = hand.HandLocalPoint(hand.Fingertips[0].position);
            if (index == 0)
                openTip = tip;
            else if (index < amounts.Length - 1)
            {
                for (int digit = 0; digit < angles.Length; digit++)
                    Require(angles[digit] > previousAngles[digit] + 3f,
                        $"{hand.Name} {TestHand.DigitNames[digit]} progressively curls at grip {amount:F2} " +
                        $"({previousAngles[digit]:F1} to {angles[digit]:F1} degrees across joints).");

                if (amount == 1f)
                    Require(Vector3.Distance(openTip, tip) > .02f, hand.Name + " animated index fingertip moves with curl.");
            }
            else
            {
                Require(angles.All(angle => angle < 3f) && Vector3.Distance(openTip, tip) < .003f,
                    $"{hand.Name} released grip reopens five fingers to the resting pose. Angles [{string.Join(", ", angles)}].");
            }

            samples.Add(new { input = amount, digitCurlDegrees = angles });
            previousAngles = angles;
        }

        return samples;
    }

    static async Task<object> VerifyGrab(TestHand hand, XRGrabInteractable prop, Camera camera, string capturePath)
    {
        Quaternion rotation = Quaternion.identity;
        var near = prop.transform.position;
        var far = near + Vector3.back * .55f;
        var jarAnchor = hand.JarGrip;

        await hand.PlacePoint(jarAnchor, far, rotation);
        Require(!hand.Grabber.IsHovering(prop), hand.Name + " hand cannot hover the prop from afar.");
        await hand.PlacePoint(jarAnchor, far, rotation, grip: 1f);
        Require(!prop.isSelected, hand.Name + " distant grip cannot pick up the prop.");
        await hand.PlacePoint(jarAnchor, far, rotation);

        var preGrabPosition = prop.transform.position;
        var pickupTarget = preGrabPosition + Vector3.up * .012f;
        await hand.PlacePoint(jarAnchor, pickupTarget, rotation);
        await Until(() => hand.Grabber.IsHovering(prop), hand.Name + " hand reaches near hover.");
        Require(!prop.isSelected, hand.Name + " near hover does not automatically grab.");

        await hand.PlacePoint(jarAnchor, pickupTarget, rotation, grip: 1f);
        await Until(() => hand.Grabber.IsSelecting(prop), hand.Name + " grip selects the nearby prop.");
        Require(hand.Grabber.selectionRegion.Value == NearFarInteractor.Region.Near,
            hand.Name + " grab is near-region.");
        await SettlePose();
        float jumpMm = Vector3.Distance(preGrabPosition, prop.transform.position) * 1000f;
        Require(jumpMm < 30f, $"{hand.Name} aligned pickup stays local. Jar moved {jumpMm:F1} mm.");
        hand.CheckNaturalTracking(camera.transform, "holding jar at pickup");
        var originalJarRotation = prop.transform.rotation;

        var jarTarget = capturePath != null
            ? camera.transform.TransformPoint(new Vector3(.11f, -.12f, .53f))
            : camera.transform.TransformPoint(new Vector3(-.18f, -.17f, .61f));
        rotation = Quaternion.Euler(73f, -57f, -140f);
        await hand.PlacePoint(jarAnchor, jarTarget, rotation, grip: 1f);
        await Until(() => Vector3.Distance(prop.transform.position, jarTarget) < .015f &&
            Quaternion.Angle(prop.transform.rotation, jarAnchor.rotation) < 5f, hand.Name + " jar follows the lifted hand's fitted anchor.");
        await SettlePose();
        var tracking = hand.CheckNaturalTracking(camera.transform, "holding lifted jar with rolled wrist");
        Require(Quaternion.Angle(prop.transform.rotation, originalJarRotation) > 8f,
            hand.Name + " jar turn follows the controller wrist rotation when carried elsewhere.");
        float centerErrorMm = Vector3.Distance(jarAnchor.position, prop.transform.position) * 1000f;
        float rotationErrorDegrees = Quaternion.Angle(jarAnchor.rotation, prop.transform.rotation);
        Require(centerErrorMm < 12f && rotationErrorDegrees < 5f,
            $"{hand.Name} held jar aligns with the fitted grip ({centerErrorMm:F1} mm and {rotationErrorDegrees:F1} degrees).");

        object contact = MeasureJarContact(hand, prop);
        if (capturePath != null)
            Capture(camera, capturePath);

        await hand.PlacePoint(jarAnchor, jarTarget, rotation);
        await Until(() => !prop.isSelected, hand.Name + " grip release drops the prop.");
        await SettlePose();
        Require(hand.DigitCurlAngles().All(angle => angle < 3f), hand.Name + " fingers reopen after releasing the jar.");
        var releasedBody = prop.GetComponent<Rigidbody>();
        Require(!releasedBody.isKinematic && releasedBody.useGravity,
            hand.Name + " released jar returns to gravity-driven physics.");
        return new { jumpMm, centerErrorMm, rotationErrorDegrees, contact, tracking };
    }

    static async Task SettlePose()
    {
        await Task.Delay(260);
        await Frames(3);
    }

    static object MeasureJarContact(TestHand hand, XRGrabInteractable prop)
    {
        var pieces = new[] { "Ochre vessel", "Rolled paper lip", "Teal paper band" }
            .Select(name => prop.transform.Find(name).GetComponent<MeshFilter>()).ToArray();
        float Gap(Vector3 sample) => pieces.Min(piece => CylinderGapMm(piece, sample));
        var tipGapMm = hand.Fingertips.Select(tip => Gap(tip.position)).ToArray();
        var closestSurfaceMm = new float[hand.Fingertips.Length];
        var depthMm = new float[hand.Fingertips.Length];
        for (int digit = 0; digit < hand.Fingertips.Length; digit++)
        {
            var segmentGaps = hand.SampleDigitSurface(digit).Select(Gap).ToArray();
            closestSurfaceMm[digit] = segmentGaps.Min(gap => Mathf.Abs(gap));
            depthMm[digit] = Mathf.Max(0f, -segmentGaps.Min());
        }

        Require(closestSurfaceMm[4] < 5f && closestSurfaceMm.Take(4).Count(gap => gap < 5f) >= 2 &&
            depthMm.All(depth => depth < 3f),
            $"{hand.Name} thumb and at least two fingers reach the jar within 5 mm, with skin penetration below 3 mm. " +
            $"Closest surface mm [{FormatValues(closestSurfaceMm)}]; penetration mm [{FormatValues(depthMm)}]; " +
            $"signed tips mm [{FormatValues(tipGapMm)}].");
        return new { tipGapMm, closestSurfaceMm, depthMm };
    }

    static float CylinderGapMm(MeshFilter piece, Vector3 sample)
    {
        var extents = piece.sharedMesh.bounds.extents;
        var local = piece.transform.InverseTransformPoint(sample) - piece.sharedMesh.bounds.center;
        var scale = piece.transform.lossyScale;
        float normalizedRadius = new Vector2(local.x / extents.x, local.z / extents.z).magnitude;
        float radial = (normalizedRadius - 1f) * Mathf.Min(extents.x * scale.x, extents.z * scale.z);
        float axial = (Mathf.Abs(local.y) - extents.y) * scale.y;
        var outside = new Vector2(Mathf.Max(radial, 0f), Mathf.Max(axial, 0f));
        return 1000f * (outside.magnitude + Mathf.Min(Mathf.Max(radial, axial), 0f));
    }

    static string FormatValues(IEnumerable<float> values) => string.Join(", ", values.Select(value => value.ToString("F1")));

    static void CheckHandMaterial(Material material, string side)
    {
        const string materialPath = "Assets/Samples/XR Hands/1.8.1/HandVisualizer/Materials/HandsDefaultMaterial.mat";
        Require(material && AssetDatabase.GetAssetPath(material) == materialPath &&
            material.shader && material.shader.name == "Universal Render Pipeline/Lit",
            side + " hand uses Unity's original XR Hands transparent material.");
        Require(material.shader.isSupported && !ShaderUtil.ShaderHasError(material.shader),
            side + " official hand shader is supported and has no compilation errors.");
        float alpha = material.GetColor("_BaseColor").a;
        Require(material.GetFloat("_Surface") == 1f && material.renderQueue >= 3000 &&
            material.GetFloat("_ZWrite") == 0f && alpha > 0f && alpha < 1f,
            side + " official material keeps its original semitransparent settings.");
    }

    static async Task VerifyPoke(TestHand hand, XRSimpleInteractable button, XRPokeFilter filter, Renderer indicator,
        Camera camera, string capturePath)
    {
        var point = hand.Poker.GetAttachTransform(button);
        var target = button.GetAttachTransform(hand.Poker);
        var axis = filter.pokeConfiguration.Value.pokeDirection switch
        {
            PokeAxis.X => target.right,
            PokeAxis.Y => target.up,
            PokeAxis.Z => target.forward,
            PokeAxis.NegativeX => -target.right,
            PokeAxis.NegativeY => -target.up,
            PokeAxis.NegativeZ => -target.forward,
            _ => throw new InvalidOperationException("The test button needs a poke direction.")
        };
        var rotationUp = Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > .9f ? Vector3.forward : Vector3.up;
        var rotation = Quaternion.LookRotation(axis, rotationUp);
        var center = filter.pokeCollider.bounds.center;
        var outside = filter.pokeCollider.ClosestPoint(center - axis * .35f);
        int presses = 0;
        void CountPress(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs args)
        {
            if (ReferenceEquals(args.interactorObject, hand.Poker))
                presses++;
        }

        button.selectEntered.AddListener(CountPress);
        try
        {
            // Approach with a curled finger first to verify the poke guard.
            hand.SetPose(outside + .20f * Vector3.down - .20f * axis, rotation, grip: .66f);
            await SettlePose();
            await hand.PlacePoint(point, outside - axis * .075f, rotation, grip: .66f);
            await hand.PlacePoint(point, outside - axis * .025f, rotation, grip: .66f);
            for (int step = 1; step <= 14; step++)
            {
                await hand.PlacePoint(point, Vector3.Lerp(outside - axis * .025f, center + axis * .012f, step / 14f),
                    rotation, grip: .66f);
            }
            Require(presses == 0 && !indicator.enabled, hand.Name + " a curled finger does not press the button accidentally.");

            await hand.PlacePoint(point, outside - axis * .11f, rotation, grip: .66f);
            await hand.PlacePoint(point, outside - axis * .075f, rotation);
            Require(presses == 0 && !button.isSelected && !indicator.enabled,
                hand.Name + " fingertip starts clear of the button and the indicator is off.");
            for (int step = 0; step <= 28 && presses == 0; step++)
            {
                await hand.PlacePoint(point, Vector3.Lerp(outside - axis * .025f, center + axis * .012f, step / 28f),
                    rotation);
            }

            Require(presses == 1 && hand.Poker.IsSelecting(button) && indicator.enabled,
                hand.Name + " fingertip physically presses the button with zero grip and trigger.");
            if (capturePath != null)
            {
                // Look down at the real pressed button from the player's current eye position.
                // Only the capture view changes; the simulated hand and interaction stay untouched.
                Quaternion previousRotation = camera.transform.rotation;
                try
                {
                    camera.transform.LookAt(center + Vector3.up * .025f, Vector3.up);
                    Capture(camera, capturePath);
                }
                finally
                {
                    camera.transform.rotation = previousRotation;
                }
            }
            await hand.PlacePoint(point, outside - axis * .09f, rotation);
            await Until(() => !button.isSelected && !indicator.enabled,
                hand.Name + " fingertip releases the button and turns the indicator off when withdrawn.");
            await Frames(5);
            Require(presses == 1 && !indicator.enabled, hand.Name + " withdrawing does not cause another press.");
        }
        finally
        {
            button.selectEntered.RemoveListener(CountPress);
        }
    }

    static async Task VerifyTeleportCancel(TestHand hand, XRGrabInteractable prop, XROrigin rig)
    {
        var teleport = hand.Controller.GetComponentsInChildren<XRRayInteractor>(true)
            .Single(ray => ray.name == "Teleport Interactor");
        var palm = ((SphereInteractionCaster)hand.Grabber.nearInteractionCaster).castOrigin;
        var center = prop.colliders.First().bounds.center;
        var rotation = Quaternion.Euler(-12f, 0f, 0f);
        await hand.PlacePoint(palm, center, rotation);
        await Until(() => hand.Grabber.IsHovering(prop), "Right palm near prop before selecting teleport.");
        await hand.PlacePoint(palm, center, rotation, stick: Vector2.up);
        await Until(() => teleport.isActiveAndEnabled, "Right stick forward starts aiming.");
        await hand.PlacePoint(palm, center, rotation, grip: .33f, stick: Vector2.up);
        await SettlePose();
        Require(teleport.isActiveAndEnabled && !prop.isSelected && hand.DigitCurlAngles().All(angle => angle > 8f),
            "Partial grip animates five fingers while the teleport aim stays active.");
        var provider = rig.GetComponentInChildren<TeleportationProvider>();
        bool teleportStarted = false;
        void OnTeleportStarted(LocomotionProvider _) => teleportStarted = true;
        provider.locomotionStarted += OnTeleportStarted;
        try
        {
            await hand.PlacePoint(palm, center, rotation, grip: 1f, stick: Vector2.up);
            await Until(() => !teleport.isActiveAndEnabled, "Grip cancels teleport aim.");
            await Frames(4);
            Require(!prop.isSelected, "Cancel grip does not pick up the nearby prop.");
            Require(!teleportStarted, "Cancel grip does not start teleport locomotion.");
        }
        finally
        {
            provider.locomotionStarted -= OnTeleportStarted;
        }

        await hand.PlacePoint(palm, center, rotation);
        await hand.PlacePoint(palm, center, rotation, grip: 1f);
        await Until(() => hand.Grabber.IsSelecting(prop), "A new grip after cancellation can grab normally.");
        await hand.PlacePoint(palm, center, rotation);
        await Until(() => !prop.isSelected, "Post-cancellation grab can release.");
    }

    sealed class TestHand
    {
        public static readonly string[] DigitNames = { "Index", "Middle", "Ring", "Little", "Thumb" };
        readonly UnityEngine.InputSystem.Utilities.InternedString usage;
        readonly Transform visual;
        readonly Transform[][] fingerJoints;
        readonly Quaternion[][] restingRotations;
        readonly Transform palm;
        readonly SkinnedMeshRenderer skin;
        readonly int[] vertexDigits;
        readonly Pose calibratedLocalPose;
        XRSimulatedController device;
        XRSimulatedControllerState pendingState;
        bool hasPendingState;

        public string Name { get; }
        public Transform Controller { get; }
        public NearFarInteractor Grabber { get; }
        public XRPokeInteractor Poker { get; }
        public Transform JarGrip { get; }
        public Transform[] Fingertips { get; }
        public Pose HandFrame => new Pose(visual.position, visual.rotation);

        public TestHand(XROrigin rig, string side, UnityEngine.InputSystem.Utilities.InternedString usage)
        {
            Name = side;
            this.usage = usage;
            Controller = rig.GetComponentsInChildren<TrackedPoseDriver>(true)
                .Single(driver => driver.name == side + " Controller").transform;
            visual = Controller.Find("Unity Official Hand " + side);
            Require(visual != null, side + " official hand is a direct child of the tracked controller.");
            calibratedLocalPose = new Pose(visual.localPosition, visual.localRotation);
            skin = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
            string source = AssetDatabase.GetAssetPath(skin.sharedMesh);
            Require(source == $"Assets/Samples/XR Hands/1.8.1/HandVisualizer/Models/{side}Hand.fbx",
                side + " uses Unity's unmodified official hand mesh and skinning.");
            Require(skin.sharedMaterials.Length > 0, side + " official mesh has a material.");
            foreach (Material material in skin.sharedMaterials)
                CheckHandMaterial(material, side);
            var bones = visual.GetComponentsInChildren<Transform>(true);
            string prefix = side == "Left" ? "L_" : "R_";
            Transform Bone(string suffix) => bones.Single(item => item.name == prefix + suffix);
            vertexDigits = skin.sharedMesh.boneWeights.Select(weight =>
            {
                int bone = weight.boneIndex0;
                float largest = weight.weight0;
                if (weight.weight1 > largest) { largest = weight.weight1; bone = weight.boneIndex1; }
                if (weight.weight2 > largest) { largest = weight.weight2; bone = weight.boneIndex2; }
                if (weight.weight3 > largest) { bone = weight.boneIndex3; }
                string boneName = skin.bones[bone].name;
                // Metacarpals belong to the palm rather than the gripping finger surface.
                return Array.FindIndex(DigitNames, digit => boneName.StartsWith(prefix + digit) &&
                    (!boneName.EndsWith("Metacarpal") || digit == "Thumb"));
            }).ToArray();
            palm = visual.Find("Palm");
            JarGrip = visual.Find("Jar Grip");
            Require(JarGrip != null, side + " hand has a fitted hold anchor for the jar.");
            fingerJoints = new Transform[DigitNames.Length][];
            Fingertips = new Transform[DigitNames.Length];
            for (int digit = 0; digit < DigitNames.Length; digit++)
            {
                string name = DigitNames[digit];
                var proximal = Bone(name + (name == "Thumb" ? "Metacarpal" : "Proximal"));
                var middle = Bone(name + (name == "Thumb" ? "Proximal" : "Intermediate"));
                var distal = Bone(name + "Distal");
                var tip = Bone(name + "Tip");
                Require(skin.bones.Contains(proximal) && skin.bones.Contains(middle) && skin.bones.Contains(distal) &&
                    vertexDigits.Count(index => index == digit) > 8,
                    $"{side} {name} has three official skinning joints and visible weighted vertices.");
                fingerJoints[digit] = new[] { proximal, middle, distal };
                Fingertips[digit] = tip;
            }

            restingRotations = fingerJoints.Select(joints => joints.Select(joint => joint.localRotation).ToArray()).ToArray();
            Grabber = Controller.GetComponentsInChildren<NearFarInteractor>(true).Single();
            Poker = Controller.GetComponentsInChildren<XRPokeInteractor>(true).Single();
            Require(Poker.attachTransform == Fingertips[0], side + " poke interactor attaches to the animated index fingertip.");
            Require(Controller.Find("Paper Hand " + side) == null && Controller.Find("Folded Paper Hand " + side) == null,
                side + " former flat and folded hands were replaced.");
            Require(Grabber.nearInteractionCaster is SphereInteractionCaster caster && caster.castOrigin == palm,
                side + " hand uses the animated palm as its near sphere caster origin.");
            Require(Grabber.enableNearCasting && Grabber.selectInput.inputActionReferencePerformed?.action != null &&
                Grabber.selectInput.inputActionReferenceValue?.action != null,
                side + " hand retains XRI select and analog grip inputs.");
        }

        public void AddDevice()
        {
            device = InputSystem.AddDevice<XRSimulatedController>();
            InputSystem.SetDeviceUsage(device, usage);
            InputSystem.onBeforeUpdate += QueueControllerState;
        }

        public void RemoveDevice()
        {
            InputSystem.onBeforeUpdate -= QueueControllerState;
            hasPendingState = false;
            if (device != null && device.added)
                InputSystem.RemoveDevice(device);
        }

        public void SetPose(Vector3 position, Quaternion rotation, float grip = 0f, Vector2 stick = default)
        {
            pendingState = new XRSimulatedControllerState
            {
                isTracked = true,
                trackingState = 3,
                devicePosition = Controller.parent.InverseTransformPoint(position),
                deviceRotation = Quaternion.Inverse(Controller.parent.rotation) * rotation,
                grip = grip,
                primary2DAxis = stick
            }.WithButton(ControllerButton.GripButton, grip >= .75f);
            hasPendingState = true;
        }

        void QueueControllerState()
        {
            // The simulated XR device also updates before rendering. Queue button
            // transitions in Dynamic so XRI's State Change reader sees them that frame.
            if (!hasPendingState || InputState.currentUpdateType != InputUpdateType.Dynamic)
                return;

            InputSystem.QueueStateEvent(device, pendingState);
            hasPendingState = false;
        }

        public async Task PlacePoint(Transform point, Vector3 target, Quaternion rotation, float grip = 0f,
            Vector2 stick = default)
        {
            for (int attempt = 0; attempt < 24; attempt++)
            {
                Vector3 delta = target - point.position;
                float gain = delta.sqrMagnitude < .0025f ? .7f : .95f;
                SetPose(Controller.position + gain * delta, rotation, grip, stick);
                await Frames(2);
                if (Vector3.Distance(target, point.position) < .0012f)
                    return;
            }

            float errorMm = Vector3.Distance(target, point.position) * 1000f;
            Require(errorMm < 2.5f, $"{Name} simulated controller could not place {point.name} near the requested point ({errorMm:F1} mm).");
        }

        public void CheckTrackedPose(Vector3 position, Quaternion rotation)
        {
            float positionErrorMm = Vector3.Distance(Controller.position, position) * 1000f;
            float rotationErrorDegrees = Quaternion.Angle(Controller.rotation, rotation);
            float offsetMm = Vector3.Distance(visual.position, Controller.position) * 1000f;
            Require(Controller.gameObject.activeInHierarchy && visual.gameObject.activeInHierarchy &&
                skin.enabled && skin.gameObject.activeInHierarchy && positionErrorMm < 8f && rotationErrorDegrees < 2f && offsetMm < 120f,
                $"{Name} raw controller tracks both pose axes and the hand stays anchored to its position " +
                $"(position error {positionErrorMm:F1} mm, rotation error {rotationErrorDegrees:F1} degrees, visual offset {offsetMm:F1} mm).");
        }

        public object CheckNaturalTracking(Transform camera, string phase)
        {
            float angleError = Quaternion.Angle(visual.localRotation, calibratedLocalPose.rotation);
            float offsetErrorMm = Vector3.Distance(visual.localPosition, calibratedLocalPose.position) * 1000f;
            var towardViewer = (camera.position - palm.position).normalized;
            float facingDot = Vector3.Dot(-visual.up, towardViewer);
            Require(angleError < .1f && offsetErrorMm < .1f,
                $"{Name} hand keeps its calibrated controller-local pose during {phase}; " +
                $"error {angleError:F3} degrees, {offsetErrorMm:F3} mm.");
            return new { hand = Name, phase, angleError, offsetErrorMm, facingDot };
        }

        public void CheckWristInfluence(Pose previous)
        {
            float angle = Quaternion.Angle(visual.rotation, previous.rotation);
            Require(angle > 25f,
                $"{Name} isolated wrist rotation visibly rotates the hand ({angle:F1} degrees).");
        }

        public Vector3 HandLocalPoint(Vector3 worldPoint) => visual.InverseTransformPoint(worldPoint);

        public float[] DigitCurlAngles()
        {
            var result = new float[fingerJoints.Length];
            for (int digit = 0; digit < fingerJoints.Length; digit++)
            for (int joint = 0; joint < fingerJoints[digit].Length; joint++)
                result[digit] += Quaternion.Angle(restingRotations[digit][joint], fingerJoints[digit][joint].localRotation);
            return result;
        }

        public Vector3[] BakedWorldVertices()
        {
            var baked = new Mesh();
            try
            {
                skin.BakeMesh(baked);
                return baked.vertices.Select(vertex => skin.transform.TransformPoint(vertex)).ToArray();
            }
            finally { Object.Destroy(baked); }
        }

        public IEnumerable<Vector3> SampleDigitSurface(int digit)
        {
            var vertices = BakedWorldVertices();
            for (int index = 0; index < vertices.Length; index++)
                if (vertexDigits[index] == digit)
                    yield return vertices[index];
            var triangles = skin.sharedMesh.triangles;
            for (int index = 0; index < triangles.Length; index += 3)
            {
                int a = triangles[index], b = triangles[index + 1], c = triangles[index + 2];
                if (vertexDigits[a] == digit && vertexDigits[b] == digit && vertexDigits[c] == digit)
                    yield return (vertices[a] + vertices[b] + vertices[c]) / 3f;
            }
        }

        public object CheckSideThickness()
        {
            var vertices = BakedWorldVertices();
            var palmVertices = vertices.Where((vertex, index) => vertexDigits[index] == -1)
                .Select(visual.InverseTransformPoint).ToArray();
            Require(palmVertices.Length > 20, Name + " official hand has rendered palm skin.");
            float palmDepthMm = (palmVertices.Max(point => point.y) - palmVertices.Min(point => point.y)) * 1000f;
            float[] digitDepthsMm = Enumerable.Range(0, fingerJoints.Length).Select(digit =>
            {
                var proximal = fingerJoints[digit][0];
                var crossSection = vertices.Where((vertex, index) => vertexDigits[index] == digit)
                    .Select(proximal.InverseTransformPoint).Where(point => point.z > .005f && point.z < .02f).ToArray();
                Require(crossSection.Length >= 3, $"{Name} {DigitNames[digit]} has a measurable proximal section.");
                return 1000f * Mathf.Min(crossSection.Max(point => point.x) - crossSection.Min(point => point.x),
                    crossSection.Max(point => point.y) - crossSection.Min(point => point.y));
            }).ToArray();
            Require(palmDepthMm >= 15f && digitDepthsMm.All(depth => depth >= 6f),
                $"{Name} palm and all five digits have solid side thickness. " +
                $"Palm depth {palmDepthMm:F1} mm, digit cross-sections [{FormatValues(digitDepthsMm)}] mm.");
            return new { palmDepthMm, digitDepthsMm };
        }
    }

    static async Task Frames(int count)
    {
        int end = Time.frameCount + count;
        await Until(() => Time.frameCount >= end, "Play Mode advances frames.");
    }

    static async Task Until(Func<bool> ready, string requirement)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!ready() && DateTime.UtcNow < deadline)
            await Task.Delay(12);
        Require(ready(), requirement);
    }

    static void Require(bool condition, string requirement)
    {
        if (!condition)
            throw new InvalidOperationException(requirement);
    }

    static void Write(object report)
    {
        var json = JsonConvert.SerializeObject(report, Formatting.Indented);
        var path = Path.GetFullPath(ArgumentAfter("-paperHandsReport") ?? DefaultResultPath);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, json);
        Debug.Log(json);
    }

    static string CaptureVariantPath(string path, string suffix)
    {
        var fullPath = Path.GetFullPath(path);
        return Path.Combine(Path.GetDirectoryName(fullPath), Path.GetFileNameWithoutExtension(fullPath) + "-" + suffix + ".png");
    }

    static void Capture(Camera camera, string path)
    {
        const int width = 1440;
        const int height = 810;
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        var previousAspect = camera.aspect;
        var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.aspect = (float)width / height;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            var parent = Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(parent);
            File.WriteAllBytes(path, pixels.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previousTarget;
            camera.aspect = previousAspect;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(pixels);
        }
    }
}
