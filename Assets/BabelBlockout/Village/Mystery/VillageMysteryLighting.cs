using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BabelBlockout
{
    [DisallowMultipleComponent]
    public sealed class VillageMysteryLighting : MonoBehaviour
    {
        [Serializable]
        struct Stage
        {
            [Range(0, 5)] public float glyphs, tower, stairPath, pool;
            [Range(0, .05f)] public float fogDensity;
            [Range(0, 4)] public int crownRings;
            [Range(0, 2)] public float firelight;

            public Stage(float glyphs, float tower, float stairPath, float pool, float fogDensity, int crownRings, float firelight)
            {
                this.glyphs = glyphs;
                this.tower = tower;
                this.stairPath = stairPath;
                this.pool = pool;
                this.fogDensity = fogDensity;
                this.crownRings = crownRings;
                this.firelight = firelight;
            }

            public Vector4 Gains => new Vector4(glyphs, tower, stairPath, pool);
        }

        [Header("Ritual stages")]
        [SerializeField] Stage noFragments = new Stage(.24f, .28f, .36f, 2.6f, .017f, 0, .85f);
        [SerializeField] Stage oneFragment = new Stage(.60f, .64f, .60f, 2.4f, .016f, 1, .91f);
        [SerializeField] Stage twoFragments = new Stage(1.04f, 1.25f, 1.03f, 2.25f, .014f, 2, 1f);
        [SerializeField] Stage threeFragments = new Stage(1.48f, 1.70f, 1.22f, 2.1f, .0125f, 3, 1.06f);
        [SerializeField] Stage fourFragments = new Stage(2.05f, 2.30f, 1.70f, 1.95f, .0115f, 4, 1.13f);
        [SerializeField] Stage truthRevealed = new Stage(2.90f, 3.75f, 3.7f, 1.85f, .009f, 4, 1.48f);
        [SerializeField, Min(0)] float fadeSeconds = 1.2f;

        [Header("Scene-local ritual fixtures")]
        [SerializeField] Light[] braziers = Array.Empty<Light>();
        [SerializeField] GameObject[] trialBraziers = Array.Empty<GameObject>();
        [SerializeField] Light doorwayLight;
        [SerializeField] Light crownLight;

        static readonly int GainsId = Shader.PropertyToID("_BabelMysteryGains");
        static readonly int TrialId = Shader.PropertyToID("_BabelMysteryTrial");
        static readonly int RitualId = Shader.PropertyToID("_BabelRitualStage");

        Vector4 gains, fromGains;
        Vector3 trials, fromTrials, targetTrials;
        float sceneFogDensity, currentFog, fromFog, elapsed;
        float rings, fromRings, fire, fromFire;
        float[] baseFireIntensity;
        float baseDoorway, baseCrown;
        Stage target;

        void OnEnable()
        {
            sceneFogDensity = RenderSettings.fogDensity;
            baseFireIntensity = new float[braziers.Length];
            for (int i = 0; i < braziers.Length; i++)
                if (braziers[i]) baseFireIntensity[i] = braziers[i].intensity;
            if (doorwayLight) baseDoorway = doorwayLight.intensity;
            if (crownLight) baseCrown = crownLight.intensity;

            ReadProgress();
            elapsed = fadeSeconds;
            SetBlend(1);
            TrialProgress.ProgressChanged += ReadProgress;
        }

        void OnDisable()
        {
            TrialProgress.ProgressChanged -= ReadProgress;
            Shader.SetGlobalVector(GainsId, Vector4.zero);
            Shader.SetGlobalVector(TrialId, Vector4.zero);
            Shader.SetGlobalVector(RitualId, Vector4.zero);
            SetSceneFog(sceneFogDensity);
            for (int i = 0; i < braziers.Length; i++)
                if (braziers[i]) braziers[i].intensity = baseFireIntensity[i];
            if (doorwayLight) doorwayLight.intensity = baseDoorway;
            if (crownLight) crownLight.intensity = baseCrown;
            foreach (var brazier in trialBraziers)
                if (brazier) brazier.SetActive(false);
        }

        void ReadProgress()
        {
            target = TrialProgress.TruthRevealed ? truthRevealed : TrialProgress.LanguageLevel switch
            {
                0 => noFragments,
                1 => oneFragment,
                2 => twoFragments,
                3 => threeFragments,
                _ => fourFragments
            };
            targetTrials = new Vector3(
                TrialProgress.CanEnterTrial(0) ? 1 : 0,
                TrialProgress.CanEnterTrial(1) ? 1 : 0,
                TrialProgress.CanEnterTrial(2) ? 1 : 0);
            for (int i = 0; i < trialBraziers.Length && i < 3; i++)
                if (trialBraziers[i]) trialBraziers[i].SetActive(targetTrials[i] > 0);

            fromGains = gains;
            fromTrials = trials;
            fromFog = currentFog;
            fromRings = rings;
            fromFire = fire;
            elapsed = 0;
            if (fadeSeconds <= 0)
                SetBlend(1);
        }

        void Update()
        {
            if (elapsed < fadeSeconds)
            {
                elapsed += Time.deltaTime;
                SetBlend(Mathf.SmoothStep(0, 1, elapsed / fadeSeconds));
            }
            else ApplyLights();
        }

        void SetBlend(float blend)
        {
            gains = Vector4.Lerp(fromGains, target.Gains, blend);
            trials = Vector3.Lerp(fromTrials, targetTrials, blend);
            currentFog = Mathf.Lerp(fromFog, target.fogDensity, blend);
            rings = Mathf.Lerp(fromRings, target.crownRings, blend);
            fire = Mathf.Lerp(fromFire, target.firelight, blend);
            Shader.SetGlobalVector(GainsId, gains);
            Shader.SetGlobalVector(TrialId, trials);
            Shader.SetGlobalVector(RitualId, new Vector4(rings, fire, 0, 0));
            SetSceneFog(currentFog);
            ApplyLights();
        }

        void ApplyLights()
        {
            float time = Time.time;
            for (int i = 0; i < braziers.Length; i++)
            {
                if (!braziers[i] || !braziers[i].isActiveAndEnabled) continue;
                float phase = i * 1.83f;
                float flicker = 1 + .08f * Mathf.Sin(time * 7.1f + phase)
                    + .055f * Mathf.Sin(time * 11.3f + phase * 2f);
                braziers[i].intensity = baseFireIntensity[i] * fire * flicker;
            }
            if (doorwayLight) doorwayLight.intensity = baseDoorway * (.64f + gains.z * .36f);
            if (crownLight) crownLight.intensity = baseCrown * gains.y;
        }

        void SetSceneFog(float density)
        {
            if (Application.isPlaying && SceneManager.GetActiveScene() == gameObject.scene &&
                !Mathf.Approximately(RenderSettings.fogDensity, density))
                RenderSettings.fogDensity = density;
        }
    }
}
