using System;
using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace BabelBlockout
{
    // A camera-centred shell covers both XR eyes and survives the scene swap.
    public sealed class PortalSceneTransition : MonoBehaviour
    {
        public static bool IsActive { get; private set; }
        public float Opacity { get; private set; }
        Material material;
        Transform shell;
        Transform viewer;
        readonly List<Behaviour> suspendedMovement = new List<Behaviour>();
        readonly List<XRInputValueReader<Vector2>> arrivalInputs = new List<XRInputValueReader<Vector2>>();
        readonly List<InputAction> enabledArrivalActions = new List<InputAction>();
        readonly List<XRInputValueReader<float>> simulatorTranslationInputs = new List<XRInputValueReader<float>>();
        readonly Dictionary<XRInteractionSimulator, float> simulatorMovement = new Dictionary<XRInteractionSimulator, float>();
        bool waitForKeyboardMovement;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => IsActive = false;

        public static void Begin(string scene, Transform camera, Shader shader, float fadeOut, float fadeIn,
            Action onFailure, string arrivalId = null)
        {
            if (IsActive)
            {
                onFailure?.Invoke();
                return;
            }
            var go = new GameObject("Portal transition | fade across scenes");
            DontDestroyOnLoad(go);
            var transition = go.AddComponent<PortalSceneTransition>();
            IsActive = true;
            transition.viewer = camera;
            if (shader != null)
            {
                transition.material = new Material(shader);
                var globe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                globe.name = "Stereo fade shell";
                var collider = globe.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                globe.transform.SetParent(go.transform, false);
                var renderer = globe.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = transition.material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                transition.shell = globe.transform;
            }
            transition.SetOpacity(0f);
            transition.FollowCamera();
            transition.StartCoroutine(transition.Load(scene, fadeOut, fadeIn, onFailure, arrivalId));
        }

        void OnEnable()
        {
            Application.onBeforeRender += FollowCamera;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        void OnDisable()
        {
            Application.onBeforeRender -= FollowCamera;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            RestoreDestinationMovement();
        }
        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            viewer = null;
            FindViewer();
            SuspendDestinationMovement();
            FollowCamera();
        }
        void SuspendMovement(Behaviour behaviour)
        {
            if (behaviour == null || !behaviour.enabled) return;
            suspendedMovement.Add(behaviour);
            behaviour.enabled = false;
        }

        void SuspendDestinationMovement()
        {
            if (viewer == null) return;
            // The editor's WASD/FPS mode moves the simulated HMD itself and
            // bypasses locomotion providers. Pause translation, not tracking or
            // rotation, and require those keys to be released as well.
            foreach (var simulator in FindObjectsByType<XRInteractionSimulator>())
            {
                if (!simulator.isActiveAndEnabled || simulatorMovement.ContainsKey(simulator)) continue;
                var walking = viewer.GetComponentInParent<EditorSimulatorWalking>();
                simulatorMovement.Add(simulator, walking != null
                    ? walking.GetTranslationMultiplier(simulator) : simulator.bodyTranslateMultiplier);
                simulator.bodyTranslateMultiplier = 0f;
                WatchSimulatorTranslation(simulator.translateXInput);
                WatchSimulatorTranslation(simulator.translateYInput);
                WatchSimulatorTranslation(simulator.translateZInput);
                WatchArrivalInput(simulator.mouseScrollInput);
            }
            var origin = viewer.GetComponentInParent<XROrigin>();
            if (origin != null)
            {
                // sceneLoaded runs before the destination's first Update. Keep
                // held movement/turn/teleport input from moving the saved spawn
                // behind the fade; tracked head motion remains enabled.
                foreach (var provider in origin.GetComponentsInChildren<LocomotionProvider>(true))
                {
                    if (!provider.enabled) continue;
                    SuspendMovement(provider);
                    if (provider is ContinuousMoveProvider move)
                    {
                        WatchArrivalInput(move.leftHandMoveInput);
                        WatchArrivalInput(move.rightHandMoveInput);
                    }
                    else if (provider is ContinuousTurnProvider turn)
                    {
                        WatchArrivalInput(turn.leftHandTurnInput);
                        WatchArrivalInput(turn.rightHandTurnInput);
                    }
                    else if (provider is SnapTurnProvider snap)
                    {
                        WatchArrivalInput(snap.leftHandTurnInput);
                        WatchArrivalInput(snap.rightHandTurnInput);
                    }
                }
                SuspendMovement(origin.GetComponentInChildren<XRBodyTransformer>(true));
            }
            else
            {
                var fly = viewer.GetComponentInParent<MuseumFlythrough>();
                waitForKeyboardMovement |= fly != null && fly.enabled;
                SuspendMovement(fly);
            }
        }

        void WatchArrivalInput(XRInputValueReader<Vector2> input)
        {
            if (input == null || arrivalInputs.Contains(input)) return;
            arrivalInputs.Add(input);
            WatchArrivalAction(input);
        }

        void WatchSimulatorTranslation(XRInputValueReader<float> input)
        {
            if (input == null || simulatorTranslationInputs.Contains(input)) return;
            simulatorTranslationInputs.Add(input);
            WatchArrivalAction(input);
        }

        void WatchArrivalAction(XRInputValueReader input)
        {
            // Disabling a provider also disables its embedded actions. Keep
            // those readable while waiting for release, without moving the rig.
            if (input.inputSourceMode == XRInputValueReader.InputSourceMode.InputAction &&
                input.inputAction != null && !input.inputAction.enabled)
            {
                input.inputAction.Enable();
                enabledArrivalActions.Add(input.inputAction);
            }
        }

        bool HasHeldArrivalInput()
        {
            foreach (var input in arrivalInputs)
                if (input.ReadValue().sqrMagnitude > .0001f) return true;
            foreach (var input in simulatorTranslationInputs)
                if (Mathf.Abs(input.ReadValue()) > .01f) return true;
            var keys = Keyboard.current;
            return waitForKeyboardMovement && keys != null &&
                (keys.wKey.isPressed || keys.aKey.isPressed || keys.sKey.isPressed || keys.dKey.isPressed ||
                 keys.upArrowKey.isPressed || keys.leftArrowKey.isPressed || keys.downArrowKey.isPressed ||
                 keys.rightArrowKey.isPressed || keys.qKey.isPressed || keys.eKey.isPressed);
        }

        IEnumerator WaitForMovementRelease()
        {
            float neutralSince = -1f;
            while (true)
            {
                if (HasHeldArrivalInput()) neutralSince = -1f;
                else if (neutralSince < 0f) neutralSince = Time.realtimeSinceStartup;
                else if (Time.realtimeSinceStartup - neutralSince >= .05f) yield break;
                yield return null;
            }
        }

        void RestoreDestinationMovement()
        {
            foreach (var action in enabledArrivalActions) action.Disable();
            enabledArrivalActions.Clear();
            arrivalInputs.Clear();
            simulatorTranslationInputs.Clear();
            foreach (var paused in simulatorMovement)
                if (paused.Key != null) paused.Key.bodyTranslateMultiplier = paused.Value;
            simulatorMovement.Clear();
            waitForKeyboardMovement = false;
            foreach (var behaviour in suspendedMovement)
                if (behaviour != null) behaviour.enabled = true;
            suspendedMovement.Clear();
        }
        void FindViewer()
        {
            var camera = Camera.main;
            if (camera != null) viewer = camera.transform;
            else
            {
                var origin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
                if (origin != null && origin.Camera != null) viewer = origin.Camera.transform;
            }
        }
        void LateUpdate() => FollowCamera();

        void FollowCamera()
        {
            if (shell == null || viewer == null) return;
            shell.position = viewer.position;
            var camera = viewer.GetComponent<Camera>();
            // A generous radius leaves room for IPD and near clipping in both eyes.
            float radius = camera != null ? Mathf.Max(.5f, camera.nearClipPlane * 3f) : .5f;
            shell.localScale = Vector3.one * radius * 2f;
        }

        void SetOpacity(float value)
        {
            Opacity = value;
            if (material != null) material.SetColor("_BaseColor", new Color(.006f, .012f, .025f, value));
        }

        IEnumerator Fade(float from, float to, float duration)
        {
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < duration)
            {
                SetOpacity(Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1,
                    (Time.realtimeSinceStartup - start) / Mathf.Max(.01f, duration))));
                yield return null;
            }
            SetOpacity(to);
        }

        IEnumerator Load(string scene, float fadeOut, float fadeIn, Action onFailure, string arrivalId)
        {
            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single); }
            catch (Exception error) { Debug.LogException(error); }
            if (operation == null)
            {
                onFailure?.Invoke();
                Destroy(gameObject);
                yield break;
            }
            operation.allowSceneActivation = false;
            yield return Fade(0f, 1f, fadeOut);
            while (operation.progress < .9f) yield return null;
            operation.allowSceneActivation = true;
            while (!operation.isDone) yield return null;
            viewer = null;
            float deadline = Time.realtimeSinceStartup + 5f;
            while (viewer == null && Time.realtimeSinceStartup < deadline)
            {
                FindViewer();
                yield return null;
            }
            SuspendDestinationMovement();
            FollowCamera();
            yield return new WaitForSecondsRealtime(.12f); // Cover the first destination frames.
            // Wait for tracked poses to reach the new camera, then compensate
            // for the head's real tracking-space offset before showing arrival.
            PlaceArrival(arrivalId);
            FollowCamera();
            yield return Fade(1f, 0f, fadeIn);
            // Finishing the fade must not reuse the held input that brought the
            // player into the painting. Require neutral before the next move.
            yield return WaitForMovementRelease();
            RestoreDestinationMovement();
            Destroy(gameObject);
        }

        void PlaceArrival(string arrivalId)
        {
            if (viewer == null) return;
            PortalArrivalPoint defaultPoint = null;
            foreach (var point in FindObjectsByType<PortalArrivalPoint>())
            {
                if (point.gameObject.scene != viewer.gameObject.scene) continue;
                if (string.IsNullOrEmpty(point.arrivalId)) defaultPoint ??= point;
                else if (point.arrivalId == arrivalId && point.PlaceViewer(viewer)) return;
            }
            if (!string.IsNullOrEmpty(arrivalId))
                Debug.LogWarning("Portal arrival '" + arrivalId + "' was unavailable. Using the scene's default arrival.");
            if (defaultPoint != null) defaultPoint.PlaceViewer(viewer);
        }

        void OnDestroy()
        {
            IsActive = false;
            RestoreDestinationMovement();
            if (material != null) Destroy(material);
        }
    }
}
