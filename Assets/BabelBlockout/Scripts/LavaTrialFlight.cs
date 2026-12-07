using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace BabelBlockout
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XROrigin), typeof(CharacterController))]
    [DefaultExecutionOrder(-29999)] // Before the simulator, after EditorSimulatorWalking.
    public sealed class LavaTrialFlight : MonoBehaviour
    {
        [SerializeField] PortalArrivalPoint entrance;
        [SerializeField] BoxCollider entryPlatform;
        [SerializeField] Shader fadeShader;
        [SerializeField] float respawnHeight = -1.15f;
        [SerializeField, Min(.01f)] float leapSpeed = 6f;
        [SerializeField, Min(.01f)] float gravity = 14f;
        [SerializeField, Min(1f)] float airborneSpeedMultiplier = 2.35f;
        [SerializeField, Min(.01f)] float glideTime = .55f;
        [SerializeField, Min(.01f)] float glideSinkSpeed = 1.35f;

        public bool IsGrounded => GroundCollider != null;
        public bool IsGliding { get; private set; }
        public bool IsResetting { get; private set; }
        public float RemainingGlide { get; private set; }
        public float VerticalVelocity { get; private set; }
        public int JumpCount { get; private set; }
        public int ResetCount { get; private set; }
        public Collider GroundCollider { get; private set; }
        public LavaMovingPlatform StandingPlatform { get; private set; }

        LavaBody.LavaBodyJump bodyJump;
        bool BodyMode => bodyJump != null && bodyJump.isActiveAndEnabled;
        public bool BodyWalkEnabled { get; set; }

        XROrigin origin;
        CharacterController body;
        ContinuousMoveProvider move;
        XROriginMovement originalMovement;
        WalkMovement walkMovement;
        InputAction flightButton;
        bool wasPressed;
        bool waitForFlightRelease = true;
        bool jumpRequested;
        bool glideRequested;
        bool leaping;
        float walkingStepOffset;
        XRInteractionSimulator simulator;
        float simulatorTranslation;
        bool simulatorTranslationPaused;
        XRInputButtonReader simulatorQuickAction;
        readonly XRInputButtonReader unusedQuickAction = new XRInputButtonReader(inputSourceMode: XRInputButtonReader.InputSourceMode.Unused);
        GameObject fadeShell;
        Material fadeMaterial;
        readonly List<LocomotionProvider> pausedProviders = new List<LocomotionProvider>();
        readonly List<XRInputValueReader<Vector2>> pausedInputs = new List<XRInputValueReader<Vector2>>();
        readonly List<InputAction> resumedReaders = new List<InputAction>();
        Coroutine reset;

        // Collect the provider's own movement in reference-frame order. The controller
        // applies it once at the end of the frame together with vertical and platform motion.
        sealed class WalkMovement : XROriginMovement
        {
            public Vector3 Delta { get; private set; }
            public override void Apply(XRMovableBody body) => Delta += motion;

            public Vector3 TakeDelta()
            {
                var delta = Delta;
                Delta = Vector3.zero;
                return delta;
            }
        }

        public void Configure(PortalArrivalPoint arrival, BoxCollider platform, Shader shader)
        {
            entrance = arrival;
            entryPlatform = platform;
            fadeShader = shader;
        }

        public void RequestJump()
        {
            if (!BodyMode && isActiveAndEnabled && IsGrounded && !IsResetting && !PortalSceneTransition.IsActive && !waitForFlightRelease)
                jumpRequested = true;
        }

        public void SetGlide(bool held) => glideRequested = !BodyMode && held;

        void Awake()
        {
            bodyJump = GetComponent<LavaBody.LavaBodyJump>();
            origin = GetComponent<XROrigin>();
            body = GetComponent<CharacterController>();
            move = GetComponentInChildren<ContinuousMoveProvider>(true);
            walkingStepOffset = body.stepOffset;
            flightButton = new InputAction("A1 leap and glide", InputActionType.Button);
            flightButton.AddBinding("<XRController>{RightHand}/primaryButton");
            if (Application.isEditor) flightButton.AddBinding("<Keyboard>/space");
        }

        void OnEnable()
        {
            originalMovement = move.transformation;
            walkMovement = new WalkMovement();
            move.transformation = walkMovement;
            flightButton.Enable();
            waitForFlightRelease = true;
        }

        void OnDisable()
        {
            if (reset != null) StopCoroutine(reset);
            reset = null;
            RestoreLocomotion();
            ClearFlight();
            glideRequested = false;
            IsResetting = false;
            flightButton.Disable();
            if (move != null && move.transformation == walkMovement) move.transformation = originalMovement;
            if (body != null) body.stepOffset = walkingStepOffset;
            RestoreSimulator();
            if (fadeShell != null) fadeShell.SetActive(false);
        }

        void OnDestroy()
        {
            flightButton?.Dispose();
            if (fadeMaterial != null) Destroy(fadeMaterial);
            if (fadeShell != null) Destroy(fadeShell);
        }

        void Update()
        {
            if (!Application.isEditor || PortalSceneTransition.IsActive) return;
            var activeSimulator = XRInteractionSimulator.instance;
            if (activeSimulator == null || !activeSimulator.isActiveAndEnabled) return;
            if (simulator != activeSimulator)
            {
                RestoreSimulator();
                simulator = activeSimulator;
                // Space is reserved for flight in A1. The simulator also uses it
                // to toggle a controller or hand quick action by default.
                simulatorQuickAction = simulator.togglePerformQuickActionInput;
                simulator.togglePerformQuickActionInput = unusedQuickAction;
            }
            // FPS translation is already routed through the Move provider. Suppress
            // direct HMD translation during the simulator's Update. Keep the saved
            // value available to EditorSimulatorWalking and scene fades between frames.
            simulatorTranslation = simulator.bodyTranslateMultiplier;
            simulator.bodyTranslateMultiplier = 0f;
            simulatorTranslationPaused = true;
        }

        void ResumeSimulatorTranslation()
        {
            if (simulatorTranslationPaused && simulator != null)
                simulator.bodyTranslateMultiplier = simulatorTranslation;
            simulatorTranslationPaused = false;
        }

        void RestoreSimulator()
        {
            ResumeSimulatorTranslation();
            if (simulator != null && simulatorQuickAction != null && simulator.togglePerformQuickActionInput == unusedQuickAction)
                simulator.togglePerformQuickActionInput = simulatorQuickAction;
            simulator = null;
            simulatorQuickAction = null;
        }

        void LateUpdate()
        {
            ResumeSimulatorTranslation();
            var walking = walkMovement.TakeDelta();
            bool pressed = flightButton.IsPressed();
            if (PortalSceneTransition.IsActive)
            {
                ClearFlight();
                waitForFlightRelease = true;
                return;
            }
            if (IsResetting || !body.enabled || Time.deltaTime <= 0f) return;

            if (waitForFlightRelease)
            {
                if (!pressed && !glideRequested) waitForFlightRelease = false;
            }
            else if (!BodyMode && pressed && !wasPressed) RequestJump();
            wasPressed = pressed;

            if (BodyMode) bodyJump.PreparePose();
            UpdateCapsule();
            if (FeetHeight <= respawnHeight)
            {
                reset = StartCoroutine(ResetToEntry());
                return;
            }

            if (BodyMode) AdvanceBody(Time.deltaTime, walking);
            else Advance(walking, !waitForFlightRelease && (pressed || glideRequested), Time.deltaTime);
        }

        void AdvanceBody(float dt, Vector3 walking)
        {
            var carry = StandingPlatform != null ? StandingPlatform.FrameDelta : Vector3.zero;
            // Thumbstick walking is only routed in body mode once the goal releases it.
            if (BodyWalkEnabled) { walking.y = 0; carry += walking; }
            var delta = bodyJump.Step(carry, dt);
            if (bodyJump.LaunchedThisFrame) JumpCount++;
            body.stepOffset = 0;
            body.Move(delta);
            // Resolve real geometry, never declare a target landed just because its flight timer ended.
            var ground = bodyJump.CanLand && delta.y <= .001f ? FindGround(Vector3.zero) : null;
            var surface = bodyJump.SurfaceFor(ground);
            if (surface != null) ground = surface;
            if (ground != null && bodyJump.IsFlying) bodyJump.Landed();
            GroundCollider = ground;
            StandingPlatform = ground != null ? ground.GetComponentInParent<LavaMovingPlatform>() : null;
            IsGliding = bodyJump.IsGliding;
            RemainingGlide = bodyJump.RemainingGlide;
            VerticalVelocity = bodyJump.VerticalVelocity;
        }

        // Track the capsule under the HMD the same way XRI's default body evaluator
        // does for walking, including while standing still or turning in room scale.
        void UpdateCapsule()
        {
            var head = origin.CameraInOriginSpacePos;
            float height = Mathf.Max(2f * body.radius, head.y);
            var center = new Vector3(head.x, height * .5f + body.skinWidth, head.z);
            if (!Mathf.Approximately(body.height, height)) body.height = height;
            if ((body.center - center).sqrMagnitude > .00000001f) body.center = center;
        }

        float FeetHeight => transform.TransformPoint(body.center - Vector3.up * (body.height * .5f)).y;

        void Advance(Vector3 walking, bool holdGlide, float dt)
        {
            bool wasGrounded = IsGrounded;
            Vector3 carry = StandingPlatform != null ? StandingPlatform.FrameDelta : Vector3.zero;
            if (jumpRequested && wasGrounded && FindGround(carry) != null)
            {
                VerticalVelocity = leapSpeed;
                leaping = true;
                JumpCount++;
                wasGrounded = false;
            }
            jumpRequested = false;

            float previousVelocity = VerticalVelocity;
            IsGliding = leaping && holdGlide && VerticalVelocity <= 0f && RemainingGlide > 0f;
            if (IsGliding)
            {
                RemainingGlide = Mathf.Max(0f, RemainingGlide - dt);
                VerticalVelocity = Mathf.MoveTowards(VerticalVelocity, -glideSinkSpeed, 24f * dt);
            }
            else VerticalVelocity = Mathf.Max(-12f, VerticalVelocity - gravity * dt);

            float vertical = (previousVelocity + VerticalVelocity) * .5f * dt;
            // The small downward move keeps contact while the platform descends.
            if (wasGrounded) vertical = Mathf.Min(vertical, -.04f);
            float stepOffset = wasGrounded ? Mathf.Min(walkingStepOffset, body.height) : 0f;
            if (!Mathf.Approximately(body.stepOffset, stepOffset)) body.stepOffset = stepOffset;
            if (leaping) walking *= airborneSpeedMultiplier;
            var collisions = body.Move(carry + walking + Vector3.up * vertical);

            if ((collisions & CollisionFlags.Above) != 0 && VerticalVelocity > 0f) VerticalVelocity = 0f;
            var ground = vertical < 0f && ((collisions & CollisionFlags.Below) != 0 || wasGrounded)
                ? FindGround(Vector3.zero) : null;
            GroundCollider = ground;
            StandingPlatform = ground != null ? ground.GetComponentInParent<LavaMovingPlatform>() : null;
            if (ground != null)
            {
                VerticalVelocity = 0f;
                RemainingGlide = glideTime;
                IsGliding = leaping = false;
            }
        }

        Collider FindGround(Vector3 carry)
        {
            var foot = transform.TransformPoint(body.center - Vector3.up * (body.height * .5f)) + carry;
            const float radius = .09f;
            const float probeHeight = .18f;
            if (!Physics.SphereCast(foot + Vector3.up * probeHeight, radius, Vector3.down,
                out var hit, probeHeight - radius + .055f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return null;
            return hit.normal.y >= Mathf.Cos(body.slopeLimit * Mathf.Deg2Rad) ? hit.collider : null;
        }

        void ClearFlight()
        {
            GroundCollider = null;
            StandingPlatform = null;
            VerticalVelocity = 0f;
            RemainingGlide = 0f;
            IsGliding = leaping = jumpRequested = false;
        }

        IEnumerator ResetToEntry()
        {
            IsResetting = true;
            waitForFlightRelease = true;
            ClearFlight();
            PauseLocomotion();
            EnsureFade();
            yield return Fade(0f, 1f, .16f);

            // Place the actual viewer at the entry marker and align the tracking
            // floor with the entry slab, preserving the HMD's local tracked pose.
            body.enabled = false;
            try
            {
                entrance.PlaceViewer(origin.Camera.transform);
                var position = transform.position;
                position.y = entryPlatform.bounds.max.y;
                transform.position = position;
                UpdateCapsule();
            }
            finally { body.enabled = true; }
            if (BodyMode) bodyJump.ResetTracking();
            ResetCount++;
            yield return Fade(1f, 0f, .26f);
            if (fadeShell != null) fadeShell.SetActive(false);

            float neutralSince = -1f;
            while (true)
            {
                if (HasHeldInput()) neutralSince = -1f;
                else if (neutralSince < 0f) neutralSince = Time.unscaledTime;
                else if (Time.unscaledTime - neutralSince >= .05f) break;
                yield return null;
            }
            RestoreLocomotion();
            IsResetting = false;
            reset = null;
        }

        void PauseLocomotion()
        {
            foreach (var provider in GetComponentsInChildren<LocomotionProvider>(true))
            {
                if (!provider.isActiveAndEnabled) continue;
                pausedProviders.Add(provider);
                provider.enabled = false;
                if (provider is ContinuousMoveProvider walking)
                {
                    WatchInput(walking.leftHandMoveInput);
                    WatchInput(walking.rightHandMoveInput);
                }
                else if (provider is SnapTurnProvider snap)
                {
                    WatchInput(snap.leftHandTurnInput);
                    WatchInput(snap.rightHandTurnInput);
                }
                else if (provider is ContinuousTurnProvider turn)
                {
                    WatchInput(turn.leftHandTurnInput);
                    WatchInput(turn.rightHandTurnInput);
                }
            }
        }

        void WatchInput(XRInputValueReader<Vector2> input)
        {
            if (input == null || pausedInputs.Contains(input)) return;
            pausedInputs.Add(input);
            if (input.inputSourceMode != XRInputValueReader.InputSourceMode.InputAction) return;
            var action = input.inputAction;
            if (action == null || action.enabled) return;
            action.Enable();
            resumedReaders.Add(action);
        }

        bool HasHeldInput()
        {
            if (!BodyMode && (flightButton.IsPressed() || glideRequested)) return true;
            foreach (var input in pausedInputs)
                if (input.ReadValue().sqrMagnitude > .0001f) return true;
            return simulator != null && simulator.isActiveAndEnabled &&
                (Mathf.Abs(simulator.translateXInput.ReadValue()) > .01f ||
                 Mathf.Abs(simulator.translateYInput.ReadValue()) > .01f ||
                 Mathf.Abs(simulator.translateZInput.ReadValue()) > .01f ||
                 simulator.mouseScrollInput.ReadValue().sqrMagnitude > .0001f);
        }

        void RestoreLocomotion()
        {
            foreach (var action in resumedReaders) action.Disable();
            resumedReaders.Clear();
            pausedInputs.Clear();
            foreach (var provider in pausedProviders)
                if (provider != null) provider.enabled = true;
            pausedProviders.Clear();
        }

        void EnsureFade()
        {
            if (fadeShader == null) return;
            if (fadeShell == null)
            {
                fadeMaterial = new Material(fadeShader);
                fadeShell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                fadeShell.name = "A1 fall fade";
                var collider = fadeShell.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                fadeShell.transform.SetParent(origin.Camera.transform, false);
                float radius = Mathf.Max(.5f, origin.Camera.nearClipPlane * 3f);
                fadeShell.transform.localScale = Vector3.one * (radius * 2f);
                var renderer = fadeShell.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = fadeMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            fadeShell.SetActive(true);
        }

        IEnumerator Fade(float from, float to, float duration)
        {
            float start = Time.unscaledTime;
            while (Time.unscaledTime < start + duration)
            {
                SetOpacity(Mathf.SmoothStep(from, to, (Time.unscaledTime - start) / duration));
                yield return null;
            }
            SetOpacity(to);
        }

        void SetOpacity(float opacity)
        {
            if (fadeMaterial != null) fadeMaterial.SetColor("_BaseColor", new Color(.006f, .012f, .025f, opacity));
        }
    }
}
