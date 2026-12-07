using UnityEngine;

namespace ArcheryTrial
{
    [DisallowMultipleComponent]
    public sealed class ArcheryTarget : MonoBehaviour
    {
        private const float HitFlashSeconds = 0.15f;
        internal const float RestorationSeconds = 0.78f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("The center of the target face, with local -Z facing the shooting area.")]
        public Transform face;
        [Min(0.01f)] public float radius = 0.55f;
        [Min(0f)] public float bullseyeRadius = 0.13f;

        [Header("Progress feedback")]
        public Renderer feedbackRenderer;
        public Material idleMaterial;
        public Material activeMaterial;
        public Material completedMaterial;

        [Header("Courtyard seal")]
        public Collider hitCollider;
        public Transform visual;
        public GameObject sealVisual;
        public Renderer litBoardRenderer;
        public Transform dockingAnchor;
        [Range(0, 2)] public int glyph;
        [Min(0f)] public float movementAmplitude;
        [Min(0f)] public float movementSpeed;
        public float movementPhase;

        private Material unlitBoardMaterial;
        private MaterialPropertyBlock originalProperties;
        private MaterialPropertyBlock flashProperties;
        private float flashEndsAt;
        private bool layoutCaptured;
        private bool isMoving;
        private Vector3 layoutPosition;
        private Transform visualParent;
        private Vector3 visualLocalPosition;
        private Quaternion visualLocalRotation;
        private Vector3 visualLocalScale;
        private float restorationStartedAt;
        private Vector3 restorationStartPosition;
        private Quaternion restorationStartRotation;
        private Vector3 restorationStartScale;

        public bool IsRestored { get; private set; }
        public bool IsDocked { get; private set; }
        private bool HasDockingVisual => visual && visual != transform && dockingAnchor && visual.parent == dockingAnchor;

        public void SetProgress(bool isCurrent, bool isComplete)
        {
            ClearHitFlash();
            Material material = idleMaterial;
            if (isComplete)
                material = completedMaterial;
            else if (isCurrent)
                material = activeMaterial;

            if (feedbackRenderer && material)
                feedbackRenderer.sharedMaterial = material;
        }

        internal void FlashHit()
        {
            Flash(Color.white, 0.65f);
        }

        internal void FlashWrongHit()
        {
            Flash(new Color(1f, 0.12f, 0.09f), 0.8f);
        }

        private void Flash(Color tint, float strength)
        {
            if (!feedbackRenderer)
                return;

            Material material = feedbackRenderer.sharedMaterial;
            if (!material || !material.HasProperty(BaseColor))
                return;

            if (flashEndsAt == 0f)
            {
                originalProperties ??= new MaterialPropertyBlock();
                flashProperties ??= new MaterialPropertyBlock();
                feedbackRenderer.GetPropertyBlock(originalProperties);
                feedbackRenderer.GetPropertyBlock(flashProperties);
            }

            Color color = Color.Lerp(material.GetColor(BaseColor), tint, strength);
            flashProperties.SetColor(BaseColor, color);
            feedbackRenderer.SetPropertyBlock(flashProperties);
            flashEndsAt = Time.time + HitFlashSeconds;
        }

        private void Update()
        {
            if (flashEndsAt > 0f && Time.time >= flashEndsAt)
                ClearHitFlash();

            if (!IsRestored || IsDocked)
                return;

            float progress = Mathf.Clamp01((Time.time - restorationStartedAt) / RestorationSeconds);
            if (progress >= 1f || !HasDockingVisual)
            {
                FinishRestoration();
                return;
            }

            float eased = Mathf.SmoothStep(0f, 1f, progress);
            Vector3 position = Vector3.Lerp(restorationStartPosition, dockingAnchor.position, eased);
            position += Vector3.up * (0.48f * Mathf.Sin(Mathf.PI * eased));
            visual.SetPositionAndRotation(position, Quaternion.Slerp(restorationStartRotation, dockingAnchor.rotation, eased));
            visual.localScale = Vector3.Lerp(restorationStartScale, visualLocalScale, eased);
        }

        private void OnDisable()
        {
            ClearHitFlash();
        }

        private void ClearHitFlash()
        {
            if (flashEndsAt == 0f)
                return;

            flashEndsAt = 0f;
            if (feedbackRenderer)
                feedbackRenderer.SetPropertyBlock(originalProperties.isEmpty ? null : originalProperties);
        }

        internal void SetCourtyardLight(Material material)
        {
            if (!litBoardRenderer)
                return;

            if (material)
            {
                unlitBoardMaterial = litBoardRenderer.sharedMaterial;
                litBoardRenderer.sharedMaterial = material;
            }
            else if (unlitBoardMaterial)
            {
                litBoardRenderer.sharedMaterial = unlitBoardMaterial;
                unlitBoardMaterial = null;
            }
        }

        internal void SetCourtyardActive(bool isActive, bool allowMovement)
        {
            CaptureLayout();
            isMoving = isActive && allowMovement && movementAmplitude > 0f && movementSpeed > 0f;
            MoveCourtyardTarget(0f);
            if (hitCollider)
                hitCollider.enabled = isActive;

            gameObject.SetActive(isActive);
        }

        internal bool MoveCourtyardTarget(float elapsedSeconds)
        {
            if (!isMoving || IsRestored)
                return false;

            float offset = movementAmplitude * Mathf.Sin(elapsedSeconds * movementSpeed + movementPhase);
            transform.localPosition = layoutPosition + Vector3.right * offset;
            return true;
        }

        internal void BeginRestoration()
        {
            IsRestored = true;
            isMoving = false;
            if (hitCollider)
                hitCollider.enabled = false;
            if (sealVisual)
                sealVisual.SetActive(false);

            restorationStartedAt = Time.time;
            if (visual && visual != transform && dockingAnchor && !dockingAnchor.IsChildOf(transform))
            {
                restorationStartPosition = visual.position;
                restorationStartRotation = visual.rotation;
                visual.SetParent(dockingAnchor, true);
                restorationStartScale = visual.localScale;
            }
        }

        internal void FinishRestoration()
        {
            if (!IsRestored || IsDocked)
                return;

            if (HasDockingVisual)
            {
                visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                visual.localScale = visualLocalScale;
            }

            IsDocked = true;
            gameObject.SetActive(false);
        }

        internal void ResetCourtyard()
        {
            CaptureLayout();
            ClearHitFlash();
            IsRestored = false;
            IsDocked = false;
            isMoving = false;
            transform.localPosition = layoutPosition;
            if (sealVisual)
                sealVisual.SetActive(true);

            if (visual && visual != transform)
            {
                visual.SetParent(visualParent, false);
                visual.SetLocalPositionAndRotation(visualLocalPosition, visualLocalRotation);
                visual.localScale = visualLocalScale;
            }
        }

        private void CaptureLayout()
        {
            if (layoutCaptured)
                return;

            layoutCaptured = true;
            layoutPosition = transform.localPosition;
            if (!hitCollider)
                hitCollider = GetComponentInChildren<Collider>(true);

            if (visual && visual != transform)
            {
                visualParent = visual.parent;
                visualLocalPosition = visual.localPosition;
                visualLocalRotation = visual.localRotation;
                visualLocalScale = visual.localScale;
            }
        }

        internal bool TryScore(Vector3 hitPoint, Vector3 travelDirection, out bool bullseye)
        {
            bullseye = false;
            Transform targetFace = face ? face : transform;
            if (!isActiveAndEnabled || Vector3.Dot(travelDirection, targetFace.forward) <= 0f)
                return false;

            Vector3 localHit = targetFace.InverseTransformPoint(hitPoint);
            float distanceSquared = localHit.x * localHit.x + localHit.y * localHit.y;
            if (distanceSquared > radius * radius)
                return false;

            bullseye = distanceSquared <= bullseyeRadius * bullseyeRadius;
            return true;
        }
    }
}
