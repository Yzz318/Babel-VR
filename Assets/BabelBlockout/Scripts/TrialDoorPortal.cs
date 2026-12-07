using System.Collections;
using UnityEngine;

namespace BabelBlockout
{
    // Sealed, awakening, ready and passed thresholds; trial gameplay is connected separately.
    [DisallowMultipleComponent]
    public sealed class TrialDoorPortal : MonoBehaviour
    {
        public GameObject activeEffects;
        public GameObject completedMark;
        public GameObject sealVisual;
        public Collider sealBlocker;
        public Renderer sealRenderer;
        public AudioSource awakeningAudio;
        [Min(.2f)] public float awakeningDuration = 1.6f;
        public Vector2 opening = new Vector2(1.5f, 2.2f);
        [Tooltip("Optional destination scene path.")]
        public string destinationScene;
        [Tooltip("Optional named arrival in the destination scene.")]
        public string destinationArrivalId;
        public Shader fadeShader;
        public Narrative.NarrativeGate requiredGate;
        public bool IsLit { get; private set; }
        public bool IsPassed { get; private set; }
        public bool IsOpening { get; private set; }
        bool initialized;
        Coroutine awakening;
        MaterialPropertyBlock sealProperties;
        MaterialPropertyBlock rimProperties;
        LineRenderer[] luminousArches;
        bool armed;
        bool hasPrevious;
        Vector3 previous;
        bool loading;

        public bool TryTravel(Transform viewer)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || !IsLit || IsPassed || IsOpening ||
                !Narrative.NarrativeAccess.Allows(requiredGate) || loading || viewer == null || PortalSceneTransition.IsActive || string.IsNullOrEmpty(destinationScene))
                return false;
            if (!Application.CanStreamedLevelBeLoaded(destinationScene))
            {
                Debug.LogError("Trial destination is missing from the scene build list: " + destinationScene, this);
                return false;
            }
            loading = true;
            PortalSceneTransition.Begin(destinationScene, viewer, fadeShader, .5f, .85f,
                () => loading = false, destinationArrivalId);
            return true;
        }

        public void SetState(bool lit, bool passed)
        {
            if (Application.isPlaying && initialized && IsLit == lit && IsPassed == passed) return;
            if (Application.isPlaying && !initialized &&
                (destinationArrivalId == TrialProgress.A2ReturnArrivalId || destinationArrivalId == TrialProgress.A3ReturnArrivalId))
            {
                var glow = Resources.Load<GameObject>("TrialReturnGlow");
                if (glow != null)
                {
                    if (activeEffects != null) activeEffects.SetActive(false);
                    activeEffects = Instantiate(glow, transform, false);
                    activeEffects.transform.localScale = new Vector3(opening.x, opening.y, 1f);
                }
            }
            bool animate = Application.isPlaying && initialized && lit && !passed && sealVisual != null;
            if (awakening != null) StopCoroutine(awakening);
            awakening = null;
            initialized = true;
            IsLit = lit;
            IsPassed = passed;
            IsOpening = animate;
            armed = hasPrevious = false;
            bool sealedDoor = !lit && !passed;
            if (sealBlocker != null) sealBlocker.enabled = sealedDoor || animate;
            if (sealVisual != null) sealVisual.SetActive(sealedDoor || animate);
            SetSealAppearance(0, 0);
            SetArchReveal(animate ? 0 : 1);
            if (activeEffects != null) activeEffects.SetActive(lit && !animate);
            if (completedMark != null) completedMark.SetActive(passed);
            if (animate) awakening = StartCoroutine(Awaken());
        }

        void SetSealAppearance(float wake, float dissolve)
        {
            if (sealRenderer == null) return;
            if (sealProperties == null) sealProperties = new MaterialPropertyBlock();
            sealRenderer.GetPropertyBlock(sealProperties);
            sealProperties.SetFloat("_Wake", wake);
            sealProperties.SetFloat("_Dissolve", dissolve);
            sealRenderer.SetPropertyBlock(sealProperties);
        }

        void SetArchReveal(float reveal)
        {
            if (activeEffects == null) return;
            if (luminousArches == null) luminousArches = activeEffects.GetComponentsInChildren<LineRenderer>(true);
            if (rimProperties == null) rimProperties = new MaterialPropertyBlock();
            foreach (var line in luminousArches)
            {
                line.GetPropertyBlock(rimProperties);
                rimProperties.SetFloat("_Reveal", reveal);
                line.SetPropertyBlock(rimProperties);
            }
        }

        IEnumerator Awaken()
        {
            if (awakeningAudio != null) awakeningAudio.Play();
            float elapsed = 0;
            while (elapsed < awakeningDuration)
            {
                float t = Mathf.Clamp01(elapsed / awakeningDuration);
                SetSealAppearance(Mathf.SmoothStep(0, 1, t * 3),
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.3f, 1, t)));
                SetArchReveal(Mathf.InverseLerp(.25f, .85f, t));
                if (activeEffects != null && t >= .3f) activeEffects.SetActive(true);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            SetSealAppearance(1, 1);
            SetArchReveal(1);
            if (sealVisual != null) sealVisual.SetActive(false);
            if (sealBlocker != null) sealBlocker.enabled = false;
            if (activeEffects != null) activeEffects.SetActive(true);
            IsOpening = false;
            armed = hasPrevious = false;
            awakening = null;
        }

        void OnDisable()
        {
            if (awakening == null) return;
            StopCoroutine(awakening);
            awakening = null;
            IsOpening = false;
            SetArchReveal(1);
            if (sealVisual != null) sealVisual.SetActive(!IsLit && !IsPassed);
            if (sealBlocker != null) sealBlocker.enabled = !IsLit && !IsPassed;
            if (activeEffects != null) activeEffects.SetActive(IsLit);
        }

        // Tracks the actual eye, so XR colliders, hands and decoration cannot advance progress.
        public bool ObserveViewer(Vector3 worldPosition)
        {
            if (!IsLit || IsPassed || IsOpening || !Narrative.NarrativeAccess.Allows(requiredGate)) return false;
            Vector3 point = transform.InverseTransformPoint(worldPosition);
            bool nearby = Mathf.Abs(point.x) < opening.x * .5f + .4f &&
                          Mathf.Abs(point.y) < opening.y * .5f && Mathf.Abs(point.z) < 2f;
            if (!nearby || (hasPrevious && Vector3.Distance(previous, point) > 3f)) armed = false;
            bool crossed = false;
            if (hasPrevious && armed && previous.z <= .12f && point.z > .12f)
            {
                float blend = (.12f - previous.z) / (point.z - previous.z);
                Vector3 crossing = Vector3.Lerp(previous, point, blend);
                crossed = Mathf.Abs(crossing.x) < opening.x * .5f &&
                          Mathf.Abs(crossing.y) < opening.y * .5f;
            }
            if (nearby && point.z < -.15f) armed = true;
            previous = point;
            hasPrevious = true;
            return crossed;
        }
    }
}
