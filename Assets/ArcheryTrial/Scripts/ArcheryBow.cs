using System.Collections.Generic;
using BabelBlockout;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using CommonUsages = UnityEngine.XR.CommonUsages;
using XRDevice = UnityEngine.XR.InputDevice;

namespace ArcheryTrial
{
    [DisallowMultipleComponent]
    public sealed class ArcheryBow : MonoBehaviour
    {
        const float DrawPulseInterval = 0.05f;
        const float TrajectorySeconds = 1f;
        const int TrajectorySteps = 25;

        [Header("Trial")]
        public ArcheryTrialController Controller;
        public BoxCollider ShootingZone;
        public TMP_Text DrawStatus;
        public Camera PlayerCamera;

        [Header("Bow")]
        public Transform BowVisual;
        public Transform UpperStringEnd;
        public Transform LowerStringEnd;
        public Transform StringRestPoint;
        public LineRenderer BowString;
        public Transform PreviewArrow;
        [Min(0.01f)] public float PreviewArrowLength = 0.6f;
        [Min(0f)] public float GrabRadius = 0.35f;
        [Min(0f)] public float StringGrabRadius = 0.18f;
        [Min(0.01f)] public float FullPullDistance = 0.48f;
        [Range(0.01f, 1f)] public float MinimumDrawAmount = 0.16f;
        [Min(0.1f)] public float MinimumArrowSpeed = 8f;
        [Min(0.1f)] public float MaximumArrowSpeed = 17f;
        [Min(0f)] public float GravityScale = .9f;

        [Header("VR")]
        public Transform LeftHand;
        public Transform RightHand;
        public Vector3 LeftGripEulerAngles;
        public Vector3 RightGripEulerAngles;
        public LineRenderer TrajectoryLine;
        public bool ShowTrajectoryInAllRounds;

        [Header("Desktop")]
        public CharacterController DesktopBody;
        public Vector2 DesktopXLimits = new Vector2(-4.2f, 4.2f);
        public Vector2 DesktopZLimits = new Vector2(-2f, 12f);
        [Min(0f)] public float DesktopSpeed = 2.7f;
        [Min(0f)] public float LookSensitivity = 0.12f;
        [Min(0.01f)] public float DesktopDrawDuration = 0.8f;
        public Vector3 DesktopBowOffset = new Vector3(-0.38f, -0.35f, 1.05f);
        public LayerMask DesktopAimLayers = Physics.DefaultRaycastLayers;

        public bool IsUsingXR { get; private set; }
        public float DrawAmount { get; private set; }
        public Vector3 ArrowGravity => Physics.gravity * GravityScale;
        public bool IsInShootingZone => PlayerCamera != null && Contains(ShootingZone, PlayerCamera.transform.position);

        Vector3 standPosition;
        Quaternion standRotation;
        Vector3 desktopStartPosition;
        Quaternion desktopStartRotation;
        Vector3 cameraStartPosition;
        Quaternion cameraStartRotation;
        TrackedPoseDriver cameraPoseDriver;
        readonly List<LocomotionProvider> suspendedLocomotion = new List<LocomotionProvider>();
        readonly Dictionary<Renderer, bool> desktopHandRenderers = new Dictionary<Renderer, bool>();
        bool previousPoseDriverEnabled;
        bool previousDesktopBodyEnabled;
        bool desktopMode;
        bool modeInitialized;
        bool acceptsFocusInput = true;
        bool paused;
        bool portalTransitionActive;
        BowHand bowHand;
        bool drawing;
        float pullStartDistance;
        float nextDrawPulseAt;
        float desktopYaw;
        float desktopPitch;
        float desktopFallSpeed;
        int lastDrawPercent = -1;
        bool cursorLockedByBow;
        CursorLockMode previousCursorLock;
        bool previousCursorVisibility;
        XRDevice leftDevice;
        XRDevice rightDevice;
        Mouse desktopMouse;
        Keyboard desktopKeyboard;
        ButtonState leftGrip;
        ButtonState rightGrip;
        ButtonState leftTrigger;
        ButtonState rightTrigger;
        ButtonState restart;
        ButtonState desktopDraw;
        ButtonState desktopRestart;

        void Awake()
        {
            if (BowVisual != null)
            {
                standPosition = BowVisual.position;
                standRotation = BowVisual.rotation;
            }

            if (PlayerCamera != null)
            {
                Transform view = PlayerCamera.transform;
                cameraPoseDriver = PlayerCamera.GetComponent<TrackedPoseDriver>();
                cameraStartPosition = view.localPosition;
                cameraStartRotation = view.localRotation;
            }

            if (DesktopBody != null)
            {
                desktopStartPosition = DesktopBody.transform.position;
                desktopStartRotation = DesktopBody.transform.rotation;
            }

            if (BowString != null)
            {
                BowString.useWorldSpace = true;
                BowString.positionCount = 3;
            }

            RestoreBow();
        }

        void LateUpdate()
        {
            if (PlayerCamera == null || Controller == null || BowVisual == null)
                return;

            if (PortalSceneTransition.IsActive)
            {
                if (!portalTransitionActive)
                {
                    ResetInput();
                    SetCursorLook(false);
                    portalTransitionActive = true;
                }
                return;
            }
            portalTransitionActive = false;

            // A Quest can temporarily stop rendering when its proximity sensor is covered.
            bool xr = XRSettings.isDeviceActive || Application.platform == RuntimePlatform.Android;
            if (!modeInitialized || xr != IsUsingXR)
            {
                RestoreDesktop();
                ResetInput();
                IsUsingXR = xr;
                modeInitialized = true;
                if (!xr)
                    BeginDesktop();
            }

            if (!xr)
            {
                foreach (var renderer in desktopHandRenderers.Keys)
                {
                    if (renderer != null && renderer.enabled)
                        renderer.enabled = false;
                }
            }

            if (!acceptsFocusInput || paused)
                return;

            if (xr)
                UpdateVR();
            else
                UpdateDesktop();

            UpdateDrawStatus();
        }

        void UpdateVR()
        {
            XRDevice left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            XRDevice right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (!left.Equals(leftDevice))
            {
                leftGrip = default;
                leftTrigger = default;
                leftDevice = left;
                if (bowHand == BowHand.Left)
                    RestoreBow();
                else
                    CancelDraw();
            }

            if (!right.Equals(rightDevice))
            {
                rightGrip = default;
                rightTrigger = default;
                restart = default;
                rightDevice = right;
                if (bowHand == BowHand.Right)
                    RestoreBow();
                else
                    CancelDraw();
            }

            ReadHand(LeftHand, left, ref leftGrip, ref leftTrigger, out bool leftCanHold, out bool leftCanDraw);
            ReadHand(RightHand, right, ref rightGrip, ref rightTrigger, out bool rightCanHold, out bool rightCanDraw);
            if (rightCanDraw && right.TryGetFeatureValue(CommonUsages.secondaryButton, out bool restartPressed))
                restart.Read(restartPressed);
            else
                restart = default;

            XRDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!head.isValid)
                head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);

            if (!IsTracked(head, InputTrackingState.Position) || !IsInShootingZone)
            {
                RestoreBow();
                return;
            }

            if (restart.Pressed)
            {
                CancelDraw();
                Controller.RestartTrial();
            }

            UpdateVRBow(leftCanHold, rightCanHold, leftCanDraw, rightCanDraw, restart.Pressed);
        }

        static void ReadHand(Transform hand, XRDevice device, ref ButtonState grip, ref ButtonState trigger,
            out bool canHold, out bool canDraw)
        {
            bool active = hand != null && hand.gameObject.activeInHierarchy;
            canHold = active && IsTracked(device, InputTrackingState.Position | InputTrackingState.Rotation) &&
                ReadButton(device, CommonUsages.grip, CommonUsages.gripButton, ref grip);
            canDraw = active && IsTracked(device, InputTrackingState.Position) &&
                ReadButton(device, CommonUsages.trigger, CommonUsages.triggerButton, ref trigger);

            if (!canHold)
                grip = default;
            if (!canDraw)
                trigger = default;
        }

        void UpdateVRBow(bool leftCanHold, bool rightCanHold, bool leftCanDraw, bool rightCanDraw, bool restarting)
        {
            if ((bowHand == BowHand.Left && (!leftCanHold || !leftGrip.Held)) ||
                (bowHand == BowHand.Right && (!rightCanHold || !rightGrip.Held)))
                RestoreBow();

            if (bowHand == BowHand.None)
            {
                // For grips sampled on the same frame, prefer the left hand.
                if (leftCanHold && leftGrip.Pressed && InGrabRange(LeftHand))
                    bowHand = BowHand.Left;
                else if (rightCanHold && rightGrip.Pressed && InGrabRange(RightHand))
                    bowHand = BowHand.Right;
                else
                    return;
            }

            bool leftHolds = bowHand == BowHand.Left;
            Transform gripHand = leftHolds ? LeftHand : RightHand;
            Transform drawHand = leftHolds ? RightHand : LeftHand;
            XRDevice drawDevice = leftHolds ? rightDevice : leftDevice;
            ButtonState trigger = leftHolds ? rightTrigger : leftTrigger;
            Vector3 gripEulerAngles = leftHolds ? LeftGripEulerAngles : RightGripEulerAngles;
            Quaternion gripRotation = gripHand.rotation * Quaternion.Euler(gripEulerAngles);
            BowVisual.SetPositionAndRotation(gripHand.position, gripRotation);

            if (!(leftHolds ? rightCanDraw : leftCanDraw) || restarting ||
                Controller.IsComplete || Controller.IsTransitioning)
            {
                CancelDraw();
                UpdateBow(RestPoint, showArrow: false);
                return;
            }

            if (!drawing && trigger.Pressed &&
                (drawHand.position - RestPoint).sqrMagnitude <= StringGrabRadius * StringGrabRadius)
            {
                drawing = true;
                pullStartDistance = Vector3.Distance(BowVisual.position, drawHand.position);
                nextDrawPulseAt = Time.unscaledTime;
            }

            if (drawing)
            {
                Vector3 fromPullHand = BowVisual.position - drawHand.position;
                float handDistance = fromPullHand.magnitude;
                float pulledDistance = handDistance - pullStartDistance;
                if (pulledDistance > 0.025f)
                    SetBowDirection(fromPullHand / handDistance, gripRotation * Vector3.up);

                DrawAmount = Mathf.Clamp01(pulledDistance / FullPullDistance);
                if (trigger.Released)
                {
                    if (Fire())
                    {
                        Pulse(leftHolds ? leftDevice : rightDevice, 0.48f, 0.08f);
                        Pulse(drawDevice, 0.60f, 0.08f);
                    }

                    BowVisual.rotation = gripRotation;
                }
                else if (DrawAmount > 0f && Time.unscaledTime >= nextDrawPulseAt)
                {
                    Pulse(drawDevice, 0.18f * DrawAmount, 0.04f);
                    nextDrawPulseAt = Time.unscaledTime + DrawPulseInterval;
                }
            }

            UpdateBow(NockPoint, showArrow: drawing);
            UpdateTrajectory();
        }

        bool InGrabRange(Transform hand) => (hand.position - standPosition).sqrMagnitude <= GrabRadius * GrabRadius;

        static void Pulse(XRDevice device, float amplitude, float duration)
        {
            if (device.isValid && device.TryGetHapticCapabilities(out HapticCapabilities capabilities) &&
                capabilities.supportsImpulse && capabilities.numChannels > 0)
                device.SendHapticImpulse(0, amplitude, duration);
        }

        void BeginDesktop()
        {
            Transform view = PlayerCamera.transform;
            desktopYaw = view.eulerAngles.y;
            desktopPitch = Mathf.DeltaAngle(0f, view.eulerAngles.x);
            desktopFallSpeed = 0f;
            if (cameraPoseDriver != null)
            {
                previousPoseDriverEnabled = cameraPoseDriver.enabled;
                cameraPoseDriver.enabled = false;
            }

            if (DesktopBody != null)
            {
                foreach (var provider in DesktopBody.GetComponentsInChildren<LocomotionProvider>(true))
                {
                    if (!provider.enabled)
                        continue;

                    suspendedLocomotion.Add(provider);
                    provider.enabled = false;
                }

                previousDesktopBodyEnabled = DesktopBody.enabled;
                DesktopBody.enabled = true;
            }

            HideDesktopHand(LeftHand);
            HideDesktopHand(RightHand);
            desktopMode = true;
        }

        void HideDesktopHand(Transform hand)
        {
            if (hand == null)
                return;

            foreach (var renderer in hand.GetComponentsInChildren<Renderer>(true))
            {
                if (desktopHandRenderers.TryAdd(renderer, renderer.enabled))
                    renderer.enabled = false;
            }
        }

        void RestoreDesktop()
        {
            if (!desktopMode)
                return;

            SetCursorLook(false);
            if (DesktopBody != null)
            {
                DesktopBody.enabled = false;
                DesktopBody.transform.SetPositionAndRotation(desktopStartPosition, desktopStartRotation);
                DesktopBody.enabled = previousDesktopBodyEnabled;
            }

            if (PlayerCamera != null)
            {
                Transform view = PlayerCamera.transform;
                view.localPosition = cameraStartPosition;
                view.localRotation = cameraStartRotation;
            }

            if (cameraPoseDriver != null)
                cameraPoseDriver.enabled = previousPoseDriverEnabled;

            foreach (var entry in desktopHandRenderers)
            {
                if (entry.Key != null)
                    entry.Key.enabled = entry.Value;
            }

            desktopHandRenderers.Clear();

            foreach (var provider in suspendedLocomotion)
            {
                if (provider != null)
                    provider.enabled = true;
            }

            suspendedLocomotion.Clear();
            desktopMode = false;
        }

        void UpdateDesktop()
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            if (mouse != desktopMouse)
            {
                CancelDraw();
                desktopDraw = default;
                desktopMouse = mouse;
            }

            if (keyboard != desktopKeyboard)
            {
                desktopRestart = default;
                desktopKeyboard = keyboard;
            }

            bool looking = mouse != null && mouse.rightButton.isPressed;
            SetCursorLook(looking);

            Transform view = PlayerCamera.transform;
            if (looking)
            {
                Vector2 delta = mouse.delta.ReadValue() * LookSensitivity;
                desktopYaw += delta.x;
                desktopPitch = Mathf.Clamp(desktopPitch - delta.y, -75f, 75f);
                view.rotation = Quaternion.Euler(desktopPitch, desktopYaw, 0f);
            }

            if (keyboard != null)
            {
                MoveDesktop(keyboard);
                desktopRestart.Read(keyboard.rKey.isPressed);
            }

            if (mouse != null)
                desktopDraw.Read(mouse.leftButton.isPressed);

            if (!IsInShootingZone)
            {
                RestoreBow();
                return;
            }

            if (desktopRestart.Pressed)
            {
                CancelDraw();
                Controller.RestartTrial();
            }

            Vector2 screenPoint = looking || mouse == null ? PlayerCamera.pixelRect.center : mouse.position.ReadValue();
            bool aiming = mouse != null && PlayerCamera.pixelRect.Contains(screenPoint);
            if (!aiming || desktopRestart.Pressed || Controller.IsComplete)
                CancelDraw();
            else if (desktopDraw.Pressed)
                drawing = true;

            Ray aimRay = PlayerCamera.ScreenPointToRay(aiming ? screenPoint : PlayerCamera.pixelRect.center);
            bool hasAimHit = Physics.Raycast(aimRay, out RaycastHit hit, 40f, DesktopAimLayers, QueryTriggerInteraction.Ignore);
            Vector3 aimPoint = hasAimHit ? hit.point : aimRay.GetPoint(40f);

            BowVisual.position = view.TransformPoint(DesktopBowOffset);
            Vector3 aimOffset = aimPoint - BowVisual.position;
            SetBowDirection(aimOffset.sqrMagnitude > 0.0001f ? aimOffset.normalized : aimRay.direction, view.up);

            if (drawing)
            {
                if (!desktopDraw.Released)
                    DrawAmount = Mathf.Clamp01(DrawAmount + Time.deltaTime / DesktopDrawDuration);
                if (hasAimHit && hit.collider.GetComponentInParent<ArcheryTarget>())
                    AimDesktopAtBoard(aimPoint, view.up);
                if (desktopDraw.Released)
                    Fire();
            }

            UpdateBow(NockPoint, showArrow: drawing);
            UpdateTrajectory();
        }

        void AimDesktopAtBoard(Vector3 aimPoint, Vector3 up)
        {
            // Rotating also moves the tip away from the grip. Refine the direction from that release point.
            for (int i = 0; i < 3; i++)
            {
                if (!ArcheryArrow.TryLowArc(aimPoint - LaunchOrigin, LaunchSpeed, ArrowGravity, out Vector3 direction))
                    return;
                SetBowDirection(direction, up);
            }
        }

        void MoveDesktop(Keyboard keyboard)
        {
            float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            float z = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            if (DesktopBody == null || !DesktopBody.enabled)
                return;

            Quaternion heading = Quaternion.Euler(0f, desktopYaw, 0f);
            float step = Time.deltaTime;
            Vector3 motion = heading * Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f) * (DesktopSpeed * step);
            desktopFallSpeed = DesktopBody.isGrounded ? -2f : desktopFallSpeed + Physics.gravity.y * step;
            motion.y = desktopFallSpeed * step;
            Vector3 start = DesktopBody.transform.position;
            Vector3 destination = start + motion;
            destination.x = Mathf.Clamp(destination.x, DesktopXLimits.x, DesktopXLimits.y);
            destination.z = Mathf.Clamp(destination.z, DesktopZLimits.x, DesktopZLimits.y);
            DesktopBody.Move(destination - start);
        }

        void SetCursorLook(bool looking)
        {
            if (looking == cursorLockedByBow)
                return;

            if (looking)
            {
                previousCursorLock = Cursor.lockState;
                previousCursorVisibility = Cursor.visible;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = previousCursorLock;
                Cursor.visible = previousCursorVisibility;
            }

            cursorLockedByBow = looking;
        }

        void SetBowDirection(Vector3 direction, Vector3 up)
        {
            if (Mathf.Abs(Vector3.Dot(direction, up)) > 0.98f)
                up = Vector3.ProjectOnPlane(PlayerCamera.transform.right, direction).normalized;

            BowVisual.rotation = Quaternion.LookRotation(direction, up);
        }

        float LaunchSpeed => Mathf.Lerp(MinimumArrowSpeed, MaximumArrowSpeed, DrawAmount);

        Vector3 LaunchOrigin => NockPoint + BowVisual.forward * PreviewArrowLength;

        bool Fire()
        {
            bool launched = DrawAmount >= MinimumDrawAmount &&
                !Controller.IsComplete &&
                IsInShootingZone &&
                (!IsUsingXR || Contains(ShootingZone, BowVisual.position)) &&
                Vector3.Dot(ShootingZone.transform.forward, BowVisual.forward) > 0.12f &&
                Controller.LaunchArrow(LaunchOrigin, BowVisual.forward, LaunchSpeed, GravityScale) != null;

            CancelDraw();
            return launched;
        }

        void UpdateTrajectory()
        {
            if (TrajectoryLine == null)
                return;

            bool visible = drawing && (ShowTrajectoryInAllRounds || Controller.CurrentRound == 0) &&
                !Controller.IsTransitioning;
            TrajectoryLine.enabled = visible;
            if (!visible)
                return;

            Vector3 origin = LaunchOrigin;
            Vector3 velocity = BowVisual.forward * LaunchSpeed;
            Vector3 gravity = ArrowGravity;
            Vector3 previous = origin;
            TrajectoryLine.positionCount = TrajectorySteps + 1;
            TrajectoryLine.SetPosition(0, origin);
            for (int i = 1; i <= TrajectorySteps; i++)
            {
                float time = TrajectorySeconds * i / TrajectorySteps;
                Vector3 point = origin + ArcheryArrow.FlightOffset(velocity, gravity, time);
                Vector3 segment = point - previous;
                if (Physics.SphereCast(previous, ArcheryArrow.TipRadius, segment.normalized, out RaycastHit hit,
                    segment.magnitude, Controller.collisionMask, QueryTriggerInteraction.Ignore))
                {
                    TrajectoryLine.SetPosition(i, previous + segment.normalized * hit.distance);
                    TrajectoryLine.positionCount = i + 1;
                    break;
                }

                TrajectoryLine.SetPosition(i, point);
                previous = point;
            }
        }

        Vector3 RestPoint => StringRestPoint != null
            ? StringRestPoint.position
            : BowVisual.position - BowVisual.forward * 0.12f;

        Vector3 NockPoint => RestPoint - BowVisual.forward * (DrawAmount * FullPullDistance);

        void UpdateBow(Vector3 stringNock, bool showArrow)
        {
            if (BowString != null && UpperStringEnd != null && LowerStringEnd != null)
            {
                BowString.SetPosition(0, UpperStringEnd.position);
                BowString.SetPosition(1, stringNock);
                BowString.SetPosition(2, LowerStringEnd.position);
            }

            if (PreviewArrow != null)
            {
                PreviewArrow.gameObject.SetActive(showArrow);
                if (showArrow)
                    PreviewArrow.SetPositionAndRotation(stringNock, BowVisual.rotation);
            }
        }

        void CancelDraw()
        {
            drawing = false;
            DrawAmount = 0f;
            if (TrajectoryLine != null)
                TrajectoryLine.enabled = false;
            if (PreviewArrow != null && PreviewArrow.gameObject.activeSelf)
                PreviewArrow.gameObject.SetActive(false);
        }

        void RestoreBow()
        {
            bowHand = BowHand.None;
            CancelDraw();
            if (BowVisual == null)
                return;

            BowVisual.SetPositionAndRotation(standPosition, standRotation);
            UpdateBow(RestPoint, showArrow: false);
        }

        void ResetInput()
        {
            RestoreBow();
            leftGrip = default;
            rightGrip = default;
            leftTrigger = default;
            rightTrigger = default;
            restart = default;
            desktopDraw = default;
            desktopRestart = default;
            UpdateDrawStatus();
        }

        void UpdateDrawStatus()
        {
            int percent = Mathf.RoundToInt(DrawAmount * 100f);
            if (DrawStatus != null && percent != lastDrawPercent)
            {
                DrawStatus.SetText("{0:0}%", percent);
                lastDrawPercent = percent;
            }
        }

        void OnApplicationFocus(bool focused)
        {
            acceptsFocusInput = focused;
            if (!focused)
            {
                ResetInput();
                SetCursorLook(false);
            }
        }

        void OnApplicationPause(bool applicationPaused)
        {
            paused = applicationPaused;
            if (paused)
            {
                ResetInput();
                SetCursorLook(false);
            }
        }

        void OnDisable()
        {
            ResetInput();
            RestoreDesktop();
            modeInitialized = false;
            portalTransitionActive = false;
        }

        static bool Contains(BoxCollider zone, Vector3 position)
        {
            if (zone == null)
                return false;

            Vector3 point = zone.transform.InverseTransformPoint(position) - zone.center;
            Vector3 half = zone.size * 0.5f;
            return Mathf.Abs(point.x) <= half.x && Mathf.Abs(point.y) <= half.y && Mathf.Abs(point.z) <= half.z;
        }

        static bool IsTracked(XRDevice device, InputTrackingState required)
        {
            if (!device.isValid)
                return false;

            bool reportsTracked = device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked);
            if (reportsTracked && !tracked)
                return false;

            if (device.TryGetFeatureValue(CommonUsages.trackingState, out InputTrackingState state))
                return (state & required) == required;

            return reportsTracked && tracked;
        }

        static bool ReadButton(XRDevice device, InputFeatureUsage<float> analog, InputFeatureUsage<bool> digital, ref ButtonState state)
        {
            if (device.TryGetFeatureValue(analog, out float amount))
                state.Read(amount >= (state.Held ? 0.35f : 0.55f));
            else if (device.TryGetFeatureValue(digital, out bool pressed))
                state.Read(pressed);
            else
                return false;

            return true;
        }

        enum BowHand
        {
            None,
            Left,
            Right
        }

        struct ButtonState
        {
            bool initialized;
            public bool Held { get; private set; }
            public bool Pressed { get; private set; }
            public bool Released { get; private set; }

            public void Read(bool held)
            {
                Pressed = initialized && held && !Held;
                Released = initialized && !held && Held;
                Held = held;
                initialized = true;
            }
        }
    }
}
