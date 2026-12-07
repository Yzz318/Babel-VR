using Unity.XR.CoreUtils;
using UnityEngine;

namespace BabelBlockout
{
    [RequireComponent(typeof(XROrigin))]
    public sealed class MuseumTrackedHeadCollision : MonoBehaviour
    {
        const float HeadRadius = .12f;
        const float Clearance = .002f;
        const float MaxTrackedStep = .5f;
        Transform eye;
        Transform trackingSpace;
        Vector3 previousLocalEye;

        void OnEnable()
        {
            var origin = GetComponent<XROrigin>();
            eye = origin.Camera.transform;
            trackingSpace = origin.CameraFloorOffsetObject.transform;
            previousLocalEye = trackingSpace.InverseTransformPoint(eye.position);
            Application.onBeforeRender += ConstrainTrackedMotion;
        }

        void OnDisable() => Application.onBeforeRender -= ConstrainTrackedMotion;
        void LateUpdate() => ConstrainTrackedMotion();

        // Tracked poses can also change after LateUpdate, immediately before rendering.
        [BeforeRenderOrder(1000)]
        void ConstrainTrackedMotion()
        {
            Vector3 target = eye.position;
            // Use the current tracking frame so stick motion, snap turns and teleports
            // stay under XRI's control. Only sweep the change in tracked position.
            Vector3 start = trackingSpace.TransformPoint(previousLocalEye);
            previousLocalEye = trackingSpace.InverseTransformPoint(target);
            // Only constrain horizontal head motion. Height always follows tracking, so
            // tracking start, Floor-mode offset changes or crouching can never push the
            // view into the floor.
            Vector3 motion = target - start;
            motion.y = 0f;
            start.y = target.y;
            // Large jumps are tracking (re)initialisation or recentering, not leaning.
            if (motion.sqrMagnitude > MaxTrackedStep * MaxTrackedStep ||
                Physics.CheckSphere(start, HeadRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return;
            for (int plane = 0; plane < 3; plane++)
            {
                float distance = motion.magnitude;
                if (distance < .000001f) break;
                Vector3 direction = motion / distance;
                if (!Physics.SphereCast(start, HeadRadius, direction, out var hit, distance,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    start += motion;
                    break;
                }
                Vector3 advance = direction * Mathf.Max(0f, hit.distance - Clearance);
                start += advance;
                motion = Vector3.ProjectOnPlane(motion - advance, hit.normal);
                motion.y = 0f;
            }

            Vector3 correction = start - target;
            correction.y = 0f;
            if (correction.sqrMagnitude > 1e-12f)
                trackingSpace.position += correction;
        }
    }
}
