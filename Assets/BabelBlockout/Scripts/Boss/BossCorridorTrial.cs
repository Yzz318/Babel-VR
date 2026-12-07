using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace BabelBlockout.Boss
{
    public sealed class BossCorridorTrial : MonoBehaviour
    {
        public BossChaseController boss;
        public BossGoalCrystal crystal;
        public BossCorridorGuard[] guards;
        // Ordered from the spawn down the negative-Z aisle to the foot of the stairs.
        public Transform[] checkpoints;
        public Transform summit;
        public float catchRadius = .48f, respawnGrace = 2f;
        public int RemainingChances { get; private set; }
        int checkpoint;
        float safeUntil;
        bool finished, resumeAtSummit;

        void OnEnable() => crystal.selectEntered.AddListener(Grabbed);
        void OnDisable() => crystal.selectEntered.RemoveListener(Grabbed);

        void Start()
        {
            RemainingChances = Mathf.Max(1, boss.chances);
            foreach (var guard in guards) guard.ResetPatrol();
            if (TrialProgress.HasBossFragment)
            {
                finished = true;
                resumeAtSummit = !TrialProgress.WorldReunited;
                crystal.gameObject.SetActive(false);
                foreach (var guard in guards) guard.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (PortalSceneTransition.IsActive) return;
            if (resumeAtSummit)
            {
                PlaceAt(summit);
                resumeAtSummit = false;
            }
            if (finished) return;
            var head = boss.head.position;
            var feet = new Vector3(head.x, boss.origin.transform.position.y, head.z);
            while (checkpoint + 1 < checkpoints.Length && feet.z <= checkpoints[checkpoint + 1].position.z)
                checkpoint++;
            if (Time.time < safeUntil) return;
            foreach (var guard in guards)
            {
                if (!guard.Advance(feet, boss.origin.transform, catchRadius)) continue;
                if (--RemainingChances <= 0)
                {
                    checkpoint = 0;
                    RemainingChances = Mathf.Max(1, boss.chances);
                }
                PlaceAt(checkpoints[checkpoint]);
                foreach (var enemy in guards) enemy.ResetPatrol();
                safeUntil = Time.time + respawnGrace;
                break;
            }
        }

        void PlaceAt(Transform marker)
        {
            var origin = boss.origin;
            var body = origin.GetComponent<CharacterController>();
            bool restore = body && body.enabled;
            if (restore) body.enabled = false;
            float eyeHeight = origin.CameraInOriginSpaceHeight;
            origin.MatchOriginUpCameraForward(Vector3.up, marker.forward);
            origin.MoveCameraToWorldLocation(marker.position + Vector3.up * eyeHeight);
            if (restore) body.enabled = true;
        }

        void Grabbed(SelectEnterEventArgs args)
        {
            if (finished) return;
            finished = true;
            foreach (var guard in guards) guard.gameObject.SetActive(false);
            boss.CompleteCorridor();
        }
    }
}
