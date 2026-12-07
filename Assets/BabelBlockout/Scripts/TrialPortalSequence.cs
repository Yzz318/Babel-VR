using UnityEngine;
using UnityEngine.Events;

namespace BabelBlockout
{
    [DisallowMultipleComponent]
    public sealed class TrialPortalSequence : MonoBehaviour
    {
        [Tooltip("Entrance order: A1, A2, A3, B1, B2, B3.")]
        public TrialDoorPortal[] portals = new TrialDoorPortal[6];
        public Transform viewer;
        [Tooltip("Observe doorway crossings and travel to available scenes.")]
        public bool advanceOnCrossing = true;
        [Tooltip("Use collected trial fragments from this play session. Destinationless doors remain previews.")]
        public bool useSessionProgress;
        public UnityEvent onAllPassed = new UnityEvent();
        public int PassedCount { get; private set; }

        void Awake()
        {
            if (portals == null || portals.Length != 6)
            { Debug.LogError("Six ordered trial portals are required.", this); enabled = false; return; }
            for (int i = 0; i < portals.Length; i++)
            {
                if (portals[i] == null || System.Array.IndexOf(portals, portals[i]) != i)
                { Debug.LogError("Trial portals must be unique and assigned.", this); enabled = false; return; }
            }
            if (useSessionProgress) PassedCount = GetSessionPassedCount();
            ApplyState();
        }

        void OnEnable() => TrialProgress.ProgressChanged += Refresh;
        void OnDisable() => TrialProgress.ProgressChanged -= Refresh;
        void Refresh() { if (useSessionProgress && enabled && portals != null && portals.Length == 6) { PassedCount = GetSessionPassedCount(); ApplyState(); } }

        void Update()
        {
            if (useSessionProgress)
            {
                int sessionPassedCount = GetSessionPassedCount();
                if (PassedCount != sessionPassedCount)
                {
                    PassedCount = sessionPassedCount;
                    ApplyState();
                }
            }
            if (!advanceOnCrossing || PassedCount >= portals.Length || PortalSceneTransition.IsActive) return;
            if (viewer == null && Camera.main != null) viewer = Camera.main.transform;
            if (viewer != null && portals[PassedCount].ObserveViewer(viewer.position))
            {
                var portal = portals[PassedCount];
                if (!string.IsNullOrEmpty(portal.destinationScene)) portal.TryTravel(viewer);
                else if (!useSessionProgress) CompletePortal(PassedCount);
            }
        }

        static int GetSessionPassedCount()
        {
            if (!TrialProgress.IsA1Complete) return 0;
            if (!TrialProgress.HasA2Fragment) return 1;
            return TrialProgress.HasA3Fragment ? 3 : 2;
        }

        // Prototype scenes can still test the full local doorway sequence.
        public bool CompletePortal(int index)
        {
            if (!Application.isPlaying || !enabled || useSessionProgress || index != PassedCount || index < 0 ||
                index >= portals.Length)
                return false;
            PassedCount++;
            ApplyState();
            if (PassedCount == portals.Length) onAllPassed.Invoke();
            return true;
        }

        void ApplyState()
        {
            for (int i = 0; i < portals.Length; i++)
                {
                if (useSessionProgress)
                {
                    portals[i].requiredGate = i < 3 ? (Narrative.NarrativeGate)(i + 1) : Narrative.NarrativeGate.None;
                    bool passed = i == 0 ? TrialProgress.HasA1Fragment : i == 1 ? TrialProgress.HasA2Fragment : i == 2 && TrialProgress.HasA3Fragment;
                    bool destination = !string.IsNullOrEmpty(portals[i].destinationScene) && (!Application.isPlaying || Application.CanStreamedLevelBeLoaded(portals[i].destinationScene));
                    portals[i].SetState(i < 3 && TrialProgress.CanEnterTrial(i) && destination, passed);
                }
                else portals[i].SetState(i == PassedCount, i < PassedCount);
            }
        }
    }
}
