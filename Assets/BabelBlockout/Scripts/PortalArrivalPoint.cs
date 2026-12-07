using Unity.XR.CoreUtils;
using UnityEngine;

namespace BabelBlockout
{
    // This transform marks the arrival camera's eye position, not the rig's
    // tracking-space origin. A physical/simulated head can be far from that origin.
    [DisallowMultipleComponent]
    public sealed class PortalArrivalPoint : MonoBehaviour
    {
        [Tooltip("Leave empty for the default arrival. Named arrivals are selected by the sending portal.")]
        public string arrivalId;

        public bool PlaceViewer(Transform viewer)
        {
            if (viewer == null || viewer.gameObject.scene != gameObject.scene) return false;
            var origin = viewer.GetComponentInParent<XROrigin>();
            if (origin == null || origin.Camera == null) return false;
            var body = origin.GetComponent<CharacterController>();
            bool wasEnabled = body != null && body.enabled;
            if (wasEnabled) body.enabled = false;
            try
            {
                origin.MatchOriginUpCameraForward(transform.up, transform.forward);
                return origin.MoveCameraToWorldLocation(transform.position);
            }
            finally
            {
                if (wasEnabled && body != null) body.enabled = true;
            }
        }
    }
}
