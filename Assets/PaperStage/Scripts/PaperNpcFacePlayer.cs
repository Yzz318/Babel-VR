using UnityEngine;

namespace PaperStage
{
    [DisallowMultipleComponent]
    public sealed class PaperNpcFacePlayer : MonoBehaviour
    {
        [SerializeField] private Transform playerCamera;

        private void LateUpdate()
        {
            if (playerCamera == null)
                return;

            // The printed front of the paper mesh faces local -Z.
            Vector3 awayFromPlayer = transform.position - playerCamera.position;
            awayFromPlayer.y = 0f;

            if (awayFromPlayer.sqrMagnitude > 0.000001f)
                transform.rotation = Quaternion.LookRotation(awayFromPlayer, Vector3.up);
        }
    }
}
