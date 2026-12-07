using UnityEngine;

namespace BabelBlockout
{
    [DisallowMultipleComponent]
    public sealed class LavaTrialGoal : MonoBehaviour
    {
        public LavaTrialFlight flight;
        public Transform viewer;
        public BoxCollider goalPlatform;
        public Transform shardAnchor;
        public GameObject shardVisual;
        public GameObject pickupPrompt;
        public GameObject restoredPrompt;
        public AudioSource pickupAudio;
        public TrialDoorPortal returnPortal;
        [Min(.1f)] public float pickupRadius = .72f;

        bool showingCompleted;

        void Awake()
        {
            if (flight == null || viewer == null || goalPlatform == null || shardAnchor == null ||
                shardVisual == null || returnPortal == null)
            {
                Debug.LogError("A1 needs its flight rig, goal platform, shard and return portal.", this);
                enabled = false;
                return;
            }
            ApplyProgress();
        }

        void LateUpdate()
        {
            if (showingCompleted != TrialProgress.IsA1Complete) ApplyProgress();
            if (PortalSceneTransition.IsActive || flight.IsResetting) return;

            if (!showingCompleted)
            {
                float t = Time.unscaledTime;
                shardVisual.transform.localPosition = Vector3.up * (.06f * Mathf.Sin(t * 2.2f));
                shardVisual.transform.localRotation = Quaternion.Euler(0, t * 28f, 0);

                if (!flight.IsGrounded || flight.GroundCollider != goalPlatform ||
                    (viewer.position - shardAnchor.position).sqrMagnitude > pickupRadius * pickupRadius ||
                    !TrialProgress.TryCollectA1Fragment()) return;

                ApplyProgress();
                if (pickupAudio != null) pickupAudio.Play();
            }

            if (returnPortal.ObserveViewer(viewer.position)) returnPortal.TryTravel(viewer);
        }

        void ApplyProgress()
        {
            showingCompleted = TrialProgress.IsA1Complete;
            shardVisual.SetActive(!showingCompleted);
            if (pickupPrompt != null) pickupPrompt.SetActive(!showingCompleted);
            if (restoredPrompt != null) restoredPrompt.SetActive(showingCompleted);
            returnPortal.SetState(showingCompleted, false);
        }
    }
}
