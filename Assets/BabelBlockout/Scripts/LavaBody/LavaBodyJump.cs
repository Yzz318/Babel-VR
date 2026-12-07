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
        [Min(.01f)] public float riseThreshold = .04f;
        [Min(.1f)] public float upwardSpeedThreshold = .65f;
        [Min(.1f)] public float landingCooldown = .4f;
        public float baselineFollowSpeed = .12f;
        [Header("Aim and flight")]
        [Range(5, 80)] public float aimHalfAngle = 35f;
        public float maximumDistance = 5.25f;
        public float flightSeconds = .9f, arcHeight = .85f, unassistedRange = 2.1f;
        public float safeInset = .38f;
        [Header("Arm flap (both hands swing down together)")]
        [Tooltip("Downward hand speed relative to the head, m/s.")]
        public float flapDownSpeed = 1.2f;
        [Tooltip("Minimum downward travel of each hand in one stroke, m.")]
        public float flapMinStroke = .15f;
        [Tooltip("Both hands must reach flap speed within this many seconds of each other.")]
        public float flapSyncWindow = .15f;
        public float flapCooldown = .2f;
        [Min(0)] public int maxFlaps = 3;
        [Tooltip("Extra horizontal reach per flap, m.")]
        public float flapReach = .6f;
        [Tooltip("Extra airtime per flap, s.")]
        public float flapTime = .4f;
        [Tooltip("A faster stroke scales reach up to this factor.")]
        public float flapStrengthMax = 1.3f;
        [Tooltip("Upward impulse per flap, m/s.")]
        public float flapLift = 1f;
        [Header("Room scale safety")]
        public float edgeWarningInset = .28f, edgeFallTolerance = .12f;
        [Header("Editor: H = simulated hop, G = one simulated flap")]
        public bool editorKeys = true;
        public bool debugDisplay;

        public BoxCollider PreviewTarget { get; private set; }
        public BoxCollider FlightTarget { get; private set; }
        public Vector3 PreviewPoint { get; private set; }
        public float BaselineHeight { get; private set; }
        public float HeadVerticalSpeed { get; private set; }
        // Remaining flaps for this leap; kept under the old name for LavaTrialFlight.
        public float RemainingGlide => Mathf.Max(0, maxFlaps - FlapsUsed);
        public int FlapsUsed { get; private set; }
        public int TotalFlaps { get; private set; }
        // Every recognised two-hand down-swing, including ones on the ground that add no reach.
        public int FlapGestures { get; private set; }
        public int PreviewFlapsNeeded { get; private set; }
        public bool IsFlying { get; private set; }
        // True briefly after each flap; drives the a1-glide tutorial and existing glide checks.
        public bool IsGliding => IsFlying && Time.time - lastFlapTime < .35f;
        public bool EdgeWarning { get; private set; }
        public bool LaunchedThisFrame { get; private set; }
        public bool CanLand => !IsFlying || falling || phase >= .65f;
        public int DetectedHops { get; private set; }
        public float VerticalVelocity { get; private set; }
        public bool PoseInjected => injected;

        Vector3 sensedHead, sensedLeft, sensedRight;
        Quaternion sensedRotation;
        bool injected, handsTracked, initialized, falling;
        float lastHeight, cooldown, stableTime, phase, covered, bonusReach, bonusTime, lift, liftVelocity, keyboardStart = -10, previousY;
        float lastFlapTime = -10, lastFlapEvent = -10;
        bool keyboardFlap;
        Vector3 start, targetOffset;
        // Time-based stroke tracking, independent of frame rate.
        sealed class HandStroke
        {
            public readonly System.Collections.Generic.List<Vector2> samples = new System.Collections.Generic.List<Vector2>();
            public bool armed = true; public float low = float.MaxValue, searchFrom = float.MinValue, fireTime = -10, speed;
            public void Reset() { samples.Clear(); armed = true; low = float.MaxValue; searchFrom = float.MinValue; fireTime = -10; }
        }
        readonly HandStroke leftStroke = new HandStroke(), rightStroke = new HandStroke();
        AudioSource flapAudio;
        AudioClip flapClip;
        LavaTrialFlight flight;
        Material vignetteMaterial;

        // Public pose injection is deliberately tracking-space, so virtual flight never looks like a hop.
        public void InjectPose(Vector3 head, Quaternion rotation, Vector3 left, Vector3 right, bool trackedHands = true)
        {
            injected = true; sensedHead = head; sensedRotation = rotation;
            sensedLeft = left; sensedRight = right; handsTracked = trackedHands;
        }
        public void ClearPoseInjection() { injected = false; initialized = false; leftStroke.Reset(); rightStroke.Reset(); }

        void Awake() { flight = GetComponent<LavaTrialFlight>(); }
        void OnEnable() { initialized = false; cooldown = landingCooldown; }
        void OnDisable()
        {
            if (aimRing) aimRing.enabled = false;
            if (edgeRing) edgeRing.enabled = false;
            if (aimArrow) aimArrow.gameObject.SetActive(false);
            if (vignette) vignette.gameObject.SetActive(false);
        }
        void OnDestroy() { if (vignetteMaterial) Destroy(vignetteMaterial); if (flapClip) Destroy(flapClip); }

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
                if (Keyboard.current.gKey.wasPressedThisFrame) keyboardFlap = true;
            }
        }

        public Vector3 Step(Vector3 carry, float dt)
        {
            LaunchedThisFrame = false;
            if (!initialized)
            {
                BaselineHeight = lastHeight = sensedHead.y; initialized = true;
            }
            HeadVerticalSpeed = (sensedHead.y - lastHeight) / Mathf.Max(.001f, dt);
            lastHeight = sensedHead.y;
            cooldown = Mathf.Max(0, cooldown - dt);
            DetectFlap(dt);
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
                    stableTime = Mathf.Abs(HeadVerticalSpeed) < .18f ? stableTime + dt : 0;
                    float drift = sensedHead.y - BaselineHeight;
                    // Standing taller than the baseline: follow quickly so a high first sample never makes hops hard.
                    // Lower than the baseline: follow only after a long still stance, so crouch-then-stand is not a hop.
                    if (stableTime > .25f)
                    {
                        float rate = drift > .035f ? 3f : drift > -.035f ? Mathf.Max(baselineFollowSpeed, 1f) : stableTime > 2f ? .5f : 0f;
                        BaselineHeight = Mathf.Lerp(BaselineHeight, sensedHead.y, Mathf.Clamp01(rate * dt));
                    }
                    // A rise from a crouch must still pass ABOVE the standing baseline at upward speed.
                    if (cooldown <= 0 && HeadVerticalSpeed >= upwardSpeedThreshold && sensedHead.y - BaselineHeight >= riseThreshold)
                        Launch(surface);
                }
            }
            else if (!IsFlying) BeginFall();

            if (IsFlying && !falling)
            {
                float total = flightSeconds + bonusTime;
                phase += dt / total;
                var target = TargetPoint;
                var flat = target - start; flat.y = 0;
                float distance = flat.magnitude;
                // Constant horizontal speed that lands exactly at the reachable distance at the end of the airtime.
                float goal = FlightTarget ? Mathf.Min(distance, unassistedRange + bonusReach) : 0;
                float remaining = Mathf.Max(dt, (1 - phase) * total);
                covered += (goal - covered) * Mathf.Clamp01(dt / remaining);
                var desired = start + (distance > .001f ? flat / distance : Vector3.zero) * covered;
                float t = Mathf.Clamp01(phase);
                liftVelocity -= 6f * dt; lift += liftVelocity * dt;
                if (lift < 0) { lift = 0; liftVelocity = Mathf.Max(0, liftVelocity); }
                desired.y = Mathf.Lerp(start.y, target.y, t) + 4 * arcHeight * t * (1 - t) + lift;
                if (!FlightTarget) desired.y = start.y + .2f * 4 * t * (1 - t);
                VerticalVelocity = (desired.y - previousY) / dt; previousY = desired.y;
                DrawFeedback();
                if (phase >= 1) { falling = true; VerticalVelocity = -1f; }
                return desired - Foot;
            }
            if (grounded)
            {
                VerticalVelocity = 0;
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
            PreviewFlapsNeeded = PreviewTarget ? FlapsNeeded(Vector3.ProjectOnPlane(PreviewPoint - Foot, Vector3.up).magnitude) : 0;
        }
        void Launch(BoxCollider current)
        {
            start = Foot; previousY = start.y; FlightTarget = PreviewTarget;
            targetOffset = current ? start - current.bounds.center : Vector3.zero; targetOffset.y = 0;
            phase = covered = bonusReach = bonusTime = lift = liftVelocity = 0; FlapsUsed = 0;
            IsFlying = LaunchedThisFrame = true; falling = false;
            DetectedHops++; EdgeWarning = false;
        }
        public int FlapsNeeded(float distance) =>
            distance <= unassistedRange ? 0 : Mathf.CeilToInt((distance - unassistedRange) / Mathf.Max(.01f, flapReach) - .001f);

        void DetectFlap(float dt)
        {
            bool tracked = handsTracked;
            if (tracked)
            {
                TrackHand(leftStroke, sensedLeft.y - sensedHead.y);
                TrackHand(rightStroke, sensedRight.y - sensedHead.y);
            }
            float now = Time.time;
            bool paired = tracked && leftStroke.fireTime > -5 && rightStroke.fireTime > -5 &&
                Mathf.Abs(leftStroke.fireTime - rightStroke.fireTime) <= flapSyncWindow &&
                now - Mathf.Min(leftStroke.fireTime, rightStroke.fireTime) <= flapSyncWindow + .05f;
            float strength = 1;
            if (paired)
            {
                strength = Mathf.Clamp(Mathf.Min(leftStroke.speed, rightStroke.speed) / flapDownSpeed, 1, flapStrengthMax);
                leftStroke.fireTime = rightStroke.fireTime = -10; // consume this stroke pair
            }
            else if (keyboardFlap) paired = true;
            keyboardFlap = false;
            if (!paired || now - lastFlapEvent < flapCooldown) return;
            lastFlapEvent = now; FlapGestures++;
            if (!IsFlying || falling || !FlightTarget || FlapsUsed >= maxFlaps) return;
            FlapsUsed++; TotalFlaps++; lastFlapTime = now;
            bonusReach += flapReach * strength; bonusTime += flapTime;
            liftVelocity += flapLift;
            FlapFeedback();
        }
        void TrackHand(HandStroke h, float y)
        {
            float now = Time.time;
            h.samples.Add(new Vector2(now, y));
            while (h.samples.Count > 0 && now - h.samples[0].x > .4f) h.samples.RemoveAt(0);
            if (!h.armed)
            {
                // Re-arm only after the hand comes back up, so one long swing counts once.
                if (y < h.low) { h.low = y; h.searchFrom = now; }
                if (y >= h.low + .05f) h.armed = true; else return;
            }
            float top = float.MinValue, topTime = now;
            foreach (var p in h.samples) if (p.x >= h.searchFrom && p.y > top) top = p.y;
            foreach (var p in h.samples) if (p.x >= h.searchFrom && p.y >= top - .01f) topTime = p.x; // leaving the top
            float drop = top - y, duration = now - topTime;
            if (drop >= flapMinStroke && duration > 0 && drop / duration >= flapDownSpeed)
            {
                h.armed = false; h.low = y; h.searchFrom = now;
                h.fireTime = now; h.speed = drop / duration;
            }
        }
        void FlapFeedback()
        {
            foreach (var node in new[] { XRNode.LeftHand, XRNode.RightHand })
            {
                var d = InputDevices.GetDeviceAtXRNode(node);
                if (d.TryGetHapticCapabilities(out var c) && c.supportsImpulse) d.SendHapticImpulse(0, .45f, .07f);
            }
            if (!flapAudio)
            {
                flapAudio = gameObject.AddComponent<AudioSource>(); flapAudio.playOnAwake = false; flapAudio.spatialBlend = 0;
                // Short generated paper "whoosh" so no extra asset is needed.
                const int rate = 22050, n = 3300; flapClip = AudioClip.Create("A1 flap", n, 1, rate, false);
                var data = new float[n]; var rng = new System.Random(7); float lp = 0;
                for (int i = 0; i < n; i++) { lp = Mathf.Lerp(lp, (float)rng.NextDouble() * 2 - 1, .18f); data[i] = lp * .5f * Mathf.Sin(Mathf.PI * i / n); }
                flapClip.SetData(data, 0);
            }
            flapAudio.pitch = .9f + .1f * FlapsUsed; flapAudio.PlayOneShot(flapClip);
        }
        void BeginFall() { IsFlying = falling = true; PreviewTarget = null; }
        public void Landed()
        {
            IsFlying = falling = false; cooldown = landingCooldown;
            FlapsUsed = 0; lift = liftVelocity = 0; FlightTarget = null;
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
                    bool far = PreviewFlapsNeeded > 0;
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
                    targetLabel.text = PreviewFlapsNeeded == 0 ? "HOP TO LEAP" :
                        PreviewFlapsNeeded > maxFlaps ? "STEP CLOSER" : "HOP + FLAP \u00d7" + PreviewFlapsNeeded; }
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
            GUI.Label(new Rect(15,15,650,90), $"A1 BODY | baseline {BaselineHeight:F2}m rise {sensedHead.y-BaselineHeight:F3}m vy {HeadVerticalSpeed:F2}m/s\nTarget {(PreviewTarget ? PreviewTarget.transform.parent.name : "none")} | flaps {FlapsUsed}/{maxFlaps} need {PreviewFlapsNeeded} | edge {EdgeWarning}\nEditor: H hop / G flap");
        }
    }
}
