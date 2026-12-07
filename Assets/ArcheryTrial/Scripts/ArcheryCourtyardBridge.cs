using UnityEngine;

namespace ArcheryTrial
{
    [DisallowMultipleComponent]
    public sealed class ArcheryCourtyardBridge : MonoBehaviour
    {
        [SerializeField] Transform[] folds;
        [SerializeField] GameObject walkway;
        [SerializeField] Collider[] closedBasinEnds;
        [SerializeField] GameObject lectern;
        [SerializeField] AudioSource revealAudio;
        [SerializeField, Min(.1f)] float revealSeconds = 2.55f;

        const float FoldSeconds = .52f;

        public bool IsWalkable => walkway.activeSelf;
        bool opening;
        float openedAt;

        internal void SetOpen(bool open, bool immediate)
        {
            if (!open)
            {
                opening = false;
                SetWalkable(false);
                foreach (Transform fold in folds)
                    fold.gameObject.SetActive(false);
                lectern.SetActive(true);
                if (revealAudio)
                    revealAudio.Stop();
                return;
            }

            if (opening || IsWalkable)
                return;

            lectern.SetActive(false);
            if (immediate)
            {
                ApplyFolds(revealSeconds);
                SetWalkable(true);
                return;
            }

            openedAt = Time.time;
            opening = true;
            ApplyFolds(0f);
            if (revealAudio)
                revealAudio.Play();
        }

        void Update()
        {
            if (!opening)
                return;

            float elapsed = Time.time - openedAt;
            ApplyFolds(elapsed);
            if (elapsed < revealSeconds)
                return;

            opening = false;
            SetWalkable(true);
        }

        void ApplyFolds(float elapsed)
        {
            float foldSeconds = Mathf.Min(revealSeconds, FoldSeconds);
            float stagger = (revealSeconds - foldSeconds) / Mathf.Max(1, folds.Length - 1);
            for (int i = 0; i < folds.Length; i++)
            {
                float progress = (elapsed - i * stagger) / foldSeconds;
                Transform fold = folds[i];
                if (progress <= 0f)
                    continue;

                if (!fold.gameObject.activeSelf)
                    fold.gameObject.SetActive(true);
                if (progress >= 1f && fold.localRotation == Quaternion.identity && fold.localPosition == Vector3.zero)
                    continue;

                float remaining = 1f - Mathf.SmoothStep(0f, 1f, progress);
                fold.SetLocalPositionAndRotation(Vector3.down * (.47f * remaining),
                    Quaternion.Euler(76f * remaining, 0f, 0f));
            }
        }

        void SetWalkable(bool ready)
        {
            foreach (Collider basinEnd in closedBasinEnds)
                basinEnd.enabled = !ready;
            walkway.SetActive(ready);
        }
    }
}
