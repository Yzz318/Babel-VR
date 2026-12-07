using UnityEngine;

namespace ArcheryTrial
{
    [DisallowMultipleComponent]
    public sealed class ArcheryTarget : MonoBehaviour
    {
        private const float HitFlashSeconds = 0.15f;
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

        private MaterialPropertyBlock originalProperties;
        private MaterialPropertyBlock flashProperties;
        private float flashEndsAt;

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

            Color color = Color.Lerp(material.GetColor(BaseColor), Color.white, 0.65f);
            flashProperties.SetColor(BaseColor, color);
            feedbackRenderer.SetPropertyBlock(flashProperties);
            flashEndsAt = Time.time + HitFlashSeconds;
        }

        private void Update()
        {
            if (flashEndsAt > 0f && Time.time >= flashEndsAt)
                ClearHitFlash();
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
