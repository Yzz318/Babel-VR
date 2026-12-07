using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using Unity.XR.CoreUtils;

namespace BabelBlockout.LavaBody
{
    // The existing flight component owns the single CharacterController.Move and fall reset.
    [DisallowMultipleComponent]
    public sealed class LavaBodyJump : MonoBehaviour
    {
        public XROrigin origin;
        public Transform leftHand, rightHand;
        public BoxCollider[] landingSurfaces;
        public LineRenderer aimRing, edgeRing;
        public Transform aimArrow;
        public TMPro.TMP_Text targetLabel;
        public Renderer vignette;
        [Header("Physical hop (tracking-space metres)")]
        [Min(.01f)] public float riseThreshold = .06f;
        [Min(.1f)] public float upwardSpeedThreshold = .9f;
        [Min(.1f)] public float landingCooldown = .4f;
        public float baselineFollowSpeed = .12f;
        [Header("Aim and flight")]
        [Range(5, 80)] public float aimHalfAngle = 35f;
        public float maximumDistance = 5.25f;
        public float flightSeconds = .65f, arcHeight = .85f, unassistedRange = 2.1f;
        public float safeInset = .38f;
        [Header("Arm glide")]
        public float handSpan = 1.05f, shoulderBelowHead = .28f, shoulderTolerance = .28f;
        public float lateralReach = .42f, armForwardTolerance = .42f;
        public float glideBudget = .55f, glideClockRate = .22f, glideSpeedMultiplier = 2.6f, steeringSpeed = .45f;
        [Header("Room scale safety")]
        public float edgeWarningInset = .28f, edgeFallTolerance = .12f;
        [Header("Editor: H = simulated hop, G = hold arms open")]
        public bool editorKeys = true;
        public bool debugDisplay;

        public BoxCollider PreviewTarget { get; private set; }
        public BoxCollider FlightTarget { get; private set; }
        public Vector3 PreviewPoint { get; private set; }
        public float BaselineHeight { get; private set; }
        public float HeadVerticalSpeed { get; private set; }
        public float RemainingGlide { get; private set; }
        public bool IsFlying { get; private set; }
        public bool IsGliding { get; private set; }
        public bool EdgeWarning { get; private set; }
        public bool LaunchedThisFrame { get; private set; }
        public bool CanLand => !IsFlying || falling || clock >= flightSeconds * .65f;
        public int DetectedHops { get; private set; }
        public int GlideFrames { get; private set; }
        public float VerticalVelocity { get; private set; }
        public bool PoseInjected => injected;

        Vector3 sensedHead, sensedLeft, sensedRight;
        Quaternion sensedRotation;
        bool injected, handsTracked, initialized, falling;
        float lastHeight, cooldown, stableTime, clock, progress, distance, keyboardStart = -10, previousY;
        Vector3 start, targetOffset, steeringOffset;
        LavaTrialFlight flight;
        Material vignetteMaterial;

        // Public pose injection is deliberately tracking-space, so virtual flight never looks like a hop.
        public void InjectPose(Vector3 head, Quaternion rotation, Vector3 left, Vector3 right, bool trackedHands = true)
        {
            injected = true; sensedHead = head; sensedRotation = rotation;
            sensedLeft = left; sensedRight = right; handsTracked = trackedHands;
        }
        public void ClearPoseInjection() { injected = false; initialized = false; }

        void Awake() { flight = GetComponent<LavaTrialFlight>(); }
        void OnEnable() { initialized = false; cooldown = landingCooldown; }
        void OnDisable()
        {
            if (aimRing) aimRing.enabled = false;
            if (edgeRing) edgeRing.enabled = false;
            if (aimArrow) aimArrow.gameObject.SetActive(false);
            if (vignette) vignette.gameObject.SetActive(false);
        }
        void OnDestroy() { if (vignetteMaterial) Destroy(vignetteMaterial); }

        // Called by LavaTrialFlight after simulator/tracking updates, before capsule evaluation.
        public void PreparePose()
        {
            if (injected)
            {
                origin.Camera.transform.SetPositionAndRotation(origin.transform.TransformPoint(sensedHead),
                    origin.transform.rotation * sensedRotation);
                return;
            }
            sensedHead = origin.transform.InverseTransformPoint(origin.Camera.transform.position);
            sensedRotation = Quaternion.Inverse(origin.transform.rotation) * origin.Camera.transform.rotation;
            handsTracked = leftHand && rightHand;
            if (handsTracked)
            {
                sensedLeft = origin.transform.InverseTransformPoint(leftHand.position);
                sensedRight = origin.transform.InverseTransformPoint(rightHand.position);
                if (!Application.isEditor)
                {
                    var l = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
                    var r = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
                    handsTracked = l.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool lt) && lt &&
                        r.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool rt) && rt;
                }
            }
            if (Application.isEditor && editorKeys && Keyboard.current != null)
            {
                if (Keyboard.current.hKey.wasPressedThisFrame && flight.IsGrounded) keyboardStart = Time.time;
                float t = Time.time - keyboardStart;
                // Sensed only: avoids fighting the Simulator's tracked-pose driver.
                if (t >= 0 && t < .24f) sensedHead.y += .12f * Mathf.Sin(t / .24f * Mathf.PI);
                if (Keyboard.current.gKey.isPressed)
                {
                    var right = sensedRotation * Vector3.right; right.y = 0; right.Normalize();
                    var shoulder = sensedHead - Vector3.up * shoulderBelowHead;
                    sensedLeft = shoulder - right * .65f; sensedRight = shoulder + right * .65f;
                    handsTracked = true;
                }
            }
        }

        public Vector3 Step(Vector3 carry, float dt)
        {
            LaunchedThisFrame = false;
            if (!initialized)
            {
                BaselineHeight = lastHeight = sensedHead.y; initialized = true;
                RemainingGlide = glideBudget;
            }
            HeadVerticalSpeed = (sensedHead.y - lastHeight) / Mathf.Max(.001f, dt);
            lastHeight = sensedHead.y;
            cooldown = Mathf.Max(0, cooldown - dt);
            bool grounded = flight.IsGrounded && !IsFlying;
            if (grounded)
            {
                var surface = SurfaceFor(flight.GroundCollider);
                float edge = surface ? EdgeDistance(surface, Foot + carry) : 1;
                EdgeWarning = edge < edgeWarningInset;
                if (edge < -edgeFallTolerance) { BeginFall(); grounded = false; }
                else
                {
                    UpdatePreview(surface);
                    bool stable = Mathf.Abs(HeadVerticalSpeed) < .18f && Mathf.Abs(sensedHead.y - BaselineHeight) < .035f;
                    stableTime = stable ? stableTime + dt : 0;
                    if (stableTime > .25f) BaselineHeight = Mathf.Lerp(BaselineHeight, sensedHead.y, baselineFollowSpeed * dt);
                    // A rise from a crouch must still pass ABOVE the standing baseline at upward speed.
                    if (cooldown <= 0 && HeadVerticalSpeed >= upwardSpeedThreshold && sensedHead.y - BaselineHeight >= riseThreshold)
                        Launch(surface);
                }
            }
            else if (!IsFlying) BeginFall();

            if (IsFlying && !falling)
            {
                IsGliding = FlightTarget && clock >= flightSeconds * .5f && ArmsOpen() && RemainingGlide > 0;
                float glideDt = IsGliding ? Mathf.Min(dt, RemainingGlide) : 0;
                if (glideDt > 0) { RemainingGlide -= glideDt; GlideFrames++; }
                clock += dt - glideDt * (1 - glideClockRate);
                progress += (dt + glideDt * (glideSpeedMultiplier - 1)) * (unassistedRange / flightSeconds) / Mathf.Max(.01f, distance);
                float t = Mathf.Clamp01(clock / flightSeconds);
                if (IsGliding)
                {
                    var heading = Flat(origin.Camera.transform.forward);
                    var course = Flat(TargetPoint - start);
                    steeringOffset = Vector3.ClampMagnitude(steeringOffset + (heading - course) * (steeringSpeed * dt), .3f);
                }
                var target = TargetPoint + steeringOffset;
                var desired = Vector3.Lerp(start, target, Mathf.Min(1, progress));
                desired.y = Mathf.Lerp(start.y, target.y, t) + 4 * arcHeight * t * (1 - t);
                if (!FlightTarget) desired.y = start.y + .2f * 4 * t * (1 - t);
                VerticalVelocity = (desired.y - previousY) / dt; previousY = desired.y;
                DrawFeedback();
                if (clock >= flightSeconds) { falling = true; VerticalVelocity = -1f; }
                return desired - Foot;
            }
            IsGliding = false;
            if (grounded)
            {
                RemainingGlide = glideBudget; VerticalVelocity = 0;
                DrawFeedback();
                return carry + Vector3.down * .04f;
            }
            VerticalVelocity = Mathf.Max(-12, VerticalVelocity - 14 * dt);
            DrawFeedback();
            return Vector3.up * VerticalVelocity * dt;
        }

        Vector3 Foot => new Vector3(origin.Camera.transform.position.x, origin.transform.position.y, origin.Camera.transform.position.z);
        Vector3 TargetPoint => FlightTarget ? SafePoint(FlightTarget, targetOffset) : start;
        static Vector3 Flat(Vector3 v) { v.y = 0; return v.normalized; }
        public BoxCollider SurfaceFor(Collider c)
        {
            if (!c) return null;
            foreach (var s in landingSurfaces)
                if (s && (c == s || (s.name.StartsWith("Landing cap |") && c.transform.parent == s.transform.parent) || (s.GetComponentInParent<LavaMovingPlatform>() != null &&
                    c.GetComponentInParent<LavaMovingPlatform>() == s.GetComponentInParent<LavaMovingPlatform>()))) return s;
            return null;
        }
        public Vector3 SafePoint(BoxCollider surface, Vector3 offset)
        {
            var b = surface.bounds;
            return new Vector3(b.center.x + Mathf.Clamp(offset.x, -Mathf.Max(0,b.extents.x-safeInset), Mathf.Max(0,b.extents.x-safeInset)), b.max.y,
                b.center.z + Mathf.Clamp(offset.z, -Mathf.Max(0,b.extents.z-safeInset), Mathf.Max(0,b.extents.z-safeInset)));
        }
        public static float EdgeDistance(BoxCollider surface, Vector3 foot)
        {
            var b = surface.bounds;
            return Mathf.Min(b.extents.x - Mathf.Abs(foot.x-b.center.x), b.extents.z - Mathf.Abs(foot.z-b.center.z));
        }
        void UpdatePreview(BoxCollider current)
        {
            PreviewTarget = null; float best = float.PositiveInfinity;
            var headForward = Flat(origin.Camera.transform.forward);
            var offset = current ? Foot - current.bounds.center : Vector3.zero; offset.y = 0;
            foreach (var surface in landingSurfaces)
            {
                if (!surface || surface == current || !surface.enabled) continue;
                var point = SafePoint(surface, offset);
                var delta = point - Foot; delta.y = 0;
                float d = delta.magnitude, angle = Vector3.Angle(headForward, delta);
                if (d < .65f || d > maximumDistance || angle > aimHalfAngle) continue;
                float score = d + angle * .065f;
                if (score < best) { best = score; PreviewTarget = surface; PreviewPoint = point; }
            }
        }
        void Launch(BoxCollider current)
        {
            start = Foot; previousY = start.y; FlightTarget = PreviewTarget;
            targetOffset = current ? start - current.bounds.center : Vector3.zero; targetOffset.y = 0;
            distance = Vector3.ProjectOnPlane(TargetPoint - start, Vector3.up).magnitude;
            clock = progress = 0; steeringOffset = Vector3.zero;
            IsFlying = LaunchedThisFrame = true; falling = false;
            DetectedHops++; EdgeWarning = false;
        }
        bool ArmsOpen()
        {
            if (!handsTracked) return false;
            var right = Flat(sensedRotation * Vector3.right);
            var forward = Flat(sensedRotation * Vector3.forward);
            var l = sensedLeft - sensedHead; var r = sensedRight - sensedHead;
            return Vector3.ProjectOnPlane(sensedLeft-sensedRight, Vector3.up).magnitude >= handSpan &&
                Vector3.Dot(l,right) <= -lateralReach && Vector3.Dot(r,right) >= lateralReach &&
                Mathf.Abs(l.y+shoulderBelowHead) <= shoulderTolerance && Mathf.Abs(r.y+shoulderBelowHead) <= shoulderTolerance &&
                Mathf.Abs(Vector3.Dot(l,forward)) <= armForwardTolerance && Mathf.Abs(Vector3.Dot(r,forward)) <= armForwardTolerance;
        }
        void BeginFall() { IsFlying = falling = true; IsGliding = false; PreviewTarget = null; }
        public void Landed()
        {
            IsFlying = falling = IsGliding = false; cooldown = landingCooldown;
            RemainingGlide = glideBudget; FlightTarget = null;
        }
        public void ResetTracking()
        {
            // Keep the known standing baseline if the player is crouching during the fade.
            Landed(); lastHeight = sensedHead.y; stableTime = 0; PreviewTarget = null; EdgeWarning = false;
        }
        void DrawFeedback()
        {
            bool preview = !IsFlying && PreviewTarget;
            if (aimRing)
            {
                aimRing.enabled = preview;
                if (preview)
                {
                    bool far = Vector3.Distance(Foot, PreviewPoint) > unassistedRange;
                    aimRing.startColor = aimRing.endColor = far ? new Color(1,.67f,.15f) : new Color(.32f,1,.75f);
                    Ring(aimRing, PreviewPoint + Vector3.up * .035f, .33f);
                }
            }
            if (aimArrow)
            {
                aimArrow.gameObject.SetActive(preview);
                if (preview) aimArrow.position = PreviewPoint + Vector3.up * .06f;
            }
            if (targetLabel)
            {
                targetLabel.gameObject.SetActive(preview);
                if (preview) { targetLabel.transform.position = PreviewPoint + Vector3.up * .48f;
                    targetLabel.transform.rotation = Quaternion.LookRotation(targetLabel.transform.position-origin.Camera.transform.position);
                    targetLabel.text = Vector3.Distance(Foot, PreviewPoint)>unassistedRange ? "SPREAD ARMS TO REACH" : "HOP TO LEAP"; }
            }
            if (edgeRing)
            {
                edgeRing.enabled = EdgeWarning && !IsFlying;
                var s = SurfaceFor(flight.GroundCollider);
                if (edgeRing.enabled && s) { var b=s.bounds; edgeRing.positionCount=4;
                    for(int i=0;i<4;i++) edgeRing.SetPosition(i,new Vector3(i==0||i==3?b.min.x:b.max.x,b.max.y+.035f,i<2?b.min.z:b.max.z)); }
            }
            if (vignette)
            {
                vignette.gameObject.SetActive(IsFlying || EdgeWarning);
                if (!vignetteMaterial) vignetteMaterial = vignette.material;
                vignetteMaterial.SetColor("_BaseColor", EdgeWarning ? new Color(.55f,.12f,.015f,.27f) : new Color(.005f,.008f,.015f,.2f));
            }
        }
        static void Ring(LineRenderer line, Vector3 center, float radius)
        { line.positionCount=48; for(int i=0;i<48;i++){float a=i*Mathf.PI*2/48;line.SetPosition(i,center+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius);} }
        void OnGUI()
        {
            if (!debugDisplay) return;
            GUI.Label(new Rect(15,15,650,90), $"A1 BODY | baseline {BaselineHeight:F2}m rise {sensedHead.y-BaselineHeight:F3}m vy {HeadVerticalSpeed:F2}m/s\nTarget {(PreviewTarget ? PreviewTarget.transform.parent.name : "none")} | glide {RemainingGlide:F2}s | edge {EdgeWarning}\nEditor: H hop / hold G spread arms");
        }
    }
}
