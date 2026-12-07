using BabelBlockout;
using TMPro;
using UnityEngine;

namespace ArcheryTrial
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class ArcheryNpcWordReveal : MonoBehaviour
    {
        public TMP_Text dialogue;
        public GameObject dialogueGroup;
        public Transform viewer;
        [Min(0f)] public float revealDistance = 4.5f;

        const string SealedWords = "... /// ... ||| ...";
        const string RestoredWords = "... YOU ... RESTORED ... VOICE ...\n... THE TOWER ... REMEMBERS ...";

        void LateUpdate()
        {
            if (dialogue == null) return;
            if (viewer == null)
            {
                Camera camera = Camera.main;
                if (camera != null) viewer = camera.transform;
            }

            GameObject bubble = dialogueGroup != null ? dialogueGroup : dialogue.gameObject;
            bool inRange = viewer != null &&
                (viewer.position - transform.position).sqrMagnitude <= revealDistance * revealDistance;
            if (bubble.activeSelf != inRange) bubble.SetActive(inRange);
            if (!inRange) return;

            string words = TrialProgress.HasA2Fragment ? RestoredWords : SealedWords;
            if (dialogue.text != words) dialogue.text = words;

            // World-space TMP text presents its front toward local -Z.
            Vector3 awayFromViewer = bubble.transform.position - viewer.position;
            awayFromViewer.y = 0f;
            if (awayFromViewer.sqrMagnitude > .000001f)
                bubble.transform.rotation = Quaternion.LookRotation(awayFromViewer, Vector3.up);
        }
    }
}
