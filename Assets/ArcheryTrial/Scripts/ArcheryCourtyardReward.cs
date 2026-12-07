using BabelBlockout;
using UnityEngine;

namespace ArcheryTrial
{
    [DisallowMultipleComponent]
    public sealed class ArcheryCourtyardReward : MonoBehaviour
    {
        public ArcheryTrialController controller;
        public Transform viewer;
        public Collider pickupFloor;
        public GameObject rewardVisual;
        public GameObject sealedCage;
        public GameObject pickupPrompt;
        public GameObject restoredPrompt;
        public AudioSource pickupAudio;
        public TrialDoorPortal returnPortal;
        [SerializeField] ArcheryCourtyardBridge bridge;
        [Min(.1f)] public float pickupRadius = 1.1f;

        CharacterController playerBody;
        Vector3 fragmentPosition;
        Quaternion fragmentRotation;
        bool canCollect;
        bool collected;

        void Awake()
        {
            if (viewer != null) playerBody = viewer.GetComponentInParent<CharacterController>();
            if (controller == null || playerBody == null || pickupFloor == null || rewardVisual == null ||
                sealedCage == null || returnPortal == null)
            {
                Debug.LogError("A2 needs its trial controller, player rig, pickup floor, fragment, cage and return portal.", this);
                enabled = false;
                return;
            }

            fragmentPosition = rewardVisual.transform.localPosition;
            fragmentRotation = rewardVisual.transform.localRotation;
            ApplyState();
        }

        void LateUpdate()
        {
            if (collected != TrialProgress.HasA2Fragment || canCollect != (controller.IsComplete && !collected))
                ApplyState();
            if (PortalSceneTransition.IsActive) return;

            if (!collected)
            {
                float time = Time.unscaledTime;
                Transform fragment = rewardVisual.transform;
                fragment.localPosition = fragmentPosition + Vector3.up * (.055f * Mathf.Sin(time * 2.2f));
                fragment.localRotation = Quaternion.AngleAxis(time * 28f, Vector3.up) * fragmentRotation;

                if (!canCollect || !IsWithinPickupReach() || !TrialProgress.TryCollectA2Fragment()) return;
                ApplyState();
                if (pickupAudio != null) pickupAudio.Play();
            }

            if (returnPortal.ObserveViewer(viewer.position)) returnPortal.TryTravel(viewer);
        }

        bool IsWithinPickupReach()
        {
            Vector3 eye = viewer.position;
            Vector3 offset = eye - rewardVisual.transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > pickupRadius * pickupRadius || !playerBody.enabled) return false;

            // Desktop movement can be entirely horizontal, so probe for floor contact even while idle.
            // Sample beneath the tracked eye to account for walking within the XR rig's tracking space.
            Vector3 probe = new Vector3(eye.x, playerBody.bounds.min.y + .25f, eye.z);
            return pickupFloor.Raycast(new Ray(probe, Vector3.down), out _, .4f);
        }

        void ApplyState()
        {
            collected = TrialProgress.HasA2Fragment;
            canCollect = controller.IsComplete && !collected;
            rewardVisual.SetActive(!collected);
            sealedCage.SetActive(!collected && !canCollect);
            if (pickupPrompt != null) pickupPrompt.SetActive(canCollect);
            if (restoredPrompt != null) restoredPrompt.SetActive(collected);
            if (bridge != null) bridge.SetOpen(canCollect || collected, immediate: collected);
            returnPortal.SetState(collected, false);
        }
    }
}
